using OptimizerS.Core;
using OptimizerS.Windows;

internal sealed class SampleVault(string profile, string inbox, bool initialize) : ProfileVault(profile, inbox, initialize)
{
    protected override void VerifyProfile(string expected)
    {
        if (new IsolatedFactAttribute().Skip != null || !expected.StartsWith(@"R:\OptimizerS-", StringComparison.Ordinal)
            || new DriveInfo(expected).VolumeLabel != "OSLab64") throw new IOException();
    }
}

public class ProfileVaultTests
{
    [IsolatedFact]
    public void VaultIdentityMustRemainPinnedWhileApprovalIsOpen()
    {
        using var guest = new GuestRecovery();
        string root = Directory.CreateDirectory(Path.Combine(guest.Base, "profile")).FullName;
        string inbox = Directory.CreateDirectory(Path.Combine(root, "Downloads")).FullName;
        using var volume = new SampleVault(root, inbox, true);
        string tag = Path.Combine(volume.Vault, ProfileVault.Marker);
        var before = GuestRecovery.State(tag);
        Assert.ThrowsAny<IOException>(() => { using var writer = File.Open(tag, FileMode.Open, FileAccess.Write, FileShare.ReadWrite); });
        Assert.ThrowsAny<IOException>(() => File.Move(tag, tag + ".other"));
        Assert.Equal(before, GuestRecovery.State(tag));
    }

    [IsolatedFact]
    public async Task ConflictAndUnknownJournalCannotBeRestored()
    {
        using var guest = new GuestRecovery();
        string root = Directory.CreateDirectory(Path.Combine(guest.Base, "profile")).FullName;
        string inbox = Directory.CreateDirectory(Path.Combine(root, "Downloads")).FullName;
        string file = Path.Combine(inbox, "doc.txt");
        File.WriteAllText(file, "test");
        var original = GuestRecovery.State(file);
        using var volume = new SampleVault(root, inbox, true);
        using var session = new VaultSession(volume);
        Assert.True(session.Review(FolderInventory.Enumerate(inbox, default).ToList()));
        var stored = Assert.Single((await session.Move(true, default))!.Items);
        Assert.Equal(Outcome.Stored, stored.Outcome);
        File.WriteAllText(file, "new");
        var other = GuestRecovery.State(file);
        var conflict = Assert.Single(session.List(default));
        Assert.False(conflict.Available);
        Assert.Contains("Aynı ad", conflict.State);
        Assert.Null(await session.Restore(conflict, true, default));
        Assert.Equal(other, GuestRecovery.State(file));
        Assert.Equal(original, GuestRecovery.State(volume.VaultPath(stored.Id)));
        File.WriteAllText(Path.Combine(volume.Vault, $"{stored.Id:N}.1.json"), "{");
        var broken = Assert.Single(session.List(default));
        Assert.False(broken.Available);
        Assert.Contains("Kayıt", broken.State);
        Assert.Equal(original, GuestRecovery.State(volume.VaultPath(stored.Id)));
    }

    [IsolatedFact]
    public async Task ReviewRejectsNewParentAndInvalidatedSelection()
    {
        using var guest = new GuestRecovery();
        string profile = Directory.CreateDirectory(Path.Combine(guest.Base, "p")).FullName;
        string inbox = Directory.CreateDirectory(Path.Combine(profile, "Downloads")).FullName;
        string source = Path.Combine(inbox, "test.txt");
        File.WriteAllText(source, "probe");
        var before = GuestRecovery.State(source);
        using var volume = new SampleVault(profile, inbox, true);
        using var session = new VaultSession(volume);
        var scan = Assert.Single(FolderInventory.Enumerate(inbox, default));
        Assert.False(session.Review([scan with { Parent = "other" }]));
        Assert.False(session.Review([scan with { Size = scan.Size + 1 }]));
        Assert.False(session.Review([scan with { Snapshot = null }]));
        Assert.True(session.Review([scan]));
        Assert.Null(await session.Move(false, default));
        Assert.Null(await session.Move(true, default));
        Assert.Equal(before, GuestRecovery.State(source));
        Assert.True(session.Review([scan]));
        var row = Assert.Single((await session.Move(true, default))!.Items);
        Assert.Equal(Outcome.Stored, row.Outcome);
        var saved = Assert.Single(session.List(default));
        Assert.Null(await session.Restore(saved, false, default));
        Assert.Null(await session.Restore(saved, true, default));
        saved = Assert.Single(session.List(default));
        Assert.Equal(Outcome.Restored, (await session.Restore(saved, true, default))!.Outcome);
        Assert.Equal(before, GuestRecovery.State(source));
    }

    [IsolatedFact]
    public void UnknownCloudStatusDoesNotCreateAnything()
    {
        string profile = PathGuard.ProfilePath;
        Assert.ThrowsAny<IOException>(() => NtfsVault.RequireLocal(profile));
        string vault = Path.Combine(profile, ProfileVault.Folder);
        Assert.False(Directory.Exists(vault));
        Assert.Equal(VaultProblem.Cloud, Assert.Throws<VaultUnavailable>(() => ProfileVault.Open(true)).Problem);
        Assert.False(Directory.Exists(vault));
    }

    [IsolatedFact]
    public async Task PrivateFolderSurvivesReopen()
    {
        using var guest = new GuestRecovery();
        string root = Directory.CreateDirectory(Path.Combine(guest.Base, "profile")).FullName;
        string inbox = Directory.CreateDirectory(Path.Combine(root, "Downloads")).FullName;
        Assert.ThrowsAny<IOException>(() => new SampleVault(root, inbox, false));
        Assert.False(Directory.Exists(Path.Combine(root, "Optimizer S Recovery")));
        string path = Path.Combine(inbox, "test.bin");
        File.WriteAllText(path, "probe");
        var before = GuestRecovery.State(path);
        Guid saved;
        using (var volume = new SampleVault(root, inbox, true))
        {
            var scan = Assert.Single(FolderInventory.Enumerate(inbox, default));
            var file = volume.Snapshot(scan.Name);
            Assert.Equal(file, scan.Snapshot);
            var policy = new Approval();
            var batch = policy.Create(policy.Begin(volume.Roots, [file]), [file], true)!;
            var item = Assert.Single((await new RecoveryStore(volume, new RecoveryJournal(volume))
                .MoveAsync(batch, default)).Items);
            Assert.Equal(Outcome.Stored, item.Outcome);
            saved = item.Id;
            Assert.Equal(before, GuestRecovery.State(volume.VaultPath(saved)));
        }
        using var reopened = new SampleVault(root, inbox, false);
        var journal = new RecoveryJournal(reopened);
        var listed = journal.Scan(default);
        Assert.Equal(0, listed.Unknown);
        Assert.Equal(Outcome.Stored, Assert.Single(listed.Items).Status);
        Assert.Equal(Outcome.Restored, (await new RecoveryStore(reopened, journal)
            .RestoreAsync(journal.Latest(saved)!, true, default)).Outcome);
        Assert.Equal(before, GuestRecovery.State(path));
    }

    [IsolatedFact]
    public void ExistingUnmarkedFolderIsNotAdopted()
    {
        using var guest = new GuestRecovery();
        string root = Directory.CreateDirectory(Path.Combine(guest.Base, "profile")).FullName;
        string inbox = Directory.CreateDirectory(Path.Combine(root, "Downloads")).FullName;
        var vault = Directory.CreateDirectory(Path.Combine(root, "Optimizer S Recovery")).FullName;
        Assert.ThrowsAny<IOException>(() => new SampleVault(root, inbox, true));
        Assert.Empty(Directory.EnumerateFileSystemEntries(vault));
    }
}
