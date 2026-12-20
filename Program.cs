namespace HafizaOyunu;

static class Program
{
    [STAThread]
    static void Main()
    {
        ApplicationConfiguration.Initialize();
        Database.Init();
        var settings = SettingsService.Load();

        // Giriş -> Ana form döngüsü: "Çıkış Yap" seçilirse tekrar giriş ekranına dönülür.
        while (true)
        {
            using var login = new LoginForm(settings);
            if (login.ShowDialog() != DialogResult.OK || login.LoggedInUser == null) break;

            using var main = new MainForm(login.LoggedInUser, settings);
            Application.Run(main);
            if (!main.LoggedOut) break;
        }
    }
}
