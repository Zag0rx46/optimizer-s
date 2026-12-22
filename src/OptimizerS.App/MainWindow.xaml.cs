using OptimizerS.Core;
using OptimizerS.Windows;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Media;
using System.Windows.Input;

namespace OptimizerS.App;

public partial class MainWindow : Window
{
    public MainViewModel Model { get; }
    private readonly IMachine machine;
    private bool dark;
    private bool settingsOpened;

    public MainWindow() : this(new Machine()) { }
    public MainWindow(IMachine source)
    {
        machine = source;
        Model = new(source);
        InitializeComponent();
        Bench.Configure(this, source);

        Theme(source is Machine && SystemDark());
        DataContext = Model;
        InputBindings.Add(new KeyBinding(ApplicationCommands.Find, Key.F, ModifierKeys.Control));
        CommandBindings.Add(new CommandBinding(ApplicationCommands.Find, (_, _) =>
        {
            var box = StoragePage.IsVisible ? StorageSearch : AppsPage.IsVisible ? AppsSearch : ServicesSearch;
            if (box.IsVisible && box.IsEnabled) { box.Focus(); box.SelectAll(); }
        }, (_, e) => e.CanExecute = StorageSearch.IsVisible && StorageSearch.IsEnabled ||
            AppsSearch.IsVisible || ServicesSearch.IsVisible));
        PreviewKeyDown += (_, e) =>
        {
            if (e.Key == Key.Escape && Bench.IsVisible) Bench.Cancel();
            if (Keyboard.Modifiers == ModifierKeys.None && e.Key == Key.Escape && Model.Busy)
            {
                Model.Stop();
                e.Handled = true;
            }
            if (Keyboard.Modifiers != ModifierKeys.Control || e.Key < Key.D1 || e.Key > Key.D5) return;
            RadioButton[] pages = [HomeNav, StorageNav, AppsNav, ServicesNav, CareNav];
            var target = pages[e.Key - Key.D1];
            if (!target.IsEnabled || !Sidebar.IsEnabled) return;
            target.IsChecked = true;
            target.Focus();
            e.Handled = true;
        };
        HomeNav.IsChecked = true;
        Loaded += async (_, _) => await Model.RefreshCapacity();
        Closed += (_, _) => { lifetime.Cancel(); Bench.Cancel(); Model.Stop(); };
        Activated += async (_, _) =>
        {
            if (!settingsOpened) return;
            settingsOpened = false;
            await Model.RefreshCapacity();
        };
        Model.Services.PropertyChanged += (_, ev) =>
        {
            ServicesSecondButton.Content = Model.Services.ThirdParty ? "Tümünü göster" : "Üçüncü tarafları bul";
            if (expanded && ev.PropertyName == "") ToggleDetails(this, new RoutedEventArgs());
        };
        foreach (var grid in new[] { StorageTable, AppsTable, StartupTable, TotalsTable, ServicesTable })
        {
            grid.TargetUpdated += (_, _) => ApplyFilter();
            grid.Loaded += (_, _) => ApplyFilter();
        }
        Model.Storage.PropertyChanged += (_, ev) =>
        {
            if (ev.PropertyName == nameof(StorageViewModel.CanPick))
            {
                FilesTab.IsChecked = true;
                StorageKind.Visibility = Visibility.Collapsed;
                StorageCombined.Visibility = Visibility.Visible;
                StorageAll.IsChecked = true;
                StorageSearch.Clear();
            }
            if (ev.PropertyName == "") Dispatcher.InvokeAsync(UpdateSelection);
        };
        Model.Apps.PropertyChanged += OnRowsChanged;
        void UpdateOwner()
        {
            FindOwner.IsEnabled = Model.Ready && SkippedTable.SelectedItem is ScanIssue { File: not null };
        }
        SkippedTable.SelectionChanged += (_, _) => { Model.ClearOwner(); UpdateOwner(); };
        SkippedTable.IsVisibleChanged += (_, _) => { Model.ClearOwner(); UpdateOwner(); };
        Model.PropertyChanged += (_, _) => UpdateOwner();
        AppsTable.SelectionChanged += (_, _) => InvalidateInspection();
        AppsTable.IsVisibleChanged += (_, _) => InvalidateInspection();
        Model.Apps.PropertyChanged += (_, ev) =>
        {
            if (!Model.Apps.CompleteObservation) AlwaysSeen.IsChecked = false;
            if (!Model.Apps.SignaturesReady) AllSigns.IsChecked = true;
            if (ev.PropertyName == nameof(AppsViewModel.Startup)) Dispatcher.InvokeAsync(ApplyFilter);
        };
        Model.Services.PropertyChanged += OnRowsChanged;
    }

    private void OnRowsChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
    {
        if (e.PropertyName == "") Dispatcher.InvokeAsync(ApplyFilter);
    }

    public static readonly DependencyProperty IsCompactProperty = DependencyProperty.Register(
        nameof(IsCompact), typeof(bool), typeof(MainWindow), new PropertyMetadata(false));
    public bool IsCompact => (bool)GetValue(IsCompactProperty);
    private bool expanded;
    private GridLength previousListHeight, previousDetailsHeight;

    private void FitContent(object sender, SizeChangedEventArgs e)
    {
        // Reflow controls instead of shrinking the text and the mouse targets.
        bool compact = e.NewSize.Width < 950;
        bool low = e.NewSize.Height < 600;
        SetValue(IsCompactProperty, compact);
        NavColumn.Width = new GridLength(compact ? 74 : 214);
        Sidebar.Padding = compact ? new Thickness(10, 16, 10, 12) : new Thickness(16, 23, 16, 16);
        Brand.Margin = compact ? new Thickness(7, 0, 0, 22) : new Thickness(9, 0, 0, low ? 16 : 36);
        BrandName.Visibility = VersionLabel.Visibility = compact ? Visibility.Collapsed : Visibility.Visible;
        Page.Margin = low || compact ? new Thickness(15, 12, 15, 10) : new Thickness(30, 24, 30, 16);
        PageTitle.FontSize = low ? 23 : 28;
        ServicePanel.Padding = low ? new Thickness(12, 6, 12, 6) : new Thickness(16);
        StorageCard.Padding = low ? new Thickness(12, 6, 12, 6) : new Thickness(16);
        StorageTop.Margin = new Thickness(0, 0, 0, low ? 3 : 12);
        StorageFilters.Margin = new Thickness(0, 0, 0, low ? 3 : 8);
        DetailRow.MinHeight = e.NewSize.Height < 465 ? 104 : 116;
        PageHeader.Margin = new Thickness(0, 0, 0, low ? 5 : 20);
        PageFooter.Margin = new Thickness(0, low ? 6 : 13, 0, 0);
        foreach (var hint in new[] { Caption, StorageHint, AppsHint, ServicesHint })
            hint.Visibility = low ? Visibility.Collapsed : Visibility.Visible;
        UpdateThemeButton();
    }

    private void UpdateThemeButton()
    {
        string label = dark ? "Açık temaya geç" : "Koyu temaya geç";
        ThemeButton.ToolTip = label;
        System.Windows.Automation.AutomationProperties.SetName(ThemeButton, label);
        ThemeButton.Content = IsCompact ? (dark ? "\uE706" : "\uE708") : label;
        ThemeButton.FontFamily = IsCompact ? new FontFamily("Segoe Fluent Icons, Segoe MDL2 Assets") : FontFamily;
        ThemeButton.FontSize = IsCompact ? 18 : 14;
        ThemeButton.HorizontalContentAlignment = IsCompact ? HorizontalAlignment.Center : HorizontalAlignment.Left;
    }

    private void SelectList(object sender, RoutedEventArgs e)
    {
        if (AppsSearch == null || StartupTab == null) return;
        AppsSearch.Clear();
        AppsHint.Text = sender == TotalsTab
            ? "Aynı program dosyasından çalışan işlemlerin özel RAM kullanımı birlikte gösterilir."
            : sender == StartupTab
            ? "Kayıt bulunması, uygulamanın başlangıçta etkin olduğunu göstermez."
            : "Özel RAM, yalnızca o işlemin kullandığı fiziksel bellektir.";
    }

    private void ToggleDetails(object sender, RoutedEventArgs e)
    {
        expanded = !expanded;
        if (expanded)
        {
            previousListHeight = ServiceListRow.Height;
            previousDetailsHeight = DetailRow.Height;
        }
        ServiceListRow.MinHeight = expanded ? 0 : 105;
        ServiceListRow.Height = expanded ? new GridLength(0) : previousListHeight;
        DividerRow.Height = new GridLength(expanded ? 0 : 12);
        DetailRow.Height = expanded ? new GridLength(1, GridUnitType.Star) : previousDetailsHeight;
        DetailDivider.Visibility = ServicesTable.Visibility = expanded ? Visibility.Collapsed : Visibility.Visible;
        ExpandDetails.Content = expanded ? "Listeye dön" : "Büyüt";
        System.Windows.Automation.AutomationProperties.SetName(ExpandDetails,
            expanded ? "Hizmet listesine dön" : "Hizmet ayrıntılarını büyüt");
        DetailScroll.ScrollToTop();
    }

    private void Navigate(object sender, RoutedEventArgs e)
    {
        var nav = (RadioButton)sender;
        PageFooter.Visibility = ReviewControls.Visibility = nav == TrialNav
            ? Visibility.Collapsed : Visibility.Visible;
        bool custom = nav == CareNav || nav == ToolsNav || nav == MoreNav;
        Bench.Visibility = custom ? Visibility.Visible : Visibility.Collapsed;
        if (custom)
        {
            ReviewControls.Visibility = PageFooter.Visibility = Visibility.Collapsed;
            Bench.ShowGroup(nav == CareNav ? 0 : nav == ToolsNav ? 1 : 2);
            Caption.Text = nav == CareNav ? "Önce kapsamı kontrol edin. Her işlem yalnızca bu oturumda geçerlidir." :
                nav == ToolsNav ? "İstediğiniz analizi seçin. Taramalar dosyalarınızı değiştirmez." : "Görünüm, tercihler ve ürün bilgileri.";
        }
        if (nav != StorageNav && Model.Storage.AnyChosen) Model.Storage.ClearChoices();
        PageTitle.Text = nav.Content.ToString();
        foreach (var (button, page, caption) in new (RadioButton, FrameworkElement, string)[]
        {
            (TrialNav, TrialPage, "Örnek dosyalar ve uygulamalarla güvenli işlem adımlarını deneyin."),
            (HomeNav, HomePage, "Bilgisayarınızın kaynaklarını inceleyin."),
            (StorageNav, StoragePage, "Geçici dosyaları veya İndirilenler klasörünü ayrı ayrı inceleyin."),
            (AppsNav, AppsPage, "Çalışan işlemleri ve kullanıcıya ait başlangıç kayıtlarını inceleyin."),
            (ServicesNav, ServicesPage, "Hizmetleri ve bağımlılıklarını ayarlarını değiştirmeden inceleyin.")
        })
        {
            page.Visibility = nav == button ? Visibility.Visible : Visibility.Collapsed;
            if (nav == button) Caption.Text = caption;
        }
        ApplyFilter();
    }

    private void OpenPage(object sender, RoutedEventArgs e)
    {
        var target = ((Button)sender).Tag as string;
        (target == "Storage" ? StorageNav : target == "Apps" ? AppsNav : ServicesNav).IsChecked = true;
    }

    private void Search(object sender, TextChangedEventArgs e)
    {
        if (expanded && sender == ServicesSearch) ToggleDetails(this, new RoutedEventArgs());
        ApplyFilter();
    }
    private void FilterChanged(object sender, RoutedEventArgs e)
    {
        if (sender == StorageAll && StorageKind != null && StorageCombined != null)
        {
            StorageKind.Visibility = Visibility.Collapsed;
            StorageCombined.Visibility = Visibility.Visible;
        }
        if (StorageTable != null && AlwaysSeen != null) ApplyFilter();
    }

    private void OpenGroup(object sender, RoutedEventArgs e)
    {
        if (Model.Busy || BreakdownTable.SelectedItem is not StorageGroup group ||
            !Model.Storage.Groups.Contains(group)) return;
        if (Model.Storage.Previewing) Model.Storage.TogglePreview();
        StorageSearch.Clear();
        StorageKind.Content = group.Title;
        StorageKind.Visibility = Visibility.Visible;
        StorageCombined.Visibility = Visibility.Collapsed;
        StorageKind.IsChecked = true;
        FilesTab.IsChecked = true;
        ApplyFilter();
    }

    private void ApplyFilter()
    {
        if (ServicesSearch == null) return;
        foreach (var (grid, search) in new[] { (StorageTable, StorageSearch), (AppsTable, AppsSearch),
            (StartupTable, AppsSearch), (TotalsTable, AppsSearch), (ServicesTable, ServicesSearch) })
        {
            if (grid.ItemsSource == null) continue;
            var view = CollectionViewSource.GetDefaultView(grid.ItemsSource);
            string term = search.Text.Trim();
            if (grid == StorageTable && Model.Storage.Previewing)
            {
                view.Filter = item => item is Entry entry && Model.Storage.Includes(entry);
                continue;
            }
            bool filterFiles = grid == StorageTable && Model.Storage.ShowFilters;
            bool combined = filterFiles && StorageCombined.IsChecked == true;
            bool large = filterFiles && (combined || StorageLarge.IsChecked == true);
            bool old = filterFiles && (combined || StorageOld.IsChecked == true);
            string? kind = filterFiles && StorageKind.IsChecked == true ? StorageKind.Content as string : null;
            bool observed = grid == AppsTable && Model.Apps.CompleteObservation && AlwaysSeen.IsChecked == true;
            bool startupFilter = grid == StartupTable && (RunOnly.IsChecked == true || FolderOnly.IsChecked == true ||
                Model.Apps.SignaturesReady && (VerifiedOnly.IsChecked == true || UnverifiedOnly.IsChecked == true));
            if (term == "" && !large && !old && kind == null && !observed && !startupFilter) { if (view.Filter != null) view.Filter = null; continue; }
            bool Match(string text) => text.Contains(term, StringComparison.CurrentCultureIgnoreCase) ||
                text.Contains(term, StringComparison.OrdinalIgnoreCase);
            view.Filter = row => row switch
            {
                Entry file => Match(file.Name) && (kind == null || StorageBreakdown.Kind(file.Name) == kind)
                    && (!large || file.Size >= StorageBreakdown.Large)
                    && (!old || file.Modified <= Model.Storage.OlderThan),
                ApplicationMemory group => Match(group.Name) || Match(group.Pids),
                ProcessItem app => (!observed || app.Seen == 16) && (Match(app.Name) || Match(app.Pid.ToString())),
                StartupItem startup => (Match(startup.Name) || Match(startup.Publisher ?? "")) &&
                    (RunOnly.IsChecked != true || startup.Source == "Run") &&
                    (FolderOnly.IsChecked != true || startup.Source == "Klasör") &&
                    (!Model.Apps.SignaturesReady ||
                     (VerifiedOnly.IsChecked != true || startup.Publisher != null) &&
                     (UnverifiedOnly.IsChecked != true || startup.Publisher == null)),
                ServiceItem service => Match(service.Name) || Match(service.Title) || Match(service.State)
                    || Match(service.Publisher ?? "") || Match(service.Pid.ToString()),
                _ => true
            };
        }
    }

    private async void Quick(object sender, RoutedEventArgs e)
    {
        HomeNav.IsChecked = true;
        await Model.Quick();
    }
    private void Cancel(object sender, RoutedEventArgs e) => Model.Stop();
    private async void RefreshSpaceClick(object sender, RoutedEventArgs e) => await Model.RefreshCapacity();
    private async void StorageFirst(object sender, RoutedEventArgs e) => await Model.Files(Scope.Temp);
    private async void StorageSecond(object sender, RoutedEventArgs e) => await Model.Files(Scope.Downloads);
    private async void RepeatFiles(object sender, RoutedEventArgs e)
    {
        bool changes = ChangesTab.IsChecked == true;
        await Model.Files(Model.Storage.Area);
        if (changes && Model.Storage.Completed && Model.Ready)
            ChangesTab.IsChecked = true;
    }
    private async void VerifyStartupClick(object sender, RoutedEventArgs e) => await Model.CheckStartup();
    private async void InspectLock(object sender, RoutedEventArgs e) =>
        await Model.FindOwner(SkippedTable.SelectedItem as ScanIssue);
    private int inspection;
    private string? inspectionMessage;
    private WindowTarget? approvedWindow;
    private readonly CancellationTokenSource lifetime = new();
    private async void RequestClose(object sender, RoutedEventArgs e)
    {
        if (Model.Busy || approvedWindow is not { } target || machine is not Machine ||
            AppsTable.SelectedItem is not ProcessItem row || target.Key != row.Key) return;
        InvalidateInspection();
        IsEnabled = false;
        try
        {
            var before = await Task.Run(machine.Capacity);
            var result = await Task.Run(() => DesktopClose.Request(target, () => Dispatcher.Invoke(() =>
            {
                if (!IsLoaded || lifetime.IsCancellationRequested) return false;
                return MessageBox.Show(this, $"{target.App} (PID {target.Key.Pid}) için normal kapatma isteği gönderilsin mi? Kaydedilmemiş çalışmanızı kaybedebilirsiniz. Önce kaydedin.",
                    "Uygulamayı kapat", MessageBoxButton.YesNo, MessageBoxImage.Warning, MessageBoxResult.No) == MessageBoxResult.Yes;
            }), lifetime.Token));
            if (!IsLoaded) return;
            var after = await Task.Run(machine.Capacity);
            await Model.Applications(false);
            await Model.RefreshCapacity();
            string message = result switch
            {
                CloseResult.Closed => "Kapandı",
                CloseResult.Sent => "İstek gönderildi",
                CloseResult.StillRunning => "Hâlâ açık. Kaydetme penceresini kontrol edin",
                CloseResult.Tray => "Süreç çalışıyor, ana pencere görünmüyor",
                CloseResult.Changed => "Hedef değişti",
                CloseResult.Cancelled => "İptal edildi",
                CloseResult.Rejected => "İstek reddedildi",
                _ => "Kapanış doğrulanamadı"
            };
            Model.Report($"{message}   ·   Kullanılabilir RAM   {Format.Size(before.Available)} → {Format.Size(after.Available)}");
        }
        catch (Exception) { Model.Report("İşlem sonucu doğrulanamadı."); }
        finally { IsEnabled = true; }
    }
    private void InvalidateInspection()
    {
        approvedWindow = null;
        NormalClose.Visibility = Visibility.Collapsed;
        inspection++;
        if (inspectionMessage != null && Model.Status == inspectionMessage)
            Model.Report("Pencere bilgisi için seçili işlemi inceleyin.");
        inspectionMessage = null;
    }
    private async void InspectSelected(object sender, RoutedEventArgs e)
    {
        if (Model.Busy) return;
        if (AppsTable.SelectedItem is not ProcessItem item)
        {
            Model.Report("Önce listeden bir işlem seçin.");
            return;
        }
        int version = ++inspection;
        WindowStatus state;
        try { state = await Task.Run(() => machine.InspectWindow(item.Key)); }
        catch (Exception) { state = WindowStatus.Unknown; }
        if (version != inspection || Model.Busy || !AppsTable.IsVisible ||
            !ReferenceEquals(item, AppsTable.SelectedItem)) return;
        var target = state == WindowStatus.Visible && machine is Machine ?
            await Task.Run(() => DesktopClose.Inspect(item.Key)) : null;
        if (version != inspection || Model.Busy || !ReferenceEquals(item, AppsTable.SelectedItem)) return;
        approvedWindow = target;
        NormalClose.Visibility = target == null ? Visibility.Collapsed : Visibility.Visible;
        var reason = state switch
        {
            WindowStatus.Changed => "İşlem kapandı veya değişti. Listeyi yenileyin.",
            WindowStatus.Protected => "Korunan işlem.",
            WindowStatus.OtherSession => "Sistem veya farklı kullanıcı oturumu.",
            WindowStatus.Service => "Windows hizmeti barındırıyor.",
            WindowStatus.NoWindow => "Görünür ana pencere yok.",
            WindowStatus.Multiple => "Birden fazla görünür pencere var.",
            WindowStatus.Disabled => "Ana pencere bir iletişim kutusunu bekliyor olabilir.",
            WindowStatus.Visible => target == null ? "Tek görünür ana pencere. Kapatma için doğrulanamadı." : $"{target.App} doğrulandı.",
            _ => "Pencere veya işlem kimliği doğrulanamadı."
        };
        inspectionMessage = $"PID {item.Pid}  ·  {reason}";
        Model.Report(inspectionMessage);
    }

    private async void AppsFirst(object sender, RoutedEventArgs e) => await Model.Applications(false);
    private async void AppsSecond(object sender, RoutedEventArgs e)
    {
        if (StartupTab.IsChecked == true) ProcessesTab.IsChecked = true;
        await Model.Applications(true);
    }
    private async void ServicesFirst(object sender, RoutedEventArgs e) => await Model.ServiceList();
    private async void ServicesSecond(object sender, RoutedEventArgs e) => await Model.FilterServices();
    private async void ServiceSelected(object sender, SelectionChangedEventArgs e)
    {
        if (DetailScroll == null) return;
        DetailScroll.ScrollToTop();
        await Model.Detail(ServicesTable.SelectedItem as ServiceItem);
    }

    private void Pick(object sender, RoutedEventArgs e)
    {
        if (Model.Busy) return;
        Model.Storage.ToggleFile(StorageTable.SelectedItem as Entry);
        UpdateSelection();
    }

    private void ToggleSelected(object sender, RoutedEventArgs e)
    {
        if (Model.Busy) return;
        Model.Storage.TogglePreview();
        StorageSearch.Clear();
        UpdateSelection();
    }

    private void FileSelected(object sender, SelectionChangedEventArgs e) => UpdatePickButton();

    private void UpdatePickButton()
    {
        if (PickFile == null) return;
        var file = StorageTable.SelectedItem as Entry;
        DeleteOne.IsEnabled = Bench.AllowPermanent && Model.Storage.Selected.Count == 1;
        DeleteOne.Visibility = DeleteOne.IsEnabled ? Visibility.Visible : Visibility.Collapsed;
        PickFile.IsEnabled = Model.Storage.CanPick && file != null;
        PickFile.Content = file != null && Model.Storage.Includes(file) ? "Seçimden çıkar" : "Seçime ekle";
    }

    private void UpdateSelection()
    {
        if (!Model.Storage.ShowFilters) StorageAll.IsChecked = true;
        StorageFilters.IsEnabled = !Model.Storage.Previewing;
        StorageSearch.IsEnabled = !Model.Storage.Previewing;
        ApplyFilter();
        UpdatePickButton();
    }

    private void Reveal(object sender, RoutedEventArgs e)
    {
        if (StorageTable.SelectedItem is not Entry file) { Model.Report("Önce bir dosya seçin."); return; }
        if (!machine.Reveal(file)) Model.Report("Dosya doğrulanamadı. Listeyi yenileyin.");
    }

    private void StorageSettings(object sender, RoutedEventArgs e) => ShowCare(CareMode.WindowsCleanup);
    private void ReviewFiles(object sender, RoutedEventArgs e) => ShowCare(CareMode.Move);
    private void RestoreFiles(object sender, RoutedEventArgs e) => ShowCare(CareMode.Restore);
    private async void ShowCare(CareMode mode)
    {
        if (Model.Busy || mode == CareMode.Move && !Model.Storage.Previewing) return;
        var dialog = new CareWindow(this, machine, mode);
        dialog.ShowDialog();
        Model.Storage.ClearChoices();
        if (dialog.Attempted)
        {
            await Model.Files(Scope.Downloads);
            Model.Report("İşlem sonuçlarını Geri al listesinden kontrol edebilirsiniz.");
        }
        await Model.RefreshCapacity();
    }
    private void AppsSettings(object sender, RoutedEventArgs e) => OpenSettings(SettingsPage.Startup, "Uygulamalar → Başlangıç");
    private void OpenSettings(SettingsPage page, string location)
    {
        settingsOpened = machine.Settings(page);
        if (!settingsOpened) Model.Report($"Ayarlar açılamadı. Windows Ayarları → {location}");
    }
    internal void GoCare(object sender, RoutedEventArgs e) => CareNav.IsChecked = true;
    internal void GoTools(object sender, RoutedEventArgs e) => ToolsNav.IsChecked = true;
    internal async void GoRam(object sender, RoutedEventArgs e)
    {
        AppsNav.IsChecked = true;
        ProcessesTab.IsChecked = true;
        await Model.Applications(false);
    }
    private void GoGame(object sender, RoutedEventArgs e) { GoCare(sender,e); Bench.Select("Game"); }
    internal void OpenStorage() => StorageNav.IsChecked = true;
    internal void OpenRecovery() => ShowCare(CareMode.Restore);
    internal void LockWorkbench(bool busy) { Sidebar.IsEnabled = !busy; }
    internal void CareSummary(string text) => LastCare.Text = text;
    private async void DeleteSelected(object sender, RoutedEventArgs e)
    {
        if (Model.Busy || !Bench.AllowPermanent || Model.Storage.Selected is not [var file]) return;
        if (machine is not Machine) return;
        IsEnabled = false;
        try
        {
            var plan = await Task.Run(() => CleanupPlan.Personal(file));
            if (!IsLoaded) return;
            IsEnabled = true;
            if (MessageBox.Show(this, $"Bu dosya kalıcı olarak silinecek. Kurtarma ve Geri Dönüşüm Kutusu kullanılamaz. Eşitlenmediğini ve yedeğinizi doğrulayın.\n\n{file.FullPath}\n{ByteSize.Format(file.Size)}\n\nKalıcı olarak silinsin mi?",
                "Geri alınamaz", MessageBoxButton.YesNo, MessageBoxImage.Warning, MessageBoxResult.No) != MessageBoxResult.Yes) return;
            IsEnabled = false;
            var result = await Task.Run(() => plan.Execute(true, null, default));
            Bench.Record("Kalıcı silme",result);
            await Model.Files(Scope.Downloads);
            Model.Report(result.Removed == 1 ? "Bir dosya kalıcı olarak silindi." : "Silme doğrulanamadı. Listeyi kontrol edin.");
        }
        catch (Exception) { Model.Report("Silme onayı veya yerel dosya doğrulanamadı. Listeyi yenileyin."); }
        finally { IsEnabled = true; Model.Storage.ClearChoices(); }
    }

    private static bool SystemDark()
    {
        try { return Microsoft.Win32.Registry.GetValue(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize", "AppsUseLightTheme", 1) is 0; }
        catch (Exception) { return false; }
    }
    internal void SetTheme(int choice) => Theme(choice == 1 || choice == 2 && machine is Machine && SystemDark());
    private void SwitchTheme(object sender, RoutedEventArgs e) => Theme(!dark);
    private void Theme(bool night)
    {
        dark = night;
        UpdateThemeButton();
        foreach (var (key, light, dim) in new[]
        {
            ("Canvas","F4F7F9","10181E"), ("Card","FFFFFF","18232B"), ("Line","DFE6EB","33444F"),
            ("Ink","152937","F1F7FA"), ("MutedInk","516575","B0C2CF"), ("PrimaryFill","007665","007665"),
            ("Accent","007565","57DFC0"), ("Mint","E0F5EF","163F3B"), ("Lavender","EFEBFF","312C51"),
            ("Violet","714CC3","B59AFF"), ("Blue","2966B5","82B8FF"), ("Sky","E6F0FE","213956")
        })
        {
            var brush = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#" + (night ? dim : light)));
            brush.Freeze();
            Resources[key] = brush;
        }
    }
}
