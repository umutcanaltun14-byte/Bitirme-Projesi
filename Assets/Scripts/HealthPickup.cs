using UnityEngine;
using UnityEngine.Rendering;

[RequireComponent(typeof(Collider))]
public class HealthPickup : MonoBehaviour
{
    public float rotateSpeed = 62f;
    public float bobAmplitude = 0.12f;
    public float bobSpeed = 2.8f;
    public float respawnSeconds = 0f; // 0 = bolum boyu tek kullanimlik (yeniden baslatinca sifirlanir)

    private Transform visualRoot;
    private Vector3 baseVisualPos;
    private Material runtimeHeartMat;
    private Material runtimeGlowMat;
    private AudioSource audioSource;
    private bool collected;
    private float respawnTimer;

    void Awake()
    {
        Collider col = GetComponent<Collider>();
        if (col != null) col.isTrigger = true;
        audioSource = gameObject.AddComponent<AudioSource>();
        audioSource.playOnAwake = false;
        audioSource.spatialBlend = 0f;
        EnsureVisuals();
    }

    void OnDestroy()
    {
        if (runtimeHeartMat != null) Destroy(runtimeHeartMat);
        if (runtimeGlowMat != null) Destroy(runtimeGlowMat);
    }

    public static int CalculateHealAmount(BotDifficulty difficulty, int levelNumber)
    {
        if (levelNumber <= 0) return 100; // Poligon
        float t = Mathf.Clamp01((levelNumber - 1) / 9f);

        float raw;
        switch (difficulty)
        {
            case BotDifficulty.Easy:
                // Kolay: 1. bolumde 100 can, ilerledikce 60 cana iner
                raw = Mathf.Lerp(100f, 60f, t);
                break;
            case BotDifficulty.Hard:
                // Zor: 1. bolumde 55 can, ilerledikce 25 cana iner
                raw = Mathf.Lerp(55f, 25f, t);
                break;
            default:
                // Normal: 1. bolumde 100 can, ilerledikce 40 cana iner
                raw = Mathf.Lerp(100f, 40f, t);
                break;
        }

        // 5'in katlarina temiz yuvarla
        return Mathf.Clamp(Mathf.RoundToInt(raw / 5f) * 5, 20, 100);
    }

    private void EnsureVisuals()
    {
        Shader spr = Shader.Find("Sprites/Default");
        if (spr == null) spr = Shader.Find("Universal Render Pipeline/Unlit");
        runtimeHeartMat = new Material(spr) { color = new Color(1.0f, 0.22f, 0.36f, 0.90f) };
        runtimeGlowMat = new Material(spr) { color = new Color(1.0f, 0.36f, 0.52f, 0.26f) };

        visualRoot = transform.Find("HeartHoloRoot");
        if (visualRoot == null)
        {
            // Alt spot isigi ve yukselen pembe-kirmizi hologram huzmesi
            if (transform.Find("HeartBeam") == null)
            {
                MakePart("HeartBeam", transform, PrimitiveType.Cylinder,
                    new Vector3(0f, 0.65f, 0f), Vector3.zero, new Vector3(0.88f, 1.15f, 0.88f), runtimeGlowMat);
            }

            if (transform.Find("HeartLight") == null)
            {
                GameObject lObj = new GameObject("HeartLight");
                lObj.transform.SetParent(transform, false);
                lObj.transform.localPosition = new Vector3(0f, 0.45f, 0f);
                Light pt = lObj.AddComponent<Light>();
                pt.type = LightType.Point;
                pt.color = new Color(1.0f, 0.26f, 0.42f);
                pt.range = 5.2f;
                pt.intensity = 2.4f;
            }

            GameObject v = new GameObject("HeartHoloRoot");
            v.transform.SetParent(transform, false);
            v.transform.localPosition = new Vector3(0f, 0.76f, 0f);
            visualRoot = v.transform;

            // Blender 5.3 ile modellenmis puruzsuz 3D parlayan kalp + medikal arti!
            GameObject heartFbx = Resources.Load<GameObject>("Props/Prop_HeartHolo");
            if (heartFbx != null)
            {
                GameObject inst = Instantiate(heartFbx, visualRoot, false);
                inst.name = "BlenderHeartHolo";
                inst.transform.localPosition = Vector3.zero;
                inst.transform.localRotation = Quaternion.identity;
                inst.transform.localScale = Vector3.one * 1.25f;
                Collider[] cols = inst.GetComponentsInChildren<Collider>(true);
                for (int i = 0; i < cols.Length; i++) Destroy(cols[i]);
                Renderer[] rends = inst.GetComponentsInChildren<Renderer>(true);
                for (int i = 0; i < rends.Length; i++) rends[i].shadowCastingMode = ShadowCastingMode.Off;
            }
            else
            {
                // Fallback 3D Kalp silueti
                MakePart("Kalp_SolLob", visualRoot, PrimitiveType.Sphere, new Vector3(-0.15f, 0.14f, 0f), Vector3.zero, new Vector3(0.32f, 0.32f, 0.22f), runtimeHeartMat);
                MakePart("Kalp_SagLob", visualRoot, PrimitiveType.Sphere, new Vector3( 0.15f, 0.14f, 0f), Vector3.zero, new Vector3(0.32f, 0.32f, 0.22f), runtimeHeartMat);
                MakePart("Kalp_SolGovde", visualRoot, PrimitiveType.Cube, new Vector3(-0.08f, -0.04f, 0f), new Vector3(0f, 0f, -45f), new Vector3(0.28f, 0.36f, 0.17f), runtimeHeartMat);
                MakePart("Kalp_SagGovde", visualRoot, PrimitiveType.Cube, new Vector3( 0.08f, -0.04f, 0f), new Vector3(0f, 0f,  45f), new Vector3(0.28f, 0.36f, 0.17f), runtimeHeartMat);
                MakePart("Kalp_AltUc", visualRoot, PrimitiveType.Sphere, new Vector3(0f, -0.22f, 0f), Vector3.zero, new Vector3(0.16f, 0.16f, 0.16f), runtimeHeartMat);
                MakePart("Arti_Dikey", visualRoot, PrimitiveType.Cube, new Vector3(0f, 0.02f, 0f), Vector3.zero, new Vector3(0.06f, 0.20f, 0.24f), runtimeGlowMat);
                MakePart("Arti_Yatay", visualRoot, PrimitiveType.Cube, new Vector3(0f, 0.02f, 0f), Vector3.zero, new Vector3(0.20f, 0.06f, 0.24f), runtimeGlowMat);
            }
        }

        baseVisualPos = visualRoot.localPosition;
    }

    private static void MakePart(string name, Transform parent, PrimitiveType prim, Vector3 pos, Vector3 euler, Vector3 scale, Material mat)
    {
        GameObject p = GameObject.CreatePrimitive(prim);
        p.name = name;
        p.transform.SetParent(parent, false);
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
    }

    void Update()
    {
        if (collected)
        {
            if (respawnSeconds > 0f)
            {
                respawnTimer -= Time.deltaTime;
                if (respawnTimer <= 0f)
                {
                    SetCollected(false);
                }
            }
            return;
        }

        if (visualRoot != null)
        {
            visualRoot.Rotate(Vector3.up * rotateSpeed * Time.deltaTime, Space.World);
            float pulse = 1f + Mathf.Sin(Time.time * 4.2f) * 0.06f;
            visualRoot.localScale = Vector3.one * pulse;
            visualRoot.localPosition = baseVisualPos + Vector3.up * (Mathf.Sin(Time.time * bobSpeed) * bobAmplitude);
        }
    }

    public void ResetPickup()
    {
        SetCollected(false);
    }

    private void SetCollected(bool state)
    {
        collected = state;
        respawnTimer = state ? respawnSeconds : 0f;
        Collider col = GetComponent<Collider>();
        if (col != null) col.enabled = !state;
        for (int i = 0; i < transform.childCount; i++)
        {
            transform.GetChild(i).gameObject.SetActive(!state);
        }
    }

    void OnTriggerEnter(Collider other)
    {
        if (collected || other == null) return;
        FirstPersonController fps = other.GetComponentInParent<FirstPersonController>();
        if (fps == null) return;

        HealthComponent hp = fps.GetComponent<HealthComponent>();
        if (hp == null || hp.currentHealth <= 0) return;

        DuelGameManager gm = fps.gameManager != null ? fps.gameManager : FindAnyObjectByType<DuelGameManager>();
        BotDifficulty diff = gm != null ? gm.SelectedDifficulty : BotDifficulty.Medium;
        int lvl = gm != null ? gm.levelNumber : 1;

        if (hp.currentHealth >= hp.maxHealth)
        {
            if (gm != null) gm.TriggerPickupNotice("CANIN ZATEN FULL!");
            return;
        }

        int healAmount = CalculateHealAmount(diff, lvl);
        int actualHealed = hp.Heal(healAmount);
        if (actualHealed > 0)
        {
            SoundEffects.PlayPickup(audioSource, 0.72f);
            if (gm != null)
            {
                gm.TriggerPickupNotice("+" + actualHealed + " CAN YENILENDI! (" + hp.currentHealth + "/" + hp.maxHealth + ")");
            }
            SetCollected(true);
        }
    }
}
