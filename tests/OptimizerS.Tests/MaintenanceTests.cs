using OptimizerS.Core;

public class MaintenanceTests
{
    private static readonly DateTime Now = new(2026, 12, 15, 0, 0, 0, DateTimeKind.Utc);
    private static readonly long Old = Now.AddDays(-31).ToFileTimeUtc();
    private static readonly FileSnapshot Pad = new("tmpF21A.tmp", "id", 1024, Old, Old, Old, FileAttributes.Temporary);

    [Fact]
    public void OnlyOldTemporaryPaddingWithExplicitWindowsFlagQualifies()
    {
        Assert.True(Maintenance.PaddingCandidate(Pad, Now));
        foreach (var invalid in new[] { Pad with { Name="invoice.tmp" }, Pad with { Name="tmpAB12.exe" },
            Pad with { Links=2 }, Pad with { Attributes=FileAttributes.Archive }, Pad with { Attributes=Pad.Attributes | FileAttributes.Offline },
            Pad with { Written=Now.ToFileTimeUtc() }, Pad with { Size=long.MaxValue } })
            Assert.False(Maintenance.PaddingCandidate(invalid, Now));
        Assert.True(Maintenance.IsPadding([0,0,0,0]));
        Assert.False(Maintenance.IsPadding([0,0,1,0]));
    }

    [Fact]
    public void OneReviewCannotBeReusedOrConvertedToAnotherOperation()
    {
        var review = new Maintenance(CareAction.Temp, "chain", [Pad]);
        Assert.False(review.Start(CareAction.Permanent, true));
        Assert.False(review.Start(CareAction.Temp, false));
        Assert.True(review.Start(CareAction.Temp, true));
        Assert.False(review.Start(CareAction.Temp, true));
        Assert.True(review.Current("chain", Pad, default));
        Assert.False(review.Current("other", Pad, default));
        Assert.False(review.Current("chain", Pad with { Changed = 22 }, default));
        Assert.False(review.Current("chain", Pad, new CancellationToken(true)));
    }
}
