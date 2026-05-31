namespace Startup.Common.Warmup;

public interface IWarmupService
{
    Task<WarmupReport> WarmAsync(CancellationToken cancellationToken);
}
