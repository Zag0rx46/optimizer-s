using System.Diagnostics;
using OptimizerS.Core;
using OptimizerS.Windows;
using Xunit.Abstractions;

public class ReleaseTests(ITestOutputHelper output)
{
    [IsolatedFact]
    public void FirstResultAndCancellationBudget()
    {
        string root = Directory.CreateTempSubdirectory("OS-load-").FullName;
        for (int i = 0; i < 10_000; i++)
            File.WriteAllText(Path.Combine(root, i + ".tmp"), "sample");
        Assert.Equal(10000, FolderInventory.Enumerate(root, default).Count(x => x.SkipReason == null));
        var first = new List<double>();
        var cancel = new List<double>();
        for (int i = 0; i < 20; i++)
        {
            using var source = new CancellationTokenSource();
            var timer = Stopwatch.StartNew();
            using var it = FolderInventory.Enumerate(root, source.Token).GetEnumerator();
            Assert.True(it.MoveNext());
            Assert.Null(it.Current.SkipReason);
            first.Add(timer.Elapsed.TotalMilliseconds);
            timer.Restart();
            source.Cancel();
            Assert.Throws<OperationCanceledException>(() => { it.MoveNext(); });
            cancel.Add(timer.Elapsed.TotalMilliseconds);
        }
        output.WriteLine($"Enumeration p95 first {Performance.P95(first):N1} ms, cancel {Performance.P95(cancel):N1} ms");
        Assert.True(Performance.Meets(first, 1000));
        Assert.True(Performance.Meets(cancel, 250));
    }

    [IsolatedFact]
    public void LargeSyntheticFolder()
    {
        var root = Directory.CreateTempSubdirectory("OS-size-").FullName;
        using var process = Process.GetCurrentProcess();
        var measurements = new List<int>();
        for (int size = 50000; size <= 100000; size += 50000)
        {
            for (int i = size-50000; i < size; i++)
                using (File.Open(Path.Combine(root,i+".tmp"),FileMode.CreateNew,FileAccess.Write)) { }
            process.Refresh();
            int handles = process.HandleCount;
            var cpu = process.TotalProcessorTime;
            var time = Stopwatch.StartNew();
            int count = FolderInventory.Enumerate(root,default).Count(row=>row.SkipReason==null);
            time.Stop();
            process.Refresh();
            Assert.Equal(size,count);
            measurements.Add((int)time.ElapsedMilliseconds);
            measurements.Add((int)(process.TotalProcessorTime-cpu).TotalMilliseconds);
            measurements.Add(process.HandleCount-handles);
        }
        output.WriteLine("LargeMeasurement " + string.Join(" ",measurements));
    }

    [IsolatedFact]
    public void DefaultGuestScopeIsAvailable()
    {
        Assert.EndsWith(@"\Downloads", PathGuard.Resolve(Scope.Downloads), StringComparison.OrdinalIgnoreCase);
        Assert.EndsWith(@"\AppData\Local\Temp", PathGuard.Resolve(Scope.Temp), StringComparison.OrdinalIgnoreCase);
        Assert.False(SettingsLauncher.Open((SettingsPage)99));
    }
}
