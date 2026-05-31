namespace Startup.Common.Warmup;

public interface IWarmupTask
{
    string Name { get; }

    Task<string?> WarmAsync(CancellationToken cancellationToken);
}
