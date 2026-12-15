# PinPop — Proje Profili

Bu dosya kurulumun bulduğu proje gerçeklerini toplar. Ortak agent politikası AGENTS.md'dedir. Kod, test ve sürüm dosyaları bu profilin önündedir; proje değiştiğinde ilgili bilgiyi güncelle.

## Proje haritası ve kanıt

- Editor sürümü 6000.3.24f1. `ProjectSettings/ProjectVersion.txt` sürümün kaynağıdır.
- `ProjectSettings/EditorBuildSettings.asset` içinde etkin giriş sahnesi `Assets/Scenes/PinPop.unity`. Kabul akışı açılış → ana menü → bölüm → sonuç; mağaza, harita ve yardımcı pencereleri de aynı giriş üzerinden ulaşılabilir.
- `PinPopGame` çalışma zamanındaki oyun oturumunu ve Unity bağlarını toplar. `BowlingInput`, `BowlingBall`, `PinTarget` ve `PinPopHUD` girdi, fizik ve sunum sorumluluklarının başlangıç noktalarıdır.
- `Packages/manifest.json` uGUI ve proje içindeki `com.google.ads.mobile` paketini içerir. `CrispUI`, `HtmlReferenceHUD` ve `AdventureHUD` Canvas tabanlı çalışma zamanı arayüzünü kurar. `Design/` altındaki HTML dosyaları önizlemedir.
- `Assets/Editor/IOSDeviceBuild.cs`, `Tools/ios_device_test.py` ve `Documentation/IOS_DEVICE_TESTING.md` iOS dışa aktarım ve fiziksel cihaz sürecini tanımlar.

## Platform ve cihaz profili

- iOS öncelikli. `IOSDeviceBuild.Configure` fiziksel cihaz hedefi için IL2CPP, ARM64, Metal, iOS 15.0 tabanı ve otomatik imzalamayı ayarlar. Yön ve giriş yapılandırması `ProjectSettings/ProjectSettings.asset` içindedir. Dokunma davranışı `BowlingInput` üzerinden doğrulanır.
- Test referansı İo adlı iPhone 13. Cihaz erişimini kurulum bağlantısına göre yeniden kontrol et. Cihaz paketi `com.pinpop.colorbowling`; mevcut kurulumda üzerine güncelleme, kayıt devamlılığını korur.
- Release test paketi için `IOSDeviceBuild.ExportReleaseCandidate`. Xcode imza, yükleme ve başlatma sonuçlarını ayrı doğrula. AdMob test yapılandırması resmî yayın kimlikleri verilene kadar kullanılıyor.

[iOS geliştirme rehberi](ios-development.md), ilgili görevlerde mobil sunum, cihaz performansı ve build doğrulamasını ayrıntılandırır.

## Mevcut mimari ve davranış sınırları

- `GamePorts.cs` oyun ve sunum arasındaki sözleşmelerin, `AdventureLessonSequence.cs` ise Unity bağımsız sıralama kurallarının örnekleridir.
- `PinPopEconomy`, `PinPopAdventure` ve `PinPopMatchTray` mevcut kayıt, ekonomi ve tepsi sınırlarını taşır. Mevcut PlayerPrefs anahtarları ve JSON alanları uyumluluk sınırıdır. Yeni değişikliklerde saf kuralı Unity katmanından ayır.
- `LevelTravel` ve `BowlingTransition` bölüm geçişlerini; `AdventureHUD` ve `LessonDemo` bilgilendirme akışının sunumunu yönetir. Girdi kilitlerini ve sahne referanslarını ilgili akışın tamamında koru.

## İsteğe bağlı özellikler

- Etkin: uGUI ile çalışma zamanı HUD ve popupları, AdMob test reklamları (`AdMobRewardedProvider.cs`, `Assets/Resources/AdMobConfig.json`).
- İncelenen proje kodunda özel EditorWindow/Inspector/PropertyDrawer ile IMGUI kullanımı tespit edilmedi. `com.unity.modules.imgui` paket kaydı kullanımı tek başına göstermiyor. `Assets/Editor/` altında menü komutları ve importer’lar var.
- DI container, Addressables, ağ oyunu ve özel runtime assembly sınırı için incelenen manifest ve kodda etkin kullanım kanıtı yok. CI ayrıntıları bu kurulumda doğrulanmadı.

## Göreve uygun doğrulama

- `CrispUIReviewBuild.Export` macOS doğrulama derlemesini oluşturur. `PinPopSelfTest` içinde `-collision-test`, `-economy-test`, `-adventure-test` ve `-transition-test` komutları ilgili davranışa göre seçilebilir. Çıktılar için `PINPOP_QA_DIR` kullanılır.
- HUD ve mobil güvenli alan için ana sahne üzerinden `CrispUIReview`, `PopupSafeAreaReview` veya `DevicePolishReview` araçlarının mevcut seçeneklerini kontrol et. Derleme sonucu görsel doğrulamanın yerine geçmez.
- iOS için mevcut dışa aktarma yöntemi, imzalı Xcode derlemesi ve hedef cihazda kurulum/başlatma adımlarını birlikte doğrula.

Kurulum sırasında Unity derlemesi, EditMode/PlayMode veya cihaz testi çalıştırılmadı. Kurulumun dosya/biçim kontrolleri oyun davranışının test edildiği anlamına gelmez.
