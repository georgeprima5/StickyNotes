using System;
using System.Drawing;
using System.Windows.Forms;

namespace StickyNotes
{
    /// <summary>共用的字型、圖示字元與標題列按鈕。</summary>
    internal static class Ui
    {
        public const int BarHeight = 26;

        public static readonly double[] OpacitySteps = { 1.0, 0.9, 0.8, 0.7, 0.6, 0.5 };
        public static readonly double[] FontSteps    = { 9.0, 10.0, 11.0, 12.5, 14.0, 16.0 };

        public static readonly string FontFamily;
        public static readonly string IconFont;   // null 表示沒有圖示字型
        public static readonly string PinOn;
        public static readonly string PinOff;

        public static readonly ToolTip Tips = new ToolTip();

        static Ui()
        {
            FontFamily = PickFont("Microsoft JhengHei UI", "Microsoft JhengHei", "Segoe UI");

            // 同一個斜置圖釘形狀，實心/空心表示釘住與否。
            // 直立的 E841 在小尺寸下看起來像旗子，所以不用。
            if (HasFont("Segoe MDL2 Assets"))
            {
                IconFont = "Segoe MDL2 Assets";
                PinOn  = "";
                PinOff = "";
            }
            else
            {
                IconFont = null;
                PinOn  = "▪";
                PinOff = "▫";
            }

            Tips.InitialDelay = 600;
        }

        private static bool HasFont(string name)
        {
            try
            {
                using (var f = new FontFamily(name)) { return f.Name == name; }
            }
            catch { return false; }
        }

        private static string PickFont(params string[] names)
        {
            foreach (string n in names)
            {
                if (HasFont(n)) return n;
            }
            return SystemFonts.DefaultFont.FontFamily.Name;
        }

        public static Font NewFont(double size)
        {
            return new Font(FontFamily, (float)size);
        }

        public static Label MakeBarButton(string glyph, string tip)
        {
            return MakeBarButton(glyph, tip, null, 11.0, FontStyle.Bold);
        }

        public static Label MakeBarButton(string glyph, string tip, string fontName, double size, FontStyle style)
        {
            var b = new Label();
            b.AutoSize  = false;
            b.Width     = 26;
            b.Height    = BarHeight;
            b.Dock      = DockStyle.Right;
            b.TextAlign = ContentAlignment.MiddleCenter;
            b.Text      = glyph;
            b.Cursor    = Cursors.Hand;
            b.Font      = new Font(fontName ?? FontFamily, (float)size, style);
            Tips.SetToolTip(b, tip);
            return b;
        }

        /// <summary>整張要完整落在游標所在螢幕的工作區內（新增便條用）。</summary>
        public static Point FitToScreen(int x, int y, int w, int h)
        {
            Rectangle wa = Screen.FromPoint(new Point(x, y)).WorkingArea;
            int maxX = Math.Max(wa.Left + 8, wa.Right - w - 8);
            int maxY = Math.Max(wa.Top + 8, wa.Bottom - h - 8);
            return new Point(
                Math.Min(Math.Max(x, wa.Left + 8), maxX),
                Math.Min(Math.Max(y, wa.Top + 8), maxY));
        }

        /// <summary>只有整張都跑到畫面外時才拉回來（載入既有便條用，盡量保留原位置）。</summary>
        public static Point ClampToScreen(int x, int y, int w, int h)
        {
            var rect = new Rectangle(x, y, w, h);
            foreach (Screen sc in Screen.AllScreens)
            {
                Rectangle hit = Rectangle.Intersect(sc.WorkingArea, rect);
                if (hit.Width >= 90 && hit.Height >= 28) return new Point(x, y);
            }
            Rectangle pa = Screen.PrimaryScreen.WorkingArea;
            return new Point(
                Math.Min(Math.Max(x, pa.Left), Math.Max(pa.Left, pa.Right - w)),
                Math.Min(Math.Max(y, pa.Top), Math.Max(pa.Top, pa.Bottom - h)));
        }

        /// <summary>取內文第一個非空白行，給標題列與清單當摘要。</summary>
        public static string FirstLine(string text, int max)
        {
            if (string.IsNullOrEmpty(text)) return "";
            string[] lines = text.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n');
            foreach (string line in lines)
            {
                string t = line.Trim();
                if (t.Length > 0)
                {
                    if (t.Length > max) return t.Substring(0, max) + "…";
                    return t;
                }
            }
            return "";
        }
    }
}
