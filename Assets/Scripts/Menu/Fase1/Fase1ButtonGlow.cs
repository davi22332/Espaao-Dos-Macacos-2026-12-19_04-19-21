using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

/// <summary>Hover com brilho: cor mais clara, contorno luminoso e leve aumento.</summary>
public class Fase1ButtonGlow : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    public Text label;
    public Outline glow;
    public Color normalColor = new Color(1f, 0.67f, 0.1f);
    public Color hoverColor = new Color(1f, 0.88f, 0.45f);

    bool hovering;
    bool dimmed;

    public void SetDimmed(bool d) { dimmed = d; }

    public void OnPointerEnter(PointerEventData e) { hovering = true; }
    public void OnPointerExit(PointerEventData e) { hovering = false; }
    void OnDisable() { hovering = false; }

    void Update()
    {
        if (label == null) return;
        Color target = hovering ? hoverColor : normalColor;
        if (dimmed) target = Color.Lerp(target, new Color(0.45f, 0.38f, 0.28f), 0.55f);
        label.color = Color.Lerp(label.color, target, 12f * Time.unscaledDeltaTime);
        if (glow != null) glow.enabled = hovering;
        float s = Mathf.Lerp(transform.localScale.x, hovering ? 1.07f : 1f, 12f * Time.unscaledDeltaTime);
        transform.localScale = new Vector3(s, s, 1f);
    }
}
