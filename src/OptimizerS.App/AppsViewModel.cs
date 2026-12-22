using OptimizerS.Core;

namespace OptimizerS.App;

public sealed record ProcessItem(string Name, ProcessKey Key, long? Bytes, long? Peak, int Seen, string Source)
{
    public int Pid => Key.Pid;
}
public sealed record StartupItem(string Name, string Source, bool Checked = false, string? Publisher = null)
{
    public string Signer => Publisher ?? (Checked ? "Doğrulanamadı" : "İncelenmedi");
}
public sealed class AppsViewModel : Bindable
{
    private Observation observation = new();
    private IReadOnlyList<StartupEntry> entries = [];
    public List<ProcessItem> Rows { get; private set; } = [];
    public IReadOnlyList<ApplicationMemory> Totals { get; private set; } = [];
    public List<StartupItem> Startup { get; private set; } = [];
    public bool SignaturesReady => Startup.Count > 0 && Startup[0].Checked;
    public string Summary { get; private set; } = "Henüz incelenmedi";
    public bool CompleteObservation { get; private set; }
    public void Reset()
    {
        Rows = [];
        entries = [];
        Startup = [];
        Totals = [];
        CompleteObservation = false;
        Summary = "Henüz ölçüm yok";
        Changed("");
    }

    public void Begin(IReadOnlyList<StartupEntry> startup)
    {
        observation = new();
        entries = startup;
        Startup = startup.Select(e => new StartupItem(e.Name, e.Source)).ToList();
        Changed(nameof(Startup));
    }
    public List<StartupItem> Verify(Func<string, string?> verify, CancellationToken ct)
    {
        List<StartupItem> rows = [];
        foreach (var entry in entries)
        {
            ct.ThrowIfCancellationRequested();
            var publisher = entry.ImagePath is { Length: > 0 } image ? verify(image) : null;
            rows.Add(new(entry.Name, entry.Source, true, string.IsNullOrWhiteSpace(publisher) ? null : publisher));
        }
        return rows;
    }
    public void SetSignatures(List<StartupItem> rows)
    {
        Startup = rows;
        Changed(nameof(Startup));
        Changed(nameof(SignaturesReady));
    }
    public void Apply(IReadOnlyList<Sample> samples, int tick)
    {
        CompleteObservation = tick == 16;
        Totals = ApplicationMemory.Group(samples);
        Rows = observation.Add(samples).Select(s => new ProcessItem(s.Latest.Name, s.Latest.Key,
            s.Latest.PrivateBytes, s.Peak, s.Latest.Key.CreationTime > 0 ? s.Count : 0,
            Observation.StartupSource(s.Latest, entries) ?? "—")).OrderByDescending(x => x.Bytes).ToList();
        Summary = $"{Rows.Count:N0} işlem  ·  {Rows.Count(x => !x.Bytes.HasValue)} ölçülemedi" +
            (tick > 0 ? $"  ·  {tick}/16 ölçüm" : "");
        Changed("");
    }
}
