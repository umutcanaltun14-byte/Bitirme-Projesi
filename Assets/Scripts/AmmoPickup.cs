using UnityEngine;
using UnityEngine.Rendering;

[RequireComponent(typeof(Collider))]
public class AmmoPickup : MonoBehaviour
{
    public float rotateSpeed = 55f;
    public float bobAmplitude = 0.10f;
    public float bobSpeed = 2.6f;
    public float respawnSeconds = 18f;

    private Transform visualRoot;
    private Vector3 baseVisualPos;
    private Material runtimeBeamMat;
    private Material runtimeCrateMat;
    private bool collected;
    private float respawnTimer;

    void Awake()
    {
        Collider col = GetComponent<Collider>();
        if (col != null) col.isTrigger = true;
        EnsureVisuals();
    }

    void OnDestroy()
    {
        if (runtimeBeamMat != null) Destroy(runtimeBeamMat);
        if (runtimeCrateMat != null) Destroy(runtimeCrateMat);
    }

    private void EnsureVisuals()
    {
        Shader spr = Shader.Find("Sprites/Default");
        if (spr == null) spr = Shader.Find("Universal Render Pipeline/Unlit");
        runtimeBeamMat = new Material(spr) { color = new Color(0.20f, 0.96f, 0.45f, 0.24f) };
        runtimeCrateMat = new Material(spr) { color = new Color(0.32f, 1.0f, 0.52f, 0.85f) };

        visualRoot = transform.Find("AmmoVisual");
        if (visualRoot == null)
        {
            if (transform.Find("AmmoBeam") == null)
            {
                MakePart("AmmoBeam", transform, PrimitiveType.Cylinder,
                    new Vector3(0f, 0.58f, 0f), Vector3.zero, new Vector3(0.84f, 1.05f, 0.84f), runtimeBeamMat);
            }
            if (transform.Find("AmmoLight") == null)
            {
                GameObject lObj = new GameObject("AmmoLight");
                lObj.transform.SetParent(transform, false);
                lObj.transform.localPosition = new Vector3(0f, 0.45f, 0f);
                Light pt = lObj.AddComponent<Light>();
                pt.type = LightType.Point;
                pt.color = new Color(0.24f, 1.0f, 0.48f);
                pt.range = 4.6f;
                pt.intensity = 2.0f;
            }

            GameObject v = new GameObject("AmmoVisual");
            v.transform.SetParent(transform, false);
            v.transform.localPosition = new Vector3(0f, 0.58f, 0f);
            visualRoot = v.transform;

            GameObject crateFbx = Resources.Load<GameObject>("Props/Prop_AmmoCrate");
            if (crateFbx != null)
            {
                GameObject inst = Instantiate(crateFbx, visualRoot, false);
                inst.name = "BlenderAmmoCrate";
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
                MakePart("Kutu", visualRoot, PrimitiveType.Cube, Vector3.zero, Vector3.zero, new Vector3(0.50f, 0.34f, 0.34f), runtimeCrateMat);
                MakePart("ArtiDikey", visualRoot, PrimitiveType.Cube, new Vector3(0f, 0.02f, 0.18f), Vector3.zero, new Vector3(0.08f, 0.22f, 0.03f), runtimeBeamMat);
                MakePart("ArtiYatay", visualRoot, PrimitiveType.Cube, new Vector3(0f, 0.02f, 0.18f), Vector3.zero, new Vector3(0.22f, 0.08f, 0.03f), runtimeBeamMat);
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
        HitscanWeapon weapon = other.GetComponentInParent<HitscanWeapon>();
        if (weapon == null) return;

        if (weapon.RefillAllAmmo())
        {
            SetCollected(true);
        }
    }
}
