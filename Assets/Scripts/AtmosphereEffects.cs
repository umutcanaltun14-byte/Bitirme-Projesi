using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

public enum WeatherParticleType
{
    None,
    GoldenDust,
    Fireflies,
    Rain,
    WindStreaks,
    CrystalSpores,
    Embers
}

public class AtmosphereEffects : MonoBehaviour
{
    public Color skyColor = new Color(0.55f, 0.76f, 0.96f);
    public Color ambientColor = new Color(0.45f, 0.50f, 0.58f);
    public bool useSolidSkyColor = true;
    public WeatherParticleType weatherType = WeatherParticleType.None;
    public Light[] flickeringLights;

    private float[] baseIntensities;
    private Transform weatherRoot;
    private Camera mainCam;
    private Volume postVolume;
    private VolumeProfile runtimeProfile;
    private Bloom cachedBloom;

    void Start()
    {
        ApplyCameraAndAmbient();
        SetupUrpPostProcessing();
        ApplyQualityToPostFx();
        GameSettings.OnGraphicsQualityChanged += ApplyQualityToPostFx;
        CacheFlickerLights();
        BuildWeatherParticles();
    }

    void OnDestroy()
    {
        GameSettings.OnGraphicsQualityChanged -= ApplyQualityToPostFx;
        if (runtimeProfile != null) Destroy(runtimeProfile);
    }

    private void ApplyQualityToPostFx()
    {
        bool lowMode = GameSettings.QualityIndex == 0;
        if (cachedBloom != null) cachedBloom.active = !lowMode;
        if (mainCam != null)
        {
            UniversalAdditionalCameraData camData = mainCam.GetComponent<UniversalAdditionalCameraData>();
            if (camData != null)
            {
                camData.renderPostProcessing = true;
                camData.antialiasing = lowMode ? AntialiasingMode.None : AntialiasingMode.FastApproximateAntialiasing;
            }
        }
    }

    private void ApplyCameraAndAmbient()
    {
        RenderSettings.skybox = null;
        // Duz tek-renk golge yerine 3 katmanli (Gokyuzu + Ufuk + Zemin yansimasi) sinematik aydinlatma!
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = Color.Lerp(ambientColor, skyColor, 0.45f) * 1.15f;
        RenderSettings.ambientEquatorColor = ambientColor * 0.95f;
        RenderSettings.ambientGroundColor = ambientColor * 0.52f;

        mainCam = Camera.main;
        if (mainCam != null)
        {
            if (useSolidSkyColor)
            {
                mainCam.clearFlags = CameraClearFlags.SolidColor;
                mainCam.backgroundColor = skyColor;
            }
            UniversalAdditionalCameraData camData = mainCam.GetComponent<UniversalAdditionalCameraData>();
            if (camData != null)
            {
                camData.renderPostProcessing = true;
                camData.antialiasing = AntialiasingMode.FastApproximateAntialiasing;
            }
        }
    }

    private void SetupUrpPostProcessing()
    {
        if (FindAnyObjectByType<Volume>() != null) return;

        GameObject volObj = new GameObject("URP_GlobalPostFX");
        volObj.transform.SetParent(transform, false);
        postVolume = volObj.AddComponent<Volume>();
        postVolume.isGlobal = true;
        postVolume.priority = 10f;

        runtimeProfile = ScriptableObject.CreateInstance<VolumeProfile>();

        // 1) ACES Filmic Tonemapping — sinematik renk derinligi ve isik kontrast dengesi!
        Tonemapping tm = runtimeProfile.Add<Tonemapping>(true);
        tm.mode.Override(TonemappingMode.ACES);

        // 2) Bloom — sadece gercek HDR parlayan lazer, kristal, lav, mesale ve hologramlar parlar (beyaz mermer asla parlayip kaybolmaz!)
        cachedBloom = runtimeProfile.Add<Bloom>(true);
        cachedBloom.threshold.Override(1.32f);
        cachedBloom.intensity.Override(0.36f);
        cachedBloom.scatter.Override(0.62f);

        // 3) Color Adjustments — canli renk doygunlugu ve net kontrast
        ColorAdjustments colorAdj = runtimeProfile.Add<ColorAdjustments>(true);
        colorAdj.contrast.Override(10f);
        colorAdj.saturation.Override(11f);

        // 4) Hafif sinematik kenar Vignette
        Vignette vig = runtimeProfile.Add<Vignette>(true);
        vig.intensity.Override(0.15f);
        vig.smoothness.Override(0.42f);

        postVolume.profile = runtimeProfile;
    }

    private void CacheFlickerLights()
    {
        if (flickeringLights == null || flickeringLights.Length == 0) return;
        baseIntensities = new float[flickeringLights.Length];
        for (int i = 0; i < flickeringLights.Length; i++)
        {
            baseIntensities[i] = flickeringLights[i] != null ? flickeringLights[i].intensity : 1f;
        }
    }

    private void BuildWeatherParticles()
    {
        if (weatherType == WeatherParticleType.None) return;

        GameObject fx = new GameObject("HavaDurumuFX_" + weatherType);
        weatherRoot = fx.transform;

        ParticleSystem ps = fx.AddComponent<ParticleSystem>();
        var main = ps.main;
        var emission = ps.emission;
        var shape = ps.shape;
        var vel = ps.velocityOverLifetime;
        var renderer = ps.GetComponent<ParticleSystemRenderer>();

        main.loop = true;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        shape.shapeType = ParticleSystemShapeType.Box;

        Shader particleShader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
        if (particleShader == null) particleShader = Shader.Find("Particles/Standard Unlit");
        if (particleShader == null) particleShader = Shader.Find("Sprites/Default");

        Material mat = new Material(particleShader);
        Color pCol = Color.white;

        switch (weatherType)
        {
            case WeatherParticleType.Rain:
                main.startLifetime = 1.35f;
                main.startSpeed = 0f;
                main.startSize = 0.08f;
                main.maxParticles = 450;
                pCol = new Color(0.72f, 0.86f, 0.98f, 0.55f);
                emission.rateOverTime = 260f;
                shape.scale = new Vector3(32f, 1f, 32f);
                vel.enabled = true;
                vel.x = -1.5f;
                vel.y = -24f;
                vel.z = -1.0f;
                renderer.renderMode = ParticleSystemRenderMode.Stretch;
                renderer.lengthScale = 6.5f;
                break;

            case WeatherParticleType.Fireflies:
                main.startLifetime = 4.5f;
                main.startSpeed = 0.45f;
                main.startSize = 0.14f;
                main.maxParticles = 140;
                pCol = new Color(0.75f, 1f, 0.38f, 0.92f);
                emission.rateOverTime = 28f;
                shape.scale = new Vector3(36f, 10f, 36f);
                vel.enabled = true;
                vel.y = 0.25f;
                break;

            case WeatherParticleType.Embers:
                main.startLifetime = 3.2f;
                main.startSpeed = 0.5f;
                main.startSize = 0.13f;
                main.maxParticles = 180;
                pCol = new Color(1f, 0.46f, 0.12f, 0.95f);
                emission.rateOverTime = 45f;
                shape.scale = new Vector3(38f, 4f, 38f);
                vel.enabled = true;
                vel.x = 0.8f;
                vel.y = 3.2f;
                vel.z = 0.4f;
                break;

            case WeatherParticleType.CrystalSpores:
                main.startLifetime = 5.0f;
                main.startSpeed = 0.25f;
                main.startSize = 0.14f;
                main.maxParticles = 140;
                pCol = new Color(0.28f, 0.95f, 1f, 0.85f);
                emission.rateOverTime = 26f;
                shape.scale = new Vector3(34f, 12f, 34f);
                vel.enabled = true;
                vel.y = 0.35f;
                break;

            case WeatherParticleType.WindStreaks:
                main.startLifetime = 1.6f;
                main.startSpeed = 0f;
                main.startSize = 0.10f;
                main.maxParticles = 160;
                pCol = new Color(0.85f, 0.95f, 1f, 0.42f);
                emission.rateOverTime = 75f;
                shape.scale = new Vector3(38f, 14f, 38f);
                vel.enabled = true;
                vel.x = 14f;
                vel.y = -0.5f;
                vel.z = 4f;
                renderer.renderMode = ParticleSystemRenderMode.Stretch;
                renderer.lengthScale = 5.5f;
                break;

            default: // GoldenDust
                main.startLifetime = 4.8f;
                main.startSpeed = 0.2f;
                main.startSize = 0.11f;
                main.maxParticles = 110;
                pCol = new Color(1f, 0.92f, 0.55f, 0.72f);
                emission.rateOverTime = 22f;
                shape.scale = new Vector3(34f, 10f, 34f);
                vel.enabled = true;
                vel.y = 0.25f;
                break;
        }

        main.startColor = pCol;
        if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", pCol);
        if (mat.HasProperty("_Color")) mat.SetColor("_Color", pCol);
        renderer.sharedMaterial = mat;
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        renderer.receiveShadows = false;
    }

    void Update()
    {
        if (mainCam == null) mainCam = Camera.main;
        if (weatherRoot != null && mainCam != null)
        {
            float yOff = weatherType == WeatherParticleType.Rain ? 18f
                       : (weatherType == WeatherParticleType.Embers ? -2f : 4f);
            weatherRoot.position = mainCam.transform.position + Vector3.up * yOff;
        }

        if (flickeringLights != null && baseIntensities != null)
        {
            float t = Time.time;
            for (int i = 0; i < flickeringLights.Length; i++)
            {
                if (flickeringLights[i] == null) continue;
                float n = Mathf.Sin(t * 7.5f + i * 2.1f) * 0.08f + Mathf.Sin(t * 17.3f + i * 4.7f) * 0.05f;
                flickeringLights[i].intensity = baseIntensities[i] * (1f + n);
            }
        }
    }
}
