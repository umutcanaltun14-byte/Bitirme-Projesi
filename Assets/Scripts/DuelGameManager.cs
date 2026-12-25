using UnityEngine;

public enum GameScreenState
{
    MainMenu,
    LevelSelect,
    DifficultySelect,
    HowToPlay,
    Settings,
    Playing,
    Paused,
    LevelComplete,
    GameOver
}

public class DuelGameManager : MonoBehaviour
{
    [Header("Bolum Ayarlari")]
    public int levelNumber = 1;
    public string nextLevelSceneName = "";
    public Transform startPoint;
    public float fallResetY = -10f;
    public bool fallKillsPlayer = false;

    [Header("Baglantilar")]
    public FirstPersonController playerController;
    public HitscanWeapon playerWeapon;
    public HealthComponent playerHealth;
    public BotController botController;
    public HealthComponent botHealth;

    public GameScreenState CurrentState { get; private set; } = GameScreenState.MainMenu;
    public BotDifficulty SelectedDifficulty => selectedDifficulty;
    public bool IsPlaying => CurrentState == GameScreenState.Playing;
    public bool gameOver => CurrentState == GameScreenState.GameOver || CurrentState == GameScreenState.LevelComplete;

    public int TotalBotCount
    {
        get
        {
            if (allBots != null && allBots.Length > 0) return allBots.Length;
            return botHealth != null ? 1 : 0;
        }
    }

    public int AliveBotCount
    {
        get
        {
            if (allBots != null && allBots.Length > 0)
            {
                int alive = 0;
                for (int i = 0; i < allBots.Length; i++)
                {
                    if (allBots[i] == null || allBots[i].isPracticeDummy) continue;
                    HealthComponent h = (allBotHealths != null && i < allBotHealths.Length) ? allBotHealths[i] : null;
                    if (h != null && h.currentHealth > 0 && allBots[i].gameObject.activeInHierarchy) alive++;
                }
                return alive;
            }
            return (botHealth != null && botHealth.currentHealth > 0 && botHealth.gameObject.activeInHierarchy) ? 1 : 0;
        }
    }

    public bool AreAllBotsEliminated()
    {
        if (levelNumber == 0) return true;
        return AliveBotCount <= 0;
    }

    private static BotDifficulty persistedDifficulty = BotDifficulty.Medium;
    private static bool autoStartOnNextSceneLoad = false;
    private static string pendingSceneToLoad = "";

    private GameScreenState settingsReturnState = GameScreenState.MainMenu;
    private BotDifficulty selectedDifficulty = BotDifficulty.Medium;
    private string resultText = "";
    private float damageFlashAlpha;
    private float headshotNoticeTimer;
    private string pickupNoticeText = "";
    private float pickupNoticeTimer;
    private WeaponPickup[] weaponPickups;
    private AmmoPickup[] ammoPickups;
    private HealthPickup[] healthPickups;
    private Zipline[] ziplines;
    private BotController[] allBots;
    private HealthComponent[] allBotHealths;

    // Canli FPS sayaci
    private float fpsTimer;
    private int fpsFrames;
    private int displayedFps;

    // UI dokulari ve stilleri
    private Texture2D menuBgTexture;
    private Texture2D whiteTex;
    private Texture2D panelTex;
    private Texture2D leftGradientTex;
    private Texture2D hudPillTex;
    private Texture2D buttonTex;
    private Texture2D buttonHoverTex;
    private Texture2D accentBtnTex;
    private Texture2D accentHoverTex;
    private bool stylesReady;

    private GUIStyle titleStyle;
    private GUIStyle heroTitleStyle;
    private GUIStyle subtitleStyle;
    private GUIStyle heroSubtitleStyle;
    private GUIStyle bodyStyle;
    private GUIStyle labelLeftStyle;
    private GUIStyle valueCenterStyle;
    private GUIStyle buttonStyle;
    private GUIStyle accentButtonStyle;
    private GUIStyle smallButtonStyle;
    private GUIStyle fpsStyle;
    private GUIStyle hudLeftStyle;
    private GUIStyle hudRightStyle;
    private GUIStyle bossLabelStyle;
    private GUIStyle diffHeaderStyle;
    private GUIStyle headshotStyle;
    private GUIStyle pickupStyle;
    private GUIStyle hintStyle;
    private GUIStyle miniLabelStyle;
    private GUIStyle invStyle;
    private GUIStyle ammoStyle;
    private GUIStyle badgeStyle;
    private GUIStyle verStyle;
    private GUIStyle volLabelStyle;
    private GUIStyle resTitleStyle;
    private GUIStyle miniHintStyle;
    private readonly System.Text.StringBuilder invBuilder = new System.Text.StringBuilder(128);

    private bool IsOnStandaloneTitleFlow =>
        CurrentState == GameScreenState.MainMenu ||
        CurrentState == GameScreenState.LevelSelect ||
        CurrentState == GameScreenState.DifficultySelect ||
        CurrentState == GameScreenState.HowToPlay ||
        (CurrentState == GameScreenState.Settings && settingsReturnState == GameScreenState.MainMenu);

    void Awake()
    {
        GameSettings.EnsureInitialized();

        if (playerWeapon == null && playerController != null)
        {
            playerWeapon = playerController.GetComponent<HitscanWeapon>();
        }
        weaponPickups = FindObjectsByType<WeaponPickup>(FindObjectsInactive.Include);
        ammoPickups = FindObjectsByType<AmmoPickup>(FindObjectsInactive.Include);
        healthPickups = FindObjectsByType<HealthPickup>(FindObjectsInactive.Include);
        ziplines = FindObjectsByType<Zipline>(FindObjectsInactive.Include);
        allBots = FindObjectsByType<BotController>(FindObjectsInactive.Include);

        allBotHealths = new HealthComponent[allBots.Length];
        for (int i = 0; i < allBots.Length; i++)
        {
            allBotHealths[i] = allBots[i] != null ? allBots[i].GetComponent<HealthComponent>() : null;
        }

        // StartPoint varsa oyuncunun dogus noktasini oraya bagla
        if (playerController != null && startPoint != null)
        {
            playerController.SetSpawnPoint(startPoint.position, startPoint.rotation);
        }

        menuBgTexture = Resources.Load<Texture2D>("BodoslamaMenuBg");
        if (menuBgTexture == null) menuBgTexture = Resources.Load<Texture2D>("MainMenuBg");
        whiteTex = MakeTex(Color.white);
        panelTex = MakeTex(new Color(0.04f, 0.06f, 0.11f, 0.90f));
        hudPillTex = MakeTex(new Color(0.03f, 0.05f, 0.10f, 0.64f));
        leftGradientTex = MakeHorizontalGradientTex(new Color(0.02f, 0.04f, 0.08f, 0.92f), new Color(0.02f, 0.04f, 0.08f, 0.0f));
        buttonTex = MakeFramedButtonTex(new Color(0.08f, 0.12f, 0.19f, 0.90f), new Color(0.05f, 0.08f, 0.14f, 0.94f), new Color(0.28f, 0.42f, 0.60f, 0.42f), new Color(0.18f, 0.72f, 0.96f, 0.35f));
        buttonHoverTex = MakeFramedButtonTex(new Color(0.14f, 0.56f, 0.94f, 0.98f), new Color(0.08f, 0.40f, 0.78f, 0.98f), new Color(0.55f, 0.90f, 1.0f, 0.90f), new Color(1.0f, 0.84f, 0.28f, 1.0f));
        accentBtnTex = MakeFramedButtonTex(new Color(0.08f, 0.42f, 0.78f, 0.98f), new Color(0.06f, 0.30f, 0.62f, 0.98f), new Color(0.42f, 0.86f, 1.0f, 0.85f), new Color(0.24f, 0.94f, 1.0f, 1.0f));
        accentHoverTex = buttonHoverTex;
    }

    void Start()
    {
        if (playerController != null && startPoint != null)
        {
            playerController.SetSpawnPoint(startPoint.position, startPoint.rotation);
        }

        if (autoStartOnNextSceneLoad)
        {
            autoStartOnNextSceneLoad = false;
            StartMatch(persistedDifficulty);
        }
        else
        {
            EnterMainMenu();
        }
    }

    void OnEnable()
    {
        if (playerHealth != null) playerHealth.OnDied += HandleDeath;
        if (allBotHealths != null && allBotHealths.Length > 0)
        {
            for (int i = 0; i < allBotHealths.Length; i++)
            {
                if (allBotHealths[i] != null) allBotHealths[i].OnDied += HandleDeath;
            }
        }
        else if (botHealth != null)
        {
            botHealth.OnDied += HandleDeath;
        }
    }

    void OnDisable()
    {
        if (playerHealth != null) playerHealth.OnDied -= HandleDeath;
        if (allBotHealths != null && allBotHealths.Length > 0)
        {
            for (int i = 0; i < allBotHealths.Length; i++)
            {
                if (allBotHealths[i] != null) allBotHealths[i].OnDied -= HandleDeath;
            }
        }
        else if (botHealth != null)
        {
            botHealth.OnDied -= HandleDeath;
        }

        Time.timeScale = 1f;
        SetCursorLocked(false);
    }

    void OnDestroy()
    {
        DestroyTex(whiteTex);
        DestroyTex(panelTex);
        DestroyTex(leftGradientTex);
        DestroyTex(hudPillTex);
        DestroyTex(buttonTex);
        DestroyTex(buttonHoverTex);
        DestroyTex(accentBtnTex);
        if (accentHoverTex != null && accentHoverTex != buttonHoverTex) DestroyTex(accentHoverTex);
    }

    private static Texture2D MakeTex(Color color)
    {
        Texture2D tex = new Texture2D(1, 1, TextureFormat.RGBA32, false);
        tex.SetPixel(0, 0, color);
        tex.Apply();
        return tex;
    }

    private static Texture2D MakeHorizontalGradientTex(Color leftCol, Color rightCol)
    {
        const int w = 256;
        Texture2D tex = new Texture2D(w, 1, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        for (int x = 0; x < w; x++)
        {
            float t = x / (float)(w - 1);
            // Sol %45 koyu okunakli cam, sonra yumusakca seffaflasir (sag 3D sahneyi hic kapatmaz!)
            float fade = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((t - 0.36f) / 0.64f));
            tex.SetPixel(x, 0, Color.Lerp(leftCol, rightCol, fade));
        }
        tex.Apply();
        return tex;
    }

    private static Texture2D MakeFramedButtonTex(Color topCol, Color botCol, Color borderCol, Color leftAccentCol)
    {
        const int w = 64, h = 32;
        Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        for (int y = 0; y < h; y++)
        {
            float ty = y / (float)(h - 1);
            Color fill = Color.Lerp(botCol, topCol, ty);
            for (int x = 0; x < w; x++)
            {
                Color c = fill;
                if (x < 3) c = leftAccentCol;
                else if (y == 0 || y == h - 1 || x == w - 1) c = borderCol;
                tex.SetPixel(x, y, c);
            }
        }
        tex.Apply();
        return tex;
    }

    private static void DestroyTex(Texture2D tex)
    {
        if (tex != null) Destroy(tex);
    }

    public void TriggerPlayerDamageFlash()
    {
        damageFlashAlpha = 0.42f;
    }

    public void TriggerHeadshotNotice()
    {
        headshotNoticeTimer = 0.9f;
    }

    public void TriggerPickupNotice(string text)
    {
        pickupNoticeText = text;
        pickupNoticeTimer = 2.2f;
    }

    private void SetCursorLocked(bool locked)
    {
        Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
        Cursor.visible = !locked;
    }

    public void EnterMainMenu()
    {
        CurrentState = GameScreenState.MainMenu;
        Time.timeScale = 0f;
        damageFlashAlpha = 0f;
        SetCursorLocked(false);
        ResetActorsOnly();
    }

    public void StartMatch(BotDifficulty difficulty)
    {
        selectedDifficulty = difficulty;
        persistedDifficulty = difficulty;

        if (allBots != null && allBots.Length > 0)
        {
            for (int i = 0; i < allBots.Length; i++)
            {
                if (allBots[i] != null) allBots[i].ApplyDifficulty(difficulty);
            }
        }
        else if (botController != null)
        {
            botController.ApplyDifficulty(difficulty);
        }

        resultText = "";
        damageFlashAlpha = 0f;
        ResetActorsOnly();

        CurrentState = GameScreenState.Playing;
        Time.timeScale = 1f;
        SetCursorLocked(true);
    }

    public void RestartMatch()
    {
        StartMatch(selectedDifficulty);
    }

    public void PauseGame()
    {
        CurrentState = GameScreenState.Paused;
        Time.timeScale = 0f;
        SetCursorLocked(false);
    }

    public void ResumeGame()
    {
        GameSettings.Save();
        CurrentState = GameScreenState.Playing;
        Time.timeScale = 1f;
        SetCursorLocked(true);
    }

    private void ResetActorsOnly()
    {
        if (playerHealth != null) playerHealth.ResetHealth();
        if (playerController != null) playerController.ResetController();
        if (playerWeapon != null) playerWeapon.ResetWeaponState(selectedDifficulty);

        if (weaponPickups != null)
        {
            for (int i = 0; i < weaponPickups.Length; i++)
            {
                if (weaponPickups[i] != null) weaponPickups[i].ResetPickup();
            }
        }

        if (ammoPickups != null)
        {
            for (int i = 0; i < ammoPickups.Length; i++)
            {
                if (ammoPickups[i] != null) ammoPickups[i].ResetPickup();
            }
        }

        if (healthPickups != null)
        {
            for (int i = 0; i < healthPickups.Length; i++)
            {
                if (healthPickups[i] != null) healthPickups[i].ResetPickup();
            }
        }

        if (ziplines != null)
        {
            for (int i = 0; i < ziplines.Length; i++)
            {
                if (ziplines[i] != null) ziplines[i].ResetZipline();
            }
        }

        // Yeniden baslatinca havada kalan tum boss mermi/dalgalarini temizle
        BossProjectile[] oldProjs = FindObjectsByType<BossProjectile>(FindObjectsInactive.Include);
        for (int i = 0; i < oldProjs.Length; i++)
        {
            if (oldProjs[i] != null) Destroy(oldProjs[i].gameObject);
        }

        if (allBots != null && allBots.Length > 0)
        {
            for (int i = 0; i < allBots.Length; i++)
            {
                if (allBots[i] == null) continue;
                allBots[i].gameObject.SetActive(true);
                if (allBotHealths != null && i < allBotHealths.Length && allBotHealths[i] != null)
                {
                    allBotHealths[i].ResetHealth();
                }
                allBots[i].ResetBot();
            }
        }
        else
        {
            if (botHealth != null)
            {
                botHealth.gameObject.SetActive(true);
                botHealth.ResetHealth();
            }
            if (botController != null)
            {
                botController.ResetBot();
            }
        }
    }

    private void HandleDeath(HealthComponent deadUnit)
    {
        if (CurrentState != GameScreenState.Playing) return;

        if (deadUnit == playerHealth)
        {
            CurrentState = GameScreenState.GameOver;
            Time.timeScale = 0f;
            SetCursorLocked(false);
            if (string.IsNullOrEmpty(resultText)) resultText = "ELENDİN";
        }
        else if (deadUnit != null)
        {
            BotController deadBot = deadUnit.GetComponent<BotController>();
            if (deadBot != null) deadBot.TriggerDeathSequence();
            else deadUnit.gameObject.SetActive(false);

            if (levelNumber > 0 && AliveBotCount <= 0)
            {
                TriggerPickupNotice("TÜM BOTLAR TEMİZLENDİ! Bitiş Kapısı Açıldı!");
            }
        }
    }

    public void HandleLevelCompleted()
    {
        if (CurrentState != GameScreenState.Playing) return;

        SaveProgress.MarkLevelCompleted(UnityEngine.SceneManagement.SceneManager.GetActiveScene().name);
        CurrentState = GameScreenState.LevelComplete;
        Time.timeScale = 0f;
        SetCursorLocked(false);
    }

    public void LoadSceneWithDifficulty(string sceneName, BotDifficulty difficulty)
    {
        selectedDifficulty = difficulty;
        persistedDifficulty = difficulty;
        string currentScene = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
        if (string.IsNullOrEmpty(sceneName) || sceneName == currentScene)
        {
            StartMatch(difficulty);
            return;
        }
        autoStartOnNextSceneLoad = true;
        Time.timeScale = 1f;
        UnityEngine.SceneManagement.SceneManager.LoadScene(sceneName);
    }

    public void LoadNextLevel()
    {
        if (!string.IsNullOrEmpty(nextLevelSceneName))
        {
            persistedDifficulty = selectedDifficulty;
            autoStartOnNextSceneLoad = true;
            Time.timeScale = 1f;
            UnityEngine.SceneManagement.SceneManager.LoadScene(nextLevelSceneName);
        }
        else
        {
            RestartMatch();
        }
    }

    void Update()
    {
        fpsFrames++;
        fpsTimer += Time.unscaledDeltaTime;
        if (fpsTimer >= 0.4f)
        {
            displayedFps = Mathf.RoundToInt(fpsFrames / fpsTimer);
            fpsFrames = 0;
            fpsTimer = 0f;
        }

        if (damageFlashAlpha > 0f)
        {
            damageFlashAlpha = Mathf.MoveTowards(damageFlashAlpha, 0f, Time.unscaledDeltaTime * 1.4f);
        }

        if (headshotNoticeTimer > 0f)
        {
            headshotNoticeTimer = Mathf.Max(0f, headshotNoticeTimer - Time.unscaledDeltaTime);
        }

        if (pickupNoticeTimer > 0f)
        {
            pickupNoticeTimer = Mathf.Max(0f, pickupNoticeTimer - Time.unscaledDeltaTime);
        }

        if (DuelInput.GetEscapeDown())
        {
            switch (CurrentState)
            {
                case GameScreenState.Playing:
                    PauseGame();
                    break;
                case GameScreenState.Paused:
                    ResumeGame();
                    break;
                case GameScreenState.Settings:
                    GameSettings.Save();
                    CurrentState = settingsReturnState;
                    break;
                case GameScreenState.LevelSelect:
                case GameScreenState.DifficultySelect:
                case GameScreenState.HowToPlay:
                    CurrentState = GameScreenState.MainMenu;
                    break;
            }
        }

        if (CurrentState == GameScreenState.Playing && playerController != null &&
            playerController.transform.position.y < fallResetY)
        {
            if (fallKillsPlayer && playerHealth != null)
            {
                resultText = "AŞAĞI DÜŞTÜN!";
                playerHealth.TakeDamage(999);
            }
            else
            {
                playerController.RespawnAtStart();
            }
        }

        if ((CurrentState == GameScreenState.GameOver || CurrentState == GameScreenState.LevelComplete) &&
            DuelInput.GetRestartDown())
        {
            RestartMatch();
        }
    }

    private void EnsureStyles()
    {
        if (stylesReady) return;
        stylesReady = true;

        titleStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = 30,
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.MiddleCenter
        };
        titleStyle.normal.textColor = Color.white;

        heroTitleStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = 34,
            fontStyle = FontStyle.Bold,
            wordWrap = false,
            alignment = TextAnchor.MiddleLeft
        };
        heroTitleStyle.normal.textColor = Color.white;

        subtitleStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = 15,
            alignment = TextAnchor.MiddleCenter
        };
        subtitleStyle.normal.textColor = new Color(0.75f, 0.80f, 0.88f);

        heroSubtitleStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = 16,
            alignment = TextAnchor.MiddleLeft
        };
        heroSubtitleStyle.normal.textColor = new Color(0.70f, 0.84f, 0.98f);

        bodyStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = 16,
            wordWrap = true,
            alignment = TextAnchor.UpperLeft
        };
        bodyStyle.normal.textColor = new Color(0.90f, 0.92f, 0.96f);

        labelLeftStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = 16,
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.MiddleLeft
        };
        labelLeftStyle.normal.textColor = Color.white;

        valueCenterStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = 15,
            alignment = TextAnchor.MiddleCenter
        };
        valueCenterStyle.normal.textColor = new Color(0.85f, 0.92f, 1f);

        buttonStyle = new GUIStyle(GUI.skin.button)
        {
            fontSize = 18,
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.MiddleCenter
        };
        // Tum menulerde ve zorluk seciminde tum butonlar ayni renk; sadece fare uzerine gelinen buton mavi yanar!
        buttonStyle.normal.background = buttonTex;
        buttonStyle.hover.background = accentHoverTex;
        buttonStyle.active.background = accentBtnTex;
        buttonStyle.normal.textColor = Color.white;
        buttonStyle.hover.textColor = Color.white;
        buttonStyle.active.textColor = Color.white;

        accentButtonStyle = new GUIStyle(buttonStyle);

        smallButtonStyle = new GUIStyle(buttonStyle)
        {
            fontSize = 16
        };

        // Tum HUD & Menu stilleri bir kez olusturulur (OnGUI icinde SIFIR GC / SIFIR takilma!)
        fpsStyle = new GUIStyle(GUI.skin.label) { fontSize = 14, fontStyle = FontStyle.Bold, alignment = TextAnchor.UpperCenter };
        fpsStyle.normal.textColor = new Color(0.55f, 1f, 0.55f);

        hudLeftStyle = new GUIStyle(GUI.skin.label) { fontSize = 22, fontStyle = FontStyle.Bold };
        hudLeftStyle.normal.textColor = Color.white;

        hudRightStyle = new GUIStyle(hudLeftStyle) { alignment = TextAnchor.UpperRight };

        bossLabelStyle = new GUIStyle(GUI.skin.label) { fontSize = 15, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
        bossLabelStyle.normal.textColor = new Color(1f, 0.34f, 0.28f);

        diffHeaderStyle = new GUIStyle(GUI.skin.label) { fontSize = 16, fontStyle = FontStyle.Bold, alignment = TextAnchor.UpperCenter };
        diffHeaderStyle.normal.textColor = new Color(0.95f, 0.85f, 0.45f);

        headshotStyle = new GUIStyle(GUI.skin.label) { fontSize = 22, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
        pickupStyle = new GUIStyle(GUI.skin.label) { fontSize = 20, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };

        hintStyle = new GUIStyle(GUI.skin.label) { fontSize = 14, alignment = TextAnchor.LowerCenter };
        hintStyle.normal.textColor = new Color(0.88f, 0.88f, 0.88f);

        miniLabelStyle = new GUIStyle(GUI.skin.label) { fontSize = 12, fontStyle = FontStyle.Bold };
        invStyle = new GUIStyle(GUI.skin.label) { fontSize = 13, fontStyle = FontStyle.Bold, alignment = TextAnchor.LowerRight };
        invStyle.normal.textColor = new Color(0.80f, 0.90f, 1f, 0.92f);

        ammoStyle = new GUIStyle(GUI.skin.label) { fontSize = 21, fontStyle = FontStyle.Bold, alignment = TextAnchor.LowerRight };
        badgeStyle = new GUIStyle(GUI.skin.label) { fontSize = 12, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleLeft };
        badgeStyle.normal.textColor = new Color(1.0f, 0.82f, 0.34f, 0.95f);

        verStyle = new GUIStyle(GUI.skin.label) { fontSize = 12, alignment = TextAnchor.MiddleLeft };
        verStyle.normal.textColor = new Color(0.68f, 0.78f, 0.90f, 0.86f);

        volLabelStyle = new GUIStyle(labelLeftStyle) { fontSize = 15 };
        resTitleStyle = new GUIStyle(titleStyle);
        miniHintStyle = new GUIStyle(subtitleStyle) { fontSize = 12 };
        miniHintStyle.normal.textColor = new Color(0.58f, 0.66f, 0.78f, 0.85f);
    }

    void OnGUI()
    {
        EnsureStyles();

        // 1) Sabit Acilis / Ana Menu Ekrani (3D sahneyi tamamen kapatir)
        if (IsOnStandaloneTitleFlow)
        {
            DrawStandaloneMenuBackground();

            switch (CurrentState)
            {
                case GameScreenState.MainMenu:
                    DrawMainMenu();
                    break;
                case GameScreenState.LevelSelect:
                    DrawLevelSelectMenu();
                    break;
                case GameScreenState.DifficultySelect:
                    DrawDifficultyMenu();
                    break;
                case GameScreenState.HowToPlay:
                    DrawHowToPlayMenu();
                    break;
                case GameScreenState.Settings:
                    DrawSettingsMenu();
                    break;
            }
            return;
        }

        // 2) Oyun ici darbe parlamasi
        if (damageFlashAlpha > 0.005f && whiteTex != null)
        {
            Color prev = GUI.color;
            GUI.color = new Color(0.95f, 0.12f, 0.12f, damageFlashAlpha);
            GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), whiteTex);
            GUI.color = prev;
        }

        // 3) Oyun ici HUD (Oyun sonu ekranlarinda sade gorunum icin gizlenir)
        if (CurrentState == GameScreenState.Playing || CurrentState == GameScreenState.Paused || CurrentState == GameScreenState.Settings)
        {
            DrawGameplayHud();

            if (GameSettings.ShowFpsCounter)
            {
                GUI.Label(new Rect(Screen.width * 0.5f - 60, 44, 120, 22), "FPS: " + displayedFps, fpsStyle);
            }
        }

        // 4) Oyun ici Duraklatma / Ayarlar / Oyun Bitti ekranlari
        switch (CurrentState)
        {
            case GameScreenState.Paused:
                DrawDimBackdrop(0.62f);
                DrawPauseMenu();
                break;

            case GameScreenState.Settings:
                DrawDimBackdrop(0.66f);
                DrawSettingsMenu();
                break;

            case GameScreenState.LevelComplete:
                DrawDimBackdrop(0.64f);
                DrawLevelCompleteMenu();
                break;

            case GameScreenState.GameOver:
                DrawDimBackdrop(0.64f);
                DrawGameOverMenu();
                break;
        }
    }

    private void DrawStandaloneMenuBackground()
    {
        Rect full = new Rect(0, 0, Screen.width, Screen.height);

        if (menuBgTexture != null)
        {
            GUI.DrawTexture(full, menuBgTexture, ScaleMode.ScaleAndCrop);
            // Gorselin canliligini koruyarak cok hafif sinematik kontrast katmani
            if (CurrentState != GameScreenState.MainMenu)
            {
                DrawDimBackdrop(0.35f);
            }
        }
        else
        {
            Color prev = GUI.color;
            GUI.color = new Color(0.07f, 0.09f, 0.14f, 1f);
            GUI.DrawTexture(full, whiteTex);
            GUI.color = prev;
        }
    }

    private void DrawGameplayHud()
    {
        if (playerHealth != null)
        {
            if (hudPillTex != null) GUI.DrawTexture(new Rect(14f, 14f, 224f, 38f), hudPillTex);
            GUI.Label(new Rect(24, 18, 220, 34), playerHealth.displayName + ": " + playerHealth.currentHealth + " Can", hudLeftStyle);
        }

        // Sag ust: Her bolumde Kalan Bot sayisi + boss varsa can bari!
        if (levelNumber > 0 && TotalBotCount > 0)
        {
            int aliveCount = AliveBotCount;
            if (hudPillTex != null) GUI.DrawTexture(new Rect(Screen.width - 270f, 14f, 256f, 38f), hudPillTex);
            hudRightStyle.normal.textColor = aliveCount > 0 ? new Color(1f, 0.92f, 0.70f) : new Color(0.32f, 1f, 0.62f);
            string botLabel = aliveCount > 0
                ? "Kalan Bot: " + aliveCount + " / " + TotalBotCount
                : "Kapı Açıldı! (0 / " + TotalBotCount + ")";
            GUI.Label(new Rect(Screen.width - 360, 18, 336, 34), botLabel, hudRightStyle);
        }

        // Boss can bari (sadece boss arenaya indiginde gorunur, FPS gostergesiyle ASLA cakismaz!)
        if (allBots != null)
        {
            for (int i = 0; i < allBots.Length; i++)
            {
                BotController b = allBots[i];
                if (b == null || !b.isBoss || !b.gameObject.activeInHierarchy || !b.IsBossActiveInCombat) continue;
                HealthComponent bh = (allBotHealths != null && i < allBotHealths.Length) ? allBotHealths[i] : null;
                if (bh == null || bh.currentHealth <= 0) continue;

                float bw = 380f;
                float bx = (Screen.width - bw) * 0.5f;
                float by = 96f;
                GUI.Label(new Rect(bx, by - 22f, bw, 22f), "BOSS: " + bh.displayName + " (" + bh.currentHealth + " / " + bh.maxHealth + ")", bossLabelStyle);
                DrawBar(new Rect(bx, by, bw, 13f), (float)bh.currentHealth / Mathf.Max(1, bh.maxHealth), new Color(0.95f, 0.16f, 0.16f));
                break;
            }
        }

        if (hudPillTex != null) GUI.DrawTexture(new Rect(Screen.width * 0.5f - 210f, 13f, 420f, 30f), hudPillTex);
        string headerText = levelNumber == 0
            ? "Atış Poligonu  •  Deneme Alanı  (V: Kamera)"
            : GetThemeName(levelNumber) + "  •  Bölüm " + levelNumber + "  •  " + BotController.GetDifficultyLabel(selectedDifficulty);
        GUI.Label(new Rect(Screen.width * 0.5f - 210, 17, 420, 24), headerText, diffHeaderStyle);

        if (CurrentState == GameScreenState.Playing)
        {
            if (playerController != null)
            {
                DrawBottomLeftBars();
            }

            if (playerWeapon != null)
            {
                DrawAmmoHud();
            }

            if (headshotNoticeTimer > 0f)
            {
                headshotStyle.normal.textColor = new Color(1f, 0.85f, 0.15f, Mathf.Clamp01(headshotNoticeTimer * 1.5f));
                GUI.Label(new Rect(Screen.width * 0.5f - 100f, Screen.height * 0.5f - 62f, 200f, 30f), "HEADSHOT!", headshotStyle);
            }

            if (pickupNoticeTimer > 0f && !string.IsNullOrEmpty(pickupNoticeText))
            {
                pickupStyle.normal.textColor = new Color(0.25f, 0.92f, 1f, Mathf.Clamp01(pickupNoticeTimer));
                GUI.Label(new Rect(Screen.width * 0.5f - 260f, 122f, 520f, 32f), pickupNoticeText, pickupStyle);
            }

            string rollHint = (playerController != null && playerController.IsRollUnlocked) ? "  |  C: Takla" : "";
            string jumpHint = (playerController != null && playerController.IsDoubleJumpUnlocked) ? "Space x2: Çift Zıpla" : "Space: Zıpla";
            GUI.Label(
                new Rect(0, Screen.height - 32, Screen.width, 26),
                "WASD: Hareket  |  Shift: Koş  |  " + jumpHint + "  |  Ctrl: Eğil" + rollHint + "  |  E: Zipline  |  Sol Tık: Saldır  |  Sağ Tık: Nişan/Blok  |  V: Kamera  |  ESC: Menü",
                hintStyle
            );
        }
    }

    private void DrawBottomLeftBars()
    {
        float x = 20f;
        float barW = 190f;
        float barH = 14f;
        float staminaY = Screen.height - 86f;
        float rollY = Screen.height - 58f;

        miniLabelStyle.normal.textColor = Color.white;

        // Stamina
        GUI.Label(new Rect(x, staminaY - 17f, barW, 18f), playerController.IsExhausted ? "STAMİNA (Yorgun)" : "STAMİNA", miniLabelStyle);
        DrawBar(new Rect(x, staminaY, barW, barH), playerController.StaminaNormalized,
            playerController.IsExhausted ? new Color(0.95f, 0.45f, 0.2f) : new Color(0.25f, 0.85f, 1f));

        // Takla Cooldown
        if (playerController.IsRollUnlocked)
        {
            float rem = playerController.RollCooldownRemaining;
            string rollText = rem <= 0.05f ? "TAKLA: Hazır (C)" : "TAKLA: " + rem.ToString("0.0") + " sn";
            GUI.Label(new Rect(x, rollY - 17f, barW + 40f, 18f), rollText, miniLabelStyle);
            DrawBar(new Rect(x, rollY, barW, barH), playerController.RollReadyNormalized,
                rem <= 0.05f ? new Color(0.3f, 0.95f, 0.45f) : new Color(0.75f, 0.75f, 0.35f));
        }
        else
        {
            miniLabelStyle.normal.textColor = new Color(0.78f, 0.82f, 0.88f);
            GUI.Label(new Rect(x, rollY - 14f, barW + 90f, 20f), "TAKLA (C): Bölüm " + playerController.rollUnlockLevel + "'de Açılır", miniLabelStyle);
        }
    }

    private void DrawBar(Rect rect, float fill, Color fillColor)
    {
        if (whiteTex == null) return;
        Color prev = GUI.color;

        GUI.color = new Color(0f, 0f, 0f, 0.65f);
        GUI.DrawTexture(rect, whiteTex);

        GUI.color = fillColor;
        GUI.DrawTexture(new Rect(rect.x + 1f, rect.y + 1f, (rect.width - 2f) * Mathf.Clamp01(fill), rect.height - 2f), whiteTex);

        GUI.color = prev;
    }

    private void DrawAmmoHud()
    {
        string weaponLabel = HitscanWeapon.GetWeaponDisplayName(playerWeapon.CurrentWeapon);

        // Acik silahlarin hizli envanter seridi (1-7 / Tekerlek — paylasimli StringBuilder, SIFIR GC!)
        invBuilder.Clear();
        int unlockedCount = 0;
        for (int i = 0; i < 7; i++)
        {
            WeaponType wt = (WeaponType)i;
            if (!playerWeapon.IsWeaponUnlocked(wt)) continue;
            unlockedCount++;
            if (invBuilder.Length > 0) invBuilder.Append("   ");
            if (wt == playerWeapon.CurrentWeapon)
            {
                invBuilder.Append('[').Append(i + 1).Append("] ").Append(HitscanWeapon.GetWeaponDisplayName(wt).ToUpper());
            }
            else
            {
                invBuilder.Append(i + 1).Append(':').Append(HitscanWeapon.GetWeaponDisplayName(wt));
            }
        }
        if (unlockedCount > 1)
        {
            GUI.Label(new Rect(Screen.width - 660f, Screen.height - 106f, 640f, 24f), invBuilder.ToString(), invStyle);
        }

        if (playerWeapon.IsMeleeWeapon)
        {
            ammoStyle.normal.textColor = new Color(0.75f, 0.92f, 1f);
            GUI.Label(new Rect(Screen.width - 320f, Screen.height - 78f, 300f, 34f), "Silah: " + weaponLabel, ammoStyle);
            return;
        }

        if (playerWeapon.IsReloading)
        {
            ammoStyle.normal.textColor = new Color(1f, 0.84f, 0.25f);
            string relText = playerWeapon.CurrentWeapon == WeaponType.Bow ? "Ok Takılıyor..." : "Şarjör Değiştiriliyor...";
            GUI.Label(new Rect(Screen.width - 420f, Screen.height - 78f, 400f, 34f), weaponLabel + "  •  " + relText, ammoStyle);
            return;
        }

        ammoStyle.normal.textColor = (playerWeapon.CurrentAmmo > 0 || playerWeapon.ReserveAmmo > 0) ? Color.white : new Color(1f, 0.35f, 0.35f);
        string extraHint = playerWeapon.CurrentWeapon == WeaponType.Sniper ? " (Sağ Tık: Dürbün)"
                         : (playerWeapon.CurrentWeapon == WeaponType.Bow ? " (Sağ Tık: Yay Ger)" : " (R: Şarjör)");
        GUI.Label(
            new Rect(Screen.width - 440f, Screen.height - 78f, 420f, 34f),
            weaponLabel + ": " + playerWeapon.CurrentAmmo + " / " + playerWeapon.ReserveAmmo + extraHint,
            ammoStyle
        );
    }

    private void DrawDimBackdrop(float alpha)
    {
        if (whiteTex == null) return;
        Color prev = GUI.color;
        GUI.color = new Color(0f, 0f, 0f, alpha);
        GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), whiteTex);
        GUI.color = prev;
    }

    private Rect BeginCenteredPanel(float width, float height)
    {
        Rect rect = new Rect((Screen.width - width) * 0.5f, (Screen.height - height) * 0.5f, width, height);
        if (panelTex != null) GUI.DrawTexture(rect, panelTex);
        return rect;
    }

    private Rect BeginStyledCard(float width, float height, Color accentColor)
    {
        Rect rect = new Rect((Screen.width - width) * 0.5f, (Screen.height - height) * 0.5f, width, height);
        Color prev = GUI.color;
        if (whiteTex != null)
        {
            // Yumusak golge
            GUI.color = new Color(0f, 0f, 0f, 0.45f);
            GUI.DrawTexture(new Rect(rect.x + 6f, rect.y + 8f, rect.width, rect.height), whiteTex);
            // Ince dis cerceve
            GUI.color = new Color(1f, 1f, 1f, 0.10f);
            GUI.DrawTexture(new Rect(rect.x - 1f, rect.y - 1f, rect.width + 2f, rect.height + 2f), whiteTex);
            GUI.color = prev;
        }
        if (panelTex != null) GUI.DrawTexture(rect, panelTex);
        if (whiteTex != null)
        {
            // Ust parlak vurgu cizgisi
            GUI.color = accentColor;
            GUI.DrawTexture(new Rect(rect.x, rect.y, rect.width, 4f), whiteTex);
            GUI.color = prev;
        }
        return rect;
    }

    // Modern AAA sol-hizali yumusak gradyan ana menu (sagdaki 3D oyun sahnesi tamamen acik ve canli!)
    private void DrawMainMenu()
    {
        // Sol yariyi yumusakca koyulastiran sinematik gradyan perde (kaba kutu yerine ferah modern arayuz!)
        if (leftGradientTex != null)
        {
            GUI.DrawTexture(new Rect(0f, 0f, Mathf.Max(520f, Screen.width * 0.58f), Screen.height), leftGradientTex);
        }

        float contentW = Mathf.Clamp(Screen.width * 0.28f, 340f, 410f);
        float blockH = 540f;
        float x = Mathf.Max(48f, Screen.width * 0.055f);
        float topY = Mathf.Max(24f, (Screen.height - blockH) * 0.5f);

        Color prev = GUI.color;

        // Ust mini altin-cam rozet etiketi
        GUI.Label(new Rect(x, topY, contentW, 20f), "5 DÜNYA  •  10 BÖLÜM  •  3 EFSANEVİ BOSS", badgeStyle);

        // Baslik golgesi + parlak beyaz BODOSLAMA FIGHT logosu
        heroTitleStyle.fontSize = Mathf.Clamp(Mathf.RoundToInt(contentW * 0.098f), 30, 40);
        Color oldTitleCol = heroTitleStyle.normal.textColor;
        heroTitleStyle.normal.textColor = new Color(0f, 0f, 0f, 0.85f);
        GUI.Label(new Rect(x + 3f, topY + 24f, contentW + 60f, 52f), "BODOSLAMA FIGHT", heroTitleStyle);
        heroTitleStyle.normal.textColor = Color.white;
        GUI.Label(new Rect(x, topY + 21f, contentW + 60f, 52f), "BODOSLAMA FIGHT", heroTitleStyle);
        heroTitleStyle.normal.textColor = oldTitleCol;

        GUI.Label(new Rect(x, topY + 72f, contentW, 26f), "Parkur  •  Gizlilik  •  Aksiyon", heroSubtitleStyle);

        // Parlak altin + cam mavisi ayirici vurgu seridi
        if (whiteTex != null)
        {
            GUI.color = new Color(1.0f, 0.80f, 0.26f, 0.96f);
            GUI.DrawTexture(new Rect(x, topY + 108f, 88f, 3f), whiteTex);
            GUI.color = new Color(0.18f, 0.84f, 1.0f, 0.72f);
            GUI.DrawTexture(new Rect(x + 94f, topY + 109f, contentW - 94f, 2f), whiteTex);
            GUI.color = prev;
        }

        float btnY = topY + 130f;
        float btnStep = 56f;
        if (GUI.Button(new Rect(x, btnY, contentW, 48f), "OYNA", buttonStyle))
        {
            pendingSceneToLoad = levelNumber == 0 ? "OyunDeneme1" : "";
            CurrentState = GameScreenState.DifficultySelect;
        }

        if (GUI.Button(new Rect(x, btnY + btnStep, contentW, 46f), "DENEME  (POLİGON)", buttonStyle))
        {
            LoadSceneWithDifficulty("PoligonTest", BotDifficulty.Medium);
        }

        if (GUI.Button(new Rect(x, btnY + btnStep * 2f, contentW, 46f), "BÖLÜM SEÇ  (1 - 10)", buttonStyle))
        {
            CurrentState = GameScreenState.LevelSelect;
        }

        if (GUI.Button(new Rect(x, btnY + btnStep * 3f, contentW, 46f), "AYARLAR", buttonStyle))
        {
            settingsReturnState = GameScreenState.MainMenu;
            CurrentState = GameScreenState.Settings;
        }

        if (GUI.Button(new Rect(x, btnY + btnStep * 4f, contentW, 46f), "OYNANIŞ", buttonStyle))
        {
            CurrentState = GameScreenState.HowToPlay;
        }

        if (GUI.Button(new Rect(x, btnY + btnStep * 5f, contentW, 44f), "ÇIKIŞ", buttonStyle))
        {
            QuitGame();
        }

        GUI.Label(new Rect(x, topY + blockH - 28f, contentW + 40f, 22f), "7 Silah • V: 1./3. Şahıs Kamera • E: Zipline • ESC: Menü", verStyle);
    }

    private void DrawLevelSelectMenu()
    {
        Rect p = BeginStyledCard(770f, 485f, new Color(0.16f, 0.82f, 1.0f, 0.95f));
        float pad = 26f;
        float colW = (p.width - pad * 3f) * 0.5f;

        GUI.Label(new Rect(p.x, p.y + 18f, p.width, 38f), "BÖLÜM SEÇ (1 - 10)", titleStyle);
        GUI.Label(new Rect(p.x, p.y + 54f, p.width, 22f), "1-2 Cennet • 3-4 Doğa • 5-6 Hava • 7-8 Su • 9-10 Cehennem (Son 3 Bölüm: BOSS)", subtitleStyle);

        for (int i = 0; i < SaveProgress.Levels.Length; i++)
        {
            LevelInfo lv = SaveProgress.Levels[i];
            int col = i < 5 ? 0 : 1;
            int row = i % 5;
            float bx = p.x + pad + col * (colW + pad);
            float by = p.y + 92f + row * 61f;

            bool unlocked = SaveProgress.IsLevelUnlocked(i);
            bool done = SaveProgress.IsLevelCompleted(i);
            string badge = done ? " [Tamam]" : (unlocked ? "" : " [Kilitli]");
            string label = "Bölüm " + lv.displayLevel + " (" + lv.theme + ")" + badge + "\n" + lv.title;

            GUI.enabled = unlocked;
            if (GUI.Button(new Rect(bx, by, colW, 52f), label, smallButtonStyle))
            {
                pendingSceneToLoad = lv.sceneName;
                CurrentState = GameScreenState.DifficultySelect;
            }
            GUI.enabled = true;
        }

        string unlockLabel = SaveProgress.UnlockAllForTesting ? "Test Kilidi Açık (Tüm 10 Bölüm)" : "Tüm Bölümleri Aç (Test)";
        if (GUI.Button(new Rect(p.x + pad, p.y + p.height - 58f, p.width * 0.54f, 42f), unlockLabel, smallButtonStyle))
        {
            SaveProgress.UnlockAllForTesting = !SaveProgress.UnlockAllForTesting;
        }

        if (GUI.Button(new Rect(p.x + p.width - pad - 180f, p.y + p.height - 58f, 180f, 42f), "Geri", buttonStyle))
        {
            CurrentState = GameScreenState.MainMenu;
        }
    }

    private void DrawDifficultyMenu()
    {
        Rect p = BeginStyledCard(440f, 396f, new Color(1.0f, 0.78f, 0.24f, 0.95f));
        float x = p.x + 40f;
        float w = p.width - 80f;

        GUI.Label(new Rect(p.x, p.y + 24f, p.width, 44f), "ZORLUK SEÇ", titleStyle);
        GUI.Label(new Rect(p.x, p.y + 68f, p.width, 24f), "Bot ve boss hasarı ile cephane miktarı zorluğa göre değişir", subtitleStyle);

        if (GUI.Button(new Rect(x, p.y + 116f, w, 50f), "Kolay  (Rahat Başlangıç • Yüksek Cephane)", buttonStyle))
        {
            LoadSceneWithDifficulty(pendingSceneToLoad, BotDifficulty.Easy);
        }

        if (GUI.Button(new Rect(x, p.y + 178f, w, 50f), "Orta  (Dengeli Aksiyon & Boss Savaşı)", buttonStyle))
        {
            LoadSceneWithDifficulty(pendingSceneToLoad, BotDifficulty.Medium);
        }

        if (GUI.Button(new Rect(x, p.y + 240f, w, 50f), "Zor  (Keskin Nişancı • Ölümcül Bosslar)", buttonStyle))
        {
            LoadSceneWithDifficulty(pendingSceneToLoad, BotDifficulty.Hard);
        }

        if (GUI.Button(new Rect(x, p.y + 316f, w, 44f), "Geri", buttonStyle))
        {
            CurrentState = GameScreenState.MainMenu;
        }
    }

    private void DrawHowToPlayMenu()
    {
        Rect p = BeginStyledCard(590f, 460f, new Color(0.18f, 0.84f, 1.0f, 0.95f));
        float x = p.x + 34f;
        float w = p.width - 68f;

        GUI.Label(new Rect(p.x, p.y + 22f, p.width, 42f), "OYNANIŞ REHBERİ", titleStyle);

        string guide =
            "Hareket & Parkur:\n" +
            "• W / A / S / D : Hareket Et   |   Shift : Koş (Stamina)\n" +
            "• Space : Zıpla (Bölüm 3+ Çift Zıplama — mavi rünlü bloklar için gerekir)\n" +
            "• Ctrl : Eğil (Yüksek lazerlerin altından geç, siperlerde gizlen)\n" +
            "• C : Takla — havada ve boss saldırılarından kaçarken çalışır (Bölüm 2+)\n" +
            "• E : Zipline ile karşıya geç   |   V : 1. / 3. Şahıs Kamera Değiştir\n\n" +
            "Savaş, Silahlar & Bosslar:\n" +
            "• Sol Tık : Saldır/Ateş   |   Sağ Tık : Nişan / Yay Ger / Blok   |   R : Şarjör\n" +
            "• 1 - 7 veya Tekerlek : Yumruk, Bıçak, Sopa, Tabanca, AK-47, Sniper, Yay\n" +
            "• Botların arkasından yakın saldırı TEK ATAR! Kalp hologramı can yeniler.\n" +
            "• Son 3 Bölüm Bossları: Minigun (8) • Samuray (9) • Kızıl Şeytan Melek (10)";

        GUI.Label(new Rect(x, p.y + 74f, w, 308f), guide, bodyStyle);

        if (GUI.Button(new Rect(p.x + 150f, p.y + p.height - 60f, p.width - 300f, 44f), "Geri", buttonStyle))
        {
            CurrentState = GameScreenState.MainMenu;
        }
    }

    private void DrawPauseMenu()
    {
        Rect p = BeginStyledCard(410f, 412f, new Color(0.16f, 0.76f, 1.0f, 0.95f));
        float x = p.x + 36f;
        float w = p.width - 72f;

        GUI.Label(new Rect(p.x, p.y + 24f, p.width, 40f), "DURAKLATILDI", titleStyle);
        GUI.Label(new Rect(p.x, p.y + 62f, p.width, 22f),
            "Bölüm " + levelNumber + " • " + GetThemeName(levelNumber) + " • " + BotController.GetDifficultyLabel(selectedDifficulty),
            subtitleStyle);

        // Hizli Ses Ayari satiri (dogrudan pause menusunden)
        float volY = p.y + 102f;
        int volPct = Mathf.RoundToInt(GameSettings.MasterVolume * 100f);
        GUI.Label(new Rect(x, volY, 130f, 26f), "Ses: %" + volPct, volLabelStyle);

        string muteLabel = volPct > 0 ? "Sessiz" : "Sesi Aç";
        if (GUI.Button(new Rect(x + w - 82f, volY - 2f, 82f, 28f), muteLabel, smallButtonStyle))
        {
            GameSettings.SetMasterVolume(volPct > 0 ? 0f : 0.8f);
        }

        float newVol = GUI.HorizontalSlider(new Rect(x, volY + 32f, w, 18f), GameSettings.MasterVolume, 0f, 1f);
        if (!Mathf.Approximately(newVol, GameSettings.MasterVolume))
        {
            GameSettings.SetMasterVolume(newVol);
        }

        // Ince ayirici cizgi
        if (whiteTex != null)
        {
            Color prev = GUI.color;
            GUI.color = new Color(1f, 1f, 1f, 0.10f);
            GUI.DrawTexture(new Rect(x, volY + 58f, w, 1f), whiteTex);
            GUI.color = prev;
        }

        float btnY = volY + 72f;
        if (GUI.Button(new Rect(x, btnY, w, 48f), "DEVAM ET", accentButtonStyle))
        {
            ResumeGame();
        }

        if (GUI.Button(new Rect(x, btnY + 58f, w, 44f), "Yeniden Başlat", buttonStyle))
        {
            GameSettings.Save();
            RestartMatch();
        }

        if (GUI.Button(new Rect(x, btnY + 112f, w, 44f), "Ayarlar", buttonStyle))
        {
            settingsReturnState = GameScreenState.Paused;
            CurrentState = GameScreenState.Settings;
        }

        if (GUI.Button(new Rect(x, btnY + 166f, w, 44f), "Ana Menü", buttonStyle))
        {
            GameSettings.Save();
            EnterMainMenu();
        }
    }

    private void DrawSettingsMenu()
    {
        Rect p = BeginStyledCard(550f, 480f, new Color(0.18f, 0.82f, 1.0f, 0.95f));
        float leftX = p.x + 32f;
        float ctrlX = p.x + 235f;
        float ctrlW = 270f;
        float rowH = 36f;
        float y = p.y + 82f;
        float gap = 46f;

        GUI.Label(new Rect(p.x, p.y + 20f, p.width, 44f), "AYARLAR", titleStyle);

        DrawStepperRow(leftX, y, ctrlX, ctrlW, rowH, "Grafik Kalitesi", GameSettings.GetQualityLabel(),
            () => GameSettings.StepQuality(-1), () => GameSettings.StepQuality(1));
        y += gap;

        DrawStepperRow(leftX, y, ctrlX, ctrlW, rowH, "FPS Sınırı", GameSettings.GetFpsLabel(),
            () => GameSettings.StepFps(-1), () => GameSettings.StepFps(1));
        y += gap;

        DrawStepperRow(leftX, y, ctrlX, ctrlW, rowH, "Çözünürlük", GameSettings.GetResolutionLabel(),
            () => GameSettings.StepResolution(-1), () => GameSettings.StepResolution(1));
        y += gap;

        DrawStepperRow(leftX, y, ctrlX, ctrlW, rowH, "Ekran Modu", GameSettings.FullScreen ? "Tam Ekran" : "Pencere",
            () => GameSettings.SetFullScreen(!GameSettings.FullScreen),
            () => GameSettings.SetFullScreen(!GameSettings.FullScreen));
        y += gap;

        GUI.Label(new Rect(leftX, y, 195f, rowH), "Ses Seviyesi (%" + Mathf.RoundToInt(GameSettings.MasterVolume * 100f) + ")", labelLeftStyle);
        float newVol = GUI.HorizontalSlider(new Rect(ctrlX, y + 12f, ctrlW, 18f), GameSettings.MasterVolume, 0f, 1f);
        if (!Mathf.Approximately(newVol, GameSettings.MasterVolume))
        {
            GameSettings.SetMasterVolume(newVol);
        }
        y += gap;

        GUI.Label(new Rect(leftX, y, 195f, rowH), "Fare Hassasiyeti (" + GameSettings.MouseSensitivity.ToString("0.00") + ")", labelLeftStyle);
        float newSens = GUI.HorizontalSlider(new Rect(ctrlX, y + 12f, ctrlW, 18f), GameSettings.MouseSensitivity, 0.04f, 0.45f);
        if (!Mathf.Approximately(newSens, GameSettings.MouseSensitivity))
        {
            GameSettings.SetMouseSensitivity(newSens);
        }
        y += gap;

        DrawStepperRow(leftX, y, ctrlX, ctrlW, rowH, "FPS Göstergesi", GameSettings.ShowFpsCounter ? "Açık" : "Kapalı",
            () => GameSettings.SetShowFpsCounter(!GameSettings.ShowFpsCounter),
            () => GameSettings.SetShowFpsCounter(!GameSettings.ShowFpsCounter));

        if (GUI.Button(new Rect(p.x + 140f, p.y + p.height - 58f, p.width - 280f, 42f), "Kaydet ve Geri", accentButtonStyle))
        {
            GameSettings.Save();
            CurrentState = settingsReturnState;
        }
    }

    private void DrawStepperRow(float leftX, float y, float ctrlX, float ctrlW, float rowH,
        string label, string value, System.Action onPrev, System.Action onNext)
    {
        GUI.Label(new Rect(leftX, y, 195f, rowH), label, labelLeftStyle);

        float btnW = 38f;
        if (GUI.Button(new Rect(ctrlX, y, btnW, rowH), "<", smallButtonStyle))
        {
            onPrev?.Invoke();
        }

        GUI.Label(new Rect(ctrlX + btnW + 6f, y, ctrlW - (btnW * 2f) - 12f, rowH), value, valueCenterStyle);

        if (GUI.Button(new Rect(ctrlX + ctrlW - btnW, y, btnW, rowH), ">", smallButtonStyle))
        {
            onNext?.Invoke();
        }
    }

    private void DrawLevelCompleteMenu()
    {
        bool hasNext = !string.IsNullOrEmpty(nextLevelSceneName);
        Rect p = BeginStyledCard(390f, 266f, new Color(0.22f, 0.90f, 0.62f, 0.95f));
        float x = p.x + 36f;
        float w = p.width - 72f;

        resTitleStyle.fontSize = 28;
        resTitleStyle.normal.textColor = new Color(0.32f, 0.96f, 0.66f);
        GUI.Label(new Rect(p.x, p.y + 28f, p.width, 40f), hasNext ? "BÖLÜM TAMAMLANDI" : "OYUN TAMAMLANDI!", resTitleStyle);

        GUI.Label(
            new Rect(p.x, p.y + 70f, p.width, 24f),
            hasNext
                ? "Bölüm " + levelNumber + " • " + GetThemeName(levelNumber)
                : "Tüm 10 bölümü başarıyla tamamladın!",
            subtitleStyle
        );

        if (hasNext)
        {
            if (GUI.Button(new Rect(x, p.y + 118f, w, 50f), "SONRAKİ BÖLÜM", accentButtonStyle))
            {
                LoadNextLevel();
            }

            float halfW = (w - 12f) * 0.5f;
            if (GUI.Button(new Rect(x, p.y + 180f, halfW, 44f), "Tekrar Oyna", buttonStyle))
            {
                RestartMatch();
            }
            if (GUI.Button(new Rect(x + halfW + 12f, p.y + 180f, halfW, 44f), "Ana Menü", buttonStyle))
            {
                EnterMainMenu();
            }
        }
        else
        {
            if (GUI.Button(new Rect(x, p.y + 118f, w, 50f), "TEKRAR OYNA", accentButtonStyle))
            {
                RestartMatch();
            }

            if (GUI.Button(new Rect(x, p.y + 180f, w, 44f), "Ana Menü", buttonStyle))
            {
                EnterMainMenu();
            }
        }

        GUI.Label(new Rect(p.x, p.y + p.height - 30f, p.width, 20f), "R: Hızlı Tekrar", miniHintStyle);
    }

    private void DrawGameOverMenu()
    {
        Rect p = BeginStyledCard(380f, 258f, new Color(0.95f, 0.28f, 0.32f, 0.95f));
        float x = p.x + 36f;
        float w = p.width - 72f;

        resTitleStyle.fontSize = 32;
        resTitleStyle.normal.textColor = new Color(1f, 0.38f, 0.40f);
        GUI.Label(new Rect(p.x, p.y + 28f, p.width, 42f), string.IsNullOrEmpty(resultText) ? "ELENDİN" : resultText, resTitleStyle);
        GUI.Label(new Rect(p.x, p.y + 72f, p.width, 22f),
            "Bölüm " + levelNumber + " • " + GetThemeName(levelNumber),
            subtitleStyle);

        if (GUI.Button(new Rect(x, p.y + 114f, w, 50f), "TEKRAR OYNA", accentButtonStyle))
        {
            RestartMatch();
        }

        if (GUI.Button(new Rect(x, p.y + 176f, w, 44f), "Ana Menü", buttonStyle))
        {
            EnterMainMenu();
        }

        GUI.Label(new Rect(p.x, p.y + p.height - 28f, p.width, 20f), "R: Hızlı Tekrar", miniHintStyle);
    }

    public static string GetThemeName(int level)
    {
        if (level <= 2) return "Cennet";
        if (level <= 4) return "Doğa";
        if (level <= 6) return "Hava";
        if (level <= 8) return "Su";
        return "Cehennem";
    }

    private void QuitGame()
    {
        GameSettings.Save();
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
