using System.Collections.Generic;
using UnityEngine;

namespace MacacosNoEspaco.Visual
{
    /// <summary>Captura e restaura o estado global de iluminação ambiente.</summary>
    public sealed class AmbientLightSnapshot
    {
        private struct LightState
        {
            public Light Light;
            public bool Enabled;
        }

        private readonly List<LightState> lights = new List<LightState>();

        private AmbientLightSnapshot()
        {
            ambientMode = RenderSettings.ambientMode;
            ambientLight = RenderSettings.ambientLight;
            ambientIntensity = RenderSettings.ambientIntensity;
            skybox = RenderSettings.skybox;
            fog = RenderSettings.fog;

            foreach (Light light in Object.FindObjectsByType<Light>())
                lights.Add(new LightState { Light = light, Enabled = light.enabled });
        }

        public UnityEngine.Rendering.AmbientMode ambientMode { get; }
        public Color ambientLight { get; }
        public float ambientIntensity { get; }
        public Material skybox { get; }
        public bool fog { get; }

        public static AmbientLightSnapshot Capture() => new AmbientLightSnapshot();

        public void Restore()
        {
            RenderSettings.ambientMode = ambientMode;
            RenderSettings.ambientLight = ambientLight;
            RenderSettings.ambientIntensity = ambientIntensity;
            RenderSettings.skybox = skybox;
            RenderSettings.fog = fog;

            foreach (LightState state in lights)
                if (state.Light != null)
                    state.Light.enabled = state.Enabled;
        }
    }
}