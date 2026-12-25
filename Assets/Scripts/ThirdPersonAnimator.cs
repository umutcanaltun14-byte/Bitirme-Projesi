using UnityEngine;

public class ThirdPersonAnimator : MonoBehaviour
{
    public FirstPersonController fpsController;
    public HitscanWeapon weapon;

    public Transform visualRoot;
    public Transform torso;
    public Transform leftArm;
    public Transform rightArm;
    public Transform leftForearm;
    public Transform rightForearm;
    public Transform leftLeg;
    public Transform rightLeg;
    public Transform leftShin;
    public Transform rightShin;
    public Transform head;

    private float walkCycle;
    private float punchTimer;
    private float punchDuration = 0.36f;
    private int activeComboIndex; // 0: Sol Jab, 1: Sag Cross, 2: Agir Sol Krose (Hook)
    private int nextComboStep;
    private float comboResetTimer;
    private float meleeToolTimer;
    private float rangedRecoilTimer;
    private float combatStanceTimer;
    private float enemyCheckTimer;
    private bool enemyNearby;
    private float smoothGuardBlend;
    private BotController[] cachedBots;
    private HealthComponent[] cachedBotHealths;

    private const float MeleeToolDuration = 0.34f;

    public int CurrentComboIndex => activeComboIndex;
    public float CurrentPunchImpactDelay => activeComboIndex == 0 ? 0.09f : (activeComboIndex == 1 ? 0.12f : 0.15f);
    public bool IsHeavyComboHit => activeComboIndex == 2;

    private Vector3 baseVisualPos;
    private bool jointsCached;
    private Vector3 leftArmBasePos;
    private Vector3 rightArmBasePos;
    private Quaternion headBaseRot = Quaternion.identity;
    private Quaternion torsoBaseRot = Quaternion.identity;
    private Quaternion leftArmBaseRot = Quaternion.identity;
    private Quaternion rightArmBaseRot = Quaternion.identity;
    private Quaternion leftForearmBaseRot = Quaternion.identity;
    private Quaternion rightForearmBaseRot = Quaternion.identity;
    private Quaternion leftLegBaseRot = Quaternion.identity;
    private Quaternion rightLegBaseRot = Quaternion.identity;
    private Quaternion leftShinBaseRot = Quaternion.identity;
    private Quaternion rightShinBaseRot = Quaternion.identity;

    void Awake()
    {
        if (fpsController == null) fpsController = GetComponent<FirstPersonController>();
        if (weapon == null) weapon = GetComponent<HitscanWeapon>();
        AutoFindParts();
        CacheJointDefaults();
    }

    public void BindRig(CharacterModelBuilder.RigParts rig)
    {
        visualRoot = rig.visualRoot;
        head = rig.head;
        torso = rig.torso;
        leftArm = rig.leftArm;
        rightArm = rig.rightArm;
        leftLeg = rig.leftLeg;
        rightLeg = rig.rightLeg;
        jointsCached = false;
        CacheJointDefaults();
    }

    private void CacheJointDefaults()
    {
        if (visualRoot != null) baseVisualPos = visualRoot.localPosition;
        if (jointsCached) return;
        if (leftArm == null && rightArm == null) return;

        if (head != null) headBaseRot = head.localRotation;
        if (torso != null) torsoBaseRot = torso.localRotation;
        if (leftArm != null)
        {
            leftArmBasePos = leftArm.localPosition;
            leftArmBaseRot = leftArm.localRotation;
        }
        if (rightArm != null)
        {
            rightArmBasePos = rightArm.localPosition;
            rightArmBaseRot = rightArm.localRotation;
        }
        if (leftForearm != null) leftForearmBaseRot = leftForearm.localRotation;
        if (rightForearm != null) rightForearmBaseRot = rightForearm.localRotation;
        if (leftLeg != null) leftLegBaseRot = leftLeg.localRotation;
        if (rightLeg != null) rightLegBaseRot = rightLeg.localRotation;
        if (leftShin != null) leftShinBaseRot = leftShin.localRotation;
        if (rightShin != null) rightShinBaseRot = rightShin.localRotation;
        jointsCached = true;
    }

    private void AutoFindParts()
    {
        if (visualRoot == null) visualRoot = FindDeep(transform, "KahramanModel");
        if (visualRoot == null) return;
        if (head == null) head = FindDeep(visualRoot, "Kafa");
        if (torso == null) torso = FindDeep(visualRoot, "Govde");
        if (leftArm == null) leftArm = FindDeep(visualRoot, "SolKol");
        if (rightArm == null) rightArm = FindDeep(visualRoot, "SagKol");
        if (leftForearm == null) leftForearm = FindDeep(visualRoot, "SolOnKol");
        if (rightForearm == null) rightForearm = FindDeep(visualRoot, "SagOnKol");
        if (leftLeg == null) leftLeg = FindDeep(visualRoot, "SolBacak");
        if (rightLeg == null) rightLeg = FindDeep(visualRoot, "SagBacak");
        if (leftShin == null) leftShin = FindDeep(visualRoot, "SolAltBacak");
        if (rightShin == null) rightShin = FindDeep(visualRoot, "SagAltBacak");

        // Sol/Sag dunya X kontrolu (Blender FBX aynalamasina karsi kesin guvence)
        if (leftArm != null && rightArm != null && leftArm.position.x > rightArm.position.x)
        {
            Transform tmp = leftArm; leftArm = rightArm; rightArm = tmp;
        }
        if (leftForearm != null && rightForearm != null && leftForearm.position.x > rightForearm.position.x)
        {
            Transform tmp = leftForearm; leftForearm = rightForearm; rightForearm = tmp;
        }
        if (leftLeg != null && rightLeg != null && leftLeg.position.x > rightLeg.position.x)
        {
            Transform tmp = leftLeg; leftLeg = rightLeg; rightLeg = tmp;
        }
        if (leftShin != null && rightShin != null && leftShin.position.x > rightShin.position.x)
        {
            Transform tmp = leftShin; leftShin = rightShin; rightShin = tmp;
        }

        // Dirsek ve diz eklemlerini ust uzuvlara bagla (boylece kol ve bacak gercekten bukulebilir!)
        if (leftForearm != null && leftArm != null && leftForearm.parent != leftArm)
        {
            leftForearm.SetParent(leftArm, true);
        }
        if (rightForearm != null && rightArm != null && rightForearm.parent != rightArm)
        {
            rightForearm.SetParent(rightArm, true);
        }
        if (leftShin != null && leftLeg != null && leftShin.parent != leftLeg)
        {
            leftShin.SetParent(leftLeg, true);
        }
        if (rightShin != null && rightLeg != null && rightShin.parent != rightLeg)
        {
            rightShin.SetParent(rightLeg, true);
        }

        // Silah tutma noktasini sag on kola tasi
        if (rightForearm != null && rightArm != null)
        {
            Transform handMount = rightArm.Find("RightHandMount");
            if (handMount != null && handMount.parent != rightForearm)
            {
                handMount.SetParent(rightForearm, false);
                handMount.localPosition = new Vector3(0f, -0.31f, 0.05f);
                handMount.localRotation = Quaternion.Euler(90f, 0f, 0f);
            }
        }
    }

    private static Transform FindDeep(Transform parent, string name)
    {
        if (parent == null) return null;
        for (int i = 0; i < parent.childCount; i++)
        {
            Transform c = parent.GetChild(i);
            if (c.name == name) return c;
            Transform found = FindDeep(c, name);
            if (found != null) return found;
        }
        return null;
    }

    public void TriggerAttackAnim()
    {
        bool hasRanged = weapon != null && weapon.IsRangedWeapon;
        bool hasMeleeTool = weapon != null && (weapon.CurrentWeapon == WeaponType.Knife || weapon.CurrentWeapon == WeaponType.Bat);

        if (hasRanged)
        {
            rangedRecoilTimer = 0.18f;
        }
        else if (hasMeleeTool)
        {
            meleeToolTimer = MeleeToolDuration;
        }
        else
        {
            combatStanceTimer = 2.3f;
            if (comboResetTimer <= 0f) nextComboStep = 0;

            activeComboIndex = nextComboStep;
            punchDuration = activeComboIndex == 0 ? 0.34f : (activeComboIndex == 1 ? 0.40f : 0.48f);
            punchTimer = punchDuration;

            nextComboStep = (nextComboStep + 1) % 3;
            comboResetTimer = 1.05f;
        }
    }

    public void SetVisible(bool visible)
    {
        if (visualRoot != null && visualRoot.gameObject.activeSelf != visible)
        {
            visualRoot.gameObject.SetActive(visible);
        }
    }

    // 4 asamali gercekci boksor yumruk egrisi:
    // windup (0..1): gerilme/cekmek | strike (0..1): patlayici ileri vurus + darbe beklemesi
    private static void EvalRealisticPunch(float remaining, float duration, out float windup, out float strike)
    {
        windup = 0f;
        strike = 0f;
        if (remaining <= 0f || duration <= 0.01f) return;

        float t = 1f - Mathf.Clamp01(remaining / duration);

        // 1) Derin Gerilme / Anticipation (0.00 -> 0.28)
        if (t < 0.28f)
        {
            float a = t / 0.28f;
            windup = Mathf.Sin(a * Mathf.PI * 0.5f);
            strike = 0f;
        }
        // 2) Yandan Patlayici Krose / Sweep (0.28 -> 0.48)
        else if (t < 0.48f)
        {
            float a = (t - 0.28f) / 0.20f;
            windup = 1f - a;
            strike = 1f - (1f - a) * (1f - a) * (1f - a);
        }
        // 3) Darbe Beklemesi / Impact Hold (0.48 -> 0.62)
        else if (t < 0.62f)
        {
            windup = 0f;
            strike = 1f;
        }
        // 4) Garda Geri Donus / Recovery (0.62 -> 1.00)
        else
        {
            float r = (t - 0.62f) / 0.38f;
            windup = 0f;
            strike = Mathf.Cos(r * Mathf.PI * 0.5f);
        }
    }

    private static float EvalStrikeCurve(float remaining, float duration)
    {
        if (remaining <= 0f || duration <= 0.01f) return 0f;
        float t = 1f - (remaining / duration);
        if (t < 0.28f)
        {
            float a = t / 0.28f;
            return 1f - (1f - a) * (1f - a);
        }
        float r = (t - 0.28f) / 0.72f;
        return Mathf.Cos(r * Mathf.PI * 0.5f);
    }

    void Update()
    {
        if (visualRoot == null) return;
        if (!jointsCached) CacheJointDefaults();

        if (punchTimer > 0f) punchTimer = Mathf.Max(0f, punchTimer - Time.deltaTime);
        if (comboResetTimer > 0f) comboResetTimer = Mathf.Max(0f, comboResetTimer - Time.deltaTime);
        if (meleeToolTimer > 0f) meleeToolTimer = Mathf.Max(0f, meleeToolTimer - Time.deltaTime);
        if (rangedRecoilTimer > 0f) rangedRecoilTimer = Mathf.Max(0f, rangedRecoilTimer - Time.deltaTime);
        if (combatStanceTimer > 0f) combatStanceTimer = Mathf.Max(0f, combatStanceTimer - Time.deltaTime);

        // Yakinda canli dusman varsa otomatik boksor savas durusuna gec!
        enemyCheckTimer -= Time.deltaTime;
        if (enemyCheckTimer <= 0f)
        {
            enemyCheckTimer = 0.16f;
            if (cachedBots == null)
            {
                cachedBots = FindObjectsByType<BotController>(FindObjectsInactive.Include);
                cachedBotHealths = new HealthComponent[cachedBots.Length];
                for (int i = 0; i < cachedBots.Length; i++)
                {
                    cachedBotHealths[i] = cachedBots[i] != null ? cachedBots[i].GetComponent<HealthComponent>() : null;
                }
            }
            enemyNearby = false;
            for (int i = 0; i < cachedBots.Length; i++)
            {
                BotController b = cachedBots[i];
                if (b == null || !b.gameObject.activeInHierarchy) continue;
                HealthComponent bh = cachedBotHealths[i];
                if (bh != null && bh.currentHealth <= 0) continue;
                if ((b.transform.position - transform.position).sqrMagnitude <= 9.5f * 9.5f)
                {
                    enemyNearby = true;
                    break;
                }
            }
        }

        bool rolling = fpsController != null && fpsController.IsRolling;
        bool crouching = fpsController != null && fpsController.IsCrouchingOrRolling && !rolling;
        bool climbing = fpsController != null && fpsController.IsOnLadder;
        bool zipping = fpsController != null && fpsController.IsOnZipline;
        bool grounded = fpsController == null || fpsController.IsGrounded;
        bool sprinting = fpsController != null && fpsController.IsSprinting;
        float speed = fpsController != null ? fpsController.HorizontalSpeed : 0f;
        float velY = fpsController != null ? fpsController.VerticalVelocity : 0f;
        float turnBank = fpsController != null ? fpsController.TurnBank : 0f;

        // ==================== 1) GERCEKCI TOPARLANMIS TAKLA (PARKOUR ROLL) ====================
        if (rolling)
        {
            float progress = fpsController != null ? fpsController.RollProgress : 0f;
            float smooth = Mathf.SmoothStep(0f, 1f, progress);
            float tuck = Mathf.Sin(progress * Mathf.PI); // Ortada tam top seklinde toparlanir, iniste acilir

            // Tek akici 360 derece takla + yere yaklasma (havada kazik gibi donmez!)
            visualRoot.localRotation = Quaternion.Euler(smooth * 360f, 0f, 0f);
            visualRoot.localPosition = baseVisualPos + new Vector3(0f, -0.44f * tuck, 0.08f * tuck);

            if (head != null)
            {
                head.localRotation = headBaseRot * Quaternion.Euler(38f * tuck, 0f, 0f);
            }
            if (torso != null)
            {
                torso.localRotation = torsoBaseRot * Quaternion.Euler(26f * tuck, 0f, 0f);
            }
            if (leftLeg != null)
            {
                leftLeg.localRotation = leftLegBaseRot * Quaternion.Euler(-78f * tuck, 0f, -7f * tuck);
            }
            if (rightLeg != null)
            {
                rightLeg.localRotation = rightLegBaseRot * Quaternion.Euler(-78f * tuck, 0f, 7f * tuck);
            }
            if (leftShin != null)
            {
                leftShin.localRotation = leftShinBaseRot * Quaternion.Euler(115f * tuck, 0f, 0f);
            }
            if (rightShin != null)
            {
                rightShin.localRotation = rightShinBaseRot * Quaternion.Euler(115f * tuck, 0f, 0f);
            }
            if (leftArm != null)
            {
                leftArm.localPosition = leftArmBasePos + new Vector3(0.02f * tuck, -0.02f * tuck, 0.06f * tuck);
                leftArm.localRotation = leftArmBaseRot * Quaternion.Euler(-52f * tuck, 24f * tuck, -8f * tuck);
            }
            if (rightArm != null)
            {
                rightArm.localPosition = rightArmBasePos + new Vector3(-0.02f * tuck, -0.02f * tuck, 0.06f * tuck);
                rightArm.localRotation = rightArmBaseRot * Quaternion.Euler(-52f * tuck, -24f * tuck, 8f * tuck);
            }
            if (leftForearm != null)
            {
                leftForearm.localRotation = leftForearmBaseRot * Quaternion.Euler(-110f * tuck, 18f * tuck, 0f);
            }
            if (rightForearm != null)
            {
                rightForearm.localRotation = rightForearmBaseRot * Quaternion.Euler(-110f * tuck, -18f * tuck, 0f);
            }
            return;
        }

        // ==================== 2) YURUME / KOSMA / NEFES / ADIM SALLANMASI ====================
        float swing = 0f;
        float strideSin = 0f;
        float stepBounce = 0f;
        float swayRoll = 0f;

        if (climbing)
        {
            walkCycle += Time.deltaTime * 8.5f;
            strideSin = Mathf.Sin(walkCycle);
            swing = strideSin * 42f;
        }
        else if (grounded && speed > 0.25f)
        {
            float cycleRate = sprinting ? Mathf.Clamp(speed * 1.48f, 9f, 15.5f) : Mathf.Clamp(speed * 1.42f, 4.8f, 9.5f);
            walkCycle += Time.deltaTime * cycleRate;
            strideSin = Mathf.Sin(walkCycle);
            float maxLegSwing = sprinting ? 48f : Mathf.Clamp(speed * 4.4f, 16f, 32f);
            swing = strideSin * maxLegSwing;
            // Her adimda gercekci yukari-asagi yaylanma ve cok hafif kalca salinimi
            stepBounce = Mathf.Abs(strideSin) * (sprinting ? 0.072f : 0.038f);
            swayRoll = strideSin * (sprinting ? 2.6f : 1.5f);
        }
        else
        {
            walkCycle = Mathf.Lerp(walkCycle, 0f, Time.deltaTime * 8f);
            // Dururken hafif nefes alma hareketi
            if (grounded)
            {
                stepBounce = Mathf.Sin(Time.time * 2.1f) * 0.012f;
            }
        }

        // Yumruk fazlarini hesapla (gerilme + patlayici vurus)
        bool hasRanged = weapon != null && weapon.IsRangedWeapon;
        bool hasMeleeTool = weapon != null && (weapon.CurrentWeapon == WeaponType.Knife || weapon.CurrentWeapon == WeaponType.Bat);
        bool blocking = weapon != null && weapon.IsBlocking;
        float punchWindup = 0f, punchStrike = 0f;
        if (!climbing && !hasRanged && !hasMeleeTool)
        {
            EvalRealisticPunch(punchTimer, punchDuration, out punchWindup, out punchStrike);
        }

        // Yakinda dusman varken, blok yaparken veya yumruk sonrasi otomatik gercek boksor durusu!
        bool wantBoxerStance = !climbing && !hasRanged && !hasMeleeTool && !sprinting && (enemyNearby || blocking || combatStanceTimer > 0f || punchTimer > 0f);
        smoothGuardBlend = Mathf.Lerp(smoothGuardBlend, wantBoxerStance ? 1f : 0f, Time.deltaTime * 9f);
        float guardBlend = smoothGuardBlend;

        bool punchIsLeft = (activeComboIndex == 0 || activeComboIndex == 2);
        bool punchIsHook = (activeComboIndex == 2);
        float punchPower = activeComboIndex == 0 ? 0.90f : (activeComboIndex == 1 ? 1.12f : 1.25f);
        float guardBob = (guardBlend > 0.05f && grounded && speed < 1.8f) ? Mathf.Sin(Time.time * 5.8f) * 0.024f * guardBlend : 0f;

        float moveRatio = Mathf.Clamp01(speed / 10f);
        // Gercek boksor durusu: alcak ve one egik (siluetteki gibi!) + yumrukta gerilip atilma
        float stanceDrop = -0.14f * guardBlend;
        float punchRootDip = -0.07f * punchWindup * punchPower + 0.02f * punchStrike;
        float punchRootFwd = -0.06f * punchWindup * punchPower + 0.16f * punchStrike * punchPower;
        float punchRootLeanX = -7f * punchWindup * punchPower + 12f * punchStrike * punchPower;
        float punchRootBankZ = (punchIsLeft ? 1f : -1f) * (-5f * punchWindup + 6f * punchStrike) * punchPower;

        float rootLeanX = ((!climbing && grounded) ? (sprinting ? 7.5f : moveRatio * 3.2f) : (climbing ? -4f : Mathf.Clamp(-velY * 1.2f, -8f, 8f)))
                        + (10f * guardBlend) + punchRootLeanX;
        float rootBankZ = ((!climbing && speed > 0.4f) ? (-turnBank * 7.5f + swayRoll) : swayRoll) + punchRootBankZ;
        Quaternion targetVisualRot = Quaternion.Euler(rootLeanX, 0f, rootBankZ);
        visualRoot.localRotation = Quaternion.Slerp(visualRoot.localRotation, targetVisualRot, Time.deltaTime * 18f);

        Vector3 targetPos = baseVisualPos + new Vector3(0f, stepBounce + guardBob + stanceDrop + punchRootDip + (crouching ? -0.46f : 0f), punchRootFwd);
        visualRoot.localPosition = Vector3.Lerp(visualRoot.localPosition, targetPos, Time.deltaTime * 20f);

        // ==================== 3) BACAKLAR VE DIZLER (GERCEK BOKSOR GENIS AYAK DURUSU!) ====================
        if (leftLeg != null && rightLeg != null)
        {
            Quaternion targetL, targetR;
            float kneeBendL = 0f, kneeBendR = 0f;

            if (!grounded && !climbing)
            {
                float airPitch = Mathf.Clamp(velY * 2.2f, -14f, 18f);
                targetL = leftLegBaseRot * Quaternion.Euler(-30f - airPitch * 0.4f, 0f, -3f);
                targetR = rightLegBaseRot * Quaternion.Euler(14f - airPitch * 0.3f, 0f, 3f);
                kneeBendL = 42f;
                kneeBendR = 26f;
            }
            else if (crouching)
            {
                // Derin egilme: lazerlerin altindan rahat ve belirgin sekilde egilir!
                targetL = leftLegBaseRot * Quaternion.Euler(-66f + swing * 0.45f, 0f, -4f);
                targetR = rightLegBaseRot * Quaternion.Euler(-66f - swing * 0.45f, 0f, 4f);
                kneeBendL = 96f;
                kneeBendR = 96f;
            }
            else if (guardBlend > 0.1f)
            {
                // Referans siluetteki gibi: sol bacak onde diz kirik (-34° kalca, +38° diz -> kaval dik!), sag bacak geride acik!
                float walkMix = swing * 0.42f;
                float stanceL = (-34f * guardBlend) + walkMix + (punchIsLeft ? -10f : 10f) * punchStrike - 8f * punchWindup;
                float stanceR = (28f * guardBlend) - walkMix + (punchIsLeft ? 14f : -12f) * punchStrike - 8f * punchWindup;
                targetL = leftLegBaseRot * Quaternion.Euler(stanceL, 0f, -5f * guardBlend);
                targetR = rightLegBaseRot * Quaternion.Euler(stanceR, 0f, 5f * guardBlend);
                kneeBendL = 38f * guardBlend + Mathf.Max(0f, walkMix) * 0.8f;
                kneeBendR = 16f * guardBlend + Mathf.Max(0f, -walkMix) * 0.8f;
            }
            else
            {
                targetL = leftLegBaseRot * Quaternion.Euler(swing, 0f, 0f);
                targetR = rightLegBaseRot * Quaternion.Euler(-swing, 0f, 0f);
                // Yururken / kosarken dizler dogal bukulsun
                kneeBendL = Mathf.Clamp(Mathf.Max(0f, -strideSin) * (sprinting ? 64f : 34f), 0f, 70f);
                kneeBendR = Mathf.Clamp(Mathf.Max(0f, strideSin) * (sprinting ? 64f : 34f), 0f, 70f);
            }

            leftLeg.localRotation = Quaternion.Slerp(leftLeg.localRotation, targetL, Time.deltaTime * 16f);
            rightLeg.localRotation = Quaternion.Slerp(rightLeg.localRotation, targetR, Time.deltaTime * 16f);
            if (leftShin != null) leftShin.localRotation = Quaternion.Slerp(leftShin.localRotation, leftShinBaseRot * Quaternion.Euler(kneeBendL, 0f, 0f), Time.deltaTime * 16f);
            if (rightShin != null) rightShin.localRotation = Quaternion.Slerp(rightShin.localRotation, rightShinBaseRot * Quaternion.Euler(kneeBendR, 0f, 0f), Time.deltaTime * 16f);
        }

        // ==================== 4) GOVDE DONUSU (YANA EGIK BOKSOR / OKCU / BICAK-SOPA HAZIRLIGI) ====================
        bool isAimingRanged = weapon != null && weapon.IsAiming;
        float bowDraw = weapon != null ? weapon.BowDrawProgress : 0f;
        float meleeCharge = weapon != null ? weapon.MeleeChargeProgress : 0f;
        bool isBow = weapon != null && weapon.CurrentWeapon == WeaponType.Bow;
        bool isKnife = weapon != null && weapon.CurrentWeapon == WeaponType.Knife;
        bool isBat = weapon != null && weapon.CurrentWeapon == WeaponType.Bat;

        float torsoYawTotal = 0f;
        if (torso != null)
        {
            float runTwist = (!climbing && grounded && speed > 0.25f) ? (-strideSin * (sprinting ? 10f : 4.5f)) : 0f;
            float guardYaw = -28f * guardBlend;
            float weaponReadyYaw = 0f;
            if (isBow && bowDraw > 0.02f) weaponReadyYaw = -42f * bowDraw;           // Okcu yan durusu!
            else if (isAimingRanged) weaponReadyYaw = -16f;                          // Tabanca/AK nisan durusu!
            else if (isKnife && meleeCharge > 0.02f) weaponReadyYaw = 28f * meleeCharge; // Bicak saplamaya gerilme!
            else if (isBat && meleeCharge > 0.02f) weaponReadyYaw = 38f * meleeCharge;   // Sopa savurmaya gerilme!

            float sideSign = punchIsLeft ? 1f : -1f;
            float coilAngle = punchIsHook ? 44f : 36f;
            float whipAngle = punchIsHook ? 52f : 44f;
            float coilYaw = sideSign * (-coilAngle * punchWindup + whipAngle * punchStrike) * punchPower;
            torsoYawTotal = runTwist + guardYaw + weaponReadyYaw + coilYaw;

            float torsoLean = (crouching ? 28f : (sprinting ? 9f : moveRatio * 3.5f))
                            + (16f * guardBlend)
                            + (isKnife ? 10f * meleeCharge : (isBat ? -6f * meleeCharge : 0f))
                            + (-10f * punchWindup + 14f * punchStrike) * punchPower;
            Quaternion targetTorso = torsoBaseRot * Quaternion.Euler(torsoLean, torsoYawTotal, 0f);
            torso.localRotation = Quaternion.Slerp(torso.localRotation, targetTorso, Time.deltaTime * 26f);
        }

        // ==================== 5) KAFA (CENESI KAPALI, GOZLER DUSMANA KILITLI) ====================
        if (head != null)
        {
            float headYaw = 0f;
            float headPitch = 0f;
            if (guardBlend > 0.1f || punchWindup > 0.01f || punchStrike > 0.01f || isAimingRanged || bowDraw > 0.02f || meleeCharge > 0.02f)
            {
                // Govde yan dururken kafa one hedefe kilitlenir!
                headYaw = Mathf.Clamp(-torsoYawTotal * 0.82f, -40f, 40f);
                headPitch = (10f * guardBlend) + 4f * punchWindup - 3f * punchStrike;
            }
            else if (fpsController != null && !climbing)
            {
                float relYaw = Mathf.DeltaAngle(transform.eulerAngles.y, fpsController.OrbitYaw);
                if (Mathf.Abs(relYaw) < 75f)
                {
                    headYaw = Mathf.Clamp(relYaw * 0.45f, -30f, 30f);
                    headPitch = Mathf.Clamp(fpsController.OrbitPitch * 0.25f, -12f, 15f);
                }
            }
            Quaternion targetHead = headBaseRot * Quaternion.Euler(headPitch - rootLeanX * 0.35f, headYaw, 0f);
            head.localRotation = Quaternion.Slerp(head.localRotation, targetHead, Time.deltaTime * 14f);
        }

        // ==================== 6) KOLLAR (YANDAN GELEN GERCEK BOKSOR KROSELERI!) ====================
        float midArcBow = Mathf.Sin(punchStrike * Mathf.PI); // Vurus ortasinda kolu disari genis kavisle acar
        if (leftArm != null)
        {
            Vector3 offsetL = Vector3.zero;
            if (!climbing && !hasRanged && !hasMeleeTool)
            {
                if (punchWindup > 0.01f || punchStrike > 0.01f)
                {
                    if (punchIsLeft)
                    {
                        offsetL = new Vector3(
                            (-0.12f * punchWindup - 0.08f * midArcBow + 0.14f * punchStrike),
                            (-0.04f * punchWindup + 0.08f * punchStrike),
                            (-0.08f * punchWindup + 0.22f * punchStrike)
                        ) * punchPower;
                    }
                    else
                    {
                        offsetL = new Vector3(-0.02f, 0.06f, 0.08f) * Mathf.Max(punchWindup, punchStrike);
                    }
                }
                else
                {
                    // Sol el gardda hafif ILERIDE ve YUKARIDA (kas hizasi!)
                    offsetL = new Vector3(-0.03f, 0.06f, 0.09f) * guardBlend;
                }
            }
            leftArm.localPosition = Vector3.Lerp(leftArm.localPosition, leftArmBasePos + offsetL, Time.deltaTime * 30f);
        }
        if (rightArm != null)
        {
            Vector3 offsetR = Vector3.zero;
            if (!climbing && !hasRanged && !hasMeleeTool)
            {
                if (punchWindup > 0.01f || punchStrike > 0.01f)
                {
                    if (!punchIsLeft)
                    {
                        offsetR = new Vector3(
                            (0.12f * punchWindup + 0.08f * midArcBow - 0.14f * punchStrike),
                            (-0.04f * punchWindup + 0.08f * punchStrike),
                            (-0.08f * punchWindup + 0.22f * punchStrike)
                        ) * punchPower;
                    }
                    else
                    {
                        offsetR = new Vector3(0.03f, 0.02f, 0.02f) * Mathf.Max(punchWindup, punchStrike);
                    }
                }
                else
                {
                    // Sag el gardda hafif GERIDE ve ASAGIDA (cene alti!)
                    offsetR = new Vector3(0.04f, -0.02f, -0.04f) * guardBlend;
                }
            }
            rightArm.localPosition = Vector3.Lerp(rightArm.localPosition, rightArmBasePos + offsetR, Time.deltaTime * 30f);
        }

        if (zipping)
        {
            // Zipline tutunma pozu: iki kol yukari kaldirilip kabloya asilir!
            if (leftArm != null) leftArm.localRotation = Quaternion.Slerp(leftArm.localRotation, leftArmBaseRot * Quaternion.Euler(-168f, 12f, -12f), Time.deltaTime * 16f);
            if (rightArm != null) rightArm.localRotation = Quaternion.Slerp(rightArm.localRotation, rightArmBaseRot * Quaternion.Euler(-168f, -12f, 12f), Time.deltaTime * 16f);
            if (leftForearm != null) leftForearm.localRotation = Quaternion.Slerp(leftForearm.localRotation, leftForearmBaseRot * Quaternion.Euler(-14f, 0f, 0f), Time.deltaTime * 16f);
            if (rightForearm != null) rightForearm.localRotation = Quaternion.Slerp(rightForearm.localRotation, rightForearmBaseRot * Quaternion.Euler(-14f, 0f, 0f), Time.deltaTime * 16f);
        }
        else if (climbing)
        {
            if (leftArm != null) leftArm.localRotation = leftArmBaseRot * Quaternion.Euler(-110f - swing * 0.5f, 0f, 0f);
            if (rightArm != null) rightArm.localRotation = rightArmBaseRot * Quaternion.Euler(-110f + swing * 0.5f, 0f, 0f);
            if (leftForearm != null) leftForearm.localRotation = Quaternion.Slerp(leftForearm.localRotation, leftForearmBaseRot * Quaternion.Euler(-48f, 0f, 0f), Time.deltaTime * 16f);
            if (rightForearm != null) rightForearm.localRotation = Quaternion.Slerp(rightForearm.localRotation, rightForearmBaseRot * Quaternion.Euler(-48f, 0f, 0f), Time.deltaTime * 16f);
        }
        else if (hasRanged)
        {
            float recoil = Mathf.Sin((rangedRecoilTimer / 0.18f) * Mathf.PI) * 16f;
            bool reloading = weapon != null && weapon.IsReloading;
            float reloadProg = weapon != null ? weapon.ReloadProgress : 0f;

            if (reloading)
            {
                float rArc = Mathf.Sin(reloadProg * Mathf.PI);
                if (isBow)
                {
                    // Yay Reload (Yeni Ok Takma): Sol el yayi one tutar, sag el sirt/omuzdan yeni ok cekip kirise takar!
                    Quaternion lArm = Quaternion.Euler(-58f, 18f, -8f);
                    Quaternion lFore = Quaternion.Euler(-16f, 0f, 0f);
                    Quaternion rArm = Quaternion.Slerp(Quaternion.Euler(-58f, -18f, 12f), Quaternion.Euler(-118f, 26f, 30f), rArc);
                    Quaternion rFore = Quaternion.Slerp(Quaternion.Euler(-48f, 10f, 0f), Quaternion.Euler(-96f, 0f, 0f), rArc);

                    if (leftArm != null) leftArm.localRotation = Quaternion.Slerp(leftArm.localRotation, leftArmBaseRot * lArm, Time.deltaTime * 16f);
                    if (leftForearm != null) leftForearm.localRotation = Quaternion.Slerp(leftForearm.localRotation, leftForearmBaseRot * lFore, Time.deltaTime * 16f);
                    if (rightArm != null) rightArm.localRotation = Quaternion.Slerp(rightArm.localRotation, rightArmBaseRot * rArm, Time.deltaTime * 16f);
                    if (rightForearm != null) rightForearm.localRotation = Quaternion.Slerp(rightForearm.localRotation, rightForearmBaseRot * rFore, Time.deltaTime * 16f);
                }
                else
                {
                    // Silah Sarjor Degistirme: Sag el silahi goguste egik tutar, sol el belden sarjor alip takar!
                    Quaternion rArm = Quaternion.Euler(-52f, -24f, 16f);
                    Quaternion rFore = Quaternion.Euler(-46f, -18f, 0f);
                    Quaternion lArm = Quaternion.Slerp(Quaternion.Euler(-54f, 26f, 10f), Quaternion.Euler(-16f, 18f, -12f), rArc);
                    Quaternion lFore = Quaternion.Slerp(Quaternion.Euler(-58f, 22f, 0f), Quaternion.Euler(-84f, 14f, 0f), rArc);

                    if (rightArm != null) rightArm.localRotation = Quaternion.Slerp(rightArm.localRotation, rightArmBaseRot * rArm, Time.deltaTime * 16f);
                    if (rightForearm != null) rightForearm.localRotation = Quaternion.Slerp(rightForearm.localRotation, rightForearmBaseRot * rFore, Time.deltaTime * 16f);
                    if (leftArm != null) leftArm.localRotation = Quaternion.Slerp(leftArm.localRotation, leftArmBaseRot * lArm, Time.deltaTime * 16f);
                    if (leftForearm != null) leftForearm.localRotation = Quaternion.Slerp(leftForearm.localRotation, leftForearmBaseRot * lFore, Time.deltaTime * 16f);
                }
            }
            else if (isBow)
            {
                // Gercek Okcu Animasyonu: Sol el yayi gogus hizasinda DUMDUZ ILERI uzatir;
                // Sag el kirisi KAFAYA DEGIL, gogus/omuz hizasinda YATAY GERIYE ceker!
                Quaternion bowArmL = Quaternion.Slerp(Quaternion.Euler(-68f, 16f, -6f), Quaternion.Euler(-84f, 18f, -6f), bowDraw);
                Quaternion bowForeL = Quaternion.Slerp(Quaternion.Euler(-18f, 0f, 0f), Quaternion.Euler(-4f, 0f, 0f), bowDraw);
                Quaternion bowArmR = Quaternion.Slerp(Quaternion.Euler(-54f, -18f, 14f), Quaternion.Euler(-62f, -38f, 34f), bowDraw);
                Quaternion bowForeR = Quaternion.Slerp(Quaternion.Euler(-52f, 10f, 0f), Quaternion.Euler(-74f, 10f, 0f), bowDraw);

                if (leftArm != null) leftArm.localRotation = Quaternion.Slerp(leftArm.localRotation, leftArmBaseRot * bowArmL, Time.deltaTime * 16f);
                if (leftForearm != null) leftForearm.localRotation = Quaternion.Slerp(leftForearm.localRotation, leftForearmBaseRot * bowForeL, Time.deltaTime * 16f);
                if (rightArm != null) rightArm.localRotation = Quaternion.Slerp(rightArm.localRotation, rightArmBaseRot * bowArmR, Time.deltaTime * 16f);
                if (rightForearm != null) rightForearm.localRotation = Quaternion.Slerp(rightForearm.localRotation, rightForearmBaseRot * bowForeR, Time.deltaTime * 16f);
            }
            else if (isAimingRanged)
            {
                // Tabanca / AK-47 / Sniper Nisan Alma (ADS) Pozu: iki el omuz hizasinda kilitli!
                if (rightArm != null) rightArm.localRotation = Quaternion.Slerp(rightArm.localRotation, rightArmBaseRot * Quaternion.Euler(-84f - recoil, -10f, 0f), Time.deltaTime * 18f);
                if (leftArm != null) leftArm.localRotation = Quaternion.Slerp(leftArm.localRotation, leftArmBaseRot * Quaternion.Euler(-66f, 34f, 10f), Time.deltaTime * 16f);
                if (rightForearm != null) rightForearm.localRotation = Quaternion.Slerp(rightForearm.localRotation, rightForearmBaseRot * Quaternion.Euler(-12f, 0f, 0f), Time.deltaTime * 18f);
                if (leftForearm != null) leftForearm.localRotation = Quaternion.Slerp(leftForearm.localRotation, leftForearmBaseRot * Quaternion.Euler(-52f, 22f, 0f), Time.deltaTime * 16f);
            }
            else
            {
                if (rightArm != null) rightArm.localRotation = Quaternion.Slerp(rightArm.localRotation, rightArmBaseRot * Quaternion.Euler(-72f - recoil, -6f, 0f), Time.deltaTime * 18f);
                if (leftArm != null) leftArm.localRotation = Quaternion.Slerp(leftArm.localRotation, leftArmBaseRot * Quaternion.Euler(-52f, 26f, 10f), Time.deltaTime * 14f);
                if (rightForearm != null) rightForearm.localRotation = Quaternion.Slerp(rightForearm.localRotation, rightForearmBaseRot * Quaternion.Euler(-18f, 0f, 0f), Time.deltaTime * 16f);
                if (leftForearm != null) leftForearm.localRotation = Quaternion.Slerp(leftForearm.localRotation, leftForearmBaseRot * Quaternion.Euler(-42f, 16f, 0f), Time.deltaTime * 16f);
            }
        }
        else if (hasMeleeTool)
        {
            float toolArc = EvalStrikeCurve(meleeToolTimer, MeleeToolDuration);
            if (toolArc <= 0.01f && meleeCharge > 0.02f)
            {
                if (isKnife)
                {
                    // Bicak Saplamaya Hazirlanma: Sag dirsek geriye cekili, sol el onde denge/gard!
                    Quaternion kArmR = Quaternion.Slerp(Quaternion.Euler(-40f, 12f, 10f), Quaternion.Euler(18f, 22f, 22f), meleeCharge);
                    Quaternion kForeR = Quaternion.Slerp(Quaternion.Euler(-38f, 0f, 0f), Quaternion.Euler(-108f, -12f, 0f), meleeCharge);
                    Quaternion kArmL = Quaternion.Slerp(Quaternion.Euler(-24f, 14f, -10f), Quaternion.Euler(-48f, 22f, -14f), meleeCharge);
                    Quaternion kForeL = Quaternion.Slerp(Quaternion.Euler(-52f, 0f, 0f), Quaternion.Euler(-84f, 18f, 0f), meleeCharge);

                    if (rightArm != null) rightArm.localRotation = Quaternion.Slerp(rightArm.localRotation, rightArmBaseRot * kArmR, Time.deltaTime * 16f);
                    if (rightForearm != null) rightForearm.localRotation = Quaternion.Slerp(rightForearm.localRotation, rightForearmBaseRot * kForeR, Time.deltaTime * 16f);
                    if (leftArm != null) leftArm.localRotation = Quaternion.Slerp(leftArm.localRotation, leftArmBaseRot * kArmL, Time.deltaTime * 16f);
                    if (leftForearm != null) leftForearm.localRotation = Quaternion.Slerp(leftForearm.localRotation, leftForearmBaseRot * kForeL, Time.deltaTime * 16f);
                }
                else
                {
                    // Sopa Vurmaya Hazirlanma: Sag kol omzun ustune yukari kalkar, agir vurus icin gerilir!
                    Quaternion bArmR = Quaternion.Slerp(Quaternion.Euler(-40f, 18f, 14f), Quaternion.Euler(-138f, 36f, 26f), meleeCharge);
                    Quaternion bForeR = Quaternion.Slerp(Quaternion.Euler(-38f, 0f, 0f), Quaternion.Euler(-76f, -18f, 0f), meleeCharge);
                    Quaternion bArmL = Quaternion.Slerp(Quaternion.Euler(-24f, 14f, -10f), Quaternion.Euler(-56f, 34f, -12f), meleeCharge);
                    Quaternion bForeL = Quaternion.Slerp(Quaternion.Euler(-52f, 0f, 0f), Quaternion.Euler(-68f, 20f, 0f), meleeCharge);

                    if (rightArm != null) rightArm.localRotation = Quaternion.Slerp(rightArm.localRotation, rightArmBaseRot * bArmR, Time.deltaTime * 16f);
                    if (rightForearm != null) rightForearm.localRotation = Quaternion.Slerp(rightForearm.localRotation, rightForearmBaseRot * bForeR, Time.deltaTime * 16f);
                    if (leftArm != null) leftArm.localRotation = Quaternion.Slerp(leftArm.localRotation, leftArmBaseRot * bArmL, Time.deltaTime * 16f);
                    if (leftForearm != null) leftForearm.localRotation = Quaternion.Slerp(leftForearm.localRotation, leftForearmBaseRot * bForeL, Time.deltaTime * 16f);
                }
            }
            else
            {
                float meleePitch = -40f - toolArc * 68f;
                float meleeYaw = 18f - toolArc * 56f;
                if (rightArm != null) rightArm.localRotation = Quaternion.Slerp(rightArm.localRotation, rightArmBaseRot * Quaternion.Euler(meleePitch, meleeYaw, 14f), Time.deltaTime * 24f);
                if (leftArm != null) leftArm.localRotation = Quaternion.Slerp(leftArm.localRotation, leftArmBaseRot * Quaternion.Euler(-24f - swing * 0.4f, 14f, -10f), Time.deltaTime * 14f);
                if (rightForearm != null) rightForearm.localRotation = Quaternion.Slerp(rightForearm.localRotation, rightForearmBaseRot * Quaternion.Euler(-38f + toolArc * 20f, 0f, 0f), Time.deltaTime * 20f);
                if (leftForearm != null) leftForearm.localRotation = Quaternion.Slerp(leftForearm.localRotation, leftForearmBaseRot * Quaternion.Euler(-52f, 0f, 0f), Time.deltaTime * 14f);
            }
        }
        else
        {
            float armSwing = sprinting ? swing * 0.90f : swing * 0.65f;
            float idleBreathArm = (grounded && speed <= 0.25f) ? Mathf.Sin(Time.time * 2.1f) * 1.8f : 0f;
            float guardPulse = Mathf.Sin(Time.time * 5.8f) * 3.0f * guardBlend;

            // Normal yurume / kosma ust kol & dirsek bukulmesi
            Quaternion walkL = !grounded
                ? Quaternion.Euler(-22f, 0f, -18f)
                : Quaternion.Euler(-6f - armSwing + idleBreathArm, 0f, sprinting ? -10f : -7f);
            Quaternion walkR = !grounded
                ? Quaternion.Euler(-16f, 0f, 18f)
                : Quaternion.Euler(-6f + armSwing + idleBreathArm, 0f, sprinting ? 10f : 7f);

            float walkElbowBase = !grounded ? -45f : (sprinting ? -78f : (speed > 0.25f ? -26f : -12f));
            Quaternion walkForeL = Quaternion.Euler(walkElbowBase, 0f, 0f);
            Quaternion walkForeR = Quaternion.Euler(walkElbowBase, 0f, 0f);

            // ASIMETRIK GERCEK BOKSOR GARDI (Cizimdeki gibi: Sol el ileride & kas hizasinda, Sag el geride & cene altinda, AYRI!)
            Quaternion guardUpperL = blocking
                ? Quaternion.Euler(-48f, 16f, -16f)
                : Quaternion.Euler(-54f + guardPulse * 0.5f, 10f, -16f); // Sol kol daha yukari & ileri!
            Quaternion guardUpperR = blocking
                ? Quaternion.Euler(-42f, -16f, 16f)
                : Quaternion.Euler(-18f - guardPulse * 0.5f, -10f, 18f); // Sag kol daha geride & alcakta!

            Quaternion guardForeL = blocking
                ? Quaternion.Euler(-114f, 20f, 0f)
                : Quaternion.Euler(-82f + guardPulse, 12f, 0f);   // Sol yumruk kas hizasinda one uzanir!
            Quaternion guardForeR = blocking
                ? Quaternion.Euler(-126f, -20f, 0f)
                : Quaternion.Euler(-122f - guardPulse, -18f, 0f); // Sag yumruk cene altinda kapali!

            Quaternion baseL = Quaternion.Slerp(walkL, guardUpperL, guardBlend);
            Quaternion baseR = Quaternion.Slerp(walkR, guardUpperR, guardBlend);
            Quaternion baseForeL = Quaternion.Slerp(walkForeL, guardForeL, guardBlend);
            Quaternion baseForeR = Quaternion.Slerp(walkForeR, guardForeR, guardBlend);

            // YANDAN GELEN BUKULU DIRSEKLI GERCEK BOKSOR KROSELERI (HOOK!)
            Quaternion targetL = baseL;
            Quaternion targetR = baseR;
            Quaternion targetForeL = baseForeL;
            Quaternion targetForeR = baseForeR;

            if (punchWindup > 0.005f || punchStrike > 0.005f)
            {
                float activeBlend = Mathf.Clamp01(punchWindup + punchStrike);
                if (punchIsLeft)
                {
                    // Sol Krose: Ust kol yana acilirken DIRSEK 90° BUKULU KALIR ve yatay kavisle vurur!
                    float windPitch = punchIsHook ? -46f : -56f;
                    float windYaw = punchIsHook ? -74f : -58f;
                    float windRoll = punchIsHook ? -68f : -56f;

                    float hitPitch = -84f;
                    float hitYaw = punchIsHook ? 54f : 44f;
                    float hitRoll = punchIsHook ? -42f : -36f;

                    float p = Mathf.Lerp(windPitch, hitPitch, punchStrike);
                    float y = Mathf.Lerp(windYaw, hitYaw, punchStrike);
                    float r = Mathf.Lerp(windRoll, hitRoll, punchStrike) - midArcBow * 16f;

                    targetL = Quaternion.Slerp(baseL, Quaternion.Euler(p, y, r), activeBlend);
                    targetForeL = Quaternion.Slerp(baseForeL, Quaternion.Euler(-92f, 22f, 0f), activeBlend);

                    // Sag el cene gardini sikica korur
                    targetR = Quaternion.Slerp(baseR, Quaternion.Euler(-28f, -18f, 16f), activeBlend);
                    targetForeR = Quaternion.Slerp(baseForeR, Quaternion.Euler(-130f, -26f, 0f), activeBlend);
                }
                else
                {
                    // Sag Krose: Ust kol sag yana acilirken DIRSEK 90° BUKULU KALIR ve yatay kavisle vurur!
                    float p = Mathf.Lerp(-52f, -86f, punchStrike);
                    float y = Mathf.Lerp(64f, -48f, punchStrike);
                    float r = Mathf.Lerp(60f, 38f, punchStrike) + midArcBow * 16f;

                    targetR = Quaternion.Slerp(baseR, Quaternion.Euler(p, y, r), activeBlend);
                    targetForeR = Quaternion.Slerp(baseForeR, Quaternion.Euler(-92f, -22f, 0f), activeBlend);

                    // Sol el cene gardini sikica korur
                    targetL = Quaternion.Slerp(baseL, Quaternion.Euler(-28f, 18f, -16f), activeBlend);
                    targetForeL = Quaternion.Slerp(baseForeL, Quaternion.Euler(-130f, 26f, 0f), activeBlend);
                }
            }

            Quaternion finalL = leftArmBaseRot * targetL;
            Quaternion finalR = rightArmBaseRot * targetR;
            Quaternion finalForeL = leftForearmBaseRot * targetForeL;
            Quaternion finalForeR = rightForearmBaseRot * targetForeR;
            bool snapping = (punchWindup > 0.01f || punchStrike > 0.01f);
            float armSpd = snapping ? 36f : 16f;

            if (leftArm != null) leftArm.localRotation = Quaternion.Slerp(leftArm.localRotation, finalL, Time.deltaTime * armSpd);
            if (rightArm != null) rightArm.localRotation = Quaternion.Slerp(rightArm.localRotation, finalR, Time.deltaTime * armSpd);
            if (leftForearm != null) leftForearm.localRotation = Quaternion.Slerp(leftForearm.localRotation, finalForeL, Time.deltaTime * armSpd);
            if (rightForearm != null) rightForearm.localRotation = Quaternion.Slerp(rightForearm.localRotation, finalForeR, Time.deltaTime * armSpd);
        }
    }
}
