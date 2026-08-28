using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace StickyNotes
{
    /// <summary>
    /// 無邊框視窗，但保有系統原生的邊緣縮放與陰影。
    /// 關鍵：Padding 必須留出 Grip 這一圈，子控制項不能鋪到邊緣，
    /// 否則 WM_NCHITTEST 會被子控制項接走，滑鼠移過去不會變成縮放游標。
    /// </summary>
    internal class BaseForm : Form
    {
        public const int Grip = 7;
        private const int CornerRadius = 9;

        public BaseForm()
        {
            FormBorderStyle = FormBorderStyle.None;
            AutoScaleMode   = AutoScaleMode.None;
            StartPosition   = FormStartPosition.Manual;
            MinimumSize     = new Size(170, 120);
            KeyPreview      = true;
            Padding         = new Padding(Grip);
            DoubleBuffered  = true;
        }

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams cp = base.CreateParams;
                cp.ClassStyle |= Native.CS_DROPSHADOW;
                return cp;
            }
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            ApplyRoundRegion();
        }

        private void ApplyRoundRegion()
        {
            int d = CornerRadius * 2;
            int w = Width;
            int h = Height;
            if (w <= d || h <= d) return;

            var path = new GraphicsPath();
            path.AddArc(0, 0, d, d, 180, 90);
            path.AddArc(w - d - 1, 0, d, d, 270, 90);
            path.AddArc(w - d - 1, h - d - 1, d, d, 0, 90);
            path.AddArc(0, h - d - 1, d, d, 90, 90);
            path.CloseFigure();

            Region old = Region;
            Region = new Region(path);
            path.Dispose();
            if (old != null) old.Dispose();
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == Native.WM_NCHITTEST)
            {
                base.WndProc(ref m);
                if (m.Result.ToInt64() == Native.HTCLIENT)
                {
                    long lp = m.LParam.ToInt64();
                    int sx = unchecked((short)(lp & 0xFFFF));
                    int sy = unchecked((short)((lp >> 16) & 0xFFFF));
                    Point p = PointToClient(new Point(sx, sy));
                    int w = ClientSize.Width;
                    int h = ClientSize.Height;

                    bool left   = p.X <= Grip;
                    bool right  = p.X >= w - Grip;
                    bool top    = p.Y <= Grip;
                    bool bottom = p.Y >= h - Grip;

                    if      (top && left)     m.Result = (IntPtr)Native.HTTOPLEFT;
                    else if (top && right)    m.Result = (IntPtr)Native.HTTOPRIGHT;
                    else if (bottom && left)  m.Result = (IntPtr)Native.HTBOTTOMLEFT;
                    else if (bottom && right) m.Result = (IntPtr)Native.HTBOTTOMRIGHT;
                    else if (left)            m.Result = (IntPtr)Native.HTLEFT;
                    else if (right)           m.Result = (IntPtr)Native.HTRIGHT;
                    else if (top)             m.Result = (IntPtr)Native.HTTOP;
                    else if (bottom)          m.Result = (IntPtr)Native.HTBOTTOM;
                }
                return;
            }
            base.WndProc(ref m);
        }
    }
}
