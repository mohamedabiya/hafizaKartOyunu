using System.Globalization;
using System.Security.Cryptography;
using Microsoft.Data.Sqlite;

namespace HafizaOyunu;

/// <summary>SQLite veritabanı erişimi: kullanıcılar ve skorlar.</summary>
public static class Database
{
    const int HashIterations = 100_000;

    static string DbPath => Path.Combine(AppPaths.Folder, "hafiza.db");

    static SqliteConnection Open()
    {
        var conn = new SqliteConnection(new SqliteConnectionStringBuilder { DataSource = DbPath }.ToString());
        conn.Open();
        return conn;
    }

    static SqliteCommand Cmd(SqliteConnection conn, string sql, params (string, object?)[] args)
    {
        var cmd = conn.CreateCommand();
        cmd.CommandText = sql;
        foreach (var (name, value) in args)
            cmd.Parameters.AddWithValue(name, value ?? DBNull.Value);
        return cmd;
    }

    public static void Init()
    {
        Directory.CreateDirectory(AppPaths.Folder);
        using var conn = Open();
        Cmd(conn, """
            CREATE TABLE IF NOT EXISTS Users (
                Id           INTEGER PRIMARY KEY AUTOINCREMENT,
                Username     TEXT NOT NULL UNIQUE COLLATE NOCASE,
                PasswordHash BLOB NOT NULL,
                Salt         BLOB NOT NULL,
                MaxLevel     INTEGER NOT NULL DEFAULT 1,
                CreatedAt    TEXT NOT NULL
            );
            CREATE TABLE IF NOT EXISTS Scores (
                Id       INTEGER PRIMARY KEY AUTOINCREMENT,
                UserId   INTEGER NOT NULL REFERENCES Users(Id) ON DELETE CASCADE,
                Level    INTEGER NOT NULL,
                Score    INTEGER NOT NULL,
                Moves    INTEGER NOT NULL,
                Seconds  INTEGER NOT NULL,
                Won      INTEGER NOT NULL,
                PlayedAt TEXT NOT NULL
            );
            CREATE INDEX IF NOT EXISTS IX_Scores_User ON Scores(UserId, Level);
            """).ExecuteNonQuery();
    }

    // ---------- Kullanıcı işlemleri ----------

    static byte[] Hash(string password, byte[] salt) =>
        Rfc2898DeriveBytes.Pbkdf2(password, salt, HashIterations, HashAlgorithmName.SHA256, 32);

    public static (bool Ok, string Message) Register(string username, string password)
    {
        username = username.Trim();
        if (username.Length < 3 || username.Length > 20)
            return (false, "Kullanıcı adı 3-20 karakter olmalı.");
        if (password.Length < 4)
            return (false, "Şifre en az 4 karakter olmalı.");

        using var conn = Open();
        var exists = (long)Cmd(conn, "SELECT COUNT(*) FROM Users WHERE Username = $u", ("$u", username)).ExecuteScalar()!;
        if (exists > 0)
            return (false, "Bu kullanıcı adı zaten alınmış.");

        var salt = RandomNumberGenerator.GetBytes(16);
        Cmd(conn,
            "INSERT INTO Users (Username, PasswordHash, Salt, MaxLevel, CreatedAt) VALUES ($u, $h, $s, 1, $d)",
            ("$u", username), ("$h", Hash(password, salt)), ("$s", salt),
            ("$d", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture))).ExecuteNonQuery();
        return (true, "Kayıt başarılı.");
    }

    public static User? Login(string username, string password)
    {
        using var conn = Open();
        using var cmd = Cmd(conn, "SELECT Id, Username, PasswordHash, Salt, MaxLevel FROM Users WHERE Username = $u", ("$u", username.Trim()));
        using var r = cmd.ExecuteReader();
        if (!r.Read()) return null;

        var stored = (byte[])r["PasswordHash"];
        var salt = (byte[])r["Salt"];
        if (!CryptographicOperations.FixedTimeEquals(stored, Hash(password, salt)))
            return null;
        return new User(r.GetInt32(0), r.GetString(1), r.GetInt32(4));
    }

    public static User? GetUser(int id)
    {
        using var conn = Open();
        using var r = Cmd(conn, "SELECT Id, Username, MaxLevel FROM Users WHERE Id = $i", ("$i", id)).ExecuteReader();
        return r.Read() ? new User(r.GetInt32(0), r.GetString(1), r.GetInt32(2)) : null;
    }

    public static void UnlockLevel(int userId, int level)
    {
        using var conn = Open();
        Cmd(conn, "UPDATE Users SET MaxLevel = MAX(MaxLevel, $l) WHERE Id = $i", ("$l", level), ("$i", userId)).ExecuteNonQuery();
    }

    public static void ResetProgress(int userId)
    {
        using var conn = Open();
        Cmd(conn, "DELETE FROM Scores WHERE UserId = $i; UPDATE Users SET MaxLevel = 1 WHERE Id = $i", ("$i", userId)).ExecuteNonQuery();
    }

    // ---------- Skor işlemleri ----------

    public static void SaveScore(int userId, GameResult g)
    {
        using var conn = Open();
        Cmd(conn,
            "INSERT INTO Scores (UserId, Level, Score, Moves, Seconds, Won, PlayedAt) VALUES ($u, $l, $s, $m, $t, $w, $d)",
            ("$u", userId), ("$l", g.Level), ("$s", g.Score), ("$m", g.Moves), ("$t", g.SecondsUsed),
            ("$w", g.Won ? 1 : 0),
            ("$d", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture))).ExecuteNonQuery();
    }

    /// <summary>userId/level verilirse filtreler; boş bırakılırsa tüm oyuncuların kayıtları gelir.</summary>
    public static List<ScoreRecord> GetScores(int? userId = null, int? level = null)
    {
        using var conn = Open();
        using var cmd = Cmd(conn, """
            SELECT s.Id, s.UserId, u.Username, s.Level, s.Score, s.Moves, s.Seconds, s.Won, s.PlayedAt
            FROM Scores s JOIN Users u ON u.Id = s.UserId
            WHERE ($u IS NULL OR s.UserId = $u) AND ($l IS NULL OR s.Level = $l)
            ORDER BY s.PlayedAt DESC, s.Id DESC
            """, ("$u", userId), ("$l", level));
        using var r = cmd.ExecuteReader();
        var list = new List<ScoreRecord>();
        while (r.Read())
        {
            list.Add(new ScoreRecord(
                r.GetInt32(0), r.GetInt32(1), r.GetString(2), r.GetInt32(3),
                r.GetInt32(4), r.GetInt32(5), r.GetInt32(6), r.GetInt32(7) == 1,
                DateTime.Parse(r.GetString(8), CultureInfo.InvariantCulture)));
        }
        return list;
    }

    public static int GetBestScore(int userId, int level)
    {
        using var conn = Open();
        var v = Cmd(conn, "SELECT MAX(Score) FROM Scores WHERE UserId = $u AND Level = $l", ("$u", userId), ("$l", level)).ExecuteScalar();
        return v is long l ? (int)l : 0;
    }

    /// <summary>Seviye başına en yüksek puan. userId null ise tüm oyuncular arasında.</summary>
    public static Dictionary<int, int> GetBestPerLevel(int? userId = null)
    {
        using var conn = Open();
        using var r = Cmd(conn,
            "SELECT Level, MAX(Score) FROM Scores WHERE ($u IS NULL OR UserId = $u) GROUP BY Level",
            ("$u", userId)).ExecuteReader();
        var dict = new Dictionary<int, int>();
        while (r.Read()) dict[r.GetInt32(0)] = r.GetInt32(1);
        return dict;
    }
}
