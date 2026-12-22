using OptimizerS.Core;

public class ExplorerTests
{
    private static readonly DateTime Now = new(2026,10,7);
    private static Entry File(string name, string id, long size = 1024) =>
        new(name, @"C:\Synthetic\" + name, size, Now.AddDays(-100), id);

    [Fact]
    public void ProgramListingFiltersSystemComponentsAndUsesReportedUnits()
    {
        var item = InstalledApp.From(" Demo ", "Publisher", "1.2", "20260522", 2048, true, false, false);
        Assert.NotNull(item);
        Assert.Equal(2097152, item.Bytes);
        Assert.Equal("Demo", item.Name);
        Assert.Null(InstalledApp.From("System", null, null, null, 1, false, true, false));
        Assert.Null(InstalledApp.From("bad\nline", null, null, null, 1, false, false, false));
        Assert.False(InstalledApp.From("Demo", null, null, null, -1, false, false, true)!.Removable);
    }

    [Fact]
    public void SameSizeIsNotAContentMatchAndOnePhysicalIdCountsOnce()
    {
        var files = new[] { File("a","1"), File("b","2"), File("other","3"), File("link","1"), File("single","4",500) };
        var reads = new List<string>();
        var result = Explorer.Duplicates(files, file =>
        {
            reads.Add(file.Name);
            return file.Name == "other" ? "different" : "same";
        }, default);
        Assert.Equal(2, result.Count);
        Assert.Equal(3, reads.Count);
        Assert.DoesNotContain("single", reads);
        Assert.Throws<OperationCanceledException>(() => Explorer.Duplicates(files, _ => "same", new(true)));
    }

    [Fact]
    public void CombinedFiltersUseModificationDateAndDecimalSizes()
    {
        var file = File("setup.msi", "1", 500_000_000);
        Assert.True(Explorer.Matches(file,500,Now.AddDays(-90),"Kurulum"));
        Assert.False(Explorer.Matches(file,501,Now,"Kurulum"));
        Assert.False(Explorer.Matches(file,0,Now.AddDays(-180),"Kurulum"));
        Assert.False(Explorer.Matches(file,0,Now,"Arşiv"));
        Assert.False(Explorer.Matches(file with {SkipReason="Kilitli"},0,Now,"Tümü"));
    }
}
