using System;

using MacacosNoEspaco.Hangar;

using MacacosNoEspaco.Data;
using MacacosNoEspaco.Facilities;
using UnityEngine;

namespace MacacosNoEspaco.Orbit
{
    [DefaultExecutionOrder(-100)]
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public sealed class OrbitalCoreController : MonoBehaviour
    {
        static OrbitalCoreController instance;
        public double timeScale = 1;
        public double maxStepSeconds = 3600;
        public double minStepSeconds = 0.02;
        public double floatingOriginThresholdMeters = 10000;
        public OrbitSimulation Simulation { get; private set; }
        
        OrbitFlightHud flightHud;
OrbitSceneView sceneView;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (instance != null) return;
            GameObject go = new GameObject("OrbitalCore");
            DontDestroyOnLoad(go);
            instance = go.AddComponent<OrbitalCoreController>();
        }

void Awake()
        {
            instance = this;
            Simulation = new OrbitSimulation
            {
                TimeScale = timeScale,
                MaxStepSeconds = maxStepSeconds,
                MinStepSeconds = minStepSeconds
            };
            Simulation.Origin.ShiftDistanceMeters = floatingOriginThresholdMeters;
            sceneView = gameObject.AddComponent<OrbitSceneView>();
            sceneView.Bind(Simulation);
            flightHud = gameObject.AddComponent<OrbitFlightHud>();
            flightHud.Bind(this);
            HangarController.DesignConfirmed += OnDesignConfirmed;
        }

        void OnDestroy()
        {
            HangarController.DesignConfirmed -= OnDesignConfirmed;
            if (instance == this) instance = null;
        }

        void Update()
        {
            if (Simulation == null) return;
            Simulation.TimeScale = timeScale;
            Simulation.MaxStepSeconds = maxStepSeconds;
            Simulation.MinStepSeconds = minStepSeconds;
            Simulation.Origin.ShiftDistanceMeters = floatingOriginThresholdMeters;
            Simulation.Advance(Time.deltaTime);
            if (Simulation.Vessels.Count > 0)
                Simulation.Origin.Update(Simulation.AbsolutePosition(Simulation.Vessels[Simulation.Vessels.Count - 1]));
        }

void OnDesignConfirmed(RocketDesign design)
        {
            if (Simulation != null) Launch(design);
        }

public OrbitVessel Launch(RocketDesign design)
        {
            if (Simulation == null) throw new InvalidOperationException("Simulação orbital não inicializada.");
            OrbitVessel vessel = Simulation.Launch(design);
            vessel.CrewNames = CareerProgression.PrepareCrew(design);
            if (flightHud != null) flightHud.SetVessel(vessel);
            return vessel;
        }

public void SetFlightView(bool visible)
        {
            if (sceneView != null) sceneView.SetFlightView(visible);
        }


        public OrbitBody FindBody(string id)
        {
            if (Simulation == null) return null;
            foreach (OrbitBody body in Simulation.Bodies)
                if (body.Id == id) return body;
            return null;
        }
    }
}