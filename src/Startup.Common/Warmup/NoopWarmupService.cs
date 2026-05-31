namespace Startup.Common.Warmup;

public sealed class NoopWarmupService : IWarmupService
{
    public Task<WarmupReport> WarmAsync(CancellationToken cancellationToken)
    {
        return Task.FromResult(new WarmupReport(0, Array.Empty<WarmupStepResult>()));
    }
}
