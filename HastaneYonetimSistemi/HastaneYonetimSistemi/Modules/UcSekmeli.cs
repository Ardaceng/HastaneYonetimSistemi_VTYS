using System.Windows.Forms;

namespace HastaneYonetimSistemi.Modules
{
    // Sekme değiştirildiğinde ComboBox ve tablolarını otomatik yenileyebilen ekranlar için arayüz
    public interface ISekmeYenilenebilir
    {
        void SekmeSecildi();
    }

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

            // Kullanıcı başka bir sekmeye geçtiğinde (ör: Poliklinik ekleyip Doktorlar veya Randevular'a geçince) listeleri tazele
            tab.SelectedIndexChanged += (s, e) =>
            {
                if (tab.SelectedTab?.Controls.Count > 0 && tab.SelectedTab.Controls[0] is ISekmeYenilenebilir yenilenebilir)
                    yenilenebilir.SekmeSecildi();
            };

            this.Controls.Add(tab);
        }
    }
}
