# Optimizer S 1.0.0 RC 1

Windows 11 x64 için yerel, imzasız sürüm adayı. [Kabul durumu](docs/RELEASE_ACCEPTANCE.md) · [Güvenlik sınırları](docs/SECURITY_MODEL.md) · [Ölçümler](docs/OLCUMLER.md)

- Taşınabilir sürümde ZIP’i ayrı bir dizine çıkarıp OptimizerS.exe’yi normal yetkiyle açın. Kullanıcı bazlı MSI ayrı bir seçenektir.
- **Hızlı incele** dosya değiştirmez. **Akıllı bakım → Yalnızca analiz et** ile başlayın. Bu sürüm çok dar bir geçici dosya kuralı kullanır. Sıfır aday normaldir.
- **Depolama** ile kişisel dosya seçimi, taşıma ve geri alma yapılır. **Analiz araçları** altında alan haritası, büyük dosyalar, kopyalar ve programlar bulunur. Geri dönüşüm ve kaldırma kararları Windows’ta verilir.
- Kalıcı silme varsayılan olarak kapalıdır. Yönetici grubundaki hesaplar ve belirsiz eşitleme yapılandırmaları için doğrudan dosya işlemleri devre dışıdır.

## 0.5.0 ve öncesi · Tarihsel notlar

Windows 11 x64 için Türkçe sistem inceleme ve geri alınabilir dosya taşıma aracı. Pencereyi açınca yalnızca sistem diski ve fiziksel bellek özeti alınır. Dosya ve süreç taraması kendiliğinden başlamaz.

## 0.5.0 · Neyin yer kapladığını görün

1. **Depolama** içinde **İndirilenler** veya **Geçici dosyalar** seçip taramanın bitmesini bekleyin. **Dağılım** sekmesi, incelenen dosyaları uzantıya göre gruplar. Tabloda sayı, toplam boyut, incelenenler içindeki pay ve hem büyük hem eski dosyaların sayısı görünür.
2. Bir grubu seçip **Dosyaları göster** düğmesine basın. Arama kutusu o grubun içinde çalışır. **Tümü** ile grup filtresinden çıkın. **Büyük ve eski** yalnız en az 100 MB olan ve son değişikliği üzerinden en az 90 gün geçmiş dosyaları gösterir. Boyut ve yaş, dosyanın gereksiz olduğu anlamına gelmez. Filtreler kendiliğinden dosya seçmez.
3. **Geri al** listesinde aynı adla karşılaşıldığında eski dosya saklanır ve yenisinin üzerine yazılmaz. Bozuk veya eksik kayıtlar, yarıda kalan işlemler ve kimliği doğrulanamayan dosyalar ayrı gösterilir. Bunların hiçbiri otomatik geri alınmaz.
4. Kurtarma klasörünün kimlik dosyası oturum açıkken, işlem kayıtları da taşıma sırasında değiştirmeye karşı korunur. Desteklenmeyen hesap, uygulama konumu, eşitleme ve klasör izinleri için işlem engellenirse nedenini okuyun. Koruma ayarlarını kapatmayın.

## Alan açma ve geri alma

- **Depolama → Alan aç** ilk boş alanı gösterir. **Depolama ayarlarını aç** ile Windows’a geçip Geçici dosyalar kategorilerini kendiniz kontrol edin. İndirilenler, Geri Dönüşüm Kutusu ve önceki Windows kurulumlarını seçmenin veri kaybı riski vardır. Windows’ta silinen dosyaları Optimizer S geri alamaz. Dönünce **Boş alanı yeniden ölç** ile farkı görün.
- **Depolama → İndirilenler → Seçime ekle → Önizleme → Taşımayı incele** yalnızca seçtiğiniz dosyaları gösterir. İlk kullanımda kullanıcı profilinde **Optimizer S Recovery** adlı özel bir klasör oluşturma izni istenir. Bu adımda dosya taşınmaz. Desteklenen bir profilde klasörlerin eşitlenmediğinden eminseniz işaretleyin. **Taşı** düğmesi ikinci bir onay ister. Varsayılan cevap hayırdır. Aynı disk içinde taşıma boş alan kazandırmaz.
- **Depolama → Geri al** ile tek bir saklanan dosyayı seçin. Dosyanın önceki konumu doluysa üzerine yazılmaz. Seçim ve geri alma için iki dakikalık inceleme süresi vardır. Süre dolarsa yeniden inceleyin. Belirsiz kayıtlarda otomatik işlem yoktur.
- **Kurtarma klasörünü saklayın.** Uygulama klasörünün dışındadır. İçindeki `.held` dosyaları asıl dosyalarınızdır. JSON kayıtları ad, kimlik ve geri alma bilgilerini içerir. Bunları silmeyin, değiştirmeyin veya paylaşmayın. Eksik kayıtta iki konumu da kontrol edin. Kurtarma klasörü bağımsız yedek değildir. Önemli dosyalar için ayrıca yedek tutun.
- Yerel, standart Windows hesabı ve desteklenen sabit NTFS diski gerekir. Uygulama klasörünü İndirilenler ve kurtarma klasörünün dışında tutun. Yönetici grubundaki hesaplarda, yönlendirilmiş veya doğrulanamayan profillerde ve bulut durumu belirsizse taşıma ve geri alma engellenir. Açmak için Windows’un korumalarını değiştirmeyin. [Test kapsamını ve sınırları okuyun](docs/SANDBOX.md).

## 0.3.0 yenilikleri

- **Depolama → İndirilenler** veya **Geçici dosyalar** ile başlayın. **Değişimler → Tekrar incele** aynı klasörün önceki tam ölçümüne göre büyüyen, küçülen ve yeni görülen dosyaları gösterir. Arama ve seçimler ölçümü etkilemez. Önceki ölçümden yalnız kimlik, boyut ve ölçüm saati bellekte tutulur. Uygulamayı kapatınca geçmiş temizlenir. Bu ölçüm toplam disk kullanımını veya kazanılan boş alanı göstermez.
- **Atlananlar** nedenleri ve adetleri listeler. Alt klasörler gibi kapsam dışı öğeler hesaba katılmaz. Kilit, erişim hatası, değişmiş veya belirsiz dosya varsa karşılaştırma yapılmaz. **Tekrar incele** önceki seçimi temizler.
- **Atlananlar → Kilitli** satırını seçip **Kim kullanıyor?** düğmesine basın. Windows'un bildirdiği, işlem kimliği doğrulanan olası kullanıcılar gösterilir. Sonuç eksik olabilir. Kilit açılmaz, uygulama kapatılmaz.
- **Uygulamalar → Başlangıç → İmzaları incele** ile yerel imzaları denetleyin. **Run** veya **Klasör** kaynağını seçin, doğrulama sonucunu süzün veya arama kutusuna yayıncı yazın. Yalnız sistem ve program kurulum dizinlerindeki uygun yerel programlar incelenir. Kısayollar çözümlenmez. **Belirsiz**, imza hakkında yeterli kanıt olmadığı anlamına gelir. Çevrimiçi iptal sorgusu yapılmaz. Etkinlik durumunu Windows ayarlarından kontrol edebilirsiniz.

## 0.2.1 yenilikleri

- **Genel bakış → Ölçümü yenile** dosya taraması başlatmadan boş disk alanını ve belleği ölçer. Değişim bu oturumun ilk geçerli disk ölçümüne göredir. Arka plandaki uygulamalar da bu değeri etkileyebilir.
- **Depolama → İndirilenler** içinde **100 MB ve üzeri** ya da **90+ gün** filtresiyle aramayı birlikte kullanın. Tarih filtresi son değişikliği esas alır. Dosyanın kullanılmadığını göstermez. Hiçbir dosya otomatik seçilmez. Önizleme tüm seçimleri birlikte gösterir.
- **Uygulamalar → 30 sn gözlemle** sonunda 16 ölçüm tamamlanırsa tüm örneklerde görülen işlemleri süzebilirsiniz. Kimliği belirsiz işlemler ve tekrar kullanılmış işlem numaraları bu gruba girmez. Sonuç yalnız gözlem aralığı için geçerlidir.
- **Ctrl+1…5** bölümü değiştirir, **Ctrl+F** açık listedeki aramaya gider, **Esc** etkin taramayı durdurur.
- 0.2.1 sürümünde gerçek dosya taşıma ve pencere kapatma kapalı. `guest-tests.zip` yalnız izole geliştirme ortamı içindir. [Son doğrulama](docs/OLCUMLER.md) ve [özellik adayları](docs/ARASTIRMA.md).

## 0.2.0 yenilikleri

- **Depolama → İndirilenler** ekranında istediğiniz satırı seçip **Seçime ekle** ile listeye ekleyin. **Önizleme** dosyaları ve toplam boyutu gösterir. Bu listeyi yenilemek veya sayfadan ayrılmak seçimleri temizler. Dosya taşınmaz ve listelenen boyut boş disk alanı olarak sayılmaz.
- **Uygulamalar → İşlemler → Pencereyi incele** seçili işlemin kimliği, oturumu ve görünür ana penceresi hakkında salt okunur bilgi verir. Görünür pencere bulunması kapatmanın güvenli olduğunu kanıtlamaz.
- **Deneme alanı → Dosyalar** içinde örnekleri tek tek seçip **Seçimi incele** ile onaya geçin. Varsayılan eylem **Vazgeç**. Onaydan sonra **Geri al** ile bir öğeyi eski konumuna döndürebilirsiniz. Tüm veriler yalnızca bellekte yaşar. **Sıfırla** ilk örnekleri yeniden oluşturur.
- **Deneme alanı → Uygulamalar** içinde kabul, ret ve tepside çalışma örneklerini deneyin. Korunan uygulamada kapatma düğmesi bulunmaz. Gerçek işlemlere istek gönderilmez.
- 0.2.0 dağıtımında gerçek kapatma ve taşıma bileşenleri bulunmaz. [İzole ortam planı](docs/SANDBOX.md) ve [test kaydı](docs/OLCUMLER.md) kalan doğrulamaları açıklar.

## 0.1.1 yenilikleri

- Boyutlar 1 MB = 1.000.000 bayt, 1 GB = 1.000.000.000 bayt olarak gösterilir. Aynı kapasite için önceki GiB ve MiB karşılıklarından farklı sayı görünmesi normaldir.
- Uygulamalar sayfasında **İşlemler**, **Toplam RAM** ve **Başlangıç** ayrı sekmelerdir. Toplam RAM, aynı çalıştırılabilir dosya yolundaki doğrulanmış işlemlerin özel belleğini toplar. Ölçülemeyen işlem sayısı ayrı gösterilir. Yolu veya işlem kimliği belirsiz satırlar ayrı kalır.
- **Hizmetler** sayfasında bir satır seçin. Ayrıntı alanının üstündeki çizgiyi sürükleyerek yüksekliği ayarlayın veya **Büyüt** ile alanı açın. **Listeye dön** önceki düzeni geri getirir.
- Küçük pencerede yazılar küçülmez. Sol menü simge görünümüne geçer. Kısaltılmış tablo hücrelerinin tam değerini fareyi üzerlerine getirerek okuyabilirsiniz.

## Kullanım

1. `artifacts/OptimizerS-0.5.0-win-x64.zip` dosyasını bir klasöre çıkartın. Tüm dosyaları birlikte tutun. Klasördeki **OptimizerS.exe** dosyasını normal kullanıcı olarak açın. Yerel önizleme imzasızdır ve .NET çalışma zamanını içerir.
2. **Hızlı incele** ile geçici klasörün ilk düzeyini, işlemleri ve hizmetleri inceleyin. **Durdur** etkin işi iptal eder. Geçici dosya boyutu, silinebilecek alan tahmini değildir.
3. **Depolama → İndirilenler** yalnızca ayrıca seçildiğinde çalışır. Bir dosyayı seçip **Klasörde göster** ile Gezgin'de bulun. Yönlendirilmiş, eşitlenen ve erişimi belirsiz hedefler atlanabilir. **Alan aç** ile Windows ayarları açıldıktan sonra Windows'ta yaptığınız işlemleri bu uygulama geri alamaz.
4. **Uygulamalar → 30 sn gözlemle** ile anlık ve en yüksek özel RAM ölçümünü karşılaştırın. Örnek sütunu doğrulanmış işlem kimliğinin görüldüğü ölçüm sayısıdır. Kimliği doğrulanamayan işlemler için geçmiş biriktirilmez. Kullanıcıya ait Run ve Başlangıç klasörü kayıtları sınırlı bir listedir. Kısayolların hedefleri açılmaz. Etkinlik durumunu Windows Başlangıç ayarlarından kontrol edin.
5. **Hizmetler** bölümünde satır seçmek başlangıç türünü, açıklamayı ve bağımlılıkları getirir. Ortak PID'nin belleği bir kez gösterilir. **Üçüncü tarafları bul** yerel imzası doğrulanabilen bazı hizmet ana programlarını listeler. Önbellekteki sertifika bilgisiyle çalışır. Bu filtre bir güvenlik değerlendirmesi değildir.

Uygulama kalıcı dosya silme, işlem sonlandırma ve hizmet yapılandırma işlevleri içermez. Kişisel dosya içeriklerini incelemez. Veri dışarı göndermez. Ekranda kişisel dosya adları görünebilir. Paylaşacağınız ekran görüntülerini kontrol edin.

## Geliştirme

.NET 10.0.405 SDK veya uyumlu yama sürümü gerekir. Bu çalışma alanındaki kullanıcıya özel SDK'yı etkinleştirmek için PowerShell oturumunda aşağıdaki iki satırı çalıştırabilirsiniz.

```powershell
$env:DOTNET_ROOT = "$env:LOCALAPPDATA\OptimizerS\SDK-10.0.405"
$env:Path = "$env:DOTNET_ROOT;$env:Path"
```

```powershell
dotnet restore OptimizerS.slnx --locked-mode
dotnet build OptimizerS.slnx -c Release --no-restore -warnaserror
dotnet test tests/OptimizerS.Tests -c Release --no-build
dotnet run --project tests/OptimizerS.Preview -c Release --no-build
dotnet publish src/OptimizerS.App -c Release -r win-x64 --self-contained true --no-restore -o artifacts/OptimizerS-0.5.0-win-x64 -p:DebugType=None -p:DebugSymbols=false
```

Önizleme aracı sentetik verilerle çalışır. Gerçek Windows testleri için [doğrulama koşullarına](docs/OLCUMLER.md) bakın.

[Ürün](docs/URUN.md) · [Plan](docs/superpowers/plans/2026-12-20-optimizer-s.md) · [Araştırma](docs/ARASTIRMA.md)
