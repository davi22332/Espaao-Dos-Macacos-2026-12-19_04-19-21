using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using MacacosNoEspaco.SpaceCenter;

namespace MacacosNoEspaco.SpaceCenterEditor
{
    /// Gera Assets/Scenes/SpaceCenter.unity, Terrain.prefab e um prefab por prédio (Fase 3).
    /// Menu: Macacos/Gerar Centro Espacial (Fase 3). Pode ser rodado de novo para regenerar tudo.
    public static class SpaceCenterBuilder
    {
        const string Dir = "Assets/Scenes";
        const string Sup = "Assets/Scenes/SpaceCenterAssets";
        const float CamPitch = 35.264f, CamYaw = 45f;

        struct Slot
        {
            public string prefab, id, label;
            public Vector3 pos;
            public float radius;
            public Slot(string prefab, string id, string label, float x, float z, float radius)
            { this.prefab = prefab; this.id = id; this.label = label; pos = new Vector3(x, 0f, z); this.radius = radius; }
        }

        static readonly Slot[] Slots =
        {
            new Slot("Hangar",          "hangar",     "HANGAR",              -27f,  -6f, 9f),
            new Slot("ControleMissao",  "mission",    "CONTROLE DE MISSÃO",  -12f,  15f, 8f),
            new Slot("Pesquisa",        "research",   "PESQUISA",             12f,  19f, 8f),
            new Slot("Rastreamento",    "tracking",   "RASTREAMENTO",         32f,   6f, 8f),
            new Slot("Astronautas",     "astronauts", "ASTRONAUTAS",         -31f,  15f, 8f),
            new Slot("Corrida",         "race",       "CORRIDA",              24f,  -9f, 7f),
            new Slot("TorreLancamento", "mission",    "TORRE DE LANÇAMENTO",   7f,   0f, 4f),
            new Slot("FogueteDisplay",  null,         null,                    0f,   0f, 4f),
        };

        // ------------------------------------------------------------------ entrada

        [MenuItem("Macacos/Gerar Centro Espacial (Fase 3)")]
        public static void Build()
        {
            if (EditorSceneManager.GetActiveScene().isDirty)
            {
                Debug.LogError("[SpaceCenter] A cena aberta tem alterações não salvas. Salve (ou descarte) e rode de novo.");
                return;
            }

            EnsureFolder(Dir); EnsureFolder(Sup);
            EnsureFolder(Sup + "/Materials"); EnsureFolder(Sup + "/Meshes"); EnsureFolder(Sup + "/Textures");

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            BuildMeshes();
            BuildTerrainPrefab();
            BuildHangar(); BuildControle(); BuildPesquisa(); BuildRastreamento();
            BuildAstronautas(); BuildCorrida(); BuildTorre(); BuildFoguete();
            AssetDatabase.SaveAssets();

            AssembleScene(scene);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[SpaceCenter] Centro Espacial gerado em " + Dir + "/SpaceCenter.unity");
        }

        // ------------------------------------------------------------------ cena

        static void AssembleScene(UnityEngine.SceneManagement.Scene scene)
        {
            var terrain = Inst("Terrain"); terrain.name = "Terrain";

            var group = new GameObject("Prédios").transform;
            foreach (var s in Slots)
            {
                var g = Inst(s.prefab);
                g.transform.SetParent(group, false);
                g.transform.position = s.pos;
            }

            // luz
            var lightGo = new GameObject("Luz Solar");
            var light = lightGo.AddComponent<Light>();
            light.type = LightType.Directional;
            light.color = new Color(1f, 0.96f, 0.88f);
            light.intensity = 1.15f;
            light.shadows = LightShadows.Soft;
            lightGo.transform.rotation = Quaternion.Euler(48f, -35f, 0f);
            RenderSettings.sun = light;
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.50f, 0.56f, 0.66f);
            RenderSettings.fog = false;

            // câmera isométrica
            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.60f, 0.80f, 0.95f);
            camGo.AddComponent<AudioListener>();
            var iso = camGo.AddComponent<IsoCameraController>();
            iso.Apply();

            // controle + HUD
            var ctrl = new GameObject("Controle do Centro");
            var input = ctrl.AddComponent<SpaceCenterInput>();
            input.isoCamera = iso;
            var hud = new GameObject("HUD");
            hud.AddComponent<HubHud>();

            EditorSceneManager.SaveScene(scene, Dir + "/SpaceCenter.unity");
        }

        static GameObject Inst(string prefabName)
        {
            var p = AssetDatabase.LoadAssetAtPath<GameObject>(Dir + "/" + prefabName + ".prefab");
            return (GameObject)PrefabUtility.InstantiatePrefab(p);
        }

        // ------------------------------------------------------------------ terreno

        static void BuildTerrainPrefab()
        {
            var root = new GameObject("Terrain").transform;

            // chão verde (topo em y=0)
            Box(root, "Chão", new Vector3(0, -0.5f, 0), new Vector3(320, 1, 320), Mt("Grass", "#4C9A3A", 0f, 0.1f));
            var rnd = new System.Random(1969);
            string[] patchMats = { "GrassB", "GrassC" };
            string[] patchHex = { "#58A843", "#3F8A32" };
            for (int i = 0; i < 16; i++)
            {
                int k = i % 2;
                float x = (float)(rnd.NextDouble() * 140 - 70), z = (float)(rnd.NextDouble() * 120 - 50);
                float r = 6f + (float)rnd.NextDouble() * 10f;
                Cyl(root, "Mancha", new Vector3(x, 0.01f, z), r, 0.01f, Mt(patchMats[k], patchHex[k], 0f, 0.1f));
            }

            // pista cinza
            Box(root, "Pista Acostamento", new Vector3(0, 0.04f, -22), new Vector3(96, 0.08f, 12.2f), Mt("RunwayEdge", "#7C7F86", 0f, 0.15f));
            Box(root, "Pista", new Vector3(0, 0.07f, -22), new Vector3(92, 0.1f, 9.6f), Mt("Runway", "#56595F", 0f, 0.2f));
            var white = Mt("RunwayPaint", "#F2F2F2", 0f, 0.2f);
            for (int i = -5; i <= 5; i++)
                Box(root, "Faixa", new Vector3(i * 8f, 0.13f, -22), new Vector3(3.6f, 0.03f, 0.35f), white);
            Box(root, "Borda N", new Vector3(0, 0.13f, -22 + 4.4f), new Vector3(90, 0.03f, 0.22f), white);
            Box(root, "Borda S", new Vector3(0, 0.13f, -22 - 4.4f), new Vector3(90, 0.03f, 0.22f), white);
            for (int i = 0; i < 6; i++)
            {
                float dz = -22 - 3.3f + i * 1.32f;
                Box(root, "Cabeceira W", new Vector3(-41.5f, 0.13f, dz), new Vector3(3f, 0.03f, 0.55f), white);
                Box(root, "Cabeceira E", new Vector3(41.5f, 0.13f, dz), new Vector3(3f, 0.03f, 0.55f), white);
            }
            // taxiway até a plataforma central
            Box(root, "Taxiway", new Vector3(3, 0.06f, -11), new Vector3(5f, 0.08f, 12), Mt("Runway", "#56595F", 0f, 0.2f));

            // árvores cônicas
            var cone = AssetDatabase.LoadAssetAtPath<Mesh>(Sup + "/Meshes/Cone.asset");
            var trunk = Mt("Trunk", "#6B4423", 0f, 0.1f);
            Material[] greens = { Mt("TreeA", "#2F7D32", 0f, 0.1f), Mt("TreeB", "#3C8F3A", 0f, 0.1f), Mt("TreeC", "#256B2C", 0f, 0.1f) };
            var trees = new GameObject("Árvores").transform; trees.SetParent(root, false);
            int placed = 0, tries = 0;
            while (placed < 120 && tries < 6000)
            {
                tries++;
                float x = (float)(rnd.NextDouble() * 150 - 75), z = (float)(rnd.NextDouble() * 125 - 55);
                if (Blocked(x, z)) continue;
                float s = 0.8f + (float)rnd.NextDouble() * 0.8f;
                var t = new GameObject("Árvore").transform; t.SetParent(trees, false);
                t.localPosition = new Vector3(x, 0, z);
                t.localRotation = Quaternion.Euler(0, (float)rnd.NextDouble() * 360f, 0);
                t.localScale = Vector3.one * s;
                Cyl(t, "Tronco", Vector3.zero, 0.18f, 1.2f, trunk);
                var g = greens[rnd.Next(greens.Length)];
                Msh(cone, t, "Copa Baixa", new Vector3(0, 0.8f, 0), new Vector3(1.15f, 2.1f, 1.15f), g);
                Msh(cone, t, "Copa Alta", new Vector3(0, 1.9f, 0), new Vector3(0.82f, 1.7f, 0.82f), g);
                placed++;
            }

            // montanhas ao fundo (arco leste → norte → oeste)
            var coneLow = AssetDatabase.LoadAssetAtPath<Mesh>(Sup + "/Meshes/ConeLow.asset");
            var rockA = Mt("RockA", "#6E7686", 0f, 0.1f);
            var rockB = Mt("RockB", "#5D6574", 0f, 0.1f);
            var snow = Mt("Snow", "#F2F5FA", 0f, 0.2f);
            var mount = new GameObject("Montanhas").transform; mount.SetParent(root, false);
            for (int ring = 0; ring < 2; ring++)
            {
                int n = ring == 0 ? 22 : 12;
                for (int i = 0; i < n; i++)
                {
                    float a = Mathf.Lerp(-35f, 215f, i / (float)(n - 1)) + (float)(rnd.NextDouble() * 6 - 3);
                    a *= Mathf.Deg2Rad;
                    float rad = (ring == 0 ? 80f : 118f) + (float)rnd.NextDouble() * 22f;
                    float h = (ring == 0 ? 16f : 30f) + (float)rnd.NextDouble() * (ring == 0 ? 20f : 24f);
                    float r = (ring == 0 ? 13f : 22f) + (float)rnd.NextDouble() * 10f;
                    var p = new Vector3(Mathf.Cos(a) * rad, -2f, Mathf.Sin(a) * rad + 10f);
                    var rot = Quaternion.Euler(0, (float)rnd.NextDouble() * 360f, 0).eulerAngles;
                    Msh(coneLow, mount, "Montanha", p, new Vector3(r, h, r), (i + ring) % 2 == 0 ? rockA : rockB, rot);
                    if (h > 26f)
                    {
                        float f = 0.34f;
                        Msh(coneLow, mount, "Neve", p + new Vector3(0, h * (1f - f), 0), new Vector3(r * f * 1.02f, h * f, r * f * 1.02f), snow, rot);
                    }
                }
            }

            Save(root.gameObject, "Terrain");
        }

        static bool Blocked(float x, float z)
        {
            if (z > -30f && z < -14f) return true;                       // pista
            if (Dist(x, z, 3f, 0f) < 13f) return true;                   // plataforma central
            foreach (var s in Slots)
                if (Dist(x, z, s.pos.x, s.pos.z) < s.radius + 3.5f) return true;
            return false;
        }

        static float Dist(float x, float z, float cx, float cz) { return Mathf.Sqrt((x - cx) * (x - cx) + (z - cz) * (z - cz)); }

        // ------------------------------------------------------------------ prédios (frente = -Z, visível pela câmera)

        static void BuildHangar()
        {
            var root = new GameObject("Hangar").transform;
            var half = LoadMesh("HalfCylinder");
            Msh(half, root, "Casco", Vector3.zero, new Vector3(5.5f, 5.5f, 13f), Mt("HangarWall", "#C3C9D2", 0.5f, 0.55f));
            var rib = Mt("HangarRib", "#8E96A3", 0.5f, 0.5f);
            foreach (float z in new[] { -4.8f, -1.6f, 1.6f, 4.8f })
                Msh(half, root, "Nervura", new Vector3(0, 0, z), new Vector3(5.6f, 5.6f, 0.35f), rib);
            var dark = Mt("DarkDoor", "#2B2F38", 0.3f, 0.35f);
            Box(root, "Porta", new Vector3(0, 1.95f, -6.55f), new Vector3(5.4f, 3.9f, 0.3f), dark);
            var stripe = Mt("Hazard", "#E8B21E", 0f, 0.3f);
            Box(root, "Faixa Porta", new Vector3(0, 3.95f, -6.7f), new Vector3(5.6f, 0.25f, 0.2f), stripe);
            Box(root, "Faixa Porta", new Vector3(0, 0.15f, -6.7f), new Vector3(5.6f, 0.25f, 0.2f), stripe);
            Box(root, "Anexo", new Vector3(-7.4f, 1.15f, -1.5f), new Vector3(3.4f, 2.3f, 4.4f), Mt("HangarAnnex", "#9AA2AE", 0.3f, 0.4f));
            Box(root, "Porta Anexo", new Vector3(-7.4f, 0.95f, -3.75f), new Vector3(1.2f, 1.9f, 0.15f), dark);
            Cyl(root, "Ventilação", new Vector3(0, 5.5f, 1f), 0.5f, 0.5f, rib);
            FinishBuilding(root.gameObject, Slots[0]);
        }

        static void BuildControle()
        {
            var root = new GameObject("ControleMissao").transform;
            var wall = Mt("ControlWall", "#D8D2C4", 0f, 0.3f);
            var glass = Mt("Window", "#5FB4E8", 0.1f, 0.85f, "#2A6A9A", 1.2f);
            var dark = Mt("DarkDoor", "#2B2F38", 0.3f, 0.35f);
            Box(root, "Térreo", new Vector3(0, 2f, 0), new Vector3(10, 4, 7), wall);
            Box(root, "Andar Superior", new Vector3(0, 5.3f, 0), new Vector3(7, 2.6f, 5), Mt("ControlUpper", "#BDB6A6", 0f, 0.3f));
            Box(root, "Laje", new Vector3(0, 6.75f, 0), new Vector3(7.8f, 0.3f, 5.8f), Mt("ControlRoof", "#4A4F5A", 0.2f, 0.4f));
            foreach (float x in new[] { -3.6f, -2f, 2f, 3.6f })
                Box(root, "Janela", new Vector3(x, 2.5f, -3.56f), new Vector3(1.1f, 1.3f, 0.12f), glass);
            Box(root, "Porta", new Vector3(0, 1.25f, -3.56f), new Vector3(1.6f, 2.5f, 0.14f), dark);
            foreach (float z in new[] { -2f, 0f, 2f })
                Box(root, "Janela", new Vector3(-5.06f, 2.5f, z), new Vector3(0.12f, 1.3f, 1.1f), glass);
            Box(root, "Vidro Frontal", new Vector3(0, 5.4f, -2.56f), new Vector3(6f, 1.4f, 0.12f), glass);
            Box(root, "Vidro Lateral", new Vector3(-3.56f, 5.4f, 0), new Vector3(0.12f, 1.4f, 4f), glass);
            Cyl(root, "Mastro", new Vector3(2.2f, 6.9f, 0.8f), 0.1f, 4.2f, Mt("Mast", "#9AA0AA", 0.8f, 0.6f));
            Sph(root, "Farol", new Vector3(2.2f, 11.2f, 0.8f), 0.5f, Mt("Beacon", "#E03030", 0f, 0.5f, "#FF2020", 2f));
            Cyl(root, "Antena", new Vector3(-2.2f, 6.9f, 0.5f), 0.07f, 2.4f, Mt("Mast", "#9AA0AA", 0.8f, 0.6f));
            FinishBuilding(root.gameObject, Slots[1]);
        }

        static void BuildPesquisa()
        {
            var root = new GameObject("Pesquisa").transform;
            var hemi = LoadMesh("Hemisphere");
            Cyl(root, "Base", Vector3.zero, 5.4f, 0.5f, Mt("DomeBase", "#8C9098", 0.2f, 0.4f));
            Msh(hemi, root, "Domo", new Vector3(0, 0.5f, 0), Vector3.one * 4.7f, Mt("Dome", "#F1F3F6", 0.2f, 0.7f));
            Box(root, "Fenda", new Vector3(-1.6f, 3.6f, -3.1f), new Vector3(0.9f, 3.8f, 0.35f), Mt("DomeSlit", "#222831", 0.3f, 0.4f), new Vector3(-35f, 45f, 0f));
            Box(root, "Anexo", new Vector3(-6.6f, 1.3f, -2f), new Vector3(3.6f, 2.6f, 3.2f), Mt("LabWall", "#D5DADF", 0f, 0.35f));
            Box(root, "Porta", new Vector3(-6.6f, 1f, -3.65f), new Vector3(1.1f, 2f, 0.14f), Mt("DarkDoor", "#2B2F38", 0.3f, 0.35f));
            Msh(hemi, root, "Mini Domo", new Vector3(-6.6f, 2.6f, -2f), Vector3.one * 1.5f, Mt("Dome", "#F1F3F6", 0.2f, 0.7f));
            Cyl(root, "Antena", new Vector3(-8f, 2.6f, -0.8f), 0.07f, 2.6f, Mt("Mast", "#9AA0AA", 0.8f, 0.6f));
            FinishBuilding(root.gameObject, Slots[2]);
        }

        static void BuildRastreamento()
        {
            var root = new GameObject("Rastreamento").transform;
            var metal = Mt("DishMetal", "#9AA0AA", 0.7f, 0.5f);
            Box(root, "Casinha", new Vector3(-5.2f, 1.3f, -2.4f), new Vector3(4f, 2.6f, 3.4f), Mt("TrackHut", "#D8DCE2", 0f, 0.35f));
            Box(root, "Porta", new Vector3(-5.2f, 1f, -4.14f), new Vector3(1.1f, 2f, 0.14f), Mt("DarkDoor", "#2B2F38", 0.3f, 0.35f));
            Cyl(root, "Base", Vector3.zero, 1.9f, 0.6f, Mt("DomeBase", "#8C9098", 0.2f, 0.4f));
            Cyl(root, "Coluna", new Vector3(0, 0.6f, 0), 0.85f, 3.4f, metal);
            Box(root, "Garfo", new Vector3(0, 4.15f, 0), new Vector3(2.8f, 0.4f, 0.9f), metal);
            Box(root, "Braço E", new Vector3(-1.25f, 4.8f, 0), new Vector3(0.3f, 1.3f, 0.8f), metal);
            Box(root, "Braço D", new Vector3(1.25f, 4.8f, 0), new Vector3(0.3f, 1.3f, 0.8f), metal);

            var pivot = new GameObject("Prato Pivot").transform;
            pivot.SetParent(root, false);
            pivot.localPosition = new Vector3(0, 5.1f, 0);
            pivot.localRotation = Quaternion.Euler(-42f, 45f, 0f);
            Msh(LoadMesh("Dish"), pivot, "Prato", Vector3.zero, Vector3.one * 4.6f, Mt("Dish", "#EEF0F3", 0.4f, 0.65f));
            Cyl(pivot, "Haste do Receptor", new Vector3(0, 0, 0), 0.07f, 3.28f, metal);
            Sph(pivot, "Receptor", new Vector3(0, 3.3f, 0), 0.5f, Mt("Beacon", "#E03030", 0f, 0.5f, "#FF2020", 2f));
            FinishBuilding(root.gameObject, Slots[3]);
        }

        static void BuildAstronautas()
        {
            var root = new GameObject("Astronautas").transform;
            var wall = Mt("BarnWall", "#D9D2C2", 0f, 0.3f);
            var roof = Mt("BarnRoof", "#8A3B2C", 0.1f, 0.4f);
            var dark = Mt("DarkDoor", "#2B2F38", 0.3f, 0.35f);
            var glass = Mt("Window", "#5FB4E8", 0.1f, 0.85f, "#2A6A9A", 1.2f);
            Box(root, "Paredes", new Vector3(0, 1.7f, 0), new Vector3(9.5f, 3.4f, 6.2f), wall);
            Box(root, "Faixa", new Vector3(0, 3.1f, 0), new Vector3(9.6f, 0.3f, 6.3f), Mt("Orange", "#E8731A", 0f, 0.4f));
            Msh(LoadMesh("Prism"), root, "Empena", new Vector3(0, 3.4f, 0), new Vector3(9.5f, 2.3f, 6.2f), wall);
            float ang = Mathf.Atan2(2.3f, 4.75f) * Mathf.Rad2Deg;
            float len = Mathf.Sqrt(4.75f * 4.75f + 2.3f * 2.3f) + 0.55f;
            Box(root, "Telhado E", new Vector3(-2.45f, 4.65f, 0), new Vector3(len, 0.25f, 6.9f), roof, new Vector3(0, 0, ang));
            Box(root, "Telhado D", new Vector3(2.45f, 4.65f, 0), new Vector3(len, 0.25f, 6.9f), roof, new Vector3(0, 0, -ang));
            Box(root, "Cumeeira", new Vector3(0, 5.78f, 0), new Vector3(0.4f, 0.22f, 6.95f), roof);
            Box(root, "Porta", new Vector3(-1.6f, 1.2f, -3.16f), new Vector3(1.9f, 2.4f, 0.16f), dark);
            foreach (float x in new[] { 0.9f, 2.5f, 4f })
                Box(root, "Janela", new Vector3(x, 1.9f, -3.16f), new Vector3(1f, 1.1f, 0.12f), glass);
            foreach (float z in new[] { -1.8f, 0f, 1.8f })
                Box(root, "Janela", new Vector3(-4.76f, 1.9f, z), new Vector3(0.12f, 1.1f, 1f), glass);
            Box(root, "Chaminé", new Vector3(2.6f, 5.9f, 1.4f), new Vector3(0.6f, 1.4f, 0.6f), Mt("Chimney", "#6B6F78", 0f, 0.3f));
            FinishBuilding(root.gameObject, Slots[4]);
        }

        static void BuildCorrida()
        {
            var root = new GameObject("Corrida").transform;
            var concrete = Mt("Concrete", "#A7AAB0", 0f, 0.25f);
            var white = Mt("Tower", "#EDEDED", 0.1f, 0.5f);
            // arquibancada
            Box(root, "Degrau 1", new Vector3(0, 0.3f, -5.3f), new Vector3(8f, 0.6f, 1.2f), concrete);
            Box(root, "Degrau 2", new Vector3(0, 0.6f, -4.1f), new Vector3(8f, 1.2f, 1.2f), concrete);
            Box(root, "Degrau 3", new Vector3(0, 0.9f, -2.9f), new Vector3(8f, 1.8f, 1.2f), concrete);
            // torre
            Cyl(root, "Pódio", Vector3.zero, 2.3f, 1.5f, Mt("TowerBase", "#5B606A", 0.2f, 0.4f));
            Cyl(root, "Fuste", new Vector3(0, 1.5f, 0), 1.2f, 8f, white);
            Cyl(root, "Faixa Vermelha", new Vector3(0, 4.6f, 0), 1.26f, 1.1f, Mt("RaceRed", "#D32F2F", 0f, 0.4f));
            Cyl(root, "Cabine", new Vector3(0, 9.5f, 0), 2.4f, 1.6f, Mt("CabinGlass", "#2F6F8F", 0.3f, 0.85f, "#14405A", 1f));
            Cyl(root, "Teto", new Vector3(0, 11.1f, 0), 2.7f, 0.35f, white);
            Cyl(root, "Mastro", new Vector3(0, 11.45f, 0), 0.08f, 4.2f, Mt("Mast", "#9AA0AA", 0.8f, 0.6f));
            Box(root, "Bandeira", new Vector3(1.7f, 14.5f, 0), new Vector3(3.2f, 2f, 0.06f), CheckerMat());
            FinishBuilding(root.gameObject, Slots[5]);
        }

        static void BuildTorre()
        {
            var root = new GameObject("TorreLancamento").transform;
            var orange = Mt("TowerOrange", "#E8731A", 0.2f, 0.4f);
            var dark = Mt("TowerOrangeDark", "#B85510", 0.2f, 0.4f);
            Box(root, "Base", new Vector3(0, 0.25f, 0), new Vector3(4.6f, 0.5f, 4.6f), Mt("Concrete", "#A7AAB0", 0f, 0.25f));
            foreach (float x in new[] { -1.3f, 1.3f })
                foreach (float z in new[] { -1.3f, 1.3f })
                    Box(root, "Coluna", new Vector3(x, 8.3f, z), new Vector3(0.32f, 15.6f, 0.32f), orange);

            float[] levels = { 0.5f, 3.3f, 6.1f, 8.9f, 11.7f, 14.5f };
            foreach (float y in levels)
            {
                Box(root, "Viga", new Vector3(0, y, -1.3f), new Vector3(2.9f, 0.2f, 0.2f), orange);
                Box(root, "Viga", new Vector3(0, y, 1.3f), new Vector3(2.9f, 0.2f, 0.2f), orange);
                Box(root, "Viga", new Vector3(-1.3f, y, 0), new Vector3(0.2f, 0.2f, 2.9f), orange);
                Box(root, "Viga", new Vector3(1.3f, y, 0), new Vector3(0.2f, 0.2f, 2.9f), orange);
            }
            for (int i = 0; i < levels.Length - 1; i++)
            {
                float y0 = levels[i], y1 = levels[i + 1], ym = (y0 + y1) / 2f;
                float dy = y1 - y0, length = Mathf.Sqrt(2.6f * 2.6f + dy * dy);
                float th = Mathf.Atan2(dy, 2.6f) * Mathf.Rad2Deg;
                float sign = i % 2 == 0 ? 1f : -1f;
                Box(root, "Diagonal", new Vector3(0, ym, -1.3f), new Vector3(length, 0.14f, 0.14f), dark, new Vector3(0, 0, th * sign));
                Box(root, "Diagonal", new Vector3(-1.3f, ym, 0), new Vector3(0.14f, 0.14f, length), dark, new Vector3(-th * sign, 0, 0));
            }
            Box(root, "Plataforma", new Vector3(0, 16.2f, 0), new Vector3(3.6f, 0.3f, 3.6f), dark);
            Cyl(root, "Para-raios", new Vector3(0, 16.3f, 0), 0.06f, 2.6f, Mt("Mast", "#9AA0AA", 0.8f, 0.6f));
            Sph(root, "Farol", new Vector3(0, 19f, 0), 0.35f, Mt("Beacon", "#E03030", 0f, 0.5f, "#FF2020", 2f));
            // braço de acesso em direção ao foguete (que fica 7 unidades a oeste)
            Box(root, "Braço", new Vector3(-3.6f, 9.4f, 0), new Vector3(4.7f, 0.45f, 0.6f), orange);
            Box(root, "Braço Ponta", new Vector3(-5.95f, 9.4f, 0), new Vector3(0.25f, 0.8f, 1.0f), dark);
            FinishBuilding(root.gameObject, Slots[6]);
        }

        static void BuildFoguete()
        {
            var root = new GameObject("FogueteDisplay").transform;
            var white = Mt("RocketWhite", "#F5F5F7", 0.2f, 0.65f);
            var gold = Mt("RocketGold", "#D9A93A", 0.9f, 0.8f);
            var dark = Mt("RocketDark", "#2B2F38", 0.5f, 0.4f);
            Cyl(root, "Plataforma", Vector3.zero, 5.6f, 0.35f, Mt("Pad", "#8D9097", 0f, 0.3f));
            Cyl(root, "Anel", new Vector3(0, 0.35f, 0), 2.2f, 0.25f, Mt("PadRing", "#5B606A", 0.3f, 0.4f));
            Cyl(root, "Bocal", new Vector3(0, 0.35f, 0), 0.55f, 1.0f, dark);
            Cyl(root, "Corpo", new Vector3(0, 1.35f, 0), 1.0f, 9f, white);
            Cyl(root, "Faixa Dourada", new Vector3(0, 5.6f, 0), 1.035f, 1.1f, gold);
            Msh(LoadMesh("Cone"), root, "Ogiva", new Vector3(0, 10.35f, 0), new Vector3(1f, 3.4f, 1f), white);
            Cyl(root, "Anel Dourado", new Vector3(0, 10.2f, 0), 1.025f, 0.18f, gold);
            for (int i = 0; i < 4; i++)
            {
                var pivot = new GameObject("Aleta").transform;
                pivot.SetParent(root, false);
                pivot.localRotation = Quaternion.Euler(0, 45f + i * 90f, 0);
                Box(pivot, "Aleta Lâmina", new Vector3(1.35f, 2.7f, 0), new Vector3(0.9f, 2.6f, 0.14f), white);
            }
            var glass = Mt("Window", "#5FB4E8", 0.1f, 0.85f, "#2A6A9A", 1.2f);
            Sph(root, "Janela", new Vector3(0, 8.6f, -0.93f), 0.55f, glass);
            Sph(root, "Janela", new Vector3(0, 7.3f, -0.95f), 0.4f, glass);
            // sem Building: o foguete é só vitrine, não clicável
            Save(root.gameObject, "FogueteDisplay");
        }

        // ------------------------------------------------------------------ etiqueta + salvar prédio

        static void FinishBuilding(GameObject root, Slot s)
        {
            Bounds b = RendererBounds(root);
            var bd = root.AddComponent<Building>();
            bd.facilityId = s.id; bd.displayName = s.label;
            var col = root.AddComponent<BoxCollider>();
            col.center = b.center; col.size = b.size;
            AddLabel(root.transform, s.label, b.max.y);
            Save(root, s.prefab);
        }

        static void AddLabel(Transform root, string text, float topY)
        {
            var orange = Mt("LabelOrange", "#F5A623", 0f, 0f, null, 1f, true);
            var border = Mt("LabelBorder", "#2A1A05", 0f, 0f, null, 1f, true);

            float stemBottom = topY + 0.3f, stemTop = topY + 2.4f;
            Box(root, "Haste", new Vector3(0, (stemBottom + stemTop) / 2f, 0), new Vector3(0.12f, stemTop - stemBottom, 0.12f), orange);

            var lab = new GameObject("Etiqueta").transform;
            lab.SetParent(root, false);
            lab.localPosition = new Vector3(0, stemTop + 0.8f, 0);
            lab.localRotation = Quaternion.Euler(CamPitch, CamYaw, 0f);
            lab.gameObject.AddComponent<BillboardLabel>();

            var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            font.RequestCharactersInTexture(text, 100, FontStyle.Bold);
            float adv = 0f;
            foreach (char c in text)
            {
                CharacterInfo ci;
                if (font.GetCharacterInfo(c, out ci, 100, FontStyle.Bold)) adv += ci.advance;
            }
            float textW = adv / 100f;           // largura do texto em unidades (1 em = 1 unidade)
            float bgW = textW + 1.3f, bgH = 1.45f;

            var back = GameObject.CreatePrimitive(PrimitiveType.Quad);
            back.name = "Contorno"; Object.DestroyImmediate(back.GetComponent<Collider>());
            back.transform.SetParent(lab, false);
            back.transform.localPosition = new Vector3(0, 0, 0.02f);
            back.transform.localScale = new Vector3(bgW + 0.2f, bgH + 0.2f, 1f);
            back.GetComponent<Renderer>().sharedMaterial = border;

            var bg = GameObject.CreatePrimitive(PrimitiveType.Quad);
            bg.name = "Fundo"; Object.DestroyImmediate(bg.GetComponent<Collider>());
            bg.transform.SetParent(lab, false);
            bg.transform.localScale = new Vector3(bgW, bgH, 1f);
            bg.GetComponent<Renderer>().sharedMaterial = orange;
            var bc = bg.AddComponent<BoxCollider>(); bc.size = new Vector3(1f, 1f, 0.2f);

            var tgo = new GameObject("Texto");
            tgo.transform.SetParent(lab, false);
            tgo.transform.localPosition = new Vector3(0, 0, -0.03f);
            var tm = tgo.AddComponent<TextMesh>();
            tm.font = font;
            tm.text = text;
            tm.fontSize = 100;
            tm.characterSize = 0.1f;
            tm.fontStyle = FontStyle.Bold;
            tm.anchor = TextAnchor.MiddleCenter;
            tm.alignment = TextAlignment.Center;
            tm.color = new Color(0.11f, 0.07f, 0.02f);
            tgo.GetComponent<MeshRenderer>().sharedMaterial = font.material;
        }

        static Bounds RendererBounds(GameObject root)
        {
            Bounds b = new Bounds(Vector3.zero, Vector3.zero);
            bool first = true;
            foreach (var r in root.GetComponentsInChildren<Renderer>())
            {
                if (first) { b = r.bounds; first = false; } else b.Encapsulate(r.bounds);
            }
            return b;
        }

        static void Save(GameObject root, string prefabName)
        {
            PrefabUtility.SaveAsPrefabAsset(root, Dir + "/" + prefabName + ".prefab");
            Object.DestroyImmediate(root);
        }

        // ------------------------------------------------------------------ helpers de geometria

        static GameObject Box(Transform p, string n, Vector3 pos, Vector3 size, Material m, Vector3 euler = default(Vector3))
        { return Prim(PrimitiveType.Cube, p, n, pos, size, m, euler); }

        static GameObject Cyl(Transform p, string n, Vector3 basePos, float r, float h, Material m)
        { return Prim(PrimitiveType.Cylinder, p, n, basePos + new Vector3(0, h / 2f, 0), new Vector3(r * 2f, h / 2f, r * 2f), m, default(Vector3)); }

        static GameObject Sph(Transform p, string n, Vector3 pos, float diameter, Material m)
        { return Prim(PrimitiveType.Sphere, p, n, pos, Vector3.one * diameter, m, default(Vector3)); }

        static GameObject Prim(PrimitiveType t, Transform p, string n, Vector3 pos, Vector3 scale, Material m, Vector3 euler)
        {
            var go = GameObject.CreatePrimitive(t);
            go.name = n;
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.transform.SetParent(p, false);
            go.transform.localPosition = pos;
            go.transform.localRotation = Quaternion.Euler(euler);
            go.transform.localScale = scale;
            go.GetComponent<Renderer>().sharedMaterial = m;
            return go;
        }

        static GameObject Msh(Mesh mesh, Transform p, string n, Vector3 pos, Vector3 scale, Material m, Vector3 euler = default(Vector3))
        {
            var go = new GameObject(n);
            go.transform.SetParent(p, false);
            go.transform.localPosition = pos;
            go.transform.localRotation = Quaternion.Euler(euler);
            go.transform.localScale = scale;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = m;
            return go;
        }

        // ------------------------------------------------------------------ materiais / texturas / pastas

        static Color H(string hex) { Color c; ColorUtility.TryParseHtmlString(hex, out c); return c; }

        static Material Mt(string key, string hex, float metal = 0f, float smooth = 0.25f, string emis = null, float emisI = 1f, bool unlit = false)
        {
            string path = Sup + "/Materials/" + key + ".mat";
            var sh = Shader.Find(unlit ? "Universal Render Pipeline/Unlit" : "Universal Render Pipeline/Lit");
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null) { m = new Material(sh); AssetDatabase.CreateAsset(m, path); }
            else m.shader = sh;
            m.SetColor("_BaseColor", H(hex));
            if (!unlit)
            {
                m.SetFloat("_Metallic", metal);
                m.SetFloat("_Smoothness", smooth);
                if (emis != null)
                {
                    m.EnableKeyword("_EMISSION");
                    m.SetColor("_EmissionColor", H(emis) * emisI);
                }
            }
            EditorUtility.SetDirty(m);
            return m;
        }

        static Material CheckerMat()
        {
            string tp = Sup + "/Textures/Checker.png";
            if (!File.Exists(tp))
            {
                var t = new Texture2D(16, 8, TextureFormat.RGBA32, false);
                for (int y = 0; y < 8; y++)
                    for (int x = 0; x < 16; x++)
                        t.SetPixel(x, y, ((x / 2 + y / 2) % 2 == 0) ? Color.white : new Color(0.08f, 0.08f, 0.1f));
                t.Apply();
                File.WriteAllBytes(tp, t.EncodeToPNG());
                Object.DestroyImmediate(t);
                AssetDatabase.ImportAsset(tp);
                var ti = (TextureImporter)AssetImporter.GetAtPath(tp);
                ti.filterMode = FilterMode.Point; ti.mipmapEnabled = false; ti.wrapMode = TextureWrapMode.Clamp;
                ti.SaveAndReimport();
            }
            var m = Mt("RaceFlag", "#FFFFFF", 0f, 0.2f);
            m.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(tp));
            EditorUtility.SetDirty(m);
            return m;
        }

        static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = Path.GetDirectoryName(path).Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }

        // ------------------------------------------------------------------ malhas procedurais

        sealed class MB
        {
            public List<Vector3> v = new List<Vector3>(), n = new List<Vector3>();
            public List<Vector2> uv = new List<Vector2>();
            public List<int> t = new List<int>();
            public int Add(Vector3 p, Vector3 nr, Vector2 u) { v.Add(p); n.Add(nr); uv.Add(u); return v.Count - 1; }
            public void Tri(int a, int b, int c) { t.Add(a); t.Add(b); t.Add(c); }
            public void Quad(int a, int b, int c, int d) { Tri(a, b, c); Tri(a, c, d); }

            public Mesh ToMesh(string name)
            {
                // garante que cada triângulo aponta para o mesmo lado das normais declaradas
                for (int i = 0; i < t.Count; i += 3)
                {
                    Vector3 f = Vector3.Cross(v[t[i + 1]] - v[t[i]], v[t[i + 2]] - v[t[i]]);
                    Vector3 nn = n[t[i]] + n[t[i + 1]] + n[t[i + 2]];
                    if (Vector3.Dot(f, nn) < 0f) { int tmp = t[i + 1]; t[i + 1] = t[i + 2]; t[i + 2] = tmp; }
                }
                var m = new Mesh { name = name };
                m.SetVertices(v); m.SetNormals(n); m.SetUVs(0, uv); m.SetTriangles(t, 0);
                m.RecalculateBounds();
                return m;
            }
        }

        static Mesh LoadMesh(string name) { return AssetDatabase.LoadAssetAtPath<Mesh>(Sup + "/Meshes/" + name + ".asset"); }

        static void SaveMesh(Mesh m)
        {
            string p = Sup + "/Meshes/" + m.name + ".asset";
            var old = AssetDatabase.LoadAssetAtPath<Mesh>(p);
            if (old != null) { EditorUtility.CopySerialized(m, old); EditorUtility.SetDirty(old); Object.DestroyImmediate(m); }
            else AssetDatabase.CreateAsset(m, p);
        }

        static void BuildMeshes()
        {
            SaveMesh(GenHalfCylinder());
            SaveMesh(GenCone(18, false, "Cone"));
            SaveMesh(GenCone(7, true, "ConeLow"));
            SaveMesh(GenHemisphere());
            SaveMesh(GenPrism());
            SaveMesh(GenDish());
            AssetDatabase.SaveAssets();
        }

        // meio cilindro (raio 1, comprimento 1 ao longo de Z, metade superior)
        static Mesh GenHalfCylinder()
        {
            var b = new MB(); int seg = 28;
            var a = new int[seg + 1]; var c = new int[seg + 1];
            for (int i = 0; i <= seg; i++)
            {
                float ang = Mathf.PI * i / seg; float cx = Mathf.Cos(ang), sy = Mathf.Sin(ang);
                var nr = new Vector3(cx, sy, 0);
                a[i] = b.Add(new Vector3(cx, sy, -0.5f), nr, new Vector2(i / (float)seg, 0));
                c[i] = b.Add(new Vector3(cx, sy, 0.5f), nr, new Vector2(i / (float)seg, 1));
            }
            for (int i = 0; i < seg; i++) b.Quad(a[i], a[i + 1], c[i + 1], c[i]);
            for (int side = 0; side < 2; side++)
            {
                float z = side == 0 ? -0.5f : 0.5f;
                var nr = new Vector3(0, 0, side == 0 ? -1 : 1);
                int ctr = b.Add(new Vector3(0, 0, z), nr, new Vector2(0.5f, 0));
                var ring = new int[seg + 1];
                for (int i = 0; i <= seg; i++)
                {
                    float ang = Mathf.PI * i / seg;
                    ring[i] = b.Add(new Vector3(Mathf.Cos(ang), Mathf.Sin(ang), z), nr, new Vector2(Mathf.Cos(ang) * 0.5f + 0.5f, Mathf.Sin(ang)));
                }
                for (int i = 0; i < seg; i++) b.Tri(ctr, ring[i], ring[i + 1]);
            }
            return b.ToMesh("HalfCylinder");
        }

        // cone (raio 1, altura 1, base em y=0)
        static Mesh GenCone(int seg, bool flat, string name)
        {
            var b = new MB();
            for (int i = 0; i < seg; i++)
            {
                float a0 = 2 * Mathf.PI * i / seg, a1 = 2 * Mathf.PI * (i + 1) / seg, am = (a0 + a1) * 0.5f;
                var p0 = new Vector3(Mathf.Cos(a0), 0, Mathf.Sin(a0));
                var p1 = new Vector3(Mathf.Cos(a1), 0, Mathf.Sin(a1));
                var n0 = new Vector3(Mathf.Cos(a0), 1, Mathf.Sin(a0)).normalized;
                var n1 = new Vector3(Mathf.Cos(a1), 1, Mathf.Sin(a1)).normalized;
                var nm = new Vector3(Mathf.Cos(am), 1, Mathf.Sin(am)).normalized;
                if (flat) { n0 = nm; n1 = nm; }
                int i0 = b.Add(p0, n0, new Vector2(i / (float)seg, 0));
                int i1 = b.Add(p1, n1, new Vector2((i + 1) / (float)seg, 0));
                int ia = b.Add(new Vector3(0, 1, 0), nm, new Vector2((i + 0.5f) / seg, 1));
                b.Tri(i0, ia, i1);
            }
            int ctr = b.Add(Vector3.zero, Vector3.down, new Vector2(0.5f, 0.5f));
            var ring = new int[seg + 1];
            for (int i = 0; i <= seg; i++)
            {
                float a = 2 * Mathf.PI * i / seg;
                ring[i] = b.Add(new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)), Vector3.down, new Vector2(Mathf.Cos(a) * 0.5f + 0.5f, Mathf.Sin(a) * 0.5f + 0.5f));
            }
            for (int i = 0; i < seg; i++) b.Tri(ctr, ring[i], ring[i + 1]);
            return b.ToMesh(name);
        }

        // hemisfério (raio 1, y >= 0)
        static Mesh GenHemisphere()
        {
            var b = new MB(); int lat = 10, lon = 28;
            var idx = new int[lat + 1, lon + 1];
            for (int i = 0; i <= lat; i++)
            {
                float ph = Mathf.PI / 2f * i / lat; float y = Mathf.Sin(ph), rr = Mathf.Cos(ph);
                for (int j = 0; j <= lon; j++)
                {
                    float th = 2 * Mathf.PI * j / lon;
                    var p = new Vector3(rr * Mathf.Cos(th), y, rr * Mathf.Sin(th));
                    idx[i, j] = b.Add(p, p, new Vector2(j / (float)lon, i / (float)lat));
                }
            }
            for (int i = 0; i < lat; i++)
                for (int j = 0; j < lon; j++)
                    b.Quad(idx[i, j], idx[i, j + 1], idx[i + 1, j + 1], idx[i + 1, j]);
            return b.ToMesh("Hemisphere");
        }

        // prisma triangular (base 1 em X, altura 1 em Y, comprimento 1 em Z) — empena de telhado
        static Mesh GenPrism()
        {
            var b = new MB();
            var nl = new Vector3(-1f, 0.5f, 0f).normalized; var nr = new Vector3(1f, 0.5f, 0f).normalized;
            int a0 = b.Add(new Vector3(-0.5f, 0, -0.5f), nl, new Vector2(0, 0));
            int a1 = b.Add(new Vector3(0, 1, -0.5f), nl, new Vector2(0.5f, 0));
            int a2 = b.Add(new Vector3(0, 1, 0.5f), nl, new Vector2(0.5f, 1));
            int a3 = b.Add(new Vector3(-0.5f, 0, 0.5f), nl, new Vector2(0, 1));
            b.Quad(a0, a1, a2, a3);
            int c0 = b.Add(new Vector3(0.5f, 0, -0.5f), nr, new Vector2(1, 0));
            int c1 = b.Add(new Vector3(0, 1, -0.5f), nr, new Vector2(0.5f, 0));
            int c2 = b.Add(new Vector3(0, 1, 0.5f), nr, new Vector2(0.5f, 1));
            int c3 = b.Add(new Vector3(0.5f, 0, 0.5f), nr, new Vector2(1, 1));
            b.Quad(c0, c1, c2, c3);
            for (int side = 0; side < 2; side++)
            {
                float z = side == 0 ? -0.5f : 0.5f; var n = new Vector3(0, 0, side == 0 ? -1 : 1);
                int t0 = b.Add(new Vector3(-0.5f, 0, z), n, new Vector2(0, 0));
                int t1 = b.Add(new Vector3(0.5f, 0, z), n, new Vector2(1, 0));
                int t2 = b.Add(new Vector3(0, 1, z), n, new Vector2(0.5f, 1));
                b.Tri(t0, t1, t2);
            }
            return b.ToMesh("Prism");
        }

        // prato parabólico: casca fina com abertura para +Y (raio 1, foco em y = 1/(4*0.35))
        static Mesh GenDish()
        {
            var b = new MB(); int rs = 8, seg = 28; float depth = 0.35f, th = 0.05f;
            var top = new int[rs + 1, seg + 1]; var bot = new int[rs + 1, seg + 1];
            for (int i = 0; i <= rs; i++)
            {
                float r = i / (float)rs; float y = depth * r * r; float fp = 2f * depth * r;
                for (int j = 0; j <= seg; j++)
                {
                    float t = 2 * Mathf.PI * j / seg; float cx = Mathf.Cos(t), sz = Mathf.Sin(t);
                    var nrm = new Vector3(-fp * cx, 1f, -fp * sz).normalized;
                    var pos = new Vector3(r * cx, y, r * sz);
                    top[i, j] = b.Add(pos, nrm, new Vector2(j / (float)seg, r));
                    bot[i, j] = b.Add(pos - nrm * th, -nrm, new Vector2(j / (float)seg, r));
                }
            }
            for (int i = 0; i < rs; i++)
                for (int j = 0; j < seg; j++)
                {
                    b.Quad(top[i, j], top[i, j + 1], top[i + 1, j + 1], top[i + 1, j]);
                    b.Quad(bot[i, j], bot[i, j + 1], bot[i + 1, j + 1], bot[i + 1, j]);
                }
            for (int j = 0; j < seg; j++)
            {
                float t0 = 2 * Mathf.PI * j / seg, t1 = 2 * Mathf.PI * (j + 1) / seg;
                var rn0 = new Vector3(Mathf.Cos(t0), 0, Mathf.Sin(t0)); var rn1 = new Vector3(Mathf.Cos(t1), 0, Mathf.Sin(t1));
                int q0 = b.Add(b.v[top[rs, j]], rn0, Vector2.zero);
                int q1 = b.Add(b.v[bot[rs, j]], rn0, Vector2.zero);
                int q2 = b.Add(b.v[top[rs, j + 1]], rn1, Vector2.zero);
                int q3 = b.Add(b.v[bot[rs, j + 1]], rn1, Vector2.zero);
                b.Quad(q0, q2, q3, q1);
            }
            return b.ToMesh("Dish");
        }
    }
}
