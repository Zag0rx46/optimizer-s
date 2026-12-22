public class PerformanceTests
{
    [Fact]
    public void SlowTailMustFailEvenWhenMeanIsLow()
    {
        var times = Enumerable.Repeat(10d, 18).Concat([1501d, 1600d]);
        Assert.Equal(1501d, Performance.P95(times));
        Assert.False(Performance.Meets(times, 1500));
    }

    [Fact]
    public void RequireEnoughNonNegativeSamples()
    {
        Assert.False(Performance.Meets([10], 1500));
        Assert.False(Performance.Meets(Enumerable.Repeat(-1d, 20), 1500));
        Assert.True(Performance.Meets(Enumerable.Repeat(1500d, 20), 1500));
    }
}
