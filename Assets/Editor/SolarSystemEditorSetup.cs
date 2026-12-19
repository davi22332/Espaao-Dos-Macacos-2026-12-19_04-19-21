using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class SolarSystemEditorSetup
{
    [MenuItem("Solar System/Criar ou atualizar cena")]
    public static void CreateInActiveScene()
    {
        var stage = Object.FindAnyObjectByType<SolarSystemStage>();
        if (stage == null)
        {
            var host = new GameObject("Solar System Stage");
            stage = host.AddComponent<SolarSystemStage>();
        }

        if (Object.FindAnyObjectByType<Camera>() == null)
        {
            var cameraObject = new GameObject("Camera Principal");
            var camera = cameraObject.AddComponent<Camera>();
            cameraObject.tag = "MainCamera";
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Color.black;
        }

        EditorUtility.SetDirty(stage.gameObject);
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());
    }

    // InitializeOnLoadMethod removido: execução automática causava duplicação de SolarSystemStage
    // e salvamento automático da cena. Use o menu "Solar System/Criar ou atualizar cena" manualmente.
    /*
    [InitializeOnLoadMethod]
    private static void Initialize()
    {
        EditorApplication.delayCall += () =>
        {
            if (!Application.isPlaying)
                CreateInActiveScene();
        };
    }
    */
}
