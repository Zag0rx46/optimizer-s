using OptimizerS.Core;
using OptimizerS.Windows;
using System.ComponentModel;
using System.Windows;
using System.Windows.Input;

namespace OptimizerS.App;

public enum CareMode { WindowsCleanup, Move, Restore }

public partial class CareWindow : Window
{
    private readonly IMachine machine;
    private readonly Entry[] files;
    private readonly CareMode mode;
    private readonly CancellationTokenSource cancel = new();
    private IVaultSession? vault;
    private Capacity? before;
    private bool busy, initialize, closeRequested, finished;
    public bool Attempted { get; private set; }
    public bool Ready => !busy && !finished;

    public CareWindow(MainWindow owner, IMachine source, CareMode mode)
    {
        Owner = owner;
        Resources = owner.Resources;
        InitializeComponent();
        machine = source;
        this.mode = mode;
        files = mode == CareMode.Move ? owner.Model.Storage.Selected.ToArray() : [];
        Heading.Text = mode switch
        {
            CareMode.Move => "Geri alma klasörüne taşı",
            CareMode.Restore => "Dosyayı geri al",
            _ => "Windows ile alan aç"
        };
        Title = Heading.Text + " · Optimizer S";
        Description.Text = mode switch
        {
            CareMode.Move => $"{files.Length} dosya  ·  {Format.Size(files.Sum(f => f.Size))}  ·  Taşıma disk alanı açmaz. Dosyalar otomatik silinmez.",
            CareMode.Restore => "İndirilenler’e geri almak için saklanan bir dosya seçin. Aynı adlı dosyanın üzerine yazılmaz.",
            _ => "Optimizer S hiçbir kategori seçmez. Temizliği Windows’ta siz onaylarsınız."
        };
        if (mode == CareMode.WindowsCleanup)
        {
            Items.Visibility = Visibility.Collapsed;
            Guide.Visibility = Visibility.Visible;
        }
        else if (mode == CareMode.Move)
            Items.ItemsSource = files.Select(f => new HeldItem(Guid.Empty, f.Name, "Seçildi", Format.Size(f.Size), false)).ToArray();
        Proceed.Content = "Kontrol ediliyor…";
        LocalOnly.Checked += (_, _) => Enable();
        LocalOnly.Unchecked += (_, _) => Enable();
        Items.SelectionChanged += (_, _) => Enable();
        PreviewKeyDown += (_, e) => { if (e.Key == Key.Escape) { e.Handled = true; Close(); } };
        Loaded += async (_, _) => { Abort.Focus(); await Run(LoadPage); };
        Closing += OnClosing;
        Closed += (_, _) => { vault?.Dispose(); cancel.Dispose(); };
    }

    private void Enable()
    {
        Proceed.IsEnabled = Ready && (mode == CareMode.WindowsCleanup ||
            LocalOnly.IsChecked == true && (initialize || vault != null &&
            (mode == CareMode.Move || Items.SelectedItem is HeldItem { Available: true })));
    }

    private void OnClosing(object? sender, CancelEventArgs e)
    {
        if (!busy) return;
        e.Cancel = true;
        closeRequested = true;
        cancel.Cancel();
        Notice.Text = "Durduruluyor… Başlamış işlemin sonucu denetleniyor.";
    }

    private void Dismiss(object sender, RoutedEventArgs e) => Close();

    private void End(string text)
    {
        Notice.Text = text;
        finished = true;
        LocalOnly.Visibility = Proceed.Visibility = Visibility.Collapsed;
    }

    private async Task Run(Func<Task> action)
    {
        if (!Ready) return;
        busy = true;
        Enable();
        LocalOnly.IsEnabled = Items.IsEnabled = false;
        Abort.Content = "Durdur";
        try { await action(); }
        catch (OperationCanceledException) when (cancel.IsCancellationRequested) { End("İptal edildi."); }
        catch (VaultUnavailable ex) when (!Attempted)
        {
            End(ex.Problem switch
            {
                VaultProblem.Cloud => "Windows eşitleme dışında yerel bir klasör doğrulayamadı. İşlem engellendi.",
                VaultProblem.Account => "Bu işlem yalnızca standart Windows hesaplarında kullanılabilir. Yönetici izni vermeyin.",
                VaultProblem.AppLocation => "Optimizer S klasörünü İndirilenler ve geri alma klasörünün dışından çalıştırın.",
                _ => "Kurtarma klasöründeki özel erişim izinleri doğrulanamadı. İşlem engellendi."
            });
        }
        catch (Exception)
        {
            End(Attempted ? "Sonuç doğrulanamadı. İndirilenler ve Geri al listesini kontrol edin. Otomatik tekrar yapılmadı."
                : "Yerel klasör, eşitleme durumu veya dosya kimliği doğrulanamadı. Taşıma ve geri alma kapalı.");
        }
        finally
        {
            busy = false;
            LocalOnly.IsEnabled = Items.IsEnabled = true;
            Abort.Content = finished ? "Kapat" : "Vazgeç";
            Enable();
            if (closeRequested && !Attempted) _ = Dispatcher.InvokeAsync(Close);
        }
    }

    private async Task LoadPage()
    {
        if (mode == CareMode.WindowsCleanup)
        {
            before = await Task.Run(machine.Capacity);
            LocationText.Text = $"İlk ölçüm  ·  {before.Drive}  ·  {Format.Size(before.Free)} boş";
            Notice.Text = "Windows’ta onaylanan silme işlemleri kalıcı olabilir.";
            Proceed.Content = "Depolama ayarlarını aç  ↗";
            return;
        }
        if (mode == CareMode.Move && files.Length == 0) { End("Önce İndirilenler’den dosya seçin."); return; }
        Notice.Text = "Klasörler ve dosya kimlikleri doğrulanıyor…";
        try { vault = await Task.Run(() => machine.OpenVault(initialize), cancel.Token); }
        catch (NewVaultRequired) when (!initialize)
        {
            if (mode == CareMode.Restore) { End("Bu profilde geri alma klasörü bulunamadı."); return; }
            initialize = true;
            LocalOnly.Visibility = Visibility.Visible;
            LocationText.Text = "Kullanıcı profilinizde Optimizer S Recovery adlı özel klasör oluşturulacak.";
            Notice.Text = "Bu adım yalnızca klasörü hazırlar. Dosya taşımak için ayrıca onay gerekir.";
            Proceed.Content = "Klasörü hazırla";
            return;
        }
        initialize = false;
        cancel.Token.ThrowIfCancellationRequested();
        LocationText.Text = $"Geri alma klasörü  ·  {vault.Folder}";
        LocalOnly.IsChecked = false;
        LocalOnly.Visibility = Visibility.Visible;
        if (mode == CareMode.Move)
        {
            if (!await Task.Run(() => vault.Review(files), cancel.Token))
            {
                End("Seçim veya dosyalar değişti. İndirilenler’i yeniden inceleyin.");
                return;
            }
            Notice.Text = "Geri almak için Depolama → Geri al’ı kullanın. Onay 2 dakika geçerlidir.";
            Proceed.Content = "Taşı";
        }
        else
        {
            var rows = await Task.Run(() => vault.List(cancel.Token), cancel.Token);
            Items.ItemsSource = rows;
            Items.SelectedIndex = -1;
            if (rows.Count == 0) { End("Geri alınacak dosya bulunamadı."); return; }
            Proceed.Content = "Geri al";
            Notice.Text = "Liste 2 dakika geçerli. Kontrol gereken ve çakışan dosyalar değiştirilmez.";
        }
    }

    private async void Accept(object sender, RoutedEventArgs e)
    {
        if (!Proceed.IsEnabled || !Ready) return;
        if (mode == CareMode.WindowsCleanup) { await Run(WindowsStep); return; }
        if (LocalOnly.IsChecked != true) return;
        if (initialize) { await Run(LoadPage); return; }
        if (vault == null) return;
        var selected = Items.SelectedItem as HeldItem;
        if (mode == CareMode.Restore && selected?.Available != true) return;
        if (mode == CareMode.Move && !files.SequenceEqual(((MainWindow)Owner).Model.Storage.Selected))
        {
            End("Seçim değişti. Yeniden inceleyin.");
            return;
        }
        string prompt = mode == CareMode.Move
            ? $"Listelenen {files.Length} dosya İndirilenler’den geri alma klasörüne taşınacak. Disk alanı açılmaz.\n\nTaşımayı onaylıyor musunuz?"
            : $"“{selected!.Name}” İndirilenler’e geri alınsın mı?";
        if (MessageBox.Show(this, prompt, Heading.Text, MessageBoxButton.YesNo,
            MessageBoxImage.Question, MessageBoxResult.No) != MessageBoxResult.Yes) { Close(); return; }
        await Run(async () =>
        {
            Attempted = true;
            Notice.Text = "İşlem ve kurtarma kaydı denetleniyor…";
            IReadOnlyList<ItemResult>? results;
            if (mode == CareMode.Move)
                results = (await vault.Move(true, cancel.Token))?.Items;
            else
            {
                var item = await vault.Restore(selected!, true, cancel.Token);
                results = item == null ? null : [item];
            }
            if (results == null) { End("Onay süresi doldu veya seçim değişti. Yeniden inceleyin."); return; }
            var sizes = files.ToDictionary(f => f.Name, f => Format.Size(f.Size));
            Items.ItemsSource = results.Select(r => new HeldItem(r.Id, r.Name.Length > 0 ? r.Name : selected?.Name ?? "—",
                r.Reason, sizes.GetValueOrDefault(r.Name, selected?.Size ?? "—"), false)).ToArray();
            int completed = results.Count(r => r.Outcome is Outcome.Stored or Outcome.Restored);
            End($"{completed}/{results.Count} tamamlandı. " + (completed != results.Count
                ? "Satır sonuçlarını ve geri alma klasörünü kontrol edin." : "Dosya silinmedi."));
        });
    }

    private bool opened;
    private async Task WindowsStep()
    {
        if (!opened)
        {
            if (!machine.Settings(SettingsPage.Storage))
            {
                Notice.Text = "Ayarlar açılamadı. Sistem → Depolama → Geçici dosyalar yolunu izleyin.";
                return;
            }
            opened = true;
            Proceed.Content = "Boş alanı yeniden ölç";
            Notice.Text = "Windows işlemi tamamladığında boş alanı yeniden ölçün.";
            return;
        }
        var after = await Task.Run(machine.Capacity);
        Notice.Text = before?.Free is long start && after.Free is long now && start >= 0 && now >= 0 &&
            after.Drive == before.Drive && after.Disk == before.Disk && after.Disk > 0 &&
            start <= after.Disk && now <= after.Disk
            ? $"{Format.Size(now)} boş  ·  " + (start == now ? "Değişim yok" :
              $"{Format.Size(Math.Abs(now - start))} {(now > start ? "arttı" : "azaldı")}")
            : "İki ölçüm karşılaştırılamadı.";
    }
}
