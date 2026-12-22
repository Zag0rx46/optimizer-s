# Optimizer S · Araştırma ve araç seçimi

## 1.0 tasarım kararları

- [PC Manager](https://pcmanager.microsoft.com/en-US), [CCleaner](https://www.ccleaner.com/ccleaner) ve [SystemCare](https://www.iobit.com/product-manuals/asc-help/) bakım girişini ve ayrıntılı incelemeyi ayırmak için referans alındı. Hizmetleri değiştiren hızlandırma kapsam dışı.
- [BleachBit](https://docs.bleachbit.org/) gibi önizleme ayrı. [WinDirStat](https://github.com/windirstat/windirstat) alan oranı, [Czkawka](https://github.com/qarmin/czkawka/blob/master/instructions/Instruction_Krokiet.md) ayrı kopya taraması, [BCUninstaller](https://github.com/BCUninstaller/Bulk-Crap-Uninstaller) program envanteri için referans. Kod ve varlık aktarılmadı.
- [MSI kayıt alanları](https://learn.microsoft.com/windows/win32/msi/uninstall-registry-key) bildirimdir. Kaldırma komutlarını yürütmeden [Windows Ayarları](https://learn.microsoft.com/en-us/windows/apps/develop/launch/launch-settings) açılır. [Dosya özniteliği](https://learn.microsoft.com/en-us/windows/desktop/FileIO/file-attribute-constants) tek başına yetki vermez. [FileDispositionInfo](https://learn.microsoft.com/en-us/windows/win32/api/fileapi/nf-fileapi-setfileinformationbyhandle) doğrulanmış tanıtıcıya bağlıdır. Shell geri dönüşümünde yol değişimi ve iptal riski nedeniyle kullanıcı Dosya Gezgini'nde son kararı verir.

20 Aralık 2026. Üretici belgeleri ile herkese açık kaynak kodu incelendi. Rakip programlar kurulmadı. Bu inceleme karşılaştırmalı hız testi içermiyor.

- [Edge](https://support.microsoft.com/en-us/edge/keyboard-shortcuts-in-microsoft-edge), [Firefox](https://support.mozilla.org/en-US/kb/how-clear-firefox-cache) ve [Chrome](https://support.google.com/accounts/answer/32050/clear-cache-amp-cookies-computer) için kullanıcı temizleme ekranını açıp yalnız önbelleği seçer. Profil dosyaları doğrudan değiştirilmez.
- [WM_CLOSE](https://learn.microsoft.com/en-us/windows/desktop/winmsg/wm-close) sonuç garantisi vermez. Süreç çıkışı ayrı izlenir. [Windows Ayarları URI’leri](https://learn.microsoft.com/en-us/windows/apps/develop/launch/launch-settings-app) oyun ve uygulama yönetimi için kullanılır.
- [Kullanıcı bazlı kurulum](https://learn.microsoft.com/en-us/windows/win32/msi/installation-context) ve [gömülü CAB](https://learn.microsoft.com/en-us/windows/win32/msi/cabinet-files) ile bağımsız MSI. [NET 10 indirmeleri](https://dotnet.microsoft.com/en-us/download/dotnet/10.0) sayfasındaki 10.0.16 güvenlik yaması ve 10.0.405 SDK kullanıldı.

## 22 Aralık 2026 · 0.2.1 sonrası adaylar

Öncelik, kullanıcının karar vermesini kolaylaştırmak ve inceleme kapsamını sınırlı tutmak. Üretici belgeleri yeniden incelendi. Dört öneri 0.3 önizlemesine eklendi. [Uygulama kapsamı](URUN.md) ve [sınama sonuçları](SANDBOX.md) ayrı tutuldu.

| Öncelik ve kaynak | Optimizer S için öneri | İlk kabul denemesi |
| --- | --- | --- |
| 1 · [TreeSize karşılaştırması](https://manuals.jam-software.com/treesize/EN/disk_usage_comparison.html) | Aynı oturumdaki iki tam incelemede hangi dosyaların büyüdüğünü göster. Yalnız dosya kimliği ve boyutu bellekte karşılaştır. | Kısmi veya iptal edilmiş taramaları kıyaslama. Aynı isimle gelen farklı dosyayı yeni say. |
| 2 · [PowerToys File Locksmith](https://learn.microsoft.com/en-us/windows/powertoys/file-locksmith) | Erişilemeyen tek bir dosya için kullanıcının isteğiyle kilit sahibini araştır. Sonuçta süreç adı ile belirsizliği göster. | Yetki artırma, kilidi kaldırma veya süreç sonlandırma yapma. Kimlik değişiminde sonucu gösterme. |
| 3 · [Autoruns](https://learn.microsoft.com/en-us/sysinternals/downloads/autoruns) | Başlangıç girdilerini doğrulanmış imzaya ve kaynağa göre süz. Mevcut etkinlik durumunun bilinmediğini belirt. | Ağ olmadan imzası doğrulanamayanları ayrı tut. Komut satırı çalıştırma, girdiyi devre dışı bırakma. |
| 4 · [BleachBit önizlemesi](https://docs.bleachbit.org/doc/general-usage/) ve [Windows depolama önerileri](https://support.microsoft.com/en-gb/windows/experience/storage-filemanagement/free-up-drive-space-in-windows) | Atlanan dosyaların nedenlerini açılabilir listeye taşı. Başarısız incelemede tek tıkla yeniden tara. | Yeni taramaya eski onay taşınmasın. Boyut veya yaş nedeniyle otomatik seçim yapılmasın. |

İlk öneri mevcut tarama sonuçlarını kullanır ve yeni bir Windows izni gerektirmez. Başlangıç verilerini tüm profillere genişletmek, çevrimiçi dosya sorgulamak ve toplu kapatma eklemek kapsam dışında kalmalı.

## Benzer araçlardan alınan kararlar

| Kaynak | Gözlem ve projeye etkisi |
| --- | --- |
| [Microsoft PC Manager](https://pcmanager.microsoft.com/en-us) | Büyük dosyalar ve depolama yönetimi erişilebilir durumda. Bizde ilk ekranda ölçülen değerler ve tek inceleme eylemi olacak. |
| [Windows Depolama Algısı](https://support.microsoft.com/en-us/windows/experience/storage-filemanagement/manage-drive-space-with-storage-sense) ve [Temizleme önerileri](https://support.microsoft.com/en-us/windows/experience/storage-filemanagement/free-up-drive-space-in-windows) | İndirilenler varsayılan temizliğin dışında. Geçici dosyalarla kişisel dosyalar ayrı gösterilecek. Kutudaki dosyaların boyutunu boş alan olarak raporlamayacağız. |
| [BleachBit](https://docs.bleachbit.org/doc/general-usage/) | Önizleme değişiklik yapmadan çalışıyor. Bizde tarama, seçim, onay ve sonuç ayrı adımlar. Geri alınamayan silme seçenekleri yok. |
| [WizTree](https://diskanalyzer.com/about) | Boyut sıralaması hızlı karar vermeyi kolaylaştırır. İlk sürümde tüm diskin MFT kaydını okumak yerine dar kapsamlı, iptal edilebilir envanter yeterli. |
| [Autoruns](https://learn.microsoft.com/en-us/sysinternals/downloads/autoruns) ve [Windows Başlangıç uygulamaları](https://support.microsoft.com/en-us/windows/experience/startup-boot/configure-startup-applications-in-windows) | Başlangıç kaynağı ve yayıncı filtreleri faydalı. Windows çok sayıda başlatma yoluna sahip. İlk sürümde yalnızca bilinen kaynaklar gösterilecek. Etkinleştirme kararı Windows'ta kalacak. |
| [Process Explorer](https://learn.microsoft.com/en-us/sysinternals/downloads/process-explorer) ve [RAMMap](https://learn.microsoft.com/en-us/sysinternals/downloads/rammap) | İşlem bazında bellek ile sistem belleği farklı soruları yanıtlıyor. Kullanıcıya anlık değer, kısa gözlem süresi ve doğrulanabilir eylem sunulacak. |

## Teknik dayanaklar

- [Windows Installer önbelleği](https://learn.microsoft.com/en-us/troubleshoot/windows-client/application-management/missing-windows-installer-cache) kaldırma ve güncelleme için gerekli olabilir. Bu alan tümüyle yasak. [Windows'un geçici dosya temizliği](https://support.microsoft.com/en-us/windows/experience/performance-optimization/tips-to-improve-pc-performance-in-windows) ile [Depolama ve Başlangıç URI'leri](https://learn.microsoft.com/en-us/windows/apps/develop/launch/launch-settings) kullanılacak. Ayarlar açılamazsa elle izlenecek kısa yolu göster.
- [Known Folder kimlikleri](https://learn.microsoft.com/en-us/windows/win32/shell/knownfolderid), [yeniden ayrıştırma noktaları](https://learn.microsoft.com/en-us/windows/win32/fileio/reparse-point-operations), [dosya öznitelikleri](https://learn.microsoft.com/en-us/windows/desktop/FileIO/file-attribute-constants) ve [OneDrive silme davranışı](https://support.microsoft.com/en-us/onedrive/delete-files-or-folders-in-onedrive) nedeniyle yalnızca klasör adına güvenilemez. Eşitlenen bir dosyadaki yerel işlem başka cihazları etkileyebilir.
- [Birim ve dosya kimliği](https://learn.microsoft.com/en-us/windows/win32/api/winbase/ns-winbase-file_id_info), [açık tanıtıcıyla işlem](https://learn.microsoft.com/en-us/windows/win32/api/fileapi/nf-fileapi-setfileinformationbyhandle) ve [üzerine yazmadan yeniden adlandırma](https://learn.microsoft.com/en-us/windows/win32/api/winbase/ns-winbase-file_rename_info) taşıma prototipinin adayları. Bu API'lerin varlığı yarış durumlarının çözüldüğünü kanıtlamaz.
- [Shell geri dönüşüm bayrakları](https://learn.microsoft.com/en-us/windows/win32/api/shobjidl_core/nf-shobjidl_core-ifileoperation-setoperationflags), [işlem sonucu](https://learn.microsoft.com/en-us/windows/win32/api/shobjidl_core/nf-shobjidl_core-ifileoperationprogresssink-postdeleteitem) ve [iptal kontrolü](https://learn.microsoft.com/en-us/windows/win32/api/shobjidl_core/nf-shobjidl_core-ifileoperation-getanyoperationsaborted) incelendi. Tam silme bilgisi işlem sonrasında gelebilir. Başarı koduna rağmen iptal mümkündür. Kişisel dosya güvenliğini sonradan yapılan kontrole bağlamamak için uygulama doğrudan silme çağrısı yapmayacak.
- [Çalışma kümesi](https://learn.microsoft.com/en-us/windows/win32/memory/working-set) ve [özel çalışma kümesi](https://learn.microsoft.com/en-us/windows/win32/api/psapi/ns-psapi-process_memory_counters_ex2) aynı metrik değildir. [Normal kapatma isteği](https://learn.microsoft.com/en-us/dotnet/api/system.diagnostics.process.closemainwindow) uygulama tarafından reddedilebilir. Kullanıcı işi kaydedilmeden zorla sonlandırma yapılmayacak.
- [Hizmet türleri](https://learn.microsoft.com/en-us/windows/win32/api/winsvc/ns-winsvc-service_status) ortak süreçleri içerir. [Bağımlılık sorgusu](https://learn.microsoft.com/en-us/windows/win32/api/winsvc/nf-winsvc-enumdependentservicesw) tek başına kullanım ihtiyacını belirlemez. Microsoft'un [IoT hizmet kılavuzu](https://learn.microsoft.com/en-us/windows/iot/iot-enterprise/optimize/services) özel amaçlı cihazlara yönelik. Masaüstüne toplu kapatma listesi aktarılmayacak.

## Geliştirme araçları

- [C# ve .NET 10 LTS](https://dotnet.microsoft.com/en-us/platform/support/policy) için destek sonu 14 Kasım 2028. Yerel kontrolde Windows 11 Pro x64 ve .NET çalışma zamanları görüldü. Etkin dotnet komutu SDK listelemedi. [SDK](https://dotnet.microsoft.com/en-us/download/dotnet/10.0) geliştirmeye geçildiğinde gerekli.
- [WPF](https://learn.microsoft.com/en-us/dotnet/desktop/wpf/overview/) Windows odaklı pencere ve erişilebilir standart kontroller sunuyor. [Liste sanallaştırma](https://learn.microsoft.com/en-us/dotnet/desktop/wpf/advanced/optimizing-performance-controls) ve kademeli veri yükleme birlikte uygulanacak. Seçim bir performans tahmini, doğrulama için ölçüm gerekiyor.
- xUnit, Git ve [NuGet kilit dosyaları](https://learn.microsoft.com/en-us/nuget/consume-packages/package-references-in-project-files) ile tekrarlanabilir testler. [Windows Sandbox](https://learn.microsoft.com/en-us/windows/security/application-security/application-isolation/windows-sandbox/windows-sandbox-configure-using-wsb-file) veya geri alınabilir Windows sanal makinesi. Ağ ve yazılabilir ana makine paylaşımı kapalı, standart kullanıcı hesabı ile çalıştır. Yeniden başlatma ve güç kesintisi senaryoları için sanal makine kullan.

## Beceri değerlendirmesi

Kurulu find-skills ile genel Windows temizlik, WPF ve Win32 terimleri arandı. Aşağıdaki tarihler GitHub deposunun son gönderim gününü gösterir. Belirli bir dosyanın inceleme tarihi veya güvenlik onayı anlamına gelmez.

| Aday | Kaynak, tarih ve karar |
| --- | --- |
| [windows-c-drive-cleanup](https://github.com/crrristang726/windows-c-drive-cleanup-skill) | Topluluk, MIT, 19 Haziran 2026. Önizleme yaklaşımı faydalı. [Karantina betiği](https://github.com/crrristang726/windows-c-drive-cleanup-skill/blob/main/windows-c-drive-cleanup/scripts/Quarantine-OrphanMsp.ps1) isteğe bağlı olarak sahiplik ve izin değiştirip asıl dosyayı silebiliyor. Windows Installer kapsamımızla çelişiyor. Elendi. |
| [windows-cleanup](https://github.com/sjunepark/agent-scripts/blob/main/skills/windows-cleanup/SKILL.md) | Topluluk, 20 Aralık 2026. Kök lisansı doğrulanamadı. Canlı bilgisayar bakımı için hazırlanmış. Uygulama kodu ve güvenlik testleri için ek yararı sınırlı. |
| [win-dev-skills](https://github.com/microsoft/win-dev-skills) | Microsoft, MIT, 18 Aralık 2026. WinUI ve geçiş çalışmaları ağırlıklı. Sıfırdan WPF hedefinde kurulum gerekçesi yok. |
| [wpf-best-practices](https://github.com/jcurbelo/skills/blob/main/wpf-best-practices/SKILL.md) | Topluluk, 27 Şubat 2026. .NET 10 ve MVVM örnekleri uyumlu. Kök lisansı doğrulanamadı, örnek paketlerde açık sürüm aralıkları var. Dosya güvenliği kapsamı sınırlı. |

Yeni beceri kurulmadı, aday betikleri çalıştırılmadı. Kurulu writing-plans ve verification-before-completion kullanıldı. Güvenlik kuralları proje kapsamına yazıldı. Aynı denetim ileride farklı modüllerde tekrar ederse yalnızca test kanıtlarını inceleyen, silme yetkisi taşımayan yerel bir beceri değerlendirilebilir. Kurulum için ayrıca açık onay gerekir.

## Model ve token kullanımı

[Codex model rehberi](https://learn.chatgpt.com/docs/models) çok kaynaklı kararlar için yüksek düşünme düzeyini destekliyor. [Hız modları](https://learn.chatgpt.com/docs/agent-configuration/speed) aynı modelde üretim hızını değiştirir. Hızlı mod daha fazla kota veya kredi tüketebilir. Süre baskısı yokken öneri GPT-6.3 Astra, Yüksek, Standart ve tek ajan. Model ayarları değiştirilmedi.

RTK 1.2.1 ve Codex kancası mevcut. Kısa kapsam talimatları, hedefli arama, önce ilgili test ve sürüm öncesi tam test kullanılacak. `rtk gain -p` komut çıktılarındaki tahmini farkı gösterir. Tüm sohbet maliyetini ölçmez. Bu aşamada anlamlı bir tasarruf yüzdesi yok.
