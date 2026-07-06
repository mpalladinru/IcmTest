using IcmTest.Application.Health;
using MediatR;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using System.Text.Json;

namespace IcmTest.Application.Features.Import;

public class ImportService : BackgroundService
{
	private readonly ILogger<ImportService> _logger;
	private readonly HttpClient _httpClient;
	private readonly IDistributedCache _cache;
	private readonly IMediator _mediator;
	private readonly ImportSettings _importSettings;
	private readonly List<string> _batches = [];
	private readonly TimeSpan _timeout;
	private readonly ImportHealthState _healthState;

	public ImportService(
		ILogger<ImportService> logger,
		HttpClient httpClient,
		IDistributedCache distributedCache,
		IMediator mediator,
		ImportSettings importSettings,
		ImportHealthState healthState)
	{
		_logger = logger;
		_httpClient = httpClient;
		_cache = distributedCache;
		_mediator = mediator;
		_importSettings = importSettings;
		_healthState = healthState;

		// we have different limits for periods, but we take maximum one, suggesting service is working continuosly
		_timeout = TimeSpan.FromMilliseconds(_importSettings.RateLimits.Max(v => (int)v.Key.TotalMilliseconds / v.Value));
		_logger.LogInformation("Import service started with timeout {Timeout}", _timeout);

		// group blockchains by branch for optimal batch requests if possible
		var byBranches = _importSettings.BlockChains
			.GroupBy(b => b[(b.IndexOf('.') + 1)..])
			.ToDictionary(g => g.Key, g => g.Select(b => b[..b.IndexOf('.')])
			.ToList());
		foreach (var branch in byBranches)
			for (int a = 0; a < branch.Value.Count; a += _importSettings.MaxBatchSize)
				_batches.Add($"{string.Join(';', branch.Value.Skip(a).Take(_importSettings.MaxBatchSize))}/{branch.Key}");
	}

	protected override async Task ExecuteAsync(CancellationToken cancellationToken)
	{
		// cache latest hashes from DB (if exist)
		await Parallel.ForEachAsync(_importSettings.BlockChains, cancellationToken, async (b, ct) =>
		{
			var last = (await _mediator.Send(new GetBlockHistoryQuery(b, 1), ct)).FirstOrDefault();
			if (last != null)
				_cache.Set(last.Name, Convert.FromHexString(last.Hash));
		});

		// main import loop
		while (!cancellationToken.IsCancellationRequested)
			foreach (var b in _batches)
			{
				using var rawResponse = await _httpClient.GetAsync(b.ToLower(), cancellationToken);
				if (rawResponse.IsSuccessStatusCode)
					try
					{
						await using var stream = await rawResponse.Content.ReadAsStreamAsync(cancellationToken);
						using var document = await JsonDocument.ParseAsync(stream, cancellationToken: cancellationToken);

						// single block or batch can be returned
						JsonElement[] blocksData = b.Contains(';') ? [.. document.RootElement.EnumerateArray()] : [document.RootElement];
						await Parallel.ForEachAsync(blocksData, cancellationToken, async (data, ct) =>
						{
							var name = data.GetProperty("name").GetString()!;
							var previousHash = _cache.Get(name);
							var currentHash = Convert.FromHexString(data.GetProperty("hash").GetString()!);

							if (previousHash?.SequenceEqual(currentHash) != true)
							{
								_cache.Set(name, currentHash);
								_logger.LogInformation("New block for {BlockChain} - {BlockHash}", name, currentHash);
								await _mediator.Send(new SaveBlockCommand(name, data.GetRawText()), ct);
							}
							else
								_logger.LogInformation("No new blocks for {BlockChain}", name);
						});
						_healthState.ReportHealthy();
					}
					catch (Exception ex)
					{
						_logger.LogError(ex, "Failed to process blocks for {Batch}", b);
						_healthState.ReportDegraded($"Failed to process blocks for {b}: {ex.Message}");
					}
				else
				{
					string healthMsg;
					if ((int)rawResponse.StatusCode == 429)
						_logger.LogWarning(healthMsg = $"Rate limit exceeded. Cannot fetch for {b}");
					else
						_logger.LogError(healthMsg = $"Failed to fetch blocks for {b} - {rawResponse.StatusCode}");

					_healthState.ReportDegraded(healthMsg);
				}
				await Task.Delay(_timeout, cancellationToken);
			}
	}
}