using UnityEngine;

namespace EarthquakeSurvival
{
    /// <summary>
    /// Interactive School & Court Basketball!
    /// Walk up and press [E] to pick up and dribble; face any basketball ring and press
    /// [Left Click] or [E] to shoot a parabolic jump shot into the hoop; [Right Click] or [X] to drop.
    /// Automatically drops safely if an earthquake hits or the player takes cover.
    /// </summary>
    public class InteractiveBasketball : Interactable
    {
        public static InteractiveBasketball ActiveHeldBall { get; private set; }
        public static bool IsPlayerHoldingBall => ActiveHeldBall != null;
        public static float JumpShotPoseTimer { get; private set; }

        [Header("Ball Settings")]
        public float courtFloorY = 0.36f;
        public float ballRadius = 0.16f;
        public GameObject pickupBeacon;
        public GameObject worldLabel;

        private enum BallState { Idle, Held, FlyingToRim, DroppingThroughNet, FreeArc, BouncingOnCourt }

        private BallState state = BallState.Idle;
        private Transform holderRoot;
        private Camera holderCam;
        private PlayerController holderController;
        private int pickupFrame = -10;
        private float dribblePhase;
        private float lastDribbleSin;

        // Shot kinematics
        private BasketballHoopTarget targetHoop;
        private int pendingShotPoints = 2;
        private string pendingShotType = "JUMP SHOT";
        private Vector3 arcStart;
        private Vector3 arcEnd;
        private float arcPeakY;
        private float arcDuration;
        private float arcElapsed;
        private Vector3 ballVelocity;
        private int bouncesRemaining;
        private Vector3 spinAxis = Vector3.right;
        private static int madeShotStreak;

        // Shared procedural basketball SFX
        private static AudioClip bounceClip;
        private static AudioClip swishClip;
        private static AudioClip rimSwishClip;
        private AudioSource localAudio;

        private void Awake()
        {
            promptMessage = "Pick Up Basketball & Shoot";
            localAudio = gameObject.AddComponent<AudioSource>();
            localAudio.spatialBlend = 0.35f;
            localAudio.playOnAwake = false;
            localAudio.volume = 0.85f;
            EnsureProceduralClips();
        }

        private void Start()
        {
            if (courtFloorY <= 0.05f) courtFloorY = transform.position.y;
        }

        private void OnDisable()
        {
            if (ActiveHeldBall == this) ActiveHeldBall = null;
        }

        public override bool CanInteract(GameObject interactor)
        {
            if (!base.CanInteract(interactor)) return false;
            if (state != BallState.Idle) return false;
            if (ActiveHeldBall != null) return false;
            if (PlayerCarrySystem.Instance != null && PlayerCarrySystem.Instance.IsCarrying) return false;
            if (interactor != null)
            {
                PlayerController pc = interactor.GetComponent<PlayerController>();
                if (pc != null && pc.IsTakingCover) return false;
            }
            return true;
        }

        public override string GetPromptText()
        {
            return "[E] Pick Up Basketball (Shoot at Ring!)";
        }

        public override void Interact(GameObject interactor)
        {
            if (!CanInteract(interactor)) return;

            holderRoot = interactor.transform;
            holderController = interactor.GetComponent<PlayerController>();
            holderCam = interactor.GetComponentInChildren<Camera>();
            ActiveHeldBall = this;
            state = BallState.Held;
            pickupFrame = Time.frameCount;
            dribblePhase = 0f;
            lastDribbleSin = 0f;

            SetDecorVisible(false);
            PlayLocalSfx(bounceClip, 0.72f, 1.05f);

            if (HUDManager.Instance != null)
            {
                HUDManager.Instance.ShowSafetyTip(
                    "BASKETBALL EQUIPPED!",
                    "Face either basketball ring and press [LEFT CLICK] or [E] to shoot! Press [RIGHT CLICK] or [X] to drop the ball.",
                    false
                );
            }
        }

        private void Update()
        {
            if (JumpShotPoseTimer > 0f && (ActiveHeldBall == this || state == BallState.FlyingToRim || state == BallState.FreeArc))
            {
                JumpShotPoseTimer = Mathf.Max(0f, JumpShotPoseTimer - Time.deltaTime);
            }

            if (GameManager.Instance != null && !GameManager.Instance.IsGameplayActive) return;

            switch (state)
            {
                case BallState.Held:
                    UpdateHeldBall();
                    break;
                case BallState.FlyingToRim:
                    UpdateArcToRim();
                    break;
                case BallState.DroppingThroughNet:
                case BallState.FreeArc:
                case BallState.BouncingOnCourt:
                    UpdateFreeBouncePhysics();
                    break;
            }
        }

        private void UpdateHeldBall()
        {
            if (holderRoot == null)
            {
                DropBall();
                return;
            }

            // Automatically drop safely if earthquake starts, player ducks for cover, or carries an NPC
            bool quakeNow = CharacterWalkUtility.IsEarthquakeOrAftershockActive(out _);
            bool coverNow = holderController != null && holderController.IsTakingCover;
            bool carryNow = PlayerCarrySystem.Instance != null && PlayerCarrySystem.Instance.IsCarrying;
            if (quakeNow || coverNow || carryNow)
            {
                DropBall();
                if (quakeNow && HUDManager.Instance != null)
                {
                    HUDManager.Instance.ShowSafetyTip(
                        "EARTHQUAKE! DROP THE BALL!",
                        "Stop playing immediately and DROP, COVER, AND HOLD ON away from the bleachers and hoops!",
                        true
                    );
                }
                return;
            }

            bool isThirdPerson = holderController != null && holderController.IsThirdPerson;
            float moveSpeed = holderController != null ? holderController.CurrentHorizontalSpeed : 0f;
            bool moving = moveSpeed > 0.35f;

            if (moving)
            {
                dribblePhase += Time.deltaTime * (moveSpeed > 7.2f ? 11.5f : 8.5f);
                float s = Mathf.Sin(dribblePhase);
                if (lastDribbleSin >= -0.82f && s < -0.82f)
                {
                    PlayLocalSfx(bounceClip, 0.45f, Random.Range(0.95f, 1.08f));
                }
                lastDribbleSin = s;
            }
            else
            {
                dribblePhase += Time.deltaTime * 2.2f;
            }

            if (!isThirdPerson && holderCam != null)
            {
                // Crisp First-Person held & dribbling basketball position
                float dribbleDrop = moving ? Mathf.Abs(Mathf.Sin(dribblePhase)) * 0.24f : Mathf.Sin(dribblePhase) * 0.025f;
                Transform ct = holderCam.transform;
                Vector3 desired = ct.position + ct.forward * 0.78f + ct.right * 0.28f - ct.up * (0.28f + dribbleDrop);
                transform.position = Vector3.Lerp(transform.position, desired, Time.deltaTime * 22f);
                transform.Rotate(ct.right, (moving ? 260f : 30f) * Time.deltaTime, Space.World);
            }
            else
            {
                // Third-Person basketball beside player's right hand, bouncing to the hardwood when moving
                float bounceHeight = moving
                    ? Mathf.Lerp(0.18f, 0.96f, Mathf.Abs(Mathf.Sin(dribblePhase)))
                    : 0.92f + Mathf.Sin(dribblePhase) * 0.03f;
                Vector3 desired = holderRoot.position + holderRoot.right * 0.44f + holderRoot.forward * 0.48f + Vector3.up * bounceHeight;
                transform.position = Vector3.Lerp(transform.position, desired, Time.deltaTime * 22f);
                transform.Rotate(holderRoot.right, (moving ? 320f : 25f) * Time.deltaTime, Space.World);
            }

            // Show live shoot prompt with distance & 2PT/3PT indicator!
            BasketballHoopTarget aimedHoop = FindAimedHoop(out float hoopDist);
            if (HUDManager.Instance != null)
            {
                if (aimedHoop != null)
                {
                    string shotTag = hoopDist > 6.6f ? "3-POINTER" : (hoopDist < 2.6f ? "LAYUP" : "2PT JUMP SHOT");
                    HUDManager.Instance.ShowInteractionPrompt($"[LEFT CLICK / E] SHOOT {shotTag} ({hoopDist:0.0}m)  |  [X] DROP");
                }
                else
                {
                    HUDManager.Instance.ShowInteractionPrompt("Face Basketball Ring -> [LEFT CLICK / E] SHOOT  |  [X] DROP");
                }
            }

            if (Time.frameCount <= pickupFrame) return;

            if (Input.GetMouseButtonDown(1) || Input.GetKeyDown(KeyCode.X))
            {
                DropBall();
                return;
            }

            if (Input.GetMouseButtonDown(0) || Input.GetKeyDown(KeyCode.E))
            {
                ShootBall(aimedHoop, hoopDist);
            }
        }

        private BasketballHoopTarget FindAimedHoop(out float bestDistance)
        {
            bestDistance = float.MaxValue;
            if (holderRoot == null) return null;

            Vector3 origin = holderCam != null ? holderCam.transform.position : holderRoot.position + Vector3.up * 1.5f;
            Vector3 lookDir = holderCam != null ? holderCam.transform.forward : holderRoot.forward;
            lookDir.y = 0f;
            if (lookDir.sqrMagnitude < 0.001f) lookDir = holderRoot.forward;
            lookDir.Normalize();

            BasketballHoopTarget[] hoops = FindObjectsByType<BasketballHoopTarget>(FindObjectsSortMode.None);
            BasketballHoopTarget best = null;
            float bestScore = float.MinValue;

            for (int i = 0; i < hoops.Length; i++)
            {
                BasketballHoopTarget h = hoops[i];
                if (h == null || !h.gameObject.activeInHierarchy) continue;
                Vector3 rimPos = h.GetRimWorldPosition();
                Vector3 flat = rimPos - origin;
                flat.y = 0f;
                float dist = flat.magnitude;
                if (dist > 22f || dist < 0.5f) continue;

                float dot = Vector3.Dot(lookDir, flat.normalized);
                if (dot < 0.25f) continue;

                float score = dot * 12f - dist * 0.28f;
                if (score > bestScore)
                {
                    bestScore = score;
                    best = h;
                    bestDistance = dist;
                }
            }

            return best;
        }

        private void ShootBall(BasketballHoopTarget hoop, float dist)
        {
            ActiveHeldBall = null;
            JumpShotPoseTimer = 0.52f;

            Vector3 fwd = holderCam != null ? holderCam.transform.forward : holderRoot.forward;
            Vector3 releasePos = holderRoot.position + Vector3.up * 1.92f + holderRoot.forward * 0.55f;
            transform.position = releasePos;
            spinAxis = Vector3.Cross(Vector3.up, fwd).normalized;
            if (spinAxis.sqrMagnitude < 0.01f) spinAxis = Vector3.right;

            PlayLocalSfx(bounceClip, 0.55f, 1.32f);

            if (hoop != null)
            {
                targetHoop = hoop;
                pendingShotPoints = dist > 6.6f ? 3 : 2;
                pendingShotType = dist > 6.6f ? "3-POINTER" : (dist < 2.6f ? "LAYUP" : "JUMP SHOT");

                arcStart = releasePos;
                arcEnd = hoop.GetRimWorldPosition() + Vector3.up * 0.14f;
                arcPeakY = Mathf.Max(arcStart.y, arcEnd.y) + Mathf.Clamp(1.15f + dist * 0.16f, 1.25f, 3.4f);
                arcDuration = Mathf.Clamp(0.56f + dist * 0.055f, 0.62f, 1.38f);
                arcElapsed = 0f;
                state = BallState.FlyingToRim;
            }
            else
            {
                // Free-aimed pass / throw in look direction
                targetHoop = null;
                madeShotStreak = 0;
                Vector3 dir = (fwd + Vector3.up * 0.48f).normalized;
                ballVelocity = dir * 11.5f;
                bouncesRemaining = 3;
                state = BallState.FreeArc;
            }

            if (HUDManager.Instance != null) HUDManager.Instance.HideInteractionPrompt();
        }

        private void UpdateArcToRim()
        {
            arcElapsed += Time.deltaTime;
            float t = Mathf.Clamp01(arcElapsed / Mathf.Max(0.2f, arcDuration));

            // Smooth true parabolic jump-shot arc through apex into the exact center of the ring!
            Vector3 pos = Vector3.Lerp(arcStart, arcEnd, t);
            float baseLinearY = Mathf.Lerp(arcStart.y, arcEnd.y, t);
            float extraApex = Mathf.Max(0.45f, arcPeakY - Mathf.Lerp(arcStart.y, arcEnd.y, 0.5f));
            pos.y = baseLinearY + 4f * extraApex * t * (1f - t);
            transform.position = pos;
            transform.Rotate(spinAxis, -520f * Time.deltaTime, Space.World);

            if (t >= 1f)
            {
                OnEnterRing();
            }
        }

        private void OnEnterRing()
        {
            madeShotStreak++;
            bool isCleanSwish = Random.value < 0.72f;
            PlayLocalSfx(isCleanSwish ? swishClip : rimSwishClip, 1.0f, Random.Range(0.96f, 1.05f));

            if (AudioManager.Instance != null) AudioManager.Instance.PlayQuizCorrect();

            if (targetHoop != null)
            {
                targetHoop.OnBasketScored(pendingShotPoints);
            }

            int bonusPts = pendingShotPoints == 3 ? 35 : 20;
            if (ScoreManager.Instance != null)
            {
                ScoreManager.Instance.AddScore(bonusPts, $"School Gym {pendingShotType}!");
            }

            if (HUDManager.Instance != null)
            {
                string style = isCleanSwish ? "SWISH!" : "BANK SHOT!";
                string streakTag = madeShotStreak >= 2 ? $"  •  STREAK x{madeShotStreak}!" : "";
                HUDManager.Instance.ShowSafetyTip(
                    $"{style} {pendingShotType}! (+{pendingShotPoints} COURT / +{bonusPts} PTS)",
                    $"Nothing but net! Live Gymnasium Scoreboard updated!{streakTag}",
                    false
                );
            }

            // Drop cleanly straight down through the net onto the hardwood floor!
            Vector3 gentleOut = targetHoop != null ? targetHoop.courtForward * 0.9f : Vector3.zero;
            ballVelocity = new Vector3(gentleOut.x, -3.2f, gentleOut.z);
            bouncesRemaining = 3;
            state = BallState.DroppingThroughNet;
        }

        private void UpdateFreeBouncePhysics()
        {
            ballVelocity.y -= 16.5f * Time.deltaTime;
            Vector3 nextPos = transform.position + ballVelocity * Time.deltaTime;
            transform.Rotate(spinAxis, -260f * Time.deltaTime, Space.World);

            if (nextPos.y <= courtFloorY)
            {
                nextPos.y = courtFloorY;
                if (bouncesRemaining > 0 && Mathf.Abs(ballVelocity.y) > 1.25f)
                {
                    ballVelocity.y = -ballVelocity.y * 0.56f;
                    ballVelocity.x *= 0.72f;
                    ballVelocity.z *= 0.72f;
                    bouncesRemaining--;
                    state = BallState.BouncingOnCourt;
                    PlayLocalSfx(bounceClip, Mathf.Clamp01(0.35f + bouncesRemaining * 0.18f), Random.Range(0.95f, 1.06f));
                }
                else
                {
                    ballVelocity = Vector3.zero;
                    state = BallState.Idle;
                    SetDecorVisible(true);
                }
            }

            transform.position = nextPos;
        }

        public void DropBall()
        {
            if (ActiveHeldBall == this) ActiveHeldBall = null;
            if (holderRoot != null)
            {
                transform.position = new Vector3(
                    holderRoot.position.x + holderRoot.forward.x * 0.85f,
                    Mathf.Max(courtFloorY + 0.55f, holderRoot.position.y + 0.65f),
                    holderRoot.position.z + holderRoot.forward.z * 0.85f
                );
            }
            ballVelocity = new Vector3(0f, -1.8f, 0f);
            bouncesRemaining = 2;
            state = BallState.BouncingOnCourt;
            if (HUDManager.Instance != null) HUDManager.Instance.HideInteractionPrompt();
        }

        private void SetDecorVisible(bool visible)
        {
            if (pickupBeacon != null) pickupBeacon.SetActive(visible);
            if (worldLabel != null) worldLabel.SetActive(visible);
        }

        private void PlayLocalSfx(AudioClip clip, float vol, float pitch)
        {
            if (localAudio == null || clip == null) return;
            localAudio.pitch = pitch;
            localAudio.PlayOneShot(clip, vol);
        }

        private static void EnsureProceduralClips()
        {
            if (bounceClip != null) return;
            const int sr = 22050;

            // 1. Hollow rubber-on-hardwood basketball bounce
            int bLen = (int)(sr * 0.16f);
            float[] bData = new float[bLen];
            float ph = 0f;
            for (int i = 0; i < bLen; i++)
            {
                float t = i / (float)sr;
                float env = Mathf.Exp(-t * 28f);
                float freq = 135f * Mathf.Exp(-t * 14f) + 64f;
                ph += 2f * Mathf.PI * freq / sr;
                bData[i] = Mathf.Clamp(Mathf.Sin(ph) * env * 0.92f, -1f, 1f);
            }
            bounceClip = AudioClip.Create("SFX_BasketBounce", bLen, 1, sr, false);
            bounceClip.SetData(bData, 0);

            // 2. Crisp nylon net swish
            int sLen = (int)(sr * 0.34f);
            float[] sData = new float[sLen];
            System.Random rng = new System.Random(101);
            float prev = 0f;
            for (int i = 0; i < sLen; i++)
            {
                float t = i / (float)sr;
                float env = Mathf.Sin(Mathf.Clamp01(t / 0.11f) * Mathf.PI * 0.5f) * Mathf.Exp(-Mathf.Max(0f, t - 0.08f) * 12f);
                float n = (float)(rng.NextDouble() * 2.0 - 1.0);
                float hp = n - 0.65f * prev;
                prev = n;
                sData[i] = Mathf.Clamp(hp * env * 0.82f, -1f, 1f);
            }
            swishClip = AudioClip.Create("SFX_BasketSwish", sLen, 1, sr, false);
            swishClip.SetData(sData, 0);

            // 3. Rim clink + net swish
            int rLen = (int)(sr * 0.42f);
            float[] rData = new float[rLen];
            prev = 0f;
            for (int i = 0; i < rLen; i++)
            {
                float t = i / (float)sr;
                float clinkEnv = Mathf.Exp(-t * 22f);
                float clink = (Mathf.Sin(2f * Mathf.PI * 690f * t) * 0.55f + Mathf.Sin(2f * Mathf.PI * 1180f * t) * 0.35f) * clinkEnv;
                float swT = Mathf.Max(0f, t - 0.08f);
                float swEnv = t > 0.08f ? Mathf.Sin(Mathf.Clamp01(swT / 0.09f) * Mathf.PI * 0.5f) * Mathf.Exp(-Mathf.Max(0f, swT - 0.07f) * 12f) : 0f;
                float n = (float)(rng.NextDouble() * 2.0 - 1.0);
                float hp = n - 0.65f * prev;
                prev = n;
                rData[i] = Mathf.Clamp(clink * 0.65f + hp * swEnv * 0.78f, -1f, 1f);
            }
            rimSwishClip = AudioClip.Create("SFX_BasketRimSwish", rLen, 1, sr, false);
            rimSwishClip.SetData(rData, 0);
        }
    }
}
