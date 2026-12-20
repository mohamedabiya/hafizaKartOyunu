namespace HafizaOyunu;

/// <summary>Giriş / kayıt formu. Başarılı girişte LoggedInUser dolar ve DialogResult.OK döner.</summary>
public class LoginForm : Form
{
    public User? LoggedInUser { get; private set; }

    readonly AppSettings _settings;
    readonly TextBox _txtUser = new() { MaxLength = 20 };
    readonly TextBox _txtPass = new() { UseSystemPasswordChar = true };
    readonly CheckBox _chkShow = new() { Text = "Şifreyi göster", AutoSize = true };
    readonly Label _lblMsg = new() { AutoSize = true, ForeColor = Color.FromArgb(255, 140, 140) };

    public LoginForm(AppSettings settings)
    {
        _settings = settings;
        var theme = Themes.Get(settings.Theme);

        Text = "Hafıza Kartı Eşleştirme - Giriş";
        Font = new Font("Segoe UI", 10f);
        BackColor = theme.Back;
        ForeColor = theme.Text;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        StartPosition = FormStartPosition.CenterScreen;
        AutoSize = true;
        AutoSizeMode = AutoSizeMode.GrowAndShrink;

        int u = Font.Height; // yazı yüksekliği: tüm ölçüler buna göre, böylece DPI'dan etkilenmez

        var tlp = new TableLayoutPanel
        {
            AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, ColumnCount = 1,
            Padding = new Padding(2 * u), Location = Point.Empty
        };

        tlp.Controls.Add(new Label
        {
            Text = "HAFIZA KARTI", Font = new Font("Segoe UI", 22f, FontStyle.Bold), ForeColor = theme.Accent,
            AutoSize = true, Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleCenter
        });
        tlp.Controls.Add(new Label
        {
            Text = "Eşleştirme Oyunu", Font = new Font("Segoe UI", 11f), AutoSize = true, Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleCenter, Margin = new Padding(0, 0, 0, u)
        });

        tlp.Controls.Add(new Label { Text = "Kullanıcı adı", AutoSize = true });
        _txtUser.Width = 16 * u;
        _txtUser.Text = settings.LastUsername;
        tlp.Controls.Add(_txtUser);

        tlp.Controls.Add(new Label { Text = "Şifre", AutoSize = true, Margin = new Padding(3, u / 2, 3, 0) });
        _txtPass.Width = 16 * u;
        tlp.Controls.Add(_txtPass);

        _chkShow.CheckedChanged += (_, _) => _txtPass.UseSystemPasswordChar = !_chkShow.Checked;
        tlp.Controls.Add(_chkShow);

        _lblMsg.MaximumSize = new Size(16 * u, 0);
        _lblMsg.MinimumSize = new Size(0, 2 * u);
        tlp.Controls.Add(_lblMsg);

        var btnLogin = new Button { Text = "Giriş Yap", Size = new Size(7 * u, 5 * u / 2) };
        var btnRegister = new Button { Text = "Kayıt Ol", Size = new Size(7 * u, 5 * u / 2) };
        ThemeHelper.StyleButton(btnLogin, theme, accent: true);
        ThemeHelper.StyleButton(btnRegister, theme);
        btnLogin.Click += (_, _) => DoLogin();
        btnRegister.Click += (_, _) => DoRegister();
        var buttons = new FlowLayoutPanel { AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, WrapContents = false };
        buttons.Controls.Add(btnLogin);
        buttons.Controls.Add(btnRegister);
        tlp.Controls.Add(buttons);

        AcceptButton = btnLogin;
        Controls.Add(tlp);
    }

    void DoLogin()
    {
        var user = Database.Login(_txtUser.Text, _txtPass.Text);
        if (user == null)
        {
            _lblMsg.Text = "Kullanıcı adı veya şifre hatalı.";
            _txtPass.SelectAll();
            _txtPass.Focus();
            return;
        }
        Finish(user);
    }

    void DoRegister()
    {
        var (ok, message) = Database.Register(_txtUser.Text, _txtPass.Text);
        if (!ok)
        {
            _lblMsg.Text = message;
            return;
        }
        // Kayıttan hemen sonra otomatik giriş
        var user = Database.Login(_txtUser.Text, _txtPass.Text);
        if (user != null) Finish(user);
    }

    void Finish(User user)
    {
        LoggedInUser = user;
        _settings.LastUsername = user.Username;
        SettingsService.Save(_settings);
        DialogResult = DialogResult.OK;
    }
}
