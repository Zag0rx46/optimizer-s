namespace OptimizerS.Core;

public enum CareAction { Temp, Permanent }
public enum CareRisk { Regenerable, Personal, Sensitive, Protected }

public sealed class Maintenance(CareAction action, string chain, IEnumerable<FileSnapshot> targets,
    TimeProvider? time = null)
{
    private readonly Approval approval = new(time);
    private readonly FileSnapshot[] files = targets.ToArray();
    private readonly long created = (time ?? TimeProvider.System).GetTimestamp();
    private ApprovedBatch? batch;
    private int started;

    public bool Start(CareAction requested, bool confirmed)
    {
        if (!confirmed || requested != action || !Enum.IsDefined(requested) ||
            (time ?? TimeProvider.System).GetElapsedTime(created) >= TimeSpan.FromMinutes(2) ||
            Interlocked.Exchange(ref started, 1) != 0) return false;
        var id = approval.Begin(new("local", chain, action.ToString()), files);
        batch = approval.Create(id, files, true);
        return batch?.Take() == true;
    }

    public bool Current(string parent, FileSnapshot item, CancellationToken token) =>
        !token.IsCancellationRequested && batch is { Current: true } && chain == parent &&
        (time ?? TimeProvider.System).GetElapsedTime(created) < TimeSpan.FromMinutes(2) && files.Contains(item);

    public static bool PaddingCandidate(FileSnapshot file, DateTime utc)
    {
        var cutoff = utc.AddDays(-30).ToFileTimeUtc();
        return Approval.Valid(file) && file.Size is >= 0 and <= 16_777_216 &&
            (file.Attributes & ~FileAttributes.Archive) == FileAttributes.Temporary &&
            file.Written <= cutoff && file.Created <= cutoff &&
            file.Name.Length == 11 && file.Name.StartsWith("tmp", StringComparison.OrdinalIgnoreCase) &&
            file.Name.EndsWith(".tmp", StringComparison.OrdinalIgnoreCase) &&
            file.Name.AsSpan(3,4).IndexOfAnyExcept("0123456789abcdefABCDEF") < 0;
    }

    public static bool IsPadding(ReadOnlySpan<byte> data) => !data.ContainsAnyExcept((byte)0);
}
