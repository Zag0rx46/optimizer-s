# Optimizer S · Uygulama planı

> 1.0 için [kabul matrisi](../../RELEASE_ACCEPTANCE.md) ve yeni güvenlik sözleşmesi geçerli. 0.x akışları önceki sürümlere aittir.

> **For agentic workers:** Uygulamaya geçildiğinde superpowers:executing-plans veya kullanıcı isterse superpowers:subagent-driven-development ile görevleri sırayla uygula. İşaretli kutular yalnızca doğrulanmış işleri gösterir.

**Amaç** — Gereksiz alan tüketimini, arka plan uygulamalarını ve hizmetlerin etkisini anlaşılır hale getiren hafif bir Windows aracı üretmek.

**Mimari** — Core karar verir. Windows katmanı sınırlı işletim sistemi erişimi sağlar. WPF yalnızca izin verilen eylemleri gösterir. Dosya taşıma sonraki aşamada ayrı bir bileşen olarak eklenir.

**Teknoloji** — C#, .NET 10 LTS, WPF/XAML, Win32, xUnit, Git.

**Kapsam** — [Ürün ve güvenlik sözleşmesi](../../URUN.md) · [Araştırma](../../ARASTIRMA.md). İlk teslim salt okunur inceleme. Bu doküman geliştirme öncesi plandır.

## Global Constraints

- Windows 11 x64, standart kullanıcı, çevrimdışı çalışma. Yönetici izni, telemetri, zamanlanmış görev ve yerleşik arka plan hizmeti yok.
- Tarama salt okunur. Kullanıcı dosyası içeriği okunmaz. Günlüklerde dosya adı, tam yol, kullanıcı adı veya komut satırı bulunmaz.
- Varsayılan kişisel seçim boş. Ürün, A sınıfında yalnızca o çalıştırma için yetkilendirilen doğrulanmış kalıntıları temizleyebilir. B sınıfında kullanıcı seçer. C sınıfında kalıcı silme ve kutu boşaltma dahil her eylem ayrı risk onayı gerektirir. D sınıfı korunur. Zorla süreç sonlandırma ve hizmet ayarı değişikliği yok.
- Belirsiz hedef atlanır. İptal ve kısmi sonuç görünür. Gerçek kişisel veriyle test yapılmaz.

## Review Focus

1. Yönlendirilmiş İndirilenler veya geçici klasör başka bir kişisel dizini taramamalı. Görev 2.
2. Erişilemeyen süreç, sıfır RAM gibi görünmemeli. Tekrar kullanılan PID başka bir uygulamayı hedeflememeli. Görev 3 ve 5.
3. Birden çok hizmet aynı belleği katlamamalı. Görev 4.
4. Onaydan sonra değiştirilen dosya veya üst dizin eski onayla taşınmamalı. Görev 6.
5. Taşımadan hemen sonra çökme ve aynı isimle yeni dosya oluşturma veri kaybına yol açmamalı. Görev 6.

## Dosya haritası ve çalışma düzeni

Tüm yollar depo köküne göre. Her bölüm ayrı denenebilir. Aşağıdaki kısa adları dosya yollarında kullan.

| Kısa ad | Dizin | Sorumluluk |
| --- | --- | --- |
| C | `src/OptimizerS.Core/` | Modeller, kararlar ve onay |
| W | `src/OptimizerS.Windows/` | Windows sorguları ve izinli eylemler |
| A | `src/OptimizerS.App/` | Pencere, görünüm modelleri ve komutlar |
| T | `tests/OptimizerS.Tests/` | İşletim sisteminden bağımsız birim testleri |
| I | `tests/OptimizerS.WindowsTests/` | Yalıtılmış Windows senaryoları |

Her görevde önce belirtilen testleri yaz, ilgili komutu çalıştırıp beklenen başarısızlığı gör, en küçük uygulamayı yap, aynı komutu yeniden çalıştır. Tanımsız tür veya yanlış test ortamından kaynaklanan hatayı davranış kanıtı sayma. Birim testi için `dotnet test tests/OptimizerS.Tests --filter FullyQualifiedName~SINIF` komutunda SINIF yerine dosyadaki sınıfı yaz. Windows testlerinde aynı filtreyi yalnız izole ortamda `dotnet test tests/OptimizerS.WindowsTests` ile kullan. Görev sonunda değişiklikleri incele, elde edilen kanıtı ilgili kutuya kısa notla ekle.

## 0.1 · İlk çalışan önizleme

> 20 Aralık 2026 · Yerel 0.1.0 paketi oluşturuldu. 45 birim testi ve 13 sentetik arayüz kontrolü geçti. Windows misafir sistemi gerektiren kontroller açık tutuldu. [Ölçüm kaydı](../../OLCUMLER.md) hangi adımların doğrulandığını gösterir.

### 1. Boş pencere ve güvenli varsayılanlar

- [x] `dotnet --list-sdks` ile 10.0.x doğrula. Eksikse geliştirme kapsamında resmî x64 SDK'yı kur. `global.json`, `OptimizerS.slnx`, beş dizinin kendi adını taşıyan .csproj dosyaları ve paket kilitlerini oluştur. C ve T için net10.0, W, A ve I için net10.0-windows kullan. A için UseWPF etkin olsun. W yalnız C'ye, A ve I hem C hem W'ye, T yalnız C'ye başvursun.
- [x] `T/SessionTests.cs` ile başlangıçta seçim sayısı sıfır, otomatik tarama yok, yenileme eski seçimi geçersiz kılar testlerini başarısız gör.
- [x] `C/Session.cs` içinde `Session.StartReview() → Guid` ve `Session.SelectedCount → int` uygula. `A/App.xaml`, `A/MainWindow.xaml`, karşılık gelen .xaml.cs dosyaları ve `A/MainViewModel.cs` ile üç boş bölüm ve Hızlı incele eylemini bağla. Geliştirme gösteriminde sentetik kaynak kullan.
- [x] SessionTests yeşil. `dotnet build OptimizerS.slnx -c Release` başarılı. Standart kullanıcıyla açılış, pencereyi kapatınca süreçten çıkış ve ağsız çalışma doğrulanmış.

### 2. Alan ve kişisel dosya önizlemesi

- [x] `T/ScopeTests.cs` ve `I/InventoryTests.cs` ile dışarı yönlendirme, benzer yol öneki, UNC, bağlantı döngüsü, hard link, bulut, kilit, erişim reddi, Türkçe karakter, çok uzun ad, boş dizin ve iptal senaryolarını kur. Beklenti yalnız izinli ilk seviye dosyalar ve sıfır yazma.
- [x] `C/Inventory.cs` içinde `Scope` değerleri Temp ve Downloads, `Entry` alanları kimlik, göreli ad, boyut, değişim bilgisi, durum ve neden. `W/FolderInventory.cs` içinde `ReadAsync(Scope scope, CancellationToken ct) → IAsyncEnumerable<Entry>` uygula. `W/PathGuard.cs` ile kök ve bileşenleri doğrula.
- [x] `A/StorageViewModel.cs` ve `A/MainWindow.xaml` ile sonuçları küçük gruplar halinde göster. İndirilenler ayrı kullanıcı eylemi gerektirir. `W/SettingsLauncher.cs` içinde `Open(SettingsPage page) → bool` yalnızca Storage ve Startup sabitlerini kabul eder. Storage için `ms-settings:storagesense` aç, başarısızsa elle izlenecek yolu göster.
- [x] ScopeTests ve InventoryTests yeşil. Sentetik dosyaların özetleri ve izinleri aynı. İptalde eski sonuçlar yeni oturuma karışmıyor. Windows'a geçiş bir temizlik sonucu sayılmıyor.

### 3. Uygulamalar, RAM ve açılış

- [x] `T/ObservationTests.cs` ve `I/ProcessTests.cs` ile tek örnek, farklı zamanda aynı PID, eksik izin, tekrar eden başlangıç kaydı ve penceresiz süreç testlerini yaz. Bilinmeyen değer sayıya dönüşmemeli.
- [x] `C/Observation.cs` içinde `ProcessKey(int Pid, long CreationTime)` ve `Sample` tanımla. `W/ProcessReader.cs` içinde `Snapshot() → IReadOnlyList<Sample>` ile GetProcessMemoryInfo üzerinden özel çalışma kümesini al. `W/StartupReader.cs` içinde `Read() → IReadOnlyList<StartupEntry>` yalnızca kullanıcı Run ve Startup kaynaklarını sorgulasın. `StartupEntry` sınıfını `C/Observation.cs` içinde tanımla.
- [x] `A/AppsViewModel.cs` ve `A/MainWindow.xaml` ile anlık ölçümü, isteğe bağlı 30 saniyelik gözlemi ve `ms-settings:startupapps` geçişini bağla. Başlangıç kaydını etkinlik kanıtı sayma. Sahte saatle 2 saniye aralıkları ve bitişi doğrula.
- [x] ObservationTests ve ProcessTests yeşil. Ölçüm bitince, iptalde ve pencere kapanınca örnekleme duruyor. Taramanın kendisi süreçlere kapatma isteği göndermiyor.

### 4. Hizmetlerin etkisini gösterme

- [x] `T/ServiceGroupTests.cs` ve `I/ServiceReaderTests.cs` ile ortak PID, durdurulmuş hizmet, eksik yayıncı, bağımlı hizmet, kısıtlı erişim ve örnekler arasında kapanan süreç senaryolarını yaz.
- [x] `W/ServiceReader.cs` içinde `Read() → IReadOnlyList<ServiceRow>` ve `ReadDetails(string serviceName) → ServiceDetails` uygula. EnumServicesStatusExW, QueryServiceConfig ve EnumDependentServicesW için yalnız sorgu haklarını kullan. `C/ServiceGroups.cs` içinde satır ve ayrıntı modelleri ile ortak süreç eşlemesini tanımla.
- [x] `A/ServicesViewModel.cs` ve `A/MainWindow.xaml` ile açıklama, kanıtlı yayıncı filtresi ve ortak RAM grubu göster. Kimlik bağlanamıyorsa ölçüm yok. Bilinmeyen veya üçüncü taraf hizmete gereksiz etiketi verme.
- [x] ServiceGroupTests ve ServiceReaderTests geçti. Üç hizmetin 80 MiB ortak belleği arayüzde bir kez 83,9 MB gösterildi. Son tarama ve kapanışta hizmet durumu farkı yok. Açılış sırasındaki durum farkı [ölçüm kaydında](../../OLCUMLER.md).

### 0.1.1 · Kullanıcı geri bildirimi

- [x] Türkçe ondalık GB ve MB gösterimi, okunabilir tablo metni ve dar pencerede sabit yazı boyutu.
- [x] Başlangıç için ayrı sekme, büyütülebilir hizmet ayrıntıları, son satıra kadar kaydırma ve uygulamaya göre toplam özel RAM.
- [x] Ayrı 0.1.1 önizlemesi, 61 birim testi ve 26 sentetik arayüz kontrolü. [Ölçüm kaydı](../../OLCUMLER.md) güncellendi. İzole Windows kabulü açık.

## 0.2 · Kullanıcının açıkça seçtiği işlemler

### 0.2.0 önizleme durumu

- [x] Seçime dayalı İndirilenler önizlemesi, salt okunur pencere denetimi ve sentetik deneme alanı.
- [x] Kapatma ve kurtarma politikaları, tek kullanımlık onay, kesinti ve geri alma sınamaları. 84 birim testi, 45 WPF kontrolü ve 3 paket denetimi geçti.
- [x] Pencere ve NTFS prototipleri yalnız konuk test projesine derlendi. Depolama motoru Core altında, kalıcı kayıt ve yerel taşıma kodu WindowsTests altında. Masaüstü paketi örnek işlemlerde yalnız bellek kullanıyor.
- [x] [İzole Windows doğrulaması](../../SANDBOX.md) standart kullanıcıyla 23/23 geçti. Düşük alan, eşitleme kökü, junction, bağımsız süreç ve ikinci pencere testleri eklendi. Normal konuk yeniden başlatması sonrasında geri alma ayrıca geçti. [Test kaydı](../../OLCUMLER.md).
- [ ] Kullanıcı kararıyla ani güç kaybı testi açık. Üçüncü taraf pencere sınıfları ve harici eşitleme sağlayıcıları için genel kabul yok. 0.4’te dar kapsamlı dosya taşımasının koşulları aşağıda.

### 0.2.1 · Denetim ve kurtarma

- [x] Oturumun ilk disk ölçümüyle karşılaştırma, seçili boyut, İndirilenler için yaş ve boyut filtreleri, 16 ölçümde görülen işlemler ve klavye kısayolları.
- [x] Yazılan kaydı tekrar doğrulama, katı JSON okuma, yetim dosyaları da içeren kurtarma listesi. Konukta 25/25 geçti. Masaüstü adayı ayrı üretildi.
- [x] [Hata analizi ve kaynaklardan öneriler](../../ARASTIRMA.md). İncelenen adaylar ayrı sürüm taahhüdü oluşturmaz.

### 5. Tek uygulamaya normal kapatma isteği

- [x] `T/ClosePolicyTests.cs` ve `I/CloseWindowTests.cs` ile yalnız testin başlattığı sentetik pencereyi kullan. İptal, kaydetme uyarısı, pencere değişimi, PID yeniden kullanımı, yetkisiz oturum, korunan süreç, ret ve tepside kalma testlerini yaz.
- [x] `C/ClosePolicy.cs` ve yalnız konuk testlerine derlenen `W/WindowCloser.cs` ile sentetik pencerede onay sonrası süreç, oturum ve pencere sahipliği yeniden doğrulandı. Tek normal kapatma isteği ve zaman aşımında zorlamadan çıkış sınandı.
- [ ] Üçüncü taraf uygulamalarda izin verilen hedef sınıfını ve pencere kimliğini güvenilir biçimde doğrula. Belirsiz hedefleri reddet. Bu koşul sağlanana kadar masaüstü paketine kapatma işlevini bağlama.
- [ ] `A/AppsViewModel.cs` ve `A/MainWindow.xaml` içinde uyarıyı, tekil onayı ve son ölçümü bağla. ClosePolicyTests ve CloseWindowTests yeşil. “İstek iletildi” ile “Kapandı” ayrılıyor, diğer süreçler etkilenmiyor.

### 6. İndirilenler için geri alınabilir taşıma

- [x] `T/ApprovalTests.cs`, `I/RecoveryTests.cs`, `I/IsolationTests.cs` ve `I/RestartTests.cs` ile boş ve eski onay, ek dosya, onay sonrası kaynak ve üst dizin değişimi, hedef çakışması, yetersiz alan, kilit, ikinci öğede iptal ve her kayıt adımında kontrollü kesinti sınandı. Gerçek NTFS prototipi yalnız konukta çalıştı.
- [x] `C/Approval.cs` tek kullanımlık onay üretir. `C/RecoveryStore.cs` taşıma ve geri alma sonuçlarını öğe kimliği ve nedenle döndürür. Windows bağdaştırıcısı yalnız konuk test projesinde.
- [x] `I/RecoveryJournal.cs` ve `I/GuestRecovery.cs` ile dört kayıt durumu, açık tanıtıcıyla aynı birimde taşıma, çökme sonrası konumları denetleme ve belirsizlikte işlem yapmama doğrulandı. Üretim bağdaştırıcısına geçiş açık.
- [x] ApprovalTests ve RecoveryTests geçti. Paket kaldırıldıktan sonra sentetik içerik, kimlik, izinler ve kontrol dosyası doğrulandı. 0.4’te `A/CareWindow.xaml` ve `A/StorageViewModel.cs` üzerinden yalnız uygun profilde onaylı taşıma ve geri alma açıldı. Alan ölçümü bağımsız.

## 0.3 · Salt okunur karşılaştırma ve inceleme

- [x] Oturumda klasör başına son tamamlanan ölçümü sakla. Kimliğe göre büyüme, küçülme ve yeni görülen dosyaları ayır. İptal veya belirsizlikte önceki ölçümü koru.
- [x] Atlananları neden ve adetle göster. Tek kilitli öğenin olası kullanıcılarını istek üzerine doğrula. Dosya, işlem veya seçim değişiminde eski sonucu gizle.
- [x] Başlangıçta kaynak filtresi, açık istekle çevrimdışı imza denetimi ve yayıncı araması. Doğrulanamayan imzalar ayrı tutulur.
- [x] Başarısız veya kesilmiş inceleme sonrasında aynı kapsamı yeniden incele. Yeni inceleme eski seçimi taşımaz.
- [x] İlk imza isteği işlem taraması başlatmıyor. Yarım incelemede sayı ve nedenler aynı anlık listede tutuluyor. Dar ekranda imza filtreleri ve dosya tablosu denetlendi.

## 0.4 · Geri alınabilir taşıma ve Windows ile alan açma

- [x] `W/NtfsVault.cs`, `W/ProfileVault.cs` ve `W/RecoveryJournal.cs` üretim bileşenleri. Test yolu sağlayıcısı yalnız WindowsTests projesinde. Anlık kimlik ile seçim eşleştirme, iki dakikalık onay ve kayıt sonrası son doğrulama.
- [x] `W/VaultSession.cs` ve `A/CareWindow.xaml` ile yerel klasör beyanı, ayrı hazırlama ve taşıma onayları, tek kayıtla geri alma ve Windows öncesi/sonrası ölçüm. Belirsizlikte sonraki öğeleri durdur.
- [x] [İzole kabul](../../SANDBOX.md). Özel kurtarma dizinini yeniden açma, doğrulanamayan profil diskinde işlemden kaçınma ve kullanıcı başına MSI kaldırma sonrasında paket DLL’leriyle bağımsız geri alma.
- [x] 0.5 ile standart konuk Windows hesabında gerçek Known Folder zinciri ve paketlenmiş uygulamayla olumlu taşıma geçti. Yalnız deneme dosyaları kullanıldı. Gerçek eşitleme sağlayıcıları ve güç kesintisi ayrıca açık.

## 0.5 · Dağılım ve kurtarma güvenliği

- [x] Dosya türüne göre adet, boyut, pay ve hem büyük hem eski dosya sayısı. Türe göre listeleme, metin araması ve 100 MB / 90 gün kesişimi. Seçim kendiliğinden yapılmaz.
- [x] Onay penceresi boyunca klasör işareti, taşıma sırasında da önceki kayıtlar korumalı. Son yerel çağrıdan önce iptal ve süreyi yeniden denetle. Bozuk kayıt, yarım işlem ve çakışma ayrı gösteriliyor.
- [x] [İzole kontroller](../../SANDBOX.md) ile iki yönde eşitleme engeli, üretim yolu, uygulama arayüzü, yeniden açma ve aynı diskte kaldırma sonrası geri alma doğrulandı.

## Her teslimde

### 7. Paket, güvenlik ve hız

- [x] `I/ReleaseTests.cs` ve `docs/OLCUMLER.md` içinde bu sürümün [ölçüm koşullarını](../../URUN.md) ve geçiş eşiklerini kaydet. Önce sınır üstü sentetik ölçümün başarısız sayıldığını doğrula.
- [x] Kilitli geri yükleme, uyarıları hata sayan Release derlemesi ve 100 birim testi geçti. Konukta aynı kaynaklardan ayrı derlenen test DLL’i çevrimdışı `dotnet vstest` ile çalıştırıldı. 36 test geçti, atlanan yok.
- [x] `dotnet publish src/OptimizerS.App -c Release -r win-x64 --self-contained true --no-restore` ile taşınabilir klasör paketi üretildi. Çalışma zamanını içeren imzasız aday standart kullanıcıyla çevrimdışı açıldı.
- [x] Açılış, 60 saniye işlemci ve bellek, iptal, ağsız kullanım, kapanış ve başlangıç ayarları [ölçüldü](../../OLCUMLER.md). Kısayol, erişilebilir ad ve ölçekli çizim denetimleri geçti.
- [ ] Hedef 4 çekirdek / 8 GB ortamında performans kabulü, fiziksel yüksek DPI ekranları ve ekran okuyucuyla uçtan uca kullanım açık.
