#!/usr/bin/env python3
"""Run PinPop's development player with eight repeatable playtest profiles."""
import argparse
import csv
import os
from pathlib import Path
import subprocess


PROFILES = {
    "newcomer": ("İlk kez oynayan", 390, 844, "Öğretici, ilk atış ve hata sonrası toparlanma"),
    "casual": ("Gündelik oyuncu", 390, 844, "Atış yardımı, bölüme giriş süresi ve akış"),
    "precision": ("Hassas nişancı", 430, 932, "Nişan çizgisi, ilk temas ve fizik tutarlılığı"),
    "fast": ("Hızlı oyuncu", 390, 844, "Kontrol kilitleri, ardışık hamleler ve geçiş temposu"),
    "economy": ("Tasarrufçu", 390, 844, "Swap fiyatı, coin harcaması ve yardımcıların değeri"),
    "no-boosters": ("Yardımcısız oyuncu", 390, 844, "Güçlendiricisiz zorluk, hamle bütçesi ve sıkışmalar"),
    "small-screen": ("Dar ekran oyuncusu", 320, 740, "Dokunma alanı, metin ve ekran kenarları"),
    "reduced-motion": ("Harekete duyarlı oyuncu", 390, 844, "Azaltılmış hareket testinde görsel geri bildirim ve okunabilirlik"),
}

METRIC_COLUMNS = ("level", "outcome", "attempts", "shots", "misses", "entry_seconds",
                  "play_seconds", "moves", "coins")


def run_player(player, destination, flags, size, environment=None):
    destination.mkdir(exist_ok=False)
    env = dict(os.environ, PINPOP_QA_DIR=str(destination), **(environment or {}))
    args = [str(player), *flags, "-screen-width", str(size[0]), "-screen-height",
            str(size[1]), "-screen-fullscreen", "0", "-logFile", str(destination / "runtime.log")]
    with (destination / "stdout.log").open("w", encoding="utf-8") as log:
        return subprocess.run(args, env=env, stdout=log, stderr=subprocess.STDOUT,
                              check=False).returncode


def read_lines(path):
    return path.read_text(encoding="utf-8", errors="replace").splitlines() if path.exists() else []


def interface_suggestion(line):
    if "Power ring" in line or "Aim ring" in line:
        return "Kısmi ve tam çekişte halka dolumu ile topun ekrandaki çapını aynı FOV’da karşılaştır."
    if "Table-to-dock gap" in line:
        return "Kuyruğu tahtaya yaklaştırmayı dene ve alt güvenli alanı iPhone oranında tekrar ölç."
    if line.startswith("FAIL: Marked") or "Collection board" in line:
        return "Son onaylı tahta kompozisyonuyla karşılaştır ve ekran oranına özel referans hedefini doğrula."
    if "button" in line.lower() or "close" in line.lower():
        return "Dokunma alanı, katman sırası ve butonun basılı/kapalı durumlarını aynı ekranda karşılaştır."
    if "fits" in line or "glyph" in line:
        return "En dar profilde font ölçeğini, satır kırılımını ve kenar boşluğunu kontrol et."
    if "interrupted" in line.lower():
        return "İlk istisnanın ekran ve bileşenini çalışma günlüğünden doğrula."
    return "Aynı ekran oranında beklenen davranışı ve gerçek sonucu karşılaştır."


def write_report(output, profiles, limit, results, ui_status):
    lines = ["# PinPop oyuncu profili incelemesi", "",
             f"Her profil ilk bölümden başladı. Bu koşudaki hedef bölüm sayısı **{limit}**.",
             "Otomatik koşular aynı Unity sahnesini farklı kontrol ve ekran ayarlarıyla sınar. "
             "Görsel yorumlar için ekran görüntüsü ve gerektiğinde video ayrıca incelenir.", "",
             "| Profil | Geçilen bölüm | Fiziksel atış | Sonuç |",
             "| --- | ---: | ---: | --- |"]
    observations = []
    samples = []
    for key in profiles:
        name, _, _, focus = PROFILES[key]
        destination = output / key
        progress = read_lines(destination / "campaign-progress.txt")
        verification = read_lines(destination / "campaign-verification.txt")
        runtime = read_lines(destination / "runtime-exception.txt")
        failures = [line.removeprefix("FAIL: ") for line in verification if line.startswith("FAIL: ")]
        metrics = list(csv.DictReader(read_lines(destination / "chapter-metrics.tsv"),
                                      fieldnames=METRIC_COLUMNS, delimiter="\t"))
        wins = sum(line.startswith("Won ") for line in progress)
        returncode = results.get(key)
        if returncode is None:
            state = "Sürüyor" if destination.exists() else "Bekliyor"
        elif returncode == 0 and wins == limit:
            state = "Tamamlandı"
        else:
            state = "Durdu"
        lines.append(f"| {name} | {wins}/{limit} | {sum(int(row['shots']) for row in metrics)} | {state} |")
        if runtime or failures or state == "Durdu":
            reason = (runtime or failures or ["Hedefe ulaşılmadı."])[0]
            suggestion = ("Son başarısız atışları ve tepsiyi kontrol et. Aynı başlangıçla "
                          "yeniden oynayıp sorunlu hamleyi doğrula."
                          if "physical shots" in reason else
                          "İlk hata anını aynı profille yeniden üret. Kontrol durumu ve geçiş "
                          "kilitlerini kontrol et.")
            observations.append(f"- **{name} · {wins + 1}. bölüm** — {reason} {suggestion} "
                                f"[Çalışma günlüğü]({key}/runtime.log)")
        captures = []
        for image in ("home", "transition-1", "how-to", "board-1", "aim-1", "lesson-3", "result-1"):
            if (destination / f"audit-{image}.png").is_file():
                captures.append(f"[{image}]({key}/audit-{image}.png)")
        samples.append(f"- **{name}** — {focus}. " + (" · ".join(captures) or "Görsel bekleniyor."))
    if ui_status is not None:
        lines.extend(["", "## Arayüz kontrolleri", ""])
        checks = read_lines(output / "interface" / "verification.txt")
        ui_failures = [line for line in checks if line.startswith("FAIL")]
        lines.append(f"Arayüz koşusunun çıkış kodu **{ui_status}**. Rapor ve ekran görüntüleri "
                     "[interface](interface/) klasöründe.")
        observations.extend(f"- **Arayüz kontrolü** — {line.removeprefix('FAIL: ')}. "
                            f"{interface_suggestion(line)} [Kanıt](interface/verification.txt)"
                            for line in ui_failures)
    lines += ["", "## Saptanan sorunlar ve sonraki kontroller", ""]
    lines += observations or ["Koşu verisinde bu aşamaya kadar somut bir başarısızlık kaydı yok."]
    lines += ["", "## Görsel kanıtlar ve inceleme odakları", "", *samples, "",
              "Görsel incelemede ekran, bölüm, yapılan hareket, beklenen tepki, gözlenen tepki ve öneri kaydedilir. "
              "Öncelik sırası ilerlemeyi engelleyen sorunlar, yanlış girişe yol açan sorunlar ve görsel cila."]
    (output / "report.md").write_text("\n".join(lines) + "\n", encoding="utf-8")


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("player", type=Path, help="Unity macOS development build executable")
    parser.add_argument("output", type=Path, help="Unused report directory")
    parser.add_argument("--profile", action="append", choices=PROFILES,
                        help="Choose a subset. Repeat for multiple profiles.")
    parser.add_argument("--chapters", type=int, choices=range(1, 41), default=40)
    parser.add_argument("--skip-interface", action="store_true")
    args = parser.parse_args()
    player, output = args.player.resolve(), args.output.resolve()
    if not player.is_file() or not os.access(player, os.X_OK):
        parser.error(f"Player is not executable: {player}")
    output.mkdir(parents=True, exist_ok=False)
    profiles = list(dict.fromkeys(args.profile or PROFILES))
    results = {}
    ui_status = None
    write_report(output, profiles, args.chapters, results, ui_status)
    for key in profiles:
        _, width, height, _ = PROFILES[key]
        print(f"Running {key}", flush=True)
        results[key] = run_player(player, output / key, ["-campaign-playthrough"], (width, height), {
            "PINPOP_CAMPAIGN_PROFILE": key, "PINPOP_CAMPAIGN_CHAPTERS": str(args.chapters),
            "PINPOP_CAMPAIGN_WIDTH": str(width), "PINPOP_CAMPAIGN_HEIGHT": str(height),
        })
        write_report(output, profiles, args.chapters, results, ui_status)
    if not args.skip_interface:
        print("Running interface review", flush=True)
        ui_status = run_player(player, output / "interface", ["-crisp-ui-review"], (390, 844))
        write_report(output, profiles, args.chapters, results, ui_status)
    print(output / "report.md", flush=True)
    return int(any(results.values()) or bool(ui_status))


if __name__ == "__main__":
    raise SystemExit(main())
