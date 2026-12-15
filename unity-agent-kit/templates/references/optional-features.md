# Unity projesine göre seçilecek yönergeler

Bu referans kurulum sırasında kullanılır. İlgisiz bölümü hedef yönergelere taşımayın. Kullanıcının açık tercihleri ve hedefin mevcut politikası esas alınır; bilinmeyen kullanım yok sayılmak yerine belirsiz olarak raporlanır.

| Özellik | Kullanım kanıtı | Profile aktarılacak davranış |
| --- | --- | --- |
| DI | Paket ve gerçek registration/injection/composition çağrıları | Bulunan framework'ün gerçek lifetime/disposal kuralları, kayıt ve scope sahipliği. DI yoksa constructor injection/container/static locator yasağı dayatılmaz. |
| Katmanlar | `.asmdef` referansları, `noEngineReferences`, mevcut çağrı yönü | Yalnız bulunan katmanlar ve komut sınırları. Her projeye Domain/Application/Runtime ayrımı kurulmaz. |
| Kayıt | Serialize/restore/repository çağrıları, schema ve testler | Mevcut dosya/ID/schema, migration ve recovery yolları; ilerleme kaybı ve tekrar ödül riskleri. Schema, süre veya ürün kuralı icat edilmez. |
| Ekonomi/offline | Hesap/ödül/saat çağrıları ve test beklentileri | Gerçek invariantlar ve ilgili regresyonlar; satır sayısından bağımsız kritik risk seçimi. |
| Addressables | Load/instantiate/release çağrıları veya kullanılan authored grup/label | Handle, load/release, cancellation ve sahiplik; paket var ama kullanılmıyorsa zorunlu akış yok. |
| Ağ | Network bileşenleri ve kullanılan server/client/RPC/state yolları | Authority, tekrar teslim/reconnect, ownership ve doğrulanabilecek multiplayer senaryoları. Ağ yoksa rol veya server kuralı yok. |
| UI | Canvas/TMP/UIDocument/UXML/USS ya da gerçek custom UI çağrıları | Kullanılan UI sistemine göre input, ekran boyutu/safe area, lifecycle ve görsel doğrulama. uGUI/TMP her projeye zorunlu değildir. |
| IMGUI/Odin Editor araçları | Mevcut EditorWindow, CustomEditor, PropertyDrawer ve OnGUI/OnInspectorGUI; varsa Odin base class/attribute kullanımı | Yalnız kullanım kanıtlanırsa ui-imgui skill'i; mevcut Editor yolu, Undo/serialized akış ve görsel örüntü. Odin yoksa bağımlılık dayatılmaz; UXML/USS dönüşümü yapılmaz. |
| Editor/Play lifecycle | EditorSettings, scene/asset ve kod sahipliği | Gerçek domain/scene reload ayarlarına göre tekrar Play, subscription/static/pool temizliği. Reload kapalı olduğunu varsayma. |
| Testler | Test assembly, test sınıfı, CI/Editor/batch komutu | Mevcut suite ve komutlar; bulunmayan test altyapısını kurulumda yükleme. |

Tüm Unity projelerinde authored scene/prefab değerlerini, `.meta` GUID ve serialized bağlantıları koruma; mevcut Editor ile tek sahip üzerinden çalışma yönergeleri geçerlidir. Platform, render pipeline ve paket sürümü hedef dosyalardan çıkarılır, bu kit tarafından değiştirilmez. İçerik üreticisi/authoring aracı yalnız gerçek görev gerektirdiğinde çağrılır; genel onarım diye yeniden çalıştırılmaz.
