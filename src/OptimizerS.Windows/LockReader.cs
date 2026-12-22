using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;
using OptimizerS.Core;

namespace OptimizerS.Windows;

internal static class LockReader
{
    // Only registered resources are queried. No restart, shutdown or elevation.
    internal static string[] Query(string root, Entry file, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        if (file.SkipReason != "Kilitli" || Inventory.BlockReason(file.Name, 0, 1) != null ||
            string.IsNullOrEmpty(file.Identity) || file.FullPath.Length >= 260 ||
            !Path.Combine(root, file.Name).Equals(file.FullPath, StringComparison.Ordinal)) return [];
        try
        {
            using var lease = new PathGuard.DirectoryLease(root);
            using var original = PathGuard.Metadata(file.FullPath);
            if (!Matches(PathGuard.Attributes(original)) || !StillLocked()) return [];
            var key = new StringBuilder(33);
            if (RmStartSession(out uint session, 0, key) != 0) return [];
            try
            {
                ct.ThrowIfCancellationRequested();
                if (RmRegisterResources(session, 1, [file.FullPath], 0, 0, 0, 0) != 0) return [];
                uint count = 64;
                var holders = new Holder[count];
                if (RmGetList(session, out _, ref count, holders, out _) != 0 || count > holders.Length)
                    return [];
                var names = new SortedSet<string>(StringComparer.CurrentCultureIgnoreCase);
                for (int i = 0; i < count; i++)
                {
                    ct.ThrowIfCancellationRequested();
                    var holder = holders[i];
                    try
                    {
                        using var process = Process.GetProcessById(holder.Pid);
                        long stamp = ((long)holder.High << 32) | holder.Low;
                        if (stamp <= 0 || process.StartTime.ToFileTime() != stamp) continue;
                        var name = process.ProcessName;
                        if (!process.HasExited && name.Length > 0 && !name.Any(c => char.IsControl(c) ||
                            char.GetUnicodeCategory(c) == System.Globalization.UnicodeCategory.Format)) names.Add(name);
                    }
                    catch (Exception e) when (e is ArgumentException or InvalidOperationException
                        or System.ComponentModel.Win32Exception or NotSupportedException) { }
                }
                ct.ThrowIfCancellationRequested();
                using var current = PathGuard.Metadata(file.FullPath);
                return StillLocked() && Matches(PathGuard.Attributes(current)) &&
                    Matches(PathGuard.Attributes(original)) ? names.ToArray() : [];
            }
            finally { RmEndSession(session); }
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or ArgumentException
            or ExternalException or DllNotFoundException or EntryPointNotFoundException) { return []; }

        bool Matches(PathGuard.Info info) => info.Identity == file.Identity && info.Size == file.Size &&
            info.Modified == file.Modified.ToFileTime() && Inventory.BlockReason(file.Name, info.Attributes, info.Links) == null;
        bool StillLocked()
        {
            try { using var readable = PathGuard.Open(file.FullPath, false); return false; }
            catch (PathGuard.SharingViolation) { return true; }
        }
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct Holder
    {
        public int Pid;
        public uint Low, High;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 256)] public string App;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 64)] public string Service;
        public uint Type, Status, Session, Restartable;
    }

    [DllImport("rstrtmgr.dll", CharSet = CharSet.Unicode, ExactSpelling = true)]
    private static extern int RmStartSession(out uint session, uint flags, StringBuilder key);
    [DllImport("rstrtmgr.dll", CharSet = CharSet.Unicode, ExactSpelling = true)]
    private static extern int RmRegisterResources(uint session, uint count, string[] files,
        uint apps, nint applications, uint services, nint serviceNames);
    [DllImport("rstrtmgr.dll")]
    private static extern int RmGetList(uint session, out uint needed, ref uint count,
        [Out] Holder[] holders, out uint reasons);
    [DllImport("rstrtmgr.dll")]
    private static extern int RmEndSession(uint session);
}
