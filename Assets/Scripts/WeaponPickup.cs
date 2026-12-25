using UnityEngine;
using UnityEngine.Rendering;

[RequireComponent(typeof(Collider))]
public class WeaponPickup : MonoBehaviour
{
    private static readonly WeaponType[] MysteryPool =
    {
        WeaponType.Knife,
        WeaponType.Bat,
        WeaponType.Pistol,
        WeaponType.AK47,
        WeaponType.Sniper,
        WeaponType.Bow
    };

    [Header("Hologram Silah Ayarlari")]
    public WeaponType grantedWeapon = WeaponType.Pistol;
    public bool isMysteryQuestionMark = false;
    public float rotateSpeed = 68f;
    public float bobAmplitude = 0.12f;
    public float bobSpeed = 2.4f;

    private Vector3 baseVisualPos;
    private Transform visualRoot;
    private Transform beamTransform;
    private Vector3 baseBeamScale;
    private Material runtimeHoloMat;
    private Material runtimeBeamMat;
    private bool collected;

    void Awake()
    {
        Collider col = GetComponent<Collider>();
        if (col != null) col.isTrigger = true;

        EnsureHologramPedestal();
    }

    void OnDestroy()
    {
        if (runtimeHoloMat != null) Destroy(runtimeHoloMat);
        if (runtimeBeamMat != null) Destroy(runtimeBeamMat);
    }

    private void EnsureHologramPedestal()
    {
        Shader unlitTransparent = Shader.Find("Sprites/Default");
        if (unlitTransparent == null) unlitTransparent = Shader.Find("Universal Render Pipeline/Unlit");

        runtimeHoloMat = new Material(unlitTransparent)
        {
            color = new Color(0.18f, 0.86f, 1.0f, 0.78f)
        };
        runtimeBeamMat = new Material(unlitTransparent)
        {
            color = new Color(0.12f, 0.72f, 1.0f, 0.22f)
        };

        // Eger eski tip basit PickupVisual varsa temizleyip Mavi Spot + Hologram yapisini kur
        Transform oldVisual = transform.Find("PickupVisual");
        if (oldVisual != null && transform.Find("SpotIsinSutunu") == null)
        {
            Destroy(oldVisual.gameObject);
        }

        // 1) Yerdeki mavi spot isin sutunu
        beamTransform = transform.Find("SpotIsinSutunu");
        if (beamTransform == null)
        {
            GameObject beam = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            beam.name = "SpotIsinSutunu";
            beam.transform.SetParent(transform, false);
            beam.transform.localPosition = new Vector3(0f, 0.68f, 0f);
            beam.transform.localScale = new Vector3(0.95f, 1.25f, 0.95f);
            Collider bc = beam.GetComponent<Collider>();
            if (bc != null) Destroy(bc);
            Renderer br = beam.GetComponent<Renderer>();
            if (br != null)
            {
                br.sharedMaterial = runtimeBeamMat;
                br.shadowCastingMode = ShadowCastingMode.Off;
                br.receiveShadows = false;
            }
            beamTransform = beam.transform;

            // Gercek mavi spot parlamasi
            GameObject lightObj = new GameObject("SpotLight");
            lightObj.transform.SetParent(transform, false);
            lightObj.transform.localPosition = new Vector3(0f, 0.35f, 0f);
            Light pt = lightObj.AddComponent<Light>();
            pt.type = LightType.Point;
            pt.color = new Color(0.20f, 0.82f, 1.0f);
            pt.range = 4.2f;
            pt.intensity = 1.8f;
        }
        else
        {
            Renderer br = beamTransform.GetComponent<Renderer>();
            if (br != null) br.sharedMaterial = runtimeBeamMat;
        }
        baseBeamScale = beamTransform.localScale;

        // 2) Ustteki mavi hologram (Silah silueti VEYA '?' soru isareti)
        visualRoot = transform.Find("HologramRoot");
        if (visualRoot == null)
        {
            GameObject vRoot = new GameObject("HologramRoot");
            vRoot.transform.SetParent(transform, false);
            vRoot.transform.localPosition = new Vector3(0f, 0.62f, 0f);
            visualRoot = vRoot.transform;

            if (isMysteryQuestionMark)
            {
                BuildQuestionMarkHologram(visualRoot, runtimeHoloMat);
            }
            else
            {
                GameObject sil = HitscanWeapon.BuildWeaponSilhouette(
                    grantedWeapon, visualRoot,
                    runtimeHoloMat, runtimeHoloMat, runtimeHoloMat, runtimeHoloMat, runtimeHoloMat);
                sil.transform.localScale = Vector3.one * 1.45f;
            }
        }
        else
        {
            ApplyMaterialRecursive(visualRoot, runtimeHoloMat);
        }

        baseVisualPos = visualRoot.localPosition;
    }

    private static void ApplyMaterialRecursive(Transform root, Material mat)
    {
        Renderer[] rends = root.GetComponentsInChildren<Renderer>(true);
        for (int i = 0; i < rends.Length; i++)
        {
            rends[i].sharedMaterial = mat;
            rends[i].shadowCastingMode = ShadowCastingMode.Off;
        }
    }

    private static void BuildQuestionMarkHologram(Transform parent, Material holoMat)
    {
        // 3D Mavi Hologram '?' Soru Isareti
        MakeHoloPart("Q_Ust", parent, PrimitiveType.Cube, new Vector3(0f, 0.42f, 0f), Vector3.zero, new Vector3(0.36f, 0.11f, 0.11f), holoMat);
        MakeHoloPart("Q_SolUst", parent, PrimitiveType.Cube, new Vector3(-0.15f, 0.30f, 0f), Vector3.zero, new Vector3(0.11f, 0.18f, 0.11f), holoMat);
        MakeHoloPart("Q_SagKavis", parent, PrimitiveType.Cube, new Vector3(0.15f, 0.25f, 0f), Vector3.zero, new Vector3(0.11f, 0.28f, 0.11f), holoMat);
        MakeHoloPart("Q_OrtaKavis", parent, PrimitiveType.Cube, new Vector3(0.07f, 0.10f, 0f), new Vector3(0f, 0f, 32f), new Vector3(0.22f, 0.11f, 0.11f), holoMat);
        MakeHoloPart("Q_Govde", parent, PrimitiveType.Cube, new Vector3(0f, -0.04f, 0f), Vector3.zero, new Vector3(0.11f, 0.20f, 0.11f), holoMat);
        MakeHoloPart("Q_Nokta", parent, PrimitiveType.Sphere, new Vector3(0f, -0.26f, 0f), Vector3.zero, new Vector3(0.14f, 0.14f, 0.14f), holoMat);
    }

    private static void MakeHoloPart(string name, Transform parent, PrimitiveType prim, Vector3 pos, Vector3 euler, Vector3 scale, Material mat)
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
        if (collected) return;

        if (visualRoot != null)
        {
            visualRoot.Rotate(Vector3.up * rotateSpeed * Time.deltaTime, Space.World);
            float offsetY = Mathf.Sin(Time.time * bobSpeed) * bobAmplitude;
            visualRoot.localPosition = baseVisualPos + Vector3.up * offsetY;
        }

        if (beamTransform != null)
        {
            float pulse = 1f + Mathf.Sin(Time.time * 3.4f) * 0.06f;
            beamTransform.localScale = new Vector3(baseBeamScale.x * pulse, baseBeamScale.y, baseBeamScale.z * pulse);
        }
    }

    public void ResetPickup()
    {
        collected = false;
        gameObject.SetActive(true);
    }

    void OnTriggerEnter(Collider other)
    {
        if (collected || other == null) return;

        HitscanWeapon weapon = other.GetComponentInParent<HitscanWeapon>();
        if (weapon == null) return;

        collected = true;
        WeaponType reward = isMysteryQuestionMark
            ? MysteryPool[Random.Range(0, MysteryPool.Length)]
            : grantedWeapon;

        weapon.EquipWeapon(reward, isMysteryQuestionMark);
        gameObject.SetActive(false);
    }
}
