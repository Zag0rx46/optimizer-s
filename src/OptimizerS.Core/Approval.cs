namespace OptimizerS.Core;

public sealed record RootPair(string Volume, string Source, string Vault);

public sealed record FileSnapshot(string Name, string Identity, long Size, long Created, long Written, long Changed,
    FileAttributes Attributes = FileAttributes.Normal, uint Links = 1);

public sealed class ApprovedBatch
{
    private readonly Func<bool> current;
    private int used;
    public RootPair Roots { get; }
    public IReadOnlyList<FileSnapshot> Files { get; }
    internal ApprovedBatch(RootPair roots, FileSnapshot[] selected, Func<bool> valid)
    {
        Roots = roots;
        Files = Array.AsReadOnly(selected);
        current = valid;
    }
    public bool Current => current();
    internal bool Take() => Current && Interlocked.Exchange(ref used, 1) == 0;
}

public sealed class Approval(TimeProvider? time = null)
{
    private readonly TimeProvider clock = time ?? TimeProvider.System;
    private long started;
    private bool Current(Guid id) => id != Guid.Empty && id == current &&
        clock.GetElapsedTime(started) < TimeSpan.FromMinutes(2);
    private readonly object gate = new();
    private Guid current;
    private bool issued;
    private RootPair? roots;
    private Dictionary<string, FileSnapshot> inventory = [];

    public Guid Begin(RootPair pair, IReadOnlyList<FileSnapshot> items)
    {
        lock (gate)
        {
            Invalidate();
            if (!Valid(pair)) return Guid.Empty;
            var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var file in items)
            {
                if (!Valid(file) || !inventory.TryAdd(file.Identity, file) || !names.Add(file.Name))
                {
                    inventory.Clear();
                    return Guid.Empty;
                }
            }
            roots = pair;
            started = clock.GetTimestamp();
            return current = Guid.NewGuid();
        }
    }

    public void Invalidate()
    {
        lock (gate)
        {
            current = Guid.Empty;
            issued = false;
            inventory.Clear();
            roots = null;
        }
    }

    internal static bool Valid(RootPair? pair) => pair != null &&
        !string.IsNullOrWhiteSpace(pair.Volume) && !string.IsNullOrWhiteSpace(pair.Source) &&
        !string.IsNullOrWhiteSpace(pair.Vault) && pair.Source != pair.Vault;

    internal static bool Valid(FileSnapshot? file) => file is { Size: >= 0, Created: > 0, Changed: > 0, Written: > 0 }
        && !string.IsNullOrWhiteSpace(file.Identity)
        && Inventory.BlockReason(file.Name, file.Attributes, file.Links) == null
        && file.Name.IndexOfAny(Path.GetInvalidFileNameChars()) < 0;

    public ApprovedBatch? Create(Guid reviewId, IReadOnlyList<FileSnapshot> selected, bool confirmed)
    {
        lock (gate)
        {
            if (!confirmed || issued || roots == null || !Current(reviewId) || selected.Count == 0) return null;
            var frozen = selected.ToArray();
            var ids = new HashSet<string>();
            if (frozen.Length == 0 || frozen.Any(file => !Valid(file) || !ids.Add(file.Identity) ||
                inventory.GetValueOrDefault(file.Identity) != file)) return null;
            issued = true;
            return new ApprovedBatch(roots, frozen, () => { lock (gate) return Current(reviewId); });
        }
    }
}
