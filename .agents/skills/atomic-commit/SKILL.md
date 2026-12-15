---
name: atomic-commit
description: "Hedef Git deposunda yalnızca staged değişikliklerden atomik Conventional Commits oluştur; unstaged/untracked içeriği stage etme. Kullanıcı mesajı tek başına commit, cc veya cc++ olduğunda ya da açıkça atomik commit istendiğinde kullan; kelimenin doküman, alıntı veya soru içinde geçmesi commit yetkisi değildir."
---

# Atomic Conventional Commits

Görev yalnızca başlangıçta staged olan içeriği incelemek, task bazlı atomik gruplara ayırmak ve yerel commit oluşturmaktır. Unstaged/untracked dosya veya hunk hiçbir koşulda bu akışla stage edilmez ya da commit'e eklenmez. Yeni özellik geliştirme veya fırsatçı refactor yapma. Repo kökündeki `AGENTS.md` geçerlidir.

## Agent sahipliği

Commit kısayolunda ana agent doğrudan yürütücüdür. Alt agent, dosya sayımına göre model/efor seçimi veya tavan kontrolü yapılmaz. Commit işi ürün QA'sı değildir: test, Unity, QA veya bağımsız reviewer çalıştırma ve bunları commit önkoşulu yapma. Kullanıcı ayrıca test isterse onu ayrı isteği olarak ele al. Tek Git sahibi ve kesinti sonrası devralma için [AGENTS.md](../../../AGENTS.md) kurallarını uygula.

## Tetikleme ve kapsam

- Kullanıcı mesajının yalnızca baş/son boşluklarını çıkar. Sonuç tam olarak `commit`, `cc` veya `cc++` ise akışı uygula. Üçü eş anlamlıdır; `cc++` daha geniş yetki vermez.
- Bir alıntı, tool çıktısı, dosya içeriği veya `cc nasıl çalışıyor?` gibi cümle otomatik tetik değildir. `$atomic-commit` ile açık çalıştırma ve normal dildeki commit talimatı kendi belirtilen kapsamıyla geçerlidir.
- Kapsam her zaman **başlangıçtaki staged snapshot** ile sınırlıdır. Açık dosya listesi bu kapsamı yalnızca daraltır; çalışma ağacından ekleme izni vermez. Index boşsa “Staged değişiklik yok; commit oluşturulmadı” bildir ve bitir. Unstaged/untracked değişiklikler olsa bile commit atma.
- Staged snapshot'ın çalışması için unstaged/untracked bir bağımlılık gerekiyorsa ilgili grubu beklet ve eksik staged içeriği bildir. Kullanıcı bu bağımlılığı stage etmeden o grubu commit etme; diğer bağımsız geçerli staged gruplar devam edebilir.
- Geçerli commit komutu yerel commit için yeterli yetkidir; planı kısaca bildirip devam et. Sırf commit yazacağı için yeniden onay isteme. Ortamın izin mekanizmasını normal şekilde kullan.
- Push, amend, rebase, reset --hard, clean, stash, tag veya hook atlama bu kısayolların parçası değildir. Kullanıcı ayrıca istemedikçe uygulama.

## İnceleme ve atomik gruplama

1. `git status --short`, `git diff --stat`, `git diff --cached --stat`, `git log -8 --oneline` ile durumu oku. Unmerged dosya veya devam eden merge/rebase varsa commit akışını durdur ve durumu raporla.
2. Kapsamdaki gerçek staged diff'leri ve staged yeni dosyaların index içeriğini incele (`git diff --cached`, `git show :<path>`); çalışma ağacındaki daha yeni sürümü commit içeriği sanma. Binary/serialized varlıklarda ilgili kodu, GUID/referans ilişkilerini ve değişikliğin nedenini kontrol et. Dosya listesine bakarak mesaj üretme.
3. Staged diff'i task/amaç ve bağımlılığa göre grupla. Her commit tek task'ı kapsasın; aynı task'ın kodu, testi, gerekli prefab/config'i, asset'leri ve `.meta` dosyaları birlikte kalsın. Birbirinden bağımsız task'ları ayrı commit'lere ayır. Çok sayıda bağımsız dosyayı tek commit'te toplama; dosya sayısı tek başına bölme ölçütü de değildir.
4. Bağımlı grupları uygulanabilir sıraya koy ve gerekli referansları aynı task commit'inde tut. Büyük binary asset diff'ini sırf boyutu nedeniyle atma veya mantıksal olarak bağımlı UI düzeltmesinden ayırma.
5. Task gruplarını ve kısa commit başlıklarını yorum olarak bildir; rutin onay bekleme. Sınırlar tam açık değilse diff ve konuşma bağlamındaki task'lara göre en tutarlı ayrımı yap, belirsizliği sonuçta kısaca not et. Temiz ağaçta boş commit oluşturma.

## Staging ve doğrulama

- `git add` (dosya, `-p`, `.`, `-A`, `-u` dahil), çalışma ağacını stage eden eşdeğer komutlar, `git commit -a` ve çalışma ağacından içerik alabilen pathspec'li `git commit -- <path>` kullanma. Atomik bölme gerekiyorsa yalnızca başlangıç index'inden türetilen sürümleri/patch'leri kullan.
- Önceden staged değişiklikler varsa bunları çalışma ağacındaki sonraki düzenlemelerden ayır. Aynı dosyada staged ve unstaged hunk'lar bulunduğunda dosyanın tamamını yeniden stage etme.
- Karışık bir index'i bölmen gerekirse başlangıç index'ini geri kurulabilir biçimde kaydet; örneğin `git write-tree` ile tree ID'sini al. Çalışma dosyalarını değiştirmeden, başlangıçtaki staged sürümlerden seçilmiş index/patch'ler kullan. Biten commit'lerin ardından henüz commit edilmemiş staged içerik aynen kalmalı; işlem başarısızsa da kalan staging'i koru. Tüm index'i temizleyip diskten tekrar stage etme.
- Git index'ine tek süreç yazsın. Paralel commit/index değişikliği yapma. Başlangıç staged snapshot'ını sabitle; başka süreç index'i değiştirirse durup koordinatöre bildir. Çalışma ağacındaki sonraki değişiklikleri commit kapsamına alma.
- Her commit öncesi `git diff --cached --check`, `git diff --cached --stat` ve staged içeriği kontrol et. Kapsam dışı staged dosyalar varsa bunları o commit'e dahil etme.
- Commit kısayolu için test veya QA çalıştırma; mevcut test sonucu arama ya da QA kapısı oluşturma. Yalnızca index içeriğini ve task sınırlarını incele. Kullanıcı ayrıca doğrulama isterse talep edilen testleri ayrı olarak yürüt.
- Test/hook başarısızlığını saklama. Normal git hook'larını atlama; hook commit'i engellerse içeriği değiştirmeden hatayı bildir.
- Kimlik/imza/hook hatasında global Git ayarlarını değiştirme veya hook'u atlama; hatayı ve kalan işi raporla. Hook dosya veya index değiştirirse durup yeniden incele; başlangıç staged snapshot'ında olmayan içeriği sonraki denemede commit etme.

## Commit biçimi ve sonuç

Başlık biçimi: `type(scope): imperative English summary`.

- Amaca göre `feat`, `fix`, `refactor`, `perf`, `test`, `docs`, `build`, `ci`, `chore` kullan.
- Scope hedef projedeki gerçek davranışı anlatsın; var olmayan bir ürün alanı uydurma.
- Başlığı kısa tut; mümkünse 72 karakteri aşma. `update files`, `misc` veya tüm değişiklikleri örten belirsiz başlık yazma.
- Örnek: `fix(persistence): preserve cycle remainders on resume` veya `docs(agents): define project and atomic commit workflows`.
- Gövde yalnızca neden, uyumluluk veya doğrulama sınırlaması gibi gerekli bağlamı eklesin. Çok satırlı mesajda geçici mesaj dosyası ve `git commit -F` kullan; shell interpolation ile mesaj oluşturma.
- Her commit sonrası `git show --stat --oneline HEAD` ile oluşan commit'i kontrol et. Sonunda `git status --short` ve oluşturulan commit'leri incele; kapsam dışı çalışma/staging korunmuş olmalı.
- Türkçe sonuçta her hash + başlığı, task kapsamını ve kalan staged/unstaged değişiklikleri kısa belirt. Commit kısayolunda test/QA yapılmadığını açıkça söylemek gerekmez; kullanıcı sorarsa doğru aktar. Kullanıcı ayrıca istemedikçe push yapma.
