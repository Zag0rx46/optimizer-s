using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using OptimizerS.Core;
using OptimizerS.Windows;

namespace OptimizerS.App;

public abstract class Bindable : INotifyPropertyChanged
{
    public event PropertyChangedEventHandler? PropertyChanged;
    protected void Changed([CallerMemberName] string? name = null) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}

public sealed class MainViewModel(IMachine machine) : Bindable
{
    private readonly Session session = new();
    private CancellationTokenSource? work;
    private int detailVersion;
    private Capacity capacity = new("", null, null, null, null);
    private Capacity? baseline;
    private int measurement;
    public string SpaceChange { get; private set; } = "Boş alan ölçülüyor…";
    public StorageViewModel Storage { get; } = new();
    public AppsViewModel Apps { get; } = new();
    public ServicesViewModel Services { get; } = new();
    public bool Busy => work != null;
    public bool Ready => !Busy;
    public string Status { get; private set; } = "İnceleme başlatılmadı";
    public string Time { get; private set; } = "";
    private string cpu = "ölçülmedi";
    public string Utilization => $"Kullanılan RAM   {Format.Size(capacity.Physical - capacity.Available)}    /    CPU   {cpu}";
    public string DriveName => $"Sistem diski  {capacity.Drive}";
    public string Free => Format.Size(capacity.Free);
    public string Available => Format.Size(capacity.Available);
    public string DiskTotal => $"{Format.Size(capacity.Disk)} toplam";
    public string RamTotal => $"{Format.Size(capacity.Physical)} toplam";
    public double DiskPercent => Percent(capacity.Free, capacity.Disk);
    public double RamPercent => Percent(capacity.Available, capacity.Physical);
    private static double Percent(long? free, long? total) =>
        free != null && total > 0 ? Math.Clamp(100 - 100d * free.Value / total.Value, 0, 100) : 0;

    public async Task RefreshCapacity()
    {
        int version = ++measurement;
        try
        {
            var current = await Task.Run(machine.Capacity);
            if (version != measurement) return;
            capacity = current;
            if (machine is Machine) _ = SampleCpu(version);
            if (current.Free is not long free || free < 0 || current.Disk is not > 0 ||
                free > current.Disk || string.IsNullOrWhiteSpace(current.Drive))
                SpaceChange = "Boş alan ölçülemedi";
            else if (baseline?.Free is not long start || baseline.Drive != current.Drive || baseline.Disk != current.Disk)
            {
                baseline = current;
                SpaceChange = $"İlk ölçüm  ·  {Format.Size(free)} boş";
            }
            else
                SpaceChange = free == start ? "İlk ölçümden beri boş alan değişmedi" :
                    $"Boş alan {Format.Size(Math.Abs(free - start))} {(free > start ? "arttı" : "azaldı")}";
        }
        catch (Exception)
        {
            if (version != measurement) return;
            capacity = new("", null, null, null, null);
            SpaceChange = "Boş alan ölçülemedi";
        }
        Changed("");
    }

    private async Task SampleCpu(int version)
    {
        var value = await Machine.CpuSample();
        if (version != measurement) return;
        cpu = value == null ? "ölçülemedi" : $"%{value:N0}";
        Changed(nameof(Utilization));
    }
    public void Report(string message) { Status = message; Changed(nameof(Status)); }
    public void Stop()
    {
        measurement++;
        detailVersion++;
        session.Stop();
        Storage.Stop();
        work?.Cancel();
        work = null;
        Report("Durduruldu. Görünen sonuçlar kısmi olabilir.");
        Changed("");
    }

    private async Task Run(string message, Func<CancellationToken,Task> action)
    {
        if (Busy) return;
        using var source = new CancellationTokenSource();
        var id = session.StartReview();
        detailVersion++;
        work = source;
        Status = message;
        Changed("");
        try
        {
            await action(source.Token);
            source.Token.ThrowIfCancellationRequested();
            if (session.IsCurrent(id))
            {
                Time = DateTime.Now.ToString("HH:mm:ss");
                Status = "İnceleme tamamlandı";
            }
        }
        catch (OperationCanceledException) when (source.IsCancellationRequested) { }
        catch (PartialReviewException e) when (!source.IsCancellationRequested)
        { Status = "Kısmi sonuç. Okunamadı • " + e.Message; Time = DateTime.Now.ToString("HH:mm:ss"); }
        catch (Exception) when (!source.IsCancellationRequested)
        { Status = "İnceleme tamamlanamadı. Erişim kısıtlı olabilir."; }
        catch (Exception) when (source.IsCancellationRequested) { }
        finally
        {
            if (session.IsCurrent(id)) { work = null; Changed(""); }
        }
    }

    public Task Quick() => Run("Sistem inceleniyor…", async ct =>
    {
        await RefreshCapacity();
        ct.ThrowIfCancellationRequested();
        var failures = new List<string>();
        foreach (var (title, read) in new (string, Func<Task>)[]
        {
            ("Uygulamalar", () => ReadApps(false, ct)),
            ("Hizmetler", () => ReadServices(ct)),
            ("Geçici dosyalar", () => ReadFiles(Scope.Temp, ct))
        })
        {
            ct.ThrowIfCancellationRequested();
            try { await read(); }
            catch (Exception) when (!ct.IsCancellationRequested) { failures.Add(title); }
        }
        ct.ThrowIfCancellationRequested();
        if (failures.Count > 0) throw new PartialReviewException(string.Join(", ", failures));
    });

    private sealed class PartialReviewException(string area) : Exception(area);

    private readonly Dictionary<Scope, (IReadOnlyDictionary<string, long> Sizes, DateTime Time)> snapshots = [];
    public Task Files(Scope scope) => Run("Dosyalar inceleniyor…", ct => ReadFiles(scope, ct));
    private async Task ReadFiles(Scope scope, CancellationToken ct)
    {
        Storage.Begin(scope == Scope.Downloads);
        var cutoff = Storage.OlderThan;
        snapshots.TryGetValue(scope, out var prior);
        var dispatcher = System.Windows.Threading.Dispatcher.CurrentDispatcher;
        try
        {
            await Task.Run(async () =>
            {
                List<Entry> rows = [];
                var skipped = new Dictionary<string,int>();
                List<ScanIssue> issues = [];
                ScanIssue[] SnapshotIssues() => [.. issues, .. skipped.Where(x => x.Key != "Kilitli")
                    .OrderByDescending(x => x.Value).Select(x => new ScanIssue(x.Key, x.Value))];
                bool complete = true;
                long size = 0;
                var watch = Stopwatch.StartNew();
                await foreach (var entry in machine.Files(scope, ct))
                {
                    ct.ThrowIfCancellationRequested();
                    if (entry.SkipReason is { } reason)
                    {
                        skipped[reason] = skipped.GetValueOrDefault(reason) + 1;
                        complete &= entry.OutsideComparison;
                        if (reason == "Kilitli") issues.Add(new(reason, 1, entry));
                    }
                    else { size = checked(size + entry.Size); rows.Add(entry); }
                    if ((rows.Count == 1 && entry.SkipReason == null) || watch.ElapsedMilliseconds > 180)
                    {
                        // Limit interim list copies. The full result is sorted once, off the UI thread.
                        var page = rows.Take(500).ToList();
                        var currentIssues = SnapshotIssues();
                        int count = rows.Count;
                        await dispatcher.InvokeAsync(() =>
                        {
                            if (!ct.IsCancellationRequested) Storage.Apply(page, currentIssues, size, false, count);
                        });
                        watch.Restart();
                    }
                }
                ct.ThrowIfCancellationRequested();
                rows.Sort((a,b) => b.Size.CompareTo(a.Size));
                var finalIssues = SnapshotIssues();
                var comparison = DiskComparison.Build(prior.Sizes, rows, complete, ct);
                var groups = StorageBreakdown.Build(rows, cutoff, ct);
                await dispatcher.InvokeAsync(() =>
                {
                    if (ct.IsCancellationRequested) return;
                    if (comparison != null) snapshots[scope] = (comparison.Sizes, DateTime.Now);
                    Storage.Apply(rows, finalIssues, size, true, rows.Count);
                    Storage.Finish(comparison, prior.Time, groups);
                });
            }, ct);
        }
        catch (Exception) when (!ct.IsCancellationRequested) { Storage.Failed(); throw; }
    }

    private int query;
    public void ClearOwner() { query++; Storage.ShowOwner(""); }
    public Task FindOwner(ScanIssue? issue) => Run("Dosyayı kullanan uygulamalar aranıyor…", async ct =>
    {
        ClearOwner();
        if (issue?.File is not { SkipReason: "Kilitli" } file || !Storage.Issues.Contains(issue)) return;
        var version = query;
        var area = Storage.Area;
        string[] owners;
        try { owners = await Task.Run(() => machine.LockOwners(area, file, ct), ct); }
        catch (Exception) when (!ct.IsCancellationRequested) { owners = []; }
        ct.ThrowIfCancellationRequested();
        if (version == query) Storage.ShowOwner(owners.Length == 0
            ? "Kullanan uygulama doğrulanamadı. Dosya veya kilit değişmiş olabilir."
            : "Kullanıyor olabilir  ·  " + string.Join(", ", owners));
    });

    public Task CheckStartup() => Run("Başlangıç imzaları denetleniyor…", async ct =>
    {
        if (Apps.Startup.Count == 0)
        {
            var entries = await Task.Run(machine.Startup, ct);
            ct.ThrowIfCancellationRequested();
            Apps.Begin(entries);
        }
        var rows = await Task.Run(() => Apps.Verify(machine.StartupPublisher, ct), ct);
        ct.ThrowIfCancellationRequested();
        Apps.SetSignatures(rows);
    });

    public Task Applications(bool observe) => Run(observe ? "30 saniyelik gözlem sürüyor…" : "İşlemler okunuyor…",
        ct => ReadApps(observe, ct));

    private async Task ReadApps(bool observe, CancellationToken ct)
    {
        Apps.Reset();
        var entries = await Task.Run(machine.Startup, ct);
        ct.ThrowIfCancellationRequested();
        Apps.Begin(entries);
        int tick = 0;
        async Task Snapshot()
        {
            var samples = await Task.Run(() => machine.Processes(ct), ct);
            ct.ThrowIfCancellationRequested();
            Apps.Apply(samples, observe ? ++tick : 0);
            if (observe) Report($"Gözlem sürüyor  ·  {tick}/16 ölçüm");
        }
        if (observe) await Observation.WatchAsync(Snapshot, Task.Delay, ct);
        else await Snapshot();
    }

    public Task ServiceList() => Run("Hizmetler okunuyor…", ReadServices);
    private async Task ReadServices(CancellationToken ct)
    {
        Services.Reset();
        var groups = await Task.Run(() =>
        {
            var before = machine.Processes(ct);
            var services = machine.Services();
            return ServiceGroups.Bind(services, before, machine.Processes(ct));
        }, ct);
        ct.ThrowIfCancellationRequested();
        Services.Apply(groups);
    }

    public async Task Detail(ServiceItem? item)
    {
        int version = ++detailVersion;
        if (item == null || Busy) { Services.Describe("Ayrıntıları görmek için bir hizmet seçin."); return; }
        Services.Describe("Ayrıntılar alınıyor…");
        try
        {
            var info = Services.Lookup(item.Name) ?? await Task.Run(() => machine.Details(item.Name));
            if (version == detailVersion) Services.Describe(item.Name, info);
        }
        catch (Exception) { if (version == detailVersion) Services.Describe("Ayrıntılar okunamadı."); }
    }

    public Task FilterServices() => Run("Yerel yayıncı imzaları kontrol ediliyor…", async ct =>
    {
        if (!Services.Loaded) await ReadServices(ct);
        if (!Services.ThirdParty)
        {
            var names = Services.Unchecked().ToArray();
            for (int i = 0; i < names.Length; i++)
            {
                string name = names[i];
                var info = await Task.Run(() => machine.Details(name), ct);
                ct.ThrowIfCancellationRequested();
                Services.Cache(name, info);
                if (i % 10 == 0) Report($"Yerel imzalar kontrol ediliyor  ·  {i+1}/{names.Length}");
            }
        }
        Services.Filter(!Services.ThirdParty);
    });
}
