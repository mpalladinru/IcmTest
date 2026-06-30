using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace IcmTest.Application
{
	public class ImportService(ILogger<ImportService> logger, string blockchainName) : BackgroundService
	{
		private readonly ILogger<ImportService> _logger = logger;
		private readonly string _blockchainName = blockchainName;

		protected override async Task ExecuteAsync(CancellationToken stoppingToken)
		{
			_logger.LogInformation("Starting worker {WorkerName}", _blockchainName);

			while (!stoppingToken.IsCancellationRequested)
			{
				_logger.LogInformation("Worker {WorkerName} running at: {time}", _blockchainName, DateTimeOffset.Now);
				await Task.Delay(2000, stoppingToken);
			}
		}
	}
}
