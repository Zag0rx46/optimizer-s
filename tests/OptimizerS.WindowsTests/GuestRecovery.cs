using Microsoft.Win32.SafeHandles;
using OptimizerS.Core;
using OptimizerS.Windows;
using System.Runtime.InteropServices;
using System.Security.AccessControl;
using System.Security.Cryptography;
using System.Security.Principal;
using System.Text;

internal enum GuestArea { Recovery, SmallDisk }

// The isolated fixture exercises the product's NTFS adapter on a disposable volume.
internal sealed class GuestRecovery : NtfsVault
{
    public string Base { get; }
    private readonly string control;
    private readonly (string, string, string) baseline;
    private static readonly Lazy<bool> recoveryFilter = new(() => IsolationTests.InitializeFilter(new DriveInfo("R")));
    private static readonly Lazy<bool> smallFilter = new(() => IsolationTests.InitializeFilter(new DriveInfo("S")));

    public GuestRecovery(GuestArea area = GuestArea.Recovery)
        : this(area, Guid.NewGuid(), false) { }

    internal GuestRecovery(GuestArea area, Guid run, bool reopen)
    {
        if (run == Guid.Empty) throw new ArgumentException(nameof(run));
        if (new IsolatedFactAttribute().Skip != null) throw new InvalidOperationException("Guest required");
        bool small = area == GuestArea.SmallDisk;
        var disk = new DriveInfo(small ? "S" : "R");
        if (disk.VolumeLabel != (small ? "OSLab64S" : "OSLab64") || disk.DriveFormat != "NTFS" ||
            disk.DriveType != DriveType.Fixed || disk.TotalSize is < 33554432 or > 67108864)
            throw new IOException("Dedicated guest disk required");
        string temp = disk.RootDirectory.FullName;
        using var protect = new PathGuard.DirectoryLease(temp);
        _ = (small ? smallFilter : recoveryFilter).Value;
        using var user = WindowsIdentity.GetCurrent();
        var security = new DirectorySecurity();
        security.SetAccessRuleProtection(true, false);
        security.AddAccessRule(new FileSystemAccessRule(user.User!, FileSystemRights.FullControl,
            InheritanceFlags.ContainerInherit | InheritanceFlags.ObjectInherit, PropagationFlags.None,
            AccessControlType.Allow));
        Base = Path.Combine(temp, "OptimizerS-" + run.ToString("N"));
        var root = new DirectoryInfo(Base);
        if (!reopen)
        {
            if (root.Exists) throw new IOException("Test run already exists");
            root.Create(security);
        }
        using var hold = new PathGuard.DirectoryLease(Base);
        var acl = root.GetAccessControl();
        if (!acl.AreAccessRulesProtected || !user.User!.Equals(acl.GetOwner(typeof(SecurityIdentifier))) ||
            acl.GetAccessRules(true, true, typeof(SecurityIdentifier)).Cast<FileSystemAccessRule>()
                .Any(rule => !user.User.Equals(rule.IdentityReference))) throw new IOException("Private root required");
        Inbox = Path.Combine(Base, "source");
        Vault = Path.Combine(Base, "vault");
        if (!reopen)
        {
            Directory.CreateDirectory(Inbox);
            Directory.CreateDirectory(Vault);
        }
        Pin();
        control = Path.Combine(Base, "outside");
        if (!reopen)
        {
            using var stream = new FileStream(control, FileMode.CreateNew, FileAccess.Write);
            stream.Write(RandomNumberGenerator.GetBytes(64));
        }
        baseline = State(control);
    }

    internal static (string, string, string) State(string file)
    {
        using var handle = PathGuard.Open(file, false);
        return (PathGuard.Attributes(handle).Identity, Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(file))),
            Convert.ToHexString(new FileInfo(file).GetAccessControl().GetSecurityDescriptorBinaryForm()));
    }

    public override void Dispose()
    {
        try { Assert.Equal(baseline, State(control)); }
        finally { base.Dispose(); }
    }
}
