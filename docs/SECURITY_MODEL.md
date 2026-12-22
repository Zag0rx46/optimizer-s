# Optimizer S 1.0.0 RC 1 · Güvenlik modeli

## Geliştirme ve ürün sınırı

Geliştirme bilgisayarında gerçek bakım ve sistem değişikliği yapılmaz. Yerel WPF testleri sahte kaynak kullanır. Windows işlemleri ağsız, yazılabilir ana makine paylaşımı olmayan Sandbox içinde yeni standart kullanıcılar ve sentetik veriyle sınanır. Otomatik güç kesintisi yasaktır.

Windows 11 x64 hedeflenir. Ürün yükseltme istemez. Yöneticiler grubuna üye hesaplarda doğrudan dosya işlemleri reddedilir. Kökün ve eşitleme durumunun doğrulanamadığı bilgisayarlarda analiz ile Windows araçları kullanılabilir.

| Sınıf | Sınır |
| --- | --- |
| A · Temp | Yerel profilin doğrulanmış AppData/Local/Temp üst düzeyi. Windows geçici özniteliği, tmp + dört onaltılık karakter + .tmp, en az 30 günlük oluşturulma ve son yazma, en fazla 16.777.216 bayt, tümü sıfır veya boş, en fazla 1.000 uygun öğe. Ayrı onayla tek tarama. |
| B · Kişisel | İndirilenler üst düzeyinde boş seçimle başlar. Kullanıcı seçimi ve onayla aynı NTFS birimindeki kurtarma alanına taşınır. Özet, dosya adı ve yaş izin vermez. Geri dönüşüm için Dosya Gezgini kullanılır. |
| C · Hassas | Oturum ayarı, tek seçilmiş dosya, tam yol ve boyutla yeni onay. Kalıcı silmenin geri alma kaydı yoktur. Kutu boşaltma, tarayıcı ve program kaldırma Windows veya ilgili uygulama içindedir. |
| D · Korunan | Sistem, kurulum önbelleği, kayıt defteri, hizmetler, diğer profiller, belirsiz eşitleme ve bağlantılar temizlik hedefi olamaz. |

## İşlem sınırları

- Önizleme izin vermez. Her silme planının türü, hedefleri ve üst dizin kimlikleri sabit. İzin iki dakika ve tek kullanım ile sınırlı. İptalde yeni dosya başlatılmaz. Başlamış işlem geriye sarılmaz.
- Kişisel taşıma ve geri yüklemede dosyalar ve günlükler işlem anında kontrol edilir. Mevcut adın üzerine yazılmaz. Kurtarma alanı kurulum klasörünün dışındadır. Çakışma ve yarım işlem otomatik düzeltilmez.
- Silmede hedef tanıtıcısı paylaşım olmadan açılır. Sahip, tek adsız veri akışı, tek bağlantı, dosya kimliği ve zamanları, dizin zinciri ve eşitleme yeniden kontrol edilir. Sadece FileDispositionInfo uygulanır. Silme sonrası yolun yokluğu ayrıca denetlenir. Başarısız geri dönüşümden kalıcı silmeye geçiş yoktur.
- Kopya karşılaştırması İndirilenler'de ayrıca başlatılır. Aynı boyutlu, farklı kimlikteki dosyalar SHA-256 ile karşılaştırılır. Sonuç salt okunur, dosya içeriği ve özetler saklanmaz. Aynı anda değişen dosyalarda taramayı yenileyin.
- Kapatma için Program Files altındaki belirli VS Code ve Firefox yolları, imza yayıncısı, pencere sınıfı, tek pencere, süreç başlangıcı, kullanıcı ve oturum kontrol edilir. İstek tek WM_CLOSE ile sınırlı. Kaydetme kararını uygulama verir. Windows ileti gönderimi ile son kimlik sorgusu tek bir atomik işlem değildir. Gerçek sürümlerde pozitif kabul bekliyor.
- Temizlik raporu yalnız oturumda son 20 toplamı tutar. Özel kurtarma kayıtları ayrı kalır. Boş alan değişimi başka yazılımlardan da etkilenebilir.
- Normal kullanıcı güvenliği kötü niyetli bir yöneticiye, tüm harici eşitleme sağlayıcılarına veya güç kesintisine karşı garanti değildir. Desteklenmeyen eşitlemede temizlemeyin.
