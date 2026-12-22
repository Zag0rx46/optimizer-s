using OptimizerS.Windows;
using OptimizerS.Core;
using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;

namespace OptimizerS.App;

public partial class Workbench : UserControl
{
    private MainWindow owner = null!;
    private IMachine source = null!;
    private CancellationTokenSource? active;
    private long? beforeGame;
    private readonly List<string> history = [];
    public bool AllowPermanent => Sensitive.IsChecked == true;

    public Workbench() { InitializeComponent(); }
    internal void Configure(MainWindow host, IMachine machine)
    {
        owner = host;
        source = machine;
        Analysis.Configure(this, source);
    }

    internal void ShowGroup(int group)
    {
        Sections.Children.Clear();
        (string Key,string Title)[] items = group switch
        {
            0 => [("Smart","Temizlik"), ("Browser","Tarayıcı"), ("Game","Oyun modu"), ("History","Kurtarma ve rapor")],
            1 => [("Map","Disk haritası"), ("Large","Büyük dosyalar"), ("Copies","Yinelenenler"), ("Installed","Yüklü uygulamalar")],
            _ => [("Options","Tercihler"), ("About","Hakkında")]
        };
        foreach (var item in items)
        {
            var tab = new RadioButton { Content=item.Title, Tag=item.Key, GroupName="WorkbenchSections",
                Style=(Style)FindResource("ListTab") };
            tab.Checked += (_,_) =>
            {
                Status.Text = "";
                Consent.IsChecked = false;
                bool tools = group == 1;
                foreach (FrameworkElement child in Body.Children)
                    child.Visibility = child.Name == (tools ? "Analysis" : item.Key) ? Visibility.Visible : Visibility.Collapsed;
                if (tools) Analysis.Switch(item.Key);
            };
            Sections.Children.Add(tab);
        }
        Select(items[0].Key);
    }
    internal void Select(string name) =>
        Sections.Children.OfType<RadioButton>().First(x=>(string)x.Tag == name).IsChecked = true;
    internal void Report(string text) => Status.Text = text;
    internal void Cancel() => active?.Cancel();
    private void StopClick(object s, RoutedEventArgs e) => Cancel();
    internal async Task Work(string title, Func<CancellationToken,Task> run)
    {
        if (active != null || owner.Model.Busy) return;
        using var cts = new CancellationTokenSource();
        active = cts;
        owner.LockWorkbench(true);
        Sections.IsEnabled = Body.IsEnabled = false;
        Stop.Visibility = Visibility.Visible;
        Report(title);
        try { await run(cts.Token); }
        catch (OperationCanceledException) { Report("Durduruldu. Yeni işlem başlatılmadı."); }
        catch (VaultUnavailable e) { Report(e.Problem == VaultProblem.Account
            ? "Dosya işlemleri yalnızca standart Windows hesabında kullanılabilir."
            : "Yerel klasör, eşitleme veya izinler doğrulanamadı. Windows Depolama’yı kullanın."); }
        catch (Exception) { Report("İşlem doğrulanamadı. Konumu, izinleri ve açık dosyaları kontrol edin."); }
        finally
        {
            if (Outcome.Text.StartsWith("Yerel konum")) Outcome.Text = "İşlem tamamlanmadı. Durumu kontrol edin.";
            active = null;
            Stop.Visibility = Visibility.Collapsed;
            Sections.IsEnabled = Body.IsEnabled = true;
            owner.LockWorkbench(false);
        }
    }

    private void ConsentChange(object s, RoutedEventArgs e) => RunCare.IsEnabled = Consent.IsChecked == true;
    private async void Analyze(object s, RoutedEventArgs e) => await Run(false);
    private async void Clean(object s, RoutedEventArgs e)
    {
        if (Consent.IsChecked == true) await Run(true);
    }
    internal Task Run(bool clean) => Work("Temp inceleniyor…", async token =>
    {
        bool approved = clean && Consent.IsChecked == true;
        Consent.IsChecked = false;
        Details.ItemsSource = null;
        Outcome.Text = "Yerel konum ve dosya kimlikleri kontrol ediliyor…";
        var timer = Stopwatch.StartNew();
        var progress = new Progress<CareProgress>(p =>
        {
            if (active?.Token == token) Report($"Temp   /   {p.Seen} incelendi   ·   {p.Eligible} uygun   ·   {p.Removed} silindi   ·   {p.Skipped} atlandı");
        });
        if (source is not Machine) { Outcome.Text = "Sentetik görünüm. İşlem kapalı."; return; }
        var memory = await Task.Run(source.Capacity, token);
        var plan = await Task.Run(() => CleanupPlan.Analyze(progress,token),token);
        token.ThrowIfCancellationRequested();
        var count = plan.Files.Count;
        if (!approved || count == 0)
        {
            Outcome.Text = $"{DateTime.Now:t}   ·   {plan.Seen} incelendi   ·   {count} uygun   ·   {plan.Seen-count} atlandı   ·   {Format.Size(plan.Files.Sum(f=>f.Size))}";
            Details.ItemsSource = plan.Files.Select(f=>$"{f.Name}     {Format.Size(f.Size)}");
            owner.CareSummary(Outcome.Text);
            Report("Dosya değiştirilmedi. Koşulları sağlamayan veya doğrulanamayan öğeler atlandı.");
            return;
        }
        if (timer.Elapsed >= TimeSpan.FromMinutes(2)) { Report("İzin süresi doldu. Yeniden başlayın."); return; }
        var result = await Task.Run(() => plan.Execute(true,progress,token));
        var after = await Task.Run(source.Capacity);
        Record("Temp", result, timer.Elapsed, memory.Available, after.Available);
        await owner.Model.RefreshCapacity();
        Report("Boş alan ve RAM değişimini başka uygulamalar da etkileyebilir.");
    });

    internal void Record(string kind, CareResult result, TimeSpan? duration=null, long? first=null, long? last=null)
    {
        var delta = result.After - result.Before;
        string diff = delta == null ? "ölçülemedi" : (delta.Value < 0 ? "−" : "+") + Format.Size(Math.Abs(delta.Value));
        var text = $"{DateTime.Now:g}   /   {kind}   ·   {result.Seen} incelendi   ·   {result.Removed} kalıcı silindi   ·   {Format.Size(result.Bytes)}";
        owner.CareSummary(text);
        text += $"\n{result.Skipped} atlandı   ·   {result.Failed} doğrulanamadı   ·   {result.Pending} işlenmedi" +
            (result.Cancelled ? "   ·   Durduruldu" : "") +
            $"\nBoş alan   {Format.Size(result.Before)} → {Format.Size(result.After)}   ({diff})";
        if (duration != null) text += $"\nKullanılabilir RAM   {Format.Size(first)} → {Format.Size(last)}   ·   {duration.Value.TotalSeconds:N1} sn";
        Outcome.Text = text;
        history.Insert(0,text);
        if (history.Count > 20) history.RemoveAt(20);
        Reports.Text = string.Join("\n\n",history);
    }

    private async void Measure(object s, RoutedEventArgs e) => await Work("Bellek ölçülüyor…",async token =>
    {
        var sample = await Task.Run(source.Capacity,token);
        beforeGame ??= sample.Available;
        GameResult.Text = $"İlk ölçüm   {Format.Size(beforeGame)}    /    Şimdi   {Format.Size(sample.Available)} kullanılabilir";
        Report($"Ölçüm saati   {DateTime.Now:T}");
    });
    private void ReturnCare(object s,RoutedEventArgs e) => Select("Smart");
    private void Ram(object s,RoutedEventArgs e) => owner.GoRam(s,e);
    private void Storage(object s,RoutedEventArgs e) => owner.OpenStorage();
    private void Recover(object s,RoutedEventArgs e) => owner.OpenRecovery();
    private void Theme(object s,RoutedEventArgs e) => owner.SetTheme(int.Parse((string)((Button)s).Tag));
    private void OpenBin(object s,RoutedEventArgs e) => Report(source.Settings(SettingsPage.Recycle)
        ? "Kutuyu kontrol edin. Boşaltma kalıcıdır ve Windows’ta ayrıca onaylanır."
        : "Geri Dönüşüm Kutusu açılamadı. Masaüstünden açabilirsiniz.");
    private void Settings(object s,RoutedEventArgs e) => Report(source.Settings((string)((Button)s).Tag=="Game" ?
        SettingsPage.Game : SettingsPage.Storage) ? "Windows Ayarları’na açma isteği gönderildi." : "Windows Ayarları açılamadı.");
}
