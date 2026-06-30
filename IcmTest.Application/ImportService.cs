using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using System.Net.Http.Json;
using System.Text.Json;

namespace IcmTest.Application
{
	public class ImportService(ILogger<ImportService> logger, HttpClient httpClient, string blockchainName) : BackgroundService
	{
		private readonly ILogger<ImportService> _logger = logger;
		private readonly string _blockchainName = blockchainName[..blockchainName.IndexOf('.')].ToLower();
		private readonly string _blockchainBranch = blockchainName[(blockchainName.IndexOf('.') + 1)..];
		private readonly HttpClient _httpClient = httpClient;

		protected override async Task ExecuteAsync(CancellationToken stoppingToken)
		{
			_logger.LogInformation("Starting worker {WorkerName}", _blockchainName);

			while (!stoppingToken.IsCancellationRequested)
			{
				var res = await _httpClient.GetFromJsonAsync<CommonBlockCypherResponse>($"{_blockchainName}/{_blockchainBranch}");
				_logger.LogInformation(JsonSerializer.Serialize(res));
				await Task.Delay(35000, stoppingToken);
			}
		}
	}
}
