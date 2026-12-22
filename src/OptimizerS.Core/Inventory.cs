namespace OptimizerS.Core;

public enum Scope { Temp, Downloads }

public sealed record Entry(string Name, string FullPath, long Size, DateTime Modified,
    string Identity, string? SkipReason = null)
{
    public FileSnapshot? Snapshot { get; init; }
    public string? Parent { get; init; }
    public static Entry Skip(string reason) => new("", "", 0, default, "", reason);
    // New or unknown failures must not silently make a partial scan comparable.
    public bool OutsideComparison => SkipReason is "Alt klasör" or "Gizli veya sistem öğesi"
        or "Bağlantı veya bulut öğesi" or "Şüpheli dosya adı" or "Devam eden indirme";
}

public static class Inventory
{
    public static bool IsExpected(Scope scope, string profile, string actual, bool fixedNtfs,
        bool knownFolderConflict, IEnumerable<string> syncRoots)
    {
        if (!fixedNtfs || knownFolderConflict || !Path.IsPathFullyQualified(profile) ||
            !char.IsAsciiLetter(profile[0]) || profile[1] != ':') return false;
        string expected = Path.Combine(profile, scope == Scope.Temp ? @"AppData\Local\Temp" : "Downloads");
        return expected.Equals(Path.TrimEndingDirectorySeparator(actual), StringComparison.OrdinalIgnoreCase)
            && !syncRoots.Any(root => Overlap(expected, root));
    }

    public static bool Overlap(string first, string second)
    {
        string a = first.TrimEnd('\\') + "\\", b = second.TrimEnd('\\') + "\\";
        return a.StartsWith(b, StringComparison.OrdinalIgnoreCase) ||
            b.StartsWith(a, StringComparison.OrdinalIgnoreCase);
    }

    // Recall-on-open, pinned/unpinned and recall-on-data-access may mark cloud placeholders.
    public const FileAttributes UnsafePath = FileAttributes.ReparsePoint | FileAttributes.Offline |
        (FileAttributes)0x5C0000;

    public static bool IsDevice(string name)
    {
        string stem = name.Split('.', 2)[0].TrimEnd(' ').ToUpperInvariant();
        if (stem is "NUL" or "CON" or "PRN" or "AUX" or "CONIN$" or "CONOUT$" or "CLOCK$") return true;
        return stem.Length == 4 && (stem[..3] is "COM" or "LPT") && "0123456789¹²³".Contains(stem[3]);
    }

    public static string? BlockReason(string name, FileAttributes attributes, uint links)
    {
        if ((attributes & UnsafePath) != 0) return "Bağlantı veya bulut öğesi";
        if (attributes.HasFlag(FileAttributes.Directory)) return "Alt klasör";
        if ((attributes & (FileAttributes.Hidden | FileAttributes.System | FileAttributes.Device)) != 0)
            return "Gizli veya sistem öğesi";
        if (links != 1) return "Bağlantı sayısı doğrulanamadı";
        if (string.IsNullOrWhiteSpace(name) || name.Length > 255 || IsDevice(name) || name is "." or ".." ||
            name.EndsWith('.') || name.EndsWith(' ') || name.IndexOfAny(['\\', '/', ':']) >= 0 ||
            name.Any(c => char.IsControl(c) || char.GetUnicodeCategory(c) == System.Globalization.UnicodeCategory.Format))
            return "Şüpheli dosya adı";
        return Path.GetExtension(name).ToLowerInvariant() is ".part" or ".partial" or ".crdownload" or ".download"
            ? "Devam eden indirme" : null;
    }
}
