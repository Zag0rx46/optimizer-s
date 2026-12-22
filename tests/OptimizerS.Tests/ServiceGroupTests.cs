using OptimizerS.Core;

public class ServiceGroupTests
{
    private static readonly Sample Host = new(new(333, 11), "Host", 80L << 20);
    private static readonly ServiceRow One = new("svc", "Service", "Çalışıyor", 333);

    [Fact]
    public void SharedHostCountsOnlyOnce()
    {
        var rows = ServiceGroups.Bind([One, One with { Name = "svc2" }, One with { Name = "svc3" }], [Host], [Host]);
        Assert.Equal(3, rows.Count);
        Assert.Equal(80L << 20, rows.Sum(x => x.Bytes));
        Assert.All(rows, x => Assert.Equal(3, x.Members));
    }

    [Theory]
    [InlineData(0,11)]
    [InlineData(333,0)]
    [InlineData(333,12)]
    public void IgnoreStoppedOrReusedPid(int pid, long created)
    {
        var row = Assert.Single(ServiceGroups.Bind([One with { Pid = pid }], [Host],
            [Host with { Key = new(333, created) }]));
        Assert.Null(row.Bytes);
    }

    [Fact]
    public void MissingOrUnverifiedDoesNotMeanThirdParty()
    {
        var info = new ServiceDetails("", "", "", "", null);
        Assert.False(info.ThirdParty);
        Assert.False((info with { Publisher = "Microsoft Corporation" }).ThirdParty);
        Assert.True((info with { Publisher = "Demo Ltd." }).ThirdParty);
        Assert.Null(Assert.Single(ServiceGroups.Bind([One], [Host], [])).Bytes);
    }
}
