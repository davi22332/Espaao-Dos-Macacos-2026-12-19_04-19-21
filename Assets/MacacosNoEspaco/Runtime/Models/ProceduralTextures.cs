using System.Collections.Generic;
using UnityEngine;

namespace MacacosNoEspaco.Models
{
    /// <summary>Texturas geradas por código: bandeiras dos 4 países e o decalque "MACACOS".</summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class ProceduralTextures
    {
        static readonly Dictionary<string, Texture2D> cache = new Dictionary<string, Texture2D>();

        static Texture2D New(int w, int h, Color fill)
        {
            var t = new Texture2D(w, h, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, anisoLevel = 8 };
            var px = new Color[w * h];
            for (int i = 0; i < px.Length; i++) px[i] = fill;
            t.SetPixels(px);
            return t;
        }

        static void Rect(Texture2D t, int x, int y, int w, int h, Color c)
        {
            for (int j = Mathf.Max(0, y); j < Mathf.Min(t.height, y + h); j++)
                for (int i = Mathf.Max(0, x); i < Mathf.Min(t.width, x + w); i++) t.SetPixel(i, j, c);
        }

        static void Disc(Texture2D t, float cx, float cy, float r, Color c)
        {
            for (int j = (int)(cy - r); j <= cy + r; j++)
                for (int i = (int)(cx - r); i <= cx + r; i++)
                    if (i >= 0 && j >= 0 && i < t.width && j < t.height && (i - cx) * (i - cx) + (j - cy) * (j - cy) <= r * r) t.SetPixel(i, j, c);
        }

        static void Star(Texture2D t, float cx, float cy, float r, Color c)
        {
            for (int j = (int)(cy - r); j <= cy + r; j++)
                for (int i = (int)(cx - r); i <= cx + r; i++)
                {
                    if (i < 0 || j < 0 || i >= t.width || j >= t.height) continue;
                    float dx = i - cx, dy = j - cy;
                    float ang = Mathf.Atan2(dy, dx), d = Mathf.Sqrt(dx * dx + dy * dy);
                    float k = Mathf.Abs(Mathf.Cos(2.5f * (ang - Mathf.PI / 2f)));
                    if (d <= r * (0.38f + 0.62f * Mathf.Pow(k, 1.6f))) t.SetPixel(i, j, c);
                }
        }

        public static Texture2D Flag(string country)
        {
            if (cache.TryGetValue("flag" + country, out var cached) && cached != null) return cached;
            const int W = 256, H = 160;
            Texture2D t;
            switch (country)
            {
                case "eua":
                    t = New(W, H, Color.white);
                    for (int s = 0; s < 13; s++) if (s % 2 == 0) Rect(t, 0, H - (s + 1) * H / 13, W, H / 13 + 1, MaterialKit.Hex("#b22234"));
                    Rect(t, 0, H - 7 * H / 13, W * 2 / 5, 7 * H / 13, MaterialKit.Hex("#3c3b6e"));
                    for (int r = 0; r < 5; r++) for (int c = 0; c < 6; c++) Disc(t, 10 + c * 16 + (r % 2) * 8, H - 10 - r * 12, 2.2f, Color.white);
                    break;
                case "urss":
                    t = New(W, H, MaterialKit.Hex("#cc0000"));
                    Star(t, 50, H - 40, 18, MaterialKit.Hex("#ffd700"));
                    Rect(t, 30, H - 60, 38, 6, MaterialKit.Hex("#ffd700"));
                    break;
                case "china":
                    t = New(W, H, MaterialKit.Hex("#de2910"));
                    Star(t, 50, H - 45, 24, MaterialKit.Hex("#ffde00"));
                    Star(t, 95, H - 18, 7, MaterialKit.Hex("#ffde00"));
                    Star(t, 110, H - 36, 7, MaterialKit.Hex("#ffde00"));
                    Star(t, 110, H - 56, 7, MaterialKit.Hex("#ffde00"));
                    Star(t, 95, H - 72, 7, MaterialKit.Hex("#ffde00"));
                    break;
                default: // europa
                    t = New(W, H, MaterialKit.Hex("#003399"));
                    for (int k = 0; k < 12; k++)
                    {
                        float a = k / 12f * MaterialKit_Tau;
                        Star(t, W / 2f + Mathf.Cos(a) * 46, H / 2f + Mathf.Sin(a) * 46, 7, MaterialKit.Hex("#ffcc00"));
                    }
                    break;
            }
            t.name = "flag_" + country;
            t.Apply(true);
            cache["flag" + country] = t;
            return t;
        }

        const float MaterialKit_Tau = Mathf.PI * 2f;

        // fonte bitmap 5x7: M A C O S N E P Ç e espaço
        static readonly Dictionary<char, string[]> font = new Dictionary<char, string[]>
        {
            ['M'] = new[] { "10001", "11011", "10101", "10101", "10001", "10001", "10001" },
            ['A'] = new[] { "01110", "10001", "10001", "11111", "10001", "10001", "10001" },
            ['C'] = new[] { "01111", "10000", "10000", "10000", "10000", "10000", "01111" },
            ['O'] = new[] { "01110", "10001", "10001", "10001", "10001", "10001", "01110" },
            ['S'] = new[] { "01111", "10000", "10000", "01110", "00001", "00001", "11110" },
            ['N'] = new[] { "10001", "11001", "10101", "10101", "10011", "10001", "10001" },
            ['E'] = new[] { "11111", "10000", "10000", "11110", "10000", "10000", "11111" },
            ['P'] = new[] { "11110", "10001", "10001", "11110", "10000", "10000", "10000" },
            ['Ç'] = new[] { "01111", "10000", "10000", "10000", "10000", "01111", "00100" },
            [' '] = new[] { "00000", "00000", "00000", "00000", "00000", "00000", "00000" },
        };

        /// <summary>Texto em pixels grandes sobre fundo transparente (decalque).</summary>
        public static Texture2D Text(string text, Color color, int cell = 8, bool bg = false, Color? bgColor = null)
        {
            string key = "txt" + text + color + cell + bg;
            if (cache.TryGetValue(key, out var cached) && cached != null) return cached;
            int w = (text.Length * 6 + 1) * cell, h = 9 * cell;
            var t = New(w, h, bg ? (bgColor ?? Color.black) : new Color(0, 0, 0, 0));
            for (int ci = 0; ci < text.Length; ci++)
            {
                if (!font.TryGetValue(char.ToUpperInvariant(text[ci]), out var g)) continue;
                for (int r = 0; r < 7; r++)
                    for (int c = 0; c < 5; c++)
                        if (g[r][c] == '1') Rect(t, (ci * 6 + 1 + c) * cell, h - (r + 1 + 1) * cell, cell, cell, color);
            }
            t.name = "text_" + text;
            t.filterMode = FilterMode.Point;
            t.Apply(true);
            cache[key] = t;
            return t;
        }
    }
}
