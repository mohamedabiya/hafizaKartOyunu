# Hafıza Kartı Eşleştirme

C# Windows Forms ve SQLite ile yapılmış bir hafıza oyunu.

## Çalıştırma

Gerekenler: Windows ve .NET 10 SDK. İlk derlemede paket indirmek için internet gerekir.

```
cd HafizaOyunu
dotnet run
```

## Nasıl oynanır?

1. Kayıt ol veya giriş yap.
2. Ana ekrandan bir seviye seç.
3. Kartlara tıklayıp aynı sembollü çiftleri bul.
4. Süre dolmadan bütün çiftleri bulursan sıradaki seviye açılır.

Puan: her eşleşme +100, her yanlış -5 (puan sıfırın altına inmez). Kazanırsan kalan her saniye için +5 bonus alırsın.
Süre dolan oyunların puanı da kaydedilir; yarıda kapatılan oyun kaydedilmez.

| Seviye | Kart düzeni (sütun x satır) | Süre |
|---|---|---|
| 1 | 4x3 | 90 sn |
| 2 | 4x4 | 100 sn |
| 3 | 5x4 | 110 sn |
| 4 | 6x4 | 120 sn |
| 5 | 6x5 | 150 sn |

## Dosyalar

| Dosya | Görevi |
|---|---|
| `Program.cs` | Programın başlangıcı |
| `GirisForm.cs` | Giriş ve kayıt |
| `AnaForm.cs` | Menü ve seviye seçimi |
| `OyunForm.cs` | Oyun ekranı |
| `SkorForm.cs` | Kullanıcının en yüksek puanı |
| `Veritabani.cs` | Veritabanı işlemleri |

## Formlar arası veri alışverişi

- `GirisForm` → `AnaForm`: kullanıcı adı
- `AnaForm` → `OyunForm`: seviye numarası
- `OyunForm` → `AnaForm`: puan ve kazanma durumu
- `AnaForm` → `SkorForm`: kullanıcı adı

## Veritabanı

Veriler `oyun.db` adlı SQLite dosyasında tutulur.

- `Kullanicilar`: ad, şifre özeti, açık olan en yüksek seviye
- `Skorlar`: ad, seviye, puan, tarih
