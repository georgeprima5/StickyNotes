using System;

namespace StickyNotes
{
    /// <summary>存進 notes.json 的一筆便條。欄位名沿用舊 PowerShell 版，舊資料可直接讀。</summary>
    public class NoteData
    {
        public string Id { get; set; }
        public string Title { get; set; }
        public string Text { get; set; }
        public int X { get; set; }
        public int Y { get; set; }
        public int W { get; set; }
        public int H { get; set; }
        public string Color { get; set; }
        public double Opacity { get; set; }
        public bool Fade { get; set; }
        public bool TopMost { get; set; }
        public double FontSize { get; set; }
        public bool Visible { get; set; }

        public NoteData()
        {
            Id = Guid.NewGuid().ToString("N");
            Title = "";
            Text = "";
            W = 290;
            H = 240;
            Color = "yellow";
            Opacity = 1.0;
            Fade = false;
            TopMost = true;
            FontSize = 11.0;
            Visible = true;
        }
    }
}
