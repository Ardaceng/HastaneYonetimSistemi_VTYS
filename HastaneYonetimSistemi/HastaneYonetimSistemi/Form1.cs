using HastaneYonetimSistemi.Helpers;
using HastaneYonetimSistemi.Modules;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace HastaneYonetimSistemi
{
    public partial class Form1 : Form
    {
        private const int SidebarGenisWidth = 260;
        private const int SidebarDarWidth = 68;

        private Panel pnlTopBar = null!, pnlSidebar = null!, pnlContent = null!, pnlStatusBar = null!;
        private Panel pnlSidebarHeader = null!, pnlAktifCizgi = null!, pnlAccentLine = null!;
        private Label lblLogo = null!, lblLogoAlt = null!, lblFooter = null!;
        private Button btnMenuToggle = null!;
        private Button? activeMenuButton;
        private readonly List<(Button btn, string ikon, string ad)> menuButonlari = new();
        private readonly ToolTip toolTip = new();
        private bool sidebarAcik = true;

        // Çerçevesiz formu üst bardan sürükleyebilmek için Win32 API
        [DllImport("user32.dll")] public static extern bool ReleaseCapture();
        [DllImport("user32.dll")] public static extern int SendMessage(IntPtr hWnd, int Msg, int wParam, int lParam);

        public Form1()
        {
            InitializeComponent();
            this.DoubleBuffered = true;
            BuildLayout();
        }

        private void BuildLayout()
        {
            // Form temel ayarları
            this.Text = "Hastane Bilgi Yönetim Sistemi";
            this.Size = new Size(1320, 780);
            this.StartPosition = FormStartPosition.CenterScreen;
            this.FormBorderStyle = FormBorderStyle.None;
            this.BackColor = ThemeColors.ContentBg;

            // 1. ÜST BAR + Medikal Teal ince vurgu çizgisi
            pnlTopBar = new Panel { Dock = DockStyle.Top, Height = 40, BackColor = ThemeColors.TopBarBg };
            pnlTopBar.MouseDown += (s, e) =>
            {
                if (e.Button == MouseButtons.Left) { ReleaseCapture(); SendMessage(Handle, 0xA1, 0x2, 0); }
            };

            pnlAccentLine = new Panel { Dock = DockStyle.Bottom, Height = 2, BackColor = ThemeColors.AccentTeal };
            pnlTopBar.Controls.Add(pnlAccentLine);

            var lblAppTitle = new Label
            {
                Text = "☾  HASTANE BİLGİ YÖNETİM SİSTEMİ",
                ForeColor = ThemeColors.TextLight,
                Font = new Font("Segoe UI", 10f, FontStyle.Bold),
                AutoSize = true,
                Location = new Point(16, 10)
            };

            var btnClose = CreateWindowButton("✕", ThemeColors.DeleteRed);
            btnClose.Click += (s, e) => Application.Exit();

            var btnMax = CreateWindowButton("☐", ThemeColors.MenuHoverBg);
            btnMax.Click += (s, e) => this.WindowState = this.WindowState == FormWindowState.Maximized ? FormWindowState.Normal : FormWindowState.Maximized;

            var btnMin = CreateWindowButton("—", ThemeColors.MenuHoverBg);
            btnMin.Click += (s, e) => this.WindowState = FormWindowState.Minimized;

            pnlTopBar.Controls.AddRange(new Control[] { lblAppTitle, btnMin, btnMax, btnClose });

            // 2. ALT DURUM ÇUBUĞU
            pnlStatusBar = new Panel { Dock = DockStyle.Bottom, Height = 26, BackColor = ThemeColors.TopBarBg };
            var lblStatus = new Label
            {
                Text = "HBYS v1.0  •  C# WinForms & PostgreSQL  ",
                ForeColor = Color.FromArgb(148, 163, 184),
                Font = new Font("Segoe UI", 8.5f),
                Dock = DockStyle.Right,
                AutoSize = true,
                Padding = new Padding(0, 5, 12, 0)
            };
            pnlStatusBar.Controls.Add(lblStatus);

            // 3. SOL MENÜ (AÇILIR / KAPANIR SIDEBAR)
            pnlSidebar = new Panel { Dock = DockStyle.Left, Width = SidebarGenisWidth, BackColor = ThemeColors.SidebarBg };

            // Sidebar üst başlık alanı (Logo + sağ üstte aç/kapa kare butonu)
            pnlSidebarHeader = new Panel { Dock = DockStyle.Top, Height = 78, BackColor = ThemeColors.SidebarBg };

            lblLogo = new Label
            {
                Text = "HBYS",
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 18f, FontStyle.Bold),
                AutoSize = true,
                Location = new Point(18, 14)
            };

            lblLogoAlt = new Label
            {
                Text = "Hastane Yönetimi",
                ForeColor = ThemeColors.AccentTeal,
                Font = new Font("Segoe UI", 8.5f, FontStyle.Bold),
                AutoSize = true,
                Location = new Point(20, 48)
            };

            // Menünün sağ üstündeki kare aç/kapa tuşu
            btnMenuToggle = new Button
            {
                Text = "☰",
                Size = new Size(36, 36),
                Location = new Point(SidebarGenisWidth - 48, 18),
                FlatStyle = FlatStyle.Flat,
                BackColor = ThemeColors.MenuHoverBg,
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 13f, FontStyle.Bold),
                Cursor = Cursors.Hand,
                TextAlign = ContentAlignment.MiddleCenter
            };
            btnMenuToggle.FlatAppearance.BorderSize = 0;
            btnMenuToggle.FlatAppearance.MouseOverBackColor = ThemeColors.AccentTeal;
            ThemeColors.Yuvarlat(btnMenuToggle, 8);
            toolTip.SetToolTip(btnMenuToggle, "Menüyü Daralt / Genişlet");
            btnMenuToggle.Click += (s, e) => SidebarToggle();

            pnlSidebarHeader.Controls.AddRange(new Control[] { lblLogo, lblLogoAlt, btnMenuToggle });

            // İnce ayırıcı çizgi
            var pnlSep = new Panel { Dock = DockStyle.Top, Height = 1, BackColor = Color.FromArgb(30, 41, 59) };

            lblFooter = new Label
            {
                Text = "Grup 1A • 3 Kişilik VTYS Projesi",
                ForeColor = Color.FromArgb(100, 116, 139),
                Font = new Font("Segoe UI", 8.5f),
                TextAlign = ContentAlignment.MiddleCenter,
                Dock = DockStyle.Bottom,
                Height = 38
            };
            pnlSidebar.Controls.Add(lblFooter);

            // Aktif butonun solundaki parlak turkuaz gösterge çubuğu
            pnlAktifCizgi = new Panel
            {
                Width = 4,
                Height = 52,
                BackColor = ThemeColors.AccentTeal,
                Visible = false
            };

            // Menü Butonları (Dock.Top ters sırada eklenir)
            (string ikon, string ad)[] menuItems = {
                ("⚙", "Ayarlar"),
                ("🏥", "Poliklinik & Personel"),
                ("💳", "Vezne & Faturalandırma"),
                ("🛏", "Yatan Hasta & Oda"),
                ("🩺", "Doktor Muayene"),
                ("📅", "Randevu İşlemleri"),
                ("👤", "Hasta Kabul & Kayıt")
            };

            Button? firstBtn = null;
            foreach (var (ikon, ad) in menuItems)
            {
                var btn = CreateMenuButton(ikon, ad);
                btn.Click += MenuButton_Click;
                pnlSidebar.Controls.Add(btn);
                menuButonlari.Add((btn, ikon, ad));
                toolTip.SetToolTip(btn, ad);
                if (ad == "Hasta Kabul & Kayıt") firstBtn = btn;
            }

            pnlSidebar.Controls.Add(pnlSep);
            pnlSidebar.Controls.Add(pnlSidebarHeader);
            pnlSidebar.Controls.Add(pnlAktifCizgi);
            pnlAktifCizgi.BringToFront();

            // 4. SAĞ İÇERİK PANELİ
            pnlContent = new Panel { Dock = DockStyle.Fill, BackColor = ThemeColors.ContentBg, Padding = new Padding(22) };

            this.Controls.Add(pnlContent);
            this.Controls.Add(pnlSidebar);
            this.Controls.Add(pnlStatusBar);
            this.Controls.Add(pnlTopBar);

            // Açılışta Hasta Kabul ekranını yükle
            if (firstBtn != null) MenuButton_Click(firstBtn, EventArgs.Empty);
        }

        // Sol menüyü açıp kapatan metot (Sağ üstteki kare tuşa basılınca çalışır)
        private void SidebarToggle()
        {
            sidebarAcik = !sidebarAcik;
            pnlSidebar.SuspendLayout();

            if (sidebarAcik)
            {
                pnlSidebar.Width = SidebarGenisWidth;
                lblLogo.Visible = true;
                lblLogoAlt.Visible = true;
                lblFooter.Visible = true;
                btnMenuToggle.Location = new Point(SidebarGenisWidth - 48, 18);

                foreach (var (btn, ikon, ad) in menuButonlari)
                {
                    btn.Text = $" {ikon}  {ad}";
                    btn.TextAlign = ContentAlignment.MiddleLeft;
                    btn.Padding = new Padding(10, 0, 0, 0);
                    btn.Font = new Font("Segoe UI", 9.8f, FontStyle.Regular);
                }
            }
            else
            {
                pnlSidebar.Width = SidebarDarWidth;
                lblLogo.Visible = false;
                lblLogoAlt.Visible = false;
                lblFooter.Visible = false;
                btnMenuToggle.Location = new Point((SidebarDarWidth - btnMenuToggle.Width) / 2, 18);

                foreach (var (btn, ikon, _) in menuButonlari)
                {
                    btn.Text = ikon;
                    btn.TextAlign = ContentAlignment.MiddleCenter;
                    btn.Padding = new Padding(0);
                    btn.Font = new Font("Segoe UI", 14f, FontStyle.Regular);
                }
            }

            pnlSidebar.ResumeLayout();
            if (activeMenuButton != null)
            {
                pnlAktifCizgi.Top = activeMenuButton.Top;
                pnlAktifCizgi.BringToFront();
            }
        }

        private Button CreateWindowButton(string text, Color hoverColor)
        {
            var btn = new Button
            {
                Text = text,
                Dock = DockStyle.Right,
                Width = 44,
                FlatStyle = FlatStyle.Flat,
                ForeColor = Color.White,
                BackColor = ThemeColors.TopBarBg,
                Font = new Font("Segoe UI", 10),
                Cursor = Cursors.Hand
            };
            btn.FlatAppearance.BorderSize = 0;
            btn.FlatAppearance.MouseOverBackColor = hoverColor;
            return btn;
        }

        private Button CreateMenuButton(string ikon, string text)
        {
            var btn = new Button
            {
                Text = $" {ikon}  {text}",
                Tag = text,
                UseMnemonic = false,
                Dock = DockStyle.Top,
                Height = 52,
                FlatStyle = FlatStyle.Flat,
                ForeColor = ThemeColors.TextLight,
                BackColor = ThemeColors.SidebarBg,
                Font = new Font("Segoe UI", 9.8f),
                TextAlign = ContentAlignment.MiddleLeft,
                Cursor = Cursors.Hand,
                Padding = new Padding(10, 0, 0, 0)
            };
            btn.FlatAppearance.BorderSize = 0;
            btn.FlatAppearance.MouseOverBackColor = ThemeColors.MenuHoverBg;
            return btn;
        }

        private void MenuButton_Click(object? sender, EventArgs e)
        {
            var clickedBtn = (Button)sender!;

            if (activeMenuButton != null)
            {
                activeMenuButton.BackColor = ThemeColors.SidebarBg;
                activeMenuButton.ForeColor = ThemeColors.TextLight;
            }

            activeMenuButton = clickedBtn;
            activeMenuButton.BackColor = ThemeColors.MenuActiveBg;
            activeMenuButton.ForeColor = Color.White;

            pnlAktifCizgi.Top = activeMenuButton.Top;
            pnlAktifCizgi.Left = 0;
            pnlAktifCizgi.Visible = true;
            pnlAktifCizgi.BringToFront();

            string moduleName = clickedBtn.Tag?.ToString() ?? "";

            // Modül yönlendirmeleri (Tüm 6 ana modül canlı PostgreSQL'e bağlıdır)
            if (moduleName == "Hasta Kabul & Kayıt")
                LoadModule(new UcHastaKabul());
            else if (moduleName == "Randevu İşlemleri")
                LoadModule(new UcRandevu());
            else if (moduleName == "Doktor Muayene")
                LoadModule(new UcSekmeli(
                    ("Muayene", new UcDoktorMuayene()),
                    ("İlaç Tanımları", Tanimlar.Ilac())));
            else if (moduleName == "Yatan Hasta & Oda")
                LoadModule(new UcSekmeli(
                    ("Yatış Kayıtları & Oda Yönetimi", new UcYatanHastaOda()),
                    ("Oda Tanımları", Tanimlar.Oda()),
                    ("Yatak Tanımları", Tanimlar.Yatak())));
            else if (moduleName == "Vezne & Faturalandırma")
                LoadModule(new UcSekmeli(
                    ("Fatura İşlemleri", new UcVezneFatura()),
                    ("Fiyat Tarifesi", Tanimlar.FiyatTarifesi())));
            else if (moduleName == "Poliklinik & Personel")
                LoadModule(new UcSekmeli(
                    ("Poliklinikler", Tanimlar.Poliklinik()),
                    ("Doktorlar", Tanimlar.Doktor()),
                    ("Diğer Personeller", Tanimlar.Personel()),
                    ("Doktor Nöbetleri", Tanimlar.Nobet())));
            else if (moduleName == "Ayarlar")
                LoadModule(new UcAyarlar(TemayiYenile));
        }

        private void TemayiYenile()
        {
            this.BackColor = ThemeColors.ContentBg;
            pnlContent.BackColor = ThemeColors.ContentBg;
            pnlAccentLine.BackColor = ThemeColors.AccentTeal;
            pnlAktifCizgi.BackColor = ThemeColors.AccentTeal;
            lblLogoAlt.ForeColor = ThemeColors.AccentTeal;
            btnMenuToggle.FlatAppearance.MouseOverBackColor = ThemeColors.AccentTeal;
            if (activeMenuButton != null)
            {
                activeMenuButton.BackColor = ThemeColors.MenuActiveBg;
                MenuButton_Click(activeMenuButton, EventArgs.Empty);
            }
        }

        private void LoadModule(UserControl module)
        {
            pnlContent.Controls.Clear();
            module.Dock = DockStyle.Fill;
            ThemeColors.ModernizeKontroller(module);
            pnlContent.Controls.Add(module);
        }

        private void Form1_Load(object sender, EventArgs e)
        {
        }
    }
}
