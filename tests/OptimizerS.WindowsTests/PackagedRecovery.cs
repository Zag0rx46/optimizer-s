using System.Diagnostics;
using System.Windows.Automation;
using OptimizerS.Windows;

internal static class PackagedRecovery
{
    // Called only after KnownProfileProof verifies the disposable P: profile,
    // empty inbox, private location and offline standard account.
    internal static int Run(string file, string vault, bool permanent)
    {
        string app = Path.Combine(AppContext.BaseDirectory, "Preview", "OptimizerS.exe");
        if (new IsolatedFactAttribute().Skip != null || !File.Exists(app) ||
            !file.StartsWith(@"P:\OsProof05", StringComparison.OrdinalIgnoreCase) ||
            !Guid.TryParseExact(Path.GetFileNameWithoutExtension(file), "N", out _) ||
            Directory.GetFiles(Path.GetDirectoryName(file)!).Length != 1 ||
            Process.GetProcessesByName("OptimizerS").Length != 0) return 160;
        using var guard = new PathGuard.DirectoryLease(Path.GetDirectoryName(app)!);
        var original = GuestRecovery.State(file);
        if (!KnownProfileProof.IsDedicated()) return 160;
        int stage = 230;
        try
        {
            var temp = Directory.CreateDirectory(Path.Combine(PathGuard.ProfilePath, @"AppData\Local\Temp")).FullName;
            string pad = Path.Combine(temp,"tmpCAFE.tmp");
            using (var stream = new FileStream(pad,FileMode.CreateNew,FileAccess.Write)) stream.SetLength(1048576);
            File.SetAttributes(pad,FileAttributes.Temporary);
            File.SetCreationTimeUtc(pad,DateTime.UtcNow.AddDays(-40));
            File.SetLastWriteTimeUtc(pad,DateTime.UtcNow.AddDays(-40));
            var control = Path.Combine(temp,"tmpBEEF.tmp");
            using (var stream = new FileStream(control,FileMode.CreateNew,FileAccess.Write)) stream.WriteByte(77);
            File.SetAttributes(control,FileAttributes.Temporary);
            File.SetCreationTimeUtc(control,DateTime.UtcNow.AddDays(-40));
            File.SetLastWriteTimeUtc(control,DateTime.UtcNow.AddDays(-40));
            var evidence = GuestRecovery.State(control);
            foreach (bool restore in new[] { false, true })
            {
                stage = restore ? 181 : 161;
                var info = new ProcessStartInfo(app) { UseShellExecute = false, WorkingDirectory = Path.GetDirectoryName(app)! };
                info.Environment["TEMP"] = temp;
                info.Environment["TMP"] = temp;
                info.Environment.Remove("DOTNET_ROOT");
                using var child = Process.Start(info)!;
                AutomationElement Find(string id, string? name = null)
                {
                    var clock = Stopwatch.StartNew();
                    while (clock.Elapsed.TotalSeconds < 10 && !child.HasExited)
                    {
                        try
                        {
                            var windows = AutomationElement.RootElement.FindAll(TreeScope.Children,
                                new PropertyCondition(AutomationElement.ProcessIdProperty, child.Id));
                            foreach (AutomationElement window in windows)
                            {
                                var element = window.FindFirst(TreeScope.Descendants,
                                    new PropertyCondition(AutomationElement.AutomationIdProperty, id));
                                if (id == "Sensitive" && element != null)
                                {
                                    stage = 260 + (element.Current.IsEnabled?1:0) + (element.Current.IsOffscreen?2:0);
                                    if (element.Current.IsOffscreen && element.TryGetCurrentPattern(ScrollItemPattern.Pattern,out var scroll))
                                        ((ScrollItemPattern)scroll).ScrollIntoView();
                                }
                                if (element != null && element.Current.ProcessId == child.Id &&
                                    element.Current.IsEnabled && !element.Current.IsOffscreen &&
                                    (name == null || element.Current.Name == name)) return element;
                            }
                        }
                        catch (ElementNotAvailableException) { }
                        Thread.Sleep(70);
                    }
                    throw new TimeoutException();
                }
                void Click(string id, string? label = null) =>
                    ((InvokePattern)Find(id, label).GetCurrentPattern(InvokePattern.Pattern)).Invoke();
                void Select(string table)
                {
                    var grid = Find(table);
                    var timer = Stopwatch.StartNew();
                    while (timer.Elapsed.TotalSeconds < 8)
                    {
                        var list = grid.FindAll(TreeScope.Descendants, new PropertyCondition(
                            AutomationElement.ControlTypeProperty, ControlType.DataItem));
                        if (list.Count == 1)
                        {
                            var row = list[0];
                            if (row.FindFirst(TreeScope.Descendants, new PropertyCondition(
                                AutomationElement.NameProperty, Path.GetFileName(file))) == null)
                                throw new InvalidDataException();
                            ((SelectionItemPattern)row.GetCurrentPattern(SelectionItemPattern.Pattern)).Select();
                            return;
                        }
                        Thread.Sleep(100);
                    }
                    throw new TimeoutException();
                }
                void ConfirmLocal()
                {
                    var check = (TogglePattern)Find("LocalOnly").GetCurrentPattern(TogglePattern.Pattern);
                    Assert.Equal(ToggleState.Off, check.Current.ToggleState);
                    check.Toggle();
                }
                try
                {
                    if (!restore)
                    {
                        stage = 231;
                        ((SelectionItemPattern)Find("CareNav").GetCurrentPattern(SelectionItemPattern.Pattern)).Select();
                        stage++;
                        var consent = (TogglePattern)Find("Consent").GetCurrentPattern(TogglePattern.Pattern);
                        Assert.Equal(ToggleState.Off,consent.Current.ToggleState);
                        consent.Toggle();
                        stage++;
                        Click("RunCare");
                        stage++;
                        var interval = Stopwatch.StartNew();
                        while (File.Exists(pad) && interval.Elapsed.TotalSeconds < 12) Thread.Sleep(100);
                        Assert.False(File.Exists(pad));
                        Assert.Equal(evidence, GuestRecovery.State(control));
                        Assert.Equal(original, GuestRecovery.State(file));
                        stage = 161;
                    }
                    if (permanent)
                    {
                        stage = 240;
                        var more = Find("MoreNav");
                        stage = 252;
                        ((SelectionItemPattern)more.GetCurrentPattern(SelectionItemPattern.Pattern)).Select();
                        stage = 253;
                        var enabled = (TogglePattern)Find("Sensitive").GetCurrentPattern(TogglePattern.Pattern);
                        stage = 254;
                        Assert.Equal(ToggleState.Off,enabled.Current.ToggleState);
                        enabled.Toggle();
                        stage++;
                        ((SelectionItemPattern)Find("StorageNav").GetCurrentPattern(SelectionItemPattern.Pattern)).Select();
                        Click("StorageSecondButton");
                        for(int attempt=0;attempt<2;attempt++)
                        {
                            stage++;
                            Select("StorageTable");
                            Click("PickFile");
                            Click("ShowChosen");
                            stage++;
                            Click("DeleteOne");
                            stage++;
                            var dialogButton = Find(attempt == 0 ? "7" : "6");
                            var box = TreeWalker.RawViewWalker.GetParent(dialogButton);
                            while (box != null && box.Current.ProcessId == child.Id && box.Current.ClassName != "#32770")
                                box = TreeWalker.RawViewWalker.GetParent(box);
                            bool exact = box != null && box.Current.ProcessId == child.Id && box.Current.Name == "Geri alınamaz"
                                && box.FindAll(TreeScope.Descendants,Condition.TrueCondition).Cast<AutomationElement>()
                                    .Any(label=>label.Current.Name.Contains(file,StringComparison.Ordinal));
                            if (!exact)
                            {
                                Click("7");
                                throw new InvalidDataException();
                            }
                            ((InvokePattern)dialogButton.GetCurrentPattern(InvokePattern.Pattern)).Invoke();
                            stage++;
                            var wait = Stopwatch.StartNew();
                            if (attempt == 0)
                            {
                                Find("QuickButton");
                                Assert.Equal(original, GuestRecovery.State(file));
                            }
                            else
                            {
                                while(File.Exists(file) && wait.Elapsed.TotalSeconds<8) Thread.Sleep(50);
                                Assert.False(File.Exists(file));
                                Assert.Equal(evidence,GuestRecovery.State(control));
                                Assert.False(Directory.Exists(vault));
                            }
                        }
                    }
                    else
                    {
                        var nav = Find("StorageNav");
                        stage++;
                        ((SelectionItemPattern)nav.GetCurrentPattern(SelectionItemPattern.Pattern)).Select();
                        stage++;
                        if (!restore)
                        {
                            Click("StorageSecondButton");
                            stage++;
                            Select("StorageTable");
                            stage++;
                            Click("PickFile");
                            Click("ShowChosen");
                            stage++;
                            Click("ReviewMove");
                            stage++;
                            ConfirmLocal();
                            stage++;
                            Click("Proceed", "Klasörü hazırla");
                            stage++;
                            var sw = Stopwatch.StartNew();
                            while (!Directory.Exists(vault) && sw.Elapsed.TotalSeconds < 8) Thread.Sleep(75);
                            Assert.True(File.Exists(file));
                        }
                        else
                        {
                            Click("RecoveryButton");
                            stage++;
                            Select("Items");
                        }
                        stage++;
                        ConfirmLocal();
                        stage++;
                        Click("Proceed", restore ? "Geri al" : "Taşı");
                        stage++;
                        // IDYES on the verified test child's confirmation dialog only.
                        Click("6");
                        stage++;
                        Click("Abort", "Kapat");
                        stage++;
                        Find("QuickButton");
                        stage++;
                        if (restore)
                        {
                            Assert.Equal(original, GuestRecovery.State(file));
                            Assert.Empty(Directory.GetFiles(vault, "*.held"));
                        }
                        else
                        {
                            Assert.False(File.Exists(file));
                            Assert.Equal(original, GuestRecovery.State(Assert.Single(Directory.GetFiles(vault, "*.held"))));
                        }
                    }
                }
                finally
                {
                    // Invoke returns before WPF has finished closing the owned dialog.
                    // Wait for the main window to accept a normal request.
                    var wait = Stopwatch.StartNew();
                    while (!child.HasExited && !child.CloseMainWindow() && wait.ElapsedMilliseconds < 5000)
                        Thread.Sleep(100);
                }
                if (!child.WaitForExit(10000) || child.ExitCode != 0) return restore ? 192 : 178;
                if (permanent) return 207;
            }
            Assert.Equal(evidence, GuestRecovery.State(control));
            return 206;
        }
        catch { return stage; }
    }
}
