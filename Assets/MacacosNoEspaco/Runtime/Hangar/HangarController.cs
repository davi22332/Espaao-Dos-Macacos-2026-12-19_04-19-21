using System;
using System.Collections.Generic;
using UnityEngine;
using MacacosNoEspaco.Data;

using MacacosNoEspaco.Visual;
using MacacosNoEspaco.Models;

namespace MacacosNoEspaco.Hangar
{
    /// <summary>
    /// Hangar interativo: paleta de peças por categoria, pilha editável, peças laterais com simetria,
    /// foguetes prontos, estatísticas (massa, empuxo, TWR, Δv por estágio, custo) e 5 vagas de salvamento.
    /// Abre com H (ou HangarController.Open()). Câmera: botão direito gira, roda dá zoom, botão do meio move.
    /// </summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public sealed class HangarController : MonoBehaviour
    {
        public static HangarController Instance { get; private set; }
        public static bool IsOpen => Instance != null && Instance.open;
        public static event Action<RocketDesign> DesignConfirmed;
        public static RocketDesign CurrentDesign => Instance != null ? Instance.MakeDesign() : null;

        public static void Open() { if (Instance != null && !Instance.open) Instance.Toggle(); }
        public static void Close() { if (Instance != null && Instance.open) Instance.Toggle(); }

        const float StageY = 6000f;
        const int Slots = 5;

        // estado do projeto
        readonly List<string> stack = new List<string>();
        readonly List<SideGroup> sides = new List<SideGroup>();
        string designName = "Meu foguete";
        int selected = -1;                // índice na pilha
        int selectedSide = -1;
        PartCategory category = PartCategory.Command;
        int sideCount = 2;
        bool unlockAll = false;
        string country = "eua";
        DesignStats stats;
        string status = "";

        // cena
        bool open;
        GameObject stage, preview, platform;
        Camera cam;
        Camera prevCam;
        
        AmbientLightSnapshot ambientSnapshot;
readonly List<Light> disabled = new List<Light>();
        float yaw = 25, pitch = 12, dist = 12;
        Vector3 focus = new Vector3(0, 3, 0);
        float autoSpin = 8f;
        bool dirty;

        Vector2 palScroll, stackScroll, presetScroll, statScroll;
        bool showPresets;
        bool presetStatePending;
        bool pendingPresetState;

        GUIStyle small, hdr, btn, selBtn, lockBtn, box;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (Instance != null) return;
            var go = new GameObject("Hangar");
            DontDestroyOnLoad(go);
            Instance = go.AddComponent<HangarController>();
        }

        void Awake() { Instance = this; }

        // ---------- projeto ----------
        public RocketDesign MakeDesign() => new RocketDesign { Name = designName, Stack = stack.ToArray(), Sides = sides.ToArray() };

        void LoadDesign(RocketDesign d)
        {
            stack.Clear(); sides.Clear();
            stack.AddRange(d.Stack);
            if (d.Sides != null) foreach (var s in d.Sides) sides.Add(new SideGroup(s.Id, s.At, s.Count, s.Rotation, s.Offset));
            designName = d.Name.Split(':')[0];
            selected = stack.Count - 1; selectedSide = -1;
            dirty = true;
        }

        void Changed() { dirty = true; }

bool Available(PartDef p) => unlockAll || MacacosNoEspaco.Facilities.CareerProgression.IsTechUnlocked(p.TechId);

        void AddPart(PartDef p)
        {
            if (p.IsSide)
            {
                if (stack.Count == 0) { status = "Coloque uma peça na pilha antes das laterais."; return; }
                int at = selected >= 0 ? selected : stack.Count - 1;
                sides.Add(new SideGroup(p.Id, at, p.Id == "ant" || p.Id == "ant2" || p.Id == "ant3" ? 1 : sideCount));
                selectedSide = sides.Count - 1;
            }
            else
            {
                int at = selected >= 0 && selected < stack.Count ? selected + 1 : stack.Count;
                stack.Insert(at, p.Id);
                // peças laterais abaixo do ponto de inserção descem um índice
                foreach (var s in sides) if (s.At >= at) s.At++;
                selected = at;
            }
            Changed();
        }

        void RemoveStack(int i)
        {
            stack.RemoveAt(i);
            for (int k = sides.Count - 1; k >= 0; k--)
            {
                if (sides[k].At == i) sides.RemoveAt(k);
                else if (sides[k].At > i) sides[k].At--;
            }
            selected = Mathf.Min(selected, stack.Count - 1);
            selectedSide = -1;
            Changed();
        }

        void MoveStack(int i, int dir)
        {
            int j = i + dir;
            if (j < 0 || j >= stack.Count) return;
            (stack[i], stack[j]) = (stack[j], stack[i]);
            foreach (var s in sides) { if (s.At == i) s.At = j; else if (s.At == j) s.At = i; }
            selected = j;
            Changed();
        }

        void Save(int slot)
        {
            var d = MakeDesign();
            PlayerPrefs.SetString("macacos.design." + slot, JsonUtility.ToJson(new SaveBox { Name = d.Name, Stack = d.Stack, Sides = d.Sides }));
            PlayerPrefs.Save();
            status = $"Salvo na vaga {slot + 1}.";
        }

        void Load(int slot)
        {
            string k = "macacos.design." + slot;
            if (!PlayerPrefs.HasKey(k)) { status = $"Vaga {slot + 1} vazia."; return; }
            try
            {
                var b = JsonUtility.FromJson<SaveBox>(PlayerPrefs.GetString(k));
                LoadDesign(new RocketDesign { Name = b.Name, Stack = b.Stack, Sides = b.Sides });
                status = $"Vaga {slot + 1} carregada.";
            }
            catch (Exception e) { status = "Falha ao carregar: " + e.Message; }
        }

        [Serializable] class SaveBox { public string Name; public string[] Stack; public SideGroup[] Sides; }

        // ---------- abrir/fechar ----------
void Toggle()
        {
            open = !open;
            if (open)
            {
                ambientSnapshot = AmbientLightSnapshot.Capture();
                disabled.Clear();
                foreach (var l in FindObjectsByType<Light>()) if (l.enabled) { l.enabled = false; disabled.Add(l); }
                prevCam = Camera.main;
                if (prevCam) prevCam.enabled = false;
                BuildStage();
                if (stack.Count == 0) LoadDesign(GameCatalog.Presets[2]);
                dirty = true;
            }
            else
            {
                if (stage) Destroy(stage);
                foreach (var l in disabled) if (l) l.enabled = true;
                ambientSnapshot?.Restore();
                ambientSnapshot = null;
                if (prevCam) prevCam.enabled = true;
            }
        }

        void BuildStage()
        {
            stage = new GameObject("HangarStage");
            stage.transform.position = new Vector3(0, StageY, 0);
            var cg = new GameObject("HangarCam"); cg.transform.SetParent(stage.transform, false);
            cam = cg.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0.07f, 0.08f, 0.1f);
            cam.nearClipPlane = 0.05f; cam.farClipPlane = 400f; cam.allowHDR = true;
            cg.AddComponent<AudioListener>();

            var k = new GameObject("Key"); k.transform.SetParent(stage.transform, false);
            k.transform.rotation = Quaternion.Euler(45, -30, 0);
            var kl = k.AddComponent<Light>(); kl.type = LightType.Directional; kl.intensity = 1.6f; kl.shadows = LightShadows.Soft;
            var f = new GameObject("Fill"); f.transform.SetParent(stage.transform, false);
            f.transform.rotation = Quaternion.Euler(-15, 150, 0);
            var fl = f.AddComponent<Light>(); fl.type = LightType.Directional; fl.intensity = 0.45f; fl.color = new Color(0.65f, 0.78f, 1f);
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.14f, 0.16f, 0.21f);

            // plataforma e piso do hangar
            var b = new MeshBuilder();
            b.AddCylinder(MaterialKit.Metal("#3a4048", 0.5f), 3.2f, 3.2f, 0.3f, 64, Matrix4x4.Translate(new Vector3(0, -0.15f, 0)));
            b.AddTorus(MaterialKit.Get("hazard", MaterialKit.Hex("#e0b020"), 0.1f, 0.5f), 3.0f, 0.04f, 64, 8, Matrix4x4.Translate(new Vector3(0, 0.01f, 0)));
            b.AddTorus(MaterialKit.Get("hazard", MaterialKit.Hex("#e0b020"), 0.1f, 0.5f), 2.1f, 0.03f, 64, 8, Matrix4x4.Translate(new Vector3(0, 0.01f, 0)));
            b.AddCylinder(MaterialKit.Get("floor", MaterialKit.Hex("#20242b"), 0.2f, 0.4f), 40f, 40f, 0.1f, 48, Matrix4x4.Translate(new Vector3(0, -0.4f, 0)));
            // torre de apoio
            b.AddBox(MaterialKit.Metal("#59606b", 0.5f), new Vector3(0.5f, 30f, 0.5f), Matrix4x4.Translate(new Vector3(-3.6f, 15f, 0)));
            platform = b.ToGameObject("Platform", stage.transform);
        }

        // ---------- atualização ----------
        void Update()
        {
            if (presetStatePending)
            {
                showPresets = pendingPresetState;
                presetStatePending = false;
            }
            if (Input.GetKeyDown(KeyCode.H) && GUIUtility.keyboardControl == 0) Toggle();
            if (!open) return;
            if (Input.GetKeyDown(KeyCode.Escape)) { Toggle(); return; }

            bool overGui = GuiRects.Contains(new Vector2(Input.mousePosition.x, Screen.height - Input.mousePosition.y));
            if (!overGui)
            {
                if (Input.GetMouseButton(1)) { yaw += Input.GetAxis("Mouse X") * 4f; pitch = Mathf.Clamp(pitch - Input.GetAxis("Mouse Y") * 3f, -20, 80); autoSpin = 0; }
                if (Input.GetMouseButton(2)) { focus.y = Mathf.Clamp(focus.y - Input.GetAxis("Mouse Y") * 0.1f * dist * 0.2f, -2, 60); }
                dist = Mathf.Clamp(dist - Input.mouseScrollDelta.y * dist * 0.08f, 2f, 80f);
            }
            yaw += autoSpin * Time.unscaledDeltaTime;

            if (dirty) Rebuild();
            if (cam)
            {
                var rot = Quaternion.Euler(pitch, yaw, 0);
                cam.transform.position = stage.transform.position + focus + rot * new Vector3(0, 0, -dist);
                cam.transform.rotation = rot;
            }
        }

        void Rebuild()
        {
            dirty = false;
            if (preview) Destroy(preview);
            stats = DesignStats.Compute(MakeDesign(), CountryPrice());
            if (stack.Count == 0) return;
            var m = RocketBuilder.Build(MakeDesign(), stage.transform);
            preview = m.Root;
            preview.transform.localPosition = Vector3.zero;
            focus = new Vector3(0, Mathf.Max(1.5f, m.Height / 2f), 0);
            float need = Mathf.Max(m.Height * 1.1f, m.MaxRadius * 5f, 6f);
            if (dist < need * 0.6f || dist > need * 2.2f) dist = need;
        }

        float CountryPrice() => MacacosNoEspaco.Menu.GameState.PartPriceMult;

        // ---------- interface ----------
        readonly List<Rect> rects = new List<Rect>();
        struct RectList { public List<Rect> r; public bool Contains(Vector2 p) { foreach (var x in r) if (x.Contains(p)) return true; return false; } }
        RectList GuiRects => new RectList { r = rects };

        void Styles()
        {
            if (small != null) return;
            small = new GUIStyle(GUI.skin.label) { fontSize = 12, wordWrap = true, normal = { textColor = new Color(.85f, .88f, .95f) } };
            hdr = new GUIStyle(GUI.skin.label) { fontSize = 15, fontStyle = FontStyle.Bold, normal = { textColor = new Color(1f, .82f, .35f) } };
            btn = new GUIStyle(GUI.skin.button) { fontSize = 12, alignment = TextAnchor.MiddleLeft };
            selBtn = new GUIStyle(btn) { fontStyle = FontStyle.Bold, normal = { textColor = new Color(1f, .85f, .3f) } };
            lockBtn = new GUIStyle(btn) { normal = { textColor = new Color(.5f, .5f, .55f) } };
            box = new GUIStyle(GUI.skin.box);
        }

        static readonly string[] CatNames = { "Comando", "Tanques", "Motores", "Utilitários", "Ciência" };

        void OnGUI()
        {
            if (!open)
            {
                if (Instance == this && !GalleryBusy()) GUI.Label(new Rect(10, Screen.height - 42, 400, 20), "H: Hangar");
                return;
            }
            Styles();
            rects.Clear();
            float s = Mathf.Max(0.8f, Screen.height / 800f);
            GUI.matrix = Matrix4x4.Scale(new Vector3(s, s, 1));
            float W = Screen.width / s, H = Screen.height / s;

            // painel esquerdo: peças
            var left = new Rect(8, 8, 270, H - 16);
            Panel(left, "Peças", () =>
            {
                GUILayout.BeginHorizontal();
                for (int i = 0; i < CatNames.Length; i++)
                    if (GUILayout.Toggle(category == (PartCategory)i, CatNames[i], GUI.skin.button)) category = (PartCategory)i;
                GUILayout.EndHorizontal();
                GUILayout.BeginHorizontal();
                GUILayout.Label("Laterais em simetria:", small);
                foreach (int n in new[] { 1, 2, 3, 4, 6 })
                    if (GUILayout.Toggle(sideCount == n, n.ToString(), GUI.skin.button, GUILayout.Width(28))) sideCount = n;
                GUILayout.EndHorizontal();
                unlockAll = GUILayout.Toggle(unlockAll, " Liberar todas as tecnologias (teste)");
                palScroll = GUILayout.BeginScrollView(palScroll);
                foreach (var p in GameCatalog.Parts)
                {
                    if (p.IsHidden || p.Category != category) continue;
                    bool ok = Available(p);
                    string label = $"{p.Name}\n   {p.Mass + p.Fuel:0} kg · ${p.Cost * CountryPrice():0}" + (p.IsSide ? " · lateral" : "") + (ok ? "" : $" · 🔒 {TechName(p.TechId)}");
                    if (GUILayout.Button(label, ok ? btn : lockBtn, GUILayout.Height(40)) && ok) AddPart(p);
                }
                GUILayout.EndScrollView();
            });

            // painel direito: pilha e estatísticas
            var right = new Rect(W - 328, 8, 320, H - 16);
            Panel(right, "Foguete", () =>
            {
                GUILayout.BeginHorizontal();
                GUILayout.Label("Nome:", small, GUILayout.Width(44));
                designName = GUILayout.TextField(designName, 40);
                GUILayout.EndHorizontal();
                GUILayout.BeginHorizontal();
                GUILayout.Label("País:", small, GUILayout.Width(44));
                foreach (var c in GameCatalog.Countries)
                    if (GUILayout.Toggle(country == c.Id, c.Id.ToUpper(), GUI.skin.button)) { if (country != c.Id) { country = c.Id; Changed(); } }
                GUILayout.EndHorizontal();

                GUILayout.Label("Pilha (topo → base)", hdr);
                stackScroll = GUILayout.BeginScrollView(stackScroll, GUILayout.Height(Mathf.Max(120, H * 0.30f)));
                for (int i = 0; i < stack.Count; i++)
                {
                    var p = GameCatalog.Part(stack[i]);
                    GUILayout.BeginHorizontal();
                    if (GUILayout.Button((selected == i ? "▶ " : "   ") + p.Name, selected == i ? selBtn : btn)) { selected = i; selectedSide = -1; }
                    if (GUILayout.Button("▲", GUILayout.Width(26))) MoveStack(i, -1);
                    if (GUILayout.Button("▼", GUILayout.Width(26))) MoveStack(i, 1);
                    if (GUILayout.Button("✕", GUILayout.Width(26))) { RemoveStack(i); GUILayout.EndHorizontal(); break; }
                    GUILayout.EndHorizontal();
                }
                GUILayout.EndScrollView();

                GUILayout.Label("Laterais", hdr);
                for (int i = 0; i < sides.Count; i++)
                {
                    var sg = sides[i];
                    var p = GameCatalog.Part(sg.Id);
                    GUILayout.BeginHorizontal();
                    if (GUILayout.Button($"{(selectedSide == i ? "▶ " : "   ")}{p.Name} ×{sg.Count} @ {sg.At + 1}", selectedSide == i ? selBtn : btn)) selectedSide = i;
                    if (GUILayout.Button("+", GUILayout.Width(24))) { sg.Count = Mathf.Min(8, sg.Count + 1); Changed(); }
                    if (GUILayout.Button("−", GUILayout.Width(24))) { sg.Count = Mathf.Max(1, sg.Count - 1); Changed(); }
                    if (GUILayout.Button("↻", GUILayout.Width(24))) { sg.Rotation += Mathf.PI / 8f; Changed(); }
                    if (GUILayout.Button("✕", GUILayout.Width(24))) { sides.RemoveAt(i); selectedSide = -1; Changed(); GUILayout.EndHorizontal(); break; }
                    GUILayout.EndHorizontal();
                }

                GUILayout.Space(6);
                DrawStats();
            });

            // barra inferior: ações
            var bar = new Rect(286, H - 70, W - 286 - 336, 62);
            Panel(bar, null, () =>
            {
                GUILayout.BeginHorizontal();
                if (GUILayout.Button("Foguetes prontos", GUILayout.Height(24)))
                {
                    pendingPresetState = !showPresets;
                    presetStatePending = true;
                }
                if (GUILayout.Button("Limpar", GUILayout.Height(24))) { stack.Clear(); sides.Clear(); selected = -1; Changed(); }
                if (GUILayout.Button("Girar: " + (autoSpin > 0 ? "auto" : "manual"), GUILayout.Height(24))) autoSpin = autoSpin > 0 ? 0 : 8f;
                for (int i = 0; i < Slots; i++)
                {
                    if (GUILayout.Button("S" + (i + 1), GUILayout.Width(34), GUILayout.Height(24))) { if (Event.current.shift) Load(i); else Save(i); }
                }
                GUILayout.Label("(Shift+S = carregar)", small, GUILayout.Width(120));
                GUI.enabled = stats != null && stats.HasCommand && stats.HasEngine;
                if (GUILayout.Button("Confirmar / Lançar", GUILayout.Height(24), GUILayout.Width(150))) ConfirmLaunch();
                GUI.enabled = true;
                GUILayout.EndHorizontal();
                GUILayout.Label(status, small);
            });

            if (showPresets)
            {
                var pr = new Rect(286, H - 70 - 232, 380, 224);
                Panel(pr, "Foguetes prontos", () =>
                {
                    presetScroll = GUILayout.BeginScrollView(presetScroll);
                    foreach (var d in GameCatalog.Presets)
                        if (GUILayout.Button(d.Name + "\n   " + d.Note, btn, GUILayout.Height(40))) { LoadDesign(d); pendingPresetState = false; presetStatePending = true; }
                    GUILayout.EndScrollView();
                });
            }
            GUI.matrix = Matrix4x4.identity;
        }

        static string TechName(string id)
        {
            foreach (var t in GameCatalog.Techs) if (t.Id == id) return t.Name;
            return id;
        }

        static string Describe(PartDef p)
        {
            string s = $"Massa seca {p.Mass:0} kg";
            if (p.Fuel > 0) s += $", propelente {p.Fuel:0} kg";
            if (p.Thrust > 0) s += $", empuxo {p.Thrust / 1000f:0} kN, Isp {p.IspAtmosphere:0}/{p.IspVacuum:0} s";
            if (p.Crew > 0) s += $", tripulação {p.Crew}";
            if (!string.IsNullOrEmpty(p.Description)) s += "\n" + p.Description;
            return s;
        }

        void Panel(Rect r, string title, Action content)
        {
            rects.Add(r);
            GUI.Box(r, "");
            GUILayout.BeginArea(new Rect(r.x + 8, r.y + 6, r.width - 16, r.height - 12));
            if (title != null) GUILayout.Label(title, hdr);
            content();
            GUILayout.EndArea();
        }

        void DrawStats()
        {
            GUILayout.Label("Estatísticas", hdr);
            if (stats == null || stack.Count == 0) { GUILayout.Label("Escolha peças à esquerda.", small); return; }
            GUILayout.Label(
                $"Massa seca: {stats.DryMass:0} kg   Total: {stats.WetMass:0} kg\n" +
                $"Propelente: {stats.FuelTotal:0} kg   Peças: {stats.PartCount}\n" +
                $"Empuxo (vácuo): {stats.ThrustVac / 1000f:0} kN   TWR: {stats.TWR:0.00}\n" +
                $"Δv total (vácuo): {stats.DeltaV:0} m/s\n" +
                $"Tripulação: {stats.Crew}   Custo: ${stats.Cost:0}", small);
            foreach (var st in stats.Stages)
                GUILayout.Label($"  Estágio {st.Number}: Δv {st.DeltaV:0} m/s · {st.Thrust / 1000f:0} kN · Isp {st.IspVac:0}", small);
            var warn = new GUIStyle(small) { normal = { textColor = new Color(1f, .5f, .4f) } };
            foreach (var w in stats.Warnings) GUILayout.Label("⚠ " + w, warn);
        }

        static bool GalleryBusy() => false;
    

void ConfirmLaunch()
        {
            try
            {
                country = MacacosNoEspaco.Menu.GameState.CountryId;
                stats = DesignStats.Compute(MakeDesign(), CountryPrice());
                if (!MacacosNoEspaco.Menu.GameState.Spend(stats.Cost)) { status = "Dinheiro insuficiente: custo $" + stats.Cost.ToString("N0"); return; }
                DesignConfirmed?.Invoke(MakeDesign());
                status = "Projeto confirmado e lançamento iniciado.";
                Toggle();
            }
            catch (Exception exception)
            {
                status = "Falha ao iniciar lançamento: " + exception.Message;
                Debug.LogException(exception);
            }
        }
}
}
