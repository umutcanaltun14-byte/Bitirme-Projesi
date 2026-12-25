using UnityEngine;

public class HitReaction : MonoBehaviour
{
    public Color flashColor = new Color(1f, 0.95f, 0.7f);
    public float flashDuration = 0.09f;
    public float punchDuration = 0.12f;

    private Renderer[] targetRenderers;
    private MaterialPropertyBlock mpb;
    private Vector3 originalScale;
    private float flashTimer;
    private float punchTimer;
    private bool isFlashing;

    void Awake()
    {
        targetRenderers = GetComponentsInChildren<Renderer>(true);
        mpb = new MaterialPropertyBlock();
        originalScale = transform.localScale;
    }

    void OnEnable()
    {
        transform.localScale = originalScale;
        ClearFlash();
    }

    public void TriggerHit()
    {
        flashTimer = flashDuration;
        punchTimer = punchDuration;

        if (targetRenderers != null && targetRenderers.Length > 0)
        {
            isFlashing = true;
            for (int i = 0; i < targetRenderers.Length; i++)
            {
                Renderer r = targetRenderers[i];
                if (r == null) continue;
                r.GetPropertyBlock(mpb);
                mpb.SetColor("_BaseColor", flashColor);
                mpb.SetColor("_Color", flashColor);
                r.SetPropertyBlock(mpb);
            }
        }
    }

    void Update()
    {
        if (isFlashing)
        {
            flashTimer -= Time.deltaTime;
            if (flashTimer <= 0f)
            {
                ClearFlash();
            }
        }

        if (punchTimer > 0f)
        {
            punchTimer -= Time.deltaTime;
            float t = Mathf.Clamp01(punchTimer / punchDuration);
            float squash = Mathf.Sin(t * Mathf.PI) * 0.12f;
            transform.localScale = new Vector3(
                originalScale.x * (1f + squash),
                originalScale.y * (1f - squash * 0.55f),
                originalScale.z * (1f + squash)
            );

            if (punchTimer <= 0f)
            {
                transform.localScale = originalScale;
            }
        }
    }

    private void ClearFlash()
    {
        isFlashing = false;
        if (targetRenderers == null) return;
        for (int i = 0; i < targetRenderers.Length; i++)
        {
            if (targetRenderers[i] == null) continue;
            mpb.Clear();
            targetRenderers[i].SetPropertyBlock(mpb);
        }
    }
}
