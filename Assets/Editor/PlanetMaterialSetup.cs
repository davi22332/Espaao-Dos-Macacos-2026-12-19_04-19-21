using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

[InitializeOnLoad]
public static class PlanetMaterialSetup
{
    private const string TextureFolder = "Assets/Textures/Planetas/";
    private const string MaterialFolder = "Assets/Resources/SolarSystem/Materials";

    private sealed class PlanetMaterialDefinition
    {
        public readonly string planetName;
        public readonly string textureFile;
        public readonly bool emissive;

        public PlanetMaterialDefinition(string planetName, string textureFile, bool emissive = false)
        {
            this.planetName = planetName;
            this.textureFile = textureFile;
            this.emissive = emissive;
        }
    }

    private static readonly PlanetMaterialDefinition[] Definitions =
    {
        new PlanetMaterialDefinition("Mercurio", "2k_mercury.jpg"),
        new PlanetMaterialDefinition("Venus", "2k_venus_atmosphere.jpg"),
        new PlanetMaterialDefinition("Terra", "2k_earth_daymap.jpg"),
        new PlanetMaterialDefinition("Marte", "2k_mars.jpg"),
        new PlanetMaterialDefinition("Jupiter", "2k_jupiter.jpg"),
        new PlanetMaterialDefinition("Saturno", "2k_saturn.jpg"),
        new PlanetMaterialDefinition("Urano", "2k_uranus.jpg"),
        new PlanetMaterialDefinition("Netuno", "2k_neptune.jpg"),
        new PlanetMaterialDefinition("Sol", "2k_sun.jpg", true)
    };

    static PlanetMaterialSetup()
    {
        EditorApplication.delayCall += CreateAndAssignMaterials;
    }

    [MenuItem("Solar System/Criar materiais dos planetas")]
    private static void CreateAndAssignMaterials()
    {
        if (!AssetDatabase.IsValidFolder(MaterialFolder))
            AssetDatabase.CreateFolder("Assets/Resources/SolarSystem", "Materials");

        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null)
        {
            Debug.LogError("Nao foi possivel encontrar o shader Universal Render Pipeline/Lit.");
            return;
        }

        var materialsByName = new Dictionary<string, Material>();
        foreach (PlanetMaterialDefinition definition in Definitions)
        {
            string texturePath = TextureFolder + definition.textureFile;
            Texture2D texture = AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath);
            if (texture == null)
            {
                Debug.LogError("Textura do planeta nao encontrada: " + texturePath);
                continue;
            }

            string materialPath = MaterialFolder + "/" + definition.planetName + ".mat";
            Material material = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
            if (material == null)
            {
                material = new Material(shader);
                AssetDatabase.CreateAsset(material, materialPath);
            }
            else
            {
                material.shader = shader;
            }

            material.name = definition.planetName;
            // Mantem a textura no Base Map sem alterar sua cor nem seu enquadramento.
            material.SetTexture("_BaseMap", texture);
            material.SetColor("_BaseColor", Color.white);
            material.SetTextureScale("_BaseMap", Vector2.one);

            if (definition.emissive)
            {
                material.EnableKeyword("_EMISSION");
                material.SetTexture("_EmissionMap", texture);
                material.SetColor("_EmissionColor", Color.white * 1.5f);
            }
            else
            {
                material.DisableKeyword("_EMISSION");
                material.SetTexture("_EmissionMap", null);
            }

            EditorUtility.SetDirty(material);
            materialsByName[definition.planetName] = material;
        }

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        // Atribui os materiais aos corpos ja presentes nas cenas abertas.
        bool changedScene = false;
        foreach (Renderer renderer in UnityEngine.Object.FindObjectsByType<Renderer>())
        {
            if (materialsByName.TryGetValue(renderer.gameObject.name, out Material material))
            {
                renderer.sharedMaterial = material;
                EditorUtility.SetDirty(renderer);
                changedScene = true;
            }
        }

        if (changedScene)
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
    }
}
