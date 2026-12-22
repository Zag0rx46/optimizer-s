# Test alanı

- Birim testinde sahte dosya sistemi, saat, süreç ve hizmet kaynağı kullan. Gerçek kullanıcı klasörüne veya çalışan uygulamaya geri dönüş yapma.
- Windows bütünleşme testlerini yalnızca izole Windows ortamında, her koşuya özgü sentetik kökte çalıştır. İzolasyon kanıtı yoksa testi çalıştırma ve raporda açıkça belirt. Yazılabilir ana makine paylaşımı kullanma.
- Kapsam dışında bir kontrol dosyası bulundur. Önce ve sonra kimlik, içerik özeti ve izinleri karşılaştır. Temizlikte yalnız koşunun oluşturduğu doğrulanmış nesnelere dokun. Bağlantı hedeflerini takip etme.
- İptal, eksik izin, kısmi sonuç, çökme, eski onay ve hedef değişimi testleri olumlu akış kadar önemlidir. Dışarıda değişiklik veya sessiz veri kaybı varsa sürümü durdur.
- Kanıt olarak senaryo, sürüm, ölçüm, beklenen ve gerçekleşen sonucu yaz. Gerçek kullanıcı adı, dosya yolu ve süreç listesi ekleme.
