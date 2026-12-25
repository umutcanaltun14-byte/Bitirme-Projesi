using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

public static class GameSettings
{
    public static readonly int[] FpsOptions = { 30, 60, 120, 144, -1 };
    private static readonly string[] PcQualityLabels = { "Düşük (Yüksek FPS)", "Orta (Dengeli PC)", "Yüksek (Ultra)" };

    public static event Action OnGraphicsQualityChanged;

    public static int QualityIndex { get; private set; } = 1; // Varsayilan: Orta (Dengeli PC)
    public static int FpsOptionIndex { get; private set; } = 1; // Varsayilan: 60 FPS
    public static int ResolutionIndex { get; private set; }
    public static bool FullScreen { get; private set; } = true;
    public static float MasterVolume { get; private set; } = 0.85f;
    public static float MouseSensitivity { get; private set; } = 0.15f;
    public static bool ShowFpsCounter { get; private set; } = true;

    private static List<Vector2Int> uniqueResolutions;
    private static bool initialized;

    public static IReadOnlyList<Vector2Int> Resolutions
    {
        get
        {
            EnsureInitialized();
            return uniqueResolutions;
        }
    }

    public static void EnsureInitialized()
    {
        if (initialized) return;
        initialized = true;

        BuildResolutionList();
        Load();
        ApplyAll();
    }

    private static void BuildResolutionList()
    {
        uniqueResolutions = new List<Vector2Int>();
        Resolution[] all = Screen.resolutions;

        for (int i = 0; i < all.Length; i++)
        {
            if (all[i].width < 1024 || all[i].height < 600) continue;
            Vector2Int res = new Vector2Int(all[i].width, all[i].height);
            if (!uniqueResolutions.Contains(res))
            {
                uniqueResolutions.Add(res);
            }
        }

        if (uniqueResolutions.Count == 0)
        {
            uniqueResolutions.Add(new Vector2Int(1280, 720));
            uniqueResolutions.Add(new Vector2Int(1920, 1080));
        }
    }

    private static void Load()
    {
        QualityIndex = Mathf.Clamp(PlayerPrefs.GetInt("Set_PcQuality", 1), 0, PcQualityLabels.Length - 1);
        FpsOptionIndex = Mathf.Clamp(PlayerPrefs.GetInt("Set_FpsIdx", 1), 0, FpsOptions.Length - 1);
        FullScreen = PlayerPrefs.GetInt("Set_FullScreen", 1) == 1;
        MasterVolume = Mathf.Clamp01(PlayerPrefs.GetFloat("Set_Volume", 0.85f));
        MouseSensitivity = Mathf.Clamp(PlayerPrefs.GetFloat("Set_Sens", 0.15f), 0.04f, 0.5f);
        ShowFpsCounter = PlayerPrefs.GetInt("Set_ShowFps", 1) == 1;

        int defaultResIdx = uniqueResolutions.Count - 1;
        for (int i = 0; i < uniqueResolutions.Count; i++)
        {
            if (uniqueResolutions[i].x == Screen.currentResolution.width &&
                uniqueResolutions[i].y == Screen.currentResolution.height)
            {
                defaultResIdx = i;
                break;
            }
        }
        ResolutionIndex = Mathf.Clamp(PlayerPrefs.GetInt("Set_ResIdx", defaultResIdx), 0, uniqueResolutions.Count - 1);
    }

    public static void Save()
    {
        PlayerPrefs.SetInt("Set_PcQuality", QualityIndex);
        PlayerPrefs.SetInt("Set_FpsIdx", FpsOptionIndex);
        PlayerPrefs.SetInt("Set_ResIdx", ResolutionIndex);
        PlayerPrefs.SetInt("Set_FullScreen", FullScreen ? 1 : 0);
        PlayerPrefs.SetFloat("Set_Volume", MasterVolume);
        PlayerPrefs.SetFloat("Set_Sens", MouseSensitivity);
        PlayerPrefs.SetInt("Set_ShowFps", ShowFpsCounter ? 1 : 0);
        PlayerPrefs.Save();
    }

    public static void ApplyAll()
    {
        ApplyPcGraphicsPreset();

        int targetFps = FpsOptions[FpsOptionIndex];
        QualitySettings.vSyncCount = 0;
        Application.targetFrameRate = targetFps;

        AudioListener.volume = MasterVolume;

#if !UNITY_EDITOR
        if (uniqueResolutions != null && uniqueResolutions.Count > 0)
        {
            Vector2Int res = uniqueResolutions[ResolutionIndex];
            Screen.SetResolution(res.x, res.y, FullScreen ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed);
        }
#endif
    }

    private static void ApplyPcGraphicsPreset()
    {
        // PC donanimina gore gercek URP olcekleme, golge mesafesi, MSAA ve LOD ayari!
        UniversalRenderPipelineAsset urp = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
        if (urp != null)
        {
            switch (QualityIndex)
            {
                case 0: // Dusuk (Eski Laptop / Dahili Ekran Karti -> Maksimum FPS!)
                    urp.renderScale = 0.80f;
                    urp.shadowDistance = 24f;
                    urp.msaaSampleCount = 1;
                    QualitySettings.lodBias = 0.85f;
                    QualitySettings.anisotropicFiltering = AnisotropicFiltering.Disable;
                    break;

                case 2: // Yuksek (Steam Ultra)
                    urp.renderScale = 1.0f;
                    urp.shadowDistance = 72f;
                    urp.msaaSampleCount = 4;
                    QualitySettings.lodBias = 2.0f;
                    QualitySettings.anisotropicFiltering = AnisotropicFiltering.ForceEnable;
                    break;

                default: // Orta (Dengeli PC)
                    urp.renderScale = 1.0f;
                    urp.shadowDistance = 48f;
                    urp.msaaSampleCount = 2;
                    QualitySettings.lodBias = 1.35f;
                    QualitySettings.anisotropicFiltering = AnisotropicFiltering.Enable;
                    break;
            }
        }
        OnGraphicsQualityChanged?.Invoke();
    }

    public static void StepQuality(int delta)
    {
        EnsureInitialized();
        int count = PcQualityLabels.Length;
        QualityIndex = (QualityIndex + delta + count) % count;
        ApplyPcGraphicsPreset();
        Save();
    }

    public static void StepFps(int delta)
    {
        EnsureInitialized();
        int count = FpsOptions.Length;
        FpsOptionIndex = (FpsOptionIndex + delta + count) % count;
        QualitySettings.vSyncCount = 0;
        Application.targetFrameRate = FpsOptions[FpsOptionIndex];
        Save();
    }

    public static void StepResolution(int delta)
    {
        EnsureInitialized();
        int count = uniqueResolutions.Count;
        if (count <= 0) return;
        ResolutionIndex = (ResolutionIndex + delta + count) % count;
        Vector2Int res = uniqueResolutions[ResolutionIndex];
        Screen.SetResolution(res.x, res.y, FullScreen ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed);
        Save();
    }

    public static void SetFullScreen(bool fullScreen)
    {
        EnsureInitialized();
        if (FullScreen == fullScreen) return;
        FullScreen = fullScreen;
        Vector2Int res = uniqueResolutions[ResolutionIndex];
        Screen.SetResolution(res.x, res.y, FullScreen ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed);
        Save();
    }

    public static void SetMasterVolume(float volume)
    {
        EnsureInitialized();
        MasterVolume = Mathf.Clamp01(volume);
        AudioListener.volume = MasterVolume;
    }

    public static void SetMouseSensitivity(float sens)
    {
        EnsureInitialized();
        MouseSensitivity = Mathf.Clamp(sens, 0.04f, 0.5f);
    }

    public static void SetShowFpsCounter(bool show)
    {
        EnsureInitialized();
        ShowFpsCounter = show;
        Save();
    }

    public static string GetQualityLabel()
    {
        EnsureInitialized();
        return PcQualityLabels[Mathf.Clamp(QualityIndex, 0, PcQualityLabels.Length - 1)];
    }

    public static string GetFpsLabel()
    {
        EnsureInitialized();
        int fps = FpsOptions[FpsOptionIndex];
        return fps <= 0 ? "Sınırsız" : fps + " FPS";
    }

    public static string GetResolutionLabel()
    {
        EnsureInitialized();
        Vector2Int res = uniqueResolutions[ResolutionIndex];
        return res.x + " x " + res.y;
    }
}
