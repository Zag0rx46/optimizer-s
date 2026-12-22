using OptimizerS.Core;

namespace OptimizerS.Windows;

public sealed record HeldItem(Guid Id, string Name, string State, string Size, bool Available);
public interface IVaultSession : IDisposable
{
    string Folder { get; }
    bool Review(IReadOnlyList<Entry> rows);
    Task<BatchResult?> Move(bool confirmed, CancellationToken ct);
    IReadOnlyList<HeldItem> List(CancellationToken ct);
    Task<ItemResult?> Restore(HeldItem selected, bool confirmed, CancellationToken ct);
}

internal sealed class VaultSession(ProfileVault volume) : IVaultSession
{
    private readonly RecoveryJournal journal = new(volume);
    private readonly Approval approval = new();
    private readonly Dictionary<Guid, (HeldItem Row, RecoveryRecord Record)> displayed = [];
    private Guid ticket;
    private FileSnapshot[] frozen = [];
    private long listed;
    private bool disposed;
    public string Folder => volume.Vault;

    public bool Review(IReadOnlyList<Entry> rows)
    {
        approval.Invalidate();
        ticket = Guid.Empty;
        frozen = [];
        if (disposed || rows.Count == 0 || volume.ReadRoots() != volume.Roots) return false;
        List<FileSnapshot> files = [];
        foreach (var row in rows)
        {
            if (row.Snapshot is not { } file || row.Parent != volume.Roots.Source ||
                row.SkipReason != null || row.Name != file.Name || row.Size != file.Size ||
                row.Identity != file.Identity || row.Modified.ToFileTime() != file.Written ||
                row.FullPath != Path.Combine(volume.Inbox, file.Name) || volume.Snapshot(file.Name) != file)
                return false;
            files.Add(file);
        }
        frozen = files.ToArray();
        ticket = approval.Begin(volume.Roots, frozen);
        return ticket != Guid.Empty;
    }

    public async Task<BatchResult?> Move(bool confirmed, CancellationToken ct)
    {
        var batch = approval.Create(ticket, frozen, confirmed);
        ticket = Guid.Empty;
        if (batch == null || disposed) return null;
        return await new RecoveryStore(volume, journal).MoveAsync(batch, ct);
    }

    public IReadOnlyList<HeldItem> List(CancellationToken ct)
    {
        ObjectDisposedException.ThrowIf(disposed, this);
        displayed.Clear();
        var catalog = journal.Scan(ct);
        List<HeldItem> rows = [];
        foreach (var item in catalog.Items)
        {
            ct.ThrowIfCancellationRequested();
            var record = item.Record;
            bool active = record?.State == RecoveryState.Stored && record.File.Name == item.Name;
            if (item.Status == Outcome.Restored) continue;
            var state = item.Issue switch
            {
                ReviewIssue.NameConflict => "Aynı ad İndirilenler’de var",
                ReviewIssue.InvalidRecord => "Kayıt eksik veya bozuk",
                ReviewIssue.Interrupted => "Yarım kalmış işlem",
                _ => active ? "Saklanıyor" : "Konum veya kimlik belirsiz"
            };
            var row = new HeldItem(item.Id, item.Name ?? item.Id.ToString("N"), state,
                active ? ByteSize.Format(record!.File.Size) : "—", active);
            rows.Add(row);
            if (active) displayed.Add(item.Id, (row, record!));
        }
        if (catalog.Unknown > 0) rows.Add(new(Guid.Empty, $"{catalog.Unknown} tanınmayan öğe", "Kontrol gerekli", "—", false));
        listed = Environment.TickCount64;
        return rows;
    }

    public async Task<ItemResult?> Restore(HeldItem selected, bool confirmed, CancellationToken ct)
    {
        if (disposed || !displayed.Remove(selected.Id, out var shown) || !ReferenceEquals(shown.Row, selected)
            || !confirmed || Environment.TickCount64 - listed >= 120_000) return null;
        var started = listed;
        return await new RecoveryStore(volume, journal).RestoreAsync(shown.Record, true, ct,
            () => !disposed && listed == started && Environment.TickCount64 - started < 120_000);
    }

    public void Dispose()
    {
        disposed = true;
        approval.Invalidate();
        displayed.Clear();
        volume.Dispose();
    }
}
