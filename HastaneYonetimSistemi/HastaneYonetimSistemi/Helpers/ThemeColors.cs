using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace HastaneYonetimSistemi.Helpers
{
    public static class ThemeColors
    {
        [DllImport("uxtheme.dll", ExactSpelling = true, CharSet = CharSet.Unicode)]
        private static extern int SetWindowTheme(IntPtr hwnd, string? pszSubAppName, string? pszSubIdList);

        public static bool KoyuMod { get; private set; } = false;

        // Sabit Koyu Üst Bar & Sidebar Tonları
        public static Color TopBarBg = Color.FromArgb(11, 18, 32);
        public static Color SidebarBg = Color.FromArgb(15, 23, 42);
        public static Color MenuActiveBg = Color.FromArgb(17, 94, 89);
        public static Color MenuHoverBg = Color.FromArgb(30, 41, 59);
        public static Color AccentTeal = Color.FromArgb(20, 184, 166);

        // Dinamik İçerik Alanı Tonları (Açık / Koyu Tema ile değişir)
        public static Color ContentBg = Color.FromArgb(241, 245, 249);
        public static Color CardBg = Color.White;
        public static Color InputBg = Color.White;
        public static Color DarkButton = Color.FromArgb(30, 58, 95);
        public static Color SaveGreen = Color.FromArgb(5, 150, 105);
        public static Color DeleteRed = Color.FromArgb(220, 38, 38);
        public static Color TextLight = Color.FromArgb(241, 245, 249);
        public static Color TextDark = Color.FromArgb(15, 23, 42);
        public static Color GridBg = Color.White;
        public static Color GridAltRow = Color.FromArgb(248, 250, 252);
        public static Color GridLine = Color.FromArgb(226, 232, 240);
        public static Color GridSelectionBg = Color.FromArgb(204, 251, 241);
        public static Color GridSelectionFg = Color.FromArgb(15, 23, 42);

        public static void TemaAyarla(bool koyu)
        {
            KoyuMod = koyu;
            if (koyu)
            {
                ContentBg = Color.FromArgb(17, 24, 39);       // Slate-900/Gray-900
                CardBg = Color.FromArgb(30, 41, 59);          // Slate-800
                InputBg = Color.FromArgb(30, 41, 59);
                TextDark = Color.FromArgb(241, 245, 249);     // Açık metin
                GridBg = Color.FromArgb(22, 31, 46);
                GridAltRow = Color.FromArgb(30, 41, 59);
                GridLine = Color.FromArgb(51, 65, 85);
                GridSelectionBg = MenuActiveBg;
                GridSelectionFg = Color.White;
            }
            else
            {
                ContentBg = Color.FromArgb(241, 245, 249);
                CardBg = Color.White;
                InputBg = Color.White;
                TextDark = Color.FromArgb(15, 23, 42);
                GridBg = Color.White;
                GridAltRow = Color.FromArgb(248, 250, 252);
                GridLine = Color.FromArgb(226, 232, 240);
                GridSelectionBg = Color.FromArgb(204, 251, 241);
                GridSelectionFg = Color.FromArgb(15, 23, 42);
            }
        }

        public static void VurguRengiAyarla(Color vurgu, Color aktifMenu)
        {
            AccentTeal = vurgu;
            MenuActiveBg = aktifMenu;
            if (KoyuMod) GridSelectionBg = aktifMenu;
        }

        // Köşeleri yuvarlatılmış modern şekil uygular
        public static void Yuvarlat(Control c, int yaricap = 8)
        {
            void Uygula()
            {
                if (c.Width <= 0 || c.Height <= 0) return;
                int d = yaricap * 2;
                using var path = new GraphicsPath();
                path.AddArc(0, 0, d, d, 180, 90);
                path.AddArc(c.Width - d, 0, d, d, 270, 90);
                path.AddArc(c.Width - d, c.Height - d, d, d, 0, 90);
                path.AddArc(0, c.Height - d, d, d, 90, 90);
                path.CloseFigure();
                c.Region = new Region(path);
            }

            Uygula();
            c.Resize += (s, e) => Uygula();
        }

        public static Color RenkAyarla(Color c, int delta)
        {
            return Color.FromArgb(
                c.A,
                Math.Clamp(c.R + delta, 0, 255),
                Math.Clamp(c.G + delta, 0, 255),
                Math.Clamp(c.B + delta, 0, 255));
        }

        private static void ScrollbarTemaVer(Control c)
        {
            void Uygula()
            {
                try { SetWindowTheme(c.Handle, KoyuMod ? "DarkMode_Explorer" : "Explorer", null); } catch { }
            }
            if (c.IsHandleCreated) Uygula();
            else c.HandleCreated += (s, e) => Uygula();
        }

        // Yüklenen her modüldeki kontrolleri aktif temaya (Açık/Koyu) ve modern stile uyarlar
        public static void ModernizeKontroller(Control root)
        {
            if (root is UserControl)
            {
                root.BackColor = ContentBg;
                ScrollbarTemaVer(root);
            }

            foreach (Control c in root.Controls)
            {
                if (c is Button btn)
                {
                    if (btn.Tag?.ToString() == "TabButton") continue;
                    btn.FlatStyle = FlatStyle.Flat;
                    btn.FlatAppearance.BorderSize = 0;
                    btn.FlatAppearance.MouseOverBackColor = RenkAyarla(btn.BackColor, 18);
                    btn.FlatAppearance.MouseDownBackColor = RenkAyarla(btn.BackColor, -15);
                    Yuvarlat(btn, 7);
                }
                else if (c is TabControl tc)
                {
                    ScrollbarTemaVer(tc);
                    tc.DrawMode = TabDrawMode.OwnerDrawFixed;
                    tc.SizeMode = TabSizeMode.Normal;
                    tc.Padding = new Point(12, 6);
                    if (tc.Tag?.ToString() != "StyledTab")
                    {
                        tc.Tag = "StyledTab";
                        tc.DrawItem += (s, e) =>
                        {
                            if (s is not TabControl ctrl || e.Index < 0 || e.Index >= ctrl.TabPages.Count) return;
                            // Sağda kalan boş sekme şeridini tema rengiyle boya
                            if (e.Index == ctrl.TabPages.Count - 1)
                            {
                                var bosAlan = new Rectangle(e.Bounds.Right, 0, ctrl.Width - e.Bounds.Right, e.Bounds.Height + 4);
                                using var bgBos = new SolidBrush(ContentBg);
                                e.Graphics.FillRectangle(bgBos, bosAlan);
                            }

                            bool secili = ctrl.SelectedIndex == e.Index;
                            Color bg = secili
                                ? MenuActiveBg
                                : (KoyuMod ? Color.FromArgb(30, 41, 59) : Color.FromArgb(226, 232, 240));
                            Color fg = secili ? Color.White : TextDark;
                            using var b = new SolidBrush(bg);
                            e.Graphics.FillRectangle(b, e.Bounds);
                            TextRenderer.DrawText(e.Graphics, ctrl.TabPages[e.Index].Text.Trim(),
                                new Font("Segoe UI", 9.2f, secili ? FontStyle.Bold : FontStyle.Regular),
                                e.Bounds, fg,
                                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
                        };
                    }
                }
                else if (c is DataGridView dgv)
                {
                    ScrollbarTemaVer(dgv);
                    dgv.BorderStyle = BorderStyle.None;
                    dgv.CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal;
                    dgv.GridColor = GridLine;
                    dgv.BackgroundColor = GridBg;
                    dgv.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.None;
                    dgv.ColumnHeadersDefaultCellStyle.BackColor = SidebarBg;
                    dgv.ColumnHeadersDefaultCellStyle.ForeColor = Color.White;
                    dgv.ColumnHeadersDefaultCellStyle.SelectionBackColor = SidebarBg;
                    dgv.ColumnHeadersDefaultCellStyle.SelectionForeColor = Color.White;
                    dgv.ColumnHeadersDefaultCellStyle.Padding = new Padding(6, 0, 6, 0);
                    dgv.DefaultCellStyle.BackColor = GridBg;
                    dgv.DefaultCellStyle.ForeColor = TextDark;
                    dgv.DefaultCellStyle.Padding = new Padding(6, 0, 6, 0);
                    dgv.DefaultCellStyle.SelectionBackColor = GridSelectionBg;
                    dgv.DefaultCellStyle.SelectionForeColor = GridSelectionFg;
                    dgv.AlternatingRowsDefaultCellStyle.BackColor = GridAltRow;
                    dgv.AlternatingRowsDefaultCellStyle.ForeColor = TextDark;
                }
                else if (c is TabPage tp)
                {
                    tp.BackColor = ContentBg;
                    ScrollbarTemaVer(tp);
                }
                else if (c is TextBox txt)
                {
                    if (txt.Multiline) ScrollbarTemaVer(txt);
                    txt.BorderStyle = KoyuMod ? BorderStyle.FixedSingle : BorderStyle.Fixed3D;
                    txt.BackColor = txt.ReadOnly && KoyuMod ? Color.FromArgb(24, 34, 52) : (txt.ReadOnly ? Color.FromArgb(245, 247, 250) : InputBg);
                    txt.ForeColor = TextDark;
                }
                else if (c is ComboBox cmb)
                {
                    cmb.FlatStyle = KoyuMod ? FlatStyle.Flat : FlatStyle.Standard;
                    cmb.BackColor = InputBg;
                    cmb.ForeColor = TextDark;
                }
                else if (c is DateTimePicker dtp)
                {
                    ScrollbarTemaVer(dtp);
                }
                else if (c is Label lbl)
                {
                    if (KoyuMod && (lbl.ForeColor == Color.FromArgb(15, 23, 42) || lbl.ForeColor == Color.FromArgb(30, 41, 59) || lbl.ForeColor == Color.Black || lbl.ForeColor == SystemColors.ControlText))
                        lbl.ForeColor = TextDark;
                    else if (KoyuMod && lbl.ForeColor == DarkButton)
                        lbl.ForeColor = AccentTeal;
                }
                else if (c is Panel pnl)
                {
                    ScrollbarTemaVer(pnl);
                    if (pnl.Tag?.ToString() == "Card")
                        pnl.BackColor = CardBg;
                }

                if (c.HasChildren)
                    ModernizeKontroller(c);
            }
        }
    }
}
