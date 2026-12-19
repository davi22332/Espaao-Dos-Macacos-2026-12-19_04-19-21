using UnityEngine;
using UnityEngine.Rendering.Universal;
using MacacosNoEspaco.Models;

namespace MacacosNoEspaco.Menu
{
    /// Cena 3D do fundo do menu: nebulosa, lua grande à direita e 3 macacos astronautas flutuando.
    public static class MenuBackground
    {
        public static GameObject Build()
        {
            var root = new GameObject("MenuBackground");
            root.transform.position = new Vector3(0, 6000, 0);

            var camGo = new GameObject("MenuCamera"); camGo.transform.SetParent(root.transform, false);
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color32(10, 14, 26, 255);
            cam.fieldOfView = 40; cam.nearClipPlane = 0.1f; cam.farClipPlane = 300; cam.depth = 100; cam.allowHDR = true;
            var data = camGo.AddComponent<UniversalAdditionalCameraData>();
            data.renderPostProcessing = true; data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;

            var lg = new GameObject("Sol"); lg.transform.SetParent(root.transform, false);
            lg.transform.rotation = Quaternion.Euler(22, 112, 0);
            var l = lg.AddComponent<Light>(); l.type = LightType.Directional; l.intensity = 2.4f; l.color = new Color(1f, 0.95f, 0.88f); l.shadows = LightShadows.None;

            // nebulosa + estrelas
            var neb = GameObject.CreatePrimitive(PrimitiveType.Quad); neb.name = "Nebulosa";
            Object.DestroyImmediate(neb.GetComponent<Collider>());
            neb.transform.SetParent(root.transform, false); neb.transform.localPosition = new Vector3(0, 0, 90); neb.transform.localScale = new Vector3(190, 107, 1);
            var sh = Shader.Find("Universal Render Pipeline/Unlit");
            var nm = new Material(sh); nm.name = "MenuNebulosa"; nm.SetTexture("_BaseMap", UiKit.Background()); nm.SetColor("_BaseColor", Color.white);
            neb.GetComponent<MeshRenderer>().sharedMaterial = nm;

            // lua
            var moon = GameObject.CreatePrimitive(PrimitiveType.Sphere); moon.name = "Lua";
            Object.DestroyImmediate(moon.GetComponent<Collider>());
            moon.transform.SetParent(root.transform, false); moon.transform.localPosition = new Vector3(19.5f, -2f, 28f); moon.transform.localScale = Vector3.one * 28f;
            moon.transform.localRotation = Quaternion.Euler(0, 200, 0);
            moon.GetComponent<MeshRenderer>().sharedMaterial = MaterialKit.Textured("menuMoon", MoonTexture());

            // macacos
            var pos = new[] { new Vector3(8.6f, 5.0f, 20f), new Vector3(12.2f, 0.9f, 20f), new Vector3(8.3f, -4.6f, 20f) };
            var rot = new[] { new Vector3(10, 150, -18), new Vector3(-6, 205, 14), new Vector3(8, 160, -10) };
            string[] pais = { "eua", "urss", "china" };
            for (int i = 0; i < 3; i++)
            {
                var m = MonkeyFactory.Build(i, pais[i], true, root.transform);
                m.name = "Macaco " + (i + 1);
                m.transform.localPosition = pos[i]; m.transform.localRotation = Quaternion.Euler(rot[i]); m.transform.localScale = Vector3.one * 2.1f;
                var fb = m.AddComponent<FloatBob>(); fb.amplitude = 0.35f; fb.speed = 0.7f + i * 0.13f; fb.phase = i * 2.1f; fb.sway = 7f + i;
            }
            return root;
        }

        static Texture2D MoonTexture()
        {
            int w = 512, h = 256;
            var t = new Texture2D(w, h, TextureFormat.RGB24, true) { wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Bilinear };
            var rnd = new System.Random(11);
            var cr = new Vector3[70];
            for (int i = 0; i < cr.Length; i++) cr[i] = new Vector3((float)rnd.NextDouble(), (float)rnd.NextDouble(), 0.008f + (float)rnd.NextDouble() * 0.04f);
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float u = x / (float)w, v = y / (float)h;
                    float n = Mathf.PerlinNoise(u * 8f, v * 5f) * 0.5f + Mathf.PerlinNoise(u * 32f, v * 20f) * 0.3f + Mathf.PerlinNoise(u * 90f, v * 60f) * 0.2f;
                    float g = 0.74f + (n - 0.5f) * 0.34f;
                    foreach (var c in cr)
                    {
                        float du = Mathf.Abs(u - c.x); if (du > 0.5f) du = 1 - du;
                        float d = Mathf.Sqrt(du * du * 4 + (v - c.y) * (v - c.y)) / c.z;
                        if (d < 1f) g -= 0.1f * (1 - d * d) * (d < 0.8f ? 1f : 0.2f);
                        else if (d < 1.15f) g += 0.06f;
                    }
                    g = Mathf.Clamp01(g);
                    t.SetPixel(x, y, new Color(g, g, g * 0.99f));
                }
            t.Apply(true);
            return t;
        }
    }
}
