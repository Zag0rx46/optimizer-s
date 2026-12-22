using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using OptimizerS.Core;
using OptimizerS.App;
using OptimizerS.Windows;

namespace OptimizerS.Preview;

// Standalone synthetic presentation check. Never construct a Windows provider.
internal static class Program
{
    [STAThread]
    public static int Main(string[] args)
    {
        if (args is ["--check-fixture", var path])
        {
            Check(!PackageGuard.AllowsPreview(path), "guard rejects native action fixture");
            return 0;
        }
        foreach (string dll in new[] { "OptimizerS.dll", "OptimizerS.Core.dll", "OptimizerS.Windows.dll" })
        {
            var binary = Path.Combine(AppContext.BaseDirectory, dll);
            Check(PackageGuard.AllowsPreview(binary), "only reviewed native actions in " + dll);
            var image = File.ReadAllBytes(binary);
            Check(!System.Text.Encoding.ASCII.GetString(image).Contains(@"\Users\", StringComparison.OrdinalIgnoreCase)
                && !System.Text.Encoding.Unicode.GetString(image).Contains(@"\Users\", StringComparison.OrdinalIgnoreCase),
                "no local profile paths in " + dll);
        }
        System.Globalization.CultureInfo.CurrentCulture = new("tr-TR");
        var app = new Application();
        var fixture = new Synthetic();
        var window = new MainWindow(fixture) { ShowInTaskbar = false, ShowActivated = false,
            WindowStartupLocation = WindowStartupLocation.Manual, Top = -12000, Left = -12000 };
        int result = 1;
        window.ContentRendered += async (_, _) =>
        {
            try
            {
                T Control<T>(string name) where T : FrameworkElement => (T)window.FindName(name);
                void Open(string name) => Control<RadioButton>(name + "Nav").IsChecked = true;
                var vm = window.Model;
                await vm.RefreshCapacity();
                Check(fixture.Reads.Count == 0 && !vm.Busy, "no automatic scans");
                Check(window.FindName("ReviewStatus") is TextBlock, "accessible review status");
                Check(window.InputBindings.OfType<System.Windows.Input.KeyBinding>().Any(k =>
                    k.Key == System.Windows.Input.Key.F && k.Modifiers == System.Windows.Input.ModifierKeys.Control),
                    "Ctrl+F is bound to current view");
                await Save(window, "home");
                Check(!Control<RadioButton>("TrialNav").IsVisible, "production navigation without demo");
                Check(Control<Button>("NormalClose").Visibility==Visibility.Collapsed, "no unverified normal close");
                Check(typeof(MainWindow).Assembly.GetType("OptimizerS.App.TrialSession")==null, "demo code excluded from package");
                await CheckWorkbench(window);
                Check(window.FindName("CareNav") is RadioButton && window.FindName("ToolsNav") is RadioButton,
                    "maintenance and analysis navigation");
                Check(window.FindName("DeleteOne") is Button {IsEnabled:false}, "no implicit personal delete selection");
                Check(window.FindName("RefreshSpace") is Button, "space refresh without a scan");
                fixture.FreeDelta = 2_000_000_000;
                await vm.RefreshCapacity();
                Check(Control<TextBlock>("SpaceChange").Text.Contains("2,0 GB arttı") && fixture.Reads.Count == 0,
                    "actual increase independent of listed file sizes");
                fixture.FreeDelta = -750_000_000;
                await vm.RefreshCapacity();
                Check(Control<TextBlock>("SpaceChange").Text.Contains("750,0 MB azaldı"), "actual decrease");
                fixture.FreeDelta = 0;
                await vm.RefreshCapacity();
                await vm.FilterServices();
                Check(vm.Services.Rows.Count == 1 && vm.Services.ThirdParty, "publisher filter before first review");
                await vm.Quick();
                Check(fixture.Reads.SequenceEqual([Scope.Temp]) && vm.Storage.Rows.Count == 2, "temp only");
                Check(vm.Services.Rows.Count == 4 && vm.Apps.Rows.Count == 4 && vm.Ready, "quick review");
                await Save(window, "summary");
                Open("Storage");
                Check(window.FindName("CleanupButton") is Button && window.FindName("RecoveryButton") is Button,
                    "explicit cleanup and recovery entry points");
                await vm.Files(Scope.Downloads);
                await Save(window, "storage");
                var grid = Control<DataGrid>("StorageTable");
                Check(grid.SelectedItem == null && grid.Items.Count == 3 && vm.Storage.Rows[0].Name == "Arşiv.zip", "unselected sorted downloads");
                Check(Control<TextBox>("StorageSearch").Focusable &&
                    !string.IsNullOrWhiteSpace(System.Windows.Automation.AutomationProperties.GetName(Control<TextBox>("StorageSearch"))),
                    "keyboard and screen reader search label");
                Control<TextBox>("StorageSearch").Text = "Örnek";
                Check(grid.Items.Count == 1, "search");
                Control<TextBox>("StorageSearch").Clear();
                Control<RadioButton>("StorageLarge").IsChecked = true;
                Check(grid.Items.Count == 1 && !vm.Storage.AnyChosen, "100 MB filter without automatic selection");
                Control<TextBox>("StorageSearch").Text = "Örnek";
                Check(grid.Items.Count == 0, "size and search intersect");
                Control<TextBox>("StorageSearch").Clear();
                Control<RadioButton>("StorageOld").IsChecked = true;
                Check(grid.Items.Count == 2 && !vm.Storage.AnyChosen, "unchanged for 90 days");
                await Save(window, "storage-filtered");
                Check(window.FindName("StorageCombined") is RadioButton, "combined age and size filter");
                Control<RadioButton>("StorageCombined").IsChecked = true;
                Check(grid.Items.Count == 1 && ((Entry)grid.Items[0]).Name == "Arşiv.zip" && !vm.Storage.AnyChosen,
                    "large and old intersection leaves choices empty");
                Control<RadioButton>("BreakdownTab").IsChecked = true;
                await Save(window, "breakdown");
                var groups = Control<DataGrid>("BreakdownTable");
                Check(groups.IsVisible && groups.Items.Count == 3 && groups.SelectedIndex == -1,
                    "file type totals ignore view filters");
                groups.SelectedIndex = 0;
                Control<Button>("ShowGroup").RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));
                Check(grid.IsVisible && grid.Items.Count == 1 && ((Entry)grid.Items[0]).Name == "Arşiv.zip" &&
                    !vm.Storage.AnyChosen, "open largest group without selection");
                Control<TextBox>("StorageSearch").Text = "Kurulum";
                Check(grid.Items.Count == 0, "file group respects search");
                Control<TextBox>("StorageSearch").Clear();
                Control<RadioButton>("StorageAll").IsChecked = true;
                void Click(string name) => Control<Button>(name).RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));
                grid.SelectedIndex = 0;
                Click("PickFile");
                Check(vm.Storage.SelectionInfo.Contains("1 seçili") && vm.Storage.SelectionInfo.Contains("GB"),
                    "selected total is visible before preview");
                grid.SelectedIndex = 1;
                Click("PickFile");
                Control<RadioButton>("StorageLarge").IsChecked = true;
                Click("ShowChosen");
                Check(grid.Items.Count == 2 && fixture.Reads.Count == 2, "preview only explicit downloads");
                Check(!Control<DockPanel>("StorageFilters").IsVisible, "preview cannot look like a filtered list");
                await Save(window, "file-preview");
                Check(vm.Storage.Selected.Count == 2 && Control<Button>("ReviewMove").IsVisible,
                    "only previewed files enter a review");
                async Task<CareWindow> OpenCare(CareMode mode)
                {
                    var dialog = new CareWindow(window, fixture, mode)
                    {
                        ShowActivated = false, WindowStartupLocation = WindowStartupLocation.Manual, Top = -12000, Left = -12000
                    };
                    dialog.Show();
                    for (int i = 0; i < 200 && ((Button)dialog.FindName("Abort")).Content.ToString() == "Durdur"; i++)
                        await Task.Delay(10);
                    await window.Dispatcher.InvokeAsync(() => { }, DispatcherPriority.ApplicationIdle);
                    return dialog;
                }
                var blocked = await OpenCare(CareMode.Move);
                Check(((Button)blocked.FindName("Abort")).IsDefault &&
                    !((Button)blocked.FindName("Proceed")).IsVisible, "unsafe storage offers no action");
                blocked.Close();
                fixture.UncertainCloud = true;
                var cloud = await OpenCare(CareMode.Move);
                Check(((TextBlock)cloud.FindName("Notice")).Text.Contains("Windows eşitleme", StringComparison.OrdinalIgnoreCase)
                    && !((Button)cloud.FindName("Proceed")).IsVisible, "cloud uncertainty is explained and fail-closed");
                cloud.Close();
                fixture.UncertainCloud = false;
                fixture.AvailableVault = new SampleSession();
                var review = await OpenCare(CareMode.Move);
                var proceed = (Button)review.FindName("Proceed");
                Check(!proceed.IsEnabled && ((DataGrid)review.FindName("Items")).Items.Count == 2 &&
                    fixture.AvailableVault.Reviewed == 2, "exact visible selection and default refusal");
                ((CheckBox)review.FindName("LocalOnly")).IsChecked = true;
                Check(proceed.IsEnabled && !proceed.IsDefault, "separate local confirmation for move");
                await Save(review, "review-move");
                review.Close();
                Check(fixture.AvailableVault.Disposed && fixture.AvailableVault.Writes == 0,
                    "closing without approval has no effect");
                fixture.AvailableVault = new SampleSession();
                var restore = await OpenCare(CareMode.Restore);
                var held = (DataGrid)restore.FindName("Items");
                var back = (Button)restore.FindName("Proceed");
                ((CheckBox)restore.FindName("LocalOnly")).IsChecked = true;
                Check(held.SelectedIndex == -1 && !back.IsEnabled, "no default restoration");
                held.SelectedIndex = 1;
                Check(!back.IsEnabled, "ambiguous item unavailable");
                held.SelectedIndex = 0;
                Check(back.IsEnabled && !back.IsDefault, "only selected verified record");
                await Save(restore, "review-restore");
                restore.Close();
                Check(fixture.AvailableVault.Disposed && fixture.AvailableVault.Writes == 0, "no automatic replay");
                fixture.AvailableVault = null;
                var cleanup = await OpenCare(CareMode.WindowsCleanup);
                await Save(cleanup, "cleanup");
                var start = (Button)cleanup.FindName("Proceed");
                Check(start.IsEnabled && fixture.Opened == 0, "Windows cleanup requires explicit launch");
                start.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                Check(fixture.Opened == 1 && start.Content.ToString()!.Contains("yeniden"), "only storage settings requested");
                fixture.FreeDelta += 3000000;
                start.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                for (int j = 0; j < 100 && !cleanup.Ready; j++) await Task.Delay(10);
                Check(((TextBlock)cleanup.FindName("Notice")).Text.Contains("3,0 MB arttı") && fixture.Opened == 1,
                    "independent free space change");
                fixture.FreeDelta -= 3000000;
                cleanup.Close();
                fixture.Growth = 80;
                await vm.Files(Scope.Downloads);
                await window.Dispatcher.InvokeAsync(() => { }, DispatcherPriority.ApplicationIdle);
                Check(grid.Items.Count == 3 && !Control<Button>("ShowChosen").IsEnabled, "refresh clears selection");
                Check(Control<RadioButton>("StorageAll").IsChecked == true, "new inventory resets filters");
                Check(!Control<RadioButton>("StorageKind").IsVisible, "category reset on rescan");
                Check(window.FindName("ChangesTab") is RadioButton, "disk comparison is available");
                Check(window.FindName("SkippedTab") is RadioButton && window.FindName("FindOwner") is Button,
                    "skipped reasons and manual lock inspection");
                Control<RadioButton>("ChangesTab").IsChecked = true;
                await Save(window, "changes");
                var changes = Control<DataGrid>("ChangesTable");
                Check(changes.IsVisible && changes.Items.Count == 1 && vm.Storage.Changes.Single().Delta == (80L << 20),
                    "same-scope growth, filtered selection ignored");
                Control<RadioButton>("SkippedTab").IsChecked = true;
                Check(Control<DataGrid>("SkippedTable").Items.Count == 1, "grouped skip counts");
                fixture.WithLock = true;
                await vm.Files(Scope.Downloads);
                Control<RadioButton>("SkippedTab").IsChecked = true;
                await Save(window, "skipped");
                var skips = Control<DataGrid>("SkippedTable");
                Check(skips.IsVisible && skips.Items.Count == 2 && fixture.Queries == 0 &&
                    vm.Storage.Changes.Count == 0, "no automatic lock query or partial comparison");
                skips.SelectedItem = vm.Storage.Issues.Single(x => x.File != null);
                Control<Button>("FindOwner").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                for (int j = 0; j < 100 && vm.Busy; j++) await Task.Delay(10);
                Check(fixture.Queries == 1 && vm.Storage.LockMessage.Contains("Deneme"), "selected lock query only");
                skips.SelectedItem = null;
                Check(!vm.Storage.LockMessage.Contains("Deneme"), "selection clears owner");
                fixture.WithLock = false;
                fixture.Growth = 90;
                await vm.Files(Scope.Downloads);
                Check(grid.IsVisible && vm.Storage.Changes.Single().Delta == (10L << 20), "last complete baseline survives");
                fixture.Unknown = true;
                fixture.Growth = 130;
                await vm.Files(Scope.Downloads);
                Check(vm.Storage.Changes.Count == 0, "unknown skip blocks comparison");
                fixture.Unknown = false;
                await vm.Files(Scope.Temp);
                Check(vm.Storage.Changes.Count == 0 && vm.Storage.Comparison.Contains("0 yeni"), "separate temp baseline");
                await vm.Files(Scope.Downloads);
                Check(vm.Storage.Changes.Single().Delta == (40L << 20), "no ambiguous measurement in history");
                Open("Apps");
                await Save(window, "apps");
                Check(vm.Free == "158,9 GB" && vm.Available == "7,1 GB" && vm.Storage.Summary.Contains("GB"),
                    "consistent decimal size labels");
                void Tab(string name) => Control<RadioButton>(name).IsChecked = true;
                Tab("StartupTab");
                Check(window.FindName("VerifyStartup") is Button, "startup signature filters available");
                await Save(window, "startup");
                Check(Control<DataGrid>("StartupTable").IsVisible && Control<DataGrid>("StartupTable").ActualHeight >= 154,
                    "at least three complete startup rows");
                Check(Descendants<TextBlock>(Control<DockPanel>("AppsPage")).Any(b => b.IsVisible && b.Text.Contains("18 başlangıç kaydı")),
                    "startup footer reflects active list");
                var startup = Control<DataGrid>("StartupTable");
                Check(fixture.Verifications == 0, "no automatic signature queries");
                await vm.CheckStartup();
                Check(fixture.Verifications == 1 && startup.Items.Count == 18, "only known image checked");
                Control<RadioButton>("VerifiedOnly").IsChecked = true;
                Check(startup.Items.Count == 1, "verified signature filter");
                Control<RadioButton>("RunOnly").IsChecked = true;
                Check(startup.Items.Count == 0, "source intersects signature");
                Control<RadioButton>("UnverifiedOnly").IsChecked = true;
                Check(startup.Items.Count == 9, "unknown is not classified as unsigned");
                Control<RadioButton>("AllSources").IsChecked = true;
                Control<RadioButton>("AllSigns").IsChecked = true;
                Control<TextBox>("AppsSearch").Text = "Yayıncı";
                Check(startup.Items.Count == 1, "publisher search");
                Control<TextBox>("AppsSearch").Clear();
                await Save(window, "signatures");
                Tab("TotalsTab");
                await Save(window, "totals");
                Check(Control<DataGrid>("TotalsTable").IsVisible && vm.Apps.Totals.Count == 3 && vm.Apps.Totals[0].Bytes == (556L << 20), "application totals");
                Control<TextBox>("AppsSearch").Text = "1078";
                Check(Control<DataGrid>("TotalsTable").Items.Count == 1, "search grouped PIDs");
                Tab("ProcessesTab");
                var processes = Control<DataGrid>("AppsTable");
                processes.SelectedIndex = 0;
                Click("InspectWindow");
                for (int n = 0; n < 100 && !vm.Status.Contains("Tek görünür"); n++) await Task.Delay(10);
                Check(vm.Status.Contains("Tek görünür") && fixture.CheckedKey == new ProcessKey(1702, 7),
                    "window inspection bound to selected process creation time");
                processes.SelectedIndex = 1;
                Check(!vm.Status.Contains("1702"), "selection change invalidates previous window finding");
                vm.Apps.Begin([]);
                for (int sample = 1; sample <= 16; sample++)
                    vm.Apps.Apply([new(new(1024, 1), "Sabit", 160_000_000), new(new(3006, 0), "Belirsiz", null),
                        new(new(2048, sample), "Değişen", 16_000_000)], sample);
                await window.Dispatcher.InvokeAsync(() => { }, DispatcherPriority.ApplicationIdle);
                var repeated = Control<CheckBox>("AlwaysSeen");
                Check(repeated.IsVisible, "complete observation offers filter");
                repeated.IsChecked = true;
                Check(processes.Items.Count == 1 && ((ProcessItem)processes.Items[0]).Name == "Sabit",
                    "reused and unverifiable PIDs excluded");
                Check(Control<TextBlock>("ProcessSummary").Text.Contains("1 sonuç"), "filtered count matches visible rows");
                await Save(window, "observation");
                await vm.Applications(false);
                Check(!repeated.IsVisible && repeated.IsChecked == false, "snapshot clears observation filter");
                await Save(window, "window-check");
                var monitor = vm.Applications(true);
                vm.Stop();
                await monitor;
                Check(!vm.Busy && vm.Status.StartsWith("Durduruldu"), "cancel observation");
                Open("Services");
                await vm.ServiceList();
                Control<DataGrid>("ServicesTable").SelectedIndex = 0;
                await vm.Detail(vm.Services.Rows[0]);
                Control<Button>("ThemeButton").RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));
                await Save(window, "services-dark");
                Check(Control<ScrollViewer>("DetailScroll").ViewportHeight >= 100, "several lines of service detail");
                var expand = Control<Button>("ExpandDetails");
                expand.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));
                await Save(window, "detail-expanded");
                Check(Control<ScrollViewer>("DetailScroll").ViewportHeight >= 220, "expand service details");
                expand.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));
                await vm.FilterServices();
                Check(vm.Services.Rows.Count == 1 && vm.Services.ThirdParty, "publisher filter");
                await vm.Applications(false);
                window.Width = 920; window.Height = 650;
                Open("Apps");
                await Save(window, "small");
                window.Width = 760; window.Height = 520;
                await Save(window, "narrow-apps");
                Check(Control<Grid>("Layout").LayoutTransform.Value.IsIdentity &&
                    Control<DataGrid>("AppsTable").ActualHeight >= 136, "readable compact table without scaled text");
                Tab("StartupTab");
                await Save(window, "narrow-startup");
                Check(Control<DataGrid>("StartupTable").ActualHeight >= 154, "compact startup list");
                Check(!vm.Apps.SignaturesReady && !Control<RadioButton>("VerifiedOnly").IsVisible, "no stale verified state");
                await vm.CheckStartup();
                await Save(window, "narrow-signatures");
                Check(startup.ActualHeight >= 154 && Control<RadioButton>("UnverifiedOnly").IsVisible,
                    "compact signature filters leave three rows visible");
                Tab("ProcessesTab");
                Open("Services");
                await vm.ServiceList();
                Control<DataGrid>("ServicesTable").SelectedIndex = 0;
                await vm.Detail(vm.Services.Rows[0]);
                await Save(window, "narrow-services");
                Check(Control<DataGrid>("ServicesTable").ActualHeight >= 100 && Control<ScrollViewer>("DetailScroll").ViewportHeight >= 72, "compact service split");
                window.Width = 740; window.Height = 480;
                Open("Apps");
                Tab("StartupTab");
                await Save(window, "minimum-signatures");
                Check(startup.ActualHeight >= 118, "minimum signature filters leave two rows visible");
                Tab("ProcessesTab");
                Open("Storage");
                await Save(window, "minimum-storage");
                Check(grid.ActualHeight >= 118 && grid.IsVisible, "compact download filters leave rows visible");
                Tab("BreakdownTab");
                await Save(window, "minimum-breakdown");
                Check(groups.ActualHeight >= 118 && groups.IsVisible, "compact breakdown height");
                Tab("FilesTab");
                foreach (string pageName in new[] { "Home", "Storage", "Apps", "Services", "Trial" })
                {
                    var navItem = Control<RadioButton>(pageName + "Nav");
                    var peer = System.Windows.Automation.Peers.UIElementAutomationPeer.CreatePeerForElement(navItem);
                    Check(navItem.IsTabStop && navItem.Focusable && peer?.GetName() == navItem.Content.ToString(),
                        "compact navigation accessible name " + pageName);
                }
                Check(System.Windows.Input.ApplicationCommands.Find.CanExecute(null, window), "search command available in storage");
                await Save(window, "storage-150", 1.5);
                await Save(window, "storage-200", 2);
                Open("Services");
                fixture.LongDetails = true;
                await vm.ServiceList();
                Control<DataGrid>("ServicesTable").SelectedIndex = 0;
                await vm.Detail(vm.Services.Rows[0]);
                await Save(window, "minimum-services");
                var scroll = Control<ScrollViewer>("DetailScroll");
                var page = Control<DockPanel>("ServicesPage");
                Check(scroll.TranslatePoint(new Point(0, scroll.ActualHeight), page).Y <= page.ActualHeight &&
                    scroll.ScrollableHeight > 0, "service scroll stays inside window");
                scroll.ScrollToEnd();
                await Save(window, "detail-bottom");
                Check(scroll.VerticalOffset >= scroll.ScrollableHeight - 1, "all dependencies reachable");
                Open("Apps");
                await Save(window, "minimum-apps");
                var longCell = Descendants<TextBlock>(Control<DataGrid>("AppsTable")).First(t => t.Text == "Hizmet Ana Bilgisayarı");
                Check(longCell.TextTrimming == TextTrimming.CharacterEllipsis && longCell.FontSize >= 14,
                    "legible long process name");
                fixture.Many = true;
                await vm.Files(Scope.Temp);
                Check(vm.Storage.Rows.Count == 10000 && !vm.Busy, "10k results");
                fixture.Deny = true;
                await vm.Quick();
                Check(vm.Status.StartsWith("Kısmi") && vm.Storage.Rows.Count == 0, "partial scan");
                Open("Storage");
                await window.Dispatcher.InvokeAsync(() => { }, DispatcherPriority.ApplicationIdle);
                Check(Descendants<TextBlock>(Control<DockPanel>("StoragePage")).Any(t => t.Text.StartsWith("Klasör doğrulanamadı")), "rendered access error");
                fixture.Deny = false;
                fixture.Many = false;
                var retry = Control<Button>("RepeatScan");
                Check(retry.IsVisible && retry.IsEnabled, "retry available after failure");
                retry.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                for (int j = 0; j < 100 && vm.Busy; j++) await Task.Delay(10);
                Check(vm.Storage.Rows.Count == 2 && !vm.Storage.AnyChosen, "retry same scope without old selection");
                fixture.WaitForCancel = true;
                var reading = vm.Files(Scope.Downloads);
                await fixture.Entered.Task.WaitAsync(TimeSpan.FromSeconds(3));
                Open("Storage");
                await Save(window,"active");
                vm.Stop();
                await reading;
                Check(!vm.Storage.Summary.Contains("İnceleniyor") && vm.Ready, "cancel before first file");
                await window.Dispatcher.InvokeAsync(() => { }, DispatcherPriority.ApplicationIdle);
                Check(Descendants<TextBlock>(Control<DockPanel>("StoragePage")).Any(t => t.Text == "İnceleme durduruldu"), "rendered stop state");
                Open("Apps");
                fixture.FailProcesses = true;
                await vm.Applications(false);
                Check(vm.Apps.Rows.Count == 0, "no stale process samples");
                var incomplete = new MainViewModel(new Synthetic { Partial = true });
                await incomplete.Files(Scope.Downloads);
                Check(incomplete.Storage.SkipLabel.Contains("(1)") && incomplete.Storage.Issues.Single().Count == 1
                    && !incomplete.Storage.Completed && !incomplete.Storage.CanPick, "partial skip reasons match their count");
                window.Width = 760; window.Height = 520;
                await Save(window, "compact");
                Check(window.ActualWidth <= 760 && window.ActualHeight <= 520 &&
                    Control<DataGrid>("AppsTable").ActualHeight >= 90, "compact desktop");
                window.Width = 1110; window.Height = 750;
                await CheckTrial(window, fixture);
                var display = new StorageViewModel();
                string lastText = "";
                display.PropertyChanged += (_, e) =>
                {
                    if (e.PropertyName == "" || e.PropertyName == nameof(display.SelectionInfo))
                        lastText = display.SelectionInfo;
                };
                display.Begin(true);
                display.Stop();
                Check(lastText == "İnceleme durduruldu", "standalone stop notification");
                display.Begin(false);
                display.Failed();
                Check(lastText.StartsWith("Klasör doğrulanamadı"), "standalone failure notification");
                var lifecycle = new Synthetic();
                var second = new MainWindow(lifecycle) { ShowActivated = false, ShowInTaskbar = false,
                    WindowStartupLocation = WindowStartupLocation.Manual, Left = -12000, Top = -12000 };
                second.Show();
                lifecycle.HoldProcesses = true;
                ((Button)second.FindName("VerifyStartup")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                for (int i = 0; i < 100 && second.Model.Busy && !lifecycle.Paused.Task.IsCompleted; i++) await Task.Delay(10);
                if (second.Model.Busy) second.Model.Stop();
                lifecycle.HoldProcesses = false;
                await Task.Delay(100);
                Check(!lifecycle.Paused.Task.IsCompleted && lifecycle.Verifications == 1 &&
                    second.Model.Apps.SignaturesReady, "first signature request runs independently of process scans");
                var observing = second.Model.Applications(true);
                for (int i = 0; i < 200 && second.Model.Apps.Rows.Count == 0; i++) await Task.Delay(10);
                Check(second.Model.Apps.Rows.Count != 0 && second.Model.Busy, "sampling active before closing");
                second.Close();
                await observing.WaitAsync(TimeSpan.FromSeconds(3));
                Check(!second.Model.Busy && second.Model.Status.StartsWith("Durduruldu"),
                    "closing window releases observation timer");
                var host = new Sample(new(55, 10), "Host", 80L << 20);
                var services = new ServicesViewModel();
                services.Apply(ServiceGroups.Bind(Enumerable.Range(1, 3)
                    .Select(n => new ServiceRow($"svc{n}", $"Test {n}", "Çalışıyor", 55)).ToArray(), [host], [host]));
                Check(services.Rows.Count(r => r.Memory == "Ortak") == 2 &&
                    services.Rows.Count(r => r.Memory == "83,9 MB") == 1, "single shared memory amount for three services");
                result = 0;
            }
            catch (Exception ex) { Console.Error.WriteLine(ex); }
            finally { window.Close(); app.Shutdown(); }
        };
        app.Run(window);
        return result;
    }

    private static async Task CheckWorkbench(MainWindow window)
    {
        var bench=(Workbench)window.FindName("Bench");
        var tools=(AnalysisPanel)bench.FindName("Analysis");
        void Open(string name) => ((RadioButton)window.FindName(name+"Nav")).IsChecked=true;
        void Tab(string name) => bench.Select(name);
        Open("Care");
        Check(!bench.AllowPermanent && !((Button)bench.FindName("RunCare")).IsEnabled, "cleanup requires explicit opt-in");
        await Save(window,"smart");
        bench.Record("Temp",new CareResult(82,3,79,0,0,12288000,131090000000,131100000000,false),TimeSpan.FromSeconds(1.2),2460000000,2450000000);
        await Save(window,"results");
        Check(((TextBlock)bench.FindName("Outcome")).Text.Contains("12,3 MB") &&
            ((TextBlock)bench.FindName("Outcome")).Text.Contains("10,0 MB"), "measured change distinct from logical removal");
        Tab("Browser"); await Save(window,"browser");
        Tab("Game"); await Save(window,"game");
        Tab("History"); await Save(window,"history");
        Check(bench.FindName("Recycle") is Button {IsVisible:true}, "open recycle bin without automatic emptying");
        Check(((TextBlock)window.FindName("MachineUse")).Text.Contains("GB"), "used physical RAM shown");
        Open("More"); await Save(window,"settings");
        Tab("About"); await Save(window,"about");
        Open("Tools");
        Entry Example(string name, long mb) => new(name,@"C:\Örnek\İndirilenler\"+name,mb*1000000, DateTime.Today.AddDays(-92),name);
        var list = new List<Entry>{Example("Deniz.mp4",2200), Example("Yedek.zip",1500), Example("Albüm.7z",850),
            Example("Araçlar.iso",400), Example("Kurulum.msi",201), Example("Yol.jpg",4), Example("Yol (2).jpg",4)};
        var result=new DiskSet(list,[new(1,list[^2]),new(1,list[^1])],2,false);
        tools.Display(result);
        await Save(window,"map");
        var grid = (DataGrid)tools.FindName("Files");
        Check(grid.Items.Count==7 && grid.SelectedItem==null && grid.IsReadOnly, "read-only map without selection");
        Tab("Large"); tools.Display(result); await Save(window,"large");
        Check(grid.Items.Count==5,"large file threshold");
        Tab("Copies"); tools.Display(result); await Save(window,"duplicates");
        Check(grid.Items.Count==2 && grid.SelectedItem==null,"no default duplicate action");
        Tab("Installed");
        tools.Display(new InstalledList([new("Ses düzenleyici","Örnek","2.1",DateTime.Today,90000000,"MSI",true),
            new("Fotoğraf arşivi","Örnek","1.2",null,null,"Win32",false)],0));
        await Save(window,"installed");
        Check(!((Button)tools.FindName("Manage")).IsEnabled,"no default uninstall action");
        window.Width=740;window.Height=480;
        await Save(window,"compact-installed");
        Check(((DataGrid)tools.FindName("Installed")).ActualHeight>=95,"compact program table");
        Open("Care");
        window.SetTheme(1);
        await Save(window,"smart-dark");
        window.Width=1366;window.Height=768;
        await Save(window,"smart-125",1.25);
        window.Width=1280;window.Height=720;
        await Save(window,"smart-150",1.5);
        await Save(window,"smart-175",1.75);
        await Save(window,"smart-200",2);
        window.Width=1110;window.Height=750;
        window.SetTheme(0);
        Open("Home");
    }
    private static async Task CheckTrial(MainWindow window, Synthetic source)
    {
        int reads = source.Reads.Count;
        var nav = window.FindName("TrialNav") as RadioButton;
        Check(nav != null, "safe rehearsal page");
        var trial = new TrialPanel();
        ((ContentControl)window.FindName("TrialPage")).Content = trial;
        nav!.Visibility = Visibility.Visible;
        nav.IsChecked = true;
        var home = (RadioButton)window.FindName("HomeNav");
        T Get<T>(string name) where T : FrameworkElement => (T)trial.FindName(name);
        void Click(string name) => Get<Button>(name).RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));
        Task Idle() => window.Dispatcher.InvokeAsync(() => { }, DispatcherPriority.ApplicationIdle).Task;
        await Save(window, "trial");
        Check(!((FrameworkElement)window.FindName("QuickButton")).IsVisible &&
            !((FrameworkElement)window.FindName("PageFooter")).IsVisible, "no live scan action or stale status in trial");
        var list = Get<ItemsControl>("TrialFiles");
        var checks = Descendants<CheckBox>(list).ToList();
        Check(checks.Count == 3 && checks.All(c => c.IsChecked == false) && !Get<Button>("ReviewFiles").IsEnabled,
            "no default choice or bulk action");
        checks[0].IsChecked = true;
        checks[2].IsChecked = true;
        Click("ReviewFiles");
        await Save(window, "approval");
        void CheckTheme(ItemsControl container)
        {
            var names = Descendants<TextBlock>(container).Where(b => b.Text.EndsWith(".zip")).ToArray();
            Check(names.Length == 1 && names[0].Foreground == window.Resources["Ink"], "filename uses theme foreground");
        }
        CheckTheme(Get<ItemsControl>("DecisionFiles"));
        Check(Get<Button>("Decline").IsDefault && !Get<Button>("Accept").IsDefault &&
            Get<TextBlock>("DecisionText").Text.Contains("2 dosya"), "default cancel and exact count");
        Click("Decline");
        Check(list.Items.Count == 3, "cancel does not move");
        Click("ReviewFiles");
        home.IsChecked = true;
        nav.IsChecked = true;
        await Idle();
        Check(!Get<Button>("Accept").IsVisible && list.Items.Count == 3, "leaving invalidates confirmation");
        checks = Descendants<CheckBox>(list).ToList();
        checks[0].IsChecked = true;
        Click("ReviewFiles");
        Click("Accept");
        await WaitFor(() => list.Items.Count == 2);
        await Save(window, "undo");
        var held = Get<ItemsControl>("TrialHeld");
        CheckTheme(held);
        var restore = Descendants<Button>(held).Single();
        restore.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));
        Click("Accept");
        await WaitFor(() => list.Items.Count == 3);
        Check(held.Items.Count == 0 && source.Reads.Count == reads, "in-memory move and restore");
        Get<RadioButton>("WindowTab").IsChecked = true;
        await Save(window, "trial-windows");
        var buttons = Descendants<Button>(Get<ItemsControl>("TrialWindows")).Where(b => b.IsEnabled && b.IsVisible).ToArray();
        Check(buttons.Length == 3, "protected app has no close option");
        buttons[0].RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));
        await Idle();
        Check(Get<TextBlock>("DecisionText").Text.Contains("Kaydedilmemiş"), "save warning");
        Click("Accept");
        await Idle();
        Check(Get<TextBlock>("TrialResult").Text.Contains("Kapandı") && source.Reads.Count == reads, "single simulated window");
        window.Width = 740; window.Height = 480;
        await Save(window, "trial-compact");
        ((Button)window.FindName("ThemeButton")).RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));
        Get<RadioButton>("FileTab").IsChecked = true;
        await Save(window, "trial-light-compact");
        static async Task WaitFor(Func<bool> ok)
        {
            for (int n = 0; n < 100 && !ok(); n++) await Task.Delay(20);
            if (!ok()) throw new InvalidOperationException("Trial transition");
            await Task.Delay(30);
        }
    }

    private static IEnumerable<T> Descendants<T>(DependencyObject root) where T : DependencyObject
    {
        for (int i = 0; i < VisualTreeHelper.GetChildrenCount(root); i++)
        {
            var child = VisualTreeHelper.GetChild(root, i);
            if (child is T match) yield return match;
            foreach (var item in Descendants<T>(child)) yield return item;
        }
    }

    private static void Check(bool ok, string name)
    {
        if (!ok) throw new InvalidOperationException(name);
        Console.WriteLine("PASS " + name);
    }
    private static async Task Save(Window window, string name, double scale = 1)
    {
        await window.Dispatcher.InvokeAsync(() => { }, DispatcherPriority.ApplicationIdle);
        var root = (FrameworkElement)window.Content;
        root.UpdateLayout();
        var bitmap = new RenderTargetBitmap((int)Math.Ceiling(root.ActualWidth * scale),
            (int)Math.Ceiling(root.ActualHeight * scale), 96 * scale, 96 * scale, PixelFormats.Pbgra32);
        bitmap.Render(root);
        if (scale > 1)
            Check(bitmap.PixelWidth / scale >= root.ActualWidth && bitmap.PixelHeight / scale >= root.ActualHeight,
                "full client area rendered at " + (100 * scale) + "%");
        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(bitmap));
        string dir = Path.Combine(AppContext.BaseDirectory, "snapshots");
        Directory.CreateDirectory(dir);
        using var stream = File.Create(Path.Combine(dir, name + ".png"));
        encoder.Save(stream);
    }
}

internal sealed class Synthetic : IMachine
{
    public List<Scope> Reads { get; } = [];
    public bool Many, Deny, WaitForCancel, FailProcesses, LongDetails;
    public TaskCompletionSource Entered { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
    public long FreeDelta, Growth;
    public bool WithLock, Unknown, Partial, HoldProcesses;
    public TaskCompletionSource Paused { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
    public int Queries, Verifications;
    public string? StartupPublisher(string image) { Verifications++; return "Deneme Yayıncı"; }
    public string[] LockOwners(Scope scope, Entry file, CancellationToken ct) { Queries++; return ["Deneme"]; }
    public Capacity Capacity() => new("C:", (148L << 30) + FreeDelta, 512L << 30, 6800L << 20, 16L << 30);
    public async IAsyncEnumerable<Entry> Files(Scope scope,
        [System.Runtime.CompilerServices.EnumeratorCancellation] CancellationToken ct)
    {
        await Task.Yield();
        Reads.Add(scope);
        if (Deny) throw new UnauthorizedAccessException();
        if (Partial)
        {
            yield return Entry.Skip("Alt klasör");
            yield return new("test", "synthetic", 1, DateTime.Today, "1");
            throw new UnauthorizedAccessException();
        }
        if (WaitForCancel) { Entered.TrySetResult(); await Task.Delay(-1,ct); }
        int i = 0;
        string[] names = scope == Scope.Temp ? ["Uygulama.tmp", "Önbellek.dat"] :
            ["Örnek belge.pdf", "Arşiv.zip", "Kurulum.exe"];
        foreach (var name in Many ? Enumerable.Range(0,10000).Select(x => x+".tmp") : names.AsEnumerable())
        {
            ct.ThrowIfCancellationRequested();
            var size = name == "Arşiv.zip" ? 3400L + Growth : ++i*30L;
            yield return new Entry(name, @"C:\Demo\" + name, size << 20,
                DateTime.Today.AddDays(name == "Kurulum.exe" ? -1 : -100), name);
        }
        yield return Entry.Skip("Alt klasör");
        if (Unknown) yield return Entry.Skip("Yeni bir belirsizlik");
        if (WithLock) yield return new("Arşiv.tmp", "synthetic", 1, DateTime.Today, "locked", "Kilitli");
    }

    public IReadOnlyList<Sample> Processes(CancellationToken ct)
    {
        if (HoldProcesses) { Paused.TrySetResult(); ct.WaitHandle.WaitOne(2000); ct.ThrowIfCancellationRequested(); }
        return FailProcesses ? throw new UnauthorizedAccessException() :
        [new(new(1078, 4), "Not Defteri", 25 << 20), new(new(1702, 7), "Tarayıcı", 456 << 20, @"C:\Programlar\Tarayıcı.exe"),
         new(new(118204, 10), "Tarayıcı", 100 << 20, @"C:\Programlar\Tarayıcı.exe"),
         new(new(3230, 8), "Hizmet Ana Bilgisayarı", 80 << 20)];
    }
    public IReadOnlyList<StartupEntry> Startup() =>
        Enumerable.Range(1, 18).Select(i => new StartupEntry($"Örnek başlangıç uygulaması {i}", i % 2 == 0 ? "Run" : "Klasör", i == 1 ? "demo.exe" : null)).ToList();
    public IReadOnlyList<ServiceRow> Services() =>
        [new("Demo", "Ağ Bağlantıları", "Çalışıyor", 3230), new("Demo2","Ağ Listesi","Çalışıyor",3230),
         new("Example","Örnek Hizmet","Durduruldu",0),new("Printer","Yazdırma Biriktiricisi","Durduruldu",0)];
    public ServiceDetails Details(string name) => new("Otomatik", "Ağ bağlantılarının durum bilgisini sağlar.",
        "RPC, Ağ arabirimi, Olay günlüğü", LongDetails ? string.Join(", ", Enumerable.Range(1, 60).Select(i => $"Bağlı hizmet {i}")) : "Yazdırma, Ağ profilleri, Güncelleme yardımcısı", name == "Demo2" ? "Örnek Ltd." : "Microsoft Corporation");
    public ProcessKey? CheckedKey { get; private set; }
    public WindowStatus InspectWindow(ProcessKey key) { CheckedKey = key; return WindowStatus.Visible; }
    public int Opened;
    public bool Settings(SettingsPage page)
    {
        if (page != SettingsPage.Storage) throw new InvalidOperationException();
        Opened++;
        return true;
    }
    public bool Reveal(Entry entry) => throw new InvalidOperationException();
    public SampleSession? AvailableVault;
    public bool UncertainCloud;
    public IVaultSession OpenVault(bool initialize) =>
        UncertainCloud ? throw new VaultUnavailable(VaultProblem.Cloud) : AvailableVault ?? throw new IOException();
}

internal sealed class SampleSession : IVaultSession
{
    public int Reviewed, Writes;
    public bool Disposed;
    public string Folder => @"C:\Demo\Optimizer S Recovery";
    public bool Review(IReadOnlyList<Entry> rows) { Reviewed = rows.Count; return true; }
    public IReadOnlyList<HeldItem> List(CancellationToken ct) =>
        [new(Guid.NewGuid(), "Örnek belge.pdf", "Saklanıyor", "31,5 MB", true),
         new(Guid.NewGuid(), "Paket.zip", "Kontrol gerekli", "—", false)];
    public Task<BatchResult?> Move(bool confirmed, CancellationToken ct) { Writes++; throw new InvalidOperationException(); }
    public Task<ItemResult?> Restore(HeldItem selected, bool confirmed, CancellationToken ct) { Writes++; throw new InvalidOperationException(); }
    public void Dispose() => Disposed = true;
}
