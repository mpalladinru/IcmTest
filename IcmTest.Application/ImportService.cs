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

			JsonElement[] jsonItems = _blockchainNames.Count==1? [document.RootElement] : [.. document.RootElement.EnumerateArray()];
			foreach (var item in jsonItems)
			{
				var blockData = item.Deserialize<CommonBlockCypherResponse>()!;

				var previous = _cache.Get(blockData.Name);
				var current = Convert.FromHexString(blockData.Hash);

				if (previous?.SequenceEqual(current) != true)
				{
					_cache.Set(blockData.Name, current);
					_logger.LogInformation("New block for {BlockChain} - {BlockHash}", blockData.Name, blockData.Hash);
					await _mediator.Send(new SaveBlockCommand(blockData.Name, item.GetRawText()), cancellationToken);
				}
				else
					_logger.LogInformation("No new blocks for {BlockChain}", blockData.Name);
			}
		}
	}
}
