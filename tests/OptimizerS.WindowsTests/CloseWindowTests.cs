using OptimizerS.Core;
using OptimizerS.Windows;
using System.Diagnostics;

public class CloseWindowTests
{
    [IsolatedFact]
    public async Task AnotherWindowDuringConfirmationCancelsDispatch()
    {
        string path = Path.Combine(AppContext.BaseDirectory, "fixture", "OptimizerS.WindowFixture.exe");
        string nonce = Guid.NewGuid().ToString("N");
        using var show = new EventWaitHandle(false, EventResetMode.AutoReset, "OSShow-" + nonce);
        using var shown = new EventWaitHandle(false, EventResetMode.AutoReset, "OSShown-" + nonce);
        using var child = Process.Start(new ProcessStartInfo(path, $"{nonce} second") { UseShellExecute = false })!;
        Assert.True(child.WaitForInputIdle(5000));
        var key = new ProcessKey(child.Id, child.StartTime.ToFileTime());
        Assert.Null(DesktopClose.Inspect(key));
        var port = new WindowCloser(child, nonce);
        WindowTarget? window = null;
        for (int i = 0; i < 20 && window == null; i++)
        {
            await Task.Delay(80);
            window = port.Inspect(key);
        }
        Assert.NotNull(window);
        Assert.Null(new WindowCloser(child, Guid.NewGuid().ToString("N")).Inspect(key));
        Assert.Equal(CloseResult.Changed, ClosePolicy.Request(window, port, _ =>
        {
            show.Set();
            Assert.True(shown.WaitOne(3000), "Second window must be visible");
            return true;
        }));
        Assert.Null(port.Inspect(key));
        Assert.False(child.HasExited);
        await child.WaitForExitAsync().WaitAsync(TimeSpan.FromSeconds(20));
        Assert.Equal(0, child.ExitCode);
    }

    [IsolatedFact]
    public async Task SingleOwnedGuestWindowOnly()
    {
        string path = Path.Combine(AppContext.BaseDirectory, "fixture", "OptimizerS.WindowFixture.exe");
        foreach (var (mode, expected) in new[]
        {
            ("accept", CloseResult.Closed), ("reject", CloseResult.StillRunning), ("tray", CloseResult.Tray)
        })
        {
            string nonce = Guid.NewGuid().ToString("N");
            using var child = Process.Start(new ProcessStartInfo(path, $"{nonce} {mode}") { UseShellExecute = false })!;
            Assert.True(child.WaitForInputIdle(5000));
            var key = new ProcessKey(child.Id, child.StartTime.ToFileTime());
            var port = new WindowCloser(child, nonce);
            WindowTarget? window = null;
            for (int i = 0; i < 20 && window == null; i++)
            {
                await Task.Delay(80);
                window = port.Inspect(key);
            }
            Assert.NotNull(window);
            Assert.Equal(WindowStatus.Visible, WindowInspection.Read(key));
            Assert.Equal(WindowStatus.Changed, WindowInspection.Read(key with { CreationTime = key.CreationTime + 1 }));
            Assert.Equal(CloseResult.Changed, port.RequestClose(window with { Thread = window.Thread + 1 }));
            Assert.Equal(CloseResult.Cancelled, ClosePolicy.Request(window, port, _ => false));
            Assert.False(child.HasExited);
            Assert.Equal(expected, ClosePolicy.Request(window, port, _ => true));
            Assert.Equal(CloseResult.Blocked, port.RequestClose(window));
            await child.WaitForExitAsync().WaitAsync(TimeSpan.FromSeconds(20));
        }
    }
}
