using UnityEngine;
using UnityEngine.EventSystems;
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
using UnityEngine.InputSystem;
#endif

/// <summary>Raycast do mouse: hover e clique nos prédios.</summary>
public class BuildingPicker : MonoBehaviour
{
    BuildingClickable hovered;

    static bool Clicked()
    {
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
        return Mouse.current != null && Mouse.current.leftButton.wasReleasedThisFrame;
#else
        return Input.GetMouseButtonUp(0);
#endif
    }

    void Update()
    {
        var cam = Camera.main;
        if (cam == null) return;
        BuildingClickable hit = null;
        bool overUI = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
        if (!overUI)
        {
            Ray ray = cam.ScreenPointToRay(SCInput.PointerPos());
            RaycastHit info;
            if (Physics.Raycast(ray, out info, 1000f))
                hit = info.collider.GetComponentInParent<BuildingClickable>();
        }
        if (hit != hovered)
        {
            if (hovered != null) hovered.SetHover(false);
            hovered = hit;
            if (hovered != null) hovered.SetHover(true);
        }
        if (hovered != null && Clicked()) hovered.Open();
    }
}
