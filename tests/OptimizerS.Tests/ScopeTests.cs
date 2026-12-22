using OptimizerS.Core;

public class ScopeTests
{
    private const string Profile = @"C:\Users\Örnek";
    private const string Root = Profile + @"\Downloads";

    [Theory]
    [InlineData(Root, true)]
    [InlineData(Profile + @"\downloads", true)]
    [InlineData(Profile + @"\Downloads-2", false)]
    [InlineData(Profile + @"\Desktop", false)]
    [InlineData(Profile + @"\Downloads\..\Documents", false)]
    [InlineData(@"\\server\share", false)]
    [InlineData(@"D:\Downloads", false)]
    public void OnlyDefaultDirectLocation(string path, bool expected) =>
        Assert.Equal(expected, Inventory.IsExpected(Scope.Downloads, Profile, path, true, false, []));

    [Fact]
    public void RefuseSyncOverlapRedirectedTempAndAmbiguousRoots()
    {
        Assert.False(Inventory.IsExpected(Scope.Downloads, Profile, Root, false, false, []));
        Assert.False(Inventory.IsExpected(Scope.Downloads, Profile, Root, true, true, []));
        Assert.False(Inventory.IsExpected(Scope.Downloads, Profile, Root, true, false, [Profile]));
        Assert.False(Inventory.IsExpected(Scope.Downloads, Profile, Root, true, false, [Root + @"\Sync"]));
        Assert.True(Inventory.IsExpected(Scope.Downloads, Profile, Root, true, false, [Root+"2"]));
        Assert.False(Inventory.IsExpected(Scope.Temp, Profile, Root, true, false, []));
        Assert.True(Inventory.IsExpected(Scope.Temp, Profile, Profile+@"\AppData\Local\Temp\", true, false, []));
    }

    [Theory]
    [InlineData("arşiv.pdf", 0, 1, true)]
    [InlineData("NUL.txt", 0, 1, false)]
    [InlineData("cOn", 0, 1, false)]
    [InlineData("COM1.log", 0, 1, false)]
    [InlineData("LPT² .doc", 0, 1, false)]
    [InlineData("AUX.zip", 0, 1, false)]
    [InlineData("CONIN$", 0, 1, false)]
    [InlineData("COM10.pdf", 0, 1, true)]
    [InlineData("image.jpg", 0, 2, false)]
    [InlineData("x.exe", 0, 0, false)]
    [InlineData("ara.CRDOWNLOAD", 0, 1, false)]
    [InlineData("geçici.part", 0, 1, false)]
    [InlineData("mask\u202Etxt", 0, 1, false)]
    [InlineData("..\\x", 0, 1, false)]
    [InlineData("x:alt", 0, 1, false)]
    [InlineData("d", 16, 1, false)]
    [InlineData("link", 1024, 1, false)]
    [InlineData("sys", 4, 1, false)]
    [InlineData("hidden", 2, 1, false)]
    [InlineData("offline", 4096, 1, false)]
    [InlineData("recall", 0x40000, 1, false)]
    [InlineData("cloud", 0x400000, 1, false)]
    public void OnlyOrdinaryFiles(string name, int attr, int count, bool allowed) =>
        Assert.Equal(allowed, Inventory.BlockReason(name, (FileAttributes)attr, (uint)count) is null);

    [Fact]
    public void VeryLongNameIsSkipped() =>
        Assert.NotNull(Inventory.BlockReason(new string('x', 256), 0, 1));
}
