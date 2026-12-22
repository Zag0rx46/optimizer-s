using OptimizerS.Core;

public class ObservationTests
{
    private static Sample Example(long created, long? bytes) => new(new(17, created), "Reader", bytes, @"C:\Demo\Reader.exe");

    [Fact]
    public void UnknownIsNotZeroAndPidReuseResetsHistory()
    {
        var data = new Observation();
        var first = Assert.Single(data.Add([Example(2, null)]));
        Assert.Null(first.Peak);
        Assert.Equal(1, first.Count);
        data.Add([Example(2, 24)]);
        var last = Assert.Single(data.Add([Example(2, 10)]));
        Assert.Equal(24, last.Peak);
        Assert.Equal(3, last.Count);
        Assert.Empty(data.Add([]));
        Assert.Equal(1, Assert.Single(data.Add([Example(4, 11)])).Count);
    }

    [Fact]
    public void MatchOnlyFullExecutablePathsAndDeduplicate()
    {
        var sample = Example(2, 1);
        var match = new StartupEntry("Alias", "Run", @"C:\demo\reader.exe");
        var sameName = new StartupEntry("Reader", "Startup", @"D:\Demo\Reader.exe");
        Assert.Equal("Run", Observation.StartupSource(sample, [sameName,match,match]));
        Assert.Null(Observation.StartupSource(sample, [sameName]));
        Assert.Null(Observation.StartupSource(sample with { ImagePath = null }, [sameName]));
    }

    [Fact]
    public async Task SamplingIncludesInitialAndFinalReading()
    {
        int calls = 0;
        TimeSpan time = default;
        await Observation.WatchAsync(() => { calls++; return Task.CompletedTask; }, (d, _) =>
        {
            Assert.Equal(TimeSpan.FromSeconds(2), d);
            time += d;
            return Task.CompletedTask;
        }, default, () => time);
        Assert.Equal(TimeSpan.FromSeconds(30), time);
        Assert.Equal(16, calls);
    }

    [Fact]
    public async Task SlowSamplesDoNotPushFinalStartPastDeadline()
    {
        var time = TimeSpan.Zero;
        var starts = new List<double>();
        await Observation.WatchAsync(() =>
        {
            starts.Add(time.TotalSeconds);
            time += TimeSpan.FromMilliseconds(350);
            return Task.CompletedTask;
        }, (wait, _) => { time += wait; return Task.CompletedTask; }, default, () => time);
        Assert.Equal(30, starts.Last());
        Assert.Equal(16, starts.Count);
    }

    [Fact]
    public async Task CancellationStopsBeforeNextRead()
    {
        using var source = new CancellationTokenSource();
        int calls = 0;
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => Observation.WatchAsync(
            () => { calls++; source.Cancel(); return Task.CompletedTask; }, Task.Delay, source.Token));
        Assert.Equal(1, calls);
    }
}
