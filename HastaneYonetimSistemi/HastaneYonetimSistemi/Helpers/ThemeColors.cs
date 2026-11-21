using System.Drawing;

namespace HastaneYonetimSistemi.Helpers
{
    public static class ThemeColors
    {
        public static Color TopBarBg = Color.FromArgb(21, 29, 36);       // En üst bar
        public static Color SidebarBg = Color.FromArgb(27, 36, 45);      // Sol menü
        public static Color MenuActiveBg = Color.FromArgb(46, 86, 104);  // Seçili menü butonu
        public static Color MenuHoverBg = Color.FromArgb(37, 50, 63);    // Hover rengi
        public static Color ContentBg = Color.FromArgb(244, 246, 249);   // Sağ ana zemin
        public static Color DarkButton = Color.FromArgb(29, 53, 73);     // Sorgula / Yeni Ekle
        public static Color SaveGreen = Color.FromArgb(46, 139, 71);     // Kaydet / Güncelle
        public static Color DeleteRed = Color.FromArgb(192, 57, 43);     // Sil
        public static Color TextLight = Color.FromArgb(236, 240, 241);
        public static Color TextDark = Color.FromArgb(30, 41, 59);
    }
}