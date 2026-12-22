using OptimizerS.Core;
using System.Security.Cryptography;

namespace OptimizerS.Windows;

public sealed record DiskSet(List<Entry> Files, List<Duplicate> Duplicates, int Skipped, bool Limited);

public static class DiskReader
{
    private static bool Unavailable(Exception e) => e is IOException or UnauthorizedAccessException or
        System.Security.SecurityException or ArgumentException or NotSupportedException;

    public static DiskSet Scan(Scope scope, IProgress<int>? progress, bool compare, CancellationToken token)
    {
        if (scope != Scope.Downloads && (scope != Scope.Temp || compare)) throw new IOException();
        string root = PathGuard.Resolve(scope);
        using var pin = new PathGuard.DirectoryLease(root);
        if (compare) NtfsVault.RequireLocal(root);
        List<Entry> files = [];
        HashSet<string> ids = [];
        int skipped = 0, seen = 0, directories = 0;
        bool limited = false;
        void Visit(string path, int depth)
        {
            if (depth > 16 || ++directories > 5000) { limited = true; return; }
            try
            {
                using var lease = new PathGuard.DirectoryLease(path);
                if (compare) NtfsVault.RequireLocal(path);
                foreach (var item in FolderInventory.Enumerate(path, token))
                {
                    if (++seen > 100000) { limited = true; return; }
                    if (seen == 1 || seen % 128 == 0) progress?.Report(seen);
                    if (item.SkipReason == "Alt klasör" && scope == Scope.Downloads) continue;
                    if (item.SkipReason != null || !ids.Add(item.Identity)) skipped++;
                    else files.Add(item);
                }
                if (scope != Scope.Downloads) return;
                foreach (var child in new DirectoryInfo(path).EnumerateDirectories())
                {
                    token.ThrowIfCancellationRequested();
                    if (Inventory.BlockReason(child.Name, child.Attributes & ~FileAttributes.Directory, 1) != null)
                    { skipped++; continue; }
                    Visit(child.FullName,depth+1);
                    if (limited) break;
                }
            }
            catch (Exception e) when (depth != 0 && Unavailable(e)) { skipped++; }
        }
        Visit(root, 0);
        files.Sort((a,b)=>b.Size.CompareTo(a.Size));
        byte[] buffer = new byte[131072];
        string? Digest(Entry entry)
        {
            try
            {
                string dir = Path.GetDirectoryName(entry.FullPath)!;
                using var lease = new PathGuard.DirectoryLease(dir);
                if (PathGuard.Resolve(scope) != root || NtfsVault.Chain(dir) != entry.Parent) throw new IOException();
                NtfsVault.RequireLocal(dir);
                using var file = PathGuard.ReadOnlyLease(entry.FullPath);
                if (NtfsVault.Stamp(file,entry.Name) != entry.Snapshot) throw new IOException();
                using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
                for (long pos=0; pos<entry.Size;)
                {
                    token.ThrowIfCancellationRequested();
                    int read = RandomAccess.Read(file,buffer,pos);
                    if (read == 0) throw new IOException();
                    hash.AppendData(buffer,0,read);
                    pos += read;
                }
                if (NtfsVault.Stamp(file,entry.Name) != entry.Snapshot) throw new IOException();
                return Convert.ToHexString(hash.GetHashAndReset());
            }
            catch (Exception e) when (Unavailable(e)) { skipped++; return null; }
        }
        var duplicates = compare ? Explorer.Duplicates(files,Digest,token) : [];
        return new(files,duplicates,skipped,limited);
    }
}
