using OptimizerS.Core;
using OptimizerS.Windows;

// Separate from the C: negative-control suite. A new offline account and disposable
// profile volume are required. Never redirect a known folder in the product.
internal static class KnownProfileProof
{
    internal static bool IsDedicated()
    {
        var disk = new DriveInfo("P");
        string user = Environment.UserName, root = PathGuard.ProfilePath;
        return new IsolatedFactAttribute().Skip == null && user.StartsWith("OsProof05", StringComparison.OrdinalIgnoreCase)
            && disk.VolumeLabel == "OSProfile05" && disk.DriveFormat == "NTFS" && disk.TotalSize <= 512L << 20
            && disk.DriveType == DriveType.Fixed && root.Equals(@"P:\" + user, StringComparison.OrdinalIgnoreCase)
            && Environment.GetFolderPath(Environment.SpecialFolder.UserProfile).Equals(root, StringComparison.OrdinalIgnoreCase);
    }

    internal static async Task<int> Run(bool ui, bool permanent = false)
    {
        int stage = 151;
        try
        {
            if (!IsDedicated()) return stage;
            string root = PathGuard.ProfilePath;
            stage++;
            string inbox = PathGuard.Resolve(Scope.Downloads);
            string vault = Path.Combine(root, ProfileVault.Folder);
            if (inbox != Path.Combine(root, "Downloads") || Directory.Exists(vault) ||
                Directory.EnumerateFileSystemEntries(inbox).Any()) return stage;
            using var ancestors = new PathGuard.DirectoryLease(inbox);
            stage++;
            string run = Guid.NewGuid().ToString("N");
            string outer = Directory.CreateDirectory(Path.Combine(root, "Control-" + run)).FullName;
            var marker = Path.Combine(outer, "outside");
            File.WriteAllText(marker, run);
            var baseline = GuestRecovery.State(marker);
            Assert.Equal(0, IsolationTests.Register(Directory.CreateDirectory(Path.Combine(outer, "Cloud")).FullName));
            stage++;
            NtfsVault.RequireLocal(root);
            NtfsVault.RequireLocal(inbox);
            var machine = new Machine();
            Assert.Throws<NewVaultRequired>(() => machine.OpenVault(false));
            stage++;
            var path = Path.Combine(inbox, run + ".txt");
            using (var output = new FileStream(path, FileMode.CreateNew, FileAccess.Write))
            {
                output.Write(System.Security.Cryptography.RandomNumberGenerator.GetBytes(2048));
                output.Flush(true);
            }
            var original = GuestRecovery.State(path);
            if (ui)
            {
                int result = PackagedRecovery.Run(path, vault, permanent);
                Assert.Equal(baseline, GuestRecovery.State(marker));
                return result;
            }
            async Task<Entry> Pick()
            {
                List<Entry> files = [];
                await foreach (var entry in machine.Files(Scope.Downloads, default))
                    if (entry.FullPath == path) files.Add(entry);
                return Assert.Single(files);
            }
            var scan = await Pick();
            stage = 210;
            await MaintenanceProof.Run(machine, scan);
            Assert.Equal(original, GuestRecovery.State(path));
            Assert.Equal(baseline, GuestRecovery.State(marker));
            stage = 155;
            stage++;
            using (var session = machine.OpenVault(true))
            {
                Assert.Equal(vault, session.Folder);
                Assert.True(session.Review([scan]));
                stage++;
                var item = Assert.Single((await session.Move(true, default))!.Items);
                stage = 222;
                Assert.Equal(Outcome.Stored, item.Outcome);
                stage = 223;
                Assert.False(File.Exists(path));
                stage = 224;
                var held = GuestRecovery.State(Path.Combine(vault, $"{item.Id:N}.held"));
                stage = 225;
                Assert.Equal(original.Item1, held.Item1);
                stage = 226;
                Assert.Equal(original.Item2, held.Item2);
                stage = 227;
                Assert.Equal(original.Item3, held.Item3);
            }
            stage = 158;
            using (var session = machine.OpenVault(false))
            {
                var row = Assert.Single(session.List(default));
                Assert.True(row.Available);
                Assert.Equal(Outcome.Restored, (await session.Restore(row, true, default))!.Outcome);
            }
            Assert.Equal(original, GuestRecovery.State(path));
            Assert.Equal(baseline, GuestRecovery.State(marker));
            stage++;
            using (var session = machine.OpenVault(false))
            {
                Assert.True(session.Review([await Pick()]));
                Assert.Equal(0, IsolationTests.Register(inbox));
                var blocked = Assert.Single((await session.Move(true, default))!.Items);
                Assert.NotEqual(Outcome.Stored, blocked.Outcome);
            }
            Assert.Equal(original, GuestRecovery.State(path));
            Assert.Equal(baseline, GuestRecovery.State(marker));
            return 205;
        }
        catch { return stage; }
    }
}
