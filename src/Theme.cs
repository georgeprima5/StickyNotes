using System;
using System.Drawing;

namespace StickyNotes
{
    /// <summary>一組便條配色：Bg=本體、Bar=標題列與外框、Fg=內文、Btn=標題列文字與按鈕。</summary>
    internal sealed class Theme
    {
        public readonly string Key;
        public readonly string Label;
        public readonly Color Bg;
        public readonly Color Bar;
        public readonly Color Fg;
        public readonly Color Btn;

        public Theme(string key, string label, string bg, string bar, string fg, string btn)
        {
            Key = key;
            Label = label;
            Bg = ColorTranslator.FromHtml(bg);
            Bar = ColorTranslator.FromHtml(bar);
            Fg = ColorTranslator.FromHtml(fg);
            Btn = ColorTranslator.FromHtml(btn);
        }
    }

    internal static class Themes
    {
        public static readonly Theme[] All = new Theme[]
        {
            new Theme("yellow", "黃",   "#FFF7B0", "#F2DE6E", "#3B3416", "#6B5F22"),
            new Theme("green",  "綠",   "#DCF5C8", "#AEE08C", "#25381A", "#436129"),
            new Theme("blue",   "藍",   "#D2E9FB", "#96CAEE", "#17303F", "#255574"),
            new Theme("pink",   "粉",   "#FBD8E6", "#F0A9C4", "#40202D", "#7A3350"),
            new Theme("purple", "紫",   "#E6DAF8", "#C3AAEA", "#2D2142", "#553A85"),
            new Theme("orange", "橘",   "#FFE3C6", "#F8BE87", "#42290F", "#8A4E12"),
            new Theme("slate",  "深灰", "#3B404C", "#2A2E38", "#E7EAF0", "#AFB7C6")
        };

        public static Theme Get(string key)
        {
            if (!string.IsNullOrEmpty(key))
            {
                for (int i = 0; i < All.Length; i++)
                {
                    if (All[i].Key == key) return All[i];
                }
            }
            return All[0];
        }

        public static Theme ByIndex(int i)
        {
            return All[((i % All.Length) + All.Length) % All.Length];
        }

        public static Color Blend(Color from, Color to, double ratio)
        {
            return Color.FromArgb(
                (int)(from.R + (to.R - from.R) * ratio),
                (int)(from.G + (to.G - from.G) * ratio),
                (int)(from.B + (to.B - from.B) * ratio));
        }
    }
}
