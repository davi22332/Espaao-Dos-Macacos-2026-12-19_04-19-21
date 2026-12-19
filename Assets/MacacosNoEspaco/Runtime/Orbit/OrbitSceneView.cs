using System.Collections.Generic;
using UnityEngine;

namespace MacacosNoEspaco.Orbit
{
    [DefaultExecutionOrder(10000)]
    public sealed class OrbitSceneView : MonoBehaviour
    {
        readonly Dictionary<string, Transform> bodies = new Dictionary<string, Transform>();
        Transform vesselMarker;
        LineRenderer forecastLine;
        
        bool flightView;
        double displayScale = 100000000.0;
        Camera flightCamera;
        Vector3 savedCameraPosition;
        Quaternion savedCameraRotation;
OrbitSimulation simulation;
        OrbitFlightRenderer flightRenderer;

        public void Bind(OrbitSimulation value)
        {
            simulation = value;
            foreach (OrbitBody b in simulation.Bodies)
            {
                var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                go.name = "OrbitalBody_" + b.Id;
                go.transform.SetParent(transform, false);
                float radius = Mathf.Max(0.045f, (float)(b.RadiusKm * 1000.0 / displayScale));
                go.transform.localScale = Vector3.one * radius * 2f;
                bodies[b.Id] = go.transform;
            }
            var vessel = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            vessel.name = "OrbitalVessel";
            vessel.transform.SetParent(transform, false);
            vessel.transform.localScale = new Vector3(.12f,.25f,.12f);
            vesselMarker = vessel.transform;
            forecastLine = vessel.AddComponent<LineRenderer>();
            forecastLine.positionCount = 0;
            forecastLine.widthMultiplier = .015f;
            forecastLine.material = new Material(Shader.Find("Sprites/Default"));
            forecastLine.startColor = Color.cyan;
            forecastLine.endColor = Color.cyan;
        }

public void SetFlightView(bool enabled)
        {
            if (flightView == enabled) return;
            flightView = enabled;
            displayScale = enabled ? 1000000.0 : 100000000.0;
            foreach (OrbitBody body in simulation.Bodies)
            {
                if (!bodies.TryGetValue(body.Id, out Transform t)) continue;
                float radius = Mathf.Max(.045f, (float)(body.RadiusKm * 1000.0 / displayScale));
                t.localScale = Vector3.one * radius * 2f;
            }
            if (enabled)
            {
                flightCamera = Camera.main;
                if (flightCamera == null)
                {
                    Camera[] cameras = FindObjectsByType<Camera>(FindObjectsInactive.Include, FindObjectsSortMode.None);
                    foreach (Camera candidate in cameras)
                    {
                        if (candidate != null && candidate.CompareTag("MainCamera"))
                        {
                            flightCamera = candidate;
                            break;
                        }
                    }
                }
                if (flightCamera != null)
                {
                    savedCameraPosition = flightCamera.transform.position;
                    savedCameraRotation = flightCamera.transform.rotation;
                    
                    
                }
            }
            else if (flightCamera != null)
            {
                flightCamera.transform.position = savedCameraPosition;
                flightCamera.transform.rotation = savedCameraRotation;
                flightCamera = null;
            }
        }


void LateUpdate()
        {
            if (simulation == null) return;
            if (flightView)
            {
                if (flightRenderer == null) flightRenderer = new OrbitFlightRenderer();
                if (!flightRenderer.Active)
                {
                    foreach (Transform child in transform) child.gameObject.SetActive(false);
                    flightRenderer.Enter(simulation, flightCamera != null ? flightCamera : Camera.main);
                }
                flightRenderer.Tick();
                return;
            }
            if (flightRenderer != null && flightRenderer.Active) flightRenderer.Exit();
            foreach (OrbitBody b in simulation.Bodies)
                if (bodies.TryGetValue(b.Id, out Transform t))
                {
                    if (TryDisplayPosition(b.PositionMeters, out Vector3 bodyPosition))
                    {
                        if (!t.gameObject.activeSelf) t.gameObject.SetActive(true);
                        t.position = bodyPosition;
                    }
                    else if (t.gameObject.activeSelf) t.gameObject.SetActive(false);
                }
            if (simulation.Vessels.Count == 0 || vesselMarker == null) return;
            OrbitVessel v = simulation.Vessels[simulation.Vessels.Count - 1];
            if (TryDisplayPosition(simulation.AbsolutePosition(v), out Vector3 vesselPosition))
            {
                if (!vesselMarker.gameObject.activeSelf) vesselMarker.gameObject.SetActive(true);
                vesselMarker.position = vesselPosition;
            }
            else if (vesselMarker.gameObject.activeSelf) vesselMarker.gameObject.SetActive(false);
            var segments = simulation.PredictVessel(v, 5, 24);
            var points = new List<Vector3>();
            foreach (OrbitSegment segment in segments)
                foreach (Vector3d p in segment.Points)
                {
                    if (!TryDisplayPosition(p, out Vector3 point)) break;
                    points.Add(point);
                }
            forecastLine.positionCount = points.Count >= 2 ? points.Count : 0;
            if (forecastLine.positionCount > 0) forecastLine.SetPositions(points.ToArray());

            if (flightView && flightCamera != null && vesselMarker.gameObject.activeInHierarchy)
            {
                Vector3 target = vesselMarker.position;
                flightCamera.transform.position = target + new Vector3(0f, 4f, -14f);
                flightCamera.transform.rotation = Quaternion.LookRotation(target - flightCamera.transform.position, Vector3.up);
            }
        }

bool TryDisplayPosition(Vector3d absoluteMeters, out Vector3 scenePosition)
        {
            scenePosition = Vector3.zero;
            if (double.IsNaN(absoluteMeters.x) || double.IsInfinity(absoluteMeters.x) ||
                double.IsNaN(absoluteMeters.y) || double.IsInfinity(absoluteMeters.y) ||
                double.IsNaN(absoluteMeters.z) || double.IsInfinity(absoluteMeters.z)) return false;
            Vector3d local = simulation.Origin.ToLocal(absoluteMeters) / displayScale;
            if (double.IsNaN(local.x) || double.IsInfinity(local.x) ||
                double.IsNaN(local.y) || double.IsInfinity(local.y) ||
                double.IsNaN(local.z) || double.IsInfinity(local.z) ||
                local.Magnitude > 10000.0) return false;
            scenePosition = local.ToVector3();
            return !float.IsNaN(scenePosition.x) && !float.IsInfinity(scenePosition.x) &&
                   !float.IsNaN(scenePosition.y) && !float.IsInfinity(scenePosition.y) &&
                   !float.IsNaN(scenePosition.z) && !float.IsInfinity(scenePosition.z);
        }
    }
}