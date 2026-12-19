using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace MacacosNoEspaco.Menu
{
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class UiKit
    {
        public static readonly Color Orange = new Color32(0xF5, 0xA6, 0x23, 255);
        public static readonly Color Gold = new Color32(0xFF, 0xB0, 0x20, 255);
        public static readonly Color Panel = new Color32(0x13, 0x1A, 0x2B, 250); public static readonly Color Border = new Color32(0x25, 0x30, 0x49, 255); public static readonly Color Green = new Color32(0x3D, 0xDC, 0x84, 255); public static readonly Color Red = new Color32(0xE5, 0x48, 0x4D, 255);
        public static readonly Color Card = new Color32(0x16, 0x1F, 0x36, 255);
        public static readonly Color Muted = new Color32(0x8A, 0x94, 0xAD, 255);
        public static readonly Color Ink = new Color32(0xE8, 0xEC, 0xF5, 255);

        static Font font;
        static Sprite rounded;
        static readonly Dictionary<int, Texture2D> flags = new Dictionary<int, Texture2D>();
        static Texture2D bg;

        public static Font Font { get { if (font == null) font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"); return font; } }

        public static Sprite Rounded
        {
            get
            {
                if (rounded != null) return rounded;
                int s = 64, r = 20;
                var t = new Texture2D(s, s, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear };
                for (int y = 0; y < s; y++)
                    for (int x = 0; x < s; x++)
                    {
                        float dx = Mathf.Max(Mathf.Max(r - x - 0.5f, x + 0.5f - (s - r)), 0);
                        float dy = Mathf.Max(Mathf.Max(r - y - 0.5f, y + 0.5f - (s - r)), 0);
                        t.SetPixel(x, y, new Color(1, 1, 1, Mathf.Clamp01(r - Mathf.Sqrt(dx * dx + dy * dy) + 0.5f)));
                    }
                t.Apply();
                rounded = Sprite.Create(t, new Rect(0, 0, s, s), new Vector2(.5f, .5f), 100, 0, SpriteMeshType.FullRect, new Vector4(r, r, r, r));
                return rounded;
            }
        }

        public static RectTransform Obj(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }

        public static RectTransform Stretch(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = rt.offsetMax = Vector2.zero; return rt;
        }

        public static RectTransform At(RectTransform rt, float ax, float ay, float x, float y, float w, float h)
        {
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(ax, ay);
            rt.anchoredPosition = new Vector2(x, y); rt.sizeDelta = new Vector2(w, h); return rt;
        }

        public static Image Box(Transform p, string name, Color c, bool round = true)
        {
            var rt = Obj(name, p);
            var i = rt.gameObject.AddComponent<Image>();
            i.color = c;
            if (round) { i.sprite = Rounded; i.type = Image.Type.Sliced; }
            return i;
        }

        public static Text Label(Transform p, string s, int size, Color c, TextAnchor a = TextAnchor.UpperLeft, FontStyle fs = FontStyle.Normal)
        {
            var rt = Obj("Texto", p);
            var t = rt.gameObject.AddComponent<Text>();
            t.font = Font; t.text = s; t.fontSize = size; t.color = c; t.alignment = a; t.fontStyle = fs;
            t.horizontalOverflow = HorizontalWrapMode.Wrap; t.verticalOverflow = VerticalWrapMode.Overflow;
            t.raycastTarget = false; t.supportRichText = true;
            return t;
        }

        /// style: 0 primário (laranja), 1 secundário (contorno escuro), 2 item de menu (só texto)
        public static Button Btn(Transform p, string label, Action onClick, int style, int size = 22)
        {
            var img = Box(p, "Botão " + label, Color.white);
            var b = img.gameObject.AddComponent<Button>();
            b.targetGraphic = img;
            Color n, h, pr;
            Color txt;
            if (style == 0) { n = Orange; h = new Color(1f, 0.74f, 0.3f); pr = new Color(.85f, .5f, .1f); txt = new Color(.12f, .08f, .02f); }
            else if (style == 1) { n = new Color(.1f, .15f, .3f); h = new Color(.18f, .25f, .45f); pr = new Color(.06f, .09f, .2f); txt = Ink; }
            else { n = new Color(1, 1, 1, 0); h = new Color(1f, .8f, .3f, .14f); pr = new Color(1f, .8f, .3f, .28f); txt = Gold; }
            var cb = b.colors; cb.normalColor = n; cb.highlightedColor = h; cb.pressedColor = pr; cb.selectedColor = n;
            cb.disabledColor = new Color(n.r, n.g, n.b, n.a * 0.4f); cb.colorMultiplier = 1; cb.fadeDuration = 0.08f; b.colors = cb;
            var t = Label(img.transform, label, size, txt, style == 2 ? TextAnchor.MiddleLeft : TextAnchor.MiddleCenter, FontStyle.Bold);
            Stretch(t.rectTransform);
            if (style == 2) { t.rectTransform.offsetMin = new Vector2(14, 0); var gl = t.gameObject.AddComponent<Outline>(); gl.effectColor = new Color(1f, 0.62f, 0.1f, 0.55f); gl.effectDistance = new Vector2(2.5f, -2.5f); gl.enabled = false; var hg = img.gameObject.AddComponent<HoverGlow>(); hg.text = t; hg.glow = gl; hg.baseColor = Gold; }
            if (onClick != null) b.onClick.AddListener(() => onClick());
            return b;
        }

        public static Texture2D Background()
        {
            if (bg != null) return bg;
            int w = 512, h = 288;
            bg = new Texture2D(w, h, TextureFormat.RGB24, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            var rnd = new System.Random(7);
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float u = x / (float)w, v = y / (float)h;
                    float band = Mathf.Exp(-Mathf.Pow((u * 0.8f + v * 0.9f - 0.78f) * 3.2f, 2));
                    float n = Mathf.PerlinNoise(u * 6f, v * 6f) * 0.6f + Mathf.PerlinNoise(u * 14f, v * 14f) * 0.4f;
                    float k = band * (0.35f + 0.65f * n);
                    var c = new Color(0.02f, 0.03f, 0.08f) + new Color(0.62f, 0.52f, 0.68f) * k * 0.9f;
                    bg.SetPixel(x, y, c);
                }
            for (int i = 0; i < 260; i++)
            {
                int x = rnd.Next(w), y = rnd.Next(h); float b = 0.4f + (float)rnd.NextDouble() * 0.6f;
                bg.SetPixel(x, y, new Color(b, b, b));
            }
            bg.Apply();
            return bg;
        }

        // ---------- bandeiras procedurais ----------
        public static Texture2D Flag(int id)
        {
            Texture2D t;
            if (flags.TryGetValue(id, out t) && t != null) return t;
            int w = 96, h = 60;
            t = new Texture2D(w, h, TextureFormat.RGB24, false) { filterMode = FilterMode.Bilinear };
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float u = x / (float)w, v = 1f - y / (float)h; // v=0 topo
                    t.SetPixel(x, y, FlagPixel(id, u, v, w, h));
                }
            t.Apply(); flags[id] = t; return t;
        }

        static Color FlagPixel(int id, float u, float v, int w, int h)
        {
            var red = new Color(0.78f, 0.06f, 0.06f); var yel = new Color(1f, 0.85f, 0.1f);
            if (id == 0)
            {
                bool cant = u < 0.42f && v < 0.54f;
                if (cant)
                {
                    float gx = (u / 0.42f) * 6f, gy = (v / 0.54f) * 5f;
                    float fx = Mathf.Abs(gx - Mathf.Round(gx)), fy = Mathf.Abs(gy - Mathf.Round(gy));
                    return (fx < 0.12f && fy < 0.12f && gx > 0.4f && gy > 0.4f) ? Color.white : new Color(0.1f, 0.18f, 0.5f);
                }
                return ((int)(v * 13)) % 2 == 0 ? new Color(0.75f, 0.1f, 0.18f) : Color.white;
            }
            if (id == 1) { return InStar(u * w, v * h, w * 0.14f, h * 0.2f, h * 0.17f) ? yel : red; }
            if (id == 2)
            {
                if (InStar(u * w, v * h, w * 0.17f, h * 0.3f, h * 0.2f)) return yel;
                float[,] p = { { 0.33f, 0.12f }, { 0.38f, 0.24f }, { 0.38f, 0.38f }, { 0.33f, 0.5f } };
                for (int i = 0; i < 4; i++) if (InStar(u * w, v * h, w * p[i, 0], h * p[i, 1], h * 0.06f)) return yel;
                return red;
            }
            var blue = new Color(0.05f, 0.2f, 0.62f);
            float cx = 0.5f * w, cy = 0.5f * h, px = u * w, py = v * h;
            for (int i = 0; i < 12; i++)
            {
                float a = i * Mathf.PI / 6f;
                float dx = px - (cx + Mathf.Cos(a) * h * 0.32f), dy = py - (cy + Mathf.Sin(a) * h * 0.32f);
                if (dx * dx + dy * dy < h * h * 0.0025f) return yel;
            }
            return blue;
        }

        static bool InStar(float px, float py, float cx, float cy, float R)
        {
            var pts = new Vector2[10];
            for (int i = 0; i < 10; i++)
            {
                float a = -Mathf.PI / 2 + i * Mathf.PI / 5f; float r = (i % 2 == 0) ? R : R * 0.382f;
                pts[i] = new Vector2(cx + Mathf.Cos(a) * r, cy + Mathf.Sin(a) * r);
            }
            bool inside = false;
            for (int i = 0, j = 9; i < 10; j = i++)
                if (((pts[i].y > py) != (pts[j].y > py)) && (px < (pts[j].x - pts[i].x) * (py - pts[i].y) / (pts[j].y - pts[i].y) + pts[i].x)) inside = !inside;
            return inside;
        }
    }
}
