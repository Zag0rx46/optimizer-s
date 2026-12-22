namespace OptimizerS.Core;

public enum TargetKind { Unknown, InteractiveApp, Critical, Service, Security, Backup, Sync, Self }
public enum CloseResult { Blocked, Cancelled, Changed, Sent, Closed, StillRunning, Tray, Rejected, Timeout, Unknown }

public sealed record WindowTarget(ProcessKey Key, string App, nint Window, uint Thread, int SessionId,
    bool SameUser, bool SameSession, bool Visible, bool Enabled, bool SoleMainWindow, TargetKind Kind);

public interface IClosePort
{
    WindowTarget? Inspect(ProcessKey key);
    CloseResult RequestClose(WindowTarget verified);
}

public static class ClosePolicy
{
    public static bool CanRequestClose(WindowTarget? target) => target is
    {
        Kind: TargetKind.InteractiveApp, SameUser: true, SameSession: true, SessionId: > 0,
        Visible: true, Enabled: true, SoleMainWindow: true, Thread: > 0,
        Key: { Pid: > 0, CreationTime: > 0 }
    } && target.Window != 0 && !string.IsNullOrWhiteSpace(target.App);

    public static CloseResult Request(WindowTarget selected, IClosePort port, Func<WindowTarget, bool> confirm,
        CancellationToken ct = default)
    {
        if (ct.IsCancellationRequested) return CloseResult.Cancelled;
        if (!CanRequestClose(selected)) return CloseResult.Blocked;
        if (port.Inspect(selected.Key) != selected) return CloseResult.Changed;
        if (ct.IsCancellationRequested || !confirm(selected) || ct.IsCancellationRequested)
            return CloseResult.Cancelled;
        if (port.Inspect(selected.Key) != selected) return CloseResult.Changed;
        // The adapter must bind the verified window again before a single dispatch.
        return ct.IsCancellationRequested ? CloseResult.Cancelled : port.RequestClose(selected);
    }
}
