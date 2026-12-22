using Microsoft.Win32.SafeHandles;
using OptimizerS.Core;
using System.Runtime.InteropServices;
using System.Security.Principal;

namespace OptimizerS.Windows;

public record CareProgress(int Seen, int Eligible, int Removed, int Skipped);
public record CareResult(int Seen, int Removed, int Skipped, int Failed, int Pending, long Bytes,
    long? Before, long? After, bool Cancelled);

public sealed class CleanupPlan
{
    private readonly string root, chain;
    private readonly Maintenance permission;
    public CareAction Action { get; }
    public IReadOnlyList<FileSnapshot> Files { get; }
    public int Seen { get; }
    public CareRisk Risk => Action == CareAction.Temp ? CareRisk.Regenerable : CareRisk.Sensitive;

    private CleanupPlan(string path, string parent, CareAction kind, FileSnapshot[] files, int seen)
    {
        root = path;
        chain = parent;
        Action = kind;
        Files = Array.AsReadOnly(files);
        Seen = seen;
        permission = new(kind, chain, files);
    }

    private static string Resolve(CareAction action)
    {
        using var identity = WindowsIdentity.GetCurrent();
        if (!OperatingSystem.IsWindowsVersionAtLeast(10, 0, 22000) || !Environment.Is64BitProcess ||
            identity.User == null || identity.Groups == null ||
            identity.Groups.Contains(new SecurityIdentifier(WellKnownSidType.BuiltinAdministratorsSid, null)) ||
            new WindowsPrincipal(identity).IsInRole(WindowsBuiltInRole.Administrator))
            throw new VaultUnavailable(VaultProblem.Account);
        string path = PathGuard.Resolve(action == CareAction.Temp ? Scope.Temp : Scope.Downloads);
        if (Inventory.Overlap(AppContext.BaseDirectory, path)) throw new VaultUnavailable(VaultProblem.AppLocation);
        return path;
    }

    private static string Verify(string root, CareAction action)
    {
        if (Resolve(action) != root) throw new IOException();
        NtfsVault.RequireLocal(root);
        return NtfsVault.Chain(root);
    }

    public static CleanupPlan Personal(Entry selected)
    {
        var root = Resolve(CareAction.Permanent);
        using var pin = new PathGuard.DirectoryLease(root);
        string chain = Verify(root, CareAction.Permanent);
        if (selected is not { Snapshot: { } file, SkipReason: null } || selected.Parent != chain ||
            selected.Identity != file.Identity || selected.Name != file.Name || selected.Size != file.Size ||
            file.Written != selected.Modified.ToFileTime() || selected.FullPath != Path.Combine(root, file.Name) ||
            Inventory.BlockReason(file.Name, file.Attributes, file.Links) != null) throw new IOException();
        using var handle = PathGuard.ReadOnlyLease(selected.FullPath);
        Validate(handle, file, CareAction.Permanent, default);
        return new(root, chain, CareAction.Permanent, [file], 1);
    }

    public static CleanupPlan Analyze(IProgress<CareProgress>? progress, CancellationToken token)
    {
        var root = Resolve(CareAction.Temp);
        using var pin = new PathGuard.DirectoryLease(root);
        string chain = Verify(root, CareAction.Temp);
        List<FileSnapshot> found = [];
        int count = 0;
        foreach (var row in FolderInventory.Enumerate(root, token))
        {
            token.ThrowIfCancellationRequested();
            count++;
            if (row.Snapshot is { } file && row.Parent == chain && row.SkipReason == null &&
                Maintenance.PaddingCandidate(file, DateTime.UtcNow) && found.Count < 1000)
            {
                try
                {
                    using var handle = PathGuard.ReadOnlyLease(row.FullPath);
                    Validate(handle, file, CareAction.Temp, token);
                    found.Add(file);
                }
                catch (Exception e) when (Unavailable(e)) { /* Counted as skipped below. */ }
            }
            if (count == 1 || count % 50 == 0) progress?.Report(new(count, found.Count, 0, count-found.Count));
        }
        if (Verify(root, CareAction.Temp) != chain) throw new IOException();
        return new(root, chain, CareAction.Temp, found.ToArray(), count);
    }

    private static bool Unavailable(Exception e) => e is IOException or UnauthorizedAccessException
        or System.Security.SecurityException or ArgumentException or System.ComponentModel.Win32Exception;

    private static void Validate(SafeFileHandle handle, FileSnapshot expected, CareAction action, CancellationToken token)
    {
        if (NtfsVault.Stamp(handle, expected.Name) != expected ||
            (expected.Attributes & FileAttributes.ReadOnly) != 0) throw new IOException();
        using var identity = WindowsIdentity.GetCurrent();
        if (GetSecurityInfo(handle, 1, 1, out var owner, 0, 0, 0, out var descriptor) != 0) throw new IOException();
        try { if (owner == 0 || identity.User == null || !new SecurityIdentifier(owner).Equals(identity.User)) throw new IOException(); }
        finally { LocalFree(descriptor); }
        // FileStreamInfo. Accept only the unnamed data stream, never remove alternate content.
        byte[] streams = new byte[1024];
        if (!GetFileInformationByHandleEx(handle, 7, streams, streams.Length) ||
            BitConverter.ToInt32(streams) != 0 || BitConverter.ToInt32(streams, 4) != 14 ||
            System.Text.Encoding.Unicode.GetString(streams, 24, 14) != "::$DATA") throw new IOException();
        if (action != CareAction.Temp) return;
        if (!Maintenance.PaddingCandidate(expected, DateTime.UtcNow)) throw new IOException();
        byte[] buffer = new byte[65536];
        for (long offset = 0; offset < expected.Size;)
        {
            token.ThrowIfCancellationRequested();
            int read = RandomAccess.Read(handle, buffer, offset);
            if (read <= 0 || !Maintenance.IsPadding(buffer.AsSpan(0, read))) throw new IOException();
            offset += read;
        }
    }

    private long? Free()
    {
        try { return new DriveInfo(root).AvailableFreeSpace; }
        catch (Exception e) when (Unavailable(e)) { return null; }
    }

    public CareResult Execute(bool confirmed, IProgress<CareProgress>? progress, CancellationToken token)
    {
        if (!permission.Start(Action, confirmed)) throw new InvalidOperationException();
        using var pin = new PathGuard.DirectoryLease(root);
        int removed = 0, skipped = Seen-Files.Count, failed = 0;
        long bytes = 0;
        long? before = Free();
        foreach (var file in Files)
        {
            if (token.IsCancellationRequested) break;
            bool issued = false;
            try
            {
                if (!permission.Current(Verify(root, Action), file, token)) break;
                string path = Path.Combine(root, file.Name);
                using (var handle = PathGuard.Exclusive(path))
                {
                    Validate(handle, file, Action, token);
                    if (!permission.Current(Verify(root, Action), NtfsVault.Stamp(handle, file.Name), token)) break;
                    issued = true;
                    int disposition = 1;
                    if (!SetFileInformationByHandle(handle, 4, ref disposition, sizeof(int))) throw new IOException();
                }
                try { _ = File.GetAttributes(path); failed++; }
                catch (FileNotFoundException) { removed++; bytes += file.Size; }
            }
            catch (OperationCanceledException) when (token.IsCancellationRequested) { break; }
            catch (Exception e) when (Unavailable(e)) { if (issued) failed++; else skipped++; }
            progress?.Report(new(Seen, Files.Count, removed, skipped));
        }
        return new(Seen, removed, skipped, failed, Seen-removed-skipped-failed, bytes, before, Free(), token.IsCancellationRequested);
    }

    [DllImport("advapi32.dll")]
    private static extern uint GetSecurityInfo(SafeFileHandle file, int type, int info, out nint owner,
        nint group, nint dacl, nint sacl, out nint descriptor);
    [DllImport("kernel32.dll")] private static extern nint LocalFree(nint ptr);
    [DllImport("kernel32.dll")]
    private static extern bool GetFileInformationByHandleEx(SafeFileHandle file, int kind, [Out] byte[] buffer, int size);
    [DllImport("kernel32.dll", ExactSpelling = true)]
    private static extern bool SetFileInformationByHandle(SafeFileHandle file, int kind, ref int value, int length);
}
