# PinPop oyuncu profili testi

Test, Unity geliştirme derlemesinde güncel açılış, ana menü, atış fiziği ve bölüm sonuçları üzerinden çalışır. Her profil temiz kampanya durumuyla başlar ve tamamlanan 40 bölümün ardından haritaya dönüşü kontrol eder. Bir profil ilerleyemezse ulaştığı bölüm kaydedilir ve sıradaki profil başlar.

| Profil | Değişken ve bakılacak noktalar |
| --- | --- |
| İlk kez oynayan | Daha az nişan konumu dener ve daha düşük güç kullanır. İlk öğretici, çıkış ve öğreticiden ilk atışa geçiş incelenir. |
| Gündelik oyuncu | Orta güç ve daha az yanal hareket. Açılış beklemeleri, nişan ve sıra geri bildirimi incelenir. |
| Hassas nişancı | Daha fazla başlangıç konumu dener. İşaretlenen duba, gerçek ilk temas ve masadan düşme karşılaştırılır. |
| Hızlı oyuncu | Daha az yanal hareketle hızlı çözüme yönelir. Bekleyen top, swap kuyruğu ve geçiş kilitleri incelenir. |
| Tasarrufçu | Stoktaki yardımcıları kullanır ve coin ile yeni yardımcı veya swap almaz. Hamle ve coin ekonomisi incelenir. |
| Yardımcısız oyuncu | Bölümlerde yardımcı kullanmaz. Hamle bütçesi, tepsi taşması ve ilerleme eşiği incelenir. |
| Dar ekran oyuncusu | 320 px genişlikte çalışır. Butonlar, dokunma alanları, metin ve güvenli alan incelenir. |
| Harekete duyarlı oyuncu | Geliştirme sürümünün azaltılmış hareket seçeneğini kullanır. Kısa ya da durağan geri bildirimlerin anlaşılabilirliği incelenir. |

## Çalıştırma

Unity Editor ile `CrispUIReviewBuild.Export` metodunu çalıştır. Ardından proje kökünden şu komutu kullan.

```sh
python3 Tools/playtest_audit.py /tmp/PinPopPolishReview.app/Contents/MacOS/PinPop Builds/Playtest-01
```

Komut sırayla sekiz tam kampanya denemesi ve bir arayüz kontrolü çalıştırır. Yeni bir çıktı klasörü kullan. `--chapters 1` kısa pilot çalıştırır. `--profile newcomer --profile small-screen` seçilen profillerle sınırlar. Çalıştırırken PinPop’u başka bir süreçte açık tutma. Unity testinin mevcut kayıt yedekleme ve geri yükleme akışı normal çıkışta çalışır.

## Raporu inceleme

- `report.md` profil başına erişilen bölümü, atış sayısını, otomatik sorunları ve görsel kanıtları gösterir.
- `chapter-metrics.tsv` bölüm sonucunu, deneme ve atış sayısını, duba düşürülmeyen atışları, bölüm giriş süresini ve kalan hamleyi kaydeder. Oynama süresi hızlandırılmış test ortamına aittir.
- `audit-*.png` ana menü, tahta, hareketli geçiş, öğretici, hedef alma ve sonuçtan alınan kareleri gösterir. Arayüz denetimi ayrıca mağaza, ayarlar, yardımcılar ve haritadan örnekler kaydeder.
- Her görsel bulguyu profil, ekran oranı, bölüm, tetikleyen hareket, gözlenen davranış, beklenen davranış ve bir düzeltme önerisiyle kaydet. Örneğin animasyon akıcılığını değerlendirirken tek kareye ek olarak birkaç saniyelik video ya da kare süreleri gerekir.
- Önce ilerlemeyi engelleyen hataları, sonra yanlış dokunma veya atışa yol açan sorunları, ardından tipografi, kontrast ve görsel cila işlerini ele al. Birden fazla profil aynı hatayı gösterdiğinde tek bulgu altında kanıtları birleştir.

Profiller tekrar üretilebilir simülasyonlardır. Oyuncunun neyi fark ettiği, açıklamayı anlayıp anlamadığı ve dokunma hissi gibi gözlemler için gerçek oyuncu oturumu gerekir. Fiziksel iPhone performansı aynı cihaz üzerinde ayrıca ölçülür.
