using UnityEngine;

namespace EarthquakeSurvival
{
    /// <summary>
    /// Panicking NPC who loses calm after the earthquake and runs toward a dangerous area
    /// (damaged building, fallen live wires, or tsunami coastline)!
    /// Player intercepts them and presses [E] to calm them down and redirect them safely (+200 pts)!
    /// </summary>
    public class PanickingNPC : Interactable
    {
        [Header("Identity & Danger Target")]
        public string citizenName = "Panicking Resident";
        public string dangerName = "Falling Debris Zone";
        public Vector3 dangerTargetPos;
        public Vector3 safeWaitOrigin;
        public Transform evacuationDestination;
        public float panicRunSpeed = 4.2f;
        public int calmBonusPoints = 200;

        [Header("Visual Rig")]
        public Transform bodyRoot;
        public Transform head;
        public Transform leftLeg;
        public Transform rightLeg;
        public Transform leftArm;
        public Transform rightArm;
        public GameObject panicAlertMarker;
        public GameObject minimapDot;
        public TextMesh overheadLabel;
        public AudioSource panicAudioSource;

        private Transform leftElbow;
        private Transform rightElbow;
        private Transform leftKnee;
        private Transform rightKnee;
        private Vector3 initialBodyLocalPos;
        private PlayerController playerController;
        private bool isCalmed;
        private bool isRunningTowardDanger = true;
        private float walkCycle;
        private float crouchBlend;
        private float dropHoldTailTimer;
        private bool lastDropWasAftershock;
        private float phaseSeed;
        private float screamTimer = 1.5f;
        private Transform playerTransform;

        public bool IsCalmed => isCalmed;

        private void Start()
        {
            safeWaitOrigin = transform.position;
            phaseSeed = Random.Range(0f, 10f);
            if (bodyRoot != null)
            {
                initialBodyLocalPos = bodyRoot.localPosition;
                if (head == null) head = bodyRoot.Find("HeadPivot");
            }
            if (leftArm != null) leftElbow = leftArm.Find("ElbowPivot");
            if (rightArm != null) rightElbow = rightArm.Find("ElbowPivot");
            if (leftLeg != null) leftKnee = leftLeg.Find("KneePivot");
            if (rightLeg != null) rightKnee = rightLeg.Find("KneePivot");

            playerController = FindFirstObjectByType<PlayerController>();
            if (playerController != null) playerTransform = playerController.transform;
            UpdateLabel();
        }

        private void Update()
        {
            if (GameManager.Instance != null && !GameManager.Instance.IsGameplayActive) return;

            bool outdoorPhase = MissionManager.Instance != null &&
                                MissionManager.Instance.CurrentMission >= MissionPhase.Mission3_Evacuation;

            if (panicAlertMarker != null) panicAlertMarker.SetActive(!isCalmed && outdoorPhase);
            if (minimapDot != null) minimapDot.SetActive(!isCalmed && outdoorPhase);

            // ALL characters (even panicking/calmed NPCs!) participate in DROP, COVER & HOLD ON during Earthquakes & Aftershocks!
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
            bool shouldDropCover = quakeNow || dropHoldTailTimer > 0f || playerNearbyDrill;

            crouchBlend = Mathf.MoveTowards(crouchBlend, shouldDropCover ? 1f : 0f, Time.deltaTime * 6.5f);
            if (shouldDropCover || crouchBlend > 0.02f)
            {
                CharacterWalkUtility.ApplyDropCoverHoldPose(
                    crouchBlend,
                    quakeNow || dropHoldTailTimer > 0f,
                    phaseSeed,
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
                if (overheadLabel != null)
                {
                    bool showAs = lastDropWasAftershock && (quakeNow || dropHoldTailTimer > 0f);
                    overheadLabel.text = showAs
                        ? $"{citizenName}\n[AFTERSHOCK — DROP, COVER & HOLD!]"
                        : $"{citizenName}\n[DROP, COVER & HOLD ON!]";
                    overheadLabel.color = showAs ? new Color(1f, 0.84f, 0.24f) : new Color(0.35f, 1f, 0.58f);
                }
                return;
            }

            if (bodyRoot != null)
            {
                bodyRoot.localPosition = Vector3.Lerp(bodyRoot.localPosition, initialBodyLocalPos, Time.deltaTime * 10f);
                bodyRoot.localRotation = Quaternion.Slerp(bodyRoot.localRotation, Quaternion.identity, Time.deltaTime * 10f);
            }
            UpdateLabel();

            if (!outdoorPhase) return;

            if (!isCalmed)
            {
                UpdatePanicRunning();
            }
            else if (evacuationDestination != null)
            {
                MoveCalmlyTo(evacuationDestination.position, 4.4f);
            }
        }

        private void UpdatePanicRunning()
        {
            // Only start running wildly once player is within 44m so they can witness and intercept!
            float playerDist = playerTransform != null ? Vector3.Distance(transform.position, playerTransform.position) : 999f;
            if (playerDist > 44f) return;

            Vector3 target = isRunningTowardDanger ? dangerTargetPos : safeWaitOrigin;
            target.y = transform.position.y;
            Vector3 delta = target - transform.position;
            delta.y = 0f;

            if (delta.magnitude > 2.2f)
            {
                Vector3 dir = CharacterWalkUtility.ComputeSteeredDirection(transform.position, delta.normalized, transform, 1.4f);
                Vector3 nextPos = transform.position + dir * (panicRunSpeed * Time.deltaTime);
                nextPos.y = CharacterWalkUtility.SampleSafeGroundY(nextPos, transform.position.y, transform, Time.deltaTime);
                transform.position = nextPos;
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(dir), Time.deltaTime * 8f);

                // Frantic sprinting legs + both arms waving wildly overhead in panic!
                walkCycle += Time.deltaTime * 13f;
                float legSwing = Mathf.Sin(walkCycle) * 38f;
                if (leftLeg != null) leftLeg.localRotation = Quaternion.Euler(legSwing, 0f, 0f);
                if (rightLeg != null) rightLeg.localRotation = Quaternion.Euler(-legSwing, 0f, 0f);
                if (leftArm != null) leftArm.localRotation = Quaternion.Euler(-150f + Mathf.Sin(walkCycle) * 22f, 0f, 18f);
                if (rightArm != null) rightArm.localRotation = Quaternion.Euler(-150f - Mathf.Sin(walkCycle) * 22f, 0f, -18f);
            }
            else
            {
                // Reached edge of danger — recoil back startled and warn player!
                if (isRunningTowardDanger && playerDist < 28f && HUDManager.Instance != null)
                {
                    HUDManager.Instance.ShowSafetyTip(
                        $"INTERCEPT PANICKING RESIDENT!",
                        $"{citizenName} almost ran straight into the {dangerName}! Chase them and press [E] to calm them down and redirect them to safety!",
                        true
                    );
                }
                isRunningTowardDanger = !isRunningTowardDanger;
            }

            // Periodic panic audio cue
            if (panicAudioSource != null && playerDist < 26f)
            {
                screamTimer -= Time.deltaTime;
                if (screamTimer <= 0f)
                {
                    screamTimer = Random.Range(5.5f, 8.5f);
                    if (!panicAudioSource.isPlaying) panicAudioSource.Play();
                }
            }
        }

        private void MoveCalmlyTo(Vector3 targetPos, float speed)
        {
            Vector3 flat = new Vector3(targetPos.x, transform.position.y, targetPos.z);
            Vector3 dir = flat - transform.position;
            dir.y = 0f;
            if (dir.magnitude > 0.7f)
            {
                Vector3 steered = CharacterWalkUtility.ComputeSteeredDirection(transform.position, dir.normalized, transform, 1.5f);
                Vector3 nextPos = transform.position + steered * (speed * Time.deltaTime);
                nextPos.y = CharacterWalkUtility.SampleSafeGroundY(nextPos, transform.position.y, transform, Time.deltaTime);
                transform.position = nextPos;
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(steered), Time.deltaTime * 7.5f);

                Transform lk = leftLeg != null ? leftLeg.Find("KneePivot") : null;
                Transform rk = rightLeg != null ? rightLeg.Find("KneePivot") : null;
                Transform le = leftArm != null ? leftArm.Find("ElbowPivot") : null;
                Transform re = rightArm != null ? rightArm.Find("ElbowPivot") : null;
                CharacterWalkUtility.ApplyRealisticWalkPose(
                    ref walkCycle,
                    speed,
                    Time.deltaTime,
                    Vector3.zero,
                    bodyRoot,
                    null,
                    leftLeg,
                    rightLeg,
                    lk,
                    rk,
                    leftArm,
                    rightArm,
                    le,
                    re
                );
            }
            else
            {
                if (leftLeg != null) leftLeg.localRotation = Quaternion.Slerp(leftLeg.localRotation, Quaternion.identity, Time.deltaTime * 8f);
                if (rightLeg != null) rightLeg.localRotation = Quaternion.Slerp(rightLeg.localRotation, Quaternion.identity, Time.deltaTime * 8f);
                if (leftArm != null) leftArm.localRotation = Quaternion.Slerp(leftArm.localRotation, Quaternion.identity, Time.deltaTime * 8f);
                if (rightArm != null) rightArm.localRotation = Quaternion.Slerp(rightArm.localRotation, Quaternion.identity, Time.deltaTime * 8f);
            }
        }

        public override bool CanInteract(GameObject interactor)
        {
            if (isCalmed) return false;
            if (MissionManager.Instance != null && MissionManager.Instance.CurrentMission < MissionPhase.Mission3_Evacuation)
                return false;
            return base.CanInteract(interactor);
        }

        public override string GetPromptText()
        {
            return $"[E] Calm Down {citizenName} & Stop Them from Entering {dangerName}!";
        }

        public override void Interact(GameObject interactor)
        {
            if (isCalmed) return;
            isCalmed = true;

            if (panicAudioSource != null && panicAudioSource.isPlaying) panicAudioSource.Stop();
            if (panicAlertMarker != null) panicAlertMarker.SetActive(false);
            if (minimapDot != null) minimapDot.SetActive(false);

            if (AudioManager.Instance != null) AudioManager.Instance.PlayNPCSaved();
            if (ScoreManager.Instance != null)
            {
                ScoreManager.Instance.AddScore(calmBonusPoints, $"Calmed Panicking Resident ({citizenName})!");
                ScoreManager.Instance.RecordPanickerCalmed();
            }

            UpdateLabel();

            if (HUDManager.Instance != null)
            {
                HUDManager.Instance.ShowSafetyTip(
                    $"PANIC PREVENTED — {citizenName.ToUpper()} REDIRECTED!",
                    $"Great leadership! You stopped {citizenName} from running into the {dangerName}. Staying calm during disasters prevents fatal injuries!",
                    false
                );
            }
        }

        private void UpdateLabel()
        {
            if (overheadLabel == null) return;
            if (isCalmed)
            {
                overheadLabel.text = $"{citizenName}\n[CALM — WALKING TO SAFE ZONE]";
                overheadLabel.color = new Color(0.35f, 1f, 0.58f);
            }
            else
            {
                overheadLabel.text = $"!! PANIC !!\n{citizenName} -> {dangerName}!\n[E] CALM DOWN!";
                overheadLabel.color = new Color(1f, 0.28f, 0.24f);
            }
        }
    }
}
