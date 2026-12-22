using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;
using Microsoft.Win32.SafeHandles;
using OptimizerS.Core;

namespace OptimizerS.Windows;

public sealed class ProcessReader
{
    public IReadOnlyList<Sample> Snapshot(CancellationToken ct = default)
    {
        var result = new List<Sample>();
        var processes = Process.GetProcesses();
        try
        {
            foreach (var process in processes)
            {
                ct.ThrowIfCancellationRequested();
                int pid = process.Id;
                try
                {
                    using var handle = OpenProcess(0x1000, false, pid); // PROCESS_QUERY_LIMITED_INFORMATION
                    if (handle.IsInvalid || !GetProcessTimes(handle, out var created, out _, out _, out _))
                    {
                        result.Add(new Sample(new(pid, 0), process.ProcessName, null));
                        continue;
                    }

                    var image = new StringBuilder(1024);
                    int length = image.Capacity;
                    string? path = QueryFullProcessImageNameW(handle, 0, image, ref length) ? image.ToString() : null;
                    string name = path == null ? process.ProcessName : Path.GetFileNameWithoutExtension(path);
                    result.Add(new Sample(new(pid, created), name, ReadMemory(handle), path));
                }
                catch (Exception e) when (e is InvalidOperationException or Win32Exception)
                { result.Add(new Sample(new(pid, 0), $"PID {pid}", null)); }
            }
        }
        finally { foreach (var process in processes) process.Dispose(); }
        return result;
    }

    // PROCESS_MEMORY_COUNTERS_EX2. Older implementations may only fill the EX prefix.
    private static long? ReadMemory(SafeProcessHandle handle)
    {
        var counters = new MemoryCounters { Size = Marshal.SizeOf<MemoryCounters>(), PrivateWorkingSet = -1 };
        if (!GetProcessMemoryInfo(handle, ref counters, counters.Size) ||
            counters.Size < Marshal.SizeOf<MemoryCounters>() || counters.PrivateWorkingSet < 0) return null;
        return counters.PrivateWorkingSet;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct MemoryCounters
    {
        public int Size, PageFaults;
        public long Peak, Working, PagedPeak, Paged, NonPagedPeak, NonPaged, PageFile,
            PeakPageFile, Commit, PrivateWorkingSet, SharedCommit;
    }

    [DllImport("kernel32.dll")]
    private static extern SafeProcessHandle OpenProcess(uint access, bool inherit, int pid);
    [DllImport("kernel32.dll")]
    private static extern bool GetProcessTimes(SafeProcessHandle process, out long created, out long exit,
        out long kernel, out long user);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, ExactSpelling = true)]
    private static extern bool QueryFullProcessImageNameW(SafeProcessHandle process, int flags, StringBuilder path, ref int size);
    [DllImport("psapi.dll")]
    private static extern bool GetProcessMemoryInfo(SafeProcessHandle process, ref MemoryCounters counters, int size);
}
