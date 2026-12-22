namespace OptimizerS.Core;

public readonly record struct ProcessKey(int Pid, long CreationTime);
public sealed record Sample(ProcessKey Key, string Name, long? PrivateBytes, string? ImagePath = null);
public sealed record StartupEntry(string Name, string Source, string? ImagePath);
public sealed record Observed(Sample Latest, int Count, long? Peak);

public sealed class Observation
{
    private readonly Dictionary<ProcessKey, Observed> history = [];

    public IReadOnlyList<Observed> Add(IReadOnlyList<Sample> samples)
    {
        var rows = new List<Observed>();
        foreach (var s in samples)
        {
            history.TryGetValue(s.Key, out var prior);
            long? peak = s.PrivateBytes is long bytes && prior?.Peak is long old
                ? Math.Max(bytes, old) : s.PrivateBytes ?? prior?.Peak;
            var row = new Observed(s, (prior?.Count ?? 0) + 1, peak);
            if (s.Key.CreationTime > 0) history[s.Key] = row;
            rows.Add(row);
        }
        return rows;
    }

    public static string? StartupSource(Sample sample, IReadOnlyList<StartupEntry> entries)
    {
        if (sample.ImagePath == null || !Path.IsPathFullyQualified(sample.ImagePath)) return null;
        var sources = entries.Where(e => string.Equals(e.ImagePath, sample.ImagePath, StringComparison.OrdinalIgnoreCase))
            .Select(e => e.Source).Distinct();
        string value = string.Join(", ", sources);
        return value.Length == 0 ? null : value;
    }
    public static async Task WatchAsync(Func<Task> tick, Func<TimeSpan,CancellationToken,Task> delay,
        CancellationToken ct, Func<TimeSpan>? elapsed = null)
    {
        var timer = System.Diagnostics.Stopwatch.StartNew();
        elapsed ??= () => timer.Elapsed;
        for (int step = 0; step <= 15; step++)
        {
            ct.ThrowIfCancellationRequested();
            var wait = TimeSpan.FromSeconds(step * 2) - elapsed();
            if (step > 0 && wait <= TimeSpan.Zero) continue; // Missed slot. Do not burst or extend.
            if (wait > TimeSpan.Zero) await delay(wait, ct);
            if (elapsed() > TimeSpan.FromSeconds(30.25)) break;
            ct.ThrowIfCancellationRequested();
            await tick();
        }
    }
}
