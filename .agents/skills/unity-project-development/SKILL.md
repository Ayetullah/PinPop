---
name: unity-project-development
description: "PinPop Unity projesinde oyun kodu, içerik, sahne/prefab, UI ve ilgili test değişikliklerini mevcut mimariye göre uygula. Yalnız doküman veya Git commit işi için gerekli değildir."
---

# Unity Project Development

Önce [AGENTS.md](../../../AGENTS.md) ve [proje profilini](references/project-profile.md) oku; ilgili mevcut kodla doğrula. Model/efor ve davranış QA'sı için AGENTS.md'deki [göreve göre model/efor ve kritik davranış profillerini](../../../AGENTS.md#etkiye-göre-model-ve-efor-seçimi) kullan; onay, rol ve dosya/Editor/Git sahipliği de orada tanımlıdır. Alt agent kendi kapsamını genişletmez. Salt analiz görevinde uygulama/test akışı başlatılmaz.

- iOS veya mobil sunum, içerik, performans ve build işlerinde profildeki platform kanıtlarını ve [iOS geliştirme rehberini](references/ios-development.md) kullan.
- Sürüm/paket/assembly bilgilerini hedef dosyalardan doğrula. Yeni davranışı mevcut sahip bileşene ekle; görev dışı mimari dönüşümü, DI veya paket kurulumunu ekleme.
- Yalnız atanan dosyalara yaz; staged/unstaged ve authored değerleri koru. Asset taşıma/ekleme/silme işlemini `.meta` ile birlikte yap, GUID veya serialized referans tahmin etme. Vendor ve üretilmiş çıktılar ancak ilgili görev gerektiriyorsa kapsamda olabilir.
- Editor/MCP, refresh, Play Mode ve test çalıştırmasında tek Editor sahibini ve doğru proje/instance'ı doğrula. Kullanılabilir harici Unity MCP skill'i varsa bu kullanımda oku; yokluğunu paket yükleme yetkisi sayma. Açık projeyi ikinci Unity süreciyle açma, kaydedilmemiş Editor değişikliklerini ezme.
- Sahne/prefab/authoring araçlarını genel onarım diye yeniden üretme. Görsel görevde varsa referans görüntüyü, beklenen farkı ve hedef sahne/araç ile çözünürlüğü devir bağlamına ekle. Gerçek UI/world değişikliğinde aynı koşullardaki sonucu karşılaştır; input ve lifecycle etkisini koddan ayrıca incele. Compile görsel doğrulama değildir.
- Kayıt/ekonomi/zamanlama/lifecycle varsa profildeki gerçek invariantları ve recovery yollarını değerlendir. Yalnız kullanılan teknolojiye ait kuralları uygula; bulunmayan DI, katman, ağ veya offline sistemi varsayma.
- Göreve uygun mevcut davranış testini/görsel kontrolü kullan. Hata düzeltmesinde gerekli anlamlı regresyonu ekle; beklentiyi sırf geçsin diye gevşetme. Değişmeyen snapshot için geçerli kanıtı tekrar kullan, gerekçesiz tüm suite/build tekrarına gitme.
- Sahne doğrulaması ve kabul ekran görüntülerinde proje profilindeki kabul sahnesini/akışını ve varsa AGENTS.md'deki hedef kuralını uygula; alternatif sahne veya preview akışını kabul hedefi yerine varsayma.
- Suite/XML/Console sonucunu incele; başlatılan iş başarı kanıtı değildir. Test altyapısı veya Editor erişimi yoksa statik kontrolü yap, çalıştırılamayan doğrulamayı açıkça belirt. Test/framework/paket kurulumu ayrı istek gerektirir.
- Sonuçta değişikliği, doğrulanan snapshot/koşulları ve kalan sınırlamayı bildir. Commit isteği varsa AGENTS.md'deki ayrı atomik commit yöntemini kullan; kendiliğinden stage veya commit yapma.
