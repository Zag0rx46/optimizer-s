using System.Security.Cryptography;
using System.Runtime.InteropServices;
using OptimizerS.Core;
using OptimizerS.Windows;
using static GuestRecovery;

public sealed class RecoveryTests
{
    // Intercept a journal boundary while leaving the NTFS operations and actual
    // journal unchanged. No callbacks are compiled into the desktop application.
    private sealed class JournalProbe(GuestRecovery workspace, Action<RecoveryRecord, bool> probe)
        : IRecoveryJournal
    {
        private readonly RecoveryJournal journal = new(workspace);
        public RecoveryRecord? Latest(Guid id) => journal.Latest(id);

        public void AppendAndFlush(RecoveryRecord record)
        {
            probe(record, false);
            journal.AppendAndFlush(record);
            probe(record, true);
        }
    }

    private static ApprovedBatch Approve(GuestRecovery workspace, params FileSnapshot[] files)
    {
        var consent = new Approval();
        return consent.Create(consent.Begin(workspace.Roots, files), files, true)!;
    }

    private static string Sample(GuestRecovery workspace, string name)
    {
        string path = Path.Combine(workspace.Inbox, name);
        using var stream = new FileStream(path, FileMode.CreateNew, FileAccess.Write);
        stream.Write(RandomNumberGenerator.GetBytes(256));
        return path;
    }

    [IsolatedFact]
    public async Task InterruptedJournalRetainsExactlyOneVerifiedCopyAtEveryBoundary()
    {
        foreach (var step in Enum.GetValues<RecoveryState>())
        foreach (bool afterFlush in new[] { false, true })
        {
            using var workspace = new GuestRecovery();
            var original = Sample(workspace, "proof.zip");
            var before = State(original);
            var journal = new JournalProbe(workspace, (record, flushed) =>
            {
                if (record.State == step && afterFlush == flushed)
                    throw new IOException("Simulated interruption");
            });
            var store = new RecoveryStore(workspace, journal);
            var item = Assert.Single((await store.MoveAsync(Approve(workspace, workspace.Snapshot("proof.zip")), default)).Items);
            if (step is RecoveryState.Restoring or RecoveryState.Restored)
            {
                Assert.Equal(Outcome.Stored, item.Outcome);
                item = await store.RestoreAsync(item.Id, true, default);
            }
            Assert.Equal(Outcome.ReviewRequired, item.Outcome);
            var reopened = new RecoveryStore(workspace, new RecoveryJournal(workspace));
            var expected = (step, afterFlush) switch
            {
                (RecoveryState.Stored, true) or (RecoveryState.Restoring, false) => Outcome.Stored,
                (RecoveryState.Restored, true) => Outcome.Restored,
                _ => Outcome.ReviewRequired
            };
            Assert.Equal(expected, reopened.Inspect(item.Id));
            if (expected == Outcome.ReviewRequired)
                Assert.Equal(expected, (await reopened.RestoreAsync(item.Id, true, default)).Outcome);
            bool inVault = step is RecoveryState.Stored or RecoveryState.Restoring;
            string held = workspace.VaultPath(item.Id);
            Assert.False(File.Exists(inVault ? original : held));
            Assert.Equal(before, State(inVault ? held : original));
        }
    }

    [IsolatedFact]
    public async Task EmptyStaleAndExpandedSelectionsCannotMoveFiles()
    {
        using var workspace = new GuestRecovery();
        string path = Sample(workspace, "selected.zip"), extra = Sample(workspace, "extra.zip");
        var original = State(path);
        var other = State(extra);
        var file = workspace.Snapshot("selected.zip");
        var consent = new Approval();
        var id = consent.Begin(workspace.Roots, [file]);
        Assert.Null(consent.Create(id, [], true));
        Assert.Null(consent.Create(id, [file, workspace.Snapshot("extra.zip")], true));
        var batch = consent.Create(id, [file], true)!;
        consent.Invalidate();
        var store = new RecoveryStore(workspace, new RecoveryJournal(workspace));
        Assert.Equal(Outcome.Skipped, Assert.Single((await store.MoveAsync(batch, default)).Items).Outcome);
        Assert.Equal(original, State(path));
        Assert.Equal(other, State(extra));
        Assert.Empty(Directory.EnumerateFileSystemEntries(workspace.Vault));
    }

    [IsolatedFact]
    public async Task CancelAfterFirstCommitLeavesSecondOriginalAndRejectsReplay()
    {
        using var workspace = new GuestRecovery();
        using var cancel = new CancellationTokenSource();
        string first = Sample(workspace, "first.zip"), second = Sample(workspace, "second.zip");
        var one = State(first);
        var two = State(second);
        var batch = Approve(workspace, workspace.Snapshot("first.zip"), workspace.Snapshot("second.zip"));
        var store = new RecoveryStore(workspace, new JournalProbe(workspace, (record, flushed) =>
        {
            if (flushed && record.State == RecoveryState.Stored) cancel.Cancel();
        }));
        var result = (await store.MoveAsync(batch, cancel.Token)).Items;
        Assert.Collection(result, x => Assert.Equal(Outcome.Stored, x.Outcome),
            x => Assert.Equal(Outcome.Cancelled, x.Outcome));
        Assert.All((await store.MoveAsync(batch, default)).Items, x => Assert.Equal(Outcome.Skipped, x.Outcome));
        Assert.False(File.Exists(first));
        Assert.Equal(one, State(workspace.VaultPath(result[0].Id)));
        Assert.Equal(two, State(second));
    }

    [IsolatedFact]
    public async Task TargetCreatedAfterPreparationIsNeverOverwritten()
    {
        using var workspace = new GuestRecovery();
        string original = Sample(workspace, "proof.zip");
        var before = State(original);
        (string, string, string)? other = null;
        var store = new RecoveryStore(workspace, new JournalProbe(workspace, (record, flushed) =>
        {
            if (!flushed || record.State != RecoveryState.Prepared) return;
            string target = workspace.VaultPath(record.Id);
            using (var stream = new FileStream(target, FileMode.CreateNew, FileAccess.Write))
                stream.Write("target"u8);
            other = State(target);
        }));
        var result = Assert.Single((await store.MoveAsync(Approve(workspace, workspace.Snapshot("proof.zip")), default)).Items);
        Assert.Equal(Outcome.ReviewRequired, result.Outcome);
        Assert.NotNull(other);
        Assert.Equal(other.Value, State(workspace.VaultPath(result.Id)));
        Assert.Equal(before, State(original));
    }

    [IsolatedFact]
    public void ParentCannotBeRenamedWhileDirectoryLeasesAreHeld()
    {
        using var workspace = new GuestRecovery();
        var original = Sample(workspace, "proof.zip");
        var before = State(original);
        foreach (var dir in new[] { workspace.Inbox, workspace.Vault })
        {
            var error = Record.Exception(() => Directory.Move(dir, Path.Combine(workspace.Base, "swapped")));
            Assert.NotNull(error);
            Assert.True(error is IOException or UnauthorizedAccessException, error.GetType().Name);
            Assert.True(error.HResult is unchecked((int)0x80070020) or unchecked((int)0x80070005),
                $"Directory rename HRESULT {error.HResult:X8}");
        }
        Assert.Equal(workspace.Roots, workspace.ReadRoots());
        Assert.Equal(before, State(original));
    }

    [IsolatedFact]
    public async Task AdditionalHardLinkAfterApprovalBlocksMove()
    {
        using var workspace = new GuestRecovery();
        string original = Sample(workspace, "shared.zip");
        var before = State(original);
        var batch = Approve(workspace, workspace.Snapshot("shared.zip"));
        string alias = Path.Combine(workspace.Base, "second-name.zip");
        Assert.True(CreateHardLinkW(alias, original, 0));
        var store = new RecoveryStore(workspace, new RecoveryJournal(workspace));
        var result = Assert.Single((await store.MoveAsync(batch, default)).Items);
        Assert.NotEqual(Outcome.Stored, result.Outcome);
        Assert.Throws<IOException>(() => workspace.Snapshot("shared.zip"));
        Assert.Equal(before, State(original));
        Assert.Equal(before, State(alias));
        Assert.Empty(Directory.EnumerateFileSystemEntries(workspace.Vault));
    }

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, ExactSpelling = true)]
    private static extern bool CreateHardLinkW(string link, string existing, nint security);

    [IsolatedFact]
    public void PinnedJournalRejectsInterleavedWriterAndRename()
    {
        using var workspace = new GuestRecovery();
        string file = Sample(workspace, "proof.zip");
        var before = State(file);
        var record = new RecoveryRecord(Guid.NewGuid(), workspace.Roots,
            workspace.Snapshot("proof.zip"), RecoveryState.Prepared);
        var journal = new RecoveryJournal(workspace);
        journal.AppendAndFlush(record);
        string path = Path.Combine(workspace.Vault, $"{record.Id:N}.0.json");
        using (journal.Protect(record))
        {
            Assert.ThrowsAny<IOException>(() => { using var stream = File.Open(path, FileMode.Open, FileAccess.Write, FileShare.ReadWrite); });
            Assert.ThrowsAny<IOException>(() => File.Move(path, path + ".other"));
        }
        Assert.Equal(before, State(file));
        Assert.Equal(record, journal.Latest(record.Id));
    }

    [IsolatedFact]
    public void RenameRejectsMissingOrChangedLastRecord()
    {
        using var workspace = new GuestRecovery();
        string original = Sample(workspace, "proof.zip");
        var before = State(original);
        var item = new RecoveryRecord(Guid.NewGuid(), workspace.Roots,
            workspace.Snapshot("proof.zip"), RecoveryState.Prepared);
        using (var lease = workspace.Bind(item, false))
        {
            Assert.NotNull(lease);
            Assert.ThrowsAny<IOException>(() => lease.RenameWithoutReplace(() => true));
            var journal = new RecoveryJournal(workspace);
            journal.AppendAndFlush(item with { File = item.File with { Changed = 1 } });
            Assert.ThrowsAny<IOException>(() => lease.RenameWithoutReplace(() => true));
        }
        Assert.Equal(before, State(original));
        Assert.False(File.Exists(workspace.VaultPath(item.Id)));
    }

    [IsolatedFact]
    public void BoundRenameMatchesJournalAfterClosingHandle()
    {
        using var workspace = new GuestRecovery();
        const string name = "verified.zip";
        var original = Path.Combine(workspace.Inbox, name);
        File.WriteAllText(original, "synthetic");
        var initial = State(original);
        var record = new RecoveryRecord(Guid.NewGuid(), workspace.Roots,
            workspace.Snapshot(name), RecoveryState.Prepared);
        var journal = new RecoveryJournal(workspace);
        FileSnapshot moved;
        using (var lease = workspace.Bind(record, false))
        {
            Assert.NotNull(lease);
            Assert.True(lease.Matches(), "initial match");
            journal.AppendAndFlush(record);
            Assert.True(lease.Matches(), "second match");
            moved = lease.RenameWithoutReplace(() => true);
        }
        Assert.Equal(record.File, moved with { Changed = record.File.Changed });
        var stored = record with { File = moved, State = RecoveryState.Stored };
        Assert.Equal(Location.VaultOnly, workspace.Locate(stored));
        journal.AppendAndFlush(stored);
        Assert.Equal(stored, journal.Latest(record.Id));
        Assert.Equal(initial, State(workspace.VaultPath(record.Id)));
    }

    [IsolatedFact]
    public async Task PreserveOriginalAndControlAcrossRestoreAndJournalRestart()
    {
        using var workspace = new GuestRecovery();
        string original = Path.Combine(workspace.Inbox, "örnek.zip");
        File.WriteAllText(original, "guest-only");
        var initial = State(original);
        var file = workspace.Snapshot("örnek.zip");
        var consent = new Approval();
        var approved = consent.Create(consent.Begin(workspace.Roots, [file]), [file], true)!;
        var store = new RecoveryStore(workspace, new RecoveryJournal(workspace));
        var moved = Assert.Single((await store.MoveAsync(approved, default)).Items);
        Assert.Equal(Outcome.Stored, moved.Outcome);
        Assert.False(File.Exists(original));
        var restarted = new RecoveryStore(workspace, new RecoveryJournal(workspace));
        Assert.Equal(Outcome.Stored, restarted.Inspect(moved.Id));
        Assert.Equal(Outcome.Restored, (await restarted.RestoreAsync(moved.Id, true, default)).Outcome);
        Assert.Equal(initial, State(original));
        Assert.Equal(Outcome.Restored, restarted.Inspect(moved.Id));
    }

    [IsolatedFact]
    public async Task RefuseChangedAndLockedSourcesAndNeverOverwrite()
    {
        using var workspace = new GuestRecovery();
        string path = Path.Combine(workspace.Inbox, "file.zip");
        File.WriteAllText(path, "older");
        var consent = new Approval();
        ApprovedBatch Select()
        {
            var file = workspace.Snapshot("file.zip");
            return consent.Create(consent.Begin(workspace.Roots, [file]), [file], true)!;
        }
        var db = new RecoveryStore(workspace, new RecoveryJournal(workspace));
        var outdated = Select();
        File.WriteAllText(path, "new data");
        Assert.NotEqual(Outcome.Stored, Assert.Single((await db.MoveAsync(outdated, default)).Items).Outcome);
        var locked = Select();
        using (File.Open(path, FileMode.Open, FileAccess.Read, FileShare.None))
            Assert.NotEqual(Outcome.Stored, Assert.Single((await db.MoveAsync(locked, default)).Items).Outcome);
        var moved = Assert.Single((await db.MoveAsync(Select(), default)).Items);
        Assert.Equal(Outcome.Stored, moved.Outcome);
        File.WriteAllText(path, "new owner");
        var before = State(path);
        Assert.NotEqual(Outcome.Restored, (await db.RestoreAsync(moved.Id, true, default)).Outcome);
        Assert.Equal(before, State(path));
        Assert.Equal("new data", File.ReadAllText(workspace.VaultPath(moved.Id)));
    }

    [IsolatedFact]
    public async Task RestartFindsOrphansAndUnknownEntriesWithoutReplay()
    {
        using var workspace = new GuestRecovery();
        Sample(workspace, "proof.zip");
        var db = new RecoveryStore(workspace, new RecoveryJournal(workspace));
        var moved = Assert.Single((await db.MoveAsync(Approve(workspace, workspace.Snapshot("proof.zip")), default)).Items);
        Assert.Equal(Outcome.Stored, moved.Outcome);
        var before = State(workspace.VaultPath(moved.Id));
        var orphan = Guid.NewGuid();
        File.WriteAllText(workspace.VaultPath(orphan), "orphan");
        var original = State(workspace.VaultPath(orphan));
        File.WriteAllText(Path.Combine(workspace.Vault, "unrecognized"), "unrelated");
        var catalog = new RecoveryJournal(workspace).Scan(default);
        Assert.Equal(1, catalog.Unknown);
        Assert.Equal(2, catalog.Items.Count);
        Assert.Equal(Outcome.Stored, catalog.Items.Single(x => x.Id == moved.Id).Status);
        Assert.Equal(Outcome.ReviewRequired, catalog.Items.Single(x => x.Id == orphan).Status);
        Assert.Equal(before, State(workspace.VaultPath(moved.Id)));
        Assert.Equal(original, State(workspace.VaultPath(orphan)));
    }

    [IsolatedFact]
    public async Task JournalWithDuplicateFieldsIsNeverTrusted()
    {
        using var workspace = new GuestRecovery();
        Sample(workspace, "sample.zip");
        var db = new RecoveryStore(workspace, new RecoveryJournal(workspace));
        var result = Assert.Single((await db.MoveAsync(Approve(workspace, workspace.Snapshot("sample.zip")), default)).Items);
        Assert.Equal(Outcome.Stored, result.Outcome);
        string held = workspace.VaultPath(result.Id);
        var before = State(held);
        var path = Path.Combine(workspace.Vault, $"{result.Id:N}.1.json");
        string json = File.ReadAllText(path);
        File.WriteAllText(path, json.Insert(1, "\"State\":0,"));
        Assert.Equal(Outcome.ReviewRequired, db.Inspect(result.Id));
        Assert.Equal(Outcome.ReviewRequired, (await db.RestoreAsync(result.Id, true, default)).Outcome);
        Assert.Equal(before, State(held));
    }

    [IsolatedFact]
    public async Task TruncatedJournalBlocksRestoreEvenAfterRestart()
    {
        using var workspace = new GuestRecovery();
        var original = Path.Combine(workspace.Inbox, "sample.zip");
        File.WriteAllText(original, "synthetic");
        var file = workspace.Snapshot("sample.zip");
        var policy = new Approval();
        var approved = policy.Create(policy.Begin(workspace.Roots, [file]), [file], true)!;
        var db = new RecoveryStore(workspace, new RecoveryJournal(workspace));
        var moved = Assert.Single((await db.MoveAsync(approved, default)).Items);
        Assert.Equal(Outcome.Stored, moved.Outcome);
        var before = State(workspace.VaultPath(moved.Id));
        string record = Path.Combine(workspace.Vault, $"{moved.Id:N}.{(int)RecoveryState.Restoring}.json");
        // A crash during creation of the next state leaves a truncated record.
        using (var incomplete = File.Open(record, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            incomplete.WriteByte((byte)'{');
        var restarted = new RecoveryStore(workspace, new RecoveryJournal(workspace));
        Assert.Equal(Outcome.ReviewRequired, restarted.Inspect(moved.Id));
        Assert.Equal(Outcome.ReviewRequired, (await restarted.RestoreAsync(moved.Id, true, default)).Outcome);
        Assert.False(File.Exists(original));
        Assert.Equal(before, State(workspace.VaultPath(moved.Id)));
    }

}
