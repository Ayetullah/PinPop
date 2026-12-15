# HyperFrames'i proje içinde kurma

Hedef Unity projesinde kullanıcıya “HyperFrames’i de bu projeye kurayım mı?” diye sor. Açık onay geldiğinde [HeyGen'in güncel Codex kurulum rehberini](https://hyperframes.heygen.com/guides/with-codex) aç ve **proje kapsamlı** adımı uygula. Kullanıcı istemezse bu adımı atla. Yanıt beklerken temel Unity ve seçilmiş Blender kurulumunu tamamlayabilirsin.

1. Hedef Unity kökünde mevcut HyperFrames skill'lerini ve varsa `skills-lock.json` kaydını kontrol et. Çakışan kullanıcı dosyaları varsa üzerine yazmadan önce bunları değerlendir.
2. Resmî rehberdeki proje komutunu hedef kökten çalıştır. Güncel akış `npx skills add heygen-com/hyperframes` komutunda **Core Skills** ve **Codex** seçimleridir. Kurulum kapsamı proje olmalı. Komut etkileşimsiz çalışacaksa [skills CLI seçeneklerine](https://github.com/vercel-labs/skills/blob/main/docs/commands.md#skills-add) göre resmî rehberdeki çekirdek skill adlarını ve `--agent codex` seçimini açıkça ver. Kullanıcı dizinine kurulum yapan modları bu projeye uygulama.
3. Kurulum sonucunu ve hedef proje içindeki skill dosyalarını doğrula. `SKILLS.md` bağlantısını yalnız kurulu HyperFrames girişine ekle, ardından kullanıcının yeni Codex oturumu açması gerektiğini bildir. Node/npm, ağ veya hedef yazma izni eksikse hangi adımın beklediğini bildir.

Yerel render için FFmpeg ve Node sürümü gibi önkoşullar güncel rehberde yer alır. Kurulum kontrolü skill dosyalarıyla sınırlıdır.
