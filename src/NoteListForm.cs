using System;
using System.Drawing;
using System.Windows.Forms;

namespace StickyNotes
{
    /// <summary>所有便條的總覽。這是唯一會出現在工作列的視窗。</summary>
    internal class NoteListForm : BaseForm
    {
        private ListView lv;
        private Panel bar;
        private Panel foot;
        private Label title;
        private Label btnPin;
        private Label btnMenu;
        private Label btnMin;
        private Label btnClose;
        private Button btnAdd;
        private Button btnShowAll;
        private ImageList swatches;
        private ContextMenuStrip listMenu;
        private Theme theme;

        public NoteListForm()
        {
            theme = Themes.Get(Settings.Data.ListColor);

            ShowInTaskbar = true;       // 工作列的常駐入口
            Text = "便條清單";
            TopMost = Settings.Data.ListTopMost;    // 預設不釘選，圖釘可切換
            Size = new Size(460, 400);
            MinimumSize = new Size(300, 220);

            try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); }
            catch { }

            Rectangle wa = Screen.FromPoint(Cursor.Position).WorkingArea;
            Location = new Point(
                wa.Left + (wa.Width - Width) / 2,
                wa.Top + (wa.Height - Height) / 2);

            BuildUi();
            ApplyTheme();
        }

        private void BuildUi()
        {
            swatches = new ImageList();
            swatches.ImageSize = new Size(16, 16);
            swatches.ColorDepth = ColorDepth.Depth32Bit;
            foreach (Theme th in Themes.All) swatches.Images.Add(th.Key, NoteForm.MakeSwatch(th));

            lv = new ListView();
            lv.View = View.Details;
            lv.FullRowSelect = true;
            lv.MultiSelect = false;
            lv.HideSelection = false;
            lv.BorderStyle = BorderStyle.None;
            lv.Dock = DockStyle.Fill;
            lv.SmallImageList = swatches;
            lv.Font = Ui.NewFont(10.0);
            lv.Columns.Add("便條", 320);
            lv.Columns.Add("狀態", 76);

            // WinForms 不讓直接改欄位標題列的顏色，整個清單改自己畫
            lv.OwnerDraw = true;
            lv.DrawColumnHeader += OnDrawHeader;
            lv.DrawItem += OnDrawItem;
            lv.DrawSubItem += OnDrawSubItem;

            // 欄寬剛好填滿，否則標題列右邊會露出一塊沒被自繪蓋到的系統白底
            lv.Resize += delegate
            {
                lv.Columns[0].Width = Math.Max(120, lv.ClientSize.Width - lv.Columns[1].Width);
            };
            lv.MouseDoubleClick += delegate { JumpToSelected(); };
            lv.KeyDown += OnListKeyDown;
            lv.ContextMenuStrip = BuildNoteMenu();

            bar = new Panel();
            bar.Dock = DockStyle.Top;
            bar.Height = Ui.BarHeight;
            bar.Cursor = Cursors.SizeAll;

            title = new Label();
            title.Dock = DockStyle.Fill;
            title.TextAlign = ContentAlignment.MiddleLeft;
            title.Padding = new Padding(9, 0, 0, 0);
            title.Font = Ui.NewFont(8.5);
            title.Cursor = Cursors.SizeAll;
            title.Text = "便條清單";

            btnClose = Ui.MakeBarButton("×", "關閉清單（從系統匣或便條的 ≡ 選單開回來）");
            btnMin = Ui.MakeBarButton("−", "縮到工作列（點工作列圖示叫回來）");
            btnMenu = Ui.MakeBarButton("≡", "清單設定：外觀顏色");
            btnPin = Ui.MakeBarButton(Ui.PinOn, "置頂", Ui.IconFont, 10.0, FontStyle.Regular);

            btnClose.Click += delegate { Hide(); };
            btnMin.Click += delegate { WindowState = FormWindowState.Minimized; };
            btnMenu.Click += delegate { listMenu.Show(btnMenu, new Point(0, btnMenu.Height)); };
            btnPin.Click += delegate { ToggleTopMost(); };

            foreach (Label b in new Label[] { btnPin, btnMenu, btnMin, btnClose })
            {
                Label captured = b;
                captured.MouseEnter += delegate { captured.BackColor = theme.Bg; };
                captured.MouseLeave += delegate { captured.BackColor = theme.Bar; };
            }

            // Dock=Right 時越晚加入的越靠右，維持 圖釘 ≡ − × 的排列（跟便條一致）
            bar.Controls.Add(title);
            bar.Controls.Add(btnPin);
            bar.Controls.Add(btnMenu);
            bar.Controls.Add(btnMin);
            bar.Controls.Add(btnClose);
            bar.MouseDown += OnBarMouseDown;
            title.MouseDown += OnBarMouseDown;

            foot = new Panel();
            foot.Dock = DockStyle.Bottom;
            foot.Height = 40;

            btnAdd = new Button();
            btnAdd.Text = "新增便條";
            btnAdd.Font = Ui.NewFont(9.5);
            btnAdd.SetBounds(7, 7, 104, 27);
            btnAdd.Click += delegate { NoteManager.Add(null); };

            btnShowAll = new Button();
            btnShowAll.Text = "全部顯示";
            btnShowAll.Font = Ui.NewFont(9.5);
            btnShowAll.SetBounds(119, 7, 104, 27);
            btnShowAll.Click += delegate { NoteManager.ShowAll(); };

            foot.Controls.Add(btnShowAll);
            foot.Controls.Add(btnAdd);

            listMenu = BuildListMenu();
            bar.ContextMenuStrip = listMenu;
            title.ContextMenuStrip = listMenu;

            // Dock 佈局由後往前處理，所以 Fill 要最先加入
            Controls.Add(lv);
            Controls.Add(foot);
            Controls.Add(bar);
        }

        // ------------------------------------------------------------------
        // 外觀
        // ------------------------------------------------------------------
        public void ApplyTheme()
        {
            theme = Themes.Get(Settings.Data.ListColor);

            BackColor = theme.Bar;          // 露在外圈的縮放熱區，畫成邊框
            bar.BackColor = theme.Bar;
            title.BackColor = theme.Bar;
            title.ForeColor = theme.Btn;
            foot.BackColor = theme.Bar;

            foreach (Label b in new Label[] { btnPin, btnMenu, btnMin, btnClose })
            {
                b.BackColor = theme.Bar;
                b.ForeColor = theme.Btn;
            }
            UpdatePinLook();

            lv.BackColor = theme.Bg;
            lv.ForeColor = theme.Fg;

            foreach (Button b in new Button[] { btnAdd, btnShowAll })
            {
                b.FlatStyle = FlatStyle.Flat;
                b.BackColor = Themes.Blend(theme.Bar, theme.Bg, 0.3);
                b.ForeColor = theme.Btn;
                b.FlatAppearance.BorderColor = Themes.Blend(theme.Bar, theme.Btn, 0.35);
            }

            lv.Invalidate();
            Reload();
        }

        private void OnDrawHeader(object sender, DrawListViewColumnHeaderEventArgs e)
        {
            using (var back = new SolidBrush(theme.Bar))
            {
                e.Graphics.FillRectangle(back, e.Bounds);
            }
            using (var pen = new Pen(Themes.Blend(theme.Bar, theme.Btn, 0.3)))
            {
                e.Graphics.DrawLine(pen, e.Bounds.Right - 1, e.Bounds.Top + 5, e.Bounds.Right - 1, e.Bounds.Bottom - 5);
                e.Graphics.DrawLine(pen, e.Bounds.Left, e.Bounds.Bottom - 1, e.Bounds.Right, e.Bounds.Bottom - 1);
            }
            var rect = new Rectangle(e.Bounds.X + 6, e.Bounds.Y, e.Bounds.Width - 8, e.Bounds.Height);
            TextRenderer.DrawText(e.Graphics, e.Header.Text, lv.Font, rect, theme.Btn,
                TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.EndEllipsis);
        }

        /// <summary>
        /// 整列（含各欄文字）都在這裡畫完。
        /// DrawSubItem 的 e.Bounds 只有第一列可靠，後面幾列拿到的矩形是空的，
        /// 所以欄位位置改成自己從欄寬累加。
        /// </summary>
        private void OnDrawItem(object sender, DrawListViewItemEventArgs e)
        {
            Color back = e.Item.Selected ? Themes.Blend(theme.Bg, theme.Bar, 0.85) : theme.Bg;
            using (var b = new SolidBrush(back))
            {
                e.Graphics.FillRectangle(b, e.Bounds);
            }

            Color fore = e.Item.Selected ? theme.Fg : e.Item.ForeColor;
            const TextFormatFlags flags =
                TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.EndEllipsis;

            int x = e.Bounds.X;
            for (int i = 0; i < lv.Columns.Count; i++)
            {
                int w = lv.Columns[i].Width;
                var cell = new Rectangle(x, e.Bounds.Y, w, e.Bounds.Height);
                string text = i < e.Item.SubItems.Count ? e.Item.SubItems[i].Text : "";

                Rectangle textRect;
                if (i == 0)
                {
                    Image img = null;
                    if (!string.IsNullOrEmpty(e.Item.ImageKey)) img = swatches.Images[e.Item.ImageKey];
                    if (img != null)
                    {
                        e.Graphics.DrawImage(img, cell.X + 4, cell.Y + (cell.Height - 16) / 2, 16, 16);
                    }
                    textRect = new Rectangle(cell.X + 24, cell.Y, cell.Width - 26, cell.Height);
                }
                else
                {
                    textRect = new Rectangle(cell.X + 4, cell.Y, cell.Width - 6, cell.Height);
                }

                TextRenderer.DrawText(e.Graphics, text, lv.Font, textRect, fore, flags);
                x += w;
            }
        }

        private void OnDrawSubItem(object sender, DrawListViewSubItemEventArgs e)
        {
            // 整列已經在 OnDrawItem 畫完。
            // 這個事件仍必須註冊，否則 Details 檢視會退回預設繪製。
        }

        // ------------------------------------------------------------------
        // 行為
        // ------------------------------------------------------------------
        private void ToggleTopMost()
        {
            Settings.Data.ListTopMost = !Settings.Data.ListTopMost;
            TopMost = Settings.Data.ListTopMost;
            UpdatePinLook();
            Settings.Save();
        }

        /// <summary>跟便條同一套視覺語言：釘住實心深色、沒釘空心淡色。</summary>
        private void UpdatePinLook()
        {
            if (btnPin == null || btnPin.IsDisposed) return;
            if (Settings.Data.ListTopMost)
            {
                btnPin.Text = Ui.PinOn;
                btnPin.ForeColor = theme.Btn;
                Ui.Tips.SetToolTip(btnPin, "已置頂，點一下取消");
            }
            else
            {
                btnPin.Text = Ui.PinOff;
                btnPin.ForeColor = Themes.Blend(theme.Bar, theme.Btn, 0.45);
                Ui.Tips.SetToolTip(btnPin, "未置頂，點一下釘在最上層");
            }
        }

        private void OnBarMouseDown(object sender, MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left) Native.DragWindow(Handle);
        }

        private void OnListKeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter)
            {
                JumpToSelected();
                e.SuppressKeyPress = true;
            }
            else if (e.KeyCode == Keys.Delete)
            {
                NoteForm n = Selected();
                if (n != null) NoteManager.Remove(n);
                e.SuppressKeyPress = true;
            }
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            // 同 NoteForm：系統關機/登出時放行，不攔
            if (e.CloseReason == CloseReason.WindowsShutDown ||
                e.CloseReason == CloseReason.TaskManagerClosing)
            {
                NoteManager.Quitting = true;
                NoteManager.SaveNow();
                base.OnFormClosing(e);
                return;
            }

            if (!NoteManager.Quitting)
            {
                e.Cancel = true;
                Hide();
                return;
            }
            base.OnFormClosing(e);
        }

        private NoteForm Selected()
        {
            if (lv.SelectedItems.Count == 0) return null;
            return lv.SelectedItems[0].Tag as NoteForm;
        }

        private void JumpToSelected()
        {
            NoteForm n = Selected();
            if (n == null) return;
            NoteManager.Show(n);
            n.Activate();
            n.Box.Focus();
            Reload();
        }

        public void FocusList()
        {
            lv.Focus();
        }

        public void Reload()
        {
            string selId = null;
            if (lv.SelectedItems.Count > 0)
            {
                NoteForm sel = lv.SelectedItems[0].Tag as NoteForm;
                if (sel != null) selId = sel.Data.Id;
            }

            lv.BeginUpdate();
            lv.Items.Clear();
            foreach (NoteForm n in NoteManager.Notes)
            {
                var item = new ListViewItem(n.Summary(), n.Data.Color);
                bool shown = !n.IsDisposed && n.Visible;
                item.SubItems.Add(shown ? "顯示中" : "已隱藏");
                item.Tag = n;
                // 0.45 在淺色主題下會淡到看不見，0.62 深淺兩邊都還讀得出來
                item.ForeColor = shown ? theme.Fg : Themes.Blend(theme.Bg, theme.Fg, 0.62);
                lv.Items.Add(item);
                if (selId != null && n.Data.Id == selId) item.Selected = true;
            }
            lv.EndUpdate();

            title.Text = "便條清單（" + NoteManager.Notes.Count + "）";
        }

        // ------------------------------------------------------------------
        // 選單
        // ------------------------------------------------------------------
        /// <summary>標題列的 ≡：清單視窗自己的設定。</summary>
        private ContextMenuStrip BuildListMenu()
        {
            var m = new ContextMenuStrip();
            m.Font = Ui.NewFont(9.5);

            var colorMenu = new ToolStripMenuItem("清單顏色");
            foreach (Theme t in Themes.All)
            {
                Theme captured = t;
                var item = new ToolStripMenuItem(t.Label);
                item.Name = "listcolor";
                item.Tag = t.Key;
                item.Image = NoteForm.MakeSwatch(t);
                item.Click += delegate
                {
                    Settings.Data.ListColor = captured.Key;
                    Settings.Save();
                    ApplyTheme();
                };
                colorMenu.DropDownItems.Add(item);
            }
            m.Items.Add(colorMenu);

            var top = new ToolStripMenuItem("永遠置頂");
            top.Name = "listtop";
            top.Click += delegate { ToggleTopMost(); };
            m.Items.Add(top);

            m.Items.Add(new ToolStripSeparator());
            m.Items.Add("新增便條").Click += delegate { NoteManager.Add(null); };
            m.Items.Add("全部顯示").Click += delegate { NoteManager.ShowAll(); };
            m.Items.Add(new ToolStripSeparator());
            m.Items.Add("關閉清單").Click += delegate { Hide(); };

            m.Opening += delegate
            {
                foreach (ToolStripItem raw in m.Items)
                {
                    var item = raw as ToolStripMenuItem;
                    if (item == null) continue;
                    if (item.Name == "listtop") item.Checked = Settings.Data.ListTopMost;
                    foreach (ToolStripItem rawSub in item.DropDownItems)
                    {
                        var sub = rawSub as ToolStripMenuItem;
                        if (sub == null) continue;
                        if (sub.Name == "listcolor") sub.Checked = (string)sub.Tag == Settings.Data.ListColor;
                    }
                }
            };
            return m;
        }

        /// <summary>清單列上的右鍵：操作那一張便條。</summary>
        private ContextMenuStrip BuildNoteMenu()
        {
            var m = new ContextMenuStrip();
            m.Font = Ui.NewFont(9.5);

            m.Items.Add("顯示這張").Click += delegate { JumpToSelected(); };
            m.Items.Add("隱藏這張").Click += delegate
            {
                NoteForm n = Selected();
                if (n != null) NoteManager.Hide(n);
            };

            m.Items.Add(new ToolStripSeparator());

            var colorMenu = new ToolStripMenuItem("便條顏色");
            foreach (Theme t in Themes.All)
            {
                Theme captured = t;
                var item = new ToolStripMenuItem(t.Label);
                item.Name = "color";
                item.Tag = t.Key;
                item.Image = NoteForm.MakeSwatch(t);
                item.Click += delegate
                {
                    NoteForm n = Selected();
                    if (n != null) n.SetColor(captured.Key);
                };
                colorMenu.DropDownItems.Add(item);
            }
            m.Items.Add(colorMenu);

            var top = new ToolStripMenuItem("永遠置頂");
            top.Name = "topmost";
            top.Click += delegate
            {
                NoteForm n = Selected();
                if (n != null) n.ToggleTopMost();
            };
            m.Items.Add(top);

            m.Items.Add(new ToolStripSeparator());
            m.Items.Add("刪除這張便條").Click += delegate
            {
                NoteForm n = Selected();
                if (n != null) NoteManager.Remove(n);
            };

            m.Opening += delegate(object s, System.ComponentModel.CancelEventArgs e)
            {
                NoteForm n = Selected();
                if (n == null) { e.Cancel = true; return; }
                foreach (ToolStripItem raw in m.Items)
                {
                    var item = raw as ToolStripMenuItem;
                    if (item == null) continue;
                    if (item.Name == "topmost") item.Checked = n.Data.TopMost;
                    foreach (ToolStripItem rawSub in item.DropDownItems)
                    {
                        var sub = rawSub as ToolStripMenuItem;
                        if (sub == null) continue;
                        if (sub.Name == "color") sub.Checked = (string)sub.Tag == n.Data.Color;
                    }
                }
            };
            return m;
        }
    }
}
