using System;
using UnityEngine;
using UnityEngine.Rendering;

public enum WeaponType
{
    Fists,
    Knife,
    Bat,
    Pistol,
    AK47,
    Sniper,
    Bow
}

public class HitscanWeapon : MonoBehaviour
{
    [Header("Baglantilar")]
    public Camera aimCamera;
    public HealthComponent ownerHealth;
    public FirstPersonController fpsController;
    public WeaponSway weaponSway;
    public FistPunchVisual fistsVisual;
    public ThirdPersonAnimator thirdPersonAnimator;
    public Transform thirdPersonHandMount;
    public Transform thirdPersonLeftHandMount;
    public CrosshairUI crosshairUI;
    public DuelGameManager gameManager;

    [Header("Baslangic Silahi")]
    public WeaponType startingWeapon = WeaponType.Fists;
    public bool startWithWeapon = false;
    public float maxRange = 120f;

    [Header("Yakin Dovus Ayarlari")]
    public float punchRange = 2.85f;
    public float punchCooldown = 0.36f;

    [Header("Ses Ayarlari")]
    [Range(0f, 1f)] public float shootVolume = 0.78f;
    [Range(0f, 1f)] public float hitVolume = 0.72f;
    [Range(0f, 1f)] public float surfaceVolume = 0.55f;

    public WeaponType CurrentWeapon => currentWeapon;
    public bool HasWeapon => currentWeapon != WeaponType.Fists;
    public bool IsMeleeWeapon => currentWeapon == WeaponType.Fists || currentWeapon == WeaponType.Knife || currentWeapon == WeaponType.Bat;
    public bool IsRangedWeapon => !IsMeleeWeapon;
    public bool IsSniperScoped => isSniperScoped;
    public bool IsBlocking => isBlocking;
    public bool IsAiming => isAiming;
    public bool IsReloading => isReloading;
    public float ReloadProgress => isReloading && reloadDuration > 0.01f ? (1f - Mathf.Clamp01(reloadTimer / reloadDuration)) : 0f;
    public float BowDrawProgress => bowDrawProgress;
    public float MeleeChargeProgress => meleeChargeProgress;
    public int CurrentAmmo => magAmmoByWeapon[(int)currentWeapon];
    public int ReserveAmmo => ammoByWeapon[(int)currentWeapon];
    public int MagCapacity => GetMagCapacity(currentWeapon);
    public int MaxAmmo => maxAmmoByWeapon[(int)currentWeapon];

    public bool IsWeaponUnlocked(WeaponType type) => unlockedWeapons[(int)type];
    public int GetAmmo(WeaponType type) => ammoByWeapon[(int)type];

    private WeaponType currentWeapon = WeaponType.Fists;
    private BotDifficulty activeDifficulty = BotDifficulty.Medium;
    private readonly bool[] unlockedWeapons = new bool[7];
    private readonly int[] magAmmoByWeapon = new int[7];
    private readonly int[] ammoByWeapon = new int[7];
    private readonly int[] maxAmmoByWeapon = new int[7];
    private float nextFireTime;
    private bool wasPlayingAndLocked;
    private bool isSniperScoped;
    private bool isBlocking;
    private bool isAiming;
    private bool isReloading;
    private float reloadTimer;
    private float reloadDuration;
    private float bowDrawProgress;
    private float meleeChargeProgress;

    // Yay animasyon parcalari (kiris + ok + yay kollari)
    private Transform bowLimbTop;
    private Transform bowLimbBot;
    private Transform bowStringTop;
    private Transform bowStringBot;
    private Transform bowArrowGroup;
    private bool isBlenderBow;
    private Vector3 bowArrowBasePos;
    private Quaternion bowLimbTopBaseRot = Quaternion.identity;
    private Quaternion bowLimbBotBaseRot = Quaternion.identity;
    private Quaternion bowStringTopBaseRot = Quaternion.identity;
    private Quaternion bowStringBotBaseRot = Quaternion.identity;

    private AudioSource shootAudioSource;
    private AudioSource impactAudioSource;
    private Transform muzzlePoint;
    private GameObject muzzleFlashObj;
    private float muzzleFlashEndTime;
    private Material cachedSparkMat;
    private Material darkGunMat;
    private Material metalBarrelMat;
    private Material accentCyanMat;
    private Material woodStockMat;
    private Material bladeSilverMat;

    private GameObject pistolModel;
    private GameObject akModel;
    private GameObject sniperModel;
    private GameObject bowModel;
    private GameObject knifeModel;
    private GameObject batModel;

    public static string GetWeaponDisplayName(WeaponType type)
    {
        switch (type)
        {
            case WeaponType.Fists: return "Yumruk";
            case WeaponType.Knife: return "Bıçak";
            case WeaponType.Bat: return "Sopa";
            case WeaponType.Pistol: return "Tabanca";
            case WeaponType.AK47: return "AK-47";
            case WeaponType.Sniper: return "Sniper";
            case WeaponType.Bow: return "Ok & Yay";
            default: return "Yumruk";
        }
    }

    void Awake()
    {
        if (fpsController == null) fpsController = GetComponent<FirstPersonController>();
        if (thirdPersonAnimator == null) thirdPersonAnimator = GetComponent<ThirdPersonAnimator>();
        if (gameManager == null) gameManager = FindAnyObjectByType<DuelGameManager>();
        if (aimCamera == null) aimCamera = Camera.main;

        shootAudioSource = gameObject.AddComponent<AudioSource>();
        shootAudioSource.playOnAwake = false;
        shootAudioSource.spatialBlend = 0f;

        impactAudioSource = gameObject.AddComponent<AudioSource>();
        impactAudioSource.playOnAwake = false;
        impactAudioSource.spatialBlend = 0f;

        EnsureRuntimeMaterials();
        EnsureWeaponModels();
        SetupMuzzleFlash();
        EnsureFistsVisual();
        if (fpsController != null) fpsController.OnCameraModeChanged += HandleCameraModeChanged;
        ResetWeaponState(BotDifficulty.Medium);
    }

    void OnDestroy()
    {
        if (fpsController != null) fpsController.OnCameraModeChanged -= HandleCameraModeChanged;
        if (cachedSparkMat != null) Destroy(cachedSparkMat);
        if (darkGunMat != null) Destroy(darkGunMat);
        if (metalBarrelMat != null) Destroy(metalBarrelMat);
        if (accentCyanMat != null) Destroy(accentCyanMat);
        if (woodStockMat != null) Destroy(woodStockMat);
        if (bladeSilverMat != null) Destroy(bladeSilverMat);
    }

    private void EnsureRuntimeMaterials()
    {
        Shader lit = Shader.Find("Universal Render Pipeline/Lit");
        if (lit == null) lit = Shader.Find("Standard");

        darkGunMat = MakeLitMat(lit, new Color(0.16f, 0.18f, 0.22f), 0.4f, 0.5f);
        metalBarrelMat = MakeLitMat(lit, new Color(0.08f, 0.09f, 0.12f), 0.7f, 0.6f);
        accentCyanMat = MakeLitMat(lit, new Color(0.15f, 0.85f, 1.0f), 0.2f, 0.8f);
        woodStockMat = MakeLitMat(lit, new Color(0.52f, 0.32f, 0.15f), 0.05f, 0.35f);
        bladeSilverMat = MakeLitMat(lit, new Color(0.84f, 0.88f, 0.94f), 0.9f, 0.88f);
    }

    private static Material MakeLitMat(Shader shader, Color col, float metallic, float smoothness)
    {
        Material m = new Material(shader);
        m.color = col;
        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", col);
        if (m.HasProperty("_Color")) m.SetColor("_Color", col);
        if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", metallic);
        if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smoothness);
        return m;
    }

    private void HandleCameraModeChanged(bool thirdPerson)
    {
        EnsureFpsWeaponHolder();
        EnsureLeftHandMount();
        Transform rightParent = thirdPerson && thirdPersonHandMount != null
            ? thirdPersonHandMount
            : (weaponSway != null ? weaponSway.transform : null);
        Transform bowParent = thirdPerson && thirdPersonLeftHandMount != null
            ? thirdPersonLeftHandMount
            : rightParent;
        if (rightParent == null) return;

        ReparentWeaponModel(pistolModel, rightParent);
        ReparentWeaponModel(akModel, rightParent);
        ReparentWeaponModel(sniperModel, rightParent);
        ReparentWeaponModel(bowModel, bowParent);
        ReparentWeaponModel(knifeModel, rightParent);
        ReparentWeaponModel(batModel, rightParent);
        UpdateWeaponVisibility();
    }

    private void EnsureLeftHandMount()
    {
        if (thirdPersonLeftHandMount != null) return;
        Transform model = transform.Find("KahramanModel");
        if (model == null) return;
        Transform lFore = FindChildRecursive(model, "SolOnKol");
        Transform lArm = lFore != null ? lFore : FindChildRecursive(model, "SolKol");
        if (lArm == null) return;

        Transform existing = lArm.Find("LeftHandMount");
        if (existing != null)
        {
            thirdPersonLeftHandMount = existing;
            return;
        }
        GameObject lm = new GameObject("LeftHandMount");
        lm.transform.SetParent(lArm, false);
        lm.transform.localPosition = lFore != null ? new Vector3(0f, -0.31f, 0.05f) : new Vector3(0f, -0.58f, 0.08f);
        lm.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        thirdPersonLeftHandMount = lm.transform;
    }

    private static void ReparentWeaponModel(GameObject model, Transform parent)
    {
        if (model == null || parent == null) return;
        model.transform.SetParent(parent, false);
        model.transform.localPosition = Vector3.zero;
        model.transform.localRotation = Quaternion.identity;
        model.transform.localScale = Vector3.one;
    }

    private void EnsureFpsWeaponHolder()
    {
        if (weaponSway != null || aimCamera == null) return;
        Transform holder = aimCamera.transform.Find("WeaponHolder");
        if (holder == null)
        {
            GameObject h = new GameObject("WeaponHolder");
            h.transform.SetParent(aimCamera.transform, false);
            h.transform.localPosition = new Vector3(0.32f, -0.27f, 0.55f);
            weaponSway = h.AddComponent<WeaponSway>();
        }
        else
        {
            weaponSway = holder.GetComponent<WeaponSway>();
            if (weaponSway == null) weaponSway = holder.gameObject.AddComponent<WeaponSway>();
        }
    }

    private void EnsureWeaponModels()
    {
        EnsureFpsWeaponHolder();
        EnsureLeftHandMount();
        Transform mountParent = null;
        bool tps = fpsController != null && fpsController.isThirdPerson;
        if (tps)
        {
            if (thirdPersonHandMount == null)
            {
                Transform model = transform.Find("KahramanModel");
                if (model != null)
                {
                    Transform rFore = FindChildRecursive(model, "SagOnKol");
                    Transform rArm = rFore != null ? rFore : FindChildRecursive(model, "SagKol");
                    if (rArm != null) thirdPersonHandMount = rArm.Find("RightHandMount");
                }
            }
            mountParent = thirdPersonHandMount;
        }

        if (mountParent == null && weaponSway != null)
        {
            mountParent = weaponSway.transform;
        }
        if (mountParent == null) return;

        Transform bowMount = (tps && thirdPersonLeftHandMount != null) ? thirdPersonLeftHandMount : mountParent;

        Transform existingPistol = mountParent.Find("Silah");
        pistolModel = existingPistol != null ? existingPistol.gameObject : BuildWeaponSilhouette(WeaponType.Pistol, mountParent, darkGunMat, metalBarrelMat, woodStockMat, bladeSilverMat, accentCyanMat);
        if (existingPistol != null) existingPistol.name = "Model_Pistol";
        else pistolModel.name = "Model_Pistol";

        akModel = FindOrBuildModel(mountParent, "Model_AK47", WeaponType.AK47);
        sniperModel = FindOrBuildModel(mountParent, "Model_Sniper", WeaponType.Sniper);
        bowModel = FindOrBuildModel(bowMount, "Model_Bow", WeaponType.Bow);
        knifeModel = FindOrBuildModel(mountParent, "Model_Knife", WeaponType.Knife);
        batModel = FindOrBuildModel(mountParent, "Model_Bat", WeaponType.Bat);

        if (bowModel != null)
        {
            bowLimbTop = FindChildRecursive(bowModel.transform, "YayUst");
            bowLimbBot = FindChildRecursive(bowModel.transform, "YayAlt");
            bowStringTop = FindChildRecursive(bowModel.transform, "KirisUst");
            bowStringBot = FindChildRecursive(bowModel.transform, "KirisAlt");
            bowArrowGroup = FindChildRecursive(bowModel.transform, "OkGrubu");
            isBlenderBow = FindChildRecursive(bowModel.transform, "BlenderWeapon_Bow") != null;
            if (bowArrowGroup != null) bowArrowBasePos = bowArrowGroup.localPosition;
            if (bowLimbTop != null) bowLimbTopBaseRot = bowLimbTop.localRotation;
            if (bowLimbBot != null) bowLimbBotBaseRot = bowLimbBot.localRotation;
            if (bowStringTop != null) bowStringTopBaseRot = bowStringTop.localRotation;
            if (bowStringBot != null) bowStringBotBaseRot = bowStringBot.localRotation;
        }
    }

    private static Transform FindChildRecursive(Transform parent, string name)
    {
        if (parent == null) return null;
        for (int i = 0; i < parent.childCount; i++)
        {
            Transform c = parent.GetChild(i);
            if (c.name == name) return c;
            Transform f = FindChildRecursive(c, name);
            if (f != null) return f;
        }
        return null;
    }

    private GameObject FindOrBuildModel(Transform parent, string name, WeaponType type)
    {
        Transform found = parent.Find(name);
        if (found != null) return found.gameObject;
        GameObject built = BuildWeaponSilhouette(type, parent, darkGunMat, metalBarrelMat, woodStockMat, bladeSilverMat, accentCyanMat);
        built.name = name;
        return built;
    }

    // Hem FPS elde, hem bot elinde, hem de Mavi Hologram Pedestal uzerinde kullanilan ortak 3D silah model kurucu
    public static GameObject BuildWeaponSilhouette(
        WeaponType type,
        Transform parent,
        Material bodyMat,
        Material darkMat,
        Material woodMat,
        Material silverMat,
        Material accentMat)
    {
        GameObject root = new GameObject("Silhouette_" + type);
        root.transform.SetParent(parent, false);

        // Oncelikle Blender 5.3 ile ozel tasarlanmis 3D silah FBX modelini yukle!
        GameObject fbxPrefab = Resources.Load<GameObject>("Weapons/Weapon_" + type);
        if (fbxPrefab != null)
        {
            GameObject inst = UnityEngine.Object.Instantiate(fbxPrefab, root.transform, false);
            inst.name = "BlenderWeapon_" + type;
            inst.transform.localPosition = Vector3.zero;
            inst.transform.localRotation = Quaternion.identity;
            inst.transform.localScale = Vector3.one;

            Collider[] cols = inst.GetComponentsInChildren<Collider>(true);
            for (int i = 0; i < cols.Length; i++)
            {
                if (Application.isPlaying) UnityEngine.Object.Destroy(cols[i]);
                else UnityEngine.Object.DestroyImmediate(cols[i]);
            }

            // Hologram pedestal tum 5 materyali ayni mavi hologram materyali olarak gonderir
            bool isHologram = bodyMat != null && bodyMat == darkMat && bodyMat == woodMat && bodyMat == accentMat;
            Renderer[] rends = inst.GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < rends.Length; i++)
            {
                if (isHologram) rends[i].sharedMaterial = bodyMat;
                rends[i].shadowCastingMode = ShadowCastingMode.Off;
            }

            if (FindChildRecursive(root.transform, "MuzzlePoint") == null)
            {
                GameObject mp = new GameObject("MuzzlePoint");
                mp.transform.SetParent(root.transform, false);
                float mz = type == WeaponType.Sniper ? 0.98f : (type == WeaponType.AK47 ? 0.71f : 0.30f);
                mp.transform.localPosition = new Vector3(0f, 0.02f, mz);
            }
            return root;
        }

        switch (type)
        {
            case WeaponType.Knife:
                AddPart("Kabza", root.transform, PrimitiveType.Cylinder, new Vector3(0f, -0.04f, -0.05f), new Vector3(72f, 0f, 0f), new Vector3(0.042f, 0.085f, 0.042f), darkMat);
                AddPart("Koruma", root.transform, PrimitiveType.Cube, new Vector3(0f, 0.01f, 0.03f), Vector3.zero, new Vector3(0.10f, 0.024f, 0.03f), accentMat);
                AddPart("BicakAgzi", root.transform, PrimitiveType.Cube, new Vector3(0f, 0.04f, 0.16f), new Vector3(-8f, 0f, 0f), new Vector3(0.016f, 0.048f, 0.25f), silverMat);
                break;

            case WeaponType.Bat:
                AddPart("Tutacak", root.transform, PrimitiveType.Cylinder, new Vector3(0f, -0.08f, -0.02f), new Vector3(58f, 0f, -8f), new Vector3(0.045f, 0.14f, 0.045f), darkMat);
                AddPart("SopaGovde", root.transform, PrimitiveType.Capsule, new Vector3(-0.04f, 0.12f, 0.24f), new Vector3(58f, 0f, -8f), new Vector3(0.085f, 0.30f, 0.085f), woodMat);
                AddPart("AltinHalka", root.transform, PrimitiveType.Cylinder, new Vector3(-0.06f, 0.22f, 0.38f), new Vector3(58f, 0f, -8f), new Vector3(0.094f, 0.022f, 0.094f), accentMat);
                break;

            case WeaponType.AK47:
                AddPart("Govde", root.transform, PrimitiveType.Cube, new Vector3(0f, 0f, 0.04f), Vector3.zero, new Vector3(0.085f, 0.105f, 0.46f), bodyMat);
                AddPart("Dipcik", root.transform, PrimitiveType.Cube, new Vector3(0f, -0.035f, -0.26f), new Vector3(8f, 0f, 0f), new Vector3(0.072f, 0.10f, 0.24f), woodMat);
                AddPart("ElKundagi", root.transform, PrimitiveType.Cube, new Vector3(0f, 0.005f, 0.33f), Vector3.zero, new Vector3(0.078f, 0.082f, 0.20f), woodMat);
                AddPart("Namlu", root.transform, PrimitiveType.Cylinder, new Vector3(0f, 0.022f, 0.54f), new Vector3(90f, 0f, 0f), new Vector3(0.034f, 0.16f, 0.034f), darkMat);
                AddPart("Sarjor", root.transform, PrimitiveType.Cube, new Vector3(0f, -0.14f, 0.12f), new Vector3(-22f, 0f, 0f), new Vector3(0.056f, 0.20f, 0.085f), darkMat);
                AddPart("Kabza", root.transform, PrimitiveType.Cube, new Vector3(0f, -0.11f, -0.08f), new Vector3(16f, 0f, 0f), new Vector3(0.065f, 0.14f, 0.075f), woodMat);
                break;

            case WeaponType.Sniper:
                AddPart("Govde", root.transform, PrimitiveType.Cube, new Vector3(0f, 0f, 0.05f), Vector3.zero, new Vector3(0.082f, 0.098f, 0.52f), bodyMat);
                AddPart("Dipcik", root.transform, PrimitiveType.Cube, new Vector3(0f, -0.025f, -0.28f), Vector3.zero, new Vector3(0.072f, 0.11f, 0.24f), darkMat);
                AddPart("UzunNamlu", root.transform, PrimitiveType.Cylinder, new Vector3(0f, 0.02f, 0.62f), new Vector3(90f, 0f, 0f), new Vector3(0.032f, 0.34f, 0.032f), darkMat);
                AddPart("SusturucuUcu", root.transform, PrimitiveType.Cylinder, new Vector3(0f, 0.02f, 0.92f), new Vector3(90f, 0f, 0f), new Vector3(0.052f, 0.07f, 0.052f), silverMat);
                AddPart("DurbunTupu", root.transform, PrimitiveType.Cylinder, new Vector3(0f, 0.098f, 0.08f), new Vector3(90f, 0f, 0f), new Vector3(0.064f, 0.17f, 0.064f), darkMat);
                AddPart("DurbunMercek", root.transform, PrimitiveType.Cylinder, new Vector3(0f, 0.098f, 0.255f), new Vector3(90f, 0f, 0f), new Vector3(0.058f, 0.008f, 0.058f), accentMat);
                break;

            case WeaponType.Bow:
                AddPart("YayUst", root.transform, PrimitiveType.Cube, new Vector3(-0.04f, 0.20f, 0.14f), new Vector3(-16f, 0f, 8f), new Vector3(0.032f, 0.36f, 0.042f), woodMat);
                AddPart("YayAlt", root.transform, PrimitiveType.Cube, new Vector3(-0.04f, -0.20f, 0.14f), new Vector3(16f, 0f, -8f), new Vector3(0.032f, 0.36f, 0.042f), woodMat);
                AddPart("Kabza", root.transform, PrimitiveType.Cylinder, new Vector3(-0.04f, 0f, 0.18f), Vector3.zero, new Vector3(0.048f, 0.09f, 0.048f), darkMat);
                AddPart("KirisUst", root.transform, PrimitiveType.Cylinder, new Vector3(-0.025f, 0.18f, 0.06f), Vector3.zero, new Vector3(0.009f, 0.18f, 0.009f), silverMat);
                AddPart("KirisAlt", root.transform, PrimitiveType.Cylinder, new Vector3(-0.025f, -0.18f, 0.06f), Vector3.zero, new Vector3(0.009f, 0.18f, 0.009f), silverMat);
                GameObject arrowGrp = new GameObject("OkGrubu");
                arrowGrp.transform.SetParent(root.transform, false);
                arrowGrp.transform.localPosition = Vector3.zero;
                AddPart("OkGovde", arrowGrp.transform, PrimitiveType.Cylinder, new Vector3(0f, 0.01f, 0.24f), new Vector3(90f, 0f, 0f), new Vector3(0.016f, 0.26f, 0.016f), woodMat);
                AddPart("OkUcu", arrowGrp.transform, PrimitiveType.Cube, new Vector3(0f, 0.01f, 0.51f), new Vector3(0f, 45f, 0f), new Vector3(0.036f, 0.018f, 0.048f), accentMat);
                break;

            default: // Pistol
                AddPart("Govde", root.transform, PrimitiveType.Cube, Vector3.zero, Vector3.zero, new Vector3(0.095f, 0.105f, 0.36f), bodyMat);
                AddPart("Namlu", root.transform, PrimitiveType.Cube, new Vector3(0f, 0.02f, 0.24f), Vector3.zero, new Vector3(0.048f, 0.048f, 0.20f), darkMat);
                AddPart("Kabza", root.transform, PrimitiveType.Cube, new Vector3(0f, -0.10f, -0.10f), new Vector3(16f, 0f, 0f), new Vector3(0.075f, 0.15f, 0.085f), darkMat);
                AddPart("Nisangah", root.transform, PrimitiveType.Cube, new Vector3(0f, 0.06f, 0.02f), Vector3.zero, new Vector3(0.026f, 0.018f, 0.22f), accentMat);
                break;
        }

        GameObject muzzle = new GameObject("MuzzlePoint");
        muzzle.transform.SetParent(root.transform, false);
        float muzzleZ = type == WeaponType.Sniper ? 0.98f : (type == WeaponType.AK47 ? 0.70f : 0.42f);
        muzzle.transform.localPosition = new Vector3(0f, 0.02f, muzzleZ);

        return root;
    }

    private static void AddPart(string name, Transform parent, PrimitiveType prim, Vector3 pos, Vector3 euler, Vector3 scale, Material mat)
    {
        GameObject p = GameObject.CreatePrimitive(prim);
        p.name = name;
        p.transform.SetParent(parent, false);
        p.transform.localPosition = pos;
        p.transform.localRotation = Quaternion.Euler(euler);
        p.transform.localScale = scale;
        Collider c = p.GetComponent<Collider>();
        if (c != null)
        {
            if (Application.isPlaying) UnityEngine.Object.Destroy(c);
            else UnityEngine.Object.DestroyImmediate(c);
        }
        Renderer r = p.GetComponent<Renderer>();
        if (r != null)
        {
            if (mat != null) r.sharedMaterial = mat;
            r.shadowCastingMode = ShadowCastingMode.Off;
        }
    }

    private void EnsureFistsVisual()
    {
        if (fistsVisual != null) return;
        if (aimCamera == null) return;

        Transform existing = aimCamera.transform.Find("FistsHolder");
        if (existing != null)
        {
            fistsVisual = existing.GetComponent<FistPunchVisual>();
            if (fistsVisual != null) return;
        }

        GameObject holder = new GameObject("FistsHolder");
        holder.transform.SetParent(aimCamera.transform, false);
        holder.transform.localPosition = Vector3.zero;
        holder.transform.localRotation = Quaternion.identity;

        fistsVisual = holder.AddComponent<FistPunchVisual>();

        // Blender 5.3 ile ozel modellenmis parmakli boksor ellerini yukle!
        GameObject leftPrefab = Resources.Load<GameObject>("FPS_BoxerHand_Left");
        GameObject rightPrefab = Resources.Load<GameObject>("FPS_BoxerHand_Right");
        if (leftPrefab != null && rightPrefab != null)
        {
            GameObject lPivot = new GameObject("SolElPivot");
            lPivot.transform.SetParent(holder.transform, false);
            GameObject lInst = Instantiate(leftPrefab, lPivot.transform, false);
            lInst.transform.localPosition = Vector3.zero;
            lInst.transform.localRotation = Quaternion.identity;
            lInst.transform.localScale = Vector3.one * 1.18f;
            DisableShadowsAndColliders(lInst);

            GameObject rPivot = new GameObject("SagElPivot");
            rPivot.transform.SetParent(holder.transform, false);
            GameObject rInst = Instantiate(rightPrefab, rPivot.transform, false);
            rInst.transform.localPosition = Vector3.zero;
            rInst.transform.localRotation = Quaternion.identity;
            rInst.transform.localScale = Vector3.one * 1.18f;
            DisableShadowsAndColliders(rInst);

            fistsVisual.BindBlenderHands(lPivot.transform, rPivot.transform, this);
            return;
        }

        Shader lit = Shader.Find("Universal Render Pipeline/Lit");
        if (lit == null) lit = Shader.Find("Standard");
        Material sleeveMat = MakeLitMat(lit, new Color(0.11f, 0.17f, 0.28f), 0.1f, 0.35f);
        Material gloveMat = MakeLitMat(lit, new Color(0.16f, 0.20f, 0.28f), 0.15f, 0.45f);
        Material skinMat = MakeLitMat(lit, new Color(0.86f, 0.68f, 0.56f), 0.0f, 0.45f);

        Transform lShoulder, lElbow, rShoulder, rElbow;
        FistPunchVisual.BuildArticulatedArm("SolElPivot", holder.transform, new Vector3(-0.27f, -0.14f, 0.56f), true,
            sleeveMat, gloveMat, skinMat, accentCyanMat, false, out lShoulder, out lElbow);
        FistPunchVisual.BuildArticulatedArm("SagElPivot", holder.transform, new Vector3(0.25f, -0.24f, 0.40f), false,
            sleeveMat, gloveMat, skinMat, accentCyanMat, false, out rShoulder, out rElbow);
        fistsVisual.BindBlenderHands(lShoulder, rShoulder, this);
    }

    private static void DisableShadowsAndColliders(GameObject root)
    {
        Collider[] cols = root.GetComponentsInChildren<Collider>(true);
        for (int i = 0; i < cols.Length; i++) Destroy(cols[i]);
        Renderer[] rends = root.GetComponentsInChildren<Renderer>(true);
        for (int i = 0; i < rends.Length; i++) rends[i].shadowCastingMode = ShadowCastingMode.Off;
    }

    public static int GetMagCapacity(WeaponType type)
    {
        switch (type)
        {
            case WeaponType.Pistol: return 5;  // 5 mermide bir reload!
            case WeaponType.AK47: return 15;   // 15 mermide bir reload!
            case WeaponType.Sniper: return 3;  // 3 mermide bir reload!
            case WeaponType.Bow: return 1;     // Her okta reload!
            default: return 0;
        }
    }

    private static float GetReloadDuration(WeaponType type)
    {
        switch (type)
        {
            case WeaponType.Pistol: return 1.15f;
            case WeaponType.AK47: return 1.45f;
            case WeaponType.Sniper: return 1.65f;
            case WeaponType.Bow: return 0.68f;
            default: return 0f;
        }
    }

    private void FillWeaponAmmo(WeaponType type, int totalAmmo)
    {
        int idx = (int)type;
        int magCap = GetMagCapacity(type);
        maxAmmoByWeapon[idx] = totalAmmo;
        if (magCap > 0)
        {
            int loaded = Mathf.Min(magCap, totalAmmo);
            magAmmoByWeapon[idx] = loaded;
            ammoByWeapon[idx] = Mathf.Max(0, totalAmmo - loaded);
        }
        else
        {
            magAmmoByWeapon[idx] = 0;
            ammoByWeapon[idx] = 0;
        }
    }

    public void ResetWeaponState(BotDifficulty difficulty)
    {
        activeDifficulty = difficulty;
        isReloading = false;
        reloadTimer = 0f;
        for (int i = 0; i < 7; i++)
        {
            unlockedWeapons[i] = (i == (int)WeaponType.Fists);
            maxAmmoByWeapon[i] = ComputeAmmoForDifficulty((WeaponType)i, difficulty);
            magAmmoByWeapon[i] = 0;
            ammoByWeapon[i] = 0;
        }

        WeaponType targetStart = startWithWeapon ? (startingWeapon == WeaponType.Fists ? WeaponType.Pistol : startingWeapon) : WeaponType.Fists;
        if (targetStart != WeaponType.Fists)
        {
            unlockedWeapons[(int)targetStart] = true;
            FillWeaponAmmo(targetStart, maxAmmoByWeapon[(int)targetStart]);
        }

        isSniperScoped = false;
        if (fpsController != null) fpsController.aimZoomMultiplier = 1f;
        SelectWeaponInternal(targetStart, playSound: false);
    }

    public void EquipWeapon(WeaponType newWeapon = WeaponType.Pistol, bool isMystery = false)
    {
        if (newWeapon == WeaponType.Fists) newWeapon = WeaponType.Pistol;
        int idx = (int)newWeapon;
        bool alreadyOwned = unlockedWeapons[idx];

        unlockedWeapons[idx] = true;
        FillWeaponAmmo(newWeapon, ComputeAmmoForDifficulty(newWeapon, activeDifficulty));

        SelectWeaponInternal(newWeapon, playSound: true);

        if (gameManager != null)
        {
            string prefix = isMystery ? "Gizemli Silah: " : (alreadyOwned ? "Cephane Doldu: " : "Kuşanıldı: ");
            gameManager.TriggerPickupNotice(prefix + GetWeaponDisplayName(newWeapon));
        }
    }

    public bool RefillAllAmmo()
    {
        bool anyRefilled = false;
        for (int i = 0; i < 7; i++)
        {
            WeaponType wt = (WeaponType)i;
            if (!unlockedWeapons[i]) continue;
            if (wt == WeaponType.Fists || wt == WeaponType.Knife || wt == WeaponType.Bat) continue;

            int cap = ComputeAmmoForDifficulty(wt, activeDifficulty);
            if (magAmmoByWeapon[i] + ammoByWeapon[i] < cap)
            {
                FillWeaponAmmo(wt, cap);
                anyRefilled = true;
            }
        }

        if (anyRefilled)
        {
            isReloading = false;
            reloadTimer = 0f;
            SoundEffects.PlayPickup(impactAudioSource, 0.72f);
            if (gameManager != null) gameManager.TriggerPickupNotice("Tüm Silahların Cephanesi Doldu!");
        }
        return anyRefilled;
    }

    public void SwitchToWeapon(WeaponType type)
    {
        if (!unlockedWeapons[(int)type] || type == currentWeapon) return;
        SelectWeaponInternal(type, playSound: false);
        SoundEffects.PlayWeaponSwitch(impactAudioSource, 0.40f);
    }

    private void CycleUnlockedWeapon(int step)
    {
        int start = (int)currentWeapon;
        for (int offset = 1; offset < 7; offset++)
        {
            int candidate = (start + step * offset + 70) % 7;
            if (unlockedWeapons[candidate])
            {
                SwitchToWeapon((WeaponType)candidate);
                return;
            }
        }
    }

    private void SelectWeaponInternal(WeaponType type, bool playSound)
    {
        currentWeapon = type;
        isSniperScoped = false;
        isAiming = false;
        isReloading = false;
        reloadTimer = 0f;
        bowDrawProgress = 0f;
        meleeChargeProgress = 0f;
        if (fpsController != null) fpsController.aimZoomMultiplier = 1f;
        if (weaponSway != null) weaponSway.SetReadyPose(Vector3.zero, Vector3.zero);

        UpdateWeaponVisibility();

        if (playSound)
        {
            SoundEffects.PlayPickup(impactAudioSource, 0.72f);
        }
    }

    public void StartReload()
    {
        if (isReloading || !IsRangedWeapon) return;
        int idx = (int)currentWeapon;
        int magCap = GetMagCapacity(currentWeapon);
        if (magCap <= 0 || magAmmoByWeapon[idx] >= magCap || ammoByWeapon[idx] <= 0) return;

        isReloading = true;
        isSniperScoped = false;
        isAiming = false;
        bowDrawProgress = 0f;
        reloadDuration = GetReloadDuration(currentWeapon);
        reloadTimer = reloadDuration;
        SoundEffects.PlayWeaponSwitch(impactAudioSource, 0.42f);
        UpdateWeaponVisibility();
    }

    private void CompleteReload()
    {
        isReloading = false;
        reloadTimer = 0f;
        int idx = (int)currentWeapon;
        int magCap = GetMagCapacity(currentWeapon);
        int needed = magCap - magAmmoByWeapon[idx];
        int load = Mathf.Min(needed, ammoByWeapon[idx]);
        magAmmoByWeapon[idx] += load;
        ammoByWeapon[idx] -= load;
        SoundEffects.PlayWeaponSwitch(impactAudioSource, 0.55f);
    }

    private void UpdateBowMeshAnimation()
    {
        if (bowModel == null || !bowModel.activeInHierarchy) return;

        float draw = currentWeapon == WeaponType.Bow ? bowDrawProgress : 0f;

        // Ok geriye dogru kayar; yeni ok takilirken ilk %55'te gizlenir, sonra yerine oturur!
        if (bowArrowGroup != null)
        {
            bool showArrow = (CurrentAmmo > 0) || (isReloading && ReloadProgress > 0.55f);
            bowArrowGroup.gameObject.SetActive(showArrow);
            bowArrowGroup.localPosition = bowArrowBasePos + new Vector3(0f, 0f, -0.26f * draw);
        }

        // Yay kollari gerilimle hafifce geriye esner
        if (isBlenderBow)
        {
            if (bowLimbTop != null) bowLimbTop.localRotation = Quaternion.Euler(-8f * draw, 0f, 0f) * bowLimbTopBaseRot;
            if (bowLimbBot != null) bowLimbBot.localRotation = Quaternion.Euler(8f * draw, 0f, 0f) * bowLimbBotBaseRot;
        }
        else
        {
            if (bowLimbTop != null) bowLimbTop.localRotation = Quaternion.Euler(-16f - 8f * draw, 0f, 8f);
            if (bowLimbBot != null) bowLimbBot.localRotation = Quaternion.Euler(16f + 8f * draw, 0f, -8f);
        }

        // Kiris ust ve alt parcalari V seklinde geriye gerilir!
        Vector3 topTip = new Vector3(-0.04f, 0.36f, 0.07f - 0.03f * draw);
        Vector3 botTip = new Vector3(-0.04f, -0.36f, 0.07f - 0.03f * draw);
        Vector3 nock = new Vector3(-0.005f, 0.005f, 0.06f - 0.26f * draw);

        AlignStringSegment(bowStringTop, topTip, nock, isBlenderBow, bowStringTopBaseRot);
        AlignStringSegment(bowStringBot, botTip, nock, isBlenderBow, bowStringBotBaseRot);
    }

    private static void AlignStringSegment(Transform seg, Vector3 a, Vector3 b, bool blenderCyl, Quaternion baseRot)
    {
        if (seg == null) return;
        Vector3 diff = b - a;
        float len = diff.magnitude;
        if (len < 0.001f) return;
        seg.localPosition = (a + b) * 0.5f;
        if (blenderCyl)
        {
            seg.localRotation = Quaternion.FromToRotation(Vector3.up, diff.normalized) * baseRot;
            seg.localScale = new Vector3(1f, 1f, len / 0.36f);
        }
        else
        {
            seg.localRotation = Quaternion.FromToRotation(Vector3.up, diff.normalized);
            seg.localScale = new Vector3(0.009f, len * 0.5f, 0.009f);
        }
    }

    private static int ComputeAmmoForDifficulty(WeaponType type, BotDifficulty diff)
    {
        switch (type)
        {
            case WeaponType.Pistol:
                return diff == BotDifficulty.Easy ? 20 : (diff == BotDifficulty.Hard ? 8 : 14);
            case WeaponType.AK47:
                return diff == BotDifficulty.Easy ? 48 : (diff == BotDifficulty.Hard ? 22 : 34);
            case WeaponType.Sniper:
                return diff == BotDifficulty.Easy ? 10 : (diff == BotDifficulty.Hard ? 4 : 6);
            case WeaponType.Bow:
                return diff == BotDifficulty.Easy ? 16 : (diff == BotDifficulty.Hard ? 6 : 10);
            default:
                return 0; // Yakin dovus silahlari sinirsiz
        }
    }

    private void UpdateWeaponVisibility()
    {
        bool tps = fpsController != null && fpsController.isThirdPerson;
        bool showHolder = !tps && currentWeapon != WeaponType.Fists && !isSniperScoped;
        if (weaponSway != null) weaponSway.gameObject.SetActive(showHolder);
        if (fistsVisual != null) fistsVisual.gameObject.SetActive(!tps && currentWeapon == WeaponType.Fists);

        if (pistolModel != null) pistolModel.SetActive(currentWeapon == WeaponType.Pistol);
        if (akModel != null) akModel.SetActive(currentWeapon == WeaponType.AK47);
        if (sniperModel != null) sniperModel.SetActive(currentWeapon == WeaponType.Sniper);
        if (bowModel != null) bowModel.SetActive(currentWeapon == WeaponType.Bow);
        if (knifeModel != null) knifeModel.SetActive(currentWeapon == WeaponType.Knife);
        if (batModel != null) batModel.SetActive(currentWeapon == WeaponType.Bat);

        // Aktif silahin MuzzlePoint'ine parlama tasi
        GameObject activeGun = currentWeapon == WeaponType.AK47 ? akModel
                             : (currentWeapon == WeaponType.Sniper ? sniperModel : pistolModel);
        if (activeGun != null && muzzleFlashObj != null)
        {
            Transform mp = FindChildRecursive(activeGun.transform, "MuzzlePoint");
            if (mp != null)
            {
                muzzlePoint = mp;
                muzzleFlashObj.transform.SetParent(muzzlePoint, false);
                muzzleFlashObj.transform.localPosition = Vector3.zero;
            }
        }
        if (muzzleFlashObj != null) muzzleFlashObj.SetActive(false);
    }

    private void SetupMuzzleFlash()
    {
        if (pistolModel != null) muzzlePoint = FindChildRecursive(pistolModel.transform, "MuzzlePoint");
        if (muzzlePoint == null) return;

        muzzleFlashObj = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        muzzleFlashObj.name = "MuzzleFlash";
        muzzleFlashObj.transform.SetParent(muzzlePoint, false);
        muzzleFlashObj.transform.localPosition = Vector3.zero;
        muzzleFlashObj.transform.localScale = Vector3.one * 0.11f;

        Collider col = muzzleFlashObj.GetComponent<Collider>();
        if (col != null) Destroy(col);

        Renderer rend = muzzleFlashObj.GetComponent<Renderer>();
        if (rend != null)
        {
            cachedSparkMat = new Material(rend.sharedMaterial);
            Color flashCol = new Color(1f, 0.78f, 0.25f);
            if (cachedSparkMat.HasProperty("_BaseColor")) cachedSparkMat.SetColor("_BaseColor", flashCol);
            if (cachedSparkMat.HasProperty("_Color")) cachedSparkMat.SetColor("_Color", flashCol);
            if (cachedSparkMat.HasProperty("_EmissionColor"))
            {
                cachedSparkMat.EnableKeyword("_EMISSION");
                cachedSparkMat.SetColor("_EmissionColor", flashCol * 2.5f);
            }
            rend.sharedMaterial = cachedSparkMat;
            rend.shadowCastingMode = ShadowCastingMode.Off;
        }

        muzzleFlashObj.SetActive(false);
    }

    void Update()
    {
        if (muzzleFlashObj != null && muzzleFlashObj.activeSelf && Time.time >= muzzleFlashEndTime)
        {
            muzzleFlashObj.SetActive(false);
        }

        bool isPlayingAndLocked = (gameManager == null || gameManager.IsPlaying)
                                  && Cursor.lockState == CursorLockMode.Locked;

        // Reload zamanlayicisi
        if (isReloading)
        {
            reloadTimer -= Time.deltaTime;
            if (reloadTimer <= 0f)
            {
                CompleteReload();
            }
        }

        // Her silah icin ozel Sag Tik Nisan / Yay Germe / Saplama-Savurma Hazirligi / Blok!
        bool rmbHeld = isPlayingAndLocked && !isReloading && DuelInput.GetRightClickHeld();

        bool wantScope = rmbHeld && currentWeapon == WeaponType.Sniper;
        if (wantScope != isSniperScoped)
        {
            isSniperScoped = wantScope;
            UpdateWeaponVisibility();
        }

        isBlocking = rmbHeld && currentWeapon == WeaponType.Fists;
        isAiming = rmbHeld && IsRangedWeapon;

        // Ok & Yay: Sag tikla yayi ger (0 -> 1)
        if (rmbHeld && currentWeapon == WeaponType.Bow && CurrentAmmo > 0)
        {
            bowDrawProgress = Mathf.MoveTowards(bowDrawProgress, 1f, Time.deltaTime / 0.58f);
        }
        else
        {
            bowDrawProgress = Mathf.MoveTowards(bowDrawProgress, 0f, Time.deltaTime * 5.5f);
        }

        // Bicak & Sopa: Sag tikla saplama / agir savurma hazirligi (0 -> 1)
        if (rmbHeld && (currentWeapon == WeaponType.Knife || currentWeapon == WeaponType.Bat))
        {
            float chargeDur = currentWeapon == WeaponType.Knife ? 0.42f : 0.52f;
            meleeChargeProgress = Mathf.MoveTowards(meleeChargeProgress, 1f, Time.deltaTime / chargeDur);
        }
        else
        {
            meleeChargeProgress = Mathf.MoveTowards(meleeChargeProgress, 0f, Time.deltaTime * 5.0f);
        }

        if (ownerHealth != null)
        {
            ownerHealth.damageMultiplier = isBlocking ? 0.35f : 1f;
        }

        // Kamera zoom & nisan alma yonu (hem FPS hem 3. sahis icin)
        if (fpsController != null)
        {
            float targetZoom = 1f;
            if (isSniperScoped) targetZoom = 0.34f;
            else if (isAiming && currentWeapon == WeaponType.AK47) targetZoom = 0.66f;
            else if (isAiming && currentWeapon == WeaponType.Pistol) targetZoom = 0.74f;
            else if (isAiming && currentWeapon == WeaponType.Bow) targetZoom = Mathf.Lerp(0.92f, 0.74f, bowDrawProgress);
            fpsController.aimZoomMultiplier = targetZoom;

            if (rmbHeld)
            {
                fpsController.NotifyCombatAction(0.25f);
            }
        }

        // 1. Sahis (FPS) el hazirlik / nisan / reload pozisyonu
        if (weaponSway != null)
        {
            Vector3 readyPos = Vector3.zero;
            Vector3 readyRot = Vector3.zero;
            if (isReloading)
            {
                float rArc = Mathf.Sin(ReloadProgress * Mathf.PI);
                readyPos = new Vector3(-0.04f * rArc, -0.18f * rArc, -0.06f * rArc);
                readyRot = new Vector3(34f * rArc, 18f * rArc, -24f * rArc);
            }
            else if (isAiming && (currentWeapon == WeaponType.Pistol || currentWeapon == WeaponType.AK47))
            {
                readyPos = new Vector3(-0.22f, 0.08f, -0.04f);
            }
            else if (currentWeapon == WeaponType.Bow && bowDrawProgress > 0.01f)
            {
                // Yay sabit solda-ortada kalir, kiris ve ok geriye esner!
                readyPos = new Vector3(-0.20f * bowDrawProgress, 0.04f * bowDrawProgress, 0.02f * bowDrawProgress);
                readyRot = new Vector3(0f, 0f, 10f * bowDrawProgress);
            }
            else if (currentWeapon == WeaponType.Knife && meleeChargeProgress > 0.01f)
            {
                readyPos = new Vector3(0.08f * meleeChargeProgress, -0.06f * meleeChargeProgress, -0.15f * meleeChargeProgress);
                readyRot = new Vector3(-28f * meleeChargeProgress, 16f * meleeChargeProgress, 14f * meleeChargeProgress);
            }
            else if (currentWeapon == WeaponType.Bat && meleeChargeProgress > 0.01f)
            {
                readyPos = new Vector3(0.14f * meleeChargeProgress, 0.16f * meleeChargeProgress, -0.12f * meleeChargeProgress);
                readyRot = new Vector3(-48f * meleeChargeProgress, 24f * meleeChargeProgress, -24f * meleeChargeProgress);
            }
            weaponSway.SetReadyPose(readyPos, readyRot);
        }

        UpdateBowMeshAnimation();

        if (isPlayingAndLocked && wasPlayingAndLocked)
        {
            // R tusuyla manuel sarjor degistirme
            if (DuelInput.GetRestartDown() && IsRangedWeapon && !isReloading)
            {
                StartReload();
            }
            // 1-7 tuslari veya fare tekerlegi ile silah degistir
            int slotKey = DuelInput.GetWeaponSlotKeyDown();
            if (slotKey >= 0 && slotKey < 7)
            {
                SwitchToWeapon((WeaponType)slotKey);
            }
            else
            {
                float scroll = DuelInput.GetScrollDelta();
                if (scroll > 0.05f) CycleUnlockedWeapon(1);
                else if (scroll < -0.05f) CycleUnlockedWeapon(-1);
            }

            bool trigger = currentWeapon == WeaponType.AK47
                ? DuelInput.GetLeftClickHeld()
                : DuelInput.GetLeftClickDown();

            if (trigger && Time.time >= nextFireTime)
            {
                if (fpsController != null) fpsController.NotifyCombatAction(0.55f);
                if (IsMeleeWeapon) PerformMelee();
                else FireRanged();
            }
        }

        wasPlayingAndLocked = isPlayingAndLocked;
    }

    public void PerformMelee()
    {
        if (aimCamera == null) return;

        float range = punchRange;
        float cd = punchCooldown;
        int headDmg = 45, bodyDmg = 25, legDmg = 18;

        bool chargedMelee = meleeChargeProgress >= 0.45f;
        float chargeBonus = 1f + meleeChargeProgress * (currentWeapon == WeaponType.Bat ? 0.65f : 0.55f);

        if (currentWeapon == WeaponType.Knife)
        {
            range = chargedMelee ? 3.15f : 2.65f;
            cd = chargedMelee ? 0.32f : 0.24f;
            headDmg = 100;
            bodyDmg = Mathf.RoundToInt(65 * chargeBonus);
            legDmg = Mathf.RoundToInt(38 * chargeBonus);
            SoundEffects.PlayKnifeSlash(shootAudioSource, chargedMelee ? 0.72f : 0.58f);
            if (weaponSway != null) weaponSway.TriggerMeleeSwing(chargedMelee);
            if (chargedMelee && fpsController != null) fpsController.ApplyPunchStep(3.8f);
            meleeChargeProgress = 0f;
        }
        else if (currentWeapon == WeaponType.Bat)
        {
            range = chargedMelee ? 3.70f : 3.25f;
            cd = chargedMelee ? 0.58f : 0.50f;
            headDmg = 100;
            bodyDmg = Mathf.RoundToInt(55 * chargeBonus);
            legDmg = Mathf.RoundToInt(34 * chargeBonus);
            SoundEffects.PlayPunchSwing(shootAudioSource, chargedMelee ? 0.80f : 0.65f);
            if (weaponSway != null) weaponSway.TriggerMeleeSwing(true);
            if (chargedMelee && fpsController != null) fpsController.ApplyPunchStep(4.2f);
            meleeChargeProgress = 0f;
        }
        else
        {
            if (fistsVisual != null) fistsVisual.TriggerPunch();
        }

        if (thirdPersonAnimator != null) thirdPersonAnimator.TriggerAttackAnim();

        if (currentWeapon == WeaponType.Fists && thirdPersonAnimator != null)
        {
            bool heavyHook = thirdPersonAnimator.IsHeavyComboHit;
            int comboIdx = thirdPersonAnimator.CurrentComboIndex;
            float hitDelay = thirdPersonAnimator.CurrentPunchImpactDelay;
            cd = comboIdx == 0 ? 0.34f : (comboIdx == 1 ? 0.40f : 0.48f);
            nextFireTime = Time.time + cd;

            int finalHead = heavyHook ? Mathf.RoundToInt(headDmg * 1.35f) : headDmg;
            int finalBody = heavyHook ? Mathf.RoundToInt(bodyDmg * 1.35f) : bodyDmg;
            int finalLeg = heavyHook ? Mathf.RoundToInt(legDmg * 1.35f) : legDmg;
            StartCoroutine(DelayedPunchImpactRoutine(hitDelay, range, finalHead, finalBody, finalLeg, comboIdx));
            return;
        }

        nextFireTime = Time.time + cd;
        if (fpsController != null) fpsController.AddRecoilKick(0.55f, 0.25f);
        ExecuteMeleeHitCheck(range, headDmg, bodyDmg, legDmg, false);
    }

    private System.Collections.IEnumerator DelayedPunchImpactRoutine(
        float delay, float range, int headDmg, int bodyDmg, int legDmg, int comboIdx)
    {
        yield return new WaitForSeconds(delay);
        if (gameManager != null && !gameManager.IsPlaying) yield break;

        bool heavy = comboIdx == 2;
        SoundEffects.PlayPunchSwing(shootAudioSource, heavy ? 0.68f : 0.50f);
        if (fpsController != null)
        {
            fpsController.ApplyPunchStep(heavy ? 3.8f : (comboIdx == 1 ? 3.0f : 2.2f));
        }

        ExecuteMeleeHitCheck(range, headDmg, bodyDmg, legDmg, heavy);
    }

    private void ExecuteMeleeHitCheck(float range, int headDmg, int bodyDmg, int legDmg, bool heavy)
    {
        if (aimCamera == null) return;
        bool tps = fpsController != null && fpsController.isThirdPerson;
        Ray ray = tps
            ? new Ray(transform.position + Vector3.up * 0.35f, aimCamera.transform.forward)
            : aimCamera.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
        RaycastHit[] hits = Physics.SphereCastAll(ray, heavy ? 0.46f : 0.36f, range, ~0, QueryTriggerInteraction.Ignore);
        if (hits.Length == 0) return;

        Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));

        for (int i = 0; i < hits.Length; i++)
        {
            Collider col = hits[i].collider;
            if (col == null) continue;

            HealthComponent targetHealth = col.GetComponentInParent<HealthComponent>();
            if (targetHealth != null && targetHealth == ownerHealth) continue;

            if (col is CharacterController && targetHealth != null && targetHealth.GetComponentInChildren<HitboxPart>() != null)
            {
                continue;
            }

            HitboxPart hitbox = col.GetComponent<HitboxPart>();
            HealthComponent resolvedTarget = (hitbox != null && hitbox.ownerHealth != null) ? hitbox.ownerHealth : targetHealth;
            if (resolvedTarget != null)
            {
                bool isHead = hitbox != null && hitbox.zone == HitZone.Head;
                int dmg = hitbox != null
                    ? (hitbox.zone == HitZone.Head ? headDmg : (hitbox.zone == HitZone.Legs ? legDmg : bodyDmg))
                    : bodyDmg;

                // ARKADAN TEK ATMA (Stealth Backstab): Botun arkasindan yakin dovus saldirisi!
                BotController targetBot = resolvedTarget.GetComponent<BotController>();
                if (targetBot != null && !targetBot.isPracticeDummy)
                {
                    Vector3 toBot = targetBot.transform.position - transform.position;
                    toBot.y = 0f;
                    if (toBot.sqrMagnitude > 0.01f && Vector3.Dot(targetBot.transform.forward, toBot.normalized) > 0.35f)
                    {
                        if (targetBot.isBoss)
                        {
                            dmg = Mathf.Max(dmg, 160);
                            if (gameManager != null) gameManager.TriggerPickupNotice("ARKADAN AĞIR DARBE!");
                        }
                        else
                        {
                            dmg = 999; // Tek atar!
                            isHead = true;
                            if (gameManager != null) gameManager.TriggerPickupNotice("ARKADAN TEK!");
                        }
                    }
                }

                ApplyMeleeImpact(resolvedTarget, dmg, isHead, hits[i].point);
                return;
            }

            SoundEffects.PlayHitBox(impactAudioSource, 0.45f);
            return;
        }
    }

    private void ApplyMeleeImpact(HealthComponent target, int dmg, bool headshot, Vector3 hitPoint)
    {
        HitReaction reaction = target.GetComponent<HitReaction>();
        if (reaction == null) reaction = target.gameObject.AddComponent<HitReaction>();
        reaction.TriggerHit();

        SpawnImpactSpark(hitPoint, new Color(1f, 0.65f, 0.25f), 0.15f);
        target.TakeDamage(dmg);
        SoundEffects.PlayPunchHit(impactAudioSource, 0.75f);

        if (crosshairUI != null)
        {
            if (headshot) crosshairUI.TriggerHeadshotFlash();
            else crosshairUI.TriggerHitFlash();
        }
        if (headshot && gameManager != null) gameManager.TriggerHeadshotNotice();
    }

    public void FireRanged()
    {
        if (aimCamera == null || !IsRangedWeapon || isReloading) return;

        int idx = (int)currentWeapon;
        if (magAmmoByWeapon[idx] <= 0)
        {
            if (ammoByWeapon[idx] > 0)
            {
                StartReload();
            }
            else
            {
                nextFireTime = Time.time + 0.22f;
                SoundEffects.PlayEmptyClick(shootAudioSource, 0.6f);
            }
            return;
        }

        float cd = 0.24f;
        float kickPitch = 1.35f, kickYaw = 0.4f;
        int headDmg = 100, bodyDmg = 34, legDmg = 16;

        switch (currentWeapon)
        {
            case WeaponType.AK47:
                cd = 0.115f;
                kickPitch = 1.05f;
                kickYaw = 0.65f;
                headDmg = 100;
                bodyDmg = 26;
                legDmg = 14;
                SoundEffects.PlayShoot(shootAudioSource, shootVolume);
                break;

            case WeaponType.Sniper:
                cd = 0.85f;
                kickPitch = 3.2f;
                kickYaw = 0.5f;
                headDmg = 100;
                bodyDmg = 100; // Sniper govdeden de tek atar!
                legDmg = 55;
                SoundEffects.PlaySniperShot(shootAudioSource, shootVolume * 1.1f);
                break;

            case WeaponType.Bow:
                float drawMult = 1f + bowDrawProgress * 0.85f;
                cd = 0.52f;
                kickPitch = 0.55f;
                kickYaw = 0.12f;
                headDmg = 100;
                bodyDmg = Mathf.RoundToInt(55 * drawMult);
                legDmg = Mathf.RoundToInt(28 * drawMult);
                bowDrawProgress = 0f;
                SoundEffects.PlayBowShot(shootAudioSource, shootVolume * (0.75f + drawMult * 0.2f));
                break;

            default: // Pistol
                SoundEffects.PlayShoot(shootAudioSource, shootVolume);
                break;
        }

        magAmmoByWeapon[idx]--;
        nextFireTime = Time.time + cd;

        if (thirdPersonAnimator != null) thirdPersonAnimator.TriggerAttackAnim();
        if (weaponSway != null) weaponSway.TriggerRecoil();
        if (fpsController != null) fpsController.AddRecoilKick(kickPitch, kickYaw);
        if (crosshairUI != null) crosshairUI.TriggerShotExpand();

        // Sarjor bittiyse (veya yayda her oktan sonra) otomatik reload baslat!
        if (magAmmoByWeapon[idx] <= 0 && ammoByWeapon[idx] > 0)
        {
            StartReload();
        }

        if (muzzleFlashObj != null && currentWeapon != WeaponType.Bow && !isSniperScoped)
        {
            muzzleFlashObj.transform.localScale = Vector3.one * UnityEngine.Random.Range(0.09f, 0.15f);
            muzzleFlashObj.SetActive(true);
            muzzleFlashEndTime = Time.time + 0.045f;
        }

        Ray ray = aimCamera.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
        RaycastHit[] hits = Physics.RaycastAll(ray, maxRange, ~0, QueryTriggerInteraction.Ignore);

        if (hits.Length == 0)
        {
            if (currentWeapon == WeaponType.Bow)
            {
                SpawnArrowStreak(ray.origin + ray.direction * 0.6f, ray.origin + ray.direction * 35f);
            }
            return;
        }

        Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));

        for (int i = 0; i < hits.Length; i++)
        {
            Collider col = hits[i].collider;
            if (col == null) continue;

            HealthComponent targetHealth = col.GetComponentInParent<HealthComponent>();
            if (targetHealth != null && targetHealth == ownerHealth) continue;

            if (col is CharacterController && targetHealth != null && targetHealth.GetComponentInChildren<HitboxPart>() != null)
            {
                continue;
            }

            if (currentWeapon == WeaponType.Bow)
            {
                SpawnArrowStreak(ray.origin + ray.direction * 0.5f, hits[i].point);
            }

            HitboxPart hitbox = col.GetComponent<HitboxPart>();
            if (hitbox != null && hitbox.ownerHealth != null)
            {
                int dmg = hitbox.zone == HitZone.Head ? headDmg
                        : (hitbox.zone == HitZone.Legs ? legDmg : bodyDmg);
                ApplyEnemyHit(hitbox.ownerHealth, dmg, hitbox.zone == HitZone.Head, hits[i].point);
                return;
            }

            if (targetHealth != null)
            {
                ApplyEnemyHit(targetHealth, bodyDmg, false, hits[i].point);
                return;
            }

            if (col.name.StartsWith("Siper_") || col.name.StartsWith("Cali_"))
            {
                SpawnImpactSpark(hits[i].point, new Color(0.95f, 0.72f, 0.35f), 0.11f);
                SoundEffects.PlayHitBox(impactAudioSource, surfaceVolume);
            }
            else if (col.name.StartsWith("Duvar_"))
            {
                SpawnImpactSpark(hits[i].point, new Color(0.85f, 0.9f, 1f), 0.10f);
                SoundEffects.PlayHitWall(impactAudioSource, surfaceVolume);
            }
            else
            {
                SpawnImpactSpark(hits[i].point, new Color(0.65f, 0.68f, 0.72f), 0.09f);
                SoundEffects.PlayHitGround(impactAudioSource, surfaceVolume);
            }

            return;
        }
    }

    private void SpawnArrowStreak(Vector3 from, Vector3 to)
    {
        Vector3 delta = to - from;
        float len = delta.magnitude;
        if (len < 0.2f) return;

        GameObject arrow = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        arrow.name = "OkIzi";
        arrow.transform.position = from + delta * 0.5f;
        arrow.transform.rotation = Quaternion.LookRotation(delta.normalized) * Quaternion.Euler(90f, 0f, 0f);
        arrow.transform.localScale = new Vector3(0.025f, Mathf.Min(len * 0.5f, 0.55f), 0.025f);

        Collider col = arrow.GetComponent<Collider>();
        if (col != null) Destroy(col);
        Renderer r = arrow.GetComponent<Renderer>();
        if (r != null && accentCyanMat != null)
        {
            r.sharedMaterial = accentCyanMat;
            r.shadowCastingMode = ShadowCastingMode.Off;
        }
        Destroy(arrow, 0.35f);
    }

    private void ApplyEnemyHit(HealthComponent targetHealth, int damageAmount, bool isHeadshot, Vector3 hitPoint)
    {
        HitReaction reaction = targetHealth.GetComponent<HitReaction>();
        if (reaction == null) reaction = targetHealth.gameObject.AddComponent<HitReaction>();
        reaction.TriggerHit();

        Color sparkColor = isHeadshot ? new Color(1f, 0.85f, 0.15f) : new Color(1f, 0.35f, 0.25f);
        SpawnImpactSpark(hitPoint, sparkColor, isHeadshot ? 0.22f : 0.15f);

        targetHealth.TakeDamage(damageAmount);

        if (isHeadshot)
        {
            SoundEffects.PlayHeadshot(impactAudioSource, 0.85f);
            if (crosshairUI != null) crosshairUI.TriggerHeadshotFlash();
            if (gameManager != null) gameManager.TriggerHeadshotNotice();
        }
        else
        {
            SoundEffects.PlayHitCharacter(impactAudioSource, hitVolume);
            if (crosshairUI != null) crosshairUI.TriggerHitFlash();
        }
    }

    private void SpawnImpactSpark(Vector3 point, Color color, float size)
    {
        GameObject spark = GameObject.CreatePrimitive(PrimitiveType.Cube);
        spark.name = "ImpactSpark";
        spark.transform.position = point;
        spark.transform.rotation = UnityEngine.Random.rotation;
        spark.transform.localScale = Vector3.one * size;

        Collider col = spark.GetComponent<Collider>();
        if (col != null) Destroy(col);

        Renderer rend = spark.GetComponent<Renderer>();
        if (rend != null)
        {
            if (cachedSparkMat != null) rend.sharedMaterial = cachedSparkMat;
            MaterialPropertyBlock mpb = new MaterialPropertyBlock();
            mpb.SetColor("_BaseColor", color);
            mpb.SetColor("_Color", color);
            rend.SetPropertyBlock(mpb);
            rend.shadowCastingMode = ShadowCastingMode.Off;
        }

        Destroy(spark, 0.08f);
    }
}
