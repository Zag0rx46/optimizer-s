using OptimizerS.Core;
using Microsoft.Win32.SafeHandles;
using System.Text.Json;

namespace OptimizerS.Windows;

internal sealed class RecoveryJournal(NtfsVault guest) : IRecoveryJournal
{
    private static readonly JsonSerializerOptions Strict = new()
    {
        AllowDuplicateProperties = false,
        UnmappedMemberHandling = System.Text.Json.Serialization.JsonUnmappedMemberHandling.Disallow,
        RespectRequiredConstructorParameters = true,
        MaxDepth = 8
    };

    internal (IReadOnlyList<RecoveryEntry> Items, int Unknown) Scan(CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        if (guest.ReadRoots() != guest.Roots) throw new IOException();
        var ids = new HashSet<Guid>();
        int unknown = 0;
        foreach (string path in Directory.EnumerateFileSystemEntries(guest.Vault))
        {
            ct.ThrowIfCancellationRequested();
            string leaf = Path.GetFileName(path);
            if (guest is ProfileVault && leaf == ProfileVault.Marker) continue;
            if (leaf.Length <= 32 || !Guid.TryParseExact(leaf.AsSpan(0, 32), "N", out var id) ||
                id == Guid.Empty || leaf[32..] is not (".held" or ".0.json" or ".1.json" or ".2.json" or ".3.json"))
            {
                unknown++;
                continue;
            }
            ids.Add(id);
        }
        return (new RecoveryStore(guest, this).Catalog(ids.Order(), ct), unknown);
    }

    private string RecordPath(Guid id, RecoveryState state) =>
        Path.Combine(guest.Vault, $"{id:N}.{(int)state}.json");

    // Pin every journal step before re-reading the chain. A concurrent change must
    // block the rename, even after the higher-level review has succeeded.
    internal IDisposable Protect(RecoveryRecord expected)
    {
        if (expected.State is not (RecoveryState.Prepared or RecoveryState.Restoring)) throw new IOException();
        var guard = new RecordHandles();
        try
        {
            for (int i = 0; i <= (int)expected.State; i++)
                guard.Files.Add(PathGuard.ReadOnlyLease(RecordPath(expected.Id, (RecoveryState)i)));
            if (Latest(expected.Id) != expected) throw new IOException();
            return guard;
        }
        catch { guard.Dispose(); throw; }
    }

    private sealed class RecordHandles : IDisposable
    {
        public readonly List<SafeFileHandle> Files = [];
        public void Dispose() { foreach (var handle in Files) handle.Dispose(); }
    }

    public void AppendAndFlush(RecoveryRecord record)
    {
        if (record.Id == Guid.Empty || record.Roots != guest.ReadRoots()) throw new InvalidDataException();
        ValidateNext(Latest(record.Id), record);
        // Leave headroom for the next journal entry and filesystem metadata.
        // Never abandon a terminal entry after the rename just because space is low.
        if (record.State is RecoveryState.Prepared or RecoveryState.Restoring &&
            new DriveInfo(guest.Vault).AvailableFreeSpace < 1024 * 1024)
            throw new IOException("Insufficient journal space");
        using var output = new FileStream(RecordPath(record.Id, record.State), FileMode.CreateNew,
            FileAccess.Write, FileShare.None, 4096, FileOptions.WriteThrough);
        JsonSerializer.Serialize(output, record);
        output.Flush(true);
    }

    public RecoveryRecord? Latest(Guid id)
    {
        RecoveryRecord? prior = null;
        foreach (var state in Enum.GetValues<RecoveryState>())
        {
            string path = RecordPath(id, state);
            try { _ = File.GetAttributes(path); }
            catch (FileNotFoundException) { continue; }
            using var handle = PathGuard.ReadOnlyLease(path);
            var meta = PathGuard.Attributes(handle);
            if (meta.Size > 16384 || Inventory.BlockReason(Path.GetFileName(path), meta.Attributes, meta.Links) != null)
                throw new InvalidDataException();
            using var input = new FileStream(handle, FileAccess.Read);
            RecoveryRecord next;
            try { next = JsonSerializer.Deserialize<RecoveryRecord>(input, Strict) ?? throw new InvalidDataException(); }
            catch (JsonException) { throw new InvalidDataException(); }
            if (next.File == null || next.Id != id || next.Roots != guest.ReadRoots() || next.State != state)
                throw new InvalidDataException();
            ValidateNext(prior, next);
            prior = next;
        }
        return prior;
    }

    private static void ValidateNext(RecoveryRecord? previous, RecoveryRecord next)
    {
        if (previous == null && next.State == RecoveryState.Prepared) return;
        if (previous == null || (int)next.State != (int)previous.State + 1 ||
            previous.Roots != next.Roots || previous.Id != next.Id ||
            (next.File with { Changed = previous.File.Changed }) != previous.File)
            throw new InvalidDataException();
    }
}
