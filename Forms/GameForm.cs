using System.Media;

namespace HafizaOyunu;

/// <summary>
/// Oyun ekranı. MainForm'dan kullanıcı, seviye ve ayarları alır;
/// bittiğinde sonucu <see cref="Result"/> özelliğiyle geri verir.
/// </summary>
public class GameForm : Form
{
    public GameResult? Result { get; private set; }

    readonly User _user;
    readonly LevelInfo _level;
    readonly AppSettings _settings;
    readonly AppTheme _theme;

    readonly Panel _board = new() { Dock = DockStyle.Fill };
    readonly Label _lblLevel = new(), _lblTime = new(), _lblMoves = new(), _lblScore = new(), _lblCombo = new();
    readonly ProgressBar _timeBar = new() { Dock = DockStyle.Top, Height = 10, Style = ProgressBarStyle.Continuous };
    readonly Label _lblStatus = new() { Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft, Font = new Font("Segoe UI", 11f) };
    readonly List<CardControl> _cards = new();

    readonly System.Windows.Forms.Timer _clock = new() { Interval = 1000 };
    readonly System.Windows.Forms.Timer _mismatchTimer = new() { Interval = 750 };
    readonly System.Windows.Forms.Timer _previewTimer = new();
    readonly System.Windows.Forms.Timer _endTimer = new() { Interval = 1300 };

    CardControl? _first, _mmA, _mmB;
    bool _locked = true, _running;
    int _score, _moves, _combo, _maxCombo, _pairsFound, _timeLeft;

    public GameForm(User user, LevelInfo level, AppSettings settings)
    {
        _user = user;
        _level = level;
        _settings = settings;
        _theme = Themes.Get(settings.Theme);
        _timeLeft = level.TimeLimit;

        Text = $"{level.Name} - {user.Username}";
        Font = new Font("Segoe UI", 10f);
        StartPosition = FormStartPosition.CenterParent;
        MinimumSize = new Size(640, 560);
        ClientSize = new Size(Math.Max(760, _level.Cols * 120), Math.Max(640, _level.Rows * 120 + 170));

        BuildLayout();
        BuildCards();
        UpdateHud();

        _clock.Tick += (_, _) => OnSecond();
        _mismatchTimer.Tick += (_, _) => HideMismatch();
        _previewTimer.Tick += (_, _) => EndPreview();
        _endTimer.Tick += (_, _) => { _endTimer.Stop(); DialogResult = DialogResult.OK; };
        _board.Resize += (_, _) => LayoutBoard();
        Shown += (_, _) => StartPreview();
        FormClosing += OnFormClosing;
    }

    void BuildLayout()
    {
        var top = new TableLayoutPanel
        {
            Dock = DockStyle.Top, Height = 82, ColumnCount = 5, RowCount = 1, Padding = new Padding(10, 8, 10, 4)
        };
        for (int i = 0; i < 5; i++) top.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 20));
        foreach (var (lbl, idx) in new[] { _lblLevel, _lblTime, _lblMoves, _lblScore, _lblCombo }.Select((l, i) => (l, i)))
        {
            lbl.Dock = DockStyle.Fill;
            lbl.TextAlign = ContentAlignment.MiddleCenter;
            lbl.Font = new Font("Segoe UI", 13f, FontStyle.Bold);
            top.Controls.Add(lbl, idx, 0);
        }

        var bottom = new TableLayoutPanel { Dock = DockStyle.Bottom, Height = 52, ColumnCount = 2, Padding = new Padding(12, 6, 12, 6) };
        bottom.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        bottom.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 140));
        var btnQuit = new Button { Text = "Vazgeç (Esc)", Dock = DockStyle.Fill };
        btnQuit.Click += (_, _) => Close();
        bottom.Controls.Add(_lblStatus, 0, 0);
        bottom.Controls.Add(btnQuit, 1, 0);
        CancelButton = btnQuit;

        _board.Padding = new Padding(6);

        // Dock sırası: son eklenen önce yerleşir -> Fill en başta eklenmeli
        Controls.Add(_board);
        Controls.Add(bottom);
        Controls.Add(_timeBar);
        Controls.Add(top);

        ThemeHelper.Apply(this, _theme);
        _board.BackColor = _theme.Back;
        _timeBar.Maximum = _level.TimeLimit;
        _timeBar.Value = _level.TimeLimit;
    }

    void BuildCards()
    {
        var ids = Enumerable.Range(0, _level.Pairs).SelectMany(i => new[] { i, i }).ToArray();
        Random.Shared.Shuffle(ids);
        foreach (int id in ids)
        {
            var card = new CardControl(id, _theme);
            card.Click += (_, _) => OnCardClick(card);
            _cards.Add(card);
            _board.Controls.Add(card);
        }
        LayoutBoard();
    }

    void LayoutBoard()
    {
        if (_cards.Count == 0) return;
        const int gap = 10;
        int availW = _board.ClientSize.Width - _board.Padding.Horizontal;
        int availH = _board.ClientSize.Height - _board.Padding.Vertical;
        int size = Math.Max(30, Math.Min((availW - gap * (_level.Cols - 1)) / _level.Cols,
                                          (availH - gap * (_level.Rows - 1)) / _level.Rows));
        int totalW = size * _level.Cols + gap * (_level.Cols - 1);
        int totalH = size * _level.Rows + gap * (_level.Rows - 1);
        int x0 = _board.Padding.Left + (availW - totalW) / 2;
        int y0 = _board.Padding.Top + (availH - totalH) / 2;

        for (int i = 0; i < _cards.Count; i++)
        {
            int row = i / _level.Cols, col = i % _level.Cols;
            _cards[i].SetBounds(x0 + col * (size + gap), y0 + row * (size + gap), size, size);
        }
    }

    // ---------- Oyun akışı ----------

    void StartPreview()
    {
        if (_settings.PreviewSeconds <= 0) { StartPlay(); return; }
        _locked = true;
        _lblStatus.Text = "Kartları ezberle...";
        foreach (var c in _cards) c.SetFaceUp(true);
        _previewTimer.Interval = _settings.PreviewSeconds * 1000;
        _previewTimer.Start();
    }

    void EndPreview()
    {
        _previewTimer.Stop();
        foreach (var c in _cards) c.SetFaceUp(false);
        StartPlay();
    }

    void StartPlay()
    {
        _locked = false;
        _running = true;
        _lblStatus.Text = "Eşleşen kartları bul!";
        _clock.Start();
    }

    void OnSecond()
    {
        _timeLeft--;
        UpdateHud();
        if (_timeLeft <= 0) Finish(won: false);
    }

    void OnCardClick(CardControl card)
    {
        if (_locked || !_running || card.IsFaceUp || card.IsMatched) return;
        card.SetFaceUp(true);

        if (_first == null) { _first = card; return; }

        _moves++;
        var a = _first;
        _first = null;

        if (a.PairId == card.PairId)
        {
            _combo++;
            _maxCombo = Math.Max(_maxCombo, _combo);
            _score += (100 + 50 * (_combo - 1)) * _level.MultiplierPercent / 100;
            _pairsFound++;
            a.SetMatched();
            card.SetMatched();
            Play(SystemSounds.Asterisk);
            _lblStatus.Text = _combo > 1 ? $"Harika! {_combo}x kombo" : "Eşleşti!";
            UpdateHud();
            if (_pairsFound == _level.Pairs) Finish(won: true);
        }
        else
        {
            _combo = 0;
            _score = Math.Max(0, _score - 5);
            _locked = true;
            _mmA = a;
            _mmB = card;
            _lblStatus.Text = "Olmadı, tekrar dene.";
            UpdateHud();
            _mismatchTimer.Start();
        }
    }

    void HideMismatch()
    {
        _mismatchTimer.Stop();
        _mmA?.SetFaceUp(false);
        _mmB?.SetFaceUp(false);
        _mmA = _mmB = null;
        if (_running) _locked = false;
    }

    void Finish(bool won)
    {
        if (!_running) return;
        _running = false;
        _locked = true;
        _clock.Stop();
        _mismatchTimer.Stop();

        int timeBonus = won ? _timeLeft * 5 : 0;
        Result = new GameResult
        {
            Level = _level.Number,
            Score = _score + timeBonus,
            Moves = _moves,
            SecondsUsed = _level.TimeLimit - Math.Max(0, _timeLeft),
            SecondsLeft = Math.Max(0, _timeLeft),
            Won = won,
            PairsFound = _pairsFound,
            TotalPairs = _level.Pairs,
            MaxCombo = _maxCombo,
        };

        if (won)
        {
            _lblStatus.Text = $"Tebrikler! Süre bonusu: +{timeBonus}";
            Play(SystemSounds.Exclamation);
        }
        else
        {
            _lblStatus.Text = "Süre doldu!";
            Play(SystemSounds.Hand);
            foreach (var c in _cards.Where(c => !c.IsMatched)) c.SetFaceUp(true);
        }
        _endTimer.Start();
    }

    void UpdateHud()
    {
        _lblLevel.Text = _level.Name;
        _lblTime.Text = $"Süre: {_timeLeft / 60}:{Math.Max(0, _timeLeft % 60):00}";
        _lblTime.ForeColor = _timeLeft <= 10 ? Color.FromArgb(255, 120, 120) : _theme.Text;
        _lblMoves.Text = $"Hamle: {_moves}";
        _lblScore.Text = $"Puan: {_score}";
        _lblCombo.Text = _combo > 1 ? $"Kombo x{_combo}" : "Kombo -";
        _timeBar.Value = Math.Clamp(_timeLeft, 0, _level.TimeLimit);
    }

    void Play(SystemSound sound)
    {
        if (_settings.Sound) sound.Play();
    }

    void OnFormClosing(object? sender, FormClosingEventArgs e)
    {
        // Oyun sürerken (sonuç yokken) kapatılırsa onay iste
        if (Result == null)
        {
            var answer = MessageBox.Show(this, "Oyundan çıkmak istiyor musun? Bu oyun kaydedilmeyecek.",
                "Oyundan çık", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
            if (answer != DialogResult.Yes) { e.Cancel = true; return; }
        }
        _clock.Stop(); _mismatchTimer.Stop(); _previewTimer.Stop(); _endTimer.Stop();
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _clock.Dispose(); _mismatchTimer.Dispose(); _previewTimer.Dispose(); _endTimer.Dispose();
        }
        base.Dispose(disposing);
    }
}
