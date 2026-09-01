using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace StickyNotes
{
    /// <summary>所有便條的中樞：增刪顯隱、存檔節流、清單同步。</summary>
    internal static class NoteManager
    {
        public static readonly List<NoteForm> Notes = new List<NoteForm>();
        public static bool Quitting;

        private static Timer saveTimer;
        private static Timer fadeTimer;
        private static NoteListForm list;

        public static void Init()
        {
            saveTimer = new Timer();
            saveTimer.Interval = 1000;      // 打字停下約一秒才寫檔
            saveTimer.Tick += delegate { SaveNow(); };

            fadeTimer = new Timer();
            fadeTimer.Interval = 220;
            fadeTimer.Tick += delegate
            {
                foreach (NoteForm n in Notes)
                {
                    if (n.Data.Fade) n.UpdateOpacity();
                }
            };
            fadeTimer.Start();
        }

        public static void LoadAll()
        {
            foreach (NoteData d in Store.Load())
            {
                var f = new NoteForm(d);
                Notes.Add(f);
                if (d.Visible) f.Show();
            }
        }

        public static void RequestSave()
        {
            saveTimer.Stop();
            saveTimer.Start();
        }

        public static void SaveNow()
        {
            saveTimer.Stop();

            // 「不要打斷輸入法」和「不要存檔」是兩件事，過去被綁在一起，
            // 結果兩種修法各壞一邊：整個跳過會永遠不存檔，強制執行會把
            // 使用者還沒選完的注音提前送出。
            //
            // 現在的做法：檔案一定寫，但正在組字的那張便條完全不碰——
            // 讀取它的內容會讓輸入法確定組字。它的 Data 維持上一次的內容，
            // 等組字結束後的下一次存檔自然會補上。
            bool composing = false;

            var rows = new List<NoteData>();
            foreach (NoteForm n in Notes)
            {
                if (!Quitting && n.ActivelyComposing)
                {
                    composing = true;       // 這張先不讀，保留上次的 Data
                }
                else
                {
                    n.SyncToData();
                }
                rows.Add(n.Data);
            }
            Store.Save(rows);

            if (composing)
            {
                // 等一下再來一次，把剛打完的字補進去
                RequestSave();
            }
            else
            {
                // 清單重建同樣會碰到控制項，組字期間一併跳過
                RefreshList();
            }
        }

        public static NoteForm Add(NoteForm near)
        {
            var d = new NoteData();
            d.Color = Themes.ByIndex(Notes.Count).Key;

            int x, y;
            if (near != null && !near.IsDisposed)
            {
                x = near.Left + 28;
                y = near.Top + 28;
            }
            else
            {
                Point p = Cursor.Position;
                x = p.X - d.W / 2;
                y = p.Y - 40;
            }
            Point pt = Ui.FitToScreen(x, y, d.W, d.H);
            d.X = pt.X;
            d.Y = pt.Y;

            var f = new NoteForm(d);
            Notes.Add(f);
            f.Show();
            f.Activate();
            f.Box.Focus();

            RequestSave();
            RefreshList();
            return f;
        }

        public static void Hide(NoteForm n)
        {
            if (n == null || n.IsDisposed) return;
            n.SyncToData();
            n.ResetComposing();     // 收起來的便條不可能還在組字，旗標留著會擋住存檔
            n.Data.Visible = false;
            n.Hide();
            RequestSave();
            RefreshList();
        }

        public static void Show(NoteForm n)
        {
            if (n == null || n.IsDisposed) return;
            n.Data.Visible = true;
            n.Show();
            n.BringToFront();
            n.UpdateOpacity();
        }

        public static void Remove(NoteForm n)
        {
            if (n == null || n.IsDisposed) return;

            string preview = n.Box.Text.Trim();
            if (preview.Length > 60) preview = preview.Substring(0, 60) + "…";

            if (preview.Length > 0)
            {
                DialogResult ans = MessageBox.Show(
                    "刪除後無法復原，確定要刪除這張便條？\r\n\r\n" + preview,
                    "刪除便條",
                    MessageBoxButtons.YesNo,
                    MessageBoxIcon.Warning,
                    MessageBoxDefaultButton.Button2);
                if (ans != DialogResult.Yes) return;
            }

            n.Deleting = true;
            Notes.Remove(n);
            n.Close();
            n.Dispose();

            SaveNow();
            RefreshList();
        }

        public static void ShowAll()
        {
            foreach (NoteForm n in Notes.ToArray()) Show(n);
            RequestSave();
            RefreshList();
        }

        public static void HideAll()
        {
            foreach (NoteForm n in Notes.ToArray())
            {
                if (!n.IsDisposed && n.Visible) Hide(n);
            }
        }

        public static void ShowList()
        {
            if (list == null || list.IsDisposed)
            {
                list = new NoteListForm();
                list.Reload();
                list.Show();
            }
            else
            {
                list.Reload();
                list.Show();
            }
            list.BringToFront();
            list.Activate();
            list.FocusList();
        }

        public static void RefreshList()
        {
            if (list != null && !list.IsDisposed && list.Visible) list.Reload();
        }

        public static void Quit()
        {
            Quitting = true;    // 先標再存，SaveNow 的組字延後才不會把最後一次存檔擋下
            SaveNow();
            foreach (NoteForm n in Notes.ToArray())
            {
                if (!n.IsDisposed) n.Close();
            }
            if (list != null && !list.IsDisposed) list.Close();
            Application.ExitThread();
        }
    }
}
