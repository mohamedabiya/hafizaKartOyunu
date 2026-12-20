namespace HafizaOyunu;

public record User(int Id, string Username, int MaxLevel);

public record ScoreRecord(
    int Id, int UserId, string Username, int Level,
    int Score, int Moves, int Seconds, bool Won, DateTime PlayedAt);

/// <summary>GameForm'dan MainForm'a dönen oyun sonucu.</summary>
public class GameResult
{
    public int Level { get; set; }
    public int Score { get; set; }
    public int Moves { get; set; }
    public int SecondsUsed { get; set; }
    public int SecondsLeft { get; set; }
    public bool Won { get; set; }
    public int PairsFound { get; set; }
    public int TotalPairs { get; set; }
    public int MaxCombo { get; set; }
}

public record LevelInfo(int Number, int Rows, int Cols, int TimeLimit)
{
    public int Pairs => Rows * Cols / 2;
    public string Name => $"Seviye {Number}";
    /// <summary>Üst seviyelerde eşleşme başına puan çarpanı (%100, %125, %150 ...).</summary>
    public int MultiplierPercent => 100 + 25 * (Number - 1);
}

public static class Levels
{
    public static readonly LevelInfo[] All =
    {
        new(1, 3, 4, 90),
        new(2, 4, 4, 100),
        new(3, 4, 5, 110),
        new(4, 4, 6, 120),
        new(5, 5, 6, 150),
    };

    public static int Count => All.Length;
    public static LevelInfo Get(int number) => All[number - 1];
}

public enum ResultAction { Menu, Retry, Next }

public class AppSettings
{
    public string Theme { get; set; } = "Okyanus";
    public int PreviewSeconds { get; set; } = 3;
    public bool Sound { get; set; } = true;
    public string LastUsername { get; set; } = "";
}

public record AppTheme(string Name, Color Back, Color Panel, Color CardBack, Color Accent, Color Text, Color[] Palette);

public static class Themes
{
    public static readonly AppTheme[] All =
    {
        new("Okyanus", Color.FromArgb(15, 42, 63), Color.FromArgb(22, 64, 94), Color.FromArgb(45, 127, 184),
            Color.FromArgb(255, 200, 87), Color.White,
            new[] { Color.FromArgb(229, 57, 53), Color.FromArgb(0, 150, 136), Color.FromArgb(251, 140, 0), Color.FromArgb(123, 31, 162) }),
        new("Orman", Color.FromArgb(20, 40, 29), Color.FromArgb(31, 64, 48), Color.FromArgb(60, 141, 90),
            Color.FromArgb(244, 211, 94), Color.White,
            new[] { Color.FromArgb(216, 67, 21), Color.FromArgb(30, 136, 229), Color.FromArgb(142, 36, 170), Color.FromArgb(249, 168, 37) }),
        new("Gün Batımı", Color.FromArgb(43, 27, 61), Color.FromArgb(67, 43, 92), Color.FromArgb(209, 73, 91),
            Color.FromArgb(237, 174, 73), Color.White,
            new[] { Color.FromArgb(0, 137, 123), Color.FromArgb(94, 53, 177), Color.FromArgb(244, 81, 30), Color.FromArgb(2, 119, 189) }),
    };

    public static AppTheme Get(string name) => All.FirstOrDefault(t => t.Name == name) ?? All[0];
}
