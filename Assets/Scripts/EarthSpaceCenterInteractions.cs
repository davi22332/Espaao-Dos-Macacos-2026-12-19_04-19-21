using MacacosNoEspaco.Orbit;
using System;
using UnityEngine;
using MacacosNoEspaco.Facilities;

public sealed partial class EarthSpaceCenter
{
void OnEnable()
    {
        OrbitFlightHud.FlightViewChanged += HandleFlightViewChanged;
        if (OrbitFlightHud.IsInFlightView) HandleFlightViewChanged(true);
    }

    void OnDisable()
    {
        OrbitFlightHud.FlightViewChanged -= HandleFlightViewChanged;
        HandleFlightViewChanged(false);
    }

    void HandleFlightViewChanged(bool inFlight)
    {
        if (worldRoot != null) worldRoot.SetActive(!inFlight);
    }

    
void OnGUI()
    {
        if (worldRoot == null || !worldRoot.activeInHierarchy ||
            MacacosNoEspaco.Facilities.GameTitleScreen.IsVisible ||
            MacacosNoEspaco.Facilities.FacilityMenuController.IsOpen ||
            MacacosNoEspaco.Hangar.HangarController.IsOpen) return;

        Event guiEvent = Event.current;
        if (guiEvent.type != EventType.MouseDown || guiEvent.button != 0 || GUIUtility.hotControl != 0) return;
        Vector2 pointer = guiEvent.mousePosition;

        // Preserve the solar-system HUD controls and the help strip at the bottom.
        if ((pointer.x <= 360f && pointer.y <= 112f) || pointer.y >= Screen.height - 42f) return;

        Camera camera = Camera.main;
        if (camera == null) return;
        Vector3 screenPoint = new Vector3(pointer.x, Screen.height - pointer.y, 0f);
        Ray ray = camera.ScreenPointToRay(screenPoint);
        RaycastHit[] hits = Physics.RaycastAll(ray, 5000f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Collide);

        string clickedFacility = null;
        float nearestFacilityHit = float.PositiveInfinity;
        foreach (RaycastHit hit in hits)
        {
            if (hit.collider == null || !hit.transform.IsChildOf(worldRoot.transform)) continue;
            string facilityId = FacilityId(hit.collider.gameObject.name);
            if (facilityId == null || hit.distance >= nearestFacilityHit) continue;
            clickedFacility = facilityId;
            nearestFacilityHit = hit.distance;
        }

        if (clickedFacility == null) return;
        guiEvent.Use();
        FacilityMenuController.Open(clickedFacility);
    }

static string FacilityId(string facilityName)
    {
        if (string.IsNullOrEmpty(facilityName)) return null;
        if (facilityName.StartsWith("Hangar de montagem", StringComparison.OrdinalIgnoreCase)) return "hangar";
        if (facilityName.StartsWith("Controle de Missao", StringComparison.OrdinalIgnoreCase) ||
            facilityName.StartsWith("Controle de Missão", StringComparison.OrdinalIgnoreCase)) return "mission";
        if (facilityName.StartsWith("Pesquisa", StringComparison.OrdinalIgnoreCase)) return "research";
        if (facilityName.StartsWith("Astronautas", StringComparison.OrdinalIgnoreCase)) return "astronauts";
        if (facilityName.StartsWith("Rastreamento", StringComparison.OrdinalIgnoreCase)) return "tracking";
        return null;
    }
}