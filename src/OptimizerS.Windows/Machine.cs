using System.Runtime.InteropServices;
using OptimizerS.Core;

namespace OptimizerS.Windows;

public sealed record Capacity(string Drive, long? Free, long? Disk, long? Available, long? Physical);

public interface IMachine
{
    Capacity Capacity();
    IAsyncEnumerable<Entry> Files(Scope scope, CancellationToken ct);
    IReadOnlyList<Sample> Processes(CancellationToken ct);
    IReadOnlyList<StartupEntry> Startup();
    string? StartupPublisher(string image);
    string[] LockOwners(Scope scope, Entry file, CancellationToken ct);
    IReadOnlyList<ServiceRow> Services();
    ServiceDetails Details(string name);
    WindowStatus InspectWindow(ProcessKey key);
    bool Settings(SettingsPage page);
    bool Reveal(Entry entry);
    IVaultSession OpenVault(bool initialize);
}

public sealed class Machine : IMachine
{
    [DllImport("kernel32.dll")]
    private static extern bool GetSystemTimes(out long idle, out long kernel, out long user);
    public static async Task<double?> CpuSample()
    {
        if (!GetSystemTimes(out var oldIdle, out var oldKernel, out var oldUser)) return null;
        await Task.Delay(450).ConfigureAwait(false);
        if (!GetSystemTimes(out var idle, out var kernel, out var user)) return null;
        long total = kernel-oldKernel + user-oldUser;
        long free = idle-oldIdle;
        return total > 0 && free >= 0 && free <= total ? 100d*(total-free)/total : null;
    }

    public IVaultSession OpenVault(bool initialize) => new VaultSession(ProfileVault.Open(initialize));

    public Capacity Capacity()
    {
        string drive = Path.GetPathRoot(Environment.SystemDirectory) ?? "";
        long? free = null, total = null;
        try
        {
            var disk = new DriveInfo(drive);
            free = disk.AvailableFreeSpace;
            total = disk.TotalSize;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or ArgumentException) { }
        var memory = new Memory { Length = Marshal.SizeOf<Memory>() };
        bool ok = GlobalMemoryStatusEx(ref memory);
        return new(drive.TrimEnd('\\'), free, total, ok ? memory.Available : null, ok ? memory.Physical : null);
    }

    public IAsyncEnumerable<Entry> Files(Scope scope, CancellationToken ct) => new FolderInventory().ReadAsync(scope, ct);
    public IReadOnlyList<Sample> Processes(CancellationToken ct) => new ProcessReader().Snapshot(ct);
    public IReadOnlyList<StartupEntry> Startup() => new StartupReader().Read();
    public string? StartupPublisher(string image) =>
        image.Contains('"') ? null : Publisher.Verify($"\"{image}\"");
    public string[] LockOwners(Scope scope, Entry file, CancellationToken ct) =>
        LockReader.Query(PathGuard.Resolve(scope), file, ct);
    public IReadOnlyList<ServiceRow> Services() => new ServiceReader().Read();
    public ServiceDetails Details(string name) => new ServiceReader().ReadDetails(name);
    public WindowStatus InspectWindow(ProcessKey key) => WindowInspection.Read(key);
    public bool Settings(SettingsPage page) => SettingsLauncher.Open(page);

    // Pass only an item identifier to the shell. Do not execute a path or parse command arguments.
    public bool Reveal(Entry entry)
    {
        try
        {
            string root = PathGuard.Resolve(Scope.Downloads);
            if (entry.SkipReason != null || Inventory.BlockReason(entry.Name, 0, 1) != null ||
                !Path.Combine(root, entry.Name).Equals(entry.FullPath, StringComparison.OrdinalIgnoreCase)) return false;
            using var lease = new PathGuard.DirectoryLease(root);
            if ((File.GetAttributes(entry.FullPath) & Inventory.UnsafePath) != 0) return false;
            using var handle = PathGuard.Open(entry.FullPath, false);
            var info = PathGuard.Attributes(handle);
            if (entry.Identity != info.Identity || Inventory.BlockReason(entry.Name, info.Attributes, info.Links) != null ||
                info.Size != entry.Size || info.Modified != entry.Modified.ToFileTime()) return false;
            nint pidl = ILCreateFromPathW(entry.FullPath);
            if (pidl == 0) return false;
            try { return SHOpenFolderAndSelectItems(pidl, 0, 0, 0) == 0; }
            finally { Marshal.FreeCoTaskMem(pidl); }
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or ArgumentException
            or System.Security.SecurityException) { return false; }
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct Memory
    {
        public int Length, Load;
        public long Physical, Available, TotalPage, FreePage, Virtual, FreeVirtual, Extended;
    }
    [DllImport("kernel32.dll")] private static extern bool GlobalMemoryStatusEx(ref Memory memory);
    [DllImport("shell32.dll", CharSet = CharSet.Unicode, ExactSpelling = true)]
    private static extern nint ILCreateFromPathW(string path);
    [DllImport("shell32.dll")] private static extern int SHOpenFolderAndSelectItems(nint pidl, uint count, nint items, uint flags);
}
