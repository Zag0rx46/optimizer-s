# Optimizer S 1.0.0 RC 1 · Kabul matrisi

**RELEASE CANDIDATE**. 0.5.0 tabanı 100 birim, 123 sentetik kontrol ve 36 izole test içeriyordu. Başlangıç derlemesi, birim ve WPF koşusu tekrarlandı. Aşağıdaki kanıtlar yeni sürüme aittir. PASS yalnız belirtilen kapsamı ifade eder.

| İşlev | Durum | Kanıt ve sınır |
| --- | --- | --- |
| Akıllı bakım | PARTIAL | Onaylı tek çalıştırma ve yalnız analiz var. Paketlenmiş uygulamada gerçek Temp işlemi geçti. Çoklu önbellek kuralı yok. |
| Temp temizliği | PASS | Eski, geçici, sıfır dolgulu uygun dosya kaldırıldı. İçerikli, sonradan değişmiş ve ek veri akışlı örnekler korundu. |
| Kişisel koruma | PASS | Varsayılan seçim boş. Temp sırasında İndirilenler kontrolü, hedef değişimi, hard link, kilit, eşitleme ve tek kullanımlık onay sınandı. |
| Geri Dönüşüm Kutusu | PARTIAL | Windows kutusunu açma ve Gezginde gösterme. Doğrudan gönderme ve boşaltma BLOCKED. Shell yol değişimi ve kalıcı silmeye geçmeme güvencesi eksik. |
| Kalıcı silme | PASS | Sentetik İndirilenler dosyasında geçersiz kimlik, onaysız ret ve onaylı tek hedef geçti. Paketin gerçek onay penceresinde tam yol doğrulandı. Hayır dosyayı korudu. Yeniden seçimden sonra Evet tek dosyayı kaldırdı. |
| Tarayıcı | PARTIAL | Tarayıcının kendi ekranına yönelik yönerge var. Profil tarama ve doğrudan silme yok. |
| RAM | PASS | Özel çalışma kümesi, toplam ve kullanılabilir RAM, 30 saniye gözlem ve iptal. |
| Normal kapatma | PARTIAL | Ortak gönderim kodu test uygulamasında kapatma, ret, gizlenme ve ikinci pencere sınamalarından geçti. Üretim tanıyıcısı sahte programı reddetti. Gerçek VS Code ve Firefox NOT TESTED. |
| Başlangıç | PARTIAL | Okuma, kaynak, imza ve süreç ilişkisi. Düzenleme Windows’ta. Etkinlik belirsiz. |
| Uygulama kaldırma | PARTIAL | Win32 ve MSI envanteri, filtre ve onaylı Windows yönlendirmesi. Kaldırma komutu çalıştırılmaz. |
| Disk haritası | PARTIAL | En büyük dosyalarda oranlı ve seçilebilir bloklar. İki kök ve sınırlı derinlik. Klasör ağacı açık. |
| Büyük dosyalar | PARTIAL | Sayısal MB, gün ve tür filtresi. Tam tarih seçimi ve satırdan geri dönüşüm yok. |
| Yinelenenler | PARTIAL | Ayrı istek, boyut grubu, tekil kimlik ve SHA-256 karşılaştırması. Eş içerikli konuk dosyaları bulundu. Otomatik seçim ve silme yok. |
| Oyun modu | PARTIAL | İki ölçüm, inceleme, geçici temizlik ve Windows ayarı. Kalıcı uygulama profili yok. |
| Kurtarma | PARTIAL | Yeni profil, tekrar açma, 0.5 verisini 1.0 ile geri yükleme ve gerçek MSI kaldırma sonrası geri yükleme geçti. Taşınmış profilde devralınan izin farkı açık. Ani güç kesintisi NOT TESTED. |
| Raporlama | PARTIAL | Oturum toplamları ve gerçek alan farkı ayrı. Dışa aktarım ve kalıcı geçmiş yok. |
| Tema | PARTIAL | Açık, koyu ve sistem tercihi var. Kalıcı seçenekler ve sistem teması değişikliklerini izleme yok. |
| Erişilebilirlik | PARTIAL | Klavye, UI Automation, kompakt görünüm ve ölçekli çizim kontrol edildi. Fiziksel DPI, yüksek kontrast ve ekran okuyucu NOT TESTED. |
| Performans | PARTIAL | Sandbox ölçümleri yapıldı. 4 vCPU ve 8 GB referans ortam, uzun süreli kararlılık, I/O ve UI gecikmesi açık. |
| Paketleme | PARTIAL | Bağımsız ZIP, kullanıcı bazlı MSI, kurulum ve kaldırma geçti. Sürüm yükseltme NOT TESTED. İmzasız. |

0.5.0 sürümünde tanımlanan NTFS kurtarma ve hizmet okuma kapsamı korunuyor. Beklenmeyen kalıtım izni farkı P1 incelemesi tamamlanmadan Stable onayı verilmez.
