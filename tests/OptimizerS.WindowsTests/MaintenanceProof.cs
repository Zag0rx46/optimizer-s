using OptimizerS.Core;
using OptimizerS.Windows;

internal static class MaintenanceProof
{
    internal static async Task Run(Machine machine, Entry control)
    {
        if (!KnownProfileProof.IsDedicated()) throw new IOException();
        var temp = Path.Combine(PathGuard.ProfilePath, @"AppData\Local\Temp");
        Directory.CreateDirectory(temp);
        Environment.SetEnvironmentVariable("TEMP", temp);
        Environment.SetEnvironmentVariable("TMP", temp);
        Assert.Equal(temp, PathGuard.Resolve(Scope.Temp));
        string Create(string name, bool content = false)
        {
            string path = Path.Combine(temp, name);
            using (var stream = new FileStream(path, FileMode.CreateNew, FileAccess.Write))
            {
                stream.SetLength(8192);
                if (content) stream.WriteByte(9);
            }
            File.SetAttributes(path, FileAttributes.Temporary);
            File.SetCreationTimeUtc(path, DateTime.UtcNow.AddDays(-45));
            File.SetLastWriteTimeUtc(path, DateTime.UtcNow.AddDays(-45));
            return path;
        }
        string target = Create("tmp0123.tmp"), data = Create("tmp0124.tmp", true);
        string changed = Create("tmp0125.tmp"), ads = Create("tmp0126.tmp");
        File.WriteAllText(ads + ":other", "preserve");
        File.SetLastWriteTimeUtc(ads, DateTime.UtcNow.AddDays(-45));
        var baseline = GuestRecovery.State(data);
        var plan = CleanupPlan.Analyze(null, default);
        Assert.Equal(2, plan.Files.Count);
        File.WriteAllText(changed, "updated");
        var result = plan.Execute(true, null, default);
        Assert.Equal(1, result.Removed);
        Assert.Equal(8192, result.Bytes);
        Assert.False(File.Exists(target));
        Assert.Equal("updated", File.ReadAllText(changed));
        Assert.Equal("preserve", File.ReadAllText(ads + ":other"));
        Assert.Equal(baseline, GuestRecovery.State(data));
        Assert.Throws<InvalidOperationException>(() => plan.Execute(true, null, default));
        Assert.Throws<IOException>(() => CleanupPlan.Personal(control with { Identity="other" }));
        var path = Path.Combine(Path.GetDirectoryName(control.FullPath)!, "explicit.txt");
        File.Copy(control.FullPath, path);
        var dataSet = DiskReader.Scan(Scope.Downloads, null, true, default);
        Assert.Equal(2, dataSet.Duplicates.Count);
        Assert.Equal(2, dataSet.Files.Count);
        Assert.Empty(DiskReader.Scan(Scope.Downloads, null, false, default).Duplicates);
        Assert.NotNull(AppInventory.Read(default));
        File.WriteAllText(path, "test");
        await foreach (var item in machine.Files(Scope.Downloads, default))
            if (item.FullPath == path)
            {
                var cancelled = CleanupPlan.Personal(item);
                Assert.Throws<InvalidOperationException>(() => cancelled.Execute(false, null, default));
                Assert.True(File.Exists(path));
                Assert.Equal(1, CleanupPlan.Personal(item).Execute(true, null, default).Removed);
                break;
            }
        Assert.False(File.Exists(path));
    }
}
