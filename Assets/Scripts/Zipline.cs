using UnityEngine;

public class Zipline : MonoBehaviour
{
    public Vector3 startPointWorld;
    public Vector3 endPointWorld;
    public float zipSpeed = 20f;
    public float grabRadius = 2.8f;

    private FirstPersonController ridingPlayer;
    private FirstPersonController cachedPlayer;
    private CharacterController ridingCC;
    private DuelGameManager cachedGM;
    private AudioSource zipAudio;
    private float rideProgress;
    private float totalLength;
    private float regrabCooldown;
    private Transform handleVisual;
    private bool playerInRange;
    private Texture2D promptBgTex;
    private GUIStyle cachedPillStyle;

    void Awake()
    {
        totalLength = Mathf.Max(1f, Vector3.Distance(startPointWorld, endPointWorld));
        handleVisual = transform.Find("ZiplineHandle");
        zipAudio = gameObject.AddComponent<AudioSource>();
        zipAudio.playOnAwake = false;
        zipAudio.spatialBlend = 0f;

        promptBgTex = new Texture2D(1, 1, TextureFormat.RGBA32, false);
        promptBgTex.SetPixel(0, 0, new Color(0.05f, 0.10f, 0.18f, 0.88f));
        promptBgTex.Apply();
    }

    void OnDestroy()
    {
        if (promptBgTex != null) Destroy(promptBgTex);
    }

    public void ResetZipline()
    {
        if (ridingPlayer != null)
        {
            ridingPlayer.SetZiplineState(false, Vector3.zero);
            ridingPlayer = null;
            ridingCC = null;
        }
        playerInRange = false;
        regrabCooldown = 0f;
        if (handleVisual != null) handleVisual.position = startPointWorld;
    }

    void Update()
    {
        if (regrabCooldown > 0f) regrabCooldown -= Time.deltaTime;
        if (cachedGM == null) cachedGM = FindAnyObjectByType<DuelGameManager>();
        if (cachedGM != null && !cachedGM.IsPlaying)
        {
            playerInRange = false;
            return;
        }

        if (ridingPlayer != null)
        {
            playerInRange = false;
            UpdateRide();
            return;
        }

        if (regrabCooldown > 0f)
        {
            playerInRange = false;
            return;
        }

        if (cachedPlayer == null) cachedPlayer = FindAnyObjectByType<FirstPersonController>();
        if (cachedPlayer == null || cachedPlayer.IsOnZipline)
        {
            playerInRange = false;
            return;
        }

        Vector3 launchCenter = startPointWorld + Vector3.down * 2.4f;
        Vector3 delta = cachedPlayer.transform.position - launchCenter;
        float horizDist = new Vector2(delta.x, delta.z).magnitude;
        bool closeEnough = horizDist <= grabRadius && Mathf.Abs(delta.y) <= 3.0f;
        playerInRange = closeEnough;

        if (closeEnough && DuelInput.GetInteractDown())
        {
            StartRide(cachedPlayer);
        }
    }

    void OnGUI()
    {
        if (cachedGM != null && !cachedGM.IsPlaying) return;

        if (ridingPlayer != null)
        {
            DrawCenterPill("[SPACE] Zipline'dan Erken Bırak", new Color(0.95f, 0.85f, 0.35f));
        }
        else if (playerInRange)
        {
            DrawCenterPill("[E] ZİPLİNE İLE KARŞIYA GEÇ", new Color(0.24f, 0.96f, 1.0f));
        }
    }

    private void DrawCenterPill(string text, Color textColor)
    {
        float w = 310f;
        float h = 42f;
        float x = (Screen.width - w) * 0.5f;
        float y = Screen.height * 0.72f;
        Rect r = new Rect(x, y, w, h);

        if (promptBgTex != null)
        {
            GUI.DrawTexture(r, promptBgTex);
            Color prev = GUI.color;
            GUI.color = textColor;
            GUI.DrawTexture(new Rect(x, y, w, 2f), promptBgTex);
            GUI.DrawTexture(new Rect(x, y + h - 2f, w, 2f), promptBgTex);
            GUI.color = prev;
        }

        if (cachedPillStyle == null)
        {
            cachedPillStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 17,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter
            };
        }
        cachedPillStyle.normal.textColor = textColor;
        GUI.Label(r, text, cachedPillStyle);
    }

    private void StartRide(FirstPersonController player)
    {
        ridingPlayer = player;
        ridingCC = player.GetComponent<CharacterController>();
        ridingPlayer.SetZiplineState(true, endPointWorld - startPointWorld);
        rideProgress = 0f;
        totalLength = Mathf.Max(1f, Vector3.Distance(startPointWorld, endPointWorld));
        SoundEffects.PlayJump(zipAudio, true, 0.55f);
    }

    private void UpdateRide()
    {
        rideProgress += (zipSpeed / totalLength) * Time.deltaTime;
        float t = Mathf.Clamp01(rideProgress);

        Vector3 wirePos = Vector3.Lerp(startPointWorld, endPointWorld, t);
        if (handleVisual != null) handleVisual.position = wirePos;

        Vector3 playerTarget = wirePos + Vector3.down * 1.55f;
        if (ridingCC != null)
        {
            ridingCC.enabled = false;
            ridingPlayer.transform.position = playerTarget;
            ridingCC.enabled = true;
        }
        else
        {
            ridingPlayer.transform.position = playerTarget;
        }

        Vector3 flatDir = endPointWorld - startPointWorld;
        flatDir.y = 0f;
        if (flatDir.sqrMagnitude > 0.01f)
        {
            ridingPlayer.transform.rotation = Quaternion.Slerp(
                ridingPlayer.transform.rotation,
                Quaternion.LookRotation(flatDir.normalized, Vector3.up),
                Time.deltaTime * 12f
            );
        }

        if (t >= 1f || DuelInput.GetJumpDown())
        {
            EndRide(t < 1f);
        }
    }

    private void EndRide(bool jumpedOff)
    {
        if (ridingPlayer != null)
        {
            Vector3 exitDir = (endPointWorld - startPointWorld);
            exitDir.y = 0f;
            if (exitDir.sqrMagnitude > 0.01f) exitDir.Normalize();
            ridingPlayer.SetZiplineState(false, exitDir * (jumpedOff ? 7f : 4f));
            ridingPlayer = null;
            ridingCC = null;
        }
        if (handleVisual != null) handleVisual.position = startPointWorld;
        regrabCooldown = 1.2f;
    }
}
