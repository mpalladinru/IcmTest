using MediatR;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using System.Text.Json;

namespace IcmTest.Application;

public class ImportService(
	ILogger<ImportService> logger,
	HttpClient httpClient,
	IDistributedCache distributedCache,
	IMediator mediator,
	List<string> blockchainNames,
	string blockchainBranch,
	int timeout) : BackgroundService
{
	private readonly ILogger<ImportService> _logger = logger;
	private readonly string _blockchainBranch = blockchainBranch;
	private readonly List<string> _blockchainNames = blockchainNames;
	private readonly HttpClient _httpClient = httpClient;
	private readonly IDistributedCache _cache = distributedCache;
	private readonly IMediator _mediator = mediator;

	protected override async Task ExecuteAsync(CancellationToken cancellationToken)
	{
		var batchName = string.Join(';', _blockchainNames).ToLower();
		_logger.LogInformation("Starting importer for {BlockChains}.{Branch}", batchName, _blockchainBranch);

		foreach(var b in _blockchainNames)
		{
			var last = (await _mediator.Send(new GetBlockHistoryQuery($"{b}.{_blockchainBranch}", 1), cancellationToken)).FirstOrDefault();
			if (last != null)
			{
				using var j = JsonDocument.Parse(last.JsonResponse);
				_cache.Set(last.BlockchainName, Convert.FromHexString(j.RootElement.GetProperty("hash").GetString()!));
			}
		}

		while (!cancellationToken.IsCancellationRequested)
		{
			await Task.Delay(timeout, cancellationToken);
			using var rawResponse = await _httpClient.GetAsync($"{batchName}/{_blockchainBranch}", cancellationToken);
			if ((int)rawResponse.StatusCode == 429)
			{
				_logger.LogWarning("Rate limit exceeded for {BlockChain}.{Branch}", batchName, _blockchainBranch);
				continue;
			}

			await using var stream = await rawResponse.Content.ReadAsStreamAsync(cancellationToken);
			using var document = await JsonDocument.ParseAsync(stream, cancellationToken: cancellationToken);

			JsonElement[] blocksData = _blockchainNames.Count==1? [document.RootElement] : [.. document.RootElement.EnumerateArray()];
			foreach (var data in blocksData)
			{
				var name = data.GetProperty("name").GetString()!;
				var previousHash = _cache.Get(name);
				var currentHash = Convert.FromHexString(data.GetProperty("hash").GetString()!);

				if (previousHash?.SequenceEqual(currentHash) != true)
				{
					_cache.Set(name, currentHash);
					_logger.LogInformation("New block for {BlockChain} - {BlockHash}", name, currentHash);
					await _mediator.Send(new SaveBlockCommand(name, data.GetRawText()), cancellationToken);
				}
				else
					_logger.LogInformation("No new blocks for {BlockChain}", name);
			}
		}
	}
}
