using System;
using UnityEngine;

namespace MacacosNoEspaco.Orbit
{
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public sealed class OrbitFlightHud : MonoBehaviour
    {
        OrbitalCoreController core;
        OrbitVessel vessel;
        
        bool flightView;
        public static event Action<bool> FlightViewChanged;
        public static bool IsInFlightView { get; private set; }
bool sas;
        double heldPitch;
        GUIStyle panel, label, value, title, button;
        static readonly Color panelColor = new Color(0.025f, 0.045f, 0.09f, 0.88f);

        public void Bind(OrbitalCoreController owner) { core = owner; }
public void SetVessel(OrbitVessel active)
        {
            vessel = active;
            heldPitch = active == null ? 0 : active.PitchRadians;
            if (active != null) SetFlightMode(true);
        }

        void SetFlightMode(bool visible)
        {
            flightView = visible;
            IsInFlightView = visible;
            if (core != null) core.SetFlightView(visible);
            FlightViewChanged?.Invoke(visible);
        }

void Update()
        {
            if (core == null || vessel == null || core.Simulation == null) return;
            if (Input.GetKeyDown(KeyCode.Escape)) SetFlightMode(false);
            if (Input.GetKeyDown(KeyCode.V)) SetFlightMode(!flightView);
            if (!flightView) return;
            if (Input.GetKeyDown(KeyCode.Space)) vessel.AdvanceStage();
            if (Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift))
                vessel.Throttle = Math.Min(1, vessel.Throttle + Time.deltaTime * 0.6);
            if (Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.RightControl))
                vessel.Throttle = Math.Max(0, vessel.Throttle - Time.deltaTime * 0.6);
            if (Input.GetKeyDown(KeyCode.T)) { sas = !sas; heldPitch = vessel.PitchRadians; }
            double turn = (Input.GetKey(KeyCode.D) ? 1 : 0) - (Input.GetKey(KeyCode.A) ? 1 : 0);
            if (sas)
                heldPitch = Math.Max(-Math.PI, Math.Min(Math.PI, heldPitch + turn * Time.deltaTime * 0.45));
            else
                vessel.PitchRadians = Math.Max(-Math.PI, Math.Min(Math.PI, vessel.PitchRadians + turn * Time.deltaTime * 0.45));
            if (sas) vessel.PitchRadians = heldPitch;
            if (Input.GetKeyDown(KeyCode.UpArrow) || Input.GetKeyDown(KeyCode.Equals) || Input.GetKeyDown(KeyCode.KeypadPlus))
                core.timeScale = Math.Min(100, core.timeScale * 2);
            if (Input.GetKeyDown(KeyCode.DownArrow) || Input.GetKeyDown(KeyCode.Minus) || Input.GetKeyDown(KeyCode.KeypadMinus))
                core.timeScale = Math.Max(0, core.timeScale / 2);
            if (Input.GetKeyDown(KeyCode.Backspace)) core.timeScale = 1;
        }

        void OnGUI()
        {
            if (vessel == null || core == null || core.Simulation == null) return;
            EnsureStyles();
            OrbitBody body = core.FindBody(vessel.ReferenceBodyId);
            if (body == null) return;
            double altitude = Math.Max(0, vessel.PositionMeters.Magnitude - body.RadiusKm * 1000.0);
            double speed = vessel.VelocityMetersPerSecond.Magnitude;
            float w = Screen.width, h = Screen.height;
            GUI.color = Color.white;
            GUI.Box(new Rect(12, 12, 220, 104), GUIContent.none, panel);
            GUI.Label(new Rect(24, 19, 196, 18), "ALTITUDE · " + body.Name.ToUpperInvariant(), label);
            GUI.Label(new Rect(24, 38, 196, 34), FormatDistance(altitude), value);
            GUI.Label(new Rect(24, 75, 196, 24), "Superfície  " + speed.ToString("0.0") + " m/s", label);

            GUI.Box(new Rect(12, h - 146, 190, 130), GUIContent.none, panel);
            GUI.Label(new Rect(24, h - 138, 168, 22), "CONTROLE DE VOO", title);
            GUI.Label(new Rect(24, h - 112, 168, 20), "SHIFT / CTRL  · potência", label);
            GUI.Label(new Rect(24, h - 91, 168, 20), "A / D  · inclinação", label);
            GUI.Label(new Rect(24, h - 70, 168, 20), "T  · SAS " + (sas ? "estável" : "desligado"), label);
            GUI.Label(new Rect(24, h - 49, 168, 20), "ESPAÇO · armar / separar " + (vessel.EngineActive ? "armado" : "cortado"), label);

            float navW = 250, navX = (w - navW) * 0.5f, navY = h - 194;
            GUI.Box(new Rect(navX, navY, navW, 178), GUIContent.none, panel);
            GUI.Label(new Rect(navX + 12, navY + 8, navW - 24, 22), "SUPERFÍCIE  " + speed.ToString("0.0") + " m/s", title);
            Rect ball = new Rect(navX + 75, navY + 38, 100, 100);
            GUI.Box(ball, GUIContent.none, GUI.skin.box);
            GUI.Label(new Rect(ball.x + 8, ball.y + 14, 84, 25), "▲", value);
            GUI.Label(new Rect(navX + 10, navY + 143, navW - 20, 22), "ARF " + (vessel.PitchRadians * Mathf.Rad2Deg).ToString("0") + "°  ·  " + (sas ? "SAS" : "MANUAL"), label);

            float rightX = w - 236;
            GUI.Box(new Rect(rightX, 12, 224, 156), GUIContent.none, panel);
            GUI.Label(new Rect(rightX + 12, 20, 200, 22), "ESTÁGIO 1", title);
            GUI.Label(new Rect(rightX + 12, 46, 200, 22), "Combustível  " + vessel.FuelKg.ToString("N0") + " kg", label);
            Rect bar = new Rect(rightX + 12, 73, 200, 13);
            GUI.Box(bar, GUIContent.none, GUI.skin.box);
            float fraction = vessel.InitialFuelKg > 0 ? (float)(vessel.FuelKg / vessel.InitialFuelKg) : 0;
            GUI.color = new Color(0.22f, 0.88f, 0.58f);
            GUI.DrawTexture(new Rect(bar.x + 2, bar.y + 2, (bar.width - 4) * Mathf.Clamp01(fraction), bar.height - 4), Texture2D.whiteTexture);
            GUI.color = Color.white;
            GUI.Label(new Rect(rightX + 12, 94, 200, 20), "Aceleração  " + (vessel.Throttle * vessel.ThrustNewtons / Math.Max(vessel.MassKg, 1)).ToString("0.00") + " m/s²", label);
            GUI.Label(new Rect(rightX + 12, 116, 200, 20), "ΔV aprox.  " + vessel.RemainingDeltaV.ToString("N0") + " m/s", label);
            GUI.Label(new Rect(rightX + 12, 138, 200, 20), "TEMPO  " + core.timeScale.ToString("0.##") + "x", label);

            GUI.Box(new Rect(rightX, h - 90, 224, 74), GUIContent.none, panel);
            GUI.Label(new Rect(rightX + 12, h - 83, 200, 20), "POTÊNCIA  " + (vessel.Throttle * 100).ToString("0") + "%", title);
            float throttleY = h - 53;
            if (GUI.Button(new Rect(rightX + 10, throttleY, 48, 30), "−")) vessel.Throttle = Math.Max(0, vessel.Throttle - .1);
            GUI.Box(new Rect(rightX + 66, throttleY + 9, 92, 12), GUIContent.none, GUI.skin.box);
            GUI.color = new Color(1f, .58f, .13f);
            GUI.DrawTexture(new Rect(rightX + 68, throttleY + 11, 88 * Mathf.Clamp01((float)vessel.Throttle), 8), Texture2D.whiteTexture);
            if (GUI.Button(new Rect(Screen.width - 174, Screen.height - 120, 162, 32), "V · CENTRO ESPACIAL")) SetFlightMode(false);
            
GUI.color = Color.white;
            if (GUI.Button(new Rect(rightX + 166, throttleY, 48, 30), "+")) vessel.Throttle = Math.Min(1, vessel.Throttle + .1);

            GUI.Box(new Rect(12, 126, 220, 48), GUIContent.none, panel);
            GUI.Label(new Rect(24, 136, 196, 25), "Sinal · direto     TWR " + CurrentTwr(body).ToString("0.00"), label);
        }

double CurrentTwr(OrbitBody body)
        {
            double gravity = body.GravitationalParameter / Math.Max(vessel.PositionMeters.SqrMagnitude, 1);
            return gravity > 0 ? vessel.Throttle * vessel.ThrustNewtons / Math.Max(vessel.MassKg * gravity, 1e-6) : 0;
        }

        static string FormatDistance(double meters) => meters >= 10000 ? (meters / 1000).ToString("N1") + " km" : meters.ToString("N0") + " m";
        void EnsureStyles()
        {
            if (panel != null) return;
            panel = new GUIStyle(GUI.skin.box) { normal = { background = MakeTexture(panelColor) } };
            label = new GUIStyle(GUI.skin.label) { fontSize = 12, normal = { textColor = new Color(.82f, .88f, 1f) } };
            value = new GUIStyle(GUI.skin.label) { fontSize = 23, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter, normal = { textColor = new Color(1f, .62f, .18f) } };
            title = new GUIStyle(label) { fontStyle = FontStyle.Bold, normal = { textColor = new Color(.35f, 1f, .67f) } };
            button = new GUIStyle(GUI.skin.button);
        }
        static Texture2D MakeTexture(Color color)
        {
            var texture = new Texture2D(1, 1);
            texture.hideFlags = HideFlags.HideAndDontSave;
            texture.SetPixel(0, 0, color);
            texture.Apply();
            return texture;
        }
    

void OnDestroy()
        {
            if (flightView)
            {
                flightView = false;
                IsInFlightView = false;
                FlightViewChanged?.Invoke(false);
            }
        }
}
}