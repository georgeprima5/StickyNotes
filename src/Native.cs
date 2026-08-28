using System;
using System.Runtime.InteropServices;

namespace StickyNotes
{
    internal static class Native
    {
        public const int WM_NCLBUTTONDOWN = 0x00A1;
        public const int WM_NCHITTEST     = 0x0084;

        public const int HTCLIENT       = 1;
        public const int HTCAPTION      = 2;
        public const int HTLEFT         = 10;
        public const int HTRIGHT        = 11;
        public const int HTTOP          = 12;
        public const int HTTOPLEFT      = 13;
        public const int HTTOPRIGHT     = 14;
        public const int HTBOTTOM       = 15;
        public const int HTBOTTOMLEFT   = 16;
        public const int HTBOTTOMRIGHT  = 17;

        public const int CS_DROPSHADOW = 0x00020000;

        [DllImport("user32.dll")]
        private static extern bool ReleaseCapture();

        [DllImport("user32.dll", CharSet = CharSet.Auto)]
        private static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);

        [DllImport("user32.dll")]
        public static extern bool SetProcessDPIAware();

        private const int EM_SETCUEBANNER = 0x1501;

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, string lParam);

        /// <summary>給輸入框設定空白時的提示文字（原生 cue banner，不必自己畫）。</summary>
        public static void SetCueBanner(IntPtr hWnd, string text)
        {
            SendMessage(hWnd, EM_SETCUEBANNER, (IntPtr)1, text);
        }

        /// <summary>把拖曳交給系統做，比自己算滑鼠位移平順。</summary>
        public static void DragWindow(IntPtr hWnd)
        {
            ReleaseCapture();
            SendMessage(hWnd, WM_NCLBUTTONDOWN, (IntPtr)HTCAPTION, IntPtr.Zero);
        }
    }
}
