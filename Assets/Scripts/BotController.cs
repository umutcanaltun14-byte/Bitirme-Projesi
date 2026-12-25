using System;
using UnityEngine;
using UnityEngine.Rendering;

public enum BotDifficulty
{
    Easy,
    Medium,
    Hard
}

public enum BotAlertState
{
    Patrol,
    Suspicious,
    Alert
}

public enum BotWeaponType
{
    Fists,
    Knife,
    Bat,
    Pistol,
    AK47,
    Sniper,
    Bow,
    Minigun,
    SamuraiBoss,
    HellDemon
}

[RequireComponent(typeof(CharacterController))]
public class BotController : MonoBehaviour
{
    [Header("Baglantilar")]
    public Transform targetPlayer;
    public FirstPersonController playerFps;
    public HealthComponent targetHealth;
    public HealthComponent ownHealth;
    public DuelGameManager gameManager;
    public Transform muzzlePoint;

    [Header("Hareket Ayarlari")]
    public float moveSpeed = 3.6f;
    public float turnSpeed = 7f;
    public float preferredMinRange = 7f;
    public float preferredMaxRange = 18f;
    public float gravity = -20f;
    public Vector2 boundsMin = new Vector2(-26f, -24f);
    public Vector2 boundsMax = new Vector2(26f, 26f);

    [Header("Devriye & One Gelip Etrafi Tarama")]
    public bool enablePatrol = true;
    public Vector3 patrolPointA = new Vector3(-6f, 1f, 12f);
    public Vector3 patrolPointB = new Vector3(6f, 1f, 12f);
    public Vector3 patrolPeekPoint = new Vector3(0f, 1f, 8f);
    public Vector3 guardLookDirection = new Vector3(0f, 0f, -1f);
    public float patrolSpeed = 2.8f;
    public float patrolWaitTime = 1.0f;
    public float peekScanDuration = 2.0f;

    [Header("Uzun Menzilli Gorus & Gizlilik")]
    public float visionRange = 26f;              // Eskiden 13m idi -> 2 katina (26m+) cikarildi!
    public float visionHalfAngle = 44f;          // 88 derece genis dogal gorus konisi
    public float verticalVisionHalfAngle = 34f;  // Ust teras ve merdivenleri de gorur
    public float suspicionTriggerTime = 0.25f;
    public float suspiciousFocusDuration = 2.0f;
    public float confirmAlertTime = 0.55f;
    public float loseTargetDuration = 3.8f;

    [Header("Poligon / Deneme Hedefi & Boss Modu")]
    public bool isPracticeDummy = false;
    public bool dummyMoves = false;
    public float dummyRespawnDelay = 2.5f;
    public bool isBoss = false;
    public bool bossUsesDropEntrance = false;
    public Vector3 bossArenaCenter;
    public float bossArenaTriggerRadius = 18f;
    public float sprintHearingRange = 15.5f;

    public bool IsBossActiveInCombat => !isBoss || !bossUsesDropEntrance || bossEncounterStarted;

    [Header("Silah & Saldiri Ayarlari")]
    public BotWeaponType weaponType = BotWeaponType.Fists;
    public bool hasWeapon = false;
    public BotDifficulty currentDifficulty = BotDifficulty.Medium;
    public float reactionTime = 0.45f;
    public float fireCooldown = 1.05f;
    public float aimSpreadDegrees = 6.5f;
    public int damage = 34;
    public float maxRange = 75f;
    public float meleeRange = 2.25f;
    public float meleeCooldown = 0.95f;
    public int meleeDamage = 20;

    public BotAlertState AlertState { get; private set; } = BotAlertState.Patrol;

    private CharacterController controller;
    private AudioSource audioSource;
    private GameObject muzzleFlashObj;
    private Material cachedFlashMat;
    private Material cachedBossRedMat;
    private GameObject samuraiTelegraphRing;
    private bool bossEncounterStarted;
    private bool bossDroppingFromSky;
    private float bossDropTargetY;
    private float bossDashTrailTimer;
    private Vector3 initialLocalScale = Vector3.one;

    private Vector3 startPosition;
    private Quaternion startRotation;
    private Transform headTransform;
    private Transform leftArmPivot;
    private Transform rightArmPivot;
    private Transform leftLegPivot;
    private Transform rightLegPivot;
    private Transform leftWingPivot;
    private Transform rightWingPivot;
    private Quaternion headBaseRot = Quaternion.identity;
    private Quaternion leftArmBaseRot = Quaternion.identity;
    private Quaternion rightArmBaseRot = Quaternion.identity;
    private Quaternion leftLegBaseRot = Quaternion.identity;
    private Quaternion rightLegBaseRot = Quaternion.identity;
    private Quaternion leftWingBaseRot = Quaternion.identity;
    private Quaternion rightWingBaseRot = Quaternion.identity;
    private float botWalkCycle;
    private float leftPunchAnim;
    private float rightPunchAnim;
    private float gunRecoilAnim;
    private float batSwingAnim;
    private bool nextBotPunchRight = true;
    private float scratchPhase;
    private float verticalVelocity;
    private float strafeDir = 1f;
    private float nextStrafeChangeTime;
    private float sightTimer;
    private float nextFireTime;
    private float muzzleFlashEndTime;

    private int patrolStep;
    private float patrolWaitTimer;
    private float spotTimer;
    private float suspiciousTimer;
    private float confirmTimer;
    private float lostSightTimer;
    private Vector3 lastSeenPosition;
    private int lastKnownHealth;

    private bool isDying;
    private float deathAnimTimer;
    private float dummyRespawnTimer;
    private Vector3[] sceneStairNodes;

    // Boss ozel yetenek zamanlayicilari (Minigun / Samuray Kilic Ustasi / Kizil Seytan Melek)
    private float bossBurstTimer;
    private float bossCooldownTimer;

    // Samuray Kilic Ustasi 3 ozel yetenegi (1: Yatay Kilic Dalgasi, 2: Yere Kilic Darbesi, 3: Golge Dash Kesigi)
    private float samuraiDashPrepTimer;
    private float samuraiDashTimer;
    private float samuraiNextAbilityTime;
    private int samuraiAbilityCycle;
    private int samuraiDashCount;
    private bool samuraiTrackingDash;
    private float samuraiSlashPrepTimer;
    private bool samuraiNextSlashHigh;
    private float samuraiSlamPrepTimer;
    private float samuraiSlamFollowTimer;
    private Vector3 samuraiDashDir;

    // Kizil Seytan Melek 3 ozel yetenegi (1: 3 Kizil Guc Topu, 2: Mizrak Isini, 3: Gokten Mizrak Sok Dalgasi)
    private float demonHoverPhase;
    private float demonNextAbilityTime;
    private int demonAbilityCycle;
    private float demonCastPrepTimer;
    private int demonActiveCastType; // 0: Orbs, 1: Beam, 2: DiveWave
    private float demonBeamFireTimer;
    private GameObject demonWarningBeam;

    private bool IsRangedWeapon =>
        weaponType == BotWeaponType.Pistol ||
        weaponType == BotWeaponType.AK47 ||
        weaponType == BotWeaponType.Sniper ||
        weaponType == BotWeaponType.Bow ||
        weaponType == BotWeaponType.Minigun ||
        weaponType == BotWeaponType.HellDemon ||
        (hasWeapon && weaponType == BotWeaponType.Fists);

    void Awake()
    {
        controller = GetComponent<CharacterController>();
        if (controller != null) controller.stepOffset = 0.42f;
        startPosition = transform.position;
        startRotation = transform.rotation;
        initialLocalScale = transform.localScale;
        if (bossArenaCenter == Vector3.zero) bossArenaCenter = startPosition;

        if (hasWeapon && weaponType == BotWeaponType.Fists)
        {
            weaponType = BotWeaponType.Pistol;
        }

        if (gameManager == null) gameManager = FindAnyObjectByType<DuelGameManager>();
        if (ownHealth == null) ownHealth = GetComponent<HealthComponent>();
        if (ownHealth != null) lastKnownHealth = ownHealth.maxHealth;
        if (playerFps == null && targetPlayer != null) playerFps = targetPlayer.GetComponent<FirstPersonController>();
        if (playerFps == null) playerFps = FindAnyObjectByType<FirstPersonController>();

        headTransform = FindChildRecursive(transform, "Kafa");
        leftLegPivot = FindChildRecursive(transform, "SolBacak");
        rightLegPivot = FindChildRecursive(transform, "SagBacak");
        leftWingPivot = FindChildRecursive(transform, "SolKanat");
        rightWingPivot = FindChildRecursive(transform, "SagKanat");

        audioSource = GetComponent<AudioSource>();
        if (audioSource == null) audioSource = gameObject.AddComponent<AudioSource>();
        audioSource.playOnAwake = false;
        audioSource.spatialBlend = 0.85f;
        audioSource.minDistance = 5f;
        audioSource.maxDistance = 42f;

        EnsureBotArms();
        CacheBoneBaseRotations();
        EnsureBotHandWeaponModels();
        SetupMuzzleFlash();
        EnsureVisionCone();
        CacheStairNodes();
        UpdateBotWeaponVisual();
        ApplyDifficulty(currentDifficulty);
        PickNextStrafe();
    }

    private void CacheBoneBaseRotations()
    {
        if (headTransform != null) headBaseRot = headTransform.localRotation;
        if (leftArmPivot != null) leftArmBaseRot = leftArmPivot.localRotation;
        if (rightArmPivot != null) rightArmBaseRot = rightArmPivot.localRotation;
        if (leftLegPivot != null) leftLegBaseRot = leftLegPivot.localRotation;
        if (rightLegPivot != null) rightLegBaseRot = rightLegPivot.localRotation;
        if (leftWingPivot != null) leftWingBaseRot = leftWingPivot.localRotation;
        if (rightWingPivot != null) rightWingBaseRot = rightWingPivot.localRotation;
    }

    private static Quaternion ApplyUnityDelta(Quaternion baseRot, float pitchX, float yawY, float rollZ)
    {
        return Quaternion.Euler(pitchX, yawY, rollZ) * baseRot;
    }

    private int ScaleBossSkillDamage(int baseMediumDmg)
    {
        if (currentDifficulty == BotDifficulty.Easy) return Mathf.Max(4, Mathf.RoundToInt(baseMediumDmg * 0.50f));
        if (currentDifficulty == BotDifficulty.Hard) return Mathf.RoundToInt(baseMediumDmg * 1.30f);
        return baseMediumDmg;
    }

    private void CacheStairNodes()
    {
        Transform map = GameObject.Find("ParkurHaritasi")?.transform;
        if (map == null) return;
        System.Collections.Generic.List<Vector3> pts = new System.Collections.Generic.List<Vector3>();
        for (int i = 0; i < map.childCount; i++)
        {
            Transform child = map.GetChild(i);
            if (child.name.StartsWith("Merdiven_") && child.childCount > 0)
            {
                // Ilk basamak (alt giris) ve son basamak (ust cikis)
                pts.Add(child.GetChild(0).position);
                pts.Add(child.GetChild(Mathf.Max(0, child.childCount - 3)).position);
            }
        }
        sceneStairNodes = pts.ToArray();
    }

    void OnDestroy()
    {
        if (cachedFlashMat != null) Destroy(cachedFlashMat);
        if (cachedBossRedMat != null) Destroy(cachedBossRedMat);
    }

    private Material GetBossRedMat()
    {
        if (cachedBossRedMat == null)
        {
            Shader sh = Shader.Find("Universal Render Pipeline/Unlit");
            if (sh == null) sh = Shader.Find("Sprites/Default");
            cachedBossRedMat = new Material(sh);
            Color c = new Color(1.0f, 0.08f, 0.08f, 0.95f);
            cachedBossRedMat.color = c;
            if (cachedBossRedMat.HasProperty("_BaseColor")) cachedBossRedMat.SetColor("_BaseColor", c);
            if (cachedBossRedMat.HasProperty("_EmissionColor"))
            {
                cachedBossRedMat.EnableKeyword("_EMISSION");
                cachedBossRedMat.SetColor("_EmissionColor", c * 4.5f);
            }
        }
        return cachedBossRedMat;
    }

    private void SetBossVisibleAndSolid(bool visible)
    {
        Renderer[] rends = GetComponentsInChildren<Renderer>(true);
        for (int i = 0; i < rends.Length; i++)
        {
            if (rends[i] != null && (muzzleFlashObj == null || rends[i].gameObject != muzzleFlashObj))
            {
                rends[i].enabled = visible;
            }
        }
        Collider[] cols = GetComponentsInChildren<Collider>(true);
        for (int i = 0; i < cols.Length; i++)
        {
            if (cols[i] != null && !(cols[i] is CharacterController))
            {
                cols[i].enabled = visible;
            }
        }
        if (controller != null) controller.enabled = visible;
    }

    private void EnsureSamuraiTelegraphRing()
    {
        if (samuraiTelegraphRing != null) return;
        samuraiTelegraphRing = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        samuraiTelegraphRing.name = "SamuraiDashTelegraph";
        samuraiTelegraphRing.transform.SetParent(transform, false);
        samuraiTelegraphRing.transform.localPosition = new Vector3(0f, -0.95f, 0f);
        samuraiTelegraphRing.transform.localScale = new Vector3(2.8f, 0.04f, 2.8f);
        Collider c = samuraiTelegraphRing.GetComponent<Collider>();
        if (c != null) Destroy(c);
        Renderer r = samuraiTelegraphRing.GetComponent<Renderer>();
        if (r != null)
        {
            r.sharedMaterial = GetBossRedMat();
            r.shadowCastingMode = ShadowCastingMode.Off;
        }
        samuraiTelegraphRing.SetActive(false);
    }

    private void EnsureVisionCone()
    {
        // Gorus konisi artik oyuncuya gorunmuyor (gizli); varsa eskilerini temizle
        BotVisionCone[] oldCones = GetComponentsInChildren<BotVisionCone>(true);
        for (int i = 0; i < oldCones.Length; i++)
        {
            if (oldCones[i] != null) Destroy(oldCones[i].gameObject);
        }
    }

    private void EnsureBotArms()
    {
        leftArmPivot = FindChildRecursive(transform, "SolKol");
        rightArmPivot = FindChildRecursive(transform, "SagKol");
        if (leftArmPivot != null && rightArmPivot != null) return;

        Material armMat = null;
        Transform body = transform.Find("Govde");
        if (body != null)
        {
            Renderer br = body.GetComponent<Renderer>();
            if (br != null) armMat = br.sharedMaterial;
        }

        if (leftArmPivot == null) leftArmPivot = CreateRuntimeArm("SolKol", new Vector3(-0.48f, 0.28f, 0.05f), armMat);
        if (rightArmPivot == null) rightArmPivot = CreateRuntimeArm("SagKol", new Vector3(0.48f, 0.28f, 0.05f), armMat);
    }

    private Transform CreateRuntimeArm(string name, Vector3 shoulderLocalPos, Material mat)
    {
        GameObject pivot = new GameObject(name);
        pivot.transform.SetParent(transform, false);
        pivot.transform.localPosition = shoulderLocalPos;

        GameObject armMesh = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        armMesh.name = "KolMesh";
        armMesh.transform.SetParent(pivot.transform, false);
        armMesh.transform.localPosition = new Vector3(0f, -0.24f, 0.06f);
        armMesh.transform.localScale = new Vector3(0.18f, 0.26f, 0.18f);
        Collider ac = armMesh.GetComponent<Collider>();
        if (ac != null) Destroy(ac);
        Renderer ar = armMesh.GetComponent<Renderer>();
        if (ar != null && mat != null) ar.sharedMaterial = mat;

        GameObject fist = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        fist.name = "Eldiven";
        fist.transform.SetParent(pivot.transform, false);
        fist.transform.localPosition = new Vector3(0f, -0.54f, 0.14f);
        fist.transform.localScale = new Vector3(0.26f, 0.24f, 0.26f);
        Collider fc = fist.GetComponent<Collider>();
        if (fc != null) Destroy(fc);
        Renderer fr = fist.GetComponent<Renderer>();
        if (fr != null && mat != null) fr.sharedMaterial = mat;

        return pivot.transform;
    }

    private void EnsureBotHandWeaponModels()
    {
        // Blender Boss modellerinin kendi ozel silahlari (6 namlulu Minigun, Odachi Katana, Altin Mizrak) ve MuzzlePoint'leri vardir — ASLA ezme!
        if (isBoss || weaponType == BotWeaponType.Minigun || weaponType == BotWeaponType.SamuraiBoss || weaponType == BotWeaponType.HellDemon) return;
        if (rightArmPivot == null || weaponType == BotWeaponType.Fists) return;

        string expectedName = "BotWeapon_" + weaponType;
        if (FindChildRecursive(rightArmPivot, expectedName) != null) return;

        // Eger sahne kurucusundan gelen BotSilah / BotSopa yoksa ilgili 3D silah modelini sag ele otomatik tak
        if (weaponType == BotWeaponType.Pistol && FindChildRecursive(rightArmPivot, "BotSilah") != null) return;
        if (weaponType == BotWeaponType.Bat && FindChildRecursive(rightArmPivot, "BotSopa") != null) return;

        Shader lit = Shader.Find("Universal Render Pipeline/Lit");
        if (lit == null) lit = Shader.Find("Standard");
        Material dark = new Material(lit) { color = new Color(0.15f, 0.17f, 0.22f) };
        if (dark.HasProperty("_BaseColor")) dark.SetColor("_BaseColor", dark.color);
        Material wood = new Material(lit) { color = new Color(0.52f, 0.32f, 0.16f) };
        if (wood.HasProperty("_BaseColor")) wood.SetColor("_BaseColor", wood.color);
        Material silver = new Material(lit) { color = new Color(0.84f, 0.88f, 0.95f) };
        if (silver.HasProperty("_BaseColor")) silver.SetColor("_BaseColor", silver.color);

        WeaponType mapped = MapToPlayerWeaponType(weaponType);
        Transform mountHost = FindChildRecursive(rightArmPivot, "RightHandMount");
        if (mountHost == null) mountHost = rightArmPivot;
        GameObject built = HitscanWeapon.BuildWeaponSilhouette(mapped, mountHost, dark, dark, wood, silver, silver);
        built.name = expectedName;
        if (mountHost == rightArmPivot)
        {
            built.transform.localPosition = new Vector3(0f, -0.60f, 0.22f);
            built.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        }
        else
        {
            built.transform.localPosition = Vector3.zero;
            built.transform.localRotation = Quaternion.identity;
        }
        built.transform.localScale = Vector3.one * 1.15f;

        Transform mp = FindChildRecursive(built.transform, "MuzzlePoint");
        if (mp != null) muzzlePoint = mp;
    }

    private static WeaponType MapToPlayerWeaponType(BotWeaponType bwt)
    {
        switch (bwt)
        {
            case BotWeaponType.Knife: return WeaponType.Knife;
            case BotWeaponType.Bat: return WeaponType.Bat;
            case BotWeaponType.AK47: return WeaponType.AK47;
            case BotWeaponType.Sniper: return WeaponType.Sniper;
            case BotWeaponType.Bow: return WeaponType.Bow;
            default: return WeaponType.Pistol;
        }
    }

    private void UpdateBotWeaponVisual()
    {
        Transform pistol = FindChildRecursive(transform, "BotSilah");
        if (pistol != null) pistol.gameObject.SetActive(weaponType == BotWeaponType.Pistol);

        Transform bat = FindChildRecursive(transform, "BotSopa");
        if (bat != null) bat.gameObject.SetActive(weaponType == BotWeaponType.Bat);
    }

    private static Transform FindChildRecursive(Transform parent, string name)
    {
        if (parent == null) return null;
        for (int i = 0; i < parent.childCount; i++)
        {
            Transform child = parent.GetChild(i);
            if (child.name == name) return child;
            Transform found = FindChildRecursive(child, name);
            if (found != null) return found;
        }
        return null;
    }

    public void ApplyDifficulty(BotDifficulty difficulty)
    {
        currentDifficulty = difficulty;

        switch (difficulty)
        {
            case BotDifficulty.Easy:
                moveSpeed = 3.0f;
                turnSpeed = 5.4f;
                reactionTime = 0.62f;
                fireCooldown = 1.32f;
                meleeCooldown = 1.18f;
                meleeDamage = 14;
                damage = 16;
                aimSpreadDegrees = 6.8f; // Kolay bot da gercekci sekilde fark eder ve isabet ettirir!
                sprintHearingRange = 12.0f;
                suspicionTriggerTime = 0.30f;
                confirmAlertTime = 0.62f;
                break;

            case BotDifficulty.Medium:
                moveSpeed = 3.7f;
                turnSpeed = 7.2f;
                reactionTime = 0.42f;
                fireCooldown = 1.05f;
                meleeCooldown = 0.96f;
                meleeDamage = 20;
                damage = 22;
                aimSpreadDegrees = 4.2f;
                sprintHearingRange = 15.5f;
                suspicionTriggerTime = 0.22f;
                confirmAlertTime = 0.48f;
                break;

            case BotDifficulty.Hard:
                moveSpeed = 4.5f;
                turnSpeed = 9.4f;
                reactionTime = 0.26f;
                fireCooldown = 0.85f;
                meleeCooldown = 0.78f;
                meleeDamage = 26;
                damage = 30;
                aimSpreadDegrees = 2.4f;
                sprintHearingRange = 20.0f;
                suspicionTriggerTime = 0.15f;
                confirmAlertTime = 0.34f;
                break;
        }

        // Silah turune gore menzil, atis hizi ve gorus mesafesi ozellestirmesi
        switch (weaponType)
        {
            case BotWeaponType.Knife:
                meleeRange = 2.15f;
                meleeCooldown *= 0.68f;
                moveSpeed *= 1.18f;
                break;

            case BotWeaponType.Bat:
                meleeRange = 2.75f;
                meleeDamage = Mathf.RoundToInt(meleeDamage * 1.25f);
                break;

            case BotWeaponType.AK47:
                fireCooldown *= 0.36f;
                damage = Mathf.Max(11, Mathf.RoundToInt(damage * 0.56f));
                aimSpreadDegrees *= 1.22f;
                visionRange = Mathf.Max(visionRange, 28f);
                break;

            case BotWeaponType.Sniper:
                fireCooldown *= 1.95f;
                damage = Mathf.RoundToInt(damage * 1.65f);
                aimSpreadDegrees *= 0.42f;
                preferredMinRange = 14f;
                preferredMaxRange = 28f;
                visionRange = Mathf.Max(visionRange, 34f);
                break;

            case BotWeaponType.Bow:
                fireCooldown *= 1.22f;
                damage = Mathf.RoundToInt(damage * 1.20f);
                aimSpreadDegrees *= 0.76f;
                visionRange = Mathf.Max(visionRange, 28f);
                break;

            case BotWeaponType.Minigun:
                fireCooldown = difficulty == BotDifficulty.Easy ? 0.16f : (difficulty == BotDifficulty.Hard ? 0.11f : 0.13f);
                damage = difficulty == BotDifficulty.Easy ? 4 : (difficulty == BotDifficulty.Hard ? 10 : 7); // Kolay modda daha az vurur, ama can havuzu cok yuksek!
                aimSpreadDegrees = difficulty == BotDifficulty.Hard ? 4.2f : (difficulty == BotDifficulty.Easy ? 8.5f : 6.0f);
                moveSpeed *= 0.62f;
                preferredMinRange = 9f;
                preferredMaxRange = 26f;
                visionRange = Mathf.Max(visionRange, 38f);
                break;

            case BotWeaponType.HellDemon:
                fireCooldown = difficulty == BotDifficulty.Easy ? 0.18f : (difficulty == BotDifficulty.Hard ? 0.12f : 0.14f);
                damage = difficulty == BotDifficulty.Easy ? 5 : (difficulty == BotDifficulty.Hard ? 12 : 9);
                aimSpreadDegrees = difficulty == BotDifficulty.Hard ? 4.0f : (difficulty == BotDifficulty.Easy ? 7.8f : 5.5f);
                moveSpeed *= 1.15f;
                preferredMinRange = 10f;
                preferredMaxRange = 26f;
                visionRange = Mathf.Max(visionRange, 40f);
                break;

            case BotWeaponType.SamuraiBoss:
                meleeRange = 3.15f;
                meleeCooldown = difficulty == BotDifficulty.Easy ? 0.85f : (difficulty == BotDifficulty.Hard ? 0.62f : 0.72f);
                meleeDamage = difficulty == BotDifficulty.Easy ? 14 : (difficulty == BotDifficulty.Hard ? 36 : 26);
                moveSpeed *= 1.32f;
                visionRange = Mathf.Max(visionRange, 34f);
                break;
        }
    }

    public static string GetDifficultyLabel(BotDifficulty difficulty)
    {
        switch (difficulty)
        {
            case BotDifficulty.Easy: return "Kolay";
            case BotDifficulty.Medium: return "Orta";
            case BotDifficulty.Hard: return "Zor";
            default: return "Orta";
        }
    }

    private void SetupMuzzleFlash()
    {
        if (muzzlePoint == null) muzzlePoint = FindChildRecursive(transform, "MuzzlePoint");
        if (muzzlePoint == null) return;

        muzzleFlashObj = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        muzzleFlashObj.name = "BotMuzzleFlash";
        muzzleFlashObj.transform.SetParent(muzzlePoint, false);
        muzzleFlashObj.transform.localPosition = Vector3.zero;
        muzzleFlashObj.transform.localScale = Vector3.one * 0.20f;

        Collider col = muzzleFlashObj.GetComponent<Collider>();
        if (col != null) Destroy(col);

        Renderer rend = muzzleFlashObj.GetComponent<Renderer>();
        if (rend != null)
        {
            cachedFlashMat = new Material(rend.sharedMaterial);
            Color flashCol = isBoss ? new Color(1f, 0.08f, 0.08f) : new Color(1f, 0.55f, 0.15f);
            if (cachedFlashMat.HasProperty("_BaseColor")) cachedFlashMat.SetColor("_BaseColor", flashCol);
            if (cachedFlashMat.HasProperty("_Color")) cachedFlashMat.SetColor("_Color", flashCol);
            if (cachedFlashMat.HasProperty("_EmissionColor"))
            {
                cachedFlashMat.EnableKeyword("_EMISSION");
                cachedFlashMat.SetColor("_EmissionColor", flashCol * (isBoss ? 4.5f : 3f));
            }
            rend.sharedMaterial = cachedFlashMat;
            rend.shadowCastingMode = ShadowCastingMode.Off;
        }
        if (isBoss) muzzleFlashObj.transform.localScale = Vector3.one * 0.36f;

        muzzleFlashObj.SetActive(false);
    }

    public void ResetBot()
    {
        isDying = false;
        deathAnimTimer = 0f;
        dummyRespawnTimer = 0f;
        bossBurstTimer = 2.2f;
        bossCooldownTimer = 0f;
        samuraiDashPrepTimer = 0f;
        samuraiDashTimer = 0f;
        samuraiNextAbilityTime = Time.time + 1.6f;
        samuraiAbilityCycle = 0;
        samuraiDashCount = 0;
        samuraiTrackingDash = false;
        samuraiSlashPrepTimer = 0f;
        samuraiSlamPrepTimer = 0f;
        samuraiSlamFollowTimer = 0f;
        demonNextAbilityTime = Time.time + 1.8f;
        demonAbilityCycle = 0;
        demonCastPrepTimer = 0f;
        demonBeamFireTimer = 0f;
        if (demonWarningBeam != null) Destroy(demonWarningBeam);
        AlertState = BotAlertState.Patrol;
        sightTimer = 0f;
        nextFireTime = Time.time + 0.6f;
        verticalVelocity = 0f;
        patrolStep = 1;
        patrolWaitTimer = 0f;
        spotTimer = 0f;
        suspiciousTimer = 0f;
        confirmTimer = 0f;
        lostSightTimer = 0f;
        leftPunchAnim = 0f;
        rightPunchAnim = 0f;
        gunRecoilAnim = 0f;
        batSwingAnim = 0f;
        if (ownHealth != null) lastKnownHealth = ownHealth.maxHealth;
        if (muzzleFlashObj != null) muzzleFlashObj.SetActive(false);
        if (samuraiTelegraphRing != null) samuraiTelegraphRing.SetActive(false);
        if (headTransform != null) headTransform.localRotation = headBaseRot;
        transform.localScale = initialLocalScale;

        bossEncounterStarted = !isBoss || !bossUsesDropEntrance;
        bossDroppingFromSky = false;
        bossDashTrailTimer = 0f;

        if (isBoss && bossUsesDropEntrance)
        {
            SetBossVisibleAndSolid(false);
            transform.position = startPosition + Vector3.up * 26f;
            transform.rotation = startRotation;
        }
        else
        {
            SetBossVisibleAndSolid(true);
            if (controller != null) controller.enabled = false;
            transform.position = startPosition;
            transform.rotation = startRotation;
            if (controller != null) controller.enabled = true;
            if (isBoss) AlertState = BotAlertState.Alert;
        }

        PickNextStrafe();
    }

    public void TriggerDeathSequence()
    {
        if (isDying) return;
        isDying = true;
        deathAnimTimer = 0.52f;
        AlertState = BotAlertState.Patrol;
        if (muzzleFlashObj != null) muzzleFlashObj.SetActive(false);

        Collider[] cols = GetComponentsInChildren<Collider>(true);
        for (int i = 0; i < cols.Length; i++)
        {
            if (!(cols[i] is CharacterController)) cols[i].enabled = false;
        }
        if (controller != null) controller.enabled = false;

        SoundEffects.PlayBotDefeat(audioSource, 0.72f);
        SpawnDefeatBurst();
    }

    private void SpawnDefeatBurst()
    {
        Vector3 center = transform.position + Vector3.up * 0.35f;
        for (int i = 0; i < 8; i++)
        {
            GameObject shard = GameObject.CreatePrimitive(PrimitiveType.Cube);
            shard.name = "BotDefeatShard";
            shard.transform.position = center + UnityEngine.Random.insideUnitSphere * 0.35f;
            shard.transform.rotation = UnityEngine.Random.rotation;
            shard.transform.localScale = Vector3.one * UnityEngine.Random.Range(0.14f, 0.24f);
            Collider c = shard.GetComponent<Collider>();
            if (c != null) Destroy(c);

            Renderer r = shard.GetComponent<Renderer>();
            if (r != null)
            {
                if (cachedFlashMat != null) r.sharedMaterial = cachedFlashMat;
                r.shadowCastingMode = ShadowCastingMode.Off;
            }
            Rigidbody rb = shard.AddComponent<Rigidbody>();
            rb.AddForce((UnityEngine.Random.onUnitSphere + Vector3.up * 0.9f) * UnityEngine.Random.Range(3.5f, 6.5f), ForceMode.VelocityChange);
            Destroy(shard, 0.55f);
        }
    }

    private Vector3 GetPlayerTargetPoint()
    {
        // Eger oyuncu Ctrl ile egildiyse gercek alcalmis kamera/goz yuksekligini hedef al (alçak çalı/siper arkasi tam gizlilik!)
        if (playerFps != null)
        {
            return playerFps.EyeWorldPosition - Vector3.up * 0.12f;
        }
        return targetPlayer != null ? (targetPlayer.position + Vector3.up * 0.35f) : transform.position;
    }

    void Update()
    {
        if (muzzleFlashObj != null && muzzleFlashObj.activeSelf && Time.time >= muzzleFlashEndTime)
        {
            muzzleFlashObj.SetActive(false);
        }

        if (dummyRespawnTimer > 0f)
        {
            dummyRespawnTimer -= Time.deltaTime;
            if (dummyRespawnTimer <= 0f)
            {
                Renderer[] rends = GetComponentsInChildren<Renderer>(true);
                for (int i = 0; i < rends.Length; i++) rends[i].enabled = true;
                if (ownHealth != null) ownHealth.ResetHealth();
                ResetBot();
            }
            return;
        }

        if (isDying)
        {
            deathAnimTimer -= Time.deltaTime;
            transform.Rotate(Vector3.right * (165f * Time.deltaTime), Space.Self);
            transform.position += Vector3.down * (0.85f * Time.deltaTime);
            if (deathAnimTimer <= 0f)
            {
                if (isPracticeDummy)
                {
                    isDying = false;
                    dummyRespawnTimer = dummyRespawnDelay;
                    Renderer[] rends = GetComponentsInChildren<Renderer>(true);
                    for (int i = 0; i < rends.Length; i++) rends[i].enabled = false;
                }
                else
                {
                    gameObject.SetActive(false);
                }
            }
            return;
        }

        if (gameManager != null && !gameManager.IsPlaying) return;
        if (targetPlayer == null || (ownHealth != null && ownHealth.currentHealth <= 0)) return;

        // BOSS ARENA GIRISI & GOKTEN INIS ANIMASYONU!
        if (isBoss && bossUsesDropEntrance && !bossEncounterStarted)
        {
            Vector3 d = targetPlayer.position - bossArenaCenter;
            float flatDist = new Vector2(d.x, d.z).magnitude;
            if (flatDist <= bossArenaTriggerRadius && Mathf.Abs(d.y) <= 7.0f)
            {
                bossEncounterStarted = true;
                bossDroppingFromSky = true;
                bossDropTargetY = (weaponType == BotWeaponType.HellDemon) ? (startPosition.y + 4.2f) : startPosition.y;
                transform.position = new Vector3(startPosition.x, startPosition.y + 26f, startPosition.z);
                SetBossVisibleAndSolid(true);
                if (controller != null) controller.enabled = false; // Duserken serbest inis
                AlertState = BotAlertState.Alert;
                lastSeenPosition = targetPlayer.position;
                SoundEffects.PlaySniperShot(audioSource, 0.85f);
                if (gameManager != null && ownHealth != null)
                {
                    gameManager.TriggerPickupNotice("BOSS SAHNEYE İNİYOR: " + ownHealth.displayName + "!");
                }
            }
            return;
        }

        if (isBoss && bossDroppingFromSky)
        {
            Vector3 pos = transform.position;
            pos.y = Mathf.MoveTowards(pos.y, bossDropTargetY, 36f * Time.deltaTime);
            transform.position = pos;
            FaceWorldPoint(targetPlayer.position);

            if (Mathf.Abs(pos.y - bossDropTargetY) <= 0.08f)
            {
                bossDroppingFromSky = false;
                if (controller != null) controller.enabled = true;
                SpawnBossShockwave(new Vector3(pos.x, startPosition.y - 0.85f, pos.z), 6.2f);
                SoundEffects.PlayBotDefeat(audioSource, 0.90f);
                if (gameManager != null) gameManager.TriggerPlayerDamageFlash();
                AlertState = BotAlertState.Alert;
                nextFireTime = Time.time + 0.55f;
                samuraiNextAbilityTime = Time.time + 1.2f;
                demonNextAbilityTime = Time.time + 1.4f;
            }
            return;
        }

        // Poligon hedef botu: ates etmez, sabit durur veya saga-sola hareket eder, olunce otomatik dirilir!
        if (isPracticeDummy)
        {
            if (dummyMoves)
            {
                HandlePatrolMovement();
            }
            else
            {
                FaceWorldPoint(targetPlayer.position);
                ApplyGravityOnly();
            }
            UpdateBotAnimations();
            return;
        }

        // BOSS'LAR HER ZAMAN OYUNCUNUN YERINI BILIR (unlem/soru isareti ve unutma mantigi YOK!)
        if (isBoss)
        {
            AlertState = BotAlertState.Alert;
            lastSeenPosition = targetPlayer.position;
            lostSightTimer = 0f;
            if (ownHealth != null) lastKnownHealth = ownHealth.currentHealth;
        }
        else if (ownHealth != null && ownHealth.currentHealth < lastKnownHealth)
        {
            lastKnownHealth = ownHealth.currentHealth;
            lastSeenPosition = targetPlayer.position;
            AlertState = BotAlertState.Alert;
            lostSightTimer = 0f;
        }

        Vector3 toPlayer = targetPlayer.position - transform.position;
        Vector3 flatToPlayer = new Vector3(toPlayer.x, 0f, toPlayer.z);
        float dist = flatToPlayer.magnitude;

        bool hasLineOfSight = HasLineOfSight();
        bool canSeeInCone = IsPlayerInVisionCone() && hasLineOfSight;

        // Uzun sureli kosma sesi algilama: arkadan bile uzun sure kosarsan bot seni duyar!
        bool heardLoudSprint = playerFps != null && playerFps.IsMakingLoudSprintNoise && dist <= sprintHearingRange;
        if (heardLoudSprint && AlertState != BotAlertState.Alert)
        {
            lastSeenPosition = targetPlayer.position;
            if (dist <= sprintHearingRange * 0.52f)
            {
                AlertState = BotAlertState.Alert;
                lostSightTimer = 0f;
                sightTimer = 0f;
            }
            else if (AlertState == BotAlertState.Patrol)
            {
                AlertState = BotAlertState.Suspicious;
                suspiciousTimer = 0f;
                confirmTimer = 0f;
                spotTimer = 0f;
                scratchPhase = 0f;
            }
        }

        switch (AlertState)
        {
            case BotAlertState.Patrol:
                if (canSeeInCone)
                {
                    spotTimer += Time.deltaTime;
                    lastSeenPosition = targetPlayer.position;

                    if (spotTimer >= suspicionTriggerTime)
                    {
                        AlertState = BotAlertState.Suspicious;
                        suspiciousTimer = 0f;
                        confirmTimer = 0f;
                        spotTimer = 0f;
                        scratchPhase = 0f;
                    }
                }
                else
                {
                    spotTimer = Mathf.Max(0f, spotTimer - Time.deltaTime * 2f);
                }

                if (enablePatrol) HandlePatrolMovement();
                UpdateBotAnimations();
                break;

            case BotAlertState.Suspicious:
                FaceWorldPoint(lastSeenPosition);
                ApplyGravityOnly();
                UpdateBotAnimations();

                if (canSeeInCone)
                {
                    lastSeenPosition = targetPlayer.position;
                    confirmTimer += Time.deltaTime;
                    suspiciousTimer = 0f;

                    if (confirmTimer >= confirmAlertTime)
                    {
                        AlertState = BotAlertState.Alert;
                        lostSightTimer = 0f;
                        sightTimer = 0f;
                    }
                }
                else
                {
                    confirmTimer = Mathf.Max(0f, confirmTimer - Time.deltaTime);
                    suspiciousTimer += Time.deltaTime;

                    if (suspiciousTimer >= suspiciousFocusDuration)
                    {
                        AlertState = BotAlertState.Patrol;
                        suspiciousTimer = 0f;
                        spotTimer = 0f;
                    }
                }
                break;

            case BotAlertState.Alert:
                if (isBoss)
                {
                    lastSeenPosition = targetPlayer.position;
                    lostSightTimer = 0f;
                }
                else if (hasLineOfSight)
                {
                    lastSeenPosition = targetPlayer.position;
                    lostSightTimer = 0f;
                }
                else
                {
                    lostSightTimer += Time.deltaTime;
                    if (lostSightTimer >= loseTargetDuration)
                    {
                        AlertState = BotAlertState.Patrol;
                        lostSightTimer = 0f;
                        sightTimer = 0f;
                        return;
                    }
                }

                FaceWorldPoint((isBoss || hasLineOfSight) ? targetPlayer.position : lastSeenPosition);
                UpdateBotAnimations();

                // 1) SAMURAY KILIC USTASI BOSS (3 Ozgun Yetenek: Yatay Kilic Hilali + Yere Darbe Sok Dalgasi + Her 2 Dash'te Takip Eden Kesik!)
                if (weaponType == BotWeaponType.SamuraiBoss)
                {
                    EnsureSamuraiTelegraphRing();
                    if (samuraiSlamFollowTimer > 0f)
                    {
                        samuraiSlamFollowTimer -= Time.deltaTime;
                        ApplyGravityOnly();
                    }
                    else if (samuraiSlashPrepTimer > 0f)
                    {
                        // YETENEK 1: YATAY KILIC DALGASI (Uzaktan kizil hilal kilic silueti — alcak=ZIPLA / yuksek=EGIL!)
                        samuraiSlashPrepTimer -= Time.deltaTime;
                        ApplyGravityOnly();
                        if (samuraiSlashPrepTimer <= 0f)
                        {
                            batSwingAnim = 1f;
                            Vector3 fwd = flatToPlayer.sqrMagnitude > 0.01f ? flatToPlayer.normalized : transform.forward;
                            float floorY = transform.position.y - 1.15f;
                            float waveY = samuraiNextSlashHigh ? (floorY + 1.50f) : (floorY + 0.50f);
                            BossProjType wType = samuraiNextSlashHigh ? BossProjType.SwordSlashHigh : BossProjType.SwordSlashLow;
                            BossProjectile.Spawn(wType, new Vector3(transform.position.x, waveY, transform.position.z) + fwd * 1.4f, fwd, ScaleBossSkillDamage(24), 25f);
                            SoundEffects.PlayKnifeSlash(audioSource, 0.95f);
                            samuraiNextSlashHigh = !samuraiNextSlashHigh;
                            samuraiNextAbilityTime = Time.time + 1.95f;
                        }
                    }
                    else if (samuraiSlamPrepTimer > 0f)
                    {
                        // YETENEK 2: YERE KILIC DARBESI (Kilici basinin ustune kaldirip yere vurur -> Space ile atlanan sok dalgasi!)
                        samuraiSlamPrepTimer -= Time.deltaTime;
                        ApplyGravityOnly();
                        if (samuraiTelegraphRing != null)
                        {
                            samuraiTelegraphRing.SetActive(true);
                            float p = 3.2f + Mathf.Sin(Time.time * 24f) * 0.6f;
                            samuraiTelegraphRing.transform.localScale = new Vector3(p, 0.05f, p);
                        }
                        if (samuraiSlamPrepTimer <= 0f)
                        {
                            if (samuraiTelegraphRing != null) samuraiTelegraphRing.SetActive(false);
                            batSwingAnim = 1f;
                            samuraiSlamFollowTimer = 0.35f;
                            Vector3 groundPos = new Vector3(transform.position.x, transform.position.y - 1.05f, transform.position.z);
                            BossProjectile.Spawn(BossProjType.GroundShockwaveRing, groundPos, transform.forward, ScaleBossSkillDamage(26), 14.5f);
                            SpawnBossShockwave(groundPos, 4.5f);
                            SoundEffects.PlayBotDefeat(audioSource, 0.90f);
                            samuraiNextAbilityTime = Time.time + 2.35f;
                        }
                    }
                    else if (samuraiDashPrepTimer > 0f)
                    {
                        // YETENEK 3: GOLGE DASH KESIGI (Egilip gerilme + her 2. dash'te hedefi takip eden olumcul kesik!)
                        samuraiDashPrepTimer -= Time.deltaTime;
                        ApplyGravityOnly();
                        if (samuraiTelegraphRing != null)
                        {
                            samuraiTelegraphRing.SetActive(true);
                            float pulse = 2.6f + Mathf.Sin(Time.time * 30f) * 0.55f;
                            samuraiTelegraphRing.transform.localScale = new Vector3(pulse, 0.05f, pulse);
                        }
                        transform.localScale = Vector3.Lerp(transform.localScale,
                            new Vector3(initialLocalScale.x * 1.14f, initialLocalScale.y * 0.78f, initialLocalScale.z * 1.14f),
                            Time.deltaTime * 16f);

                        if (samuraiDashPrepTimer <= 0f)
                        {
                            if (samuraiTelegraphRing != null) samuraiTelegraphRing.SetActive(false);
                            transform.localScale = initialLocalScale;
                            samuraiDashCount++;
                            samuraiTrackingDash = (samuraiDashCount % 2 == 0);
                            samuraiDashTimer = samuraiTrackingDash ? 0.56f : 0.46f;
                            bossDashTrailTimer = 0f;
                            samuraiDashDir = flatToPlayer.sqrMagnitude > 0.01f ? flatToPlayer.normalized : transform.forward;
                            SoundEffects.PlayKnifeSlash(audioSource, 0.95f);
                            SpawnBossShockwave(transform.position + Vector3.down * 0.7f, 3.2f);
                        }
                    }
                    else if (samuraiDashTimer > 0f)
                    {
                        samuraiDashTimer -= Time.deltaTime;
                        // Her 2. dash'te oyuncunun yan hareketini kismen takip eder -> Takla (C) veya Ziplama ile dodgelanmali!
                        if (samuraiTrackingDash && flatToPlayer.sqrMagnitude > 0.05f)
                        {
                            samuraiDashDir = Vector3.Slerp(samuraiDashDir, flatToPlayer.normalized, Time.deltaTime * 6.5f);
                        }
                        float dashSpd = samuraiTrackingDash ? 28.5f : 25.0f;
                        Vector3 dashMove = samuraiDashDir * dashSpd;
                        dashMove.y = verticalVelocity;
                        controller.Move(dashMove * Time.deltaTime);
                        ClampToBounds();

                        bossDashTrailTimer -= Time.deltaTime;
                        if (bossDashTrailTimer <= 0f)
                        {
                            bossDashTrailTimer = 0.05f;
                            SpawnBossHitVfx(transform.position + Vector3.up * 0.1f, false);
                        }

                        float hitReach = samuraiTrackingDash ? (meleeRange + 1.15f) : (meleeRange + 0.80f);
                        if (dist <= hitReach && Time.time >= nextFireTime)
                        {
                            bool playerDodging = playerFps != null && playerFps.IsRolling && playerFps.RollProgress > 0.12f && playerFps.RollProgress < 0.78f;
                            if (!playerDodging)
                            {
                                batSwingAnim = 1f;
                                int dashDmg = samuraiTrackingDash ? Mathf.RoundToInt(meleeDamage * 1.25f) : meleeDamage;
                                if (targetHealth != null) targetHealth.TakeDamage(dashDmg);
                                SoundEffects.PlayKnifeSlash(audioSource, 0.95f);
                                if (gameManager != null) gameManager.TriggerPlayerDamageFlash();
                                SpawnBossHitVfx(targetPlayer.position + Vector3.up * 0.2f, true);
                            }
                            nextFireTime = Time.time + 0.55f;
                            samuraiDashTimer = 0f;
                            samuraiNextAbilityTime = Time.time + 2.0f;
                        }
                    }
                    else
                    {
                        if (samuraiTelegraphRing != null) samuraiTelegraphRing.SetActive(false);
                        transform.localScale = Vector3.Lerp(transform.localScale, initialLocalScale, Time.deltaTime * 10f);
                        HandleMeleeMovement(flatToPlayer, dist);

                        if (dist <= meleeRange + 0.35f && Time.time >= nextFireTime)
                        {
                            PerformMeleeAttack();
                            SpawnBossHitVfx(targetPlayer.position + Vector3.up * 0.2f, true);
                            nextFireTime = Time.time + meleeCooldown * 0.85f;
                        }
                        else if (Time.time >= samuraiNextAbilityTime && dist < 28f)
                        {
                            int pick = samuraiAbilityCycle % 3;
                            samuraiAbilityCycle++;
                            if (pick == 0)
                            {
                                samuraiSlashPrepTimer = 0.46f; // Yatay kizil kilic dalgasi!
                                SoundEffects.PlayWeaponSwitch(audioSource, 0.80f);
                            }
                            else if (pick == 1)
                            {
                                samuraiDashPrepTimer = 0.58f; // Golge dash!
                                SoundEffects.PlayWeaponSwitch(audioSource, 0.88f);
                            }
                            else
                            {
                                samuraiSlamPrepTimer = 0.62f; // Yere kilic darbesi sok dalgasi!
                                SoundEffects.PlayWeaponSwitch(audioSource, 0.92f);
                            }
                        }
                    }
                    break;
                }

                // 2) KIZIL SEYTAN MELEK FINAL BOSS: FULL HAVADA UCAR + SIYAH KANAT + ALTIN MIZRAK + 3 KIZIL YETENEK!
                if (weaponType == BotWeaponType.HellDemon)
                {
                    demonHoverPhase += Time.deltaTime * 1.65f;
                    float extraLift = (demonCastPrepTimer > 0f && demonActiveCastType == 2) ? 2.1f : 0f;
                    float targetY = startPosition.y + 4.4f + extraLift + Mathf.Sin(demonHoverPhase * 1.8f) * 0.95f;
                    Vector3 toFlatDir = flatToPlayer.sqrMagnitude > 0.01f ? flatToPlayer.normalized : transform.forward;
                    Vector3 sideDir = Vector3.Cross(Vector3.up, toFlatDir);

                    float orbitMult = demonCastPrepTimer > 0f ? 0.35f : 1.55f;
                    Vector3 flyVel = sideDir * (Mathf.Sin(demonHoverPhase * 0.85f) * moveSpeed * orbitMult);
                    if (dist > 20f) flyVel += toFlatDir * (moveSpeed * 1.15f);
                    else if (dist < 10f) flyVel -= toFlatDir * (moveSpeed * 0.85f);
                    flyVel.y = (targetY - transform.position.y) * 4.2f;
                    controller.Move(flyVel * Time.deltaTime);
                    ClampToBounds();

                    if (demonCastPrepTimer > 0f)
                    {
                        demonCastPrepTimer -= Time.deltaTime;
                        Vector3 tipPos = muzzlePoint != null ? muzzlePoint.position : (transform.position + transform.forward * 1.6f);

                        // Yetenek 1 (Isin) hazirliginda ince hedef uyari cizgisi goster (kacma/siper firsati!)
                        if (demonActiveCastType == 1)
                        {
                            UpdateDemonWarningBeam(tipPos, GetPlayerTargetPoint());
                        }
                        if (muzzleFlashObj != null)
                        {
                            muzzleFlashObj.SetActive(true);
                            muzzleFlashEndTime = Time.time + 0.12f;
                        }

                        if (demonCastPrepTimer <= 0f)
                        {
                            if (demonWarningBeam != null) Destroy(demonWarningBeam);
                            Vector3 aimDir = (GetPlayerTargetPoint() - tipPos).normalized;

                            if (demonActiveCastType == 0)
                            {
                                // YETENEK 1: 3 PARLAK KIZIL GUC TOPU (Altin mizrak ucundan yelpaze seklinde!)
                                float[] fanAngles = { -11f, 0f, 11f };
                                for (int k = 0; k < fanAngles.Length; k++)
                                {
                                    Vector3 orbDir = Quaternion.Euler(0f, fanAngles[k], 0f) * aimDir;
                                    BossProjectile.Spawn(BossProjType.CrimsonEnergyOrb, tipPos, orbDir, ScaleBossSkillDamage(20), 22f);
                                }
                                SoundEffects.PlaySniperShot(audioSource, 0.85f);
                                demonNextAbilityTime = Time.time + 2.35f;
                            }
                            else if (demonActiveCastType == 1)
                            {
                                // YETENEK 2: SEYTAN MIZRAK KIRMIZI ISIN PATLAMASI (3 seri kalin kirmizi isin!)
                                demonBeamFireTimer = 0.65f;
                                nextFireTime = Time.time;
                                demonNextAbilityTime = Time.time + 2.75f;
                            }
                            else
                            {
                                // YETENEK 3: GOKTEN MIZRAK SOK DALGASI (Yerde genisleyen kizil halka -> Space ile atla!)
                                Vector3 floorHit = new Vector3(transform.position.x, startPosition.y - 0.90f, transform.position.z);
                                SpawnBossRedTracer(tipPos, floorHit);
                                BossProjectile.Spawn(BossProjType.GroundShockwaveRing, floorHit, transform.forward, ScaleBossSkillDamage(26), 15.5f);
                                SpawnBossShockwave(floorHit, 5.2f);
                                SoundEffects.PlayBotDefeat(audioSource, 0.92f);
                                demonNextAbilityTime = Time.time + 2.55f;
                            }
                        }
                    }
                    else if (demonBeamFireTimer > 0f)
                    {
                        demonBeamFireTimer -= Time.deltaTime;
                        if (Time.time >= nextFireTime)
                        {
                            FireAtPlayer();
                            nextFireTime = Time.time + 0.19f;
                        }
                    }
                    else if (Time.time >= demonNextAbilityTime)
                    {
                        demonActiveCastType = demonAbilityCycle % 3;
                        demonAbilityCycle++;
                        demonCastPrepTimer = demonActiveCastType == 1 ? 0.72f : 0.58f;
                        SoundEffects.PlayWeaponSwitch(audioSource, 0.90f);
                    }
                    break;
                }

                // 3) MINIGUN BOSS: 2.3 sn yogun tarama -> 1.4 sn soguma (siper arkasi saklanma mekanigi!)
                if (weaponType == BotWeaponType.Minigun)
                {
                    HandleRangedMovement(flatToPlayer, dist, hasLineOfSight);
                    HandleBossRapidFire(hasLineOfSight);
                    break;
                }

                if (!IsRangedWeapon)
                {
                    HandleMeleeMovement(flatToPlayer, dist);

                    if (hasLineOfSight && dist <= meleeRange && Time.time >= nextFireTime)
                    {
                        PerformMeleeAttack();
                        nextFireTime = Time.time + meleeCooldown * UnityEngine.Random.Range(0.9f, 1.12f);
                    }
                }
                else
                {
                    HandleRangedMovement(flatToPlayer, dist, hasLineOfSight);

                    if (hasLineOfSight)
                    {
                        sightTimer += Time.deltaTime;
                        if (sightTimer >= reactionTime && Time.time >= nextFireTime)
                        {
                            FireAtPlayer();
                            nextFireTime = Time.time + fireCooldown * UnityEngine.Random.Range(0.88f, 1.15f);
                        }
                    }
                    else
                    {
                        sightTimer = 0f;
                    }
                }
                break;
        }
    }

    private void UpdateDemonWarningBeam(Vector3 start, Vector3 end)
    {
        if (demonWarningBeam == null)
        {
            demonWarningBeam = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            demonWarningBeam.name = "DemonWarningBeam";
            Collider c = demonWarningBeam.GetComponent<Collider>();
            if (c != null) Destroy(c);
            Renderer r = demonWarningBeam.GetComponent<Renderer>();
            if (r != null)
            {
                r.sharedMaterial = GetBossRedMat();
                r.shadowCastingMode = ShadowCastingMode.Off;
            }
        }
        Vector3 diff = end - start;
        float len = Mathf.Max(0.2f, diff.magnitude);
        demonWarningBeam.transform.position = (start + end) * 0.5f;
        demonWarningBeam.transform.rotation = Quaternion.FromToRotation(Vector3.up, diff / len);
        float pulse = 0.035f + Mathf.PingPong(Time.time * 0.35f, 0.03f);
        demonWarningBeam.transform.localScale = new Vector3(pulse, len * 0.5f, pulse);
    }

    private void UpdateBotAnimations()
    {
        // Kizil Seytan Melek siyah kanat cirpma animasyonu!
        if (leftWingPivot != null && rightWingPivot != null)
        {
            float flapFreq = demonCastPrepTimer > 0f ? 10.5f : 5.2f;
            float flapAmp = demonCastPrepTimer > 0f ? 28f : 18f;
            float flap = Mathf.Sin(Time.time * flapFreq) * flapAmp;
            leftWingPivot.localRotation = ApplyUnityDelta(leftWingBaseRot, 0f, -12f + flap, 0f);
            rightWingPivot.localRotation = ApplyUnityDelta(rightWingBaseRot, 0f, 12f - flap, 0f);
        }
        if (leftLegPivot != null && rightLegPivot != null && controller != null)
        {
            float horizSpd = new Vector3(controller.velocity.x, 0f, controller.velocity.z).magnitude;
            if (horizSpd > 0.25f)
            {
                botWalkCycle += Time.deltaTime * Mathf.Clamp(horizSpd * 1.8f, 4f, 12f);
                float legSwing = Mathf.Sin(botWalkCycle) * 34f;
                leftLegPivot.localRotation = ApplyUnityDelta(leftLegBaseRot, legSwing, 0f, 0f);
                rightLegPivot.localRotation = ApplyUnityDelta(rightLegBaseRot, -legSwing, 0f, 0f);
            }
            else
            {
                leftLegPivot.localRotation = Quaternion.Slerp(leftLegPivot.localRotation, leftLegBaseRot, Time.deltaTime * 10f);
                rightLegPivot.localRotation = Quaternion.Slerp(rightLegPivot.localRotation, rightLegBaseRot, Time.deltaTime * 10f);
            }
        }

        if (leftArmPivot == null || rightArmPivot == null) return;

        leftPunchAnim = Mathf.MoveTowards(leftPunchAnim, 0f, Time.deltaTime * 4.2f);
        rightPunchAnim = Mathf.MoveTowards(rightPunchAnim, 0f, Time.deltaTime * 4.2f);
        gunRecoilAnim = Mathf.MoveTowards(gunRecoilAnim, 0f, Time.deltaTime * 6.5f);
        batSwingAnim = Mathf.MoveTowards(batSwingAnim, 0f, Time.deltaTime * 3.8f);

        if (AlertState == BotAlertState.Suspicious)
        {
            scratchPhase += Time.deltaTime * 9f;
            float scratchWiggle = Mathf.Sin(scratchPhase) * 9f;

            rightArmPivot.localRotation = Quaternion.Slerp(
                rightArmPivot.localRotation,
                ApplyUnityDelta(rightArmBaseRot, -142f + scratchWiggle, -28f, -34f),
                Time.deltaTime * 10f
            );
            leftArmPivot.localRotation = Quaternion.Slerp(
                leftArmPivot.localRotation,
                ApplyUnityDelta(leftArmBaseRot, -12f, 8f, -10f),
                Time.deltaTime * 8f
            );

            if (headTransform != null)
            {
                headTransform.localRotation = Quaternion.Slerp(
                    headTransform.localRotation,
                    ApplyUnityDelta(headBaseRot, 6f, 0f, 15f),
                    Time.deltaTime * 8f
                );
            }
            return;
        }

        if (headTransform != null)
        {
            headTransform.localRotation = Quaternion.Slerp(headTransform.localRotation, headBaseRot, Time.deltaTime * 10f);
        }

        // 1) MINIGUN BOSS: 6 namlulu Minigun zaten yatay ileri (+Z) bakar -> koldan yukari degil, tam NAMLU UCUNDAN yatay tarama!
        if (weaponType == BotWeaponType.Minigun)
        {
            float recoil = Mathf.Sin(gunRecoilAnim * Mathf.PI) * 5.5f;
            float spinShake = bossBurstTimer > 0f && bossCooldownTimer <= 0f ? Mathf.Sin(Time.time * 48f) * 1.6f : 0f;
            Quaternion targetRight = ApplyUnityDelta(rightArmBaseRot, -3f - recoil + spinShake, -4f, 0f);
            Quaternion targetLeft = ApplyUnityDelta(leftArmBaseRot, -38f, 24f, 10f);

            rightArmPivot.localRotation = Quaternion.Slerp(rightArmPivot.localRotation, targetRight, Time.deltaTime * 14f);
            leftArmPivot.localRotation = Quaternion.Slerp(leftArmPivot.localRotation, targetLeft, Time.deltaTime * 10f);
            return;
        }

        // 2) KIZIL SEYTAN MELEK: Altin Mizrak Firlatma / Isin / Yere Saplama belirgin animasyonlari!
        if (weaponType == BotWeaponType.HellDemon)
        {
            if (demonCastPrepTimer > 0f)
            {
                if (demonActiveCastType == 0)
                {
                    // Guc topu firlatma hazirligi: mizragi yukari-yana gerip sol eli one uzatir
                    rightArmPivot.localRotation = Quaternion.Slerp(rightArmPivot.localRotation, ApplyUnityDelta(rightArmBaseRot, -48f, 24f, 14f), Time.deltaTime * 14f);
                    leftArmPivot.localRotation = Quaternion.Slerp(leftArmPivot.localRotation, ApplyUnityDelta(leftArmBaseRot, -84f, 18f, -10f), Time.deltaTime * 14f);
                }
                else if (demonActiveCastType == 1)
                {
                    // Mizrak isini sarji: mizragi nisan pozisyonunda iki elle one kilitler
                    rightArmPivot.localRotation = Quaternion.Slerp(rightArmPivot.localRotation, ApplyUnityDelta(rightArmBaseRot, -6f, -8f, 0f), Time.deltaTime * 16f);
                    leftArmPivot.localRotation = Quaternion.Slerp(leftArmPivot.localRotation, ApplyUnityDelta(leftArmBaseRot, -74f, 34f, 12f), Time.deltaTime * 16f);
                }
                else
                {
                    // Gokten mizrak sok dalgasi: mizragi tam tepeye kaldirip asagi saplamaya hazirlanir!
                    rightArmPivot.localRotation = Quaternion.Slerp(rightArmPivot.localRotation, ApplyUnityDelta(rightArmBaseRot, -106f, 0f, 12f), Time.deltaTime * 16f);
                    leftArmPivot.localRotation = Quaternion.Slerp(leftArmPivot.localRotation, ApplyUnityDelta(leftArmBaseRot, -148f, 0f, -14f), Time.deltaTime * 16f);
                }
            }
            else if (demonBeamFireTimer > 0f)
            {
                float r = Mathf.Sin(Time.time * 40f) * 4f;
                rightArmPivot.localRotation = Quaternion.Slerp(rightArmPivot.localRotation, ApplyUnityDelta(rightArmBaseRot, -4f + r, -6f, 0f), Time.deltaTime * 22f);
                leftArmPivot.localRotation = Quaternion.Slerp(leftArmPivot.localRotation, ApplyUnityDelta(leftArmBaseRot, -68f, 24f, 10f), Time.deltaTime * 18f);
            }
            else
            {
                float hoverWave = Mathf.Sin(Time.time * 3.0f) * 6f;
                rightArmPivot.localRotation = Quaternion.Slerp(rightArmPivot.localRotation, ApplyUnityDelta(rightArmBaseRot, -10f + hoverWave, 12f, 8f), Time.deltaTime * 8f);
                leftArmPivot.localRotation = Quaternion.Slerp(leftArmPivot.localRotation, ApplyUnityDelta(leftArmBaseRot, -36f - hoverWave, -14f, -14f), Time.deltaTime * 8f);
            }
            return;
        }

        // 3) NORMAL MENZILLI BOTLAR (Tabanca / AK-47 / Sniper / Ok & Yay)
        if (IsRangedWeapon)
        {
            float recoil = Mathf.Sin(gunRecoilAnim * Mathf.PI) * 16f;
            bool aiming = AlertState == BotAlertState.Alert;

            Quaternion targetRight = aiming
                ? ApplyUnityDelta(rightArmBaseRot, -88f - recoil, -6f, 0f)
                : ApplyUnityDelta(rightArmBaseRot, -46f, -10f, 0f);
            Quaternion targetLeft = aiming
                ? ApplyUnityDelta(leftArmBaseRot, -66f, 32f, 14f)
                : ApplyUnityDelta(leftArmBaseRot, -15f, 6f, -8f);

            rightArmPivot.localRotation = Quaternion.Slerp(rightArmPivot.localRotation, targetRight, Time.deltaTime * 12f);
            leftArmPivot.localRotation = Quaternion.Slerp(leftArmPivot.localRotation, targetLeft, Time.deltaTime * 10f);
            return;
        }

        // 4) SAMURAY KILIC USTASI BOSS (Blender katanasi zaten ileri bakar — relatif acilarla kusursuz kilic hamleleri!)
        if (weaponType == BotWeaponType.SamuraiBoss)
        {
            if (samuraiSlamPrepTimer > 0f)
            {
                rightArmPivot.localRotation = Quaternion.Slerp(rightArmPivot.localRotation, ApplyUnityDelta(rightArmBaseRot, -112f, 10f, 8f), Time.deltaTime * 16f);
                leftArmPivot.localRotation = Quaternion.Slerp(leftArmPivot.localRotation, ApplyUnityDelta(leftArmBaseRot, -150f, -18f, -10f), Time.deltaTime * 16f);
            }
            else if (samuraiSlamFollowTimer > 0f)
            {
                rightArmPivot.localRotation = Quaternion.Slerp(rightArmPivot.localRotation, ApplyUnityDelta(rightArmBaseRot, 40f, -10f, 0f), Time.deltaTime * 24f);
                leftArmPivot.localRotation = Quaternion.Slerp(leftArmPivot.localRotation, ApplyUnityDelta(leftArmBaseRot, -24f, 16f, 0f), Time.deltaTime * 22f);
            }
            else if (samuraiSlashPrepTimer > 0f)
            {
                rightArmPivot.localRotation = Quaternion.Slerp(rightArmPivot.localRotation, ApplyUnityDelta(rightArmBaseRot, -16f, 82f, 36f), Time.deltaTime * 18f);
                leftArmPivot.localRotation = Quaternion.Slerp(leftArmPivot.localRotation, ApplyUnityDelta(leftArmBaseRot, -54f, 22f, -16f), Time.deltaTime * 16f);
            }
            else if (samuraiDashPrepTimer > 0f)
            {
                rightArmPivot.localRotation = Quaternion.Slerp(rightArmPivot.localRotation, ApplyUnityDelta(rightArmBaseRot, -56f, 52f, 28f), Time.deltaTime * 18f);
                leftArmPivot.localRotation = Quaternion.Slerp(leftArmPivot.localRotation, ApplyUnityDelta(leftArmBaseRot, -74f, 26f, -20f), Time.deltaTime * 18f);
            }
            else if (samuraiDashTimer > 0f)
            {
                rightArmPivot.localRotation = Quaternion.Slerp(rightArmPivot.localRotation, ApplyUnityDelta(rightArmBaseRot, 18f, -64f, -22f), Time.deltaTime * 24f);
                leftArmPivot.localRotation = Quaternion.Slerp(leftArmPivot.localRotation, ApplyUnityDelta(leftArmBaseRot, -38f, 34f, 16f), Time.deltaTime * 20f);
            }
            else
            {
                float swing = Mathf.Sin(batSwingAnim * Mathf.PI);
                rightArmPivot.localRotation = Quaternion.Slerp(rightArmPivot.localRotation, ApplyUnityDelta(rightArmBaseRot, -22f + swing * 66f, 18f - swing * 66f, 12f), Time.deltaTime * 14f);
                leftArmPivot.localRotation = Quaternion.Slerp(leftArmPivot.localRotation, ApplyUnityDelta(leftArmBaseRot, -45f, 22f, -14f), Time.deltaTime * 12f);
            }
            return;
        }

        if (weaponType == BotWeaponType.Bat || weaponType == BotWeaponType.Knife)
        {
            float swing = Mathf.Sin(batSwingAnim * Mathf.PI);
            float rightPitch = AlertState == BotAlertState.Alert ? (-112f + swing * 92f) : -35f;
            float rightYaw = AlertState == BotAlertState.Alert ? (18f - swing * 62f) : 0f;

            rightArmPivot.localRotation = Quaternion.Slerp(
                rightArmPivot.localRotation,
                ApplyUnityDelta(rightArmBaseRot, rightPitch, rightYaw, 18f),
                Time.deltaTime * 14f
            );
            leftArmPivot.localRotation = Quaternion.Slerp(
                leftArmPivot.localRotation,
                ApplyUnityDelta(leftArmBaseRot, -30f, 15f, -12f),
                Time.deltaTime * 10f
            );
            return;
        }

        if (AlertState == BotAlertState.Alert)
        {
            float leftCurve = Mathf.Sin(leftPunchAnim * Mathf.PI);
            float rightCurve = Mathf.Sin(rightPunchAnim * Mathf.PI);

            leftArmPivot.localRotation = ApplyUnityDelta(leftArmBaseRot, -62f - leftCurve * 34f, 28f - leftCurve * 16f, -22f);
            rightArmPivot.localRotation = ApplyUnityDelta(rightArmBaseRot, -62f - rightCurve * 34f, -28f + rightCurve * 16f, 22f);
        }
        else
        {
            leftArmPivot.localRotation = Quaternion.Slerp(leftArmPivot.localRotation, ApplyUnityDelta(leftArmBaseRot, -14f, 6f, -8f), Time.deltaTime * 8f);
            rightArmPivot.localRotation = Quaternion.Slerp(rightArmPivot.localRotation, ApplyUnityDelta(rightArmBaseRot, -14f, -6f, 8f), Time.deltaTime * 8f);
        }
    }

    private GUIStyle cachedAlertStyle;

    void OnGUI()
    {
        // Bosslarda soru isareti veya unlem gosterilmez!
        if (isBoss) return;
        if (AlertState == BotAlertState.Patrol) return;
        if (gameManager != null && !gameManager.IsPlaying) return;
        if (ownHealth != null && ownHealth.currentHealth <= 0) return;

        Camera cam = Camera.main;
        if (cam == null) return;

        Vector3 headWorld = transform.position + Vector3.up * 1.65f;
        Vector3 screenPos = cam.WorldToScreenPoint(headWorld);
        if (screenPos.z <= 0.2f || screenPos.z > 65f) return;

        float guiX = screenPos.x;
        float guiY = Screen.height - screenPos.y;

        string symbol = AlertState == BotAlertState.Suspicious ? "?" : "!";
        Color mainColor = AlertState == BotAlertState.Suspicious
            ? new Color(1f, 0.72f, 0.12f)
            : new Color(1f, 0.20f, 0.20f);

        if (cachedAlertStyle == null)
        {
            cachedAlertStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 36,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter
            };
        }

        cachedAlertStyle.normal.textColor = new Color(0f, 0f, 0f, 0.85f);
        GUI.Label(new Rect(guiX - 28f, guiY - 28f, 60f, 60f), symbol, cachedAlertStyle);

        cachedAlertStyle.normal.textColor = mainColor;
        GUI.Label(new Rect(guiX - 30f, guiY - 30f, 60f, 60f), symbol, cachedAlertStyle);
    }

    private void FaceWorldPoint(Vector3 point)
    {
        Vector3 dir = point - transform.position;
        dir.y = 0f;
        if (dir.sqrMagnitude > 0.005f)
        {
            Quaternion targetRot = Quaternion.LookRotation(dir.normalized, Vector3.up);
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, Time.deltaTime * turnSpeed);
        }
    }

    private void ApplyGravityOnly()
    {
        if (controller.isGrounded && verticalVelocity < 0f) verticalVelocity = -2f;
        verticalVelocity += gravity * Time.deltaTime;
        controller.Move(Vector3.up * verticalVelocity * Time.deltaTime);
    }

    // Ucurum/teras kenar kontrolu: bot yuksek balkondan asagi dusmez!
    private bool HasSafeFloorAhead(Vector3 horizontalDir)
    {
        if (horizontalDir.sqrMagnitude < 0.01f) return true;
        Vector3 probe = transform.position + horizontalDir.normalized * 1.05f + Vector3.up * 0.5f;
        return Physics.Raycast(probe, Vector3.down, 2.6f, ~0, QueryTriggerInteraction.Ignore);
    }

    private void HandleBossRapidFire(bool hasLineOfSight)
    {
        if (!hasLineOfSight)
        {
            sightTimer = 0f;
            return;
        }

        if (bossCooldownTimer > 0f)
        {
            bossCooldownTimer -= Time.deltaTime;
            if (bossCooldownTimer <= 0f) bossBurstTimer = 2.3f;
            return;
        }

        sightTimer += Time.deltaTime;
        if (sightTimer < reactionTime) return;

        bossBurstTimer -= Time.deltaTime;
        if (Time.time >= nextFireTime)
        {
            FireAtPlayer();
            nextFireTime = Time.time + fireCooldown;
        }

        if (bossBurstTimer <= 0f)
        {
            bossCooldownTimer = 1.45f; // Namlu soguma molasi: siperden cikip vurma firsati!
        }
    }

    private void HandlePatrolMovement()
    {
        Vector3 targetPoint = patrolStep == 0 ? patrolPointA : (patrolStep == 1 ? patrolPointB : patrolPeekPoint);
        Vector3 toTarget = targetPoint - transform.position;
        toTarget.y = 0f;
        float distToPoint = toTarget.magnitude;

        Vector3 moveDir = Vector3.zero;

        if (distToPoint <= 0.45f)
        {
            patrolWaitTimer += Time.deltaTime;
            float requiredWait = patrolStep == 2 ? peekScanDuration : patrolWaitTime;

            Vector3 baseLook = guardLookDirection.sqrMagnitude > 0.01f ? guardLookDirection.normalized : Vector3.back;
            if (patrolStep == 2)
            {
                float sweepAngle = Mathf.Sin((patrolWaitTimer / Mathf.Max(0.1f, peekScanDuration)) * Mathf.PI * 2f) * 52f;
                Vector3 scanDir = Quaternion.Euler(0f, sweepAngle, 0f) * baseLook;
                Quaternion scanRot = Quaternion.LookRotation(scanDir, Vector3.up);
                transform.rotation = Quaternion.Slerp(transform.rotation, scanRot, Time.deltaTime * turnSpeed * 0.8f);
            }
            else
            {
                Quaternion scanRot = Quaternion.LookRotation(baseLook, Vector3.up);
                transform.rotation = Quaternion.Slerp(transform.rotation, scanRot, Time.deltaTime * turnSpeed);
            }

            if (patrolWaitTimer >= requiredWait)
            {
                patrolWaitTimer = 0f;
                patrolStep = (patrolStep + 1) % 3;
            }
        }
        else
        {
            patrolWaitTimer = 0f;
            moveDir = toTarget / distToPoint;

            Vector3 checkOrigin = transform.position + Vector3.up * 0.25f;
            if (Physics.Raycast(checkOrigin, moveDir, 0.9f, ~0, QueryTriggerInteraction.Ignore) || !HasSafeFloorAhead(moveDir))
            {
                patrolStep = (patrolStep + 1) % 3;
                moveDir = Vector3.zero;
            }
            else
            {
                Quaternion lookRot = Quaternion.LookRotation(moveDir, Vector3.up);
                transform.rotation = Quaternion.Slerp(transform.rotation, lookRot, Time.deltaTime * turnSpeed);
            }
        }

        if (controller.isGrounded && verticalVelocity < 0f) verticalVelocity = -2f;
        verticalVelocity += gravity * Time.deltaTime;

        controller.Move((moveDir * patrolSpeed + Vector3.up * verticalVelocity) * Time.deltaTime);
    }

    public bool IsPlayerInVisionCone()
    {
        if (targetPlayer == null) return false;
        Vector3 eyeOrigin = transform.position + Vector3.up * 0.45f;
        Vector3 toPlayer = GetPlayerTargetPoint() - eyeOrigin;
        float dist3D = toPlayer.magnitude;
        if (dist3D > visionRange || dist3D < 0.01f) return false;

        Vector3 flat = new Vector3(toPlayer.x, 0f, toPlayer.z);
        if (flat.sqrMagnitude > 0.001f)
        {
            float horizAngle = Vector3.Angle(transform.forward, flat.normalized);
            if (horizAngle > visionHalfAngle) return false;
        }

        float vertAngle = Mathf.Abs(Mathf.Asin(Mathf.Clamp(toPlayer.y / dist3D, -1f, 1f)) * Mathf.Rad2Deg);
        return vertAngle <= verticalVisionHalfAngle;
    }

    void OnDrawGizmosSelected()
    {
        if (!enablePatrol) return;
        Gizmos.color = Color.cyan;
        Gizmos.DrawLine(patrolPointA, patrolPointB);
        Gizmos.DrawLine(patrolPointB, patrolPeekPoint);
        Gizmos.DrawLine(patrolPeekPoint, patrolPointA);
        Gizmos.DrawSphere(patrolPointA, 0.25f);
        Gizmos.DrawSphere(patrolPointB, 0.25f);
        Gizmos.color = Color.yellow;
        Gizmos.DrawSphere(patrolPeekPoint, 0.28f);
    }

    private Vector3 GetChaseDirection(Vector3 flatToPlayer)
    {
        // Oyuncu farkli kattaysa en yakin merdiven girisine yonelerek kat degistir!
        if (targetPlayer != null && sceneStairNodes != null && sceneStairNodes.Length > 0 &&
            Mathf.Abs(targetPlayer.position.y - transform.position.y) > 1.25f)
        {
            Vector3 bestNode = Vector3.zero;
            float bestScore = float.MaxValue;
            for (int i = 0; i < sceneStairNodes.Length; i++)
            {
                float dBot = Vector3.Distance(transform.position, sceneStairNodes[i]);
                float dPlayer = Vector3.Distance(targetPlayer.position, sceneStairNodes[i]);
                float score = dBot * 0.75f + dPlayer;
                if (dBot > 1.2f && score < bestScore)
                {
                    bestScore = score;
                    bestNode = sceneStairNodes[i];
                }
            }
            if (bestScore < float.MaxValue)
            {
                Vector3 toStair = bestNode - transform.position;
                toStair.y = 0f;
                if (toStair.sqrMagnitude > 0.2f) return toStair.normalized;
            }
        }
        return flatToPlayer.sqrMagnitude > 0.01f ? flatToPlayer.normalized : transform.forward;
    }

    private void HandleMeleeMovement(Vector3 flatToPlayer, float dist)
    {
        if (Time.time >= nextStrafeChangeTime) PickNextStrafe();

        Vector3 forward = GetChaseDirection(flatToPlayer);
        Vector3 right = Vector3.Cross(Vector3.up, forward).normalized;
        Vector3 moveDir = Vector3.zero;

        if (dist > meleeRange * 0.78f)
        {
            Vector3 checkOrigin = transform.position + Vector3.up * 0.25f;
            if (Physics.Raycast(checkOrigin, forward, 1.4f, ~0, QueryTriggerInteraction.Ignore))
            {
                moveDir = right * strafeDir + forward * 0.35f;
            }
            else
            {
                moveDir = forward + right * (strafeDir * 0.25f);
            }
        }
        else
        {
            moveDir = right * (strafeDir * 0.5f);
        }

        if (moveDir.sqrMagnitude > 1f) moveDir.Normalize();
        if (!HasSafeFloorAhead(moveDir))
        {
            strafeDir = -strafeDir;
            moveDir = Vector3.zero;
        }

        if (controller.isGrounded && verticalVelocity < 0f) verticalVelocity = -2f;
        verticalVelocity += gravity * Time.deltaTime;

        controller.Move((moveDir * moveSpeed + Vector3.up * verticalVelocity) * Time.deltaTime);
        ClampToBounds();
    }

    private void PerformMeleeAttack()
    {
        if (weaponType == BotWeaponType.SamuraiBoss || weaponType == BotWeaponType.Bat || weaponType == BotWeaponType.Knife)
        {
            batSwingAnim = 1f;
            if (weaponType == BotWeaponType.Knife || weaponType == BotWeaponType.SamuraiBoss) SoundEffects.PlayKnifeSlash(audioSource, 0.72f);
            else SoundEffects.PlayPunchSwing(audioSource, 0.58f);
        }
        else
        {
            if (nextBotPunchRight) rightPunchAnim = 1f;
            else leftPunchAnim = 1f;
            nextBotPunchRight = !nextBotPunchRight;
            SoundEffects.PlayPunchSwing(audioSource, 0.5f);
        }

        if (targetHealth != null && targetPlayer != null)
        {
            float dist = Vector3.Distance(transform.position, targetPlayer.position);
            if (dist <= meleeRange + 0.55f)
            {
                targetHealth.TakeDamage(meleeDamage);
                SoundEffects.PlayPunchHit(audioSource, 0.65f);
                if (gameManager != null) gameManager.TriggerPlayerDamageFlash();
            }
        }
    }

    private void HandleRangedMovement(Vector3 flatToPlayer, float dist, bool hasSight)
    {
        if (Time.time >= nextStrafeChangeTime) PickNextStrafe();

        Vector3 forward = flatToPlayer.sqrMagnitude > 0.01f ? flatToPlayer.normalized : transform.forward;
        Vector3 right = Vector3.Cross(Vector3.up, forward).normalized;

        Vector3 checkOrigin = transform.position + Vector3.up * 0.2f;
        if (Physics.Raycast(checkOrigin, right * strafeDir, 1.3f, ~0, QueryTriggerInteraction.Ignore))
        {
            strafeDir = -strafeDir;
            nextStrafeChangeTime = Time.time + UnityEngine.Random.Range(1.2f, 2.2f);
        }

        Vector3 moveDir = right * strafeDir;

        if (hasSight)
        {
            if (dist > preferredMaxRange) moveDir += GetChaseDirection(flatToPlayer) * 0.6f;
            else if (dist < preferredMinRange) moveDir -= forward * 0.5f;
        }
        else
        {
            moveDir = right * (strafeDir * 0.35f) + GetChaseDirection(flatToPlayer) * 0.85f;
        }

        if (moveDir.sqrMagnitude > 1f) moveDir.Normalize();
        if (!HasSafeFloorAhead(moveDir))
        {
            strafeDir = -strafeDir;
            moveDir = Vector3.zero;
        }

        if (controller.isGrounded && verticalVelocity < 0f) verticalVelocity = -2f;
        verticalVelocity += gravity * Time.deltaTime;

        controller.Move((moveDir * moveSpeed + Vector3.up * verticalVelocity) * Time.deltaTime);
        ClampToBounds();
    }

    private void ClampToBounds()
    {
        Vector3 pos = transform.position;
        float cx = Mathf.Clamp(pos.x, boundsMin.x, boundsMax.x);
        float cz = Mathf.Clamp(pos.z, boundsMin.y, boundsMax.y);
        if (!Mathf.Approximately(pos.x, cx) || !Mathf.Approximately(pos.z, cz))
        {
            controller.enabled = false;
            transform.position = new Vector3(cx, pos.y, cz);
            controller.enabled = true;
            strafeDir = -strafeDir;
        }
    }

    private void PickNextStrafe()
    {
        strafeDir = UnityEngine.Random.value > 0.5f ? 1f : -1f;
        nextStrafeChangeTime = Time.time + UnityEngine.Random.Range(1.4f, 2.8f);
    }

    private bool HasLineOfSight()
    {
        Vector3 origin = transform.position + Vector3.up * 0.45f;
        Vector3 targetPoint = GetPlayerTargetPoint();
        Vector3 dir = targetPoint - origin;
        float dist = dir.magnitude;
        if (dist > maxRange || dist < 0.01f) return false;

        RaycastHit[] hits = Physics.RaycastAll(origin, dir / dist, dist, ~0, QueryTriggerInteraction.Ignore);
        Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));

        for (int i = 0; i < hits.Length; i++)
        {
            HealthComponent hp = hits[i].collider.GetComponentInParent<HealthComponent>();
            if (hp != null && hp == ownHealth) continue;

            return hp != null && hp == targetHealth;
        }

        return false;
    }

    private void FireAtPlayer()
    {
        gunRecoilAnim = 1f;

        if (weaponType == BotWeaponType.Sniper) SoundEffects.PlaySniperShot(audioSource, 0.7f);
        else if (weaponType == BotWeaponType.Bow) SoundEffects.PlayBowShot(audioSource, 0.55f);
        else SoundEffects.PlayShoot(audioSource, 0.58f);

        if (muzzleFlashObj != null && weaponType != BotWeaponType.Bow)
        {
            muzzleFlashObj.SetActive(true);
            muzzleFlashEndTime = Time.time + 0.06f;
        }

        Vector3 chestOrigin = transform.position + Vector3.up * 0.45f;
        Vector3 visualStart = muzzlePoint != null ? muzzlePoint.position : (chestOrigin + transform.forward * 0.7f);
        // Minigun ve Seytan Melek boss atislari gercek namlu / mizrak ucundan cikar!
        Vector3 origin = (isBoss && muzzlePoint != null) ? visualStart : chestOrigin;
        Vector3 idealDir = (GetPlayerTargetPoint() - origin).normalized;

        // Ucan Cehennem Zebanisi 2 kirmizi enerji isini atabilir, digerleri tek atis
        int shots = (weaponType == BotWeaponType.HellDemon) ? 2 : 1;
        for (int s = 0; s < shots; s++)
        {
            float extraYaw = shots > 1 ? ((s == 0 ? -2.2f : 2.2f)) : 0f;
            float spreadYaw = UnityEngine.Random.Range(-aimSpreadDegrees, aimSpreadDegrees) + extraYaw;
            float spreadPitch = UnityEngine.Random.Range(-aimSpreadDegrees * 0.65f, aimSpreadDegrees * 0.65f);
            Vector3 shotDir = Quaternion.Euler(spreadPitch, spreadYaw, 0f) * idealDir;

            Vector3 endPoint = visualStart + shotDir * 38f;
            RaycastHit[] hits = Physics.RaycastAll(origin, shotDir, maxRange, ~0, QueryTriggerInteraction.Ignore);
            if (hits.Length > 0)
            {
                Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));
                for (int i = 0; i < hits.Length; i++)
                {
                    Collider col = hits[i].collider;
                    if (col == null) continue;

                    HealthComponent hp = col.GetComponentInParent<HealthComponent>();
                    if (hp != null && hp == ownHealth) continue;

                    endPoint = hits[i].point;
                    if (hp != null && hp == targetHealth)
                    {
                        targetHealth.TakeDamage(damage);
                        if (gameManager != null) gameManager.TriggerPlayerDamageFlash();
                        if (isBoss) SpawnBossHitVfx(hits[i].point, true);
                    }
                    else
                    {
                        if (isBoss) SpawnBossHitVfx(hits[i].point, false);
                        else SpawnBotImpactSpark(hits[i].point);
                    }
                    break;
                }
            }

            // Boss atislarinda belirgin parlak kirmizi enerji isini!
            if (isBoss)
            {
                SpawnBossRedTracer(visualStart, endPoint);
            }
        }
    }

    private void SpawnBossRedTracer(Vector3 start, Vector3 end)
    {
        Vector3 diff = end - start;
        float len = diff.magnitude;
        if (len < 0.1f) return;

        GameObject beam = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        beam.name = "BossRedTracer";
        beam.transform.position = (start + end) * 0.5f;
        beam.transform.rotation = Quaternion.FromToRotation(Vector3.up, diff / len);
        float thick = weaponType == BotWeaponType.HellDemon ? 0.14f : 0.095f;
        beam.transform.localScale = new Vector3(thick, len * 0.5f, thick);
        Collider col = beam.GetComponent<Collider>();
        if (col != null) Destroy(col);
        Renderer rend = beam.GetComponent<Renderer>();
        if (rend != null)
        {
            rend.sharedMaterial = GetBossRedMat();
            rend.shadowCastingMode = ShadowCastingMode.Off;
        }
        Destroy(beam, 0.11f);
    }

    private void SpawnBossShockwave(Vector3 center, float maxScale)
    {
        GameObject ring = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        ring.name = "BossShockwaveRing";
        ring.transform.position = center;
        ring.transform.localScale = new Vector3(0.6f, 0.08f, 0.6f);
        Collider col = ring.GetComponent<Collider>();
        if (col != null) Destroy(col);
        Renderer rend = ring.GetComponent<Renderer>();
        if (rend != null)
        {
            rend.sharedMaterial = GetBossRedMat();
            rend.shadowCastingMode = ShadowCastingMode.Off;
        }
        BossVfxPulse pulse = ring.AddComponent<BossVfxPulse>();
        pulse.maxRadius = maxScale;
        pulse.duration = 0.36f;
    }

    private void SpawnBossHitVfx(Vector3 point, bool heavyImpact)
    {
        if (heavyImpact)
        {
            SpawnBossShockwave(point, 2.2f);
        }
        int count = heavyImpact ? 6 : 3;
        for (int i = 0; i < count; i++)
        {
            GameObject sp = GameObject.CreatePrimitive(PrimitiveType.Cube);
            sp.name = "BossRedSpark";
            sp.transform.position = point + UnityEngine.Random.insideUnitSphere * 0.18f;
            sp.transform.rotation = UnityEngine.Random.rotation;
            sp.transform.localScale = Vector3.one * (heavyImpact ? 0.18f : 0.11f);
            Collider col = sp.GetComponent<Collider>();
            if (col != null) Destroy(col);
            Renderer rend = sp.GetComponent<Renderer>();
            if (rend != null)
            {
                rend.sharedMaterial = GetBossRedMat();
                rend.shadowCastingMode = ShadowCastingMode.Off;
            }
            Destroy(sp, heavyImpact ? 0.22f : 0.12f);
        }
    }

    private void SpawnBotImpactSpark(Vector3 point)
    {
        GameObject spark = GameObject.CreatePrimitive(PrimitiveType.Cube);
        spark.name = "BotImpactSpark";
        spark.transform.position = point;
        spark.transform.rotation = UnityEngine.Random.rotation;
        spark.transform.localScale = Vector3.one * 0.11f;

        Collider col = spark.GetComponent<Collider>();
        if (col != null) Destroy(col);

        Renderer rend = spark.GetComponent<Renderer>();
        if (rend != null)
        {
            if (cachedFlashMat != null) rend.sharedMaterial = cachedFlashMat;
            rend.shadowCastingMode = ShadowCastingMode.Off;
        }

        Destroy(spark, 0.09f);
    }
}

public class BossVfxPulse : MonoBehaviour
{
    public float maxRadius = 4f;
    public float duration = 0.35f;
    private float elapsed;

    void Update()
    {
        elapsed += Time.deltaTime;
        float t = Mathf.Clamp01(elapsed / Mathf.Max(0.05f, duration));
        float r = Mathf.Lerp(0.5f, maxRadius, t);
        transform.localScale = new Vector3(r, Mathf.Lerp(0.14f, 0.02f, t), r);
        if (elapsed >= duration) Destroy(gameObject);
    }
}
