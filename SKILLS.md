<!-- unity-agent-kit:begin -->
## Unity Agent Kit — PinPop

Ortak model/efor, sahiplik ve kesinti sonrası devralma politikası [AGENTS.md](AGENTS.md) içinde bulunur. Luna, Terra 6.1, Sol 6.2 ve Astra 6.2 için göreve göre ayrı model/efor seçimi, görsel inceleme ve kritik davranış ayrımı ile görev profilleri [etkiye göre model ve efor seçimi](AGENTS.md#etkiye-göre-model-ve-efor-seçimi) bölümündedir. Luna/Terra high için somut seçim koşulları [ilgili alt bölümde](AGENTS.md#luna-ve-terra-için-high-seçimi) açıklanır; medium başlangıçları korunur. Agent uzman rol, skill tekrar kullanılabilir yöntemdir; skill veya rol dosyası belirli bir modele sabitlenmez.

| Skill | Ne zaman kullanılır? |
| --- | --- |
| [unity-project-development](.agents/skills/unity-project-development/SKILL.md) | Unity kodu, içerik, sahne/prefab, UI ve ilgili test değişikliğinde |
| [atomic-commit](.agents/skills/atomic-commit/SKILL.md) | Açık atomik commit isteği veya tek başına `commit`, `cc`, `cc++` mesajında |



Roller `.codex/agents` altında, proje gerçekleri geliştirme skill'inin `references/project-profile.md` dosyasında tutulur. Kurulum/güncelleme için `.codex/unity-agent-kit.json` kaydındaki `package_path` klasörünün `INSTALL.md` dosyasını kullan.

Commit kısayolları sohbet yöntemidir; shell alias veya slash command değildir. Yalnız başlangıç staged snapshot'ından yerel atomik commit üretir; yeni içerik stage etmez veya push yapmaz. Ana agent doğrudan yürütür, test/QA başlatmaz.

Skill/role listesi görünmüyorsa yeni proje sohbeti aç; gerekirse istemciyi yeniden başlat. Proje güveni ve oturum araçları yüklemeyi belirler; dosya varlığı tek başına etkinleşme kanıtı değildir.
<!-- unity-agent-kit:end -->
