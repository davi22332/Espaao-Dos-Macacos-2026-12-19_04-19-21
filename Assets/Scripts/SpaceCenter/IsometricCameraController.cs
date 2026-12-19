using UnityEngine;
using UnityEngine.EventSystems;
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
using UnityEngine.InputSystem;
#endif

/// <summary>Abstração de input que funciona com o Input System novo ou o antigo.</summary>
public static class SCInput
{
    public static float Scroll()
    {
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
        return Mouse.current != null ? Mouse.current.scroll.ReadValue().y : 0f;
#else
        return Input.mouseScrollDelta.y;
#endif
    }

    public static Vector2 PointerPos()
    {
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
        return Mouse.current != null ? Mouse.current.position.ReadValue() : Vector2.zero;
#else
        return Input.mousePosition;
#endif
    }

    public static bool PanHeld()
    {
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
        var m = Mouse.current;
        return m != null && (m.rightButton.isPressed || m.middleButton.isPressed);
#else
        return Input.GetMouseButton(1) || Input.GetMouseButton(2);
#endif
    }

    public static bool PanDown()
    {
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
        var m = Mouse.current;
        return m != null && (m.rightButton.wasPressedThisFrame || m.middleButton.wasPressedThisFrame);
#else
        return Input.GetMouseButtonDown(1) || Input.GetMouseButtonDown(2);
#endif
    }

    public static Vector2 MoveAxis()
    {
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
        var k = Keyboard.current;
        if (k == null) return Vector2.zero;
        float x = (k.dKey.isPressed || k.rightArrowKey.isPressed ? 1 : 0) - (k.aKey.isPressed || k.leftArrowKey.isPressed ? 1 : 0);
        float y = (k.wKey.isPressed || k.upArrowKey.isPressed ? 1 : 0) - (k.sKey.isPressed || k.downArrowKey.isPressed ? 1 : 0);
        return new Vector2(x, y);
#else
        return new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical"));
#endif
    }
}

/// <summary>Câmera isométrica com zoom (scroll) e pan (botão direito/meio ou WASD).</summary>
[RequireComponent(typeof(Camera))]
public class IsometricCameraController : MonoBehaviour
{
    public Vector3 focusPoint = Vector3.zero;
    public float yaw = 45f;
    public float pitch = 35.264f;
    public float distance = 120f;
    public float startSize = 35f;
    public float minSize = 12f, maxSize = 80f;
    public float zoomSpeed = 6f;
    public float panSpeed = 1f;
    public Vector2 panLimitX = new Vector2(-70, 70);
    public Vector2 panLimitZ = new Vector2(-70, 70);
    public float smooth = 12f;

    Camera cam;
    float targetSize;
    Vector3 targetFocus;
    Vector2 lastPointer;
    bool dragging;

    void Awake()
    {
        cam = GetComponent<Camera>();
        cam.orthographic = true;
        cam.orthographicSize = startSize;
        targetSize = startSize;
        targetFocus = focusPoint;
        Apply(true);
    }

    void Update()
    {
        float scroll = SCInput.Scroll();
        if (Mathf.Abs(scroll) > 0.01f && !PointerOverUI())
            targetSize = Mathf.Clamp(targetSize - Mathf.Sign(scroll) * zoomSpeed, minSize, maxSize);

        Vector2 pos = SCInput.PointerPos();
        if (SCInput.PanDown() && !PointerOverUI()) { dragging = true; lastPointer = pos; }
        if (!SCInput.PanHeld()) dragging = false;
        Quaternion flat = Quaternion.Euler(0, yaw, 0);
        if (dragging)
        {
            Vector2 d = pos - lastPointer;
            lastPointer = pos;
            float k = (targetSize * 2f / Screen.height) * panSpeed;
            targetFocus += flat * new Vector3(-d.x * k, 0, -d.y * k * 1.4f);
        }
        Vector2 kb = SCInput.MoveAxis();
        if (kb.sqrMagnitude > 0)
            targetFocus += flat * new Vector3(kb.x, 0, kb.y) * targetSize * 1.2f * Time.deltaTime;

        targetFocus.x = Mathf.Clamp(targetFocus.x, panLimitX.x, panLimitX.y);
        targetFocus.z = Mathf.Clamp(targetFocus.z, panLimitZ.x, panLimitZ.y);
        targetFocus.y = 0;
        Apply(false);
    }

    void Apply(bool instant)
    {
        float t = instant ? 1f : 1f - Mathf.Exp(-smooth * Time.deltaTime);
        focusPoint = Vector3.Lerp(focusPoint, targetFocus, t);
        cam.orthographicSize = Mathf.Lerp(cam.orthographicSize, targetSize, t);
        Quaternion rot = Quaternion.Euler(pitch, yaw, 0);
        transform.rotation = rot;
        transform.position = focusPoint - rot * Vector3.forward * distance;
    }

    static bool PointerOverUI()
    {
        return EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
    }
}
