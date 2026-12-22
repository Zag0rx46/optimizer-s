# Uygulama kodu

Kök kurallarına ek olarak [ürün sözleşmesini](../docs/URUN.md) uygula.

- Arayüz karar kurallarını atlayamaz. Salt okunur envanter ile değişiklik yapan kodu ayrı tut. Tarama sonucu tek başına yetki vermez.
- Dosya kapsamını izinli kök ve dosya kimliğiyle sınırla. Üst dizinler dahil bağlantı, bulut, ağ, kilit, değişim ve erişim belirsizliğinde atla. Yol önekine, uzantıya, yaşa veya yalnızca ada güvenme. Klasörleri topluca taşıma.
- Kritik kontroller ile işlem arasında hedef değişebiliyorsa özelliği kapalı tut. Silme yalnızca doğrulanmış düşük riskli kalıntıda kapsam izniyle veya hassas eylemde ayrı ve güncel onayla yapılabilir. Geri dönüşüm başarısızlığında silmeye, yetki değiştirmeye veya kopyalayıp aslı silmeye geri dönüş yok.
- Uygulama kapatma isteği tek doğrulanmış kullanıcı penceresine gider. PID tek başına kimlik değildir. Hizmetleri yalnızca sorgula. Bellek boşaltma çağrısı kullanma.
- Çevrimdışı ve normal kullanıcı yetkisiyle çalış. Dosya içeriğini, yolları ve komut satırlarını günlüğe yazma. UI iş parçacığında tarama yapma. Kapanışta işçi ve zamanlayıcı bırakma.
