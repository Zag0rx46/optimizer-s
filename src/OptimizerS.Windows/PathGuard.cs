using Microsoft.Win32;
using Microsoft.Win32.SafeHandles;
using OptimizerS.Core;
using System.Runtime.InteropServices;
using System.Security.Principal;
using System.Text;

namespace OptimizerS.Windows;

internal static class PathGuard
{
    private static readonly Guid Downloads = new("374DE290-123F-4565-9164-39C4925E467B");
    private static readonly Guid Profile = new("5E6C858F-0E22-4760-9AFE-EA3317B67173");
    private static readonly Guid[] Personal =
    [
        new("B4BFCC3A-DB2C-424C-B029-7FE99A87C641"), new("FDD39AD0-238F-46AF-ADB4-6C85480369C7"),
        new("33E28130-4E1E-4676-835A-98395C3BC3BB"), new("4BD8D571-6D19-48D3-BE97-422220080E43"),
        new("18989B1D-99B5-455B-841C-AB7C74E4DDFC")
    ];

    public static string Resolve(Scope scope)
    {
        string profile = Known(Profile);
        string path = Path.TrimEndingDirectorySeparator(scope == Scope.Downloads ? Known(Downloads) : Path.GetTempPath());
        if (!Path.IsPathFullyQualified(path) || path.StartsWith('\\') || path.Length > 240)
            throw new IOException();
        var drive = new DriveInfo(path);
        bool fixedNtfs = drive.DriveType == DriveType.Fixed &&
            drive.DriveFormat.Equals("NTFS", StringComparison.OrdinalIgnoreCase);
        bool conflict = Personal.Select(Known).Any(p => Inventory.Overlap(p, path)) ||
            (scope == Scope.Temp && Inventory.Overlap(Known(Downloads), path));
        if (!Inventory.IsExpected(scope, profile, path, fixedNtfs, conflict, SyncRoots()))
            throw new IOException();
        return path;
    }

    internal static string ProfilePath => Known(Profile);
    internal static bool Conflicts(string vault) => Personal.Select(Known).Concat(SyncRoots())
        .Any(r => string.IsNullOrWhiteSpace(r) || Inventory.Overlap(r, vault));
    internal static IEnumerable<string> SyncRoots()
    {
        foreach (var key in new[] { "OneDrive", "OneDriveConsumer", "OneDriveCommercial" })
            if (Environment.GetEnvironmentVariable(key) is { Length: > 0 } value) yield return value;

        using var identity = WindowsIdentity.GetCurrent();
        string sid = identity.User?.Value ?? throw new IOException();
        using var manager = Registry.LocalMachine.OpenSubKey(
            @"SOFTWARE\Microsoft\Windows\CurrentVersion\Explorer\SyncRootManager");
        if (manager == null) yield break;
        foreach (string name in manager.GetSubKeyNames())
        {
            using var roots = manager.OpenSubKey(name + @"\UserSyncRoots");
            if (roots?.GetValue(sid) is string root) yield return root;
        }
    }

    private static string Known(Guid id)
    {
        int result = SHGetKnownFolderPath(ref id, 0x4000, 0, out var ptr); // DONT_VERIFY, never CREATE
        try
        {
            if (result != 0 || ptr == 0) throw new IOException();
            return Marshal.PtrToStringUni(ptr) ?? throw new IOException();
        }
        finally { Marshal.FreeCoTaskMem(ptr); }
    }

    // Hold each directory open without delete sharing during enumeration.
    internal sealed class DirectoryLease : IDisposable
    {
        private readonly List<SafeFileHandle> handles = [];
        public DirectoryLease(string path)
        {
            try
            {
                string current = Path.GetPathRoot(path) ?? throw new IOException();
                foreach (string part in path[current.Length..].Split('\\').Prepend(""))
                {
                    current = Path.Combine(current, part);
                    var handle = Open(current, directory: true, holdForTraversal: true);
                    handles.Add(handle);
                    var attrs = Attributes(handle).Attributes;
                    if ((attrs & (FileAttributes.Directory | Inventory.UnsafePath)) != FileAttributes.Directory)
                        throw new IOException();
                }
            }
            catch { Dispose(); throw; }
        }
        public void Dispose()
        {
            foreach (var handle in handles) handle.Dispose();
        }
    }

    internal static SafeFileHandle Open(string path, bool directory) => Open(path, directory, false);

    internal sealed class SharingViolation : IOException;
    internal static SafeFileHandle Metadata(string path) => Open(path, false, false, true);
    internal static SafeFileHandle ReadOnlyLease(string path) => Open(path, false, false, denyChanges: true);

    internal static SafeFileHandle Exclusive(string path) => Open(path, false, false, remove: true);

    private static SafeFileHandle Open(string path, bool directory, bool holdForTraversal, bool metadata = false,
        bool denyChanges = false, bool remove = false)
    {
        if (Inventory.IsDevice(Path.GetFileName(path))) throw new IOException();
        // OPEN_REPARSE_POINT | OPEN_NO_RECALL, plus BACKUP_SEMANTICS for a directory.
        // An attributes-only handle does not prevent renames. Include
        // FILE_LIST_DIRECTORY for leased ancestors, without FILE_SHARE_DELETE.
        uint access = metadata ? 0x80u : !directory ? 0x80000000u : holdForTraversal ? 0x81u : 0x80u;
        var file = CreateFileW(path, remove ? 0x80010000u : access, remove ? 0u : denyChanges ? 1u : directory ? 3u : 7u,
            0, 3, 0x00300000u | (directory ? 0x02000000u : 0u), 0);
        if (file.IsInvalid)
        {
            int error = Marshal.GetLastPInvokeError();
            file.Dispose();
            if (error == 32 && !directory && !metadata) throw new SharingViolation();
            throw new IOException();
        }
        try
        {
            var name = new StringBuilder(1024);
            uint length = GetFinalPathNameByHandleW(file, name, name.Capacity, 0);
            if (length == 0 || length >= name.Capacity ||
                !name.ToString().Equals(@"\\?\" + path, StringComparison.OrdinalIgnoreCase)) throw new IOException();
            return file;
        }
        catch { file.Dispose(); throw; }
    }

    internal static Info Attributes(SafeFileHandle file) =>
        GetFileInformationByHandle(file, out var info) ? info : throw new IOException();

    [StructLayout(LayoutKind.Sequential)]
    internal struct Info
    {
        internal FileAttributes Attributes;
        internal uint CreatedLow, CreatedHigh, AccessLow, AccessHigh, WriteLow, WriteHigh;
        internal uint Volume, SizeHigh, SizeLow, Links, IdHigh, IdLow;
        internal readonly long Size => ((long)SizeHigh << 32) | SizeLow;
        internal readonly long Modified => ((long)WriteHigh << 32) | WriteLow;
        internal readonly string Identity => $"{Volume:X8}-{IdHigh:X8}{IdLow:X8}";
    }

    [DllImport("shell32.dll")]
    private static extern int SHGetKnownFolderPath(ref Guid id, uint flags, nint token, out nint path);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, ExactSpelling = true, SetLastError = true)]
    private static extern SafeFileHandle CreateFileW(string name, uint access, uint share, nint security,
        uint mode, uint flags, nint template);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, ExactSpelling = true)]
    private static extern uint GetFinalPathNameByHandleW(SafeFileHandle file, StringBuilder path, int size, uint flags);
    [DllImport("kernel32.dll")]
    private static extern bool GetFileInformationByHandle(SafeFileHandle file, out Info info);
}
