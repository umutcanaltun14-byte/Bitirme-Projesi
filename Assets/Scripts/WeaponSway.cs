using UnityEngine;

public class WeaponSway : MonoBehaviour
{
    [Header("Fare Salinimi")]
    public float swayPosAmount = 0.0035f;
    public float maxSwayPos = 0.04f;
    public float swayRotAmount = 1.4f;
    public float maxSwayRot = 5f;
    public float swaySmooth = 12f;

    [Header("Yurume Salinimi")]
    public float bobSpeed = 10f;
    public float bobAmountX = 0.015f;
    public float bobAmountY = 0.018f;

    [Header("Atis Tepmesi")]
    public float recoilKickBack = 0.11f;
    public float recoilKickUp = 0.028f;
    public float recoilPitchAngle = -11f;
    public float recoilRollJitter = 3.5f;
    public float recoilSnapSpeed = 28f;
    public float recoilReturnSpeed = 11f;

    private Vector3 initialLocalPos;
    private Quaternion initialLocalRot;
    private Vector3 targetRecoilPos;
    private Vector3 currentRecoilPos;
    private Vector3 targetRecoilRot;
    private Vector3 currentRecoilRot;
    private float meleeSwingTimer;
    private float meleeSwingDuration = 0.24f;
    private bool meleeHeavy;
    private float bobTimer;
    private Vector3 readyPosOffset;
    private Vector3 readyRotOffset;
    private Vector3 currentReadyPos;
    private Vector3 currentReadyRot;

    void Awake()
    {
        initialLocalPos = transform.localPosition;
        initialLocalRot = transform.localRotation;
    }

    public void TriggerRecoil()
    {
        targetRecoilPos += new Vector3(
            Random.Range(-0.008f, 0.008f),
            recoilKickUp,
            -recoilKickBack
        );
        targetRecoilPos.z = Mathf.Clamp(targetRecoilPos.z, -recoilKickBack * 1.6f, 0f);
        targetRecoilPos.y = Mathf.Clamp(targetRecoilPos.y, 0f, recoilKickUp * 1.6f);

        targetRecoilRot += new Vector3(
            recoilPitchAngle,
            Random.Range(-1.5f, 1.5f),
            Random.Range(-recoilRollJitter, recoilRollJitter)
        );
        targetRecoilRot.x = Mathf.Clamp(targetRecoilRot.x, recoilPitchAngle * 1.8f, 0f);
    }

    public void SetReadyPose(Vector3 posOffset, Vector3 rotOffset)
    {
        readyPosOffset = posOffset;
        readyRotOffset = rotOffset;
    }

    public void TriggerMeleeSwing(bool heavySwing)
    {
        meleeHeavy = heavySwing;
        meleeSwingDuration = heavySwing ? 0.36f : 0.20f;
        meleeSwingTimer = meleeSwingDuration;
    }

    void Update()
    {
        Vector3 swayPos = Vector3.zero;
        Vector3 swayRot = Vector3.zero;

        if (Cursor.lockState == CursorLockMode.Locked)
        {
            Vector2 look = DuelInput.GetLookDelta(1f);
            swayPos.x = Mathf.Clamp(-look.x * swayPosAmount, -maxSwayPos, maxSwayPos);
            swayPos.y = Mathf.Clamp(-look.y * swayPosAmount, -maxSwayPos, maxSwayPos);

            swayRot.x = Mathf.Clamp(look.y * swayRotAmount, -maxSwayRot, maxSwayRot);
            swayRot.y = Mathf.Clamp(-look.x * swayRotAmount, -maxSwayRot, maxSwayRot);
            swayRot.z = Mathf.Clamp(-look.x * swayRotAmount * 0.7f, -maxSwayRot, maxSwayRot);
        }

        // Yururken dogal silah salinimi
        Vector2 move = DuelInput.GetMoveInput();
        if (move.sqrMagnitude > 0.01f)
        {
            bobTimer += Time.deltaTime * bobSpeed;
            swayPos.x += Mathf.Cos(bobTimer * 0.5f) * bobAmountX;
            swayPos.y += Mathf.Abs(Mathf.Sin(bobTimer * 0.5f)) * -bobAmountY;
            swayRot.z += Mathf.Cos(bobTimer * 0.5f) * 1.2f;
        }
        else
        {
            bobTimer = 0f;
        }

        // Hizli geri tepme + yumusak toparlanma
        targetRecoilPos = Vector3.Lerp(targetRecoilPos, Vector3.zero, Time.deltaTime * recoilReturnSpeed);
        currentRecoilPos = Vector3.Lerp(currentRecoilPos, targetRecoilPos, Time.deltaTime * recoilSnapSpeed);

        targetRecoilRot = Vector3.Lerp(targetRecoilRot, Vector3.zero, Time.deltaTime * recoilReturnSpeed);
        currentRecoilRot = Vector3.Lerp(currentRecoilRot, targetRecoilRot, Time.deltaTime * recoilSnapSpeed);

        Vector3 meleePos = Vector3.zero;
        Vector3 meleeRot = Vector3.zero;
        if (meleeSwingTimer > 0f)
        {
            meleeSwingTimer = Mathf.Max(0f, meleeSwingTimer - Time.deltaTime);
            float t = 1f - (meleeSwingTimer / Mathf.Max(0.05f, meleeSwingDuration));
            float arc = Mathf.Sin(t * Mathf.PI);
            if (meleeHeavy)
            {
                meleePos = new Vector3(-0.22f * arc, -0.06f * arc, 0.24f * arc);
                meleeRot = new Vector3(52f * arc, -48f * arc, 26f * arc);
            }
            else
            {
                meleePos = new Vector3(-0.16f * arc, 0.02f * arc, 0.26f * arc);
                meleeRot = new Vector3(22f * arc, -56f * arc, -28f * arc);
            }
        }

        currentReadyPos = Vector3.Lerp(currentReadyPos, readyPosOffset, Time.deltaTime * 14f);
        currentReadyRot = Vector3.Lerp(currentReadyRot, readyRotOffset, Time.deltaTime * 14f);

        Vector3 finalPos = initialLocalPos + currentReadyPos + swayPos + currentRecoilPos + meleePos;
        Quaternion finalRot = initialLocalRot * Quaternion.Euler(currentReadyRot + swayRot + currentRecoilRot + meleeRot);

        transform.localPosition = Vector3.Lerp(transform.localPosition, finalPos, Time.deltaTime * swaySmooth);
        transform.localRotation = Quaternion.Slerp(transform.localRotation, finalRot, Time.deltaTime * swaySmooth);
    }
}
