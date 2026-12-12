using HastaneYonetimSistemi.Helpers;
using HastaneYonetimSistemi.Modules;
using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace HastaneYonetimSistemi
{
    public partial class Form1 : Form
    {
        private Panel pnlTopBar, pnlSidebar, pnlContent, pnlStatusBar;
        private Button activeMenuButton;

        // Çerçevesiz formu üst bardan sürükleyebilmek için Win32 API
        [DllImport("user32.dll")] public static extern bool ReleaseCapture();
        [DllImport("user32.dll")] public static extern int SendMessage(IntPtr hWnd, int Msg, int wParam, int lParam);

        public Form1()
        {
            InitializeComponent();
            BuildLayout();
        }

        private void BuildLayout()
        {
            // Form temel ayarları
            this.Text = "Hastane Bilgi Yönetim Sistemi";
            this.Size = new Size(1280, 760);
            this.StartPosition = FormStartPosition.CenterScreen;
            this.FormBorderStyle = FormBorderStyle.None;
            this.BackColor = ThemeColors.ContentBg;

            // 1. ÜST BAR
            pnlTopBar = new Panel { Dock = DockStyle.Top, Height = 38, BackColor = ThemeColors.TopBarBg };
            pnlTopBar.MouseDown += (s, e) =>
            {
                if (e.Button == MouseButtons.Left) { ReleaseCapture(); SendMessage(Handle, 0xA1, 0x2, 0); }
            };

            var lblAppTitle = new Label
            {
                Text = "HASTANE BİLGİ YÖNETİM SİSTEMİ",
                ForeColor = ThemeColors.TextLight,
                Font = new Font("Segoe UI", 10, FontStyle.Bold),
                AutoSize = true,
                Location = new Point(15, 9)
            };

            var btnClose = CreateWindowButton("✕", Color.FromArgb(192, 57, 43));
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
                Text = "C# WinForms - PostgreSQL  ",
                ForeColor = Color.LightGray,
                Font = new Font("Segoe UI", 8.5f),
                Dock = DockStyle.Right,
                AutoSize = true,
                Padding = new Padding(0, 5, 10, 0)
            };
            pnlStatusBar.Controls.Add(lblStatus);

            // 3. SOL MENÜ (SIDEBAR)
            pnlSidebar = new Panel { Dock = DockStyle.Left, Width = 240, BackColor = ThemeColors.SidebarBg };

            var lblLogo = new Label
            {
                Text = "HBYS v1.0",
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 18, FontStyle.Bold),
                TextAlign = ContentAlignment.MiddleCenter,
                Dock = DockStyle.Top,
                Height = 80
            };

            var lblFooter = new Label
            {
                Text = "Grup 1A - 3 Kişilik Proje",
                ForeColor = Color.Gray,
                Font = new Font("Segoe UI", 9),
                TextAlign = ContentAlignment.MiddleCenter,
                Dock = DockStyle.Bottom,
                Height = 40
            };

            pnlSidebar.Controls.Add(lblFooter);

            // Menü Butonları (Dock.Top ters sırada eklenir)
            string[] menuItems = {
                "Poliklinik & Personel",
                "Vezne & Faturalandırma",
                "Yatan Hasta & Oda",
                "Doktor Muayene",
                "Randevu İşlemleri",
                "Hasta Kabul & Kayıt"
            };

            Button firstBtn = null;
            foreach (var item in menuItems)
            {
                var btn = CreateMenuButton(item);
                btn.Click += MenuButton_Click;
                pnlSidebar.Controls.Add(btn);
                if (item == "Hasta Kabul & Kayıt") firstBtn = btn;
            }

            pnlSidebar.Controls.Add(lblLogo);

            // 4. SAĞ İÇERİK PANELİ
            pnlContent = new Panel { Dock = DockStyle.Fill, BackColor = ThemeColors.ContentBg, Padding = new Padding(25) };

            // Kontrolleri forma ekleme sırası Dock için önemlidir
            this.Controls.Add(pnlContent);
            this.Controls.Add(pnlSidebar);
            this.Controls.Add(pnlStatusBar);
            this.Controls.Add(pnlTopBar);

            // Açılışta Hasta Kabul ekranını yükle
            if (firstBtn != null) MenuButton_Click(firstBtn, EventArgs.Empty);
        }

        private Button CreateWindowButton(string text, Color hoverColor)
        {
            var btn = new Button
            {
                Text = text,
                Dock = DockStyle.Right,
                Width = 42,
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

        private Button CreateMenuButton(string text)
        {
            var btn = new Button
            {
                Text = "   " + text,
                Tag = text,
                Dock = DockStyle.Top,
                Height = 52,
                FlatStyle = FlatStyle.Flat,
                ForeColor = ThemeColors.TextLight,
                BackColor = ThemeColors.SidebarBg,
                Font = new Font("Segoe UI", 10.5f),
                TextAlign = ContentAlignment.MiddleLeft,
                Cursor = Cursors.Hand,
                Padding = new Padding(12, 0, 0, 0)
            };
            btn.FlatAppearance.BorderSize = 0;
            btn.FlatAppearance.MouseOverBackColor = ThemeColors.MenuHoverBg;
            return btn;
        }

        private void MenuButton_Click(object sender, EventArgs e)
        {
            var clickedBtn = (Button)sender;

            // Önceki aktif butonun rengini sıfırla
            if (activeMenuButton != null)
                activeMenuButton.BackColor = ThemeColors.SidebarBg;

            activeMenuButton = clickedBtn;
            activeMenuButton.BackColor = ThemeColors.MenuActiveBg;

            string moduleName = clickedBtn.Tag.ToString();

            // Modül yönlendirmeleri (Diğer arkadaşlar kendi UserControl'lerini buraya bağlayacak)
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
            else
                LoadPlaceholder(moduleName);
        }

        private void LoadModule(UserControl module)
        {
            pnlContent.Controls.Clear();
            module.Dock = DockStyle.Fill;
            pnlContent.Controls.Add(module);
        }

        private void LoadPlaceholder(string title)
        {
            pnlContent.Controls.Clear();
            var lbl = new Label
            {
                Text = $"{title}\n(Bu ekran diğer ekip arkadaşı tarafından UserControl olarak eklenecek)",
                Font = new Font("Segoe UI", 14, FontStyle.Bold),
                ForeColor = Color.Gray,
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleCenter
            };
            pnlContent.Controls.Add(lbl);
        }

        private void Form1_Load(object sender, EventArgs e)
        {

        }
    }
}