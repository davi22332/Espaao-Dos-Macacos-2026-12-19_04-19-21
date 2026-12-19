using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Events;
using UnityEngine.SceneManagement;

/// <summary>Menu principal: Novo jogo, Continuar, Multiplayer (placeholder), Configurações e Créditos.</summary>
public class Fase1MenuController : MonoBehaviour
{
    public string newGameScene = "Fase2";
    public string continueScene = "SpaceCenter";
    public const string SaveKey = "MacacosSave";

    public Button newGameButton, continueButton, multiplayerButton, settingsButton, creditsButton;
    public Button settingsBack, creditsBack;
    public GameObject settingsPanel, creditsPanel;
    public Slider volumeSlider;
    public Toggle fullscreenToggle;
    public Text toast;

    float toastTimer;

    void Awake()
    {
        Time.timeScale = 1f;
        Hook(newGameButton, NewGame);
        Hook(continueButton, Continue);
        Hook(multiplayerButton, Multiplayer);
        Hook(settingsButton, OpenSettings);
        Hook(creditsButton, OpenCredits);
        Hook(settingsBack, CloseAll);
        Hook(creditsBack, CloseAll);
        CloseAll();

        float v = PlayerPrefs.GetFloat("Volume", 1f);
        AudioListener.volume = v;
        if (volumeSlider != null) { volumeSlider.value = v; volumeSlider.onValueChanged.AddListener(OnVolume); }
        if (fullscreenToggle != null) { fullscreenToggle.isOn = Screen.fullScreen; fullscreenToggle.onValueChanged.AddListener(OnFullscreen); }
        if (toast != null) SetToastAlpha(0f);

        if (continueButton != null && !PlayerPrefs.HasKey(SaveKey))
        {
            Fase1ButtonGlow g = continueButton.GetComponent<Fase1ButtonGlow>();
            if (g != null) g.SetDimmed(true);
        }
        if (multiplayerButton != null)
        {
            Fase1ButtonGlow m = multiplayerButton.GetComponent<Fase1ButtonGlow>();
            if (m != null) m.SetDimmed(true);
        }
    }

    static void Hook(Button b, UnityAction a) { if (b != null) b.onClick.AddListener(a); }

    void NewGame() { Load(newGameScene); }

    void Continue()
    {
        if (!PlayerPrefs.HasKey(SaveKey)) { Toast("Nenhum jogo salvo."); return; }
        Load(continueScene);
    }

    void Multiplayer() { Toast("Multiplayer em breve (Fase 7)."); }

    void OpenSettings() { CloseAll(); settingsPanel.SetActive(true); }

    void OpenCredits() { CloseAll(); creditsPanel.SetActive(true); }

    void CloseAll()
    {
        if (settingsPanel != null) settingsPanel.SetActive(false);
        if (creditsPanel != null) creditsPanel.SetActive(false);
    }

    void OnVolume(float v)
    {
        AudioListener.volume = v;
        PlayerPrefs.SetFloat("Volume", v);
    }

    void OnFullscreen(bool on) { Screen.fullScreen = on; }

    void Load(string sceneName)
    {
        if (Application.CanStreamedLevelBeLoaded(sceneName)) SceneManager.LoadScene(sceneName);
        else Toast("Cena '" + sceneName + "' não está nas Build Settings.");
    }

    void Toast(string msg)
    {
        if (toast == null) { Debug.Log(msg); return; }
        toast.text = msg;
        toastTimer = 2.5f;
        SetToastAlpha(1f);
    }

    void SetToastAlpha(float a)
    {
        Color c = toast.color;
        c.a = a;
        toast.color = c;
    }

    void Update()
    {
        if (toast != null && toastTimer > 0f)
        {
            toastTimer -= Time.unscaledDeltaTime;
            SetToastAlpha(Mathf.Clamp01(toastTimer / 0.6f));
        }
    }
}
