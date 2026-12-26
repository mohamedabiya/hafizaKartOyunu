namespace HafizaOyunu;

class AnaForm : Form
{
    readonly string kullanici;
    readonly Button[] seviyeler = new Button[5];

    public AnaForm(string ad)
    {
        kullanici = ad;
        Text = "Hafıza Oyunu - " + ad;
        ClientSize = new Size(260, 290);
        StartPosition = FormStartPosition.CenterScreen;

        var menu = new MenuStrip();
        menu.Items.Add("Skorlar", null, (s, e) => new SkorForm(kullanici).ShowDialog());
        menu.Items.Add("Çıkış", null, (s, e) => Close());

        for (int i = 0; i < 5; i++)
        {
            int no = i + 1;
            seviyeler[i] = new Button { Text = "Seviye " + no, Location = new Point(30, 45 + i * 45), Size = new Size(200, 35) };
            seviyeler[i].Click += (s, e) => Oyna(no);
            Controls.Add(seviyeler[i]);
        }

        Controls.Add(menu);
        MainMenuStrip = menu;
        Yenile();
    }

    void Yenile()
    {
        int acik = Veritabani.AcikSeviye(kullanici);
        for (int i = 0; i < 5; i++)
            seviyeler[i].Enabled = i < acik;
    }

    void Oyna(int seviye)
    {
        // Seviye bilgisi oyun formuna gönderilir
        var oyun = new OyunForm(seviye);
        if (oyun.ShowDialog() != DialogResult.OK) return;   // yarıda bırakıldı

        // Oyun formundan dönen sonuç kaydedilir
        Veritabani.SkorEkle(kullanici, seviye, oyun.Puan);
        if (oyun.Kazandi && seviye < 5) Veritabani.SeviyeAc(kullanici, seviye + 1);

        Yenile();
    }
}
