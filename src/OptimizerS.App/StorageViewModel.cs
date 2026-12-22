using OptimizerS.Core;

namespace OptimizerS.App;

public sealed record ScanIssue(string Reason, int Count, Entry? File = null)
{
    public string Label => File?.Name ?? "—";
}

public sealed class StorageViewModel : Bindable
{
    public List<Entry> Rows { get; private set; } = [];
    public string Summary { get; private set; } = "Henüz incelenmedi";
    public string ScopeName { get; private set; } = "Dosyalar";
    public string SkipLabel { get; private set; } = "Atlananlar";
    public IReadOnlyList<DiskChange> Changes { get; private set; } = [];
    public IReadOnlyList<StorageGroup> Groups { get; private set; } = [];
    public string GroupInfo { get; private set; } = "Dağılımı görmek için bir klasörü inceleyin.";
    public string Comparison { get; private set; } = "Aynı klasörü iki kez inceleyin.";
    public IReadOnlyList<ScanIssue> Issues { get; private set; } = [];
    public bool CanRetry { get; private set; }
    public bool Completed { get; private set; }
    public string LockMessage { get; private set; } = "";
    public Scope Area => Downloads ? Scope.Downloads : Scope.Temp;
    public void ShowOwner(string message)
    {
        LockMessage = message;
        Changed(nameof(LockMessage));
    }
    public void Finish(DiskComparison? result, DateTime? previous, IReadOnlyList<StorageGroup> groups)
    {
        Completed = CanRetry = true;
        Groups = groups;
        GroupInfo = $"{ScopeName}  ·  {Summary}";
        Changes = result?.Changes ?? [];
        Comparison = result == null ? "Eksik veya belirsiz kayıt var. Bu tarama karşılaştırmaya alınmadı." :
            !result.HasPrevious ? "İlk ölçüm hazır. Farkları görmek için aynı klasörü yeniden inceleyin." :
            $"{previous:HH:mm:ss} ölçümüne göre   ·   {Changes.Count(x => x.Delta > 0)} büyüdü   ·   " +
            $"{Changes.Count(x => x.Delta < 0)} küçüldü   ·   {Changes.Count(x => x.Delta == null)} yeni   ·   {result.Missing} artık görünmüyor";
        Changed("");
    }
    private bool reading;
    public bool Downloads { get; private set; }
    public DateTime OlderThan { get; private set; }

    private readonly HashSet<Entry> chosen = [];
    public bool Previewing { get; private set; }
    public bool CanPick { get; private set; }
    public bool AnyChosen => chosen.Count != 0;
    public IReadOnlyList<Entry> Selected => CanPick && Previewing ? Rows.Where(Includes).ToArray() : [];
    public bool ShowFilters => Completed && !Previewing;
    public string PreviewLabel => Previewing ? "Tüm dosyalar" : $"Önizleme ({chosen.Count})";
    public bool Includes(Entry file) => chosen.Contains(file);
    public string SelectionInfo => Previewing
        ? $"{chosen.Count} dosya · {Format.Size(chosen.Sum(e => e.Size))} · Henüz taşınmadı"
        : AnyChosen ? $"{chosen.Count} seçili  ·  {Format.Size(chosen.Sum(e => e.Size))}" : Summary;
    public void ToggleFile(Entry? file)
    {
        if (!CanPick || file == null || !Rows.Contains(file) || file.SkipReason != null) return;
        if (!chosen.Remove(file)) chosen.Add(file);
        if (!AnyChosen) Previewing = false;
        Changed("");
    }

    public void TogglePreview()
    {
        if (!AnyChosen) return;
        Previewing = !Previewing;
        Changed("");
    }

    public void ClearChoices()
    {
        chosen.Clear();
        Previewing = false;
        Changed("");
    }

    public void Begin(bool downloads)
    {
        CanPick = false;
        OlderThan = DateTime.Now.AddDays(-90);
        chosen.Clear();
        Previewing = false;
        reading = true;
        Rows = [];
        Summary = "İnceleniyor…";
        ScopeName = downloads ? "İndirilenler" : "Geçici dosyalar";
        SkipLabel = "Atlananlar";
        Completed = CanRetry = false;
        Issues = [];
        Changes = [];
        Groups = [];
        GroupInfo = "Dağılım yalnızca tamamlanan incelemelerde gösterilir.";
        Comparison = "Yalnızca tamamlanan incelemeler karşılaştırılır.";
        LockMessage = "";
        Downloads = downloads;
        Changed(nameof(CanPick));
        Changed("");
    }

    public void Apply(List<Entry> rows, IReadOnlyList<ScanIssue> issues, long size, bool complete, int count)
    {
        CanPick = complete && Downloads;
        reading = !complete;
        Rows = rows;
        Issues = issues;
        SkipLabel = $"Atlananlar ({issues.Sum(x => x.Count):N0})";
        Summary = $"{count:N0} dosya  ·  {Format.Size(size)} incelendi" + (complete ? "" : $"  ·  Kısmi ({rows.Count:N0} gösteriliyor)");
        Changed("");
    }

    public void Stop()
    {
        if (!reading) return;
        reading = false;
        CanRetry = true;
        Summary = Rows.Count == 0 ? "İnceleme durduruldu" : Summary + " · Durduruldu";
        Changed(nameof(CanRetry));
        Changed(nameof(Summary));
        Changed(nameof(SelectionInfo));
    }

    public void Failed()
    {
        reading = false;
        CanRetry = true;
        Changed(nameof(CanRetry));
        Summary = "Klasör doğrulanamadı veya erişim yok";
        Changed(nameof(Summary));
        Changed(nameof(SelectionInfo));
    }
}
