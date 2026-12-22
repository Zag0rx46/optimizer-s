namespace OptimizerS.Core;

public enum RecoveryState { Prepared, Stored, Restoring, Restored }
public enum Location { OriginalOnly, VaultOnly, Ambiguous, Both }
public enum ReviewIssue { None, InvalidRecord, Interrupted, NameConflict, Unverified }
public enum Outcome { Stored, Restored, Skipped, Cancelled, ReviewRequired }
public sealed record RecoveryRecord(Guid Id, RootPair Roots, FileSnapshot File, RecoveryState State);
public sealed record ItemResult(Guid Id, string Name, Outcome Outcome, string Reason);
public sealed record BatchResult(IReadOnlyList<ItemResult> Items);
public sealed record RecoveryEntry(Guid Id, string? Name, Outcome Status, ReviewIssue Issue, RecoveryRecord? Record);

public interface IRecoveryVolume
{
    IBoundFile? Bind(RecoveryRecord item, bool restoring);
    Location Locate(RecoveryRecord item);
}

public interface IBoundFile : IDisposable
{
    bool Matches();
    FileSnapshot RenameWithoutReplace(Func<bool> current);
}

public interface IRecoveryJournal
{
    void AppendAndFlush(RecoveryRecord record);
    RecoveryRecord? Latest(Guid id);
}

public sealed class RecoveryStore(IRecoveryVolume volume, IRecoveryJournal journal)
{
    private readonly object gate = new();

    public Task<BatchResult> MoveAsync(ApprovedBatch batch, CancellationToken ct) => Task.Run(() =>
    {
        lock (gate)
        {
            var results = new List<ItemResult>();
            if (!batch.Take())
                return new BatchResult(batch.Files.Select(file => new ItemResult(Guid.Empty, file.Name,
                    Outcome.Skipped, "Seçim artık geçerli değil.")).ToArray());
            foreach (var file in batch.Files)
            {
                if (results.Count > 0 && results[^1].Outcome is Outcome.ReviewRequired or Outcome.Cancelled)
                {
                    results.Add(new(Guid.Empty, file.Name, Outcome.Cancelled, "Önceki işlem tamamlanmadı."));
                    continue;
                }
                var item = new RecoveryRecord(Guid.NewGuid(), batch.Roots, file, RecoveryState.Prepared);
                results.Add(Transfer(item, false, () => batch.Current && !ct.IsCancellationRequested));
            }
            return new BatchResult(results);
        }
    });

    public Task<ItemResult> RestoreAsync(RecoveryRecord shown, bool confirmed, CancellationToken ct,
        Func<bool>? current = null) => RestoreAsync(shown.Id, confirmed, ct, shown, current);

    public Task<ItemResult> RestoreAsync(Guid id, bool confirmed, CancellationToken ct, RecoveryRecord? shown = null,
        Func<bool>? current = null) => Task.Run(() =>
    {
        lock (gate)
        {
            if (!confirmed || ct.IsCancellationRequested)
                return new ItemResult(id, "", Outcome.Cancelled, "Geri alma iptal edildi.");
            var stored = Read(id);
            if (stored == null || (shown != null && shown != stored) ||
                stored.State is RecoveryState.Prepared or RecoveryState.Restoring)
                return new ItemResult(id, "", Outcome.ReviewRequired, "Kayıt eksik veya belirsiz. Konumları kontrol edin.");
            if (stored.State != RecoveryState.Stored)
                return new ItemResult(id, "", Outcome.Skipped, "Etkin taşıma kaydı yok.");
            return Transfer(stored with { State = RecoveryState.Restoring }, true,
                () => !ct.IsCancellationRequested && (current == null || current()));
        }
    });

    private RecoveryRecord? Read(Guid id)
    {
        try
        {
            var entry = journal.Latest(id);
            return id != Guid.Empty && entry != null && entry.Id == id && Approval.Valid(entry.File)
                && Approval.Valid(entry.Roots) ? entry : null;
        }
        catch (Exception e) when (Unavailable(e)) { return null; }
    }

    public IReadOnlyList<RecoveryEntry> Catalog(IEnumerable<Guid> ids, CancellationToken ct)
    {
        var items = new List<RecoveryEntry>();
        var seen = new HashSet<Guid>();
        ct.ThrowIfCancellationRequested();
        foreach (var id in ids)
        {
            ct.ThrowIfCancellationRequested();
            if (!seen.Add(id)) continue;
            lock (gate)
            {
                var record = Read(id);
                var status = InspectRecord(record, out var issue);
                items.Add(new(id, record?.File.Name, status, issue, status == Outcome.Stored ? record : null));
            }
        }
        return items;
    }

    // Inspection never changes the journal or replays a prepared operation.
    public Outcome Inspect(Guid id)
    {
        lock (gate) return InspectRecord(Read(id), out _);
    }

    private Outcome InspectRecord(RecoveryRecord? item, out ReviewIssue issue)
    {
        issue = ReviewIssue.InvalidRecord;
        if (item == null) return Outcome.ReviewRequired;
        if (item.State is RecoveryState.Prepared or RecoveryState.Restoring)
        {
            issue = ReviewIssue.Interrupted;
            return Outcome.ReviewRequired;
        }
        issue = ReviewIssue.Unverified;
        try
        {
            var location = volume.Locate(item);
            if (location == Location.Both) issue = ReviewIssue.NameConflict;
            var outcome = (item.State, location) switch
            {
                (RecoveryState.Stored, Location.VaultOnly) => Outcome.Stored,
                (RecoveryState.Restored, Location.OriginalOnly) => Outcome.Restored,
                _ => Outcome.ReviewRequired
            };
            if (outcome != Outcome.ReviewRequired) issue = ReviewIssue.None;
            return outcome;
        }
        catch (Exception e) when (Unavailable(e)) { return Outcome.ReviewRequired; }
    }

    private static bool Unavailable(Exception e) => e is IOException or UnauthorizedAccessException
        or InvalidDataException or System.Security.SecurityException or ArgumentException or NotSupportedException;

    private ItemResult Transfer(RecoveryRecord item, bool restore, Func<bool> valid)
    {
        ItemResult Result(Outcome outcome, string reason) => new(item.Id, item.File.Name, outcome, reason);
        if (!valid()) return Result(Outcome.Cancelled, "İşlem iptal edildi.");
        try
        {
            FileSnapshot moved;
            using (var lease = volume.Bind(item, restore))
            {
                if (lease == null || !lease.Matches())
                    return Result(Outcome.Skipped, "Dosya değişmiş, kilitli veya hedef dolu.");
                journal.AppendAndFlush(item);
                if (Read(item.Id) != item || !lease.Matches() || !valid())
                    return Result(Outcome.ReviewRequired, "Doğrulama tamamlanamadı. Dosya taşınmadı.");
                moved = lease.RenameWithoutReplace(valid);
            }
            if (!Approval.Valid(moved) || moved with { Changed = item.File.Changed } != item.File)
                return Result(Outcome.ReviewRequired, "Taşıma sonrası dosya doğrulanamadı.");
            var final = item with { File = moved, State = restore ? RecoveryState.Restored : RecoveryState.Stored };
            if (volume.Locate(final) != (restore ? Location.OriginalOnly : Location.VaultOnly))
                return Result(Outcome.ReviewRequired, "İki konumu da kontrol edin.");
            journal.AppendAndFlush(final);
            if (Read(final.Id) != final || volume.Locate(final) !=
                (restore ? Location.OriginalOnly : Location.VaultOnly))
                return Result(Outcome.ReviewRequired, "Son kayıt doğrulanamadı. İki konumu da kontrol edin.");
            return restore ? Result(Outcome.Restored, "Geri alındı") : Result(Outcome.Stored, "Taşındı");
        }
        catch (Exception e) when (Unavailable(e))
        {
            return Result(Outcome.ReviewRequired, "Kayıt veya dosya doğrulanamadı. Otomatik tekrar yapılmadı.");
        }
    }
}
