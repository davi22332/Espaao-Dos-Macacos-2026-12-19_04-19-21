using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Rendering;
using UnityEngine.UI;

/// <summary>Gera meshes, materiais, prefabs e a cena SpaceCenter (Fase 3).</summary>
public static class SpaceCenterFase3Builder
{
    const string MatDir = "Assets/Materials/SpaceCenter";
    const string MeshDir = "Assets/Meshes/SpaceCenter";
    const string TexDir = "Assets/Textures/SpaceCenter";
    const string ShaderDir = "Assets/Shaders/SpaceCenter";
    const string PrefabDir = "Assets/Scenes";

    static Dictionary<string, Material> mats = new Dictionary<string, Material>();
    static Shader lit;
    static Shader labelShader;
    static Mesh coneMesh;

    static readonly string[] bNames = { "Hangar", "ControleMissao", "Pesquisa", "Rastreamento", "Astronautas", "Corrida" };
    static readonly Vector2[] bScreen =
    {
        new Vector2(-34, 6), new Vector2(-14, 24), new Vector2(16, 24),
        new Vector2(36, 8), new Vector2(26, -18), new Vector2(-24, -18)
    };

    static Vector3 W(float sx, float sy) { return new Vector3(0.70711f * (sx + sy), 0f, 0.70711f * (sy - sx)); }

    static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        string parent = Path.GetDirectoryName(path).Replace('\\', '/');
        EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
    }

    static Material Mat(string name, Color c, float smooth)
    {
        Material m;
        if (mats.TryGetValue(name, out m)) return m;
        string p = MatDir + "/" + name + ".mat";
        m = AssetDatabase.LoadAssetAtPath<Material>(p);
        if (m == null) { m = new Material(lit); AssetDatabase.CreateAsset(m, p); }
        m.shader = lit;
        m.color = c;
        if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", smooth);
        if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smooth);
        if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", 0f);
        EditorUtility.SetDirty(m);
        mats[name] = m;
        return m;
    }

    static Material M(string name, float r, float g, float b) { return Mat(name, new Color(r, g, b, 1f), 0.15f); }

    static GameObject Prim(PrimitiveType t, string name, Transform parent, Vector3 pos, Vector3 scale, Material m, Vector3 euler)
    {
        GameObject g = GameObject.CreatePrimitive(t);
        g.name = name;
        Collider col = g.GetComponent<Collider>();
        if (col != null) Object.DestroyImmediate(col);
        g.transform.SetParent(parent, false);
        g.transform.localPosition = pos;
        g.transform.localScale = scale;
        g.transform.localRotation = Quaternion.Euler(euler);
        g.GetComponent<MeshRenderer>().sharedMaterial = m;
        return g;
    }

    static GameObject Box(string name, Transform p, Vector3 pos, Vector3 size, Material m)
    {
        return Prim(PrimitiveType.Cube, name, p, pos, size, m, Vector3.zero);
    }

    static GameObject Cyl(string name, Transform p, Vector3 pos, float radius, float height, Material m)
    {
        return Prim(PrimitiveType.Cylinder, name, p, pos, new Vector3(radius * 2f, height / 2f, radius * 2f), m, Vector3.zero);
    }

    static GameObject Ball(string name, Transform p, Vector3 pos, Vector3 size, Material m)
    {
        return Prim(PrimitiveType.Sphere, name, p, pos, size, m, Vector3.zero);
    }

    static GameObject MeshGO(Mesh mesh, string name, Transform parent, Vector3 pos, Vector3 scale, Material m)
    {
        GameObject g = new GameObject(name);
        g.transform.SetParent(parent, false);
        g.transform.localPosition = pos;
        g.transform.localScale = scale;
        g.AddComponent<MeshFilter>().sharedMesh = mesh;
        g.AddComponent<MeshRenderer>().sharedMaterial = m;
        return g;
    }

    static GameObject Beam(string name, Transform p, Vector3 a, Vector3 b, float thick, Material m)
    {
        GameObject g = GameObject.CreatePrimitive(PrimitiveType.Cube);
        g.name = name;
        Object.DestroyImmediate(g.GetComponent<Collider>());
        g.transform.SetParent(p, false);
        g.transform.localPosition = (a + b) * 0.5f;
        g.transform.localRotation = Quaternion.LookRotation(b - a);
        g.transform.localScale = new Vector3(thick, thick, (b - a).magnitude);
        g.GetComponent<MeshRenderer>().sharedMaterial = m;
        return g;
    }

    static Font GetFont()
    {
#if UNITY_2022_2_OR_NEWER
        return Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
#else
        return Resources.GetBuiltinResource<Font>("Arial.ttf");
#endif
    }

    // ------------------------------------------------------------ meshes
    class MB
    {
        public List<Vector3> v = new List<Vector3>();
        public List<Vector3> n = new List<Vector3>();
        public List<int> t = new List<int>();
        public int V(Vector3 p, Vector3 nn) { v.Add(p); n.Add(nn.normalized); return v.Count - 1; }
        public void Tri(int a, int b, int c)
        {
            Vector3 nr = n[a] + n[b] + n[c];
            Vector3 cr = Vector3.Cross(v[b] - v[a], v[c] - v[a]);
            if (Vector3.Dot(cr, nr) < 0f) { int x = b; b = c; c = x; }
            t.Add(a); t.Add(b); t.Add(c);
        }
        public Mesh Build(string name)
        {
            Mesh m = new Mesh();
            m.name = name;
            m.SetVertices(v);
            m.SetNormals(n);
            m.SetTriangles(t, 0);
            m.RecalculateBounds();
            return m;
        }
    }

    static Mesh SaveMesh(Mesh m, string name)
    {
        string p = MeshDir + "/" + name + ".asset";
        AssetDatabase.DeleteAsset(p);
        AssetDatabase.CreateAsset(m, p);
        return m;
    }

    static Mesh MakeHalfCylinder()
    {
        MB m = new MB();
        int N = 24;
        int[] ia = new int[N + 1];
        int[] ib = new int[N + 1];
        for (int i = 0; i <= N; i++)
        {
            float a = Mathf.PI * i / N;
            float c = Mathf.Cos(a), s = Mathf.Sin(a);
            Vector3 nr = new Vector3(c, s, 0);
            ia[i] = m.V(new Vector3(c, s, -0.5f), nr);
            ib[i] = m.V(new Vector3(c, s, 0.5f), nr);
        }
        for (int i = 0; i < N; i++)
        {
            m.Tri(ia[i], ib[i], ia[i + 1]);
            m.Tri(ib[i], ib[i + 1], ia[i + 1]);
        }
        for (int e = 0; e < 2; e++)
        {
            float z = e == 0 ? -0.5f : 0.5f;
            Vector3 nz = new Vector3(0, 0, e == 0 ? -1 : 1);
            int c0 = m.V(new Vector3(0, 0, z), nz);
            int prev = -1;
            for (int i = 0; i <= N; i++)
            {
                float a = Mathf.PI * i / N;
                int cur = m.V(new Vector3(Mathf.Cos(a), Mathf.Sin(a), z), nz);
                if (prev >= 0) m.Tri(c0, prev, cur);
                prev = cur;
            }
        }
        Vector3 nd = Vector3.down;
        int b0 = m.V(new Vector3(-1, 0, -0.5f), nd);
        int b1 = m.V(new Vector3(1, 0, -0.5f), nd);
        int b2 = m.V(new Vector3(1, 0, 0.5f), nd);
        int b3 = m.V(new Vector3(-1, 0, 0.5f), nd);
        m.Tri(b0, b1, b2);
        m.Tri(b0, b2, b3);
        return SaveMesh(m.Build("HalfCylinder"), "HalfCylinder");
    }

    static Mesh MakeCone()
    {
        MB m = new MB();
        int N = 24;
        int[] ring = new int[N + 1];
        for (int i = 0; i <= N; i++)
        {
            float a = 2f * Mathf.PI * i / N;
            float c = Mathf.Cos(a), s = Mathf.Sin(a);
            ring[i] = m.V(new Vector3(c, 0, s), new Vector3(c, 0.5f, s));
        }
        for (int i = 0; i < N; i++)
        {
            float am = 2f * Mathf.PI * (i + 0.5f) / N;
            int ap = m.V(new Vector3(0, 1, 0), new Vector3(Mathf.Cos(am), 0.5f, Mathf.Sin(am)));
            m.Tri(ring[i], ap, ring[i + 1]);
        }
        int c0 = m.V(Vector3.zero, Vector3.down);
        int prev = -1;
        for (int i = 0; i <= N; i++)
        {
            float a = 2f * Mathf.PI * i / N;
            int cur = m.V(new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)), Vector3.down);
            if (prev >= 0) m.Tri(c0, prev, cur);
            prev = cur;
        }
        return SaveMesh(m.Build("Cone"), "Cone");
    }

    static Mesh MakeDish()
    {
        MB m = new MB();
        int R = 8, N = 32;
        float k = 0.45f;
        for (int side = 0; side < 2; side++)
        {
            int[,] g = new int[R + 1, N + 1];
            for (int i = 0; i <= R; i++)
            {
                float r = (float)i / R;
                for (int j = 0; j <= N; j++)
                {
                    float ph = 2f * Mathf.PI * j / N;
                    float c = Mathf.Cos(ph), s = Mathf.Sin(ph);
                    Vector3 p = new Vector3(r * c, k * r * r, r * s);
                    Vector3 nr = new Vector3(-2f * k * r * c, 1f, -2f * k * r * s);
                    if (side == 1) nr = -nr;
                    g[i, j] = m.V(p, nr);
                }
            }
            for (int i = 0; i < R; i++)
                for (int j = 0; j < N; j++)
                {
                    m.Tri(g[i, j], g[i + 1, j], g[i + 1, j + 1]);
                    m.Tri(g[i, j], g[i + 1, j + 1], g[i, j + 1]);
                }
        }
        return SaveMesh(m.Build("Dish"), "Dish");
    }

    static Mesh MakePrism(string name, Vector2 a, Vector2 b, Vector2 c, float len)
    {
        MB m = new MB();
        float h = len / 2f;
        Vector2 cen = (a + b + c) / 3f;
        Vector2[] p = { a, b, c };
        for (int e = 0; e < 2; e++)
        {
            float z = e == 0 ? -h : h;
            Vector3 nz = new Vector3(0, 0, e == 0 ? -1 : 1);
            int i0 = m.V(new Vector3(a.x, a.y, z), nz);
            int i1 = m.V(new Vector3(b.x, b.y, z), nz);
            int i2 = m.V(new Vector3(c.x, c.y, z), nz);
            m.Tri(i0, i1, i2);
        }
        for (int k = 0; k < 3; k++)
        {
            Vector2 P = p[k], Q = p[(k + 1) % 3];
            Vector2 d = Q - P;
            Vector2 nn = new Vector2(d.y, -d.x).normalized;
            if (Vector2.Dot(nn, (P + Q) * 0.5f - cen) < 0f) nn = -nn;
            Vector3 n3 = new Vector3(nn.x, nn.y, 0);
            int q0 = m.V(new Vector3(P.x, P.y, -h), n3);
            int q1 = m.V(new Vector3(P.x, P.y, h), n3);
            int q2 = m.V(new Vector3(Q.x, Q.y, -h), n3);
            int q3 = m.V(new Vector3(Q.x, Q.y, h), n3);
            m.Tri(q0, q1, q2);
            m.Tri(q1, q3, q2);
        }
        return SaveMesh(m.Build(name), name);
    }

    // ------------------------------------------------------------ label
    static void AddLabel(GameObject root, string text, float y)
    {
        GameObject lab = new GameObject("Label");
        lab.transform.SetParent(root.transform, false);
        lab.transform.localPosition = new Vector3(0, y, 0);
        lab.AddComponent<Billboard>();

        Font f = GetFont();
        GameObject tg = new GameObject("Text");
        tg.transform.SetParent(lab.transform, false);
        TextMesh tm = tg.AddComponent<TextMesh>();
        tm.text = text;
        tm.font = f;
        tm.fontSize = 64;
        tm.characterSize = 0.2f;
        tm.anchor = TextAnchor.MiddleCenter;
        tm.alignment = TextAlignment.Center;
        tm.color = Color.white;
        tg.GetComponent<MeshRenderer>().sharedMaterial = f.material;

        float w = text.Length * 0.75f + 1.6f;
        GameObject bg = GameObject.CreatePrimitive(PrimitiveType.Quad);
        bg.name = "Background";
        Object.DestroyImmediate(bg.GetComponent<Collider>());
        bg.transform.SetParent(lab.transform, false);
        bg.transform.localPosition = new Vector3(0, 0, 0.05f);
        bg.transform.localScale = new Vector3(w, 2.1f, 1f);
        bg.GetComponent<MeshRenderer>().sharedMaterial = LabelMat();
    }

    static Material LabelMat()
    {
        string p = MatDir + "/LabelOrange.mat";
        Material m = AssetDatabase.LoadAssetAtPath<Material>(p);
        if (m == null)
        {
            m = new Material(labelShader != null ? labelShader : Shader.Find("Unlit/Color"));
            AssetDatabase.CreateAsset(m, p);
        }
        m.color = new Color(1f, 0.52f, 0.08f, 1f);
        EditorUtility.SetDirty(m);
        return m;
    }

    static void WriteLabelShader()
    {
        string path = ShaderDir + "/LabelUnlit.shader";
        string src =
            "Shader \"SpaceCenter/LabelUnlit\" {\n" +
            " Properties { _Color (\"Color\", Color) = (1,0.5,0.1,1) }\n" +
            " SubShader {\n" +
            "  Tags { \"Queue\"=\"Transparent-5\" \"RenderType\"=\"Opaque\" }\n" +
            "  ZTest Always ZWrite Off Cull Off\n" +
            "  Pass {\n" +
            "   CGPROGRAM\n" +
            "   #pragma vertex vert\n" +
            "   #pragma fragment frag\n" +
            "   #include \"UnityCG.cginc\"\n" +
            "   fixed4 _Color;\n" +
            "   struct v2f { float4 pos : SV_POSITION; };\n" +
            "   v2f vert (appdata_base v) { v2f o; o.pos = UnityObjectToClipPos(v.vertex); return o; }\n" +
            "   fixed4 frag (v2f i) : SV_Target { return _Color; }\n" +
            "   ENDCG\n" +
            "  }\n" +
            " }\n" +
            "}\n";
        File.WriteAllText(path, src);
        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
        labelShader = AssetDatabase.LoadAssetAtPath<Shader>(path);
    }

    // ------------------------------------------------------------ prefab finishing
    static void Finish(GameObject root, string prefabName, string label, float labelY, string scene, bool clickable)
    {
        if (clickable)
        {
            Bounds b = new Bounds(Vector3.zero, Vector3.zero);
            bool first = true;
            foreach (MeshRenderer r in root.GetComponentsInChildren<MeshRenderer>())
            {
                if (first) { b = r.bounds; first = false; } else b.Encapsulate(r.bounds);
            }
            BoxCollider bc = root.AddComponent<BoxCollider>();
            bc.center = b.center;
            bc.size = b.size;
            BuildingClickable bcl = root.AddComponent<BuildingClickable>();
            bcl.buildingName = label;
            bcl.targetScene = scene;
            AddLabel(root, label, labelY);
        }
        PrefabUtility.SaveAsPrefabAsset(root, PrefabDir + "/" + prefabName + ".prefab");
        Object.DestroyImmediate(root);
    }

    // ------------------------------------------------------------ buildings
    static void BuildHangar(Mesh half)
    {
        GameObject r = new GameObject("Hangar");
        Material conc = M("Concrete", 0.72f, 0.72f, 0.74f);
        Material metal = M("Metal", 0.62f, 0.67f, 0.74f);
        Material dark = M("DarkMetal", 0.22f, 0.25f, 0.29f);
        Box("Slab", r.transform, new Vector3(0, 0.2f, 0), new Vector3(16, 0.4f, 14), conc);
        MeshGO(half, "Arch", r.transform, new Vector3(0, 0.4f, 0), new Vector3(7, 5, 12), metal);
        float[] zs = { -4.5f, -1.5f, 1.5f, 4.5f };
        for (int i = 0; i < zs.Length; i++)
            MeshGO(half, "Rib" + i, r.transform, new Vector3(0, 0.4f, zs[i]), new Vector3(7.12f, 5.12f, 0.45f), dark);
        Box("Door", r.transform, new Vector3(0, 2.3f, 6.05f), new Vector3(8, 3.8f, 0.2f), dark);
        Finish(r, "Hangar", "Hangar", 9f, "Hangar", true);
    }

    static void BuildControle()
    {
        GameObject r = new GameObject("ControleMissao");
        Material conc = M("Concrete", 0.72f, 0.72f, 0.74f);
        Material wall = M("WallLight", 0.84f, 0.84f, 0.86f);
        Material glass = M("Glass", 0.22f, 0.48f, 0.74f);
        Material dark = M("DarkMetal", 0.22f, 0.25f, 0.29f);
        Box("Slab", r.transform, new Vector3(0, 0.2f, 0), new Vector3(11, 0.4f, 11), conc);
        Box("Body", r.transform, new Vector3(0, 3.4f, 0), new Vector3(8, 6, 8), wall);
        Box("Cabin", r.transform, new Vector3(0, 7.6f, 0), new Vector3(5, 2.4f, 5), glass);
        Box("Roof", r.transform, new Vector3(0, 8.95f, 0), new Vector3(5.6f, 0.3f, 5.6f), dark);
        Cyl("Antenna", r.transform, new Vector3(0, 10.6f, 0), 0.15f, 3f, dark);
        float[] xs = { -2.5f, 0f, 2.5f };
        float[] ys = { 3.9f, 5.4f };
        for (int f = 0; f < 4; f++)
        {
            Quaternion q = Quaternion.Euler(0, f * 90f, 0);
            for (int i = 0; i < xs.Length; i++)
                for (int j = 0; j < ys.Length; j++)
                {
                    GameObject w = Box("Window", r.transform, q * new Vector3(xs[i], ys[j], 4.04f), new Vector3(1.4f, 1.1f, 0.12f), glass);
                    w.transform.localRotation = q;
                }
        }
        Box("Door", r.transform, new Vector3(0, 1.6f, 4.05f), new Vector3(2f, 2.4f, 0.15f), dark);
        Finish(r, "ControleMissao", "Controle de Missão", 12.5f, "ControleMissao", true);
    }

    static void BuildPesquisa()
    {
        GameObject r = new GameObject("Pesquisa");
        Material conc = M("Concrete", 0.72f, 0.72f, 0.74f);
        Material dome = M("Dome", 0.88f, 0.92f, 0.96f);
        Material dark = M("DarkMetal", 0.22f, 0.25f, 0.29f);
        Cyl("Base", r.transform, new Vector3(0, 0.3f, 0), 6f, 0.6f, conc);
        Ball("Dome", r.transform, new Vector3(0, 0.6f, 0), new Vector3(10, 10, 10), dome);
        Box("Door", r.transform, new Vector3(0, 1.9f, 4.7f), new Vector3(2f, 2.6f, 0.4f), dark);
        Box("Slit", r.transform, new Vector3(0, 4.2f, 2.6f), new Vector3(0.9f, 3.2f, 0.3f), dark).transform.localRotation = Quaternion.Euler(-30f, 0, 0);
        Finish(r, "Pesquisa", "Pesquisa", 8.5f, "Pesquisa", true);
    }

    static void BuildRastreamento(Mesh dish)
    {
        GameObject r = new GameObject("Rastreamento");
        Material conc = M("Concrete", 0.72f, 0.72f, 0.74f);
        Material metal = M("Metal", 0.62f, 0.67f, 0.74f);
        Material white = M("White", 0.96f, 0.96f, 0.97f);
        Material dark = M("DarkMetal", 0.22f, 0.25f, 0.29f);
        Box("Slab", r.transform, new Vector3(0, 0.2f, 0), new Vector3(10, 0.4f, 10), conc);
        Box("Hut", r.transform, new Vector3(-3, 1.6f, -3), new Vector3(3, 2.4f, 3), metal);
        Cyl("Pedestal", r.transform, new Vector3(0, 2.9f, 0), 0.8f, 5f, metal);
        GameObject pivot = new GameObject("DishPivot");
        pivot.transform.SetParent(r.transform, false);
        pivot.transform.localPosition = new Vector3(0, 6f, 0);
        pivot.transform.localRotation = Quaternion.Euler(40f, 65f, 0);
        MeshGO(dish, "Dish", pivot.transform, Vector3.zero, new Vector3(6, 6, 6), white);
        Cyl("FeedArm", pivot.transform, new Vector3(0, 1.65f, 0), 0.12f, 3.3f, dark);
        Ball("Feed", pivot.transform, new Vector3(0, 3.3f, 0), new Vector3(0.7f, 0.7f, 0.7f), dark);
        Finish(r, "Rastreamento", "Rastreamento", 12.5f, "Rastreamento", true);
    }

    static void BuildAstronautas(Mesh prism)
    {
        GameObject r = new GameObject("Astronautas");
        Material conc = M("Concrete", 0.72f, 0.72f, 0.74f);
        Material wall = M("WallWarm", 0.88f, 0.84f, 0.76f);
        Material roof = M("RoofRed", 0.65f, 0.2f, 0.18f);
        Material glass = M("Glass", 0.22f, 0.48f, 0.74f);
        Material dark = M("DarkMetal", 0.22f, 0.25f, 0.29f);
        Box("Slab", r.transform, new Vector3(0, 0.2f, 0), new Vector3(13, 0.4f, 10), conc);
        Box("Walls", r.transform, new Vector3(0, 2.4f, 0), new Vector3(10, 4f, 7), wall);
        MeshGO(prism, "Roof", r.transform, new Vector3(0, 4.4f, 0), Vector3.one, roof);
        Box("Door", r.transform, new Vector3(0, 1.7f, 3.55f), new Vector3(2f, 2.6f, 0.15f), dark);
        Box("WindowL", r.transform, new Vector3(-3f, 2.7f, 3.55f), new Vector3(1.8f, 1.3f, 0.12f), glass);
        Box("WindowR", r.transform, new Vector3(3f, 2.7f, 3.55f), new Vector3(1.8f, 1.3f, 0.12f), glass);
        Finish(r, "Astronautas", "Astronautas", 10f, "Astronautas", true);
    }

    static void BuildCorrida()
    {
        GameObject r = new GameObject("Corrida");
        Material conc = M("Concrete", 0.72f, 0.72f, 0.74f);
        Material wall = M("WallLight", 0.84f, 0.84f, 0.86f);
        Material glass = M("Glass", 0.22f, 0.48f, 0.74f);
        Material dark = M("DarkMetal", 0.22f, 0.25f, 0.29f);
        Material red = M("Red", 0.8f, 0.15f, 0.15f);
        Material white = M("White", 0.96f, 0.96f, 0.97f);
        Box("Slab", r.transform, new Vector3(0, 0.2f, 0), new Vector3(9, 0.4f, 9), conc);
        Box("Tower", r.transform, new Vector3(0, 5.4f, 0), new Vector3(3, 10, 3), wall);
        Box("StripeA", r.transform, new Vector3(0, 3f, 0), new Vector3(3.1f, 0.9f, 3.1f), red);
        Box("StripeB", r.transform, new Vector3(0, 7f, 0), new Vector3(3.1f, 0.9f, 3.1f), red);
        Box("Deck", r.transform, new Vector3(0, 11.5f, 0), new Vector3(6, 2.2f, 6), glass);
        Box("DeckRoof", r.transform, new Vector3(0, 12.8f, 0), new Vector3(6.6f, 0.35f, 6.6f), dark);
        Cyl("Pole", r.transform, new Vector3(0, 15.5f, 0), 0.15f, 5f, dark);
        for (int i = 0; i < 4; i++)
            for (int j = 0; j < 2; j++)
            {
                bool isRed = ((i + j) % 2) == 0;
                Box("Flag", r.transform, new Vector3(0.55f + i * 0.9f, 17.1f - j * 1.1f, 0), new Vector3(0.9f, 1.1f, 0.1f), isRed ? red : white);
            }
        Finish(r, "Corrida", "Corrida", 20f, "Corrida", true);
    }

    static void BuildTorre()
    {
        GameObject r = new GameObject("TorreLancamento");
        Material conc = M("Concrete", 0.72f, 0.72f, 0.74f);
        Material orange = M("Orange", 0.95f, 0.45f, 0.1f);
        Box("Slab", r.transform, new Vector3(0, 0.2f, 0), new Vector3(5, 0.4f, 5), conc);
        float o = 1.3f;
        float[] lx = { -o, o, -o, o };
        float[] lz = { -o, -o, o, o };
        for (int i = 0; i < 4; i++)
            Box("Leg", r.transform, new Vector3(lx[i], 11.4f, lz[i]), new Vector3(0.36f, 22f, 0.36f), orange);
        float[] ys = { 0.4f, 4.5f, 8.5f, 12.5f, 16.5f, 20.5f, 22.4f };
        for (int i = 0; i < ys.Length; i++)
        {
            float y = ys[i];
            Box("RingX", r.transform, new Vector3(0, y, -o), new Vector3(2.7f, 0.22f, 0.22f), orange);
            Box("RingX", r.transform, new Vector3(0, y, o), new Vector3(2.7f, 0.22f, 0.22f), orange);
            Box("RingZ", r.transform, new Vector3(-o, y, 0), new Vector3(0.22f, 0.22f, 2.7f), orange);
            Box("RingZ", r.transform, new Vector3(o, y, 0), new Vector3(0.22f, 0.22f, 2.7f), orange);
        }
        for (int i = 0; i < ys.Length - 2; i++)
        {
            float y0 = ys[i], y1 = ys[i + 1];
            bool flip = (i % 2) == 0;
            float a = flip ? -o : o, b = flip ? o : -o;
            Beam("DiagF", r.transform, new Vector3(a, y0, -o), new Vector3(b, y1, -o), 0.15f, orange);
            Beam("DiagB", r.transform, new Vector3(a, y0, o), new Vector3(b, y1, o), 0.15f, orange);
            Beam("DiagL", r.transform, new Vector3(-o, y0, a), new Vector3(-o, y1, b), 0.15f, orange);
            Beam("DiagR", r.transform, new Vector3(o, y0, a), new Vector3(o, y1, b), 0.15f, orange);
        }
        Beam("ArmHigh", r.transform, new Vector3(-o, 17.5f, 0), new Vector3(-3.1f, 17.5f, 0), 0.35f, orange);
        Beam("ArmLow", r.transform, new Vector3(-o, 11f, 0), new Vector3(-3.1f, 11f, 0), 0.35f, orange);
        Cyl("Rod", r.transform, new Vector3(0, 23.6f, 0), 0.08f, 2.4f, orange);
        Finish(r, "TorreLancamento", "Torre de Lançamento", 27f, "Lancamento", true);
    }

    static void BuildFoguete(Mesh cone)
    {
        GameObject r = new GameObject("FogueteDisplay");
        Material pad = M("Pad", 0.45f, 0.46f, 0.5f);
        Material white = M("White", 0.96f, 0.96f, 0.97f);
        Material gold = Mat("Gold", new Color(0.95f, 0.74f, 0.18f, 1f), 0.45f);
        Material red = M("Red", 0.8f, 0.15f, 0.15f);
        Material dark = M("DarkMetal", 0.22f, 0.25f, 0.29f);
        Material glass = M("Glass", 0.22f, 0.48f, 0.74f);
        Cyl("Pad", r.transform, new Vector3(0, 0.3f, 0), 4.5f, 0.6f, pad);
        Cyl("Engine", r.transform, new Vector3(0, 0.9f, 0), 0.8f, 1.2f, dark);
        Cyl("Body", r.transform, new Vector3(0, 7f, 0), 1.5f, 11f, white);
        Cyl("GoldBand", r.transform, new Vector3(0, 7f, 0), 1.53f, 1.3f, gold);
        MeshGO(cone, "Nose", r.transform, new Vector3(0, 12.5f, 0), new Vector3(3f, 4.5f, 3f), white);
        for (int k = 0; k < 4; k++)
        {
            Quaternion q = Quaternion.Euler(0, k * 90f, 0);
            GameObject fin = Box("Fin", r.transform, q * new Vector3(0, 2.9f, 2.1f), new Vector3(0.22f, 2.8f, 1.4f), red);
            fin.transform.localRotation = q;
        }
        Ball("Window", r.transform, new Vector3(0, 10f, 1.4f), new Vector3(0.9f, 0.9f, 0.4f), glass);
        Finish(r, "FogueteDisplay", "Foguete", 0f, "", false);
    }

    // ------------------------------------------------------------ terrain
    static void BuildTerrain(Mesh cone)
    {
        GameObject r = new GameObject("Terrain");
        Material grass = M("Grass", 0.36f, 0.62f, 0.28f);
        Material road = M("Road", 0.33f, 0.34f, 0.37f);
        Material white = M("White", 0.96f, 0.96f, 0.97f);
        Material rock1 = M("Rock", 0.46f, 0.43f, 0.42f);
        Material rock2 = M("RockDark", 0.38f, 0.41f, 0.47f);
        Material snow = M("Snow", 0.95f, 0.97f, 1f);
        Material leafA = M("LeafA", 0.15f, 0.45f, 0.2f);
        Material leafB = M("LeafB", 0.2f, 0.52f, 0.22f);
        Material trunk = M("Trunk", 0.4f, 0.27f, 0.15f);

        Box("Ground", r.transform, new Vector3(0, -0.5f, 0), new Vector3(400, 1, 400), grass);

        GameObject rw = new GameObject("Runway");
        rw.transform.SetParent(r.transform, false);
        rw.transform.localPosition = W(0, -28f);
        rw.transform.localRotation = Quaternion.Euler(0, 135f, 0);
        Box("Asphalt", rw.transform, new Vector3(0, 0.06f, 0), new Vector3(8, 0.12f, 110), road);
        Box("EdgeL", rw.transform, new Vector3(-3.6f, 0.07f, 0), new Vector3(0.2f, 0.14f, 110), white);
        Box("EdgeR", rw.transform, new Vector3(3.6f, 0.07f, 0), new Vector3(0.2f, 0.14f, 110), white);
        for (int i = -5; i <= 5; i++)
            Box("Dash", rw.transform, new Vector3(0, 0.07f, i * 9f), new Vector3(0.4f, 0.14f, 4f), white);

        System.Random rnd = new System.Random(42);
        System.Func<float, float, float> Rng = (a, b) => a + (float)rnd.NextDouble() * (b - a);

        GameObject mt = new GameObject("Mountains");
        mt.transform.SetParent(r.transform, false);
        for (int i = 0; i < 14; i++)
            AddMountain(mt.transform, cone, W(-104f + i * 16f + Rng(-4, 4), Rng(58, 72)), Rng(13, 20), Rng(28, 44), (i % 2 == 0) ? rock1 : rock2, snow, Rng(0, 360));
        for (int i = 0; i < 5; i++)
        {
            AddMountain(mt.transform, cone, W(-86f + Rng(-3, 3), -30f + i * 20f), Rng(11, 15), Rng(12, 20), (i % 2 == 0) ? rock2 : rock1, snow, Rng(0, 360));
            AddMountain(mt.transform, cone, W(86f + Rng(-3, 3), -30f + i * 20f), Rng(11, 15), Rng(12, 20), (i % 2 == 0) ? rock1 : rock2, snow, Rng(0, 360));
        }

        GameObject tr = new GameObject("Trees");
        tr.transform.SetParent(r.transform, false);
        List<Vector2> placed = new List<Vector2>();
        int count = 0, tries = 0;
        while (count < 90 && tries < 4000)
        {
            tries++;
            float sx = Rng(-82, 82), sy = Rng(-48, 46);
            bool ok = true;
            if (Mathf.Abs(sy + 28f) < 7f) ok = false;
            if (new Vector2(sx, sy + 3f).magnitude < 15f) ok = false;
            for (int b = 0; ok && b < bScreen.Length; b++)
                if ((new Vector2(sx, sy) - bScreen[b]).magnitude < 15f) ok = false;
            for (int p = 0; ok && p < placed.Count; p++)
                if ((new Vector2(sx, sy) - placed[p]).magnitude < 4.5f) ok = false;
            if (!ok) continue;
            placed.Add(new Vector2(sx, sy));
            count++;
            float s = Rng(0.8f, 1.45f);
            GameObject t = new GameObject("Tree");
            t.transform.SetParent(tr.transform, false);
            t.transform.localPosition = W(sx, sy);
            t.transform.localScale = Vector3.one * s;
            Material leaf = (count % 2 == 0) ? leafA : leafB;
            Cyl("Trunk", t.transform, new Vector3(0, 0.9f, 0), 0.3f, 1.8f, trunk);
            MeshGO(cone, "Leaves1", t.transform, new Vector3(0, 1.4f, 0), new Vector3(3.4f, 3.6f, 3.4f), leaf);
            MeshGO(cone, "Leaves2", t.transform, new Vector3(0, 3.5f, 0), new Vector3(2.6f, 3.2f, 2.6f), leaf);
        }
        Finish(r, "Terrain", "", 0f, "", false);
    }

    static void AddMountain(Transform parent, Mesh cone, Vector3 pos, float radius, float height, Material rock, Material snow, float yaw)
    {
        GameObject g = new GameObject("Mountain");
        g.transform.SetParent(parent, false);
        g.transform.localPosition = pos;
        g.transform.localRotation = Quaternion.Euler(0, yaw, 0);
        MeshGO(cone, "Body", g.transform, Vector3.zero, new Vector3(radius, height, radius), rock);
        MeshGO(cone, "Snow", g.transform, new Vector3(0, height * 0.65f, 0), new Vector3(radius * 0.357f, height * 0.355f, radius * 0.357f), snow);
    }

    // ------------------------------------------------------------ HUD
    static Sprite MakeFlagSprite()
    {
        EnsureFolder(TexDir);
        int w = 96, h = 60;
        Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        Color blue = new Color(0.1f, 0.2f, 0.55f), wh = Color.white, org = new Color(1f, 0.55f, 0.1f), gold = new Color(0.95f, 0.75f, 0.2f);
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                Color c = blue;
                float d = Vector2.Distance(new Vector2(x, y), new Vector2(w / 2f, h / 2f));
                if (d < 19f) c = wh; else if (d < 24f) c = org;
                if (x < 3 || y < 3 || x >= w - 3 || y >= h - 3) c = gold;
                tex.SetPixel(x, y, c);
            }
        tex.Apply();
        string p = TexDir + "/Flag.png";
        File.WriteAllBytes(p, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
        AssetDatabase.ImportAsset(p, ImportAssetOptions.ForceSynchronousImport);
        TextureImporter ti = AssetImporter.GetAtPath(p) as TextureImporter;
        if (ti != null) { ti.textureType = TextureImporterType.Sprite; ti.SaveAndReimport(); }
        return AssetDatabase.LoadAssetAtPath<Sprite>(p);
    }

    static Text MakeText(Transform parent, string name, Color col, Font f)
    {
        GameObject g = new GameObject(name, typeof(RectTransform));
        g.transform.SetParent(parent, false);
        Text t = g.AddComponent<Text>();
        t.font = f;
        t.text = "";
        t.fontSize = 32;
        t.fontStyle = FontStyle.Bold;
        t.color = col;
        t.alignment = TextAnchor.MiddleLeft;
        t.horizontalOverflow = HorizontalWrapMode.Overflow;
        LayoutElement le = g.AddComponent<LayoutElement>();
        le.preferredWidth = 340;
        le.preferredHeight = 56;
        return t;
    }

    static void BuildHUD()
    {
        Font f = GetFont();
        GameObject cv = new GameObject("HUD");
        Canvas canvas = cv.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        CanvasScaler cs = cv.AddComponent<CanvasScaler>();
        cs.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        cs.referenceResolution = new Vector2(1920, 1080);
        cs.matchWidthOrHeight = 0.5f;
        cv.AddComponent<GraphicRaycaster>();
        SpaceCenterHUD hud = cv.AddComponent<SpaceCenterHUD>();

        GameObject bar = new GameObject("TopBar", typeof(RectTransform));
        bar.transform.SetParent(cv.transform, false);
        Image bg = bar.AddComponent<Image>();
        bg.color = new Color(0.07f, 0.09f, 0.15f, 0.92f);
        RectTransform rt = bar.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0, 1);
        rt.anchorMax = new Vector2(1, 1);
        rt.pivot = new Vector2(0.5f, 1);
        rt.sizeDelta = new Vector2(0, 76);
        rt.anchoredPosition = Vector2.zero;
        HorizontalLayoutGroup hl = bar.AddComponent<HorizontalLayoutGroup>();
        hl.padding = new RectOffset(20, 20, 8, 8);
        hl.spacing = 28;
        hl.childAlignment = TextAnchor.MiddleLeft;
        hl.childControlWidth = true;
        hl.childControlHeight = true;
        hl.childForceExpandWidth = false;
        hl.childForceExpandHeight = false;

        GameObject fl = new GameObject("Flag", typeof(RectTransform));
        fl.transform.SetParent(bar.transform, false);
        Image fi = fl.AddComponent<Image>();
        fi.sprite = MakeFlagSprite();
        LayoutElement fle = fl.AddComponent<LayoutElement>();
        fle.preferredWidth = 88;
        fle.preferredHeight = 56;

        hud.flag = fi;
        hud.pointsText = MakeText(bar.transform, "Pontos", Color.white, f);
        hud.moneyText = MakeText(bar.transform, "Dinheiro", new Color(0.95f, 0.78f, 0.25f), f);
        hud.scienceText = MakeText(bar.transform, "Ciencia", new Color(0.45f, 0.85f, 1f), f);
        hud.dayText = MakeText(bar.transform, "Dia", Color.white, f);
        hud.Refresh();
    }

    static void BuildEventSystem()
    {
        GameObject es = new GameObject("EventSystem");
        es.AddComponent<EventSystem>();
        int handler = 0;
        Object[] ps = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset");
        if (ps != null && ps.Length > 0)
        {
            SerializedProperty sp = new SerializedObject(ps[0]).FindProperty("activeInputHandler");
            if (sp != null) handler = sp.intValue;
        }
        System.Type t = System.Type.GetType("UnityEngine.InputSystem.UI.InputSystemUIInputModule, Unity.InputSystem");
        if (t != null && handler == 1) es.AddComponent(t);
        else es.AddComponent<StandaloneInputModule>();
    }

    // ------------------------------------------------------------ entry
    [MenuItem("Tools/Space Center/Build Fase 3")]
    public static void BuildAll()
    {
        EnsureFolder(MatDir); EnsureFolder(MeshDir); EnsureFolder(TexDir); EnsureFolder(ShaderDir); EnsureFolder(PrefabDir);
        mats.Clear();
        bool urp = GraphicsSettings.currentRenderPipeline != null;
        lit = Shader.Find(urp ? "Universal Render Pipeline/Lit" : "Standard");
        if (lit == null) lit = Shader.Find("Standard");
        WriteLabelShader();

        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        Mesh half = MakeHalfCylinder();
        coneMesh = MakeCone();
        Mesh dish = MakeDish();
        Mesh roof = MakePrism("RoofPrism", new Vector2(-5.6f, 0), new Vector2(5.6f, 0), new Vector2(0, 2.8f), 8f);

        BuildHangar(half);
        BuildControle();
        BuildPesquisa();
        BuildRastreamento(dish);
        BuildAstronautas(roof);
        BuildCorrida();
        BuildTorre();
        BuildFoguete(coneMesh);
        BuildTerrain(coneMesh);
        AssetDatabase.SaveAssets();

        UnityEngine.SceneManagement.Scene sc = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        GameObject terrain = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(PrefabDir + "/Terrain.prefab"));
        terrain.transform.position = Vector3.zero;

        GameObject bRoot = new GameObject("Buildings");
        Quaternion face = Quaternion.Euler(0, 225f, 0);
        for (int i = 0; i < bNames.Length; i++)
        {
            GameObject g = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(PrefabDir + "/" + bNames[i] + ".prefab"));
            g.transform.SetParent(bRoot.transform, false);
            g.transform.position = W(bScreen[i].x, bScreen[i].y);
            g.transform.rotation = face;
        }
        GameObject rocket = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(PrefabDir + "/FogueteDisplay.prefab"));
        rocket.transform.SetParent(bRoot.transform, false);
        rocket.transform.position = Vector3.zero;
        rocket.transform.rotation = face;
        GameObject tower = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(PrefabDir + "/TorreLancamento.prefab"));
        tower.transform.SetParent(bRoot.transform, false);
        tower.transform.position = new Vector3(-3.182f, 0, 3.182f);
        tower.transform.rotation = face;

        GameObject lg = new GameObject("Directional Light");
        Light light = lg.AddComponent<Light>();
        light.type = LightType.Directional;
        light.intensity = 1.2f;
        light.color = new Color(1f, 0.96f, 0.88f);
        light.shadows = LightShadows.Soft;
        lg.transform.rotation = Quaternion.Euler(50f, 35f, 0);
        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.55f, 0.6f, 0.7f);

        GameObject cg = new GameObject("Main Camera");
        cg.tag = "MainCamera";
        Camera cam = cg.AddComponent<Camera>();
        cam.orthographic = true;
        cam.orthographicSize = 40f;
        cam.nearClipPlane = 0.3f;
        cam.farClipPlane = 700f;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.53f, 0.78f, 0.95f);
        cg.AddComponent<AudioListener>();
        IsometricCameraController cc = cg.AddComponent<IsometricCameraController>();
        cc.startSize = 40f;
        cc.distance = 150f;
        Quaternion rot = Quaternion.Euler(cc.pitch, cc.yaw, 0);
        cg.transform.rotation = rot;
        cg.transform.position = -(rot * Vector3.forward) * cc.distance;

        foreach (Billboard bb in Object.FindObjectsOfType<Billboard>()) bb.transform.rotation = rot;
        GameObject sys = new GameObject("Systems");
        sys.AddComponent<BuildingPicker>();
        BuildEventSystem();
        BuildHUD();

        EditorSceneManager.SaveScene(sc, PrefabDir + "/SpaceCenter.unity");
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("[SpaceCenter] Fase 3 gerada: " + PrefabDir + "/SpaceCenter.unity");
    }
}
