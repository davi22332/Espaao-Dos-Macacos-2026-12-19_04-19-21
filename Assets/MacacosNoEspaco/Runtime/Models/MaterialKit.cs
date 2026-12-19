using System.Collections.Generic;
using UnityEngine;

namespace MacacosNoEspaco.Models
{
    /// <summary>Materiais URP Lit (PBR) compartilhados pelos modelos. Criados sob demanda e reaproveitados.</summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class MaterialKit
    {
        static readonly Dictionary<string, Material> cache = new Dictionary<string, Material>();

        public static Color Hex(string h)
        {
            ColorUtility.TryParseHtmlString(h, out var c);
            return c;
        }

        static Shader Lit => Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");

        public static Material Get(string key, Color color, float metallic = 0f, float smooth = 0.5f,
            Color? emission = null, bool transparent = false, bool doubleSided = false, Texture tex = null)
        {
            if (cache.TryGetValue(key, out var m) && m != null) return m;
            m = new Material(Lit) { name = key };
            m.SetColor("_BaseColor", color);
            m.SetColor("_Color", color);
            m.SetFloat("_Metallic", metallic);
            m.SetFloat("_Smoothness", smooth);
            if (tex != null) { m.SetTexture("_BaseMap", tex); m.SetTexture("_MainTex", tex); }
            if (emission.HasValue)
            {
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", emission.Value);
                m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            }
            if (doubleSided) m.SetFloat("_Cull", 0f);
            if (transparent)
            {
                m.SetFloat("_Surface", 1f);
                m.SetFloat("_Blend", 0f);
                m.SetOverrideTag("RenderType", "Transparent");
                m.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
                m.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                m.SetInt("_ZWrite", 0);
                m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            }
            cache[key] = m;
            return m;
        }

        public static Material Paint(string hex, float metal = 0.1f, float smooth = 0.55f) => Get("paint" + hex + metal + smooth, Hex(hex), metal, smooth);
        public static Material Metal(string hex, float smooth = 0.75f) => Get("metal" + hex + smooth, Hex(hex), 1f, smooth);
        public static Material Dark => Get("dark", Hex("#1c1f26"), 0.6f, 0.45f);
        public static Material Hull => Paint("#e8e8ec", 0.15f, 0.6f);
        public static Material Orange => Paint("#e07a1f", 0.1f, 0.5f);
        public static Material Rivet => Metal("#9aa0aa", 0.6f);
        public static Material Glass => Get("glass", new Color(0.55f, 0.8f, 1f, 0.35f), 0.1f, 0.95f, null, true, true);
        public static Material Fur => Paint("#8a5a2b", 0f, 0.15f);
        public static Material Flame => Get("flame", new Color(1f, 0.6f, 0.15f, 0.8f), 0f, 0f, new Color(4f, 1.8f, 0.4f), true, true);
        public static Material Gold => Metal("#d9b04a", 0.85f);
        public static Material Led(string hex) => Get("led" + hex, Hex(hex), 0f, 0.5f, Hex(hex) * 3f);

        /// <summary>Material com textura (bandeiras, decalques).</summary>
        public static Material Textured(string key, Texture2D tex, bool transparent = false)
            => Get("tex" + key, Color.white, 0f, 0.4f, null, transparent, true, tex);
    }
}
