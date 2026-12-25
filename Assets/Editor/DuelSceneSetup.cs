#if UNITY_EDITOR
using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

public static class DuelSceneSetup
{
    public const string Scene1Path = "Assets/Scenes/OyunDeneme1.unity";
    public const string PoligonScenePath = "Assets/Scenes/PoligonTest.unity";
    public const string ScenePath = Scene1Path;
    private static int activeBuildLevelNumber = 1;

    private enum WorldTheme { Heaven, Nature, Air, Water, Hell }

    private enum WorldMood
    {
        IndoorTacticalRange,
        GoldenDawn,
        SunsetBridges,
        MoonlitForestNight,
        RainyCanyonTwilight,
        SkySanctuaryDay,
        StormNightFortress,
        MoonlitHarborNight,
        UndergroundCrystalCave,
        UndergroundLavaDungeon,
        BloodMoonCitadel
    }

    private struct SharedMats
    {
        public WorldTheme theme;
        public Material marble, floor, trim, cloud, sea, cover, wall;
        public Material bush, grass, wood, silver, holoBeam, holoCyan;
        public Material gunBody, gunBarrel, gunAccent;
        public Material start, finish;
    }

    [MenuItem("Tools/Bodoslama Fight Sahnesi Kur")]
    [MenuItem("Tools/Kapsul FPS Sahnesi Kur")]
    public static void BuildScene()
    {
        AssetDatabase.Refresh(ImportAssetOptions.ForceUpdate);
        if (AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Resources/BodoslamaMenuBg.jpg") != null)
        {
            AssetDatabase.ImportAsset("Assets/Resources/BodoslamaMenuBg.jpg", ImportAssetOptions.ForceUpdate);
        }
        BuildAllLevelsAndSave();
        EditorSceneManager.OpenScene(Scene1Path, OpenSceneMode.Single);
        Debug.Log("10 Ozgun Bolum (tam erisilebilir merdivenler, collider kontrollu, aynasiz, gizli bot gorusu) kuruldu!");
    }

    public static void BuildAndSaveForBatch()
    {
        bool ok = BuildAllLevelsAndSave();
        Debug.Log("OYUN_DENEME_SETUP_RESULT: " + (ok ? "OK" : "FAIL"));
    }

    private static bool BuildAllLevelsAndSave()
    {
        if (!AssetDatabase.IsValidFolder("Assets/Scenes"))
        {
            AssetDatabase.CreateFolder("Assets", "Scenes");
        }

        Action[] builders =
        {
            BuildLevel1_HeavenCourtyard,
            BuildLevel2_HeavenTwinBridges,
            BuildLevel3_NatureSpiralTree,
            BuildLevel4_NatureCanyonBridges,
            BuildLevel5_AirFloatingIslands,
            BuildLevel6_AirSkyTerraces,
            BuildLevel7_WaterCrystalPiers,
            BuildLevel8_WaterWaterfallTower,
            BuildLevel9_HellLavaTowers,
            BuildLevel10_HellObsidianCitadel
        };

        EditorBuildSettingsScene[] buildScenes = new EditorBuildSettingsScene[builders.Length + 1];
        bool allOk = true;

        for (int i = 0; i < builders.Length; i++)
        {
            activeBuildLevelNumber = i + 1;
            string path = "Assets/Scenes/OyunDeneme" + (i + 1) + ".unity";
            EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            builders[i]();
            ResolvePickupOverlaps("Bolum " + (i + 1));
            OptimizeScenePointLights();
            allOk &= EditorSceneManager.SaveScene(SceneManager.GetActiveScene(), path);
            buildScenes[i] = new EditorBuildSettingsScene(path, true);
        }

        // Deneme / Atis Poligonu sahnesi (Ana Menuden "DENEME (POLIGON)" ile acilir)
        activeBuildLevelNumber = 0;
        EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
        BuildPoligonRange();
        ResolvePickupOverlaps("Poligon");
        OptimizeScenePointLights();
        allOk &= EditorSceneManager.SaveScene(SceneManager.GetActiveScene(), PoligonScenePath);
        buildScenes[builders.Length] = new EditorBuildSettingsScene(PoligonScenePath, true);

        EditorBuildSettings.scenes = buildScenes;
        ConfigurePcReleasePlayerSettings();
        AssetDatabase.SaveAssets();
        return allOk;
    }

    [MenuItem("Tools/Windows PC (.exe) Build Al (Hocaya & Steam)")]
    public static void BuildWindowsReleaseExecutable()
    {
        BuildAllLevelsAndSave();
        ConfigurePcReleasePlayerSettings();

        string buildDir = Path.GetFullPath("Builds/Bitirme Projesi");
        Directory.CreateDirectory(buildDir);
        string exePath = Path.Combine(buildDir, "Bitirme Projesi.exe");

        string[] scenes = new string[EditorBuildSettings.scenes.Length];
        for (int i = 0; i < scenes.Length; i++) scenes[i] = EditorBuildSettings.scenes[i].path;

        BuildPlayerOptions opts = new BuildPlayerOptions
        {
            scenes = scenes,
            locationPathName = exePath,
            target = BuildTarget.StandaloneWindows64,
            options = BuildOptions.CompressWithLz4HC
        };

        var report = BuildPipeline.BuildPlayer(opts);
        if (report.summary.result == UnityEditor.Build.Reporting.BuildResult.Succeeded)
        {
            Debug.Log("PC BUILD BASARILI! Klasor: " + buildDir + " (Boyut: " + (report.summary.totalSize / (1024 * 1024)) + " MB)");
            EditorUtility.RevealInFinder(exePath);
        }
        else
        {
            Debug.LogError("PC BUILD HATASI: " + report.summary.result);
        }
    }

    private static void ConfigurePcReleasePlayerSettings()
    {
        PlayerSettings.companyName = "Bodoslama Studio";
        PlayerSettings.productName = "Bitirme Projesi";
        PlayerSettings.bundleVersion = "1.0.0";
        PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow;
        PlayerSettings.defaultIsNativeResolution = true;
        PlayerSettings.resizableWindow = true;
        PlayerSettings.allowFullscreenSwitch = true;
        PlayerSettings.runInBackground = false;
        PlayerSettings.bakeCollisionMeshes = true;
    }

    // Tum dekoratif nokta isiklarin golge uretmesini kapatir (URP'de tek Gunes golgesi = 2x FPS + sifir titreme!)
    private static void OptimizeScenePointLights()
    {
        Light[] lights = UnityEngine.Object.FindObjectsByType<Light>(FindObjectsInactive.Include);
        for (int i = 0; i < lights.Length; i++)
        {
            Light l = lights[i];
            if (l == null) continue;
            if (l.type != LightType.Directional)
            {
                l.shadows = LightShadows.None;
                l.renderMode = LightRenderMode.Auto;
            }
            else
            {
                l.shadows = LightShadows.Soft;
                l.shadowStrength = 0.78f;
            }
        }
    }

    // OTOMATIK CAKISMA DENETLEYICI: Herhangi bir hologram, can veya cephane duvar/siper/kule/heykel icindeyse
    // en yakin acik ve altinda saglam zemin bulunan noktaya otomatik tasir!
    private static void ResolvePickupOverlaps(string sceneLabel)
    {
        Physics.SyncTransforms();
        var pickups = new System.Collections.Generic.List<Transform>();
        foreach (var wp in UnityEngine.Object.FindObjectsByType<WeaponPickup>(FindObjectsInactive.Include)) pickups.Add(wp.transform);
        foreach (var hp in UnityEngine.Object.FindObjectsByType<HealthPickup>(FindObjectsInactive.Include)) pickups.Add(hp.transform);
        foreach (var ap in UnityEngine.Object.FindObjectsByType<AmmoPickup>(FindObjectsInactive.Include)) pickups.Add(ap.transform);

        var solidObstacles = new System.Collections.Generic.List<Bounds>();
        var walkableFloors = new System.Collections.Generic.List<Bounds>();
        Collider[] allCols = UnityEngine.Object.FindObjectsByType<Collider>(FindObjectsInactive.Include);
        for (int i = 0; i < allCols.Length; i++)
        {
            Collider c = allCols[i];
            if (c == null || c.isTrigger || c is CharacterController) continue;
            if (c.GetComponentInParent<BotController>() != null || c.GetComponentInParent<FirstPersonController>() != null) continue;
            Bounds b = c.bounds;
            solidObstacles.Add(b);
            if (b.size.x >= 3.0f && b.size.z >= 3.0f) walkableFloors.Add(b);
        }

        for (int i = 0; i < pickups.Count; i++)
        {
            Transform tr = pickups[i];
            if (tr == null) continue;
            Vector3 p = tr.position;
            float floorY = p.y - 0.58f;

            if (!IsSpotBlockedByWall(p, floorY, solidObstacles, 0.92f)) continue;

            // Spiral aramayla en yakin acik ve zeminli noktayi bul!
            bool relocated = false;
            for (float rad = 1.6f; rad <= 7.5f && !relocated; rad += 0.95f)
            {
                for (int a = 0; a < 16; a++)
                {
                    float ang = (a / 16f) * Mathf.PI * 2f;
                    Vector3 cand = new Vector3(p.x + Mathf.Cos(ang) * rad, p.y, p.z + Mathf.Sin(ang) * rad);
                    if (HasFloorBelow(cand, floorY, walkableFloors) && !IsSpotBlockedByWall(cand, floorY, solidObstacles, 1.05f))
                    {
                        Debug.LogWarning("[HologramDenetleyici] " + sceneLabel + " -> " + tr.name + " duvar/engelden aciga alindi: " + p + " => " + cand);
                        tr.position = cand;
                        relocated = true;
                        break;
                    }
                }
            }
        }
    }

    private static bool IsSpotBlockedByWall(Vector3 pos, float floorY, System.Collections.Generic.List<Bounds> obstacles, float clearance)
    {
        for (int i = 0; i < obstacles.Count; i++)
        {
            Bounds b = obstacles[i];
            // Yalnizca zemin ustune cikan duvar/siper/heykel/kule engellerini kontrol et (altindaki zemini yoksay!)
            if (b.max.y <= floorY + 0.22f || b.min.y >= floorY + 2.15f) continue;
            if (pos.x >= b.min.x - clearance && pos.x <= b.max.x + clearance &&
                pos.z >= b.min.z - clearance && pos.z <= b.max.z + clearance)
            {
                return true;
            }
        }
        return false;
    }

    private static bool HasFloorBelow(Vector3 pos, float floorY, System.Collections.Generic.List<Bounds> floors)
    {
        for (int i = 0; i < floors.Count; i++)
        {
            Bounds b = floors[i];
            if (Mathf.Abs(b.max.y - floorY) > 0.65f) continue;
            if (pos.x >= b.min.x + 1.1f && pos.x <= b.max.x - 1.1f &&
                pos.z >= b.min.z + 1.1f && pos.z <= b.max.z - 1.1f)
            {
                return true;
            }
        }
        return false;
    }

    // ==================== DENEME / ATIS POLIGONU (Tum Silahlar + Sabit & Hareketli Botlar + Hedefler) ====================
    private static void BuildPoligonRange()
    {
        SharedMats m = LoadMaterials(WorldTheme.Heaven);
        Transform map = new GameObject("PoligonHaritasi").transform;
        Transform cover = new GameObject("SiperlerVeHedefler").transform;

        // Genis acik poligon zemini (X: -24..24, Z: -26..30)
        CreateTrimmedPlatform("Poligon_Zemin", map, new Vector3(0f, -0.5f, 2f), new Vector3(48f, 1f, 56f), m.floor, m.trim);

        // Arka duvar (mermi tutucu poligon duvari)
        CreateBox("Poligon_ArkaDuvar", map, new Vector3(0f, 3.5f, 29.5f), new Vector3(46f, 7f, 1f), m.wall);
        CreateBox("Poligon_SolDuvar", map, new Vector3(-23.5f, 2.2f, 2f), new Vector3(1f, 4.4f, 54f), m.wall);
        CreateBox("Poligon_SagDuvar", map, new Vector3(23.5f, 2.2f, 2f), new Vector3(1f, 4.4f, 54f), m.wall);

        // Atis hattinda siper kutulari (peek / egilme / nisan alma testi icin)
        CreateBox("AtisSiperi_Sol", cover, new Vector3(-4.5f, 0.75f, -5f), new Vector3(3.2f, 1.5f, 0.55f), m.cover);
        CreateBox("AtisSiperi_Orta", cover, new Vector3(0f, 0.65f, -5f), new Vector3(3.6f, 1.3f, 0.55f), m.cover);
        CreateBox("AtisSiperi_Sag", cover, new Vector3(4.5f, 0.75f, -5f), new Vector3(3.2f, 1.5f, 0.55f), m.cover);

        // Poligon hedef tahtalari (Yakin 12m, Orta 22m, Uzak Sniper 34m)
        BuildRangeTargetBoard("Hedef_Yakin_1", cover, new Vector3(-2.4f, 0f, 4f), m);
        BuildRangeTargetBoard("Hedef_Yakin_2", cover, new Vector3(2.4f, 0f, 4f), m);
        BuildRangeTargetBoard("Hedef_Orta_1", cover, new Vector3(-3.2f, 0f, 14f), m);
        BuildRangeTargetBoard("Hedef_Orta_2", cover, new Vector3(0f, 0f, 14f), m);
        BuildRangeTargetBoard("Hedef_Orta_3", cover, new Vector3(3.2f, 0f, 14f), m);
        BuildRangeTargetBoard("Hedef_Uzak_Sniper1", cover, new Vector3(-3.5f, 0f, 25f), m);
        BuildRangeTargetBoard("Hedef_Uzak_Sniper2", cover, new Vector3(3.5f, 0f, 25f), m);

        // Sol arka kose: Mini Parkur & Tirmanma Test Alani (Merdiven + Tirmanma Merdiveni + Ziplama Platformu)
        CreateTrimmedPlatform("Parkur_Platform", map, new Vector3(-16f, 1.5f, -15f), new Vector3(8f, 3.0f, 8f), m.marble, m.trim);
        BuildStaircase("Poligon_Basamak", map, new Vector3(-16f, 0f, -23.0f), Vector3.forward, 3.6f, 3.0f, 4.0f, 10, m.marble, m.trim);
        BuildLadder("Poligon_Tirmanma", map, new Vector3(-11.92f, 0f, -15f), 3.0f, Vector3.right, m.wood, m.trim);

        BuildLevelEnvironment(m, WorldMood.IndoorTacticalRange);

        // levelNumber = 0 -> Poligon modu, bitis kapisi yok (sonsuz test!)
        GameObject gmObj = new GameObject("GameManager");
        DuelGameManager gm = gmObj.AddComponent<DuelGameManager>();
        gm.levelNumber = 0;
        gm.fallResetY = -10f;
        gm.nextLevelSceneName = "";
        CrosshairUI crosshair = gmObj.AddComponent<CrosshairUI>();

        Transform startPoint = BuildStartPoint(new Vector3(0f, 1.05f, -18f), m.start);
        gm.startPoint = startPoint;

        GameObject playerObj = BuildPlayer(startPoint.position, gm, crosshair, out FirstPersonController fps, out HitscanWeapon weapon, out HealthComponent pHealth);
        fps.unlockAllForTesting = true; // Poligonda Cift Ziplama ve Takla acik!
        gm.playerController = fps;
        gm.playerWeapon = weapon;
        gm.playerHealth = pHealth;

        // TUM 6 SILAH HOLOGRAM STANDI (Spawn onunde yan yana dizili!) + 2 Cephane Sandigi
        BuildHologramPedestal("Holo_Bicak",   new Vector3(-7.5f, 0.02f, -12f), WeaponType.Knife,  false, m);
        BuildHologramPedestal("Holo_Sopa",    new Vector3(-4.5f, 0.02f, -12f), WeaponType.Bat,    false, m);
        BuildHologramPedestal("Holo_Tabanca", new Vector3(-1.5f, 0.02f, -12f), WeaponType.Pistol, false, m);
        BuildHologramPedestal("Holo_AK47",    new Vector3( 1.5f, 0.02f, -12f), WeaponType.AK47,   false, m);
        BuildHologramPedestal("Holo_Sniper",  new Vector3( 4.5f, 0.02f, -12f), WeaponType.Sniper, false, m);
        BuildHologramPedestal("Holo_Yay",     new Vector3( 7.5f, 0.02f, -12f), WeaponType.Bow,    false, m);
        BuildAmmoCrate("Cephane_Sol", new Vector3(-10.5f, 0.02f, -12f), m);
        BuildAmmoCrate("Cephane_Sag", new Vector3( 10.5f, 0.02f, -12f), m);
        BuildHealthHologram("CanHologram_Poligon", new Vector3(13.5f, 0.02f, -12f), m, 6f);
        BuildThemeStatue("Poligon_HeykelSol", map, new Vector3(-20f, 0f, -20f), Vector3.forward, m);
        BuildThemeStatue("Poligon_HeykelSag", map, new Vector3( 20f, 0f, -20f), Vector3.forward, m);

        // SOL BOLGE: 2 SABIT HEDEF BOT (Yumruk, Bicak, Sopa ve Headshot testi — olunce 2.5 sn'de otomatik dirilir!)
        BotController dummyStatic1 = SpawnBot("Sabit Hedef 1 (Yakin Dovus)", new Vector3(-11f, 1.05f, 2f),
            new Vector3(-11f, 1.05f, 2f), new Vector3(-11f, 1.05f, 2f), new Vector3(-11f, 1.05f, 2f),
            Vector3.back, new Vector2(-22f, -10f), new Vector2(22f, 28f),
            BotWeaponType.Fists, 20f, playerObj.transform, fps, pHealth, gm, m, out HealthComponent d1H);
        dummyStatic1.isPracticeDummy = true;
        dummyStatic1.dummyMoves = false;

        BotController dummyStatic2 = SpawnBot("Sabit Hedef 2 (Orta Menzil)", new Vector3(-14f, 1.05f, 12f),
            new Vector3(-14f, 1.05f, 12f), new Vector3(-14f, 1.05f, 12f), new Vector3(-14f, 1.05f, 12f),
            Vector3.back, new Vector2(-22f, -10f), new Vector2(22f, 28f),
            BotWeaponType.Pistol, 20f, playerObj.transform, fps, pHealth, gm, m, out _);
        dummyStatic2.isPracticeDummy = true;
        dummyStatic2.dummyMoves = false;

        // SAG BOLGE: 2 HAREKET EDEN HEDEF BOT (Saga-sola yurur — Ok, AK-47 ve Sniper takip testi!)
        BotController dummyMove1 = SpawnBot("Hareketli Hedef 1 (Yakin)", new Vector3(11f, 1.05f, 6f),
            new Vector3(6.5f, 1.05f, 6f), new Vector3(18.5f, 1.05f, 6f), new Vector3(12.5f, 1.05f, 6f),
            Vector3.back, new Vector2(5f, 2f), new Vector2(21f, 10f),
            BotWeaponType.AK47, 20f, playerObj.transform, fps, pHealth, gm, m, out _);
        dummyMove1.isPracticeDummy = true;
        dummyMove1.dummyMoves = true;
        dummyMove1.patrolSpeed = 3.2f;
        dummyMove1.patrolWaitTime = 0.25f;

        BotController dummyMove2 = SpawnBot("Hareketli Hedef 2 (Uzak Sniper)", new Vector3(12f, 1.05f, 20f),
            new Vector3(6.5f, 1.05f, 20f), new Vector3(19.5f, 1.05f, 20f), new Vector3(13f, 1.05f, 20f),
            Vector3.back, new Vector2(5f, 15f), new Vector2(21f, 25f),
            BotWeaponType.Sniper, 20f, playerObj.transform, fps, pHealth, gm, m, out _);
        dummyMove2.isPracticeDummy = true;
        dummyMove2.dummyMoves = true;
        dummyMove2.patrolSpeed = 4.2f;
        dummyMove2.patrolWaitTime = 0.2f;

        BindPrimaryBot(gm, dummyStatic1, d1H);
    }

    private static void BuildRangeTargetBoard(string name, Transform parent, Vector3 basePos, SharedMats m)
    {
        GameObject root = new GameObject(name);
        root.transform.SetParent(parent, false);
        root.transform.position = basePos;

        BoxCollider hitCol = root.AddComponent<BoxCollider>();
        hitCol.center = new Vector3(0f, 1.55f, 0f);
        hitCol.size = new Vector3(1.20f, 1.65f, 0.24f);

        if (InstantiateBlenderProp("Assets/Models/Props/Prop_TargetBoard.fbx", root.transform, "BlenderTarget",
            Vector3.zero, new Vector3(0f, 180f, 0f), Vector3.one) == null)
        {
            CreateBox("Direk", root.transform, new Vector3(0f, 0.9f, 0f), new Vector3(0.16f, 1.8f, 0.16f), m.wood);
            CreateBox("Taban", root.transform, new Vector3(0f, 0.08f, 0f), new Vector3(0.9f, 0.16f, 0.7f), m.cover);
            CreateBox("HedefTahtasi", root.transform, new Vector3(0f, 1.75f, -0.06f), new Vector3(1.15f, 1.35f, 0.10f), m.marble);
            CreateBox("HedefCerceve", root.transform, new Vector3(0f, 1.75f, -0.115f), new Vector3(0.75f, 0.85f, 0.02f), m.trim);
            CreateBox("HedefMerkez", root.transform, new Vector3(0f, 1.80f, -0.13f), new Vector3(0.28f, 0.28f, 0.02f), m.holoCyan);
        }
    }

    // ==================== BOLUM 1 (CENNET): L-SEKILLI BUYUK TAPINAK (~120m, 3 Muhafiz + Lazer) ====================
    private static void BuildLevel1_HeavenCourtyard()
    {
        SharedMats m = LoadMaterials(WorldTheme.Heaven);
        Transform map = new GameObject("ParkurHaritasi").transform;
        Transform cover = new GameObject("SiperlerVeTuzaklar").transform;

        // 0) ACILIS PARKURU (Bölüm 1 — Kolay baslangic parkuru: baslangicta onunde bot/silah yok!)
        Vector3 l1Spawn = BuildOpeningParkour("Parkur_B1", map, cover, new Vector3(0f, 0f, -12f), Vector3.forward, 1, m);

        // 1) Guney Avlu (Parkur sonrasi giris avlusu — 7.2m duvarlar cift ziplama kisa yolunu engeller!)
        CreateTrimmedPlatform("Avlu_Guney", map, new Vector3(0f, -0.5f, 0f), new Vector3(24f, 1f, 24f), m.floor, m.trim);
        BuildCourtyardFountain("Merkez_Sadirvan", cover, new Vector3(0f, 0f, 3f), m);
        CreateBox("Avlu_DuvarSol", map, new Vector3(-12.5f, 3.6f, 0f), new Vector3(1f, 7.2f, 25f), m.wall);
        CreateBox("Avlu_DuvarSag", map, new Vector3(12.5f, 3.6f, 0f), new Vector3(1f, 7.2f, 25f), m.wall);
        CreateBox("Avlu_DuvarArkaSol", map, new Vector3(-8.25f, 3.6f, -12.5f), new Vector3(8.5f, 7.2f, 1f), m.wall);
        CreateBox("Avlu_DuvarArkaSag", map, new Vector3(8.25f, 3.6f, -12.5f), new Vector3(8.5f, 7.2f, 1f), m.wall);
        CreateBox("Avlu_DuvarKuzeySol", map, new Vector3(-9.25f, 3.6f, 12.0f), new Vector3(6.5f, 7.2f, 1f), m.wall);
        CreateBox("Avlu_DuvarKuzeySag", map, new Vector3(9.25f, 3.6f, 12.0f), new Vector3(6.5f, 7.2f, 1f), m.wall);
        BuildThemeStatue("Avlu_HeykelSol", map, new Vector3(-8.5f, 0f, 8.5f), Vector3.back, m);
        BuildThemeStatue("Avlu_HeykelSag", map, new Vector3(8.5f, 0f, 8.5f), Vector3.back, m);
        CreateGardenBush("Avlu_Cali1", cover, new Vector3(-9.5f, 0.65f, -8.5f), 1.0f, m.bush);
        CreateGardenBush("Avlu_Cali2", cover, new Vector3(9.5f, 0.65f, -8.5f), 1.0f, m.bush);

        // 2) Kuzey Koridoru (Z: 12..48) + Bot yaninda sik gizlilik duvarlari!
        BuildCorridor("Koridor_Kuzey", map, new Vector3(0f, 0f, 12f), new Vector3(0f, 0f, 48f), 11f, 7.2f, m, true, true);
        BuildStealthCoverChain("Gizlilik_K1", cover, new Vector3(0f, 0f, 16f), new Vector3(0f, 0f, 44f), 6, m);

        // 3) 90 DERECE DOGU DONEMECI (X: 0..46, Z: 54) -> Ziplamali & Egilmeli Lazerler + Gizlilik Duvarlari!
        CreateTrimmedPlatform("Kose_KuzeyBati", map, new Vector3(0f, -0.5f, 54f), new Vector3(14f, 1f, 12f), m.marble, m.trim);
        CreateBox("Kose_DuvarKuzey", map, new Vector3(0f, 3.6f, 60.5f), new Vector3(15f, 7.2f, 1f), m.wall);
        CreateBox("Kose_DuvarBati", map, new Vector3(-7.5f, 3.6f, 54f), new Vector3(1f, 7.2f, 13f), m.wall);
        BuildThemeStatue("Kose_Heykel1", map, new Vector3(-4.5f, 0f, 58f), Vector3.right, m);

        BuildCorridor("Koridor_DoguL", map, new Vector3(7f, 0f, 54f), new Vector3(45f, 0f, 54f), 10f, 4.6f, m, true, true);
        BuildJumpLaser("Lazer_Zipla1", cover, new Vector3(16f, 0f, 54f), 9.8f, false, false, 0f, m);      // Ziplamali alcak lazer (Space!)
        BuildCrouchLaser("Lazer_Egil1", cover, new Vector3(28f, 0f, 54f), 9.8f, false, m);                // Egilmeli yuksek lazer (Ctrl!)
        BuildStealthCoverChain("Gizlilik_D1", cover, new Vector3(32f, 0f, 54f), new Vector3(46f, 0f, 54f), 4, m);

        // 4) 90 DERECE KUZEY BITIS TAPINAGI (X: 52, Z: 54..90, Y=3.2) + Saklanma duvarlari
        CreateTrimmedPlatform("Kose_Dogu", map, new Vector3(52f, -0.5f, 54f), new Vector3(14f, 1f, 14f), m.marble, m.trim);
        BuildStaircase("Merdiven_Bitis", map, new Vector3(52f, 0f, 61f), Vector3.forward, 6.0f, 3.2f, 6.5f, 12, m.marble, m.trim);
        CreateTrimmedPlatform("Tapinak_Bitis", map, new Vector3(52f, 1.6f, 80f), new Vector3(24f, 3.2f, 26f), m.marble, m.trim);
        BuildStealthCoverChain("Gizlilik_B1", cover, new Vector3(52f, 3.2f, 69f), new Vector3(52f, 3.2f, 84f), 5, m);
        BuildThemeStatue("Tapinak_HeykelSol", map, new Vector3(43f, 3.2f, 87f), Vector3.back, m);
        BuildThemeStatue("Tapinak_HeykelSag", map, new Vector3(61f, 3.2f, 87f), Vector3.back, m);
        CreateHeavenArch("Kemer_Bitis", map, new Vector3(52f, 3.2f, 89f), 7.5f, 4.6f, m.marble, m.trim);

        BuildLevelEnvironment(m, WorldMood.GoldenDawn);

        DuelGameManager gm = InitLevelCore(1, "OyunDeneme2", l1Spawn, new Vector3(52f, 3.2f, 90f), m,
            out GameObject playerObj, out FirstPersonController fps, out HealthComponent pHealth);

        BuildHologramPedestal("Holo_SopaKose", new Vector3(-2.2f, 0.02f, 55.5f), WeaponType.Bat, false, m);
        BuildHealthHologram("CanHologram_B1", new Vector3(55f, 0.02f, 54f), m);

        BotController b1 = SpawnBot("Koridor Muhafizi", new Vector3(0f, 1.05f, 34f),
            new Vector3(-3f, 1.05f, 24f), new Vector3(3f, 1.05f, 42f), new Vector3(0f, 1.05f, 32f),
            Vector3.forward, new Vector2(-5f, 14f), new Vector2(5f, 46f),
            BotWeaponType.Fists, 24f, playerObj.transform, fps, pHealth, gm, m, out HealthComponent b1H);

        SpawnBot("Dogu Koridor Muhafizi", new Vector3(48f, 1.05f, 54f),
            new Vector3(40f, 1.05f, 51f), new Vector3(54f, 1.05f, 57f), new Vector3(46f, 1.05f, 54f),
            Vector3.right, new Vector2(36f, 49f), new Vector2(56f, 59f),
            BotWeaponType.Fists, 24f, playerObj.transform, fps, pHealth, gm, m, out _);

        SpawnBot("Tapinak Muhafizi", new Vector3(52f, 4.25f, 82f),
            new Vector3(44f, 4.25f, 80f), new Vector3(60f, 4.25f, 80f), new Vector3(52f, 4.25f, 74f),
            Vector3.back, new Vector2(41f, 68f), new Vector2(63f, 91f),
            BotWeaponType.Fists, 26f, playerObj.transform, fps, pHealth, gm, m, out _);

        BindPrimaryBot(gm, b1, b1H);
    }

    // ==================== BOLUM 2 (GUNBATIMI): U-SEKILLI DEV VADI + ILK ZIPLINE! (~150m, 4 Muhafiz) ====================
    private static void BuildLevel2_HeavenTwinBridges()
    {
        SharedMats m = LoadMaterials(WorldTheme.Heaven);
        Transform map = new GameObject("ParkurHaritasi").transform;
        Transform cover = new GameObject("SiperlerVeTuzaklar").transform;

        // 0) ACILIS PARKURU (Bölüm 2 — Gunbatimi ucurumu uzerinde parkur)
        Vector3 l2Spawn = BuildOpeningParkour("Parkur_B2", map, cover, new Vector3(-34f, 0f, -14f), Vector3.forward, 2, m);

        // 1) Guney-Bati Giris -> Kuzeye tirmanis (Y: 0 -> +6m!)
        CreateTrimmedPlatform("U_Baslangic", map, new Vector3(-34f, -0.5f, -6f), new Vector3(16f, 1f, 16f), m.floor, m.trim);
        BuildThemeStatue("U_Heykel1", map, new Vector3(-40f, 0f, -10f), Vector3.forward, m);
        BuildThemeStatue("U_Heykel2", map, new Vector3(-28f, 0f, -10f), Vector3.forward, m);
        BuildCorridor("U_BatiKol", map, new Vector3(-34f, 0f, 2f), new Vector3(-34f, 0f, 42f), 11f, 4.8f, m, true, true);
        BuildStealthCoverChain("Gizlilik_U1", cover, new Vector3(-34f, 0f, 7f), new Vector3(-34f, 0f, 38f), 6, m);
        BuildJumpLaser("Lazer_U1", cover, new Vector3(-34f, 0f, 28f), 10.8f, true, false, 0f, m);

        BuildStaircase("U_MerdTirman", map, new Vector3(-34f, 0f, 42f), Vector3.forward, 8.0f, 6.0f, 12.0f, 20, m.marble, m.trim);

        // 2) Kuzey Yuksek Kopru (Y = +6m! Tam genislik dikenler + donen bicak + egilmeli lazer + SIK SIPERLER!)
        CreateTrimmedPlatform("U_KoseKB", map, new Vector3(-34f, 3.0f, 60f), new Vector3(14f, 6f, 14f), m.marble, m.trim);
        BuildThemeStatue("U_HeykelKB", map, new Vector3(-38f, 6.0f, 65f), Vector3.right, m);
        BuildCorridor("U_UstKol", map, new Vector3(-27f, 6.0f, 60f), new Vector3(27f, 6.0f, 60f), 11f, 4.8f, m, true, true);
        BuildSpinningBladeTrap("DonerEngel_U1", cover, new Vector3(-10f, 6.48f, 60f), 9.6f, 108f, m);
        BuildCrouchLaser("Lazer_U2", cover, new Vector3(6f, 6.0f, 60f), 10.8f, false, m);
        BuildSpikeTrap("Diken_U1", cover, new Vector3(18f, 6.02f, 60f), 5.0f, 10.8f, m); // Tam genislik: kenardan gecis yok!

        // 3) Dogu Yuksek Kule (+34, Y=+6m) -> ILK ZIPLINE ILE GUNEYE UCUS (46m ucus, Y: +6m -> +1m!)
        CreateTrimmedPlatform("U_KoseKD", map, new Vector3(34f, 3.0f, 60f), new Vector3(14f, 6f, 14f), m.marble, m.trim);
        BuildThemeStatue("U_HeykelKD", map, new Vector3(39f, 6.0f, 64f), Vector3.left, m);
        BuildStealthCoverChain("Gizlilik_U2a", cover, new Vector3(-24f, 6.0f, 60f), new Vector3(-15f, 6.0f, 60f), 2, m);
        BuildStealthCoverChain("Gizlilik_U2b", cover, new Vector3(-3f, 6.0f, 60f), new Vector3(3f, 6.0f, 60f), 2, m);
        BuildStealthCoverChain("Gizlilik_U2c", cover, new Vector3(10f, 6.0f, 60f), new Vector3(31f, 6.0f, 60f), 4, m);

        // Zipline inis platformu (+34, Y=+1m, Z=+14) -> Dogu Bitis Kulesi (+62, Y=+1m, Z=+14)
        CreateTrimmedPlatform("U_ZiplineInis", map, new Vector3(34f, 0.5f, 12f), new Vector3(16f, 1f, 18f), m.marble, m.trim);
        BuildZipline("Zipline_Gunbatimi", map, new Vector3(34f, 6.0f, 54f), new Vector3(34f, 1.0f, 16f), m);

        BuildCorridor("U_SonKol", map, new Vector3(42f, 1.0f, 12f), new Vector3(54f, 1.0f, 12f), 11f, 4.6f, m, true, true);
        CreateTrimmedPlatform("U_BitisKulesi", map, new Vector3(66f, 0.5f, 12f), new Vector3(26f, 1.0f, 22f), m.marble, m.trim);
        BuildStealthCoverChain("Gizlilik_U3", cover, new Vector3(44f, 1.0f, 12f), new Vector3(71f, 1.0f, 12f), 6, m);
        BuildThemeStatue("U_HeykelBitis1", map, new Vector3(74f, 1.0f, 4f), Vector3.left, m);
        BuildThemeStatue("U_HeykelBitis2", map, new Vector3(74f, 1.0f, 20f), Vector3.left, m);
        CreateHeavenArch("Kemer_UBitis", map, new Vector3(75f, 1.0f, 12f), 7.2f, 4.4f, m.marble, m.trim);

        BuildLevelEnvironment(m, WorldMood.SunsetBridges);

        DuelGameManager gm = InitLevelCore(2, "OyunDeneme3", l2Spawn, new Vector3(76f, 1.0f, 12f), m,
            out GameObject playerObj, out FirstPersonController fps, out HealthComponent pHealth);
        gm.fallKillsPlayer = true;
        GiveStartingWeapon(gm, WeaponType.Bat);

        BuildHologramPedestal("Holo_TabancaU", new Vector3(-34.0f, 6.02f, 63.5f), WeaponType.Pistol, false, m);
        BuildAmmoCrate("Cephane_U", new Vector3(31.0f, 6.02f, 63.5f), m);
        BuildHealthHologram("CanHologram_U1", new Vector3(-37.0f, 6.02f, 57.5f), m);
        BuildHealthHologram("CanHologram_U2", new Vector3(34f, 1.02f, 8f), m);

        BotController b1 = SpawnBot("Bati Kol Kabadayisi (Sopa)", new Vector3(-34f, 1.05f, 20f),
            new Vector3(-37f, 1.05f, 12f), new Vector3(-31f, 1.05f, 34f), new Vector3(-34f, 1.05f, 22f),
            Vector3.forward, new Vector2(-39f, 6f), new Vector2(-29f, 40f),
            BotWeaponType.Bat, 26f, playerObj.transform, fps, pHealth, gm, m, out HealthComponent b1H);

        SpawnBot("Ust Kopru Suikastcisi (Bicak)", new Vector3(0f, 7.05f, 60f),
            new Vector3(-16f, 7.05f, 60f), new Vector3(14f, 7.05f, 60f), new Vector3(0f, 7.05f, 58f),
            Vector3.right, new Vector2(-26f, 55f), new Vector2(26f, 65f),
            BotWeaponType.Knife, 26f, playerObj.transform, fps, pHealth, gm, m, out _);

        SpawnBot("Zipline Kule Muhafizi (Tabanca)", new Vector3(34f, 7.05f, 60f),
            new Vector3(30f, 7.05f, 56f), new Vector3(38f, 7.05f, 64f), new Vector3(34f, 7.05f, 58f),
            Vector3.left, new Vector2(28f, 54f), new Vector2(40f, 66f),
            BotWeaponType.Pistol, 28f, playerObj.transform, fps, pHealth, gm, m, out _);

        SpawnBot("Gunbatimi Kule Muhafizi (Tabanca)", new Vector3(68f, 2.05f, 12f),
            new Vector3(62f, 2.05f, 4f), new Vector3(72f, 2.05f, 20f), new Vector3(64f, 2.05f, 12f),
            Vector3.left, new Vector2(54f, 2f), new Vector2(77f, 22f),
            BotWeaponType.Pistol, 29f, playerObj.transform, fps, pHealth, gm, m, out _);

        BindPrimaryBot(gm, b1, b1H);
    }

    // ==================== BOLUM 3 (GECE ORMANI): COK YUKARI CIKILAN SPIRAL KULE (0m -> +20m TIRMANIS! 4 Bot) ====================
    private static void BuildLevel3_NatureSpiralTree()
    {
        SharedMats m = LoadMaterials(WorldTheme.Nature);
        Transform map = new GameObject("ParkurHaritasi").transform;
        Transform cover = new GameObject("SiperlerVeTuzaklar").transform;

        // 0) ACILIS PARKURU (Bölüm 3 — Gece ormani zikzak parkur)
        Vector3 l3Spawn = BuildOpeningParkour("Parkur_B3", map, cover, new Vector3(-32f, 0f, -34f), Vector3.forward, 3, m);

        // YUKARI TIRMANIS MAPI #1: 5 ayri ayak izli yuksek kat (Y = 0 -> 4 -> 8 -> 12 -> 16 -> 20m, SIFIR CAKISMA!)
        // Kat 0 (Y = 0m, Giris): X[-42..-22], Z[-34..-14]
        CreateTrimmedPlatform("Orman_Kat0", map, new Vector3(-32f, -0.5f, -24f), new Vector3(20f, 1f, 20f), m.floor, m.trim);
        BuildStaircase("Orman_M0to1", map, new Vector3(-32f, 0f, -14f), Vector3.forward, 7.5f, 4.0f, 10.0f, 16, m.wood, m.trim);

        // Kat 1 (Y = 4m): X[-42..-22], Z[-4..+16] -> Doguya merdiven
        CreateTrimmedPlatform("Orman_Kat1", map, new Vector3(-32f, 2.0f, 6f), new Vector3(20f, 4f, 20f), m.wood, m.trim);
        BuildStealthCoverChain("Gizlilik_O1", cover, new Vector3(-32f, 4.0f, 0f), new Vector3(-32f, 4.0f, 12f), 3, m);
        BuildStaircase("Orman_M1to2", map, new Vector3(-22f, 4.0f, 6f), Vector3.right, 7.5f, 4.0f, 12.0f, 16, m.wood, m.trim);

        // Kat 2 (Y = 8m): X[-10..+22], Z[-2..+14] -> Ziplama Lazeri + Donen Bicak!
        CreateTrimmedPlatform("Orman_Kat2", map, new Vector3(6f, 4.0f, 6f), new Vector3(32f, 8f, 16f), m.wood, m.trim);
        BuildJumpLaser("Orman_LazerZ", cover, new Vector3(-2f, 8.0f, 6f), 15.6f, false, false, 0f, m);
        BuildSpinningBladeTrap("Orman_Doner", cover, new Vector3(10f, 8.48f, 6f), 10.0f, 115f, m);
        BuildStaircase("Orman_M2to3", map, new Vector3(14f, 8.0f, 14f), Vector3.forward, 7.5f, 4.0f, 12.0f, 16, m.wood, m.trim);

        // Kat 3 (Y = 12m): X[+3..+25], Z[+26..+46] -> Batiya merdiven + Gizlilik duvarlari
        CreateTrimmedPlatform("Orman_Kat3", map, new Vector3(14f, 6.0f, 36f), new Vector3(22f, 12f, 20f), m.wood, m.trim);
        BuildStealthCoverChain("Gizlilik_O2", cover, new Vector3(14f, 12.0f, 30f), new Vector3(14f, 12.0f, 42f), 3, m);
        BuildStaircase("Orman_M3to4", map, new Vector3(3f, 12.0f, 36f), Vector3.left, 7.5f, 4.0f, 12.0f, 16, m.wood, m.trim);

        // Kat 4 (Y = 16m): X[-33..-9], Z[+27..+45] -> Egilme Lazeri + Kuzeye Son Tirmanis
        CreateTrimmedPlatform("Orman_Kat4", map, new Vector3(-21f, 8.0f, 36f), new Vector3(24f, 16f, 18f), m.wood, m.trim);
        BuildCrouchLaser("Orman_LazerE", cover, new Vector3(-15f, 16.0f, 36f), 17.6f, false, m);
        BuildStaircase("Orman_M4to5", map, new Vector3(-21f, 16.0f, 45f), Vector3.forward, 7.5f, 4.0f, 12.0f, 16, m.wood, m.trim);

        // Kat 5 ZIRVE (Y = +20m!): X[-35..-7], Z[+57..+83] -> Ay isigi zirve tapinagi!
        CreateTrimmedPlatform("Orman_Kat5_Zirve", map, new Vector3(-21f, 10.0f, 70f), new Vector3(28f, 20f, 26f), m.marble, m.trim);
        BuildStealthCoverChain("Gizlilik_O3", cover, new Vector3(-21f, 20.0f, 62f), new Vector3(-21f, 20.0f, 76f), 3, m);
        CreateHeavenArch("Kemer_OrmanZirve", map, new Vector3(-21f, 20.0f, 80f), 7.5f, 4.8f, m.marble, m.trim);

        BuildLevelEnvironment(m, WorldMood.MoonlitForestNight);

        DuelGameManager gm = InitLevelCore(3, "OyunDeneme4", l3Spawn, new Vector3(-21f, 20.0f, 81f), m,
            out GameObject playerObj, out FirstPersonController fps, out HealthComponent pHealth);
        GiveStartingWeapon(gm, WeaponType.Knife);

        BuildHologramPedestal("Holo_YayOrman", new Vector3(-38.0f, 4.02f, 6.0f), WeaponType.Bow, false, m);
        BuildAmmoCrate("Cephane_Orman", new Vector3(20.0f, 12.02f, 36.0f), m);
        BuildHealthHologram("CanHologram_O1", new Vector3(18f, 8.02f, 6f), m);
        BuildHealthHologram("CanHologram_O2", new Vector3(-28f, 16.02f, 36f), m);
        BuildThemeStatue("Orman_Totem1", map, new Vector3(-40f, 0f, -20f), Vector3.right, m);
        BuildThemeStatue("Orman_Totem2", map, new Vector3(22f, 12.0f, 43f), Vector3.left, m);
        BuildThemeStatue("Orman_Totem3", map, new Vector3(-31f, 20.0f, 78f), Vector3.back, m);
        BuildThemeStatue("Orman_Totem4", map, new Vector3(-11f, 20.0f, 78f), Vector3.back, m);

        BotController b1 = SpawnBot("Kat 1 Nobetcisi (Sopa)", new Vector3(-32f, 5.05f, 8f),
            new Vector3(-38f, 5.05f, 2f), new Vector3(-26f, 5.05f, 12f), new Vector3(-32f, 5.05f, 6f),
            Vector3.back, new Vector2(-41f, -3f), new Vector2(-23f, 15f),
            BotWeaponType.Bat, 24f, playerObj.transform, fps, pHealth, gm, m, out HealthComponent b1H);

        SpawnBot("Kat 3 Suikastcisi (Bicak)", new Vector3(14f, 13.05f, 36f),
            new Vector3(7f, 13.05f, 30f), new Vector3(21f, 13.05f, 42f), new Vector3(14f, 13.05f, 34f),
            Vector3.back, new Vector2(4f, 27f), new Vector2(24f, 45f),
            BotWeaponType.Knife, 26f, playerObj.transform, fps, pHealth, gm, m, out _);

        SpawnBot("Kat 4 Gece Okcusu", new Vector3(-25f, 17.05f, 36f),
            new Vector3(-31f, 17.05f, 30f), new Vector3(-14f, 17.05f, 42f), new Vector3(-21f, 17.05f, 36f),
            Vector3.right, new Vector2(-32f, 28f), new Vector2(-10f, 44f),
            BotWeaponType.Bow, 30f, playerObj.transform, fps, pHealth, gm, m, out _);

        SpawnBot("20m Zirve Okcusu", new Vector3(-21f, 21.05f, 75f),
            new Vector3(-31f, 21.05f, 73f), new Vector3(-11f, 21.05f, 73f), new Vector3(-21f, 21.05f, 67f),
            Vector3.back, new Vector2(-34f, 59f), new Vector2(-8f, 82f),
            BotWeaponType.Bow, 32f, playerObj.transform, fps, pHealth, gm, m, out _);

        BindPrimaryBot(gm, b1, b1H);
    }

    // ==================== BOLUM 4 (YAGMURLU KANYON): OZGUN YUZEN ADALAR, KUTU PARKURU & ZIPLINE (Dusunce Yanarsin!) ====================
    private static void BuildLevel4_NatureCanyonBridges()
    {
        SharedMats m = LoadMaterials(WorldTheme.Nature);
        Transform map = new GameObject("ParkurHaritasi").transform;
        Transform cover = new GameObject("SiperlerVeTuzaklar").transform;

        // 1) Guney Baslangic Yamaci (tamamen acik kanyon manzarasi — onunde silah veya bot YOK, once parkur!)
        CreateTrimmedPlatform("Kanyon_Guney", map, new Vector3(0f, -0.5f, -10f), new Vector3(24f, 1f, 16f), m.floor, m.trim);
        // Ilk tabanca odulu icin ortada ayri ziplamali parkur adasi!
        CreateTrimmedPlatform("Kutu_SilahAdasi", map, new Vector3(0f, 0.0f, 5.5f), new Vector3(6.0f, 0.8f, 6.0f), m.wood, m.trim);

        // 2) SOL PARKUR ZINCIRI: Atlaya atlaya gecilen ahsap kutular -> Bati Adasi (-22, Y=1.0, Z=28)
        CreateTrimmedPlatform("Kutu_Sol1", map, new Vector3(-10f, -0.15f, 2.5f), new Vector3(5.2f, 0.8f, 5.2f), m.wood, m.trim);
        CreateTrimmedPlatform("Kutu_Sol2", map, new Vector3(-16f, 0.2f, 9.5f), new Vector3(5.0f, 0.8f, 5.0f), m.wood, m.trim);
        CreateTrimmedPlatform("Kutu_Sol3", map, new Vector3(-20.5f, 0.6f, 16.5f), new Vector3(5.0f, 0.8f, 5.0f), m.wood, m.trim);
        CreateTrimmedPlatform("Ada_Bati", map, new Vector3(-22f, 0.5f, 28f), new Vector3(18f, 1.0f, 18f), m.marble, m.trim);
        BuildStealthCoverChain("Gizlilik_Bati4", cover, new Vector3(-22f, 1.0f, 22f), new Vector3(-22f, 1.0f, 32f), 2, m);

        // 3) SAG PARKUR ZINCIRI: Atlaya atlaya gecilen kutular -> Dogu Adasi (+22, Y=1.4, Z=28)
        CreateTrimmedPlatform("Kutu_Sag1", map, new Vector3(10f, -0.05f, 2.5f), new Vector3(5.2f, 0.8f, 5.2f), m.wood, m.trim);
        CreateTrimmedPlatform("Kutu_Sag2", map, new Vector3(16f, 0.4f, 9.5f), new Vector3(5.0f, 0.8f, 5.0f), m.wood, m.trim);
        CreateTrimmedPlatform("Kutu_Sag3", map, new Vector3(20.5f, 0.85f, 16.5f), new Vector3(5.0f, 0.8f, 5.0f), m.wood, m.trim);
        CreateTrimmedPlatform("Ada_Dogu", map, new Vector3(22f, 0.7f, 28f), new Vector3(18f, 1.4f, 18f), m.marble, m.trim);
        BuildStealthCoverChain("Gizlilik_Dogu4", cover, new Vector3(22f, 1.4f, 22f), new Vector3(22f, 1.4f, 32f), 2, m);

        // 4) MERKEZ BUYUK ADA (0, Y=2.0, Z=58) — Hem kutu parkuruyla hem Dogu Kulesi Zipline'i ile ulasilir!
        CreateTrimmedPlatform("Kutu_MerkezSol", map, new Vector3(-13f, 1.25f, 42f), new Vector3(5.4f, 0.8f, 5.4f), m.wood, m.trim);
        CreateTrimmedPlatform("Kutu_MerkezSag", map, new Vector3(13f, 1.45f, 42f), new Vector3(5.4f, 0.8f, 5.4f), m.wood, m.trim);
        CreateTrimmedPlatform("Ada_Merkez", map, new Vector3(0f, 1.0f, 58f), new Vector3(28f, 2.0f, 24f), m.marble, m.trim);
        BuildStealthCoverChain("Gizlilik_Merkez4", cover, new Vector3(0f, 2.0f, 50f), new Vector3(0f, 2.0f, 64f), 3, m);
        BuildSpinningBladeTrap("Doner_AdaMerkez", cover, new Vector3(0f, 2.48f, 58f), 8.6f, 115f, m);

        // Dogu Adasindan Merkez Adaya Hizli Kanyon Zipline Kulesi!
        CreateTrimmedPlatform("Kule_Zip4", map, new Vector3(22f, 2.9f, 34f), new Vector3(6.4f, 4.4f, 6.4f), m.wood, m.trim);
        BuildLadder("Merd_Zip4", map, new Vector3(22f, 1.4f, 30.72f), 3.7f, Vector3.back, m.wood, m.trim);
        BuildZipline("Zipline_Kanyon1", map, new Vector3(22f, 5.1f, 34f), new Vector3(8f, 2.0f, 52f), m);

        // 5) KUZEY-DOGU BITIS ADASI (+32, Y=3.0, Z=90) — Atlaya atlaya kutu koprusu + alternatif Bati-Merkez Zipline!
        CreateTrimmedPlatform("Kutu_Bitis1", map, new Vector3(14f, 2.0f, 72f), new Vector3(5.4f, 0.8f, 5.4f), m.wood, m.trim);
        CreateTrimmedPlatform("Kutu_Bitis2", map, new Vector3(22f, 2.4f, 78f), new Vector3(5.4f, 0.8f, 5.4f), m.wood, m.trim);
        CreateTrimmedPlatform("Ada_Bitis", map, new Vector3(32f, 1.5f, 92f), new Vector3(24f, 3.0f, 24f), m.floor, m.trim);
        BuildJumpLaser("Kanyon_LazerBitis", cover, new Vector3(32f, 3.0f, 84f), 14.0f, true, false, 0f, m);
        BuildStealthCoverChain("Gizlilik_K4", cover, new Vector3(32f, 3.0f, 86f), new Vector3(32f, 3.0f, 96f), 3, m);
        CreateHeavenArch("Kemer_KanyonBitis", map, new Vector3(32f, 3.0f, 101f), 7.5f, 4.6f, m.marble, m.trim);

        BuildLevelEnvironment(m, WorldMood.RainyCanyonTwilight);

        DuelGameManager gm = InitLevelCore(4, "OyunDeneme5", new Vector3(0f, 1.05f, -14f), new Vector3(32f, 3.0f, 102f), m,
            out GameObject playerObj, out FirstPersonController fps, out HealthComponent pHealth);
        gm.fallKillsPlayer = true; // Adalardan kanyon nehrine dusersen yanarsin!
        gm.fallResetY = -7.5f;
        GiveStartingWeapon(gm, WeaponType.Knife);

        // Silahlar baslangic platformunda degil, parkurla atladigin adalarda (duvar/kule cakismasi SIFIR!)
        BuildHologramPedestal("Holo_TabancaGiris", new Vector3(0f, 0.42f, 5.5f), WeaponType.Pistol, false, m);
        BuildHologramPedestal("Holo_YayBati", new Vector3(-16.5f, 1.02f, 27.5f), WeaponType.Bow, false, m);
        BuildHologramPedestal("Holo_AK47Dogu", new Vector3(16.5f, 1.42f, 26.5f), WeaponType.AK47, false, m);
        BuildHologramPedestal("Holo_SniperMerkez", new Vector3(0f, 2.02f, 66.5f), WeaponType.Sniper, false, m);
        BuildAmmoCrate("Cephane_Merkez", new Vector3(-9f, 2.02f, 64f), m);
        BuildHealthHologram("CanHologram_K4_1", new Vector3(-27f, 1.02f, 24f), m);
        BuildHealthHologram("CanHologram_K4_2", new Vector3(9f, 2.02f, 64f), m);
        BuildThemeStatue("Kanyon_Totem1", map, new Vector3(-9f, 0f, -15f), Vector3.forward, m);
        BuildThemeStatue("Kanyon_Totem2", map, new Vector3(9f, 0f, -15f), Vector3.forward, m);
        BuildThemeStatue("Kanyon_Totem3", map, new Vector3(24f, 3.0f, 100f), Vector3.back, m);
        BuildThemeStatue("Kanyon_Totem4", map, new Vector3(40f, 3.0f, 100f), Vector3.back, m);

        BotController b1 = SpawnBot("Bati Ada Okcusu", new Vector3(-22f, 2.05f, 29f),
            new Vector3(-28f, 2.05f, 28f), new Vector3(-16f, 2.05f, 28f), new Vector3(-22f, 2.05f, 23f),
            Vector3.back, new Vector2(-30f, 20f), new Vector2(-14f, 36f),
            BotWeaponType.Bow, 30f, playerObj.transform, fps, pHealth, gm, m, out HealthComponent b1H);

        SpawnBot("Dogu Ada Rifler (AK-47)", new Vector3(22f, 2.45f, 29f),
            new Vector3(16f, 2.45f, 28f), new Vector3(28f, 2.45f, 28f), new Vector3(22f, 2.45f, 23f),
            Vector3.back, new Vector2(14f, 20f), new Vector2(30f, 36f),
            BotWeaponType.AK47, 30f, playerObj.transform, fps, pHealth, gm, m, out _);

        // Merkez adada 2 BOT BIRDEN (AK-47 + Sopali Kabadayi takim!)
        SpawnBot("Merkez Rifler (AK-47)", new Vector3(-6f, 3.05f, 62f),
            new Vector3(-12f, 3.05f, 60f), new Vector3(-1f, 3.05f, 64f), new Vector3(-6f, 3.05f, 54f),
            Vector3.back, new Vector2(-13f, 47f), new Vector2(13f, 69f),
            BotWeaponType.AK47, 30f, playerObj.transform, fps, pHealth, gm, m, out _);

        SpawnBot("Merkez Kabadayi (Sopa)", new Vector3(6f, 3.05f, 58f),
            new Vector3(2f, 3.05f, 52f), new Vector3(11f, 3.05f, 64f), new Vector3(6f, 3.05f, 54f),
            Vector3.back, new Vector2(-13f, 47f), new Vector2(13f, 69f),
            BotWeaponType.Bat, 28f, playerObj.transform, fps, pHealth, gm, m, out _);

        SpawnBot("Bitis Ada Keskin Nisancisi", new Vector3(32f, 4.05f, 96f),
            new Vector3(24f, 4.05f, 94f), new Vector3(40f, 4.05f, 94f), new Vector3(32f, 4.05f, 88f),
            Vector3.back, new Vector2(21f, 81f), new Vector2(43f, 103f),
            BotWeaponType.Sniper, 36f, playerObj.transform, fps, pHealth, gm, m, out _);

        BindPrimaryBot(gm, b1, b1H);
    }

    // ==================== BOLUM 5 (HAVA): COK YUKARI CIKILAN GOK TAPINAGI + CIFT ZIPLINE! (0m -> +20m) ====================
    private static void BuildLevel5_AirFloatingIslands()
    {
        SharedMats m = LoadMaterials(WorldTheme.Air);
        Transform map = new GameObject("ParkurHaritasi").transform;
        Transform cover = new GameObject("SiperlerVeTuzaklar").transform;

        // 0) ACILIS PARKURU (Bölüm 5 — Bulutlarin uzerinde sicrama parkuru!)
        Vector3 l5Spawn = BuildOpeningParkour("Parkur_B5", map, cover, new Vector3(-51f, 0f, 0f), Vector3.right, 5, m);

        // YUKARI TIRMANIS + CIFT ZIPLINE: 0m -> 7m -> 14m -> 20m -> ZIPLINE 1 (12m) -> 18m -> ZIPLINE 2 (10m)!
        CreateTrimmedPlatform("Gok_Ada1", map, new Vector3(-42f, -0.5f, 0f), new Vector3(18f, 1f, 18f), m.floor, m.trim);
        BuildStaircase("Gok_M1", map, new Vector3(-33f, 0f, 0f), Vector3.right, 7.0f, 7.0f, 14.0f, 22, m.marble, m.trim);

        CreateTrimmedPlatform("Gok_Ada2", map, new Vector3(-11f, 3.5f, 0f), new Vector3(18f, 7f, 18f), m.marble, m.trim);
        BuildStealthCoverChain("Gizlilik_G1", cover, new Vector3(-16f, 7.0f, 0f), new Vector3(-6f, 7.0f, 0f), 2, m);
        BuildStaircase("Gok_M2", map, new Vector3(-11f, 7.0f, 9f), Vector3.forward, 7.0f, 7.0f, 14.0f, 22, m.marble, m.trim);

        CreateTrimmedPlatform("Gok_Ada3_Kule", map, new Vector3(-11f, 7.0f, 31f), new Vector3(18f, 14f, 18f), m.marble, m.trim);
        BuildJumpLaser("Gok_Lazer1", cover, new Vector3(-11f, 14.0f, 28f), 17.6f, true, false, 0f, m);
        BuildStaircase("Gok_M3", map, new Vector3(-2f, 14.0f, 31f), Vector3.right, 7.0f, 6.0f, 12.0f, 18, m.marble, m.trim);

        // 20m YUKSEKLIKTE ZIPLINE #1 KULESI! -> (+50, Y=12m, Z=31)
        CreateTrimmedPlatform("Gok_ZirveZip1", map, new Vector3(18f, 10.0f, 31f), new Vector3(16f, 20f, 16f), m.marble, m.trim);
        CreateTrimmedPlatform("Gok_Ada4", map, new Vector3(54f, 6.0f, 31f), new Vector3(20f, 12f, 20f), m.marble, m.trim);
        BuildZipline("Zipline_Gok1", map, new Vector3(24f, 20.0f, 31f), new Vector3(48f, 12.0f, 31f), m);
        BuildStealthCoverChain("Gizlilik_G2", cover, new Vector3(48f, 12.0f, 31f), new Vector3(60f, 12.0f, 31f), 2, m);

        // Tekrar yukari (12m -> 18m) -> ZIPLINE #2 -> Bitis Zirvesi (Y = 10m)!
        BuildStaircase("Gok_M4", map, new Vector3(54f, 12.0f, 41f), Vector3.forward, 7.0f, 6.0f, 12.0f, 18, m.marble, m.trim);
        CreateTrimmedPlatform("Gok_Zip2Kule", map, new Vector3(54f, 9.0f, 61f), new Vector3(16f, 18f, 16f), m.marble, m.trim);
        CreateTrimmedPlatform("Gok_ZirveBitis", map, new Vector3(54f, 5.0f, 102f), new Vector3(26f, 10f, 28f), m.marble, m.trim);
        BuildZipline("Zipline_Gok2", map, new Vector3(54f, 18.0f, 67f), new Vector3(54f, 10.0f, 92f), m);
        BuildStealthCoverChain("Gizlilik_G3", cover, new Vector3(54f, 10.0f, 94f), new Vector3(54f, 10.0f, 108f), 3, m);

        BuildLevelEnvironment(m, WorldMood.SkySanctuaryDay);

        DuelGameManager gm = InitLevelCore(5, "OyunDeneme6", l5Spawn, new Vector3(54f, 10.0f, 112f), m,
            out GameObject playerObj, out FirstPersonController fps, out HealthComponent pHealth, Vector3.right);
        gm.fallKillsPlayer = true;
        GiveStartingWeapon(gm, WeaponType.Knife);

        BuildHologramPedestal("Holo_TabancaGok", new Vector3(-36f, 0.02f, 0f), WeaponType.Pistol, false, m);
        BuildHologramPedestal("Holo_AK47Gok", new Vector3(-11f, 14.02f, 36f), WeaponType.AK47, false, m);
        BuildHologramPedestal("Holo_SniperGok", new Vector3(54f, 18.02f, 61f), WeaponType.Sniper, false, m);
        BuildAmmoCrate("Cephane_Gok", new Vector3(54f, 12.02f, 36f), m);
        BuildHealthHologram("CanHologram_G5_1", new Vector3(-16f, 14.02f, 34f), m);
        BuildHealthHologram("CanHologram_G5_2", new Vector3(50f, 12.02f, 26f), m);
        BuildThemeStatue("Gok_Obelisk1", map, new Vector3(-48f, 0f, -6f), Vector3.right, m);
        BuildThemeStatue("Gok_Obelisk2", map, new Vector3(18f, 20.0f, 37f), Vector3.back, m);
        BuildThemeStatue("Gok_Obelisk3", map, new Vector3(44f, 10.0f, 111f), Vector3.back, m);
        BuildThemeStatue("Gok_Obelisk4", map, new Vector3(64f, 10.0f, 111f), Vector3.back, m);

        BotController b1 = SpawnBot("Gok Muhafizi (Tabanca)", new Vector3(-11f, 8.05f, 0f),
            new Vector3(-16f, 8.05f, -4f), new Vector3(-6f, 8.05f, 4f), new Vector3(-11f, 8.05f, 0f),
            Vector3.left, new Vector2(-19f, -8f), new Vector2(-3f, 8f),
            BotWeaponType.Pistol, 28f, playerObj.transform, fps, pHealth, gm, m, out HealthComponent b1H);

        SpawnBot("20m Kule Rifler (AK-47)", new Vector3(18f, 21.05f, 31f),
            new Vector3(13f, 21.05f, 26f), new Vector3(23f, 21.05f, 36f), new Vector3(16f, 21.05f, 31f),
            Vector3.left, new Vector2(11f, 24f), new Vector2(25f, 38f),
            BotWeaponType.AK47, 30f, playerObj.transform, fps, pHealth, gm, m, out _);

        SpawnBot("Ada 4 Rifler (AK-47)", new Vector3(56f, 13.05f, 31f),
            new Vector3(48f, 13.05f, 25f), new Vector3(60f, 13.05f, 37f), new Vector3(52f, 13.05f, 31f),
            Vector3.left, new Vector2(45f, 22f), new Vector2(63f, 40f),
            BotWeaponType.AK47, 30f, playerObj.transform, fps, pHealth, gm, m, out _);

        SpawnBot("Gok Zirve Hitman (Sniper)", new Vector3(54f, 11.05f, 108f),
            new Vector3(45f, 11.05f, 106f), new Vector3(63f, 11.05f, 106f), new Vector3(54f, 11.05f, 98f),
            Vector3.back, new Vector2(42f, 90f), new Vector2(66f, 115f),
            BotWeaponType.Sniper, 36f, playerObj.transform, fps, pHealth, gm, m, out _);

        BindPrimaryBot(gm, b1, b1H);
    }

    // ==================== BOLUM 6 (GECE FIRTINASI): ASAGI INILEN DEV KALE (+18m -> 0m) + ZIPLINE + MINIGUN BOSS! ====================
    private static void BuildLevel6_AirSkyTerraces()
    {
        SharedMats m = LoadMaterials(WorldTheme.Air);
        Transform map = new GameObject("ParkurHaritasi").transform;
        Transform cover = new GameObject("SiperlerVeTuzaklar").transform;

        // 0) ACILIS PARKURU (Bölüm 6 — 18m yukseklikte firtina parkuru!)
        Vector3 l6Spawn = BuildOpeningParkour("Parkur_B6", map, cover, new Vector3(-38f, 18.0f, -15f), Vector3.forward, 6, m);

        // ASAGI INIS MAPI #1: +18m Zirveden baslayip kademe kademe 0m Firtina Kalesine inersin!
        CreateTrimmedPlatform("F_BaslangicZirve", map, new Vector3(-38f, 9.0f, -6f), new Vector3(18f, 18f, 18f), m.floor, m.trim);
        BuildStaircase("F_Inis1", map, new Vector3(-38f, 12.0f, 17f), Vector3.back, 8.0f, 6.0f, 14.0f, 20, m.marble, m.trim);

        // Kat 12m (Kuzey-Bati -> Doguya koridor + Lazerler + 2 Bot!)
        CreateTrimmedPlatform("F_Kat12", map, new Vector3(-38f, 6.0f, 26f), new Vector3(18f, 12f, 18f), m.marble, m.trim);
        BuildCorridor("F_KuzeySur", map, new Vector3(-29f, 12.0f, 26f), new Vector3(29f, 12.0f, 26f), 12f, 5.0f, m, true, true);
        BuildJumpLaser("F_Lazer1", cover, new Vector3(-16f, 12.0f, 26f), 11.8f, false, false, 0f, m);
        BuildCrouchLaser("F_Lazer2", cover, new Vector3(-4f, 12.0f, 26f), 11.8f, false, m);
        BuildStealthCoverChain("Gizlilik_F1", cover, new Vector3(4f, 12.0f, 26f), new Vector3(26f, 12.0f, 26f), 3, m);

        // Kat 12m Dogu Kule -> DIK ZIPLINE ILE 4m PLATFORMUNA INIS!
        CreateTrimmedPlatform("F_KoseKD", map, new Vector3(38f, 6.0f, 26f), new Vector3(18f, 12f, 18f), m.marble, m.trim);
        CreateTrimmedPlatform("F_Kat4", map, new Vector3(38f, 2.0f, -14f), new Vector3(18f, 4f, 20f), m.marble, m.trim);
        BuildZipline("Zipline_FirtinaInis", map, new Vector3(38f, 12.0f, 18f), new Vector3(38f, 4.0f, -8f), m);

        // 4m -> 0m son inis -> MINIGUN BOSS ARENASI (Y = 0m, kalin siper duvarlari!)
        BuildStaircase("F_Inis2", map, new Vector3(55f, 0f, -14f), Vector3.left, 8.0f, 4.0f, 8.0f, 14, m.marble, m.trim);
        CreateTrimmedPlatform("F_BossArena", map, new Vector3(72f, -0.5f, -14f), new Vector3(34f, 1.0f, 32f), m.marble, m.trim);
        CreateBox("Siper_FB1", cover, new Vector3(61f, 1.3f, -20f), new Vector3(1.2f, 2.6f, 5.0f), m.wall);
        CreateBox("Siper_FB2", cover, new Vector3(61f, 1.3f, -8f), new Vector3(1.2f, 2.6f, 5.0f), m.wall);
        CreateBox("Siper_FB3", cover, new Vector3(70f, 1.3f, -14f), new Vector3(1.2f, 2.6f, 5.4f), m.wall);
        CreateBox("Siper_FB4", cover, new Vector3(70f, 1.3f, -24f), new Vector3(1.2f, 2.6f, 4.4f), m.wall);
        CreateBox("Siper_FB5", cover, new Vector3(70f, 1.3f, -4f), new Vector3(1.2f, 2.6f, 4.4f), m.wall);

        BuildLevelEnvironment(m, WorldMood.StormNightFortress);

        DuelGameManager gm = InitLevelCore(6, "OyunDeneme7", l6Spawn, new Vector3(85f, 0f, -14f), m,
            out GameObject playerObj, out FirstPersonController fps, out HealthComponent pHealth);
        GiveStartingWeapon(gm, WeaponType.Knife);

        BuildHologramPedestal("Holo_AK47_F", new Vector3(-38f, 12.02f, 29f), WeaponType.AK47, false, m);
        BuildHologramPedestal("Holo_Sniper_F", new Vector3(38f, 12.02f, 29f), WeaponType.Sniper, false, m);
        BuildAmmoCrate("Cephane_F1", new Vector3(38f, 4.02f, -18f), m);
        BuildAmmoCrate("Cephane_F2", new Vector3(58f, 0.02f, -4f), m);
        BuildHealthHologram("CanHologram_F6_1", new Vector3(-34f, 12.02f, 22f), m);
        BuildHealthHologram("CanHologram_F6_2", new Vector3(58f, 0.02f, -24f), m);
        BuildThemeStatue("Firtina_Heykel1", map, new Vector3(-44f, 18.0f, -12f), Vector3.forward, m);
        BuildThemeStatue("Firtina_Heykel2", map, new Vector3(44f, 12.0f, 32f), Vector3.back, m);
        BuildThemeStatue("Firtina_Heykel3", map, new Vector3(84f, 0f, -26f), Vector3.left, m);
        BuildThemeStatue("Firtina_Heykel4", map, new Vector3(84f, 0f, -2f), Vector3.left, m);

        BotController b1 = SpawnBot("Kuzey Sur Rifler (AK-47)", new Vector3(14f, 13.05f, 26f),
            new Vector3(4f, 13.05f, 26f), new Vector3(28f, 13.05f, 26f), new Vector3(12f, 13.05f, 24f),
            Vector3.left, new Vector2(-26f, 21f), new Vector2(32f, 31f),
            BotWeaponType.AK47, 30f, playerObj.transform, fps, pHealth, gm, m, out HealthComponent b1H);

        SpawnBot("Kuzey Sur Kabadayisi (Sopa)", new Vector3(22f, 13.05f, 28f),
            new Vector3(10f, 13.05f, 26f), new Vector3(30f, 13.05f, 26f), new Vector3(18f, 13.05f, 26f),
            Vector3.left, new Vector2(-26f, 21f), new Vector2(32f, 31f),
            BotWeaponType.Bat, 28f, playerObj.transform, fps, pHealth, gm, m, out _);

        SpawnBot("Inis Muhafizi (AK-47)", new Vector3(38f, 5.05f, -16f),
            new Vector3(32f, 5.05f, -20f), new Vector3(44f, 5.05f, -12f), new Vector3(38f, 5.05f, -10f),
            Vector3.forward, new Vector2(30f, -23f), new Vector2(46f, -5f),
            BotWeaponType.AK47, 30f, playerObj.transform, fps, pHealth, gm, m, out _);

        // Bosslar son 3 bolumde (8, 9, 10) oldugu icin Bolum 6 finalinde Elit 2'li Muhafiz takimi var!
        SpawnBot("Firtina Elit Rifler (AK-47)", new Vector3(76f, 1.05f, -20f),
            new Vector3(70f, 1.05f, -26f), new Vector3(82f, 1.05f, -14f), new Vector3(74f, 1.05f, -20f),
            Vector3.left, new Vector2(58f, -28f), new Vector2(86f, 0f),
            BotWeaponType.AK47, 34f, playerObj.transform, fps, pHealth, gm, m, out _);

        SpawnBot("Firtina Elit Keskin Nisanci", new Vector3(80f, 1.05f, -8f),
            new Vector3(74f, 1.05f, -14f), new Vector3(84f, 1.05f, -2f), new Vector3(76f, 1.05f, -8f),
            Vector3.left, new Vector2(58f, -28f), new Vector2(86f, 0f),
            BotWeaponType.Sniper, 38f, playerObj.transform, fps, pHealth, gm, m, out _);

        BindPrimaryBot(gm, b1, b1H);
    }

    // ==================== BOLUM 7 (GECE LIMANI): DEV ISKELE + LIMAN VINC ZIPLINE'I! (~155m, 4 Bot) ====================
    private static void BuildLevel7_WaterCrystalPiers()
    {
        SharedMats m = LoadMaterials(WorldTheme.Water);
        Transform map = new GameObject("ParkurHaritasi").transform;
        Transform cover = new GameObject("SiperlerVeTuzaklar").transform;

        CreateDecorPart("LagunSuyu", map, PrimitiveType.Plane, new Vector3(15f, -1.6f, 32f), Vector3.zero, new Vector3(26f, 1f, 26f), m.sea);

        // 0) ACILIS PARKURU (Bölüm 7 — Gece lagunu uzerinde yuzen sandik parkuru!)
        Vector3 l7Spawn = BuildOpeningParkour("Parkur_B7", map, cover, new Vector3(-36f, 0f, -14f), Vector3.forward, 7, m);

        CreateTrimmedPlatform("Liman_Baslangic", map, new Vector3(-36f, -0.5f, -6f), new Vector3(18f, 1f, 16f), m.wood, m.trim);
        BuildCorridor("Liman_Bati", map, new Vector3(-36f, 0f, 2f), new Vector3(-36f, 0f, 56f), 11f, 3.2f, m, true, true);
        BuildJumpLaser("Liman_Lazer1", cover, new Vector3(-36f, 0f, 24f), 10.8f, true, false, 0f, m);
        BuildStealthCoverChain("Gizlilik_L1", cover, new Vector3(-36f, 0f, 30f), new Vector3(-36f, 0f, 52f), 3, m);

        // Bati Vinc Kulesine Tirmanis (Y = 0 -> +9m!) -> DENIZ USTUNDEN 54m ZIPLINE!
        CreateTrimmedPlatform("Liman_KoseKB", map, new Vector3(-36f, -0.5f, 64f), new Vector3(16f, 1f, 16f), m.marble, m.trim);
        BuildStaircase("Liman_VincMerd", map, new Vector3(-28f, 0f, 64f), Vector3.right, 7.0f, 9.0f, 16.0f, 26, m.wood, m.trim);
        CreateTrimmedPlatform("Liman_VincZirve", map, new Vector3(-4f, 4.5f, 64f), new Vector3(16f, 9f, 16f), m.marble, m.trim);
        BuildSpinningBladeTrap("Liman_Vinc", cover, new Vector3(-4f, 9.48f, 64f), 9.2f, 120f, m);

        // Zipline Inis: Dogu Fener Iskelesi (+54, Y = 1m, Z = 64 -> 14)
        CreateTrimmedPlatform("Liman_DoguInis", map, new Vector3(48f, 0.5f, 64f), new Vector3(18f, 1f, 18f), m.marble, m.trim);
        BuildZipline("Zipline_Liman", map, new Vector3(3f, 9.0f, 64f), new Vector3(44f, 1.0f, 64f), m);

        BuildCorridor("Liman_Dogu", map, new Vector3(48f, 1.0f, 55f), new Vector3(48f, 1.0f, 20f), 11f, 3.4f, m, true, true);
        BuildCrouchLaser("Liman_Lazer2", cover, new Vector3(48f, 1.0f, 42f), 10.8f, true, m);
        BuildStealthCoverChain("Gizlilik_L2", cover, new Vector3(48f, 1.0f, 36f), new Vector3(48f, 1.0f, 22f), 2, m);

        CreateTrimmedPlatform("Liman_FenerIskele", map, new Vector3(48f, 0.5f, 6f), new Vector3(28f, 1f, 28f), m.marble, m.trim);
        BuildStealthCoverChain("Gizlilik_L3", cover, new Vector3(48f, 1.0f, 16f), new Vector3(48f, 1.0f, 0f), 3, m);

        BuildLevelEnvironment(m, WorldMood.MoonlitHarborNight);

        DuelGameManager gm = InitLevelCore(7, "OyunDeneme8", l7Spawn, new Vector3(48f, 1.0f, -5f), m,
            out GameObject playerObj, out FirstPersonController fps, out HealthComponent pHealth);
        gm.fallKillsPlayer = true;
        GiveStartingWeapon(gm, WeaponType.Bat);

        BuildHologramPedestal("Holo_YayLiman", new Vector3(-36f, 0.02f, 66f), WeaponType.Bow, false, m);
        BuildHologramPedestal("Holo_AK47Liman", new Vector3(48f, 1.02f, 66f), WeaponType.AK47, false, m);
        BuildAmmoCrate("Cephane_Liman", new Vector3(48f, 1.02f, 58f), m);
        BuildHealthHologram("CanHologram_L7_1", new Vector3(-32f, 0.02f, 60f), m);
        BuildHealthHologram("CanHologram_L7_2", new Vector3(53f, 1.02f, 60f), m);
        BuildThemeStatue("Liman_Anit1", map, new Vector3(-42f, 0f, -11f), Vector3.forward, m);
        BuildThemeStatue("Liman_Anit2", map, new Vector3(-9f, 9.0f, 69f), Vector3.right, m);
        BuildThemeStatue("Liman_Anit3", map, new Vector3(38f, 1.0f, -5f), Vector3.forward, m);
        BuildThemeStatue("Liman_Anit4", map, new Vector3(58f, 1.0f, -5f), Vector3.forward, m);

        BotController b1 = SpawnBot("Iskele Kabadayisi (Sopa)", new Vector3(-36f, 1.05f, 44f),
            new Vector3(-39f, 1.05f, 36f), new Vector3(-33f, 1.05f, 54f), new Vector3(-36f, 1.05f, 40f),
            Vector3.back, new Vector2(-41f, 10f), new Vector2(-31f, 58f),
            BotWeaponType.Bat, 27f, playerObj.transform, fps, pHealth, gm, m, out HealthComponent b1H);

        SpawnBot("Vinc Kule Okcusu", new Vector3(-2f, 10.05f, 64f),
            new Vector3(-9f, 10.05f, 60f), new Vector3(3f, 10.05f, 68f), new Vector3(-4f, 10.05f, 64f),
            Vector3.left, new Vector2(-11f, 57f), new Vector2(4f, 71f),
            BotWeaponType.Bow, 30f, playerObj.transform, fps, pHealth, gm, m, out _);

        SpawnBot("Dogu Iskele Rifler (AK-47)", new Vector3(48f, 2.05f, 28f),
            new Vector3(45f, 2.05f, 22f), new Vector3(51f, 2.05f, 48f), new Vector3(48f, 2.05f, 36f),
            Vector3.forward, new Vector2(43f, 20f), new Vector2(53f, 54f),
            BotWeaponType.AK47, 30f, playerObj.transform, fps, pHealth, gm, m, out _);

        SpawnBot("Fener Muhafizi (Sniper)", new Vector3(48f, 2.05f, -2f),
            new Vector3(38f, 2.05f, 0f), new Vector3(58f, 2.05f, 0f), new Vector3(48f, 2.05f, 8f),
            Vector3.forward, new Vector2(36f, -6f), new Vector2(60f, 18f),
            BotWeaponType.Sniper, 34f, playerObj.transform, fps, pHealth, gm, m, out _);

        BindPrimaryBot(gm, b1, b1H);
    }

    // ==================== BOLUM 8 (KRISTAL MAGARASI — SON 3 BOSS #1): PARKUR + INIS + ZIPLINE + MINIGUN BOSS (360 HP)! ====================
    private static void BuildLevel8_WaterWaterfallTower()
    {
        SharedMats m = LoadMaterials(WorldTheme.Water);
        Transform map = new GameObject("ParkurHaritasi").transform;
        Transform cover = new GameObject("SiperlerVeTuzaklar").transform;

        // 0) ACILIS PARKURU (Bölüm 8 — 16m yukseklikte kristal sutun parkuru!)
        Vector3 l8Spawn = BuildOpeningParkour("Parkur_B8", map, cover, new Vector3(-38f, 16.0f, -35f), Vector3.forward, 8, m);

        // ASAGI INIS MAPI #2: Ust magara girisinden (+16m) derin kristal boss arenasina (0m) inis!
        CreateTrimmedPlatform("Magara_Giris16", map, new Vector3(-38f, 8.0f, -26f), new Vector3(18f, 16f, 18f), m.floor, m.trim);
        BuildStaircase("Magara_Inis1", map, new Vector3(-38f, 10.0f, -3f), Vector3.back, 8.0f, 6.0f, 14.0f, 20, m.marble, m.trim);

        // Kat 10m Bati -> Kuzeye Koridor + Lazerler + Tam Genislik Dikenler!
        CreateTrimmedPlatform("Magara_Kat10", map, new Vector3(-38f, 5.0f, 6f), new Vector3(18f, 10f, 18f), m.marble, m.trim);
        BuildCorridor("Magara_TunelKuzey", map, new Vector3(-29f, 10.0f, 6f), new Vector3(29f, 10.0f, 6f), 12f, 5.5f, m, true, true);
        BuildJumpLaser("Magara_Lazer1", cover, new Vector3(-16f, 10.0f, 6f), 11.8f, false, false, 0f, m);
        BuildCrouchLaser("Magara_Lazer2", cover, new Vector3(-4f, 10.0f, 6f), 11.8f, false, m);
        BuildSpikeTrap("Magara_Diken", cover, new Vector3(10f, 10.02f, 6f), 5.0f, 11.8f, m); // Tam genislik: bosluk yok!
        BuildStealthCoverChain("Gizlilik_M1", cover, new Vector3(16f, 10.0f, 6f), new Vector3(30f, 10.0f, 6f), 3, m);

        // Kat 10m Dogu -> MAGARA ZIPLINE ILE DERIN MINIGUN BOSS ARENASINA (Y = 0m) INIS!
        CreateTrimmedPlatform("Magara_Kose10", map, new Vector3(38f, 5.0f, 6f), new Vector3(18f, 10f, 18f), m.marble, m.trim);
        CreateTrimmedPlatform("Magara_BossOdasi", map, new Vector3(38f, -0.5f, -38f), new Vector3(36f, 1.0f, 46f), m.marble, m.trim);
        BuildZipline("Zipline_MagaraInis", map, new Vector3(38f, 10.0f, -2f), new Vector3(38f, 0.0f, -22f), m);
        // Minigun taramasindan saklanmak icin kalin kristal siper duvarlari!
        CreateBox("Siper_MB1", cover, new Vector3(30f, 1.4f, -30f), new Vector3(4.8f, 2.8f, 1.2f), m.wall);
        CreateBox("Siper_MB2", cover, new Vector3(46f, 1.4f, -30f), new Vector3(4.8f, 2.8f, 1.2f), m.wall);
        CreateBox("Siper_MB3", cover, new Vector3(38f, 1.4f, -38f), new Vector3(5.4f, 2.8f, 1.2f), m.wall);
        CreateBox("Siper_MB4", cover, new Vector3(28f, 1.4f, -44f), new Vector3(4.4f, 2.8f, 1.2f), m.wall);
        CreateBox("Siper_MB5", cover, new Vector3(48f, 1.4f, -44f), new Vector3(4.4f, 2.8f, 1.2f), m.wall);

        BuildLevelEnvironment(m, WorldMood.UndergroundCrystalCave);

        DuelGameManager gm = InitLevelCore(8, "OyunDeneme9", l8Spawn, new Vector3(38f, 0.0f, -56f), m,
            out GameObject playerObj, out FirstPersonController fps, out HealthComponent pHealth);
        GiveStartingWeapon(gm, WeaponType.Knife);

        BuildHologramPedestal("Holo_Tabanca_M", new Vector3(-38f, 16.02f, -20f), WeaponType.Pistol, false, m);
        BuildHologramPedestal("Holo_AK47_M", new Vector3(-38f, 10.02f, 9f), WeaponType.AK47, false, m);
        BuildHologramPedestal("Holo_Sniper_M", new Vector3(38f, 10.02f, 9f), WeaponType.Sniper, false, m);
        BuildAmmoCrate("Cephane_M1", new Vector3(30f, 0.02f, -24f), m);
        BuildAmmoCrate("Cephane_M2", new Vector3(46f, 0.02f, -24f), m);
        BuildHealthHologram("CanHologram_M8_1", new Vector3(34f, 10.02f, 2f), m);
        BuildHealthHologram("CanHologram_M8_2", new Vector3(25.0f, 0.02f, -35.0f), m);
        BuildThemeStatue("Magara_Anit1", map, new Vector3(-44f, 16.0f, -31f), Vector3.forward, m);
        BuildThemeStatue("Magara_Anit2", map, new Vector3(26f, 0f, -54f), Vector3.forward, m);
        BuildThemeStatue("Magara_Anit3", map, new Vector3(50f, 0f, -54f), Vector3.forward, m);

        BotController b1 = SpawnBot("Magara Rifler (AK-47)", new Vector3(20f, 11.05f, 6f),
            new Vector3(12f, 11.05f, 6f), new Vector3(30f, 11.05f, 6f), new Vector3(18f, 11.05f, 4f),
            Vector3.left, new Vector2(-24f, 1f), new Vector2(34f, 11f),
            BotWeaponType.AK47, 30f, playerObj.transform, fps, pHealth, gm, m, out HealthComponent b1H);

        SpawnBot("Magara Golgesi (Bicak)", new Vector3(26f, 11.05f, 8f),
            new Vector3(14f, 11.05f, 6f), new Vector3(32f, 11.05f, 6f), new Vector3(22f, 11.05f, 6f),
            Vector3.left, new Vector2(-24f, 1f), new Vector2(34f, 11f),
            BotWeaponType.Knife, 28f, playerObj.transform, fps, pHealth, gm, m, out _);

        // BOSS #1 (Bölüm 8): Arenaya girince gokten iner! (750 HP — zorlu can havuzu, 6 namlulu gercek Minigun atislari!)
        BotController boss8 = SpawnBot("KRİSTAL MİNİGUN BOSS", new Vector3(38f, 1.05f, -48f),
            new Vector3(28f, 1.05f, -48f), new Vector3(48f, 1.05f, -48f), new Vector3(38f, 1.05f, -38f),
            Vector3.forward, new Vector2(21f, -59f), new Vector2(55f, -17f),
            BotWeaponType.Minigun, 40f, playerObj.transform, fps, pHealth, gm, m, out HealthComponent b8H);
        b8H.maxHealth = 750;
        b8H.currentHealth = 750;
        boss8.bossUsesDropEntrance = true;
        boss8.bossArenaCenter = new Vector3(38f, 0f, -38f);
        boss8.bossArenaTriggerRadius = 19f;

        BindPrimaryBot(gm, b1, b1H);
    }

    // ==================== BOLUM 9 (LAV ZINDANI — SON 3 BOSS #2): PARKUR + 18m TIRMANIS + SAMURAY BOSS (440 HP)! ====================
    private static void BuildLevel9_HellLavaTowers()
    {
        SharedMats m = LoadMaterials(WorldTheme.Hell);
        Transform map = new GameObject("ParkurHaritasi").transform;
        Transform cover = new GameObject("SiperlerVeTuzaklar").transform;

        // 0) ACILIS PARKURU (Bölüm 9 — Lav denizi uzerinde zorlu obsidyen parkuru!)
        Vector3 l9Spawn = BuildOpeningParkour("Parkur_B9", map, cover, new Vector3(-47f, 0f, -26f), Vector3.right, 9, m);

        // YUKARI TIRMANIS MAPI #3: Lav cukurundan (0m) yukariya (+18m) Samuray Boss zirvesine tirmanis!
        CreateTrimmedPlatform("Lav_Baslangic", map, new Vector3(-38f, -0.5f, -26f), new Vector3(18f, 1f, 18f), m.floor, m.trim);
        BuildCorridor("Lav_Kol1", map, new Vector3(-29f, 0f, -26f), new Vector3(15f, 0f, -26f), 11f, 5.0f, m, true, true);
        BuildSpikeTrap("Lav_Diken1", cover, new Vector3(-14f, 0.02f, -26f), 5.0f, 10.8f, m); // Tam genislik!
        BuildJumpLaser("Lav_Lazer1", cover, new Vector3(0f, 0f, -26f), 10.8f, false, false, 0f, m);
        BuildStaircase("Lav_M1", map, new Vector3(15f, 0f, -26f), Vector3.right, 8.0f, 6.0f, 12.0f, 20, m.marble, m.trim);

        // Kat 6m -> Kuzeye
        CreateTrimmedPlatform("Lav_Kat6", map, new Vector3(36f, 3.0f, -26f), new Vector3(18f, 6f, 18f), m.marble, m.trim);
        BuildCorridor("Lav_Kol2", map, new Vector3(36f, 6.0f, -17f), new Vector3(36f, 6.0f, 13f), 12f, 5.0f, m, true, true);
        BuildSpinningBladeTrap("Lav_Doner1", cover, new Vector3(36f, 6.48f, -4f), 10.6f, 130f, m);
        BuildStealthCoverChain("Gizlilik_Lav1", cover, new Vector3(36f, 6.0f, 2f), new Vector3(36f, 6.0f, 14f), 3, m);
        BuildStaircase("Lav_M2", map, new Vector3(36f, 6.0f, 13f), Vector3.forward, 8.0f, 6.0f, 12.0f, 20, m.marble, m.trim);

        // Kat 12m -> Batiya
        CreateTrimmedPlatform("Lav_Kat12", map, new Vector3(36f, 6.0f, 34f), new Vector3(18f, 12f, 18f), m.marble, m.trim);
        BuildCorridor("Lav_Kol3", map, new Vector3(27f, 12.0f, 34f), new Vector3(-17f, 12.0f, 34f), 12f, 5.0f, m, true, true);
        BuildCrouchLaser("Lav_Lazer2", cover, new Vector3(10f, 12.0f, 34f), 11.8f, false, m);
        BuildSpikeTrap("Lav_Diken2", cover, new Vector3(-4f, 12.02f, 34f), 5.0f, 11.8f, m); // Tam genislik!
        BuildStealthCoverChain("Gizlilik_Lav2", cover, new Vector3(20f, 12.0f, 34f), new Vector3(-12f, 12.0f, 34f), 5, m);
        BuildStaircase("Lav_M3", map, new Vector3(-17f, 12.0f, 34f), Vector3.left, 8.0f, 6.0f, 12.0f, 20, m.marble, m.trim);

        // Kat 18m SAMURAY BOSS ZIRVE ARENASI! (32x32 genis boss meydani)
        CreateTrimmedPlatform("Lav_Bitis18", map, new Vector3(-45f, 9.0f, 34f), new Vector3(32f, 18f, 32f), m.marble, m.trim);
        BuildStealthCoverChain("Gizlilik_Lav3", cover, new Vector3(-34f, 18.0f, 34f), new Vector3(-52f, 18.0f, 34f), 4, m);

        BuildLevelEnvironment(m, WorldMood.UndergroundLavaDungeon);

        DuelGameManager gm = InitLevelCore(9, "OyunDeneme10", l9Spawn, new Vector3(-57f, 18.0f, 34f), m,
            out GameObject playerObj, out FirstPersonController fps, out HealthComponent pHealth, Vector3.right);
        GiveStartingWeapon(gm, WeaponType.Knife);

        BuildHologramPedestal("Holo_Tabanca_Lav", new Vector3(-34f, 0.02f, -26f), WeaponType.Pistol, false, m);
        BuildHologramPedestal("Holo_AK47_Lav", new Vector3(36f, 6.02f, -26f), WeaponType.AK47, false, m);
        BuildHologramPedestal("Holo_Sniper_Lav", new Vector3(36f, 12.02f, 36f), WeaponType.Sniper, false, m);
        BuildAmmoCrate("Cephane_Lav1", new Vector3(32f, 12.02f, 30f), m);
        BuildAmmoCrate("Cephane_Lav2", new Vector3(-34f, 18.02f, 25f), m);
        BuildHealthHologram("CanHologram_L9_1", new Vector3(32f, 6.02f, -22f), m);
        BuildHealthHologram("CanHologram_L9_2", new Vector3(-34f, 18.02f, 43f), m);
        BuildThemeStatue("Lav_Heykel1", map, new Vector3(-44f, 0f, -32f), Vector3.right, m);
        BuildThemeStatue("Lav_Heykel2", map, new Vector3(42f, 6.0f, -32f), Vector3.forward, m);
        BuildThemeStatue("Lav_Heykel3", map, new Vector3(-57f, 18.0f, 22f), Vector3.right, m);
        BuildThemeStatue("Lav_Heykel4", map, new Vector3(-57f, 18.0f, 46f), Vector3.right, m);

        BotController b1 = SpawnBot("Lav Kabadayisi (Sopa)", new Vector3(8f, 1.05f, -26f),
            new Vector3(2f, 1.05f, -26f), new Vector3(14f, 1.05f, -26f), new Vector3(8f, 1.05f, -24f),
            Vector3.left, new Vector2(-24f, -31f), new Vector2(18f, -21f),
            BotWeaponType.Bat, 28f, playerObj.transform, fps, pHealth, gm, m, out HealthComponent b1H);

        SpawnBot("Zindan Suikastcisi (Bicak)", new Vector3(36f, 7.05f, 8f),
            new Vector3(33f, 7.05f, -10f), new Vector3(39f, 7.05f, 12f), new Vector3(36f, 7.05f, 4f),
            Vector3.back, new Vector2(31f, -16f), new Vector2(41f, 14f),
            BotWeaponType.Knife, 28f, playerObj.transform, fps, pHealth, gm, m, out _);

        SpawnBot("Zindan Rifler (AK-47)", new Vector3(2f, 13.05f, 34f),
            new Vector3(-12f, 13.05f, 34f), new Vector3(18f, 13.05f, 34f), new Vector3(4f, 13.05f, 36f),
            Vector3.right, new Vector2(-16f, 29f), new Vector2(26f, 39f),
            BotWeaponType.AK47, 31f, playerObj.transform, fps, pHealth, gm, m, out _);

        // BOSS #2 (Bölüm 9): 18m Lav Zirvesine girince gokten iner! (1000 HP — Siyah/Altin Boynuzlu Samuray, 3 Kilic Yetenegi!)
        BotController boss9 = SpawnBot("KILIÇ USTASI SAMURAY BOSS", new Vector3(-50f, 19.05f, 34f),
            new Vector3(-56f, 19.05f, 24f), new Vector3(-36f, 19.05f, 44f), new Vector3(-45f, 19.05f, 34f),
            Vector3.right, new Vector2(-60f, 19f), new Vector2(-30f, 49f),
            BotWeaponType.SamuraiBoss, 40f, playerObj.transform, fps, pHealth, gm, m, out HealthComponent b9H);
        b9H.maxHealth = 1000;
        b9H.currentHealth = 1000;
        boss9.bossUsesDropEntrance = true;
        boss9.bossArenaCenter = new Vector3(-45f, 18f, 34f);
        boss9.bossArenaTriggerRadius = 17f;

        BindPrimaryBot(gm, b1, b1H);
    }

    // ==================== BOLUM 10 (FINAL — SON 3 BOSS #3): PARKUR + TIRMANIS + ZIPLINE + FULL UCAN ZEBANI BOSS (560 HP)! ====================
    private static void BuildLevel10_HellObsidianCitadel()
    {
        SharedMats m = LoadMaterials(WorldTheme.Hell);
        Transform map = new GameObject("ParkurHaritasi").transform;
        Transform cover = new GameObject("SiperlerVeTuzaklar").transform;

        // 0) ACILIS PARKURU (Bölüm 10 — En zorlu Cehennem parkuru!)
        Vector3 l10Spawn = BuildOpeningParkour("Parkur_B10", map, cover, new Vector3(-38f, 0f, -37f), Vector3.forward, 10, m);

        // 0m -> 6m -> 14m Tirmanis -> ZIPLINE (14m -> 8m) -> UCAN CEHENNEM ZEBANISI TAHTI!
        CreateTrimmedPlatform("Final_Giris", map, new Vector3(-38f, -0.5f, -28f), new Vector3(20f, 1f, 18f), m.floor, m.trim);
        BuildCorridor("Final_BatiKoridor", map, new Vector3(-38f, 0f, -19f), new Vector3(-38f, 0f, 10f), 12f, 5.5f, m, true, true);
        BuildJumpLaser("Final_Lazer1", cover, new Vector3(-38f, 0f, -8f), 11.8f, true, false, 0f, m);
        BuildCrouchLaser("Final_Lazer2", cover, new Vector3(-38f, 0f, 4f), 11.8f, true, m);
        BuildStaircase("Final_M1", map, new Vector3(-38f, 0f, 10f), Vector3.forward, 8.0f, 6.0f, 12.0f, 20, m.marble, m.trim);

        CreateTrimmedPlatform("Final_Kat6", map, new Vector3(-38f, 3.0f, 30f), new Vector3(16f, 6f, 16f), m.marble, m.trim);
        BuildCorridor("Final_OrtaSur", map, new Vector3(-30f, 6.0f, 30f), new Vector3(16f, 6.0f, 30f), 13f, 5.5f, m, true, true);
        BuildSpinningBladeTrap("Final_Doner1", cover, new Vector3(-12f, 6.48f, 30f), 11.4f, 138f, m);
        BuildSpikeTrap("Final_Diken1", cover, new Vector3(4f, 6.02f, 30f), 5.5f, 12.8f, m); // Tam genislik!
        BuildStealthCoverChain("Gizlilik_F10", cover, new Vector3(-24f, 6.0f, 30f), new Vector3(12f, 6.0f, 30f), 3, m);
        BuildStaircase("Final_M2", map, new Vector3(16f, 6.0f, 30f), Vector3.right, 8.0f, 8.0f, 14.0f, 24, m.marble, m.trim);

        // 14m ZIPLINE KULESI -> UCAN ZEBANI TAHT ARENASINA (Y = 8m) UCUS!
        CreateTrimmedPlatform("Final_ZipKule", map, new Vector3(38f, 7.0f, 30f), new Vector3(16f, 14f, 16f), m.marble, m.trim);
        CreateTrimmedPlatform("Final_ZebaniTahti", map, new Vector3(38f, 4.0f, 82f), new Vector3(38f, 8f, 48f), m.marble, m.trim);
        BuildZipline("Zipline_Final", map, new Vector3(38f, 14.0f, 37f), new Vector3(38f, 8.0f, 64f), m);

        CreateBox("Siper_F1", cover, new Vector3(28f, 9.3f, 70f), new Vector3(4.6f, 2.6f, 1.1f), m.wall);
        CreateBox("Siper_F2", cover, new Vector3(48f, 9.3f, 70f), new Vector3(4.6f, 2.6f, 1.1f), m.wall);
        CreateBox("Siper_F3", cover, new Vector3(38f, 9.3f, 80f), new Vector3(5.2f, 2.6f, 1.1f), m.wall);
        CreateHeavenArch("Kemer_FinalTaht", map, new Vector3(38f, 8.0f, 102f), 9.5f, 6.0f, m.wall, m.trim);

        BuildLevelEnvironment(m, WorldMood.BloodMoonCitadel);

        DuelGameManager gm = InitLevelCore(10, "", l10Spawn, new Vector3(38f, 8.0f, 103f), m,
            out GameObject playerObj, out FirstPersonController fps, out HealthComponent pHealth);
        GiveStartingWeapon(gm, WeaponType.Knife);

        BuildHologramPedestal("Holo_Tabanca_F10", new Vector3(-38f, 0.02f, -22f), WeaponType.Pistol, false, m);
        BuildHologramPedestal("Holo_AK47_Final", new Vector3(-38f, 6.02f, 32f), WeaponType.AK47, false, m);
        BuildHologramPedestal("Holo_Sniper_Final", new Vector3(38f, 14.02f, 30f), WeaponType.Sniper, false, m);
        BuildAmmoCrate("Cephane_F_1", new Vector3(26f, 8.02f, 66f), m);
        BuildAmmoCrate("Cephane_F_2", new Vector3(50f, 8.02f, 66f), m);
        BuildAmmoCrate("Cephane_F_3", new Vector3(38f, 8.02f, 72f), m);
        BuildHealthHologram("CanHologram_F10_1", new Vector3(-34f, 6.02f, 26f), m);
        BuildHealthHologram("CanHologram_F10_2", new Vector3(34f, 14.02f, 34f), m);
        BuildHealthHologram("CanHologram_F10_3", new Vector3(24f, 8.02f, 76f), m);
        BuildThemeStatue("Final_ZebaniHeykel1", map, new Vector3(-45f, 0f, -34f), Vector3.forward, m);
        BuildThemeStatue("Final_ZebaniHeykel2", map, new Vector3(-31f, 0f, -34f), Vector3.forward, m);
        BuildThemeStatue("Final_ZebaniHeykel3", map, new Vector3(24f, 8.0f, 100f), Vector3.back, m);
        BuildThemeStatue("Final_ZebaniHeykel4", map, new Vector3(52f, 8.0f, 100f), Vector3.back, m);

        BotController b1 = SpawnBot("Golge Suikastci (Bicak)", new Vector3(-38f, 1.05f, -14f),
            new Vector3(-41f, 1.05f, -18f), new Vector3(-35f, 1.05f, -10f), new Vector3(-38f, 1.05f, -15f),
            Vector3.back, new Vector2(-43f, -19f), new Vector2(-33f, 8f),
            BotWeaponType.Knife, 28f, playerObj.transform, fps, pHealth, gm, m, out HealthComponent b1H);

        SpawnBot("Elit Gerilla (AK-47)", new Vector3(-4f, 7.05f, 30f),
            new Vector3(-20f, 7.05f, 30f), new Vector3(12f, 7.05f, 30f), new Vector3(-2f, 7.05f, 28f),
            Vector3.left, new Vector2(-28f, 24f), new Vector2(16f, 36f),
            BotWeaponType.AK47, 32f, playerObj.transform, fps, pHealth, gm, m, out _);

        SpawnBot("Taht Muhafizi (AK-47)", new Vector3(28f, 9.05f, 78f),
            new Vector3(22f, 9.05f, 68f), new Vector3(34f, 9.05f, 88f), new Vector3(28f, 9.05f, 74f),
            Vector3.back, new Vector2(20f, 62f), new Vector2(56f, 100f),
            BotWeaponType.AK47, 34f, playerObj.transform, fps, pHealth, gm, m, out _);

        // FINAL BOSS (Bölüm 10): Kipkirmizi Seytan Melek, Yirtik Siyah Kanatlar & Altin Mizrak! (1350 HP!)
        BotController boss10 = SpawnBot("KIZIL ŞEYTAN MELEK (FINAL BOSS)", new Vector3(38f, 9.05f, 92f),
            new Vector3(26f, 9.05f, 90f), new Vector3(50f, 9.05f, 90f), new Vector3(38f, 9.05f, 82f),
            Vector3.back, new Vector2(20f, 62f), new Vector2(56f, 102f),
            BotWeaponType.HellDemon, 42f, playerObj.transform, fps, pHealth, gm, m, out HealthComponent b10H);
        b10H.maxHealth = 1350;
        b10H.currentHealth = 1350;
        boss10.bossUsesDropEntrance = true;
        boss10.bossArenaCenter = new Vector3(38f, 8f, 82f);
        boss10.bossArenaTriggerRadius = 21f;

        BindPrimaryBot(gm, b1, b1H);
    }

    // ==================== ORTAK KURULUM YARDIMCILARI ====================
    private static DuelGameManager InitLevelCore(
        int levelNum, string nextScene, Vector3 startPos, Vector3 finishPos, SharedMats m,
        out GameObject playerObj, out FirstPersonController fps, out HealthComponent playerHealth,
        Vector3? startFacingDir = null)
    {
        GameObject gmObj = new GameObject("GameManager");
        DuelGameManager gm = gmObj.AddComponent<DuelGameManager>();
        gm.levelNumber = levelNum;
        gm.fallResetY = -10f;
        gm.fallKillsPlayer = (levelNum > 0); // Tum 10 bolumde asagi dusunce oyun biter (Retry ekrani gelir)!
        gm.nextLevelSceneName = nextScene;
        CrosshairUI crosshair = gmObj.AddComponent<CrosshairUI>();

        Transform startPoint = BuildStartPoint(startPos, m.start);
        if (startFacingDir.HasValue && startFacingDir.Value.sqrMagnitude > 0.01f)
        {
            startPoint.rotation = Quaternion.LookRotation(startFacingDir.Value.normalized, Vector3.up);
        }
        BuildFinishGate(finishPos, m.finish, gm);
        gm.startPoint = startPoint;

        playerObj = BuildPlayer(startPoint.position, gm, crosshair, out fps, out HitscanWeapon weapon, out playerHealth);
        playerObj.transform.rotation = startPoint.rotation;
        gm.playerController = fps;
        gm.playerWeapon = weapon;
        gm.playerHealth = playerHealth;
        return gm;
    }

    private static void GiveStartingWeapon(DuelGameManager gm, WeaponType startType)
    {
        if (gm == null || gm.playerWeapon == null) return;
        gm.playerWeapon.startWithWeapon = true;
        gm.playerWeapon.startingWeapon = startType;
    }

    private static void BindPrimaryBot(DuelGameManager gm, BotController b, HealthComponent bh)
    {
        gm.botController = b;
        gm.botHealth = bh;
    }

    private static CharacterModelBuilder.RigParts InstantiateHeroFromBlenderOrFallback(Transform parent)
    {
        GameObject fbxAsset = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Models/Hero_WhiteHair.fbx");
        if (fbxAsset != null)
        {
            GameObject holder = new GameObject("KahramanModel");
            holder.transform.SetParent(parent, false);
            holder.transform.localPosition = Vector3.zero;
            holder.transform.localRotation = Quaternion.identity;

            GameObject inst = (GameObject)PrefabUtility.InstantiatePrefab(fbxAsset);
            inst.name = "Hero_BlenderModel";
            inst.transform.SetParent(holder.transform, false);
            inst.transform.localPosition = Vector3.zero;
            inst.transform.localRotation = Quaternion.identity;
            inst.transform.localScale = Vector3.one;

            Transform kafa = FindChildDeep(inst.transform, "Kafa");
            Transform govde = FindChildDeep(inst.transform, "Govde");
            // Eger FBX dik degilse otomatik dik konuma cevir
            if (kafa != null && govde != null && (kafa.position.y - govde.position.y) < 0.25f)
            {
                inst.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
            }

            Transform armA = FindChildDeep(inst.transform, "SolKol");
            Transform armB = FindChildDeep(inst.transform, "SagKol");
            Transform leftArm = armA;
            Transform rightArm = armB;
            // Unity'de -X Sol, +X Sag oldugunu dunya koordinatindan kesinlestir
            if (armA != null && armB != null && armA.position.x > armB.position.x)
            {
                leftArm = armB;
                rightArm = armA;
            }

            Transform legA = FindChildDeep(inst.transform, "SolBacak");
            Transform legB = FindChildDeep(inst.transform, "SagBacak");
            Transform leftLeg = legA;
            Transform rightLeg = legB;
            if (legA != null && legB != null && legA.position.x > legB.position.x)
            {
                leftLeg = legB;
                rightLeg = legA;
            }

            Transform foreA = FindChildDeep(inst.transform, "SolOnKol");
            Transform foreB = FindChildDeep(inst.transform, "SagOnKol");
            Transform leftFore = foreA;
            Transform rightFore = foreB;
            if (foreA != null && foreB != null && foreA.position.x > foreB.position.x)
            {
                leftFore = foreB;
                rightFore = foreA;
            }
            if (leftFore != null && leftArm != null) leftFore.SetParent(leftArm, true);
            if (rightFore != null && rightArm != null) rightFore.SetParent(rightArm, true);

            Transform shinA = FindChildDeep(inst.transform, "SolAltBacak");
            Transform shinB = FindChildDeep(inst.transform, "SagAltBacak");
            Transform leftShin = shinA;
            Transform rightShin = shinB;
            if (shinA != null && shinB != null && shinA.position.x > shinB.position.x)
            {
                leftShin = shinB;
                rightShin = shinA;
            }
            if (leftShin != null && leftLeg != null) leftShin.SetParent(leftLeg, true);
            if (rightShin != null && rightLeg != null) rightShin.SetParent(rightLeg, true);

            Transform mountHost = rightFore != null ? rightFore : rightArm;
            Transform rightMount = FindChildDeep(inst.transform, "RightHandMount");
            if (rightMount == null && mountHost != null)
            {
                GameObject mObj = new GameObject("RightHandMount");
                mObj.transform.SetParent(mountHost, false);
                rightMount = mObj.transform;
            }
            if (rightMount != null)
            {
                rightMount.localPosition = rightFore != null ? new Vector3(0f, -0.31f, 0.05f) : new Vector3(0f, -0.58f, 0.08f);
                rightMount.localRotation = Quaternion.Euler(90f, 0f, 0f);
            }

            return new CharacterModelBuilder.RigParts
            {
                visualRoot = holder.transform,
                head = kafa,
                torso = govde,
                leftArm = leftArm,
                rightArm = rightArm,
                rightHandMount = rightMount,
                leftLeg = leftLeg,
                rightLeg = rightLeg
            };
        }

        return CharacterModelBuilder.BuildHeroCharacter(parent);
    }

    private static Transform FindChildDeep(Transform parent, string name)
    {
        if (parent == null) return null;
        for (int i = 0; i < parent.childCount; i++)
        {
            Transform c = parent.GetChild(i);
            if (c.name == name) return c;
            Transform found = FindChildDeep(c, name);
            if (found != null) return found;
        }
        return null;
    }

    private static GameObject BuildPlayer(
        Vector3 spawnPos, DuelGameManager gm, CrosshairUI crosshair,
        out FirstPersonController fps, out HitscanWeapon weapon, out HealthComponent playerHealth)
    {
        GameObject playerObj = new GameObject("Oyuncu (Kahraman)");
        playerObj.transform.position = spawnPos;
        playerObj.transform.rotation = Quaternion.identity;

        CharacterController cc = playerObj.AddComponent<CharacterController>();
        cc.height = 2f;
        cc.radius = 0.45f;
        cc.center = Vector3.zero;
        cc.stepOffset = 0.42f;
        cc.slopeLimit = 50f;

        playerHealth = playerObj.AddComponent<HealthComponent>();
        playerHealth.displayName = "Oyuncu";
        playerHealth.maxHealth = 100;

        CharacterModelBuilder.RigParts heroRig = InstantiateHeroFromBlenderOrFallback(playerObj.transform);
        ThirdPersonAnimator tpsAnim = playerObj.AddComponent<ThirdPersonAnimator>();
        tpsAnim.BindRig(heroRig);

        GameObject camRoot = new GameObject("CameraRoot");
        camRoot.transform.SetParent(playerObj.transform, false);
        camRoot.transform.localPosition = new Vector3(0f, 0.72f, 0f);
        camRoot.transform.localRotation = Quaternion.identity;

        Camera cam = Camera.main;
        if (cam == null)
        {
            GameObject camObj = new GameObject("Main Camera");
            camObj.tag = "MainCamera";
            cam = camObj.AddComponent<Camera>();
            camObj.AddComponent<AudioListener>();
        }
        cam.transform.SetParent(camRoot.transform, false);
        cam.transform.localPosition = new Vector3(0f, 0.50f, -4.25f);
        cam.transform.localRotation = Quaternion.identity;
        cam.nearClipPlane = 0.25f;
        cam.fieldOfView = 70f;

        fps = playerObj.AddComponent<FirstPersonController>();
        fps.gameManager = gm;
        fps.cameraRoot = camRoot.transform;
        fps.isThirdPerson = true;
        fps.thirdPersonDistance = 4.25f;
        fps.thirdPersonShoulderOffset = new Vector3(0f, 0.50f, 0f);
        fps.thirdPersonAnimator = tpsAnim;
        fps.useArenaLimit = false;

        weapon = playerObj.AddComponent<HitscanWeapon>();
        weapon.aimCamera = cam;
        weapon.ownerHealth = playerHealth;
        weapon.fpsController = fps;
        weapon.thirdPersonAnimator = tpsAnim;
        weapon.thirdPersonHandMount = heroRig.rightHandMount;
        weapon.crosshairUI = crosshair;
        weapon.gameManager = gm;
        weapon.startWithWeapon = false;

        tpsAnim.fpsController = fps;
        tpsAnim.weapon = weapon;
        crosshair.playerWeapon = weapon;
        crosshair.gameManager = gm;

        return playerObj;
    }

    private static BotController SpawnBot(
        string botName, Vector3 spawnPos, Vector3 patrolA, Vector3 patrolB, Vector3 patrolPeek,
        Vector3 guardLookDir, Vector2 boundsMin, Vector2 boundsMax, BotWeaponType weaponType,
        float visionRange, Transform playerTransform, FirstPersonController playerFps,
        HealthComponent playerHealth, DuelGameManager gm, SharedMats m, out HealthComponent botHealth)
    {
        GameObject botObj = new GameObject(botName);
        botObj.transform.position = spawnPos;
        botObj.transform.rotation = Quaternion.LookRotation(guardLookDir, Vector3.up);

        CharacterController botCC = botObj.AddComponent<CharacterController>();
        botCC.height = 2f;
        botCC.radius = 0.45f;
        botCC.center = Vector3.zero;
        botCC.stepOffset = 0.42f;
        botCC.slopeLimit = 50f;

        botHealth = botObj.AddComponent<HealthComponent>();
        botHealth.displayName = botName;
        botHealth.maxHealth = 100;

        Transform botMuzzle = null;
        bool isBossType = weaponType == BotWeaponType.Minigun || weaponType == BotWeaponType.SamuraiBoss || weaponType == BotWeaponType.HellDemon;
        string bossFbxPath = weaponType == BotWeaponType.Minigun ? "Assets/Models/Bosses/Boss_Minigun_Juggernaut.fbx"
                           : weaponType == BotWeaponType.SamuraiBoss ? "Assets/Models/Bosses/Boss_Samurai_Master.fbx"
                           : (weaponType == BotWeaponType.HellDemon ? "Assets/Models/Bosses/Boss_Demon_Angel.fbx" : null);
        GameObject bossFbx = !string.IsNullOrEmpty(bossFbxPath) ? AssetDatabase.LoadAssetAtPath<GameObject>(bossFbxPath) : null;

        string normalBotFbxPath = null;
        if (!isBossType)
        {
            switch (weaponType)
            {
                case BotWeaponType.Fists:  normalBotFbxPath = "Assets/Models/Bots/Bot_Fists_Guard.fbx"; break;
                case BotWeaponType.Bat:    normalBotFbxPath = "Assets/Models/Bots/Bot_Bat_Brawler.fbx"; break;
                case BotWeaponType.Knife:  normalBotFbxPath = "Assets/Models/Bots/Bot_Knife_Assassin.fbx"; break;
                case BotWeaponType.Pistol: normalBotFbxPath = "Assets/Models/Bots/Bot_Pistol_Agent.fbx"; break;
                case BotWeaponType.AK47:   normalBotFbxPath = "Assets/Models/Bots/Bot_AK47_Rifler.fbx"; break;
                case BotWeaponType.Bow:    normalBotFbxPath = "Assets/Models/Bots/Bot_Bow_Archer.fbx"; break;
                case BotWeaponType.Sniper: normalBotFbxPath = "Assets/Models/Bots/Bot_Sniper_Hitman.fbx"; break;
            }
        }
        GameObject normalBotFbx = !string.IsNullOrEmpty(normalBotFbxPath) ? AssetDatabase.LoadAssetAtPath<GameObject>(normalBotFbxPath) : null;

        if (isBossType && bossFbx != null)
        {
            // Blender 5.3 ile ozel tasarlanmis 3D Boss modelini yukle + kafa/govde/bacak hitbox'larini bagla!
            botCC.height = weaponType == BotWeaponType.HellDemon ? 2.85f : 2.90f;
            botCC.radius = weaponType == BotWeaponType.HellDemon ? 0.68f : 0.62f;

            GameObject inst = (GameObject)PrefabUtility.InstantiatePrefab(bossFbx);
            inst.name = "BlenderBoss_" + weaponType;
            inst.transform.SetParent(botObj.transform, false);
            inst.transform.localPosition = new Vector3(0f, weaponType == BotWeaponType.SamuraiBoss ? 0.16f : (weaponType == BotWeaponType.Minigun ? 0.10f : 0f), 0f);
            inst.transform.localRotation = Quaternion.identity;
            inst.transform.localScale = Vector3.one * (weaponType == BotWeaponType.HellDemon ? 1.16f : 1.12f);

            AddBossHitbox(botObj.transform, "Hitbox_Kafa", new Vector3(0f, 1.16f, 0f), new Vector3(0.80f, 0.78f, 0.80f), HitZone.Head, botHealth);
            AddBossHitbox(botObj.transform, "Hitbox_Govde", new Vector3(0f, 0.22f, 0f), new Vector3(1.25f, 1.15f, 0.90f), HitZone.Body, botHealth);
            AddBossHitbox(botObj.transform, "Hitbox_Bacak", new Vector3(0f, -0.78f, 0f), new Vector3(1.05f, 0.95f, 0.80f), HitZone.Legs, botHealth);

            botMuzzle = FindChildDeep(inst.transform, "MuzzlePoint");
            botObj.AddComponent<HitReaction>();
        }
        else if (!isBossType && normalBotFbx != null)
        {
            // Blender 5.3 ile yuz detaylariyla ozel tasarlanmis 7 normal bot modelinden birini yukle!
            GameObject inst = (GameObject)PrefabUtility.InstantiatePrefab(normalBotFbx);
            inst.name = "BlenderBot_" + weaponType;
            inst.transform.SetParent(botObj.transform, false);
            inst.transform.localPosition = Vector3.zero;
            inst.transform.localRotation = Quaternion.identity;
            inst.transform.localScale = Vector3.one;

            AddBossHitbox(botObj.transform, "Hitbox_Kafa", new Vector3(0f, 0.76f, 0f), new Vector3(0.52f, 0.52f, 0.52f), HitZone.Head, botHealth);
            AddBossHitbox(botObj.transform, "Hitbox_Govde", new Vector3(0f, 0.14f, 0f), new Vector3(0.76f, 0.74f, 0.52f), HitZone.Body, botHealth);
            AddBossHitbox(botObj.transform, "Hitbox_Bacak", new Vector3(0f, -0.62f, 0f), new Vector3(0.62f, 0.78f, 0.48f), HitZone.Legs, botHealth);
            botObj.AddComponent<HitReaction>();

            if (weaponType != BotWeaponType.Fists)
            {
                Transform rightMount = FindChildDeep(inst.transform, "RightHandMount");
                if (rightMount != null)
                {
                    // Kol asagida iken silah +Z asagi, +Y ileri bakar -> kol -88° one kalkinca silah TAM DUZ ILERI nisan alir!
                    rightMount.rotation = botObj.transform.rotation * Quaternion.Euler(90f, 0f, 0f);
                    WeaponType mapped = weaponType == BotWeaponType.Knife ? WeaponType.Knife
                                      : weaponType == BotWeaponType.Bat ? WeaponType.Bat
                                      : weaponType == BotWeaponType.AK47 ? WeaponType.AK47
                                      : weaponType == BotWeaponType.Sniper ? WeaponType.Sniper
                                      : weaponType == BotWeaponType.Bow ? WeaponType.Bow
                                      : WeaponType.Pistol;

                    GameObject handWep = HitscanWeapon.BuildWeaponSilhouette(mapped, rightMount, m.gunBody, m.gunBarrel, m.wood, m.silver, m.trim);
                    handWep.name = "BotWeapon_" + weaponType;
                    handWep.transform.localPosition = Vector3.zero;
                    handWep.transform.localRotation = Quaternion.identity;
                    handWep.transform.localScale = Vector3.one * 1.12f;
                    botMuzzle = FindChildDeep(handWep.transform, "MuzzlePoint");
                }
            }
        }
        else
        {
            CharacterModelBuilder.RigParts rig = CharacterModelBuilder.BuildBotArchetype(botObj.transform, weaponType, botHealth);
            botObj.AddComponent<HitReaction>();

            if ((weaponType == BotWeaponType.Minigun || weaponType == BotWeaponType.HellDemon) && rig.rightHandMount != null)
            {
                botCC.height = weaponType == BotWeaponType.HellDemon ? 2.85f : 2.55f;
                botCC.radius = weaponType == BotWeaponType.HellDemon ? 0.65f : 0.58f;
                Transform mg = rig.rightHandMount.Find("BotWeapon_Minigun");
                if (mg != null) botMuzzle = mg.Find("MuzzlePoint");
            }
            else if (weaponType == BotWeaponType.SamuraiBoss && rig.rightHandMount != null)
            {
                botCC.height = 2.45f;
                botCC.radius = 0.55f;
            }
            else if (weaponType != BotWeaponType.Fists && rig.rightHandMount != null)
            {
                WeaponType mapped = weaponType == BotWeaponType.Knife ? WeaponType.Knife
                                  : weaponType == BotWeaponType.Bat ? WeaponType.Bat
                                  : weaponType == BotWeaponType.AK47 ? WeaponType.AK47
                                  : weaponType == BotWeaponType.Sniper ? WeaponType.Sniper
                                  : weaponType == BotWeaponType.Bow ? WeaponType.Bow
                                  : WeaponType.Pistol;

                GameObject handWep = HitscanWeapon.BuildWeaponSilhouette(mapped, rig.rightHandMount, m.gunBody, m.gunBarrel, m.wood, m.silver, m.trim);
                handWep.name = "BotWeapon_" + weaponType;
                handWep.transform.localPosition = Vector3.zero;
                handWep.transform.localRotation = Quaternion.identity;
                handWep.transform.localScale = Vector3.one * 1.1f;
                botMuzzle = handWep.transform.Find("MuzzlePoint");
            }
        }

        BotController botAI = botObj.AddComponent<BotController>();
        botAI.weaponType = weaponType;
        botAI.isBoss = weaponType == BotWeaponType.Minigun || weaponType == BotWeaponType.SamuraiBoss || weaponType == BotWeaponType.HellDemon;
        botAI.hasWeapon = weaponType == BotWeaponType.Pistol || weaponType == BotWeaponType.AK47 || weaponType == BotWeaponType.Sniper || weaponType == BotWeaponType.Bow || weaponType == BotWeaponType.Minigun || weaponType == BotWeaponType.HellDemon;
        botAI.visionRange = visionRange;
        botAI.visionHalfAngle = 44f;
        botAI.enablePatrol = true;
        botAI.patrolPointA = patrolA;
        botAI.patrolPointB = patrolB;
        botAI.patrolPeekPoint = patrolPeek;
        botAI.guardLookDirection = guardLookDir;
        botAI.boundsMin = boundsMin;
        botAI.boundsMax = boundsMax;
        botAI.targetPlayer = playerTransform;
        botAI.playerFps = playerFps;
        botAI.targetHealth = playerHealth;
        botAI.ownHealth = botHealth;
        botAI.gameManager = gm;
        botAI.muzzlePoint = botMuzzle;

        // NOT: Bot gorus isini gizlidir (BotVisionCone eklenmez!)
        return botAI;
    }

    private static void AddBossHitbox(Transform parent, string name, Vector3 center, Vector3 size, HitZone zone, HealthComponent owner)
    {
        GameObject hbObj = new GameObject(name);
        hbObj.transform.SetParent(parent, false);
        hbObj.transform.localPosition = center;
        BoxCollider bc = hbObj.AddComponent<BoxCollider>();
        bc.size = size;
        bc.isTrigger = false;
        HitboxPart hp = hbObj.AddComponent<HitboxPart>();
        hp.zone = zone;
        hp.ownerHealth = owner;
    }

    // ==================== DIKEY TIRMANMA MERDIVENI (USTE SORUNSUZ CIKIS) ====================
    private static void BuildLadder(string name, Transform parent, Vector3 bottomCenter, float height, Vector3 facingNormal, Material railMat, Material rungMat)
    {
        GameObject ladder = new GameObject(name);
        ladder.transform.SetParent(parent, false);
        ladder.transform.position = bottomCenter;
        ladder.transform.rotation = Quaternion.LookRotation(facingNormal, Vector3.up);

        // Trigger ust platformun +1.25m ustune kadar uzanir -> ayaklar uste ciktiginda takilmadan yurursun!
        BoxCollider trig = ladder.AddComponent<BoxCollider>();
        trig.isTrigger = true;
        trig.center = new Vector3(0f, (height + 1.15f) * 0.5f, 0.45f);
        trig.size = new Vector3(1.35f, height + 1.25f, 1.15f);
        ladder.AddComponent<ClimbableLadder>();

        int segs = Mathf.Max(1, Mathf.CeilToInt(height));
        float segH = height / segs;
        bool usedBlender = false;
        for (int i = 0; i < segs; i++)
        {
            GameObject unit = InstantiateBlenderProp("Assets/Models/Architecture/Arch_Ladder_Unit.fbx", ladder.transform,
                "MerdivenMod_" + i, new Vector3(0f, i * segH, 0f), Vector3.zero, new Vector3(1f, segH, 1f), railMat, rungMat);
            if (unit != null) usedBlender = true;
            else break;
        }
        if (!usedBlender)
        {
            CreateDecorPart("SolDirek", ladder.transform, PrimitiveType.Cube, new Vector3(-0.44f, height * 0.5f, 0.05f), Vector3.zero, new Vector3(0.10f, height, 0.10f), railMat);
            CreateDecorPart("SagDirek", ladder.transform, PrimitiveType.Cube, new Vector3(0.44f, height * 0.5f, 0.05f), Vector3.zero, new Vector3(0.10f, height, 0.10f), railMat);

            int rungs = Mathf.Max(4, Mathf.RoundToInt(height / 0.40f));
            for (int i = 0; i < rungs; i++)
            {
                float y = 0.25f + (height - 0.35f) * ((float)i / Mathf.Max(1, rungs - 1));
                CreateDecorPart("Basamak_" + i, ladder.transform, PrimitiveType.Cylinder,
                    new Vector3(0f, y, 0.07f), new Vector3(0f, 0f, 90f), new Vector3(0.06f, 0.44f, 0.06f), rungMat);
            }
        }
    }

    // ==================== HER YONE CALISAN BASAMAKLI MERDIVEN ====================
    private static void BuildStaircase(string name, Transform parent, Vector3 startBottomCenter, Vector3 climbDir, float width, float totalHeight, float totalDepth, int stepCount, Material stepMat, Material trimMat)
    {
        GameObject root = new GameObject(name);
        root.transform.SetParent(parent, false);
        root.transform.position = startBottomCenter;
        Vector3 dir = climbDir.sqrMagnitude > 0.01f ? climbDir.normalized : Vector3.forward;
        root.transform.rotation = Quaternion.LookRotation(dir, Vector3.up);

        float stepH = totalHeight / stepCount;
        float stepD = totalDepth / stepCount;

        for (int i = 0; i < stepCount; i++)
        {
            float h = stepH * (i + 1);
            float z = stepD * (i + 0.5f);
            float y = h * 0.5f;

            GameObject step = GameObject.CreatePrimitive(PrimitiveType.Cube);
            step.name = name + "_B_" + (i + 1);
            step.transform.SetParent(root.transform, false);
            step.transform.localPosition = new Vector3(0f, y, z);
            step.transform.localScale = new Vector3(width, h, stepD + 0.06f);
            step.isStatic = false;
            step.GetComponent<Renderer>().sharedMaterial = stepMat;
            WorldTiledUV wt = step.AddComponent<WorldTiledUV>();
            wt.metersPerTile = 2.8f;
        }

        float midZ = totalDepth * 0.5f;
        float midY = totalHeight * 0.5f + 0.65f;
        float slopeLen = Mathf.Sqrt(totalDepth * totalDepth + totalHeight * totalHeight);
        float slopeAngle = -Mathf.Atan2(totalHeight, totalDepth) * Mathf.Rad2Deg;
        CreateDecorPart("SolKorkuluk", root.transform, PrimitiveType.Cube, new Vector3(-width * 0.48f, midY, midZ), new Vector3(slopeAngle, 0f, 0f), new Vector3(0.14f, 0.14f, slopeLen), trimMat);
        CreateDecorPart("SagKorkuluk", root.transform, PrimitiveType.Cube, new Vector3(width * 0.48f, midY, midZ), new Vector3(slopeAngle, 0f, 0f), new Vector3(0.14f, 0.14f, slopeLen), trimMat);
        // Baslangic, orta ve bitis merdiven oymali korkuluk babalari (Blender!)
        for (int s = -1; s <= 1; s += 2)
        {
            float px = s * width * 0.48f;
            InstantiateBlenderProp("Assets/Models/Architecture/Arch_StairRailingPost.fbx", root.transform, "BabaAlt_" + s, new Vector3(px, 0f, 0.15f), Vector3.zero, Vector3.one, stepMat, trimMat);
            InstantiateBlenderProp("Assets/Models/Architecture/Arch_StairRailingPost.fbx", root.transform, "BabaOrta_" + s, new Vector3(px, totalHeight * 0.5f, totalDepth * 0.5f), Vector3.zero, Vector3.one, stepMat, trimMat);
            InstantiateBlenderProp("Assets/Models/Architecture/Arch_StairRailingPost.fbx", root.transform, "BabaUst_" + s, new Vector3(px, totalHeight, totalDepth - 0.15f), Vector3.zero, Vector3.one, stepMat, trimMat);
        }
    }

    private static void BuildHologramPedestal(string name, Vector3 groundPos, WeaponType weaponType, bool isMystery, SharedMats m)
    {
        GameObject pickup = new GameObject(name);
        pickup.transform.position = groundPos + Vector3.up * 0.6f;
        SphereCollider trigger = pickup.AddComponent<SphereCollider>();
        trigger.isTrigger = true;
        trigger.radius = 1.35f;

        WeaponPickup wp = pickup.AddComponent<WeaponPickup>();
        wp.grantedWeapon = weaponType;
        wp.isMysteryQuestionMark = isMystery;

        if (InstantiateBlenderProp("Assets/Models/Props/Prop_HoloPedestal.fbx", pickup.transform, "BlenderSpotTaban",
            new Vector3(0f, -0.60f, 0f), Vector3.zero, Vector3.one) == null)
        {
            CreateDecorPart("SpotTaban", pickup.transform, PrimitiveType.Cylinder, new Vector3(0f, -0.56f, 0f), Vector3.zero, new Vector3(1.35f, 0.05f, 1.35f), m.gunBody);
            CreateDecorPart("SpotMercek", pickup.transform, PrimitiveType.Cylinder, new Vector3(0f, -0.52f, 0f), Vector3.zero, new Vector3(0.95f, 0.03f, 0.95f), m.gunAccent);
        }

        GameObject beam = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        beam.name = "SpotIsinSutunu";
        beam.transform.SetParent(pickup.transform, false);
        beam.transform.localPosition = new Vector3(0f, 0.68f, 0f);
        beam.transform.localScale = new Vector3(0.95f, 1.25f, 0.95f);
        UnityEngine.Object.DestroyImmediate(beam.GetComponent<Collider>());
        Renderer br = beam.GetComponent<Renderer>();
        br.sharedMaterial = m.holoBeam;
        br.shadowCastingMode = ShadowCastingMode.Off;

        GameObject lightObj = new GameObject("SpotLight");
        lightObj.transform.SetParent(pickup.transform, false);
        lightObj.transform.localPosition = new Vector3(0f, 0.35f, 0f);
        Light pt = lightObj.AddComponent<Light>();
        pt.type = LightType.Point;
        pt.color = new Color(0.20f, 0.85f, 1.0f);
        pt.range = 4.6f;
        pt.intensity = 2.0f;

        GameObject holoRoot = new GameObject("HologramRoot");
        holoRoot.transform.SetParent(pickup.transform, false);
        holoRoot.transform.localPosition = new Vector3(0f, 0.62f, 0f);

        if (isMystery)
        {
            GameObject qInst = InstantiateBlenderProp("Assets/Resources/Props/Prop_MysteryQuestion.fbx", holoRoot.transform,
                "BlenderSoruIsareti", Vector3.zero, Vector3.zero, Vector3.one * 1.15f, null, null, false);
            if (qInst == null)
            {
                CreateDecorPart("Q_Ust", holoRoot.transform, PrimitiveType.Cube, new Vector3(0f, 0.42f, 0f), Vector3.zero, new Vector3(0.36f, 0.11f, 0.11f), m.holoCyan);
                CreateDecorPart("Q_Sol", holoRoot.transform, PrimitiveType.Cube, new Vector3(-0.15f, 0.30f, 0f), Vector3.zero, new Vector3(0.11f, 0.18f, 0.11f), m.holoCyan);
                CreateDecorPart("Q_Sag", holoRoot.transform, PrimitiveType.Cube, new Vector3(0.15f, 0.25f, 0f), Vector3.zero, new Vector3(0.11f, 0.28f, 0.11f), m.holoCyan);
                CreateDecorPart("Q_Govde", holoRoot.transform, PrimitiveType.Cube, new Vector3(0f, -0.02f, 0f), Vector3.zero, new Vector3(0.11f, 0.22f, 0.11f), m.holoCyan);
                CreateDecorPart("Q_Nokta", holoRoot.transform, PrimitiveType.Sphere, new Vector3(0f, -0.26f, 0f), Vector3.zero, new Vector3(0.14f, 0.14f, 0.14f), m.holoCyan);
            }
        }
        else
        {
            GameObject sil = HitscanWeapon.BuildWeaponSilhouette(weaponType, holoRoot.transform, m.holoCyan, m.holoCyan, m.holoCyan, m.holoCyan, m.holoCyan);
            sil.transform.localScale = Vector3.one * 1.45f;
        }
    }

    private static void BuildAmmoCrate(string name, Vector3 groundPos, SharedMats m)
    {
        GameObject crate = new GameObject(name);
        crate.transform.position = groundPos + Vector3.up * 0.55f;
        SphereCollider col = crate.AddComponent<SphereCollider>();
        col.isTrigger = true;
        col.radius = 1.2f;
        crate.AddComponent<AmmoPickup>();
        if (InstantiateBlenderProp("Assets/Models/Props/Prop_HoloPedestal.fbx", crate.transform, "BlenderCephaneTaban",
            new Vector3(0f, -0.55f, 0f), Vector3.zero, Vector3.one * 0.90f) == null)
        {
            CreateDecorPart("CephaneTaban", crate.transform, PrimitiveType.Cylinder, new Vector3(0f, -0.52f, 0f), Vector3.zero, new Vector3(1.1f, 0.05f, 1.1f), m.gunBody);
        }
    }

    private static void BuildHealthHologram(string name, Vector3 groundPos, SharedMats m, float respawnSec = 0f)
    {
        GameObject obj = new GameObject(name);
        obj.transform.position = groundPos + Vector3.up * 0.55f;
        SphereCollider col = obj.AddComponent<SphereCollider>();
        col.isTrigger = true;
        col.radius = 1.35f;
        HealthPickup hp = obj.AddComponent<HealthPickup>();
        hp.respawnSeconds = respawnSec;

        Material heartPad = CreateEmissiveMat(new Color(1.0f, 0.24f, 0.38f), new Color(1.0f, 0.20f, 0.34f) * 2.2f);
        if (InstantiateBlenderProp("Assets/Models/Props/Prop_HoloPedestal.fbx", obj.transform, "BlenderCanTaban",
            new Vector3(0f, -0.55f, 0f), Vector3.zero, Vector3.one * 0.95f) == null)
        {
            CreateDecorPart("CanTaban", obj.transform, PrimitiveType.Cylinder, new Vector3(0f, -0.52f, 0f), Vector3.zero, new Vector3(1.30f, 0.05f, 1.30f), m.gunBody);
            CreateDecorPart("CanMercek", obj.transform, PrimitiveType.Cylinder, new Vector3(0f, -0.48f, 0f), Vector3.zero, new Vector3(0.92f, 0.03f, 0.92f), heartPad);
        }
    }

    // ==================== OZGUN DUNYA, GOKYUZU, GECE/GUNDUZ, YERALTI & ISIKLANDIRMA SISTEMI ====================
    private static Material CreateEmissiveMat(Color baseCol, Color emissiveCol, float smoothness = 0.3f)
    {
        if (!AssetDatabase.IsValidFolder("Assets/Materials")) AssetDatabase.CreateFolder("Assets", "Materials");
        string key = string.Format("AtmoEm_{0:X2}{1:X2}{2:X2}_{3:X2}{4:X2}{5:X2}",
            Mathf.RoundToInt(baseCol.r * 255f), Mathf.RoundToInt(baseCol.g * 255f), Mathf.RoundToInt(baseCol.b * 255f),
            Mathf.RoundToInt(Mathf.Clamp01(emissiveCol.r * 0.25f) * 255f), Mathf.RoundToInt(Mathf.Clamp01(emissiveCol.g * 0.25f) * 255f), Mathf.RoundToInt(Mathf.Clamp01(emissiveCol.b * 0.25f) * 255f));
        string path = "Assets/Materials/" + key + ".mat";
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null)
        {
            mat = new Material(GetDefaultPrimitiveMaterial());
            AssetDatabase.CreateAsset(mat, path);
        }
        ApplyColor(mat, baseCol);
        if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
        if (mat.HasProperty("_EmissionColor"))
        {
            mat.EnableKeyword("_EMISSION");
            mat.SetColor("_EmissionColor", emissiveCol);
        }
        EditorUtility.SetDirty(mat);
        return mat;
    }

    private static Material CreateSolidMat(Color col, float metallic = 0.05f, float smoothness = 0.25f)
    {
        if (!AssetDatabase.IsValidFolder("Assets/Materials")) AssetDatabase.CreateFolder("Assets", "Materials");
        string key = string.Format("AtmoSol_{0:X2}{1:X2}{2:X2}_{3}",
            Mathf.RoundToInt(col.r * 255f), Mathf.RoundToInt(col.g * 255f), Mathf.RoundToInt(col.b * 255f),
            Mathf.RoundToInt(metallic * 10f));
        string path = "Assets/Materials/" + key + ".mat";
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null)
        {
            mat = new Material(GetDefaultPrimitiveMaterial());
            AssetDatabase.CreateAsset(mat, path);
        }
        ApplyColor(mat, col);
        if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", metallic);
        if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
        EditorUtility.SetDirty(mat);
        return mat;
    }

    private static void BuildLevelEnvironment(SharedMats m, WorldMood mood)
    {
        GameObject env = new GameObject("DunyaAtmosfer_" + mood);
        var flickerList = new System.Collections.Generic.List<Light>();

        // Varsayilan gunduz degerleri (her mood kendi tam atmosferini yazar)
        Color skyCol = new Color(0.42f, 0.68f, 0.96f);
        Color fogCol = new Color(0.58f, 0.78f, 0.96f);
        Color ambCol = new Color(0.46f, 0.52f, 0.60f);
        Color dirCol = new Color(1f, 0.95f, 0.86f);
        Vector3 dirRot = new Vector3(44f, -30f, 0f);
        float dirIntensity = 1.25f;
        float fogDensity = 0.0045f;
        WeatherParticleType weather = WeatherParticleType.None;

        Material darkRock = CreateSolidMat(new Color(0.14f, 0.15f, 0.18f), 0.08f, 0.18f);
        BindPbrTextures(darkRock, "Hell_Wall", 0.08f, 0.22f, 1.3f, new Color(0.75f, 0.78f, 0.85f));
        Material cavernRock = CreateSolidMat(new Color(0.11f, 0.12f, 0.16f), 0.05f, 0.15f);
        BindPbrTextures(cavernRock, "Water_Wall", 0.08f, 0.30f, 1.3f, new Color(0.42f, 0.48f, 0.56f));
        Material canyonRock = CreateSolidMat(new Color(0.36f, 0.25f, 0.20f), 0.05f, 0.15f);
        BindPbrTextures(canyonRock, "Nature_Wall", 0.04f, 0.20f, 1.25f, new Color(0.92f, 0.64f, 0.48f));
        Material steelMat = CreateSolidMat(new Color(0.20f, 0.23f, 0.28f), 0.55f, 0.45f);
        Material pineLeaf = CreateSolidMat(new Color(0.08f, 0.20f, 0.12f), 0.0f, 0.12f);
        Material darkBark = CreateSolidMat(new Color(0.18f, 0.12f, 0.08f), 0.0f, 0.10f);
        Material fireGlow = CreateEmissiveMat(new Color(1f, 0.65f, 0.20f), new Color(1f, 0.55f, 0.12f) * 3.2f);
        Material warmLampGlow = CreateEmissiveMat(new Color(1f, 0.88f, 0.55f), new Color(1f, 0.82f, 0.42f) * 2.8f);
        Material cyanCrystalGlow = CreateEmissiveMat(new Color(0.22f, 0.94f, 1f), new Color(0.16f, 0.88f, 1f) * 3.0f, 0.7f);
        Material lavaGlow = CreateEmissiveMat(new Color(1f, 0.30f, 0.06f), new Color(1f, 0.28f, 0.04f) * 3.0f);
        BindPbrTextures(lavaGlow, "Sea_Lava", 0.08f, 0.48f, 1.2f, Color.white, 24f);
        Material whiteLedGlow = CreateEmissiveMat(Color.white, new Color(0.88f, 0.95f, 1f) * 2.5f);

        switch (mood)
        {
            case WorldMood.IndoorTacticalRange:
                skyCol = new Color(0.38f, 0.66f, 0.94f);
                fogCol = new Color(0.22f, 0.26f, 0.34f);
                ambCol = new Color(0.40f, 0.44f, 0.50f);
                dirCol = new Color(0.95f, 0.98f, 1f);
                dirRot = new Vector3(58f, -25f, 0f);
                dirIntensity = 1.05f;
                fogDensity = 0.0025f;
                BuildIndoorPoligonHall(env.transform, steelMat, whiteLedGlow, m.holoCyan);
                break;

            case WorldMood.GoldenDawn:
                skyCol = new Color(0.42f, 0.68f, 0.96f);
                fogCol = new Color(0.84f, 0.79f, 0.70f);
                ambCol = new Color(0.44f, 0.42f, 0.40f);
                dirCol = new Color(1f, 0.91f, 0.76f);
                dirRot = new Vector3(32f, -35f, 0f);
                dirIntensity = 1.12f;
                fogDensity = 0.0042f;
                weather = WeatherParticleType.GoldenDust;
                BuildCelestialBody(env.transform, new Vector3(-75f, 54f, 130f), 14f, new Color(1f, 0.92f, 0.62f));
                BuildCloudLayer(env.transform, 14, 28f, 115f, new Color(1f, 0.96f, 0.90f));
                BuildDistantMountainRing(env.transform, 195f, 22, m.marble, 28f, 52f);
                BuildTempleColonnade(env.transform, 23.5f, 22.5f, m.marble, m.trim, fireGlow, new Color(1f, 0.68f, 0.26f), flickerList);
                break;

            case WorldMood.SunsetBridges:
                skyCol = new Color(0.76f, 0.36f, 0.26f);
                fogCol = new Color(0.72f, 0.38f, 0.28f);
                ambCol = new Color(0.46f, 0.30f, 0.28f);
                dirCol = new Color(1f, 0.58f, 0.28f);
                dirRot = new Vector3(14f, 18f, 0f);
                dirIntensity = 1.32f;
                fogDensity = 0.0044f;
                weather = WeatherParticleType.GoldenDust;
                BuildCelestialBody(env.transform, new Vector3(38f, 24f, 145f), 20f, new Color(1f, 0.52f, 0.16f));
                BuildCloudLayer(env.transform, 14, 28f, 115f, new Color(0.95f, 0.54f, 0.42f));
                BuildDistantMountainRing(env.transform, 195f, 22, canyonRock, 28f, 54f);
                CreateDecorPart("AltBulutDenizi", env.transform, PrimitiveType.Plane, new Vector3(10f, -12f, 25f), Vector3.zero, new Vector3(44f, 1f, 44f), m.sea);
                // Gercek platform kenarlarina yerlestirilmis gunbatimi fenerleri
                Vector3[] bLamps = { new Vector3(-40f, 2.6f, -2f), new Vector3(-28f, 2.6f, -2f), new Vector3(-39f, 8.6f, 55f), new Vector3(39f, 8.6f, 55f), new Vector3(28f, 3.6f, 6f), new Vector3(74f, 3.6f, 6f) };
                for (int i = 0; i < bLamps.Length; i++)
                    flickerList.Add(CreateLanternPost(env.transform, "KopruFener_" + i, bLamps[i], steelMat, warmLampGlow, new Color(1f, 0.68f, 0.28f), 18f, 4.0f));
                break;

            case WorldMood.MoonlitForestNight:
                skyCol = new Color(0.03f, 0.05f, 0.12f);
                fogCol = new Color(0.05f, 0.09f, 0.17f);
                ambCol = new Color(0.18f, 0.22f, 0.34f);
                dirCol = new Color(0.62f, 0.78f, 1f);
                dirRot = new Vector3(38f, -45f, 0f);
                dirIntensity = 0.82f;
                fogDensity = 0.0055f;
                weather = WeatherParticleType.Fireflies;
                BuildStarfield(env.transform, 130, 160f);
                BuildCelestialBody(env.transform, new Vector3(-55f, 66f, 135f), 12f, new Color(0.86f, 0.92f, 1f));
                BuildForestPerimeterWall(env.transform, 145f, 56, darkBark, pineLeaf);
                // Her tirmanis katinda tam yerlesik gece fenerleri!
                Vector3[] fLamps = { new Vector3(-24f, 2.5f, -20f), new Vector3(-39f, 6.5f, 12f), new Vector3(6f, 10.5f, 12f), new Vector3(22f, 14.5f, 36f), new Vector3(-28f, 18.5f, 36f), new Vector3(-21f, 22.5f, 78f) };
                for (int i = 0; i < fLamps.Length; i++)
                    flickerList.Add(CreateLanternPost(env.transform, "OrmanFener_" + i, fLamps[i], darkBark, fireGlow, new Color(1f, 0.68f, 0.28f), 22f, 4.8f));
                break;

            case WorldMood.RainyCanyonTwilight:
                skyCol = new Color(0.14f, 0.20f, 0.26f);
                fogCol = new Color(0.16f, 0.23f, 0.29f);
                ambCol = new Color(0.28f, 0.34f, 0.42f);
                dirCol = new Color(0.72f, 0.84f, 0.96f);
                dirRot = new Vector3(48f, 22f, 0f);
                dirIntensity = 0.92f;
                fogDensity = 0.0055f;
                weather = WeatherParticleType.Rain;
                BuildCloudLayer(env.transform, 16, 32f, 76f, new Color(0.26f, 0.32f, 0.38f));
                BuildCanyonCliffWalls(env.transform, canyonRock);
                CreateDecorPart("KanyonNehri", env.transform, PrimitiveType.Plane, new Vector3(0f, -9f, 40f), Vector3.zero, new Vector3(38f, 1f, 38f), m.sea);
                Vector3[] cLamps = { new Vector3(-9f, 2.5f, -4f), new Vector3(9f, 2.5f, -4f), new Vector3(-22f, 3.6f, 22f), new Vector3(22f, 4.0f, 22f), new Vector3(0f, 4.6f, 50f), new Vector3(32f, 5.6f, 84f) };
                for (int i = 0; i < cLamps.Length; i++)
                    flickerList.Add(CreateLanternPost(env.transform, "KanyonFener_" + i, cLamps[i], darkBark, warmLampGlow, new Color(1f, 0.76f, 0.34f), 22f, 4.6f));
                break;

            case WorldMood.SkySanctuaryDay:
                skyCol = new Color(0.26f, 0.62f, 0.98f);
                fogCol = new Color(0.56f, 0.80f, 0.99f);
                ambCol = new Color(0.42f, 0.50f, 0.60f);
                dirCol = new Color(1f, 0.96f, 0.88f);
                dirRot = new Vector3(40f, -24f, 0f);
                dirIntensity = 1.14f;
                fogDensity = 0.0038f;
                weather = WeatherParticleType.WindStreaks;
                BuildCelestialBody(env.transform, new Vector3(52f, 52f, 80f), 11f, new Color(1f, 0.96f, 0.76f));
                BuildCloudLayer(env.transform, 18, -6f, 62f, new Color(0.96f, 0.98f, 1f));
                BuildCloudLayer(env.transform, 14, 26f, 70f, new Color(1f, 1f, 1f));
                BuildFloatingSkyRuins(env.transform, m.marble, cyanCrystalGlow);
                Vector3[] sBeacons = { new Vector3(-35f, 2.6f, -7f), new Vector3(-18f, 9.6f, -7f), new Vector3(-18f, 16.6f, 38f), new Vector3(61f, 14.6f, 24f), new Vector3(54f, 12.6f, 114f) };
                for (int i = 0; i < sBeacons.Length; i++)
                    CreateLanternPost(env.transform, "RuzgarFener_" + i, sBeacons[i], m.marble, cyanCrystalGlow, new Color(0.25f, 0.90f, 1f), 18f, 3.6f);
                break;

            case WorldMood.StormNightFortress:
                skyCol = new Color(0.04f, 0.06f, 0.14f);
                fogCol = new Color(0.06f, 0.09f, 0.20f);
                ambCol = new Color(0.16f, 0.22f, 0.34f);
                dirCol = new Color(0.58f, 0.78f, 1f);
                dirRot = new Vector3(36f, 35f, 0f);
                dirIntensity = 0.72f;
                fogDensity = 0.0058f;
                weather = WeatherParticleType.WindStreaks;
                BuildStarfield(env.transform, 120, 135f);
                BuildCelestialBody(env.transform, new Vector3(54f, 56f, 118f), 10f, new Color(0.75f, 0.90f, 1f));
                BuildCloudLayer(env.transform, 14, -7f, 88f, new Color(0.12f, 0.16f, 0.26f));
                BuildFloatingSkyRuins(env.transform, darkRock, cyanCrystalGlow);
                Vector3[] stBeacons = { new Vector3(-31f, 20.6f, -12f), new Vector3(-31f, 14.6f, 32f), new Vector3(44f, 6.6f, -20f), new Vector3(72f, 2.6f, -28f) };
                for (int i = 0; i < stBeacons.Length; i++)
                    flickerList.Add(CreateLanternPost(env.transform, "FirtinaFener_" + i, stBeacons[i], steelMat, cyanCrystalGlow, new Color(0.25f, 0.85f, 1f), 22f, 4.6f));
                break;

            case WorldMood.MoonlitHarborNight:
                skyCol = new Color(0.03f, 0.06f, 0.14f);
                fogCol = new Color(0.05f, 0.10f, 0.18f);
                ambCol = new Color(0.16f, 0.22f, 0.32f);
                dirCol = new Color(0.65f, 0.82f, 1f);
                dirRot = new Vector3(32f, -20f, 0f);
                dirIntensity = 0.72f;
                fogDensity = 0.0055f;
                weather = WeatherParticleType.Fireflies;
                BuildStarfield(env.transform, 130, 135f);
                BuildCelestialBody(env.transform, new Vector3(0f, 44f, 132f), 13f, new Color(0.90f, 0.95f, 1f));
                BuildDistantMountainRing(env.transform, 195f, 22, darkRock, 22f, 40f);
                // Liman fener kulesi + gercek iskele sokak lambalari
                BuildLighthouse(env.transform, new Vector3(22f, -1.5f, 26f), m.marble, warmLampGlow);
                Vector3[] hLamps = { new Vector3(-43f, 2.6f, -11f), new Vector3(-29f, 2.6f, -11f), new Vector3(-42f, 2.6f, 70f), new Vector3(2f, 11.6f, 70f), new Vector3(55f, 3.6f, 70f), new Vector3(58f, 3.6f, 16f) };
                for (int i = 0; i < hLamps.Length; i++)
                    flickerList.Add(CreateLanternPost(env.transform, "LimanLambasi_" + i, hLamps[i], steelMat, warmLampGlow, new Color(1f, 0.78f, 0.38f), 20f, 4.4f));
                break;

            case WorldMood.UndergroundCrystalCave:
                skyCol = new Color(0.02f, 0.05f, 0.09f);
                fogCol = new Color(0.03f, 0.08f, 0.14f);
                ambCol = new Color(0.14f, 0.24f, 0.30f);
                dirCol = new Color(0.35f, 0.78f, 0.92f);
                dirRot = new Vector3(68f, 0f, 0f);
                dirIntensity = 0.45f;
                fogDensity = 0.0065f;
                weather = WeatherParticleType.CrystalSpores;
                BuildUndergroundCavern(env.transform, cavernRock, cyanCrystalGlow, new Color(0.18f, 0.92f, 1f), 125f, 125f, 36f, false, flickerList);
                break;

            case WorldMood.UndergroundLavaDungeon:
                skyCol = new Color(0.08f, 0.02f, 0.02f);
                fogCol = new Color(0.16f, 0.04f, 0.03f);
                ambCol = new Color(0.26f, 0.12f, 0.09f);
                dirCol = new Color(1f, 0.44f, 0.20f);
                dirRot = new Vector3(65f, 0f, 0f);
                dirIntensity = 0.58f;
                fogDensity = 0.0062f;
                weather = WeatherParticleType.Embers;
                CreateDecorPart("YeraltiLavDenizi", env.transform, PrimitiveType.Plane, new Vector3(-20f, -5.5f, 8f), Vector3.zero, new Vector3(34f, 1f, 34f), lavaGlow);
                BuildUndergroundCavern(env.transform, darkRock, lavaGlow, new Color(1f, 0.42f, 0.12f), 130f, 125f, 36f, true, flickerList);
                break;

            case WorldMood.BloodMoonCitadel:
                skyCol = new Color(0.09f, 0.02f, 0.04f);
                fogCol = new Color(0.18f, 0.05f, 0.06f);
                ambCol = new Color(0.24f, 0.11f, 0.12f);
                dirCol = new Color(1f, 0.36f, 0.26f);
                dirRot = new Vector3(24f, 10f, 0f);
                dirIntensity = 0.92f;
                fogDensity = 0.0060f;
                weather = WeatherParticleType.Embers;
                BuildStarfield(env.transform, 110, 145f);
                BuildCelestialBody(env.transform, new Vector3(0f, 44f, 138f), 19f, new Color(1f, 0.18f, 0.12f));
                CreateDecorPart("FinalLavDenizi", env.transform, PrimitiveType.Plane, new Vector3(0f, -10f, 10f), Vector3.zero, new Vector3(48f, 1f, 48f), lavaGlow);
                BuildTempleColonnade(env.transform, 78f, 104f, darkRock, m.trim, fireGlow, new Color(1f, 0.36f, 0.12f), flickerList);
                break;
        }

        // 1) Gri boslugu tamamen yok eden tema kaplamali ufuk denizi / bulut / orman / lav zemini!
        if (mood != WorldMood.IndoorTacticalRange)
        {
            Color horizonGroundCol = mood == WorldMood.GoldenDawn ? new Color(0.86f, 0.92f, 0.98f)
                                   : mood == WorldMood.SunsetBridges ? new Color(0.74f, 0.44f, 0.32f)
                                   : mood == WorldMood.MoonlitForestNight ? new Color(0.06f, 0.14f, 0.09f)
                                   : mood == WorldMood.RainyCanyonTwilight ? new Color(0.10f, 0.24f, 0.34f)
                                   : mood == WorldMood.SkySanctuaryDay ? new Color(0.82f, 0.92f, 1.0f)
                                   : mood == WorldMood.StormNightFortress ? new Color(0.06f, 0.09f, 0.18f)
                                   : mood == WorldMood.MoonlitHarborNight ? new Color(0.04f, 0.14f, 0.26f)
                                   : mood == WorldMood.UndergroundCrystalCave ? new Color(0.05f, 0.22f, 0.30f)
                                   : new Color(0.65f, 0.16f, 0.05f);
            Material horizonMat = (mood == WorldMood.UndergroundLavaDungeon || mood == WorldMood.BloodMoonCitadel)
                ? lavaGlow
                : (mood == WorldMood.UndergroundCrystalCave
                    ? CreateEmissiveMat(horizonGroundCol, new Color(0.08f, 0.46f, 0.56f), 0.7f)
                    : CreateSolidMat(horizonGroundCol, 0.05f, mood == WorldMood.MoonlitHarborNight ? 0.72f : 0.22f));
            if (mood == WorldMood.MoonlitHarborNight || mood == WorldMood.RainyCanyonTwilight || mood == WorldMood.UndergroundCrystalCave)
            {
                BindPbrTextures(horizonMat, "Sea_Water", 0.18f, 0.76f, 1.15f, Color.Lerp(Color.white, horizonGroundCol, 0.35f), 42f);
            }
            CreateDecorPart("UfukZeminDenizi", env.transform, PrimitiveType.Plane, new Vector3(0f, -15.5f, 20f), Vector3.zero, new Vector3(160f, 1f, 160f), horizonMat);

            // Acik hava haritalarinda alt bulut katmani (Cennet, Gunbatimi, Gokyuzu, Firtina — bosluk hissini tamamen yok eder!)
            if (mood == WorldMood.GoldenDawn || mood == WorldMood.SunsetBridges || mood == WorldMood.SkySanctuaryDay || mood == WorldMood.StormNightFortress)
            {
                Color lowCloudCol = mood == WorldMood.GoldenDawn ? new Color(0.98f, 0.96f, 0.92f)
                                  : mood == WorldMood.SunsetBridges ? new Color(0.92f, 0.56f, 0.40f)
                                  : mood == WorldMood.SkySanctuaryDay ? new Color(0.94f, 0.98f, 1.0f)
                                  : new Color(0.14f, 0.18f, 0.30f);
                BuildCloudLayer(env.transform, 24, -10.5f, 145f, lowCloudCol);
            }
        }

        Light dirLight = UnityEngine.Object.FindAnyObjectByType<Light>();
        if (dirLight == null)
        {
            GameObject l = new GameObject("Directional Light");
            dirLight = l.AddComponent<Light>();
            dirLight.type = LightType.Directional;
        }
        dirLight.transform.rotation = Quaternion.Euler(dirRot);
        dirLight.color = dirCol;
        dirLight.intensity = dirIntensity;

        // Unity'nin varsayilan gri alt-yarikure skybox'ini kaldir, kamerayi dogrudan tema gokyuzu rengine kilitle!
        RenderSettings.skybox = null;
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogColor = fogCol;
        RenderSettings.fogDensity = fogDensity;
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = Color.Lerp(ambCol, skyCol, 0.45f) * 1.15f;
        RenderSettings.ambientEquatorColor = ambCol * 0.95f;
        RenderSettings.ambientGroundColor = ambCol * 0.52f;

        Camera mainCam = Camera.main;
        if (mainCam != null)
        {
            mainCam.clearFlags = CameraClearFlags.SolidColor;
            mainCam.backgroundColor = skyCol;
        }

        AtmosphereEffects fx = env.AddComponent<AtmosphereEffects>();
        fx.skyColor = skyCol;
        fx.ambientColor = ambCol;
        fx.useSolidSkyColor = true;
        fx.weatherType = weather;
        fx.flickeringLights = flickerList.ToArray();
    }

    private static Light CreateLanternPost(Transform parent, string name, Vector3 topPos, Material postMat, Material glowMat, Color lightCol, float range, float intensity)
    {
        GameObject root = new GameObject(name);
        root.transform.SetParent(parent, false);
        root.transform.position = topPos;

        if (InstantiateBlenderProp("Assets/Models/Props/Prop_LanternPost.fbx", root.transform, "BlenderFener",
            Vector3.zero, Vector3.zero, Vector3.one, null, null, true) == null)
        {
            CreateDecorPart("Direk", root.transform, PrimitiveType.Cylinder, new Vector3(0f, -1.3f, 0f), Vector3.zero, new Vector3(0.16f, 1.3f, 0.16f), postMat);
            CreateDecorPart("FenerKafa", root.transform, PrimitiveType.Cube, Vector3.zero, Vector3.zero, new Vector3(0.46f, 0.52f, 0.46f), glowMat);
        }

        GameObject lObj = new GameObject("Light");
        lObj.transform.SetParent(root.transform, false);
        lObj.transform.localPosition = new Vector3(0f, 0.15f, 0f);
        Light pt = lObj.AddComponent<Light>();
        pt.type = LightType.Point;
        pt.color = lightCol;
        pt.range = range;
        pt.intensity = intensity;
        return pt;
    }

    private static void BuildCelestialBody(Transform parent, Vector3 pos, float size, Color color)
    {
        Material mat = CreateEmissiveMat(color, color * 2.8f);
        CreateDecorPart("GokCismi", parent, PrimitiveType.Sphere, pos, Vector3.zero, Vector3.one * size, mat);
    }

    private static void BuildStarfield(Transform parent, int count, float radius)
    {
        Material starMat = CreateEmissiveMat(Color.white, new Color(0.88f, 0.94f, 1f) * 2.6f);
        GameObject stars = new GameObject("Yildizlar");
        stars.transform.SetParent(parent, false);
        UnityEngine.Random.InitState(4207);
        for (int i = 0; i < count; i++)
        {
            float theta = UnityEngine.Random.Range(0f, Mathf.PI * 2f);
            float phi = UnityEngine.Random.Range(0.22f, 1.38f);
            Vector3 p = new Vector3(Mathf.Cos(theta) * Mathf.Cos(phi), Mathf.Sin(phi), Mathf.Sin(theta) * Mathf.Cos(phi)) * radius;
            float sz = UnityEngine.Random.Range(0.28f, 0.68f);
            CreateDecorPart("Y_" + i, stars.transform, PrimitiveType.Sphere, p, Vector3.zero, Vector3.one * sz, starMat);
        }
    }

    private static void BuildCloudLayer(Transform parent, int count, float baseY, float spread, Color color)
    {
        Material cloudMat = CreateSolidMat(color, 0f, 0.05f);
        GameObject clouds = new GameObject("BulutKatmani");
        clouds.transform.SetParent(parent, false);
        UnityEngine.Random.InitState(Mathf.RoundToInt(baseY * 100f) + count);
        for (int i = 0; i < count; i++)
        {
            float ang = (i / (float)count) * Mathf.PI * 2f + UnityEngine.Random.Range(-0.2f, 0.2f);
            float dist = UnityEngine.Random.Range(spread * 0.55f, spread);
            Vector3 p = new Vector3(Mathf.Cos(ang) * dist, baseY + UnityEngine.Random.Range(-3f, 4f), Mathf.Sin(ang) * dist);
            Vector3 sc = new Vector3(UnityEngine.Random.Range(18f, 32f), UnityEngine.Random.Range(5.5f, 9.5f), UnityEngine.Random.Range(14f, 24f));
            if (InstantiateBlenderProp("Assets/Models/Environment/Env_FluffyCloud.fbx", clouds.transform, "Bulut_" + i,
                p, new Vector3(0f, UnityEngine.Random.Range(0f, 360f), 0f), sc, cloudMat, null, false) == null)
            {
                CreateDecorPart("Bulut_" + i, clouds.transform, PrimitiveType.Sphere, p, Vector3.zero, sc * 0.7f, cloudMat);
            }
        }
    }

    private static void BuildDistantMountainRing(Transform parent, float radius, int count, Material mat, float minH, float maxH)
    {
        GameObject ring = new GameObject("UzakDagSilsilesi");
        ring.transform.SetParent(parent, false);
        UnityEngine.Random.InitState(9012);
        for (int i = 0; i < count; i++)
        {
            float ang = (i / (float)count) * Mathf.PI * 2f;
            float h = UnityEngine.Random.Range(minH, maxH) + 22f;
            float w = UnityEngine.Random.Range(34f, 54f);
            Vector3 p = new Vector3(Mathf.Cos(ang) * radius, -16f, Mathf.Sin(ang) * radius);
            if (InstantiateBlenderProp("Assets/Models/Environment/Env_MountainPeak.fbx", ring.transform, "Dag_" + i,
                p, new Vector3(0f, -ang * Mathf.Rad2Deg + UnityEngine.Random.Range(-25f, 25f), 0f), new Vector3(w, h, w), mat, null, false) == null)
            {
                CreateDecorPart("Dag_" + i, ring.transform, PrimitiveType.Cube, p + Vector3.up * (h * 0.5f), new Vector3(0f, -ang * Mathf.Rad2Deg + 45f, 0f), new Vector3(w * 0.7f, h, w * 0.7f), mat);
            }
        }
    }

    private static void BuildTempleColonnade(Transform parent, float halfX, float halfZ, Material stoneMat, Material trimMat, Material fireMat, Color lightCol, System.Collections.Generic.List<Light> flickerList)
    {
        GameObject colRoot = new GameObject("TapinakSutunlari");
        colRoot.transform.SetParent(parent, false);
        float[] zPositions = { -halfZ + 4f, -6f, 6f, halfZ - 4f };
        for (int side = -1; side <= 1; side += 2)
        {
            float x = side * halfX;
            CreateDecorPart("UstKiris_" + side, colRoot.transform, PrimitiveType.Cube, new Vector3(x, 8.6f, 0f), Vector3.zero, new Vector3(1.35f, 1.05f, halfZ * 2f), trimMat);
            for (int i = 0; i < zPositions.Length; i++)
            {
                if (InstantiateBlenderProp("Assets/Models/Environment/Env_TempleColumn.fbx", colRoot.transform, "Sutun_" + side + "_" + i,
                    new Vector3(x, -3.5f, zPositions[i]), Vector3.zero, new Vector3(2.1f, 24.2f, 2.1f), stoneMat, trimMat) == null)
                {
                    CreateDecorPart("Sutun", colRoot.transform, PrimitiveType.Cylinder, new Vector3(x, -3.5f, zPositions[i]), Vector3.zero, new Vector3(1.25f, 12.1f, 1.25f), stoneMat);
                    CreateDecorPart("SutunBaslik", colRoot.transform, PrimitiveType.Cube, new Vector3(x, 8.0f, zPositions[i]), Vector3.zero, new Vector3(1.75f, 0.45f, 1.75f), trimMat);
                }
                if (i == 0 || i == zPositions.Length - 1 || i == 1)
                {
                    flickerList.Add(CreateLanternPost(colRoot.transform, "Mesale_" + side + "_" + i, new Vector3(x - side * 1.4f, 3.8f, zPositions[i]), stoneMat, fireMat, lightCol, 18f, 3.8f));
                }
            }
        }
    }

    private static void BuildForestPerimeterWall(Transform parent, float radius, int treeCount, Material barkMat, Material leafMat)
    {
        GameObject forest = new GameObject("GeceOrmanDuvari");
        forest.transform.SetParent(parent, false);
        UnityEngine.Random.InitState(3311);
        for (int i = 0; i < treeCount; i++)
        {
            float ang = (i / (float)treeCount) * Mathf.PI * 2f;
            float dist = radius + UnityEngine.Random.Range(0f, 12f);
            float sc = UnityEngine.Random.Range(2.4f, 4.4f);
            Vector3 p = new Vector3(Mathf.Cos(ang) * dist, -1.5f, Mathf.Sin(ang) * dist);
            if (InstantiateBlenderProp("Assets/Models/Environment/Env_PineTree.fbx", forest.transform, "CamAgaci_" + i,
                p, new Vector3(0f, UnityEngine.Random.Range(0f, 360f), 0f), Vector3.one * sc, null, null, false) == null)
            {
                CreateDecorPart("Govde_" + i, forest.transform, PrimitiveType.Cylinder, p + Vector3.up * (2.2f * sc), Vector3.zero, new Vector3(0.75f * sc, 2.2f * sc, 0.75f * sc), barkMat);
                CreateDecorPart("Tepe_" + i, forest.transform, PrimitiveType.Sphere, p + Vector3.up * (4.4f * sc), Vector3.zero, new Vector3(3.2f * sc, 4.0f * sc, 3.2f * sc), leafMat);
            }
        }
    }

    private static void BuildCanyonCliffWalls(Transform parent, Material cliffMat)
    {
        GameObject cliffs = new GameObject("KanyonKayalari");
        cliffs.transform.SetParent(parent, false);
        for (int side = -1; side <= 1; side += 2)
        {
            for (int i = 0; i < 10; i++)
            {
                float z = -34f + i * 16f;
                float h = 28f + (i % 3) * 8f;
                Vector3 pos = new Vector3(side * 64f, h * 0.35f - 6f, z);
                if (InstantiateBlenderProp("Assets/Models/Environment/Env_CanyonCliff.fbx", cliffs.transform, "Kaya_" + side + "_" + i,
                    pos, new Vector3(0f, side * 12f + (i % 2) * 180f, 0f), new Vector3(16f, h, 20f), cliffMat, null, false) == null)
                {
                    CreateDecorPart("Kaya_" + side + "_" + i, cliffs.transform, PrimitiveType.Cube, pos, new Vector3(0f, side * 8f, 0f), new Vector3(14f, h, 18f), cliffMat);
                }
            }
        }
        if (InstantiateBlenderProp("Assets/Models/Environment/Env_CanyonCliff.fbx", cliffs.transform, "UzakKanyonDuvar",
            new Vector3(0f, 10f, 134f), Vector3.zero, new Vector3(148f, 36f, 18f), cliffMat, null, false) == null)
        {
            CreateDecorPart("UzakKanyonDuvar", cliffs.transform, PrimitiveType.Cube, new Vector3(0f, 10f, 134f), Vector3.zero, new Vector3(144f, 32f, 14f), cliffMat);
        }
    }

    private static void BuildFloatingSkyRuins(Transform parent, Material stoneMat, Material glowMat)
    {
        GameObject ruins = new GameObject("GokHarabeleri");
        ruins.transform.SetParent(parent, false);
        Vector3[] positions = { new Vector3(-76f, 10f, -22f), new Vector3(106f, 12f, 14f), new Vector3(-70f, 16f, 64f), new Vector3(106f, 14f, 76f), new Vector3(22f, 20f, 148f) };
        for (int i = 0; i < positions.Length; i++)
        {
            if (InstantiateBlenderProp("Assets/Models/Environment/Env_SkyRuinArch.fbx", ruins.transform, "GokHarabe_" + i,
                positions[i], new Vector3(0f, i * 38f, 0f), Vector3.one * 1.25f, stoneMat, glowMat, false) == null)
            {
                CreateDecorPart("RuinSutunL_" + i, ruins.transform, PrimitiveType.Cube, positions[i] + new Vector3(-3.4f, 0f, 0f), Vector3.zero, new Vector3(2.0f, 13f, 2.0f), stoneMat);
                CreateDecorPart("RuinSutunR_" + i, ruins.transform, PrimitiveType.Cube, positions[i] + new Vector3(3.4f, 0f, 0f), Vector3.zero, new Vector3(2.0f, 13f, 2.0f), stoneMat);
                CreateDecorPart("RuinKemer_" + i, ruins.transform, PrimitiveType.Cube, positions[i] + new Vector3(0f, 6.8f, 0f), Vector3.zero, new Vector3(9.6f, 1.5f, 2.2f), glowMat);
            }
        }
    }

    private static void BuildLighthouse(Transform parent, Vector3 pos, Material bodyMat, Material lampMat)
    {
        GameObject lh = new GameObject("DenizFeneri");
        lh.transform.SetParent(parent, false);
        lh.transform.position = pos;
        if (InstantiateBlenderProp("Assets/Models/Environment/Env_Lighthouse.fbx", lh.transform, "BlenderFenerKule",
            Vector3.zero, Vector3.zero, Vector3.one) == null)
        {
            CreateDecorPart("KuleGovde", lh.transform, PrimitiveType.Cylinder, new Vector3(0f, 10f, 0f), Vector3.zero, new Vector3(3.4f, 10f, 3.4f), bodyMat);
            CreateDecorPart("FenerIsik", lh.transform, PrimitiveType.Sphere, new Vector3(0f, 20.5f, 0f), Vector3.zero, Vector3.one * 3.0f, lampMat);
        }
        GameObject l = new GameObject("LighthouseLight");
        l.transform.SetParent(lh.transform, false);
        l.transform.localPosition = new Vector3(0f, 21.0f, 0f);
        Light pt = l.AddComponent<Light>();
        pt.type = LightType.Point;
        pt.color = new Color(1f, 0.86f, 0.45f);
        pt.range = 48f;
        pt.intensity = 7f;
    }

    private static void BuildUndergroundCavern(Transform parent, Material rockMat, Material glowMat, Color lightCol, float halfX, float halfZ, float ceilingY, bool isLavaDungeon, System.Collections.Generic.List<Light> flickerList)
    {
        GameObject cave = new GameObject(isLavaDungeon ? "YeraltiLavZindani" : "YeraltiKristalMagarasi");
        cave.transform.SetParent(parent, false);

        // Kapali Magara Tavani + 4 Kaya Duvar (gercek yeralti atmosferi!)
        CreateDecorPart("MagaraTavani", cave.transform, PrimitiveType.Cube, new Vector3(0f, ceilingY + 2f, 0f), Vector3.zero, new Vector3(halfX * 2.4f, 4f, halfZ * 2.4f), rockMat);
        CreateDecorPart("KayaDuvar_Sol", cave.transform, PrimitiveType.Cube, new Vector3(-halfX - 2f, ceilingY * 0.5f - 2f, 0f), Vector3.zero, new Vector3(4f, ceilingY + 12f, halfZ * 2.3f), rockMat);
        CreateDecorPart("KayaDuvar_Sag", cave.transform, PrimitiveType.Cube, new Vector3(halfX + 2f, ceilingY * 0.5f - 2f, 0f), Vector3.zero, new Vector3(4f, ceilingY + 12f, halfZ * 2.3f), rockMat);
        CreateDecorPart("KayaDuvar_On", cave.transform, PrimitiveType.Cube, new Vector3(0f, ceilingY * 0.5f - 2f, halfZ + 2f), Vector3.zero, new Vector3(halfX * 2.3f, ceilingY + 12f, 4f), rockMat);
        CreateDecorPart("KayaDuvar_Arka", cave.transform, PrimitiveType.Cube, new Vector3(0f, ceilingY * 0.5f - 2f, -halfZ - 2f), Vector3.zero, new Vector3(halfX * 2.3f, ceilingY + 12f, 4f), rockMat);

        // Tavandan sarkan Blender 3D sivri kaya sarkitlari (Stalactites)!
        UnityEngine.Random.InitState(isLavaDungeon ? 6661 : 8882);
        for (int i = 0; i < 26; i++)
        {
            float sx = UnityEngine.Random.Range(-halfX + 4f, halfX - 4f);
            float sz = UnityEngine.Random.Range(-halfZ + 5f, halfZ - 5f);
            float len = UnityEngine.Random.Range(3.2f, 7.0f);
            float w = UnityEngine.Random.Range(1.8f, 3.6f);
            Vector3 sp = new Vector3(sx, ceilingY - len * 0.48f, sz);
            if (InstantiateBlenderProp("Assets/Models/Environment/Env_CavernStalactite.fbx", cave.transform, "Sarkit_" + i,
                sp, new Vector3(0f, UnityEngine.Random.Range(0f, 360f), 0f), new Vector3(w, len, w), rockMat, null, false) == null)
            {
                CreateDecorPart("Sarkit_" + i, cave.transform, PrimitiveType.Cube, sp, new Vector3(0f, UnityEngine.Random.Range(0f, 90f), 0f), new Vector3(w * 0.6f, len, w * 0.6f), rockMat);
            }
        }

        // Gercek Point Light yayan Blender 3D Parlayan Kristal / Magma Kume Olusumlari!
        Vector3[] lightSpots =
        {
            new Vector3(-halfX + 4.0f, 3.0f, -18f), new Vector3(halfX - 4.0f, 3.0f, -18f),
            new Vector3(-halfX + 4.0f, 5.5f, -3f),  new Vector3(halfX - 4.0f, 5.5f, -3f),
            new Vector3(-halfX + 4.0f, 7.5f, 12f),  new Vector3(halfX - 4.0f, 7.5f, 12f),
            new Vector3(0f, ceilingY - 3.6f, -10f), new Vector3(0f, ceilingY - 3.6f, 10f)
        };
        for (int i = 0; i < lightSpots.Length; i++)
        {
            Vector3 lp = lightSpots[i];
            Vector3 rot = lp.y > ceilingY - 8f ? new Vector3(180f, i * 45f, 0f) : new Vector3(0f, i * 45f, lp.x < 0 ? -24f : 24f);
            if (InstantiateBlenderProp("Assets/Models/Environment/Env_CrystalCluster.fbx", cave.transform, "ParlayanKristal_" + i,
                lp, rot, Vector3.one * 2.1f, glowMat, null, false) == null)
            {
                CreateDecorPart("ParlayanKristal_" + i, cave.transform, PrimitiveType.Cube, lp, new Vector3(18f, 35f * i, 24f), new Vector3(1.1f, 2.8f, 1.1f), glowMat);
            }
            GameObject lObj = new GameObject("CaveLight_" + i);
            lObj.transform.SetParent(cave.transform, false);
            lObj.transform.position = lp + (lp.x < 0 ? Vector3.right * 2.2f : (lp.x > 0 ? Vector3.left * 2.2f : Vector3.down * 1.8f));
            Light pt = lObj.AddComponent<Light>();
            pt.type = LightType.Point;
            pt.color = lightCol;
            pt.range = 28f;
            pt.intensity = isLavaDungeon ? 5.6f : 5.0f;
            flickerList.Add(pt);
        }
    }

    private static void BuildIndoorPoligonHall(Transform parent, Material steelMat, Material ledMat, Material cyanMat)
    {
        GameObject hall = new GameObject("KapaliPoligonSalonu");
        hall.transform.SetParent(parent, false);

        float[] zTrusses = { -20f, -10f, 0f, 10f, 20f, 28f };
        for (int i = 0; i < zTrusses.Length; i++)
        {
            float z = zTrusses[i];
            if (InstantiateBlenderProp("Assets/Models/Architecture/Arch_PoligonTruss.fbx", hall.transform, "BlenderKiris_" + i,
                new Vector3(0f, 10.6f, z), Vector3.zero, new Vector3(4.8f, 1.25f, 1.25f)) == null)
            {
                CreateDecorPart("TavanKiris_" + i, hall.transform, PrimitiveType.Cube, new Vector3(0f, 10.5f, z), Vector3.zero, new Vector3(48f, 0.7f, 0.8f), steelMat);
            }
            CreateDecorPart("SolDikme_" + i, hall.transform, PrimitiveType.Cube, new Vector3(-23.2f, 5.2f, z), Vector3.zero, new Vector3(0.9f, 10.4f, 0.9f), steelMat);
            CreateDecorPart("SagDikme_" + i, hall.transform, PrimitiveType.Cube, new Vector3(23.2f, 5.2f, z), Vector3.zero, new Vector3(0.9f, 10.4f, 0.9f), steelMat);

            if (i < zTrusses.Length - 1)
            {
                for (int side = -1; side <= 1; side += 2)
                {
                    Vector3 lampPos = new Vector3(side * 10f, 9.6f, z + 5f);
                    GameObject lObj = new GameObject("PoligonLight");
                    lObj.transform.SetParent(hall.transform, false);
                    lObj.transform.position = lampPos;
                    Light pt = lObj.AddComponent<Light>();
                    pt.type = LightType.Point;
                    pt.color = new Color(0.92f, 0.96f, 1f);
                    pt.range = 26f;
                    pt.intensity = 3.8f;
                }
            }
        }
        CreateDecorPart("NeonSerit_Sol", hall.transform, PrimitiveType.Cube, new Vector3(-22.8f, 4.1f, 2f), Vector3.zero, new Vector3(0.15f, 0.18f, 52f), cyanMat);
        CreateDecorPart("NeonSerit_Sag", hall.transform, PrimitiveType.Cube, new Vector3(22.8f, 4.1f, 2f), Vector3.zero, new Vector3(0.15f, 0.18f, 52f), cyanMat);
    }

    // ==================== DIKEY INIS-CIKISLI & ZORUNLU CIFT ZIPLAMALI ACILIS PARKURU ====================
    private static Vector3 BuildOpeningParkour(string name, Transform map, Transform cover, Vector3 entryEdgePos, Vector3 approachDir, int levelNum, SharedMats m)
    {
        Vector3 dir = approachDir.sqrMagnitude > 0.01f ? approachDir.normalized : Vector3.forward;
        Vector3 right = Vector3.Cross(Vector3.up, dir).normalized;
        bool alongX = Mathf.Abs(dir.x) >= Mathf.Abs(dir.z);

        float diffT = Mathf.Clamp01((levelNum - 1) / 9f);
        int stepCount = Mathf.Clamp(4 + (levelNum / 2), 4, 7); // L1:4..L10:7 dikey parkur blogu!
        float gap = Mathf.Lerp(1.65f, 2.45f, diffT);
        float platW = Mathf.Lerp(5.4f, 4.1f, diffT);
        float platL = Mathf.Lerp(4.8f, 3.8f, diffT);
        float maxSway = levelNum <= 1 ? 0.6f : Mathf.Lerp(1.3f, 2.2f, diffT);

        // Yukseklik profilini BASLANGIC -> GIRIS sirasinda olustur (index 0 = ilk atlanan tas, stepCount-1 = son tas!)
        // Bolum 1-2 (Tek Ziplama): Asagi inis (-1.4m) + Yukari kademeli cikis (+0.95m)
        // Bolum 3-10 (Cift Ziplama ACIK!): Yuksekten basla -> Asagi atla (-2.0m, -2.2m) -> TEK ZIPLAMANIN YETMEDIGI +2.10m CIFT ZIPLAMA TIRMANISI!
        float[] stepTopY = new float[stepCount];
        bool[] needsDoubleJump = new bool[stepCount];
        float startPadTopY;

        if (levelNum <= 2)
        {
            // Ornek: Baslangic +0.8 -> -0.6 (asagi atla!) -> -1.5 (asagi atla!) -> -0.6 (+0.9m yukari!) -> +0.2 (+0.8m yukari!) -> Giris 0.0!
            startPadTopY = 0.8f;
            float curY = startPadTopY;
            int dropSteps = stepCount / 2;
            for (int k = 0; k < stepCount; k++)
            {
                if (k < dropSteps) curY -= 1.25f;
                else curY = Mathf.Min(0.0f, curY + 0.95f);
                stepTopY[k] = curY;
            }
            stepTopY[stepCount - 1] = -0.35f; // Giris platformuna hafif cikis
        }
        else
        {
            // Bolum 3+: Yuksek baslangic (+2.6m) -> 2-3 adim asagi inis (-2.1m her adim, Cizim #2!) ->
            // Dip platformdan TEK ZIPLAMANIN YETMEDIGI (+2.10m) ZORUNLU CIFT ZIPLAMA yukselisi (Cizim #1!)
            int climbSteps = Mathf.Min(3, Mathf.Max(2, stepCount / 2));
            int dropSteps = stepCount - climbSteps;
            float climbDelta = 2.08f; // Tek ziplama (~1.45m) YETMEZ, Cift Ziplama (~2.80m) ile rahat cikar!

            // Sondan geriye yukselis basamaklarini sabitle ki son adim tam entryEdgePos.y'ye otursun!
            for (int c = 0; c < climbSteps; c++)
            {
                int idx = stepCount - 1 - c;
                stepTopY[idx] = -c * climbDelta;
                needsDoubleJump[idx] = true;
            }
            float pitY = stepTopY[stepCount - climbSteps]; // Dip cukur tasi!
            needsDoubleJump[stepCount - climbSteps] = false; // Dibe yukaridan atlanir

            // Baslangictan dibe inen kademeli atlama platformlari (Cizim #2!)
            float dropDelta = 2.05f;
            for (int d = dropSteps - 1; d >= 0; d--)
            {
                stepTopY[d] = pitY + (dropSteps - d) * dropDelta;
            }
            startPadTopY = (dropSteps > 0 ? stepTopY[0] : pitY) + 1.85f;
        }

        // Mesafeleri entryEdgePos'tan geriye (-dir) hesapla; k = stepCount-1 girise en yakin, k = 0 baslangica en yakin!
        float[] distFromEntry = new float[stepCount];
        float[] blockLens = new float[stepCount];
        float[] blockWidths = new float[stepCount];
        float cursor = 0f;
        for (int k = stepCount - 1; k >= 0; k--)
        {
            bool isWideMid = (k == stepCount / 2);
            blockLens[k] = isWideMid ? (platL + 1.6f) : platL;
            blockWidths[k] = isWideMid ? (platW + 1.2f) : platW;
            // Zorunlu cift ziplama adimlarinda yatay mesafe biraz daha dar tutulur ki dikey cikis cok rahat ve akici olsun!
            float stepGap = needsDoubleJump[k] ? Mathf.Min(gap, 1.75f) : gap;
            cursor += stepGap + blockLens[k] * 0.5f;
            distFromEntry[k] = cursor;
            cursor += blockLens[k] * 0.5f;
        }

        Material doubleJumpAccent = CreateEmissiveMat(new Color(0.16f, 0.92f, 1.0f), new Color(0.12f, 0.85f, 1.0f) * 2.4f);

        for (int k = 0; k < stepCount; k++)
        {
            float sway = (k % 2 == 0 ? 1f : -1f) * maxSway * (k == stepCount - 1 ? 0.35f : 1f);
            float topY = entryEdgePos.y + stepTopY[k];
            // Cizim #1'deki gibi yukselen bloklar kalin gorunumlu olsun!
            float blockThick = needsDoubleJump[k] ? 1.85f : 0.95f;

            Vector3 pCenter = new Vector3(entryEdgePos.x, topY, entryEdgePos.z) - dir * distFromEntry[k] + right * sway;
            Vector3 pScale = alongX ? new Vector3(blockLens[k], blockThick, blockWidths[k]) : new Vector3(blockWidths[k], blockThick, blockLens[k]);
            Material pMat = needsDoubleJump[k] ? m.marble : (k % 2 == 0 ? m.wood : m.marble);
            Material trimM = needsDoubleJump[k] ? doubleJumpAccent : m.trim;
            CreateBlenderParkourBlock(name + "_Adim_" + k, map, pCenter + Vector3.down * (blockThick * 0.5f), pScale, pMat, trimM, needsDoubleJump[k]);

            // Parkur tuzaklari (sadece genis orta taslarda — dikey cift ziplamayi bozmaz!)
            if (k == stepCount / 2)
            {
                if (levelNum >= 6)
                {
                    BuildSpinningBladeTrap(name + "_Doner", cover, pCenter + Vector3.up * 0.48f, Mathf.Min(blockWidths[k], blockLens[k]) + 0.5f, 95f + levelNum * 4f, m);
                }
                else
                {
                    BuildJumpLaser(name + "_ZiplaLazer", cover, pCenter, blockWidths[k] - 0.1f, !alongX, false, 0f, m);
                }
            }
            else if (levelNum >= 4 && k == 1 && !needsDoubleJump[k])
            {
                BuildCrouchLaser(name + "_EgilLazer", cover, pCenter, blockWidths[k] - 0.1f, !alongX, m);
            }
        }

        // Yuksek Baslangic Platformu (asagiya dogru panoramik parkur manzarasi!)
        float startPadLen = 9.0f;
        float startPadDist = cursor + gap + startPadLen * 0.5f;
        float startWorldTopY = entryEdgePos.y + startPadTopY;
        Vector3 startCenter = new Vector3(entryEdgePos.x, startWorldTopY, entryEdgePos.z) - dir * startPadDist;
        Vector3 startScale = alongX ? new Vector3(startPadLen, 1.2f, 10f) : new Vector3(10f, 1.2f, startPadLen);
        CreateTrimmedPlatform(name + "_Baslangic", map, startCenter + Vector3.down * 0.6f, startScale, m.floor, m.trim);

        // Giriste 2 Blender heykeli!
        BuildThemeStatue(name + "_HeykelL", map, startCenter - right * 4.0f - dir * 2.8f, dir, m);
        BuildThemeStatue(name + "_HeykelR", map, startCenter + right * 4.0f - dir * 2.8f, dir, m);

        return startCenter - dir * 1.2f + Vector3.up * 1.05f;
    }

    // ==================== MODULER KORIDOR, SUSLEME, GRAFITI, MESALE & HEYKEL SISTEMI ====================
    private static void BuildCorridor(string name, Transform parent, Vector3 startPos, Vector3 endPos, float width, float wallHeight, SharedMats m, bool leftWall, bool rightWall)
    {
        // Cift ziplama ile koridor duvarlarinin ustunden kisa yol atlanmasini engelle! (En az 7.2m duvar yuksekligi!)
        wallHeight = Mathf.Max(wallHeight, 7.2f);
        Vector3 delta = endPos - startPos;
        float len = new Vector2(delta.x, delta.z).magnitude;
        if (len < 0.5f) return;

        Vector3 mid = (startPos + endPos) * 0.5f;
        bool alongX = Mathf.Abs(delta.x) >= Mathf.Abs(delta.z);
        Vector3 floorScale = alongX ? new Vector3(len, 1f, width) : new Vector3(width, 1f, len);
        CreateTrimmedPlatform(name + "_Zemin", parent, new Vector3(mid.x, mid.y - 0.5f, mid.z), floorScale, m.floor, m.trim);

        float wy = mid.y + wallHeight * 0.5f;
        float wallThick = 1.0f;
        if (alongX)
        {
            if (leftWall) CreateBox(name + "_DuvarA", parent, new Vector3(mid.x, wy, mid.z + width * 0.5f + wallThick * 0.5f), new Vector3(len, wallHeight, wallThick), m.wall);
            if (rightWall) CreateBox(name + "_DuvarB", parent, new Vector3(mid.x, wy, mid.z - width * 0.5f - wallThick * 0.5f), new Vector3(len, wallHeight, wallThick), m.wall);
        }
        else
        {
            if (leftWall) CreateBox(name + "_DuvarA", parent, new Vector3(mid.x - width * 0.5f - wallThick * 0.5f, wy, mid.z), new Vector3(wallThick, wallHeight, len), m.wall);
            if (rightWall) CreateBox(name + "_DuvarB", parent, new Vector3(mid.x + width * 0.5f + wallThick * 0.5f, wy, mid.z), new Vector3(wallThick, wallHeight, len), m.wall);
        }

        // Koridor suslemeleri: mimari kolonlar, ust/alt seritler, duvar mesaleleri ve grafiti/tema duvar panolari!
        GameObject decorRoot = new GameObject(name + "_Suslemeler");
        decorRoot.transform.SetParent(parent, false);
        DecorateCorridorWall(decorRoot.transform, startPos, endPos, width, wallHeight, alongX, leftWall, rightWall, m);
    }

    private static void DecorateCorridorWall(Transform parent, Vector3 startPos, Vector3 endPos, float width, float wallHeight, bool alongX, bool leftWall, bool rightWall, SharedMats m)
    {
        Vector3 delta = endPos - startPos;
        float len = new Vector2(delta.x, delta.z).magnitude;
        if (len < 6f) return;

        Vector3 mid = (startPos + endPos) * 0.5f;
        float halfW = width * 0.5f;
        float topY = mid.y + wallHeight - 0.16f;
        float torchY = mid.y + Mathf.Min(wallHeight - 1.0f, 3.05f);
        float muralY = mid.y + Mathf.Min(wallHeight * 0.52f, 2.35f);

        Material artMatA = GetOrCreateLevelPaintingMaterial(activeBuildLevelNumber, 0, m.theme);
        Material artMatB = GetOrCreateLevelPaintingMaterial(activeBuildLevelNumber, 1, m.theme);

        // Ust mimari kornis seridi
        if (alongX)
        {
            if (leftWall) CreateDecorPart("KornisA", parent, PrimitiveType.Cube, new Vector3(mid.x, topY, mid.z + halfW + 0.05f), Vector3.zero, new Vector3(len, 0.24f, 0.34f), m.trim);
            if (rightWall) CreateDecorPart("KornisB", parent, PrimitiveType.Cube, new Vector3(mid.x, topY, mid.z - halfW - 0.05f), Vector3.zero, new Vector3(len, 0.24f, 0.34f), m.trim);
        }
        else
        {
            if (leftWall) CreateDecorPart("KornisA", parent, PrimitiveType.Cube, new Vector3(mid.x - halfW - 0.05f, topY, mid.z), Vector3.zero, new Vector3(0.34f, 0.24f, len), m.trim);
            if (rightWall) CreateDecorPart("KornisB", parent, PrimitiveType.Cube, new Vector3(mid.x + halfW + 0.05f, topY, mid.z), Vector3.zero, new Vector3(0.34f, 0.24f, len), m.trim);
        }

        // Her 10m'de mimari sutunlar + duvar mesaleleri + grafiti/duvar sanati panolari
        int segs = Mathf.Max(1, Mathf.FloorToInt(len / 10f));
        for (int i = 0; i <= segs; i++)
        {
            float t = (i + 0.5f) / (segs + 1f);
            Vector3 p = Vector3.Lerp(startPos, endPos, t);

            for (int sideIdx = 0; sideIdx < 2; sideIdx++)
            {
                if (sideIdx == 0 && !leftWall) continue;
                if (sideIdx == 1 && !rightWall) continue;

                Vector3 inward = alongX
                    ? (sideIdx == 0 ? Vector3.back : Vector3.forward)
                    : (sideIdx == 0 ? Vector3.right : Vector3.left);

                Vector3 wallInnerPos = p - inward * halfW;

                // Blender 5.3 yivli mimari duvar pilaster sutunu (duz duvar gorunumunu kirar!)
                Vector3 pilPos = new Vector3(wallInnerPos.x, mid.y + wallHeight * 0.5f, wallInnerPos.z) + inward * 0.18f;
                Vector3 pilScale = alongX ? new Vector3(0.68f, wallHeight, 0.42f) : new Vector3(0.42f, wallHeight, 0.68f);
                if (InstantiateBlenderProp("Assets/Models/Architecture/Arch_WallPilaster.fbx", parent, "Pilaster_" + i + "_" + sideIdx,
                    pilPos, Vector3.zero, pilScale, m.marble, m.trim) == null)
                {
                    CreateDecorPart("Pilaster_" + i + "_" + sideIdx, parent, PrimitiveType.Cube, pilPos, Vector3.zero, pilScale, m.marble);
                }

                // Mesale / Duvar Apligi (her 2. pilasterde, karsilikli dengeli)
                if ((i + sideIdx) % 2 == 0)
                {
                    Vector3 torchPos = new Vector3(wallInnerPos.x, torchY, wallInnerPos.z) + inward * 0.30f;
                    BuildWallTorch("Mesale_" + i + "_" + sideIdx, parent, torchPos, inward, m);
                }
            }

            // Iki pilaster arasina Grafiti veya Tema Duvar Panosu yerlestir
            if (i < segs)
            {
                float tMid = (i + 1.0f) / (segs + 1f);
                Vector3 pm = Vector3.Lerp(startPos, endPos, tMid);
                int muralSide = i % 2;
                if (muralSide == 0 && !leftWall) muralSide = 1;
                if (muralSide == 1 && !rightWall) muralSide = 0;
                if ((muralSide == 0 && leftWall) || (muralSide == 1 && rightWall))
                {
                    Vector3 inward = alongX
                        ? (muralSide == 0 ? Vector3.back : Vector3.forward)
                        : (muralSide == 0 ? Vector3.right : Vector3.left);
                    Vector3 muralPos = new Vector3(pm.x, muralY, pm.z) - inward * (halfW - 0.09f);
                    Material artMat = (i % 2 == 0) ? artMatA : artMatB;
                    BuildWallArtPanel("DuvarSanati_" + i, parent, muralPos, inward, artMat, m.trim);
                }
            }
        }
    }

    private static void BuildWallTorch(string name, Transform parent, Vector3 pos, Vector3 inwardDir, SharedMats m)
    {
        Color flameCol = m.theme == WorldTheme.Air || m.theme == WorldTheme.Water
            ? new Color(0.24f, 0.92f, 1.0f)
            : (m.theme == WorldTheme.Nature ? new Color(0.45f, 1.0f, 0.45f) : new Color(1.0f, 0.56f, 0.16f));

        Material flameMat = CreateEmissiveMat(flameCol, flameCol * 3.2f);
        GameObject root = new GameObject(name);
        root.transform.SetParent(parent, false);
        root.transform.position = pos;
        root.transform.rotation = Quaternion.LookRotation(inwardDir, Vector3.up);

        if (InstantiateBlenderProp("Assets/Models/Props/Prop_WallTorch.fbx", root.transform, "BlenderMesale",
            Vector3.zero, Vector3.zero, Vector3.one * 1.15f, null, m.trim) == null)
        {
            CreateDecorPart("Tutucu", root.transform, PrimitiveType.Cube, new Vector3(0f, -0.18f, -0.14f), new Vector3(28f, 0f, 0f), new Vector3(0.14f, 0.52f, 0.14f), m.gunBody);
            CreateDecorPart("Canak", root.transform, PrimitiveType.Cylinder, new Vector3(0f, 0.06f, 0.02f), Vector3.zero, new Vector3(0.30f, 0.08f, 0.30f), m.trim);
            CreateDecorPart("Alev", root.transform, PrimitiveType.Sphere, new Vector3(0f, 0.24f, 0.02f), Vector3.zero, new Vector3(0.24f, 0.38f, 0.24f), flameMat);
        }

        GameObject lObj = new GameObject("TorchLight");
        lObj.transform.SetParent(root.transform, false);
        lObj.transform.localPosition = new Vector3(0f, 0.32f, 0.38f);
        Light pt = lObj.AddComponent<Light>();
        pt.type = LightType.Point;
        pt.color = flameCol;
        pt.range = 12.5f;
        pt.intensity = 2.4f;
    }

    private static void BuildWallArtPanel(string name, Transform parent, Vector3 pos, Vector3 inwardNormal, Material artMat, Material frameMat)
    {
        GameObject root = new GameObject(name);
        root.transform.SetParent(parent, false);
        root.transform.position = pos;
        root.transform.rotation = Quaternion.LookRotation(inwardNormal, Vector3.up);

        // Blender 5.3 ile modellenmis 3D oymali altin tablo cercevesi!
        GameObject frameFbx = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Models/Statues/Ornate_ArtFrame.fbx");
        if (frameFbx != null)
        {
            GameObject fInst = (GameObject)PrefabUtility.InstantiatePrefab(frameFbx);
            fInst.name = "BlenderCerceve";
            fInst.transform.SetParent(root.transform, false);
            fInst.transform.localPosition = new Vector3(0f, 0f, -0.02f);
            fInst.transform.localRotation = Quaternion.identity;
            fInst.transform.localScale = Vector3.one;
        }
        else
        {
            CreateDecorPart("Cerceve", root.transform, PrimitiveType.Cube, new Vector3(0f, 0f, -0.02f), Vector3.zero, new Vector3(3.65f, 1.95f, 0.06f), frameMat);
        }

        GameObject quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
        quad.name = "TabloYuzey";
        quad.transform.SetParent(root.transform, false);
        quad.transform.localPosition = new Vector3(0f, 0f, 0.045f);
        quad.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
        quad.transform.localScale = new Vector3(3.52f, 1.82f, 1f);
        UnityEngine.Object.DestroyImmediate(quad.GetComponent<Collider>());
        Renderer r = quad.GetComponent<Renderer>();
        r.sharedMaterial = artMat;
        r.shadowCastingMode = ShadowCastingMode.Off;
    }

    // HER BOLUME OZGU 2 FARKLI TABLO / MURAL (Toplam 22 ozgun yuksek cozunurluklu tablo!)
    private static Material GetOrCreateLevelPaintingMaterial(int levelNum, int variant, WorldTheme theme)
    {
        if (!AssetDatabase.IsValidFolder("Assets/Materials")) AssetDatabase.CreateFolder("Assets", "Materials");
        string key = "Lvl" + levelNum + "_V" + variant;
        string texPath = "Assets/Materials/LevelPainting_" + key + ".png";
        string matPath = "Assets/Materials/LevelPainting_" + key + ".mat";

        if (!File.Exists(Path.GetFullPath(texPath)))
        {
            const int w = 384, h = 192;
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            Color[] pixels = new Color[w * h];

            // Her bolumun kendi atmosfer renk paleti!
            Color skyTop, skyBot, c1, c2, c3;
            switch (levelNum)
            {
                case 1:  skyTop = new Color(0.24f, 0.56f, 0.96f); skyBot = new Color(0.98f, 0.88f, 0.62f); c1 = new Color(1.00f, 0.86f, 0.30f); c2 = new Color(0.96f, 0.95f, 0.90f); c3 = new Color(0.32f, 0.78f, 1.00f); break; // Cennet Safagi
                case 2:  skyTop = new Color(0.45f, 0.16f, 0.28f); skyBot = new Color(0.98f, 0.48f, 0.18f); c1 = new Color(1.00f, 0.72f, 0.20f); c2 = new Color(0.22f, 0.11f, 0.14f); c3 = new Color(1.00f, 0.32f, 0.22f); break; // Gunbatimi Vadisi
                case 3:  skyTop = new Color(0.03f, 0.06f, 0.18f); skyBot = new Color(0.10f, 0.22f, 0.34f); c1 = new Color(0.92f, 0.96f, 1.00f); c2 = new Color(0.08f, 0.28f, 0.14f); c3 = new Color(0.35f, 1.00f, 0.48f); break; // Gece Ormani
                case 4:  skyTop = new Color(0.14f, 0.22f, 0.30f); skyBot = new Color(0.30f, 0.38f, 0.44f); c1 = new Color(0.68f, 0.38f, 0.22f); c2 = new Color(0.26f, 0.78f, 0.94f); c3 = new Color(1.00f, 0.78f, 0.28f); break; // Yagmurlu Kanyon
                case 5:  skyTop = new Color(0.18f, 0.56f, 0.98f); skyBot = new Color(0.76f, 0.92f, 1.00f); c1 = new Color(1.00f, 1.00f, 1.00f); c2 = new Color(0.22f, 0.92f, 1.00f); c3 = new Color(1.00f, 0.85f, 0.34f); break; // Gokyuzu Tapinagi
                case 6:  skyTop = new Color(0.04f, 0.07f, 0.18f); skyBot = new Color(0.14f, 0.22f, 0.38f); c1 = new Color(0.45f, 0.92f, 1.00f); c2 = new Color(0.12f, 0.14f, 0.22f); c3 = new Color(0.85f, 0.95f, 1.00f); break; // Gece Firtinasi
                case 7:  skyTop = new Color(0.04f, 0.10f, 0.24f); skyBot = new Color(0.10f, 0.30f, 0.48f); c1 = new Color(1.00f, 0.84f, 0.36f); c2 = new Color(0.14f, 0.62f, 0.80f); c3 = new Color(0.95f, 0.95f, 0.92f); break; // Gece Limani
                case 8:  skyTop = new Color(0.02f, 0.08f, 0.14f); skyBot = new Color(0.06f, 0.24f, 0.32f); c1 = new Color(0.18f, 0.96f, 1.00f); c2 = new Color(1.00f, 0.20f, 0.24f); c3 = new Color(0.72f, 0.98f, 1.00f); break; // Kristal Magara
                case 9:  skyTop = new Color(0.14f, 0.03f, 0.03f); skyBot = new Color(0.46f, 0.12f, 0.04f); c1 = new Color(1.00f, 0.42f, 0.08f); c2 = new Color(1.00f, 0.84f, 0.20f); c3 = new Color(0.14f, 0.10f, 0.12f); break; // Lav Zindani
                case 10: skyTop = new Color(0.12f, 0.02f, 0.05f); skyBot = new Color(0.36f, 0.04f, 0.08f); c1 = new Color(1.00f, 0.14f, 0.12f); c2 = new Color(1.00f, 0.72f, 0.18f); c3 = new Color(0.08f, 0.05f, 0.07f); break; // Kizil Tutulma
                default: skyTop = new Color(0.10f, 0.14f, 0.22f); skyBot = new Color(0.18f, 0.26f, 0.36f); c1 = new Color(0.18f, 0.92f, 1.00f); c2 = new Color(1.00f, 0.82f, 0.22f); c3 = new Color(1.00f, 0.30f, 0.36f); break; // Poligon
            }

            for (int y = 0; y < h; y++)
            {
                float ny = y / (float)(h - 1);
                for (int x = 0; x < w; x++)
                {
                    float nx = x / (float)(w - 1);
                    float cx = (x - w * 0.5f) / (h * 0.5f); // -2..+2
                    float cy = (y - h * 0.5f) / (h * 0.5f); // -1..+1
                    Color col = Color.Lerp(skyBot, skyTop, ny);

                    if (variant == 0)
                    {
                        // VARYANT 0: BOLUME OZEL MANZARA TABLOSU (Gunes/Ay/Fener/Lav/Yildirim/Sehir/Kristal)
                        float sunX = (levelNum % 2 == 0) ? 0.45f : -0.45f;
                        float sunY = (levelNum == 2) ? -0.05f : 0.36f;
                        float dSun = Mathf.Sqrt((cx - sunX) * (cx - sunX) + (cy - sunY) * (cy - sunY));

                        if (dSun < 0.34f) col = c1;
                        else if (dSun < 0.50f) col = Color.Lerp(col, c1, (0.50f - dSun) * 2.5f);

                        // Bolum 10: Kanli Ay Tutulmasi (ic kara daire!)
                        if (levelNum == 10 && dSun < 0.26f) col = c3;

                        // Yildizlar / ates bocekleri / kivilcimlar
                        int starH = ((x * 374761393) ^ (y * 668265263)) & 511;
                        if (starH == 0 && ny > 0.45f) col = Color.white;

                        // Bolum 6: Mavi simsek cizgisi!
                        if (levelNum == 6)
                        {
                            float boltX = Mathf.Sin(ny * 14f) * 0.12f + (ny - 0.5f) * 0.35f;
                            if (Mathf.Abs(cx - boltX) < 0.045f) col = c1;
                        }

                        // Bolum 4: Yagmur cizgileri + selale!
                        if (levelNum == 4)
                        {
                            if (Mathf.Abs(cx) < 0.24f && ny < 0.65f) col = Color.Lerp(c2, Color.white, 0.3f * Mathf.Sin(y * 0.4f));
                            if (((x + y * 3) % 29) == 0 && (x % 7) == 0) col = Color.Lerp(col, Color.white, 0.35f);
                        }

                        // Bolum 7: Deniz feneri + isik huzmesi + dalgali deniz!
                        if (levelNum == 7)
                        {
                            if (Mathf.Abs(cx + 0.55f) < 0.14f && ny > 0.22f && ny < 0.78f) col = ((y / 14) % 2 == 0) ? c3 : c1;
                            if (cx > -0.45f && Mathf.Abs((cy - 0.45f) - (cx + 0.45f) * 0.16f) < 0.14f * (cx + 0.6f)) col = Color.Lerp(col, c1, 0.45f);
                        }

                        // Bolum 8: Parlayan kristal sutunlar!
                        if (levelNum == 8)
                        {
                            for (int k = -2; k <= 2; k++)
                            {
                                float kx = k * 0.62f;
                                float kh = 0.42f + Mathf.Abs(k % 2) * 0.25f;
                                if (Mathf.Abs(cx - kx) < 0.16f * (1f - ny * 0.55f) && ny < kh) col = c1;
                            }
                        }

                        // Alt siluet (daglar / cam ormani / dalgalar / lav akintisi / tapinak sutunlari)
                        float horizon = 0.28f + Mathf.Sin(nx * (5f + levelNum * 1.4f)) * 0.10f + Mathf.Cos(nx * 13f) * 0.04f;
                        if (levelNum == 1 || levelNum == 5)
                        {
                            // Mermer sutunlu tapinak / bulut adasi silueti
                            if (ny < 0.26f) col = c2;
                            if (ny < 0.58f && ny > 0.24f && (Mathf.Abs((nx * 6f) % 1f - 0.5f) < 0.14f)) col = Color.Lerp(c2, c1, 0.25f);
                        }
                        else if (levelNum == 3)
                        {
                            // Sık cam agaclari silueti
                            float pine = 0.24f + Mathf.Abs(((nx * 12f) % 1f) - 0.5f) * -0.45f + 0.25f;
                            if (ny < pine) col = c2;
                        }
                        else if (levelNum == 7)
                        {
                            // Dalga cizgileri
                            if (ny < 0.30f + Mathf.Sin(nx * 24f) * 0.03f) col = Color.Lerp(c2, skyTop, 0.35f);
                        }
                        else if (levelNum == 9 || levelNum == 10)
                        {
                            // Akan lav nehri & obsidyen kayalar
                            if (ny < horizon) col = c3;
                            if (Mathf.Abs(cx - Mathf.Sin(ny * 7f) * 0.2f) < 0.18f && ny < 0.48f) col = Color.Lerp(c1, c2, ny * 1.4f);
                        }
                        else if (ny < horizon)
                        {
                            col = Color.Lerp(c2, skyTop, 0.2f);
                        }
                    }
                    else
                    {
                        // VARYANT 1: BOLUME OZEL GRAFiTi / ARMA / BOSS UYARI PANOSU!
                        col = Color.Lerp(skyTop, new Color(0.06f, 0.07f, 0.10f), 0.55f);
                        float d = Mathf.Sqrt(cx * cx + cy * cy);
                        float ang = Mathf.Atan2(cy, cx);

                        // Ust/alt tematik dekoratif bant
                        if (ny < 0.10f || ny > 0.90f)
                        {
                            col = (((x + y) / 14) % 2 == 0) ? c1 : new Color(0.08f, 0.08f, 0.10f);
                        }
                        else if (levelNum == 8 || levelNum == 9 || levelNum == 10)
                        {
                            // SON 3 BOSS BOLUMU: Kizil Boss Uyari & Amblem Grafitisi!
                            if (d < 0.68f && d > 0.56f) col = c1;
                            if (Mathf.Abs(Mathf.Abs(cx) - Mathf.Abs(cy)) < 0.08f && d < 0.72f) col = c2; // Capraz kilic/nisan
                            if (d < 0.42f && cy > -0.14f) col = c1;
                            // Kizgin parlayan gozler
                            if (Mathf.Sqrt((cx + 0.16f) * (cx + 0.16f) + (cy - 0.08f) * (cy - 0.08f)) < 0.09f) col = Color.white;
                            if (Mathf.Sqrt((cx - 0.16f) * (cx - 0.16f) + (cy - 0.08f) * (cy - 0.08f)) < 0.09f) col = Color.white;
                            // Boynuzlar (Bolum 10) veya Katana cizgisi (Bolum 9)
                            if (levelNum == 10 && Mathf.Abs(cx) > 0.25f && Mathf.Abs(cx) < 0.55f && cy > 0.22f && cy < 0.72f && Mathf.Abs(Mathf.Abs(cx) - (0.28f + (cy - 0.22f) * 0.45f)) < 0.08f) col = c2;
                        }
                        else
                        {
                            // Bolume ozgu parlak sokak grafitisi + geometrik kanat / yildiz / capa armasi!
                            float wave = Mathf.Sin(ang * (6 + levelNum % 5));
                            if (wave > 0.45f && d > 0.35f && d < 0.78f) col = Color.Lerp(col, c3, 0.78f);
                            // Capraz sprey grafiti darbeleri
                            if (Mathf.Abs(cx + cy * 0.8f) < 0.14f && Mathf.Abs(cy) < 0.74f) col = c1;
                            if (Mathf.Abs(cx - cy * 0.8f) < 0.10f && Mathf.Abs(cy) < 0.70f) col = c2;
                            // Merkez kalkan / elmas
                            if (Mathf.Abs(cx) * 0.8f + Mathf.Abs(cy) < 0.44f) col = c1;
                            if (Mathf.Abs(cx) * 0.8f + Mathf.Abs(cy) < 0.26f) col = c2;
                        }
                    }

                    // Ince ic paspartu kenarligi
                    if (x < 6 || x >= w - 6 || y < 6 || y >= h - 6) col = Color.Lerp(col, c1, 0.65f);
                    pixels[y * w + x] = col;
                }
            }
            tex.SetPixels(pixels);
            tex.Apply();
            File.WriteAllBytes(Path.GetFullPath(texPath), tex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(texPath, ImportAssetOptions.ForceUpdate);
        }

        Texture2D loadedTex = AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
        if (mat == null)
        {
            mat = new Material(GetDefaultPrimitiveMaterial());
            AssetDatabase.CreateAsset(mat, matPath);
        }
        if (loadedTex != null)
        {
            if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", loadedTex);
            mat.mainTexture = loadedTex;
        }
        ApplyColor(mat, Color.white);
        EditorUtility.SetDirty(mat);
        return mat;
    }

    private static void BuildThemeStatue(string name, Transform parent, Vector3 floorPos, Vector3 facingDir, SharedMats m)
    {
        GameObject root = new GameObject(name);
        root.transform.SetParent(parent, false);
        root.transform.position = floorPos;
        Vector3 dir = facingDir.sqrMagnitude > 0.01f ? facingDir.normalized : Vector3.forward;
        root.transform.rotation = Quaternion.LookRotation(dir, Vector3.up);

        // Blender 5.3 ile ozel tasarlanmis 3D Heykel FBX modelini yukle!
        string fbxPath = m.theme == WorldTheme.Heaven ? "Assets/Models/Statues/Statue_Heaven_Angel.fbx"
                       : m.theme == WorldTheme.Nature ? "Assets/Models/Statues/Statue_Nature_Guardian.fbx"
                       : m.theme == WorldTheme.Air    ? "Assets/Models/Statues/Statue_Air_Valkyrie.fbx"
                       : m.theme == WorldTheme.Water  ? "Assets/Models/Statues/Statue_Water_Poseidon.fbx"
                       : "Assets/Models/Statues/Statue_Hell_Demon.fbx";

        GameObject statueFbx = AssetDatabase.LoadAssetAtPath<GameObject>(fbxPath);
        if (statueFbx != null)
        {
            GameObject inst = (GameObject)PrefabUtility.InstantiatePrefab(statueFbx);
            inst.name = "BlenderHeykel_" + m.theme;
            inst.transform.SetParent(root.transform, false);
            inst.transform.localPosition = Vector3.zero;
            inst.transform.localRotation = Quaternion.identity;
            inst.transform.localScale = Vector3.one * 1.15f;

            // Saglam collider: heykelin icine asla girilemez!
            BoxCollider bc = root.AddComponent<BoxCollider>();
            bc.center = new Vector3(0f, 2.0f, 0f);
            bc.size = new Vector3(1.85f, 4.0f, 1.85f);
            return;
        }

        // Fallback (FBX bulunamazsa)
        CreateBox("KaideAlt", root.transform, root.transform.TransformPoint(new Vector3(0f, 0.55f, 0f)), new Vector3(1.65f, 1.1f, 1.65f), m.marble);
        CreateDecorPart("KaideSerit", root.transform, PrimitiveType.Cube, new Vector3(0f, 1.12f, 0f), Vector3.zero, new Vector3(1.78f, 0.14f, 1.78f), m.trim);

        Color glowCol = m.theme == WorldTheme.Heaven ? new Color(1f, 0.85f, 0.30f)
                      : m.theme == WorldTheme.Nature ? new Color(0.32f, 1.0f, 0.48f)
                      : m.theme == WorldTheme.Air ? new Color(0.24f, 0.92f, 1.0f)
                      : m.theme == WorldTheme.Water ? new Color(0.18f, 0.88f, 1.0f)
                      : new Color(1.0f, 0.32f, 0.08f);
        Material glowMat = CreateEmissiveMat(glowCol, glowCol * 2.8f);

        switch (m.theme)
        {
            case WorldTheme.Heaven:
                CreateDecorPart("Govde", root.transform, PrimitiveType.Cylinder, new Vector3(0f, 2.05f, 0f), Vector3.zero, new Vector3(0.58f, 0.92f, 0.50f), m.marble);
                CreateDecorPart("Kafa", root.transform, PrimitiveType.Sphere, new Vector3(0f, 3.15f, 0f), Vector3.zero, new Vector3(0.46f, 0.48f, 0.46f), m.trim);
                CreateDecorPart("Hale", root.transform, PrimitiveType.Cylinder, new Vector3(0f, 3.55f, 0f), Vector3.zero, new Vector3(0.68f, 0.04f, 0.68f), glowMat);
                break;

            case WorldTheme.Nature:
                CreateDecorPart("TotemDirek", root.transform, PrimitiveType.Cylinder, new Vector3(0f, 2.35f, 0f), Vector3.zero, new Vector3(0.62f, 1.25f, 0.62f), m.wood);
                CreateDecorPart("TotemKanat", root.transform, PrimitiveType.Cube, new Vector3(0f, 2.65f, 0f), Vector3.zero, new Vector3(2.15f, 0.30f, 0.24f), m.trim);
                break;

            case WorldTheme.Air:
                // Parlayan Kristal Dikilitas (Obelisk)
                CreateDecorPart("KristalGovde", root.transform, PrimitiveType.Cube, new Vector3(0f, 2.45f, 0f), new Vector3(0f, 45f, 0f), new Vector3(0.62f, 2.25f, 0.62f), glowMat);
                CreateDecorPart("Halka1", root.transform, PrimitiveType.Cylinder, new Vector3(0f, 2.15f, 0f), new Vector3(22f, 0f, 18f), new Vector3(1.35f, 0.06f, 1.35f), m.trim);
                CreateDecorPart("Halka2", root.transform, PrimitiveType.Cylinder, new Vector3(0f, 2.75f, 0f), new Vector3(-22f, 0f, -18f), new Vector3(1.15f, 0.06f, 1.15f), m.trim);
                break;

            case WorldTheme.Water:
                // Deniz Muhafizi ve Uc Disli Mizrak Aniti
                CreateDecorPart("AnitGovde", root.transform, PrimitiveType.Cylinder, new Vector3(0f, 2.10f, 0f), Vector3.zero, new Vector3(0.56f, 1.0f, 0.56f), m.marble);
                CreateDecorPart("MizrakSap", root.transform, PrimitiveType.Cylinder, new Vector3(0f, 2.55f, 0.25f), Vector3.zero, new Vector3(0.10f, 1.45f, 0.10f), m.trim);
                CreateDecorPart("MizrakUst", root.transform, PrimitiveType.Cube, new Vector3(0f, 3.72f, 0.25f), Vector3.zero, new Vector3(0.75f, 0.12f, 0.12f), glowMat);
                CreateDecorPart("Dis1", root.transform, PrimitiveType.Cube, new Vector3(-0.32f, 3.98f, 0.25f), Vector3.zero, new Vector3(0.10f, 0.48f, 0.10f), glowMat);
                CreateDecorPart("Dis2", root.transform, PrimitiveType.Cube, new Vector3(0f, 4.06f, 0.25f), Vector3.zero, new Vector3(0.12f, 0.64f, 0.12f), glowMat);
                CreateDecorPart("Dis3", root.transform, PrimitiveType.Cube, new Vector3( 0.32f, 3.98f, 0.25f), Vector3.zero, new Vector3(0.10f, 0.48f, 0.10f), glowMat);
                break;

            case WorldTheme.Hell:
                // Boynuzlu Obsidyen Zebani Mesalesi Heykeli
                CreateDecorPart("ZebaniGovde", root.transform, PrimitiveType.Cube, new Vector3(0f, 2.05f, 0f), Vector3.zero, new Vector3(0.78f, 1.85f, 0.68f), m.wall);
                CreateDecorPart("BoynuzSol", root.transform, PrimitiveType.Cube, new Vector3(-0.42f, 3.25f, 0f), new Vector3(0f, 0f, 28f), new Vector3(0.16f, 0.85f, 0.16f), m.trim);
                CreateDecorPart("BoynuzSag", root.transform, PrimitiveType.Cube, new Vector3( 0.42f, 3.25f, 0f), new Vector3(0f, 0f, -28f), new Vector3(0.16f, 0.85f, 0.16f), m.trim);
                CreateDecorPart("LavKuresi", root.transform, PrimitiveType.Sphere, new Vector3(0f, 3.35f, 0f), Vector3.zero, Vector3.one * 0.56f, glowMat);
                break;
        }
    }

    private static void BuildStealthCoverChain(string name, Transform parent, Vector3 startPos, Vector3 endPos, int count, SharedMats m)
    {
        Vector3 delta = endPos - startPos;
        float len = new Vector2(delta.x, delta.z).magnitude;
        bool alongX = Mathf.Abs(delta.x) >= Mathf.Abs(delta.z);

        // Uzun koridorlarda tek duvar kalmasin: her ~7.5m'de capraz ve kademeli gizlilik siperi!
        int finalCount = Mathf.Max(count, Mathf.Max(2, Mathf.RoundToInt(len / 7.5f)));
        for (int i = 0; i < finalCount; i++)
        {
            float t = finalCount > 1 ? i / (float)(finalCount - 1) : 0.5f;
            Vector3 p = Vector3.Lerp(startPos, endPos, t);

            // Sol -> Orta-Capraz -> Sag seklinde zikzak gizlilik hatti (arkasina ve caprazina saklanma!)
            int pattern = i % 3;
            float side = pattern == 0 ? -2.6f : (pattern == 1 ? 2.6f : 0f);
            float yawAngle = pattern == 2 ? ((i % 2 == 0) ? 20f : -20f) : ((pattern == 0) ? 10f : -10f);
            float h = (pattern == 2) ? 2.0f : 2.25f;

            Vector3 pos = alongX
                ? new Vector3(p.x, p.y + h * 0.5f, p.z + side)
                : new Vector3(p.x + side, p.y + h * 0.5f, p.z);
            Vector3 scale = alongX
                ? new Vector3(0.76f, h, 3.3f)
                : new Vector3(3.3f, h, 0.76f);

            GameObject wall = new GameObject(name + "_" + i);
            wall.transform.SetParent(parent, false);
            wall.transform.position = pos;
            wall.transform.rotation = Quaternion.Euler(0f, yawAngle, 0f);
            wall.isStatic = true;
            BoxCollider wCol = wall.AddComponent<BoxCollider>();
            wCol.size = scale;

            Vector3 barScale = alongX ? new Vector3(scale.z, scale.y, scale.x) : scale;
            Vector3 barEuler = alongX ? new Vector3(0f, 90f, 0f) : Vector3.zero;
            if (InstantiateBlenderProp("Assets/Models/Architecture/Arch_CoverBarricade.fbx", wall.transform, "BlenderBarikat",
                Vector3.zero, barEuler, barScale, m.cover, m.trim) == null)
            {
                CreateDecorPart("SiperGovde", wall.transform, PrimitiveType.Cube, Vector3.zero, Vector3.zero, scale, m.cover);
            }
        }
    }

    private static void BuildZipline(string name, Transform parent, Vector3 startFloorPos, Vector3 endFloorPos, SharedMats m)
    {
        Material cableMat = CreateEmissiveMat(new Color(0.22f, 0.92f, 1f), new Color(0.18f, 0.88f, 1f) * 2.6f);
        Material padMat = CreateEmissiveMat(new Color(0.20f, 1f, 0.72f), new Color(0.18f, 0.95f, 0.65f) * 2.4f);

        GameObject root = new GameObject(name);
        root.transform.SetParent(parent, false);

        Vector3 startAnchor = startFloorPos + Vector3.up * 3.8f;
        Vector3 endAnchor = endFloorPos + Vector3.up * 2.8f;
        Vector3 flatDir = endFloorPos - startFloorPos;
        flatDir.y = 0f;
        float towerYaw = flatDir.sqrMagnitude > 0.01f ? Quaternion.LookRotation(flatDir.normalized, Vector3.up).eulerAngles.y : 0f;

        if (InstantiateBlenderProp("Assets/Models/Props/Prop_ZiplineTower.fbx", root.transform, "BaslangicKule",
            startFloorPos, new Vector3(0f, towerYaw, 0f), Vector3.one) == null)
        {
            CreateDecorPart("BaslangicDirek", root.transform, PrimitiveType.Cylinder, startFloorPos + Vector3.up * 2.0f, Vector3.zero, new Vector3(0.32f, 2.0f, 0.32f), m.gunBody);
        }
        if (InstantiateBlenderProp("Assets/Models/Props/Prop_ZiplineTower.fbx", root.transform, "BitisKule",
            endFloorPos, new Vector3(0f, towerYaw + 180f, 0f), new Vector3(1f, 2.8f / 3.8f, 1f)) == null)
        {
            CreateDecorPart("BitisDirek", root.transform, PrimitiveType.Cylinder, endFloorPos + Vector3.up * 1.5f, Vector3.zero, new Vector3(0.32f, 1.5f, 0.32f), m.gunBody);
        }
        if (InstantiateBlenderProp("Assets/Models/Architecture/Arch_StartPad.fbx", root.transform, "ZiplineBinisPad",
            startFloorPos + Vector3.up * 0.02f, Vector3.zero, Vector3.one * 0.88f) == null)
        {
            CreateDecorPart("ZiplineBinisPad", root.transform, PrimitiveType.Cylinder, startFloorPos + Vector3.up * 0.06f, Vector3.zero, new Vector3(2.4f, 0.06f, 2.4f), padMat);
        }

        Vector3 diff = endAnchor - startAnchor;
        float len = diff.magnitude;
        GameObject wire = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        wire.name = "ZiplineKablo";
        wire.transform.SetParent(root.transform, false);
        wire.transform.position = (startAnchor + endAnchor) * 0.5f;
        wire.transform.rotation = Quaternion.FromToRotation(Vector3.up, diff.normalized);
        wire.transform.localScale = new Vector3(0.10f, len * 0.5f, 0.10f);
        UnityEngine.Object.DestroyImmediate(wire.GetComponent<Collider>());
        wire.GetComponent<Renderer>().sharedMaterial = cableMat;

        if (InstantiateBlenderProp("Assets/Models/Props/Prop_ZiplineTrolley.fbx", root.transform, "ZiplineHandle",
            startAnchor, new Vector3(0f, towerYaw, 0f), Vector3.one) == null)
        {
            CreateDecorPart("ZiplineHandle", root.transform, PrimitiveType.Cube, startAnchor, Vector3.zero, new Vector3(0.75f, 0.18f, 0.28f), m.trim);
        }

        Zipline zip = root.AddComponent<Zipline>();
        zip.startPointWorld = startAnchor;
        zip.endPointWorld = endAnchor;
        zip.zipSpeed = 20f;
    }

    // Ziplamali Alcak Lazer (floorY + 0.46m -> Space ile ustunden %100 zıplanır!)
    private static void BuildJumpLaser(string name, Transform parent, Vector3 floorCenterPos, float span, bool alongX, bool blinking, float sweepDist, SharedMats m)
    {
        BuildLaserTrapInternal(name, parent, floorCenterPos + Vector3.up * 0.46f, span, alongX, blinking, sweepDist, m, false);
    }

    // Egilmeli Yuksek Lazer (TEK temiz lazer, floorY + 1.56m -> Ctrl ile derin egilerek %100 rahatca gecilir!)
    private static void BuildCrouchLaser(string name, Transform parent, Vector3 floorCenterPos, float span, bool alongX, SharedMats m)
    {
        BuildLaserTrapInternal(name, parent, floorCenterPos + Vector3.up * 1.56f, span, alongX, false, 0f, m, true);
    }

    private static void BuildLaserTrapInternal(string name, Transform parent, Vector3 centerPos, float span, bool alongX, bool blinking, float sweepDist, SharedMats m, bool isCrouchLaser)
    {
        Material laserOuter = CreateEmissiveMat(new Color(1f, 0.08f, 0.12f), new Color(1f, 0.06f, 0.10f) * 4.2f, 0.9f);
        Material laserCore = CreateEmissiveMat(new Color(1f, 0.88f, 0.88f), new Color(1f, 0.72f, 0.72f) * 5.0f, 0.95f);
        Material ledMat = isCrouchLaser
            ? CreateEmissiveMat(new Color(0.18f, 0.92f, 1f), new Color(0.14f, 0.88f, 1f) * 3.0f)
            : CreateEmissiveMat(new Color(1f, 0.72f, 0.14f), new Color(1f, 0.65f, 0.10f) * 3.0f);

        GameObject root = new GameObject(name);
        root.transform.SetParent(parent, false);
        root.transform.position = centerPos;

        // Tek, parlak, modern cift-katmanli lazer isini (ic beyaz-sicak cekirdek + dis kirmizi enerji huzmesi!)
        GameObject beam = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        beam.name = "HazardMesh";
        beam.transform.SetParent(root.transform, false);
        beam.transform.localPosition = Vector3.zero;
        beam.transform.localRotation = alongX ? Quaternion.Euler(0f, 0f, 90f) : Quaternion.Euler(90f, 0f, 0f);
        beam.transform.localScale = new Vector3(0.095f, span * 0.5f, 0.095f);
        Renderer br = beam.GetComponent<Renderer>();
        br.sharedMaterial = laserOuter;
        br.shadowCastingMode = ShadowCastingMode.Off;
        Collider bc = beam.GetComponent<Collider>();
        if (bc != null) bc.isTrigger = true;

        GameObject core = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        core.name = "LazerCekirdek";
        core.transform.SetParent(beam.transform, false);
        core.transform.localPosition = Vector3.zero;
        core.transform.localRotation = Quaternion.identity;
        core.transform.localScale = new Vector3(0.42f, 1.0f, 0.42f);
        UnityEngine.Object.DestroyImmediate(core.GetComponent<Collider>());
        Renderer cr = core.GetComponent<Renderer>();
        cr.sharedMaterial = laserCore;
        cr.shadowCastingMode = ShadowCastingMode.Off;

        // Blender 5.3 zirhli bilim-kurgu lazer emitor taretleri!
        Vector3 halfVec = alongX ? new Vector3(span * 0.5f, 0f, 0f) : new Vector3(0f, 0f, span * 0.5f);
        Vector3 ledRot = alongX ? new Vector3(0f, 0f, 90f) : new Vector3(90f, 0f, 0f);
        for (int s = -1; s <= 1; s += 2)
        {
            Vector3 ep = halfVec * s;
            Vector3 aimInward = -halfVec.normalized * s;
            Vector3 turretEuler = Quaternion.LookRotation(aimInward, Vector3.up).eulerAngles;
            if (InstantiateBlenderProp("Assets/Models/Props/Prop_LaserEmitter.fbx", root.transform, "BlenderEmitor_" + s,
                ep, turretEuler, Vector3.one * 1.15f) == null)
            {
                CreateDecorPart("EmitorGovde_" + s, root.transform, PrimitiveType.Cube, ep, Vector3.zero, new Vector3(0.32f, 0.34f, 0.32f), m.gunBody);
                CreateDecorPart("EmitorLED_" + s, root.transform, PrimitiveType.Cylinder, ep + aimInward * 0.16f, ledRot, new Vector3(0.24f, 0.05f, 0.24f), ledMat);
            }
        }

        TrapHazard th = root.AddComponent<TrapHazard>();
        th.trapType = blinking ? TrapType.BlinkingLaser : (sweepDist > 0.05f ? TrapType.SweepingLaser : TrapType.StaticLaser);
        th.damage = 25;
        th.beamLength = span;
        th.beamAlongX = alongX;
        th.cycleSpeed = blinking ? 1.5f : 1.9f;
        th.sweepDistance = sweepDist;
        th.sweepAxis = alongX ? Vector3.forward : Vector3.right;
    }

    private static void BuildSpinningBladeTrap(string name, Transform parent, Vector3 bladePos, float length, float spinSpeed, SharedMats m)
    {
        Material bladeMat = CreateEmissiveMat(new Color(1f, 0.36f, 0.08f), new Color(1f, 0.32f, 0.06f) * 3.0f);
        GameObject root = new GameObject(name);
        root.transform.SetParent(parent, false);
        root.transform.position = bladePos;

        if (InstantiateBlenderProp("Assets/Models/Props/Prop_SpinningHub.fbx", root.transform, "BlenderGobek",
            Vector3.zero, Vector3.zero, Vector3.one * 1.1f) == null)
        {
            CreateDecorPart("Gobek", root.transform, PrimitiveType.Cylinder, Vector3.zero, Vector3.zero, new Vector3(0.7f, 0.45f, 0.7f), m.gunBody);
        }

        GameObject bar = new GameObject("HazardMesh");
        bar.transform.SetParent(root.transform, false);
        bar.transform.localPosition = Vector3.zero;
        BoxCollider bc = bar.AddComponent<BoxCollider>();
        bc.isTrigger = true;
        bc.size = new Vector3(length, 0.24f, 0.28f);

        if (InstantiateBlenderProp("Assets/Models/Props/Prop_SpinningBlade.fbx", bar.transform, "BlenderPlazmaBicak",
            Vector3.zero, Vector3.zero, new Vector3(length, 1.35f, 1.35f), null, null, false) == null)
        {
            CreateDecorPart("BladeFallback", bar.transform, PrimitiveType.Cube, Vector3.zero, Vector3.zero, new Vector3(length, 0.24f, 0.28f), bladeMat);
        }

        TrapHazard th = root.AddComponent<TrapHazard>();
        th.trapType = TrapType.SpinningBlade;
        th.damage = 26;
        th.beamLength = length;
        th.spinSpeed = spinSpeed;
    }

    private static void BuildSpikeTrap(string name, Transform parent, Vector3 floorPos, float width, float depth, SharedMats m)
    {
        Material spikeMat = CreateEmissiveMat(new Color(0.88f, 0.22f, 0.16f), new Color(0.85f, 0.15f, 0.10f) * 2.0f);
        GameObject root = new GameObject(name);
        root.transform.SetParent(parent, false);
        root.transform.position = floorPos;

        if (InstantiateBlenderProp("Assets/Models/Props/Prop_SpikePlate.fbx", root.transform, "BlenderTuzakPlaka",
            Vector3.zero, Vector3.zero, new Vector3(width, 1.0f, depth)) == null)
        {
            CreateDecorPart("TuzakPlaka", root.transform, PrimitiveType.Cube, new Vector3(0f, 0.04f, 0f), Vector3.zero, new Vector3(width, 0.08f, depth), m.gunBody);
        }

        GameObject grp = new GameObject("HazardMesh");
        grp.transform.SetParent(root.transform, false);
        BoxCollider trig = grp.AddComponent<BoxCollider>();
        trig.isTrigger = true;
        trig.center = new Vector3(0f, 0.45f, 0f);
        trig.size = new Vector3(width * 0.9f, 0.9f, depth * 0.9f);

        int cols = Mathf.Max(2, Mathf.RoundToInt(width / 1.5f));
        int rows = Mathf.Max(2, Mathf.RoundToInt(depth / 1.5f));
        for (int ix = 0; ix < cols; ix++)
        {
            for (int iz = 0; iz < rows; iz++)
            {
                float px = Mathf.Lerp(-width * 0.4f, width * 0.4f, cols > 1 ? ix / (float)(cols - 1) : 0.5f);
                float pz = Mathf.Lerp(-depth * 0.4f, depth * 0.4f, rows > 1 ? iz / (float)(rows - 1) : 0.5f);
                if (InstantiateBlenderProp("Assets/Models/Props/Prop_SpikePyramid.fbx", grp.transform, "Diken_" + ix + "_" + iz,
                    new Vector3(px, 0.02f, pz), new Vector3(0f, 45f, 0f), Vector3.one * 1.15f) == null)
                {
                    CreateDecorPart("Diken", grp.transform, PrimitiveType.Cylinder, new Vector3(px, 0.42f, pz), Vector3.zero, new Vector3(0.22f, 0.42f, 0.22f), spikeMat);
                }
            }
        }

        TrapHazard th = root.AddComponent<TrapHazard>();
        th.trapType = TrapType.RisingSpikes;
        th.damage = 28;
        th.cycleSpeed = 1.65f;
    }

    private static void BuildCourtyardFountain(string name, Transform parent, Vector3 pos, SharedMats m)
    {
        GameObject f = new GameObject(name);
        f.transform.SetParent(parent, false);
        f.transform.position = pos;

        // Blender 5.3 cok katmanli sekizgen mermer sadirvan + tam saglam colliderlar!
        if (InstantiateBlenderProp("Assets/Models/Architecture/Arch_CourtyardFountain.fbx", f.transform, "BlenderSadirvan",
            Vector3.zero, Vector3.zero, Vector3.one, m.marble, m.trim) != null)
        {
            CapsuleCollider basinCol = f.AddComponent<CapsuleCollider>();
            basinCol.center = new Vector3(0f, 0.60f, 0f);
            basinCol.radius = 2.45f;
            basinCol.height = 1.25f;

            GameObject midColObj = new GameObject("Siper_SadirvanSutun");
            midColObj.transform.SetParent(f.transform, false);
            BoxCollider midCol = midColObj.AddComponent<BoxCollider>();
            midCol.center = new Vector3(0f, 1.80f, 0f);
            midCol.size = new Vector3(1.20f, 2.20f, 1.20f);
            return;
        }

        CreateSolidCylinder("Siper_Sadirvan", f.transform, new Vector3(0f, 0.62f, 0f), new Vector3(4.6f, 0.62f, 4.6f), m.marble);
        CreateDecorPart("SadirvanSuyu", f.transform, PrimitiveType.Cylinder, new Vector3(0f, 1.25f, 0f), Vector3.zero, new Vector3(4.1f, 0.03f, 4.1f), m.sea);
        CreateSolidCylinder("Siper_SadirvanSutun", f.transform, new Vector3(0f, 1.65f, 0f), new Vector3(0.95f, 1.2f, 0.95f), m.trim);
    }

    private static void CreateSolidCylinder(string name, Transform parent, Vector3 localPos, Vector3 scale, Material mat)
    {
        GameObject cyl = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        cyl.name = name;
        cyl.transform.SetParent(parent, false);
        cyl.transform.localPosition = localPos;
        cyl.transform.localScale = scale;
        cyl.isStatic = true;
        cyl.GetComponent<Renderer>().sharedMaterial = mat;
    }

    private static void CreateTree(string name, Transform parent, Vector3 localPos, float scale, Material woodMat, Material leafMat)
    {
        GameObject tree = new GameObject(name);
        tree.transform.SetParent(parent, false);
        tree.transform.localPosition = localPos;
        if (InstantiateBlenderProp("Assets/Models/Environment/Env_LushTree.fbx", tree.transform, "BlenderAgac",
            Vector3.zero, new Vector3(0f, (localPos.x + localPos.z) * 23f, 0f), Vector3.one * scale, leafMat, null) != null)
        {
            CapsuleCollider trunkCol = tree.AddComponent<CapsuleCollider>();
            trunkCol.center = new Vector3(0f, 1.25f * scale, 0f);
            trunkCol.radius = 0.34f * scale;
            trunkCol.height = 2.5f * scale;
            return;
        }
        CreateSolidCylinder("AgacGovde", tree.transform, new Vector3(0f, 1.1f * scale, 0f), new Vector3(0.45f * scale, 1.1f * scale, 0.45f * scale), woodMat);
        CreateDecorPart("Yaprak", tree.transform, PrimitiveType.Sphere, new Vector3(0f, 2.6f * scale, 0f), Vector3.zero, new Vector3(2.2f * scale, 2.0f * scale, 2.2f * scale), leafMat);
    }

    private static void CreateGardenBush(string name, Transform parent, Vector3 pos, float scale, Material bushMat)
    {
        GameObject bush = new GameObject(name);
        bush.transform.SetParent(parent, false);
        bush.transform.position = pos;
        if (InstantiateBlenderProp("Assets/Models/Environment/Env_GardenBush.fbx", bush.transform, "BlenderCali",
            Vector3.zero, new Vector3(0f, (pos.x - pos.z) * 31f, 0f), Vector3.one * scale, bushMat, null) != null)
        {
            SphereCollider sc = bush.AddComponent<SphereCollider>();
            sc.radius = 0.72f * scale;
            return;
        }
        GameObject core = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        core.name = "Cali_Ana";
        core.transform.SetParent(bush.transform, false);
        core.transform.localScale = new Vector3(1.6f, 1.35f, 1.35f) * scale;
        core.isStatic = true;
        core.GetComponent<Renderer>().sharedMaterial = bushMat;
    }

    private static void CreateHeavenArch(string name, Transform parent, Vector3 baseCenter, float width, float height, Material marbleMat, Material trimMat)
    {
        GameObject arch = new GameObject(name);
        arch.transform.SetParent(parent, false);
        arch.transform.position = baseCenter;
        if (InstantiateBlenderProp("Assets/Models/Architecture/Arch_HeavenArch.fbx", arch.transform, "BlenderKemer",
            Vector3.zero, Vector3.zero, new Vector3(width / 8.8f, height / 6.0f, 1.0f), marbleMat, trimMat) != null)
        {
            for (int s = -1; s <= 1; s += 2)
            {
                GameObject colObj = new GameObject("SutunCol_" + s);
                colObj.transform.SetParent(arch.transform, false);
                colObj.transform.localPosition = new Vector3(s * width * 0.5f, height * 0.5f, 0f);
                BoxCollider bc = colObj.AddComponent<BoxCollider>();
                bc.size = new Vector3(1.1f, height, 1.1f);
            }
            return;
        }
        CreateSolidCylinder("SolSutun", arch.transform, new Vector3(-width * 0.5f, height * 0.5f, 0f), new Vector3(0.55f, height * 0.5f, 0.55f), marbleMat);
        CreateSolidCylinder("SagSutun", arch.transform, new Vector3(width * 0.5f, height * 0.5f, 0f), new Vector3(0.55f, height * 0.5f, 0.55f), marbleMat);
        CreateDecorPart("UstKemer", arch.transform, PrimitiveType.Cube, new Vector3(0f, height + 0.2f, 0f), Vector3.zero, new Vector3(width + 0.9f, 0.45f, 0.7f), trimMat);
    }

    private static void CreateBlenderParkourBlock(string name, Transform parent, Vector3 pos, Vector3 scale, Material bodyMat, Material trimMat, bool isDoubleJump)
    {
        string fbxPath = isDoubleJump
            ? "Assets/Models/Architecture/Arch_ParkourBlock_DoubleJump.fbx"
            : "Assets/Models/Architecture/Arch_ParkourBlock_Normal.fbx";
        if (AssetDatabase.LoadAssetAtPath<GameObject>(fbxPath) != null)
        {
            GameObject root = new GameObject(name);
            root.transform.SetParent(parent, false);
            root.transform.position = pos;
            root.isStatic = true;
            BoxCollider bc = root.AddComponent<BoxCollider>();
            bc.size = scale;
            InstantiateBlenderProp(fbxPath, root.transform, "BlenderParkurBlok", Vector3.zero, Vector3.zero, scale, bodyMat, trimMat);
            return;
        }
        CreateTrimmedPlatform(name, parent, pos, scale, bodyMat, trimMat);
    }

    private static void CreateTrimmedPlatform(string name, Transform parent, Vector3 pos, Vector3 scale, Material bodyMat, Material trimMat)
    {
        CreateBox(name, parent, pos, scale, bodyMat);
        // Kenar seridi ust yuzeyden 4 cm asagida tutulur -> ust zeminle ASLA Z-fighting (pirpir) yapmaz!
        float trimH = Mathf.Min(0.14f, scale.y * 0.4f);
        GameObject trimObj = GameObject.CreatePrimitive(PrimitiveType.Cube);
        trimObj.name = name + "_Kenar";
        trimObj.transform.SetParent(parent, false);
        trimObj.transform.localPosition = new Vector3(pos.x, pos.y + scale.y * 0.5f - trimH * 0.5f - 0.04f, pos.z);
        trimObj.transform.localScale = new Vector3(scale.x + 0.08f, trimH, scale.z + 0.08f);
        trimObj.isStatic = false;
        UnityEngine.Object.DestroyImmediate(trimObj.GetComponent<Collider>());
        trimObj.GetComponent<Renderer>().sharedMaterial = trimMat;
        WorldTiledUV wt = trimObj.AddComponent<WorldTiledUV>();
        wt.metersPerTile = 2.4f;
    }

    private static void CreateBox(string name, Transform parent, Vector3 pos, Vector3 scale, Material mat)
    {
        GameObject box = GameObject.CreatePrimitive(PrimitiveType.Cube);
        box.name = name;
        box.transform.SetParent(parent, false);
        box.transform.position = pos;
        box.transform.localScale = scale;
        box.isStatic = false;
        box.GetComponent<Renderer>().sharedMaterial = mat;
        WorldTiledUV wt = box.AddComponent<WorldTiledUV>();
        wt.metersPerTile = 3.2f;
    }

    private static void CreateDecorPart(string name, Transform parent, PrimitiveType primitive, Vector3 localPos, Vector3 localEuler, Vector3 localScale, Material mat)
    {
        GameObject part = GameObject.CreatePrimitive(primitive);
        part.name = name;
        part.transform.SetParent(parent, false);
        part.transform.localPosition = localPos;
        part.transform.localRotation = Quaternion.Euler(localEuler);
        part.transform.localScale = localScale;
        part.isStatic = (primitive != PrimitiveType.Cube);
        Collider col = part.GetComponent<Collider>();
        if (col != null) UnityEngine.Object.DestroyImmediate(col);
        part.GetComponent<Renderer>().sharedMaterial = mat;
        if (primitive == PrimitiveType.Cube)
        {
            WorldTiledUV wt = part.AddComponent<WorldTiledUV>();
            wt.metersPerTile = 3.2f;
        }
    }

    private static GameObject InstantiateBlenderProp(
        string assetPath, Transform parent, string name,
        Vector3 localPos, Vector3 localEuler, Vector3 localScale,
        Material mainOverride = null, Material trimOverride = null, bool castShadows = true)
    {
        GameObject fbx = AssetDatabase.LoadAssetAtPath<GameObject>(assetPath);
        if (fbx == null) return null;

        GameObject inst = (GameObject)PrefabUtility.InstantiatePrefab(fbx);
        if (inst == null) return null;

        inst.name = name;
        inst.transform.SetParent(parent, false);
        inst.transform.localPosition = localPos;
        inst.transform.localRotation = Quaternion.Euler(localEuler);
        inst.transform.localScale = localScale;

        Collider[] cols = inst.GetComponentsInChildren<Collider>(true);
        for (int i = 0; i < cols.Length; i++) UnityEngine.Object.DestroyImmediate(cols[i]);

        Renderer[] rends = inst.GetComponentsInChildren<Renderer>(true);
        for (int i = 0; i < rends.Length; i++)
        {
            rends[i].shadowCastingMode = castShadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
            if (mainOverride != null || trimOverride != null)
            {
                Material[] mats = rends[i].sharedMaterials;
                bool changed = false;
                for (int mIdx = 0; mIdx < mats.Length; mIdx++)
                {
                    if (mats[mIdx] == null) continue;
                    string mn = mats[mIdx].name;
                    if (mainOverride != null && mn.StartsWith("MainBody"))
                    {
                        mats[mIdx] = mainOverride;
                        changed = true;
                    }
                    else if (trimOverride != null && mn.StartsWith("TrimAccent"))
                    {
                        mats[mIdx] = trimOverride;
                        changed = true;
                    }
                }
                if (changed) rends[i].sharedMaterials = mats;
            }
        }
        return inst;
    }

    private static Transform BuildStartPoint(Vector3 spawnPos, Material startMat)
    {
        GameObject startObj = new GameObject("StartPoint");
        startObj.transform.position = spawnPos;
        if (InstantiateBlenderProp("Assets/Models/Architecture/Arch_StartPad.fbx", startObj.transform, "StartPad",
            new Vector3(0f, -1.03f, 0f), Vector3.zero, Vector3.one) == null)
        {
            CreateDecorPart("StartPad", startObj.transform, PrimitiveType.Cube, new Vector3(0f, -0.96f, 0f), Vector3.zero, new Vector3(2.6f, 0.08f, 2.6f), startMat);
        }
        return startObj.transform;
    }

    private static void BuildFinishGate(Vector3 pos, Material finishMat, DuelGameManager gm)
    {
        GameObject gate = new GameObject("FinishGate");
        gate.transform.position = pos;
        BoxCollider trigger = gate.AddComponent<BoxCollider>();
        trigger.isTrigger = true;
        trigger.center = new Vector3(0f, 1.5f, 0f);
        trigger.size = new Vector3(3.0f, 3.0f, 1.6f);
        FinishZone zone = gate.AddComponent<FinishZone>();
        zone.gameManager = gm;

        CreateDecorPart("FinishGlow", gate.transform, PrimitiveType.Cube, new Vector3(0f, 0.08f, 0f), Vector3.zero, new Vector3(2.8f, 0.10f, 1.4f), finishMat);
        if (InstantiateBlenderProp("Assets/Models/Architecture/Arch_FinishGate.fbx", gate.transform, "BlenderPortalKapi",
            Vector3.zero, Vector3.zero, Vector3.one) == null)
        {
            CreateDecorPart("SolDirek", gate.transform, PrimitiveType.Cube, new Vector3(-1.4f, 1.6f, 0f), Vector3.zero, new Vector3(0.24f, 3.2f, 0.24f), finishMat);
            CreateDecorPart("SagDirek", gate.transform, PrimitiveType.Cube, new Vector3(1.4f, 1.6f, 0f), Vector3.zero, new Vector3(0.24f, 3.2f, 0.24f), finishMat);
            CreateDecorPart("UstKiris", gate.transform, PrimitiveType.Cube, new Vector3(0f, 3.2f, 0f), Vector3.zero, new Vector3(3.05f, 0.26f, 0.26f), finishMat);
        }
    }

    private static SharedMats LoadMaterials(WorldTheme theme)
    {
        Material baseTemplate = GetDefaultPrimitiveMaterial();
        string pfx = theme == WorldTheme.Heaven ? "" : (theme + "_");

        Color marbleCol = new Color(0.95f, 0.94f, 0.90f), floorCol = new Color(0.91f, 0.89f, 0.84f), trimCol = new Color(0.92f, 0.76f, 0.32f);
        Color cloudCol = new Color(0.98f, 0.99f, 1f), seaCol = new Color(0.84f, 0.91f, 0.98f), coverCol = new Color(0.87f, 0.84f, 0.77f);
        Color wallCol = new Color(0.82f, 0.80f, 0.74f), bushCol = new Color(0.23f, 0.60f, 0.33f), grassCol = new Color(0.35f, 0.70f, 0.41f);

        switch (theme)
        {
            case WorldTheme.Nature:
                marbleCol = new Color(0.68f, 0.72f, 0.62f); floorCol = new Color(0.42f, 0.58f, 0.34f); trimCol = new Color(0.56f, 0.38f, 0.20f);
                seaCol = new Color(0.22f, 0.42f, 0.24f); coverCol = new Color(0.55f, 0.44f, 0.30f); wallCol = new Color(0.46f, 0.50f, 0.40f);
                bushCol = new Color(0.14f, 0.48f, 0.22f); grassCol = new Color(0.26f, 0.64f, 0.28f); break;
            case WorldTheme.Air:
                marbleCol = new Color(0.76f, 0.84f, 0.92f); floorCol = new Color(0.66f, 0.77f, 0.88f); trimCol = new Color(0.28f, 0.68f, 0.94f);
                seaCol = new Color(0.58f, 0.76f, 0.92f); coverCol = new Color(0.64f, 0.74f, 0.84f); wallCol = new Color(0.56f, 0.68f, 0.80f);
                bushCol = new Color(0.32f, 0.68f, 0.74f); grassCol = new Color(0.50f, 0.78f, 0.88f); break;
            case WorldTheme.Water:
                marbleCol = new Color(0.82f, 0.93f, 0.96f); floorCol = new Color(0.26f, 0.66f, 0.80f); trimCol = new Color(0.16f, 0.84f, 0.92f);
                seaCol = new Color(0.08f, 0.44f, 0.68f); coverCol = new Color(0.62f, 0.82f, 0.88f); wallCol = new Color(0.24f, 0.56f, 0.70f);
                bushCol = new Color(0.14f, 0.64f, 0.58f); grassCol = new Color(0.18f, 0.72f, 0.74f); break;
            case WorldTheme.Hell:
                marbleCol = new Color(0.22f, 0.16f, 0.18f); floorCol = new Color(0.16f, 0.12f, 0.14f); trimCol = new Color(0.96f, 0.34f, 0.10f);
                cloudCol = new Color(0.32f, 0.18f, 0.18f); seaCol = new Color(0.92f, 0.24f, 0.05f); coverCol = new Color(0.30f, 0.18f, 0.18f);
                wallCol = new Color(0.18f, 0.13f, 0.15f); bushCol = new Color(0.65f, 0.18f, 0.08f); grassCol = new Color(0.45f, 0.14f, 0.08f); break;
        }

        Shader spr = Shader.Find("Sprites/Default");
        if (spr == null) spr = baseTemplate.shader;
        Material holoT = new Material(spr);
        Material holoBeamMat = CreateOrUpdateMaterial("Assets/Materials/DuelHoloBeam.mat", holoT, new Color(0.12f, 0.72f, 1.0f, 0.24f));
        Material holoCyanMat = CreateOrUpdateMaterial("Assets/Materials/DuelHoloCyan.mat", holoT, new Color(0.20f, 0.88f, 1.0f, 0.82f));
        UnityEngine.Object.DestroyImmediate(holoT);

        SharedMats mats = new SharedMats
        {
            theme = theme,
            marble = CreateOrUpdateMaterial("Assets/Materials/" + pfx + "DuelHeavenMarble.mat", baseTemplate, marbleCol),
            floor = CreateOrUpdateMaterial("Assets/Materials/" + pfx + "DuelHeavenFloor.mat", baseTemplate, floorCol),
            trim = CreateOrUpdateMaterial("Assets/Materials/" + pfx + "DuelHeavenGold.mat", baseTemplate, trimCol),
            cloud = CreateOrUpdateMaterial("Assets/Materials/" + pfx + "DuelHeavenCloud.mat", baseTemplate, cloudCol),
            sea = CreateOrUpdateMaterial("Assets/Materials/" + pfx + "DuelHeavenCloudSea.mat", baseTemplate, seaCol),
            cover = CreateOrUpdateMaterial("Assets/Materials/" + pfx + "DuelCoverBox.mat", baseTemplate, coverCol),
            wall = CreateOrUpdateMaterial("Assets/Materials/" + pfx + "DuelWall.mat", baseTemplate, wallCol),
            bush = CreateOrUpdateMaterial("Assets/Materials/" + pfx + "DuelHeavenBush.mat", baseTemplate, bushCol),
            grass = CreateOrUpdateMaterial("Assets/Materials/" + pfx + "DuelHeavenGrass.mat", baseTemplate, grassCol),
            wood = CreateOrUpdateMaterial("Assets/Materials/DuelWood.mat", baseTemplate, new Color(0.54f, 0.35f, 0.17f)),
            silver = CreateOrUpdateMaterial("Assets/Materials/DuelSilver.mat", baseTemplate, new Color(0.84f, 0.88f, 0.94f)),
            holoBeam = holoBeamMat,
            holoCyan = holoCyanMat,
            gunBody = CreateOrUpdateMaterial("Assets/Materials/DuelGunBody.mat", baseTemplate, new Color(0.16f, 0.17f, 0.2f)),
            gunBarrel = CreateOrUpdateMaterial("Assets/Materials/DuelGunBarrel.mat", baseTemplate, new Color(0.08f, 0.09f, 0.11f)),
            gunAccent = CreateOrUpdateMaterial("Assets/Materials/DuelGunAccent.mat", baseTemplate, new Color(0.15f, 0.85f, 1f)),
            start = CreateOrUpdateMaterial("Assets/Materials/DuelStartPad.mat", baseTemplate, new Color(0.25f, 0.75f, 1f)),
            finish = CreateOrUpdateMaterial("Assets/Materials/DuelFinishGate.mat", baseTemplate, new Color(0.98f, 0.82f, 0.28f))
        };

        // Blender 5.3 ile uretilmis 512x512 kusursuz PBR Albedo + Normal Map dokularini tum tema materyallerine bagla!
        string themeKey = theme == WorldTheme.Heaven ? "Heaven"
                        : theme == WorldTheme.Nature ? "Nature"
                        : theme == WorldTheme.Air ? "Air"
                        : theme == WorldTheme.Water ? "Water" : "Hell";
        string trimTexKey = theme == WorldTheme.Nature ? "Shared_Wood" : (themeKey + "_Trim");
        string seaTexKey = theme == WorldTheme.Hell ? "Sea_Lava" : "Sea_Water";

        BindPbrTextures(mats.floor,  themeKey + "_Floor", theme == WorldTheme.Water ? 0.14f : 0.06f, theme == WorldTheme.Water ? 0.56f : 0.30f, 1.30f, theme == WorldTheme.Heaven ? new Color(0.92f, 0.89f, 0.84f) : Color.white);
        BindPbrTextures(mats.marble, themeKey + "_Floor", 0.08f, 0.40f, 1.15f, theme == WorldTheme.Heaven ? new Color(0.95f, 0.92f, 0.86f) : Color.Lerp(Color.white, marbleCol, 0.25f));
        BindPbrTextures(mats.wall,   themeKey + "_Wall",  0.06f, 0.24f, 1.35f, theme == WorldTheme.Heaven ? new Color(0.88f, 0.84f, 0.78f) : Color.white);
        BindPbrTextures(mats.trim,   trimTexKey,          theme == WorldTheme.Nature ? 0.08f : 0.72f, theme == WorldTheme.Nature ? 0.35f : 0.74f, 1.0f, Color.white);
        BindPbrTextures(mats.cover,  "Shared_Cover",      0.24f, 0.42f, 1.10f, Color.Lerp(Color.white, coverCol, 0.45f));
        BindPbrTextures(mats.wood,   "Shared_Wood",       0.04f, 0.32f, 1.15f, Color.white);
        BindPbrTextures(mats.sea,    seaTexKey,           0.18f, theme == WorldTheme.Hell ? 0.42f : 0.78f, 1.10f, Color.Lerp(Color.white, seaCol, 0.28f), 26f);

        return mats;
    }

    private static void BindPbrTextures(Material mat, string texPrefix, float metallic, float smoothness, float bumpScale, Color tint, float uvTile = 1f)
    {
        if (mat == null) return;
        string albedoPath = "Assets/Textures/World/" + texPrefix + "_Albedo.png";
        string normalPath = "Assets/Textures/World/" + texPrefix + "_Normal.png";

        Texture2D albedo = AssetDatabase.LoadAssetAtPath<Texture2D>(albedoPath);
        if (albedo != null)
        {
            if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", albedo);
            mat.mainTexture = albedo;
            ApplyColor(mat, tint);
            if (uvTile > 1.01f)
            {
                Vector2 scale = new Vector2(uvTile, uvTile);
                if (mat.HasProperty("_BaseMap")) mat.SetTextureScale("_BaseMap", scale);
                mat.mainTextureScale = scale;
            }
        }

        TextureImporter normalImp = AssetImporter.GetAtPath(normalPath) as TextureImporter;
        if (normalImp != null && normalImp.textureType != TextureImporterType.NormalMap)
        {
            normalImp.textureType = TextureImporterType.NormalMap;
            normalImp.SaveAndReimport();
        }
        Texture2D normal = AssetDatabase.LoadAssetAtPath<Texture2D>(normalPath);
        if (normal != null && mat.HasProperty("_BumpMap"))
        {
            mat.SetTexture("_BumpMap", normal);
            mat.EnableKeyword("_NORMALMAP");
            if (mat.HasProperty("_BumpScale")) mat.SetFloat("_BumpScale", bumpScale);
        }

        if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", metallic);
        if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
        EditorUtility.SetDirty(mat);
    }

    private static Material GetDefaultPrimitiveMaterial()
    {
        GameObject temp = GameObject.CreatePrimitive(PrimitiveType.Cube);
        Material shared = temp.GetComponent<Renderer>().sharedMaterial;
        UnityEngine.Object.DestroyImmediate(temp);
        return shared;
    }

    private static Material CreateOrUpdateMaterial(string assetPath, Material template, Color color)
    {
        if (!AssetDatabase.IsValidFolder("Assets/Materials")) AssetDatabase.CreateFolder("Assets", "Materials");
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(assetPath);
        if (mat == null)
        {
            mat = new Material(template);
            ApplyColor(mat, color);
            AssetDatabase.CreateAsset(mat, assetPath);
        }
        else
        {
            ApplyColor(mat, color);
            EditorUtility.SetDirty(mat);
        }
        return mat;
    }

    private static void ApplyColor(Material mat, Color color)
    {
        if (mat == null) return;
        mat.color = color;
        if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
        if (mat.HasProperty("_Color")) mat.SetColor("_Color", color);
    }
}

[InitializeOnLoad]
public static class OyunDenemeAutoOpenScene
{
    static OyunDenemeAutoOpenScene()
    {
        if (Application.isBatchMode) return;
        EditorApplication.delayCall += () =>
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            Scene active = SceneManager.GetActiveScene();
            if (string.IsNullOrEmpty(active.path) && !active.isDirty &&
                AssetDatabase.LoadAssetAtPath<SceneAsset>(DuelSceneSetup.Scene1Path) != null)
            {
                EditorSceneManager.OpenScene(DuelSceneSetup.Scene1Path);
            }
        };
    }
}
#endif
