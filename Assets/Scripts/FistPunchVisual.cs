using UnityEngine;
using UnityEngine.Rendering;

public class FistPunchVisual : MonoBehaviour
{
    public Transform leftShoulder;
    public Transform leftElbow;
    public Transform rightShoulder;
    public Transform rightElbow;
    public HitscanWeapon ownerWeapon;

    [Header("Yumruk Hizi ve Ileri Uzama")]
    public float punchDuration = 0.30f;
    public float shoulderForwardLunge = 0.36f;

    // GERCEK ASIMETRIK BOKSOR GARDI (Sol el ileride ve kas hizasinda, sag el geride ve cene altinda, BIRBIRINDEN AYRI!)
    private readonly Vector3 leftHandGuardPos  = new Vector3(-0.27f, -0.14f, 0.56f);
    private readonly Vector3 leftHandGuardRot  = new Vector3(-20f, 22f, -18f);
    private readonly Vector3 leftHandPunchPos  = new Vector3(-0.08f, -0.07f, 0.90f);
    private readonly Vector3 leftHandPunchRot  = new Vector3(-4f, 34f, -42f);
    private readonly Vector3 leftHandBlockPos  = new Vector3(-0.17f, -0.08f, 0.44f);
    private readonly Vector3 leftHandBlockRot  = new Vector3(-34f, 38f, -26f);

    private readonly Vector3 rightHandGuardPos = new Vector3( 0.25f, -0.24f, 0.40f);
    private readonly Vector3 rightHandGuardRot = new Vector3(-28f, -24f, 22f);
    private readonly Vector3 rightHandPunchPos = new Vector3( 0.04f, -0.09f, 0.88f);
    private readonly Vector3 rightHandPunchRot = new Vector3(-4f, -40f, 46f);
    private readonly Vector3 rightHandBlockPos = new Vector3( 0.17f, -0.12f, 0.40f);
    private readonly Vector3 rightHandBlockRot = new Vector3(-34f, -38f, 26f);

    private bool usesBlenderHands;
    private float leftTimer;
    private float rightTimer;
    private float blockBlend;
    private bool nextIsRight = false; // Sol Jab ile basla, sonra Sag Cross!

    void Awake()
    {
        AutoFindJoints();
        ApplyPose(0f, 0f, 0f, 0f);
    }

    public void BindBlenderHands(Transform lHandRoot, Transform rHandRoot, HitscanWeapon weapon)
    {
        leftShoulder = lHandRoot;
        rightShoulder = rHandRoot;
        leftElbow = null;
        rightElbow = null;
        ownerWeapon = weapon;
        usesBlenderHands = true;
        ApplyPose(0f, 0f, 0f, 0f);
    }

    public void BindJoints(Transform lShoulder, Transform lElbow, Transform rShoulder, Transform rElbow)
    {
        leftShoulder = lShoulder;
        leftElbow = lElbow;
        rightShoulder = rShoulder;
        rightElbow = rElbow;
        usesBlenderHands = false;
        ApplyPose(0f, 0f, 0f, 0f);
    }

    private void AutoFindJoints()
    {
        if (leftShoulder == null) leftShoulder = transform.Find("SolElPivot");
        if (rightShoulder == null) rightShoulder = transform.Find("SagElPivot");
        if (leftShoulder != null && rightShoulder != null)
        {
            usesBlenderHands = true;
            return;
        }
        if (leftShoulder == null) leftShoulder = transform.Find("SolOmuz");
        if (leftShoulder != null && leftElbow == null) leftElbow = leftShoulder.Find("Dirsek");
        if (rightShoulder == null) rightShoulder = transform.Find("SagOmuz");
        if (rightShoulder != null && rightElbow == null) rightElbow = rightShoulder.Find("Dirsek");
    }

    public void TriggerPunch()
    {
        if (nextIsRight) rightTimer = punchDuration;
        else leftTimer = punchDuration * 0.88f; // Sol jab hafif daha seri
        nextIsRight = !nextIsRight;
    }

    void Update()
    {
        if (leftTimer > 0f) leftTimer = Mathf.Max(0f, leftTimer - Time.deltaTime);
        if (rightTimer > 0f) rightTimer = Mathf.Max(0f, rightTimer - Time.deltaTime);

        bool blocking = ownerWeapon != null && ownerWeapon.IsBlocking;
        blockBlend = Mathf.Lerp(blockBlend, blocking ? 1f : 0f, Time.deltaTime * 14f);

        float lWind, lStrike, rWind, rStrike;
        EvaluatePunchPhases(leftTimer, punchDuration * 0.88f, out lWind, out lStrike);
        EvaluatePunchPhases(rightTimer, punchDuration, out rWind, out rStrike);
        ApplyPose(lWind, lStrike, rWind, rStrike);
    }

    private static void EvaluatePunchPhases(float remaining, float dur, out float windup, out float strike)
    {
        windup = 0f;
        strike = 0f;
        if (remaining <= 0f || dur <= 0.01f) return;
        float t = 1f - Mathf.Clamp01(remaining / dur);
        if (t < 0.20f)
        {
            windup = Mathf.Sin((t / 0.20f) * Mathf.PI * 0.5f);
        }
        else if (t < 0.44f)
        {
            float a = (t - 0.20f) / 0.24f;
            windup = 1f - a;
            strike = 1f - (1f - a) * (1f - a);
        }
        else
        {
            float r = (t - 0.44f) / 0.56f;
            strike = Mathf.Cos(r * Mathf.PI * 0.5f);
        }
    }

    private void ApplyPose(float lWind, float lStrike, float rWind, float rStrike)
    {
        // Hafif canli boksor nefes/gard ritmi (kamera sabit, sadece yumruklar canli!)
        float breathY = Mathf.Sin(Time.time * 3.4f) * 0.009f;
        float breathX = Mathf.Cos(Time.time * 1.7f) * 0.005f;

        Vector3 lBasePos = Vector3.Lerp(leftHandGuardPos, leftHandBlockPos, blockBlend) + new Vector3(-breathX, breathY, 0f);
        Quaternion lBaseRot = Quaternion.Slerp(Quaternion.Euler(leftHandGuardRot), Quaternion.Euler(leftHandBlockRot), blockBlend);

        Vector3 rBasePos = Vector3.Lerp(rightHandGuardPos, rightHandBlockPos, blockBlend) + new Vector3(breathX, -breathY * 0.8f, 0f);
        Quaternion rBaseRot = Quaternion.Slerp(Quaternion.Euler(rightHandGuardRot), Quaternion.Euler(rightHandBlockRot), blockBlend);

        if (leftShoulder != null)
        {
            Vector3 lPos = Vector3.Lerp(lBasePos, leftHandPunchPos, lStrike) + new Vector3(-0.04f, -0.02f, -0.08f) * lWind;
            // Krose kavisi (hafif disaridan iceri)
            lPos.x -= Mathf.Sin(lStrike * Mathf.PI) * 0.05f;
            Quaternion lRot = Quaternion.Slerp(lBaseRot, Quaternion.Euler(leftHandPunchRot), lStrike);
            leftShoulder.localPosition = lPos;
            leftShoulder.localRotation = lRot;
        }

        if (rightShoulder != null)
        {
            Vector3 rPos = Vector3.Lerp(rBasePos, rightHandPunchPos, rStrike) + new Vector3(0.06f, -0.03f, -0.10f) * rWind;
            rPos.x += Mathf.Sin(rStrike * Mathf.PI) * 0.08f;
            Quaternion rRot = Quaternion.Slerp(rBaseRot, Quaternion.Euler(rightHandPunchRot), rStrike);
            rightShoulder.localPosition = rPos;
            rightShoulder.localRotation = rRot;
        }

        if (!usesBlenderHands)
        {
            if (leftElbow != null) leftElbow.localRotation = Quaternion.Euler(-48f * (1f - lStrike), 8f, 0f);
            if (rightElbow != null) rightElbow.localRotation = Quaternion.Euler(-56f * (1f - rStrike), -8f, 0f);
        }
    }

    // Fallback prosedurel kol (Blender FBX bulunamazsa ayri & orantili boksor eli olusturur)
    public static void BuildArticulatedArm(
        string shoulderName,
        Transform parent,
        Vector3 shoulderLocalPos,
        bool isLeft,
        Material armMat,
        Material gloveMat,
        Material fingerMat,
        Material cuffMat,
        bool castShadows,
        out Transform shoulderOut,
        out Transform elbowOut)
    {
        float inner = isLeft ? 1f : -1f;
        GameObject root = new GameObject(shoulderName);
        root.transform.SetParent(parent, false);
        root.transform.localPosition = shoulderLocalPos;
        root.transform.localRotation = Quaternion.identity;

        CreatePart("OnKol", root.transform, PrimitiveType.Capsule, new Vector3(0f, -0.02f, -0.22f), new Vector3(90f, 0f, 0f), new Vector3(0.105f, 0.20f, 0.105f), armMat, castShadows);
        CreatePart("BilekBandi", root.transform, PrimitiveType.Cylinder, new Vector3(0f, 0f, -0.04f), new Vector3(90f, 0f, 0f), new Vector3(0.112f, 0.032f, 0.112f), cuffMat, castShadows);
        CreatePart("Avuc", root.transform, PrimitiveType.Cube, new Vector3(0f, 0.005f, 0.048f), Vector3.zero, new Vector3(0.10f, 0.065f, 0.10f), gloveMat, castShadows);

        float[] fx = { 0.034f, 0.011f, -0.011f, -0.034f };
        for (int i = 0; i < 4; i++)
        {
            CreatePart("Parmak_" + i, root.transform, PrimitiveType.Capsule,
                new Vector3(inner * fx[i], -0.005f, 0.105f), new Vector3(32f, 0f, 0f), new Vector3(0.024f, 0.032f, 0.024f), fingerMat, castShadows);
        }
        CreatePart("Basparmak", root.transform, PrimitiveType.Capsule,
            new Vector3(inner * 0.046f, -0.022f, 0.075f), new Vector3(72f, -inner * 48f, 0f), new Vector3(0.028f, 0.038f, 0.028f), fingerMat, castShadows);

        shoulderOut = root.transform;
        elbowOut = null;
    }

    private static void CreatePart(string name, Transform parent, PrimitiveType primitive, Vector3 localPos, Vector3 localEuler, Vector3 localScale, Material mat, bool castShadows)
    {
        GameObject part = GameObject.CreatePrimitive(primitive);
        part.name = name;
        part.transform.SetParent(parent, false);
        part.transform.localPosition = localPos;
        part.transform.localRotation = Quaternion.Euler(localEuler);
        part.transform.localScale = localScale;
        Collider col = part.GetComponent<Collider>();
        if (col != null)
        {
            if (Application.isPlaying) Object.Destroy(col);
            else Object.DestroyImmediate(col);
        }
        Renderer rend = part.GetComponent<Renderer>();
        if (rend != null)
        {
            if (mat != null) rend.sharedMaterial = mat;
            rend.shadowCastingMode = castShadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
        }
    }
}
