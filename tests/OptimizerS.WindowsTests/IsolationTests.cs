using System.Diagnostics;
using System.Runtime.InteropServices;
using OptimizerS.Core;
using OptimizerS.Windows;

public sealed class IsolationTests
{
    [IsolatedFact]
    public async Task InsufficientSpaceLeavesOriginalBeforeJournalCreation()
    {
        var disk = new DriveInfo("S");
        Assert.Equal("OSLab64S", disk.VolumeLabel);
        Assert.Equal("NTFS", disk.DriveFormat);
        Assert.InRange(disk.TotalSize, 32L << 20, 64L << 20);
        using var guest = new GuestRecovery(GuestArea.SmallDisk);
        var path = Path.Combine(guest.Inbox, "original.zip");
        File.WriteAllText(path, "untouched");
        var before = GuestRecovery.State(path);
        var file = guest.Snapshot("original.zip");
        var consent = new Approval();
        var batch = consent.Create(consent.Begin(guest.Roots, [file]), [file], true)!;
        using var filler = new FileStream(Path.Combine(guest.Base, "reserve"), FileMode.CreateNew, FileAccess.Write);
        const int margin = 512 * 1024;
        long free = disk.AvailableFreeSpace;
        Assert.InRange(free, 2L << 20, 64L << 20);
        filler.SetLength(free - margin);
        filler.Flush(true);
        Assert.InRange(disk.AvailableFreeSpace, 0L, 1024L * 1024 - 1);
        var error = Assert.Throws<IOException>(() => filler.SetLength(disk.TotalSize + 4096));
        Assert.Equal(unchecked((int)0x80070070), error.HResult);
        var store = new RecoveryStore(guest, new RecoveryJournal(guest));
        var item = Assert.Single((await store.MoveAsync(batch, default)).Items);
        Assert.NotEqual(Outcome.Stored, item.Outcome);
        Assert.Equal(before, GuestRecovery.State(path));
        Assert.Empty(Directory.EnumerateFileSystemEntries(guest.Vault));
    }

    // A newly attached VHD may not have the cloud filter yet. Register a separate,
    // empty sibling before exercising local-only operations on that volume.
    internal static bool InitializeFilter(DriveInfo disk)
    {
        if (new IsolatedFactAttribute().Skip != null ||
            (disk.Name, disk.VolumeLabel) is not (@"R:\", "OSLab64") and not (@"S:\", "OSLab64S") ||
            disk.DriveFormat != "NTFS" || disk.TotalSize is < 33554432 or > 67108864)
            throw new IOException("Guest disk required");
        var marker = Directory.CreateDirectory(Path.Combine(disk.Name, $"TestCloud-{Guid.NewGuid():N}"));
        int status = Register(marker.FullName);
        Assert.True(status == 0, $"Registration HRESULT {status:X8}");
        Assert.Equal(VaultProblem.Cloud, Assert.Throws<VaultUnavailable>(() => GuestRecovery.RequireLocal(marker.FullName)).Problem);
        return true;
    }

    [IsolatedFact]
    public void JunctionInAnAncestorIsRejectedWithoutTouchingTarget()
    {
        using var guest = new GuestRecovery();
        string target = Directory.CreateDirectory(Path.Combine(guest.Base, "other")).FullName;
        string nested = Directory.CreateDirectory(Path.Combine(target, "nested")).FullName;
        string marker = Path.Combine(nested, "untouched");
        File.WriteAllText(marker, "control");
        var before = GuestRecovery.State(marker);
        // Only constant names, both relative to this run's private directory.
        using var create = Process.Start(new ProcessStartInfo(Path.Combine(Environment.SystemDirectory, "cmd.exe"),
            "/d /c mklink /J link other") { WorkingDirectory = guest.Base, UseShellExecute = false, CreateNoWindow = true })!;
        Assert.True(create.WaitForExit(5000));
        Assert.Equal(0, create.ExitCode);
        string link = Path.Combine(guest.Base, "link");
        Assert.True(File.GetAttributes(link).HasFlag(FileAttributes.ReparsePoint));
        Assert.Throws<IOException>(() => { using var lease = new PathGuard.DirectoryLease(Path.Combine(link, "nested")); });
        Assert.Equal(before, GuestRecovery.State(marker));
    }

    [IsolatedFact]
    public async Task SyncRegistrationOnDestinationAfterApprovalBlocksMove()
    {
        using var guest = new GuestRecovery();
        string path = Path.Combine(guest.Inbox, "test.zip");
        File.WriteAllText(path, "source");
        var before = GuestRecovery.State(path);
        var file = guest.Snapshot("test.zip");
        var consent = new Approval();
        var batch = consent.Create(consent.Begin(guest.Roots, [file]), [file], true)!;
        Assert.Equal(0, Register(guest.Vault));
        var result = Assert.Single((await new RecoveryStore(guest, new RecoveryJournal(guest))
            .MoveAsync(batch, default)).Items);
        Assert.NotEqual(Outcome.Stored, result.Outcome);
        Assert.Equal(before, GuestRecovery.State(path));
        Assert.Empty(Directory.EnumerateFileSystemEntries(guest.Vault));
    }

    [IsolatedFact]
    public async Task SyncRegistrationAfterApprovalBlocksMove()
    {
        using var guest = new GuestRecovery();
        string path = Path.Combine(guest.Inbox, "synthetic.zip");
        File.WriteAllText(path, "local");
        var before = GuestRecovery.State(path);
        var file = guest.Snapshot("synthetic.zip");
        var consent = new Approval();
        var batch = consent.Create(consent.Begin(guest.Roots, [file]), [file], true)!;
        int status = Register(guest.Inbox);
        Assert.True(status == 0, $"Registration HRESULT {status:X8}");
        var store = new RecoveryStore(guest, new RecoveryJournal(guest));
        var result = Assert.Single((await store.MoveAsync(batch, default)).Items);
        Assert.NotEqual(Outcome.Stored, result.Outcome);
        Assert.Equal(before, GuestRecovery.State(path));
        Assert.Empty(Directory.EnumerateFileSystemEntries(guest.Vault));
    }

    [IsolatedFact]
    public void CloudDirectoryIsRejectedEvenWhenAttributesAppearLocal()
    {
        using var guest = new GuestRecovery();
        string empty = Directory.CreateDirectory(Path.Combine(guest.Base, "cloud")).FullName;
        int status = Register(empty);
        Assert.True(status == 0, $"Registration HRESULT {status:X8}");
        Assert.Equal(VaultProblem.Cloud, Assert.Throws<VaultUnavailable>(() => GuestRecovery.RequireLocal(empty)).Problem);
    }

    internal static int Register(string path)
    {
        var registration = new Registration
        {
            Size = Marshal.SizeOf<Registration>(), Name = "Optimizer S isolated test",
            Version = "1.0.0", ProviderId = Guid.NewGuid(), RootLength = 16,
            RootIdentity = Marshal.AllocHGlobal(16)
        };
        try
        {
            Marshal.Copy(Guid.NewGuid().ToByteArray(), 0, registration.RootIdentity, 16);
            var policies = new Policies { Size = Marshal.SizeOf<Policies>(), Hydration = 2, Population = 3 };
            return CfRegisterSyncRoot(path, ref registration, ref policies, 0);
        }
        finally { Marshal.FreeHGlobal(registration.RootIdentity); }
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct Registration
    {
        public int Size;
        public string Name, Version;
        public nint RootIdentity;
        public int RootLength;
        public nint FileIdentity;
        public int FileLength;
        public Guid ProviderId;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct Policies { public int Size, Hydration, Population, InSync, HardLink, Placeholder; }

    [DllImport("cldapi.dll", CharSet = CharSet.Unicode, ExactSpelling = true)]
    private static extern int CfRegisterSyncRoot(string path, ref Registration registration, ref Policies policies, int flags);
}
