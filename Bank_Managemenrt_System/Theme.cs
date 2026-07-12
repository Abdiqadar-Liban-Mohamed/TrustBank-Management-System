using System.Drawing;
using System.Windows.Forms;

namespace Bank_Managemenrt_System
{
    public static class Theme
    {
        public static readonly Color Navy = Color.FromArgb(7, 28, 70);
        public static readonly Color NavyDark = Color.FromArgb(4, 18, 48);
        public static readonly Color Primary = Color.FromArgb(0, 87, 255);
        public static readonly Color PrimaryLight = Color.FromArgb(45, 140, 255);
        public static readonly Color AccentGreen = Color.FromArgb(34, 197, 94);
        public static readonly Color AccentOrange = Color.FromArgb(249, 115, 22);
        public static readonly Color AccentRed = Color.FromArgb(239, 68, 68);
        public static readonly Color AccentPurple = Color.FromArgb(139, 92, 246);
        public static readonly Color PageBg = Color.FromArgb(244, 247, 251);
        public static readonly Color CardBg = Color.White;
        public static readonly Color TextDark = Color.FromArgb(22, 33, 62);
        public static readonly Color TextMuted = Color.FromArgb(107, 114, 128);
        public static readonly Color Border = Color.FromArgb(209, 213, 219);
        public static readonly Color InputBg = Color.FromArgb(249, 250, 252);

        public static Font FontTitle => new Font("Segoe UI", 22F, FontStyle.Bold);
        public static Font FontHeading => new Font("Segoe UI", 18F, FontStyle.Bold);
        public static Font FontSubheading => new Font("Segoe UI", 14F, FontStyle.Bold);
        public static Font FontBody => new Font("Segoe UI", 10F, FontStyle.Regular);
        public static Font FontBodyBold => new Font("Segoe UI", 10F, FontStyle.Bold);
        public static Font FontSmall => new Font("Segoe UI", 9F, FontStyle.Regular);
        public static Font FontStat => new Font("Segoe UI", 24F, FontStyle.Bold);
        public static Font FontBrand => new Font("Segoe UI", 20F, FontStyle.Bold);
    }
}
