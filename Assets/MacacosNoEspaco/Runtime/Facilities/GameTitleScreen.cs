using UnityEngine;

namespace MacacosNoEspaco.Facilities
{
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public sealed class GameTitleScreen : MonoBehaviour
    {
        static GameTitleScreen instance;
        bool visible = true;bool dismissPending;

        GUIStyle logoStyle, subtitleStyle, buttonStyle;

        public static bool IsVisible => MacacosNoEspaco.Menu.MainMenu.Active;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            return; // substituída por Menu/MainMenu
            var go = new GameObject("Tela de Título");
            DontDestroyOnLoad(go);
            instance = go.AddComponent<GameTitleScreen>();
        }

        void Awake()
        {
            if (instance != null && instance != this) { Destroy(gameObject); return; }
            instance = this;
        }

        void Update()
        {
            if (dismissPending)
            {
                visible = false;
                dismissPending = false;
            }
        }

        
void OnGUI()
        {
            if (!visible) return;
            int oldDepth = GUI.depth;
            Color oldColor = GUI.color;
            GUI.depth = -10000;
            GUI.color = new Color(0.015f, 0.025f, 0.06f, 0.94f);
            GUI.Box(new Rect(0, 0, Screen.width, Screen.height), GUIContent.none);
            GUI.color = oldColor;
            EnsureStyles();

            float width = Mathf.Min(620f, Screen.width - 40f);
            float height = 330f;
            Rect panel = new Rect((Screen.width - width) * 0.5f, (Screen.height - height) * 0.5f, width, height);
            GUILayout.BeginArea(panel);
            GUILayout.FlexibleSpace();
            GUILayout.Label("MACACOS", logoStyle);
            GUILayout.Label("NO ESPAÇO", subtitleStyle);
            GUILayout.Space(18);
            GUILayout.Label("Construa foguetes, leve seus macacos ao espaço e amplie o centro espacial.", subtitleStyle);
            GUILayout.Space(24);
            if (GUILayout.Button("INICIAR", buttonStyle, GUILayout.Height(52))) dismissPending = true;
            GUILayout.Space(8);
            if (Application.isEditor)
                GUILayout.Label("Prévia de desenvolvimento", subtitleStyle);
            else if (GUILayout.Button("SAIR", buttonStyle, GUILayout.Height(38)))
                Application.Quit();
            GUILayout.FlexibleSpace();
            GUILayout.EndArea();
            GUI.depth = oldDepth;
        }

        void EnsureStyles()
        {
            if (logoStyle != null) return;
            logoStyle = new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleCenter,
                fontSize = Mathf.Clamp(Screen.height / 12, 42, 92),
                fontStyle = FontStyle.Bold,
                normal = { textColor = new Color(1f, 0.76f, 0.23f) }
            };
            subtitleStyle = new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleCenter,
                wordWrap = true,
                fontSize = 17,
                normal = { textColor = new Color(0.84f, 0.9f, 1f) }
            };
            buttonStyle = new GUIStyle(GUI.skin.button)
            {
                alignment = TextAnchor.MiddleCenter,
                fontSize = 21,
                fontStyle = FontStyle.Bold
            };
        }
    }
}