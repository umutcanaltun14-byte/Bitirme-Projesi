using UnityEngine;

public class CrosshairUI : MonoBehaviour
{
    public DuelGameManager gameManager;
    public HitscanWeapon playerWeapon;
    public Color crosshairColor = Color.white;
    public Color hitColor = new Color(1f, 0.25f, 0.25f);
    public Color headshotColor = new Color(1f, 0.85f, 0.15f);
    public Color outlineColor = new Color(0f, 0f, 0f, 0.85f);
    public float lineLength = 10f;
    public float lineThickness = 2f;
    public float centerGap = 5f;
    public bool showCenterDot = true;
    public float hitFlashDuration = 0.16f;

    private Texture2D pixelTexture;
    private float hitFlashEndTime;
    private bool lastHitWasHeadshot;
    private float shotExpandEndTime;

    void Awake()
    {
        if (gameManager == null) gameManager = FindAnyObjectByType<DuelGameManager>();
        if (playerWeapon == null) playerWeapon = FindAnyObjectByType<HitscanWeapon>();

        pixelTexture = new Texture2D(1, 1, TextureFormat.RGBA32, false);
        pixelTexture.SetPixel(0, 0, Color.white);
        pixelTexture.Apply();
    }

    void OnDestroy()
    {
        if (pixelTexture != null)
        {
            Destroy(pixelTexture);
        }
    }

    public void TriggerShotExpand()
    {
        shotExpandEndTime = Time.time + 0.10f;
    }

    public void TriggerHitFlash()
    {
        lastHitWasHeadshot = false;
        hitFlashEndTime = Time.time + hitFlashDuration;
    }

    public void TriggerHeadshotFlash()
    {
        lastHitWasHeadshot = true;
        hitFlashEndTime = Time.time + hitFlashDuration * 1.4f;
    }

    void OnGUI()
    {
        if (pixelTexture == null) return;
        if (gameManager != null && !gameManager.IsPlaying) return;
        if (Cursor.lockState != CursorLockMode.Locked) return;

        float cx = Screen.width * 0.5f;
        float cy = Screen.height * 0.5f;
        float halfT = lineThickness * 0.5f;

        // Sniper durbunu acikken tam ekran nisangah cizgileri
        if (playerWeapon != null && playerWeapon.IsSniperScoped)
        {
            DrawSniperScope(cx, cy);
            if (Time.time < hitFlashEndTime)
            {
                DrawHitmarkerX(cx, cy, lastHitWasHeadshot ? headshotColor : hitColor);
            }
            return;
        }

        // Yakin dovus silahlarinda (Yumruk, Bicak, Sopa) zarif merkez noktasi + hazirlik/sarj bari + vurus X isareti
        if (playerWeapon != null && playerWeapon.IsMeleeWeapon)
        {
            Color dotCol = Time.time < hitFlashEndTime ? (lastHitWasHeadshot ? headshotColor : hitColor) : new Color(1f, 1f, 1f, 0.85f);
            DrawRectWithOutline(new Rect(cx - halfT - 1f, cy - halfT - 1f, lineThickness + 2f, lineThickness + 2f), dotCol);
            if (Time.time < hitFlashEndTime)
            {
                DrawHitmarkerX(cx, cy, dotCol);
            }
            if (playerWeapon.MeleeChargeProgress > 0.02f)
            {
                DrawChargeBar(cx, cy + 20f, playerWeapon.MeleeChargeProgress);
            }
            return;
        }

        bool isHit = Time.time < hitFlashEndTime;
        bool isShot = Time.time < shotExpandEndTime;
        bool isAiming = playerWeapon != null && playerWeapon.IsAiming;
        float bowDraw = playerWeapon != null ? playerWeapon.BowDrawProgress : 0f;

        Color activeColor = isHit ? (lastHitWasHeadshot ? headshotColor : hitColor) : (bowDraw > 0.85f ? new Color(0.25f, 0.95f, 1f) : crosshairColor);
        float baseGap = isAiming ? Mathf.Max(2f, centerGap - 3f - bowDraw * 2f) : centerGap;
        float gap = baseGap + (isShot ? 4f : 0f) + (isHit ? 2f : 0f);

        DrawRectWithOutline(new Rect(cx - halfT, cy - gap - lineLength, lineThickness, lineLength), activeColor);
        DrawRectWithOutline(new Rect(cx - halfT, cy + gap, lineThickness, lineLength), activeColor);
        DrawRectWithOutline(new Rect(cx - gap - lineLength, cy - halfT, lineLength, lineThickness), activeColor);
        DrawRectWithOutline(new Rect(cx + gap, cy - halfT, lineLength, lineThickness), activeColor);

        if (showCenterDot)
        {
            DrawRectWithOutline(new Rect(cx - halfT, cy - halfT, lineThickness, lineThickness), activeColor);
        }

        if (playerWeapon != null && playerWeapon.IsReloading)
        {
            DrawChargeBar(cx, cy + 24f, playerWeapon.ReloadProgress);
        }
        else if (bowDraw > 0.02f)
        {
            DrawChargeBar(cx, cy + 24f, bowDraw);
        }

        if (isHit)
        {
            DrawHitmarkerX(cx, cy, activeColor);
        }
    }

    private void DrawSniperScope(float cx, float cy)
    {
        Color prev = GUI.color;

        // Ust, alt ve yan sinirlarda sinematik durbun cercervesi
        float radius = Mathf.Min(Screen.width, Screen.height) * 0.38f;
        GUI.color = new Color(0f, 0f, 0f, 0.82f);
        GUI.DrawTexture(new Rect(0, 0, cx - radius, Screen.height), pixelTexture);
        GUI.DrawTexture(new Rect(cx + radius, 0, Screen.width - (cx + radius), Screen.height), pixelTexture);
        GUI.DrawTexture(new Rect(cx - radius, 0, radius * 2f, Mathf.Max(0f, cy - radius)), pixelTexture);
        GUI.DrawTexture(new Rect(cx - radius, cy + radius, radius * 2f, Mathf.Max(0f, Screen.height - (cy + radius))), pixelTexture);

        // Ince mil-dot artisi
        GUI.color = new Color(0.15f, 0.92f, 1f, 0.85f);
        GUI.DrawTexture(new Rect(cx - radius, cy - 0.5f, radius * 2f, 1.2f), pixelTexture);
        GUI.DrawTexture(new Rect(cx - 0.5f, cy - radius, 1.2f, radius * 2f), pixelTexture);

        GUI.color = Color.red;
        GUI.DrawTexture(new Rect(cx - 2f, cy - 2f, 4f, 4f), pixelTexture);

        GUI.color = prev;
    }

    private void DrawChargeBar(float cx, float y, float progress)
    {
        float w = 52f;
        float h = 5f;
        float x = cx - w * 0.5f;
        Color prev = GUI.color;

        GUI.color = new Color(0f, 0f, 0f, 0.72f);
        GUI.DrawTexture(new Rect(x - 1f, y - 1f, w + 2f, h + 2f), pixelTexture);

        GUI.color = progress >= 0.92f ? new Color(1f, 0.84f, 0.2f, 0.96f) : new Color(0.22f, 0.88f, 1f, 0.95f);
        GUI.DrawTexture(new Rect(x, y, w * Mathf.Clamp01(progress), h), pixelTexture);

        GUI.color = prev;
    }

    private void DrawHitmarkerX(float cx, float cy, Color color)
    {
        Matrix4x4 prevMatrix = GUI.matrix;
        GUIUtility.RotateAroundPivot(45f, new Vector2(cx, cy));

        float len = lastHitWasHeadshot ? 9f : 7f;
        float thick = 2f;
        float gap = 4f;
        float halfT = thick * 0.5f;

        DrawRectWithOutline(new Rect(cx - halfT, cy - gap - len, thick, len), color);
        DrawRectWithOutline(new Rect(cx - halfT, cy + gap, thick, len), color);
        DrawRectWithOutline(new Rect(cx - gap - len, cy - halfT, len, thick), color);
        DrawRectWithOutline(new Rect(cx + gap, cy - halfT, len, thick), color);

        GUI.matrix = prevMatrix;
    }

    private void DrawRectWithOutline(Rect rect, Color fillColor)
    {
        Color prevColor = GUI.color;

        GUI.color = outlineColor;
        Rect outlineRect = new Rect(rect.x - 1f, rect.y - 1f, rect.width + 2f, rect.height + 2f);
        GUI.DrawTexture(outlineRect, pixelTexture);

        GUI.color = fillColor;
        GUI.DrawTexture(rect, pixelTexture);

        GUI.color = prevColor;
    }
}
