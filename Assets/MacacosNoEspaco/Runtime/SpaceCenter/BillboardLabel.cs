using UnityEngine;

namespace MacacosNoEspaco.SpaceCenter
{
    /// Mantém a etiqueta sempre virada para a câmera e com tamanho de tela quase constante no zoom.
    public sealed class BillboardLabel : MonoBehaviour
    {
        public float referenceZoom = 22f;
        public float minScale = 0.7f;
        public float maxScale = 1.9f;
        public float hoverBoost = 1.12f;

        Building building;
        Vector3 baseScale;
        float current = 1f;

        void Awake()
        {
            building = GetComponentInParent<Building>();
            baseScale = transform.localScale;
        }

        void LateUpdate()
        {
            Camera cam = Camera.main;
            if (cam == null) return;
            transform.rotation = cam.transform.rotation;

            float k = cam.orthographic ? Mathf.Clamp(cam.orthographicSize / referenceZoom, minScale, maxScale) : 1f;
            if (building != null && building.Hovered) k *= hoverBoost;
            current = Mathf.Lerp(current, k, 1f - Mathf.Exp(-14f * Time.unscaledDeltaTime));
            transform.localScale = baseScale * current;
        }
    }
}
