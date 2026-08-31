using System;
using System.Windows.Forms;

namespace StickyNotes
{
    /// <summary>
    /// 輸入法「組字中」的狀態。
    ///
    /// 中文輸入法按下注音後會進入組字狀態，候選字視窗跟著開著，直到選完字才結束。
    /// 這段期間對視窗做 SetWindowText（例如更新工作列標題）會把組字打斷，
    /// 使用者看到的就是「打到一半字被吃掉」。停下來看候選字時最容易中招。
    /// </summary>
    internal interface IImeAware
    {
        bool Composing { get; }
        void ResetComposing();
    }

    internal static class ImeMsg
    {
        public const int WM_IME_STARTCOMPOSITION = 0x010D;
        public const int WM_IME_ENDCOMPOSITION   = 0x010E;
    }

    /// <summary>便條內文，會回報自己是否正在組字。</summary>
    internal class NoteBox : RichTextBox, IImeAware
    {
        private bool composing;
        public bool Composing { get { return composing; } }
        public void ResetComposing() { composing = false; }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == ImeMsg.WM_IME_STARTCOMPOSITION) composing = true;
            else if (m.Msg == ImeMsg.WM_IME_ENDCOMPOSITION) composing = false;
            base.WndProc(ref m);
        }

        protected override void OnLostFocus(EventArgs e)
        {
            composing = false;      // 焦點都走了，組字狀態不可能還留著
            base.OnLostFocus(e);
        }
    }

    /// <summary>標題輸入框，同上。</summary>
    internal class NoteTitleBox : TextBox, IImeAware
    {
        private bool composing;
        public bool Composing { get { return composing; } }
        public void ResetComposing() { composing = false; }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == ImeMsg.WM_IME_STARTCOMPOSITION) composing = true;
            else if (m.Msg == ImeMsg.WM_IME_ENDCOMPOSITION) composing = false;
            base.WndProc(ref m);
        }

        protected override void OnLostFocus(EventArgs e)
        {
            composing = false;
            base.OnLostFocus(e);
        }
    }
}
