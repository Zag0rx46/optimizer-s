using OptimizerS.Core;

public sealed class StorageBreakdownTests
{
    private static readonly DateTime Cutoff = new(2026, 1, 1);
    private static Entry File(string name, long bytes, int days = 0) =>
        new(name, "", bytes, Cutoff.AddDays(days), name);

    [Fact]
    public void SortedGroupsOnlyCountMeasuredFilesOnce()
    {
        var groups = StorageBreakdown.Build([
            File("a.ZIP", 100_000_000), File("b.7z", 32), File("c.pdf", 20),
            File("download", 5), Entry.Skip("Kilitli")], Cutoff, default);
        Assert.Equal(3, groups.Count);
        Assert.Equal("Arşivler", groups[0].Title);
        Assert.Equal(2, groups[0].Count);
        Assert.Equal(100_000_032, groups[0].Bytes);
        Assert.Equal(1, groups[0].LargeAndOld);
        Assert.Equal(4, groups.Sum(x => x.Count));
        Assert.InRange(groups.Sum(x => x.Percent), 99.99, 100.01);
    }

    [Fact]
    public void SizeAgeAndLastExtensionAreIndependent()
    {
        Assert.True(StorageBreakdown.LargeOld(File("a", 100_000_000), Cutoff));
        Assert.False(StorageBreakdown.LargeOld(File("a", 99_999_999), Cutoff));
        Assert.False(StorageBreakdown.LargeOld(File("a", 100_000_000, 1), Cutoff));
        Assert.Equal("Programlar", StorageBreakdown.Kind("resim.jpg.exe"));
        Assert.Equal("Diğer", StorageBreakdown.Kind("README"));
        Assert.Equal(0, Assert.Single(StorageBreakdown.Build([File("empty", 0)], Cutoff, default)).Percent);
        Assert.Throws<OperationCanceledException>(() => StorageBreakdown.Build([], Cutoff, new(true)));
    }
}
