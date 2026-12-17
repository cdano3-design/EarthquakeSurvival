using UnityEngine;

namespace EarthquakeSurvival
{
    public enum CrowdBehaviorMode
    {
        FamilyIndoor,
        PedestrianPatrol,
        SchoolGroup,
        EvacCenterStaff
    }

    /// <summary>
    /// Lifelike animated community NPC (family member, pedestrian, student, or DRRM staff)
    /// featuring natural articulated walking (real knee & elbow bends) and TRUE kneeling
    /// DROP, COVER, AND HOLD ON posture during earthquakes, aftershocks, or nearby player drills!
    /// </summary>
    public class CommunityCitizenNPC : MonoBehaviour
    {
        [Header("Identity & Role")]
        public string citizenName = "Resident";
        public CrowdBehaviorMode behaviorMode = CrowdBehaviorMode.PedestrianPatrol;

        [Header("Movement & Cover Targets")]
        public Transform coverSpot;
        public Transform evacuationSpot;
        public Vector3 patrolPointA;
        public Vector3 patrolPointB;
        public float walkSpeed = 3.2f;
        public float runSpeed = 5.4f;

        [Header("Animated Body Rig")]
        public Transform bodyRoot;
        public Transform head;
        public Transform leftLeg;
        public Transform rightLeg;
        public Transform leftArm;
        public Transform rightArm;
        public TextMesh overheadLabel;

        private Transform leftElbow;
        private Transform rightElbow;
        private Transform leftKnee;
        private Transform rightKnee;

        private PlayerController playerController;
        private Transform playerTransform;
        private bool goingToB = true;
        private bool isDroppingCover;
        private bool isMoving;
        private bool evacuated;
        private float walkCycle;
        private float idlePhase;
        private float crouchBlend;
        private float dropHoldTailTimer;
        private bool lastDropWasAftershock;
        private Vector3 initialBodyLocalPos;
        private string defaultLabelText;

        private void Start()
        {
            if (bodyRoot != null) initialBodyLocalPos = bodyRoot.localPosition;
            if (overheadLabel != null) defaultLabelText = overheadLabel.text;
            idlePhase = Random.Range(0f, 10f);

            if (leftArm != null) leftElbow = leftArm.Find("ElbowPivot");
            if (rightArm != null) rightElbow = rightArm.Find("ElbowPivot");
            if (leftLeg != null) leftKnee = leftLeg.Find("KneePivot");
            if (rightLeg != null) rightKnee = rightLeg.Find("KneePivot");

            playerController = FindFirstObjectByType<PlayerController>();
            if (playerController != null) playerTransform = playerController.transform;
        }

        private void Update()
        {
            if (GameManager.Instance != null && !GameManager.Instance.IsGameplayActive) return;

            isMoving = false;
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

            bool playerNearbyDrill = playerController != null && playerController.IsTakingCover &&
                                     playerTransform != null && Vector3.Distance(transform.position, playerTransform.position) < 18f;

            bool shouldParticipateDropCover = quakeNow || dropHoldTailTimer > 0f || playerNearbyDrill;

            if (shouldParticipateDropCover)
            {
                HandleEarthquakeDropCover(quakeNow && !isAftershock);
            }
            else
            {
                isDroppingCover = false;
                HandleNormalBehavior();
            }

            UpdatePostureAndIdleAnimation(quakeNow || dropHoldTailTimer > 0f);
            UpdateOverheadLabel(shouldParticipateDropCover, lastDropWasAftershock && (quakeNow || dropHoldTailTimer > 0f));
        }

        private void HandleEarthquakeDropCover(bool isMainIndoorQuake)
        {
            // During the initial Main Earthquake ONLY, if a nearby indoor cover desk/table is within 4.5m,
            // duck quickly into it; during EVERY Aftershock (or when outdoors/evacuated), DROP IMMEDIATELY ON THE SPOT!
            if (isMainIndoorQuake && !evacuated && coverSpot != null && !isDroppingCover && behaviorMode != CrowdBehaviorMode.EvacCenterStaff)
            {
                Vector3 target = new Vector3(coverSpot.position.x, transform.position.y, coverSpot.position.z);
                float dist = Vector3.Distance(transform.position, target);
                if (dist > 0.55f && dist < 4.5f)
                {
                    MoveToward(target, runSpeed);
                    return;
                }
            }
            isDroppingCover = true;
        }

        private void HandleNormalBehavior()
        {
            if (SchoolFlagCeremonyController.IsFlagCeremonyActive)
            {
                FaceFlagDuringCeremony();
                return;
            }

            bool evacPhase = MissionManager.Instance != null &&
                             MissionManager.Instance.CurrentMission >= MissionPhase.Mission3_Evacuation;

            if (evacPhase && evacuationSpot != null && behaviorMode != CrowdBehaviorMode.EvacCenterStaff)
            {
                Vector3 target = new Vector3(evacuationSpot.position.x, transform.position.y, evacuationSpot.position.z);
                if (Vector3.Distance(transform.position, target) > 0.6f)
                {
                    MoveToward(target, walkSpeed * 1.25f);
                }
                else
                {
                    evacuated = true;
                    FacePlayerIfNearby(9f);
                }
                return;
            }

            if (behaviorMode == CrowdBehaviorMode.PedestrianPatrol)
            {
                Vector3 target = goingToB ? patrolPointB : patrolPointA;
                target.y = transform.position.y;
                if (Vector3.Distance(transform.position, target) > 0.4f)
                {
                    MoveToward(target, walkSpeed);
                }
                else
                {
                    goingToB = !goingToB;
                }
            }
            else
            {
                FacePlayerIfNearby(8f);
            }
        }

        private void FaceFlagDuringCeremony()
        {
            if (SchoolFlagCeremonyController.Instance == null) return;
            Vector3 flagPos = SchoolFlagCeremonyController.Instance.GetNearestFlagTarget(transform.position);
            Vector3 toFlag = flagPos - transform.position;
            toFlag.y = 0f;
            if (toFlag.sqrMagnitude > 0.05f)
            {
                Quaternion rot = Quaternion.LookRotation(toFlag.normalized, Vector3.up);
                transform.rotation = Quaternion.Slerp(transform.rotation, rot, Time.deltaTime * 5.5f);
            }
        }

        private void FacePlayerIfNearby(float maxDist)
        {
            if (playerTransform == null) return;
            Vector3 toPlayer = playerTransform.position - transform.position;
            toPlayer.y = 0f;
            if (toPlayer.sqrMagnitude > 0.1f && toPlayer.sqrMagnitude < maxDist * maxDist)
            {
                Quaternion rot = Quaternion.LookRotation(toPlayer.normalized, Vector3.up);
                transform.rotation = Quaternion.Slerp(transform.rotation, rot, Time.deltaTime * 3.5f);
            }
        }

        private void MoveToward(Vector3 targetPos, float speed)
        {
            Vector3 dir = targetPos - transform.position;
            dir.y = 0f;
            if (dir.sqrMagnitude < 0.001f) return;

            isMoving = true;
            Vector3 steered = CharacterWalkUtility.ComputeSteeredDirection(transform.position, dir.normalized, transform, 1.45f);
            Vector3 nextPos = transform.position + steered * (speed * Time.deltaTime);
            nextPos.y = CharacterWalkUtility.SampleSafeGroundY(nextPos, transform.position.y, transform, Time.deltaTime);
            transform.position = nextPos;

            Quaternion rot = Quaternion.LookRotation(steered, Vector3.up);
            transform.rotation = Quaternion.Slerp(transform.rotation, rot, Time.deltaTime * 7.5f);

            CharacterWalkUtility.ApplyRealisticWalkPose(
                ref walkCycle,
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

        private void UpdatePostureAndIdleAnimation(bool activelyShaking)
        {
            float targetBlend = isDroppingCover ? 1f : 0f;
            crouchBlend = Mathf.MoveTowards(crouchBlend, targetBlend, Time.deltaTime * 6.5f);

            if (isMoving && crouchBlend <= 0.04f) return;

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

            if (SchoolFlagCeremonyController.IsFlagCeremonyActive && !isMoving)
            {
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

            float t = Time.time + idlePhase;
            float breatheY = Mathf.Sin(t * 2.2f) * 0.016f;

            if (bodyRoot != null)
            {
                bodyRoot.localPosition = Vector3.Lerp(bodyRoot.localPosition, initialBodyLocalPos + new Vector3(0f, breatheY, 0f), Time.deltaTime * 10f);
                bodyRoot.localRotation = Quaternion.Slerp(bodyRoot.localRotation, Quaternion.identity, Time.deltaTime * 10f);
            }

            if (head != null)
            {
                float lookYaw = Mathf.Sin(t * 0.9f) * 16f;
                head.localRotation = Quaternion.Slerp(head.localRotation, Quaternion.Euler(0f, lookYaw, 0f), Time.deltaTime * 3.5f);
            }

            if (!isMoving)
            {
                Quaternion zero = Quaternion.identity;
                if (leftLeg != null) leftLeg.localRotation = Quaternion.Slerp(leftLeg.localRotation, zero, Time.deltaTime * 6f);
                if (rightLeg != null) rightLeg.localRotation = Quaternion.Slerp(rightLeg.localRotation, zero, Time.deltaTime * 6f);
                if (leftKnee != null) leftKnee.localRotation = Quaternion.Slerp(leftKnee.localRotation, zero, Time.deltaTime * 6f);
                if (rightKnee != null) rightKnee.localRotation = Quaternion.Slerp(rightKnee.localRotation, zero, Time.deltaTime * 6f);
                if (leftArm != null) leftArm.localRotation = Quaternion.Slerp(leftArm.localRotation, Quaternion.Euler(0f, 0f, 6f), Time.deltaTime * 5f);
                if (leftElbow != null) leftElbow.localRotation = Quaternion.Slerp(leftElbow.localRotation, Quaternion.Euler(-10f, 0f, 0f), Time.deltaTime * 5f);

                bool staffWave = behaviorMode == CrowdBehaviorMode.EvacCenterStaff &&
                                 playerTransform != null &&
                                 Vector3.Distance(transform.position, playerTransform.position) < 16f;
                if (rightArm != null)
                {
                    Quaternion rTarget = staffWave
                        ? Quaternion.Euler(-145f, 0f, -18f + Mathf.Sin(Time.time * 7f) * 18f)
                        : Quaternion.Euler(0f, 0f, -6f);
                    rightArm.localRotation = Quaternion.Slerp(rightArm.localRotation, rTarget, Time.deltaTime * 6f);
                }
                if (rightElbow != null)
                {
                    rightElbow.localRotation = Quaternion.Slerp(rightElbow.localRotation, Quaternion.Euler(-12f, 0f, 0f), Time.deltaTime * 6f);
                }
            }
        }

        private void UpdateOverheadLabel(bool droppingNow, bool isAftershock)
        {
            if (overheadLabel == null) return;
            if (isDroppingCover || droppingNow)
            {
                overheadLabel.text = isAftershock
                    ? $"{citizenName}\n[AFTERSHOCK — DROP, COVER & HOLD!]"
                    : $"{citizenName}\n[DROP, COVER & HOLD ON!]";
                overheadLabel.color = isAftershock ? new Color(1f, 0.84f, 0.24f) : new Color(0.32f, 1f, 0.58f);
            }
            else if (SchoolFlagCeremonyController.IsFlagCeremonyActive)
            {
                overheadLabel.text = $"{citizenName}\n[Lupang Hinirang — Hand Over Heart]";
                overheadLabel.color = new Color(1f, 0.92f, 0.42f);
            }
            else if (evacuated)
            {
                overheadLabel.text = $"{citizenName}\n(SAFE AT CENTER)";
                overheadLabel.color = new Color(0.45f, 0.96f, 0.72f);
            }
            else if (behaviorMode == CrowdBehaviorMode.FamilyIndoor &&
                     MissionManager.Instance != null &&
                     MissionManager.Instance.CurrentMission == MissionPhase.Mission1_Preparedness)
            {
                overheadLabel.text = $"{citizenName}\n\"Pack our emergency supplies!\"";
                overheadLabel.color = new Color(1f, 0.94f, 0.68f);
            }
            else if (!string.IsNullOrEmpty(defaultLabelText))
            {
                overheadLabel.text = defaultLabelText;
                overheadLabel.color = Color.white;
            }
        }
    }
}
