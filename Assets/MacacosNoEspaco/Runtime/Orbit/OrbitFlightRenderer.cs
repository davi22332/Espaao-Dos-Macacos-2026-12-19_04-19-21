using System.Collections.Generic;
using UnityEngine;
using MacacosNoEspaco.Data;
using MacacosNoEspaco.Models;

namespace MacacosNoEspaco.Orbit
{
    /// <summary>
    /// Visual de voo em escala real, centrado na nave (origem flutuante): mostra o foguete montado no Hangar com chama,
    /// o planeta como esfera de alta resolução, solo local para dar noção de velocidade, Sol, céu e câmera orbital.
    /// Corpos muito distantes são aproximados por proxies (mesmo tamanho angular).
    /// </summary>
    public sealed class OrbitFlightRenderer
    {
        const double NearLimit = 2e6;            // até aqui, posições reais (m)
        const float GroundSize = 80000f;
        const float GroundTile = 24f;

        public bool Active { get; private set; }

        OrbitSimulation sim;
        Camera cam;
        GameObject root, pivot, rocketGO, groundGO, flameGO;
        Material groundMat, flameMat, flameCore;
        Light sun, flameLight;
        readonly Dictionary<string, Transform> bodyViews = new Dictionary<string, Transform>();
        readonly List<Light> disabledLights = new List<Light>();

        OrbitVessel builtFor;
        int builtDiscards = -1;
        float rocketHeight = 10f;
        float flameBaseRadius = 0.6f;

        float yaw = 18f, pitch = 12f;
        double dist = 40;
        bool distSet;

        // estado da câmera/ambiente salvo
        float oNear, oFar; CameraClearFlags oClear; Color oBg; bool oHdr;
        UnityEngine.Rendering.AmbientMode oAmb; Color oAmbColor;

        public void Enter(OrbitSimulation simulation, Camera camera)
        {
            sim = simulation; cam = camera;
            if (cam == null) return;
            oNear = cam.nearClipPlane; oFar = cam.farClipPlane; oClear = cam.clearFlags; oBg = cam.backgroundColor; oHdr = cam.allowHDR;
            oAmb = RenderSettings.ambientMode; oAmbColor = RenderSettings.ambientLight;

            disabledLights.Clear();
            foreach (var l in Object.FindObjectsByType<Light>()) if (l.enabled) { l.enabled = false; disabledLights.Add(l); }

            root = new GameObject("VooEscalaReal");
            var sg = new GameObject("Sol"); sg.transform.SetParent(root.transform, false);
            sun = sg.AddComponent<Light>(); sun.type = LightType.Directional; sun.intensity = 2.0f; sun.shadows = LightShadows.Soft;
            sun.color = new Color(1f, 0.96f, 0.88f);

            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.allowHDR = true;
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;

            pivot = new GameObject("Nave"); pivot.transform.SetParent(root.transform, false);

            // solo local
            var gb = new MeshBuilder();
            groundMat = new Material(Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard")) { name = "SoloLocal" };
            groundMat.SetFloat("_Smoothness", 0.05f);
            groundMat.mainTexture = MakeGroundTexture();
            groundMat.mainTextureScale = new Vector2(GroundSize / GroundTile, GroundSize / GroundTile);
            gb.AddBox(groundMat, new Vector3(GroundSize, 0.4f, GroundSize), Matrix4x4.Translate(new Vector3(0, -0.2f, 0)));
            groundGO = gb.ToGameObject("Solo", root.transform);

            // chama
            flameMat = MaterialKit.Flame;
            flameCore = MaterialKit.Get("flamecore", new Color(1f, 0.95f, 0.7f, 0.9f), 0f, 0f, new Color(6f, 5f, 3f), true, true);
            var fb = new MeshBuilder();
            fb.AddCylinder(flameMat, 0.0f, 1.0f, 1f, 20, Matrix4x4.Translate(new Vector3(0, -0.5f, 0)), false);
            fb.AddCylinder(flameCore, 0.0f, 0.55f, 0.6f, 16, Matrix4x4.Translate(new Vector3(0, -0.3f, 0)), false);
            flameGO = fb.ToGameObject("Chama", pivot.transform);
            var lg = new GameObject("LuzChama"); lg.transform.SetParent(flameGO.transform, false);
            lg.transform.localPosition = new Vector3(0, -0.4f, 0);
            flameLight = lg.AddComponent<Light>(); flameLight.type = LightType.Point; flameLight.color = new Color(1f, 0.6f, 0.25f); flameLight.range = 40f; flameLight.intensity = 0f;

            foreach (var b in sim.Bodies) CreateBodyView(b);

            builtFor = null; builtDiscards = -1; distSet = false;
            Active = true;
        }

        public void Exit()
        {
            if (!Active) return;
            Active = false;
            if (root) Object.Destroy(root);
            bodyViews.Clear();
            foreach (var l in disabledLights) if (l) l.enabled = true;
            disabledLights.Clear();
            if (cam)
            {
                cam.nearClipPlane = oNear; cam.farClipPlane = oFar; cam.clearFlags = oClear; cam.backgroundColor = oBg; cam.allowHDR = oHdr;
            }
            RenderSettings.ambientMode = oAmb; RenderSettings.ambientLight = oAmbColor;
        }

        // ---------- corpos ----------
        void CreateBodyView(OrbitBody b)
        {
            var go = new GameObject("Corpo_" + b.Id);
            go.transform.SetParent(root.transform, false);
            go.AddComponent<MeshFilter>().sharedMesh = UnitSphere();
            var mr = go.AddComponent<MeshRenderer>();
            var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            var m = new Material(shader) { name = "Mat_" + b.Id };
            Color c; ColorUtility.TryParseHtmlString(b.ColorHex ?? "#888888", out c);
            if (b.IsStar)
            {
                m.SetColor("_BaseColor", c); m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", c * 3.5f);
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            else
            {
                m.mainTexture = MakeBodyTexture(b, c);
                m.SetColor("_BaseColor", Color.white);
                m.SetFloat("_Smoothness", b.Id == "terra" ? 0.35f : 0.08f);
            }
            mr.sharedMaterial = m;
            bodyViews[b.Id] = go.transform;
        }

        static Mesh unit;
        static Mesh UnitSphere()
        {
            if (unit != null) return unit;
            const int seg = 192, rings = 96;
            var v = new Vector3[(seg + 1) * (rings + 1)]; var uv = new Vector2[v.Length]; var tris = new int[seg * rings * 6];
            for (int y = 0; y <= rings; y++)
            {
                float lat = Mathf.PI * y / rings;
                for (int x = 0; x <= seg; x++)
                {
                    float lon = Mathf.PI * 2f * x / seg;
                    int i = y * (seg + 1) + x;
                    v[i] = new Vector3(Mathf.Sin(lat) * Mathf.Cos(lon), Mathf.Cos(lat), Mathf.Sin(lat) * Mathf.Sin(lon));
                    uv[i] = new Vector2((float)x / seg, 1f - (float)y / rings);
                }
            }
            int t = 0;
            for (int y = 0; y < rings; y++)
                for (int x = 0; x < seg; x++)
                {
                    int a = y * (seg + 1) + x, b = a + 1, c = a + seg + 1, d = c + 1;
                    tris[t++] = a; tris[t++] = b; tris[t++] = c;
                    tris[t++] = b; tris[t++] = d; tris[t++] = c;
                }
            unit = new Mesh { name = "EsferaUnitaria", indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            unit.vertices = v; unit.normals = v; unit.uv = uv; unit.triangles = tris;
            unit.RecalculateBounds();
            // garante que a face externa fique visível (verifica pela normal)
            Vector3 cr = Vector3.Cross(v[tris[1]] - v[tris[0]], v[tris[2]] - v[tris[0]]);
            if (Vector3.Dot(cr, v[tris[0]] + v[tris[1]] + v[tris[2]]) < 0)
            {
                for (int i = 0; i < tris.Length; i += 3) { int s = tris[i + 1]; tris[i + 1] = tris[i + 2]; tris[i + 2] = s; }
                unit.triangles = tris;
            }
            return unit;
        }

        // ruído simples para texturas procedurais
        static float Hash(int x, int y, int z)
        {
            unchecked { int h = x * 374761393 + y * 668265263 + z * 2147483647; h = (h ^ (h >> 13)) * 1274126177; h ^= h >> 16; return (h & 0xffff) / 65535f; }
        }
        static float VNoise(Vector3 p)
        {
            int xi = Mathf.FloorToInt(p.x), yi = Mathf.FloorToInt(p.y), zi = Mathf.FloorToInt(p.z);
            float xf = p.x - xi, yf = p.y - yi, zf = p.z - zi;
            xf = xf * xf * (3 - 2 * xf); yf = yf * yf * (3 - 2 * yf); zf = zf * zf * (3 - 2 * zf);
            float Lerp(float a, float b, float t) => a + (b - a) * t;
            float x00 = Lerp(Hash(xi, yi, zi), Hash(xi + 1, yi, zi), xf), x10 = Lerp(Hash(xi, yi + 1, zi), Hash(xi + 1, yi + 1, zi), xf);
            float x01 = Lerp(Hash(xi, yi, zi + 1), Hash(xi + 1, yi, zi + 1), xf), x11 = Lerp(Hash(xi, yi + 1, zi + 1), Hash(xi + 1, yi + 1, zi + 1), xf);
            return Lerp(Lerp(x00, x10, yf), Lerp(x01, x11, yf), zf);
        }
        static float Fbm(Vector3 p, int oct)
        {
            float a = 0.5f, s = 0; for (int i = 0; i < oct; i++) { s += a * VNoise(p); p *= 2.03f; a *= 0.5f; }
            return s;
        }

        static Texture2D MakeBodyTexture(OrbitBody b, Color baseColor)
        {
            int w = b.Id == "terra" ? 1024 : 256, h = w / 2;
            var tex = new Texture2D(w, h, TextureFormat.RGB24, true) { wrapMode = TextureWrapMode.Repeat, anisoLevel = 8 };
            var px = new Color[w * h];
            for (int y = 0; y < h; y++)
            {
                float lat = Mathf.PI * (1f - (float)y / h);
                for (int x = 0; x < w; x++)
                {
                    float lon = Mathf.PI * 2f * x / w;
                    var d = new Vector3(Mathf.Sin(lat) * Mathf.Cos(lon), Mathf.Cos(lat), Mathf.Sin(lat) * Mathf.Sin(lon));
                    Color c;
                    if (b.Id == "terra")
                    {
                        float n = Fbm(d * 2.6f + new Vector3(3f, 1f, 7f), 5);
                        float pole = Mathf.Abs(d.y);
                        if (n > 0.52f) { float k = Fbm(d * 9f, 3); c = Color.Lerp(new Color(0.18f, 0.42f, 0.17f), new Color(0.55f, 0.46f, 0.28f), k); }
                        else c = Color.Lerp(new Color(0.03f, 0.12f, 0.35f), new Color(0.06f, 0.25f, 0.55f), Fbm(d * 6f, 2));
                        if (pole > 0.86f) c = Color.Lerp(c, Color.white, Mathf.Clamp01((pole - 0.86f) * 12f));
                        c = Color.Lerp(c, Color.white, Mathf.Clamp01((Fbm(d * 4f + new Vector3(9, 2, 5), 4) - 0.62f) * 3f) * 0.6f);
                    }
                    else if (b.IsGasGiant)
                    {
                        float band = Mathf.Sin(d.y * 14f + Fbm(d * 3f, 3) * 3f) * 0.5f + 0.5f;
                        c = Color.Lerp(baseColor * 0.65f, baseColor * 1.15f, band);
                    }
                    else
                    {
                        float n = Fbm(d * 3.5f, 5);
                        c = baseColor * (0.65f + 0.7f * n);
                    }
                    c.a = 1f; px[y * w + x] = c;
                }
            }
            tex.SetPixels(px); tex.Apply(true);
            return tex;
        }

        static Texture2D groundTex;
        static Texture2D MakeGroundTexture()
        {
            if (groundTex != null) return groundTex;
            const int n = 256;
            groundTex = new Texture2D(n, n, TextureFormat.RGB24, true) { wrapMode = TextureWrapMode.Repeat, anisoLevel = 8, name = "Solo" };
            var px = new Color[n * n];
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float f = Fbm(new Vector3(x * 0.06f, y * 0.06f, 3.7f), 4);
                    var c = Color.Lerp(new Color(0.12f, 0.28f, 0.10f), new Color(0.30f, 0.38f, 0.16f), f);
                    if (x % 64 == 0 || y % 64 == 0) c *= 0.7f;   // grade para perceber a velocidade
                    px[y * n + x] = c;
                }
            groundTex.SetPixels(px); groundTex.Apply(true);
            return groundTex;
        }

        // ---------- foguete ----------
        void EnsureRocket(OrbitVessel v)
        {
            int discards = v.StageStarted ? v.StageIndex : 0;
            if (v == builtFor && discards == builtDiscards && rocketGO != null) return;
            builtFor = v; builtDiscards = discards;
            if (rocketGO) Object.Destroy(rocketGO);

            RocketDesign d = v.Design;
            if (d == null) return;
            var stack = new List<string>(d.Stack);
            var bounds = new List<int>();
            for (int i = 1; i < stack.Count; i++) if (stack[i] == "dec") bounds.Add(i);
            int keep = stack.Count;
            if (discards > 0 && bounds.Count > 0)
            {
                int idx = Mathf.Max(0, bounds.Count - discards);
                keep = bounds[idx];
            }
            var sides = new List<SideGroup>();
            if (d.Sides != null) foreach (var s in d.Sides) if (s.At < keep) sides.Add(s);
            var shown = new RocketDesign { Name = d.Name, Stack = stack.GetRange(0, keep).ToArray(), Sides = sides.ToArray() };

            var model = RocketBuilder.Build(shown, pivot.transform);
            rocketGO = model.Root;
            rocketHeight = Mathf.Max(2f, model.Height);
            rocketGO.transform.localPosition = new Vector3(0, -rocketHeight / 2f, 0);

            var bottom = GameCatalog.Part(shown.Stack[shown.Stack.Length - 1]);
            flameBaseRadius = Mathf.Max(0.3f, bottom.Radius * 0.85f);
            flameGO.transform.localPosition = new Vector3(0, -rocketHeight / 2f, 0);
            if (!distSet) { dist = Mathf.Max(18f, rocketHeight * 2.6f); distSet = true; }
        }

        // ---------- quadro ----------
        public void Tick()
        {
            if (!Active || cam == null || sim.Vessels.Count == 0) return;
            OrbitVessel v = sim.Vessels[sim.Vessels.Count - 1];
            OrbitBody center = sim.Bodies.Find(b => b.Id == v.ReferenceBodyId);
            if (center == null) return;
            EnsureRocket(v);

            Vector3d S = v.PositionMeters + center.PositionMeters;
            double rm = System.Math.Max(1.0, v.PositionMeters.Magnitude);
            Vector3d radial = v.PositionMeters / rm;
            Vector3 radialV = new Vector3((float)radial.x, (float)radial.y, (float)radial.z);
            Vector3d tangent = new Vector3d(-radial.y, radial.x, 0);
            double pit = v.PitchRadians;
            Vector3d dir = radial * System.Math.Cos(pit) + tangent * System.Math.Sin(pit);
            Vector3 dirV = new Vector3((float)dir.x, (float)dir.y, (float)dir.z).normalized;

            pivot.transform.position = Vector3.zero;
            pivot.transform.rotation = Quaternion.FromToRotation(Vector3.up, dirV);

            // chama
            bool burning = v.EngineActive && v.Throttle > 0.01 && v.FuelKg > 0 && v.StageStarted;
            float th = burning ? (float)v.Throttle : 0f;
            float flick = 0.88f + 0.24f * Mathf.PerlinNoise(Time.time * 28f, 0.3f);
            float len = th * (4f + rocketHeight * 0.18f) * flick;
            flameGO.SetActive(burning);
            flameGO.transform.localScale = new Vector3(flameBaseRadius * 2f * (0.9f + 0.2f * th), Mathf.Max(0.01f, len), flameBaseRadius * 2f * (0.9f + 0.2f * th));
            flameLight.intensity = burning ? 6f * th * flick : 0f;

            // corpos
            double radiusLow = center.RadiusKm * 1000.0;
            foreach (var b in sim.Bodies)
            {
                if (!bodyViews.TryGetValue(b.Id, out var t)) continue;
                Vector3d rel = b.PositionMeters - S;
                double d = rel.Magnitude;
                double R = b.RadiusKm * 1000.0;
                double k = 1.0;
                if (d > NearLimit) { double dp = NearLimit * (1.0 + 0.25 * System.Math.Log10(d / NearLimit)); k = dp / d; }
                double rr = R * (b == center ? 0.9999 : 1.0);
                t.position = new Vector3((float)(rel.x * k), (float)(rel.y * k), (float)(rel.z * k));
                float sc = (float)(rr * k);
                t.localScale = new Vector3(sc, sc, sc);
                t.gameObject.SetActive(true);
                if (b.IsStar) sun.transform.rotation = Quaternion.LookRotation(-t.position.normalized);
            }

            // solo local
            double alt = rm - radiusLow;
            bool showGround = !center.IsGasGiant && !center.IsStar && alt < 60000.0;
            groundGO.SetActive(showGround);
            if (showGround)
            {
                groundGO.transform.position = radialV * (float)(-alt);
                groundGO.transform.rotation = Quaternion.LookRotation(new Vector3(0, 0, -1), radialV);
                double arc = System.Math.Atan2(v.PositionMeters.y, v.PositionMeters.x) * radiusLow;
                float off = (float)((arc / GroundTile) % 1000.0);
                groundMat.mainTextureOffset = new Vector2(off, 0);
            }

            // céu e luz ambiente
            float skyF = center.AtmosphereDensityKgM3 > 0 ? Mathf.Clamp01(1f - (float)(alt / System.Math.Max(1.0, center.AtmosphereScaleHeightMeters * 9.2))) : 0f;
            skyF = skyF * skyF;
            Color sky; ColorUtility.TryParseHtmlString(string.IsNullOrEmpty(center.SkyColorHex) ? "#4aa3ff" : center.SkyColorHex, out sky);
            cam.backgroundColor = Color.Lerp(new Color(0.003f, 0.004f, 0.012f), sky * 0.85f, skyF);
            RenderSettings.ambientLight = Color.Lerp(new Color(0.05f, 0.06f, 0.09f), sky * 0.55f, skyF);

            // câmera orbital centrada na nave, com "para cima" = vertical local
            if (Input.GetMouseButton(1)) { yaw += Input.GetAxis("Mouse X") * 4f; pitch = Mathf.Clamp(pitch - Input.GetAxis("Mouse Y") * 3f, -85f, 85f); }
            float wheel = Input.mouseScrollDelta.y;
            if (Mathf.Abs(wheel) > 0.01f) dist = System.Math.Max(4.0, System.Math.Min(5e6, dist * System.Math.Pow(0.88, wheel)));
            Quaternion frame = Quaternion.LookRotation(new Vector3(0, 0, -1), radialV);
            Quaternion orbit = frame * Quaternion.Euler(pitch, yaw, 0);
            cam.transform.rotation = orbit;
            cam.transform.position = orbit * new Vector3(0, 0, -(float)dist);
            cam.nearClipPlane = Mathf.Clamp((float)(dist * 0.01), 0.1f, 500f);
            cam.farClipPlane = 2e7f;
        }
    }
}
