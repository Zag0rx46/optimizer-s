using OptimizerS.Windows;

public class ProcessTests
{
    [IsolatedFact]
    public void InvalidStartupImagesAreNeverTreatedAsLocalPrograms()
    {
        foreach (var image in new[] { @"C:\demo.exe:other.exe", @"C:\Tools\..\demo.exe",
            @"C:\tools.\demo.exe", @"C:\AUX\demo.exe", "C:\\bad\u202e.exe", @"C:\app.exe ""arg""" })
            Assert.Null(StartupReader.ParseImage(image));
        Assert.Null(new Machine().StartupPublisher(@"\\not-local\demo.exe"));
        Assert.Null(new Machine().StartupPublisher(@"C:\fake.exe"" ""another.exe"));
    }

    [IsolatedFact]
    public void SelfHasVerifiedIdentityAndMemory()
    {
        var sample = Assert.Single(new ProcessReader().Snapshot(), s => s.Key.Pid == Environment.ProcessId);
        Assert.True(sample.Key.CreationTime > 0);
        Assert.True(sample.PrivateBytes > 0);
        Assert.Equal(Environment.ProcessPath, sample.ImagePath, ignoreCase: true);
        Assert.Null(StartupReader.ParseImage(@"C:\Some Folder\Tool.exe -arg"));
        Assert.Equal(@"C:\Some Folder\Tool.exe", StartupReader.ParseImage("\"C:\\Some Folder\\Tool.exe\" -arg"));
        Assert.Null(StartupReader.ParseImage(@"\\remote\share\demo.exe"));
    }
}
