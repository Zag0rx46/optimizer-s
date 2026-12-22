using OptimizerS.Core;

public class ClosePolicyTests
{
    static readonly WindowTarget Normal = new(new(142, 701), "Örnek", 10, 7, 2, true, true, true, true, true, TargetKind.InteractiveApp);
    sealed class Windows(WindowTarget? current, CloseResult result = CloseResult.Closed) : IClosePort
    {
        public WindowTarget? Current = current;
        public List<WindowTarget> Sent { get; } = [];
        public WindowTarget? Inspect(ProcessKey key) => Current;
        public CloseResult RequestClose(WindowTarget verified) { Sent.Add(verified); return result; }
    }

    [Fact]
    public void OnlyVerifiedForegroundClassWithSingleMainWindow()
    {
        Assert.True(ClosePolicy.CanRequestClose(Normal));
        Assert.False(ClosePolicy.CanRequestClose(null));
        foreach (var kind in Enum.GetValues<TargetKind>().Where(k => k != TargetKind.InteractiveApp))
            Assert.False(ClosePolicy.CanRequestClose(Normal with { Kind = kind }));
        foreach (var denied in new[] {
            Normal with { Visible = false }, Normal with { Enabled = false }, Normal with { SameUser = false },
            Normal with { SameSession = false }, Normal with { SoleMainWindow = false }, Normal with { SessionId = 0 },
            Normal with { Window = 0 }, Normal with { Thread = 0 }, Normal with { Key = new(0, 9) },
            Normal with { Key = new(19, 0) }, Normal with { App = "" } })
            Assert.False(ClosePolicy.CanRequestClose(denied));
    }

    [Fact]
    public void NeverPromptForBlockedOrStaleTarget()
    {
        var port = new Windows(null);
        var blocked = Normal with { Kind = TargetKind.Security };
        Assert.Equal(CloseResult.Blocked, ClosePolicy.Request(blocked, port, _ => throw new Exception()));
        Assert.Equal(CloseResult.Changed, ClosePolicy.Request(Normal, port, _ => throw new Exception()));
        Assert.Empty(port.Sent);
    }

    [Fact]
    public void RevalidateAfterConfirmationIncludingPidReuseAndWindowOwner()
    {
        foreach (var changed in new WindowTarget?[] { null, Normal with { Window = 19 }, Normal with { Key = new(142, 702) },
            Normal with { SameUser = false }, Normal with { Thread = 8 }, Normal with { Kind = TargetKind.Sync },
            Normal with { SessionId = 6 }, Normal with { Visible = false }, Normal with { App = "Farklı" } })
        {
            var port = new Windows(Normal);
            Assert.Equal(CloseResult.Changed, ClosePolicy.Request(Normal, port, _ => { port.Current = changed; return true; }));
            Assert.Empty(port.Sent);
        }
    }

    [Fact]
    public void CancelEvenWhileConfirming()
    {
        var port = new Windows(Normal);
        using var stop = new CancellationTokenSource();
        Assert.Equal(CloseResult.Cancelled, ClosePolicy.Request(Normal, port, _ => false));
        Assert.Equal(CloseResult.Cancelled, ClosePolicy.Request(Normal, port, _ => { stop.Cancel(); return true; }, stop.Token));
        Assert.Empty(port.Sent);
    }

    [Theory]
    [InlineData(CloseResult.Sent)]
    [InlineData(CloseResult.Timeout)]
    [InlineData(CloseResult.Tray)]
    [InlineData(CloseResult.StillRunning)]
    [InlineData(CloseResult.Closed)]
    [InlineData(CloseResult.Rejected)]
    public void OneConfirmationOneRequestAndNoForcedRetry(CloseResult result)
    {
        int prompts = 0;
        var port = new Windows(Normal, result);
        Assert.Equal(result, ClosePolicy.Request(Normal, port, choice => { prompts++; return choice == Normal; }));
        Assert.Equal(1, prompts);
        Assert.Equal(Normal, Assert.Single(port.Sent));
    }
}
