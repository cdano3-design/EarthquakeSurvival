using UnityEngine;

namespace EarthquakeSurvival
{
    /// <summary>
    /// Side Objective: Person calling for help from beneath fallen rubble!
    /// Plays spatialized voice calls for help (and responds to [Q] Rescue Whistle).
    /// Player presses [E] 3 times to lift & clear heavy rubble blocks, freeing the resident (+250 pts)!
    /// </summary>
    public class RubbleTrappedNPC : Interactable
    {
        [Header("Trapped Person Info")]
        public string personName = "Classmate Kevin";
        public string roleDescription = "Classmate trapped behind schoolyard rubble";
        public int rescueBonusPoints = 250;

        [Header("Rubble & Visuals")]
        public GameObject[] rubbleBlocks;
        public Transform trappedAvatarRoot;
        public Transform bodyRoot;
        public Transform head;
        public Transform leftLeg;
        public Transform rightLeg;
        public Transform leftArm;
        public Transform wavingArm;
        public Transform evacuationDestination;
        public GameObject sideObjectiveBeacon;
        public GameObject minimapDot;
        public TextMesh overheadLabel;
        public AudioSource voiceCallSource;

        private Transform leftElbow;
        private Transform rightElbow;
        private Transform leftKnee;
        private Transform rightKnee;
        private PlayerController playerController;
        private int blocksCleared;
        private bool isFreed;
        private float callTimer = 2f;
        private float walkCycle;
        private float crouchBlend;
        private float dropHoldTailTimer;
        private bool lastDropWasAftershock;
        private float phaseSeed;
        private Vector3 initialBodyLocalPos;
        private Transform playerTransform;

        public bool IsFreed => isFreed;

        private bool rubbleRevealed;

        private void Start()
        {
            phaseSeed = Random.Range(0f, 10f);
            if (bodyRoot != null) initialBodyLocalPos = bodyRoot.localPosition;
            if (leftArm != null) leftElbow = leftArm.Find("ElbowPivot");
            if (wavingArm != null) rightElbow = wavingArm.Find("ElbowPivot");
            if (leftLeg != null) leftKnee = leftLeg.Find("KneePivot");
            if (rightLeg != null) rightKnee = rightLeg.Find("KneePivot");
            playerController = FindFirstObjectByType<PlayerController>();
            if (playerController != null) playerTransform = playerController.transform;
            UpdateLabel();

            // Keep rubble piles & trapped survivors hidden until the earthquake actually begins!
            SetRubblePresenceVisible(EarthquakeSimulator.Instance == null || EarthquakeSimulator.Instance.HasEarthquakeStarted);
        }

        private void SetRubblePresenceVisible(bool visible)
        {
            rubbleRevealed = visible;
            if (trappedAvatarRoot != null) trappedAvatarRoot.gameObject.SetActive(visible);
            if (rubbleBlocks != null)
            {
                for (int i = 0; i < rubbleBlocks.Length; i++)
                {
                    if (rubbleBlocks[i] != null) rubbleBlocks[i].SetActive(visible);
                }
            }
            if (overheadLabel != null) overheadLabel.gameObject.SetActive(visible);
            if (sideObjectiveBeacon != null && !visible) sideObjectiveBeacon.SetActive(false);
            if (minimapDot != null && !visible) minimapDot.SetActive(false);
            Collider c = GetComponent<Collider>();
            if (c != null) c.enabled = visible;
        }

        private void Update()
        {
            if (GameManager.Instance != null && !GameManager.Instance.IsGameplayActive) return;

            if (!rubbleRevealed)
            {
                if (EarthquakeSimulator.Instance != null && EarthquakeSimulator.Instance.HasEarthquakeStarted)
                {
                    SetRubblePresenceVisible(true);
                }
                else
                {
                    return;
                }
            }

            bool outdoorPhase = MissionManager.Instance != null &&
                                MissionManager.Instance.CurrentMission >= MissionPhase.Mission3_Evacuation;

            if (sideObjectiveBeacon != null) sideObjectiveBeacon.SetActive(!isFreed && outdoorPhase);
            if (minimapDot != null) minimapDot.SetActive(!isFreed && outdoorPhase);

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

            if (!isFreed)
            {
                // Even while pinned under rubble, protect head & neck during an active earthquake or aftershock!
                if (quakeNow || dropHoldTailTimer > 0f)
                {
                    if (leftArm != null) leftArm.localRotation = Quaternion.Slerp(leftArm.localRotation, Quaternion.Euler(-152f, 16f, 18f), Time.deltaTime * 10f);
                    if (wavingArm != null) wavingArm.localRotation = Quaternion.Slerp(wavingArm.localRotation, Quaternion.Euler(-152f, -16f, -18f), Time.deltaTime * 10f);
                    if (leftElbow != null) leftElbow.localRotation = Quaternion.Slerp(leftElbow.localRotation, Quaternion.Euler(-75f, 0f, -44f), Time.deltaTime * 10f);
                    if (rightElbow != null) rightElbow.localRotation = Quaternion.Slerp(rightElbow.localRotation, Quaternion.Euler(-75f, 0f, 44f), Time.deltaTime * 10f);
                    if (head != null) head.localRotation = Quaternion.Slerp(head.localRotation, Quaternion.Euler(32f, 0f, 0f), Time.deltaTime * 10f);
                    if (overheadLabel != null)
                    {
                        overheadLabel.text = lastDropWasAftershock
                            ? $"{personName}\n[AFTERSHOCK — COVERING HEAD!]"
                            : $"{personName}\n[COVERING HEAD UNDER RUBBLE!]";
                        overheadLabel.color = new Color(1f, 0.84f, 0.24f);
                    }
                    return;
                }

                // Wave hand calling out from behind the rubble!
                if (wavingArm != null)
                {
                    wavingArm.localRotation = Quaternion.Euler(-155f, 0f, -15f + Mathf.Sin(Time.time * 7.5f) * 25f);
                }
                if (leftArm != null) leftArm.localRotation = Quaternion.Slerp(leftArm.localRotation, Quaternion.Euler(0f, 0f, 6f), Time.deltaTime * 6f);
                if (leftElbow != null) leftElbow.localRotation = Quaternion.Slerp(leftElbow.localRotation, Quaternion.Euler(-12f, 0f, 0f), Time.deltaTime * 6f);
                if (rightElbow != null) rightElbow.localRotation = Quaternion.Slerp(rightElbow.localRotation, Quaternion.Euler(-18f, 0f, 0f), Time.deltaTime * 6f);
                if (head != null) head.localRotation = Quaternion.Slerp(head.localRotation, Quaternion.identity, Time.deltaTime * 6f);
                UpdateLabel();

                // Periodically call out for help when player is within 34m
                if (outdoorPhase && voiceCallSource != null && playerTransform != null)
                {
                    float dist = Vector3.Distance(transform.position, playerTransform.position);
                    if (dist < 34f)
                    {
                        callTimer -= Time.deltaTime;
                        if (callTimer <= 0f)
                        {
                            callTimer = Random.Range(6.5f, 9.5f);
                            if (!voiceCallSource.isPlaying) voiceCallSource.Play();
                        }
                    }
                }
            }
            else if (trappedAvatarRoot != null && evacuationDestination != null)
            {
                bool playerDrill = playerController != null && playerController.IsTakingCover &&
                                   Vector3.Distance(trappedAvatarRoot.position, playerController.transform.position) < 18f;
                bool dropping = quakeNow || dropHoldTailTimer > 0f || playerDrill;
                crouchBlend = Mathf.MoveTowards(crouchBlend, dropping ? 1f : 0f, Time.deltaTime * 6.5f);

                if (dropping || crouchBlend > 0.02f)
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
                        wavingArm,
                        leftElbow,
                        rightElbow,
                        Time.deltaTime
                    );
                    if (overheadLabel != null)
                    {
                        bool showAs = lastDropWasAftershock && (quakeNow || dropHoldTailTimer > 0f);
                        overheadLabel.text = showAs
                            ? $"{personName}\n[AFTERSHOCK — DROP, COVER & HOLD!]"
                            : $"{personName}\n[DROP, COVER & HOLD ON!]";
                        overheadLabel.color = showAs ? new Color(1f, 0.84f, 0.24f) : new Color(0.35f, 1f, 0.58f);
                    }
                    return;
                }

                // Freed resident walks briskly with full articulated knee & elbow animation to the Evacuation Center!
                if (bodyRoot != null)
                {
                    bodyRoot.localPosition = Vector3.zero;
                    bodyRoot.localRotation = Quaternion.identity;
                }
                Vector3 target = new Vector3(evacuationDestination.position.x, trappedAvatarRoot.position.y, evacuationDestination.position.z);
                Vector3 dir = target - trappedAvatarRoot.position;
                dir.y = 0f;
                if (dir.magnitude > 0.7f)
                {
                    Vector3 steered = CharacterWalkUtility.ComputeSteeredDirection(trappedAvatarRoot.position, dir.normalized, trappedAvatarRoot, 1.5f);
                    Vector3 nextPos = trappedAvatarRoot.position + steered * (5.4f * Time.deltaTime);
                    nextPos.y = CharacterWalkUtility.SampleSafeGroundY(nextPos, trappedAvatarRoot.position.y, trappedAvatarRoot, Time.deltaTime);
                    trappedAvatarRoot.position = nextPos;
                    trappedAvatarRoot.rotation = Quaternion.Slerp(trappedAvatarRoot.rotation, Quaternion.LookRotation(steered), Time.deltaTime * 7.5f);

                    CharacterWalkUtility.ApplyRealisticWalkPose(
                        ref walkCycle,
                        5.4f,
                        Time.deltaTime,
                        Vector3.zero,
                        bodyRoot,
                        head,
                        leftLeg,
                        rightLeg,
                        leftKnee,
                        rightKnee,
                        leftArm,
                        wavingArm,
                        leftElbow,
                        rightElbow
                    );
                }
                else
                {
                    if (leftLeg != null) leftLeg.localRotation = Quaternion.identity;
                    if (rightLeg != null) rightLeg.localRotation = Quaternion.identity;
                    if (leftKnee != null) leftKnee.localRotation = Quaternion.identity;
                    if (rightKnee != null) rightKnee.localRotation = Quaternion.identity;
                    if (leftArm != null) leftArm.localRotation = Quaternion.Euler(0f, 0f, 6f);
                    if (wavingArm != null) wavingArm.localRotation = Quaternion.Euler(0f, 0f, -6f);
                    if (leftElbow != null) leftElbow.localRotation = Quaternion.Euler(-10f, 0f, 0f);
                    if (rightElbow != null) rightElbow.localRotation = Quaternion.Euler(-10f, 0f, 0f);
                }
                if (overheadLabel != null)
                {
                    overheadLabel.text = $"{personName}\n(FREED — HEADING TO SAFE ZONE!)";
                    overheadLabel.color = new Color(0.42f, 1f, 0.65f);
                }
            }
        }

        public void RespondToWhistle()
        {
            if (isFreed) return;
            if (voiceCallSource != null && !voiceCallSource.isPlaying)
            {
                voiceCallSource.Play();
            }
        }

        public override bool CanInteract(GameObject interactor)
        {
            if (isFreed) return false;
            if (MissionManager.Instance != null && MissionManager.Instance.CurrentMission < MissionPhase.Mission3_Evacuation)
                return false;
            return base.CanInteract(interactor);
        }

        public override string GetPromptText()
        {
            int total = rubbleBlocks != null ? rubbleBlocks.Length : 3;
            return $"[E] Clear Heavy Rubble to Free {personName} ({blocksCleared}/{total} cleared)";
        }

        public override void Interact(GameObject interactor)
        {
            if (isFreed) return;

            if (rubbleBlocks != null && blocksCleared < rubbleBlocks.Length)
            {
                GameObject blk = rubbleBlocks[blocksCleared];
                if (blk != null)
                {
                    Rigidbody rb = blk.GetComponent<Rigidbody>();
                    if (rb == null) rb = blk.AddComponent<Rigidbody>();
                    rb.isKinematic = false;
                    rb.mass = 2f;
                    rb.AddForce((Vector3.up * 3.5f + transform.right * (blocksCleared % 2 == 0 ? 4f : -4f)), ForceMode.Impulse);
                    rb.AddTorque(Random.insideUnitSphere * 6f, ForceMode.Impulse);
                    Destroy(blk, 3.5f);
                }
            }

            blocksCleared++;
            if (AudioManager.Instance != null) AudioManager.Instance.PlayDebrisCrash();

            int total = rubbleBlocks != null ? rubbleBlocks.Length : 3;
            if (blocksCleared >= total)
            {
                FreeTrappedPerson();
            }
            else
            {
                UpdateLabel();
                if (HUDManager.Instance != null)
                {
                    HUDManager.Instance.ShowSafetyTip(
                        $"CLEARING RUBBLE ({blocksCleared}/{total})",
                        $"Keep pressing [E] to lift the remaining debris off {personName}!",
                        false
                    );
                }
            }
        }

        private void FreeTrappedPerson()
        {
            isFreed = true;
            if (voiceCallSource != null && voiceCallSource.isPlaying) voiceCallSource.Stop();
            if (sideObjectiveBeacon != null) sideObjectiveBeacon.SetActive(false);
            if (minimapDot != null) minimapDot.SetActive(false);

            if (trappedAvatarRoot != null)
            {
                // Stand upright cleanly!
                trappedAvatarRoot.localPosition = new Vector3(0f, 0f, 0f);
                trappedAvatarRoot.localRotation = Quaternion.identity;
            }
            if (wavingArm != null) wavingArm.localRotation = Quaternion.identity;

            if (AudioManager.Instance != null) AudioManager.Instance.PlayNPCSaved();
            if (ScoreManager.Instance != null)
            {
                ScoreManager.Instance.AddScore(rescueBonusPoints, $"Side Objective: Freed {personName} from Rubble!");
                ScoreManager.Instance.RecordRubbleRescued();
            }

            UpdateLabel();

            if (HUDManager.Instance != null)
            {
                HUDManager.Instance.ShowSafetyTip(
                    $"SIDE OBJECTIVE COMPLETE — {personName.ToUpper()} FREED!",
                    $"Heroic rescue! Listening for voices and using your [Q] Rescue Whistle helps locate survivors trapped under debris. {personName} is heading safely to the Evacuation Center!",
                    false
                );
            }
        }

        private void UpdateLabel()
        {
            if (overheadLabel == null) return;
            if (isFreed)
            {
                overheadLabel.text = $"{personName}\n[FREED! HEADING TO SAFE ZONE]";
                overheadLabel.color = new Color(0.35f, 1f, 0.58f);
            }
            else
            {
                int total = rubbleBlocks != null ? rubbleBlocks.Length : 3;
                overheadLabel.text = $"[SIDE OBJECTIVE] HELP!\n{personName} Under Rubble ({blocksCleared}/{total})";
                overheadLabel.color = new Color(1f, 0.42f, 0.92f);
            }
        }
    }
}
