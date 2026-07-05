using IcmTest.Application.Features.Import;

namespace IcmTest.Application.Health;

/// <summary>
/// Holder for the health of <see cref="ImportService"/> since it's the most important and complex part of project
/// </summary>
public class ImportHealthState
{
	private sealed record HealthState(bool IsDegraded, string? Reason);

	private static readonly HealthState Healthy = new(false, null);

	private HealthState _current = Healthy;

	public bool IsDegraded => _current.IsDegraded;
	public string? Reason => _current.Reason;

	public void ReportDegraded(string reason) => Interlocked.Exchange(ref _current, new HealthState(true, reason));

	public void ReportHealthy() => Interlocked.Exchange(ref _current, Healthy);
}