using UnityEngine;
using UnityEngine.UI;
using MacacosNoEspaco.Facilities;
using MacacosNoEspaco.Menu;

namespace MacacosNoEspaco.SpaceCenter
{
    /// HUD fixo no topo: bandeira, jogador, pontos, dinheiro, ciência e dia.
    public sealed class HubHud : MonoBehaviour
    {
        const float BarHeight = 76f;

        Text nameText, countryText, pointsText, moneyText, scienceText, dayText;
        RawImage flag;
        int lastCountry = -1;
        float nextRefresh;

        void Start() { Build(); Refresh(); }

        void Update()
        {
            if (Time.unscaledTime < nextRefresh) return;
            nextRefresh = Time.unscaledTime + 0.25f;
            Refresh();
        }

        void Build()
        {
            var cgo = new GameObject("Canvas HUD", typeof(Canvas), typeof(CanvasScaler));
            cgo.transform.SetParent(transform, false);
            var canvas = cgo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;
            var scaler = cgo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;
            var root = (RectTransform)cgo.transform;

            var bar = UiKit.Box(root, "Barra", UiKit.Panel, false);
            bar.raycastTarget = false;
            var brt = bar.rectTransform;
            brt.anchorMin = new Vector2(0f, 1f); brt.anchorMax = new Vector2(1f, 1f);
            brt.pivot = new Vector2(0.5f, 1f);
            brt.anchoredPosition = Vector2.zero; brt.sizeDelta = new Vector2(0f, BarHeight);

            var line = UiKit.Box(bar.transform, "Linha", UiKit.Orange, false);
            line.raycastTarget = false;
            var lrt = line.rectTransform;
            lrt.anchorMin = new Vector2(0f, 0f); lrt.anchorMax = new Vector2(1f, 0f);
            lrt.pivot = new Vector2(0.5f, 0f);
            lrt.anchoredPosition = Vector2.zero; lrt.sizeDelta = new Vector2(0f, 3f);

            var frame = UiKit.Box(bar.transform, "Moldura", UiKit.Border, false);
            frame.raycastTarget = false;
            UiKit.At(frame.rectTransform, 0f, 0.5f, 24f, 0f, 80f, 52f);
            var fo = UiKit.Obj("Bandeira", frame.transform);
            flag = fo.gameObject.AddComponent<RawImage>();
            flag.raycastTarget = false;
            UiKit.Stretch(fo);
            fo.offsetMin = new Vector2(4f, 4f); fo.offsetMax = new Vector2(-4f, -4f);

            nameText = UiKit.Label(bar.transform, "", 26, UiKit.Ink, TextAnchor.MiddleLeft, FontStyle.Bold);
            UiKit.At(nameText.rectTransform, 0f, 0.5f, 120f, 13f, 330f, 34f);
            countryText = UiKit.Label(bar.transform, "", 15, UiKit.Muted, TextAnchor.MiddleLeft);
            UiKit.At(countryText.rectTransform, 0f, 0.5f, 120f, -15f, 330f, 22f);

            pointsText = Stat(bar.transform, "PONTOS", UiKit.Gold, 520f);
            moneyText = Stat(bar.transform, "DINHEIRO", UiKit.Green, 790f);
            scienceText = Stat(bar.transform, "CIÊNCIA", new Color32(0x6C, 0xC8, 0xFF, 255), 1100f);
            dayText = Stat(bar.transform, "DIA", UiKit.Ink, 1370f);

            var title = UiKit.Label(bar.transform, "CENTRO ESPACIAL", 22, UiKit.Orange, TextAnchor.MiddleRight, FontStyle.Bold);
            UiKit.At(title.rectTransform, 1f, 0.5f, -28f, 12f, 360f, 30f);
            var hint = UiKit.Label(bar.transform, "Arraste para mover · roda do mouse para zoom", 13, UiKit.Muted, TextAnchor.MiddleRight);
            UiKit.At(hint.rectTransform, 1f, 0.5f, -28f, -14f, 420f, 20f);
        }

        Text Stat(Transform parent, string caption, Color color, float x)
        {
            var cap = UiKit.Label(parent, caption, 14, UiKit.Muted, TextAnchor.MiddleLeft, FontStyle.Bold);
            UiKit.At(cap.rectTransform, 0f, 0.5f, x, 17f, 240f, 20f);
            var val = UiKit.Label(parent, "", 32, color, TextAnchor.MiddleLeft, FontStyle.Bold);
            UiKit.At(val.rectTransform, 0f, 0.5f, x, -12f, 250f, 40f);
            return val;
        }

        void Refresh()
        {
            if (flag == null) return;
            int country = Mathf.Clamp(GameSession.Country, 0, GameSession.Countries.Length - 1);
            if (country != lastCountry)
            {
                lastCountry = country;
                flag.texture = UiKit.Flag(country);
                countryText.text = GameSession.Countries[country].Name;
            }
            nameText.text = GameSession.PlayerName;
            pointsText.text = HubScore.Points.ToString("N0", GameSession.PT);
            moneyText.text = GameSession.MoneyText;
            scienceText.text = CareerProgression.Science.ToString("N0", GameSession.PT);
            dayText.text = GameSession.Day.ToString();
        }
    }
}
