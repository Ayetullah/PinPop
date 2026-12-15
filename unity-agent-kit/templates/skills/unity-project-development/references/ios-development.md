# Unity'de iOS öncelikli geliştirme

Proje profilindeki platform bölümünden mevcut build akışını, yönü, giriş yöntemini, desteklenen cihaz/OS tabanını ve varsa performans bütçelerini öğren. Kullanıcının açık platform seçimi ve hedef projenin kanıtlanmış sınırları önceliklidir. Bilinmeyen eşikleri ölçüm veya ayar uydurarak doldurma.

## Oynanış ve sunum

- Dokunma, drag ve çoklu giriş değişikliklerini mevcut input katmanından geçir. Desteklenen yönlerde safe area, dar ve uzun ekran oranları, HUD okunabilirliği ve gesture alanlarını kontrol et. iPad'i hedef listesinde varsa kapsa.
- Pause/resume, uygulamanın arka plana geçmesi ve geri dönmesi, bağlantı değişimi ve gerektiğinde terminasyon sonrası yeniden açılışı gerçek akış üzerinden test et. Kayıt ve SDK yaşam döngüsü hareketleri için hedefin mevcut sahipliğini ve geri yükleme sözleşmesini izle.
- Performans veya içerik değişikliğinde aynı cihaz, sahne ve koşullardaki önce/sonra verisini karşılaştır. Etkiye göre frame time, bellek, texture residency, draw call, shader/overdraw, yükleme veya ısınmayı ölç. Projede tanımlı hedef FPS, cihaz ve bellek bütçelerini kullan.
- Blender çıktısını Unity import'undan sonra değerlendir. Siluet ve pivotla beraber LOD, collider, materyal sayısı ve dokuların mobil import ayarlarını kontrol et. Platformun gerçek cihaz desteğine ve mevcut platform override'larına göre sıkıştırma seç.

## Build ve cihaz kanıtı

- İlgili görevde Unity sürümüyle uyumlu iOS Build Support, gerçek build profili veya proje ayarı, IL2CPP/AOT davranışı, native eklentiler ve build sonrası adımları kontrol et. Minimum iOS, bundle ID, orientation, signing, entitlements ve privacy manifest kararlarını hedefteki ayarlardan ve kullanılan SDK'lardan doğrula.
- EditMode/PlayMode ve simülatör kapsamını raporla. Touch, güvenli alan, native SDK, GPU ve bellek davranışı için ilgili gerçek iPhone/iPad çalıştırmasını ayrı kaydet. Cihaz, iOS sürümü, build türü, sahne ve ölçülen sonucu yaz.
- İmzalı build veya dağıtım istendiğinde projenin mevcut Xcode/CI/TestFlight akışını izle. Yayın anında [Apple'ın güncel gönderim koşullarını](https://developer.apple.com/news/upcoming-requirements/) ve [build yükleme yönergelerini](https://developer.apple.com/help/app-store-connect/manage-builds/upload-builds/) doğrula. Dağıtım ve harici yükleme kullanıcının verdiği kapsamı izler.
