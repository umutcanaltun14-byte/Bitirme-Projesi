using UnityEngine;

public enum TrapType
{
    BlinkingLaser,
    SweepingLaser,
    SpinningBlade,
    RisingSpikes,
    StaticLaser
}

public class TrapHazard : MonoBehaviour
{
    public TrapType trapType = TrapType.BlinkingLaser;
    public int damage = 24;
    public float damageCooldown = 0.65f;
    public float cycleSpeed = 1.6f;
    public float sweepDistance = 3.2f;
    public float spinSpeed = 115f;
    public float beamLength = 10f;
    public bool beamAlongX = true;
    public Vector3 sweepAxis = Vector3.forward;

    private Vector3 startLocalPos;
    private Transform hazardPart;
    private Collider hazardCollider;
    private Renderer[] hazardRenderers;
    private FirstPersonController cachedPlayer;
    private CharacterController cachedPlayerCC;
    private HealthComponent cachedPlayerHealth;
    private DuelGameManager cachedGM;
    private AudioSource trapAudio;
    private float nextDamageTime;
    private bool hazardActive = true;

    void Awake()
    {
        startLocalPos = transform.localPosition;
        hazardPart = transform.Find("HazardMesh");
        if (hazardPart == null) hazardPart = transform;
        hazardCollider = hazardPart.GetComponentInChildren<Collider>();
        if (hazardCollider != null) hazardCollider.isTrigger = true;
        hazardRenderers = hazardPart.GetComponentsInChildren<Renderer>(true);

        trapAudio = gameObject.AddComponent<AudioSource>();
        trapAudio.playOnAwake = false;
        trapAudio.spatialBlend = 0.7f;
    }

    private void CachePlayerIfNeeded()
    {
        if (cachedPlayer == null)
        {
            cachedPlayer = FindAnyObjectByType<FirstPersonController>();
            if (cachedPlayer != null)
            {
                cachedPlayerCC = cachedPlayer.GetComponent<CharacterController>();
                cachedPlayerHealth = cachedPlayer.GetComponent<HealthComponent>();
            }
        }
        if (cachedGM == null) cachedGM = FindAnyObjectByType<DuelGameManager>();
    }

    void Update()
    {
        CachePlayerIfNeeded();
        if (cachedGM != null && !cachedGM.IsPlaying) return;

        switch (trapType)
        {
            case TrapType.StaticLaser:
                SetHazardActive(true);
                break;

            case TrapType.BlinkingLaser:
                float phase = Mathf.Repeat(Time.time * cycleSpeed, 2.6f);
                SetHazardActive(phase < 1.35f);
                break;

            case TrapType.SweepingLaser:
                SetHazardActive(true);
                float offset = Mathf.Sin(Time.time * cycleSpeed) * sweepDistance;
                transform.localPosition = startLocalPos + sweepAxis.normalized * offset;
                break;

            case TrapType.SpinningBlade:
                SetHazardActive(true);
                transform.Rotate(Vector3.up * (spinSpeed * Time.deltaTime), Space.Self);
                break;

            case TrapType.RisingSpikes:
                float s = Mathf.Sin(Time.time * cycleSpeed);
                float lift = Mathf.Clamp01((s + 0.2f) * 1.6f);
                hazardPart.localPosition = new Vector3(0f, Mathf.Lerp(-0.78f, 0.14f, lift), 0f);
                hazardActive = lift > 0.35f;
                if (hazardCollider != null) hazardCollider.enabled = hazardActive;
                break;
        }

        CheckPlayerHit();
    }

    private void CheckPlayerHit()
    {
        if (!hazardActive || Time.time < nextDamageTime) return;
        if (cachedPlayer == null || cachedPlayerHealth == null || cachedPlayerHealth.currentHealth <= 0) return;
        if (cachedPlayer.IsOnZipline) return;

        // Oyuncunun GERCEK ayaktan kafaya yuksekligi (egilince 1.10m'ye iner, ziplayinca yukselir!)
        Bounds pb = cachedPlayerCC != null
            ? cachedPlayerCC.bounds
            : new Bounds(cachedPlayer.transform.position, new Vector3(0.84f, 1.9f, 0.84f));

        float feetY = pb.min.y + 0.08f;
        float headY = pb.max.y - (cachedPlayer.IsCrouchingOrRolling ? 0.14f : 0.08f);
        Vector3 pCenter = pb.center;
        float playerRadius = 0.35f;

        bool hit = false;

        if (trapType == TrapType.SpinningBlade)
        {
            // Gercek donen cubuk segment mesafesi!
            // Ayak cubugun ustundeyse (zipladiysan) CARPMAZ, yerde duruyorsan KESIN CARPAR!
            float bladeY = hazardPart.position.y;
            float bladeHalfH = 0.15f;
            if (headY >= bladeY - bladeHalfH && feetY <= bladeY + bladeHalfH)
            {
                Vector3 halfAxis = hazardPart.right * (beamLength * 0.5f);
                Vector3 segA = hazardPart.position - halfAxis;
                Vector3 segB = hazardPart.position + halfAxis;
                float distXZ = DistancePointToSegmentXZ(pCenter, segA, segB);
                hit = distXZ <= (playerRadius + 0.18f);
            }
        }
        else if (trapType == TrapType.BlinkingLaser || trapType == TrapType.SweepingLaser || trapType == TrapType.StaticLaser)
        {
            // Gercek ince lazer isini mesafesi:
            // Alcak lazerden (y=+0.48) ziplayarak, yuksek lazerden (y=+1.48) egilerek %100 kacabilirsin!
            float laserY = hazardPart.position.y;
            float beamR = 0.09f;
            if (headY >= laserY - beamR && feetY <= laserY + beamR)
            {
                Vector3 axis = beamAlongX ? transform.right : transform.forward;
                Vector3 halfVec = axis * (beamLength * 0.5f);
                Vector3 segA = hazardPart.position - halfVec;
                Vector3 segB = hazardPart.position + halfVec;
                float distXZ = DistancePointToSegmentXZ(pCenter, segA, segB);
                hit = distXZ <= (playerRadius + beamR);
            }
        }
        else if (trapType == TrapType.RisingSpikes && hazardCollider != null && hazardCollider.enabled)
        {
            Bounds hb = hazardCollider.bounds;
            if (hb.Intersects(pb) && feetY <= hb.max.y - 0.06f)
            {
                hit = true;
            }
        }

        if (hit)
        {
            nextDamageTime = Time.time + damageCooldown;
            cachedPlayerHealth.TakeDamage(damage);
            if (cachedGM != null) cachedGM.TriggerPlayerDamageFlash();
            SoundEffects.PlayHitCharacter(trapAudio, 0.72f);
        }
    }

    private static float DistancePointToSegmentXZ(Vector3 p, Vector3 a, Vector3 b)
    {
        Vector2 p2 = new Vector2(p.x, p.z);
        Vector2 a2 = new Vector2(a.x, a.z);
        Vector2 b2 = new Vector2(b.x, b.z);
        Vector2 ab = b2 - a2;
        float lenSq = ab.sqrMagnitude;
        if (lenSq < 0.0001f) return Vector2.Distance(p2, a2);
        float t = Mathf.Clamp01(Vector2.Dot(p2 - a2, ab) / lenSq);
        Vector2 closest = a2 + ab * t;
        return Vector2.Distance(p2, closest);
    }

    private void SetHazardActive(bool active)
    {
        hazardActive = active;
        if (hazardCollider != null && hazardCollider.enabled != active) hazardCollider.enabled = active;
        if (hazardRenderers != null)
        {
            for (int i = 0; i < hazardRenderers.Length; i++)
            {
                if (hazardRenderers[i] != null && hazardRenderers[i].enabled != active)
                    hazardRenderers[i].enabled = active;
            }
        }
    }
}
