using UnityEngine;
using UnityEngine.Rendering;

[DefaultExecutionOrder(-50)]
[RequireComponent(typeof(CharacterController))]
public class FirstPersonController : MonoBehaviour
{
    [Header("Baglantilar")]
    public DuelGameManager gameManager;
    public Transform cameraRoot;

    [Header("Yetenek Acilis Bolumleri")]
    public int rollUnlockLevel = 2;
    public int doubleJumpUnlockLevel = 3;
    public bool unlockAllForTesting = false;

    [Header("Kamera Modu (Roblox / 3. Kisi Serbest Orbit)")]
    public bool isThirdPerson = true;
    public float thirdPersonDistance = 4.25f;
    public Vector3 thirdPersonShoulderOffset = new Vector3(0f, 0.50f, 0f);
    public ThirdPersonAnimator thirdPersonAnimator;

    [Header("Kamera")]
    public float minPitch = -55f;
    public float maxPitch = 70f;
    public float normalFov = 70f;
    public float sprintFov = 78f;
    public float rollFov = 80f;
    public float fovSmooth = 8f;

    [Header("Hareket ve Stamina")]
    public float walkSpeed = 6.5f;
    public float sprintSpeed = 10.5f;
    public float crouchSpeed = 3.8f;
    public float maxStamina = 100f;
    public float staminaDrainPerSec = 28f;
    public float staminaRegenPerSec = 22f;
    public float staminaRegenDelay = 0.65f;
    public float airControl = 8f;
    public float groundAccel = 16f;
    public bool useArenaLimit = false;
    public float arenaLimit = 11.5f;

    [Header("Ziplama")]
    public float jumpHeight = 1.45f;
    public float doubleJumpHeight = 1.35f;
    public float coyoteTime = 0.12f;
    public float gravity = -21f;

    [Header("Egilme (Ctrl) ve Yavas Tek Takla (C)")]
    public float standingHeight = 2.0f;
    public float crouchHeight = 0.92f;
    public float standingEyeY = 0.6f;
    public float crouchEyeY = -0.14f;
    public float rollSpeed = 9.5f;
    public float rollDuration = 0.72f;
    public float rollCooldown = 2.5f;

    [Header("Kamera Geri Tepmesi ve Durbun")]
    public float recoilReturnSpeed = 12f;
    [HideInInspector] public float aimZoomMultiplier = 1f;

    public event System.Action<bool> OnCameraModeChanged;

    public Vector3 EyeWorldPosition => cameraRoot != null ? cameraRoot.position : (transform.position + Vector3.up * 0.45f);
    public bool IsCrouchingOrRolling => isCrouching || isRolling;
    public bool IsOnLadder => ladderEngaged && activeLadder != null;
    public bool IsOnZipline => onZipline;
    public bool IsGrounded => controller != null && controller.isGrounded;
    public bool IsSprinting => isSprintingNow;
    public bool IsMakingLoudSprintNoise => isSprintingNow && continuousSprintTime >= 1.10f;
    public float HorizontalSpeed => horizontalVelocity.magnitude;
    public float VerticalVelocity => verticalVelocity;
    public float RollProgress => (isRolling && rollDuration > 0.01f) ? (1f - Mathf.Clamp01(rollTimer / rollDuration)) : 0f;
    public float OrbitYaw => orbitYaw;
    public float OrbitPitch => verticalPitch;
    public float TurnBank => currentTurnBank;
    public bool IsRollUnlocked => unlockAllForTesting || CurrentLevel >= rollUnlockLevel;
    public bool IsDoubleJumpUnlocked => unlockAllForTesting || CurrentLevel >= doubleJumpUnlockLevel;
    private int CurrentLevel => gameManager != null ? gameManager.levelNumber : 1;
    private int MaxJumps => IsDoubleJumpUnlocked ? 2 : 1;

    public float StaminaNormalized => maxStamina > 0f ? Mathf.Clamp01(currentStamina / maxStamina) : 0f;
    public bool IsExhausted => isExhausted;
    public bool IsRolling => isRolling;
    public float RollCooldownRemaining => Mathf.Max(0f, nextRollTime - Time.time);
    public float RollReadyNormalized => rollCooldown > 0f ? Mathf.Clamp01(1f - RollCooldownRemaining / rollCooldown) : 1f;

    private CharacterController controller;
    private Camera playerCamera;
    private AudioSource moveAudioSource;

    private float orbitYaw;
    private float verticalPitch;
    private float verticalVelocity;
    private float recoilPitchOffset;
    private float recoilYawOffset;
    private float punchCamRoll;
    private float punchFovKick;
    private float combatFaceTimer;
    private float currentTurnBank;
    private bool isSprintingNow;
    private float continuousSprintTime;

    private Vector3 horizontalVelocity;
    private int jumpsRemaining;
    private float coyoteTimer;

    private float currentStamina;
    private float staminaRegenTimer;
    private bool isExhausted;

    private bool isCrouching;
    private bool isRolling;
    private float rollTimer;
    private float nextRollTime;
    private Vector3 rollDirection;
    private float rollCameraPitch;
    private ClimbableLadder activeLadder;
    private bool ladderEngaged;
    private float ladderCooldown;
    private bool onZipline;
    private float currentCamDist;
    private Vector3 currentShoulderOffset;

    private Vector3 startPosition;
    private Quaternion startRotation;

    void Awake()
    {
        controller = GetComponent<CharacterController>();
        if (controller != null) controller.stepOffset = 0.42f;
        startPosition = transform.position;
        startRotation = transform.rotation;

        // 3. Kisi Roblox tarzi serbest orbit kamerayi varsayilan olarak etkinlestir
        isThirdPerson = true;
        thirdPersonDistance = 4.25f;
        thirdPersonShoulderOffset = new Vector3(0f, 0.50f, 0f);
        orbitYaw = startRotation.eulerAngles.y;

        if (gameManager == null) gameManager = FindAnyObjectByType<DuelGameManager>();
        if (thirdPersonAnimator == null) thirdPersonAnimator = GetComponent<ThirdPersonAnimator>();
        if (cameraRoot != null) playerCamera = cameraRoot.GetComponentInChildren<Camera>();
        if (playerCamera == null) playerCamera = Camera.main;
        currentCamDist = thirdPersonDistance;
        currentShoulderOffset = thirdPersonShoulderOffset;

        if (isThirdPerson)
        {
            if (thirdPersonAnimator != null) thirdPersonAnimator.SetVisible(true);
            if (playerCamera != null) playerCamera.nearClipPlane = 0.25f;
        }
        else
        {
            if (thirdPersonAnimator != null) thirdPersonAnimator.SetVisible(false);
            if (playerCamera != null)
            {
                playerCamera.transform.localPosition = Vector3.zero;
                playerCamera.transform.localRotation = Quaternion.identity;
                playerCamera.nearClipPlane = 0.12f;
            }
        }

        moveAudioSource = gameObject.AddComponent<AudioSource>();
        moveAudioSource.playOnAwake = false;
        moveAudioSource.spatialBlend = 0f;

        // 3. kisi modunda ana kapsul mesh'ini gizle (sadece yeni insansi kahraman modeli gorunsun)
        MeshRenderer bodyRenderer = GetComponent<MeshRenderer>();
        if (bodyRenderer != null)
        {
            bodyRenderer.enabled = !isThirdPerson;
            if (!isThirdPerson) bodyRenderer.shadowCastingMode = ShadowCastingMode.ShadowsOnly;
        }

        currentStamina = maxStamina;
        jumpsRemaining = MaxJumps;
    }

    public void SetZiplineState(bool active, Vector3 exitImpulse)
    {
        onZipline = active;
        if (active)
        {
            isRolling = false;
            isCrouching = false;
            ladderEngaged = false;
            verticalVelocity = 0f;
            horizontalVelocity = Vector3.zero;
            jumpsRemaining = MaxJumps;
        }
        else
        {
            horizontalVelocity = exitImpulse;
            verticalVelocity = 3.5f;
            jumpsRemaining = MaxJumps;
        }
    }

    public void SetLadderState(bool onLadder, ClimbableLadder ladder)
    {
        if (onLadder)
        {
            activeLadder = ladder;
        }
        else if (activeLadder == ladder)
        {
            activeLadder = null;
            if (ladderEngaged) verticalVelocity = 0f;
            ladderEngaged = false;
        }
    }

    public void SetCameraMode(bool thirdPerson)
    {
        if (isThirdPerson == thirdPerson) return;
        isThirdPerson = thirdPerson;

        if (isThirdPerson)
        {
            orbitYaw = transform.eulerAngles.y;
            currentCamDist = thirdPersonDistance;
            currentShoulderOffset = thirdPersonShoulderOffset;
            if (thirdPersonAnimator != null) thirdPersonAnimator.SetVisible(true);
            if (playerCamera != null) playerCamera.nearClipPlane = 0.25f;
        }
        else
        {
            transform.rotation = Quaternion.Euler(0f, orbitYaw, 0f);
            verticalPitch = Mathf.Clamp(verticalPitch, minPitch, maxPitch);
            if (cameraRoot != null) cameraRoot.localRotation = Quaternion.Euler(verticalPitch, 0f, 0f);
            if (thirdPersonAnimator != null) thirdPersonAnimator.SetVisible(false);
            if (playerCamera != null)
            {
                playerCamera.transform.localPosition = Vector3.zero;
                playerCamera.transform.localRotation = Quaternion.identity;
                playerCamera.nearClipPlane = 0.12f;
            }
        }

        OnCameraModeChanged?.Invoke(isThirdPerson);
    }

    public void NotifyCombatAction(float duration = 0.55f)
    {
        combatFaceTimer = Mathf.Max(combatFaceTimer, duration);
    }

    public void ApplyPunchStep(float impulse = 3.4f)
    {
        if (controller == null || isRolling || ladderEngaged) return;
        Vector3 dir = Quaternion.Euler(0f, orbitYaw, 0f) * Vector3.forward;
        dir.y = 0f;
        if (dir.sqrMagnitude > 0.001f)
        {
            dir.Normalize();
            horizontalVelocity += dir * impulse;
        }
    }

    public void AddPunchCameraFeel(float rollDegrees, float fovKick = -3.2f)
    {
        // Kamera sallanmasi kapali: kavga sirasinda sabit ve net gorus
        punchCamRoll = 0f;
        punchFovKick = 0f;
    }

    public void AddRecoilKick(float pitchKick = 1.35f, float yawJitter = 0.4f)
    {
        recoilPitchOffset = Mathf.Clamp(recoilPitchOffset + pitchKick, 0f, 6f);
        recoilYawOffset = Mathf.Clamp(recoilYawOffset + Random.Range(-yawJitter, yawJitter), -2.5f, 2.5f);
    }

    public void SetSpawnPoint(Vector3 pos, Quaternion rot)
    {
        startPosition = pos;
        startRotation = rot;
    }

    public void RespawnAtStart()
    {
        verticalVelocity = 0f;
        horizontalVelocity = Vector3.zero;
        jumpsRemaining = MaxJumps;
        coyoteTimer = 0f;
        isCrouching = false;
        isRolling = false;
        activeLadder = null;
        ladderEngaged = false;
        ladderCooldown = 0f;
        onZipline = false;
        rollTimer = 0f;
        rollCameraPitch = 0f;

        if (controller != null)
        {
            controller.enabled = false;
            controller.height = standingHeight;
            controller.center = Vector3.zero;
        }

        transform.position = startPosition;
        transform.rotation = startRotation;

        if (cameraRoot != null)
        {
            cameraRoot.localPosition = new Vector3(0f, standingEyeY, 0f);
        }

        if (controller != null) controller.enabled = true;
    }

    public void ResetController()
    {
        verticalPitch = 0f;
        verticalVelocity = 0f;
        recoilPitchOffset = 0f;
        recoilYawOffset = 0f;
        horizontalVelocity = Vector3.zero;
        jumpsRemaining = MaxJumps;
        coyoteTimer = 0f;

        currentStamina = maxStamina;
        staminaRegenTimer = 0f;
        isExhausted = false;

        isCrouching = false;
        isRolling = false;
        activeLadder = null;
        ladderEngaged = false;
        ladderCooldown = 0f;
        onZipline = false;
        rollTimer = 0f;
        nextRollTime = 0f;
        rollCameraPitch = 0f;
        currentCamDist = thirdPersonDistance;
        currentShoulderOffset = thirdPersonShoulderOffset;

        if (controller != null)
        {
            controller.enabled = false;
            controller.height = standingHeight;
            controller.center = Vector3.zero;
        }

        transform.position = startPosition;
        transform.rotation = startRotation;
        orbitYaw = startRotation.eulerAngles.y;
        verticalPitch = 12f;
        combatFaceTimer = 0f;
        currentTurnBank = 0f;

        if (cameraRoot != null)
        {
            cameraRoot.localPosition = new Vector3(0f, standingEyeY, 0f);
            cameraRoot.rotation = Quaternion.Euler(verticalPitch, orbitYaw, 0f);
        }

        if (playerCamera != null) playerCamera.fieldOfView = normalFov;
        if (controller != null) controller.enabled = true;
    }

    void Update()
    {
        if (gameManager != null && !gameManager.IsPlaying)
        {
            return;
        }

        if (Cursor.lockState == CursorLockMode.Locked)
        {
            if (DuelInput.GetCameraToggleDown())
            {
                SetCameraMode(!isThirdPerson);
            }
            HandleLook();
        }
        else
        {
            RecoverRecoil();
        }

        HandleMovement();
        UpdateBodyAndCameraVisuals();
    }

    private void RecoverRecoil()
    {
        recoilPitchOffset = Mathf.Lerp(recoilPitchOffset, 0f, Time.deltaTime * recoilReturnSpeed);
        recoilYawOffset = Mathf.Lerp(recoilYawOffset, 0f, Time.deltaTime * recoilReturnSpeed);
        punchCamRoll = Mathf.Lerp(punchCamRoll, 0f, Time.deltaTime * 14f);
        punchFovKick = Mathf.Lerp(punchFovKick, 0f, Time.deltaTime * 14f);
    }

    private void HandleLook()
    {
        float zoomSensScale = Mathf.Clamp(aimZoomMultiplier, 0.25f, 1f);
        Vector2 lookDelta = DuelInput.GetLookDelta(GameSettings.MouseSensitivity * zoomSensScale);
        RecoverRecoil();

        if (isThirdPerson)
        {
            // Roblox / Minecraft tarzi serbest 360 derece orbit kamera (karakter donmeden onden yuzunu gorebilirsin!)
            orbitYaw += lookDelta.x;
            verticalPitch = Mathf.Clamp(verticalPitch - lookDelta.y, -35f, 68f);
            float basePitch = Mathf.Clamp(verticalPitch - recoilPitchOffset, -35f, 68f);
            if (cameraRoot != null)
            {
                cameraRoot.rotation = Quaternion.Euler(basePitch, orbitYaw + recoilYawOffset, 0f);
            }
        }
        else
        {
            transform.Rotate(Vector3.up * lookDelta.x);
            orbitYaw = transform.eulerAngles.y;
            if (cameraRoot != null)
            {
                verticalPitch = Mathf.Clamp(verticalPitch - lookDelta.y, minPitch, maxPitch);
                float basePitch = Mathf.Clamp(verticalPitch - recoilPitchOffset, minPitch, maxPitch);
                cameraRoot.localRotation = Quaternion.Euler(basePitch + rollCameraPitch, recoilYawOffset, 0f);
            }
        }
    }

    private void HandleMovement()
    {
        if (onZipline) return;
        Vector2 input = DuelInput.GetMoveInput();
        if (combatFaceTimer > 0f) combatFaceTimer = Mathf.Max(0f, combatFaceTimer - Time.deltaTime);

        Quaternion moveBasisRot = isThirdPerson ? Quaternion.Euler(0f, orbitYaw, 0f) : transform.rotation;
        Vector3 basisFwd = moveBasisRot * Vector3.forward;
        Vector3 basisRight = moveBasisRot * Vector3.right;
        Vector3 wishDir = basisRight * input.x + basisFwd * input.y;
        if (wishDir.sqrMagnitude > 1f) wishDir.Normalize();

        // Tirmanma merdiveni: merdivene dogru yuruyunce tirmanir
        if (ladderCooldown > 0f) ladderCooldown -= Time.deltaTime;
        if (activeLadder == null) ladderEngaged = false;

        if (activeLadder != null && !ladderEngaged && ladderCooldown <= 0f && wishDir.sqrMagnitude > 0.05f && !isRolling)
        {
            Vector3 toward = -activeLadder.transform.forward;
            toward.y = 0f;
            if (toward.sqrMagnitude > 0.01f && Vector3.Dot(wishDir.normalized, toward.normalized) > 0.35f)
            {
                ladderEngaged = true;
                verticalVelocity = 0f;
                horizontalVelocity = Vector3.zero;
                jumpsRemaining = MaxJumps;
            }
        }

        if (ladderEngaged && activeLadder != null)
        {
            Vector3 intoWall = -activeLadder.transform.forward;
            intoWall.y = 0f;
            intoWall = intoWall.sqrMagnitude > 0.01f ? intoWall.normalized : transform.forward;
            if (isThirdPerson)
            {
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(intoWall, Vector3.up), Time.deltaTime * 14f);
            }

            float climbVelY = input.y * activeLadder.climbSpeed;
            Vector3 lateral = transform.right * (input.x * walkSpeed * 0.45f);
            Vector3 pushFwd = input.y > 0.1f ? intoWall * 2.2f : Vector3.zero;
            horizontalVelocity = lateral;
            verticalVelocity = climbVelY;

            if (DuelInput.GetJumpDown())
            {
                ladderEngaged = false;
                ladderCooldown = 0.45f;
                verticalVelocity = Mathf.Sqrt(jumpHeight * -2f * gravity);
                horizontalVelocity = -intoWall * (walkSpeed * 0.7f);
                SoundEffects.PlayJump(moveAudioSource, false);
            }
            else if (input.y < -0.1f && controller.isGrounded)
            {
                ladderEngaged = false;
                ladderCooldown = 0.3f;
                verticalVelocity = 0f;
            }

            controller.Move((horizontalVelocity + pushFwd + Vector3.up * verticalVelocity) * Time.deltaTime);
            return;
        }

        bool grounded = controller.isGrounded;
        if (grounded)
        {
            coyoteTimer = coyoteTime;
            jumpsRemaining = MaxJumps;
            if (verticalVelocity < 0f) verticalVelocity = -2f;
        }
        else
        {
            coyoteTimer -= Time.deltaTime;
        }

        // Yavas Tek Takla (C — yerde VE havada kullanilabilir, belirli bolumden sonra acilir)
        if (IsRollUnlocked && DuelInput.GetRollDown() && !isRolling && Time.time >= nextRollTime)
        {
            isRolling = true;
            rollTimer = rollDuration;
            nextRollTime = Time.time + rollDuration + rollCooldown;
            rollDirection = wishDir.sqrMagnitude > 0.01f ? wishDir : transform.forward;
            horizontalVelocity = rollDirection * rollSpeed;
            SoundEffects.PlayRoll(moveAudioSource, 0.45f);
        }

        isSprintingNow = false;

        if (isRolling)
        {
            rollTimer -= Time.deltaTime;
            float progress = 1f - Mathf.Clamp01(rollTimer / rollDuration);

            // Daha yavas, akici tek 360 derece takla
            float smooth = Mathf.SmoothStep(0f, 1f, progress);
            float currentRollSpeed = Mathf.Lerp(rollSpeed, walkSpeed * 0.9f, progress);
            horizontalVelocity = rollDirection * currentRollSpeed;
            rollCameraPitch = Mathf.Lerp(0f, 360f, smooth);

            if (isThirdPerson && rollDirection.sqrMagnitude > 0.01f)
            {
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(rollDirection, Vector3.up), Time.deltaTime * 18f);
            }

            if (rollTimer <= 0f)
            {
                isRolling = false;
                rollCameraPitch = 0f;
            }
        }
        else
        {
            rollCameraPitch = 0f;

            // Egilme (Ctrl)
            if (DuelInput.GetCrouchHeld())
            {
                isCrouching = true;
            }
            else if (isCrouching && CanStandUp())
            {
                isCrouching = false;
            }

            // Sprint + Stamina yonetimi (3. kiside herhangi bir yone kosabilir, egilirken kapali)
            bool forwardOrAnyMove = isThirdPerson ? (wishDir.sqrMagnitude > 0.01f) : (input.y > 0.1f && wishDir.sqrMagnitude > 0.01f);
            bool wantsSprint = !isCrouching && DuelInput.GetSprintHeld() && forwardOrAnyMove;
            if (wantsSprint && !isExhausted && currentStamina > 0f)
            {
                isSprintingNow = true;
                currentStamina = Mathf.Max(0f, currentStamina - staminaDrainPerSec * Time.deltaTime);
                staminaRegenTimer = staminaRegenDelay;

                if (currentStamina <= 0f)
                {
                    isExhausted = true;
                }
            }

            if (isSprintingNow) continuousSprintTime += Time.deltaTime;
            else continuousSprintTime = Mathf.Max(0f, continuousSprintTime - Time.deltaTime * 2.6f);

            float targetSpeed = isCrouching ? crouchSpeed : (isSprintingNow ? sprintSpeed : walkSpeed);
            Vector3 targetVel = wishDir * targetSpeed;
            float accel = grounded ? groundAccel : airControl;
            horizontalVelocity = Vector3.Lerp(horizontalVelocity, targetVel, Time.deltaTime * accel);

            // 3. Kisi Roblox tarzi karakter yonlenmesi:
            // Saldiri / Durbun aninda kameraya doner; yururken yurudugu yone yumusak doner; dururken sabit kalir!
            if (isThirdPerson)
            {
                bool forceAimFace = (aimZoomMultiplier < 0.95f) || (combatFaceTimer > 0f);
                Quaternion desiredRot = transform.rotation;
                float turnSpeed = 12f;

                if (forceAimFace)
                {
                    desiredRot = Quaternion.Euler(0f, orbitYaw, 0f);
                    turnSpeed = 22f;
                }
                else if (wishDir.sqrMagnitude > 0.01f)
                {
                    desiredRot = Quaternion.LookRotation(wishDir, Vector3.up);
                    turnSpeed = isSprintingNow ? 13f : 11f;
                }

                float signedAngle = Vector3.SignedAngle(transform.forward, desiredRot * Vector3.forward, Vector3.up);
                float targetBank = wishDir.sqrMagnitude > 0.05f ? Mathf.Clamp(signedAngle / 45f, -1f, 1f) : 0f;
                currentTurnBank = Mathf.Lerp(currentTurnBank, targetBank, Time.deltaTime * 10f);

                transform.rotation = Quaternion.Slerp(transform.rotation, desiredRot, Time.deltaTime * turnSpeed);
            }
            else
            {
                currentTurnBank = 0f;
            }
        }

        // Stamina dolumu
        if (!isSprintingNow && currentStamina < maxStamina)
        {
            if (staminaRegenTimer > 0f)
            {
                staminaRegenTimer -= Time.deltaTime;
            }
            else
            {
                currentStamina = Mathf.Min(maxStamina, currentStamina + staminaRegenPerSec * Time.deltaTime);
                if (isExhausted && currentStamina >= maxStamina * 0.22f)
                {
                    isExhausted = false;
                }
            }
        }

        // Ziplama (ve Bolum 3+'ta Cift Ziplama)
        if (!isRolling && DuelInput.GetJumpDown())
        {
            if (coyoteTimer > 0f)
            {
                verticalVelocity = Mathf.Sqrt(jumpHeight * -2f * gravity);
                jumpsRemaining = MaxJumps - 1;
                coyoteTimer = 0f;
                SoundEffects.PlayJump(moveAudioSource, false);
            }
            else if (IsDoubleJumpUnlocked && jumpsRemaining > 0)
            {
                verticalVelocity = Mathf.Sqrt(doubleJumpHeight * -2f * gravity);
                jumpsRemaining--;
                if (wishDir.sqrMagnitude > 0.01f)
                {
                    float airBoost = Mathf.Max(horizontalVelocity.magnitude, walkSpeed * 1.1f);
                    horizontalVelocity = Vector3.Lerp(horizontalVelocity, wishDir * airBoost, 0.55f);
                }
                SoundEffects.PlayJump(moveAudioSource, true);
            }
        }

        verticalVelocity += gravity * Time.deltaTime;

        Vector3 totalVelocity = horizontalVelocity + Vector3.up * verticalVelocity;
        controller.Move(totalVelocity * Time.deltaTime);

        if (useArenaLimit)
        {
            Vector3 pos = transform.position;
            float clampedX = Mathf.Clamp(pos.x, -arenaLimit, arenaLimit);
            float clampedZ = Mathf.Clamp(pos.z, -arenaLimit, arenaLimit);
            if (!Mathf.Approximately(pos.x, clampedX) || !Mathf.Approximately(pos.z, clampedZ))
            {
                controller.enabled = false;
                transform.position = new Vector3(clampedX, pos.y, clampedZ);
                controller.enabled = true;
            }
        }
    }

    private void UpdateBodyAndCameraVisuals()
    {
        float targetHeight = (isCrouching || isRolling) ? crouchHeight : standingHeight;
        controller.height = Mathf.Lerp(controller.height, targetHeight, Time.deltaTime * 15f);
        controller.center = new Vector3(0f, (controller.height - standingHeight) * 0.5f, 0f);

        if (cameraRoot != null)
        {
            float targetEyeY = (isCrouching || isRolling) ? crouchEyeY : standingEyeY;
            Vector3 camPos = cameraRoot.localPosition;
            camPos.y = Mathf.Lerp(camPos.y, targetEyeY, Time.deltaTime * 15f);
            cameraRoot.localPosition = camPos;
            if (isThirdPerson)
            {
                // Karakter donerken kamera acisini dunya uzayinda sabit tut
                float basePitch = Mathf.Clamp(verticalPitch - recoilPitchOffset, -35f, 68f);
                cameraRoot.rotation = Quaternion.Euler(basePitch, orbitYaw + recoilYawOffset, punchCamRoll);
            }
        }

        if (playerCamera != null)
        {
            bool fullScoped = aimZoomMultiplier < 0.48f;
            bool shoulderAim = !fullScoped && aimZoomMultiplier < 0.95f;
            if (isThirdPerson && cameraRoot != null)
            {
                if (thirdPersonAnimator != null) thirdPersonAnimator.SetVisible(!fullScoped);

                if (fullScoped)
                {
                    playerCamera.transform.localPosition = Vector3.zero;
                    playerCamera.transform.localRotation = Quaternion.identity;
                }
                else
                {
                    Vector3 targetOffset = shoulderAim ? new Vector3(0.56f, 0.36f, 0f) : thirdPersonShoulderOffset;
                    currentShoulderOffset = Vector3.Lerp(currentShoulderOffset, targetOffset, Time.deltaTime * 12f);

                    Vector3 pivot = cameraRoot.position + cameraRoot.right * currentShoulderOffset.x + Vector3.up * currentShoulderOffset.y;
                    Vector3 backDir = -cameraRoot.forward;
                    float desiredDist = shoulderAim ? 2.45f : thirdPersonDistance;

                    RaycastHit[] camHits = Physics.SphereCastAll(pivot, 0.24f, backDir, desiredDist, ~0, QueryTriggerInteraction.Ignore);
                    for (int i = 0; i < camHits.Length; i++)
                    {
                        if (camHits[i].collider == null) continue;
                        if (camHits[i].collider.transform.root == transform.root) continue;
                        desiredDist = Mathf.Min(desiredDist, Mathf.Max(0.65f, camHits[i].distance - 0.15f));
                    }

                    currentCamDist = Mathf.Lerp(currentCamDist, desiredDist, Time.deltaTime * 14f);
                    playerCamera.transform.position = pivot + backDir * currentCamDist;
                    playerCamera.transform.rotation = cameraRoot.rotation;
                }
            }
            else if (!isThirdPerson)
            {
                if (thirdPersonAnimator != null) thirdPersonAnimator.SetVisible(false);
                playerCamera.transform.localPosition = Vector3.zero;
                playerCamera.transform.localRotation = Quaternion.identity;
            }

            float speed = horizontalVelocity.magnitude;
            float targetFov = normalFov;
            if (fullScoped || shoulderAim)
            {
                targetFov = normalFov * aimZoomMultiplier;
            }
            else if (isRolling)
            {
                targetFov = rollFov;
            }
            else if (speed > walkSpeed + 1.2f)
            {
                targetFov = sprintFov;
            }

            playerCamera.fieldOfView = Mathf.Lerp(playerCamera.fieldOfView, targetFov + punchFovKick, Time.deltaTime * ((fullScoped || shoulderAim) ? 14f : fovSmooth));
        }
    }

    private bool CanStandUp()
    {
        float radius = controller.radius * 0.85f;
        Vector3 headCheckPos = transform.position + Vector3.up * (standingHeight * 0.5f - radius);
        Collider[] hits = Physics.OverlapSphere(headCheckPos, radius, ~0, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < hits.Length; i++)
        {
            if (hits[i] != null && hits[i].transform.root != transform.root)
            {
                return false;
            }
        }
        return true;
    }
}
