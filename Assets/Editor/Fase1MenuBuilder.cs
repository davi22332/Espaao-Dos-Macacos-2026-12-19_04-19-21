using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Rendering;
using UnityEngine.UI;

/// <summary>Gera MainMenu.prefab (UI), MenuBackground.prefab (3D) e a cena MainMenu.unity.</summary>
public static class Fase1MenuBuilder
{
    const string PrefabDir = "Assets/Scenes";
    const string MatDir = "Assets/Materials/Menu";
    const string TexDir = "Assets/Textures/Menu";

    static Shader litSh;
    static bool urp;
    static Font font;
    static Dictionary<string, Material> cache = new Dictionary<string, Material>();

    static readonly Color Orange = new Color(1f, 0.62f, 0.08f);

    // ---------------------------------------------------------- util
    static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        string parent = Path.GetDirectoryName(path).Replace('\\', '/');
        EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
    }

    static Material GetMat(string name, Shader sh)
    {
        string p = MatDir + "/" + name + ".mat";
        Material m = AssetDatabase.LoadAssetAtPath<Material>(p);
        if (m == null) { m = new Material(sh); AssetDatabase.CreateAsset(m, p); }
        m.shader = sh;
        return m;
    }

    static Material Lit(string name, Color c, float smooth)
    {
        Material m;
        if (cache.TryGetValue(name, out m)) return m;
        m = GetMat(name, litSh);
        m.color = c;
        if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", smooth);
        if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smooth);
        if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", 0f);
        EditorUtility.SetDirty(m);
        cache[name] = m;
        return m;
    }

    static Material Unlit(string name, Color c, Texture tex)
    {
        Material m;
        if (cache.TryGetValue(name, out m)) return m;
        Shader sh;
        if (urp) sh = Shader.Find("Universal Render Pipeline/Unlit");
        else sh = Shader.Find(tex != null ? "Unlit/Texture" : "Unlit/Color");
        m = GetMat(name, sh);
        m.color = c;
        if (tex != null) m.mainTexture = tex;
        EditorUtility.SetDirty(m);
        cache[name] = m;
        return m;
    }

    static Material Glass()
    {
        Material m;
        if (cache.TryGetValue("Menu_Helmet", out m)) return m;
        m = GetMat("Menu_Helmet", litSh);
        m.color = new Color(0.6f, 0.85f, 1f, 0.28f);
        if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", 0.9f);
        if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0.9f);
        if (urp)
        {
            m.SetFloat("_Surface", 1f);
            m.SetFloat("_Blend", 0f);
            m.SetFloat("_SrcBlend", 5f);
            m.SetFloat("_DstBlend", 10f);
            m.SetFloat("_ZWrite", 0f);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.SetOverrideTag("RenderType", "Transparent");
            m.SetShaderPassEnabled("ShadowCaster", false);
        }
        else
        {
            m.SetFloat("_Mode", 3f);
            m.SetInt("_SrcBlend", 5);
            m.SetInt("_DstBlend", 10);
            m.SetInt("_ZWrite", 0);
            m.DisableKeyword("_ALPHATEST_ON");
            m.EnableKeyword("_ALPHABLEND_ON");
            m.DisableKeyword("_ALPHAPREMULTIPLY_ON");
        }
        m.renderQueue = 3000;
        EditorUtility.SetDirty(m);
        cache["Menu_Helmet"] = m;
        return m;
    }

    static GameObject Prim(PrimitiveType t, string name, Transform parent, Vector3 pos, Vector3 scale, Material m)
    {
        GameObject g = GameObject.CreatePrimitive(t);
        g.name = name;
        Collider c = g.GetComponent<Collider>();
        if (c != null) Object.DestroyImmediate(c);
        g.transform.SetParent(parent, false);
        g.transform.localPosition = pos;
        g.transform.localScale = scale;
        g.GetComponent<MeshRenderer>().sharedMaterial = m;
        return g;
    }

    static GameObject PrimR(PrimitiveType t, string name, Transform parent, Vector3 pos, Vector3 scale, Material m, Vector3 euler)
    {
        GameObject g = Prim(t, name, parent, pos, scale, m);
        g.transform.localRotation = Quaternion.Euler(euler);
        return g;
    }

    // ---------------------------------------------------------- 3D background
    static GameObject MakeMonkey(string name, Color fur, Color patch, Vector3 pos, float scale, float yaw, float phase)
    {
        GameObject r = new GameObject(name);
        r.transform.localPosition = pos;
        r.transform.localScale = Vector3.one * scale;
        r.transform.localRotation = Quaternion.Euler(0, yaw, 0);
        Transform t = r.transform;

        Material suit = Lit("Menu_Suit", new Color(0.95f, 0.95f, 0.97f), 0.3f);
        Material furM = Lit("Menu_Fur_" + name, fur, 0.1f);
        Material tan = Lit("Menu_Tan", new Color(0.88f, 0.72f, 0.52f), 0.1f);
        Material dark = Lit("Menu_Dark", new Color(0.07f, 0.07f, 0.09f), 0.2f);
        Material patchM = Lit("Menu_Patch_" + name, patch, 0.2f);
        Material pack = Lit("Menu_Pack", new Color(0.55f, 0.58f, 0.64f), 0.3f);

        Prim(PrimitiveType.Capsule, "Body", t, Vector3.zero, new Vector3(0.9f, 0.7f, 0.8f), suit);
        Prim(PrimitiveType.Cube, "Patch", t, new Vector3(0.2f, 0.2f, -0.39f), new Vector3(0.28f, 0.18f, 0.04f), patchM);
        Prim(PrimitiveType.Cube, "Belt", t, new Vector3(0, -0.2f, -0.01f), new Vector3(0.93f, 0.1f, 0.83f), patchM);

        Prim(PrimitiveType.Sphere, "Head", t, new Vector3(0, 1.0f, 0), Vector3.one * 0.72f, furM);
        Prim(PrimitiveType.Sphere, "Face", t, new Vector3(0, 0.96f, -0.26f), new Vector3(0.5f, 0.42f, 0.3f), tan);
        Prim(PrimitiveType.Sphere, "EyeL", t, new Vector3(-0.12f, 1.04f, -0.37f), Vector3.one * 0.09f, dark);
        Prim(PrimitiveType.Sphere, "EyeR", t, new Vector3(0.12f, 1.04f, -0.37f), Vector3.one * 0.09f, dark);
        Prim(PrimitiveType.Sphere, "Nose", t, new Vector3(0, 0.9f, -0.41f), new Vector3(0.1f, 0.06f, 0.05f), dark);
        Prim(PrimitiveType.Sphere, "EarL", t, new Vector3(-0.4f, 1.05f, 0.02f), Vector3.one * 0.26f, furM);
        Prim(PrimitiveType.Sphere, "EarR", t, new Vector3(0.4f, 1.05f, 0.02f), Vector3.one * 0.26f, furM);
        Prim(PrimitiveType.Sphere, "EarInL", t, new Vector3(-0.41f, 1.05f, -0.08f), Vector3.one * 0.15f, tan);
        Prim(PrimitiveType.Sphere, "EarInR", t, new Vector3(0.41f, 1.05f, -0.08f), Vector3.one * 0.15f, tan);

        Prim(PrimitiveType.Sphere, "Helmet", t, new Vector3(0, 1.0f, -0.02f), Vector3.one * 1.05f, Glass());
        Prim(PrimitiveType.Cylinder, "Collar", t, new Vector3(0, 0.66f, 0), new Vector3(0.95f, 0.07f, 0.95f), suit);

        PrimR(PrimitiveType.Capsule, "ArmL", t, new Vector3(-0.62f, 0.1f, 0), new Vector3(0.26f, 0.45f, 0.26f), suit, new Vector3(0, 0, -15f));
        PrimR(PrimitiveType.Capsule, "ArmR", t, new Vector3(0.62f, 0.1f, 0), new Vector3(0.26f, 0.45f, 0.26f), suit, new Vector3(0, 0, 15f));
        Prim(PrimitiveType.Sphere, "GloveL", t, new Vector3(-0.73f, -0.33f, 0), Vector3.one * 0.28f, dark);
        Prim(PrimitiveType.Sphere, "GloveR", t, new Vector3(0.73f, -0.33f, 0), Vector3.one * 0.28f, dark);

        Prim(PrimitiveType.Capsule, "LegL", t, new Vector3(-0.26f, -0.82f, 0), new Vector3(0.32f, 0.4f, 0.32f), suit);
        Prim(PrimitiveType.Capsule, "LegR", t, new Vector3(0.26f, -0.82f, 0), new Vector3(0.32f, 0.4f, 0.32f), suit);
        Prim(PrimitiveType.Sphere, "BootL", t, new Vector3(-0.26f, -1.2f, -0.06f), new Vector3(0.36f, 0.22f, 0.46f), dark);
        Prim(PrimitiveType.Sphere, "BootR", t, new Vector3(0.26f, -1.2f, -0.06f), new Vector3(0.36f, 0.22f, 0.46f), dark);

        Prim(PrimitiveType.Cube, "Backpack", t, new Vector3(0, 0.1f, 0.52f), new Vector3(0.7f, 0.9f, 0.3f), pack);
        PrimR(PrimitiveType.Capsule, "Tail", t, new Vector3(0.28f, -0.5f, 0.6f), new Vector3(0.1f, 0.45f, 0.1f), furM, new Vector3(30f, 0, -35f));

        Fase1Floater f = r.AddComponent<Fase1Floater>();
        f.bobAmplitude = 0.22f + 0.05f * Mathf.Abs(Mathf.Sin(phase));
        f.bobSpeed = 0.8f + 0.1f * Mathf.Abs(Mathf.Cos(phase));
        f.rotAmplitude = 7f;
        f.phase = phase;
        return r;
    }

    static Texture2D MakeGradient()
    {
        EnsureFolder(TexDir);
        Texture2D tex = new Texture2D(2, 256, TextureFormat.RGBA32, false);
        Color top = new Color(0.008f, 0.012f, 0.045f);
        Color mid = new Color(0.05f, 0.07f, 0.2f);
        Color bot = new Color(0.16f, 0.08f, 0.27f);
        for (int y = 0; y < 256; y++)
        {
            float t = y / 255f;
            Color c = t < 0.5f ? Color.Lerp(bot, mid, t * 2f) : Color.Lerp(mid, top, (t - 0.5f) * 2f);
            tex.SetPixel(0, y, c);
            tex.SetPixel(1, y, c);
        }
        tex.Apply();
        string p = TexDir + "/MenuGradient.png";
        File.WriteAllBytes(p, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
        AssetDatabase.ImportAsset(p, ImportAssetOptions.ForceSynchronousImport);
        TextureImporter ti = AssetImporter.GetAtPath(p) as TextureImporter;
        if (ti != null) { ti.wrapMode = TextureWrapMode.Clamp; ti.mipmapEnabled = false; ti.SaveAndReimport(); }
        return AssetDatabase.LoadAssetAtPath<Texture2D>(p);
    }

    static void BuildBackground()
    {
        GameObject root = new GameObject("MenuBackground");

        GameObject grad = GameObject.CreatePrimitive(PrimitiveType.Quad);
        grad.name = "Gradient";
        Object.DestroyImmediate(grad.GetComponent<Collider>());
        grad.transform.SetParent(root.transform, false);
        grad.transform.localPosition = new Vector3(0, 0, 40f);
        grad.transform.localScale = new Vector3(90f, 50f, 1f);
        grad.GetComponent<MeshRenderer>().sharedMaterial = Unlit("Menu_Gradient", Color.white, MakeGradient());

        // estrelas
        GameObject stars = new GameObject("Stars");
        stars.transform.SetParent(root.transform, false);
        System.Random rn = new System.Random(7);
        Material starA = Unlit("Menu_StarWhite", new Color(1f, 1f, 1f), null);
        Material starB = Unlit("Menu_StarBlue", new Color(0.7f, 0.82f, 1f), null);
        Material starC = Unlit("Menu_StarGold", new Color(1f, 0.92f, 0.7f), null);
        for (int i = 0; i < 320; i++)
        {
            float z = 14f + (float)rn.NextDouble() * 18f;
            float d = z + 10f;
            float halfH = d * 0.364f;
            float x = ((float)rn.NextDouble() * 2f - 1f) * halfH * 1.95f;
            float y = ((float)rn.NextDouble() * 2f - 1f) * halfH;
            float s = 0.04f + (float)rn.NextDouble() * (float)rn.NextDouble() * 0.2f;
            int k = rn.Next(3);
            Prim(PrimitiveType.Sphere, "Star", stars.transform, new Vector3(x, y, z), Vector3.one * s, k == 0 ? starA : (k == 1 ? starB : starC));
        }

        // lua grande à direita
        float R = 5f;
        GameObject moon = new GameObject("Moon");
        moon.transform.SetParent(root.transform, false);
        moon.transform.localPosition = new Vector3(7.4f, 0.6f, 14f);
        Prim(PrimitiveType.Sphere, "MoonSphere", moon.transform, Vector3.zero, Vector3.one * R * 2f, Lit("Menu_Moon", new Color(0.96f, 0.96f, 0.94f), 0f));
        Material crater = Lit("Menu_Crater", new Color(0.78f, 0.78f, 0.76f), 0f);
        System.Random cr = new System.Random(3);
        for (int i = 0; i < 10; i++)
        {
            float ax = (float)(cr.NextDouble() * 1.7 - 0.85);
            float ay = (float)(cr.NextDouble() * 1.5 - 0.75);
            Vector3 dir = new Vector3(ax, ay, -1f).normalized;
            float size = 0.5f + (float)cr.NextDouble() * 0.9f;
            GameObject c = Prim(PrimitiveType.Sphere, "Crater", moon.transform, dir * (R - 0.04f), new Vector3(size, size, 0.12f), crater);
            c.transform.localRotation = Quaternion.LookRotation(dir);
        }

        // 3 macacos astronautas
        GameObject monkeys = new GameObject("Monkeys");
        monkeys.transform.SetParent(root.transform, false);
        MakeMonkey("Macaco1", new Color(0.45f, 0.3f, 0.18f), new Color(1f, 0.55f, 0.1f), new Vector3(2.6f, 1.9f, 2f), 1.1f, 18f, 0f).transform.SetParent(monkeys.transform, false);
        MakeMonkey("Macaco2", new Color(0.33f, 0.23f, 0.14f), new Color(0.2f, 0.5f, 0.95f), new Vector3(4.9f, -0.9f, 1f), 1.35f, -20f, 2.1f).transform.SetParent(monkeys.transform, false);
        MakeMonkey("Macaco3", new Color(0.56f, 0.38f, 0.2f), new Color(0.9f, 0.2f, 0.2f), new Vector3(1.2f, -2.4f, 0f), 0.95f, 10f, 4.2f).transform.SetParent(monkeys.transform, false);

        PrefabUtility.SaveAsPrefabAsset(root, PrefabDir + "/MenuBackground.prefab");
        Object.DestroyImmediate(root);
    }

    // ---------------------------------------------------------- UI
    static Text T(Transform p, string name, string s, int size, FontStyle st, Color c, TextAnchor al)
    {
        GameObject g = new GameObject(name, typeof(RectTransform));
        g.transform.SetParent(p, false);
        Text t = g.AddComponent<Text>();
        t.font = font;
        t.text = s;
        t.fontSize = size;
        t.fontStyle = st;
        t.color = c;
        t.alignment = al;
        t.horizontalOverflow = HorizontalWrapMode.Overflow;
        t.verticalOverflow = VerticalWrapMode.Overflow;
        t.raycastTarget = false;
        return t;
    }

    static RectTransform R(Component c, Vector2 amin, Vector2 amax, Vector2 pivot, Vector2 pos, Vector2 size)
    {
        RectTransform r = c.GetComponent<RectTransform>();
        r.anchorMin = amin;
        r.anchorMax = amax;
        r.pivot = pivot;
        r.anchoredPosition = pos;
        r.sizeDelta = size;
        return r;
    }

    static void Glow(Text t, Color col, float alpha, float dist)
    {
        Outline o = t.gameObject.AddComponent<Outline>();
        o.effectColor = new Color(col.r, col.g, col.b, alpha);
        o.effectDistance = new Vector2(dist, -dist);
        o.useGraphicAlpha = false;
    }

    static Button MenuButton(Transform p, string label, Color col)
    {
        GameObject g = new GameObject("Btn_" + label, typeof(RectTransform));
        g.transform.SetParent(p, false);
        Image img = g.AddComponent<Image>();
        img.color = new Color(0, 0, 0, 0.003f);
        Button b = g.AddComponent<Button>();
        b.transition = Selectable.Transition.None;
        b.targetGraphic = img;

        Text t = T(g.transform, "Text", label, 54, FontStyle.Bold, col, TextAnchor.MiddleLeft);
        RectTransform tr = t.GetComponent<RectTransform>();
        tr.anchorMin = Vector2.zero;
        tr.anchorMax = Vector2.one;
        tr.offsetMin = Vector2.zero;
        tr.offsetMax = Vector2.zero;
        Outline hover = t.gameObject.AddComponent<Outline>();
        hover.effectColor = new Color(1f, 0.6f, 0.1f, 0.75f);
        hover.effectDistance = new Vector2(4f, -4f);
        hover.enabled = false;

        Fase1ButtonGlow gl = g.AddComponent<Fase1ButtonGlow>();
        gl.label = t;
        gl.glow = hover;
        gl.normalColor = col;
        gl.hoverColor = new Color(1f, 0.88f, 0.45f);
        return b;
    }

    static GameObject MakePanel(Transform p, string name, string title, out Button back)
    {
        GameObject ov = new GameObject(name, typeof(RectTransform));
        ov.transform.SetParent(p, false);
        Image oi = ov.AddComponent<Image>();
        oi.color = new Color(0, 0, 0, 0.7f);
        RectTransform ort = ov.GetComponent<RectTransform>();
        ort.anchorMin = Vector2.zero;
        ort.anchorMax = Vector2.one;
        ort.offsetMin = Vector2.zero;
        ort.offsetMax = Vector2.zero;

        GameObject box = new GameObject("Box", typeof(RectTransform));
        box.transform.SetParent(ov.transform, false);
        Image bi = box.AddComponent<Image>();
        bi.color = new Color(0.06f, 0.08f, 0.16f, 0.98f);
        Outline bo = box.AddComponent<Outline>();
        bo.effectColor = Orange;
        bo.effectDistance = new Vector2(3, -3);
        R(box.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1000, 640));

        Text tt = T(box.transform, "Title", title, 64, FontStyle.BoldAndItalic, Orange, TextAnchor.MiddleCenter);
        Glow(tt, Orange, 0.5f, 3f);
        R(tt, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -40), new Vector2(900, 90));

        back = MenuButton(box.transform, "Voltar", Orange);
        R(back, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 40), new Vector2(260, 70));
        back.GetComponentInChildren<Text>().alignment = TextAnchor.MiddleCenter;
        back.GetComponent<RectTransform>().pivot = new Vector2(0.5f, 0.5f);
        back.GetComponent<RectTransform>().anchoredPosition = new Vector2(0, 75);
        return ov;
    }

    static DefaultControls.Resources UIRes()
    {
        DefaultControls.Resources r = new DefaultControls.Resources();
        r.standard = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
        r.background = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Background.psd");
        r.knob = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd");
        r.checkmark = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Checkmark.psd");
        return r;
    }

    static void BuildMainMenu(string newGameScene)
    {
        GameObject cv = new GameObject("MainMenu");
        Canvas canvas = cv.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        CanvasScaler cs = cv.AddComponent<CanvasScaler>();
        cs.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        cs.referenceResolution = new Vector2(1920, 1080);
        cs.matchWidthOrHeight = 0.5f;
        cv.AddComponent<GraphicRaycaster>();
        Fase1MenuController ctl = cv.AddComponent<Fase1MenuController>();
        ctl.newGameScene = newGameScene;

        Vector2 TL = new Vector2(0, 1);

        // título
        Text title = T(cv.transform, "Titulo", "MACACOS", 170, FontStyle.BoldAndItalic, Orange, TextAnchor.UpperLeft);
        Glow(title, new Color(1f, 0.55f, 0.05f), 0.25f, 14f);
        Glow(title, new Color(1f, 0.6f, 0.1f), 0.4f, 8f);
        Glow(title, new Color(1f, 0.75f, 0.3f), 0.7f, 3f);
        R(title, TL, TL, TL, new Vector2(110, -50), new Vector2(1100, 210));

        Text sub = T(cv.transform, "NoEspaco", "N O     E S P A Ç O", 62, FontStyle.Italic, new Color(1f, 0.7f, 0.2f), TextAnchor.UpperLeft);
        Glow(sub, new Color(1f, 0.55f, 0.05f), 0.35f, 4f);
        R(sub, TL, TL, TL, new Vector2(120, -265), new Vector2(900, 80));

        GameObject line = new GameObject("Linha", typeof(RectTransform));
        line.transform.SetParent(cv.transform, false);
        Image li = line.AddComponent<Image>();
        li.color = Orange;
        li.raycastTarget = false;
        R(li, TL, TL, TL, new Vector2(115, -350), new Vector2(900, 4));

        // botões
        Button bNew = MenuButton(cv.transform, "Novo jogo", Orange);
        Button bCont = MenuButton(cv.transform, "Continuar", Orange);
        Button bMulti = MenuButton(cv.transform, "Multiplayer", Orange);
        Button bSet = MenuButton(cv.transform, "Configurações", Orange);
        Button bCred = MenuButton(cv.transform, "Créditos", Orange);
        Button[] all = { bNew, bCont, bMulti, bSet, bCred };
        for (int i = 0; i < all.Length; i++)
            R(all[i], TL, TL, new Vector2(0, 0.5f), new Vector2(150, -440 - i * 86), new Vector2(560, 72));

        Text foot = T(cv.transform, "Subtitulo", "Construa foguetes, lance macacos astronautas e explore\no Sistema Solar.", 30, FontStyle.Normal, new Color(0.72f, 0.74f, 0.88f), TextAnchor.LowerLeft);
        R(foot, new Vector2(0, 0), new Vector2(0, 0), new Vector2(0, 0), new Vector2(115, 60), new Vector2(900, 100));

        Text toast = T(cv.transform, "Toast", "", 40, FontStyle.Bold, new Color(1f, 0.9f, 0.6f, 0f), TextAnchor.MiddleCenter);
        Outline to = toast.gameObject.AddComponent<Outline>();
        to.effectColor = new Color(0, 0, 0, 0.8f);
        to.effectDistance = new Vector2(2, -2);
        R(toast, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 170), new Vector2(1400, 70));

        // painéis
        Button sBack, cBack;
        GameObject settings = MakePanel(cv.transform, "PainelConfig", "CONFIGURAÇÕES", out sBack);
        GameObject credits = MakePanel(cv.transform, "PainelCreditos", "CRÉDITOS", out cBack);

        DefaultControls.Resources res = UIRes();
        Transform sbox = settings.transform.Find("Box");

        Text vl = T(sbox, "VolumeLabel", "Volume", 40, FontStyle.Bold, Color.white, TextAnchor.MiddleLeft);
        R(vl, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 0.5f), new Vector2(-380, 70), new Vector2(300, 60));
        GameObject sl = DefaultControls.CreateSlider(res);
        sl.transform.SetParent(sbox, false);
        R(sl.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 0.5f), new Vector2(-120, 70), new Vector2(240, 20));
        sl.transform.localScale = new Vector3(2f, 2f, 1f);
        Slider slider = sl.GetComponent<Slider>();
        slider.minValue = 0f;
        slider.maxValue = 1f;
        slider.value = 1f;

        Text fl = T(sbox, "TelaCheiaLabel", "Tela cheia", 40, FontStyle.Bold, Color.white, TextAnchor.MiddleLeft);
        R(fl, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 0.5f), new Vector2(-380, -50), new Vector2(300, 60));
        GameObject tg = DefaultControls.CreateToggle(res);
        tg.transform.SetParent(sbox, false);
        R(tg.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 0.5f), new Vector2(-120, -50), new Vector2(40, 20));
        tg.transform.localScale = new Vector3(2f, 2f, 1f);
        Toggle toggle = tg.GetComponent<Toggle>();
        Text tl = tg.GetComponentInChildren<Text>();
        if (tl != null) tl.text = "";

        Transform cbox = credits.transform.Find("Box");
        Text ct = T(cbox, "Texto", "MACACOS NO ESPAÇO\n\nUm jogo sobre macacos astronautas\nconstruindo foguetes e explorando o Sistema Solar.\n\nFeito com Unity.\nObrigado por jogar!", 38, FontStyle.Normal, new Color(0.88f, 0.9f, 1f), TextAnchor.MiddleCenter);
        R(ct, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 20), new Vector2(900, 380));

        ctl.newGameButton = bNew;
        ctl.continueButton = bCont;
        ctl.multiplayerButton = bMulti;
        ctl.settingsButton = bSet;
        ctl.creditsButton = bCred;
        ctl.settingsBack = sBack;
        ctl.creditsBack = cBack;
        ctl.settingsPanel = settings;
        ctl.creditsPanel = credits;
        ctl.volumeSlider = slider;
        ctl.fullscreenToggle = toggle;
        ctl.toast = toast;

        PrefabUtility.SaveAsPrefabAsset(cv, PrefabDir + "/MainMenu.prefab");
        Object.DestroyImmediate(cv);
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

    static void AddToBuild(List<EditorBuildSettingsScene> list, string path, bool first)
    {
        for (int i = list.Count - 1; i >= 0; i--)
            if (list[i].path == path) list.RemoveAt(i);
        EditorBuildSettingsScene s = new EditorBuildSettingsScene(path, true);
        if (first) list.Insert(0, s); else list.Add(s);
    }

    // ---------------------------------------------------------- entry
    [MenuItem("Tools/Space Center/Build Fase 1 Menu")]
    public static void BuildAll()
    {
        EnsureFolder(MatDir); EnsureFolder(TexDir); EnsureFolder(PrefabDir);
        cache.Clear();
        urp = GraphicsSettings.currentRenderPipeline != null;
        litSh = Shader.Find(urp ? "Universal Render Pipeline/Lit" : "Standard");
        if (litSh == null) litSh = Shader.Find("Standard");
#if UNITY_2022_2_OR_NEWER
        font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
#else
        font = Resources.GetBuiltinResource<Font>("Arial.ttf");
#endif

        string fase2 = "Fase2";
        string fase2Path = null;
        foreach (string guid in AssetDatabase.FindAssets("t:Scene"))
        {
            string sp = AssetDatabase.GUIDToAssetPath(guid);
            string n = Path.GetFileNameWithoutExtension(sp);
            string k = n.ToLower().Replace(" ", "").Replace("_", "");
            if (k.Contains("fase2") || k.Contains("phase2")) { fase2 = n; fase2Path = sp; break; }
        }

        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        BuildBackground();
        BuildMainMenu(fase2);

        UnityEngine.SceneManagement.Scene sc = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        GameObject cg = new GameObject("Main Camera");
        cg.tag = "MainCamera";
        Camera cam = cg.AddComponent<Camera>();
        cam.fieldOfView = 40f;
        cam.nearClipPlane = 0.3f;
        cam.farClipPlane = 200f;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.02f, 0.03f, 0.07f);
        cg.AddComponent<AudioListener>();
        cg.transform.position = new Vector3(0, 0, -10f);

        GameObject lg = new GameObject("Directional Light");
        Light light = lg.AddComponent<Light>();
        light.type = LightType.Directional;
        light.intensity = 1.3f;
        light.color = new Color(1f, 0.97f, 0.92f);
        lg.transform.rotation = Quaternion.Euler(25f, 40f, 0);
        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.22f, 0.25f, 0.38f);

        PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(PrefabDir + "/MenuBackground.prefab"));
        PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(PrefabDir + "/MainMenu.prefab"));
        BuildEventSystem();

        string scenePath = PrefabDir + "/MainMenu.unity";
        EditorSceneManager.SaveScene(sc, scenePath);

        List<EditorBuildSettingsScene> list = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
        if (fase2Path != null) AddToBuild(list, fase2Path, false);
        if (File.Exists(PrefabDir + "/SpaceCenter.unity")) AddToBuild(list, PrefabDir + "/SpaceCenter.unity", false);
        AddToBuild(list, scenePath, true);
        EditorBuildSettings.scenes = list.ToArray();

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("[Fase1] Menu gerado. Novo jogo -> '" + fase2 + "'" + (fase2Path == null ? " (cena não encontrada)" : ""));
    }
}
