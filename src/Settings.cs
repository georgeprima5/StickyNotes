using System;
using System.IO;
using System.Text;
using System.Web.Script.Serialization;

namespace StickyNotes
{
    public class SettingsData
    {
        public string ListColor { get; set; }
        public bool ListTopMost { get; set; }

        public SettingsData()
        {
            ListColor = "slate";
            ListTopMost = false;    // 清單預設不釘選，要釘的人自己按圖釘
        }
    }

    /// <summary>便條以外的偏好設定，跟 notes.json 分開存，免得動到便條的檔案格式。</summary>
    internal static class Settings
    {
        public static SettingsData Data = new SettingsData();

        private static string FilePath
        {
            get { return Path.Combine(Store.Folder, "settings.json"); }
        }

        public static void Load()
        {
            try
            {
                if (!File.Exists(FilePath)) return;
                string txt = File.ReadAllText(FilePath, Encoding.UTF8);
                if (string.IsNullOrEmpty(txt.Trim())) return;

                var ser = new JavaScriptSerializer();
                SettingsData d = ser.Deserialize<SettingsData>(txt);
                if (d != null)
                {
                    if (string.IsNullOrEmpty(d.ListColor)) d.ListColor = "slate";
                    Data = d;
                }
            }
            catch
            {
                Data = new SettingsData();
            }
        }

        public static void Save()
        {
            try
            {
                if (!Directory.Exists(Store.Folder)) Directory.CreateDirectory(Store.Folder);
                var sb = new StringBuilder();
                sb.Append("{\r\n");
                sb.Append("  \"ListColor\": \"").Append(Data.ListColor).Append("\",\r\n");
                sb.Append("  \"ListTopMost\": ").Append(Data.ListTopMost ? "true" : "false").Append("\r\n");
                sb.Append("}\r\n");
                File.WriteAllText(FilePath, sb.ToString(), new UTF8Encoding(false));
            }
            catch { }
        }
    }
}
