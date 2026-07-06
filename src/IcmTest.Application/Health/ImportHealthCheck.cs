using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace IcmTest.Application.Health;

public class ImportHealthCheck(ImportHealthState state) : IHealthCheck
{
	public Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default) =>
		Task.FromResult(state.IsDegraded
			? HealthCheckResult.Degraded(state.Reason ?? "Import service is degraded.")
			: HealthCheckResult.Healthy("Import service is running normally."));
}