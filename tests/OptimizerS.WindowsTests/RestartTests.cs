using System.Diagnostics;

public sealed class RestartTests
{
    [IsolatedFact]
    public async Task WorkerExitAfterRenameLeavesOneCopyAndRequiresReview()
    {
        var run = Guid.NewGuid();
        Assert.Equal(73, await Worker("interrupt", run));
        Assert.Equal(43, await Worker("inspect", run));
    }

    [IsolatedFact]
    public async Task IndependentWorkerCanRestoreCompletedRecord()
    {
        var run = Guid.NewGuid();
        Assert.Equal(41, await Worker("store", run));
        Assert.Equal(42, await Worker("restore", run));
    }

    private static async Task<int> Worker(string stage, Guid run)
    {
        string sdk = Environment.GetEnvironmentVariable("DOTNET_ROOT") ?? throw new IOException();
        var start = new ProcessStartInfo(Path.Combine(sdk, "dotnet.exe"))
        {
            UseShellExecute = false, CreateNoWindow = true,
            ArgumentList = { typeof(RestartTests).Assembly.Location, stage, run.ToString("N") }
        };
        using var process = Process.Start(start)!;
        await process.WaitForExitAsync().WaitAsync(TimeSpan.FromSeconds(30));
        return process.ExitCode;
    }
}
