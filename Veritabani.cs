using System.Data;
using System.Security.Cryptography;
using System.Text;
using Microsoft.Data.Sqlite;

namespace HafizaOyunu;

// Tüm veritabanı işlemleri bu sınıfta
static class Veritabani
{
    // Veritabanı bağlantısını açıp parametreli bir sorgu hazırlar
    static SqliteCommand Komut(string sql, params object[] degerler)
    {
        var baglanti = new SqliteConnection("Data Source=oyun.db;Pooling=True");
        baglanti.Open();
        var komut = baglanti.CreateCommand();
        komut.CommandText = sql;
        for (int i = 0; i < degerler.Length; i++)
            komut.Parameters.AddWithValue("$p" + i, degerler[i]);
        return komut;
    }

    // Sonuç döndürmeyen sorguyu çalıştırır
    static void Calistir(string sql, params object[] degerler)
    {
        using var komut = Komut(sql, degerler);
        using var baglanti = komut.Connection;
        komut.ExecuteNonQuery();
    }

    // Tek bir sayı döndüren sorguyu çalıştırır
    static int Sayi(string sql, params object[] degerler)
    {
        using var komut = Komut(sql, degerler);
        using var baglanti = komut.Connection;
        return Convert.ToInt32(komut.ExecuteScalar() ?? 0);
    }

    // Şifre veritabanına düz yazı olarak kaydedilmez
    static string Ozet(string ad, string sifre) => Convert.ToBase64String(
        Rfc2898DeriveBytes.Pbkdf2(sifre, Encoding.UTF8.GetBytes(ad.ToLowerInvariant()), 100000, HashAlgorithmName.SHA256, 32));

    // Tablolar yoksa oluşturulur
    public static void Kur() => Calistir(
        "CREATE TABLE IF NOT EXISTS Kullanicilar (Ad TEXT PRIMARY KEY COLLATE NOCASE, Sifre TEXT, Seviye INTEGER);" +
        "CREATE TABLE IF NOT EXISTS Skorlar (Ad TEXT COLLATE NOCASE, Seviye INTEGER, Puan INTEGER, Tarih TEXT);");

    public static bool KullaniciVar(string ad) =>
        Sayi("SELECT COUNT(*) FROM Kullanicilar WHERE Ad = $p0", ad) > 0;

    public static void KayitOl(string ad, string sifre) =>
        Calistir("INSERT INTO Kullanicilar VALUES ($p0, $p1, 1)", ad, Ozet(ad, sifre));

    public static bool GirisDogru(string ad, string sifre) =>
        Sayi("SELECT COUNT(*) FROM Kullanicilar WHERE Ad = $p0 AND Sifre = $p1", ad, Ozet(ad, sifre)) > 0;

    // Kullanıcının açtığı en yüksek seviye
    public static int AcikSeviye(string ad) =>
        Sayi("SELECT Seviye FROM Kullanicilar WHERE Ad = $p0", ad);

    public static void SeviyeAc(string ad, int seviye) =>
        Calistir("UPDATE Kullanicilar SET Seviye = MAX(Seviye, $p1) WHERE Ad = $p0", ad, seviye);

    public static void SkorEkle(string ad, int seviye, int puan) =>
        Calistir("INSERT INTO Skorlar VALUES ($p0, $p1, $p2, $p3)", ad, seviye, puan, DateTime.Now.ToString("dd.MM.yyyy HH:mm"));

    // Kullanıcının skorları (en yeni en üstte)
    public static DataTable Skorlar(string ad)
    {
        var tablo = new DataTable();
        tablo.Columns.Add("Seviye", typeof(int));
        tablo.Columns.Add("Puan", typeof(int));
        tablo.Columns.Add("Tarih", typeof(string));

        using var komut = Komut("SELECT Seviye, Puan, Tarih FROM Skorlar WHERE Ad = $p0 ORDER BY rowid DESC", ad);
        using var baglanti = komut.Connection;
        using var okuyucu = komut.ExecuteReader();
        while (okuyucu.Read())
            tablo.Rows.Add(okuyucu.GetInt32(0), okuyucu.GetInt32(1), okuyucu.GetString(2));
        return tablo;
    }
}
