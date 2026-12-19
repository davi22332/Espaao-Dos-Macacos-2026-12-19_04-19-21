using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace MacacosNoEspaco.Visual
{
    /// <summary>
    /// Qualidade "PC alto" em tempo de execução: Volume global com Bloom, ACES, Vignette e ajuste de cor,
    /// e configuração de todas as câmeras (HDR, MSAA 4x, pós-processamento, antialiasing SMAA).
    /// Não altera nenhum script existente do projeto.
    /// </summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public sealed class GraphicsSetup : MonoBehaviour
    {
        static GraphicsSetup instance;
        Volume volume;
        float nextScan;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (instance != null) return;
            var go = new GameObject("GraphicsSetup");
            DontDestroyOnLoad(go);
            instance = go.AddComponent<GraphicsSetup>();
        }

        void Awake()
        {
            QualitySettings.anisotropicFiltering = AnisotropicFiltering.ForceEnable;
            QualitySettings.globalTextureMipmapLimit = 0;
            QualitySettings.lodBias = 2f;
            QualitySettings.vSyncCount = 1;
            BuildVolume();
        }

        void BuildVolume()
        {
            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            profile.name = "MacacosHighEnd";

            var bloom = profile.Add<Bloom>(true);
            bloom.threshold.Override(1.0f);
            bloom.intensity.Override(0.55f);
            bloom.scatter.Override(0.7f);
            bloom.highQualityFiltering.Override(true);

            var tone = profile.Add<Tonemapping>(true);
            tone.mode.Override(TonemappingMode.ACES);

            var vig = profile.Add<Vignette>(true);
            vig.intensity.Override(0.22f);
            vig.smoothness.Override(0.45f);

            var ca = profile.Add<ColorAdjustments>(true);
            ca.postExposure.Override(-0.1f);
            ca.contrast.Override(8f);
            ca.saturation.Override(6f);

            var cur = profile.Add<FilmGrain>(true);
            cur.type.Override(FilmGrainLookup.Thin1);
            cur.intensity.Override(0.06f);

            volume = gameObject.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.priority = 10;
            volume.sharedProfile = profile;
        }

        void Update()
        {
            if (Time.unscaledTime < nextScan) return;
            nextScan = Time.unscaledTime + 1f;
            foreach (var cam in Camera.allCameras)
            {
                cam.allowHDR = true;
                cam.allowMSAA = true;
                var d = cam.GetUniversalAdditionalCameraData();
                d.renderPostProcessing = true;
                d.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
                d.antialiasingQuality = AntialiasingQuality.High;
                d.renderShadows = true;
            }
        }
    }
}
