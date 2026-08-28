using System;
using System.IO;
using System.Text;
using System.Threading;
using System.Windows.Forms;

namespace StickyNotes
{
    internal static class Program
    {
        public static string MutexName { get { return "Local\\StickyNotes_" + Environment.UserName; } }
        public static string ShowEventName { get { return "Local\\StickyNotesShow_" + Environment.UserName; } }

        [STAThread]
        private static void Main()
        {
            // 只允許一份在跑，否則兩份會互相覆寫存檔。
            bool isOwner;
            using (var mutex = new Mutex(true, MutexName, out isOwner))
            {
                if (!isOwner)
                {
                    // 已經有一份了（例如又點了一次工作列圖示）：
                    // 請那一份把便條清單打開，自己安靜結束。
                    try
                    {
                        using (EventWaitHandle ev = EventWaitHandle.OpenExisting(ShowEventName))
                        {
                            ev.Set();
                        }
                    }
                    catch { }
                    return;
                }

                try { Native.SetProcessDPIAware(); }
                catch { }

                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);

                // exe 沒有主控台，出錯時要留下線索
                Application.ThreadException += delegate(object s, ThreadExceptionEventArgs e)
                {
                    Report(e.Exception);
                };
                AppDomain.CurrentDomain.UnhandledException += delegate(object s, UnhandledExceptionEventArgs e)
                {
                    Report(e.ExceptionObject as Exception);
                };

                try
                {
                    Application.Run(new TrayApp());
                }
                finally
                {
                    NoteManager.Quitting = true;    // 保底路徑同樣強制存檔
                    NoteManager.SaveNow();
                    GC.KeepAlive(mutex);
                }
            }
        }

        private static void Report(Exception ex)
        {
            if (ex == null) return;
            string path = Path.Combine(Store.Folder, "error.log");
            try
            {
                if (!Directory.Exists(Store.Folder)) Directory.CreateDirectory(Store.Folder);
                File.AppendAllText(
                    path,
                    DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "\r\n" + ex + "\r\n\r\n",
                    new UTF8Encoding(false));
            }
            catch { }

            try
            {
                MessageBox.Show(
                    ex.Message + "\r\n\r\n細節已寫入：\r\n" + path,
                    "置頂便條紙",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);
            }
            catch { }
        }
    }
}
