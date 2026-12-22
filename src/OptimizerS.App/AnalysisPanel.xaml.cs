using OptimizerS.Core;
using OptimizerS.Windows;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace OptimizerS.App;

public partial class AnalysisPanel : UserControl
{
    private Workbench host = null!;
    private IMachine source = null!;
    private string mode = "";
    private DiskSet disk = new([],[],0,false);
    private InstalledList apps = new([],0);
    private record Row(Entry File, int Group = 0) { public string Amount => Format.Size(File.Size); }
    private List<Row> rows = [];
    public AnalysisPanel()
    {
        InitializeComponent();
        Root.ItemsSource = new[]{"İndirilenler","Temp"};
        Size.ItemsSource = new[]{"0 MB","100 MB","500 MB","1000 MB","5000 MB","10000 MB"};
        Age.ItemsSource = new[]{"0 gün","30 gün","90 gün","180 gün","365 gün"};
        Kind.ItemsSource = new[]{"Tümü","Kurulum","Arşiv","Video","Görsel","Belge","Disk görüntüsü","Diğer"};
        Size.SelectedIndex = 1;
        Root.SelectedIndex = Kind.SelectedIndex = Age.SelectedIndex = 0;
        Root.SelectionChanged += (_,_) => { disk = new([],[],0,false); Clear(); };
    }
    internal void Configure(Workbench parent, IMachine machine) { host=parent; source=machine; }
    private void Clear()
    {
        rows.Clear();
        Files.ItemsSource = Installed.ItemsSource = null;
        Summary.Text = "Henüz taranmadı";
        Blocks.Children.Clear();
    }

    internal void Switch(string name)
    {
        mode = name;
        Clear();
        disk = new([],[],0,false);
        apps = new([],0);
        static Visibility When(bool b) => b ? Visibility.Visible : Visibility.Collapsed;
        Installed.Visibility = Search.Visibility = Manage.Visibility = When(mode=="Installed");
        Files.Visibility = When(mode!="Installed");
        Root.Visibility = When(mode is "Map" or "Large");
        Group.Visibility = When(mode=="Copies");
        Blocks.Visibility = When(mode=="Map");
        Kind.Visibility = Age.Visibility = Size.Visibility = When(mode=="Large");
        Apply.Visibility = When(mode is "Installed" or "Large");
        Intro.Text = mode switch
        {
            "Map" => "Alanlar mantıksal boyutla orantılıdır. Bir blok seçerek dosyaya gidin. Temp yalnız üst düzeyi kapsar.",
            "Copies" => "İndirilenler’de aynı boyuttaki dosyaların içeriği SHA-256 ile karşılaştırılır. Sonuçlar salt okunur.",
            "Large" => "En az MB ve gün değerini yazabilir veya seçebilirsiniz. Son değişiklik, son kullanım değildir.",
            _ => "Win32 ve MSI kayıtları. Ad veya yayıncıyla arayın. Boyut ve tarih bildirilmiş değerlerdir."
        };
        Scan.Content = mode == "Copies" ? "İçeriği karşılaştır" : "Tara";
    }

    private async void Start(object s,RoutedEventArgs e) => await host.Work("İnceleniyor…",async ct =>
    {
        Clear();
        if (source is not Machine) { host.Report("Sentetik görünüm"); return; }
        if (mode == "Installed")
        {
            var inventory = await Task.Run(()=>AppInventory.Read(ct),ct);
            ct.ThrowIfCancellationRequested();
            Display(inventory);
        }
        else
        {
            var scope = Root.SelectedIndex == 0 || mode=="Copies" ? Scope.Downloads : Scope.Temp;
            var progress = new Progress<int>(n=> { if (!ct.IsCancellationRequested) host.Report($"{n:N0} öğe incelendi"); });
            var data = await Task.Run(()=>DiskReader.Scan(scope,progress,mode=="Copies",ct),ct);
            ct.ThrowIfCancellationRequested();
            Display(data);
        }
    });
    public void Display(InstalledList value) { apps=value; Refresh(); }
    public void Display(DiskSet value) { disk=value; Refresh(); }
    private void Filter(object s,RoutedEventArgs e) => Refresh();
    private void Refresh()
    {
        if (mode=="Installed")
        {
            var query = Search.Text.Trim();
            var results = apps.Items.Where(x=>x.Name.Contains(query,StringComparison.CurrentCultureIgnoreCase) ||
                x.Publisher.Contains(query,StringComparison.CurrentCultureIgnoreCase)).ToList();
            Installed.ItemsSource = results;
            Summary.Text = $"{results.Count} uygulama    ·    {apps.Skipped} okunamayan kayıt";
            host.Report("Kaldırma Windows’ta yapılır. Sonucu kontrol etmek için yeniden tarayın.");
            return;
        }
        long size=0;
        int age=0;
        if (mode=="Large" && (!long.TryParse(Size.Text.Replace("MB","").Trim(),out size) || size<0 ||
            !int.TryParse(Age.Text.Replace("gün","").Trim(),out age) || age is <0 or >100000))
        { host.Report("Geçerli bir MB ve gün değeri girin."); return; }
        var cutoff = age==0 ? (DateTime?)null : DateTime.Now.AddDays(-age);
        rows = mode=="Copies" ? disk.Duplicates.Select(x=>new Row(x.File,x.Group)).ToList() :
            disk.Files.Where(x=>Explorer.Matches(x,size,cutoff,mode=="Large"?(string)Kind.SelectedItem:"Tümü")).Select(x=>new Row(x)).ToList();
        Files.ItemsSource = rows;
        Summary.Text = $"{rows.Count:N0} sonuç    ·    {Format.Size(rows.Sum(x=>x.File.Size))}    ·    {disk.Skipped} atlandı";
        host.Report(disk.Limited ? "Tarama sınırına ulaşıldı. Sonuç kısmi." :
            mode=="Copies" ? "Gruplar yalnız inceleme içindir. Buradan kopya silinemez." : "Bağlantılar ve doğrulanamayan dosyalar atlanır.");
        Draw();
    }
    private void Resize(object s,SizeChangedEventArgs e) => Draw();
    private void Draw()
    {
        Blocks.Children.Clear();
        if (mode!="Map" || Blocks.ActualWidth<=0) return;
        var items = rows.Where(x=>x.File.Size>0).Take(12).ToList();
        double total = rows.Sum(x=>(double)x.File.Size);
        if (total==0) return;
        double x=0,y=0,w=Blocks.ActualWidth,h=Blocks.ActualHeight;
        foreach(var row in items)
        {
            var fraction=Math.Min(1,row.File.Size/total);
            bool across = w>h;
            double width=across?w*fraction:w,height=across?h:h*fraction;
            if(width>=2 && height>=2)
            {
                string caption = $"{row.File.Name}  ·  {row.Amount}";
                var button=new Button {Width=width,Height=height, Margin=new Thickness(x,y,0,0),
                    Padding=new Thickness(2),HorizontalAlignment=HorizontalAlignment.Left,VerticalAlignment=VerticalAlignment.Top,
                    Content=width>50 && height>25 ? new TextBlock{Text=row.File.Name,TextTrimming=TextTrimming.CharacterEllipsis,MaxWidth=width-12} : null,
                    ToolTip=caption };
                button.SetResourceReference(BackgroundProperty,Explorer.Category(row.File.Name) switch
                { "Video" or "Görsel"=>"Lavender","Arşiv" or "Disk görüntüsü"=>"Sky", _=>"Mint" });
                System.Windows.Automation.AutomationProperties.SetName(button,caption);
                button.Click+=(_,_)=>{Files.SelectedItem=row;Files.ScrollIntoView(row);};
                Blocks.Children.Add(button);
            }
            if(across){x+=width;w-=width;}else{y+=height;h-=height;}
            total-=row.File.Size;
        }
    }
    private void FileFocus(object s,SelectionChangedEventArgs e)
    {
        if(Files.SelectedItem is Row row) host.Report(row.File.FullPath);
    }
    private void AppFocus(object s,SelectionChangedEventArgs e)
    {
        Manage.IsEnabled = Installed.SelectedItem is InstalledApp {Removable:true};
    }
    private void Uninstall(object s,RoutedEventArgs e)
    {
        if (Installed.SelectedItem is not InstalledApp {Removable:true} app) return;
        if(MessageBox.Show(Window.GetWindow(this), $"Windows’ta {app.Name} uygulamasını kendiniz seçmeniz gerekir. Kaldırma ayarları ve verileri etkileyebilir. Yüklü uygulamalar açılsın mı?",
            "Windows’a geç",MessageBoxButton.YesNo,MessageBoxImage.Warning,MessageBoxResult.No)!=MessageBoxResult.Yes) return;
        host.Report(source.Settings(SettingsPage.Installed) ? "Açma isteği gönderildi. Kaldırmayı Windows’ta doğrulayın." : "Ayarlar → Uygulamalar → Yüklü uygulamalar yolunu kullanın.");
    }
}
