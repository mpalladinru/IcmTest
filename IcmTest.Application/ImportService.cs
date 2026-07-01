using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using System.Net.Http.Json;

namespace IcmTest.Application
{
	public class ImportService(ILogger<ImportService> logger, HttpClient httpClient, IDistributedCache distributedCache, string blockchainName, int timeout) : BackgroundService
	{
		private readonly ILogger<ImportService> _logger = logger;
		private readonly string _blockchainName = blockchainName[..blockchainName.IndexOf('.')].ToLower();
		private readonly string _blockchainBranch = blockchainName[(blockchainName.IndexOf('.') + 1)..];
		private readonly HttpClient _httpClient = httpClient;
		private readonly IDistributedCache _cache = distributedCache;

		protected override async Task ExecuteAsync(CancellationToken stoppingToken)
		{
			_logger.LogInformation("Starting worker {WorkerName}", _blockchainName);

			while (!stoppingToken.IsCancellationRequested)
			{
				var res = (await _httpClient.GetFromJsonAsync<CommonBlockCypherResponse>($"{_blockchainName}/{_blockchainBranch}", stoppingToken))!;
				var previous = _cache.Get(res.Name);
				var current = Convert.FromHexString(res.Hash);
				if (previous == null || (previous != null && !previous.SequenceEqual(current)))
				{
					_cache.Set(res.Name, current);
					_logger.LogInformation("New block for {WorkerName} - {BlockHash}", _blockchainName, res.Hash);
				}
				else
				{
					_logger.LogInformation("No new blocks for {WorkerName}", _blockchainName);
				}

				await Task.Delay(timeout, stoppingToken);
			}
		}
	}
}
