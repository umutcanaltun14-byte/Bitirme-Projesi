using UnityEngine;

[RequireComponent(typeof(Collider))]
public class FinishZone : MonoBehaviour
{
    public DuelGameManager gameManager;
    public float pulseSpeed = 3.2f;

    private Vector3 baseScale;
    private Transform gateVisual;
    private Transform portalRing;
    private Light portalLight;
    private bool unlocked;
    private float lockedNoticeCooldown;

    void Awake()
    {
        if (gameManager == null)
        {
            gameManager = FindAnyObjectByType<DuelGameManager>();
        }

        Collider col = GetComponent<Collider>();
        if (col != null)
        {
            col.isTrigger = true;
        }

        gateVisual = transform.Find("FinishGlow");
        if (gateVisual != null)
        {
            baseScale = gateVisual.localScale;
        }

        CreatePortalEffects();
        SetPortalActive(false);
    }

    private void CreatePortalEffects()
    {
        Shader sh = Shader.Find("Sprites/Default");
        if (sh == null) sh = Shader.Find("Universal Render Pipeline/Lit");
        Material ringMat = new Material(sh);
        Color c = new Color(0.18f, 0.96f, 0.72f, 0.85f);
        ringMat.color = c;
        if (ringMat.HasProperty("_BaseColor")) ringMat.SetColor("_BaseColor", c);

        GameObject ring = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        ring.name = "PortalHaloRing";
        ring.transform.SetParent(transform, false);
        ring.transform.localPosition = new Vector3(0f, 1.55f, 0f);
        ring.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        ring.transform.localScale = new Vector3(2.4f, 0.06f, 2.4f);
        Collider rc = ring.GetComponent<Collider>();
        if (rc != null) Destroy(rc);
        Renderer rr = ring.GetComponent<Renderer>();
        if (rr != null)
        {
            rr.sharedMaterial = ringMat;
            rr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }
        portalRing = ring.transform;

        GameObject lObj = new GameObject("PortalLight");
        lObj.transform.SetParent(transform, false);
        lObj.transform.localPosition = new Vector3(0f, 1.8f, 0f);
        portalLight = lObj.AddComponent<Light>();
        portalLight.type = LightType.Point;
        portalLight.color = new Color(0.22f, 1f, 0.68f);
        portalLight.range = 14f;
        portalLight.intensity = 5.0f;
    }

    private void SetPortalActive(bool active)
    {
        if (gateVisual != null) gateVisual.gameObject.SetActive(active);
        if (portalRing != null) portalRing.gameObject.SetActive(active);
        if (portalLight != null) portalLight.enabled = active;
    }

    void Update()
    {
        if (lockedNoticeCooldown > 0f) lockedNoticeCooldown -= Time.deltaTime;

        bool shouldUnlock = gameManager == null || gameManager.AreAllBotsEliminated();
        if (shouldUnlock != unlocked)
        {
            unlocked = shouldUnlock;
            SetPortalActive(unlocked);
        }

        if (!unlocked) return;

        if (gateVisual != null)
        {
            float pulse = 1f + Mathf.Sin(Time.time * pulseSpeed) * 0.10f;
            gateVisual.localScale = new Vector3(baseScale.x * pulse, baseScale.y, baseScale.z * pulse);
        }
        if (portalRing != null)
        {
            portalRing.Rotate(Vector3.up * (85f * Time.deltaTime), Space.Self);
        }
        if (portalLight != null)
        {
            portalLight.intensity = 4.6f + Mathf.Sin(Time.time * 5.2f) * 1.1f;
        }
    }

    void OnTriggerEnter(Collider other)
    {
        if (other == null) return;

        FirstPersonController player = other.GetComponentInParent<FirstPersonController>();
        if (player == null) return;

        if (gameManager != null && gameManager.IsPlaying)
        {
            if (!gameManager.AreAllBotsEliminated())
            {
                if (lockedNoticeCooldown <= 0f)
                {
                    lockedNoticeCooldown = 1.6f;
                    gameManager.TriggerPickupNotice("Önce tüm botları temizle! (Kalan: " + gameManager.AliveBotCount + ")");
                }
                return;
            }
            gameManager.HandleLevelCompleted();
        }
    }
}
