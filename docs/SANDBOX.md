# 1.0.0 RC 1 · İzole doğrulama

Yeni ağsız Sandbox’ta doğrulanmış .wsb ve SDK 10.0.405 girdisi kullanıldı. P, R ve S sürücüleri yalnız konukta üretilmiş sırasıyla 512, 64 ve 64 MB geçici NTFS diskleridir. Konuğa gönderilen ZIP’ler ve MSI yalnız okunur. Her koşu ayrı standart profil ve ayrı dizin kullanır. Önceki 0.5 talimatları yalnız kendi sürümü için geçerlidir.

- Test arşivi artifacts/OptimizerS-1.0.0-rc.1-guest-tests.zip · SHA-256 8B75EBB25873B01C24D685455AB391F1718CD71FCC0041BE910917AF9504CF47. Dağıtım paketinin parçası değildir. Yalnız izole konukta dotnet vstest ile çalıştırılır. TRX 37 toplam, 37 benzersiz, 37 geçti.
- GuestWorker profile 205 döndü. MaintenanceProof sıfır dolgusu ile anlamlı içerik, değişiklik ve alternatif akışı ayırdı. Kalıcı silmede kimlik değişimi ve onaysız istek reddedildi. Tek seçili sentetik öğe kaldırıldı. Eş içerikli iki kayıt bulundu. Kontrol öğesinin kimliği, SHA-256 özeti ve izinleri korundu.
- profile-ui 206 döndü. Gerçek bağımsız pakette UI Automation ile uygun 1 MB Temp kalıntısı silindi. İçerikli örnek ve kişisel kontrol korundu. Onaylı taşıma, normal çıkış, yeniden açma ve geri yükleme tamamlandı.
- Ek UI test arşivi artifacts/OptimizerS-1.0.0-rc.1-ui-tests.zip · SHA-256 A31C4813E789E676930ACB8A55E790ED833DE72D5BC3F0DA914F16342D54C43A. profile-delete aynı teslim paketiyle 207 döndü. Test önce tam yol uyarısını ve Hayır yanıtı sonrası kimlik, içerik ve izinleri doğruladı. Yeniden seçim ve onay sonrası tek dosya kaldırıldı. İlk test denemelerinde otomasyon pencereyi ve onay kutusu türünü yanlış belirledi. Yeni test işçisinde profile-ui tekrar 206 döndü.
- Eski taşınabilir 0.5.0 uygulama motoru ile saklama ve yeni sürüm motoru ile geri alma testi 208 döndü. Kayıt uyumluluğu doğrulandı. MSI yükseltme yolu sınanmadı. Son kontrolde OptimizerS ve WindowFixture süreç sayısı sıfırdı. Bu çalışmanın Sandbox oturumu kapatıldı.
- MSI aynı profil altında kuruldu. Kurulan dosyalar ZIP ile karşılaştırıldı. Kurulu motor ile profile-in 61, kaldırma sonrasında profile-out 62, toplam senaryo 200 döndü. Kısayol ve kurulum dizini kaldırıldı. Kurtarma kaydı ve kapsam dışı kontrol doğrulandı.
- İlk sanal disk hazırlığı ve kullanıcı başlatma denemeleri başarısız oldu. Yeni boş diski doğrudan görüntü adıyla doğrulama ve kısa konuk test başlatıcısı kullanıldı. C diskinden bütün izinleri kopyalanan yapay profilde taşıma sonrası izin farkı çıktı. Yeni boş profilde ana dizin izni korunup alt öğeler hedefte kalıtımla oluşturulunca aynı karşılaştırma geçti. İlk senaryo açık tutuluyor.
- Ana bilgisayarda kurulum, kaldırma ve hizmet müdahalesi yok. Güç kesintisi ve üçüncü taraf eşitleme yazılımları denenmedi.

# Windows Sandbox ve Optimizer S 0.5 güvenlik testleri

22 Aralık 2026 · Windows 11 Pro x64 · .NET SDK 10.0.405 · Release

**0.5.0 test paketinde 36/36 geçti.** TRX toplamı, yürütülen, geçen ve benzersiz ad sayısı 36. Hata, atlama ve yarıda kesilme yok. Profil, arayüz ve MSI kontrolleri bu sayıya dahil değil.

## 0.5.0 · Standart Windows profili

Konuk ağsız, paylaşım yalnız okunur. [Windows profil oluşturma API’si](https://learn.microsoft.com/en-us/windows/win32/api/userenv/nf-userenv-createprofile) ile yalnız yeni konuk kullanıcılarına boş profiller hazırlandı. Varsayılan konuk diski eşitlemeyi doğrulamadığından ayrı bir 512 MB sanal NTFS diski kullanıldı. Yalnız yeni konuk hesaplarının profil konumu bu diske ayarlandı. Ana bilgisayardaki hesaplara, Windows ayarlarına ve kişisel verilere dokunulmadı.

- **Üretim koduyla kontrol** — `KnownProfileProof` önce oturum, hesap, NTFS etiketi, boş İndirilenler ve izole test koşullarını doğrular. Konukta test için ayrı bir Cloud Files kökü kaydedildi. Gerçek `Machine` ile Windows’un bildirdiği İndirilenler klasöründeki sentetik dosya seçildi, taşındı, oturum yeniden açıldı ve dosya geri alındı. Onaydan sonra kaynak eşitleme köküne döndürüldüğünde işlem engellendi. `profile` çıkış kodu 205.
- **ZIP’ten uygulama denemesi** — `PackagedRecovery` yalnız başlattığı uygulamanın pencerelerini kullanır. Seçim, önizleme, klasör hazırlama, yerel olduğunu onaylama ve taşıma geçildi. Uygulama kapatıldı. Yeni süreçte saklanan tek dosya seçilip geri alındı. Başlangıçtaki dosya kimliği, SHA-256, izinler ve kapsam dışı dosya karşılaştırıldı. İki süreç de normal kapandı. `profile-ui` çıkış kodu 206.
- **Kaldırma testi** — Test için oluşturulan kullanıcı başına MSI paketinde uygulama, kurtarma alanı ve İndirilenler aynı sanal NTFS diskinde. Kurulu DLL’lerin doğrulanmış kopyalarıyla `profile-in` 4.096 baytlık deneme dosyasını taşıdı (61). MSI kaldırıldı ve uygulama dizininin kalmadığı doğrulandı. Ayrı işçide `profile-out` geri aldı (62). İçerik özeti, kimlik, izinler ve kontrol dosyası eşleşti. Kurulum ve kaldırma kodları 0. ZIP kullanıcıya sunulan sürümdür. Bu test gerçek kullanıcıya MSI kurmadı.
- **Ek beş test** — Kimlik dosyası açıkken değişiklik girişimi, hedef çakışması ve bozuk kaydın ayrılması, son kayıt eksik veya değişmişken taşıma, kayıt zincirine eşzamanlı yazma ve hedefin sonradan eşitlemeye alınması. Üretim bağdaştırıcısı [Windows paylaşım seçenekleri](https://learn.microsoft.com/en-us/windows/win32/api/fileapi/nf-fileapi-createfilew) ile kayıtların yazılmasını ve yeniden adlandırılmasını kritik aralıkta engeller.
- **Tekrar koşumu** — 36 testlik grup varsayılan olumsuz profil kontrolü ile R ve S deneme birimlerini kullanır. Ayrı profilli denemeler için yalnız konukta boş bir P birimi, `OSProfile05` etiketi, her denemede yeni `OsProof05` önekli standart hesap ve bu birimde yeni profil gerekir. Test işçisine yol iletilmez. Önkoşul yoksa gerçek profil kullanılmaz. Harici eşitleme hesabı bağlanmadı.

## 0.4.0 · Taşıma ve kaldırma sınaması

- Üretim kodu ile konuk testleri aynı NTFS ve günlük bileşenlerini kullanıyor. Yalnızca test derlemesindeki `SampleVault` özel etiketli sanal diskte sentetik profil seçer. Masaüstü uygulaması Known Folder API ve geçerli kullanıcı profilinden ayrılmaz. Ortam değişkeni ile korumaları atlama yok.
- Dört yeni sınama özel klasörün açılışını, sahiplenilmeyen etiketsiz dizini, onay/kimlik ve geri alma zincirini, doğrulanamayan profil diskini kapsıyor. Konuğun profil biriminde Cloud Files sorgusu `0x80070001` döndürdü. Bu durumda hiçbir kurtarma klasörü oluşturulmadı. Olumlu yol yalnız ayrı bir NTFS diskinde sınandı.
- Kaldırma, 31 testten ayrı bir kabul denemesi. Ağsız konukta yeni bir standart kullanıcı ve yalnız bu koşuya ait kullanıcı başına Windows Installer paketi kullanıldı. Kaynak olarak taşınabilir ZIP’in 257 dosyası alındı. Özel eylem veya genel silme kuralı yoktu. Kurulu dosyaların tümü kaynakla eşleşti.
- `GuestWorker package-in` benzersiz bir koşu kimliği ile kurulan Core ve Windows DLL’lerinin bağımsız kopyalarını kullanarak 2.048 baytlık sentetik dosyayı taşıdı. Çıkış kodu 61. Test MSI’ı kaldırıldı. Kurulum klasörü kalmadı. İki Installer işleminde de dönüş kodu 0. Yeni süreçte aynı koşunun `package-out` komutu kurtarma kaydını buldu ve dosyayı geri aldı. Çıkış kodu 62. Kimlik, SHA-256 ve izinler hem saklama hem geri alma sonrasında, kapsam dışı kontrol dosyası da kaldırma sonrasında doğrulandı. Uygulama ve veri farklı konuk birimlerindeydi. Taşıma iki klasör arasında aynı veri biriminde gerçekleşti.
- Bu MSI yalnızca deneme için üretildi. Kullanıcıya verilen paket taşınabilir ZIP. Testin ön çalışmasında COM çağrısı, Türkçe dosya adı denetimi ve açık MSI tanıtıcısı hataları giderildi. Ana makineye MSI kurulmadı.

## 0.3.0 kapsamı

- Standart konuk kullanıcısıyla sentetik kilitli dosyanın işlem adı [Windows Restart Manager](https://learn.microsoft.com/en-us/windows/win32/api/restartmanager/nf-restartmanager-rmgetlist) üzerinden sorgulandı. Kilit açıldıktan sonra, yanlış kimlikle ve kök dışı adla sonuç dönmedi. İptal sınandı. Masaüstü paketinde kapatma ve yeniden başlatma çağrıları yasak.
- Başlangıçta geçersiz birim yolları, üst dizin geçişi, aygıt adı, alternatif veri akışı ve yön değiştirme karakterleri reddedildi. İlk denemede geçersiz yolların kabulü görüldü. Ayrıştırıcı sıkılaştırıldı. İmza için açılan dosyada eşzamanlı yazıcıyla çakışma iki yönde de sınandı. Test dosyası ve kontrol öğesinin kimlik, özet ve izinleri değişmedi.
- TRX sayımları toplam 27, yürütülen 27, geçen 27, benzersiz ad 27. Ağ ve yazılabilir paylaşım kapalı. SDK ve arşivler yalnızca salt okunur paylaşıldı. Önceki kalıcılık denemeleri kendi sürümlerine aittir.

## Ortam ve sınırlar

- [Windows Sandbox](https://learn.microsoft.com/en-us/windows/security/application-security/application-isolation/windows-sandbox/windows-sandbox-install) için yalnızca `Containers-DisposableClientVM` ve zorunlu bağımlılıklar etkinleştirildi. DISM 3010 döndürdü. Kullanıcı yeniden başlattıktan sonra özellik etkin, CBS yeniden başlatma beklemiyor. Tam Hyper-V rolü ayrıca açılmadı.
- [Kısıtlı ayarlar](WindowsSandbox.wsb.example) ile ağ, pano, vGPU, mikrofon, kamera ve yazıcı yönlendirmesi kapatıldı. [Microsoft yapılandırma belgesindeki](https://learn.microsoft.com/en-us/windows/security/application-security/application-isolation/windows-sandbox/windows-sandbox-configure-using-wsb-file) salt okunur eşleme kullanıldı. Ana makinede yazılabilir paylaşım yok. İlk oturumda düzeltme paketleri ayrı salt okunur klasörlerden alındı. 0.3 oturumunda ek doğrulama arşivleri de salt okunur eşlendi.
- Varsayılan konuk oturumu yönetici yetkili çıktı. [Sandbox CLI](https://learn.microsoft.com/en-us/windows/security/application-security/application-isolation/windows-sandbox/windows-sandbox-cli) üzerinden yalnız konukta geçici standart kullanıcı oluşturuldu. Yerel profil yüklenerek çalıştırılan test işleminde kullanıcı, yönetici grubuna üye olmama, sanal makine modeli, ağ, ağ sürücüleri, masaüstü oturumu, NTFS ve yerel Temp doğrulandı. Ana Windows hesabı değiştirilmedi.
- Yalnızca konukta üretilen öğeler kullanıldı. Gerçek İndirilenler'e yazılmadı. Her kurtarma alanında kapsam dışı kontrol dosyasının kimliği, SHA-256 özeti ve güvenlik tanımlayıcısı karşılaştırıldı. Ham günlükler dışarı alınmadı.

## 0.2.1 kurtarma incelemesi

Üç birim testi, hazırlık veya geri alma kaydı kaybolduğunda ya da değiştiğinde işlemin sürebildiğini ve son kayıt eksikken başarı bildirilebildiğini gösterdi. Motor artık yazdığı kaydı hareketten önce ve başarı bildirmeden önce tekrar doğruluyor. Dosyayı taşıdıktan sonra kayıt kaybolursa tekrar denemiyor.

Konukta yinelenen JSON alanı içeren bir kayıt geçerli sayıldı. Katı okuyucu artık yinelenen ve tanınmayan alanları reddediyor. Yeniden açılan kurtarma alanında günlük ve saklanan dosyaların kimlikleri gruplandırılıyor. Eşleşmeyen öğeler incelemeye ayrılıyor, tanınmayan girişler sayılıyor. Katalog taraması taşıma veya geri yükleme başlatmıyor. Deneme alanının kimliği hâlâ konuk işçisine veriliyor. Gerçek kullanıcı profiline otomatik keşif veya yazma eklenmedi.

## Hatalar ve doğrulama

Önceki 9 testlik paketin ilk koşusunda altı test geçti, üç kurtarma testi başarısız oldu. Doğrulanmış üst dizin tanıtıcısına göre yeniden adlandırma denemesinde `SetFileInformationByHandle` hata 87 döndürdü. Yalnızca konuk prototipinde [NtSetInformationFile](https://learn.microsoft.com/en-us/windows-hardware/drivers/ddi/ntifs/nf-ntifs-ntsetinformationfile) ile [FileRenameInformation](https://learn.microsoft.com/en-us/windows-hardware/drivers/ddi/ntifs/ns-ntifs-_file_rename_information) kullanıldı. Kaynak tanıtıcısı, hedef klasör kimliği, göreli tek dosya adı ve üzerine yazma yasağı korunuyor. Başarısızlıkta kopyalama veya silme yapılmıyor.

Ek testte yalnızca öznitelik erişimiyle açılan dizinin adı değiştirilebildi. Dizin zincirini işlem sırasında açık tutan tanıtıcılara `FILE_LIST_DIRECTORY` erişimi eklendi. Silme paylaşımı kapalı. Kaynak ve kurtarma dizinlerinin adını değiştirme denemeleri artık reddediliyor. Doğrudan yerel taşıma çağrısı içeren deneme DLL'i de paket denetiminden geçemedi.

| 0.3.0 ile sınanan alan | Sonuç |
| --- | --- |
| NTFS taşıma, geri alma, izinler, dosya kimliği, değişmiş ve kilitli kaynak, çakışan hedef, bozuk kayıt, eski ve genişletilmiş seçim, iptal, tekrar kullanım, sabit bağlantı üst dizin koruması, yinelenen alan ve kurtarma listesi | 12/12 |
| Dosya tarama, bilinen klasörler, 10.000 dosyada ilk sonuç ve iptal, süreç kimliği, tek deneme penceresi, salt okunur hizmet bilgisi, kilit sorgusu, başlangıç yolları ve imza tanıtıcısı | 8/8 |
| NTFS diskinde alan yetersizliği, junction, iki Cloud Files senaryosu | 4/4 |
| Kayıt sırasında işlem sonlanması ve bağımsız işlemle kurtarma | 2/2 |
| Onay sırasında ikinci pencere açılması | 1/1 |

Dört kayıt aşamasının her birinde yazma öncesi ve kalıcı yazma sonrası hata üretildi. Sekiz durumda da yeniden açılan kayıt denetlendi. Tek sağlam kopya korundu ve belirsiz durumda otomatik geri alma yapılmadı. Bunlar kontrollü hata denemeleridir.

## Ek güvenlik senaryoları

- **Düşük alan.** 64 MB'lık ayrı bir sanal NTFS diskinde kullanılabilir alan 1 MB altına indirildi. Ayrı bir büyütme isteği Windows'un disk dolu hatasını verdi. İlk prototip küçük kayıt hâlâ sığabildiği için taşımaya başladı. Konuk prototipi artık taşıma ve geri alma öncesinde 1 MiB boşluk arıyor. Bu bir test eşiği. Son durum kaydını yazmayı engellemiyor ve sonraki yazımların başarılı olacağını garanti etmiyor.
- **Eşitleme.** Ana bilgisayarda hesap veya bulut hizmeti kullanılmadı. Konuk profil diski kayıt girişimini hata 87 ile reddedince ayrı bir NTFS biriminde [CfRegisterSyncRoot](https://learn.microsoft.com/en-us/windows/win32/api/cfapi/nf-cfapi-cfregistersyncroot) ile yerel deneme kökleri oluşturuldu. İlk prototip, onaydan sonra eşitlemeye alınan kökte dosyayı taşıdı. Düzeltme sonrasında kaynak ve hedef için [CfGetSyncRootInfoByPath](https://learn.microsoft.com/en-us/windows/win32/api/cfapi/nf-cfapi-cfgetsyncrootinfobypath) ile yalnızca `ERROR_CLOUD_FILE_NOT_UNDER_SYNC_ROOT` sonucu kabul ediliyor. Filtre kullanılamazsa işlem duruyor. Birim başına ayrı bir boş deneme köküyle filtre hazırlandı. Klasör bağlantısı (junction) üzerinden ulaşılan yol da reddedildi, dış kontrol dosyası değişmedi.
- **Süreç kesintisi.** Deneme işlemi yeniden adlandırmadan hemen sonra, son kaydı yazmadan önce kendisi çıktı. Ayrı işlem tek sağlam kopyayı doğruladı ve otomatik geri almayı reddetti. Tamamlanmış kayıtta ikinci işlem onaylı geri almayı başardı. Test işçisi doğrudan dosya yolu kabul etmiyor.
- **Pencere seçimi.** Onay sırasında deneme uygulaması ikinci pencere açınca kapatma isteği gönderilmedi. Yanlış pencere kimliği reddedildi. Gerçek kullanıcı uygulaması denenmedi.
- **Ayrı başlangıç ve kalıcılık denemesi.** Sistem genelinde .NET Desktop bulunmayan konukta kendine yeterli Release önizlemesi normal kullanıcıyla açıldı ve normal pencere kapatma isteğiyle çıktı. Aynı konuktaki test işçisi kayıtlı bir dosya hazırladı. Taşınabilir uygulama klasörü yeniden adlandırıldı. Test diski güvenle ayrıldı. Yalnızca [Sandbox içinden yeniden başlatma](https://learn.microsoft.com/en-us/windows/security/application-security/application-isolation/windows-sandbox/) yapıldı. Önyükleme zamanının değişimi doğrulandı ve aynı disk tekrar bağlandı. Aynı kullanıcıyla yeni işçi dosya kimliğini, SHA-256 özetini, izinleri ve dış kontrolü doğrulayarak geri aldı. Gerçek kaldırıcı ve ani güç kaybı denenmedi.

## Yeniden çalıştırma

1. Yeni test paketi `artifacts/OptimizerS-0.5.0-guest-tests.zip`. SHA-256 değeri `B425C2F106EC478D663306BE86BB7F89556ADDB808292F44417E6C28058AAD4F`. Doğrulanmış .NET 10.0.405 x64 SDK arşivi ve bu ZIP'i boş bir giriş klasörüne kopyala. Eski test arşivleri bu sürümle eşdeğer değil.
2. [Kısıtlı yapılandırma örneğini](WindowsSandbox.wsb.example) temel al. Yalnız bu giriş klasörünü salt okunur eşle. Ölçüm sırasında gerekiyorsa önizleme arşivini ayrı salt okunur klasörden al. Kişisel klasör, depo, yazılabilir paylaşım, bağlantı ve otomatik komut kullanma.
3. **Yalnızca atılabilir konukta** iki yeni, 64 MB kapasiteli sanal sabit disk hazırla. İlki R sürücüsünde NTFS ve `OSLab64` etiketli, ikincisi S sürücüsünde NTFS ve `OSLab64S` etiketli olmalı. Bu harfler doluysa dur. Mevcut birimi biçimlendirme, yeniden etiketleme veya test için kullanma. Düşük alan testi yalnız ikinci diske veri ayırır. Her tam koşuda boş diskler kullan.
4. Arşivleri konukta yeni dizinlere aç. Standart kullanıcının yüklenmiş profilini ve ağsız masaüstü oturumunu doğrula. Konuk işleminde `DOTNET_ROOT` ve `PATH` değişkenlerini açılan SDK'ya yönlendir. Yeni yerel sonuç dizininde aşağıdaki komutu çalıştır. `$tests` açılan test dizinidir.

```powershell
$env:DOTNET_CLI_TELEMETRY_OPTOUT = '1'
$env:DOTNET_GENERATE_ASPNET_CERTIFICATE = 'false'
$env:OPTIMIZERS_TEST_VM = 'offline-disposable'
dotnet vstest "$tests\OptimizerS.WindowsTests.dll" "--TestAdapterPath:$tests" "--ResultsDirectory:$PWD" '--Logger:trx;LogFileName=run.trx'
```

5. Çıkış kodunu ve TRX sonuçlarını birlikte doğrula. 36 farklı test yürütülüp geçmeli. Atlama, hata veya yarıda kesilme kabul edilmez. Yalnızca sonucu kaydet, geçici oturumu kapat. Normal yeniden başlatma ve paket açılışı bu otomatik gruptan ayrı sınanır.

## Ayrı ölçüm

Çevrimdışı konukta doğrulanmış önizleme arşivini test dizininin altındaki `Preview` klasörüne aç. Aynı standart kullanıcı ve izole ortam koşullarında, başka Optimizer S süreci yokken `dotnet "$tests\OptimizerS.WindowsTests.dll" measure` komutunu yeni bir sonuç klasöründe çalıştır. İşçi yalnız başlattığı aday pencerelerini kullanır. 60 başarıyı, 61 eşik aşımını gösterir. Diğer kodlar ölçüm veya ortam sorunu olarak incelenir. `measurement.json` yalnızca toplu sayılar içerir. İşçi sistemdeki hizmetleri başlatmaz, durdurmaz ve başlangıç ayarlarına yazmaz.

## Açık güvenlik koşulları

Kullanıcı kararıyla ani güç kaybı testi açık bırakıldı. Ana sistemin sanallaştırma ayarları değiştirilmedi. MSI ile kaldırma sonrası koruma testi geçti. Desteklenen izole Windows profilinde olumlu uçtan uca taşıma geçti. Gerçek bulut sağlayıcıları ve üçüncü taraf pencere sınıflarının güvenli tanınması açık. [Ölçümler ve açık kontroller](OLCUMLER.md).
