namespace OptimizerS.Core;

public sealed record StorageGroup(string Title, int Count, long Bytes, int LargeAndOld, double Percent);

public static class StorageBreakdown
{
    public const long Large = 100_000_000;
    public static bool LargeOld(Entry file, DateTime cutoff) =>
        file.SkipReason == null && file.Size >= Large && file.Modified <= cutoff;

    // Display groups only. An extension never authorizes a move.
    public static string Kind(string name) => Path.GetExtension(name).ToLowerInvariant() switch
    {
        ".zip" or ".rar" or ".7z" or ".gz" or ".tar" or ".bz2" or ".xz" => "Arşivler",
        ".exe" or ".msi" or ".msix" or ".appx" or ".msixbundle" => "Programlar",
        ".mp4" or ".mkv" or ".mov" or ".avi" or ".webm" or ".wmv" => "Videolar",
        ".pdf" or ".txt" or ".csv" or ".doc" or ".docx" or ".xls" or ".xlsx" or ".ppt" or ".pptx" => "Belgeler",
        ".png" or ".bmp" or ".gif" or ".jpg" or ".jpeg" or ".webp" or ".heic" or ".svg" => "Görseller",
        ".mp3" or ".m4a" or ".wav" or ".flac" or ".ogg" or ".aac" => "Ses",
        ".iso" or ".vhd" or ".vhdx" => "Disk kalıpları",
        _ => "Diğer"
    };

    public static IReadOnlyList<StorageGroup> Build(IEnumerable<Entry> entries, DateTime cutoff, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        var groups = new Dictionary<string, (int Count, long Size, int Both)>();
        long total = 0;
        foreach (var entry in entries)
        {
            token.ThrowIfCancellationRequested();
            if (entry.SkipReason != null || entry.Size < 0) continue;
            string kind = Kind(entry.Name);
            var previous = groups.GetValueOrDefault(kind);
            total = checked(total + entry.Size);
            groups[kind] = (previous.Count + 1, previous.Size + entry.Size,
                previous.Both + (LargeOld(entry, cutoff) ? 1 : 0));
        }
        return groups.Select(p => new StorageGroup(p.Key, p.Value.Count, p.Value.Size, p.Value.Both,
            total == 0 ? 0 : 100d * p.Value.Size / total)).OrderByDescending(g => g.Bytes).ThenBy(g => g.Title).ToArray();
    }
}
