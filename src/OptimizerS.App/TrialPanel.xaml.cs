using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using OptimizerS.Core;

namespace OptimizerS.App;

public partial class TrialPanel : UserControl
{
    private TrialSession session = new();
    private readonly HashSet<FileSnapshot> selected = [];
    private Func<CancellationToken, Task<string>>? pending;
    private CancellationTokenSource? operation;

    public TrialPanel()
    {
        InitializeComponent();
        Refresh();
    }

    private void Refresh()
    {
        selected.Clear();
        TrialFiles.ItemsSource = session.Originals;
        TrialHeld.ItemsSource = session.Stored;
        EmptyVault.Visibility = session.Stored.Length == 0 ? Visibility.Visible : Visibility.Collapsed;
        TrialWindows.ItemsSource = session.Windows;
        ShowCount();
    }

    public void Leave()
    {
        // Only an already-confirmed in-memory transition can be in flight.
        // Let it finish and suppress its off-page result. A pending decision is revoked.
        if (operation != null) { operation.Cancel(); return; }
        session.Approval.Invalidate();
        Dismiss();
        Refresh();
        TrialResult.Text = "";
    }
    private void VisibilityUpdated(object sender, DependencyPropertyChangedEventArgs e)
    {
        if (!IsVisible && Decision != null) Leave();
    }

    private void Reset(object sender, RoutedEventArgs e)
    {
        if (operation != null) return;
        session.Approval.Invalidate();
        session = new();
        Refresh();
        TrialResult.Text = "Örnek veriler sıfırlandı.";
    }

    private void ChangeTab(object sender, RoutedEventArgs e)
    {
        if (Decision != null && operation == null) Leave();
    }

    private void ShowCount()
    {
        Selection.Text = selected.Count == 0 ? "Dosya seçilmedi" :
            $"{selected.Count} dosya seçildi  ·  {Format.Size(selected.Sum(f => f.Size))}";
        ReviewFiles.IsEnabled = selected.Count > 0;
    }

    private void ChoiceChanged(object sender, RoutedEventArgs e)
    {
        if (sender is not CheckBox { DataContext: FileSnapshot file } box) return;
        session.Approval.Invalidate();
        if (box.IsChecked == true) selected.Add(file); else selected.Remove(file);
        ShowCount();
    }

    private void Ask(string title, string body, string action, FileSnapshot[] files,
        Func<CancellationToken, Task<string>> approved)
    {
        if (operation != null || pending != null || !IsVisible) return;
        pending = approved;
        DecisionTitle.Text = title;
        DecisionText.Text = body;
        DecisionFiles.ItemsSource = files;
        Accept.Content = action;
        TrialResult.Text = "";
        Workspace.Visibility = Visibility.Collapsed;
        Decision.Visibility = Visibility.Visible;
        Decline.Focus();
    }

    private void Review(object sender, RoutedEventArgs e)
    {
        var files = session.Originals.Where(selected.Contains).ToArray();
        if (files.Length == 0) return;
        Guid review = session.Approval.Begin(TrialSession.Roots, session.Originals);
        Ask("Taşınacak örnek dosyaları inceleyin",
            $"{files.Length} dosya ({Format.Size(files.Sum(x => x.Size))}) geri alma klasörüne taşınacak. " +
            "Dosyalar silinmez. Aynı diskte taşıma alan açmaz.", "Örnekleri taşı", files, async ct =>
        {
            var batch = session.Approval.Create(review, files, true);
            if (batch == null) return "Seçim değişti. Yeniden inceleyin.";
            var result = await session.Store.MoveAsync(batch, ct);
            return string.Join("  •  ", result.Items.Select(x => $"{x.Name} — {x.Reason}"));
        });
    }

    private void Restore(object sender, RoutedEventArgs e)
    {
        if (sender is not Button { DataContext: HeldFile item }) return;
        Ask("Örnek dosyayı geri al", "Dosya ilk konumuna dönecek. Aynı adda bir dosya varsa işlem atlanacak.",
            "Geri al", [item.File], async ct =>
            {
                var result = await session.Store.RestoreAsync(item.Id, true, ct);
                return $"{item.Name} — {result.Reason}";
            });
    }

    private void ClosePreview(object sender, RoutedEventArgs e)
    {
        if (sender is not Button { DataContext: TrialApp app } || !app.Eligible) return;
        Ask($"{app.Name} kapatılsın mı?", "Kaydedilmemiş işlerinizi önce kaydedin. Yalnızca bu örnek pencereye " +
            "tek bir normal kapatma isteği gönderilecek. Yanıt vermezse zorlanmayacak.",
            "İstek gönder", [], ct =>
        {
            string status = ClosePolicy.Request(app.Target, session, _ => true, ct) switch
            {
                CloseResult.Closed => "Kapandı",
                CloseResult.Tray => "Pencere gizlendi. Uygulama tepside çalışıyor.",
                CloseResult.Rejected => "Uygulama isteği reddetti. İşlem tekrarlanmadı.",
                CloseResult.StillRunning => "İstek iletildi. Uygulama hâlâ açık.",
                CloseResult.Timeout => "Yanıt alınamadı. Uygulama zorlanmadı.",
                CloseResult.Sent => "İstek iletildi, kapanma doğrulanamadı.",
                _ => "Hedef doğrulanamadı. İstek gönderilmedi."
            };
            return Task.FromResult($"{app.Name} — {status}");
        });
    }

    private void OnKey(object sender, KeyEventArgs e)
    {
        if (e.Key != Key.Escape || pending == null) return;
        e.Handled = true;
        Cancel(sender, e);
    }

    private void Dismiss()
    {
        pending = null;
        DecisionFiles.ItemsSource = null;
        Decision.Visibility = Visibility.Collapsed;
        Workspace.Visibility = Visibility.Visible;
    }

    private void Cancel(object sender, RoutedEventArgs e)
    {
        if (operation != null) return;
        session.Approval.Invalidate();
        Dismiss();
        TrialResult.Text = "Vazgeçildi. Hiçbir işlem yapılmadı.";
    }

    private async void Confirm(object sender, RoutedEventArgs e)
    {
        if (pending == null || operation != null || !IsVisible) return;
        using var stop = new CancellationTokenSource();
        operation = stop;
        var action = pending;
        pending = null;
        IsEnabled = false;
        try
        {
            string result = await action(CancellationToken.None);
            if (!stop.IsCancellationRequested) TrialResult.Text = result;
        }
        catch (Exception) { TrialResult.Text = "Deneme tamamlanamadı. Örnek verileri kontrol edin."; }
        finally
        {
            session.Approval.Invalidate();
            Dismiss();
            Refresh();
            operation = null;
            IsEnabled = true;
        }
    }
}
