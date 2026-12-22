using OptimizerS.Core;

public class DiskComparisonTests
{
    private static Entry File(string id, long size, string name = "a") => new(name, "", size, default, id);

    [Fact]
    public void OnlyCompletedInventoriesBecomeBaselines()
    {
        Assert.Null(DiskComparison.Build(null, [File("1", 5)], false));
        var first = DiskComparison.Build(null, [File("1", 5)], true)!;
        Assert.False(first.HasPrevious);
        Assert.Empty(first.Changes);
        Assert.Null(DiskComparison.Build(first.Sizes, [File("1", 30)], false));
        Assert.Equal(5, first.Sizes["1"]);
    }

    [Fact]
    public void IdentitySurvivesRenameButNotReplacement()
    {
        var old = DiskComparison.Build(null, [File("1", 10), File("2", 70, "b"), File("3", 12, "c")], true)!;
        var next = DiskComparison.Build(old.Sizes,
            [File("1", 40, "renamed"), File("4", 70, "b"), File("3", 10, "c")], true)!;
        Assert.True(next.HasPrevious);
        Assert.Equal(1, next.Missing);
        Assert.Collection(next.Changes,
            a => { Assert.Equal("renamed", a.Name); Assert.Equal(30, a.Delta); },
            b => { Assert.Equal("c", b.Name); Assert.Equal(-2, b.Delta); },
            c => { Assert.Equal("b", c.Name); Assert.Null(c.Delta); });
    }

    [Fact]
    public void InvalidMetadataBlocksComparison()
    {
        Assert.Null(DiskComparison.Build(null, [File("", 1)], true));
        Assert.Null(DiskComparison.Build(null, [File("id", -1)], true));
        Assert.Null(DiskComparison.Build(null, [File("id", 1), File("id", 2)], true));
        Assert.Null(DiskComparison.Build(null, [Entry.Skip("unknown")], true));
    }

    [Fact]
    public void EmptyScopeIsValidAndUnchangedRowsAreOmitted()
    {
        var before = DiskComparison.Build(null, [File("id", 1)], true)!;
        Assert.Empty(DiskComparison.Build(before.Sizes, [File("id", 1)], true)!.Changes);
        Assert.Equal(1, DiskComparison.Build(before.Sizes, [], true)!.Missing);
    }
}
