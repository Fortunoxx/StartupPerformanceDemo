namespace Startup.Common.Warmup;

public sealed record WarmupStepResult(string Name, long DurationMs, string? Details = null);

public sealed record WarmupReport(long TotalDurationMs, IReadOnlyList<WarmupStepResult> Steps)
{
    public string ToMultilineReport(string serviceName)
    {
        var lines = new List<string>
        {
            $"Warmup Report ({serviceName})",
            $"TotalDurationMs: {TotalDurationMs}"
        };

        foreach (var step in Steps)
        {
            var suffix = string.IsNullOrWhiteSpace(step.Details) ? string.Empty : $" ({step.Details})";
            lines.Add($"- {step.Name}: {step.DurationMs} ms{suffix}");
        }

        return string.Join(Environment.NewLine, lines);
    }
}
