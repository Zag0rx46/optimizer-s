# Optimizer S · Ürün ve güvenlik kararları

> 1.0 için [kabul matrisi](RELEASE_ACCEPTANCE.md) ve yeni güvenlik sözleşmesi geçerli. 0.x akışları önceki sürümlere aittir.

## 1.0.0 RC 1 · Güncel kapsam

**Hızlı incele** salt okunur. **Akıllı bakım** yalnız özel geçici kalıntı kuralına sahip. Onay kutusu her işlemden sonra sıfırlanır. **Depolama** kişisel seçim, doğrulanmış kurtarma ve açıkça etkinleştirildiğinde tek dosyayla sınırlı kalıcı silme sunar. Geri dönüşüm, Windows bileşenleri ve uygulama kaldırma kullanıcıya bırakılır. Analiz sonuçları işlem yetkisi vermez.

[Güvenlik modeli](SECURITY_MODEL.md) ve [özellik bazında durum](RELEASE_ACCEPTANCE.md) bu adayın sınırlarını belirler.

## Önceki sürümler

20 Aralık 2026 · Öneri. Hedef, bilgisayarın neyle meşgul olduğunu kısa sürede göstermek ve kullanıcının seçtiği işlemi güvenle tamamlamasına yardım etmek. İlk hedef platform bu bilgisayara karşılık gelen Windows 11 x64. Diğer sürümler için uyumluluk iddiası yok.

## Kullanıcı akışı

Tek pencere, Türkçe, açık ve koyu tema, klavye ile kullanım. Üstte gerçek boş disk alanı ve kullanılabilir fiziksel bellek, altında üç bölüm. Açılışta dosya taraması başlamaz. Tek ana eylem **Hızlı incele**. Durdurma, son yenileme saati ve atlanan öğeler görünür. Korkutucu sağlık puanı veya reklam yok.

| Bölüm | Karar için gösterilecek bilgi | İlk sürümde yapılabilecekler |
| --- | --- | --- |
| Alan | Kullanıcı geçici klasöründeki boyut, sayı, ölçüm kapsamı ve atlananlar | Windows Depolama ayarlarını aç, geçici dosyaları Windows'ta seç, geri dönüp boş alanı yenile |
| Uygulamalar | Uygulama, o anki özel fiziksel bellek, kısa gözlem boyunca etkinlik, açılış kaynağı ve güven düzeyi | Windows Başlangıç ekranını aç. İkinci aşamada seçilen uygulamaya normal kapatma isteği gönder |
| Hizmetler | Ad, açıklama, durum, başlangıç türü, bağlı bileşenler ve varsa ortak süreç | Üçüncü tarafları filtrele, hangi özelliği etkileyebileceğini incele |

**İndirilenler** yalnızca Alan bölümünden ayrıca açılır. Dosya adı, tam konum, boyut ve son değişiklik tarihi yalnızca yerel ekranda görünür. Örnek satır “kurulum.zip · 820 MB · 94 gün önce değiştirildi”. “Klasörde göster” dosyayı çalıştırmaz. Tarih ve boyut sıralama sağlar, dosyanın değeri hakkında hüküm vermez. Hiçbir satır önceden işaretlenmez. “Tümünü seç” ve otomatik hatırlanan onay yok.

İkinci aşamada kullanıcı seçtiği dosyaları tek bir listede doğrular. Örnek onay metni **“Seçtiğin 2 dosya geri alma klasörüne taşınacak. Bu işlem disk alanı açmaz.”** Varsayılan düğme **Vazgeç**. **Taşı** sonrasında dosya bazında sonuç ve **Geri al** sunulur. Disk alanı açmak isteyen kullanıcı ilgili klasörü Dosya Gezgini'nde açabilir. Son silme Windows'ta kullanıcının ayrı kararıdır. Uygulama eski dosyaları süre dolunca silmez.

## Değişmez kurallar

- Windows 11 x64, standart kullanıcı, çevrimdışı çalışma. Yönetici izni, telemetri, zamanlanmış görev ve yerleşik arka plan hizmeti yok.
- Tarama salt okunur. Kullanıcı dosyası içeriği okunmaz. Günlüklerde dosya adı, tam yol, kullanıcı adı veya komut satırı bulunmaz.
- Varsayılan kişisel seçim boş. Ürün, A sınıfında yalnızca o çalıştırma için yetkilendirilen doğrulanmış kalıntıları temizleyebilir. B sınıfında kullanıcı seçer. C sınıfında kalıcı silme ve kutu boşaltma dahil her eylem ayrı risk onayı gerektirir. D sınıfı korunur. Zorla süreç sonlandırma ve hizmet ayarı değişikliği yok.
- Belirsiz hedef atlanır. İptal ve kısmi sonuç görünür. Gerçek kişisel veriyle test yapılmaz.

## Alan ve dosyalar

1. Hızlı inceleme kapsamı yalnızca doğrulanmış yerel kullanıcı geçici klasörünün ilk seviyesindeki normal dosyalardır. Beklenen kökü başka yere yönlendiren ortam değişkenine güvenme. Boyutu “incelenen veri” olarak göster. Bu dosyalar devam eden kurulum, kaydetme veya kurtarma verisi içerebilir. Ham Temp dizinini temizleme.
2. Windows'un yönettiği temizliği Depolama → Geçici dosyalar ekranında kullanıcı tamamlar. Açmadan önce İndirilenler, Geri Dönüşüm Kutusu ve önceki Windows kurulumlarının olası etkisini açıkla. Uygulama seçimleri otomatikleştirmez. Windows'ta onaylanan işlem için geri alma garantisi verme.
3. İndirilenler yolunu Known Folder API ile çöz. Yalnızca beklenen yerel, sabit NTFS birimindeki normal İndirilenler kökünün doğrudan çocuklarını destekle. Taşınmış, eşitlenen, ağdaki, başka profil veya sistem klasörüyle çakışan kökü reddet. Diğer kişisel dizinler, tarayıcı profilleri, OneDrive, Windows, WinSxS, Installer, Windows Update, Prefetch ve kayıt defteri kapsam dışı.
4. Kökten itibaren her bileşeni doğrula. Reparse point, junction, sembolik bağlantı, çoklu hard link, çevrimdışı veya bulut işareti, gizli/sistem, kilitli, yarım indirme ya da doğrulanamayan dosyayı atla. Bulut içeriğini indirme. Eşitleme durumunu belirleyemiyorsan taşıma sunma.
5. Onay anında değişmez liste oluştur. Yenileme, seçim değişimi, kapanış veya iptal onayı geçersiz kılar. Liste dışındaki yeni dosyalar işleme katılamaz. Bir öğe değişmişse onu atla ve yeni inceleme iste.
6. Taşıma yalnızca ikinci aşamada, kullanıcıya özel, aynı birimde ve eşitlenmeyen bir geri alma klasörüne yapılır. Hedef benzersizdir. İlk işlemden önce kök, üst dizinler, birim, dosya kimliği, değişiklik bilgisi, boyut, bağlantı sayısı ve öznitelikleri yeniden doğrula. Kritik aralık boyunca kaynak ve hedef dizinleri değişime karşı sabitle, aynı doğrulanmış açık dosya tanıtıcısıyla yeniden adlandır. Güvenli bağ kurulamıyorsa işlem yok. Üzerine yazma veya kopyala-sil yok.
7. Yerel kurtarma kaydı normal günlükten ayrıdır. Kullanıcıya özel erişim, kök kimliği, göreli ad, dosya kimliği, hedef ve durum yeterlidir. Hazırlık kaydını diske yazmadan taşıma. Kesinti sonrası iki konumu karşılaştır, belirsizlikte kullanıcıya göster. Geri alırken aynı korumaları uygula. Eski ad doluysa mevcut dosyayı koru. Uygulama kaldırılırken saklananları silme.
8. İncelenen, taşınan, atlanan ve gerçekte değişen boş alanı ayır. Aynı birime taşıma ve Çöp Kutusu işlemini kazanç sayma. Önce/sonra farkı başka programlardan da etkilenebilir.

## 0.5 · Dosya dağılımı ve işlem anı

Son tamamlanan taramanın ölçülebilen öğelerini son uzantılarına göre grupla. Tablonun toplamı ve yüzdeleri yalnız incelenen dosyaları kapsar. Son değişiklik tarihi son erişim tarihi değildir. 100 MB ve 90 gün sınırlarının ikisini de sağlayanlar yalnızca liste filtresidir. Sonuçlarda seçim kendiliğinden değişmez.

Kurtarma dizininin kimlik kaydını oturum boyunca, işleme ait önceki durum kayıtlarını yeniden adlandırma boyunca yazmaya ve yeniden adlandırmaya kapalı tanıtıcılarla tut. Son kontrolde kayıt zinciri, konum, tek kullanımlık onay, süre ve iptali yeniden doğrula. Doğrulanamayan kaydı, yarıda kalan işlemi ve hedef çakışmasını ayrı göster. Yeni ad uydurma ve kendiliğinden devam etme yok.

## 0.4 · Windows temizliği ve geri alınabilir taşıma

**Alan aç** penceresinde sistem diskinin ilk ölçümü gösterilir. [Windows Depolama sayfası](https://learn.microsoft.com/en-us/windows/apps/develop/launch/launch-settings) yalnız kullanıcı isterse açılır. Dönüşteki ölçüm aynı disk ve toplam kapasite için karşılaştırılır. Fark temizliğe mal edilmez.

**İndirilenler** için desteklenen hedef sabit yerel NTFS üzerindeki doğrulanmış profilin ilk düzeyidir. Kurulum, profil, İndirilenler ve kurtarma kökü çakışma denetimlerinden geçer. Eşitleme bilgisi için bilinen klasörler, kayıtlı kökler, dosya öznitelikleri, [Cloud Files API](https://learn.microsoft.com/en-us/windows/win32/api/cfapi/nf-cfapi-cfgetsyncrootinfobypath) ve kullanıcının ayrı beyanı gerekir. Beyan başarısız teknik kontrolü geçersiz kılmaz.

**Kurtarma alanı** profilin doğrudan altındaki `Optimizer S Recovery` klasörüdür. Yalnız ilk kullanım onayıyla, kullanıcıya özel erişimle oluşturulur. Var olan etiketsiz dizin sahiplenilmez. Uygulama bu klasörü veya eski günlükleri temizlemez. İnceleme ve geri alma yetkisi iki dakika içinde kullanılır. İlk belirsiz sonuçta kalan dosyalar iptal edilir. Yeniden açıldığında otomatik işlem yoktur. Uygulama kapatma ve ham Temp temizliği bu kapsamın dışındadır.

## 0.3 inceleme sınırları

Her klasörün oturum içinde tek bir karşılaştırma tabanı vardır. Kimlik ve mantıksal boyut üzerinden karşılaştırılır. Kapsam dışı öğeler sayılır. İptal, okunamayan kayıt, kilit, belirsiz kimlik ya da yarım tarama karşılaştırma tabanını değiştiremez. İkinci taramada görünmeyen dosya silinmiş sayılmaz.

Yalnız doğrulanmış paylaşım ihlali olan dosyada kullanıcının isteğiyle olası uygulamalar sorgulanır. Kapsam, dosya kimliği, boyut, zaman ve kilit durumu yeniden denetlenir. PID yanında oluşturulma zamanı gerekir. Sonuç anlıktır. Kilidi kaldırma, yeniden başlatma ve toplu sorgu yok.

Başlangıç imzaları açık istekle yerel kurulum dizinlerinde çevrimdışı incelenir. Doğrulama yapılamazsa yayıncı belirsiz kalır. Kaynak, imza ve arama filtreleri kesişir.

## Uygulamalar ve başlangıç

- İlk görüntüyü hemen sun. Kullanıcı gözlem isterse 30 saniye boyunca 2 saniye aralıklarla örnekle, ardından dur. PID ve oluşturulma zamanıyla takip et. Tek örneğe göre “sürekli çalışıyor” deme. Bu süre dışındaki davranış bilinmez.
- Özel çalışma kümesi ölçülebiliyorsa MB olarak göster. Ölçülemiyorsa “bilinmiyor” yaz. Paylaşılan sayfaları birden fazla kez toplama. Yüksek RAM tek başına kapatma önerisi değildir. Bellek sıkıştırma, çalışma kümesi budama ve önbellek boşaltma yok.
- Başlangıç için geçerli kullanıcının Startup klasörü ve Run girdilerini salt okunur incele. Komut satırını çalıştırma. Yalnızca güvenilir eşleşmede “başlangıç kaydı bulundu” de. Devre dışı bir kayıt da bulunabilir. Etkin durum ve değişiklik için Windows Başlangıç ekranına yönlendir. Tüm başlangıç yollarını kapsama iddiası yok.
- Kapatma isteği sadece kullanıcının kendi oturumundaki doğrulanmış, görünür, normal uygulama penceresi için. Önce kaydedilmemiş iş uyarısı ve tekil onay. Kimlik değişmişse, kritik süreç, güvenlik aracı, yedekleme, eşitleme, hizmet barındıran süreç veya sınıfı belirsizse eylem sunma. Uygulama isteği reddedebilir veya tepside kalabilir. Yeniden ölç, sonucu doğrulamadan kapandı yazma. Penceresiz arka plan uygulamalarında başlangıç yönetimi ve uygulamanın kendi ayarlarını öner.

## Hizmetler

Salt okunur Windows Service Control Manager sorguları. Gerekli ayrıntıları satır açıldığında getir. Sistem, güvenlik, ağ, güncelleme, sürücü, yedekleme ve kimliği belirsiz hizmetleri koru. Yayıncı doğrulaması yerel kanıtla yapılamıyorsa “bilinmiyor” yaz. Üçüncü taraf olmak gereksizlik kanıtı değildir. Örneğin yazıcı yazılımını kullanan biri için bağlı bileşeni göster. Bağımlılık kaydının boş olması güvenli kapatma kanıtı sayılmaz. Aynı PID'yi paylaşan hizmetlerin belleğini tek grup olarak göster. Durdur, devre dışı bırak ve toplu optimizasyon düğmeleri yok.

## Araçlar ve ölçüm

C# ve .NET 10 LTS, WPF/XAML, basit MVVM, Windows API'leri, xUnit ve Git. Hesaplama kuralları, Windows erişimi ve ekranlar ayrılır. Harici web çalışma zamanı ve veritabanı gerekmez. İlk dağıtım denemesi kendi .NET çalışma zamanını içeren win-x64 klasör paketi. Boyutu ve ilk açılışı ayrıca ölç. Bağımlılıkları sabitle ve güvenlik yamalarında paketi yenile.

Önerilen performans bütçesi henüz ölçülmedi. Windows 11 x64, 4 sanal çekirdek, 8 GB RAM ve SSD üzerinde Release sürümüyle 20 sıcak koşuda p95 etkileşimli açılış ≤ 1,5 sn, 10.000 sentetik dosyada ilk sonuç ≤ 1 sn, durdurma bildirimi ≤ 250 ms. Soğuk açılışı ayrı bildir. Tarama bittikten sonraki 60 sn boyunca ortalama işlemci kullanımı toplam kapasitenin %1'inin altında, özel çalışma kümesi hedefi ≤ 120 MiB. Kapanıştan sonra uygulamaya ait çalışan süreç sayısı sıfır. Hedef kaçarsa önce ölç, kontrolleri kaldırma.

[Uygulama planı](superpowers/plans/2026-12-20-optimizer-s.md) · [Kaynaklar ve gerekçeler](ARASTIRMA.md)
