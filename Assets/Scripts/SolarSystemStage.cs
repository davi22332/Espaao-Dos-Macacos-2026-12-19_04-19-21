using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using UnityEngine;

public class SolarSystemStage : MonoBehaviour
{
    [Serializable]
    public class BodyData
    {
        public string name;
        public string texture;
        public float orbitRadius;
        public float orbitPeriodDays;
        public float radius;
        public float phase;
        public float inclination;
        public string description;
        public Color orbitColor;
        public CelestialBodyProfile profile;
    }

    private readonly BodyData[] bodies =
    {
        new BodyData { name = "Mercurio", texture = "2k_mercury", orbitRadius = 12f, orbitPeriodDays = 88f, radius = 0.42f, phase = 3.2f, inclination = 1.4f, orbitColor = new Color(0.55f, 0.55f, 0.58f), description = "O planeta mais proximo do Sol. Superficie rochosa com crateras e grandes variacoes de temperatura." },
        new BodyData { name = "Venus", texture = "2k_venus_atmosphere", orbitRadius = 17f, orbitPeriodDays = 225f, radius = 0.72f, phase = 5.1f, inclination = 0.8f, orbitColor = new Color(0.80f, 0.55f, 0.25f), description = "Planeta terrestre envolvido por uma atmosfera densa e alta temperatura de superficie." },
        new BodyData { name = "Terra", texture = "2k_earth_daymap", orbitRadius = 23f, orbitPeriodDays = 365.25f, radius = 0.78f, phase = 0.4f, inclination = 0f, orbitColor = new Color(0.25f, 0.65f, 1f), description = "Nosso planeta natal, com oceanos, atmosfera ativa e uma Lua em orbita." },
        new BodyData { name = "Marte", texture = "2k_mars", orbitRadius = 29f, orbitPeriodDays = 687f, radius = 0.58f, phase = 2.5f, inclination = 1.0f, orbitColor = new Color(0.85f, 0.25f, 0.18f), description = "Planeta vermelho com vales, crateras, vulcoes e calotas polares." },
        new BodyData { name = "Jupiter", texture = "2k_jupiter", orbitRadius = 43f, orbitPeriodDays = 4332f, radius = 2.15f, phase = 4.1f, inclination = 0.5f, orbitColor = new Color(0.78f, 0.62f, 0.42f), description = "Gigante gasoso, o maior planeta do sistema solar, conhecido pelas faixas atmosfericas." },
        new BodyData { name = "Saturno", texture = "2k_saturn", orbitRadius = 58f, orbitPeriodDays = 10759f, radius = 1.82f, phase = 1.1f, inclination = 0.9f, orbitColor = new Color(0.95f, 0.82f, 0.48f), description = "Gigante gasoso rodeado por um extenso sistema de aneis." }
    };

    private readonly Dictionary<string, Transform> bodyTransforms = new Dictionary<string, Transform>();
    private readonly string[] timeLabels = { "1x", "10x", "100x", "1.000x", "10.000x", "100.000x" };
    private readonly float[] timeFactors = { 1f, 10f, 100f, 1000f, 10000f, 100000f };

    private Transform solarSystemRoot;
    private EarthSpaceCenter earthSpaceCenter;
    private bool showingEarthBase;
    private float elapsedDays;
    private int timeIndex = 2;
    private bool paused;
    private Transform selectedBody;
    private Transform sunTransform;
    private Transform sunCorona;
    private string selectedName;
    private string selectedDescription;
    private string selectedProfileDetails;
    private Vector2 profileScrollPosition;
    private bool trackingSelected;
    private Vector3 trackingOffset;
    private Vector3 cameraYawPitch = new Vector3(0f, 68f, 0f);
    private float cameraDistance = 138f;
    private Vector3 cameraTarget = Vector3.zero;
    private bool isDragging;
    private Vector3 dragPosition;
    private Material previousSkyboxMaterial;
    private Material runtimeSkyboxMaterial;
    private Material earthSkyboxMaterial;
    private Light previousSceneSun;
    private bool previousFog;
    private Color previousFogColor;
    private float previousFogDensity;
    private Color previousAmbientLight;
    private Material sunSurfaceMaterial;
    private Material sunspotsMaterial;
    private Material sunCoronaMaterial;
    private Texture2D sunspotsTexture;
    private Texture2D sunCoronaTexture;

    private void Start()
    {
        previousSceneSun = RenderSettings.sun;
        previousFog = RenderSettings.fog;
        previousFogColor = RenderSettings.fogColor;
        previousFogDensity = RenderSettings.fogDensity;
        previousAmbientLight = RenderSettings.ambientLight;

        solarSystemRoot = new GameObject("Sistema Solar - vista orbital").transform;
        CreateStarfieldSkybox();
        CreateSun();
        CreatePlanets();
        CreateOrbitLines();
        CreateCamera();

        earthSpaceCenter = gameObject.AddComponent<EarthSpaceCenter>();
        earthSpaceCenter.Build();
        CreateEarthSkybox();
        ShowEarthBase();
    }

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.M))
        {
            if (showingEarthBase)
                ShowSolarSystem();
            else
                ShowEarthBase();
        }

        if (!paused)
            elapsedDays += Time.deltaTime * timeFactors[timeIndex] * 0.12f;

        UpdateOrbits();
        UpdateCamera();
        if (!showingEarthBase)
            UpdateSunVisuals();

        if (!showingEarthBase && Input.GetMouseButtonDown(0) && !IsPointerOverInterface())
            TrySelectBody();

        if (Input.GetMouseButtonDown(1) || Input.GetMouseButtonDown(2))
        {
            isDragging = true;
            dragPosition = Input.mousePosition;
        }

        if (Input.GetMouseButtonUp(1) || Input.GetMouseButtonUp(2))
            isDragging = false;

        if (isDragging)
        {
            Vector3 delta = Input.mousePosition - dragPosition;
            if (Input.GetMouseButton(2))
            {
                Vector3 right = Camera.main.transform.right;
                Vector3 up = Camera.main.transform.up;
                Vector3 pan = -(right * delta.x + up * delta.y) * (cameraDistance * 0.0008f);
                cameraTarget += pan;
                if (trackingSelected)
                    trackingOffset += pan;
            }
            else
            {
                cameraYawPitch.x -= delta.x * 0.25f;
                cameraYawPitch.y = Mathf.Clamp(cameraYawPitch.y + delta.y * 0.25f, -15f, 89f);
            }
            dragPosition = Input.mousePosition;
        }

        Vector3 keyboardPan = Vector3.zero;
        float panSpeed = cameraDistance * (Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift) ? 0.045f : 0.015f) * Time.deltaTime;
        if (Input.GetKey(KeyCode.W)) keyboardPan += Camera.main.transform.up;
        if (Input.GetKey(KeyCode.S)) keyboardPan -= Camera.main.transform.up;
        if (Input.GetKey(KeyCode.D)) keyboardPan += Camera.main.transform.right;
        if (Input.GetKey(KeyCode.A)) keyboardPan -= Camera.main.transform.right;
        if (Input.GetKey(KeyCode.UpArrow)) keyboardPan += Camera.main.transform.up;
        if (Input.GetKey(KeyCode.DownArrow)) keyboardPan -= Camera.main.transform.up;
        if (Input.GetKey(KeyCode.RightArrow)) keyboardPan += Camera.main.transform.right;
        if (Input.GetKey(KeyCode.LeftArrow)) keyboardPan -= Camera.main.transform.right;
        keyboardPan.y = 0f;
        if (keyboardPan.sqrMagnitude > 0f)
        {
            Vector3 pan = keyboardPan.normalized * panSpeed;
            cameraTarget += pan;
            if (trackingSelected)
                trackingOffset += pan;
        }

        float zoom = Input.mouseScrollDelta.y;
        if (Mathf.Abs(zoom) > 0.01f)
            cameraDistance = Mathf.Clamp(cameraDistance - zoom * Mathf.Max(4f, cameraDistance * 0.09f), 4f, 260f);

        if (!showingEarthBase && Input.GetKeyDown(KeyCode.F) && selectedBody != null)
            FrameSelectedBody(true);

        if (!showingEarthBase && Input.GetKeyDown(KeyCode.E) && selectedBody != null)
        {
            trackingSelected = !trackingSelected;
            if (trackingSelected)
                trackingOffset = cameraTarget - selectedBody.position;
        }

        if (!showingEarthBase && Input.GetKeyDown(KeyCode.C))
            CycleSelection();

        if (Input.GetKeyDown(KeyCode.Home))
            ResetCamera();

        if (Input.GetKeyDown(KeyCode.Escape))
            ResetFreeCamera();
    }

    private void CreateStarfieldSkybox()
    {
        Shader panoramicShader = Shader.Find("Skybox/Panoramic");
        Texture2D starTexture = Resources.Load<Texture2D>("SolarSystem/Textures/8k_stars_milky_way");
        if (panoramicShader == null)
        {
            Debug.LogError("Shader Skybox/Panoramic nao encontrado; mantendo o skybox atual.");
            return;
        }

        if (starTexture == null)
        {
            Debug.LogError("Textura 8k_stars_milky_way nao encontrada em Resources/SolarSystem/Textures.");
            return;
        }

        previousSkyboxMaterial = RenderSettings.skybox;
        runtimeSkyboxMaterial = new Material(panoramicShader)
        {
            name = "Universo - Skybox Estelar 8K"
        };
        runtimeSkyboxMaterial.SetTexture("_MainTex", starTexture);
        runtimeSkyboxMaterial.SetColor("_Tint", Color.white);
        runtimeSkyboxMaterial.SetFloat("_Exposure", 1f);
        runtimeSkyboxMaterial.SetFloat("_Rotation", 0f);
        runtimeSkyboxMaterial.SetFloat("_Mapping", 1f);
        runtimeSkyboxMaterial.SetFloat("_ImageType", 0f);
        runtimeSkyboxMaterial.SetFloat("_MirrorOnBack", 0f);
        RenderSettings.skybox = runtimeSkyboxMaterial;
    }

    private void CreateEarthSkybox()
    {
        Shader proceduralShader = Shader.Find("Skybox/Procedural");
        if (proceduralShader == null)
        {
            Debug.LogError("Shader Skybox/Procedural nao encontrado; a base usara o skybox original da cena.");
            earthSkyboxMaterial = previousSkyboxMaterial;
            return;
        }

        earthSkyboxMaterial = new Material(proceduralShader)
        {
            name = "Ceu atmosferico - Terra"
        };
        if (earthSkyboxMaterial.HasProperty("_SunSize"))
            earthSkyboxMaterial.SetFloat("_SunSize", 0.035f);
        if (earthSkyboxMaterial.HasProperty("_AtmosphereThickness"))
            earthSkyboxMaterial.SetFloat("_AtmosphereThickness", 1.15f);
        if (earthSkyboxMaterial.HasProperty("_SkyTint"))
            earthSkyboxMaterial.SetColor("_SkyTint", new Color(0.58f, 0.72f, 0.91f));
        if (earthSkyboxMaterial.HasProperty("_GroundColor"))
            earthSkyboxMaterial.SetColor("_GroundColor", new Color(0.34f, 0.37f, 0.33f));
        if (earthSkyboxMaterial.HasProperty("_Exposure"))
            earthSkyboxMaterial.SetFloat("_Exposure", 1.05f);
    }

    private void ShowEarthBase()
    {
        if (solarSystemRoot == null || earthSpaceCenter == null)
            return;

        showingEarthBase = true;
        solarSystemRoot.gameObject.SetActive(false);
        earthSpaceCenter.SetVisible(true);
        RenderSettings.skybox = earthSkyboxMaterial;
        RenderSettings.sun = earthSpaceCenter.SunLight;
        RenderSettings.fog = true;
        RenderSettings.fogColor = new Color(0.57f, 0.69f, 0.79f);
        RenderSettings.fogDensity = 0.0015f;
        RenderSettings.ambientLight = new Color(0.58f, 0.61f, 0.65f);

        ClearBodySelection();
        cameraTarget = earthSpaceCenter.CameraFocus;
        cameraDistance = 88f;
        cameraYawPitch = new Vector3(180f, 31f, 0f);
        SnapCameraToTarget();
    }

    private void ShowSolarSystem()
    {
        if (solarSystemRoot == null || earthSpaceCenter == null)
            return;

        showingEarthBase = false;
        earthSpaceCenter.SetVisible(false);
        solarSystemRoot.gameObject.SetActive(true);
        RenderSettings.skybox = runtimeSkyboxMaterial;
        RenderSettings.sun = previousSceneSun;
        RenderSettings.fog = previousFog;
        RenderSettings.fogColor = previousFogColor;
        RenderSettings.fogDensity = previousFogDensity;
        RenderSettings.ambientLight = previousAmbientLight;

        ClearBodySelection();
        cameraTarget = Vector3.zero;
        cameraDistance = 138f;
        cameraYawPitch = new Vector3(0f, 68f, 0f);
        SnapCameraToTarget();
    }

    private void ClearBodySelection()
    {
        selectedBody = null;
        selectedName = null;
        selectedDescription = null;
        selectedProfileDetails = null;
        profileScrollPosition = Vector2.zero;
        trackingSelected = false;
        trackingOffset = Vector3.zero;
    }

    private void SnapCameraToTarget()
    {
        Camera camera = Camera.main;
        if (camera == null)
            return;

        float yaw = cameraYawPitch.x * Mathf.Deg2Rad;
        float pitch = cameraYawPitch.y * Mathf.Deg2Rad;
        Vector3 offset = new Vector3(
            Mathf.Sin(yaw) * Mathf.Cos(pitch),
            Mathf.Sin(pitch),
            Mathf.Cos(yaw) * Mathf.Cos(pitch)) * cameraDistance;
        camera.transform.position = cameraTarget + offset;
        camera.transform.LookAt(cameraTarget);
    }

    private void CreateSun()
    {
        GameObject sun = CreateBody("Sol", "2k_sun", 6.2f);
        sun.transform.position = Vector3.zero;
        sunTransform = sun.transform;
        bodyTransforms["Sol"] = sun.transform;

        Renderer sunRenderer = sun.GetComponent<Renderer>();
        if (sunRenderer != null && sunRenderer.sharedMaterial != null)
        {
            sunSurfaceMaterial = new Material(sunRenderer.sharedMaterial)
            {
                name = "Sol - Aparencia Kerbol"
            };
            sunSurfaceMaterial.SetColor("_BaseColor", Color.white);
            sunSurfaceMaterial.SetColor("_EmissionColor", new Color(1.6f, 1.4f, 0.9f, 1f));
            sunSurfaceMaterial.SetFloat("_Smoothness", 0.1f);
            sunSurfaceMaterial.EnableKeyword("_EMISSION");
            sunRenderer.sharedMaterial = sunSurfaceMaterial;
        }

        Light light = sun.AddComponent<Light>();
        light.type = LightType.Point;
        light.color = new Color(1f, 0.86f, 0.58f);
        light.range = 260f;
        light.intensity = 2.8f;

        CreateSunspots(sun.transform);
        CreateSunCorona(sun.transform);
    }

    private void CreateSunspots(Transform sun)
    {
        Shader unlitShader = Shader.Find("Universal Render Pipeline/Unlit");
        if (unlitShader == null)
        {
            Debug.LogError("Shader Universal Render Pipeline/Unlit nao encontrado; manchas solares nao foram criadas.");
            return;
        }

        GameObject spotLayer = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        spotLayer.name = "Manchas solares";
        spotLayer.transform.SetParent(sun, false);
        spotLayer.transform.localScale = Vector3.one * 1.003f;
        DestroyImmediate(spotLayer.GetComponent<Collider>());

        sunspotsTexture = CreateSunspotsTexture();
        sunspotsMaterial = new Material(unlitShader)
        {
            name = "Sol - Manchas solares"
        };
        sunspotsMaterial.SetTexture("_BaseMap", sunspotsTexture);
        sunspotsMaterial.SetColor("_BaseColor", Color.white);
        ConfigureSunTransparentMaterial(sunspotsMaterial, false);

        MeshRenderer renderer = spotLayer.GetComponent<MeshRenderer>();
        renderer.sharedMaterial = sunspotsMaterial;
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        renderer.receiveShadows = false;
    }

    private void CreateSunCorona(Transform sun)
    {
        Shader unlitShader = Shader.Find("Universal Render Pipeline/Unlit");
        if (unlitShader == null)
        {
            Debug.LogError("Shader Universal Render Pipeline/Unlit nao encontrado; a corona solar nao foi criada.");
            return;
        }

        GameObject coronaObject = GameObject.CreatePrimitive(PrimitiveType.Quad);
        coronaObject.name = "Corona de Kerbol";
        coronaObject.transform.SetParent(sun, false);
        coronaObject.transform.localScale = Vector3.one * 2.8f;
        DestroyImmediate(coronaObject.GetComponent<Collider>());

        sunCoronaTexture = CreateSunCoronaTexture();
        sunCoronaMaterial = new Material(unlitShader)
        {
            name = "Sol - Corona aditiva"
        };
        sunCoronaMaterial.SetTexture("_BaseMap", sunCoronaTexture);
        sunCoronaMaterial.SetColor("_BaseColor", Color.white);
        ConfigureSunTransparentMaterial(sunCoronaMaterial, true);

        MeshRenderer renderer = coronaObject.GetComponent<MeshRenderer>();
        renderer.sharedMaterial = sunCoronaMaterial;
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        renderer.receiveShadows = false;
        sunCorona = coronaObject.transform;
    }

    private static void ConfigureSunTransparentMaterial(Material material, bool additive)
    {
        material.SetFloat("_Surface", 1f);
        material.SetFloat("_Blend", additive ? 2f : 0f);
        material.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
        material.SetInt("_DstBlend", (int)(additive
            ? UnityEngine.Rendering.BlendMode.One
            : UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha));
        material.SetInt("_SrcBlendAlpha", (int)UnityEngine.Rendering.BlendMode.One);
        material.SetInt("_DstBlendAlpha", (int)(additive
            ? UnityEngine.Rendering.BlendMode.One
            : UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha));
        material.SetInt("_ZWrite", 0);
        material.SetInt("_Cull", 0);
        material.SetOverrideTag("RenderType", "Transparent");
        material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        material.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
    }

    private static Texture2D CreateSunspotsTexture()
    {
        const int width = 512;
        const int height = 256;
        Vector3[] spots =
        {
            new Vector3(0.08f, 0.28f, 0.024f),
            new Vector3(0.21f, 0.67f, 0.018f),
            new Vector3(0.38f, 0.42f, 0.030f),
            new Vector3(0.53f, 0.72f, 0.020f),
            new Vector3(0.68f, 0.29f, 0.026f),
            new Vector3(0.82f, 0.58f, 0.034f),
            new Vector3(0.94f, 0.36f, 0.021f)
        };
        Color32[] pixels = new Color32[width * height];

        for (int y = 0; y < height; y++)
        {
            float v = (y + 0.5f) / height;
            for (int x = 0; x < width; x++)
            {
                float u = (x + 0.5f) / width;
                float alpha = 0f;
                foreach (Vector3 spot in spots)
                {
                    float deltaU = Mathf.Abs(u - spot.x);
                    deltaU = Mathf.Min(deltaU, 1f - deltaU);
                    float deltaV = (v - spot.y) * 1.4f;
                    float distance = Mathf.Sqrt(deltaU * deltaU + deltaV * deltaV) / spot.z;
                    if (distance < 1f)
                    {
                        float core = 1f - Mathf.SmoothStep(0.15f, 0.55f, distance);
                        float penumbra = 1f - Mathf.SmoothStep(0.45f, 1f, distance);
                        alpha = Mathf.Max(alpha, core * 0.72f, penumbra * 0.28f);
                    }
                }

                pixels[y * width + x] = new Color(0.34f, 0.08f, 0.015f, alpha);
            }
        }

        Texture2D texture = new Texture2D(width, height, TextureFormat.RGBA32, true)
        {
            name = "Manchas solares procedurais",
            filterMode = FilterMode.Bilinear,
            wrapModeU = TextureWrapMode.Repeat,
            wrapModeV = TextureWrapMode.Clamp
        };
        texture.SetPixels32(pixels);
        texture.Apply(true, true);
        return texture;
    }

    private static Texture2D CreateSunCoronaTexture()
    {
        const int size = 256;
        Color32[] pixels = new Color32[size * size];

        for (int y = 0; y < size; y++)
        {
            float dy = ((y + 0.5f) / size) * 2f - 1f;
            for (int x = 0; x < size; x++)
            {
                float dx = ((x + 0.5f) / size) * 2f - 1f;
                float radius = Mathf.Sqrt(dx * dx + dy * dy);
                float innerGlow = Mathf.Exp(-radius * 3f) * 0.12f;
                float limbGlow = Mathf.Exp(-Mathf.Pow((radius - 0.38f) / 0.16f, 2f)) * 0.36f;
                float outerGlow = Mathf.Exp(-Mathf.Pow((radius - 0.62f) / 0.25f, 2f)) * 0.14f;
                float edgeFade = 1f - Mathf.SmoothStep(0.84f, 1f, radius);
                float alpha = Mathf.Clamp01((innerGlow + limbGlow + outerGlow) * edgeFade);
                pixels[y * size + x] = new Color(1f, 0.72f, 0.28f, alpha);
            }
        }

        Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, true)
        {
            name = "Corona solar procedural",
            filterMode = FilterMode.Bilinear,
            wrapMode = TextureWrapMode.Clamp
        };
        texture.SetPixels32(pixels);
        texture.Apply(true, true);
        return texture;
    }

    private void UpdateSunVisuals()
    {
        if (sunTransform != null)
            sunTransform.rotation = Quaternion.Euler(0f, elapsedDays * 18f, 0f);

        if (sunCorona != null && Camera.main != null)
        {
            Vector3 toCamera = Camera.main.transform.position - sunCorona.position;
            if (toCamera.sqrMagnitude > 0.0001f)
            {
                sunCorona.rotation = Quaternion.LookRotation(toCamera);
                float sunDiameter = sunTransform != null ? sunTransform.lossyScale.x : 1f;
                float distance = toCamera.magnitude;
                float localSize = Mathf.Max(2.8f, distance * 0.25f / sunDiameter);
                sunCorona.localScale = Vector3.one * localSize;
            }
        }
    }

    private void OnDestroy()
    {
        RenderSettings.skybox = previousSkyboxMaterial;
        RenderSettings.sun = previousSceneSun;
        RenderSettings.fog = previousFog;
        RenderSettings.fogColor = previousFogColor;
        RenderSettings.fogDensity = previousFogDensity;
        RenderSettings.ambientLight = previousAmbientLight;

        if (runtimeSkyboxMaterial != null) Destroy(runtimeSkyboxMaterial);
        if (earthSkyboxMaterial != null && earthSkyboxMaterial != previousSkyboxMaterial &&
            earthSkyboxMaterial != runtimeSkyboxMaterial)
            Destroy(earthSkyboxMaterial);
        if (sunSurfaceMaterial != null) Destroy(sunSurfaceMaterial);
        if (sunspotsMaterial != null) Destroy(sunspotsMaterial);
        if (sunCoronaMaterial != null) Destroy(sunCoronaMaterial);
        if (sunspotsTexture != null) Destroy(sunspotsTexture);
        if (sunCoronaTexture != null) Destroy(sunCoronaTexture);
    }

    private void CreatePlanets()
    {
        foreach (var body in bodies)
        {
            body.profile = PlanetaryProfileCatalog.GetRequiredProfile(body.name);
            GameObject planet = CreateBody(body.name, body.texture, body.radius * 0.9f);
            planet.AddComponent<PlanetClickData>().Initialize(body.name, body.description, body.profile);
            bodyTransforms[body.name] = planet.transform;

            if (body.name == "Terra")
            {
                CreateMoon();
                CreateCloudLayer(bodyTransforms["Terra"], 1.018f);
            }

            if (body.name == "Saturno")
            {
                planet.transform.localRotation = Quaternion.Euler(0f, 0f, 26.73f);
                CreateSaturnRings(planet.transform);
            }
        }
    }

    private void CreateMoon()
    {
        var moonData = new BodyData
        {
            name = "Lua",
            texture = "2k_moon",
            orbitRadius = 1.25f,
            orbitPeriodDays = 27.32f,
            radius = 0.18f,
            phase = 1.6f,
            inclination = 5.14f,
            description = "Satelite natural da Terra, coberto por crateras e mares lunares.",
            profile = PlanetaryProfileCatalog.GetRequiredProfile("Lua")
        };

        GameObject moon = CreateBody(moonData.name, moonData.texture, moonData.radius);
        moon.AddComponent<PlanetClickData>().Initialize(moonData.name, moonData.description, moonData.profile);
        bodyTransforms[moonData.name] = moon.transform;
    }

    private void CreateCloudLayer(Transform earth, float scale)
    {
        GameObject clouds = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        clouds.name = "Terra - nuvens";
        clouds.transform.SetParent(earth, false);
        clouds.transform.localScale = Vector3.one * scale;
        DestroyImmediate(clouds.GetComponent<Collider>());

        Texture2D texture = Resources.Load<Texture2D>("SolarSystem/Textures/2k_earth_clouds");
        Material material = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
        material.mainTexture = texture;
        material.color = new Color(1f, 1f, 1f, 0.72f);
        material.SetFloat("_Surface", 1);
        material.SetFloat("_Blend", 0);
        material.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
        material.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        material.SetInt("_ZWrite", 0);
        material.renderQueue = 3000;
        clouds.GetComponent<Renderer>().sharedMaterial = material;
    }

    private GameObject CreateBody(string name, string textureName, float radius)
    {
        GameObject body = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        body.name = name;
        body.transform.SetParent(solarSystemRoot, true);
        body.transform.localScale = Vector3.one * radius * 2f;

        Material planetMaterial = Resources.Load<Material>("SolarSystem/Materials/" + name);
        if (planetMaterial != null)
        {
            body.GetComponent<Renderer>().sharedMaterial = planetMaterial;
            return body;
        }

        Texture2D texture = Resources.Load<Texture2D>("SolarSystem/Textures/" + textureName);
        Material fallbackMaterial = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        fallbackMaterial.SetTexture("_BaseMap", texture);
        fallbackMaterial.SetColor("_BaseColor", Color.white);
        fallbackMaterial.SetTextureScale("_BaseMap", Vector2.one);
        if (name == "Sol")
        {
            fallbackMaterial.EnableKeyword("_EMISSION");
            fallbackMaterial.SetTexture("_EmissionMap", texture);
            fallbackMaterial.SetColor("_EmissionColor", Color.white * 1.5f);
        }
        body.GetComponent<Renderer>().sharedMaterial = fallbackMaterial;
        return body;
    }

    private void CreateSaturnRings(Transform saturn)
    {
        GameObject ringObject = new GameObject("Aneis de Saturno");
        ringObject.transform.SetParent(saturn, false);

        MeshFilter filter = ringObject.AddComponent<MeshFilter>();
        MeshRenderer renderer = ringObject.AddComponent<MeshRenderer>();
        filter.sharedMesh = CreateRingMesh(0.62f, 1.15f, 1024);

        Texture2D texture = Resources.Load<Texture2D>("SolarSystem/Textures/2k_saturn_ring_alpha");
        Material material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        material.SetTexture("_BaseMap", texture);
        material.SetTextureScale("_BaseMap", Vector2.one);
        material.SetColor("_BaseColor", new Color(0.9f, 0.82f, 0.68f, 0.9f));
        material.SetFloat("_Surface", 1);
        material.SetFloat("_Blend", 0);
        material.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
        material.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        material.SetInt("_SrcBlendAlpha", (int)UnityEngine.Rendering.BlendMode.One);
        material.SetInt("_DstBlendAlpha", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        material.SetInt("_ZWrite", 0);
        material.SetInt("_Cull", 0);
        material.SetOverrideTag("RenderType", "Transparent");
        material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        material.DisableKeyword("_ALPHAPREMULTIPLY_ON");
        material.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
        renderer.sharedMaterial = material;
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        renderer.receiveShadows = false;
        renderer.allowOcclusionWhenDynamic = false;
    }

    private static Mesh CreateRingMesh(float innerRadius, float outerRadius, int segments)
    {
        Mesh mesh = new Mesh();
        mesh.name = "Saturn Ring Mesh";
        Vector3[] vertices = new Vector3[(segments + 1) * 2];
        Vector2[] uv = new Vector2[vertices.Length];
        int[] triangles = new int[segments * 6];

        for (int i = 0; i <= segments; i++)
        {
            float angle = i / (float)segments * Mathf.PI * 2f;
            float cos = Mathf.Cos(angle);
            float sin = Mathf.Sin(angle);
            vertices[i * 2] = new Vector3(cos * innerRadius, 0f, sin * innerRadius);
            vertices[i * 2 + 1] = new Vector3(cos * outerRadius, 0f, sin * outerRadius);
            uv[i * 2] = new Vector2(0f, i / (float)segments);
            uv[i * 2 + 1] = new Vector2(1f, i / (float)segments);

            if (i < segments)
            {
                int offset = i * 6;
                int a = i * 2;
                int b = a + 1;
                int c = (i + 1) * 2;
                int d = c + 1;
                triangles[offset] = a;
                triangles[offset + 1] = c;
                triangles[offset + 2] = b;
                triangles[offset + 3] = b;
                triangles[offset + 4] = c;
                triangles[offset + 5] = d;
            }
        }

        mesh.vertices = vertices;
        mesh.uv = uv;
        mesh.triangles = triangles;
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        return mesh;
    }

    private void CreateOrbitLines()
    {
        foreach (var body in bodies)
        {
            if (body.name == "Lua")
                continue;

            GameObject orbit = new GameObject("Orbita - " + body.name);
            orbit.transform.SetParent(solarSystemRoot, true);
            LineRenderer line = orbit.AddComponent<LineRenderer>();
            line.loop = true;
            line.useWorldSpace = true;
            line.positionCount = 1024;
            line.startWidth = body.orbitRadius >= 90f ? 0.10f : 0.12f;
            line.endWidth = line.startWidth;
            line.alignment = LineAlignment.View;
            line.numCornerVertices = 4;
            line.numCapVertices = 4;
            line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            line.receiveShadows = false;

            Material lineMaterial = new Material(Shader.Find("Sprites/Default"));
            Color visibleOrbitColor = Color.Lerp(body.orbitColor, Color.white, 0.35f);
            visibleOrbitColor.a = 1f;
            lineMaterial.color = visibleOrbitColor;
            line.sharedMaterial = lineMaterial;
            line.startColor = visibleOrbitColor;
            line.endColor = visibleOrbitColor;

            float inclination = body.inclination * Mathf.Deg2Rad;
            for (int i = 0; i < line.positionCount; i++)
            {
                float angle = i / (float)line.positionCount * Mathf.PI * 2f;
                Vector3 position = new Vector3(
                    Mathf.Cos(angle) * body.orbitRadius,
                    Mathf.Sin(angle) * Mathf.Sin(inclination) * body.orbitRadius,
                    Mathf.Sin(angle) * Mathf.Cos(inclination) * body.orbitRadius);
                line.SetPosition(i, position);
            }
        }
    }

    private void UpdateOrbits()
    {
        foreach (var body in bodies)
        {
            if (!bodyTransforms.TryGetValue(body.name, out Transform transform))
                continue;

            float angle = body.phase + elapsedDays / body.orbitPeriodDays * Mathf.PI * 2f;
            Vector3 position = new Vector3(
                Mathf.Cos(angle) * body.orbitRadius,
                Mathf.Sin(angle) * Mathf.Sin(body.inclination * Mathf.Deg2Rad) * body.orbitRadius,
                Mathf.Sin(angle) * Mathf.Cos(body.inclination * Mathf.Deg2Rad) * body.orbitRadius);
            transform.position = position;

            transform.Rotate(Vector3.up, (20f / Mathf.Max(body.radius, 0.2f)) * Time.deltaTime);
        }

        if (bodyTransforms.TryGetValue("Lua", out Transform moon) &&
            bodyTransforms.TryGetValue("Terra", out Transform earth))
        {
            float moonAngle = 1.6f + elapsedDays / 27.32f * Mathf.PI * 2f;
            moon.position = earth.position + new Vector3(Mathf.Cos(moonAngle), 0f, Mathf.Sin(moonAngle)) * 1.25f;
            moon.Rotate(Vector3.up, 5f * Time.deltaTime);
        }

    }

    private void CreateCamera()
    {
        Camera camera = Camera.main;
        if (camera == null)
        {
            var cameraObject = new GameObject("Camera Principal");
            camera = cameraObject.AddComponent<Camera>();
            cameraObject.tag = "MainCamera";
        }

        camera.clearFlags = CameraClearFlags.Skybox;
        camera.allowMSAA = true;
        camera.backgroundColor = Color.black;
        camera.transform.position = new Vector3(0f, cameraDistance * 0.9f, -cameraDistance * 0.44f);
        camera.transform.LookAt(Vector3.zero);
    }

    private void UpdateCamera()
    {
        Camera camera = Camera.main;
        if (camera == null)
            return;

        if (trackingSelected && selectedBody != null)
            cameraTarget = selectedBody.position + trackingOffset;

        float yaw = cameraYawPitch.x * Mathf.Deg2Rad;
        float pitch = cameraYawPitch.y * Mathf.Deg2Rad;
        Vector3 offset = new Vector3(
            Mathf.Sin(yaw) * Mathf.Cos(pitch),
            Mathf.Sin(pitch),
            Mathf.Cos(yaw) * Mathf.Cos(pitch)) * cameraDistance;

        Vector3 desiredPosition = cameraTarget + offset;
        if (trackingSelected && selectedBody != null)
            camera.transform.position = desiredPosition;
        else
            camera.transform.position = Vector3.Lerp(camera.transform.position, desiredPosition, Time.deltaTime * 5f);
        camera.transform.LookAt(cameraTarget);
    }

    private bool IsPointerOverInterface()
    {
        Vector2 position = Input.mousePosition;
        position.y = Screen.height - position.y;
        Rect topBar = showingEarthBase
            ? new Rect(12, 12, 340, 92)
            : new Rect(12, 12, 292, 160);
        Rect bottomBar = new Rect(12, Screen.height - 38, 520, 34);
        Rect sidePanel = !showingEarthBase && selectedBody != null
            ? new Rect(Screen.width - 360, 12, 348, Mathf.Min(Screen.height - 24, 540))
            : new Rect(0, 0, 0, 0);
        return topBar.Contains(position) || bottomBar.Contains(position) || sidePanel.Contains(position);
    }

    private void FrameSelectedBody(bool enableTracking)
    {
        if (selectedBody == null)
            return;

        cameraTarget = selectedBody.position;
        cameraDistance = Mathf.Clamp(selectedBody.localScale.x * 4f + 12f, 14f, 100f);
        trackingSelected = enableTracking;
        trackingOffset = Vector3.zero;
    }

    private void ResetCamera()
    {
        if (showingEarthBase && earthSpaceCenter != null)
        {
            cameraTarget = earthSpaceCenter.CameraFocus;
            cameraDistance = 88f;
            cameraYawPitch = new Vector3(180f, 31f, 0f);
            trackingSelected = false;
            trackingOffset = Vector3.zero;
            SnapCameraToTarget();
            return;
        }

        selectedBody = null;
        selectedName = null;
        selectedDescription = null;
        selectedProfileDetails = null;
        profileScrollPosition = Vector2.zero;
        trackingSelected = false;
        trackingOffset = Vector3.zero;
        cameraTarget = Vector3.zero;
        cameraDistance = 138f;
        cameraYawPitch = new Vector3(0f, 68f, 0f);
    }

    private void ResetFreeCamera()
    {
        trackingSelected = false;
    }

    private void CycleSelection()
    {
        int current = -1;
        if (selectedName != null)
        {
            for (int i = 0; i < bodies.Length; i++)
            {
                if (bodies[i].name == selectedName)
                {
                    current = i;
                    break;
                }
            }
            if (selectedName == "Sol")
                current = bodies.Length - 1;
        }

        int next = (current + 1) % (bodies.Length + 1);
        if (next == bodies.Length)
        {
            SelectBody(
                bodyTransforms["Sol"],
                "Sol",
                "Estrela central do sistema solar, responsavel por mais de 99% da massa do conjunto.",
                PlanetaryProfileCatalog.GetRequiredProfile("Sol"));
        }
        else
        {
            var body = bodies[next];
            if (bodyTransforms.TryGetValue(body.name, out Transform transform))
                SelectBody(transform, body.name, body.description, body.profile);
        }
    }

    private void TrySelectBody()
    {
        Camera camera = Camera.main;
        if (camera == null)
            return;

        Ray ray = camera.ScreenPointToRay(Input.mousePosition);
        if (Physics.Raycast(ray, out RaycastHit hit, 500f))
        {
            var data = hit.transform.GetComponent<PlanetClickData>();
            if (data != null)
                SelectBody(hit.transform, data.displayName, data.description, data.profile);
            else if (hit.transform.name == "Sol")
                SelectBody(
                    hit.transform,
                    "Sol",
                    "Estrela central do sistema solar, responsavel por mais de 99% da massa do conjunto.",
                    PlanetaryProfileCatalog.GetRequiredProfile("Sol"));
        }
    }

    private void SelectBody(Transform body, string name, string description, CelestialBodyProfile profile)
    {
        selectedBody = body;
        selectedName = name;
        selectedDescription = description;
        selectedProfileDetails = profile != null ? BuildProfileDetails(profile) : description;
        profileScrollPosition = Vector2.zero;
        cameraTarget = body.position;
        cameraDistance = Mathf.Clamp(body.localScale.x * 4f + 12f, 14f, 100f);
        trackingSelected = true;
        trackingOffset = Vector3.zero;
    }

    private static string BuildProfileDetails(CelestialBodyProfile profile)
    {
        CultureInfo culture = CultureInfo.GetCultureInfo("pt-BR");
        StringBuilder details = new StringBuilder();

        details.AppendLine(profile.summary);
        details.AppendLine();
        details.AppendLine("DADOS FISICOS");
        details.AppendLine("Tipo: " + profile.classification);
        details.AppendLine("Massa: " + profile.massKg.ToString("0.###E+0", culture) + " kg");
        details.AppendLine("Raio medio: " + profile.meanRadiusKm.ToString("N1", culture) + " km");
        details.AppendLine("Densidade media: " + profile.meanDensityKgM3.ToString("N0", culture) + " kg/m³");
        details.AppendLine("Gravidade de referencia: " + profile.gravityMps2.ToString("N2", culture) + " m/s²");
        details.AppendLine(profile.gravityReference);
        details.AppendLine("Velocidade de escape: " + profile.escapeVelocityKmS.ToString("N2", culture) + " km/s");
        details.AppendLine("Temperatura media: " + profile.meanTemperatureC.ToString("N1", culture) + " °C");
        details.AppendLine(profile.temperatureReference);

        if (profile.hasTemperatureRange)
            details.AppendLine("Faixa aproximada: " + profile.minTemperatureC.ToString("N0", culture) + " a " +
                               profile.maxTemperatureC.ToString("N0", culture) + " °C");

        details.AppendLine("Superficie solida: " + (profile.hasSolidSurface ? "sim" : "nao"));
        details.AppendLine(profile.hasSurfacePressure
            ? "Pressao: " + FormatPressure(profile.surfacePressureKPa, culture) + " kPa"
            : "Pressao: sem superficie definida");
        details.AppendLine(profile.pressureReference);
        details.AppendLine("Atmosfera/exosfera: " + profile.atmosphereComposition);
        details.AppendLine("Estrutura: " + profile.internalStructure);
        details.AppendLine("Destaques: " + profile.surfaceFeatures);
        details.AppendLine("Aneis: " + profile.rings);
        details.AppendLine("Campo magnetico: " + profile.magneticField);
        details.AppendLine("Rotacao sideral: " + profile.rotationHours.ToString("N1", culture) + " h. " +
                           profile.rotationDirection);

        if (profile.hasSolarDay)
            details.AppendLine("Dia solar: " + profile.solarDayHours.ToString("N1", culture) + " h");

        details.AppendLine("Inclinacao axial: " + profile.axialTiltDegrees.ToString("N2", culture) + "°");

        if (profile.hasOrbitalData)
        {
            details.AppendLine("ORBITA");
            details.AppendLine("Centro: " + profile.orbitalCenter);
            details.AppendLine("Distancia media: " + profile.meanDistanceKm.ToString("N0", culture) + " km");
            details.AppendLine("Periodo: " + profile.orbitalPeriodDays.ToString("N2", culture) + " dias");
            details.AppendLine("Inclinacao orbital: " + profile.orbitalInclinationDegrees.ToString("N2", culture) + "°");
            details.AppendLine("Excentricidade: " + profile.orbitalEccentricity.ToString("N3", culture));
        }

        details.AppendLine();
        details.Append("Valores de referencia; nao representam simulacao fisica em tempo real.");
        return details.ToString();
    }

    private static string FormatPressure(double pressureKPa, CultureInfo culture)
    {
        if (pressureKPa == 0)
            return "≈ 0";

        return pressureKPa < 0.01
            ? pressureKPa.ToString("0.###E+0", culture)
            : pressureKPa.ToString("N1", culture);
    }

    private void OnGUI()
    {
        GUIStyle titleStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = 20,
            fontStyle = FontStyle.Bold,
            normal = { textColor = Color.white }
        };

        GUIStyle normalStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = 13,
            wordWrap = true,
            normal = { textColor = new Color(0.82f, 0.88f, 1f) }
        };

        if (showingEarthBase)
        {
            GUIStyle facilityTitleStyle = new GUIStyle(normalStyle)
            {
                alignment = TextAnchor.MiddleCenter,
                fontSize = 14,
                fontStyle = FontStyle.Bold,
                normal = { textColor = new Color(1f, 0.79f, 0.28f) }
            };
            GUIStyle facilityPurposeStyle = new GUIStyle(normalStyle)
            {
                alignment = TextAnchor.MiddleCenter,
                fontSize = 10,
                normal = { textColor = Color.white }
            };
            GUIStyle facilityPanelStyle = new GUIStyle(GUI.skin.box)
            {
                normal = { background = GUI.skin.box.normal.background, textColor = Color.white },
                border = new RectOffset(2, 2, 2, 2)
            };

            GUI.Box(new Rect(12, 12, 340, 92), GUIContent.none);
            GUI.Label(new Rect(24, 20, 316, 28), "CENTRO ESPACIAL DA TERRA", titleStyle);
            GUI.Label(new Rect(24, 47, 316, 18), "Instalacoes iniciais - mapa demonstrativo", normalStyle);
            if (GUI.Button(new Rect(24, 68, 316, 28), "M - Abrir Sistema Solar"))
                ShowSolarSystem();

            GUI.Label(new Rect(24, Screen.height - 32, 800, 20),
                "RMB orbita a camera | MMB desloca | Roda aproxima/afasta | WASD move | M abre o Sistema Solar | Home reenquadra a base",
                normalStyle);

            if (earthSpaceCenter != null)
                earthSpaceCenter.DrawLabels(Camera.main, facilityTitleStyle, facilityPurposeStyle, facilityPanelStyle);

            return;
        }

        GUI.Box(new Rect(12, 12, 292, 160), GUIContent.none);
        GUI.Label(new Rect(24, 20, 270, 28), "SISTEMA SOLAR", titleStyle);

        GUI.Label(new Rect(24, 52, 260, 22), $"Tempo: {elapsedDays:0.0} dias simulados", normalStyle);
        GUI.Label(new Rect(24, 72, 260, 22), $"Velocidade: {timeLabels[timeIndex]}", normalStyle);

        if (GUI.Button(new Rect(24, 94, 78, 28), paused ? "Continuar" : "Pausar"))
            paused = !paused;

        if (GUI.Button(new Rect(108, 94, 78, 28), "<<"))
            timeIndex = Mathf.Max(0, timeIndex - 1);

        if (GUI.Button(new Rect(192, 94, 78, 28), ">>"))
            timeIndex = Mathf.Min(timeLabels.Length - 1, timeIndex + 1);

        if (GUI.Button(new Rect(24, 128, 246, 28), "M - Voltar a Base Terrestre"))
            ShowEarthBase();

        if (selectedBody != null)
        {
            Rect panelRect = new Rect(Screen.width - 360, 12, 348, Mathf.Min(Screen.height - 24, 540));
            GUI.Box(panelRect, GUIContent.none);
            GUI.Label(new Rect(panelRect.x + 12, panelRect.y + 8, panelRect.width - 24, 32), selectedName, titleStyle);

            Rect detailsRect = new Rect(
                panelRect.x + 12,
                panelRect.y + 48,
                panelRect.width - 24,
                Mathf.Max(80, panelRect.height - 122));
            string details = selectedProfileDetails ?? selectedDescription ?? string.Empty;
            float detailsHeight = normalStyle.CalcHeight(new GUIContent(details), detailsRect.width);
            Rect viewRect = new Rect(0, 0, detailsRect.width, Mathf.Max(detailsRect.height, detailsHeight));
            profileScrollPosition = GUI.BeginScrollView(detailsRect, profileScrollPosition, viewRect);
            GUI.Label(new Rect(0, 0, viewRect.width, viewRect.height), details, normalStyle);
            GUI.EndScrollView();

            GUI.Label(new Rect(panelRect.x + 12, panelRect.yMax - 68, panelRect.width - 24, 20),
                trackingSelected ? "Modo: rastreando corpo" : "Modo: camera livre", normalStyle);

            if (GUI.Button(new Rect(panelRect.x + 12, panelRect.yMax - 42, panelRect.width - 24, 30), "Centralizar no sistema"))
            {
                ResetCamera();
            }
        }

        GUI.Label(new Rect(24, Screen.height - 32, 420, 20),
            "LMB analisa | RMB orbita | MMB desloca | Scroll zoom | WASD/Setas move | F centra | E rastreia | C percorre | Home reset",
            normalStyle);

        DrawBodyLabels(normalStyle);
    }

    private void DrawBodyLabels(GUIStyle labelStyle)
    {
        Camera camera = Camera.main;
        if (camera == null)
            return;

        foreach (var body in bodies)
        {
            if (!bodyTransforms.TryGetValue(body.name, out Transform transform))
                continue;

            Vector3 viewport = camera.WorldToViewportPoint(transform.position);
            if (viewport.z <= 0f || viewport.x <= 0.02f || viewport.x >= 0.98f ||
                viewport.y <= 0.03f || viewport.y >= 0.97f)
                continue;

            float distance = Vector3.Distance(camera.transform.position, transform.position);
            if (distance > 180f)
                continue;

            float screenX = viewport.x * Screen.width;
            float screenY = (1f - viewport.y) * Screen.height;
            GUI.Label(new Rect(screenX + 8f, screenY - 10f, 100f, 22f), body.name, labelStyle);
        }
    }
}

public class PlanetClickData : MonoBehaviour
{
    public string displayName;
    public string description;
    public CelestialBodyProfile profile;

    public void Initialize(string bodyName, string bodyDescription, CelestialBodyProfile bodyProfile)
    {
        displayName = bodyName;
        description = bodyDescription;
        profile = bodyProfile;
    }
}
