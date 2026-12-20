using System.Data;
using System.Windows.Forms.DataVisualization.Charting;

namespace HafizaOyunu;

/// <summary>Skor tablosu (DataGridView) ve grafikler (Chart). CSV dışa aktarma burada da yapılabilir.</summary>
public class ScoreboardForm : Form
{
    readonly User _user;
    readonly AppTheme _theme;

    readonly ComboBox _cmbLevel = new() { DropDownStyle = ComboBoxStyle.DropDownList };
    readonly CheckBox _chkAll = new() { Text = "Tüm oyuncular", AutoSize = true };
    readonly DataGridView _grid = new()
    {
        Dock = DockStyle.Fill, ReadOnly = true, AllowUserToAddRows = false, AllowUserToDeleteRows = false,
        RowHeadersVisible = false, SelectionMode = DataGridViewSelectionMode.FullRowSelect,
        AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill, BackgroundColor = Color.White
    };
    readonly Label _lblSummary = new() { AutoSize = true, Padding = new Padding(8, 6, 0, 0) };
    readonly Chart _lineChart = new() { Dock = DockStyle.Fill };
    readonly Chart _barChart = new() { Dock = DockStyle.Fill };
    List<ScoreRecord> _shown = new();

    public ScoreboardForm(User user, AppSettings settings)
    {
        _user = user;
        _theme = Themes.Get(settings.Theme);

        Text = "Skorlar ve Grafikler";
        Font = new Font("Segoe UI", 10f);
        ClientSize = new Size(900, 640);
        MinimumSize = new Size(720, 520);
        StartPosition = FormStartPosition.CenterParent;
        BackColor = _theme.Back;
        ForeColor = _theme.Text;

        var tabs = new TabControl { Dock = DockStyle.Fill };
        var tabTable = new TabPage("Skor Tablosu") { BackColor = _theme.Back };
        var tabChart = new TabPage("Grafikler") { BackColor = _theme.Back };
        tabs.TabPages.Add(tabTable);
        tabs.TabPages.Add(tabChart);
        Controls.Add(tabs);

        // --- Tablo sekmesi ---
        int u = Font.Height;
        _cmbLevel.Width = 9 * u;
        var filter = new FlowLayoutPanel
        {
            Dock = DockStyle.Top, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink,
            Padding = new Padding(6, 8, 6, 8), BackColor = _theme.Panel, WrapContents = false
        };
        _cmbLevel.Items.Add("Tüm seviyeler");
        for (int i = 1; i <= Levels.Count; i++) _cmbLevel.Items.Add($"Seviye {i}");
        _cmbLevel.SelectedIndex = 0;
        var btnExport = new Button { Text = "CSV'ye Aktar", Size = new Size(8 * u, 2 * u) };
        ThemeHelper.StyleButton(btnExport, _theme, accent: true);
        btnExport.Click += (_, _) => ExportCsv();
        _chkAll.ForeColor = _theme.Text;
        _chkAll.Margin = new Padding(12, 4, 12, 0);
        var lblLevel = new Label { Text = "Seviye:", AutoSize = true, Margin = new Padding(0, 4, 4, 0), ForeColor = _theme.Text };
        filter.Controls.AddRange(new Control[] { lblLevel, _cmbLevel, _chkAll, btnExport });
        _cmbLevel.SelectedIndexChanged += (_, _) => LoadAll();
        _chkAll.CheckedChanged += (_, _) => LoadAll();

        _lblSummary.ForeColor = _theme.Text;
        var summaryPanel = new Panel { Dock = DockStyle.Bottom, Height = 2 * u, BackColor = _theme.Panel };
        summaryPanel.Controls.Add(_lblSummary);

        tabTable.Controls.Add(_grid);
        tabTable.Controls.Add(summaryPanel);
        tabTable.Controls.Add(filter);

        // --- Grafik sekmesi ---
        var charts = new TableLayoutPanel { Dock = DockStyle.Fill, RowCount = 2, ColumnCount = 1 };
        charts.RowStyles.Add(new RowStyle(SizeType.Percent, 50));
        charts.RowStyles.Add(new RowStyle(SizeType.Percent, 50));
        charts.Controls.Add(_lineChart, 0, 0);
        charts.Controls.Add(_barChart, 0, 1);
        tabChart.Controls.Add(charts);

        SetupChart(_lineChart, "Son oyunlarımdaki puan değişimi", "Oyun", "Puan");
        SetupChart(_barChart, "Seviyelere göre en yüksek puan", "Seviye", "Puan");
        LoadAll();
    }

    void LoadAll()
    {
        LoadGrid();
        LoadCharts();
    }

    void LoadGrid()
    {
        int? level = _cmbLevel.SelectedIndex > 0 ? _cmbLevel.SelectedIndex : null;
        _shown = Database.GetScores(_chkAll.Checked ? null : _user.Id, level);

        var table = new DataTable();
        foreach (var col in new[] { "Oyuncu", "Seviye", "Puan", "Hamle", "Süre (sn)", "Sonuç", "Tarih" })
            table.Columns.Add(col, col is "Seviye" or "Puan" or "Hamle" or "Süre (sn)" ? typeof(int) : typeof(string));
        foreach (var s in _shown)
            table.Rows.Add(s.Username, s.Level, s.Score, s.Moves, s.Seconds, s.Won ? "Kazandı" : "Kaybetti", s.PlayedAt.ToString("dd.MM.yyyy HH:mm"));
        _grid.DataSource = table;

        int wins = _shown.Count(s => s.Won);
        int best = _shown.Count == 0 ? 0 : _shown.Max(s => s.Score);
        _lblSummary.Text = $"Toplam oyun: {_shown.Count}   |   Kazanılan: {wins}   |   En yüksek puan: {best}";
    }

    void LoadCharts()
    {
        // Çizgi grafik: kullanıcının son 30 oyunu (eskiden yeniye)
        var history = Database.GetScores(_user.Id).Take(30).Reverse().ToList();
        var line = _lineChart.Series["Puan"];
        line.Points.Clear();
        for (int i = 0; i < history.Count; i++)
            line.Points.AddXY(i + 1, history[i].Score);

        // Sütun grafik: seviye başına benim en iyi puanım ve genel en iyi puan
        var mine = Database.GetBestPerLevel(_user.Id);
        var all = Database.GetBestPerLevel();
        var sMine = _barChart.Series["Benim en iyim"];
        var sAll = _barChart.Series["Genel en iyi"];
        sMine.Points.Clear();
        sAll.Points.Clear();
        for (int lv = 1; lv <= Levels.Count; lv++)
        {
            AddBar(sMine, lv, mine.GetValueOrDefault(lv));
            AddBar(sAll, lv, all.GetValueOrDefault(lv));
        }
    }

    /// <summary>Sayısal X ile ekler (1..5); değeri 0 olan sütunun etiketini gizler.</summary>
    static void AddBar(Series series, int level, int value)
    {
        int idx = series.Points.AddXY(level, value);
        if (value == 0) series.Points[idx].Label = " ";
    }

    void SetupChart(Chart chart, string title, string xTitle, string yTitle)
    {
        chart.BackColor = _theme.Panel;
        var area = new ChartArea("main") { BackColor = Color.Transparent };
        foreach (var axis in new[] { area.AxisX, area.AxisY })
        {
            axis.LabelStyle.ForeColor = _theme.Text;
            axis.LineColor = Color.FromArgb(150, _theme.Text);
            axis.MajorGrid.LineColor = Color.FromArgb(50, _theme.Text);
            axis.TitleForeColor = _theme.Text;
            axis.LabelStyle.Font = new Font("Segoe UI", 9f);
            axis.TitleFont = new Font("Segoe UI", 9f);
        }
        area.AxisX.Title = xTitle;
        area.AxisY.Title = yTitle;
        area.AxisX.MajorGrid.Enabled = false;
        if (chart == _barChart)
        {
            // Sütunlar için kategori etiketleri: "Seviye 1" ... "Seviye 5"
            area.AxisX.Minimum = 0.5;
            area.AxisX.Maximum = Levels.Count + 0.5;
            area.AxisX.Interval = 1;
            for (int lv = 1; lv <= Levels.Count; lv++)
                area.AxisX.CustomLabels.Add(lv - 0.5, lv + 0.5, $"Seviye {lv}");
        }
        chart.ChartAreas.Add(area);

        chart.Titles.Add(new Title(title, Docking.Top, new Font("Segoe UI", 12f, FontStyle.Bold), _theme.Text));
        chart.Legends.Add(new Legend("legend") { BackColor = Color.Transparent, ForeColor = _theme.Text, Docking = Docking.Bottom });

        if (chart == _lineChart)
        {
            chart.Series.Add(new Series("Puan")
            {
                ChartType = SeriesChartType.Line, BorderWidth = 3, Color = _theme.Accent,
                MarkerStyle = MarkerStyle.Circle, MarkerSize = 8, MarkerColor = _theme.Accent,
                IsValueShownAsLabel = true, LabelForeColor = _theme.Text
            });
            chart.Legends[0].Enabled = false;
        }
        else
        {
            chart.Series.Add(new Series("Benim en iyim")
            {
                ChartType = SeriesChartType.Column, Color = _theme.Accent,
                IsValueShownAsLabel = true, LabelForeColor = _theme.Text
            });
            chart.Series.Add(new Series("Genel en iyi")
            {
                ChartType = SeriesChartType.Column, Color = _theme.CardBack,
                IsValueShownAsLabel = true, LabelForeColor = _theme.Text
            });
        }
    }

    void ExportCsv()
    {
        if (_shown.Count == 0)
        {
            MessageBox.Show(this, "Dışa aktarılacak kayıt yok.", "Bilgi", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }
        using var dlg = new SaveFileDialog { Filter = "CSV dosyası (*.csv)|*.csv", FileName = $"skorlar_{_user.Username}.csv" };
        if (dlg.ShowDialog(this) != DialogResult.OK) return;
        try
        {
            FileService.ExportScoresCsv(dlg.FileName, _shown);
            MessageBox.Show(this, $"{_shown.Count} kayıt dışa aktarıldı.", "Bilgi", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, "Dosya yazılamadı: " + ex.Message, "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }
}
