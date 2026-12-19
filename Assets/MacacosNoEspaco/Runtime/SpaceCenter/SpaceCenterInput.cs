using UnityEngine;
using MacacosNoEspaco.Facilities;
using MacacosNoEspaco.Hangar;

namespace MacacosNoEspaco.SpaceCenter
{
    /// Hover + clique nos prédios. Clique abre a tela correspondente no FacilityMenuController.
    public sealed class SpaceCenterInput : MonoBehaviour
    {
        public IsoCameraController isoCamera;

        Camera cam;
        Building hover;

        void Awake()
        {
            if (isoCamera == null) isoCamera = FindAnyObjectByType<IsoCameraController>();
            if (isoCamera != null) cam = isoCamera.GetComponent<Camera>();
        }

        void Update()
        {
            if (cam == null) return;

            bool blocked = FacilityMenuController.IsOpen || HangarController.IsOpen;
            Building b = null;
            if (!blocked && !isoCamera.Dragging)
            {
                Ray ray = cam.ScreenPointToRay(Input.mousePosition);
                if (Physics.Raycast(ray, out RaycastHit hit, 800f, ~0, QueryTriggerInteraction.Ignore))
                    b = hit.collider.GetComponentInParent<Building>();
            }

            if (b != hover)
            {
                if (hover != null) hover.Hovered = false;
                hover = b;
                if (hover != null) hover.Hovered = true;
            }

            if (!blocked && hover != null && Input.GetMouseButtonUp(0) && !isoCamera.LeftDragged
                && !string.IsNullOrEmpty(hover.facilityId))
                FacilityMenuController.Open(hover.facilityId);
        }

        void OnDisable()
        {
            if (hover != null) hover.Hovered = false;
            hover = null;
        }
    }
}
