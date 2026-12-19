using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace MacacosNoEspaco.Menu
{
    /// Brilho ao passar o mouse em itens de menu (texto + contorno laranja).
    public sealed class HoverGlow : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        public Text text;
        public Outline glow;
        public Color baseColor = new Color(1f, 0.69f, 0.125f);
        public Color hoverColor = new Color(1f, 0.86f, 0.5f);

        void OnEnable() { Apply(false); }
        public void OnPointerEnter(PointerEventData e) { Apply(true); }
        public void OnPointerExit(PointerEventData e) { Apply(false); }

        void Apply(bool on)
        {
            if (text != null) text.color = on ? hoverColor : baseColor;
            if (glow != null) glow.enabled = on;
        }
    }
}
