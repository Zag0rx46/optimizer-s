using OptimizerS.Core;

public sealed class ApplicationMemoryTests
{
    private static Sample Window(int pid, long? size, string? image) => new(new(pid, pid + 3), "Tarayıcı", size, image);
    [Fact]
    public void DistinguishDifferentProgramsWithTheSameName()
    {
        var result = ApplicationMemory.Group([
            Window(1, 100, @"C:\Programlar\Tarayıcı.exe"),
            Window(2, 300, @"c:\programlar\tarayıcı.exe"),
            Window(3, 25, @"D:\Tarayıcı.exe"),
            Window(4, 50, null), Window(5, 200, null)]);
        Assert.Equal(4, result.Count);
        Assert.Equal(400, result[0].Bytes);
        Assert.Equal(2, result[0].Count);
        Assert.Equal(25, result[^1].Bytes);
    }

    [Fact]
    public void PreserveUnknownAndMarkPartialTotals()
    {
        var result = ApplicationMemory.Group([
            Window(1, 100, @"C:\demo.exe"), Window(2, null, @"C:\demo.exe"), Window(3, null, null)]);
        Assert.Equal(2, result.Count);
        Assert.Equal(100, result[0].Bytes);
        Assert.Equal(1, result[0].Missing);
        Assert.Null(result[1].Bytes);
    }

    [Fact]
    public void UnverifiedKeysAndRelativePathsStaySeparate()
    {
        var input = Window(41, 1, @"C:\demo.exe");
        Assert.Equal(4, ApplicationMemory.Group([input, input with { Key = new(42, 0) },
            Window(43, 1, "demo.exe"), Window(44, 1, "demo.exe")]).Count);
    }
}
