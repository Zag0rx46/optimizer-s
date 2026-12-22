using System.Runtime.InteropServices;
using System.Text;

namespace OptimizerS.Windows;

internal static class Publisher
{
    // Only check a local executable in a system installation directory.
    // Never resolve environment variables, links, network paths or user-profile binaries.
    internal static string? Verify(string command)
    {
        try
        {
            string? path = StartupReader.ParseImage(command);
            if (path == null && !command.StartsWith('"'))
                path = StartupReader.ParseImage(command.Split(' ', 2)[0]);
            if (path == null || !string.Equals(path, Path.GetFullPath(path), StringComparison.OrdinalIgnoreCase)
                || path.AsSpan(2).Contains(':')) return null;
            Environment.SpecialFolder[] roots = [ Environment.SpecialFolder.System,
                Environment.SpecialFolder.ProgramFiles, Environment.SpecialFolder.ProgramFilesX86 ];
            if (!roots.Select(r => Environment.GetFolderPath(r, Environment.SpecialFolderOption.DoNotVerify))
                    .Any(r => r.Length > 0 && path.StartsWith(r + "\\", StringComparison.OrdinalIgnoreCase))
                || new DriveInfo(path).DriveType != DriveType.Fixed) return null;
            using var lease = new PathGuard.DirectoryLease(Path.GetDirectoryName(path)!);
            if ((File.GetAttributes(path) & OptimizerS.Core.Inventory.UnsafePath) != 0) return null;
            using var handle = PathGuard.ReadOnlyLease(path);
            var meta = PathGuard.Attributes(handle);
            if ((meta.Attributes & OptimizerS.Core.Inventory.UnsafePath) != 0 || meta.Links != 1) return null;
            string? publisher = ReadSigner(path, handle.DangerousGetHandle());
            GC.KeepAlive(handle);
            return publisher != null && !publisher.Any(c => char.IsControl(c) ||
                char.GetUnicodeCategory(c) == System.Globalization.UnicodeCategory.Format) ? publisher : null;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or ArgumentException
            or NotSupportedException or ExternalException or EntryPointNotFoundException) { return null; }
    }

    private static string? ReadSigner(string path, nint handle)
    {
        var action = new Guid("00AAC56B-CD44-11D0-8CC2-00C04FC295EE");
        var file = new TrustFile { Size = Marshal.SizeOf<TrustFile>(), Handle = handle };
        var data = new TrustData
        {
            Size = Marshal.SizeOf<TrustData>(), Ui = 2, Choice = 1, Action = 1,
            Flags = 0x1000 | 0x10 // WTD_CACHE_ONLY_URL_RETRIEVAL | WTD_REVOCATION_CHECK_NONE
        };
        try
        {
            file.Path = Marshal.StringToCoTaskMemUni(path);
            data.File = Marshal.AllocHGlobal(file.Size);
            Marshal.StructureToPtr(file, data.File, false);
            if (WinVerifyTrust(-1, ref action, ref data) != 0 || data.State == 0) return null;
            nint provider = WTHelperProvDataFromStateData(data.State);
            if (provider == 0) return null;
            nint signer = WTHelperGetProvSignerFromChain(provider, 0, false, 0);
            if (signer == 0) return null;
            nint cert = WTHelperGetProvCertFromChain(signer, 0);
            if (cert == 0) return null;
            var context = Marshal.PtrToStructure<ProviderCertHeader>(cert).Context;
            if (context == 0) return null;
            var name = new StringBuilder(512);
            return CertGetNameStringW(context, 4, 0, 0, name, name.Capacity) > 1 ? name.ToString() : null;
        }
        finally
        {
            if (data.State != 0) { data.Action = 2; WinVerifyTrust(-1, ref action, ref data); }
            Marshal.FreeHGlobal(data.File);
            Marshal.FreeCoTaskMem(file.Path);
        }
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct TrustFile { public int Size; public nint Path, Handle, Subject; }
    [StructLayout(LayoutKind.Sequential)]
    private struct TrustData
    {
        public int Size;
        public nint Callback, Client;
        public int Ui, Revocation, Choice;
        public nint File;
        public int Action;
        public nint State, Url;
        public int Flags, Context;
        public nint Signature;
    }
    [StructLayout(LayoutKind.Sequential)]
    private struct ProviderCertHeader { public int Size; public nint Context; }
    [DllImport("wintrust.dll", ExactSpelling = true)]
    private static extern int WinVerifyTrust(nint window, ref Guid action, ref TrustData data);
    [DllImport("wintrust.dll")] private static extern nint WTHelperProvDataFromStateData(nint state);
    [DllImport("wintrust.dll")] private static extern nint WTHelperGetProvSignerFromChain(nint provider, int index, bool counter, int id);
    [DllImport("wintrust.dll")] private static extern nint WTHelperGetProvCertFromChain(nint signer, int index);
    [DllImport("crypt32.dll", CharSet = CharSet.Unicode, ExactSpelling = true)]
    private static extern int CertGetNameStringW(nint cert, int type, int flags, nint param, StringBuilder name, int length);
}
