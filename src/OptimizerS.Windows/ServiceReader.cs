using System.ComponentModel;
using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;
using OptimizerS.Core;

namespace OptimizerS.Windows;

public sealed class ServiceReader
{
    // SC_MANAGER_ENUMERATE_SERVICE, SERVICE_WIN32, SERVICE_STATE_ALL.
    public IReadOnlyList<ServiceRow> Read()
    {
        using var manager = OpenSCManagerW(null, null, 4);
        if (manager.IsInvalid) throw new Win32Exception();
        const int capacity = 256 * 1024;
        var buffer = Marshal.AllocHGlobal(capacity);
        var rows = new List<ServiceRow>();
        try
        {
            int resume = 0;
            while (true)
            {
                bool done = EnumServicesStatusExW(manager, 0, 0x30, 3, buffer, capacity, out _,
                    out int count, ref resume, null);
                int error = Marshal.GetLastWin32Error();
                if (!done && (error != 234 || count == 0)) throw new Win32Exception(error);
                for (int i = 0; i < count; i++)
                {
                    var row = Marshal.PtrToStructure<StatusRow>(buffer + i * Marshal.SizeOf<StatusRow>());
                    string name = Text(row.Name);
                    string state = row.State switch
                    {
                        1 => "Durduruldu", 2 => "Başlatılıyor", 3 => "Durduruluyor", 4 => "Çalışıyor",
                        5 => "Sürdürülüyor", 6 => "Duraklatılıyor", 7 => "Duraklatıldı", _ => "Bilinmiyor"
                    };
                    rows.Add(new(name, Text(row.Title), state, row.State is 4 or 7 ? row.Pid : 0));
                }
                if (done) return rows;
            }
        }
        finally { Marshal.FreeHGlobal(buffer); }
    }

    public ServiceDetails ReadDetails(string serviceName)
    {
        using var manager = OpenSCManagerW(null, null, 1);
        if (manager.IsInvalid) return Unknown;
        using var service = OpenServiceW(manager, serviceName, 1); // SERVICE_QUERY_CONFIG
        if (service.IsInvalid) return Unknown;
        const int capacity = 8192;
        var buffer = Marshal.AllocHGlobal(capacity);
        try
        {
            if (!QueryServiceConfigW(service, buffer, capacity, out _)) return Unknown;
            var config = Marshal.PtrToStructure<Config>(buffer);
            string start = config.Start switch
            {
                0 => "Önyükleme", 1 => "Sistem", 2 => "Otomatik", 3 => "El ile", 4 => "Devre dışı", _ => "Bilinmiyor"
            };
            string path = Text(config.Binary);
            var requires = new List<string>();
            for (nint ptr = config.Dependencies; ptr != 0 && Marshal.ReadInt16(ptr) != 0;)
            {
                string part = Text(ptr);
                requires.Add(part);
                ptr += (part.Length + 1) * 2;
            }
            string description = QueryServiceConfig2W(service, 1, buffer, capacity, out _)
                ? Text(Marshal.ReadIntPtr(buffer)) : "";
            if (description.Length == 0 || description.StartsWith('@')) description = "Yerel açıklama bulunamadı.";
            using var dependents = OpenServiceW(manager, serviceName, 8); // SERVICE_ENUMERATE_DEPENDENTS
            return new(start, description, requires.Count == 0 ? "Kayıt yok" : string.Join(", ", requires),
                ReadDependents(dependents), Publisher.Verify(path));
        }
        finally { Marshal.FreeHGlobal(buffer); }
    }

    private static readonly ServiceDetails Unknown =
        new("Bilinmiyor", "Ayrıntılara erişilemedi.", "Bilinmiyor", "Bilinmiyor", null, "Erişilemedi");

    private static string ReadDependents(ScHandle service)
    {
        if (service.IsInvalid) return "Bilinmiyor";
        const int capacity = 64000;
        nint buffer = Marshal.AllocHGlobal(capacity);
        try
        {
            if (!EnumDependentServicesW(service, 3, buffer, capacity, out _, out int count)) return "Bilinmiyor";
            if (count == 0) return "Kayıt yok";
            var names = new List<string>();
            // ENUM_SERVICE_STATUSW has two pointers and seven DWORDs, rounded to pointer alignment.
            int stride = IntPtr.Size == 8 ? 48 : 36;
            for (int i = 0; i < count; i++) names.Add(Text(Marshal.ReadIntPtr(buffer, stride * i)));
            return string.Join(", ", names);
        }
        finally { Marshal.FreeHGlobal(buffer); }
    }

    private static string Text(nint ptr) => Marshal.PtrToStringUni(ptr) ?? "";
    [StructLayout(LayoutKind.Sequential)]
    private struct Config
    {
        public int Type, Start, Error;
        public nint Binary, Group;
        public int Tag;
        public nint Dependencies, Account, Display;
    }
    [StructLayout(LayoutKind.Sequential)]
    private struct StatusRow
    {
        public nint Name, Title;
        public int Type, State, Controls, Exit, Specific, Progress, Wait, Pid, Flags;
    }

    private sealed class ScHandle : SafeHandleZeroOrMinusOneIsInvalid
    {
        public ScHandle() : base(true) { }
        protected override bool ReleaseHandle() => CloseServiceHandle(handle);
    }
    private const string Api = "advapi32.dll";
    [DllImport(Api)] private static extern bool CloseServiceHandle(nint handle);
    [DllImport(Api, CharSet = CharSet.Unicode, ExactSpelling = true, SetLastError = true)]
    private static extern ScHandle OpenSCManagerW(string? machine, string? db, int access);
    [DllImport(Api, CharSet = CharSet.Unicode, ExactSpelling = true)]
    private static extern ScHandle OpenServiceW(ScHandle manager, string name, int access);
    [DllImport(Api, CharSet = CharSet.Unicode, ExactSpelling = true, SetLastError = true)]
    private static extern bool EnumServicesStatusExW(ScHandle manager, int level, int type, int state,
        nint buffer, int size, out int needed, out int count, ref int resume, string? group);
    [DllImport(Api, ExactSpelling = true)]
    private static extern bool QueryServiceConfigW(ScHandle service, nint buffer, int size, out int needed);
    [DllImport(Api, ExactSpelling = true)]
    private static extern bool QueryServiceConfig2W(ScHandle service, int level, nint buffer, int size, out int needed);
    [DllImport(Api, ExactSpelling = true)]
    private static extern bool EnumDependentServicesW(ScHandle service, int state, nint buffer, int size,
        out int needed, out int count);
}
