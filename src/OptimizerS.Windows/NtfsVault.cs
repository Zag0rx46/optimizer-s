using Microsoft.Win32.SafeHandles;
using OptimizerS.Core;
using System.Runtime.InteropServices;
using System.Text;

namespace OptimizerS.Windows;

// No absolute destination is passed to the rename operation.
internal abstract class NtfsVault : IRecoveryVolume, IDisposable
{
    public string Inbox { get; protected set; } = "";
    public string Vault { get; protected set; } = "";
    public RootPair Roots { get; private set; } = null!;
    private PathGuard.DirectoryLease? sourceLease, vaultLease;

    protected void Pin()
    {
        sourceLease = new(Inbox);
        try
        {
            vaultLease = new(Vault);
            Roots = ReadRoots();
        }
        catch { Release(); throw; }
    }
    private void Release() { vaultLease?.Dispose(); sourceLease?.Dispose(); }
    public virtual void Dispose() => Release();
    protected virtual void CheckLocation() { }
    internal RootPair ReadRoots()
    {
        CheckLocation();
        string a = Chain(Inbox), b = Chain(Vault);
        if (a[..8] != b[..8]) throw new IOException();
        RequireLocal(Inbox);
        RequireLocal(Vault);
        return new(a[..8], a, b);
    }

    internal static string Chain(string path)
    {
            List<string> chain = [];
            for (var dir = new DirectoryInfo(path); dir != null; dir = dir.Parent)
            {
                using var handle = PathGuard.Open(dir.FullName, true);
                var info = PathGuard.Attributes(handle);
                if ((info.Attributes & Inventory.UnsafePath) != 0) throw new IOException();
                chain.Add(info.Identity);
            }
            return string.Join("/", chain);
    }

    internal static void RequireLocal(string directory)
    {
        // Only an explicit ERROR_CLOUD_FILE_NOT_UNDER_SYNC_ROOT is accepted.
        const int notUnderSyncRoot = unchecked((int)0x80070186);
        int status = CfGetSyncRootInfoByPath(directory, 0, out _, sizeof(long), out _);
        if (status != notUnderSyncRoot) throw new VaultUnavailable(VaultProblem.Cloud);
    }

    [DllImport("cldapi.dll", CharSet = CharSet.Unicode, ExactSpelling = true)]
    private static extern int CfGetSyncRootInfoByPath(string path, int info, out long basic, int size, out int written);

    public string VaultPath(Guid id) => Path.Combine(Vault, id.ToString("N") + ".held");

    private string Original(string name)
    {
        if (Inventory.BlockReason(name, 0, 1) != null || name.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0)
            throw new IOException();
        return Path.Combine(Inbox, name);
    }

    public FileSnapshot Snapshot(string name)
    {
        using var file = PathGuard.Open(Original(name), false);
        return Stamp(file, name);
    }

    internal static FileSnapshot Stamp(SafeFileHandle file, string name)
    {
        var info = PathGuard.Attributes(file);
        if (!GetFileInformationByHandleEx(file, 0, out var times, Marshal.SizeOf<Basic>()) ||
            Inventory.BlockReason(name, info.Attributes, info.Links) != null ||
            (info.Attributes & (FileAttributes.Encrypted | FileAttributes.SparseFile)) != 0) throw new IOException();
        return new(name, info.Identity, info.Size, times.Created, times.Modified, times.Changed, info.Attributes, info.Links);
    }

    private static bool Absent(string path)
    {
        try { _ = File.GetAttributes(path); return false; }
        catch (FileNotFoundException) { return true; }
    }

    public Location Locate(RecoveryRecord item)
    {
        if (ReadRoots() != item.Roots) return Location.Ambiguous;
        string inbox = Original(item.File.Name), vault = VaultPath(item.Id);
        bool noInbox = Absent(inbox), noVault = Absent(vault);
        if (!noInbox && !noVault) return Location.Both;
        if (noInbox && noVault) return Location.Ambiguous;
        using var file = PathGuard.Open(noInbox ? vault : inbox, false);
        if (Stamp(file, item.File.Name) != item.File) return Location.Ambiguous;
        return noInbox ? Location.VaultOnly : Location.OriginalOnly;
    }

    public IBoundFile? Bind(RecoveryRecord item, bool restoring)
    {
        if (item.Id == Guid.Empty || item.Roots != Roots || ReadRoots() != Roots) return null;
        var original = Original(item.File.Name);
        var held = VaultPath(item.Id);
        return new Lease(this, item, restoring ? held : original, restoring ? original : held);
    }

    private sealed class Lease : IBoundFile
    {
        private readonly NtfsVault owner;
        private readonly RecoveryRecord item;
        private readonly string destination;
        private readonly SafeFileHandle file;

        public Lease(NtfsVault owner, RecoveryRecord item, string source, string destination)
        {
            this.owner = owner;
            this.item = item;
            this.destination = destination;
            // DELETE for rename, FILE_READ_ATTRIBUTES. No sharing, no following links.
            file = CreateFileW(source, 0x10080, 0, 0, 3, 0x00300000, 0);
            if (file.IsInvalid) { file.Dispose(); throw new IOException(); }
        }

        public bool Matches() => owner.ReadRoots() == item.Roots && Absent(destination) &&
            Stamp(file, item.File.Name) == item.File;

        public FileSnapshot RenameWithoutReplace(Func<bool> current)
        {
            if (!Environment.Is64BitProcess || !Matches()) throw new IOException();
            using var records = new RecoveryJournal(owner).Protect(item);
            // FILE_TRAVERSE | FILE_READ_ATTRIBUTES. The rename checks add-file permission.
            using var parent = CreateFileW(Path.GetDirectoryName(destination)!, 0xA0, 3, 0, 3, 0x02300000, 0);
            if (parent.IsInvalid) throw new IOException($"Destination directory: {Marshal.GetLastWin32Error()}");
            string expected = item.State == RecoveryState.Restoring ? item.Roots.Source : item.Roots.Vault;
            if (PathGuard.Attributes(parent).Identity != expected.Split('/')[0]) throw new IOException();
            // FILE_RENAME_INFORMATION on x64. Keep ReplaceIfExists false and resolve
            // a single leaf relative to the verified parent, never an absolute path.
            var bytes = Encoding.Unicode.GetBytes(Path.GetFileName(destination));
            var data = new byte[24 + bytes.Length];
            BitConverter.GetBytes(parent.DangerousGetHandle().ToInt64()).CopyTo(data, 8);
            BitConverter.GetBytes(bytes.Length).CopyTo(data, 16);
            bytes.CopyTo(data, 20);
            if (!Matches()) throw new IOException("Source or target changed.");
            const int fileRenameInformation = 10;
            if (!current()) throw new IOException("Approval expired or cancelled.");
            int status = NtSetInformationFile(file, out _, data, data.Length, fileRenameInformation);
            GC.KeepAlive(parent);
            if (status != 0) throw new IOException($"Rename NTSTATUS {status:X8}");
            return Stamp(file, item.File.Name);
        }
        public void Dispose() => file.Dispose();
    }


    [StructLayout(LayoutKind.Sequential)]
    private struct Basic { public long Created, Accessed, Modified, Changed; public uint Attributes; }
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, ExactSpelling = true, SetLastError = true)]
    private static extern SafeFileHandle CreateFileW(string path, uint access, uint share, nint sa,
        uint mode, uint flags, nint template);
    [DllImport("kernel32.dll")]
    private static extern bool GetFileInformationByHandleEx(SafeFileHandle file, int infoClass, out Basic data, int length);
    [StructLayout(LayoutKind.Sequential)]
    private struct IoStatusBlock { public nint Status, Information; }
    [DllImport("ntdll.dll", ExactSpelling = true)]
    private static extern int NtSetInformationFile(SafeFileHandle file, out IoStatusBlock result,
        [In] byte[] data, int length, int infoClass);
}
