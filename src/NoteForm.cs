using System;
using System.Drawing;
using System.Windows.Forms;

namespace StickyNotes
{
    internal class NoteForm : BaseForm
    {
        public readonly NoteData Data;
        public bool Deleting;

        private NoteBox box;
        private Panel bar;
        private Panel pad;
        private NoteTitleBox titleBox;
        private Label pin;
        private Label[] buttons;
        private ContextMenuStrip menu;
        private Font ownFont;

        public RichTextBox Box { get { return box; } }

        /// <summary>
        /// 這張便條此刻真的在組字：看得見、握有輸入焦點，而且旗標成立。
        /// 隱藏或失焦的便條就算旗標沒清乾淨，也不算數。
        /// </summary>
        public bool ActivelyComposing
        {
            get { return !IsDisposed && Visible && ContainsFocus && IsComposing; }
        }

        /// <summary>標題或內文任一個正在組字。組字期間不可以動視窗標題。</summary>
        public bool IsComposing
        {
            get
            {
                if (IsDisposed) return false;
                return (box != null && box.Composing) || (titleBox != null && titleBox.Composing);
            }
        }

        public NoteForm(NoteData data)
        {
            Data = data;

            // 便條也進工作列。同一個 exe 的視窗 Windows 會自己合併成一個圖示，
            // 像瀏覽器開很多視窗那樣，滑鼠移上去才展開，不會一張一個按鈕。
            // 順帶讓便條可以用工作列按鈕最小化／還原。
            ShowInTaskbar = true;
            try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); }
            catch { }

            Size = new Size(data.W, data.H);
            Location = Ui.ClampToScreen(data.X, data.Y, data.W, data.H);

            BuildUi();
            ApplyStyle();
            RefreshWindowTitle();

            // 游標擺到最後，避免取得焦點時整篇被選起來、一打字就蓋掉
            box.SelectionStart = box.TextLength;
            box.SelectionLength = 0;
        }

        private void BuildUi()
        {
            pad = new Panel();
            pad.Dock = DockStyle.Fill;
            pad.Padding = new Padding(6, 5, 3, 4);

            // RichTextBox 而非 TextBox：捲軸會在不需要時自動收起來
            box = new NoteBox();
            box.BorderStyle = BorderStyle.None;
            box.ScrollBars = RichTextBoxScrollBars.Vertical;
            box.AcceptsTab = true;
            box.WordWrap = true;
            box.DetectUrls = false;
            box.Dock = DockStyle.Fill;
            box.Text = Data.Text ?? "";
            pad.Controls.Add(box);

            bar = new Panel();
            bar.Dock = DockStyle.Top;
            bar.Height = Ui.BarHeight;
            bar.Cursor = Cursors.SizeAll;

            // 標題是可以直接打字的欄位，不再從內文自動取
            titleBox = new NoteTitleBox();
            titleBox.BorderStyle = BorderStyle.None;
            titleBox.Font = Ui.NewFont(9.0);
            titleBox.Text = Data.Title ?? "";
            titleBox.HandleCreated += delegate { Native.SetCueBanner(titleBox.Handle, "標題"); };
            titleBox.TextChanged += delegate
            {
                Data.Title = titleBox.Text;
                NoteManager.RequestSave();
            };
            titleBox.KeyDown += delegate(object s, KeyEventArgs e)
            {
                if (e.KeyCode == Keys.Enter || e.KeyCode == Keys.Down)
                {
                    box.Focus();            // 打完標題直接跳到內文
                    e.SuppressKeyPress = true;
                }
            };

            Label btnClose = Ui.MakeBarButton("×", "隱藏這張（內容保留，可從系統匣或清單叫回來）");
            Label btnMin = Ui.MakeBarButton("−", "縮到工作列（點工作列圖示叫回來）");
            Label btnMenu = Ui.MakeBarButton("≡", "選單：顏色 / 透明度 / 字級 / 刪除");
            Label btnNew = Ui.MakeBarButton("+", "新增一張便條 (Ctrl+N)");
            pin = Ui.MakeBarButton(Ui.PinOn, "置頂", Ui.IconFont, 10.0, FontStyle.Regular);

            // Dock=Right 時越晚加入的越靠右，維持 圖釘 + ≡ − × 的排列
            // （最小化擺在關閉左邊，跟一般視窗的按鈕順序一致）
            bar.Controls.Add(titleBox);
            bar.Controls.Add(pin);
            bar.Controls.Add(btnNew);
            bar.Controls.Add(btnMenu);
            bar.Controls.Add(btnMin);
            bar.Controls.Add(btnClose);

            // 標題框不鋪滿：右邊留一段空白給拖曳，否則整條標題列都變輸入框就拖不動了
            bar.Resize += delegate { LayoutTitleBox(); };
            LayoutTitleBox();

            buttons = new Label[] { pin, btnNew, btnMenu, btnMin, btnClose };

            Controls.Add(pad);
            Controls.Add(bar);

            menu = BuildMenu();
            box.ContextMenuStrip = menu;
            bar.ContextMenuStrip = menu;
            // titleBox 保留系統原生的右鍵選單（複製／貼上），標題列空白處才開便條選單

            bar.MouseDown += OnBarMouseDown;

            foreach (Label b in buttons)
            {
                b.MouseEnter += OnButtonEnter;
                b.MouseLeave += OnButtonLeave;
            }

            btnNew.Click += delegate { NoteManager.Add(this); };
            btnMin.Click += delegate { WindowState = FormWindowState.Minimized; };
            btnClose.Click += delegate { NoteManager.Hide(this); };
            btnMenu.Click += delegate(object s, EventArgs e)
            {
                Label b = (Label)s;
                menu.Show(b, new Point(0, b.Height));
            };
            pin.Click += delegate { ToggleTopMost(); };

            // 這裡千萬不要碰 Form.Text：SetWindowText 會打斷中文輸入法的組字，
            // 字會被吃掉。視窗標題只在失去焦點時更新（那時一定沒在組字）。
            box.TextChanged += delegate { NoteManager.RequestSave(); };
            box.LostFocus += delegate { RefreshWindowTitle(); };
            titleBox.LostFocus += delegate { RefreshWindowTitle(); };
            box.KeyDown += OnBoxKeyDown;
            box.MouseWheel += OnBoxMouseWheel;

            ResizeEnd += delegate { NoteManager.RequestSave(); };
            Move += delegate { NoteManager.RequestSave(); };
            Activated += delegate { UpdateOpacity(); };
            Deactivate += delegate { UpdateOpacity(); };
        }

        private void OnBarMouseDown(object sender, MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left) Native.DragWindow(Handle);
        }

        private void OnButtonEnter(object sender, EventArgs e)
        {
            ((Label)sender).BackColor = Themes.Get(Data.Color).Bg;
        }

        private void OnButtonLeave(object sender, EventArgs e)
        {
            ((Label)sender).BackColor = Themes.Get(Data.Color).Bar;
        }

        private void OnBoxKeyDown(object sender, KeyEventArgs e)
        {
            if (!e.Control) return;
            switch (e.KeyCode)
            {
                case Keys.A:
                    box.SelectAll();
                    e.SuppressKeyPress = true;
                    break;
                case Keys.N:
                    NoteManager.Add(this);
                    e.SuppressKeyPress = true;
                    break;
                case Keys.L:
                    NoteManager.ShowList();
                    e.SuppressKeyPress = true;
                    break;
                case Keys.V:
                    // 一律貼純文字，免得把來源的字型顏色一起帶進便條
                    if (Clipboard.ContainsText()) box.SelectedText = Clipboard.GetText();
                    e.SuppressKeyPress = true;
                    break;
            }
        }

        // Ctrl + 滾輪 調字級（RichTextBox 內建的 zoom 會擋路，做完把它歸零）
        private void OnBoxMouseWheel(object sender, MouseEventArgs e)
        {
            if ((Control.ModifierKeys & Keys.Control) != Keys.Control) return;

            int idx = Array.IndexOf(Ui.FontSteps, Data.FontSize);
            if (idx < 0) idx = 2;
            idx += e.Delta > 0 ? 1 : -1;
            idx = Math.Min(Math.Max(idx, 0), Ui.FontSteps.Length - 1);

            Data.FontSize = Ui.FontSteps[idx];
            ApplyStyle();
            box.ZoomFactor = 1.0f;
            NoteManager.RequestSave();
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            // 系統關機/登出/工作管理員結束：放行，且「不可以」把便條標成隱藏——
            // 那不是使用者按 ×。標了的話，下次開機所有便條都會「消失」。
            if (e.CloseReason == CloseReason.WindowsShutDown ||
                e.CloseReason == CloseReason.TaskManagerClosing)
            {
                NoteManager.Quitting = true;
                NoteManager.SaveNow();
                base.OnFormClosing(e);
                return;
            }

            // 使用者自己關（Alt+F4）才當成隱藏，內容不會不見
            if (!NoteManager.Quitting && !Deleting)
            {
                e.Cancel = true;
                NoteManager.Hide(this);
                return;
            }
            base.OnFormClosing(e);
        }

        /// <summary>強制清掉組字旗標。便條被收起來或視窗要關掉時呼叫。</summary>
        public void ResetComposing()
        {
            if (box != null) box.ResetComposing();
            if (titleBox != null) titleBox.ResetComposing();
        }

        public void ToggleTopMost()
        {
            Data.TopMost = !Data.TopMost;
            TopMost = Data.TopMost;
            UpdatePinLook();
            NoteManager.RequestSave();
        }

        public void ApplyStyle()
        {
            Theme t = Themes.Get(Data.Color);

            BackColor = t.Bar;          // 露在外圈的縮放熱區，畫成邊框
            pad.BackColor = t.Bg;
            box.BackColor = t.Bg;
            box.ForeColor = t.Fg;
            bar.BackColor = t.Bar;
            titleBox.BackColor = t.Bar;
            titleBox.ForeColor = t.Btn;

            foreach (Label b in buttons)
            {
                b.BackColor = t.Bar;
                b.ForeColor = t.Btn;
            }

            Font newFont = Ui.NewFont(Data.FontSize);
            box.Font = newFont;
            if (ownFont != null) ownFont.Dispose();
            ownFont = newFont;

            TopMost = Data.TopMost;
            UpdatePinLook();
            UpdateOpacity();
        }

        /// <summary>釘住是實心深色，沒釘住是空心淡色。</summary>
        public void UpdatePinLook()
        {
            if (pin == null || pin.IsDisposed) return;
            Theme t = Themes.Get(Data.Color);

            if (Data.TopMost)
            {
                pin.Text = Ui.PinOn;
                pin.ForeColor = t.Btn;
                Ui.Tips.SetToolTip(pin, "已置頂，點一下取消");
            }
            else
            {
                pin.Text = Ui.PinOff;
                pin.ForeColor = Themes.Blend(t.Bar, t.Btn, 0.45);
                Ui.Tips.SetToolTip(pin, "未置頂，點一下釘在最上層");
            }
        }

        /// <summary>淡化模式：滑鼠不在便條上、也沒有輸入焦點時降透明度。</summary>
        public void UpdateOpacity()
        {
            if (IsDisposed || !Visible) return;
            if (WindowState == FormWindowState.Minimized) return;   // 縮到工作列時位置是假的

            double target = Data.Opacity;
            if (Data.Fade)
            {
                bool hot = Bounds.Contains(Cursor.Position) || ContainsFocus;
                if (!hot) target = Math.Max(0.25, Data.Opacity * 0.45);
            }
            if (Math.Abs(Opacity - target) > 0.001) Opacity = target;
        }

        private void LayoutTitleBox()
        {
            if (titleBox == null) return;
            int buttonsWidth = 26 * 5;      // 圖釘 + ≡ − ×
            int dragZone = 44;              // 右邊留這段給拖曳
            int width = bar.ClientSize.Width - buttonsWidth - dragZone - 9;
            titleBox.SetBounds(9, (bar.Height - titleBox.Height) / 2, Math.Max(40, width), titleBox.Height);
        }

        /// <summary>
        /// 更新工作列與 Alt+Tab 顯示的名稱。
        /// 只在失去焦點時呼叫；組字中一律跳過，SetWindowText 會把組字打斷。
        /// </summary>
        public void RefreshWindowTitle()
        {
            if (IsDisposed || IsComposing) return;
            string s = Summary();
            if (Text != s) Text = s;
        }

        /// <summary>位置、大小、內文以視窗現況為準寫回 Data。</summary>
        public void SyncToData()
        {
            if (IsDisposed) return;
            if (WindowState == FormWindowState.Normal)
            {
                Data.X = Left;
                Data.Y = Top;
                Data.W = Width;
                Data.H = Height;
            }
            Data.Title = titleBox.Text;
            Data.Text = box.Text;
        }

        /// <summary>清單與工作列顯示用：有標題就用標題，沒填才退回內文第一行。</summary>
        public string Summary()
        {
            string t = IsDisposed ? (Data.Title ?? "") : titleBox.Text;
            t = t.Trim();
            if (t.Length > 0) return t.Length > 46 ? t.Substring(0, 46) + "…" : t;

            string body = IsDisposed ? (Data.Text ?? "") : box.Text;
            string first = Ui.FirstLine(body, 46);
            return first.Length == 0 ? "（空白便條）" : first;
        }

        public void SetColor(string key)
        {
            Data.Color = key;
            ApplyStyle();
            NoteManager.RequestSave();
            NoteManager.RefreshList();
        }

        private ContextMenuStrip BuildMenu()
        {
            var m = new ContextMenuStrip();
            m.Font = Ui.NewFont(9.5);

            m.Items.Add("新增便條").Click += delegate { NoteManager.Add(this); };
            m.Items.Add("便條清單…").Click += delegate { NoteManager.ShowList(); };
            m.Items.Add(new ToolStripSeparator());

            var colorMenu = new ToolStripMenuItem("顏色");
            foreach (Theme t in Themes.All)
            {
                Theme captured = t;
                var item = new ToolStripMenuItem(t.Label);
                item.Name = "color";
                item.Tag = t.Key;
                item.Image = MakeSwatch(t);
                item.Click += delegate { SetColor(captured.Key); };
                colorMenu.DropDownItems.Add(item);
            }
            m.Items.Add(colorMenu);

            var opacityMenu = new ToolStripMenuItem("透明度");
            foreach (double o in Ui.OpacitySteps)
            {
                double captured = o;
                var item = new ToolStripMenuItem(((int)(o * 100)) + "%");
                item.Name = "op";
                item.Tag = o;
                item.Click += delegate
                {
                    Data.Opacity = captured;
                    UpdateOpacity();
                    NoteManager.RequestSave();
                };
                opacityMenu.DropDownItems.Add(item);
            }
            opacityMenu.DropDownItems.Add(new ToolStripSeparator());
            var fade = new ToolStripMenuItem("滑鼠移開時自動淡化");
            fade.Name = "fade";
            fade.Click += delegate
            {
                Data.Fade = !Data.Fade;
                UpdateOpacity();
                NoteManager.RequestSave();
            };
            opacityMenu.DropDownItems.Add(fade);
            m.Items.Add(opacityMenu);

            var fontMenu = new ToolStripMenuItem("字級");
            foreach (double fs in Ui.FontSteps)
            {
                double captured = fs;
                var item = new ToolStripMenuItem(fs.ToString("0.##") + " pt");
                item.Name = "fs";
                item.Tag = fs;
                item.Click += delegate
                {
                    Data.FontSize = captured;
                    ApplyStyle();
                    NoteManager.RequestSave();
                };
                fontMenu.DropDownItems.Add(item);
            }
            m.Items.Add(fontMenu);

            m.Items.Add(new ToolStripSeparator());

            var top = new ToolStripMenuItem("永遠置頂");
            top.Name = "topmost";
            top.Click += delegate { ToggleTopMost(); };
            m.Items.Add(top);

            m.Items.Add("複製全部內容").Click += delegate
            {
                if (box.TextLength == 0) return;
                // RichTextBox.Text 的換行只有 \n，直接丟剪貼簿貼到記事本會擠成一行
                Clipboard.SetText(box.Text.Replace("\r\n", "\n").Replace("\r", "\n").Replace("\n", "\r\n"));
            };

            m.Items.Add(new ToolStripSeparator());
            m.Items.Add("隱藏這張（不刪除）").Click += delegate { NoteManager.Hide(this); };
            m.Items.Add("刪除這張便條").Click += delegate { NoteManager.Remove(this); };

            m.Opening += delegate { SyncMenuChecks(m); };
            return m;
        }

        private void SyncMenuChecks(ContextMenuStrip m)
        {
            foreach (ToolStripItem raw in m.Items)
            {
                var item = raw as ToolStripMenuItem;
                if (item == null) continue;
                if (item.Name == "topmost") item.Checked = Data.TopMost;

                foreach (ToolStripItem rawSub in item.DropDownItems)
                {
                    var sub = rawSub as ToolStripMenuItem;
                    if (sub == null) continue;
                    switch (sub.Name)
                    {
                        case "color": sub.Checked = (string)sub.Tag == Data.Color; break;
                        case "op":    sub.Checked = (double)sub.Tag == Data.Opacity; break;
                        case "fs":    sub.Checked = (double)sub.Tag == Data.FontSize; break;
                        case "fade":  sub.Checked = Data.Fade; break;
                    }
                }
            }
        }

        public static Bitmap MakeSwatch(Theme t)
        {
            var bmp = new Bitmap(16, 16);
            using (Graphics g = Graphics.FromImage(bmp))
            using (var br = new SolidBrush(t.Bg))
            // 邊框用 Btn 這個深色：用 Bar 的話，淺色色塊放在淺色背景上會糊掉
            using (var pen = new Pen(t.Btn))
            {
                g.FillRectangle(br, 2, 2, 12, 12);
                g.DrawRectangle(pen, 2, 2, 11, 11);
            }
            return bmp;
        }
    }
}
