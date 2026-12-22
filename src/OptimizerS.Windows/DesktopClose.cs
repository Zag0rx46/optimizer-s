using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;
using OptimizerS.Core;

namespace OptimizerS.Windows;

public static class DesktopClose
{
    private sealed class SignedWindow(Process child, CancellationToken token) : SingleWindowPort(child, token)
    {
        protected override string? Identify(Process process, nint hwnd)
        {
            string? path = process.MainModule?.FileName;
            string root = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles,
                Environment.SpecialFolderOption.DoNotVerify);
            if (path == null || root.Length == 0 || path.Contains('"')) return null;
            var cls = new StringBuilder(256);
            if (GetClassNameW(hwnd,cls,cls.Capacity) == 0) return null;
            foreach (var (exe, window, publisher, name) in new[]
            {
                (@"Microsoft VS Code\Code.exe", "Chrome_WidgetWin_1", "Microsoft Corporation", "Visual Studio Code"),
                (@"Mozilla Firefox\firefox.exe", "MozillaWindowClass", "Mozilla Corporation", "Firefox")
            })
            {
                if (path.Equals(Path.Combine(root,exe),StringComparison.OrdinalIgnoreCase) &&
                    cls.ToString() == window && Publisher.Verify($"\"{path}\"") == publisher) return name;
            }
            return null;
        }

        [DllImport("user32.dll", CharSet=CharSet.Unicode, ExactSpelling=true)]
        private static extern int GetClassNameW(nint hwnd, StringBuilder buffer, int size);
    }

    public static WindowTarget? Inspect(ProcessKey key)
    {
        if (WindowInspection.Read(key) != WindowStatus.Visible) return null;
        try
        {
            using var process = Process.GetProcessById(key.Pid);
            return new SignedWindow(process, default).Inspect(key);
        }
        catch (Exception) { return null; }
    }

    public static CloseResult Request(WindowTarget target, Func<bool> confirm, CancellationToken token)
    {
        try
        {
            using var process = Process.GetProcessById(target.Key.Pid);
            using var deadline = CancellationTokenSource.CreateLinkedTokenSource(token);
            deadline.CancelAfter(TimeSpan.FromMinutes(2));
            return ClosePolicy.Request(target, new SignedWindow(process, deadline.Token), _ => confirm(), deadline.Token);
        }
        catch (Exception) { return CloseResult.Unknown; }
    }
}
