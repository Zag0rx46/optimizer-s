using OptimizerS.Core;
using System.Runtime.InteropServices;
using System.Security.AccessControl;
using System.Security.Principal;

namespace OptimizerS.Windows;

public sealed class NewVaultRequired : IOException;
public enum VaultProblem { Cloud, Account, AppLocation, Permissions }
public sealed class VaultUnavailable(VaultProblem problem) : IOException
{
    public VaultProblem Problem { get; } = problem;
}

internal abstract class ProfileVault : NtfsVault
{
    internal const string Marker = ".optimizer-s-v1";
    internal const string Folder = "Optimizer S Recovery";
    private readonly string profile;
    private readonly SecurityIdentifier owner;
    private readonly FileStream identityLease;

    internal static ProfileVault Open(bool initialize) =>
        new CurrentProfile(PathGuard.ProfilePath, PathGuard.Resolve(Scope.Downloads), initialize);

    private sealed class CurrentProfile(string root, string source, bool create) : ProfileVault(root, source, create)
    {
        protected override void VerifyProfile(string expected)
        {
            if (PathGuard.ProfilePath != expected || PathGuard.Resolve(Scope.Downloads) != Inbox ||
                PathGuard.Conflicts(Vault)) throw new IOException();
        }
    }
    protected abstract void VerifyProfile(string expected);

    protected ProfileVault(string profile, string inbox, bool initialize)
    {
        this.profile = profile;
        using var identity = WindowsIdentity.GetCurrent();
        owner = identity.User ?? throw new IOException();
        if (!Environment.Is64BitProcess || !OperatingSystem.IsWindowsVersionAtLeast(10, 0, 22000)) throw new IOException();
        if (new WindowsPrincipal(identity).IsInRole(WindowsBuiltInRole.Administrator) ||
            identity.Groups == null || identity.Groups.Contains(new SecurityIdentifier(WellKnownSidType.BuiltinAdministratorsSid, null)))
            throw new VaultUnavailable(VaultProblem.Account);
        Inbox = inbox;
        Vault = Path.Combine(profile, Folder);
        using var ancestors = new PathGuard.DirectoryLease(inbox);
        ValidatePaths();
        RequireLocal(profile);
        RequireLocal(inbox);
        bool fresh = false;
        try { _ = File.GetAttributes(Vault); }
        catch (FileNotFoundException) when (!initialize) { throw new NewVaultRequired(); }
        catch (FileNotFoundException) when (initialize)
        {
            CreatePrivate();
            fresh = true;
        }
        using var guard = new PathGuard.DirectoryLease(Vault);
        CheckLocation();
        RequireLocal(Vault);
        string tag = Path.Combine(Vault, Marker);
        using var directory = PathGuard.Open(Vault, true);
        byte[] expected = System.Text.Encoding.ASCII.GetBytes("OS1-" + PathGuard.Attributes(directory).Identity);
        if (fresh)
        {
            using var stream = new FileStream(tag, FileMode.CreateNew, FileAccess.Write, FileShare.None,
                4096, FileOptions.WriteThrough);
            stream.Write(expected);
            stream.Flush(true);
        }
        var handle = PathGuard.ReadOnlyLease(tag);
        try
        {
            var meta = PathGuard.Attributes(handle);
            if (meta.Size != expected.Length || Inventory.BlockReason(Marker, meta.Attributes, meta.Links) != null)
                throw new IOException();
            identityLease = new FileStream(handle, FileAccess.Read);
            var actual = new byte[expected.Length];
            identityLease.ReadExactly(actual);
            if (!actual.SequenceEqual(expected)) throw new IOException();
            Pin();
        }
        catch { handle.Dispose(); throw; }
    }

    public override void Dispose()
    {
        try { identityLease.Dispose(); }
        finally { base.Dispose(); }
    }

    private void ValidatePaths()
    {
        if (profile.Length > 180 || !Path.IsPathFullyQualified(profile) || profile.StartsWith('\\') ||
            !Path.Combine(profile, "Downloads").Equals(Inbox, StringComparison.OrdinalIgnoreCase) ||
            Inventory.Overlap(Inbox, Vault)) throw new IOException();
        if (Inventory.Overlap(AppContext.BaseDirectory, Vault) || Inventory.Overlap(AppContext.BaseDirectory, Inbox))
            throw new VaultUnavailable(VaultProblem.AppLocation);
        var disk = new DriveInfo(profile);
        if (disk.DriveType != DriveType.Fixed || disk.DriveFormat != "NTFS") throw new IOException();
        VerifyProfile(profile);
    }

    protected override void CheckLocation()
    {
        ValidatePaths();
        var acl = new DirectoryInfo(Vault).GetAccessControl();
        var rules = acl.GetAccessRules(true, true, typeof(SecurityIdentifier)).Cast<FileSystemAccessRule>().ToArray();
        if (!acl.AreAccessRulesProtected || !owner.Equals(acl.GetOwner(typeof(SecurityIdentifier))) ||
            rules.Length != 1 || !owner.Equals(rules[0].IdentityReference) ||
            rules[0].AccessControlType != AccessControlType.Allow || rules[0].FileSystemRights != FileSystemRights.FullControl ||
            rules[0].InheritanceFlags != (InheritanceFlags.ContainerInherit | InheritanceFlags.ObjectInherit) ||
            rules[0].PropagationFlags != PropagationFlags.None) throw new VaultUnavailable(VaultProblem.Permissions);
    }

    private void CreatePrivate()
    {
        var acl = new DirectorySecurity();
        acl.SetAccessRuleProtection(true, false);
        acl.AddAccessRule(new FileSystemAccessRule(owner, FileSystemRights.FullControl,
            InheritanceFlags.ContainerInherit | InheritanceFlags.ObjectInherit, PropagationFlags.None,
            AccessControlType.Allow));
        byte[] bytes = acl.GetSecurityDescriptorBinaryForm();
        var pinned = GCHandle.Alloc(bytes, GCHandleType.Pinned);
        try
        {
            var security = new Security { Size = Marshal.SizeOf<Security>(), Descriptor = pinned.AddrOfPinnedObject() };
            if (!CreateDirectoryW(Vault, ref security)) throw new IOException();
        }
        finally { pinned.Free(); }
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct Security { public int Size; public nint Descriptor; public int Inherit; }
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, ExactSpelling = true)]
    private static extern bool CreateDirectoryW(string path, ref Security security);
}
