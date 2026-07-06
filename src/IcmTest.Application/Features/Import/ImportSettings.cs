namespace IcmTest.Application.Features.Import;

public sealed class ImportSettings
{
	public Uri CommonUrlStart { get; init; } = default!;
	public string[] BlockChains { get; init; } = [];
	public string? ApiToken { get; init; }	// not really needed since limits are the same
	public int MaxBatchSize { get; init; }
	public Dictionary<TimeSpan, int> RateLimits { get; set; } = [];
}
