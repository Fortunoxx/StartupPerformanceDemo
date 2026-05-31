namespace Startup.Common.Warmup;

public sealed class NoopWarmupService : IWarmupService
{
    public Task WarmAsync(CancellationToken cancellationToken)
    {
        return Task.CompletedTask;
    }
}
