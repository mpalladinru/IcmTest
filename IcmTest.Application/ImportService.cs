using MediatR;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using System.Net.Http.Json;

namespace IcmTest.Application;

public class ImportService(
	ILogger<ImportService> logger,
	HttpClient httpClient,
	IDistributedCache distributedCache,
	IMediator mediator,
	string blockchainName,
	int timeout) : BackgroundService
{
	private readonly ILogger<ImportService> _logger = logger;
	private readonly string _blockchainName = blockchainName[..blockchainName.IndexOf('.')].ToLower();
	private readonly string _blockchainBranch = blockchainName[(blockchainName.IndexOf('.') + 1)..];
	private readonly HttpClient _httpClient = httpClient;
	private readonly IDistributedCache _cache = distributedCache;
	private readonly IMediator _mediator = mediator;

	protected override async Task ExecuteAsync(CancellationToken cancellationToken)
	{
		_logger.LogInformation("Starting importer for {BlockChain}", _blockchainName);

		while (!cancellationToken.IsCancellationRequested)
		{
			await Task.Delay(timeout, cancellationToken);
			using var rawResponse = await _httpClient.GetAsync($"{_blockchainName}/{_blockchainBranch}", cancellationToken);
			var res = (await rawResponse.Content.ReadFromJsonAsync<CommonBlockCypherResponse>(cancellationToken))!;
			var previous = _cache.Get(res.Name);
			var current = Convert.FromHexString(res.Hash);
			if (previous?.SequenceEqual(current) != true)
			{
				_cache.Set(res.Name, current);
				_logger.LogInformation("New block for {BlockChain} - {BlockHash}", _blockchainName, res.Hash);
				await _mediator.Send(new SaveBlockCommand(blockchainName, await rawResponse.Content.ReadAsStringAsync(cancellationToken)), cancellationToken);
			}
			else
			{
				_logger.LogInformation("No new blocks for {BlockChain}", _blockchainName);
			}
		}
	}
}
