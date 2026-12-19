using System.Collections.Generic;
using UnityEngine;
using MacacosNoEspaco.Data;
using MacacosNoEspaco.Models;

namespace MacacosNoEspaco.Visual
{
    /// <summary>
    /// Galeria de verificação dos modelos. G abre/fecha. Setas esquerda/direita trocam o item, Tab troca a categoria
    /// (peças / foguetes prontos / macaco), arrastar com o botão esquerdo gira, roda do mouse dá zoom.
    /// Usa um palco longe da cena (y=4000) com câmera e luz próprias.
    /// </summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public sealed class ModelGallery : MonoBehaviour
    {
        const float StageY = 4000f;
        Camera cam, prevCam;
        Light key, fill;
        GameObject stage, current, bg;
        bool open;
        int mode, index;
        float yaw = 30, pitch = 12, dist = 6;
        
        AmbientLightSnapshot ambientSnapshot;
readonly List<Light> disabled = new List<Light>();
        string label = "";

        static ModelGallery instance;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (instance != null) return;
            var go = new GameObject("ModelGallery");
            DontDestroyOnLoad(go);
            instance = go.AddComponent<ModelGallery>();
        }

        void Update()
        {
            if (Input.GetKeyDown(KeyCode.G)) Toggle();
            if (!open) return;
            if (Input.GetKeyDown(KeyCode.RightArrow)) { index++; Rebuild(); }
            if (Input.GetKeyDown(KeyCode.LeftArrow)) { index--; Rebuild(); }
            if (Input.GetKeyDown(KeyCode.Tab)) { mode = (mode + 1) % 3; index = 0; Rebuild(); }
            if (Input.GetMouseButton(0)) { yaw += Input.GetAxis("Mouse X") * 4f; pitch = Mathf.Clamp(pitch - Input.GetAxis("Mouse Y") * 3f, -80, 80); }
            dist = Mathf.Clamp(dist - Input.mouseScrollDelta.y * 0.5f, 1.2f, 80f);
            Place();
        }

void Toggle()
        {
            open = !open;
            if (open)
            {
                ambientSnapshot = AmbientLightSnapshot.Capture();
                disabled.Clear();
                foreach (var l in FindObjectsByType<Light>()) if (l.enabled) { l.enabled = false; disabled.Add(l); }
                prevCam = Camera.main;
                if (prevCam) prevCam.enabled = false;
                stage = new GameObject("GalleryStage");
                stage.transform.position = new Vector3(0, StageY, 0);
                var cg = new GameObject("GalleryCam");
                cg.transform.SetParent(stage.transform, false);
                cam = cg.AddComponent<Camera>();
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = new Color(0.05f, 0.06f, 0.09f);
                cam.nearClipPlane = 0.05f; cam.farClipPlane = 500f; cam.allowHDR = true;
                cg.AddComponent<AudioListener>();
                var kg = new GameObject("Key"); kg.transform.SetParent(stage.transform, false);
                kg.transform.rotation = Quaternion.Euler(40, -35, 0);
                key = kg.AddComponent<Light>(); key.type = LightType.Directional; key.intensity = 2.2f; key.shadows = LightShadows.Soft;
                var fg = new GameObject("Fill"); fg.transform.SetParent(stage.transform, false);
                fg.transform.rotation = Quaternion.Euler(-20, 140, 0);
                fill = fg.AddComponent<Light>(); fill.type = LightType.Directional; fill.intensity = 0.7f; fill.color = new Color(0.6f, 0.75f, 1f);
                RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
                RenderSettings.ambientLight = new Color(0.25f, 0.28f, 0.35f);
                Rebuild();
            }
            else
            {
                if (stage) Destroy(stage);
                foreach (var l in disabled) if (l) l.enabled = true;
                ambientSnapshot?.Restore();
                ambientSnapshot = null;
                if (prevCam) prevCam.enabled = true;
            }
        }

        void Rebuild()
        {
            if (current) Destroy(current);
            Vector3 center; float size;
            if (mode == 0)
            {
                var list = new List<PartDef>();
                foreach (var p in GameCatalog.Parts) list.Add(p);
                index = (index % list.Count + list.Count) % list.Count;
                var d = list[index];
                current = PartModelFactory.Build(d, stage.transform);
                center = Vector3.zero; size = Mathf.Max(d.Height, d.Width * 2f, 1f);
                label = $"Peça {index + 1}/{list.Count}: {d.Name}  ({d.Id})";
            }
            else if (mode == 1)
            {
                int n = GameCatalog.Presets.Length;
                index = (index % n + n) % n;
                var m = RocketBuilder.Build(GameCatalog.Presets[index], stage.transform);
                current = m.Root;
                center = new Vector3(0, m.Height / 2f, 0); size = Mathf.Max(m.Height, m.MaxRadius * 4f);
                label = $"Foguete {index + 1}/{n}: {GameCatalog.Presets[index].Name}";
            }
            else
            {
                int n = 4;
                index = (index % n + n) % n;
                current = MonkeyFactory.Build(index, GameCatalog.Countries[index].Id, index == 3, stage.transform);
                center = new Vector3(0, 1f, 0); size = 2.4f;
                label = $"Macaco: traje {index + 1}/4 ({GameCatalog.Countries[index].Name})";
            }
            current.transform.localPosition += new Vector3(0, 0, 0);
            target = center; dist = size * 1.4f;
        }

        Vector3 target;

        void Place()
        {
            if (!cam || !stage) return;
            var rot = Quaternion.Euler(pitch, yaw, 0);
            cam.transform.position = stage.transform.position + target + rot * new Vector3(0, 0, -dist);
            cam.transform.rotation = rot;
        }

        void OnGUI()
        {
            if (!open) { GUI.Label(new Rect(10, Screen.height - 24, 400, 20), "G: galeria de modelos"); return; }
            GUI.Box(new Rect(10, 10, 560, 52), "");
            GUI.Label(new Rect(18, 14, 550, 22), label);
            GUI.Label(new Rect(18, 36, 550, 22), "← →: item   Tab: peças/foguetes/macaco   arrastar: girar   roda: zoom   G: fechar");
        }
    }
}
