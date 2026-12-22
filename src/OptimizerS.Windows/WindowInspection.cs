using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Security.Principal;
using Microsoft.Win32.SafeHandles;
using OptimizerS.Core;

namespace OptimizerS.Windows;

public enum WindowStatus { Unknown, Changed, Protected, OtherSession, Service, NoWindow, Multiple, Visible, Disabled }

internal static class WindowInspection
{
    // Read-only inventory. No window titles, command lines or persistent handles.
    public static WindowStatus Read(ProcessKey key)
    {
        if (key.Pid <= 0 || key.CreationTime <= 0) return WindowStatus.Unknown;
        if (key.Pid == Environment.ProcessId) return WindowStatus.Protected;
        try
        {
            using var process = OpenProcess(0x1000, false, key.Pid);
            if (process.IsInvalid || !GetProcessTimes(process, out var created, out _, out _, out _))
                return WindowStatus.Unknown;
            if (created != key.CreationTime) return WindowStatus.Changed;
            if (!ProcessIdToSessionId(key.Pid, out int session)) return WindowStatus.Unknown;
            using var current = Process.GetCurrentProcess();
            if (session <= 0 || session != current.SessionId) return WindowStatus.OtherSession;
            if (!IsProcessCritical(process, out var critical) || critical) return WindowStatus.Protected;
            if (!OpenProcessToken(process, 8, out var token)) return WindowStatus.Unknown;
            using (token)
            using (var owner = new WindowsIdentity(token.DangerousGetHandle()))
            using (var self = WindowsIdentity.GetCurrent())
                if (self.User == null || self.User != owner.User) return WindowStatus.OtherSession;
            if (new ServiceReader().Read().Any(row => row.Pid == key.Pid)) return WindowStatus.Service;

            int count = 0;
            bool enabled = false;
            if (!EnumWindows((hwnd, _) =>
            {
                if (GetWindowThreadProcessId(hwnd, out int pid) != 0 && pid == key.Pid &&
                    IsWindowVisible(hwnd) && GetWindow(hwnd, 4) == 0 &&
                    (GetWindowLongW(hwnd, -20) & 0x80) == 0) // skip WS_EX_TOOLWINDOW
                {
                    count++;
                    enabled = IsWindowEnabled(hwnd);
                }
                return true;
            }, 0)) return WindowStatus.Unknown;
            if (!GetProcessTimes(process, out created, out var exit, out _, out _) ||
                created != key.CreationTime || exit != 0) return WindowStatus.Changed;
            return count switch
            {
                0 => WindowStatus.NoWindow, 1 => enabled ? WindowStatus.Visible : WindowStatus.Disabled,
                _ => WindowStatus.Multiple
            };
        }
        catch (Exception ex) when (ex is ArgumentException or System.Security.SecurityException
            or UnauthorizedAccessException or System.ComponentModel.Win32Exception or InvalidOperationException)
        { return WindowStatus.Unknown; }
    }

    private delegate bool Visit(nint hwnd, nint context);
    [DllImport("user32.dll")] private static extern bool EnumWindows(Visit callback, nint context);
    [DllImport("user32.dll")] private static extern bool IsWindowVisible(nint hwnd);
    [DllImport("user32.dll")] private static extern bool IsWindowEnabled(nint hwnd);
    [DllImport("user32.dll", ExactSpelling = true)] private static extern int GetWindowLongW(nint hwnd, int index);
    [DllImport("user32.dll")] private static extern nint GetWindow(nint hwnd, int command);
    [DllImport("user32.dll")] private static extern uint GetWindowThreadProcessId(nint hwnd, out int pid);
    [DllImport("kernel32.dll")] private static extern bool ProcessIdToSessionId(int pid, out int session);
    [DllImport("kernel32.dll")] private static extern SafeProcessHandle OpenProcess(uint rights, bool inherit, int pid);
    [DllImport("kernel32.dll")] private static extern bool IsProcessCritical(SafeProcessHandle process, out bool critical);
    [DllImport("kernel32.dll")] private static extern bool GetProcessTimes(SafeProcessHandle process,
        out long created, out long exit, out long kernel, out long user);
    [DllImport("advapi32.dll")] private static extern bool OpenProcessToken(SafeProcessHandle process, int access, out SafeAccessTokenHandle token);
}
