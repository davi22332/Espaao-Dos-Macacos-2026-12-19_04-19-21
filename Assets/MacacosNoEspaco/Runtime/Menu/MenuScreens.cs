using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using static MacacosNoEspaco.Menu.UiKit;

namespace MacacosNoEspaco.Menu
{
    /// Menu principal (prefab MainMenu + MenuBackground), fluxo Novo jogo (país → nome/modo) e barra superior.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public sealed class MainMenu : MonoBehaviour
    {
        static MainMenu inst;
        public static bool Active { get { return inst != null && inst.menuRoot != null && inst.menuRoot.gameObject.activeSelf; } }

        static readonly string[] HomeNames = { "Novo jogo", "Continuar", "Multiplayer", "Configurações", "Créditos" };
        static readonly string[] ModeTitles = { "Carreira", "Ciência", "Livre" };
        static readonly string[] ModeBtns = { "Começar carreira", "Começar ciência", "Começar modo livre" };

        RectTransform canvasRt, menuRoot, home, countryScr, modeScr, modal;
        Text modalTitle, modalBody, volText, fsText;
        GameObject extras, bg3d;
        InputField nameField;
        Outline[] cardOutline;
        Button continueBtn;
        int sel, volume = 10;
        TopBar bar;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (inst != null) return;
            var go = new GameObject("Menu Principal");
            DontDestroyOnLoad(go);
            inst = go.AddComponent<MainMenu>();
        }

        void Awake()
        {
            if (inst != null && inst != this) { Destroy(gameObject); return; }
            inst = this;
            if (FindFirstObjectByType<EventSystem>() == null)
                new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule)).transform.SetParent(transform, false);

            var cgo = new GameObject("Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            cgo.transform.SetParent(transform, false);
            var canvas = cgo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 5000;
            var sc = cgo.GetComponent<CanvasScaler>();
            sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; sc.referenceResolution = new Vector2(1920, 1080); sc.matchWidthOrHeight = 0.5f;
            canvasRt = (RectTransform)cgo.transform;
            bar = new TopBar(canvasRt);

            var refs = Resources.Load<MenuPrefabRefs>("MenuPrefabRefs");
            RectTransform ui;
            if (refs != null && refs.mainMenu != null) { var g = Instantiate(refs.mainMenu, canvasRt, false); g.name = "MainMenu"; ui = (RectTransform)g.transform; }
            else ui = BuildUI(canvasRt);
            if (refs != null && refs.newGameCountry != null && ui.Find("País") == null) { var g = Instantiate(refs.newGameCountry, ui, false); g.name = "País"; }
            if (refs != null && refs.newGameProfile != null && ui.Find("Modo") == null) { var g = Instantiate(refs.newGameProfile, ui, false); g.name = "Modo"; }
            bg3d = (refs != null && refs.background != null) ? Instantiate(refs.background) : MenuBackground.Build();
            bg3d.name = "MenuBackground";
            Wire(ui);
            if (!GameSession.Started && UnityEngine.SceneManagement.SceneManager.GetActiveScene().name != "Menu" && Application.CanStreamedLevelBeLoaded("Menu"))
                UnityEngine.SceneManagement.SceneManager.LoadScene("Menu");
        }

        // ================= construção (usada em runtime e para gerar o prefab) =================
        public static RectTransform BuildUI(Transform parent)
        {
            var root = Stretch(Obj("MainMenu", parent));
            // --- Home ---
            var home = Stretch(Obj("Home", root));
            var t = Label(home, "MACACOS", 170, new Color(1f, 0.96f, 0.9f), TextAnchor.MiddleLeft, FontStyle.BoldAndItalic); t.name = "Logo";
            At(t.rectTransform, 0, 1, 110, -110, 1300, 210);
            for (int i = 0; i < 4; i++)
            {
                var gl = t.gameObject.AddComponent<Shadow>(); gl.effectColor = new Color(1f, 0.62f, 0.1f, 0.35f);
                gl.effectDistance = new Vector2(i < 2 ? 9 : -9, i % 2 == 0 ? 9 : -9);
            }
            var o = t.gameObject.AddComponent<Outline>(); o.effectColor = new Color(0.96f, 0.65f, 0.14f, 1f); o.effectDistance = new Vector2(4, -4);
            var s = Label(home, "N O    E S P A Ç O", 78, Orange, TextAnchor.MiddleLeft, FontStyle.BoldAndItalic); s.name = "Subtitulo";
            At(s.rectTransform, 0, 1, 100, -330, 1100, 100);
            var sg = s.gameObject.AddComponent<Shadow>(); sg.effectColor = new Color(1f, 0.6f, 0.1f, 0.4f); sg.effectDistance = new Vector2(0, -6);
            var line = Box(home, "Linha", Orange, false); At(line.rectTransform, 0, 1, 100, -445, 760, 4);
            for (int i = 0; i < HomeNames.Length; i++)
            {
                var b = Btn(home, HomeNames[i], null, 2, 42);
                At(b.GetComponent<RectTransform>(), 0, 1, 220, -490 - i * 88, 460, 74);
            }
            var f = Label(home, "Construa foguetes, lance macacos astronautas e explore o Sistema Solar.", 24, Muted); f.name = "Rodape";
            At(f.rectTransform, 0, 0, 110, 50, 620, 70);

            // --- País ---
            var cs = Stretch(Obj("País", root));
            var dim = Box(cs, "Fundo", new Color(0, 0, 0, 0.55f), false); Stretch(dim.rectTransform);
            var p = Box(cs, "Painel", Panel); At(p.rectTransform, .5f, .5f, 0, 0, 1060, 700);
            p.gameObject.AddComponent<Outline>().effectColor = Border;
            Header(p.rectTransform, "Novo jogo · Escolha seu país", 1060);
            for (int i = 0; i < GameSession.Countries.Length; i++)
            {
                var c = GameSession.Countries[i];
                var card = Btn(p.transform, "", null, 1, 20); card.name = "Cartão país " + i;
                var img = card.GetComponent<Image>();
                var cb = card.colors; cb.normalColor = Card; cb.highlightedColor = new Color(.14f, .2f, .36f); card.colors = cb;
                At(card.GetComponent<RectTransform>(), 0, 1, 28 + (i % 3) * 330, -112 - (i / 3) * 200, 316, 184);
                var ol = img.gameObject.AddComponent<Outline>(); ol.effectColor = Orange; ol.effectDistance = new Vector2(3, -3); ol.enabled = false;
                var fl = Obj("Bandeira", card.transform).gameObject.AddComponent<RawImage>(); fl.texture = Flag(i); fl.raycastTarget = false; At(fl.rectTransform, 0, 1, 18, -16, 78, 50);
                var n = Label(card.transform, c.Name, 30, Ink, TextAnchor.UpperLeft, FontStyle.Bold); At(n.rectTransform, 0, 1, 18, -76, 290, 40);
                var bo = Label(card.transform, c.Bonus, 22, Orange); At(bo.rectTransform, 0, 1, 18, -114, 290, 30);
                var d = Label(card.transform, c.Desc, 19, Muted); At(d.rectTransform, 0, 1, 18, -144, 290, 40);
            }
            var go = Btn(p.transform, "Continuar ›", null, 0, 26); At(go.GetComponent<RectTransform>(), 1, 0, -30, 28, 200, 62);

            // --- Nome e modo ---
            var ms = Stretch(Obj("Modo", root));
            var dim2 = Box(ms, "Fundo", new Color(0, 0, 0, 0.55f), false); Stretch(dim2.rectTransform);
            var mp = Box(ms, "Painel", Panel); At(mp.rectTransform, .5f, .5f, 0, 0, 1020, 680);
            mp.gameObject.AddComponent<Outline>().effectColor = Border;
            Header(mp.rectTransform, "Novo jogo · Nome e modo", 1020);
            var l = Label(mp.transform, "Seu nome:", 26, Muted, TextAnchor.MiddleLeft); At(l.rectTransform, 0, 1, 40, -114, 150, 56);
            var fi = Box(mp.transform, "Campo nome", new Color32(0x0A, 0x0E, 0x1A, 255)); At(fi.rectTransform, 0, 1, 196, -114, 430, 56);
            var fo = fi.gameObject.AddComponent<Outline>(); fo.effectColor = Orange; fo.effectDistance = new Vector2(1.5f, -1.5f);
            var inp = fi.gameObject.AddComponent<InputField>();
            var txt = Label(fi.transform, "", 26, Ink, TextAnchor.MiddleLeft); Stretch(txt.rectTransform); txt.rectTransform.offsetMin = new Vector2(16, 4); txt.rectTransform.offsetMax = new Vector2(-12, -4); txt.supportRichText = false;
            var ph = Label(fi.transform, "Ex.: Capitão Banana", 26, Muted, TextAnchor.MiddleLeft, FontStyle.Italic); ph.name = "Placeholder"; Stretch(ph.rectTransform); ph.rectTransform.offsetMin = new Vector2(16, 4);
            inp.textComponent = txt; inp.placeholder = ph; inp.targetGraphic = fi; inp.characterLimit = 20;
            var h = Label(mp.transform, "Escolha o modo de jogo", 32, Gold, TextAnchor.MiddleLeft, FontStyle.Bold); At(h.rectTransform, 0, 1, 40, -200, 700, 50);
            string[] dd = {
                "Comece com $25.000 e poucas peças. Dinheiro compra foguetes, ciência libera tecnologia. Missões dão adiantamento, recompensa e bônus.",
                "Dinheiro infinito. Você só precisa juntar ciência para liberar as peças.",
                "Tudo liberado e dinheiro infinito. Vá direto para qualquer planeta." };
            for (int i = 0; i < 3; i++)
            {
                var c = Box(mp.transform, "Cartão modo " + i, Card); At(c.rectTransform, 0, 1, 40 + i * 316, -262, 300, 380);
                var co = c.gameObject.AddComponent<Outline>(); co.effectColor = Border;
                var tt = Label(c.transform, ModeTitles[i], 38, Orange, TextAnchor.UpperLeft, FontStyle.Bold); At(tt.rectTransform, 0, 1, 22, -20, 260, 50);
                var d = Label(c.transform, dd[i], 23, Muted); At(d.rectTransform, 0, 1, 22, -78, 258, 200);
                var b = Btn(c.transform, ModeBtns[i], null, i == 0 ? 0 : 1, 22); At(b.GetComponent<RectTransform>(), 0, 0, 22, 24, 256, 60);
            }

            // --- Modal (Configurações, Créditos, Multiplayer) ---
            var md = Stretch(Obj("Modal", root));
            var dim3 = Box(md, "Fundo", new Color(0, 0, 0, 0.6f), false); Stretch(dim3.rectTransform);
            var mpn = Box(md, "Painel", Panel); At(mpn.rectTransform, .5f, .5f, 0, 0, 760, 460);
            mpn.gameObject.AddComponent<Outline>().effectColor = Border;
            var mt = Label(mpn.transform, "", 44, Gold, TextAnchor.UpperLeft, FontStyle.Bold); mt.name = "Titulo"; At(mt.rectTransform, 0, 1, 36, -28, 690, 70);
            var mb = Label(mpn.transform, "", 28, Ink); mb.name = "Corpo"; At(mb.rectTransform, 0, 1, 36, -104, 690, 130);
            var ex = Obj("Extras", mpn.transform); At(ex, 0, 1, 36, -230, 690, 120);
            var vt = Label(ex, "Volume 100%", 28, Ink, TextAnchor.MiddleLeft); vt.name = "TextoVolume"; At(vt.rectTransform, 0, 1, 0, 0, 250, 56);
            var vm = Btn(ex, "–", null, 1, 30); vm.name = "Botão Vol -"; At(vm.GetComponent<RectTransform>(), 0, 1, 260, 0, 64, 56);
            var vp = Btn(ex, "+", null, 1, 30); vp.name = "Botão Vol +"; At(vp.GetComponent<RectTransform>(), 0, 1, 334, 0, 64, 56);
            var ft = Label(ex, "Tela cheia: não", 28, Ink, TextAnchor.MiddleLeft); ft.name = "TextoTela"; At(ft.rectTransform, 0, 1, 0, -70, 250, 56);
            var fb = Btn(ex, "Alternar", null, 1, 24); fb.name = "Botão Tela cheia"; At(fb.GetComponent<RectTransform>(), 0, 1, 260, -70, 138, 56);
            var bv = Btn(mpn.transform, "Voltar", null, 0, 26); At(bv.GetComponent<RectTransform>(), 1, 0, -30, 28, 170, 58);
            return root;
        }

        static void Header(RectTransform parent, string title, float w)
        {
            var hd = Box(parent, "Cabeçalho", new Color32(0x1A, 0x1E, 0x2C, 255), false); At(hd.rectTransform, 0, 1, 0, 0, w, 84);
            var b = Btn(hd.transform, "‹ Voltar", null, 1, 24); At(b.GetComponent<RectTransform>(), 0, .5f, 26, 0, 130, 46);
            var t = Label(hd.transform, title, 34, Gold, TextAnchor.MiddleLeft, FontStyle.Bold); At(t.rectTransform, 0, .5f, 180, 0, w - 200, 60);
        }

        // ================= ligação de eventos =================
        static Button B(Transform t, string path) { return t.Find(path).GetComponent<Button>(); }

        void Wire(RectTransform root)
        {
            menuRoot = root;
            home = (RectTransform)root.Find("Home"); countryScr = (RectTransform)root.Find("País");
            modeScr = (RectTransform)root.Find("Modo"); modal = (RectTransform)root.Find("Modal");

            for (int i = 0; i < HomeNames.Length; i++) { int k = i; B(home, "Botão " + HomeNames[i]).onClick.AddListener(() => HomeClick(k)); }
            continueBtn = B(home, "Botão Continuar");

            B(countryScr, "Painel/Cabeçalho/Botão ‹ Voltar").onClick.AddListener(() => Show(home));
            cardOutline = new Outline[GameSession.Countries.Length];
            for (int i = 0; i < cardOutline.Length; i++)
            {
                int k = i; var card = B(countryScr, "Painel/Cartão país " + i);
                cardOutline[i] = card.GetComponent<Outline>(); card.onClick.AddListener(() => { sel = k; RefreshCards(); });
            }
            B(countryScr, "Painel/Botão Continuar ›").onClick.AddListener(() => { Show(modeScr); nameField.ActivateInputField(); });

            B(modeScr, "Painel/Cabeçalho/Botão ‹ Voltar").onClick.AddListener(() => Show(countryScr));
            nameField = modeScr.Find("Painel/Campo nome").GetComponent<InputField>();
            for (int i = 0; i < 3; i++) { int k = i; B(modeScr, "Painel/Cartão modo " + i + "/Botão " + ModeBtns[i]).onClick.AddListener(() => StartNew((GameMode)k)); }

            modalTitle = modal.Find("Painel/Titulo").GetComponent<Text>(); modalBody = modal.Find("Painel/Corpo").GetComponent<Text>();
            extras = modal.Find("Painel/Extras").gameObject;
            volText = extras.transform.Find("TextoVolume").GetComponent<Text>(); fsText = extras.transform.Find("TextoTela").GetComponent<Text>();
            B(modal, "Painel/Botão Voltar").onClick.AddListener(() => modal.gameObject.SetActive(false));
            B(extras.transform, "Botão Vol -").onClick.AddListener(() => SetVolume(volume - 1));
            B(extras.transform, "Botão Vol +").onClick.AddListener(() => SetVolume(volume + 1));
            B(extras.transform, "Botão Tela cheia").onClick.AddListener(() => { Screen.fullScreen = !Screen.fullScreen; RefreshSettings(); });

            volume = PlayerPrefs.GetInt("MNE_Vol", 10); AudioListener.volume = volume / 10f;
            modal.gameObject.SetActive(false);
            RefreshCards(); Show(home);
        }

        void Show(RectTransform s)
        {
            home.gameObject.SetActive(s == home); countryScr.gameObject.SetActive(s == countryScr); modeScr.gameObject.SetActive(s == modeScr);
            if (s == home)
            {
                bool has = GameSession.HasSave; continueBtn.interactable = has;
                continueBtn.GetComponentInChildren<Text>().color = has ? Gold : new Color(Gold.r, Gold.g, Gold.b, 0.4f);
                var hg = continueBtn.GetComponent<HoverGlow>(); if (hg != null) hg.enabled = has;
                var mp = B(home, "Botão Multiplayer").GetComponentInChildren<Text>(); mp.color = new Color(Gold.r, Gold.g, Gold.b, 0.5f);
            }
        }

        void HomeClick(int i)
        {
            switch (i)
            {
                case 0: sel = 0; RefreshCards(); Show(countryScr); break;
                case 1: if (GameSession.Load()) StartGame(); break;
                case 2: Modal("Multiplayer", "Em breve. A Corrida multiplayer chega numa próxima atualização.", false); break;
                case 3: Modal("Configurações", "Ajuste o áudio e a janela do jogo.", true); RefreshSettings(); break;
                case 4: Modal("Créditos", "Macacos no Espaço\nRecriado em Unity a partir da versão web.\nPeças, macacos e cenários feitos com primitivas.", false); break;
            }
        }

        void Modal(string title, string body, bool settings)
        {
            modalTitle.text = title; modalBody.text = body; extras.SetActive(settings); modal.gameObject.SetActive(true);
        }

        void SetVolume(int v)
        {
            volume = Mathf.Clamp(v, 0, 10); AudioListener.volume = volume / 10f;
            PlayerPrefs.SetInt("MNE_Vol", volume); RefreshSettings();
        }

        void RefreshSettings()
        {
            volText.text = "Volume " + (volume * 10) + "%"; fsText.text = "Tela cheia: " + (Screen.fullScreen ? "sim" : "não");
        }

        void RefreshCards() { for (int i = 0; i < cardOutline.Length; i++) cardOutline[i].enabled = i == sel; }

        void StartNew(GameMode m)
        {
            GameSession.Begin(sel, nameField.text, m);
            StartGame();
        }

        void StartGame()
        {
            menuRoot.gameObject.SetActive(false);
            if (bg3d != null) bg3d.SetActive(false);
            bar.Show(true);
            UnityEngine.SceneManagement.SceneManager.LoadScene("Base");
        }

        void Update()
        {
            bar.Tick();
            if (Input.GetKeyDown(KeyCode.F10) && GameSession.Started)
            {
                GameSession.Save(); menuRoot.gameObject.SetActive(true); Show(home);
                if (bg3d != null) bg3d.SetActive(true);
                bar.Show(false);
                UnityEngine.SceneManagement.SceneManager.LoadScene("Menu");
            }
        }

        // ---------------- barra superior ----------------
        sealed class TopBar
        {
            readonly RectTransform root;
            readonly RawImage flag;
            readonly Text nameT, pts, money, sci, day;

            public TopBar(RectTransform canvas)
            {
                root = Obj("Barra Superior", canvas);
                var bgi = Box(root, "Fundo", new Color32(0x0D, 0x12, 0x20, 245), false);
                root.anchorMin = new Vector2(0, 1); root.anchorMax = new Vector2(1, 1); root.pivot = new Vector2(.5f, 1);
                root.sizeDelta = new Vector2(0, 62); root.anchoredPosition = Vector2.zero;
                Stretch(bgi.rectTransform);
                var line = Box(root, "Linha", Border, false); line.rectTransform.anchorMin = Vector2.zero; line.rectTransform.anchorMax = new Vector2(1, 0); line.rectTransform.sizeDelta = new Vector2(0, 2); line.rectTransform.anchoredPosition = Vector2.zero;

                var row = Obj("Itens", root); Stretch(row);
                var hl = row.gameObject.AddComponent<HorizontalLayoutGroup>();
                hl.childAlignment = TextAnchor.MiddleRight; hl.spacing = 26; hl.padding = new RectOffset(20, 36, 0, 0);
                hl.childControlWidth = hl.childControlHeight = true; hl.childForceExpandWidth = hl.childForceExpandHeight = false;

                var pill = Box(row, "Jogador", Panel); var pl = pill.gameObject.AddComponent<HorizontalLayoutGroup>();
                pill.gameObject.AddComponent<Outline>().effectColor = Border;
                pl.padding = new RectOffset(14, 16, 6, 6); pl.spacing = 10; pl.childAlignment = TextAnchor.MiddleCenter; pl.childControlWidth = pl.childControlHeight = true;
                var fr = Obj("Bandeira", pill.transform); flag = fr.gameObject.AddComponent<RawImage>(); var le = fr.gameObject.AddComponent<LayoutElement>(); le.preferredWidth = 40; le.preferredHeight = 26;
                nameT = Txt(pill.transform, 24, Ink, FontStyle.Bold); pts = Txt(pill.transform, 22, Muted, FontStyle.Normal);
                money = Txt(row, 24, Ink, FontStyle.Bold); sci = Txt(row, 24, Ink, FontStyle.Bold); day = Txt(row, 24, Ink, FontStyle.Bold);
                root.gameObject.SetActive(false);
            }

            static Text Txt(Transform p, int size, Color c, FontStyle fs)
            {
                var t = Label(p, "", size, c, TextAnchor.MiddleCenter, fs);
                t.horizontalOverflow = HorizontalWrapMode.Overflow;
                t.gameObject.AddComponent<ContentSizeFitter>().horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
                return t;
            }

            public void Show(bool v) { root.gameObject.SetActive(v); }

            public void Tick()
            {
                if (!root.gameObject.activeSelf) return;
                flag.texture = Flag(GameSession.Country);
                nameT.text = GameSession.PlayerName; pts.text = "0 pts";
                money.text = "Dinheiro <color=#F5A623>" + GameSession.MoneyText + "</color>";
                sci.text = "Ciência <color=#F5A623>" + GameSession.ScienceText + "</color>";
                day.text = "Dia <color=#F5A623>" + GameSession.Day + "</color>";
            }
        }
    }
}
