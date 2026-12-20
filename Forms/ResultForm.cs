namespace HafizaOyunu;

/// <summary>Oyun sonucunu gösterir; seçilen sonraki adımı <see cref="Action"/> ile MainForm'a bildirir.</summary>
public class ResultForm : Form
{
    public ResultAction Action { get; private set; } = ResultAction.Menu;

    public ResultForm(User user, GameResult r, bool newBest, bool unlockedNext, bool nextAvailable, AppTheme theme)
    {
        Text = "Oyun Sonucu";
        Font = new Font("Segoe UI", 10.5f);
        BackColor = theme.Back;
        ForeColor = theme.Text;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        StartPosition = FormStartPosition.CenterParent;
        AutoSize = true;
        AutoSizeMode = AutoSizeMode.GrowAndShrink;

        int u = Font.Height;
        var tlp = new TableLayoutPanel
        {
            AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, ColumnCount = 1,
            Padding = new Padding(2 * u), Location = Point.Empty
        };

        Label Centered(string text, Font font, Color color) => new()
        {
            Text = text, Font = font, ForeColor = color, AutoSize = true, Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleCenter, MinimumSize = new Size(18 * u, 0)
        };

        tlp.Controls.Add(Centered(r.Won ? "TEBRİKLER!" : "SÜRE DOLDU", new Font("Segoe UI", 24f, FontStyle.Bold),
            r.Won ? theme.Accent : Color.FromArgb(255, 130, 130)));
        tlp.Controls.Add(Centered($"{r.Score} puan", new Font("Segoe UI", 28f, FontStyle.Bold), theme.Text));

        string badge = (newBest, unlockedNext) switch
        {
            (true, true) => $"Yeni rekor! Seviye {r.Level + 1} açıldı!",
            (true, false) => "Yeni kişisel rekor!",
            (false, true) => $"Seviye {r.Level + 1} açıldı!",
            _ => " ",
        };
        tlp.Controls.Add(Centered(badge, new Font("Segoe UI", 12f, FontStyle.Bold), theme.Accent));

        tlp.Controls.Add(new Label
        {
            Text = $"Oyuncu: {user.Username}\n" +
                   $"Seviye: {r.Level}\n" +
                   $"Eşleşme: {r.PairsFound}/{r.TotalPairs}\n" +
                   $"Hamle: {r.Moves}    En iyi kombo: x{r.MaxCombo}\n" +
                   $"Geçen süre: {r.SecondsUsed} sn",
            AutoSize = true, Anchor = AnchorStyles.None, Margin = new Padding(0, u, 0, u)
        });

        var size = new Size(9 * u, 5 * u / 2);
        var btnNext = new Button { Text = "Sonraki Seviye", Size = size, Enabled = r.Won && nextAvailable };
        var btnRetry = new Button { Text = "Tekrar Oyna", Size = size };
        var btnSave = new Button { Text = "Sonucu Kaydet (.txt)", Size = size };
        var btnMenu = new Button { Text = "Ana Menü", Size = size };
        ThemeHelper.StyleButton(btnNext, theme, accent: true);
        ThemeHelper.StyleButton(btnRetry, theme);
        ThemeHelper.StyleButton(btnSave, theme);
        ThemeHelper.StyleButton(btnMenu, theme);
        if (!btnNext.Enabled) btnNext.BackColor = Color.FromArgb(90, 90, 90);

        btnNext.Click += (_, _) => { Action = ResultAction.Next; DialogResult = DialogResult.OK; };
        btnRetry.Click += (_, _) => { Action = ResultAction.Retry; DialogResult = DialogResult.OK; };
        btnMenu.Click += (_, _) => { Action = ResultAction.Menu; DialogResult = DialogResult.OK; };
        btnSave.Click += (_, _) => SaveText(user, r);

        var grid = new TableLayoutPanel { AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, ColumnCount = 2, RowCount = 2, Anchor = AnchorStyles.None };
        grid.Controls.Add(btnNext, 0, 0);
        grid.Controls.Add(btnRetry, 1, 0);
        grid.Controls.Add(btnSave, 0, 1);
        grid.Controls.Add(btnMenu, 1, 1);
        tlp.Controls.Add(grid);

        CancelButton = btnMenu;
        Controls.Add(tlp);
    }

    void SaveText(User user, GameResult r)
    {
        using var dlg = new SaveFileDialog
        {
            Filter = "Metin dosyası (*.txt)|*.txt",
            FileName = $"sonuc_{user.Username}_seviye{r.Level}.txt"
        };
        if (dlg.ShowDialog(this) != DialogResult.OK) return;
        try
        {
            FileService.SaveResultText(dlg.FileName, user, r);
            MessageBox.Show(this, "Sonuç kaydedildi.", "Bilgi", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, "Dosya kaydedilemedi: " + ex.Message, "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }
}
