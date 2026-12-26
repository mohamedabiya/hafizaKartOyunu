namespace HafizaOyunu;

static class Program
{
    [STAThread]
    static void Main()
    {
        Application.EnableVisualStyles();
        Veritabani.Kur();

        // Önce giriş formu açılır, giriş başarılıysa ana forma geçilir
        var giris = new GirisForm();
        if (giris.ShowDialog() == DialogResult.OK)
            Application.Run(new AnaForm(giris.Kullanici));
    }
}
