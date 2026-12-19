using System;
using System.Collections.Generic;
using UnityEngine;

public sealed partial class EarthSpaceCenter : MonoBehaviour
{
    private sealed class FacilityMarker
    {
        public string name;
        public string purpose;
        public Transform anchor;
    }

    private readonly List<FacilityMarker> facilityMarkers = new List<FacilityMarker>();
    private readonly List<Material> runtimeMaterials = new List<Material>();

    private GameObject worldRoot;
    private Light directionalLight;
    private bool reusedDirectionalLight;
    private bool previousLightEnabled;
    private Quaternion previousLightRotation;
    private float previousLightIntensity;
    private Color previousLightColor;
    private string previousLightName;
    private Texture2D groundTexture;
    private Material grassMaterial;
    private Material asphaltMaterial;
    private Material concreteMaterial;
    private Material buildingMaterial;
    private Material roofMaterial;
    private Material glassMaterial;
    private Material trimMaterial;
    private Material darkMetalMaterial;
    private Material whitePaintMaterial;
    private Material goldPaintMaterial;
    private Material treeMaterial;
    private Material mountainMaterial;
    private Material alternateMountainMaterial;
    private Mesh foliageConeMesh;
    private Mesh mountainConeMesh;

    public Vector3 CameraFocus { get; private set; } = new Vector3(0f, 0f, 12f);
    public Light SunLight => directionalLight;

    public void Build()
    {
        if (worldRoot != null)
            return;

        worldRoot = new GameObject("Terra - Centro Espacial");
        worldRoot.transform.SetParent(transform, false);
        CreateMaterials();
        foliageConeMesh = CreateConeMesh(7);
        mountainConeMesh = CreateConeMesh(6);
        ConfigureDaylight();
        CreateTerrain();
        CreateRoadsAndRunway();
        CreateLaunchPad();
        CreateFacilities();
        CreateTreesAndHills();
    }

    public void SetVisible(bool visible)
    {
        if (worldRoot != null)
            worldRoot.SetActive(visible);

        if (directionalLight == null)
            return;

        if (reusedDirectionalLight)
        {
            if (visible)
            {
                directionalLight.transform.rotation = Quaternion.Euler(48f, -32f, 0f);
                directionalLight.color = new Color(1f, 0.91f, 0.77f);
                directionalLight.intensity = 1.3f;
                directionalLight.enabled = true;
            }
            else
            {
                RestoreDirectionalLight();
            }
        }
        else
        {
            directionalLight.enabled = visible;
        }
    }

    public void DrawLabels(Camera camera, GUIStyle titleStyle, GUIStyle purposeStyle, GUIStyle panelStyle)
    {
        if (MacacosNoEspaco.Facilities.GameTitleScreen.IsVisible || camera == null || worldRoot == null || !worldRoot.activeInHierarchy)
            return;

        foreach (FacilityMarker marker in facilityMarkers)
        {
            if (marker.anchor == null)
                continue;

            Vector3 screenPoint = camera.WorldToScreenPoint(marker.anchor.position);
            if (screenPoint.z <= 0f || screenPoint.x < 90f || screenPoint.x > Screen.width - 90f ||
                screenPoint.y < 55f || screenPoint.y > Screen.height - 65f)
                continue;

            float x = screenPoint.x;
            float y = Screen.height - screenPoint.y;
            Rect labelRect = new Rect(x - 100f, y - 25f, 200f, 48f);
            GUI.Box(labelRect, GUIContent.none, panelStyle);
            GUI.Label(new Rect(labelRect.x + 5f, labelRect.y + 3f, labelRect.width - 10f, 22f), marker.name, titleStyle);
            GUI.Label(new Rect(labelRect.x + 5f, labelRect.y + 23f, labelRect.width - 10f, 20f), marker.purpose, purposeStyle);
        }
    }

    private void CreateMaterials()
    {
        Shader litShader = Shader.Find("Universal Render Pipeline/Lit");
        if (litShader == null)
            litShader = Shader.Find("Standard");

        if (litShader == null)
            throw new InvalidOperationException("Nenhum shader Lit foi encontrado para construir a base terrestre.");

        groundTexture = Resources.Load<Texture2D>("SolarSystem/Textures/terra_grama");
        if (groundTexture == null)
            Debug.LogError("Textura terra_grama.png nao encontrada em Resources/SolarSystem/Textures.");

        grassMaterial = CreateMaterial(litShader, "Base terrestre - grama", Color.white, groundTexture);
        grassMaterial.SetTextureScale("_BaseMap", new Vector2(42f, 42f));
        SetSmoothness(grassMaterial, 0.04f);

        asphaltMaterial = CreateMaterial(litShader, "Base terrestre - asfalto", new Color(0.20f, 0.22f, 0.26f));
        concreteMaterial = CreateMaterial(litShader, "Base terrestre - concreto", new Color(0.68f, 0.70f, 0.73f));
        buildingMaterial = CreateMaterial(litShader, "Base terrestre - paredes claras", new Color(0.72f, 0.75f, 0.80f));
        roofMaterial = CreateMaterial(litShader, "Base terrestre - telhados", new Color(0.29f, 0.34f, 0.43f));
        glassMaterial = CreateMaterial(litShader, "Base terrestre - vidros", new Color(0.34f, 0.67f, 0.80f));
        trimMaterial = CreateMaterial(litShader, "Base terrestre - acabamento", new Color(0.85f, 0.86f, 0.84f));
        darkMetalMaterial = CreateMaterial(litShader, "Base terrestre - metal escuro", new Color(0.16f, 0.19f, 0.23f));
        whitePaintMaterial = CreateMaterial(litShader, "Base terrestre - pintura branca", new Color(0.92f, 0.93f, 0.91f));
        goldPaintMaterial = CreateMaterial(litShader, "Base terrestre - pintura de seguranca", new Color(1f, 0.68f, 0.16f));
        treeMaterial = CreateMaterial(litShader, "Base terrestre - folhagem", new Color(0.13f, 0.31f, 0.16f));
        mountainMaterial = CreateMaterial(litShader, "Base terrestre - montanhas", new Color(0.12f, 0.18f, 0.19f));
        alternateMountainMaterial = CreateMaterial(litShader, "Base terrestre - montanhas distantes", new Color(0.17f, 0.23f, 0.23f));

        SetSmoothness(glassMaterial, 0.65f);
        SetSmoothness(darkMetalMaterial, 0.45f);
    }

    private Material CreateMaterial(Shader shader, string materialName, Color color, Texture texture = null)
    {
        Material material = new Material(shader)
        {
            name = materialName
        };
        if (material.HasProperty("_BaseColor"))
            material.SetColor("_BaseColor", color);
        if (material.HasProperty("_Color"))
            material.SetColor("_Color", color);
        if (texture != null)
        {
            if (material.HasProperty("_BaseMap"))
                material.SetTexture("_BaseMap", texture);
            material.mainTexture = texture;
        }

        runtimeMaterials.Add(material);
        return material;
    }

    private static void SetSmoothness(Material material, float value)
    {
        if (material.HasProperty("_Smoothness"))
            material.SetFloat("_Smoothness", value);
    }

    private void ConfigureDaylight()
    {
        Light[] lights = FindObjectsByType<Light>();
        foreach (Light light in lights)
        {
            if (light.type != LightType.Directional || light.transform.IsChildOf(transform))
                continue;

            directionalLight = light;
            reusedDirectionalLight = true;
            previousLightName = light.name;
            previousLightEnabled = light.enabled;
            previousLightRotation = light.transform.rotation;
            previousLightIntensity = light.intensity;
            previousLightColor = light.color;
            break;
        }

        if (!reusedDirectionalLight)
        {
            GameObject lightObject = new GameObject("Luz do dia - Centro Espacial");
            lightObject.transform.SetParent(worldRoot.transform, false);
            directionalLight = lightObject.AddComponent<Light>();
            directionalLight.type = LightType.Directional;
            directionalLight.shadows = LightShadows.Soft;
        }

        directionalLight.transform.rotation = Quaternion.Euler(48f, -32f, 0f);
        directionalLight.color = new Color(1f, 0.91f, 0.77f);
        directionalLight.intensity = 1.3f;
        directionalLight.enabled = true;
    }

    private void CreateTerrain()
    {
        GameObject ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
        ground.name = "Terreno gramado do centro espacial";
        ground.transform.SetParent(worldRoot.transform, false);
        ground.transform.localPosition = new Vector3(0f, -0.08f, 0f);
        ground.transform.localScale = new Vector3(34f, 1f, 34f);
        ground.GetComponent<Renderer>().sharedMaterial = grassMaterial;
    }

    private void CreateRoadsAndRunway()
    {
        CreateBlock("Pista de pouso", new Vector3(0f, 0.06f, 23f), new Vector3(116f, 0.12f, 10f), asphaltMaterial);
        CreateBlock("Faixa central da pista", new Vector3(0f, 0.13f, 23f), new Vector3(104f, 0.025f, 0.16f), whitePaintMaterial);

        for (int i = 0; i < 13; i++)
        {
            float x = -51f + i * 8.5f;
            CreateBlock("Marcacao da pista", new Vector3(x, 0.15f, 23f), new Vector3(3.2f, 0.03f, 0.18f), whitePaintMaterial);
        }

        for (int i = 0; i < 5; i++)
        {
            float z = 18f + i * 2.4f;
            CreateBlock("Listra de seguranca da pista", new Vector3(-55f, 0.15f, z), new Vector3(0.35f, 0.03f, 1.1f), goldPaintMaterial);
            CreateBlock("Listra de seguranca da pista", new Vector3(55f, 0.15f, z), new Vector3(0.35f, 0.03f, 1.1f), goldPaintMaterial);
        }

        CreateBlock("Taxiway da pista", new Vector3(0f, 0.07f, 3f), new Vector3(7f, 0.12f, 31f), asphaltMaterial);
        CreateBlock("Estrada de servico", new Vector3(-22f, 0.07f, 5f), new Vector3(8f, 0.12f, 67f), asphaltMaterial);
        CreateBlock("Estrada de servico", new Vector3(23f, 0.07f, 5f), new Vector3(7f, 0.12f, 59f), asphaltMaterial);

        for (int i = 0; i < 8; i++)
        {
            float z = -24f + i * 8f;
            CreateBlock("Marcador da estrada", new Vector3(-22f, 0.15f, z), new Vector3(0.25f, 0.025f, 2.5f), whitePaintMaterial);
            CreateBlock("Marcador da estrada", new Vector3(23f, 0.15f, z), new Vector3(0.25f, 0.025f, 2.5f), whitePaintMaterial);
        }

        AddMarker("Pista", "Decolagem e pouso de aeronaves", new Vector3(49f, 2f, 23f));
    }

    private void CreateLaunchPad()
    {
        Vector3 padCenter = new Vector3(0f, 0f, -15f);
        CreateBlock("Patio de concreto da plataforma", padCenter + Vector3.up * 0.15f, new Vector3(22f, 0.3f, 22f), concreteMaterial);
        CreateBlock("Piso da plataforma", padCenter + Vector3.up * 0.32f, new Vector3(14f, 0.08f, 14f), whitePaintMaterial);

        for (int i = 0; i < 8; i++)
        {
            float x = -6.5f + i * 1.85f;
            CreateBlock("Listra amarela da plataforma", new Vector3(x, 0.37f, -15f), new Vector3(0.72f, 0.025f, 13f), i % 2 == 0 ? goldPaintMaterial : darkMetalMaterial);
        }

        const float towerX = 9f;
        const float towerZ = -15f;
        const float towerHeight = 28f;
        for (int i = 0; i < 4; i++)
        {
            float x = towerX + (i % 2 == 0 ? -1.7f : 1.7f);
            float z = towerZ + (i < 2 ? -1.7f : 1.7f);
            CreateBlock("Torre de servico - coluna", new Vector3(x, towerHeight * 0.5f, z), new Vector3(0.45f, towerHeight, 0.45f), darkMetalMaterial);
        }

        for (int i = 1; i <= 7; i++)
        {
            float y = i * 3.5f;
            CreateBlock("Torre de servico - nivel", new Vector3(towerX, y, towerZ), new Vector3(4.2f, 0.42f, 4.2f), i % 2 == 0 ? concreteMaterial : goldPaintMaterial);
            CreateBlock("Torre de servico - travessa", new Vector3(towerX, y, towerZ - 3.3f), new Vector3(0.35f, 0.35f, 3f), whitePaintMaterial);
        }

        for (int i = 0; i < 9; i++)
        {
            CreateBlock("Escada da torre", new Vector3(towerX - 2.1f, 1.5f + i * 2.8f, towerZ - 1.7f), new Vector3(0.16f, 3f, 0.16f), whitePaintMaterial);
            CreateBlock("Escada da torre", new Vector3(towerX - 1.35f, 1.5f + i * 2.8f, towerZ - 1.7f), new Vector3(0.16f, 3f, 0.16f), whitePaintMaterial);
        }

        CreateBlock("Plataforma - sinalizador", new Vector3(-10f, 0.8f, -15f), new Vector3(0.5f, 1.6f, 0.5f), goldPaintMaterial);
        AddMarker("Plataforma de lancamento", "Area de preparacao de futuras missoes", new Vector3(1f, 2f, -4f));
    }

    private void CreateFacilities()
    {
        CreateBuilding(
            "Hangar de montagem",
            new Vector3(-35f, 0f, 8f),
            new Vector3(18f, 12f, 15f),
            new Color(0.73f, 0.76f, 0.80f),
            new Color(0.48f, 0.53f, 0.61f),
            true,
            "Montagem e armazenamento de veiculos");

        CreateBuilding(
            "Controle de Missao",
            new Vector3(-17f, 0f, 37f),
            new Vector3(14f, 8f, 10f),
            new Color(0.70f, 0.75f, 0.81f),
            new Color(0.33f, 0.40f, 0.52f),
            false,
            "Acompanhamento e coordenacao de voos");

        CreateBuilding(
            "Pesquisa",
            new Vector3(1f, 0f, 40f),
            new Vector3(15f, 7f, 11f),
            new Color(0.76f, 0.78f, 0.80f),
            new Color(0.61f, 0.67f, 0.72f),
            false,
            "Estudo e desenvolvimento de tecnologia");
        CreateDome(new Vector3(1f, 6.4f, 40f));

        CreateBuilding(
            "Rastreamento",
            new Vector3(25f, 0f, 35f),
            new Vector3(12f, 6f, 10f),
            new Color(0.74f, 0.76f, 0.79f),
            new Color(0.35f, 0.41f, 0.48f),
            false,
            "Antenas para futuras comunicacoes e telemetria");
        CreateTrackingDish(new Vector3(26f, 5.3f, 35f));

        CreateBuilding(
            "Astronautas",
            new Vector3(39f, 0f, 8f),
            new Vector3(17f, 6f, 11f),
            new Color(0.72f, 0.65f, 0.54f),
            new Color(0.44f, 0.28f, 0.23f),
            false,
            "Alojamento e treinamento de tripulacoes");

        CreateBuilding(
            "Oficina tecnica",
            new Vector3(-40f, 0f, -19f),
            new Vector3(14f, 7f, 12f),
            new Color(0.75f, 0.77f, 0.80f),
            new Color(0.48f, 0.53f, 0.61f),
            true,
            "Manutencao e preparacao de equipamentos");

        CreateFlag(new Vector3(49f, 0f, 5f));
    }

    private void CreateBuilding(
        string facilityName,
        Vector3 position,
        Vector3 size,
        Color wallColor,
        Color roofColor,
        bool hangar,
        string purpose)
    {
        Material wallMaterial = CreateMaterial(
            Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard"),
            facilityName + " - paredes",
            wallColor);
        Material facilityRoofMaterial = CreateMaterial(
            Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard"),
            facilityName + " - telhado",
            roofColor);

        CreateBlock(facilityName + " - fundacao", position + Vector3.up * 0.25f, new Vector3(size.x + 0.8f, 0.5f, size.z + 0.8f), concreteMaterial);
        CreateBlock(facilityName, position + Vector3.up * (size.y * 0.5f + 0.5f), size, wallMaterial);
        CreateBlock(facilityName + " - telhado", position + Vector3.up * (size.y + 0.8f), new Vector3(size.x + 0.9f, 0.55f, size.z + 0.9f), facilityRoofMaterial);

        int windowCount = Mathf.Max(3, Mathf.FloorToInt(size.x / 2f));
        for (int i = 0; i < windowCount; i++)
        {
            float x = position.x - size.x * 0.5f + (i + 0.5f) * size.x / windowCount;
            CreateWindow(new Vector3(x, position.y + size.y * 0.62f + 0.5f, position.z - size.z * 0.5f - 0.08f));
        }

        if (hangar)
        {
            CreateBlock("Hangar - porta grande", position + new Vector3(0f, size.y * 0.32f + 0.5f, -size.z * 0.5f - 0.13f),
                new Vector3(size.x * 0.52f, size.y * 0.65f, 0.22f), darkMetalMaterial);
            CreateBlock("Hangar - borda da porta", position + new Vector3(0f, size.y * 0.68f + 0.5f, -size.z * 0.5f - 0.25f),
                new Vector3(size.x * 0.58f, 0.3f, 0.28f), goldPaintMaterial);
            for (int i = 0; i < 6; i++)
            {
                float y = position.y + 1.2f + i * 1.05f;
                CreateBlock("Hangar - nervura da porta", new Vector3(position.x, y, position.z - size.z * 0.5f - 0.27f),
                    new Vector3(size.x * 0.51f, 0.08f, 0.06f), trimMaterial);
            }
        }
        else
        {
            CreateBlock(facilityName + " - entrada", position + new Vector3(0f, 1.6f, -size.z * 0.5f - 0.1f),
                new Vector3(1.7f, 3.2f, 0.18f), darkMetalMaterial);
            CreateWindow(new Vector3(position.x, position.y + size.y * 0.61f + 0.5f, position.z - size.z * 0.5f - 0.1f), 2.4f, 1.35f);
        }

        for (int i = 0; i < 3; i++)
        {
            float x = position.x - size.x * 0.36f + i * size.x * 0.36f;
            CreateBlock(facilityName + " - luminaria", new Vector3(x, size.y + 1.7f, position.z + size.z * 0.56f),
                new Vector3(0.12f, 3.4f, 0.12f), darkMetalMaterial);
            CreateBlock(facilityName + " - luminaria", new Vector3(x, size.y + 3.35f, position.z + size.z * 0.56f),
                new Vector3(1f, 0.12f, 0.12f), whitePaintMaterial);
        }

        AddMarker(facilityName, purpose, position + Vector3.up * (size.y + 3.1f));
    }

    private void CreateWindow(Vector3 position, float width = 1.15f, float height = 1.15f)
    {
        CreateBlock("Moldura da janela", position, new Vector3(width + 0.18f, height + 0.18f, 0.16f), trimMaterial);
        CreateBlock("Vidro da janela", position + Vector3.back * 0.1f, new Vector3(width, height, 0.09f), glassMaterial);
    }

    private void CreateDome(Vector3 position)
    {
        GameObject dome = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        dome.name = "Domo do laboratorio de Pesquisa";
        dome.transform.SetParent(worldRoot.transform, false);
        dome.transform.localPosition = position;
        dome.transform.localScale = new Vector3(9f, 5.5f, 8f);
        dome.GetComponent<Renderer>().sharedMaterial = trimMaterial;

        CreateBlock("Faixa do domo", new Vector3(position.x, position.y - 2.1f, position.z),
            new Vector3(9.3f, 0.35f, 8.3f), roofMaterial);
    }

    private void CreateTrackingDish(Vector3 position)
    {
        CreateCylinder("Mastro da antena", position + Vector3.up * 2.2f, 0.35f, 4.4f, darkMetalMaterial);

        GameObject dish = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        dish.name = "Antena de rastreamento";
        dish.transform.SetParent(worldRoot.transform, false);
        dish.transform.localPosition = position + Vector3.up * 5.2f;
        dish.transform.localRotation = Quaternion.Euler(-28f, -18f, 0f);
        dish.transform.localScale = new Vector3(5.2f, 0.65f, 5.2f);
        dish.GetComponent<Renderer>().sharedMaterial = whitePaintMaterial;

        CreateCylinder("Suporte da antena", position + Vector3.up * 4.2f, 0.16f, 2f, darkMetalMaterial);
        CreateBlock("Caixa da antena", position + new Vector3(0f, 0.5f, 3.5f), new Vector3(4f, 1f, 3f), buildingMaterial);
    }

    private void CreateFlag(Vector3 position)
    {
        CreateCylinder("Mastro da bandeira", position + Vector3.up * 5f, 0.12f, 10f, whitePaintMaterial);

        GameObject flag = CreateBlock("Bandeira do centro espacial", position + new Vector3(1.65f, 8.2f, 0f),
            new Vector3(3.2f, 1.8f, 0.08f), darkMetalMaterial);
        GameObject upperStripe = CreateBlock("Bandeira - faixa superior", flag.transform.position + Vector3.up * 0.48f,
            new Vector3(3.05f, 0.25f, 0.05f), goldPaintMaterial);
        GameObject lowerStripe = CreateBlock("Bandeira - faixa inferior", flag.transform.position - Vector3.up * 0.48f,
            new Vector3(3.05f, 0.25f, 0.05f), goldPaintMaterial);
        upperStripe.transform.SetParent(flag.transform, true);
        lowerStripe.transform.SetParent(flag.transform, true);
    }

    private void CreateTreesAndHills()
    {
        System.Random random = new System.Random(4815);

        for (int i = 0; i < 46; i++)
        {
            float angle = i * Mathf.PI * 2f / 46f;
            float radius = 72f + (float)random.NextDouble() * 18f;
            float x = Mathf.Cos(angle) * radius;
            float z = Mathf.Sin(angle) * radius + 12f;
            float height = 18f + (float)random.NextDouble() * 24f;
            float width = 15f + (float)random.NextDouble() * 16f;
            Material material = i % 3 == 0 ? alternateMountainMaterial : mountainMaterial;

            GameObject hill = CreateCone("Morro distante", new Vector3(x, -0.3f, z + 24f),
                new Vector3(width, height, width * 0.75f), material, mountainConeMesh);
            hill.transform.localRotation = Quaternion.Euler((float)random.NextDouble() * 6f, (float)random.NextDouble() * 18f, (float)random.NextDouble() * 8f);
        }

        for (int i = 0; i < 78; i++)
        {
            float angle = (float)random.NextDouble() * Mathf.PI * 2f;
            float radius = 62f + (float)random.NextDouble() * 26f;
            Vector3 position = new Vector3(Mathf.Cos(angle) * radius, 0f, Mathf.Sin(angle) * radius + 12f);
            if (Mathf.Abs(position.x) < 56f && Mathf.Abs(position.z - 23f) < 13f)
                continue;

            CreateTree(position, 3.5f + (float)random.NextDouble() * 4f, random);
        }
    }

    private void CreateTree(Vector3 position, float height, System.Random random)
    {
        float trunkHeight = height * 0.32f;
        CreateCylinder("Arvore - tronco", position + Vector3.up * trunkHeight * 0.5f,
            0.25f, trunkHeight, darkMetalMaterial);

        for (int tier = 0; tier < 3; tier++)
        {
            float tierHeight = trunkHeight + height * (0.04f + tier * 0.14f);
            float foliageSize = height * (0.52f - tier * 0.13f);
            GameObject foliage = CreateCone(
                "Arvore - copa",
                position + Vector3.up * tierHeight,
                new Vector3(foliageSize, height * 0.48f, foliageSize),
                treeMaterial,
                foliageConeMesh);
            foliage.transform.localRotation = Quaternion.Euler(
                (float)random.NextDouble() * 12f,
                (float)random.NextDouble() * 360f,
                (float)random.NextDouble() * 12f);
        }
    }

    private GameObject CreateCone(string objectName, Vector3 position, Vector3 size, Material material, Mesh mesh)
    {
        GameObject cone = new GameObject(objectName);
        cone.transform.SetParent(worldRoot.transform, false);
        cone.transform.localPosition = position;
        cone.transform.localScale = size;
        cone.AddComponent<MeshFilter>().sharedMesh = mesh;
        cone.AddComponent<MeshRenderer>().sharedMaterial = material;
        return cone;
    }

    private static Mesh CreateConeMesh(int segments)
    {
        Mesh mesh = new Mesh
        {
            name = "Morro ou conifera de baixa poligonagem"
        };
        Vector3[] vertices = new Vector3[segments + 2];
        Vector2[] uv = new Vector2[vertices.Length];
        int[] triangles = new int[segments * 6];
        vertices[0] = Vector3.zero;
        uv[0] = new Vector2(0.5f, 0f);

        for (int i = 0; i < segments; i++)
        {
            float angle = i * Mathf.PI * 2f / segments;
            vertices[i + 1] = new Vector3(Mathf.Cos(angle) * 0.5f, 0f, Mathf.Sin(angle) * 0.5f);
            uv[i + 1] = new Vector2(i / (float)segments, 0f);
            int offset = i * 6;
            int next = (i + 1) % segments + 1;
            triangles[offset] = i + 1;
            triangles[offset + 1] = segments + 1;
            triangles[offset + 2] = next;
            triangles[offset + 3] = 0;
            triangles[offset + 4] = next;
            triangles[offset + 5] = i + 1;
        }

        vertices[segments + 1] = Vector3.up;
        uv[segments + 1] = new Vector2(0.5f, 1f);
        mesh.vertices = vertices;
        mesh.uv = uv;
        mesh.triangles = triangles;
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        return mesh;
    }

    private GameObject CreateBlock(string name, Vector3 position, Vector3 size, Material material)
    {
        GameObject block = GameObject.CreatePrimitive(PrimitiveType.Cube);
        block.name = name;
        block.transform.SetParent(worldRoot.transform, false);
        block.transform.localPosition = position;
        block.transform.localScale = size;
        block.GetComponent<Renderer>().sharedMaterial = material;
        return block;
    }

    private GameObject CreateCylinder(string name, Vector3 position, float radius, float height, Material material)
    {
        GameObject cylinder = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        cylinder.name = name;
        cylinder.transform.SetParent(worldRoot.transform, false);
        cylinder.transform.localPosition = position;
        cylinder.transform.localScale = new Vector3(radius * 2f, height * 0.5f, radius * 2f);
        cylinder.GetComponent<Renderer>().sharedMaterial = material;
        return cylinder;
    }

    private void AddMarker(string name, string purpose, Vector3 position)
    {
        GameObject marker = new GameObject("Identificacao - " + name);
        marker.transform.SetParent(worldRoot.transform, false);
        marker.transform.localPosition = position;
        facilityMarkers.Add(new FacilityMarker
        {
            name = name,
            purpose = purpose,
            anchor = marker.transform
        });
    }

    private void OnDestroy()
    {
        foreach (Material material in runtimeMaterials)
        {
            if (material != null)
                Destroy(material);
        }

        if (foliageConeMesh != null) Destroy(foliageConeMesh);
        if (mountainConeMesh != null) Destroy(mountainConeMesh);
        RestoreDirectionalLight();
    }

    private void RestoreDirectionalLight()
    {
        if (directionalLight == null || !reusedDirectionalLight)
            return;

        directionalLight.enabled = previousLightEnabled;
        directionalLight.transform.rotation = previousLightRotation;
        directionalLight.intensity = previousLightIntensity;
        directionalLight.color = previousLightColor;
        directionalLight.name = previousLightName;
    }
}
