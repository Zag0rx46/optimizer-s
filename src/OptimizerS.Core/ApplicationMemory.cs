namespace OptimizerS.Core;

public sealed record ApplicationMemory(string Name, int Count, long? Bytes, int Missing, string Pids)
{
    public static IReadOnlyList<ApplicationMemory> Group(IEnumerable<Sample> samples)
    {
        // Only combine processes whose executable path and process identity were available.
        var groups = samples.Select((sample, index) => (Sample: sample, Key:
            sample.Key.CreationTime > 0 && sample.ImagePath is { } path && Path.IsPathFullyQualified(path)
            ? path : $"?{index}")).GroupBy(x => x.Key, StringComparer.OrdinalIgnoreCase);
        var result = new List<ApplicationMemory>();
        foreach (var group in groups)
        {
            int missing = group.Count(x => x.Sample.PrivateBytes == null);
            long? total = missing == group.Count() ? null : group.Sum(x => x.Sample.PrivateBytes);
            result.Add(new(group.First().Sample.Name, group.Count(), total, missing,
                string.Join(", ", group.Select(x => x.Sample.Key.Pid).Order())));
        }
        return result.OrderByDescending(row => row.Bytes).ThenBy(row => row.Name).ToArray();
    }
}
