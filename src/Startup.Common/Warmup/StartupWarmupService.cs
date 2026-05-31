using System.Diagnostics;
using Microsoft.Extensions.Logging;

namespace Startup.Common.Warmup;

public sealed class StartupWarmupService : IWarmupService
{
    private readonly IReadOnlyList<IWarmupTask> _tasks;
    private readonly ILogger<StartupWarmupService> _logger;

    public StartupWarmupService(IEnumerable<IWarmupTask> tasks, ILogger<StartupWarmupService> logger)
    {
        _tasks = tasks.ToList();
        _logger = logger;
    }

    public async Task<WarmupReport> WarmAsync(CancellationToken cancellationToken)
    {
        var totalTimer = Stopwatch.StartNew();
        var steps = new List<WarmupStepResult>();

        foreach (var task in _tasks)
        {
            var stepTimer = Stopwatch.StartNew();
            var details = await task.WarmAsync(cancellationToken);
            stepTimer.Stop();

            var step = new WarmupStepResult(task.Name, stepTimer.ElapsedMilliseconds, details);
            steps.Add(step);

            _logger.LogInformation(
                "Warmup step completed. Name={Name} DurationMs={DurationMs} Details={Details}",
                step.Name,
                step.DurationMs,
                step.Details ?? string.Empty);
        }

        totalTimer.Stop();
        var report = new WarmupReport(totalTimer.ElapsedMilliseconds, steps);

        _logger.LogInformation("Warmup completed. TotalDurationMs={DurationMs} Steps={StepCount}", report.TotalDurationMs, report.Steps.Count);

        return report;
    }
}
