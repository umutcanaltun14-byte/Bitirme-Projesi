using UnityEngine;
using UnityEngine.Rendering;

public enum BossProjType
{
    SwordSlashLow,
    SwordSlashHigh,
    CrimsonEnergyOrb,
    GroundShockwaveRing
}

public class BossProjectile : MonoBehaviour
{
    public BossProjType projType = BossProjType.CrimsonEnergyOrb;
    public Vector3 moveDirection = Vector3.forward;
    public float speed = 22f;
    public float lifetime = 3.2f;
    public int damage = 24;
    public float hitRadius = 0.65f;
    public float slashHalfWidth = 2.2f;
    public float maxRingRadius = 17f;

    private float elapsed;
    private float currentRingRadius = 1.2f;
    private bool hasHitPlayer;
    private FirstPersonController cachedPlayer;
    private CharacterController cachedCC;
    private HealthComponent cachedPlayerHealth;
    private DuelGameManager cachedGM;
    private AudioSource audioSrc;
    private Material ownRedMat;
    private Material ownCoreMat;
    private Transform ringVisual;

    public static BossProjectile Spawn(
        BossProjType type,
        Vector3 position,
        Vector3 direction,
        int dmg,
        float spd)
    {
        GameObject go = new GameObject("BossProj_" + type);
        go.transform.position = position;
        Vector3 dir = direction.sqrMagnitude > 0.001f ? direction.normalized : Vector3.forward;
        go.transform.rotation = Quaternion.LookRotation(dir, Vector3.up);

        BossProjectile bp = go.AddComponent<BossProjectile>();
        bp.projType = type;
        bp.moveDirection = dir;
        bp.damage = dmg;
        bp.speed = spd;
        bp.BuildVisuals();
        return bp;
    }

    void Awake()
    {
        audioSrc = gameObject.AddComponent<AudioSource>();
        audioSrc.playOnAwake = false;
        audioSrc.spatialBlend = 0.65f;
    }

    void OnDestroy()
    {
        if (ownRedMat != null) Destroy(ownRedMat);
        if (ownCoreMat != null) Destroy(ownCoreMat);
    }

    private void BuildVisuals()
    {
        Shader sh = Shader.Find("Universal Render Pipeline/Unlit");
        if (sh == null) sh = Shader.Find("Sprites/Default");

        ownRedMat = new Material(sh);
        Color redC = new Color(1.0f, 0.08f, 0.08f, 0.96f);
        ownRedMat.color = redC;
        if (ownRedMat.HasProperty("_BaseColor")) ownRedMat.SetColor("_BaseColor", redC);
        if (ownRedMat.HasProperty("_EmissionColor")) { ownRedMat.EnableKeyword("_EMISSION"); ownRedMat.SetColor("_EmissionColor", redC * 4.5f); }

        ownCoreMat = new Material(sh);
        Color coreC = new Color(1.0f, 0.88f, 0.62f, 0.98f);
        ownCoreMat.color = coreC;
        if (ownCoreMat.HasProperty("_BaseColor")) ownCoreMat.SetColor("_BaseColor", coreC);
        if (ownCoreMat.HasProperty("_EmissionColor")) { ownCoreMat.EnableKeyword("_EMISSION"); ownCoreMat.SetColor("_EmissionColor", coreC * 5.0f); }

        if (projType == BossProjType.SwordSlashLow || projType == BossProjType.SwordSlashHigh)
        {
            // Parlak kavisli Blender 3D kizil kilic hilali silueti!
            slashHalfWidth = 2.35f;
            hitRadius = 0.22f;
            lifetime = 2.4f;

            GameObject slashFbx = Resources.Load<GameObject>("VFX/VFX_SwordSlashCrescent");
            if (slashFbx != null)
            {
                GameObject inst = Instantiate(slashFbx, transform, false);
                inst.name = "BlenderSlashCrescent";
                inst.transform.localPosition = Vector3.zero;
                inst.transform.localRotation = Quaternion.identity;
                inst.transform.localScale = Vector3.one * 1.05f;
                Collider[] cols = inst.GetComponentsInChildren<Collider>(true);
                for (int i = 0; i < cols.Length; i++) Destroy(cols[i]);
                Renderer[] rends = inst.GetComponentsInChildren<Renderer>(true);
                for (int i = 0; i < rends.Length; i++) rends[i].shadowCastingMode = ShadowCastingMode.Off;
            }
            else
            {
                MakePart("HilalMerkez", PrimitiveType.Cube, new Vector3(0f, 0f, 0.16f), Vector3.zero, new Vector3(2.4f, 0.12f, 0.55f), ownRedMat);
                MakePart("HilalCekirdek", PrimitiveType.Cube, new Vector3(0f, 0f, 0.22f), Vector3.zero, new Vector3(2.2f, 0.06f, 0.28f), ownCoreMat);
                MakePart("HilalSol", PrimitiveType.Cube, new Vector3(-1.62f, 0f, -0.14f), new Vector3(0f, 24f, 0f), new Vector3(1.55f, 0.10f, 0.40f), ownRedMat);
                MakePart("HilalSag", PrimitiveType.Cube, new Vector3( 1.62f, 0f, -0.14f), new Vector3(0f, -24f, 0f), new Vector3(1.55f, 0.10f, 0.40f), ownRedMat);
                MakePart("HilalSolCek", PrimitiveType.Cube, new Vector3(-1.58f, 0f, -0.08f), new Vector3(0f, 24f, 0f), new Vector3(1.35f, 0.05f, 0.18f), ownCoreMat);
                MakePart("HilalSagCek", PrimitiveType.Cube, new Vector3( 1.58f, 0f, -0.08f), new Vector3(0f, -24f, 0f), new Vector3(1.35f, 0.05f, 0.18f), ownCoreMat);
            }
        }
        else if (projType == BossProjType.CrimsonEnergyOrb)
        {
            // Blender 3D dikenli donen Kizil Seytan Guc Topu!
            hitRadius = 0.62f;
            lifetime = 3.5f;

            GameObject orbFbx = Resources.Load<GameObject>("VFX/VFX_DemonEnergyOrb");
            if (orbFbx != null)
            {
                GameObject inst = Instantiate(orbFbx, transform, false);
                inst.name = "BlenderDemonOrb";
                inst.transform.localPosition = Vector3.zero;
                inst.transform.localRotation = Quaternion.identity;
                inst.transform.localScale = Vector3.one * 1.15f;
                Collider[] cols = inst.GetComponentsInChildren<Collider>(true);
                for (int i = 0; i < cols.Length; i++) Destroy(cols[i]);
                Renderer[] rends = inst.GetComponentsInChildren<Renderer>(true);
                for (int i = 0; i < rends.Length; i++) rends[i].shadowCastingMode = ShadowCastingMode.Off;
            }
            else
            {
                MakePart("TopDis", PrimitiveType.Sphere, Vector3.zero, Vector3.zero, Vector3.one * 0.88f, ownRedMat);
                MakePart("TopCekirdek", PrimitiveType.Sphere, Vector3.zero, Vector3.zero, Vector3.one * 0.46f, ownCoreMat);
                MakePart("TopKuyruk", PrimitiveType.Sphere, new Vector3(0f, 0f, -0.58f), Vector3.zero, new Vector3(0.42f, 0.42f, 1.15f), ownRedMat);
            }
        }
        else if (projType == BossProjType.GroundShockwaveRing)
        {
            // Yerde yayilan kizil sok dalgasi halkasi (Space ile ustunden atlanir!)
            lifetime = 1.65f;
            currentRingRadius = 1.4f;
            GameObject rRoot = new GameObject("RingVisual");
            rRoot.transform.SetParent(transform, false);
            ringVisual = rRoot.transform;

            // 16 parcali gercek ici bos parlak halka (oyuncu halkanin kenarini net gorur ve ustunden atlar!)
            const int segs = 16;
            for (int i = 0; i < segs; i++)
            {
                float ang = (i / (float)segs) * Mathf.PI * 2f;
                Vector3 lp = new Vector3(Mathf.Cos(ang), 0.14f, Mathf.Sin(ang));
                Vector3 rot = new Vector3(0f, -ang * Mathf.Rad2Deg, 0f);
                GameObject seg = MakePart("Seg_" + i, PrimitiveType.Cube, lp, rot, new Vector3(0.14f, 0.28f, 0.44f), ownRedMat, ringVisual);
                MakePart("SegC_" + i, PrimitiveType.Cube, new Vector3(0f, 0.08f, 0f), Vector3.zero, new Vector3(0.55f, 0.45f, 0.92f), ownCoreMat, seg.transform);
            }
            ringVisual.localScale = new Vector3(currentRingRadius, 1f, currentRingRadius);
        }
    }

    private GameObject MakePart(string name, PrimitiveType prim, Vector3 pos, Vector3 euler, Vector3 scale, Material mat, Transform parentOverride = null)
    {
        GameObject p = GameObject.CreatePrimitive(prim);
        p.name = name;
        p.transform.SetParent(parentOverride != null ? parentOverride : transform, false);
        p.transform.localPosition = pos;
        p.transform.localRotation = Quaternion.Euler(euler);
        p.transform.localScale = scale;
        Collider c = p.GetComponent<Collider>();
        if (c != null) Destroy(c);
        Renderer r = p.GetComponent<Renderer>();
        if (r != null)
        {
            r.sharedMaterial = mat;
            r.shadowCastingMode = ShadowCastingMode.Off;
        }
        return p;
    }

    private void CachePlayer()
    {
        if (cachedPlayer == null)
        {
            cachedPlayer = FindAnyObjectByType<FirstPersonController>();
            if (cachedPlayer != null)
            {
                cachedCC = cachedPlayer.GetComponent<CharacterController>();
                cachedPlayerHealth = cachedPlayer.GetComponent<HealthComponent>();
            }
        }
        if (cachedGM == null) cachedGM = FindAnyObjectByType<DuelGameManager>();
    }

    void Update()
    {
        CachePlayer();
        if (cachedGM != null && !cachedGM.IsPlaying) return;

        elapsed += Time.deltaTime;
        if (elapsed >= lifetime)
        {
            Destroy(gameObject);
            return;
        }

        if (projType == BossProjType.GroundShockwaveRing)
        {
            currentRingRadius += speed * Time.deltaTime;
            if (ringVisual != null)
            {
                ringVisual.localScale = new Vector3(currentRingRadius, 1f, currentRingRadius);
            }
            CheckRingHit();
            if (currentRingRadius >= maxRingRadius) Destroy(gameObject);
            return;
        }

        float stepDist = speed * Time.deltaTime;
        // Duvara / sipere carpma kontrolu (guc toplari ve kilic dalgalari kalin duvarlara carpinca patlar!)
        if (projType == BossProjType.CrimsonEnergyOrb)
        {
            if (Physics.Raycast(transform.position, moveDirection, out RaycastHit wallHit, stepDist + 0.35f, ~0, QueryTriggerInteraction.Ignore))
            {
                if (wallHit.collider.GetComponentInParent<FirstPersonController>() == null &&
                    wallHit.collider.GetComponentInParent<BotController>() == null)
                {
                    SpawnBurst(wallHit.point);
                    Destroy(gameObject);
                    return;
                }
            }
            transform.Rotate(Vector3.forward * (360f * Time.deltaTime), Space.Self);
        }

        transform.position += moveDirection * stepDist;
        CheckProjectileHit();
    }

    private void CheckProjectileHit()
    {
        if (hasHitPlayer || cachedPlayer == null || cachedPlayerHealth == null || cachedPlayerHealth.currentHealth <= 0) return;

        // Takla (C) esnasinda kisa dodge dokunulmazligi (beceri odulu!)
        if (cachedPlayer.IsRolling && cachedPlayer.RollProgress > 0.12f && cachedPlayer.RollProgress < 0.78f) return;

        Bounds pb = cachedCC != null
            ? cachedCC.bounds
            : new Bounds(cachedPlayer.transform.position, new Vector3(0.84f, 1.9f, 0.84f));

        float feetY = pb.min.y + 0.08f;
        float headY = pb.max.y - (cachedPlayer.IsCrouchingOrRolling ? 0.14f : 0.08f);
        bool hit = false;

        if (projType == BossProjType.SwordSlashLow || projType == BossProjType.SwordSlashHigh)
        {
            float py = transform.position.y;
            if (headY >= py - 0.16f && feetY <= py + 0.16f)
            {
                Vector3 toP = pb.center - transform.position;
                float fwdDot = Mathf.Abs(Vector3.Dot(new Vector3(toP.x, 0f, toP.z), new Vector3(moveDirection.x, 0f, moveDirection.z).normalized));
                float rightDot = Mathf.Abs(Vector3.Dot(new Vector3(toP.x, 0f, toP.z), transform.right));
                if (fwdDot <= 0.68f && rightDot <= slashHalfWidth)
                {
                    hit = true;
                }
            }
        }
        else if (projType == BossProjType.CrimsonEnergyOrb)
        {
            Vector3 closest = pb.ClosestPoint(transform.position);
            if (Vector3.Distance(closest, transform.position) <= hitRadius)
            {
                hit = true;
            }
        }

        if (hit)
        {
            hasHitPlayer = true;
            cachedPlayerHealth.TakeDamage(damage);
            if (cachedGM != null) cachedGM.TriggerPlayerDamageFlash();
            SoundEffects.PlayHitCharacter(audioSrc, 0.82f);
            SpawnBurst(pb.center);
            Destroy(gameObject);
        }
    }

    private void CheckRingHit()
    {
        if (hasHitPlayer || cachedPlayer == null || cachedPlayerHealth == null || cachedPlayerHealth.currentHealth <= 0) return;
        if (cachedPlayer.IsRolling && cachedPlayer.RollProgress > 0.12f && cachedPlayer.RollProgress < 0.72f) return;

        Bounds pb = cachedCC != null
            ? cachedCC.bounds
            : new Bounds(cachedPlayer.transform.position, new Vector3(0.84f, 1.9f, 0.84f));

        float feetY = pb.min.y;
        float ringY = transform.position.y;
        // Oyuncu yerdeyse (ziplamadiysa!) ve halka ayagindan geciyorsa vurur!
        if (feetY <= ringY + 0.42f && feetY >= ringY - 1.2f)
        {
            float horizDist = Vector2.Distance(new Vector2(pb.center.x, pb.center.z), new Vector2(transform.position.x, transform.position.z));
            if (Mathf.Abs(horizDist - currentRingRadius) <= 0.78f)
            {
                hasHitPlayer = true;
                cachedPlayerHealth.TakeDamage(damage);
                if (cachedGM != null) cachedGM.TriggerPlayerDamageFlash();
                SoundEffects.PlayHitCharacter(audioSrc, 0.85f);
                SpawnBurst(pb.center);
            }
        }
    }

    private void SpawnBurst(Vector3 point)
    {
        for (int i = 0; i < 6; i++)
        {
            GameObject sp = GameObject.CreatePrimitive(PrimitiveType.Cube);
            sp.name = "BossProjSpark";
            sp.transform.position = point + Random.insideUnitSphere * 0.25f;
            sp.transform.rotation = Random.rotation;
            sp.transform.localScale = Vector3.one * 0.16f;
            Collider c = sp.GetComponent<Collider>();
            if (c != null) Destroy(c);
            Renderer r = sp.GetComponent<Renderer>();
            if (r != null && ownRedMat != null)
            {
                r.sharedMaterial = ownRedMat;
                r.shadowCastingMode = ShadowCastingMode.Off;
            }
            Destroy(sp, 0.20f);
        }
    }
}
