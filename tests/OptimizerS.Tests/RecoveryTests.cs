using OptimizerS.Core;
using static ApprovalTests;

public sealed class RecoveryTests
{
    private sealed class Volume : IRecoveryVolume, IRecoveryJournal
    {
        public readonly Dictionary<string, FileSnapshot> Original = new() { [A.Name] = A, [B.Name] = B };
        public readonly Dictionary<Guid, FileSnapshot> Vault = [];
        public readonly Dictionary<Guid, RecoveryRecord> Log = [];
        public int Renames;
        public bool ChangedRoot, Locked;
        public Action<RecoveryRecord>? BeforeFlush, AfterFlush;
        public Action? AfterRename;
        public Action? BeforeRename;

        public void AppendAndFlush(RecoveryRecord record)
        {
            BeforeFlush?.Invoke(record);
            Log[record.Id] = record;
            AfterFlush?.Invoke(record);
        }

        public RecoveryRecord? Latest(Guid id) => Log.GetValueOrDefault(id);
        public Location Locate(RecoveryRecord item)
        {
            var origin = Original.GetValueOrDefault(item.File.Name);
            var held = Vault.GetValueOrDefault(item.Id);
            if (ChangedRoot || Locked) return Location.Ambiguous;
            if (origin == item.File && held == null) return Location.OriginalOnly;
            if (held == item.File && origin == null) return Location.VaultOnly;
            return Location.Ambiguous;
        }
        public IBoundFile? Bind(RecoveryRecord item, bool restore) => new Bound(this, item, restore);
        sealed class Bound(Volume owner, RecoveryRecord item, bool restore) : IBoundFile
        {
            public bool Matches() => owner.Locate(item) == (restore ? Location.VaultOnly : Location.OriginalOnly);
            public FileSnapshot RenameWithoutReplace(Func<bool> current)
            {
                owner.BeforeRename?.Invoke();
                if (!Matches() || !current()) throw new IOException();
                if (restore) { owner.Original.Add(item.File.Name, item.File); owner.Vault.Remove(item.Id); }
                else { owner.Vault.Add(item.Id, item.File); owner.Original.Remove(item.File.Name); }
                owner.Renames++;
                owner.AfterRename?.Invoke();
                return item.File;
            }
            public void Dispose() { }
        }
    }

    private static ApprovedBatch Confirm(params FileSnapshot[] files)
    {
        var policy = new Approval();
        return policy.Create(policy.Begin(Roots, [A, B]), files, true)!;
    }

    [Fact]
    public async Task RestoreRequiresTheExactRecordThatWasReviewed()
    {
        var volume = new Volume();
        var store = new RecoveryStore(volume, volume);
        var saved = Assert.Single((await store.MoveAsync(Confirm(A), default)).Items);
        var record = volume.Log[saved.Id];
        volume.Log[saved.Id] = record with { File = A with { Name = "other.zip" } };
        volume.Vault[saved.Id] = volume.Log[saved.Id].File;
        Assert.Equal(Outcome.ReviewRequired, (await store.RestoreAsync(record, true, default)).Outcome);
        Assert.Equal(1, volume.Renames);
    }

    [Fact]
    public async Task CancelDuringLastIdentityCheckNeverRenames()
    {
        using var stop = new CancellationTokenSource();
        var volume = new Volume { BeforeRename = stop.Cancel };
        var store = new RecoveryStore(volume, volume);
        var result = Assert.Single((await store.MoveAsync(Confirm(A), stop.Token)).Items);
        Assert.Equal(0, volume.Renames);
        Assert.Equal(A, volume.Original[A.Name]);
        Assert.Equal(Outcome.ReviewRequired, result.Outcome);
    }

    [Fact]
    public async Task ExpiredRestoreAtCommitLeavesTheOnlyCopyHeld()
    {
        var volume = new Volume();
        var store = new RecoveryStore(volume, volume);
        var saved = Assert.Single((await store.MoveAsync(Confirm(A), default)).Items);
        bool valid = true;
        volume.BeforeRename = () => valid = false;
        var result = await store.RestoreAsync(volume.Log[saved.Id], true, default, () => valid);
        Assert.Equal(Outcome.ReviewRequired, result.Outcome);
        Assert.Equal(1, volume.Renames);
        Assert.Equal(A, volume.Vault[saved.Id]);
        Assert.False(volume.Original.ContainsKey(A.Name));
    }

    [Fact]
    public async Task IncompleteRecordStopsRestOfBatch()
    {
        var volume = new Volume();
        volume.BeforeFlush = r => { if (r.File == A && r.State == RecoveryState.Stored) throw new IOException(); };
        var rows = (await new RecoveryStore(volume, volume).MoveAsync(Confirm(A, B), default)).Items;
        Assert.Equal(Outcome.ReviewRequired, rows[0].Outcome);
        Assert.Equal(Outcome.Cancelled, rows[1].Outcome);
        Assert.Equal(B, volume.Original[B.Name]);
        Assert.Equal(1, volume.Renames);
    }

    [Fact]
    public async Task FinalJournalWriteCannotMaskAChangedDestination()
    {
        var volume = new Volume();
        volume.AfterFlush = r => { if (r.State == RecoveryState.Stored) volume.Original[A.Name] = B; };
        var rows = (await new RecoveryStore(volume, volume).MoveAsync(Confirm(A), default)).Items;
        Assert.Equal(Outcome.ReviewRequired, rows.Single().Outcome);
    }

    [Fact]
    public async Task MoveAndRestoreConsumeEachConsentOnce()
    {
        var volume = new Volume();
        var db = new RecoveryStore(volume, volume);
        var batch = Confirm(A);
        var moved = Assert.Single((await db.MoveAsync(batch, default)).Items);
        Assert.Equal(Outcome.Stored, moved.Outcome);
        Assert.Equal(B, Assert.Single(volume.Original).Value);
        Assert.Equal(Outcome.Stored, db.Inspect(moved.Id));
        await db.MoveAsync(batch, default);
        await db.RestoreAsync(moved.Id, false, default);
        Assert.Equal(1, volume.Renames);
        Assert.Equal(Outcome.Restored, (await db.RestoreAsync(moved.Id, true, default)).Outcome);
        await db.RestoreAsync(moved.Id, true, default);
        Assert.Equal(2, volume.Renames);
        Assert.Equal(A, volume.Original[A.Name]);
        Assert.Empty(volume.Vault);
    }

    [Fact]
    public async Task RejectStaleConsentImmediatelyAndMidBatch()
    {
        var volume = new Volume();
        var db = new RecoveryStore(volume, volume);
        var policy = new Approval();
        var stale = policy.Create(policy.Begin(Roots, [A]), [A], true)!;
        policy.Invalidate();
        await db.MoveAsync(stale, default);
        Assert.Empty(volume.Log);
        using var cancel = new CancellationTokenSource();
        volume.AfterRename = cancel.Cancel;
        var rows = (await db.MoveAsync(Confirm(A, B), cancel.Token)).Items;
        Assert.Equal(new[] { Outcome.Stored, Outcome.Cancelled }, rows.Select(x => x.Outcome));
        Assert.Equal(B, volume.Original[B.Name]);
    }

    [Fact]
    public async Task RefuseChangedFileDirectoryOrLockAtCommit()
    {
        foreach (var kind in new[] { "file", "root", "lock", "target" })
        {
            var volume = new Volume();
            volume.AfterFlush = r =>
            {
                if (kind == "file") volume.Original[A.Name] = A with { Changed = 13 };
                if (kind == "root") volume.ChangedRoot = true;
                if (kind == "lock") volume.Locked = true;
                if (kind == "target") volume.Vault[r.Id] = B;
            };
            var db = new RecoveryStore(volume, volume);
            var result = Assert.Single((await db.MoveAsync(Confirm(A), default)).Items);
            Assert.NotEqual(Outcome.Stored, result.Outcome);
            Assert.Equal(0, volume.Renames);
        }
    }

    [Fact]
    public async Task NeverReplaceNewOriginalOrTrustOtherJournalItem()
    {
        var volume = new Volume();
        var db = new RecoveryStore(volume, volume);
        var item = Assert.Single((await db.MoveAsync(Confirm(A), default)).Items);
        volume.Original.Add(A.Name, A with { Identity = "new" });
        await db.RestoreAsync(item.Id, true, default);
        Assert.Equal("new", volume.Original[A.Name].Identity);
        Assert.Equal(A, volume.Vault[item.Id]);
        Assert.Equal(Outcome.ReviewRequired, db.Inspect(item.Id));
        volume.Original.Remove(A.Name);
        volume.Log[item.Id] = volume.Log[item.Id] with { Id = Guid.NewGuid() };
        await db.RestoreAsync(item.Id, true, default);
        Assert.Equal(1, volume.Renames);
    }

    [Theory]
    [InlineData(RecoveryState.Prepared, 0)]
    [InlineData(RecoveryState.Stored, 1)]
    [InlineData(RecoveryState.Restoring, 1)]
    [InlineData(RecoveryState.Restored, 2)]
    public async Task CrashOrFullDiskNeverPromptsAutomaticReplay(RecoveryState failing, int renames)
    {
        var volume = new Volume();
        var db = new RecoveryStore(volume, volume);
        volume.BeforeFlush = r => { if (r.State == failing) throw new IOException(); };
        var item = Assert.Single((await db.MoveAsync(Confirm(A), default)).Items);
        if (failing is RecoveryState.Restoring or RecoveryState.Restored)
            item = await db.RestoreAsync(item.Id, true, default);
        Assert.Equal(Outcome.ReviewRequired, item.Outcome);
        var restarted = new RecoveryStore(volume, volume);
        var check = restarted.Inspect(item.Id);
        Assert.Equal(failing == RecoveryState.Restoring ? Outcome.Stored : Outcome.ReviewRequired, check);
        Assert.Equal(renames, volume.Renames);
        Assert.True(volume.Original.ContainsKey(A.Name) ^ volume.Vault.ContainsKey(item.Id));
    }

    [Fact]
    public async Task InterruptedRestoreNeverOverwritesOrReplays()
    {
        var volume = new Volume();
        var db = new RecoveryStore(volume, volume);
        var moved = Assert.Single((await db.MoveAsync(Confirm(A), default)).Items);
        using var stop = new CancellationTokenSource();
        volume.AfterFlush = row => { if (row.State == RecoveryState.Restoring) stop.Cancel(); };
        var interrupted = await db.RestoreAsync(moved.Id, true, stop.Token);
        Assert.Equal(Outcome.ReviewRequired, interrupted.Outcome);
        Assert.Equal(Outcome.ReviewRequired, new RecoveryStore(volume, volume).Inspect(moved.Id));
        await db.RestoreAsync(moved.Id, true, default);
        Assert.Equal(1, volume.Renames);
        Assert.Equal(A, volume.Vault[moved.Id]);
    }

    [Fact]
    public async Task CatalogIsReadOnlyAndDoesNotTrustOrphansOrDuplicateIds()
    {
        var volume = new Volume();
        var db = new RecoveryStore(volume, volume);
        var moved = Assert.Single((await db.MoveAsync(Confirm(A), default)).Items);
        var orphan = Guid.NewGuid();
        var entries = db.Catalog([moved.Id, orphan, moved.Id], default);
        Assert.Equal(2, entries.Count);
        Assert.Equal(A.Name, entries.Single(row => row.Id == moved.Id).Name);
        Assert.Equal(Outcome.Stored, entries.Single(row => row.Id == moved.Id).Status);
        Assert.Null(entries.Single(row => row.Id == orphan).Name);
        Assert.Equal(Outcome.ReviewRequired, entries.Single(row => row.Id == orphan).Status);
        volume.Original.Add(A.Name, B);
        Assert.Equal(Outcome.ReviewRequired, Assert.Single(db.Catalog([moved.Id], default)).Status);
        Assert.Throws<OperationCanceledException>(() => db.Catalog([moved.Id], new CancellationToken(true)));
        Assert.Equal(1, volume.Renames);
    }

    [Fact]
    public async Task LosingPreparedRecordStopsBeforeRename()
    {
        var volume = new Volume();
        volume.AfterFlush = record => volume.Log.Clear();
        var result = Assert.Single((await new RecoveryStore(volume, volume).MoveAsync(Confirm(A), default)).Items);
        Assert.Equal(Outcome.ReviewRequired, result.Outcome);
        Assert.Equal(0, volume.Renames);
        Assert.Equal(A, volume.Original[A.Name]);
    }

    [Fact]
    public async Task ChangedRestoringRecordLeavesOnlyTheHeldCopy()
    {
        var volume = new Volume();
        var db = new RecoveryStore(volume, volume);
        var moved = Assert.Single((await db.MoveAsync(Confirm(A), default)).Items);
        volume.AfterFlush = record => volume.Log[record.Id] = record with { File = B };
        var result = await db.RestoreAsync(moved.Id, true, default);
        Assert.Equal(Outcome.ReviewRequired, result.Outcome);
        Assert.Equal(1, volume.Renames);
        Assert.Equal(A, volume.Vault[moved.Id]);
    }

    [Fact]
    public async Task CannotReportSuccessWithoutDurableFinalRecord()
    {
        var volume = new Volume();
        volume.AfterFlush = record => { if (record.State == RecoveryState.Stored) volume.Log.Clear(); };
        var result = Assert.Single((await new RecoveryStore(volume, volume).MoveAsync(Confirm(A), default)).Items);
        Assert.Equal(Outcome.ReviewRequired, result.Outcome);
        Assert.Equal(A, volume.Vault[result.Id]);
    }

    [Fact]
    public async Task JournalUnavailableIsNotAnAlreadyCompletedRestore()
    {
        var volume = new Volume();
        var db = new RecoveryStore(volume, volume);
        var moved = Assert.Single((await db.MoveAsync(Confirm(A), default)).Items);
        volume.Log.Clear();
        var lost = await db.RestoreAsync(moved.Id, true, default);
        Assert.Equal(Outcome.ReviewRequired, lost.Outcome);
        Assert.Equal(1, volume.Renames);
    }
}
