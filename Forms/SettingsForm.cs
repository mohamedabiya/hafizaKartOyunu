namespace HafizaOyunu;

/// <summary>Ayarlar formu: MainForm'dan mevcut ayarları alır, kaydedilince yeni ayarları <see cref="Settings"/> ile döner.</summary>
public class SettingsForm : Form
{
    public AppSettings Settings { get; private set; }

    readonly ComboBox _cmbTheme = new() { DropDownStyle = ComboBoxStyle.DropDownList };
    readonly NumericUpDown _numPreview = new() { Minimum = 0, Maximum = 10 };
    readonly CheckBox _chkSound = new() { Text = "Ses efektleri açık", AutoSize = true };
    readonly Panel _swatch = new();

    public SettingsForm(AppSettings current)
    {
        Settings = current;
        var theme = Themes.Get(current.Theme);

        Text = "Ayarlar";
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

        tlp.Controls.Add(new Label { Text = "Tema", AutoSize = true });
        _cmbTheme.Width = 18 * u;
        _cmbTheme.Items.AddRange(Themes.All.Select(t => (object)t.Name).ToArray());
        _cmbTheme.SelectedItem = current.Theme;
        if (_cmbTheme.SelectedIndex < 0) _cmbTheme.SelectedIndex = 0;
        _cmbTheme.SelectedIndexChanged += (_, _) => _swatch.Invalidate();
        tlp.Controls.Add(_cmbTheme);

        _swatch.Size = new Size(18 * u, 3 * u / 2);
        _swatch.Paint += PaintSwatch;
        tlp.Controls.Add(_swatch);

        tlp.Controls.Add(new Label
        {
            Text = "Başlangıçta kartları göster\n(saniye, 0 = gösterme)", AutoSize = true, Margin = new Padding(3, u, 3, 3)
        });
        _numPreview.Width = 5 * u;
        _numPreview.Value = Math.Clamp(current.PreviewSeconds, 0, 10);
        tlp.Controls.Add(_numPreview);

        _chkSound.Checked = current.Sound;
        _chkSound.Margin = new Padding(3, u, 3, u);
        tlp.Controls.Add(_chkSound);

        var size = new Size(8 * u, 5 * u / 2);
        var btnSave = new Button { Text = "Kaydet", Size = size };
        var btnCancel = new Button { Text = "İptal", Size = size };
        ThemeHelper.StyleButton(btnSave, theme, accent: true);
        ThemeHelper.StyleButton(btnCancel, theme);
        btnSave.Click += (_, _) =>
        {
            Settings = new AppSettings
            {
                Theme = (string)_cmbTheme.SelectedItem!,
                PreviewSeconds = (int)_numPreview.Value,
                Sound = _chkSound.Checked,
                LastUsername = current.LastUsername,
            };
            DialogResult = DialogResult.OK;
        };
        btnCancel.Click += (_, _) => DialogResult = DialogResult.Cancel;
        var buttons = new FlowLayoutPanel { AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, WrapContents = false };
        buttons.Controls.Add(btnSave);
        buttons.Controls.Add(btnCancel);
        tlp.Controls.Add(buttons);

        AcceptButton = btnSave;
        CancelButton = btnCancel;
        Controls.Add(tlp);
    }

    void PaintSwatch(object? sender, PaintEventArgs e)
    {
        var t = Themes.Get((string?)_cmbTheme.SelectedItem ?? "Okyanus");
        var colors = new[] { t.Back, t.Panel, t.CardBack, t.Accent }.Concat(t.Palette).ToArray();
        int w = _swatch.Width / colors.Length;
        for (int i = 0; i < colors.Length; i++)
        {
            using var b = new SolidBrush(colors[i]);
            e.Graphics.FillRectangle(b, i * w, 0, w, _swatch.Height);
        }
    }
}
