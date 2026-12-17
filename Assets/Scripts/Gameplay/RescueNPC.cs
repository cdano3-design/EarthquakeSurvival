using UnityEngine;

namespace EarthquakeSurvival
{
    public enum NPCState
    {
        Waiting,
        Following,
        Carried,
        Rescued
    }

    /// <summary>
    /// Expressive rescuable community NPC that waves for help, walks & jogs smoothly behind the player
    /// with articulated knee/elbow stride animation, and performs full realistic kneeling
    /// DROP, COVER, AND HOLD ON during any earthquake/aftershock OR whenever the player performs
    /// Drop-Cover-Hold ([C]/[E]) nearby or while escorting them!
    /// </summary>
    public class RescueNPC : Interactable
    {
        [Header("NPC Identity")]
        public string npcName = "Community Resident";
        public bool requiresCarry;
        [TextArea(2, 3)]
        public string rescueDialogue = "Thank you! Please lead the way to the Evacuation Center safely!";
        [TextArea(2, 3)]
        public string safetyReminder = "Stay calm, move away from damaged structures, and watch for aftershocks.";

        [Header("Movement Settings")]
        public float followSpeed = 6.4f;
        public float catchUpSprintSpeed = 9.8f;
        public float followStopDistance = 2.1f;
        public float turnSpeed = 9.0f;
        public int rescueScore = 150;

        [Header("Visual Parts")]
        public Transform bodyRoot;
        public Transform head;
        public Transform leftLeg;
        public Transform rightLeg;
        public Transform leftArm;
        public Transform rightArm;
        public Renderer statusMarkerRenderer;
        public Transform statusMarkerTransform;
        public Renderer minimapDotRenderer;
        public TextMesh overheadLabel;

        private Transform leftElbow;
        private Transform rightElbow;
        private Transform leftKnee;
        private Transform rightKnee;

        private NPCState state = NPCState.Waiting;
        private PlayerController playerController;
        private Transform playerTransform;
        private Transform followTarget;
        private Vector3 rescuedDestination;
        private Vector3 initialBodyLocalPos;
        private float walkCycleTime;
        private float idlePhase;
        private float crouchBlend;
        private float dropHoldTailTimer;
        private bool lastDropWasAftershock;
        private float stuckFarTimer;
        private float smoothedMoveSpeed;
        private bool isWalkingNow;
        private Material markerMatInstance;
        private Material minimapMatInstance;

        public NPCState State => state;
        public bool IsRescued => state == NPCState.Rescued;

        private void Start()
        {
            promptMessage = requiresCarry ? $"Help & Escort {npcName} to Safety" : $"Rescue & Guide {npcName} to Safety";
            idlePhase = Random.Range(0f, 10f);
            if (bodyRoot != null) initialBodyLocalPos = bodyRoot.localPosition;

            // Locate articulated ElbowPivot & KneePivot children for realistic walking & kneeling!
            if (leftArm != null) leftElbow = leftArm.Find("ElbowPivot");
            if (rightArm != null) rightElbow = rightArm.Find("ElbowPivot");
            if (leftLeg != null) leftKnee = leftLeg.Find("KneePivot");
            if (rightLeg != null) rightKnee = rightLeg.Find("KneePivot");

            if (statusMarkerRenderer != null) markerMatInstance = statusMarkerRenderer.material;
            if (minimapDotRenderer != null) minimapMatInstance = minimapDotRenderer.material;
            UpdateMarkerVisual();

            playerController = FindFirstObjectByType<PlayerController>();
            if (playerController != null) playerTransform = playerController.transform;

            // Ensure strictly grounded on real floor/terrain from frame 1 (never floating above!)
            Vector3 p = transform.position;
            p.y = CharacterWalkUtility.SampleSafeGroundY(p, p.y, transform, 1f);
            transform.position = p;
        }

        private void Update()
        {
            if (GameManager.Instance != null && !GameManager.Instance.IsGameplayActive) return;

            AnimateMarker();
            isWalkingNow = false;

            if (state == NPCState.Carried)
            {
                if (leftLeg != null) leftLeg.localRotation = Quaternion.Euler(-45f, 0f, 0f);
                if (rightLeg != null) rightLeg.localRotation = Quaternion.Euler(-45f, 0f, 0f);
                if (leftKnee != null) leftKnee.localRotation = Quaternion.Euler(55f, 0f, 0f);
                if (rightKnee != null) rightKnee.localRotation = Quaternion.Euler(55f, 0f, 0f);
                if (leftArm != null) leftArm.localRotation = Quaternion.Euler(-35f, 0f, 12f);
                if (rightArm != null) rightArm.localRotation = Quaternion.Euler(-35f, 0f, -12f);
                UpdateLabelText(false);
                return;
            }

            bool quakeNow = CharacterWalkUtility.IsEarthquakeOrAftershockActive(out bool isAftershock);
            if (quakeNow)
            {
                dropHoldTailTimer = 0.85f;
                lastDropWasAftershock = isAftershock;
            }
            else if (dropHoldTailTimer > 0f)
            {
                dropHoldTailTimer -= Time.deltaTime;
            }

            bool playerCoveringNow = playerController != null && playerController.IsTakingCover;
            bool nearPlayer = playerTransform != null && Vector3.Distance(transform.position, playerTransform.position) < 24f;
            bool mirrorPlayerDrill = playerCoveringNow && (state == NPCState.Following || nearPlayer);

            SquadCommandMode squadCmd = SquadCommandSystem.Instance != null
                ? SquadCommandSystem.Instance.CurrentCommand
                : SquadCommandMode.FollowMe;
            bool squadOrderedDuck = squadCmd == SquadCommandMode.DropCoverHold && (state == NPCState.Following || nearPlayer);
            bool squadOrderedHold = squadCmd == SquadCommandMode.HoldSafePosition && state == NPCState.Following;

            bool shouldDropCover = quakeNow || dropHoldTailTimer > 0f || mirrorPlayerDrill || squadOrderedDuck;

            if (shouldDropCover)
            {
                UpdateDropCoverPosture(true, quakeNow || dropHoldTailTimer > 0f);
                UpdateLabelText(true, false, lastDropWasAftershock && (quakeNow || dropHoldTailTimer > 0f));
                return;
            }

            UpdateDropCoverPosture(false, false);

            if (crouchBlend < 0.25f)
            {
                if (state == NPCState.Following && followTarget != null && !squadOrderedHold)
                {
                    // Organized staggered evacuation formation behind player — zero stacking or floating!
                    var allNpcs = MissionManager.Instance != null ? MissionManager.Instance.rescueNPCs : null;
                    Vector3 squadTarget = CharacterWalkUtility.ComputeSquadFollowTarget(this, followTarget, allNpcs);

                    // Catch-up failsafe if trapped far behind a wall corner
                    float rawDist = Vector3.Distance(transform.position, followTarget.position);
                    if (rawDist > 22f)
                    {
                        stuckFarTimer += Time.deltaTime;
                        if (stuckFarTimer > 2.2f)
                        {
                            stuckFarTimer = 0f;
                            Vector3 catchPos = squadTarget;
                            catchPos.y = CharacterWalkUtility.SampleSafeGroundY(catchPos, followTarget.position.y, transform, 1f);
                            transform.position = catchPos;
                        }
                    }
                    else
                    {
                        stuckFarTimer = 0f;
                    }

                    isWalkingNow = MoveToward(squadTarget, 0.55f, true);
                }
                else if (state == NPCState.Rescued)
                {
                    isWalkingNow = MoveToward(rescuedDestination, 0.35f, false);
                }
                else
                {
                    // Keep standing characters smoothly grounded on ramps/floors
                    Vector3 p = transform.position;
                    p.y = CharacterWalkUtility.SampleSafeGroundY(p, p.y, transform, Time.deltaTime);
                    transform.position = p;
                }

                if (!isWalkingNow)
                {
                    smoothedMoveSpeed = Mathf.MoveTowards(smoothedMoveSpeed, 0f, Time.deltaTime * 14f);
                    AnimateExpressiveIdle();
                }
            }

            UpdateLabelText(false, squadOrderedHold);
        }

        private void UpdateLabelText(bool isDroppingCover, bool isHoldingPosition = false, bool isAftershock = false)
        {
            if (overheadLabel == null) return;
            if (isDroppingCover)
            {
                overheadLabel.text = isAftershock
                    ? $"{npcName}\n[AFTERSHOCK — DROP, COVER & HOLD!]"
                    : $"{npcName}\n[DROP, COVER & HOLD ON!]";
                overheadLabel.color = isAftershock ? new Color(1f, 0.84f, 0.24f) : new Color(0.35f, 1f, 0.58f);
                return;
            }

            if (state == NPCState.Rescued)
            {
                overheadLabel.text = $"{npcName}\n(SAFE!)";
                overheadLabel.color = new Color(0.40f, 1f, 0.65f);
            }
            else if (state == NPCState.Carried)
            {
                overheadLabel.text = $"{npcName}\n[BEING CARRIED TO SAFETY]";
                overheadLabel.color = new Color(0.45f, 0.96f, 1f);
            }
            else if (state == NPCState.Following)
            {
                if (isHoldingPosition)
                {
                    overheadLabel.text = $"{npcName}\n[HOLDING SAFE POSITION]";
                    overheadLabel.color = new Color(1f, 0.86f, 0.35f);
                }
                else
                {
                    overheadLabel.text = $"{npcName}\n\"Following you!\"";
                    overheadLabel.color = new Color(0.45f, 0.88f, 1f);
                }
            }
            else
            {
                if (SchoolFlagCeremonyController.IsFlagCeremonyActive)
                {
                    overheadLabel.text = $"{npcName}\n[Lupang Hinirang — Hand Over Heart]";
                    overheadLabel.color = new Color(1f, 0.92f, 0.42f);
                    return;
                }

                bool evacActive = MissionManager.Instance != null &&
                                  MissionManager.Instance.CurrentMission >= MissionPhase.Mission3_Evacuation;
                bool playerNear = playerTransform != null &&
                                  Vector3.Distance(transform.position, playerTransform.position) < 18f;
                string callTxt = requiresCarry ? "\"Please carry me to safety!\"" : "\"Help! Press [E] to guide me!\"";
                overheadLabel.text = (evacActive && playerNear) ? $"{npcName}\n{callTxt}" : npcName;
                overheadLabel.color = (evacActive && playerNear) ? new Color(1f, 0.90f, 0.35f) : Color.white;
            }
        }

        private void UpdateDropCoverPosture(bool dropping, bool activelyShaking)
        {
            crouchBlend = Mathf.MoveTowards(crouchBlend, dropping ? 1f : 0f, Time.deltaTime * 6.5f);

            if (crouchBlend > 0.02f)
            {
                CharacterWalkUtility.ApplyDropCoverHoldPose(
                    crouchBlend,
                    activelyShaking,
                    idlePhase,
                    initialBodyLocalPos,
                    bodyRoot,
                    head,
                    leftLeg,
                    rightLeg,
                    leftKnee,
                    rightKnee,
                    leftArm,
                    rightArm,
                    leftElbow,
                    rightElbow,
                    Time.deltaTime
                );
                return;
            }

            float breathe = isWalkingNow ? Mathf.Abs(Mathf.Sin(walkCycleTime)) * 0.055f : Mathf.Sin(Time.time * 2.2f + idlePhase) * 0.016f;
            if (bodyRoot != null)
            {
                bodyRoot.localPosition = Vector3.Lerp(bodyRoot.localPosition, initialBodyLocalPos + new Vector3(0f, breathe, 0f), Time.deltaTime * 10f);
                float forwardLean = isWalkingNow ? 7f : 0f;
                bodyRoot.localRotation = Quaternion.Slerp(bodyRoot.localRotation, Quaternion.Euler(forwardLean, 0f, 0f), Time.deltaTime * 10f);
            }
        }

        private void AnimateExpressiveIdle()
        {
            if (crouchBlend > 0.05f) return;

            if (state == NPCState.Waiting && SchoolFlagCeremonyController.IsFlagCeremonyActive)
            {
                if (SchoolFlagCeremonyController.Instance != null)
                {
                    Vector3 flagPos = SchoolFlagCeremonyController.Instance.GetNearestFlagTarget(transform.position);
                    Vector3 toFlag = flagPos - transform.position;
                    toFlag.y = 0f;
                    if (toFlag.sqrMagnitude > 0.05f)
                    {
                        transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(toFlag.normalized), Time.deltaTime * 5.5f);
                    }
                }
                CharacterWalkUtility.ApplyNationalAnthemSalutePose(
                    idlePhase,
                    initialBodyLocalPos,
                    bodyRoot,
                    head,
                    leftLeg,
                    rightLeg,
                    leftKnee,
                    rightKnee,
                    leftArm,
                    rightArm,
                    leftElbow,
                    rightElbow,
                    Time.deltaTime
                );
                return;
            }

            bool evacActive = MissionManager.Instance != null &&
                              MissionManager.Instance.CurrentMission >= MissionPhase.Mission3_Evacuation;
            float distToPlayer = playerTransform != null
                ? Vector3.Distance(transform.position, playerTransform.position)
                : 999f;

            if (playerTransform != null && distToPlayer < 16f)
            {
                Vector3 dir = playerTransform.position - transform.position;
                dir.y = 0f;
                if (dir.sqrMagnitude > 0.05f)
                {
                    transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(dir.normalized), Time.deltaTime * 5f);
                }
            }

            Quaternion zero = Quaternion.identity;
            if (leftLeg != null) leftLeg.localRotation = Quaternion.Slerp(leftLeg.localRotation, zero, Time.deltaTime * 8f);
            if (rightLeg != null) rightLeg.localRotation = Quaternion.Slerp(rightLeg.localRotation, zero, Time.deltaTime * 8f);
            if (leftKnee != null) leftKnee.localRotation = Quaternion.Slerp(leftKnee.localRotation, zero, Time.deltaTime * 8f);
            if (rightKnee != null) rightKnee.localRotation = Quaternion.Slerp(rightKnee.localRotation, zero, Time.deltaTime * 8f);
            if (leftArm != null) leftArm.localRotation = Quaternion.Slerp(leftArm.localRotation, Quaternion.Euler(0f, 0f, 6f), Time.deltaTime * 6f);
            if (leftElbow != null) leftElbow.localRotation = Quaternion.Slerp(leftElbow.localRotation, Quaternion.Euler(-12f, 0f, 0f), Time.deltaTime * 6f);

            bool wavingForHelp = state == NPCState.Waiting && evacActive && distToPlayer < 18f;
            if (rightArm != null)
            {
                Quaternion targetArm = wavingForHelp
                    ? Quaternion.Euler(-150f, 0f, -18f + Mathf.Sin(Time.time * 8.5f + idlePhase) * 24f)
                    : Quaternion.Euler(0f, 0f, -6f);
                rightArm.localRotation = Quaternion.Slerp(rightArm.localRotation, targetArm, Time.deltaTime * 7f);
            }
            if (rightElbow != null)
            {
                Quaternion targetElbow = wavingForHelp
                    ? Quaternion.Euler(-22f, 0f, Mathf.Sin(Time.time * 8.5f + idlePhase) * 14f)
                    : Quaternion.Euler(-12f, 0f, 0f);
                rightElbow.localRotation = Quaternion.Slerp(rightElbow.localRotation, targetElbow, Time.deltaTime * 7f);
            }

            if (head != null)
            {
                float yaw = wavingForHelp ? 0f : Mathf.Sin(Time.time * 1.1f + idlePhase) * 14f;
                head.localRotation = Quaternion.Slerp(head.localRotation, Quaternion.Euler(0f, yaw, 0f), Time.deltaTime * 4f);
            }
        }

        private bool MoveToward(Vector3 targetPos, float stopDist, bool allowCatchUp)
        {
            Vector3 flatTarget = new Vector3(targetPos.x, transform.position.y, targetPos.z);
            Vector3 delta = flatTarget - transform.position;
            float dist = delta.magnitude;

            if (dist > stopDist)
            {
                // Steer smoothly around walls, cars, benches, and pillars!
                Vector3 desiredDir = delta.normalized;
                Vector3 steeredDir = CharacterWalkUtility.ComputeSteeredDirection(transform.position, desiredDir, transform, 1.55f);

                // Smooth speed transition: natural walk close to player, brisk jog to catch up!
                float targetSpeed = (allowCatchUp && dist > 3.6f) ? catchUpSprintSpeed : followSpeed;
                if (dist < stopDist + 1.1f) targetSpeed *= Mathf.Clamp01((dist - stopDist) / 1.1f + 0.35f);
                smoothedMoveSpeed = Mathf.Lerp(smoothedMoveSpeed, targetSpeed, Time.deltaTime * 9f);

                float step = Mathf.Min(smoothedMoveSpeed * Time.deltaTime, dist - stopDist + 0.05f);
                Vector3 nextPos = transform.position + steeredDir * step;

                // Bulletproof ground sampling: NEVER climbs onto roofs/cars/tables/NPCs, always drops cleanly to ground!
                nextPos.y = CharacterWalkUtility.SampleSafeGroundY(nextPos, transform.position.y, transform, Time.deltaTime);
                transform.position = nextPos;

                if (steeredDir.sqrMagnitude > 0.001f)
                {
                    Quaternion targetRot = Quaternion.LookRotation(steeredDir, Vector3.up);
                    transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, Time.deltaTime * turnSpeed);
                }

                AnimateWalkCycle(smoothedMoveSpeed);
                return true;
            }
            return false;
        }

        private void AnimateWalkCycle(float speed)
        {
            CharacterWalkUtility.ApplyRealisticWalkPose(
                ref walkCycleTime,
                speed,
                Time.deltaTime,
                initialBodyLocalPos,
                bodyRoot,
                head,
                leftLeg,
                rightLeg,
                leftKnee,
                rightKnee,
                leftArm,
                rightArm,
                leftElbow,
                rightElbow
            );
        }

        private void AnimateMarker()
        {
            if (statusMarkerTransform == null) return;
            statusMarkerTransform.Rotate(Vector3.up, 70f * Time.deltaTime, Space.World);
            Vector3 pos = statusMarkerTransform.localPosition;
            pos.y = 2.45f + Mathf.Sin(Time.time * 3.5f) * 0.12f;
            statusMarkerTransform.localPosition = pos;
        }

        private void UpdateMarkerVisual()
        {
            Color c = state == NPCState.Waiting
                ? new Color(1f, 0.78f, 0.12f)
                : state == NPCState.Following
                    ? new Color(0.18f, 0.72f, 1f)
                    : new Color(0.16f, 0.86f, 0.42f);

            if (markerMatInstance != null)
            {
                markerMatInstance.color = c;
                if (markerMatInstance.HasProperty("_BaseColor")) markerMatInstance.SetColor("_BaseColor", c);
                if (markerMatInstance.HasProperty("_EmissionColor"))
                {
                    markerMatInstance.EnableKeyword("_EMISSION");
                    markerMatInstance.SetColor("_EmissionColor", c * 0.6f);
                }
            }

            if (minimapDotRenderer != null)
            {
                bool showDot = state != NPCState.Rescued;
                minimapDotRenderer.gameObject.SetActive(showDot);
                if (showDot && minimapMatInstance != null)
                {
                    minimapMatInstance.color = c;
                    if (minimapMatInstance.HasProperty("_BaseColor")) minimapMatInstance.SetColor("_BaseColor", c);
                    if (minimapMatInstance.HasProperty("_EmissionColor"))
                    {
                        minimapMatInstance.EnableKeyword("_EMISSION");
                        minimapMatInstance.SetColor("_EmissionColor", c * 1.4f);
                    }
                }
            }
        }

        public override bool CanInteract(GameObject interactor)
        {
            if (state != NPCState.Waiting) return false;
            if (MissionManager.Instance != null && MissionManager.Instance.CurrentMission < MissionPhase.Mission3_Evacuation)
                return false;
            return base.CanInteract(interactor);
        }

        public override void Interact(GameObject interactor)
        {
            if (state != NPCState.Waiting) return;

            // Every rescued resident (including elderly & children!) walks closely behind you on the ground
            // in an organized evacuation squad formation — never floating above or blocking multi-rescues!
            state = NPCState.Following;
            followTarget = interactor != null ? interactor.transform : playerTransform;
            UpdateMarkerVisual();

            if (AudioManager.Instance != null) AudioManager.Instance.PlayUIClick();
            if (PlayerVitalsAndTriageSystem.Instance != null)
            {
                PlayerVitalsAndTriageSystem.Instance.ShowRadialProgress($"ESCORTING {npcName.ToUpper()}...", 0.70f);
            }

            if (HUDManager.Instance != null)
            {
                HUDManager.Instance.ShowSafetyTip(
                    $"RESCUING {npcName.ToUpper()} — WALKING WITH YOU!",
                    $"{rescueDialogue} ({safetyReminder}) Tip: Press [G] anytime to order FOLLOW ME / DROP, COVER & HOLD / HOLD POSITION!",
                    false
                );
            }

            if (MissionManager.Instance != null) MissionManager.Instance.OnNPCFollowing(this);
        }

        public void OnPickedUpByPlayer(Transform anchor)
        {
            state = NPCState.Carried;
            followTarget = null;
            transform.SetParent(anchor, false);
            transform.localPosition = Vector3.zero;
            transform.localRotation = Quaternion.identity;
            Collider col = GetComponent<Collider>();
            if (col != null) col.enabled = false;
            UpdateMarkerVisual();
            if (MissionManager.Instance != null) MissionManager.Instance.OnNPCFollowing(this);
        }

        public void OnSetDownByPlayer(Vector3 worldPos)
        {
            transform.SetParent(null, true);
            transform.position = worldPos;
            transform.rotation = Quaternion.identity;
            Collider col = GetComponent<Collider>();
            if (col != null) col.enabled = true;
            if (state == NPCState.Carried)
            {
                state = NPCState.Waiting;
                UpdateMarkerVisual();
            }
        }

        public void MarkRescued(Vector3 assemblyPosition)
        {
            if (state == NPCState.Rescued) return;

            state = NPCState.Rescued;
            followTarget = null;
            rescuedDestination = assemblyPosition;
            UpdateMarkerVisual();

            if (AudioManager.Instance != null) AudioManager.Instance.PlayNPCSaved();

            if (ScoreManager.Instance != null)
            {
                ScoreManager.Instance.AddScore(rescueScore, $"Rescued {npcName}");
                ScoreManager.Instance.RecordNPCRescued();
            }

            if (HUDManager.Instance != null)
            {
                HUDManager.Instance.ShowSafetyTip(
                    "COMMUNITY RESCUE!",
                    $"{npcName} safely reached the Evacuation Center! Helping vulnerable community members saves lives.",
                    false
                );
            }

            if (MissionManager.Instance != null) MissionManager.Instance.OnNPCRescued(this);
        }
    }
}
