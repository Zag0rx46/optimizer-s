using OptimizerS.Core;

namespace OptimizerS.App;

// This session has no reference to IMachine, Windows handles or the user's inventory.
internal sealed class TrialSession : IRecoveryVolume, IRecoveryJournal, IClosePort
{
    internal static readonly RootPair Roots = new("sample-volume", "demo-downloads", "demo-recovery");
    public readonly Approval Approval = new();
    public RecoveryStore Store { get; }
    private readonly Dictionary<Guid, RecoveryRecord> journal = [];
    private readonly Dictionary<Guid, FileSnapshot> saved = [];
    private readonly Dictionary<string, FileSnapshot> originals = [];
    private readonly List<WindowTarget> windows = [];
    public FileSnapshot[] Originals => originals.Values.OrderByDescending(f => f.Size).ToArray();
    public HeldFile[] Stored => saved.Select(pair => new HeldFile(pair.Key, pair.Value)).ToArray();
    public TrialApp[] Windows => windows.Select(w => new TrialApp(w)).ToArray();

    public TrialSession()
    {
        Store = new RecoveryStore(this, this);
        void Add(string name, long size)
        {
            originals.Add(name, new(name, Guid.NewGuid().ToString("N"), size, 1, 2, 3));
        }
        Add("Tasarım arşivi.zip", 824_000_000);
        Add("Kurulum paketi.exe", 176_000_000);
        Add("Gezi rehberi.pdf", 4_500_000);
        void Window(int id, string name, TargetKind kind = TargetKind.InteractiveApp)
        {
            windows.Add(new(new(id, id), name, id, (uint)id, 1, true, true, true, true, true, kind));
        }
        Window(1, "Notlar");
        Window(2, "Metin düzenleyici");
        Window(3, "Müzik çalar");
        Window(4, "Yedekleme", TargetKind.Backup);
    }

    public void AppendAndFlush(RecoveryRecord record) => journal[record.Id] = record;
    public RecoveryRecord? Latest(Guid id) => journal.GetValueOrDefault(id);

    public Location Locate(RecoveryRecord item)
    {
        if (item.Roots != Roots) return Location.Ambiguous;
        var source = originals.GetValueOrDefault(item.File.Name);
        var vault = saved.GetValueOrDefault(item.Id);
        if (source == item.File && vault == null) return Location.OriginalOnly;
        if (source == null && vault == item.File) return Location.VaultOnly;
        return Location.Ambiguous;
    }

    public IBoundFile Bind(RecoveryRecord item, bool restoring) => new Bound(this, item, restoring);
    private sealed class Bound(TrialSession memory, RecoveryRecord item, bool restore) : IBoundFile
    {
        public bool Matches() => memory.Locate(item) == (restore ? Location.VaultOnly : Location.OriginalOnly);
        public FileSnapshot RenameWithoutReplace(Func<bool> current)
        {
            if (!Matches() || !current()) throw new System.IO.IOException();
            if (restore)
            {
                memory.originals.Add(item.File.Name, item.File);
                memory.saved.Remove(item.Id);
            }
            else
            {
                memory.saved.Add(item.Id, item.File);
                memory.originals.Remove(item.File.Name);
            }
            return item.File;
        }
        public void Dispose() { }
    }

    public WindowTarget? Inspect(ProcessKey key) => windows.Find(w => w.Key == key);
    public CloseResult RequestClose(WindowTarget verified)
    {
        if (!ClosePolicy.CanRequestClose(verified) || Inspect(verified.Key) != verified) return CloseResult.Changed;
        if (verified.Key.Pid == 2) return CloseResult.Rejected;
        if (verified.Key.Pid == 3)
        {
            windows[windows.IndexOf(verified)] = verified with { Visible = false };
            return CloseResult.Tray;
        }
        windows.Remove(verified);
        return Inspect(verified.Key) == null ? CloseResult.Closed : CloseResult.Sent;
    }
}

internal sealed record HeldFile(Guid Id, FileSnapshot File)
{
    public string Name => File.Name;
    public string Size => Format.Size(File.Size);
}
internal sealed record TrialApp(WindowTarget Target)
{
    public string Name => Target.App;
    public bool Eligible => ClosePolicy.CanRequestClose(Target);
    public string Description => !Target.Visible ? "Sistem tepsisinde çalışıyor" : Target.Key.Pid switch
    {
        1 => "Kapatma isteğini kabul eder",
        2 => "Kaydedilmemiş işi var, isteği reddeder",
        3 => "Pencereyi gizler, tepside çalışmayı sürdürür",
        _ => "Korunan uygulama"
    };
}
