using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using HastaneYonetimSistemi.Helpers;

namespace HastaneYonetimSistemi.Modules
{
    // Sekme değiştirildiğinde ComboBox ve tablolarını otomatik yenileyebilen ekranlar için arayüz
    public interface ISekmeYenilenebilir
    {
        void SekmeSecildi();
    }

    // Modern sekme çubuğu (Windows XP tarzı klasik TabControl yerine şık yuvarlatılmış sekme butonları)
    public class UcSekmeli : UserControl
    {
        private readonly Panel pnlTabBar;
        private readonly Panel pnlIcerik;
        private readonly List<(Button btn, UserControl ekran)> sekmelerList = new();
        private Button? aktifBtn;

        public UcSekmeli(params (string baslik, UserControl ekran)[] sekmeler)
        {
            this.BackColor = ThemeColors.ContentBg;

            pnlTabBar = new Panel
            {
                Dock = DockStyle.Top,
                Height = 46,
                BackColor = ThemeColors.ContentBg,
                Padding = new Padding(0, 0, 0, 8)
            };

            var pnlCizgi = new Panel
            {
                Dock = DockStyle.Bottom,
                Height = 1,
                BackColor = ThemeColors.GridLine
            };
            pnlTabBar.Controls.Add(pnlCizgi);

            var flow = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.LeftToRight,
                WrapContents = false,
                BackColor = Color.Transparent,
                Padding = new Padding(0),
                Margin = new Padding(0)
            };
            pnlTabBar.Controls.Add(flow);

            pnlIcerik = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = ThemeColors.ContentBg,
                Padding = new Padding(0, 8, 0, 0)
            };

            foreach (var (baslik, ekran) in sekmeler)
            {
                var btn = new Button
                {
                    Text = baslik,
                    UseMnemonic = false,
                    AutoSize = true,
                    AutoSizeMode = AutoSizeMode.GrowAndShrink,
                    MinimumSize = new Size(110, 34),
                    Padding = new Padding(14, 0, 14, 0),
                    Margin = new Padding(0, 0, 8, 0),
                    FlatStyle = FlatStyle.Flat,
                    Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
                    Cursor = Cursors.Hand,
                    Tag = "TabButton"
                };
                btn.FlatAppearance.BorderSize = 0;

                ekran.Dock = DockStyle.Fill;
                ekran.Visible = false;
                pnlIcerik.Controls.Add(ekran);

                var yerelEkran = ekran;
                btn.Click += (s, e) => SekmeAc(btn, yerelEkran);

                flow.Controls.Add(btn);
                sekmelerList.Add((btn, ekran));
            }

            this.Controls.Add(pnlIcerik);
            this.Controls.Add(pnlTabBar);

            if (sekmelerList.Count > 0)
                SekmeAc(sekmelerList[0].btn, sekmelerList[0].ekran, ilkAcilis: true);
        }

        private void SekmeAc(Button secilenBtn, UserControl secilenEkran, bool ilkAcilis = false)
        {
            aktifBtn = secilenBtn;

            foreach (var (btn, ekran) in sekmelerList)
            {
                bool aktif = btn == aktifBtn;
                btn.BackColor = aktif
                    ? ThemeColors.MenuActiveBg
                    : (ThemeColors.KoyuMod ? Color.FromArgb(30, 41, 59) : Color.FromArgb(226, 232, 240));
                btn.ForeColor = aktif ? Color.White : ThemeColors.TextDark;
                btn.FlatAppearance.MouseOverBackColor = aktif
                    ? ThemeColors.MenuActiveBg
                    : ThemeColors.RenkAyarla(btn.BackColor, ThemeColors.KoyuMod ? 16 : -14);
                ThemeColors.Yuvarlat(btn, 8);
                ekran.Visible = aktif;
            }

            secilenEkran.BringToFront();
            ThemeColors.ModernizeKontroller(secilenEkran);

            if (!ilkAcilis && secilenEkran is ISekmeYenilenebilir yenilenebilir)
                yenilenebilir.SekmeSecildi();
        }
    }
}
