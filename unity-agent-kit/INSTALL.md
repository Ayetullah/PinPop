# Unity Agent Kit 1.4.0 — iOS öncelikli

Arşivi hedef Unity projesinde boş bir klasöre aç. Örneğin, proje kökünde `unity-agent-kit/INSTALL.md` oluştuysa Codex'e şunu söyle.

> unity-agent-kit/INSTALL.md dosyasını oku ve iOS öncelikli Unity Agent Kit'i bu projeye entegre et. Blender skill setini de kur.

Paket kökü bu dosyanın ve `package.json` dosyasının bulunduğu klasördür. Kurulum için [kurulum skill'ini](skills/install-unity-agent-kit/SKILL.md) uygula. Unity ile birlikte Blender isteğe bağlıdır. Kurucu HyperFrames için ayrıca onay ister. Onay verirsen resmî Codex rehberinden proje içinde kurar.

## İçerik

- Beş Unity rolü `architecture`, `gameplay`, `unity_presentation`, `qa` ve `reviewer`. Ortak rol, model/efor seçimi ve staged-only atomik commit akışı 1.3.0 temelinden gelir. Mevcut IMGUI Editor kullanıyorsa isteğe bağlı IMGUI skill'i eklenir.
- Hedef projeden keşfedilen Unity mimarisi, sahne, paket, test ve build bilgileri. iOS varsayılan geliştirme önceliğidir. Kurulmuş platformlar, aktif build hedefi, oyun ayarları ve projenin açık platform kararları korunur.
- [Blender skill seti](vendor/blender-skills/blender-director/SKILL.md), 94 skill, ortak referanslar ve [MIT lisansı](vendor/blender-skills/LICENSE). Kopya [upstream revizyonuna](https://github.com/arjun988/blender-skills/tree/904f095d8f36a6e72adaebb08d07f884a074743d) dayanır. `blender-director` frontmatter'ında tekrarlanan rol anahtarı tekilleştirildi.
- [HyperFrames kurulum yönergesi](templates/references/hyperframes-setup.md). Kullanıcı onayıyla HyperFrames skill'leri resmî web kaynağından hedef projeye kurulur. Arşivde kurulum yönergesi bulunur.

Kurulum proje yönergelerini, agent ve skill dosyalarını birleştirir. Unity paketleri, ProjectSettings, oyun kodu, global Codex ayarları ve önceki kullanıcı düzenlemeleri korunur. 1.3.0 kurulumu üstüne güncelleme yaparken aynı kurulum cümlesini kullan. Eski paket dizini doluysa 1.4.0'ı proje içindeki ayrı bir klasöre aç ve cümlede o yolu ver.

## Doğrulama ve yeniden paketleme

Paket kökünde Python 3.11+ ile dosya, arşiv ve kurulum kontrolleri yapılabilir.

```sh
python3 scripts/validate.py --source .
python3 -B -m unittest discover -s tests -v
python3 scripts/build_package.py
python3 scripts/validate.py --archive ../unity-agent-kit-1.4.0.zip
python3 scripts/validate.py --project /path/to/unity-project
```

ZIP üretici paket klasörünün dışına yazar ve mevcut hedefi yalnız geçerli bir Unity Agent Kit arşiviyse yeniler. Kurucu proje içinde kurulum kaydı ve gerekli yönerge yedeklerini tutar. Codex'in roller ve skill'leri yüklemesi için kurulumdan sonra yeni proje sohbeti aç.
