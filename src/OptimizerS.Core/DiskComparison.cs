namespace OptimizerS.Core;

public sealed record DiskChange(string Name, long Size, long? Delta)
{
    public string Difference => Delta is long d ? (d > 0 ? "+" : "−") + ByteSize.Format(Math.Abs(d)) : "Yeni görüldü";
}

public sealed record DiskComparison(IReadOnlyDictionary<string, long> Sizes, bool HasPrevious,
    IReadOnlyList<DiskChange> Changes, int Missing)
{
    // Only the ID-to-size map survives the next scan. Never infer a deletion from absence.
    public static DiskComparison? Build(IReadOnlyDictionary<string, long>? previous,
        IReadOnlyList<Entry> files, bool complete, CancellationToken ct = default)
    {
        if (!complete) return null;
        var sizes = new Dictionary<string, long>(files.Count, StringComparer.Ordinal);
        var changes = new List<DiskChange>();
        int missing = previous?.Count ?? 0;
        foreach (var file in files)
        {
            ct.ThrowIfCancellationRequested();
            if (file.SkipReason != null || file.Size < 0 || string.IsNullOrWhiteSpace(file.Identity)
                || !sizes.TryAdd(file.Identity, file.Size)) return null;
            if (previous == null) continue;
            if (previous.TryGetValue(file.Identity, out long old))
            {
                missing--;
                if (old != file.Size) changes.Add(new(file.Name, file.Size, file.Size - old));
            }
            else changes.Add(new(file.Name, file.Size, null));
        }
        changes.Sort((a, b) =>
        {
            int order = Nullable.Compare(b.Delta, a.Delta);
            return order != 0 ? order : b.Size.CompareTo(a.Size);
        });
        return new(sizes, previous != null, changes, missing);
    }
}
