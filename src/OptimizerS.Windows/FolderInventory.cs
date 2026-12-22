using System.IO.Enumeration;
using System.Runtime.CompilerServices;
using OptimizerS.Core;

[assembly: InternalsVisibleTo("OptimizerS.WindowsTests")]

namespace OptimizerS.Windows;

public sealed class FolderInventory
{
    public async IAsyncEnumerable<Entry> ReadAsync(Scope scope, [EnumeratorCancellation] CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        await Task.Yield();
        foreach (var item in Enumerate(PathGuard.Resolve(scope), ct))
            yield return item;
    }

    internal static IEnumerable<Entry> Enumerate(string root, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        using var lease = new PathGuard.DirectoryLease(root);
        string chain = NtfsVault.Chain(root);
        var items = new FileSystemEnumerable<(string Name, FileAttributes Attributes, long Size, long Time)>(
            root, (ref FileSystemEntry f) => (f.FileName.ToString(), f.Attributes, f.Length, f.LastWriteTimeUtc.ToFileTime()),
            new EnumerationOptions { RecurseSubdirectories = false, AttributesToSkip = 0, IgnoreInaccessible = false });
        foreach (var item in items)
        {
            ct.ThrowIfCancellationRequested();
            if (Inventory.BlockReason(item.Name, item.Attributes, 1) is { } reason)
            {
                yield return Entry.Skip(reason);
                continue;
            }
            yield return Inspect(root, item.Name, item.Size, item.Time) with { Parent = chain };
        }
    }

    private static Entry Inspect(string root, string name, long size, long time)
    {
        try
        {
            string path = Path.Combine(root, name);
            bool locked = false;
            Microsoft.Win32.SafeHandles.SafeFileHandle Open()
            {
                try { return PathGuard.Open(path, false); }
                catch (PathGuard.SharingViolation) { locked = true; return PathGuard.Metadata(path); }
            }
            using var handle = Open();
            var info = PathGuard.Attributes(handle);
            if (Inventory.BlockReason(name, info.Attributes, info.Links) is { } reason) return Entry.Skip(reason);
            if (info.Size != size || info.Modified != time) return Entry.Skip("İnceleme sırasında değişti");
            return new Entry(name, path, size, DateTime.FromFileTime(time), info.Identity, locked ? "Kilitli" : null)
            {
                Snapshot = locked ? null : NtfsVault.Stamp(handle, name)
            };
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or ArgumentException)
        { return Entry.Skip("Kilitli veya erişilemiyor"); }
    }
}
