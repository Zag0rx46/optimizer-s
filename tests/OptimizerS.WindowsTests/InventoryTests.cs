using System.Security.Cryptography;
using OptimizerS.Windows;
using System.Runtime.InteropServices;

public class InventoryTests
{
    [IsolatedFact]
    public void SignatureInspectionCannotReadConcurrentWrites()
    {
        string parent = Directory.CreateTempSubdirectory("OS-").FullName;
        string root = Directory.CreateDirectory(Path.Combine(parent, "sample")).FullName;
        string marker = Path.Combine(parent, "outside.txt");
        string program = Path.Combine(root, "demo.exe");
        File.WriteAllText(marker, "control");
        File.WriteAllText(program, "synthetic");
        var before = State(marker);
        var original = State(program);
        using (var writer = File.Open(program, FileMode.Open, FileAccess.Write, FileShare.ReadWrite))
            Assert.ThrowsAny<IOException>(() => PathGuard.ReadOnlyLease(program));
        using (PathGuard.ReadOnlyLease(program))
            Assert.ThrowsAny<IOException>(() => File.Open(program, FileMode.Open, FileAccess.Write, FileShare.ReadWrite));
        Assert.Equal(before, State(marker));
        Assert.Equal(original, State(program));
    }

    [IsolatedFact]
    public void MetadataOnlySkipsLockedAndNestedFiles()
    {
        string parent = Directory.CreateTempSubdirectory("OS-").FullName;
        string root = Directory.CreateDirectory(Path.Combine(parent, "sample")).FullName;
        string marker = Path.Combine(parent, "outside.txt");
        string normal = Path.Combine(root, "Örnek.txt");
        File.WriteAllText(marker, "control");
        File.WriteAllText(normal, "one");
        var before = State(marker);
        var original = State(normal);
        var nested = Directory.CreateDirectory(Path.Combine(root, "nested"));
        File.WriteAllText(Path.Combine(nested.FullName, "hidden.txt"), "nested");
        using var locked = File.Open(Path.Combine(root, "locked"), FileMode.CreateNew, FileAccess.Write, FileShare.None);
        var items = FolderInventory.Enumerate(root, default).ToList();
        Assert.Equal("Örnek.txt", Assert.Single(items, x => x.SkipReason == null).Name);
        Assert.Equal(2, items.Count(x => x.SkipReason != null));
        var candidate = Assert.Single(items, e => e.SkipReason == "Kilitli");
        Assert.Equal("locked", candidate.Name);
        Assert.NotEmpty(candidate.Identity);
        Assert.Contains(System.Diagnostics.Process.GetCurrentProcess().ProcessName,
            LockReader.Query(root, candidate, default));
        Assert.Empty(LockReader.Query(root, candidate with { Identity = "old" }, default));
        Assert.Empty(LockReader.Query(root, candidate with { Name = @"..\outside.txt" }, default));
        Assert.Throws<OperationCanceledException>(() => LockReader.Query(root, candidate, new(true)));
        locked.Dispose();
        Assert.Empty(LockReader.Query(root, candidate, default));
        Assert.Equal(before, State(marker));
        Assert.Equal(original, State(normal));
        Assert.Throws<OperationCanceledException>(() => FolderInventory.Enumerate(root, new(true)).ToList());
        Assert.True(CreateHardLinkW(Path.Combine(root, "alias"), marker, 0));
        Assert.DoesNotContain(FolderInventory.Enumerate(root, default), e => e.Name == "alias");
        Assert.Equal(before, State(marker));
    }

    private static (string, string, string) State(string file)
    {
        using var handle = PathGuard.Open(file, false);
        return (PathGuard.Attributes(handle).Identity, Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(file))),
            Convert.ToHexString(new FileInfo(file).GetAccessControl().GetSecurityDescriptorBinaryForm()));
    }

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, ExactSpelling = true)]
    private static extern bool CreateHardLinkW(string name, string target, nint security);
}
