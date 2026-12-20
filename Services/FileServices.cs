using System.Text;
using System.Text.Json;

namespace HafizaOyunu;

public static class AppPaths
{
    /// <summary>Veri klasörü. HAFIZA_DATA_DIR ortam değişkeni ile (ör. test için) değiştirilebilir.</summary>
    public static string Folder =>
        Environment.GetEnvironmentVariable("HAFIZA_DATA_DIR")
        ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "HafizaOyunu");

    public static string SettingsFile => Path.Combine(Folder, "settings.json");
    public static string LogFile => Path.Combine(Folder, "oyun_gunlugu.txt");
}

/// <summary>Ayarları JSON dosyasında saklar / okur.</summary>
public static class SettingsService
{
    static readonly JsonSerializerOptions Options = new() { WriteIndented = true };

    public static AppSettings Load()
    {
        try
        {
            if (File.Exists(AppPaths.SettingsFile))
                return JsonSerializer.Deserialize<AppSettings>(File.ReadAllText(AppPaths.SettingsFile)) ?? new AppSettings();
        }
        catch (Exception) { /* bozuk dosya: varsayılan ayarlarla devam */ }
        return new AppSettings();
    }

    public static void Save(AppSettings settings)
    {
        Directory.CreateDirectory(AppPaths.Folder);
        File.WriteAllText(AppPaths.SettingsFile, JsonSerializer.Serialize(settings, Options));
    }
}

/// <summary>CSV dışa aktarma, oyun günlüğü ve sonuç dosyası işlemleri.</summary>
public static class FileService
{
    public static string Describe(GameResult r) => r.Won ? "KAZANDI" : "KAYBETTİ";

    public static void AppendLog(User user, GameResult r)
    {
        Directory.CreateDirectory(AppPaths.Folder);
        var line = $"{DateTime.Now:yyyy-MM-dd HH:mm:ss} | {user.Username} | Seviye {r.Level} | {Describe(r)} | " +
                   $"Puan {r.Score} | Hamle {r.Moves} | Süre {r.SecondsUsed}sn";
        File.AppendAllText(AppPaths.LogFile, line + Environment.NewLine, Encoding.UTF8);
    }

    public static void ExportScoresCsv(string path, IEnumerable<ScoreRecord> scores)
    {
        var sb = new StringBuilder();
        sb.AppendLine("Oyuncu;Seviye;Puan;Hamle;Süre(sn);Sonuç;Tarih");
        foreach (var s in scores)
        {
            sb.AppendLine(string.Join(';',
                Escape(s.Username), s.Level, s.Score, s.Moves, s.Seconds,
                s.Won ? "Kazandı" : "Kaybetti", s.PlayedAt.ToString("yyyy-MM-dd HH:mm:ss")));
        }
        // BOM: Excel Türkçe karakterleri doğru açsın
        File.WriteAllText(path, sb.ToString(), new UTF8Encoding(true));
    }

    public static void SaveResultText(string path, User user, GameResult r)
    {
        var text = $"""
            Hafıza Kartı Eşleştirme - Oyun Sonucu
            ----------------------------------------
            Oyuncu      : {user.Username}
            Tarih       : {DateTime.Now:dd.MM.yyyy HH:mm}
            Seviye      : {r.Level}
            Sonuç       : {Describe(r)}
            Puan        : {r.Score}
            Eşleşme     : {r.PairsFound}/{r.TotalPairs}
            Hamle       : {r.Moves}
            En iyi kombo: {r.MaxCombo}
            Geçen süre  : {r.SecondsUsed} sn
            """;
        File.WriteAllText(path, text, Encoding.UTF8);
    }

    static string Escape(string s) =>
        s.Contains(';') || s.Contains('"') ? $"\"{s.Replace("\"", "\"\"")}\"" : s;
}
