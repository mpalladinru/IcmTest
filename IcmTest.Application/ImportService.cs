using IcmTest.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using System.Net.Http.Json;

namespace IcmTest.Application
{
	public class ImportService(ILogger<ImportService> logger, HttpClient httpClient, IDistributedCache distributedCache, IDbContextFactory<IcmTestDbContext> dbContextFactory, string blockchainName, int timeout) : BackgroundService
	{
		private readonly ILogger<ImportService> _logger = logger;
		private readonly string _blockchainName = blockchainName[..blockchainName.IndexOf('.')].ToLower();
		private readonly string _blockchainBranch = blockchainName[(blockchainName.IndexOf('.') + 1)..];
		private readonly HttpClient _httpClient = httpClient;
		private readonly IDistributedCache _cache = distributedCache;
		private readonly IDbContextFactory<IcmTestDbContext> _dbContextFactory = dbContextFactory;

		protected override async Task ExecuteAsync(CancellationToken stoppingToken)
		{
			_logger.LogInformation("Starting worker {WorkerName}", _blockchainName);
			var db = _dbContextFactory.CreateDbContext();

			while (!stoppingToken.IsCancellationRequested)
			{
				using var rawResponse = await _httpClient.GetAsync($"{_blockchainName}/{_blockchainBranch}", stoppingToken);
				var res = (await rawResponse.Content.ReadFromJsonAsync<CommonBlockCypherResponse>(stoppingToken))!;
				var previous = _cache.Get(res.Name);
				var current = Convert.FromHexString(res.Hash);
				if (previous?.SequenceEqual(current) != true)
				{
					_cache.Set(res.Name, current);
					_logger.LogInformation("New block for {WorkerName} - {BlockHash}", _blockchainName, res.Hash);
					db.Add(new Data.Entities.BlockchainData
					{
						BlockchainName = blockchainName,
						CreatedAt = DateTime.UtcNow,
						JsonResponse = await rawResponse.Content.ReadAsStringAsync(stoppingToken)
					});
					await db.SaveChangesAsync(stoppingToken);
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
