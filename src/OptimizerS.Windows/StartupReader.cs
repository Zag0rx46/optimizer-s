using Microsoft.Win32;
using OptimizerS.Core;

namespace OptimizerS.Windows;

public sealed class StartupReader
{
    public IReadOnlyList<StartupEntry> Read()
    {
        var rows = new List<StartupEntry>();
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run");
            if (key != null)
                foreach (string name in key.GetValueNames())
                {
                    var command = key.GetValue(name, null, RegistryValueOptions.DoNotExpandEnvironmentNames) as string;
                    rows.Add(new(name, "Run", ParseImage(command)));
                }
        }
        catch (Exception e) when (Unavailable(e)) { rows.Add(new("Erişilemedi", "Run", null)); }
        try
        {
            const Environment.SpecialFolderOption flags = Environment.SpecialFolderOption.DoNotVerify;
            string path = Environment.GetFolderPath(Environment.SpecialFolder.Startup, flags);
            string profile = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile, flags);
            var expected = Path.Combine(profile, @"AppData\Roaming\Microsoft\Windows\Start Menu\Programs\Startup");
            if (path.Length == 0 || path.StartsWith('\\') || !path.Equals(expected, StringComparison.OrdinalIgnoreCase)
                || new DriveInfo(path).DriveType != DriveType.Fixed) throw new IOException();
            using var lease = new PathGuard.DirectoryLease(path);
            // Never resolve shortcuts, load executables or evaluate command lines.
            foreach (var file in new DirectoryInfo(path).EnumerateFiles())
            {
                if (Inventory.BlockReason(file.Name, file.Attributes, 1) != null) continue;
                rows.Add(new(file.Name, "Klasör",
                    file.Extension.Equals(".exe", StringComparison.OrdinalIgnoreCase) ? file.FullName : null));
            }
        }
        catch (Exception e) when (Unavailable(e)) { rows.Add(new("Erişilemedi", "Klasör", null)); }
        return rows;
    }

    private static bool Unavailable(Exception e) => e is IOException or UnauthorizedAccessException
        or System.Security.SecurityException or ArgumentException;
    internal static string? ParseImage(string? command)
    {
        if (string.IsNullOrWhiteSpace(command)) return null;
        string line = command.Trim();
        string? image;
        if (line.StartsWith('"'))
        {
            int close = line.IndexOf('"', 1);
            if (close < 2 || (close < line.Length - 1 && !char.IsWhiteSpace(line[close + 1]))) return null;
            image = line[1..close];
        }
        else
        {
            if (line.Any(char.IsWhiteSpace)) return null;
            image = line;
        }
        if (image.Length < 7 || !char.IsAsciiLetter(image[0]) || image[1] != ':' || image[2] != '\\' ||
            image.Contains('%') || !image.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)) return null;
        foreach (var part in image[3..].Split('\\'))
            if (part.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0 ||
                Inventory.BlockReason(part, 0, 1) != null) return null;
        return image;
    }
}
