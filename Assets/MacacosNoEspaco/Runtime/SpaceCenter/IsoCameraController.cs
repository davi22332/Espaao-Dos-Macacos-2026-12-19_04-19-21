using UnityEngine;
using MacacosNoEspaco.Facilities;
using MacacosNoEspaco.Hangar;

namespace MacacosNoEspaco.SpaceCenter
{
    /// Câmera isométrica (ortográfica) com zoom na roda do mouse e pan:
    /// arrastar com qualquer botão, ou WASD / setas.
    [RequireComponent(typeof(Camera))]
    public sealed class IsoCameraController : MonoBehaviour
    {
        public Vector3 pivot = new Vector3(0f, 0f, 4f);
        public float yaw = 45f;
        public float pitch = 35.264f;   // ângulo isométrico verdadeiro
        public float distance = 140f;

        public float zoom = 22f;        // tamanho ortográfico
        public float minZoom = 7f;
        public float maxZoom = 42f;
        public float zoomStep = 0.12f;  // fração por "clique" da roda

        public Vector2 boundsMin = new Vector2(-36f, -16f);
        public Vector2 boundsMax = new Vector2(38f, 38f);
        public float keyPanSpeed = 1.3f;  // alturas de tela por segundo
        public float smooth = 12f;

        Camera cam;
        float targetZoom;
        Vector3 targetPivot;
        Vector3 lastMouse, leftDownPos;
        bool leftHeld, panning;

        /// Verdadeiro desde que o último clique esquerdo virou arrasto (só zera no próximo clique).
        public bool LeftDragged { get; private set; }
        public bool Dragging { get { return panning; } }

        void Awake()
        {
            targetZoom = Mathf.Clamp(zoom, minZoom, maxZoom);
            zoom = targetZoom;
            targetPivot = pivot;
            Apply();
        }

        void Update()
        {
            bool blocked = FacilityMenuController.IsOpen || HangarController.IsOpen;
            if (blocked) { panning = false; leftHeld = false; }
            else { HandleZoom(); HandleDrag(); HandleKeys(); }

            float t = 1f - Mathf.Exp(-smooth * Time.unscaledDeltaTime);
            pivot = Vector3.Lerp(pivot, targetPivot, t);
            zoom = Mathf.Lerp(zoom, targetZoom, t);
            Apply();
        }

        void HandleZoom()
        {
            float scroll = Input.mouseScrollDelta.y;
            if (Mathf.Abs(scroll) > 0.01f)
                targetZoom = Mathf.Clamp(targetZoom * Mathf.Pow(1f - zoomStep, scroll), minZoom, maxZoom);
        }

        void HandleDrag()
        {
            Vector3 m = Input.mousePosition;

            if (Input.GetMouseButtonDown(0)) { leftHeld = true; LeftDragged = false; leftDownPos = m; }
            if (Input.GetMouseButtonUp(0)) leftHeld = false;

            bool other = Input.GetMouseButton(1) || Input.GetMouseButton(2);
            if (leftHeld && !LeftDragged && (m - leftDownPos).sqrMagnitude > 36f) LeftDragged = true;

            bool shouldPan = other || (leftHeld && LeftDragged);
            if (shouldPan && panning)
            {
                Vector3 d = m - lastMouse;
                float wpp = 2f * zoom / Mathf.Max(1, Screen.height);
                Vector3 right = Quaternion.Euler(0f, yaw, 0f) * Vector3.right;
                Vector3 fwd = Quaternion.Euler(0f, yaw, 0f) * Vector3.forward;
                float sin = Mathf.Max(0.2f, Mathf.Sin(pitch * Mathf.Deg2Rad));
                Vector3 move = -(right * d.x + fwd * (d.y / sin)) * wpp;
                targetPivot += move;
                pivot += move;
                ClampTarget();
            }
            panning = shouldPan;
            lastMouse = m;
        }

        void HandleKeys()
        {
            float h = Input.GetAxisRaw("Horizontal"), v = Input.GetAxisRaw("Vertical");
            if (Mathf.Approximately(h, 0f) && Mathf.Approximately(v, 0f)) return;
            Vector3 right = Quaternion.Euler(0f, yaw, 0f) * Vector3.right;
            Vector3 fwd = Quaternion.Euler(0f, yaw, 0f) * Vector3.forward;
            targetPivot += (right * h + fwd * v) * (keyPanSpeed * zoom * Time.unscaledDeltaTime);
            ClampTarget();
        }

        void ClampTarget()
        {
            targetPivot.x = Mathf.Clamp(targetPivot.x, boundsMin.x, boundsMax.x);
            targetPivot.z = Mathf.Clamp(targetPivot.z, boundsMin.y, boundsMax.y);
            pivot.x = Mathf.Clamp(pivot.x, boundsMin.x, boundsMax.x);
            pivot.z = Mathf.Clamp(pivot.z, boundsMin.y, boundsMax.y);
        }

        /// Posiciona a câmera a partir dos campos atuais (também usado pelo editor ao montar a cena).
        public void Apply()
        {
            if (cam == null) cam = GetComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = zoom;
            cam.nearClipPlane = 0.3f;
            cam.farClipPlane = distance * 3f;
            transform.rotation = Quaternion.Euler(pitch, yaw, 0f);
            transform.position = pivot - transform.forward * distance;
        }
    }
}
