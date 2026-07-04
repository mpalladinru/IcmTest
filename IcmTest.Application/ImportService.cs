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
	ImportSettings importSettings) : BackgroundService
{
	private readonly ILogger<ImportService> _logger = logger;
	private readonly HttpClient _httpClient = httpClient;
	private readonly IDistributedCache _cache = distributedCache;
	private readonly IMediator _mediator = mediator;
	private readonly ImportSettings _importSettings = importSettings;

	protected override async Task ExecuteAsync(CancellationToken cancellationToken)
	{
		var timeout = TimeSpan.FromMilliseconds(_importSettings.RateLimits.Max(v => (int)v.Key.TotalMilliseconds / v.Value)); // we have different limits for periods, but we take maximum, suggesting service is working continuosly
		_logger.LogInformation("Import service started with timeout {Timeout}", timeout);

		// group blockchains by branch for batch requests if possible
		var byBranches = _importSettings.BlockChains
			.GroupBy(b => b[(b.IndexOf('.') + 1)..])
			.ToDictionary(g => g.Key, g => g.Select(b => b[..b.IndexOf('.')])
			.ToList());
		List<string> batches = [];
		foreach (var branch in byBranches)
			for (int a = 0; a < branch.Value.Count; a += _importSettings.MaxBatchSize)
				batches.Add($"{string.Join(';', branch.Value.Skip(a).Take(_importSettings.MaxBatchSize))}/{branch.Key}");

		// cache latest hashes from DB (if exist)
		Parallel.ForEach(_importSettings.BlockChains, async b =>
		{
			var last = (await _mediator.Send(new GetBlockHistoryQuery(b, 1), cancellationToken)).FirstOrDefault();
			if (last != null)
				_cache.Set(last.Name, Convert.FromHexString(last.Hash));
		});

		while (!cancellationToken.IsCancellationRequested)
			foreach (var b in batches)
			{
				using var rawResponse = await _httpClient.GetAsync(b.ToLower(), cancellationToken);
				if (rawResponse.IsSuccessStatusCode)
				{
					await using var stream = await rawResponse.Content.ReadAsStreamAsync(cancellationToken);
					using var document = await JsonDocument.ParseAsync(stream, cancellationToken: cancellationToken);

					JsonElement[] blocksData = b.Contains(';') ? [.. document.RootElement.EnumerateArray()] : [document.RootElement];	// single block or array can be returned
					Parallel.ForEach(blocksData, async data =>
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
					});
				}
				else
					if ((int)rawResponse.StatusCode == 429)
						_logger.LogWarning("Rate limit exceeded for {Batch}", b);
					else
						_logger.LogError("Failed to fetch blocks for {Batch} - {StatusCode}", b, rawResponse.StatusCode);
				await Task.Delay(timeout, cancellationToken);
			}
	}
}