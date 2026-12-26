namespace HafizaOyunu;

class GirisForm : Form
{
    public string Kullanici;

    readonly TextBox txtAd = new() { Location = new Point(30, 35), Width = 220 };
    readonly TextBox txtSifre = new() { Location = new Point(30, 90), Width = 220, UseSystemPasswordChar = true };

    public GirisForm()
    {
        Text = "Giriş";
        ClientSize = new Size(280, 180);
        StartPosition = FormStartPosition.CenterScreen;

        var btnGiris = new Button { Text = "Giriş Yap", Location = new Point(30, 130), Size = new Size(105, 30) };
        var btnKayit = new Button { Text = "Kayıt Ol", Location = new Point(145, 130), Size = new Size(105, 30) };
        btnGiris.Click += (s, e) => Giris();
        btnKayit.Click += (s, e) => Kayit();
        AcceptButton = btnGiris;

        Controls.Add(new Label { Text = "Kullanıcı adı", Location = new Point(30, 12), AutoSize = true });
        Controls.Add(txtAd);
        Controls.Add(new Label { Text = "Şifre", Location = new Point(30, 68), AutoSize = true });
        Controls.Add(txtSifre);
        Controls.Add(btnGiris);
        Controls.Add(btnKayit);
    }

    void Giris()
    {
        string ad = txtAd.Text.Trim();
        if (!Veritabani.GirisDogru(ad, txtSifre.Text))
        {
            MessageBox.Show("Kullanıcı adı veya şifre hatalı.");
            return;
        }
        Kullanici = ad;
        DialogResult = DialogResult.OK;
    }

    void Kayit()
    {
        string ad = txtAd.Text.Trim();
        if (ad == "" || txtSifre.Text == "")
            MessageBox.Show("Ad ve şifre boş olamaz.");
        else if (Veritabani.KullaniciVar(ad))
            MessageBox.Show("Bu ad zaten alınmış.");
        else
        {
            Veritabani.KayitOl(ad, txtSifre.Text);
            Giris();
        }
    }
}
