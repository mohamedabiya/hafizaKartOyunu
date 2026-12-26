using System.Data;
using System.Text;
using System.Windows.Forms.DataVisualization.Charting;

namespace HafizaOyunu;

class SkorForm : Form
{
    public SkorForm(string kullanici)
    {
        Text = "Skorum";
        ClientSize = new Size(260, 80);
        StartPosition = FormStartPosition.CenterScreen;

        // Kullanıcının skorları içinden en büyüğünü bul (hiç oyun yoksa 0)
        var skorlar = Veritabani.Skorlar(kullanici);
        int enYuksek = skorlar.Rows.Cast<DataRow>()
            .Select(r => (int)r["Puan"])
            .DefaultIfEmpty(0)
            .Max();

        Controls.Add(new Label
        {
            Text = $"{kullanici}, en yüksek puanın: {enYuksek}",
            Location = new Point(20, 30),
            AutoSize = true
        });
    }
}