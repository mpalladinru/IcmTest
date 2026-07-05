namespace IcmTest.Application.Health;

/// <summary>
/// Thread-safe holder for the health of <see cref="ImportService"/>. The background
/// service writes to it; <see cref="ImportHealthCheck"/> reads from it so the state
/// can be surfaced through ASP.NET Core's health checks ("/health" endpoint).
/// </summary>
public class ImportHealthState
{
	private sealed record Snapshot(bool IsDegraded, string? Reason);

	private static readonly Snapshot Healthy = new(false, null);

	private Snapshot _current = Healthy;

	public bool IsDegraded => _current.IsDegraded;
	public string? Reason => _current.Reason;

	public void ReportDegraded(string reason) => Interlocked.Exchange(ref _current, new Snapshot(true, reason));

	public void ReportHealthy() => Interlocked.Exchange(ref _current, Healthy);
}