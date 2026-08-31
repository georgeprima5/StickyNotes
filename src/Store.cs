using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using System.Web.Script.Serialization;

namespace StickyNotes
{
    /// <summary>notes.json 的讀寫。寫入自己排版，方便使用者直接開來看或手動備份。</summary>
    internal static class Store
    {
        private static readonly string Dir =
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "StickyNotes");

        public static string Folder { get { return Dir; } }
        public static string FilePath { get { return Path.Combine(Dir, "notes.json"); } }
        private static string TmpPath { get { return FilePath + ".tmp"; } }
        private static string BakPath { get { return FilePath + ".bak"; } }

        public static List<NoteData> Load()
        {
            // 上次寫檔若在「換檔」途中被中斷：主檔不見但 .tmp 是寫完的新檔——先救回來
            try
            {
                if (!File.Exists(FilePath) && File.Exists(TmpPath))
                {
                    File.Move(TmpPath, FilePath);
                }
            }
            catch { }

            List<NoteData> rows;
            if (TryLoadFile(FilePath, out rows)) return rows;

            // 主檔在但讀不出來（半個檔、被改壞）：把現場留下來，改用上一版備份。
            // 注意：主檔是「合法的空清單」不會走到這裡——刪光便條是使用者的決定，不能復活。
            try
            {
                if (File.Exists(FilePath)) File.Copy(FilePath, FilePath + ".corrupt", true);
            }
            catch { }
            if (TryLoadFile(BakPath, out rows)) return rows;
            return new List<NoteData>();
        }

        /// <summary>檔案存在且解析成功才回 true（空清單也算成功）。</summary>
        private static bool TryLoadFile(string path, out List<NoteData> result)
        {
            result = new List<NoteData>();
            try
            {
                if (!File.Exists(path)) return false;
                string txt = File.ReadAllText(path, Encoding.UTF8);
                if (string.IsNullOrEmpty(txt.Trim())) return false;

                var ser = new JavaScriptSerializer();
                ser.MaxJsonLength = int.MaxValue;
                var rows = ser.Deserialize<List<NoteData>>(txt);
                if (rows == null) return false;

                foreach (var r in rows)
                {
                    if (r == null) continue;
                    if (string.IsNullOrEmpty(r.Id)) r.Id = Guid.NewGuid().ToString("N");
                    if (r.Title == null) r.Title = "";
                    if (r.Text == null) r.Text = "";
                    if (r.W < 170) r.W = 290;
                    if (r.H < 120) r.H = 240;
                    if (r.Opacity < 0.2 || r.Opacity > 1.0) r.Opacity = 1.0;
                    if (r.FontSize < 6 || r.FontSize > 48) r.FontSize = 11.0;
                    result.Add(r);
                }
                return true;
            }
            catch
            {
                result.Clear();
                return false;
            }
        }

        public static void Save(List<NoteData> rows)
        {
            try
            {
                if (!Directory.Exists(Dir)) Directory.CreateDirectory(Dir);

                var sb = new StringBuilder();
                sb.Append("[\r\n");
                for (int i = 0; i < rows.Count; i++)
                {
                    NoteData d = rows[i];
                    sb.Append("  {\r\n");
                    Field(sb, "Id", Quote(d.Id), true);
                    Field(sb, "Title", Quote(d.Title), true);
                    Field(sb, "Text", Quote(d.Text), true);
                    Field(sb, "X", Num(d.X), true);
                    Field(sb, "Y", Num(d.Y), true);
                    Field(sb, "W", Num(d.W), true);
                    Field(sb, "H", Num(d.H), true);
                    Field(sb, "Color", Quote(d.Color), true);
                    Field(sb, "Opacity", Num(d.Opacity), true);
                    Field(sb, "Fade", Bool(d.Fade), true);
                    Field(sb, "TopMost", Bool(d.TopMost), true);
                    Field(sb, "FontSize", Num(d.FontSize), true);
                    Field(sb, "Visible", Bool(d.Visible), false);
                    sb.Append(i < rows.Count - 1 ? "  },\r\n" : "  }\r\n");
                }
                sb.Append("]\r\n");

                // 先寫暫存再原子換檔；File.Replace 會把舊主檔順手變成 .bak，
                // 隨時都有上一版可退
                File.WriteAllText(TmpPath, sb.ToString(), new UTF8Encoding(false));
                if (File.Exists(FilePath))
                {
                    try
                    {
                        File.Replace(TmpPath, FilePath, BakPath);
                    }
                    catch
                    {
                        // 少數檔案系統不支援 Replace：退回兩步換檔。
                        // 中間仍有極小的中斷空窗，但 Load() 的 .tmp 救援會接住。
                        try { File.Copy(FilePath, BakPath, true); } catch { }
                        File.Delete(FilePath);
                        File.Move(TmpPath, FilePath);
                    }
                }
                else
                {
                    File.Move(TmpPath, FilePath);
                }
            }
            catch (Exception ex)
            {
                // 存檔失敗不該把程式打斷，但也絕不能無聲無息——
                // 之前就是因為完全沒有徵兆，壞了兩天才被發現。
                LogFailure(ex);
            }
        }

        /// <summary>把存檔失敗寫進 error.log，讓問題留下痕跡。</summary>
        private static void LogFailure(Exception ex)
        {
            try
            {
                if (!Directory.Exists(Dir)) Directory.CreateDirectory(Dir);
                File.AppendAllText(
                    Path.Combine(Dir, "error.log"),
                    DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "  存檔失敗\r\n" + ex + "\r\n\r\n",
                    new UTF8Encoding(false));
            }
            catch { }
        }

        private static void Field(StringBuilder sb, string name, string value, bool comma)
        {
            sb.Append("    \"").Append(name).Append("\": ").Append(value);
            sb.Append(comma ? ",\r\n" : "\r\n");
        }

        private static string Num(int v)
        {
            return v.ToString(CultureInfo.InvariantCulture);
        }

        private static string Num(double v)
        {
            return v.ToString("0.####", CultureInfo.InvariantCulture);
        }

        private static string Bool(bool v)
        {
            return v ? "true" : "false";
        }

        private static string Quote(string s)
        {
            if (s == null) return "\"\"";
            var sb = new StringBuilder(s.Length + 8);
            sb.Append('"');
            foreach (char c in s)
            {
                switch (c)
                {
                    case '"':  sb.Append("\\\""); break;
                    case '\\': sb.Append("\\\\"); break;
                    case '\r': sb.Append("\\r");  break;
                    case '\n': sb.Append("\\n");  break;
                    case '\t': sb.Append("\\t");  break;
                    default:
                        if (c < ' ')
                            sb.Append("\\u").Append(((int)c).ToString("x4", CultureInfo.InvariantCulture));
                        else
                            sb.Append(c);
                        break;
                }
            }
            sb.Append('"');
            return sb.ToString();
        }
    }
}
