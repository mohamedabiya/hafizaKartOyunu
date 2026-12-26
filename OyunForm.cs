namespace HafizaOyunu;

class OyunForm : Form
{
    public int Puan;  
    public bool Kazandi;

    readonly Label bilgi = new() { Location = new Point(10, 10), AutoSize = true };
    readonly System.Windows.Forms.Timer saat = new() { Interval = 1000 };

    Button ilk;            // ilk açılan kart
    bool bekle;            // yanlış eşleşmede tıklamayı engeller
    int kalanCift, sure;

    public OyunForm(int seviye)
    {
        // Her seviyenin satır, sütun ve süre değeri
        int[] satirlar = { 3, 4, 4, 4, 5 };
        int[] sutunlar = { 4, 4, 5, 6, 6 };
        int[] sureler = { 90, 100, 110, 120, 150 };

        int satir = satirlar[seviye - 1], sutun = sutunlar[seviye - 1];
        sure = sureler[seviye - 1];
        kalanCift = satir * sutun / 2;

        Text = "Seviye " + seviye;
        ClientSize = new Size(sutun * 90 + 10, satir * 90 + 45);
        StartPosition = FormStartPosition.CenterScreen;
        Controls.Add(bilgi);

        // Her sembolden iki tane alınır ve karıştırılır
        string semboller = "★♥♦♣♠●■▲☀☂♫✿☎✉⚓";
        var kartlar = semboller.Substring(0, kalanCift);
        var karisik = (kartlar + kartlar).OrderBy(x => Random.Shared.Next()).ToArray();

        // Kartlar (düğmeler) ekrana dizilir
        for (int i = 0; i < karisik.Length; i++)
        {
            var kart = new Button
            {
                Text = "?",
                Tag = karisik[i].ToString(),   // kartın gizli sembolü
                Font = new Font("Segoe UI Symbol", 24),
                Size = new Size(80, 80),
                Location = new Point(10 + i % sutun * 90, 40 + i / sutun * 90)
            };
            kart.Click += KartTikla;
            Controls.Add(kart);
        }

        saat.Tick += SaniyeGecti;
        saat.Start();
        FormClosed += (s, e) => saat.Dispose();
        BilgiYaz();
    }

    void BilgiYaz() => bilgi.Text = $"Süre: {sure}     Puan: {Puan}";

    void SaniyeGecti(object s, EventArgs e)
    {
        sure--;
        BilgiYaz();
        if (sure == 0) Bitir("Süre doldu!");
    }

    async void KartTikla(object s, EventArgs e)
    {
        var kart = (Button)s;
        if (bekle || kart.Text != "?") return;
        kart.Text = (string)kart.Tag;          // kartı aç

        if (ilk == null) { ilk = kart; return; }

        if (ilk.Text == kart.Text)             // eşleşti
        {
            Puan += 100;
            kalanCift--;
            ilk = null;
            BilgiYaz();
            if (kalanCift == 0)
            {
                Kazandi = true;
                Puan += sure * 5;              // süre bonusu
                Bitir("Tebrikler!");
            }
        }
        else                                   // eşleşmedi
        {
            Puan = Math.Max(0, Puan - 5);
            BilgiYaz();
            bekle = true;
            await Task.Delay(700);
            ilk.Text = "?";
            kart.Text = "?";
            ilk = null;
            bekle = false;
        }
    }

    void Bitir(string mesaj)
    {
        saat.Stop();
        MessageBox.Show($"{mesaj}\nPuan: {Puan}");
        DialogResult = DialogResult.OK;        // formu kapatır
    }
}
