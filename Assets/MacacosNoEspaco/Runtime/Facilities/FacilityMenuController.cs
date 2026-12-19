using System;
using System.Collections.Generic;
using UnityEngine;
using MacacosNoEspaco.Data;
using MacacosNoEspaco.Hangar;
using MacacosNoEspaco.Orbit;

namespace MacacosNoEspaco.Facilities
{
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public sealed class FacilityMenuController : MonoBehaviour
    {
        static FacilityMenuController instance;
        string activePanel;string pendingPanel;
        bool closePending;
        bool pendingHangarOpen;
        public static bool IsOpen => instance != null && (!string.IsNullOrEmpty(instance.activePanel) || instance.pendingPanel != null);

        string status = "";
        int selectedPreset = 2;
        Vector2 scroll;
        Rect windowRect;
        GUIStyle heading, muted, button;

        static readonly string[] FacilityNames = { "Controle de Missão", "Pesquisa", "Astronautas", "Rastreamento" };

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (instance != null) return;
            var go = new GameObject("Serviços do Centro Espacial");
            DontDestroyOnLoad(go);
            instance = go.AddComponent<FacilityMenuController>();
        }

        void Awake()
        {
            if (instance != null && instance != this) { Destroy(gameObject); return; }
            instance = this;
        }

public static void Open(string facilityId)
        {
            if (instance == null) return;
            if (string.Equals(facilityId, "hangar", StringComparison.OrdinalIgnoreCase))
            {
                instance.pendingPanel = null;
                instance.closePending = true;
                instance.pendingHangarOpen = true;
                return;
            }
            instance.pendingHangarOpen = false;
            instance.pendingPanel = facilityId;
            instance.closePending = true;
            instance.status = "";
        }

public static void Close()
        {
            if (instance == null) return;
            instance.pendingPanel = null;
            instance.pendingHangarOpen = false;
            instance.closePending = true;
        }

void Update()
        {
            if (closePending)
            {
                activePanel = null;
                closePending = false;
            }
            if (pendingPanel != null)
            {
                activePanel = pendingPanel;
                pendingPanel = null;
                windowRect = new Rect(Mathf.Max(20, (Screen.width - 720) * 0.5f), Mathf.Max(20, (Screen.height - 600) * 0.5f), 720, 600);
            }
            if (pendingHangarOpen)
            {
                pendingHangarOpen = false;
                HangarController.Open();
            }
            if (!string.IsNullOrEmpty(activePanel) && Input.GetKeyDown(KeyCode.Escape)) Close();
        }

void OnGUI()
        {
            if (string.IsNullOrEmpty(activePanel) || HangarController.IsOpen) return;
            EnsureStyles();
            int oldDepth = GUI.depth;
            GUI.depth = -500;
            GUI.Box(new Rect(0, 0, Screen.width, Screen.height), GUIContent.none);
            windowRect = GUI.Window(15402, windowRect, DrawWindow, "");
            GUI.depth = oldDepth;
        }

        void DrawWindow(int id)
        {
            GUILayout.BeginVertical();
            GUILayout.BeginHorizontal();
            GUILayout.Label(PanelTitle(), heading, GUILayout.ExpandWidth(true));
            if (GUILayout.Button("X", GUILayout.Width(36), GUILayout.Height(30))) Close();
            GUILayout.EndHorizontal();
            GUILayout.Space(8);

            switch (activePanel)
            {
                case "mission": DrawMissionControl(); break;
                case "research": DrawResearch(); break;
                case "astronauts": DrawAstronauts(); break;
                case "tracking": DrawTracking(); break;
                default: GUILayout.Label("Instalação ainda sem serviço associado.", muted); break;
            }

            if (!string.IsNullOrEmpty(status))
                GUILayout.Label(status, muted, GUILayout.MinHeight(28));
            GUILayout.FlexibleSpace();
            GUILayout.BeginHorizontal();
            GUILayout.Label("Esc fecha esta tela", muted);
            GUILayout.FlexibleSpace();
            if (GUILayout.Button("FECHAR", button, GUILayout.Width(120), GUILayout.Height(34))) Close();
            GUILayout.EndHorizontal();
            GUILayout.EndVertical();
            GUI.DragWindow(new Rect(0, 0, 600, 46));
        }

        string PanelTitle()
        {
            switch (activePanel)
            {
                case "mission": return "CONTROLE DE MISSÃO";
                case "research": return "CENTRO DE PESQUISA";
                case "astronauts": return "CORPO DE ASTRONAUTAS";
                case "tracking": return "CENTRO DE RASTREAMENTO";
                default: return "CENTRO ESPACIAL";
            }
        }

void DrawMissionControl()
        {
            GUILayout.Label("Escolha um projeto pronto para lançar ou abra o hangar para montar outro.", muted);
            GUILayout.BeginHorizontal();
            GUILayout.BeginVertical(GUILayout.Width(325));
            scroll = GUILayout.BeginScrollView(scroll, GUILayout.Height(365));
            RocketDesign[] presets = GameCatalog.Presets;
            for (int i = 0; i < presets.Length; i++)
            {
                string label = (i == selectedPreset ? "▶ " : "") + presets[i].Name;
                if (GUILayout.Button(label, i == selectedPreset ? button : GUI.skin.button, GUILayout.Height(42)))
                    selectedPreset = i;
            }
            GUILayout.EndScrollView();
            GUILayout.EndVertical();

            GUILayout.BeginVertical();
            if (presets.Length > 0)
            {
                RocketDesign design = presets[Mathf.Clamp(selectedPreset, 0, presets.Length - 1)];
                DesignStats stats = DesignStats.Compute(design);
                GUILayout.Label(design.Name, heading);
                GUILayout.Label(design.Note, muted);
                GUILayout.Space(12);
                GUILayout.Label($"Peças: {stats.PartCount}");
                GUILayout.Label($"Massa: {stats.WetMass:N0} kg");
                GUILayout.Label($"Empuxo: {stats.ThrustVac:N0} N");
                GUILayout.Label($"TWR no solo: {stats.TWR:0.00}");
                GUILayout.Label($"Δv estimado: {stats.DeltaV:N0} m/s");
                if (stats.Warnings.Count > 0)
                    foreach (string warning in stats.Warnings) GUILayout.Label("• " + warning, muted);
                GUILayout.Space(16);
                if (GUILayout.Button("LANÇAR ESTE FOGUETE", button, GUILayout.Height(46)))
                    LaunchPreset(design, stats);
                if (GUILayout.Button("ABRIR HANGAR", GUILayout.Height(38)))
                    Open("hangar");
            }
            GUILayout.EndVertical();
            GUILayout.EndHorizontal();

            OrbitalCoreController core = FindCore();
            if (core != null)
                GUILayout.Label($"Voos nesta sessão: {core.Simulation.Vessels.Count}", muted);
        }

        void LaunchPreset(RocketDesign design, DesignStats stats)
        {
            if (!stats.HasCommand || !stats.HasEngine || stats.WetMass <= 0)
            {
                status = "O projeto precisa de comando, motor e massa positiva.";
                return;
            }
            OrbitalCoreController core = FindCore();
            if (core == null) { status = "O núcleo orbital ainda não está ativo."; return; }
            try
            {
                OrbitVessel vessel = core.Launch(design);
                status = "Lançamento iniciado: " + vessel.Name;
            }
            catch (Exception e) { status = "Falha no lançamento: " + e.Message; }
        }

        void DrawResearch()
        {
            GUILayout.Label($"Ciência disponível: {CareerProgression.Science} pontos", heading);
            GUILayout.Label("Desbloqueios liberam as peças correspondentes no hangar.", muted);
            GUILayout.Space(8);
            scroll = GUILayout.BeginScrollView(scroll, GUILayout.Height(440));
            foreach (TechDef tech in GameCatalog.Techs)
            {
                GUILayout.BeginVertical(GUI.skin.box);
                GUILayout.BeginHorizontal();
                GUILayout.Label(tech.Name, heading, GUILayout.ExpandWidth(true));
                if (CareerProgression.IsTechUnlocked(tech.Id))
                    GUILayout.Label("DESBLOQUEADA", muted, GUILayout.Width(145));
                else if (GUILayout.Button($"PESQUISAR · {tech.Cost} P", button, GUILayout.Width(190), GUILayout.Height(32)))
                    status = CareerProgression.TryUnlock(tech) ? tech.Name + " desbloqueada." : "Pontos de ciência insuficientes.";
                GUILayout.EndHorizontal();
                GUILayout.Label(tech.Description, muted);
                GUILayout.EndVertical();
                GUILayout.Space(5);
            }
            GUILayout.EndScrollView();
        }

        void DrawAstronauts()
        {
            IReadOnlyList<AstronautRecord> crew = CareerProgression.Crew;
            GUILayout.Label("Selecione a tripulação para os próximos voos. A capacidade depende das cápsulas do foguete.", muted);
            scroll = GUILayout.BeginScrollView(scroll, GUILayout.Height(440));
            foreach (AstronautRecord member in crew)
            {
                GUILayout.BeginHorizontal(GUI.skin.box);
                GUILayout.Label(member.Name, heading, GUILayout.Width(230));
                GUILayout.Label(member.Role, muted, GUILayout.Width(150));
                bool selected = GUILayout.Toggle(member.Selected, "Tripulação selecionada");
                if (selected != member.Selected) CareerProgression.SetCrewSelected(member.Name, selected);
                GUILayout.EndHorizontal();
            }
            GUILayout.EndScrollView();
            GUILayout.Label("O núcleo coloca no foguete apenas os nomes selecionados, até o limite de assentos.", muted);
        }

        void DrawTracking()
        {
            OrbitalCoreController core = FindCore();
            if (core == null || core.Simulation == null)
            {
                GUILayout.Label("A simulação orbital ainda não está ativa.", muted);
                return;
            }
            GUILayout.Label($"Tempo de voo simulado: {core.Simulation.TimeSeconds:N1} s", heading);
            GUILayout.BeginHorizontal();
            GUILayout.Label("Escala de tempo", GUILayout.Width(140));
            core.timeScale = GUILayout.HorizontalSlider((float)core.timeScale, 0f, 100f, GUILayout.Width(260));
            GUILayout.Label($"{core.timeScale:0.0}×", GUILayout.Width(70));
            GUILayout.EndHorizontal();

            GUILayout.Label("Naves", heading);
            if (core.Simulation.Vessels.Count == 0)
                GUILayout.Label("Nenhuma nave lançada nesta sessão.", muted);
            else
                for (int i = 0; i < core.Simulation.Vessels.Count; i++)
                {
                    OrbitVessel vessel = core.Simulation.Vessels[i];
                    OrbitBody body = core.FindBody(vessel.ReferenceBodyId);
                    double altitude = body == null ? 0 : vessel.PositionMeters.Magnitude - body.RadiusKm * 1000.0;
                    GUILayout.BeginVertical(GUI.skin.box);
                    GUILayout.Label(vessel.Name ?? "Nave sem nome", heading);
                    GUILayout.Label($"Referência: {(body == null ? vessel.ReferenceBodyId : body.Name)} · Altitude: {altitude:N0} m");
                    GUILayout.Label($"Velocidade: {vessel.VelocityMetersPerSecond.Magnitude:N1} m/s · Combustível: {vessel.FuelKg:N1} kg");
                    GUILayout.Label($"Tripulação: {(vessel.CrewNames.Count == 0 ? "não tripulada" : string.Join(", ", vessel.CrewNames))}", muted);
                    GUILayout.EndVertical();
                }

            GUILayout.Label("Corpos orbitais", heading);
            scroll = GUILayout.BeginScrollView(scroll, GUILayout.Height(220));
            foreach (OrbitBody body in core.Simulation.Bodies)
                GUILayout.Label($"{body.Name} · raio {body.RadiusKm:N0} km · gravidade {body.SurfaceGravity:0.00} m/s²", muted);
            GUILayout.EndScrollView();
        }

static OrbitalCoreController FindCore()
        {
            return UnityEngine.Object.FindAnyObjectByType<OrbitalCoreController>();
        }

        void EnsureStyles()
        {
            if (heading != null) return;
            heading = new GUIStyle(GUI.skin.label)
            {
                fontSize = 18,
                fontStyle = FontStyle.Bold,
                normal = { textColor = new Color(1f, 0.8f, 0.35f) }
            };
            muted = new GUIStyle(GUI.skin.label)
            {
                wordWrap = true,
                normal = { textColor = new Color(0.82f, 0.88f, 0.95f) }
            };
            button = new GUIStyle(GUI.skin.button)
            {
                fontSize = 14,
                fontStyle = FontStyle.Bold
            };
        }
    }
}