using System.Windows.Forms;

namespace HastaneYonetimSistemi.Modules
{
    // Bir menü başlığı altında birden fazla ekranı sekme olarak gösteren kutu.
    // Örn: "Randevu İşlemleri" -> [Randevular | Doktor Nöbetleri | Poliklinikler | Doktorlar]
    public class UcSekmeli : UserControl
    {
        public UcSekmeli(params (string baslik, UserControl ekran)[] sekmeler)
        {
            var tab = new TabControl { Dock = DockStyle.Fill, Font = new System.Drawing.Font("Segoe UI", 10f) };
            foreach (var (baslik, ekran) in sekmeler)
            {
                var page = new TabPage("  " + baslik + "  ");
                ekran.Dock = DockStyle.Fill;
                page.Controls.Add(ekran);
                tab.TabPages.Add(page);
            }
            this.Controls.Add(tab);
        }
    }
}
