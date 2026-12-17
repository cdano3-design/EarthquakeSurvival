using UnityEngine;

namespace EarthquakeSurvival
{
    /// <summary>
    /// Dual First-Person / Third-Person ([V] toggle) CharacterController with WASD movement,
    /// Sprint & Stamina, Mouse Look, Jump, Footsteps, Camera Shake, wall-collision 3rd-person orbit,
    /// and interactive DROP, COVER, AND HOLD ON via [C] anywhere or [E] under a sturdy table.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class PlayerController : MonoBehaviour
    {
        public const string PrefMouseSensitivity = "DRRM_MouseSens";

        [Header("Movement & Stamina")]
        public float walkSpeed = 6.0f;
        public float sprintSpeed = 9.8f;
        public float jumpHeight = 1.35f;
        public float gravity = -19.6f;
        public float maxStamina = 100f;
        public float staminaDrainRate = 18f;
        public float staminaRegenRate = 26f;

        [Header("Camera & View Toggle ([V])")]
        public Transform cameraPivot;
        public Transform cameraTransform;
        public float mouseSensitivity = 2.0f;
        public float minPitch = -70f;
        public float maxPitch = 70f;
        public Vector3 thirdPersonOffset = new Vector3(0.42f, 0.35f, -3.2f);
        public float cameraBlendSpeed = 10f;

        [Header("Drop, Cover, and Hold On")]
        public float standingEyeHeight = 1.62f;
        public float coverEyeHeight = 0.68f;
        public float standingHeight = 1.80f;
        public float coverHeight = 0.95f;
        public float heightLerpSpeed = 8f;
        public Transform firstPersonCoverArms;

        [Header("Footstep Settings")]
        public float footstepInterval = 0.48f;

        private CharacterController controller;
        private PlayerHealth playerHealth;
        private PlayerAvatarAnimator avatarAnimator;
        private Vector3 velocity;
        private float pitch;
        private float footstepTimer;
        private float currentStamina;
        private float holdOnSeconds;
        private float armsBlend;
        private float currentHorizontalSpeed;
        private Vector3 cameraShakeOffset;
        private Vector3 vrHeadEulerOffset;
        private Vector3 vrHeadBobOffset;
        private Vector3 preCoverPosition;
        private bool isTakingCover;
        private bool isUnderSturdyTable;
        private bool isThirdPerson;

        public bool IsTakingCover => isTakingCover;
        public bool IsUnderSturdyTable => isUnderSturdyTable;
        public bool IsThirdPerson => isThirdPerson;
        public bool IsGrounded => controller != null && controller.isGrounded;
        public float CurrentHorizontalSpeed => currentHorizontalSpeed;
        public float StaminaNormalized => maxStamina > 0f ? Mathf.Clamp01(currentStamina / maxStamina) : 1f;
        public float HoldOnSeconds => holdOnSeconds;

        private void Awake()
        {
            controller = GetComponent<CharacterController>();
            playerHealth = GetComponent<PlayerHealth>();
            avatarAnimator = GetComponent<PlayerAvatarAnimator>();

            if (cameraPivot == null)
            {
                Camera cam = GetComponentInChildren<Camera>();
                if (cam != null) cameraPivot = cam.transform;
            }
            if (cameraTransform == null)
            {
                Camera cam = GetComponentInChildren<Camera>();
                if (cam != null) cameraTransform = cam.transform;
            }

            mouseSensitivity = PlayerPrefs.GetFloat(PrefMouseSensitivity, mouseSensitivity);
            currentStamina = maxStamina;
        }

        private void Start()
        {
            if (cameraPivot != null)
            {
                cameraPivot.localPosition = new Vector3(0f, standingEyeHeight, 0f);
            }
            if (firstPersonCoverArms != null) firstPersonCoverArms.gameObject.SetActive(false);

            // Auto-attach 3D Held Rescue Tool Viewmodel & Smoke/N95 Vitals System!
            if (GetComponent<FirstPersonToolViewmodel>() == null) gameObject.AddComponent<FirstPersonToolViewmodel>();
            if (GetComponent<PlayerVitalsAndTriageSystem>() == null) gameObject.AddComponent<PlayerVitalsAndTriageSystem>();

            ApplyCameraModeVisuals();
        }

        public void SetMouseSensitivity(float sens)
        {
            mouseSensitivity = Mathf.Clamp(sens, 0.5f, 6.0f);
            PlayerPrefs.SetFloat(PrefMouseSensitivity, mouseSensitivity);
        }

        private void Update()
        {
            if (GameManager.Instance != null && !GameManager.Instance.IsGameplayActive)
            {
                currentHorizontalSpeed = 0f;
                return;
            }

            HandleCameraViewToggle();
            HandleManualDropCoverKey();
            HandleMouseLook();
            HandleMovement();
            UpdateCameraHeightAndShake();
            UpdateDropCoverVisuals();
        }

        private void HandleCameraViewToggle()
        {
            if (Input.GetKeyDown(KeyCode.V))
            {
                isThirdPerson = !isThirdPerson;
                ApplyCameraModeVisuals();
                if (AudioManager.Instance != null) AudioManager.Instance.PlayUIClick();
            }
        }

        private void ApplyCameraModeVisuals()
        {
            if (avatarAnimator != null)
            {
                avatarAnimator.SetAvatarVisible(isThirdPerson);
            }
            if (HUDManager.Instance != null)
            {
                HUDManager.Instance.UpdateCameraModeBadge(isThirdPerson);
            }
        }

        private void HandleManualDropCoverKey()
        {
            if (Input.GetKeyDown(KeyCode.C))
            {
                if (isUnderSturdyTable)
                {
                    CoverTable[] tables = FindObjectsByType<CoverTable>(FindObjectsSortMode.None);
                    for (int i = 0; i < tables.Length; i++)
                    {
                        if (tables[i] != null && tables[i].IsPlayerUnderCover)
                        {
                            tables[i].ExitCoverState();
                            return;
                        }
                    }
                }

                if (!isTakingCover) EnterManualDropCover();
                else ExitCover();
            }
        }

        private void EnterManualDropCover()
        {
            isTakingCover = true;
            isUnderSturdyTable = false;
            holdOnSeconds = 0f;
            preCoverPosition = transform.position;

            if (playerHealth != null) playerHealth.SetProtected(true);
            if (AudioManager.Instance != null) AudioManager.Instance.PlayUIClick();

            if (HUDManager.Instance != null)
            {
                bool quakeNow = EarthquakeSimulator.Instance != null && EarthquakeSimulator.Instance.IsEarthquakeActive;
                bool aftershockNow = EarthquakeSimulator.Instance != null && EarthquakeSimulator.Instance.IsAftershockActive;
                if (aftershockNow)
                {
                    HUDManager.Instance.ShowSafetyTip(
                        "OUTDOOR DROP, COVER, AND HOLD ON!",
                        "Excellent! Dropping low in an open area and shielding your head & neck protects you during an aftershock!",
                        false
                    );
                }
                else if (quakeNow)
                {
                    HUDManager.Instance.ShowSafetyTip(
                        "DROPPING & COVERING HEAD!",
                        "Good instinct! Shielding your head & neck helps — for maximum overhead protection indoors, take cover under the sturdy dining table ([E])!",
                        false
                    );
                }
                else
                {
                    HUDManager.Instance.ShowSafetyTip(
                        "DRRM PRACTICE: DROP, COVER, AND HOLD ON!",
                        "You dropped low onto your knees and shielded your head & neck. Press [V] to view your character in 3rd-person, or [C] to stand up.",
                        false
                    );
                }
            }
        }

        private void HandleMouseLook()
        {
            float mouseX = Input.GetAxis("Mouse X") * mouseSensitivity;
            float mouseY = Input.GetAxis("Mouse Y") * mouseSensitivity;

            transform.Rotate(Vector3.up * mouseX);

            pitch -= mouseY;
            pitch = Mathf.Clamp(pitch, minPitch, maxPitch);

            if (cameraPivot != null)
            {
                cameraPivot.localRotation = Quaternion.Euler(pitch + vrHeadEulerOffset.x, vrHeadEulerOffset.y, vrHeadEulerOffset.z);
            }
        }

        private void HandleMovement()
        {
            if (isTakingCover)
            {
                velocity = Vector3.zero;
                currentHorizontalSpeed = 0f;
                holdOnSeconds += Time.deltaTime;
                currentStamina = Mathf.Min(maxStamina, currentStamina + staminaRegenRate * Time.deltaTime);
                if (HUDManager.Instance != null) HUDManager.Instance.UpdateStamina(StaminaNormalized);
                return;
            }

            bool grounded = controller.isGrounded;
            if (grounded && velocity.y < 0f) velocity.y = -2f;

            float horizontal = Input.GetAxisRaw("Horizontal");
            float vertical = Input.GetAxisRaw("Vertical");

            Vector3 moveDir = (transform.right * horizontal + transform.forward * vertical).normalized;
            bool wantsSprint = Input.GetKey(KeyCode.LeftShift) && moveDir.sqrMagnitude > 0.1f && currentStamina > 2f;

            if (wantsSprint) currentStamina = Mathf.Max(0f, currentStamina - staminaDrainRate * Time.deltaTime);
            else currentStamina = Mathf.Min(maxStamina, currentStamina + staminaRegenRate * Time.deltaTime);

            if (HUDManager.Instance != null) HUDManager.Instance.UpdateStamina(StaminaNormalized);

            float energyMult = playerHealth != null ? playerHealth.EnergySpeedMultiplier : 1f;
            float carryMult = PlayerCarrySystem.Instance != null ? PlayerCarrySystem.Instance.SpeedMultiplier : 1f;
            float speed = (wantsSprint ? sprintSpeed : walkSpeed) * energyMult * carryMult;
            currentHorizontalSpeed = moveDir.sqrMagnitude > 0.05f ? speed : 0f;

            Vector3 stumble = VRImmersionController.Instance != null ? VRImmersionController.Instance.CurrentStumbleVelocity : Vector3.zero;
            controller.Move((moveDir * speed + stumble) * Time.deltaTime);

            if (Input.GetButtonDown("Jump") && grounded)
            {
                velocity.y = Mathf.Sqrt(jumpHeight * -2f * gravity);
            }

            velocity.y += gravity * Time.deltaTime;
            controller.Move(velocity * Time.deltaTime);

            if (grounded && moveDir.sqrMagnitude > 0.1f)
            {
                float interval = wantsSprint ? footstepInterval * 0.68f : footstepInterval;
                footstepTimer += Time.deltaTime;
                if (footstepTimer >= interval)
                {
                    footstepTimer = 0f;
                    if (AudioManager.Instance != null) AudioManager.Instance.PlayFootstep();
                }
            }
            else
            {
                footstepTimer = footstepInterval * 0.6f;
            }
        }

        private void UpdateCameraHeightAndShake()
        {
            if (cameraPivot == null) return;

            float targetEye = isTakingCover
                ? (isThirdPerson ? 0.98f : coverEyeHeight)
                : standingEyeHeight;

            Vector3 currentLocal = cameraPivot.localPosition;
            float newY = Mathf.Lerp(currentLocal.y - cameraShakeOffset.y - vrHeadBobOffset.y, targetEye, Time.deltaTime * heightLerpSpeed);
            cameraPivot.localPosition = new Vector3(0f, newY, 0f) + cameraShakeOffset + vrHeadBobOffset;

            // Smooth First-Person vs Third-Person camera pullback with wall collision check!
            if (cameraTransform != null && cameraTransform != cameraPivot)
            {
                Vector3 desiredLocal = Vector3.zero;
                if (isThirdPerson)
                {
                    desiredLocal = thirdPersonOffset;
                    Vector3 pivotWorld = cameraPivot.position;
                    Vector3 desiredWorld = cameraPivot.TransformPoint(desiredLocal);
                    Vector3 dir = desiredWorld - pivotWorld;
                    float dist = dir.magnitude;
                    if (dist > 0.05f && Physics.SphereCast(pivotWorld, 0.22f, dir.normalized, out RaycastHit hit, dist, ~(1 << 30), QueryTriggerInteraction.Ignore))
                    {
                        float safeDist = Mathf.Max(0.45f, hit.distance - 0.18f);
                        desiredLocal = desiredLocal.normalized * safeDist;
                    }
                }
                cameraTransform.localPosition = Vector3.Lerp(cameraTransform.localPosition, desiredLocal, Time.deltaTime * cameraBlendSpeed);
            }

            float targetControllerHeight = isTakingCover ? coverHeight : standingHeight;
            controller.height = Mathf.Lerp(controller.height, targetControllerHeight, Time.deltaTime * heightLerpSpeed);
            controller.center = new Vector3(0f, controller.height * 0.5f, 0f);
        }

        private void UpdateDropCoverVisuals()
        {
            bool showFpArms = isTakingCover && !isThirdPerson;
            armsBlend = Mathf.MoveTowards(armsBlend, showFpArms ? 1f : 0f, Time.deltaTime * 5f);
            if (firstPersonCoverArms != null)
            {
                firstPersonCoverArms.gameObject.SetActive(armsBlend > 0.02f);
                if (armsBlend > 0.02f)
                {
                    float yPos = Mathf.Lerp(-0.45f, -0.04f, armsBlend);
                    float tremble = (EarthquakeSimulator.Instance != null &&
                                    (EarthquakeSimulator.Instance.IsEarthquakeActive || EarthquakeSimulator.Instance.IsAftershockActive))
                        ? Mathf.Sin(Time.time * 26f) * 0.012f
                        : 0f;
                    firstPersonCoverArms.localPosition = new Vector3(tremble, yPos, 0.42f);
                }
            }

            if (HUDManager.Instance != null)
            {
                float holdProgress = Mathf.Clamp01(holdOnSeconds / 4.0f);
                HUDManager.Instance.UpdateDropCoverHoldPanel(isTakingCover, isUnderSturdyTable, holdProgress);
            }
        }

        public void SetCameraShakeOffset(Vector3 offset)
        {
            cameraShakeOffset = offset;
        }

        public void SetVRHeadMotion(Vector3 eulerOffset, Vector3 bobOffset)
        {
            vrHeadEulerOffset = eulerOffset;
            vrHeadBobOffset = bobOffset;
        }

        public void ForceFirstPerson()
        {
            if (!isThirdPerson) return;
            isThirdPerson = false;
            ApplyCameraModeVisuals();
        }

        public void EnterCover(Vector3 coverPosition)
        {
            if (isTakingCover && isUnderSturdyTable) return;
            preCoverPosition = transform.position;
            isTakingCover = true;
            isUnderSturdyTable = true;
            holdOnSeconds = 0f;

            controller.enabled = false;
            transform.position = new Vector3(coverPosition.x, transform.position.y, coverPosition.z);
            controller.enabled = true;
        }

        public void ExitCover(Vector3? exitPosition = null)
        {
            if (!isTakingCover) return;
            bool wasTable = isUnderSturdyTable;
            isTakingCover = false;
            isUnderSturdyTable = false;
            holdOnSeconds = 0f;

            if (playerHealth != null) playerHealth.SetProtected(false);

            if (wasTable)
            {
                Vector3 targetPos = exitPosition ?? preCoverPosition;
                controller.enabled = false;
                transform.position = new Vector3(targetPos.x, Mathf.Max(0.05f, targetPos.y), targetPos.z);
                controller.enabled = true;
            }
        }
    }
}
