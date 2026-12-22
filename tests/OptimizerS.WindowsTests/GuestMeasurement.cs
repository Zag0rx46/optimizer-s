using System.Diagnostics;
using System.Text.Json;
using System.Windows.Automation;
using Microsoft.Win32;
using OptimizerS.Windows;

// Only the verified, self-contained candidate copied into a fresh offline guest.
internal static class GuestMeasurement
{
    private static AutomationElement Find(Process child, string id)
    {
        var deadline = Stopwatch.StartNew();
        while (deadline.Elapsed < TimeSpan.FromSeconds(18))
        {
            child.Refresh();
            if (child.HasExited) throw new InvalidOperationException();
            if (child.MainWindowHandle != 0)
            {
                var root = AutomationElement.FromHandle(child.MainWindowHandle);
                if (root.Current.ProcessId != child.Id) throw new InvalidOperationException();
                var target = root.FindFirst(TreeScope.Descendants,
                    new PropertyCondition(AutomationElement.AutomationIdProperty, id));
                if (target != null && target.Current.IsEnabled && !target.Current.IsOffscreen) return target;
            }
            Thread.Sleep(25);
        }
        throw new TimeoutException();
    }

    private static Dictionary<string, int> Starts()
    {
        using var services = Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Services")!;
        var result = new Dictionary<string, int>();
        foreach (string name in services.GetSubKeyNames())
        {
            try
            {
                using var service = services.OpenSubKey(name);
                if (service?.GetValue("Start") is int value) result.Add(name, value);
            }
            catch (UnauthorizedAccessException) { }
            catch (System.Security.SecurityException) { }
        }
        return result;
    }

    public static int Run()
    {
        string app = Path.Combine(AppContext.BaseDirectory, "Preview", "OptimizerS.exe");
        if (new IsolatedFactAttribute().Skip != null || !File.Exists(app) ||
            !Environment.UserInteractive || Process.GetProcessesByName("OptimizerS").Length != 0) return 90;
        using var lease = new PathGuard.DirectoryLease(Path.GetDirectoryName(app)!);
        using var marker = new GuestRecovery();
        var services = Starts();
        static Dictionary<string, string> States() =>
            new ServiceReader().Read().ToDictionary(x => x.Name, x => x.State);
        static int Changes(Dictionary<string, string> a, Dictionary<string, string> b) =>
            a.Keys.Union(b.Keys).Count(k => a.GetValueOrDefault(k) != b.GetValueOrDefault(k));
        var before = States();
        Thread.Sleep(TimeSpan.FromMinutes(1));
        var baseline = States();
        int launches = 0, scanning = 0, idleChanges = 0;
        var afterIdle = baseline;
        var startup = new StartupReader().Read().OrderBy(x => x.Name).ToArray();
        var warm = new List<double>();
        double first = 0, cpu = 0;
        long peak = 0;
        int stage = 10;
        try
        {
            for (int i = 0; i <= 20; i++)
            {
                stage = 11;
                var launch = Stopwatch.StartNew();
                var info = new ProcessStartInfo(app) { UseShellExecute = false, WorkingDirectory = Path.GetDirectoryName(app)! };
                info.Environment.Remove("DOTNET_ROOT");
                using var child = Process.Start(info)!;
                try
                {
                    stage = 12;
                    var button = Find(child, "QuickButton");
                    if (button.Current.Name != "Hızlı incele" || !button.Current.IsKeyboardFocusable) return 13;
                    if (i == 0) first = launch.Elapsed.TotalMilliseconds;
                    else warm.Add(launch.Elapsed.TotalMilliseconds);
                    if (i == 20)
                    {
                        stage = 14;
                        var preScan = States();
                        launches = Changes(baseline, preScan);
                        var status = Find(child, "ReviewStatus");
                        ((InvokePattern)button.GetCurrentPattern(InvokePattern.Pattern)).Invoke();
                        var scan = Stopwatch.StartNew();
                        while (status.Current.Name != "İnceleme tamamlandı")
                        {
                            if (scan.Elapsed.TotalSeconds > 30) return 15;
                            Thread.Sleep(100);
                        }
                        stage = 16;
                        var postScan = States();
                        scanning = Changes(preScan, postScan);
                        var start = child.TotalProcessorTime;
                        var idle = Stopwatch.StartNew();
                        for (int j = 0; j < 12; j++)
                        {
                            Thread.Sleep(5000);
                            var sample = new ProcessReader().Snapshot().Single(x => x.Key.Pid == child.Id &&
                                x.Key.CreationTime == child.StartTime.ToFileTime());
                            peak = Math.Max(peak, sample.PrivateBytes ?? throw new IOException());
                        }
                        cpu = (child.TotalProcessorTime - start).TotalSeconds * 100 / idle.Elapsed.TotalSeconds /
                            Environment.ProcessorCount;
                        afterIdle = States();
                        idleChanges = Changes(postScan, afterIdle);
                    }
                }
                finally
                {
                    child.Refresh();
                    if (!child.HasExited) child.CloseMainWindow();
                }
                if (!child.WaitForExit(10000) || child.ExitCode != 0) return 17;
            }
            stage = 18;
            if (Process.GetProcessesByName("OptimizerS").Length != 0) return 19;
            var after = Starts();
            int changed = services.Keys.Union(after.Keys).Count(key =>
                !services.ContainsKey(key) || !after.ContainsKey(key) || services[key] != after[key]);
            var last = States();
            int transitions = Changes(baseline, last);
            bool sameStartup = startup.SequenceEqual(new StartupReader().Read().OrderBy(x => x.Name));
            using var output = new FileStream("measurement.json", FileMode.CreateNew, FileAccess.Write);
            JsonSerializer.Serialize(output, new { first, p95 = Performance.P95(warm), cpu, peak, changed,
                transitions, sameStartup, count = services.Count, cores = Environment.ProcessorCount,
                control = Changes(before, baseline), launches, scanning, idleChanges, exitChanges = Changes(afterIdle, last) });
            if (changed != 0 || !sameStartup) return 20;
            return Performance.Meets(warm, 1500) && cpu < 1 && peak is > 0 and <= 125829120 ? 60 : 61;
        }
        catch (Exception) { return stage; }
    }
}
