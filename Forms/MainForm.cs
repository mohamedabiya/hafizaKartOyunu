using System.Diagnostics;

namespace HafizaOyunu;

/// <summary>Ana menü: seviye seçimi, menü çubuğu ve diğer formlara geçiş. Formlar arası veri akışının merkezi.</summary>
public class MainForm : Form
{
    public bool LoggedOut { get; private set; }

    User _user;
    AppSettings _settings;
    AppTheme _theme;

    readonly Label _lblWelcome = new();
    readonly Label _lblStats = new();
    readonly FlowLayoutPanel _levelPanel = new();
    readonly MenuStrip _menu = new();
    readonly ToolStripMenuItem _newGameMenu = new("Yeni Oyun");

    public MainForm(User user, AppSettings settings)
    {
        _user = user;
        _settings = settings;
        _theme = Themes.Get(settings.Theme);

        Text = "Hafıza Kartı Eşleştirme";
        Font = new Font("Segoe UI", 10f);
        int u0 = Font.Height;
        ClientSize = new Size(44 * u0, 30 * u0);
        MinimumSize = new Size(40 * u0, 26 * u0);
        StartPosition = FormStartPosition.CenterScreen;

        BuildMenu();
        BuildBody();
        ApplyTheme();
        RefreshView();
    }

    void BuildMenu()
    {
        var game = new ToolStripMenuItem("Oyun");
        game.DropDownItems.Add(_newGameMenu);
        game.DropDownItems.Add(new ToolStripSeparator());
        game.DropDownItems.Add("İlerlemeyi Sıfırla", null, (_, _) => ResetProgress());
        game.DropDownItems.Add("Çıkış Yap (Hesap Değiştir)", null, (_, _) => { LoggedOut = true; Close(); });
        game.DropDownItems.Add("Çıkış", null, (_, _) => Close());

        var scores = new ToolStripMenuItem("Skorlar");
        scores.DropDownItems.Add(new ToolStripMenuItem("Skor Tablosu ve Grafikler", null, (_, _) => OpenScoreboard()) { ShortcutKeys = Keys.Control | Keys.S });
        scores.DropDownItems.Add("Skorlarımı CSV'ye Aktar...", null, (_, _) => ExportMyScores());

        var tools = new ToolStripMenuItem("Araçlar");
        tools.DropDownItems.Add(new ToolStripMenuItem("Ayarlar...", null, (_, _) => OpenSettings()) { ShortcutKeys = Keys.Control | Keys.P });
        tools.DropDownItems.Add("Oyun Günlüğünü Aç", null, (_, _) => OpenLog());
        tools.DropDownItems.Add("Veri Klasörünü Aç", null, (_, _) => OpenFolder());

        var help = new ToolStripMenuItem("Yardım");
        help.DropDownItems.Add("Nasıl Oynanır?", null, (_, _) => ShowHelp());
        help.DropDownItems.Add("Hakkında", null, (_, _) => MessageBox.Show(this,
            "Hafıza Kartı Eşleştirme\nC# WinForms + SQLite\n\nNesne Yönelimli Programlama dönem projesi.",
            "Hakkında", MessageBoxButtons.OK, MessageBoxIcon.Information));

        _menu.Items.AddRange(new ToolStripItem[] { game, scores, tools, help });
        MainMenuStrip = _menu;
    }

    void BuildBody()
    {
        int u = Font.Height;
        var header = new Panel { Dock = DockStyle.Top, Height = 6 * u, Padding = new Padding(24, 14, 24, 0) };
        _lblWelcome.Font = new Font("Segoe UI", 20f, FontStyle.Bold);
        _lblWelcome.Dock = DockStyle.Top;
        _lblWelcome.Height = 5 * u / 2;
        _lblStats.Dock = DockStyle.Fill;
        _lblStats.Font = new Font("Segoe UI", 11f);
        header.Controls.Add(_lblStats);
        header.Controls.Add(_lblWelcome);

        _levelPanel.Dock = DockStyle.Fill;
        _levelPanel.Padding = new Padding(24, 10, 24, 10);
        _levelPanel.WrapContents = true;
        _levelPanel.AutoScroll = true;

        var btnScores = new Button { Text = "Skorlar ve Grafikler", Dock = DockStyle.Right, Width = 13 * u };
        var footer = new Panel { Dock = DockStyle.Bottom, Height = 4 * u, Padding = new Padding(24, 10, 24, 10) };
        footer.Controls.Add(btnScores);
        btnScores.Click += (_, _) => OpenScoreboard();
        btnScores.Tag = "accent";

        // Dock sırası: en son eklenen önce yerleşir (Fill en başta, menü en sonda eklenmeli)
        Controls.Add(_levelPanel);
        Controls.Add(footer);
        Controls.Add(header);
        Controls.Add(_menu);
    }

    void ApplyTheme()
    {
        _theme = Themes.Get(_settings.Theme);
        ThemeHelper.Apply(this, _theme);
        foreach (var btn in Controls.OfType<Panel>().SelectMany(p => p.Controls.OfType<Button>()))
            ThemeHelper.StyleButton(btn, _theme, accent: true);
        _lblWelcome.ForeColor = _theme.Accent;
    }

    void RefreshView()
    {
        _lblWelcome.Text = $"Hoş geldin, {_user.Username}!";
        var scores = Database.GetScores(_user.Id);
        int best = scores.Count == 0 ? 0 : scores.Max(s => s.Score);
        _lblStats.Text = $"Oynanan oyun: {scores.Count}    Kazanılan: {scores.Count(s => s.Won)}    En yüksek puan: {best}\n" +
                         $"Açık seviye: {_user.MaxLevel}/{Levels.Count}";

        int u = Font.Height;
        _levelPanel.Controls.Clear();
        _newGameMenu.DropDownItems.Clear();
        foreach (var lv in Levels.All)
        {
            bool open = lv.Number <= _user.MaxLevel;
            int myBest = Database.GetBestScore(_user.Id, lv.Number);
            var btn = new Button
            {
                Width = 12 * u, Height = 5 * u, Margin = new Padding(8),
                Font = new Font("Segoe UI", 11f, FontStyle.Bold),
                Text = open
                    ? $"{lv.Name}\n{lv.Cols}x{lv.Rows} • {lv.Pairs} çift • {lv.TimeLimit} sn\nRekor: {(myBest > 0 ? myBest.ToString() : "-")}"
                    : $"{lv.Name}\nKİLİTLİ\nÖnceki seviyeyi kazan"
            };
            ThemeHelper.StyleButton(btn, _theme, accent: lv.Number == _user.MaxLevel);
            if (!open)
            {
                btn.BackColor = Color.FromArgb(70, 70, 80);
                btn.ForeColor = Color.Silver;
                btn.FlatAppearance.MouseOverBackColor = btn.BackColor;
            }
            int n = lv.Number;
            btn.Click += (_, _) =>
            {
                if (n <= _user.MaxLevel) PlayLevel(n);
                else MessageBox.Show(this, $"Önce Seviye {n - 1}'i kazanmalısın.", "Seviye kilitli", MessageBoxButtons.OK, MessageBoxIcon.Information);
            };
            _levelPanel.Controls.Add(btn);

            var item = new ToolStripMenuItem($"{lv.Name}  ({lv.Cols}x{lv.Rows})", null, (_, _) => PlayLevel(n)) { Enabled = open };
            _newGameMenu.DropDownItems.Add(item);
        }
    }

    // ---------- Formlar arası veri akışı ----------

    void PlayLevel(int level)
    {
        while (true)
        {
            // MainForm -> GameForm: kullanıcı, seviye, ayarlar
            using var game = new GameForm(_user, Levels.Get(level), _settings);
            if (game.ShowDialog(this) != DialogResult.OK || game.Result == null) return;

            // GameForm -> MainForm: oyun sonucu; veritabanına ve dosyaya kaydet
            var result = game.Result;
            int previousBest = Database.GetBestScore(_user.Id, level);
            Database.SaveScore(_user.Id, result);

            bool unlocked = false;
            if (result.Won && level == _user.MaxLevel && level < Levels.Count)
            {
                Database.UnlockLevel(_user.Id, level + 1);
                unlocked = true;
            }
            _user = Database.GetUser(_user.Id) ?? _user;
            TryLog(result);
            RefreshView();

            // MainForm -> ResultForm: sonuç, rekor/kilit bilgisi
            bool nextAvailable = level < Levels.Count && _user.MaxLevel > level;
            using var res = new ResultForm(_user, result, result.Score > previousBest, unlocked, nextAvailable, _theme);
            res.ShowDialog(this);

            if (res.Action == ResultAction.Retry) continue;
            if (res.Action == ResultAction.Next && nextAvailable) { level++; continue; }
            return;
        }
    }

    void TryLog(GameResult result)
    {
        try { FileService.AppendLog(_user, result); }
        catch (IOException) { /* günlük yazılamasa da oyun devam eder */ }
    }

    void OpenScoreboard()
    {
        using var f = new ScoreboardForm(_user, _settings);
        f.ShowDialog(this);
    }

    void OpenSettings()
    {
        using var f = new SettingsForm(_settings);
        if (f.ShowDialog(this) != DialogResult.OK) return;
        _settings = f.Settings;
        SettingsService.Save(_settings);
        ApplyTheme();
        RefreshView();
    }

    void ExportMyScores()
    {
        var scores = Database.GetScores(_user.Id);
        if (scores.Count == 0)
        {
            MessageBox.Show(this, "Henüz oynanmış oyun yok.", "Bilgi", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }
        using var dlg = new SaveFileDialog { Filter = "CSV dosyası (*.csv)|*.csv", FileName = $"skorlar_{_user.Username}.csv" };
        if (dlg.ShowDialog(this) != DialogResult.OK) return;
        try
        {
            FileService.ExportScoresCsv(dlg.FileName, scores);
            MessageBox.Show(this, $"{scores.Count} kayıt dışa aktarıldı.", "Bilgi", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, "Dosya yazılamadı: " + ex.Message, "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    void OpenLog()
    {
        if (!File.Exists(AppPaths.LogFile))
        {
            MessageBox.Show(this, "Henüz günlük dosyası oluşmadı. Bir oyun oyna!", "Bilgi", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }
        Process.Start(new ProcessStartInfo(AppPaths.LogFile) { UseShellExecute = true });
    }

    void OpenFolder() =>
        Process.Start(new ProcessStartInfo(AppPaths.Folder) { UseShellExecute = true });

    void ResetProgress()
    {
        var answer = MessageBox.Show(this, "Tüm skorların silinecek ve seviyeler yeniden kilitlenecek. Emin misin?",
            "İlerlemeyi sıfırla", MessageBoxButtons.YesNo, MessageBoxIcon.Warning);
        if (answer != DialogResult.Yes) return;
        Database.ResetProgress(_user.Id);
        _user = Database.GetUser(_user.Id) ?? _user;
        RefreshView();
    }

    void ShowHelp() => MessageBox.Show(this,
        "• Kartlara tıklayarak çevir, aynı şekil ve renkteki iki kartı eşleştir.\n" +
        "• Her eşleşme puan kazandırır; üst üste eşleşmeler kombo bonusu verir.\n" +
        "• Yanlış eşleşme 5 puan götürür.\n" +
        "• Tüm çiftleri süre dolmadan bulursan kalan saniye başına bonus alırsın.\n" +
        "• Bir seviyeyi kazanınca sıradaki seviye açılır; üst seviyelerde puan çarpanı artar.",
        "Nasıl Oynanır?", MessageBoxButtons.OK, MessageBoxIcon.Information);
}
