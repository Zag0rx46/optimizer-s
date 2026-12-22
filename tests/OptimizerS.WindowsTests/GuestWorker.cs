using OptimizerS.Core;
using OptimizerS.Windows;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

// Entry point for the test DLL only. The caller supplies a run ID, never a path.
internal static class GuestWorker
{
    private const string Leaf = "worker.zip";
    private sealed record Evidence(Guid Item, string File, string Control);

    private static string Stamp(string path)
    {
        var (id, hash, acl) = GuestRecovery.State(path);
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes($"{id}|{hash}|{acl}")));
    }

    private sealed class Checkpoint(GuestRecovery guest, bool interrupt, Evidence initial) : IRecoveryJournal
    {
        private readonly RecoveryJournal journal = new(guest);
        public RecoveryRecord? Latest(Guid id) => journal.Latest(id);
        public void AppendAndFlush(RecoveryRecord record)
        {
            // The rename has completed but the terminal entry has not been written.
            if (record.State == RecoveryState.Stored && interrupt) Environment.Exit(73);
            journal.AppendAndFlush(record);
            if (record.State != RecoveryState.Prepared) return;
            using var output = new FileStream(Path.Combine(guest.Base, "evidence.json"),
                FileMode.CreateNew, FileAccess.Write, FileShare.None);
            JsonSerializer.Serialize(output, initial with { Item = record.Id });
            output.Flush(true);
        }
    }

    public static async Task<int> Main(string[] args)
    {
        if (args is ["profile-in" or "profile-out", var ticket] && Guid.TryParseExact(ticket, "N", out var id)
            && id != Guid.Empty && new IsolatedFactAttribute().Skip == null)
            return await CheckInstalledProfile(id, args[0] == "profile-out");
        if (args is ["profile" or "profile-ui" or "profile-delete"] && new IsolatedFactAttribute().Skip == null)
            return await KnownProfileProof.Run(args[0] != "profile",args[0] == "profile-delete");
        if (args is ["measure"] && new IsolatedFactAttribute().Skip == null)
            return GuestMeasurement.Run();
        if (new IsolatedFactAttribute().Skip != null ||
            args is not [("store" or "restore" or "interrupt" or "inspect" or "package-in" or "package-out"), var token] ||
            !Guid.TryParseExact(token, "N", out var run) || run == Guid.Empty) return 90;
        bool reopen = args[0] is "restore" or "inspect" or "package-out";
        using var guest = new GuestRecovery(GuestArea.Recovery, run, reopen);
        if (args[0] is "package-in" or "package-out")
            return await CheckPackage(guest, reopen);
        string path = Path.Combine(guest.Inbox, Leaf);
        string control = Path.Combine(guest.Base, "outside");
        if (!reopen)
        {
            using (var stream = new FileStream(path, FileMode.CreateNew, FileAccess.Write))
            {
                stream.Write(RandomNumberGenerator.GetBytes(4096));
                stream.Flush(true);
            }
            var evidence = new Evidence(Guid.Empty, Stamp(path), Stamp(control));
            var file = guest.Snapshot(Leaf);
            var consent = new Approval();
            var batch = consent.Create(consent.Begin(guest.Roots, [file]), [file], true)!;
            var store = new RecoveryStore(guest, new Checkpoint(guest, args[0] == "interrupt", evidence));
            var item = Assert.Single((await store.MoveAsync(batch, default)).Items);
            Assert.Equal(Outcome.Stored, item.Outcome);
            Assert.Equal(evidence.File, Stamp(guest.VaultPath(item.Id)));
            return 41;
        }

        using var handle = PathGuard.Open(Path.Combine(guest.Base, "evidence.json"), false);
        var meta = PathGuard.Attributes(handle);
        if (meta.Size > 1024 || meta.Links != 1 || (meta.Attributes & Inventory.UnsafePath) != 0) return 91;
        using var input = new FileStream(handle, FileAccess.Read);
        var expected = JsonSerializer.Deserialize<Evidence>(input)!;
        var journal = new RecoveryJournal(guest);
        var catalog = journal.Scan(default);
        Assert.Equal(0, catalog.Unknown);
        var discovered = Assert.Single(catalog.Items);
        Assert.Equal(expected.Item, discovered.Id);
        Assert.Equal(args[0] == "inspect" ? Outcome.ReviewRequired : Outcome.Stored, discovered.Status);
        var entry = journal.Latest(discovered.Id)!;
        Assert.Equal(Leaf, entry.File.Name);
        Assert.Equal(guest.Roots, entry.Roots);
        Assert.Equal(expected.Control, Stamp(control));
        var restarted = new RecoveryStore(guest, journal);
        string held = guest.VaultPath(expected.Item);
        Assert.Equal(expected.File, Stamp(held));
        Assert.False(File.Exists(path));
        if (args[0] == "inspect")
        {
            Assert.Equal(RecoveryState.Prepared, entry.State);
            Assert.Equal(Outcome.ReviewRequired, restarted.Inspect(expected.Item));
            Assert.Equal(Outcome.ReviewRequired, (await restarted.RestoreAsync(expected.Item, true, default)).Outcome);
            Assert.Equal(expected.File, Stamp(held));
            Assert.False(File.Exists(path));
            return 43;
        }
        Assert.Equal(Outcome.Stored, restarted.Inspect(expected.Item));
        Assert.Equal(Outcome.Restored, (await restarted.RestoreAsync(expected.Item, true, default)).Outcome);
        Assert.Equal(expected.File, Stamp(path));
        Assert.False(File.Exists(held));
        Assert.Equal(expected.Control, Stamp(control));
        return 42;
    }

    private static async Task<int> CheckInstalledProfile(Guid ticket, bool reopen)
    {
        if (!KnownProfileProof.IsDedicated()) return 201;
        string profile = PathGuard.ProfilePath;
        string inbox = PathGuard.Resolve(Scope.Downloads);
        string vault = Path.Combine(profile, ProfileVault.Folder);
        string control = Path.Combine(profile, ticket.ToString("N") + ".control");
        string proof = Path.Combine(profile, ticket.ToString("N") + ".evidence");
        string leaf = ticket.ToString("N") + ".zip";
        string path = Path.Combine(inbox, leaf);
        string program = Path.Combine(profile, "AppData", "Local", "OptimizerS-1.0.0-rc.1");
        if (Directory.Exists(program) == reopen || inbox != Path.Combine(profile, "Downloads")) return 202;
        var machine = new Machine();
        using var parents = new PathGuard.DirectoryLease(inbox);
        if (!reopen)
        {
            if (Directory.Exists(vault) || Directory.EnumerateFileSystemEntries(inbox).Any()) return 203;
            Assert.Equal(0, IsolationTests.Register(Directory.CreateDirectory(Path.Combine(profile, "Cloud-" + ticket.ToString("N"))).FullName));
            foreach (var file in new[] { path, control })
            {
                using var stream = new FileStream(file, FileMode.CreateNew, FileAccess.Write);
                stream.Write(RandomNumberGenerator.GetBytes(4096));
                stream.Flush(true);
            }
            var data = new Evidence(Guid.Empty, Stamp(path), Stamp(control));
            var selection = new List<Entry>();
            await foreach (var row in machine.Files(Scope.Downloads, default))
                if (row.FullPath == path) selection.Add(row);
            using var session = machine.OpenVault(true);
            Assert.True(session.Review([Assert.Single(selection)]));
            var item = Assert.Single((await session.Move(true, default))!.Items);
            Assert.Equal(Outcome.Stored, item.Outcome);
            Assert.Equal(data.File, Stamp(Path.Combine(vault, $"{item.Id:N}.held")));
            Assert.Equal(data.Control, Stamp(control));
            using var output = new FileStream(proof, FileMode.CreateNew, FileAccess.Write);
            JsonSerializer.Serialize(output, data with { Item = item.Id });
            output.Flush(true);
            return 61;
        }
        using var input = PathGuard.ReadOnlyLease(proof);
        var meta = PathGuard.Attributes(input);
        if (meta.Size > 1024 || meta.Links != 1 || (meta.Attributes & Inventory.UnsafePath) != 0) return 204;
        using var records = new FileStream(input, FileAccess.Read);
        var expected = JsonSerializer.Deserialize<Evidence>(records)!;
        Assert.Equal(expected.Control, Stamp(control));
        using var reopened = machine.OpenVault(false);
        var saved = Assert.Single(reopened.List(default));
        Assert.Equal(expected.Item, saved.Id);
        Assert.Equal(expected.File, Stamp(Path.Combine(vault, $"{saved.Id:N}.held")));
        Assert.Equal(Outcome.Restored, (await reopened.Restore(saved, true, default))!.Outcome);
        Assert.Equal(expected.File, Stamp(path));
        Assert.Equal(expected.Control, Stamp(control));
        return 62;
    }

    private static async Task<int> CheckPackage(GuestRecovery guest, bool reopen)
    {
        string profile = Path.Combine(guest.Base, "profile");
        string downloads = Path.Combine(profile, "Downloads");
        string source = Path.Combine(downloads, Leaf);
        string marker = Path.Combine(guest.Base, "outside");
        string proof = Path.Combine(guest.Base, "package.json");
        if (!reopen)
        {
            Directory.CreateDirectory(downloads);
            using var stream = new FileStream(source, FileMode.CreateNew, FileAccess.Write);
            stream.Write(RandomNumberGenerator.GetBytes(2048));
        }
        using var session = new SampleVault(profile, downloads, !reopen);
        var journal = new RecoveryJournal(session);
        var db = new RecoveryStore(session, journal);
        if (!reopen)
        {
            var before = new Evidence(Guid.Empty, Stamp(source), Stamp(marker));
            var file = session.Snapshot(Leaf);
            var consent = new Approval();
            var batch = consent.Create(consent.Begin(session.Roots, [file]), [file], true)!;
            var item = Assert.Single((await db.MoveAsync(batch, default)).Items);
            Assert.Equal(Outcome.Stored, item.Outcome);
            Assert.Equal(before.File, Stamp(session.VaultPath(item.Id)));
            using var output = new FileStream(proof, FileMode.CreateNew, FileAccess.Write);
            JsonSerializer.Serialize(output, before with { Item = item.Id });
            output.Flush(true);
            return 61;
        }
        using var input = PathGuard.Open(proof, false);
        var info = PathGuard.Attributes(input);
        if (info.Size > 1024 || info.Links != 1 || (info.Attributes & Inventory.UnsafePath) != 0) return 91;
        using var fileStream = new FileStream(input, FileAccess.Read);
        var expected = JsonSerializer.Deserialize<Evidence>(fileStream)!;
        var saved = Assert.Single(journal.Scan(default).Items);
        Assert.Equal(Outcome.Stored, saved.Status);
        Assert.Equal(expected.Item, saved.Id);
        Assert.Equal(expected.File, Stamp(session.VaultPath(saved.Id)));
        Assert.Equal(expected.Control, Stamp(marker));
        Assert.Equal(Outcome.Restored, (await db.RestoreAsync(journal.Latest(saved.Id)!, true, default)).Outcome);
        Assert.Equal(expected.File, Stamp(source));
        Assert.Equal(expected.Control, Stamp(marker));
        return 62;
    }
}
