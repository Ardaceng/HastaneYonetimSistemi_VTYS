using System;
using System.Drawing;
using System.Windows.Forms;
using HastaneYonetimSistemi.Helpers;

namespace HastaneYonetimSistemi.Modules
{
    public class UcAyarlar : UserControl
    {
        private readonly Action temaYenile;
        private Label lblDbDurum = null!;

        public UcAyarlar(Action temaYenile)
        {
            this.temaYenile = temaYenile;
            this.BackColor = ThemeColors.ContentBg;
            BuildUI();
        }

        private void BuildUI()
        {
            var pnlHeader = new Panel { Dock = DockStyle.Top, Height = 56 };
            pnlHeader.Controls.Add(new Label
            {
                Text = "AYARLAR",
                Font = new Font("Segoe UI", 16f, FontStyle.Bold),
                ForeColor = ThemeColors.TextDark,
                AutoSize = true,
                Location = new Point(0, 10)
            });

            var pnlBody = new Panel { Dock = DockStyle.Fill, AutoScroll = true, Padding = new Padding(0, 10, 0, 0) };
            int y = 8;

            // --- KART 1: GÖRÜNÜM TEMASI (AÇIK / KOYU) ---
            var cardTema = KartOlustur("Görünüm Teması", "Uygulama genelinde açık veya koyu renk modunu seçin.", ref y, 130);

            var btnAcik = ButonOlustur("☀  Açık Tema", ThemeColors.KoyuMod ? ThemeColors.MenuHoverBg : ThemeColors.MenuActiveBg, 175, 42);
            btnAcik.Location = new Point(22, 68);
            btnAcik.Click += (s, e) =>
            {
                ThemeColors.TemaAyarla(false);
                temaYenile();
            };

            var btnKoyu = ButonOlustur("☾  Koyu Tema", ThemeColors.KoyuMod ? ThemeColors.MenuActiveBg : ThemeColors.DarkButton, 175, 42);
            btnKoyu.Location = new Point(212, 68);
            btnKoyu.Click += (s, e) =>
            {
                ThemeColors.TemaAyarla(true);
                temaYenile();
            };

            cardTema.Controls.AddRange(new Control[] { btnAcik, btnKoyu });
            pnlBody.Controls.Add(cardTema);

            // --- KART 2: VURGU RENGİ ---
            var cardVurgu = KartOlustur("Menü Vurgu Rengi", "Üst çizgi ve aktif menü rengini hastane konseptine göre değiştirin.", ref y, 130);

            var btnTeal = ButonOlustur("Medikal Turkuaz", Color.FromArgb(17, 94, 89), 165, 40);
            btnTeal.Location = new Point(22, 68);
            btnTeal.Click += (s, e) =>
            {
                ThemeColors.VurguRengiAyarla(Color.FromArgb(20, 184, 166), Color.FromArgb(17, 94, 89));
                temaYenile();
            };

            var btnMavi = ButonOlustur("Klinik Mavi", Color.FromArgb(30, 64, 175), 155, 40);
            btnMavi.Location = new Point(202, 68);
            btnMavi.Click += (s, e) =>
            {
                ThemeColors.VurguRengiAyarla(Color.FromArgb(59, 130, 246), Color.FromArgb(30, 64, 175));
                temaYenile();
            };

            var btnZumrut = ButonOlustur("Zümrüt Yeşili", Color.FromArgb(6, 95, 70), 155, 40);
            btnZumrut.Location = new Point(372, 68);
            btnZumrut.Click += (s, e) =>
            {
                ThemeColors.VurguRengiAyarla(Color.FromArgb(16, 185, 129), Color.FromArgb(6, 95, 70));
                temaYenile();
            };

            cardVurgu.Controls.AddRange(new Control[] { btnTeal, btnMavi, btnZumrut });
            pnlBody.Controls.Add(cardVurgu);

            // --- KART 3: VERİTABANI DURUMU ---
            var cardDb = KartOlustur("Veritabanı Bağlantısı", "PostgreSQL canlı bağlantısını ve aktif tablo sayısını kontrol edin.", ref y, 130);

            var btnTest = ButonOlustur("Bağlantıyı Test Et", ThemeColors.SaveGreen, 175, 40);
            btnTest.Location = new Point(22, 68);
            btnTest.Click += BtnTest_Click;

            lblDbDurum = new Label
            {
                Text = "Durum: Kontrol edilmedi",
                Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
                ForeColor = Color.Gray,
                AutoSize = true,
                Location = new Point(214, 78)
            };

            cardDb.Controls.AddRange(new Control[] { btnTest, lblDbDurum });
            pnlBody.Controls.Add(cardDb);

            this.Controls.Add(pnlBody);
            this.Controls.Add(pnlHeader);
        }

        private void BtnTest_Click(object? sender, EventArgs e)
        {
            try
            {
                object? tabloSayisi = DbHelper.TekDegerAl(
                    "SELECT COUNT(*) FROM information_schema.tables WHERE table_schema = 'public' AND table_type = 'BASE TABLE';");
                lblDbDurum.Text = $"Bağlantı Başarılı • PostgreSQL (hastane_db) • {tabloSayisi} Aktif Tablo";
                lblDbDurum.ForeColor = ThemeColors.SaveGreen;
            }
            catch (Exception ex)
            {
                lblDbDurum.Text = "Bağlantı Hatası: " + ex.Message;
                lblDbDurum.ForeColor = ThemeColors.DeleteRed;
            }
        }

        private Panel KartOlustur(string baslik, string aciklama, ref int y, int yukseklik)
        {
            var card = new Panel
            {
                Tag = "Card",
                BackColor = ThemeColors.CardBg,
                Location = new Point(0, y),
                Size = new Size(640, yukseklik)
            };
            ThemeColors.Yuvarlat(card, 10);

            card.Controls.Add(new Label
            {
                Text = baslik,
                Font = new Font("Segoe UI", 11.5f, FontStyle.Bold),
                ForeColor = ThemeColors.TextDark,
                AutoSize = true,
                Location = new Point(22, 16)
            });

            card.Controls.Add(new Label
            {
                Text = aciklama,
                Font = new Font("Segoe UI", 9f),
                ForeColor = Color.FromArgb(148, 163, 184),
                AutoSize = true,
                Location = new Point(22, 40)
            });

            y += yukseklik + 18;
            return card;
        }

        private static Button ButonOlustur(string text, Color bg, int w, int h)
        {
            var b = new Button
            {
                Text = text,
                BackColor = bg,
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
                Size = new Size(w, h),
                Cursor = Cursors.Hand
            };
            b.FlatAppearance.BorderSize = 0;
            return b;
        }
    }
}
