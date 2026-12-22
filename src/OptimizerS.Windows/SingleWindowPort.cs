using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Security.Principal;
using Microsoft.Win32.SafeHandles;
using OptimizerS.Core;

namespace OptimizerS.Windows;

internal abstract class SingleWindowPort(Process child, CancellationToken cancellation = default) : IClosePort
{
    private int dispatched;
    protected abstract string? Identify(Process process, nint hwnd);

    public WindowTarget? Inspect(ProcessKey key)
    {
        try
        {
            if (child.HasExited || key.Pid != child.Id || child.Id == Environment.ProcessId ||
                key.CreationTime != child.StartTime.ToFileTime())
                return null;
            child.Refresh();
            using var self = Process.GetCurrentProcess();
            if (child.SessionId <= 0 || child.SessionId != self.SessionId ||
                !IsProcessCritical(child.SafeHandle, out bool critical) || critical ||
                !OpenProcessToken(child.SafeHandle, 8, out var token)) return null;
            using (token)
            using (var owner = new WindowsIdentity(token.DangerousGetHandle()))
            using (var current = WindowsIdentity.GetCurrent())
                if (current.User == null || owner.User != current.User) return null;
            if (new ServiceReader().Read().Any(s => s.Pid == child.Id)) return null;

            nint hwnd = child.MainWindowHandle;
            if (hwnd == 0 || !IsWindowVisible(hwnd) || !IsWindowEnabled(hwnd) ||
                GetWindow(hwnd, 4) != 0) return null;
            uint thread = GetWindowThreadProcessId(hwnd, out int pid);
            if (thread == 0 || pid != child.Id) return null;
            int count = 0;
            if (!EnumWindows((candidate, _) =>
            {
                if (IsWindowVisible(candidate) && GetWindow(candidate, 4) == 0 &&
                    GetWindowThreadProcessId(candidate, out int candidatePid) != 0 && candidatePid == pid) count++;
                return true;
            }, 0) || count != 1) return null;
            string? name = Identify(child, hwnd);
            if (name == null) return null;
            return new(key, name, hwnd, thread, child.SessionId, true, true,
                true, true, true, TargetKind.InteractiveApp);
        }
        catch (Exception e) when (e is InvalidOperationException or System.ComponentModel.Win32Exception
            or UnauthorizedAccessException or System.Security.SecurityException) { return null; }
    }

    public CloseResult RequestClose(WindowTarget verified)
    {
        if (!ClosePolicy.CanRequestClose(verified) || Volatile.Read(ref dispatched) != 0) return CloseResult.Blocked;
        if (Inspect(verified.Key) != verified) return CloseResult.Changed;
        if (Interlocked.Exchange(ref dispatched, 1) != 0) return CloseResult.Blocked;
        if (child.HasExited || !IsWindowEnabled(verified.Window) || !IsWindowVisible(verified.Window) ||
            GetWindowThreadProcessId(verified.Window, out int owner) != verified.Thread ||
            owner != verified.Key.Pid) return CloseResult.Changed;
        if (cancellation.IsCancellationRequested) return CloseResult.Cancelled;
        if (!PostMessageW(verified.Window, 0x0010, 0, 0)) return CloseResult.Rejected; // WM_CLOSE
        if (child.WaitForExit(1100)) return CloseResult.Closed;
        if (IsHungAppWindow(verified.Window)) return CloseResult.Timeout;
        child.Refresh();
        if (child.HasExited) return CloseResult.Closed;
        if (child.MainWindowHandle == 0) return CloseResult.Tray;
        return child.MainWindowHandle == verified.Window ? CloseResult.StillRunning : CloseResult.Sent;
    }

    private delegate bool Visit(nint hwnd, nint context);
    [DllImport("user32.dll")] private static extern bool EnumWindows(Visit callback, nint context);
    [DllImport("user32.dll")] private static extern bool IsWindowVisible(nint hwnd);
    [DllImport("user32.dll")] private static extern bool IsWindowEnabled(nint hwnd);
    [DllImport("user32.dll")] private static extern bool IsHungAppWindow(nint hwnd);
    [DllImport("user32.dll")] private static extern nint GetWindow(nint hwnd, int command);
    [DllImport("user32.dll")] private static extern uint GetWindowThreadProcessId(nint hwnd, out int pid);
    [DllImport("user32.dll", ExactSpelling = true)] private static extern bool PostMessageW(nint hwnd, int msg, nint w, nint l);
    [DllImport("kernel32.dll")] private static extern bool IsProcessCritical(SafeProcessHandle process, out bool critical);
    [DllImport("advapi32.dll")] private static extern bool OpenProcessToken(SafeProcessHandle process, int access, out SafeAccessTokenHandle token);
}
