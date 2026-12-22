using System.Globalization;

namespace OptimizerS.Core;

public sealed record InstalledApp(string Name, string Publisher, string Version, DateTime? Date,
    long? Bytes, string Kind, bool Removable)
{
    public string Amount => ByteSize.Format(Bytes);
    public static InstalledApp? From(string? name, string? publisher, string? version, string? date,
        int? kb, bool msi, bool component, bool noRemove)
    {
        static string? Clean(string? text) => text is not {Length: > 0 and <= 256} ||
            text.Any(c => char.IsControl(c) || char.GetUnicodeCategory(c) == UnicodeCategory.Format)
            ? null : text.Trim();
        string? title = Clean(name);
        if (component || string.IsNullOrEmpty(title)) return null;
        return new(title, Clean(publisher) ?? "—", Clean(version) ?? "—",
            DateTime.TryParseExact(date, "yyyyMMdd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var dt) ? dt : null,
            kb > 0 ? kb * 1024L : null, msi ? "MSI" : "Win32", !noRemove);
    }
}

public sealed record Duplicate(int Group, Entry File);
public static class Explorer
{
    public static string Category(string name) => Path.GetExtension(name).ToLowerInvariant() switch
    {
        ".exe" or ".msi" or ".msix" => "Kurulum",
        ".zip" or ".7z" or ".rar" or ".tar" or ".gz" => "Arşiv",
        ".mp4" or ".mov" or ".mkv" or ".avi" => "Video",
        ".png" or ".jpg" or ".jpeg" or ".webp" or ".gif" => "Görsel",
        ".pdf" or ".txt" or ".docx" or ".xlsx" or ".pptx" => "Belge",
        ".iso" or ".vhd" or ".vhdx" => "Disk görüntüsü",
        _ => "Diğer"
    };

    public static bool Matches(Entry file, long minMb, DateTime? latest, string category) =>
        file.SkipReason == null && file.Size / 1_000_000 >= minMb &&
        (latest == null || file.Modified <= latest) && (category == "Tümü" || Category(file.Name) == category);

    public static List<Duplicate> Duplicates(IEnumerable<Entry> source, Func<Entry,string?> hash, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        List<Duplicate> result = [];
        int group = 0;
        var candidates = source.Where(f => f.SkipReason == null && f.Size > 0 && f.Identity.Length != 0)
            .DistinctBy(f => f.Identity).GroupBy(f => f.Size).Where(g => g.Count() > 1);
        foreach (var size in candidates)
        {
            var buckets = new Dictionary<string,List<Entry>>();
            foreach (var file in size)
            {
                token.ThrowIfCancellationRequested();
                if (hash(file) is not { Length: > 0 } digest) continue;
                if (!buckets.TryGetValue(digest, out var items)) buckets.Add(digest, items = []);
                items.Add(file);
            }
            foreach (var items in buckets.Values.Where(list => list.Count > 1))
            {
                group++;
                result.AddRange(items.Select(f => new Duplicate(group,f)));
            }
        }
        return result;
    }
}
