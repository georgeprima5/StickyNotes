using System;
using System.Diagnostics;
using System.Drawing;
using System.Threading;
using System.Windows.Forms;

namespace StickyNotes
{
    /// <summary>沒有主視窗的常駐程式：生命週期掛在系統匣圖示上。</summary>
    internal class TrayApp : ApplicationContext
    {
        private NotifyIcon tray;
        private Control marshaller;         // 只為了把外部執行緒的呼叫送回 UI 執行緒
        private EventWaitHandle showEvent;

        public TrayApp()
        {
            Settings.Load();
            NoteManager.Init();
            StartShowListener();

            tray = new NotifyIcon();
            tray.Text = "置頂便條紙";
            try { tray.Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); }
            catch { tray.Icon = SystemIcons.Application; }

            var menu = new ContextMenuStrip();
            menu.ShowImageMargin = false;
            menu.Font = Ui.NewFont(9.5);

            ToolStripItem add = menu.Items.Add("新增便條");
            add.Font = new Font(Ui.FontFamily, 9.5f, FontStyle.Bold);
            add.Click += delegate { NoteManager.Add(null); };

            menu.Items.Add("便條清單…").Click += delegate { NoteManager.ShowList(); };
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add("顯示全部便條").Click += delegate { NoteManager.ShowAll(); };
            menu.Items.Add("全部隱藏").Click += delegate { NoteManager.HideAll(); };
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add("開啟資料夾").Click += delegate
            {
                try { Process.Start("explorer.exe", Store.Folder); }
                catch { }
            };
            menu.Items.Add("結束").Click += delegate { Quit(); };

            tray.ContextMenuStrip = menu;
            tray.MouseClick += delegate(object s, MouseEventArgs e)
            {
                if (e.Button == MouseButtons.Left) NoteManager.ShowAll();
            };
            tray.Visible = true;

            NoteManager.LoadAll();

            // 第一次跑就給一張空白便條，免得只看到系統匣圖示不知道有沒有起來
            if (NoteManager.Notes.Count == 0) NoteManager.Add(null);
        }

        /// <summary>
        /// 再點一次執行檔（例如工作列圖示）時，那份新的行程會設定這個具名事件後結束，
        /// 這裡收到就把便條清單叫出來——否則使用者點了會覺得沒反應。
        /// </summary>
        private void StartShowListener()
        {
            marshaller = new Control();
            IntPtr force = marshaller.Handle;   // 先建立 handle，之後才能 BeginInvoke
            GC.KeepAlive(force);

            showEvent = new EventWaitHandle(false, EventResetMode.AutoReset, Program.ShowEventName);

            var t = new Thread(WaitForShowRequests);
            t.IsBackground = true;
            t.Start();
        }

        private void WaitForShowRequests()
        {
            while (true)
            {
                try
                {
                    showEvent.WaitOne();
                    if (marshaller == null || marshaller.IsDisposed) return;
                    marshaller.BeginInvoke(new MethodInvoker(delegate
                    {
                        NoteManager.ShowList();
                    }));
                }
                catch
                {
                    return;
                }
            }
        }

        private void Quit()
        {
            tray.Visible = false;
            NoteManager.Quit();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                if (tray != null)
                {
                    tray.Visible = false;
                    tray.Dispose();
                    tray = null;
                }
                if (marshaller != null)
                {
                    marshaller.Dispose();
                    marshaller = null;
                }
                if (showEvent != null)
                {
                    showEvent.Set();        // 讓等待中的執行緒醒來收工
                    showEvent.Close();
                    showEvent = null;
                }
            }
            base.Dispose(disposing);
        }
    }
}
