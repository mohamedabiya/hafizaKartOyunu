[README.md](https://github.com/user-attachments/files/36619298/README.md)
# hafizaKartOyunu# Hafıza Kartı Eşleştirme

C# WinForms + SQLite ile geliştirilmiş, seviyeli ve puanlı bir hafıza kartı oyunu.

## Özellikler (ödev gereksinimleri)

| Gereksinim | Karşılığı |
|---|---|
| Kayıt / giriş | `LoginForm` – kullanıcı adı + şifre (PBKDF2 ile tuzlu hash) |
| Seviye ve puan | 5 seviye (4x3 → 6x5), kombo + süre bonusu, seviye çarpanı; seviye kazanınca sıradaki açılır |
| Veritabanı | SQLite (`Microsoft.Data.Sqlite`), `Users` ve `Scores` tabloları |
| 4+ form ve veri alışverişi | `LoginForm`, `MainForm`, `GameForm`, `ResultForm`, `ScoreboardForm`, `SettingsForm` |
| Menü | `MenuStrip`: Oyun / Skorlar / Araçlar / Yardım |
| Dosyalama | Ayarlar `settings.json`, oyun günlüğü `oyun_gunlugu.txt`, skorları CSV'ye aktarma, sonucu `.txt` kaydetme |
| Grafik (Chart) | Puan değişimi (çizgi) ve seviye başına en yüksek puan (sütun) |

## Form akışı

```
LoginForm --(User)--> MainForm --(User, LevelInfo, AppSettings)--> GameForm
                         ^                                            |
                         |<-------------(GameResult)-------------------+
                         |--(User, GameResult, rekor/kilit bilgisi)--> ResultForm --(ResultAction)--> MainForm
                         |--(User, AppSettings)--> ScoreboardForm
                         |--(AppSettings)--> SettingsForm --(yeni AppSettings)--> MainForm
```

## Çalıştırma

Gereken: .NET 10 SDK (Windows).

```
cd HafizaOyunu
dotnet run
```

Veriler `%APPDATA%\HafizaOyunu\` klasöründe tutulur (`hafiza.db`, `settings.json`, `oyun_gunlugu.txt`).

## Oynanış

Kartlara tıklayıp aynı şekil ve renkteki çiftleri bul. Üst üste eşleşmeler kombo bonusu verir,
yanlış eşleşme 5 puan götürür, süre dolmadan bitirirsen kalan saniye başına bonus alırsın.
