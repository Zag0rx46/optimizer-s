namespace OptimizerS.Core;

public sealed record ServiceRow(string Name, string Title, string State, int Pid);
public sealed record ServiceDetails(string Start, string Description, string Requires, string Dependents,
    string? Publisher, string? Error = null)
{
    public bool ThirdParty => !string.IsNullOrWhiteSpace(Publisher) &&
        !Publisher.StartsWith("Microsoft", StringComparison.OrdinalIgnoreCase);
}

public sealed record ServiceGroup(ServiceRow Row, long? Bytes, int Members);

public static class ServiceGroups
{
    public static IReadOnlyList<ServiceGroup> Bind(IReadOnlyList<ServiceRow> rows, IReadOnlyList<Sample> before,
        IReadOnlyList<Sample> after)
    {
        var earlier = before.Where(x => x.Key.CreationTime > 0).Select(x => x.Key).ToHashSet();
        var verified = after.Where(s => earlier.Contains(s.Key)).ToLookup(s => s.Key.Pid);
        var bound = new List<ServiceGroup>();
        foreach (var group in rows.GroupBy(r => r.Pid))
        {
            int members = group.Key > 0 ? group.Count() : 0;
            var matches = verified[group.Key];
            long? bytes = members > 0 && matches.Count() == 1 ? matches.First().PrivateBytes : null;
            foreach (var row in group)
            {
                bound.Add(new(row, bytes, members));
                bytes = null;
            }
        }
        return bound;
    }
}
