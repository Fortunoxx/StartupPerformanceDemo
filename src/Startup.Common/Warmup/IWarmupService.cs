namespace Startup.Common.Warmup;

public interface IWarmupService
{
    Task WarmAsync(CancellationToken cancellationToken);
}
