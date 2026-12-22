# 1.0.0 RC 1 · Ölçümler

Ağsız Windows Sandbox, standart kullanıcı, 12 mantıksal işlemci, x64, Release, SDK 10.0.405, çalışma zamanı 10.0.16. Paketlenmiş bağımsız EXE yeni işlem olarak açıldı. Süre ilk erişilebilir Hızlı incele düğmesine kadar ölçüldü. İlk başlatma garantili soğuk disk önbelleği ölçümü değildir.

| Ölçüm | 0.5.0 kaydı | 1.0.0 RC 1 |
| --- | ---: | ---: |
| İlk açılış | 1.251 ms | 1.187 ms |
| 20 sıcak açılış, p95 | 834 ms | 901 ms |
| Tarama sonrası 60 sn boyunca örneklenen en yüksek özel çalışma kümesi | 30.212.096 bayt | 33.464.320 bayt |
| ZIP | 62.115.515 bayt | 62.157.714 bayt |
| Taşınabilir klasör | 138.662.097 bayt | 138.818.283 bayt |
| Kullanıcı MSI | Dağıtılmadı | 59.473.920 bayt |

Sıcak p95 67 ms, özel çalışma kümesi 3.252.224 bayt arttı. Tek koşudan kesin hız eğilimi çıkarılamaz. Örnekleme aralığı 5 saniyedir. Son 60 saniyede ölçülen işlemci zamanı farkı çözünürlüğün altında kaldı. 21 açılışta normal çıkış doğrulandı. Yardımcı süreçler için ayrı uzun dönem izleme yapılmadı. 690 hizmet başlangıç değeri ve başlangıç listesi değişmedi. Kontrol ve tarama sonrası boşta kalma aralıklarında birer hizmet durumu değişti. Nedeni belirlenmedi.

| Sentetik üst düzey dosya taraması | Sonuç |
| --- | --- |
| 10.000 dosyada 20 tekrar | İlk sonuç p95 1,1 ms, iptal p95 0,1 ms. Motor süresi, ekrandaki ilk çizimi ölçmez. |
| 50.000 boş dosya | 6.278 ms duvar süresi, test sürecinde 6.640 ms CPU, açık tanıtıcı farkı −12 |
| 100.000 boş dosya | 10.923 ms duvar süresi, test sürecinde 10.984 ms CPU, açık tanıtıcı farkı −7 |

Dosya oluşturma ölçüm dışında. Test süreci CPU ve tanıtıcı değerleri diğer eşzamanlı testlerden etkilenebilir. 4 vCPU ve 8 GB donanım, soğuk önbellek, fiziksel yüksek DPI, UI gecikmesi, disk I/O, uzun dönem bellek, bakım sırasındaki zirve ile büyük kopya tarama hızı ölçülmedi.

# Optimizer S 0.5.0 · Doğrulama

22 Aralık 2026 · Windows 11 x64 · SDK 10.0.405 · Release · Yerel, imzasız önizleme

| Kontrol | Sonuç |
| --- | --- |
| Kilitli bağımlılık geri yüklemesi ve Release derlemesi | 0 hata, 0 uyarı |
| Birim testleri | 100/100 |
| Sentetik arayüz ve paket | 123/123. ZIP kopyasında tekrar 123/123. Üç olumsuz paket örneği reddedildi. |
| [Çevrimdışı Sandbox](SANDBOX.md) | 36/36 farklı test. Ayrıca gerçek Windows profil zinciri, paketlenmiş arayüz ve aynı diskte MSI kaldırma sonrası geri alma geçti. |
| Etkileşimli açılış | İlk 1.251 ms, sonraki 20 açılışta p95 834 ms |
| Tarama sonrasında 60 saniye | 12 özel çalışma kümesi örneğinde en yüksek 30.212.096 bayt (30,2 MB). İşlemci zamanı artışı ölçüm hassasiyetinin altında. |
| Kapanış | 21 normal çıkış, çalışan uygulama süreci kalmadı |
| Teslim | 257 dosya, 138.662.097 bayt. ZIP 62.115.515 bayt. Çıkarılan her dosyanın özeti ölçülen adayla eşleşti. |

ZIP SHA-256 değeri `27CB1ABD9F061958D1F6763E7495AE0DB65AA1ADA69B95FE58D6A613F29D9FCC`.

`dotnet restore OptimizerS.slnx --locked-mode`, `dotnet build OptimizerS.slnx -c Release --no-restore -warnaserror`, `dotnet test tests/OptimizerS.Tests -c Release --no-build` ve `dotnet run --project tests/OptimizerS.Preview -c Release --no-build` çalıştırıldı. Windows testlerinde yalnız konukta `dotnet vstest` ve test işçisi kullanıldı. Oturum kapatıldı.

**Hata analizi.** İlk sınamalarda kimlik dosyası oturum içinde değiştirilebildi. Kayıt eksikken doğrudan yerel yeniden adlandırma yapılabildi. Son kimlik kontrolü sırasında gelen iptal ve hedef çakışmasının ayrıştırılması da testte başarısız oldu. Düzeltmelerden sonra hepsi geçti. Deneme profilinin ilk oluşturulmasındaki hata giderildi. İlk arayüz otomasyonunda onay penceresi tamamen kapanmadan ana pencereye kapatma isteği gönderildi. Deneme penceresi normal kapatıldı ve otomasyon ana pencerenin hazır olmasını bekleyecek şekilde düzeltildi. Son paket yeniden başlatma ve geri alma testinden geçti.

**Sınırlar.** Konuk 12 mantıksal işlemci bildirdi. Ölçülebilen 690 hizmetin başlatma değerleri ve başlangıç listesi değişmedi. Kontrol, açılış, tarama ve kapanış aralıklarında çalışma durumu farkı yoktu. Taramadan sonraki 60 saniyede bir hizmetin durumu değişti. Nedeni belirlenmedi. Harici bulut hesabı, ani güç kesintisi, fiziksel yüksek DPI, ekran okuyucu ve 4 çekirdek/8 GB donanım kabulü kapsam dışında kaldı. Windows üzerinden gerçek silme işlemi yapılmadı.

## 0.4.0 · Önceki ölçümler

22 Aralık 2026 · Windows 11 x64 · SDK 10.0.405 · Release · Taşınabilir imzasız önizleme

| Kontrol | Sonuç |
| --- | --- |
| Kilitli geri yükleme ve Release derlemesi | 0 hata, 0 uyarı |
| Birim testleri | 96/96 |
| Sentetik WPF ve paket kontrolleri | 115/115, ZIP kopyasında ayrıca 115/115. Üç olumsuz paket örneği reddedildi. |
| [Windows Sandbox](SANDBOX.md) | 31/31 benzersiz test. MSI kurulumu, kaldırma ve yeni süreçle geri alma ayrıca geçti. |
| Etkileşimli açılış | İlk 1.438 ms, sonraki 20 açılışta p95 900 ms |
| Hızlı inceleme sonrası 60 saniye | 12 örnekte en yüksek özel fiziksel bellek 29.949.952 bayt (yaklaşık 30 MB). İşlemci zamanında ölçülebilir artış saptanmadı. |
| Kapanış | 21 normal çıkış, çalışan uygulama süreci kalmadı |
| Teslim | ZIP 62.109.927 bayt, açılmış 138.649.809 bayt. 257 dosyanın tümü test edilen adayla eşleşti. |

ZIP SHA-256 değeri `1C7CB9CE328240A80E201D63358B1283C8548B66EC095FBB388CC7CBD35E4F4F`.

`dotnet restore OptimizerS.slnx --locked-mode`, `dotnet build OptimizerS.slnx -c Release --no-restore -warnaserror`, `dotnet test tests/OptimizerS.Tests -c Release --no-build` ve `dotnet run --project tests/OptimizerS.Preview -c Release --no-build` çalıştırıldı. İzole konukta ayrıca `dotnet vstest`, bağımsız test işçisi ve ölçüm paketi kullanıldı. Dosya taşıma için yalnızca Windows katmanındaki `NtfsVault` sınıfının tanıtıcıya bağlı yeniden adlandırma çağrısı paket denetiminde izinli. Kalıcı silme, süreç kapatma ve hizmet yönetimi çağrıları yasak.

**İlk başarısızlıklar.** Eksik son kayıttan sonra diğer öğenin de taşınması ve son kayıt yazılırken değişen konumun başarı sayılması iki testte gözlendi. İlk belirsizlikte durma ve son konumu yeniden denetleme eklendi. Derleyicinin beklenmeyen görev uyarısı giderildi. Kurulum düzeneğiyle ilgili ilk başarısızlıklar [konuk raporunda](SANDBOX.md).

**Sınırlar.** Son ölçümde 690 okunabilir hizmet başlatma ayarı ve başlangıç listesi değişmedi. Kontrol, açılış, tarama, bekleme ve kapanış ölçüm noktalarında hizmet durum farkı görülmedi. Ara geçişler gözden kaçabilir. Konuk 12 mantıksal işlemci bildirdi. 4 çekirdek/8 GB kabulü, fiziksel ekran ve ekran okuyucu sınamaları açık. Olumlu dosya işlemleri yalnız ayrı NTFS diskinde sentetik profil ile sınandı. Windows’un yönettiği silme işlemleri çalıştırılmadı. Ani güç kaybı kullanıcı kararıyla açık. Sandbox oturumu kapatıldı.

## 0.3.0 · Önceki ölçümler

22 Aralık 2026 · Windows 11 x64 · SDK 10.0.405 · Release · İmzasız taşınabilir önizleme

| Kontrol | Sonuç |
| --- | --- |
| Kilitli bağımlılıklar ve derleme | 0 hata, 0 uyarı |
| Birim testleri | 92/92 |
| Sentetik arayüz ve paket denetimi | 102/102, ZIP kopyasında tekrar 102/102. Üç işlem içeren olumsuz test DLL’i reddedildi. |
| [Çevrimdışı Windows Sandbox](SANDBOX.md) | 27/27 benzersiz test. Atlanan, yarıda kalan veya hata veren yok. |
| İlk açılış ve sonraki 20 açılış | İlk 1.406 ms, sonraki açılışlarda p95 799 ms. Etkin ve klavyeyle erişilebilir hızlı inceleme düğmesine kadar ölçüldü. |
| Tarama sonrası 60 saniye | 12 özel çalışma kümesi örneğinde en yüksek 29.982.720 bayt (30,0 MB). Ölçüm hassasiyetinde işlemci zamanı artışı saptanmadı. |
| Kapanış | 21 normal çıkış, çalışan aday süreci kalmadı |
| Paket | 257 dosya, açılmış 138.607.313 bayt, ZIP 62.092.511 bayt. Her dosyanın özeti adayla eşleşti. |

ZIP SHA-256 değeri `11F32AB050CCB3CA5831354CC76C10B1428A0753FC146C6E91AED52298E8BC35`.

Komutlar `dotnet restore OptimizerS.slnx --locked-mode`, `dotnet build OptimizerS.slnx -c Release --no-restore -warnaserror`, `dotnet test tests/OptimizerS.Tests -c Release --no-build`, `dotnet run --project tests/OptimizerS.Preview -c Release --no-build`. Test arşivi konukta standart kullanıcıyla `dotnet vstest` üzerinden doğrulandı. [Dağıtım komutu](../README.md) ile üretilen uygulama ayrıca çevrimdışı çalıştırıldı.

**Düzeltmeler.** İlk denemelerde belirsiz atlama nedeninin karşılaştırmaya dahil edilmesi, bazı güvensiz program yollarının kabulü ve dar ekranda tablonun hedef yükseklikten kısa kalması görüldü. Son incelemede ilk imza isteği sırasında iptal ve kısmi sonuçların atlama sayıları için de ayrı testler eklendi. Hatalı denemelerden birinde ikinci sentetik test penceresi açık kaldı. Yalnız o pencereye normal kapatma isteği gönderildi ve test aracı hata durumunda da çıkacak şekilde düzeltildi. Son çalıştırmalar geçti.

**Sınırlar.** Başlangıç listesi ve okunabilen 690 hizmet başlatma değeri değişmedi. Uygulama öncesi bekleme, açılışlar, hızlı tarama ve kapanış öncesi/sonrası hizmet durumu farkı sıfırdı. Taramadan sonraki 60 saniyede beş hizmetin çalışma durumu farklıydı. Nedeni belirlenmedi. Ölçüm anları arasındaki geçici değişiklikler gözden kaçabilir. Konuk 12 mantıksal işlemci bildirdi. 4 çekirdek / 8 GB referans bilgisayar, fiziksel yüksek DPI ve ekran okuyucu denemeleri açık. Gerçek üçüncü taraf kilit sahipleri, tüm eşitleme sağlayıcıları ve gerçek kurulum dizinlerindeki yayıncı kapsamı sınanmadı. Ani güç kaybı testi kullanıcı kararıyla açık kaldı.

## 0.2.1 · Önceki ölçümler

22 Aralık 2026 · Windows 11 x64 · SDK 10.0.405 · Release · Yerel, imzasız önizleme

| Kontrol | Sonuç |
| --- | --- |
| Kilitli bağımlılık geri yüklemesi, uyarıları hata sayan derleme | 0 hata, 0 uyarı |
| Birim testleri | 88/88 |
| Sentetik WPF ve paket denetimi | 77/77. ZIP içeriğinin kopyasında yine 77/77 |
| Ek olumsuz paket denetimi | Üç deneme DLL’i de doğru şekilde reddedildi |
| [İzole Windows testleri](SANDBOX.md) | 25/25 ayrı test, hata veya atlama yok |
| Taşınabilir paket | 257 dosya, açılmış 138.582.225 bayt, ZIP 62.081.906 bayt |

### Ölçüm ve hata analizi

Kaynak komutları `dotnet restore OptimizerS.slnx --locked-mode`, `dotnet build OptimizerS.slnx -c Release --no-restore -warnaserror`, `dotnet test tests/OptimizerS.Tests -c Release --no-build`, `dotnet run --project tests/OptimizerS.Preview -c Release --no-build`. Konuk testleri ve performans ölçümü taşınabilir arşivlerle çevrimdışı yapıldı. ZIP SHA-256 değeri `B7415284876635A78A4F9721B003B5F5842C82B71266DCC45F305C827B5ABEA6`.

| Son aday | Ölçüm | Yorum |
| --- | --- | --- |
| İlk açılış | 1.719 ms | Ayrı raporlandı, disk önbelleği temizlenmedi |
| Sonraki 20 açılış | p95 1.083 ms | Uygulama süreci başlatılmasından etkin ve klavyeye açık Hızlı incele düğmesine kadar |
| Hızlı inceleme sonrası 60 sn | CPU ölçümünde artış saptanmadı | İşlemci zaman farkı sıfır ölçüldü, sürekli sıfır kullanım iddiası yok |
| Özel fiziksel bellek | 29.601.792 bayt, 29,6 MB | 5 saniyede bir alınan 12 örneğin en yükseği |
| 10.000 sentetik dosya | İlk öğe p95 0,9 ms, iptal p95 0,2 ms | 20 tekrar, yalnız tarayıcı katmanı |
| Kapanış | 21 normal çıkış, çalışan aday süreci kalmadı | Yalnız testin açtığı pencereler hedeflendi |

İlk denemede bir hizmet durum farkı görüldü. Son ölçümde aralıklar ayrıldı. Uygulama açılmadan 60 saniye beklenirken 4, açılış tekrarları sırasında 1 hizmet durum farkı vardı. Tarama, tarama sonrası 60 saniye ve son kapanış aralıklarının başlangıç ve bitişleri arasında fark yoktu. Durum farkının nedeni belirlenmedi. Okunabilen 690 hizmet başlatma değeri ve kullanıcı başlangıç listesi aynı kaldı. Ara geçişler gözden kaçabilir.

Ana makineye ait dosya veya uygulama test hedefi yapılmadı. Konuk 12 mantıksal işlemci bildirdi. Planın 4 sanal çekirdek ve 8 GB referans ortamında kabul açık. %150 ve %200 ölçekli görüntüler, kompakt gezinti adları, Ctrl+F komut bağlantısı ve gözlem sırasında pencere kapatma denetlendi. Fiziksel monitör geçişleri ve ekran okuyucuyla kullanıcı denemesi ayrıca gerekli.

İlk testlerde kayıp veya değiştirilmiş kurtarma kayıtları, yinelenen JSON alanı, filtreli işlem sayısı, eski pencere bilgisi ve dar dosya tablosu sorunları bulundu. Düzeltmeler yeniden sınandı. Gerçek taşıma ve kapatma kullanıcıya açılmadı.

## 0.2.0 · Önceki ölçümler

20 Aralık 2026 · Windows 11 x64 · .NET SDK 10.0.405 · Release. Bu yerel paket önizleme içindir. Üretim kabulü yapılmadı.

| Kontrol | Sonuç |
| --- | --- |
| Kilitli NuGet geri yüklemesi ve Release derlemesi | Başarılı, 0 hata, 0 uyarı |
| xUnit birim testleri | 84 geçti |
| Sentetik WPF ve paket kontrolleri | 45 arayüz ve 3 paket kontrolü geçti |
| İzole Windows bütünleşmesi | 23/23 geçti, 0 atlandı, 0 başarısız, 0 yarıda kesildi |
| Performans eşiklerinin hesaplanması | Aşırı gecikme ve geçersiz örnekler sentetik testlerde reddedildi |
| Çevrimdışı önizleme | Konukta başlatıldı ve normal kapandı. CPU, RAM ve açılış süresi kabulü açık |

## 0.2.0 güvenli önizlemesi

84 birim testi içinde 10 pencere politikası, 3 seçim ve 10 taşıma / geri alma testi var. Süreç ve pencere kimliği değişimi, tekil onay, işlem iptali, çakışma, erişim hatası, iki konum arasında tutarsızlık ve kayıt kesintileri sentetik olarak sınandı. Kayda ulaşılamadığında belirsiz işlem otomatik tekrarlanmaz.

Yayımlanan dosyaların kopyasıyla toplam 48 kontrol çalıştı. 45'i sentetik WPF arayüzü, 3'ü uygulama DLL dosyalarının taşımaya, silmeye veya süreç kapatmaya yönelik belirli API'leri doğrudan çağırmadığını kontrol eden meta veri sınamalarıdır. Bu denetim bütün davranışları ispatlamaz. Karşı kontrol olarak Windows test DLL dosyasındaki gerçek işlem çağrıları tespit edildi.

Kullanıcının gerçek dosyalarında işlem yapılmadı. [Sandbox güvenlik raporunda](SANDBOX.md) ilk hatalar, düzeltmeler ve tekrar adımları bulunuyor. Önceki 16 testlik paket iki koşuda geçti. Ek yedi testle son pakette 23 farklı test çalıştı. Konukta standart kullanıcı, kapalı ağ ve iki küçük NTFS test diski kullanıldı. Normal konuk yeniden başlatması sonrasında kurtarma ayrıca doğrulandı. Önceden dağıtılan masaüstü paketi değiştirilmedi.

Son kaynak kontrolünde kilitli geri yükleme ve Release derlemesi geçti. 84 birim testi, 48 önizleme kontrolü ve üç ayrı olumsuz paket denetimi geçti. Doğrudan NT dosya işlemi ve bulut kaydı içeren iki deneme DLL’i ile konuk test DLL’i önizleme denetiminden geçemedi.

10.000 sentetik NTFS dosyasında, ısınma taramasından sonra 20 tekrar yapıldı. Son koşuda tarayıcı katmanında ilk öğe p95 0,8 ms, iptal sonrasında bir sonraki adıma kadar p95 0,1 ms ölçüldü. Eşikler 1.000 ms ve 250 ms. Bunlar tam tarama ya da arayüzün yanıt süreleri değildir.

## 0.1.1 görünüm kontrolleri

Önceki 0.1.0 paketini kullanıcı açtı ve özelliklerin çoğunun çalıştığını, genel yazı ve yerleşim kusurları ile tek satırlık bir alt bölüm gördüğünü bildirdi. 0.1.1 için kullanıcı doğrulaması henüz yok. Önceki ZIP'in SHA-256 değeri aynı kaldı.

- 13 boyut testi ondalık KB, MB ve GB sınırlarını, yuvarlamayı, Türkçe ondalık virgülü ve bilinmeyen değerleri denetledi. Üç yeni gruplama testi kimlik belirsizliği, aynı ad ve farklı konum, eksik ölçüm durumlarını kapsadı.
- Pencere 1110 × 750, 920 × 650, 760 × 520 ve 740 × 480 boyutlarında sentetik verilerle denendi. Hizmetler ayrıntı bölümünde 60 bağımlılığın sonuna kadar kaydırma, büyütüp geri dönme ve başlangıç sekmesinde 18 kayıtla çok satırlı görünüm kontrol edildi. 760 × 520 görünümünde beş tam başlangıç satırı göründü. Bu kontroller farklı fiziksel DPI ayarlarını kapsamıyor.
- Bu sürüm salt okunur. Sistem üzerinde hizmet değişikliği, dosya taşıma ve süreç kapatma özelliği bulunmuyor.

## Kapsam

Birim testleri dosya kapsamını, bağlantı ve bulut niteliklerini, NTFS aygıt adlarını, eski incelemenin geçersizliğini, PID tekrar kullanımını, ortak bellek hesabını ve sahte saatle gözlem aralıklarını denetler.

Arayüz aracı Windows sağlayıcısını örneklemeden gerçek WPF penceresini oluşturur. Açılış, ilk sorgudan önce yayıncı filtresi, İndirilenler'in hızlı inceleme dışında kalması, üç bölüm, sıralama ve boş seçim, arama, gözlem iptali, filtre, 10.000 satır, kısmi hata, ilk dosyadan önce iptal, eski işlem sonuçları ve küçük pencere sınandı. Sentetik 10.000 satır denemesi gerçek NTFS performansı ölçümü değildir.

Yayımlanan klasörün kopyasına yalnızca sentetik test çalıştırıcısı eklendi. Uygulama, Core, Windows, CoreCLR ve PresentationFramework dosyalarının paketle birebir eşleşmesi kontrol edildi. Test çalıştırıcısı dağıtım paketine dahil değildir. Gerçek Windows sağlayıcısı ve dağıtılan EXE'nin doğrudan açılışı bu kontrolün dışında kaldı.

## Açık doğrulamalar

Sandbox güvenlik denemeleri tamamlandı. Kullanıcı kararıyla ani güç kaybı testi açık. Ana makinedeki kullanıcı dosyaları, hizmetleri ve süreçleri test kaynağı yapılmadı. Aşağıdaki ayrı sanal makine ve dağıtım doğrulamaları açık.

1. [Konuk test disklerini ve ortamını](SANDBOX.md) hazırlayın. Geri alınabilir bir Windows 11 x64 sanal makinesinde 4 sanal çekirdek, 8 GB bellek ve SSD kullanın. Yalnız sentetik profil, yerel standart kullanıcı hesabı ve varsayılan kullanıcı klasörleri bulunsun. Paylaşımları, pano yönlendirmesini ve ağı kapatın. Derlenmiş testleri ve gerekli .NET sürümünü önceden hazırlayın.
2. Ortamın yalıtılmış olduğunu kontrol ettikten sonra yalnız misafir PowerShell oturumunda aşağıdaki komutları çalıştırın. Koruma koşulu karşılanmazsa atlanan testleri başarı saymayın.

```powershell
$env:OPTIMIZERS_TEST_VM = 'offline-disposable'
dotnet test tests/OptimizerS.WindowsTests -c Release --no-build
```

3. Geçici test klasörleri konuk sistemde kalır. Anlık görüntüye dönerek ortamı yenileyin. Dağıtım adayı değişirse paket denemesini sistem genelinde .NET kurulu olmayan ağsız misafirde tekrarlayın. Windows izinlerini artırmayın.
4. Ayrı bir soğuk başlangıç ölçümünden sonra 20 sıcak açılışın p95 değeri ≤ 1,5 sn olmalı. 10.000 sentetik dosyada ilk sonuç p95 ≤ 1 sn, durdurma bildirimi p95 ≤ 250 ms. Otomatik ReleaseTests yalnız tarayıcı katmanını ölçer. Arayüz sürelerini ayrıca kaydedin.
5. İnceleme bittikten sonraki 60 sn boyunca ortalama işlemci toplam kapasitenin %1'inden az, özel çalışma kümesi ≤ 120 MiB, kapanıştan sonra uygulamaya ait işlem sayısı sıfır olmalı. Yüksek DPI, klavye, ekran okuyucu, açık ve koyu tema ile uzun isimleri doğrulayın.
6. Gerçek bağlantı döngüsü, yönlendirilmiş klasör, bulut yer tutucusu, eksik yetki, işlem sonlanması ve ortak hizmet barındırma durumlarını misafirde kontrol edin. Önce ve sonra kontrol dosyası özeti, kimliği, izinleri, hizmet ve başlangıç ayarlarını karşılaştırın. Yetkisiz değişiklik sürüm engelidir.

