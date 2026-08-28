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

            // 輸入法組字中就整個延後：這時候動視窗（標題、清單重建）會把組字打斷，
            // 使用者停下來看候選字的那一刻最容易中招。
            // 但結束/關機時（Quitting）必須強制存——程式都要關了，
            // 不存在打斷組字的問題，跳過反而會弄丟最後一段輸入。
            if (!Quitting)
            {
                foreach (NoteForm n in Notes)
                {
                    if (n.IsComposing)
                    {
                        RequestSave();
                        return;
                    }
                }
            }

            var rows = new List<NoteData>();
            foreach (NoteForm n in Notes)
            {
                n.SyncToData();
                rows.Add(n.Data);
            }
            Store.Save(rows);
            RefreshList();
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
