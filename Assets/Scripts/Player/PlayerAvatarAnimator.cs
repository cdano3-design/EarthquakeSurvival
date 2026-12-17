using UnityEngine;

namespace EarthquakeSurvival
{
    /// <summary>
    /// Animates the visible Hero 3D Player Avatar when in Third-Person view ([V]):
    /// natural articulated walking/sprinting with real knee & elbow bends, jumping, wearing the Go-Bag,
    /// holding the active Flashlight, and performing realistic kneeling DROP, COVER, AND HOLD ON!
    /// </summary>
    public class PlayerAvatarAnimator : MonoBehaviour
    {
        public static PlayerAvatarAnimator Instance { get; private set; }

        [Header("Avatar Rig")]
        public GameObject avatarRoot;
        public Transform bodyRoot;
        public Transform head;
        public Transform leftLeg;
        public Transform rightLeg;
        public Transform leftArm;
        public Transform rightArm;

        [Header("Wearable / Handheld Gear")]
        public GameObject goBagBackpack;
        public GameObject handheldFlashlight;

        private Transform leftElbow;
        private Transform rightElbow;
        private Transform leftKnee;
        private Transform rightKnee;

        private PlayerController playerController;
        private Vector3 initialBodyLocalPos;
        private float walkCycle;
        private float crouchBlend;
        private bool goBagEquipped;

        private void Awake()
        {
            Instance = this;
            playerController = GetComponent<PlayerController>();
            if (bodyRoot != null) initialBodyLocalPos = bodyRoot.localPosition;
        }

        private void Start()
        {
            if (leftArm != null) leftElbow = leftArm.Find("ElbowPivot");
            if (rightArm != null) rightElbow = rightArm.Find("ElbowPivot");
            if (leftLeg != null) leftKnee = leftLeg.Find("KneePivot");
            if (rightLeg != null) rightKnee = rightLeg.Find("KneePivot");

            if (goBagBackpack != null) goBagBackpack.SetActive(goBagEquipped);
            if (handheldFlashlight != null) handheldFlashlight.SetActive(false);
        }

        public void EquipGoBag()
        {
            goBagEquipped = true;
            if (goBagBackpack != null) goBagBackpack.SetActive(true);
        }

        public void SetAvatarVisible(bool visible)
        {
            if (avatarRoot != null) avatarRoot.SetActive(visible);
        }

        private void Update()
        {
            if (avatarRoot == null || !avatarRoot.activeInHierarchy || playerController == null) return;

            bool isCover = playerController.IsTakingCover;
            bool flashOn = PlayerFlashlight.Instance != null && PlayerFlashlight.Instance.isOn;
            if (handheldFlashlight != null)
            {
                handheldFlashlight.SetActive(PlayerFlashlight.Instance != null && PlayerFlashlight.Instance.isUnlocked);
            }

            crouchBlend = Mathf.MoveTowards(crouchBlend, isCover ? 1f : 0f, Time.deltaTime * 6.5f);

            float speed = playerController.CurrentHorizontalSpeed;
            bool moving = !isCover && speed > 0.25f && playerController.IsGrounded;
            bool inAir = !isCover && !playerController.IsGrounded;

            if (crouchBlend > 0.02f)
            {
                bool shakingNow = CharacterWalkUtility.IsEarthquakeOrAftershockActive(out _);
                CharacterWalkUtility.ApplyDropCoverHoldPose(
                    crouchBlend,
                    shakingNow,
                    0f,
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

            if (bodyRoot != null && !moving)
            {
                float bounce = Mathf.Sin(Time.time * 2.4f) * 0.015f;
                bodyRoot.localPosition = Vector3.Lerp(bodyRoot.localPosition, initialBodyLocalPos + new Vector3(0f, bounce, 0f), Time.deltaTime * 11f);
                bodyRoot.localRotation = Quaternion.Slerp(bodyRoot.localRotation, Quaternion.identity, Time.deltaTime * 11f);
            }

            if (head != null) head.localRotation = Quaternion.Slerp(head.localRotation, Quaternion.identity, Time.deltaTime * 8f);

            if (inAir)
            {
                if (leftLeg != null) leftLeg.localRotation = Quaternion.Slerp(leftLeg.localRotation, Quaternion.Euler(-26f, 0f, 0f), Time.deltaTime * 8f);
                if (rightLeg != null) rightLeg.localRotation = Quaternion.Slerp(rightLeg.localRotation, Quaternion.Euler(18f, 0f, 0f), Time.deltaTime * 8f);
                if (leftKnee != null) leftKnee.localRotation = Quaternion.Slerp(leftKnee.localRotation, Quaternion.Euler(42f, 0f, 0f), Time.deltaTime * 8f);
                if (rightKnee != null) rightKnee.localRotation = Quaternion.Slerp(rightKnee.localRotation, Quaternion.Euler(28f, 0f, 0f), Time.deltaTime * 8f);
                if (leftArm != null) leftArm.localRotation = Quaternion.Slerp(leftArm.localRotation, Quaternion.Euler(-35f, 0f, 14f), Time.deltaTime * 8f);
                if (rightArm != null) rightArm.localRotation = Quaternion.Slerp(rightArm.localRotation, Quaternion.Euler(-35f, 0f, -14f), Time.deltaTime * 8f);
            }
            else if (moving)
            {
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

                if (flashOn)
                {
                    if (rightArm != null)
                        rightArm.localRotation = Quaternion.Slerp(rightArm.localRotation, Quaternion.Euler(-76f, 0f, -6f), Time.deltaTime * 14f);
                    if (rightElbow != null)
                        rightElbow.localRotation = Quaternion.Slerp(rightElbow.localRotation, Quaternion.Euler(-15f, 0f, 0f), Time.deltaTime * 14f);
                }
            }
            else
            {
                Quaternion zero = Quaternion.identity;
                if (leftLeg != null) leftLeg.localRotation = Quaternion.Slerp(leftLeg.localRotation, zero, Time.deltaTime * 8f);
                if (rightLeg != null) rightLeg.localRotation = Quaternion.Slerp(rightLeg.localRotation, zero, Time.deltaTime * 8f);
                if (leftKnee != null) leftKnee.localRotation = Quaternion.Slerp(leftKnee.localRotation, zero, Time.deltaTime * 8f);
                if (rightKnee != null) rightKnee.localRotation = Quaternion.Slerp(rightKnee.localRotation, zero, Time.deltaTime * 8f);
                if (leftArm != null) leftArm.localRotation = Quaternion.Slerp(leftArm.localRotation, Quaternion.Euler(0f, 0f, 6f), Time.deltaTime * 8f);
                if (leftElbow != null) leftElbow.localRotation = Quaternion.Slerp(leftElbow.localRotation, Quaternion.Euler(-12f, 0f, 0f), Time.deltaTime * 8f);
                if (rightArm != null)
                {
                    Quaternion rTarget = flashOn ? Quaternion.Euler(-76f, 0f, -6f) : Quaternion.Euler(0f, 0f, -6f);
                    rightArm.localRotation = Quaternion.Slerp(rightArm.localRotation, rTarget, Time.deltaTime * 8f);
                }
                if (rightElbow != null)
                {
                    rightElbow.localRotation = Quaternion.Slerp(rightElbow.localRotation, Quaternion.Euler(-12f, 0f, 0f), Time.deltaTime * 8f);
                }
            }

            // Basketball Shooting & Dribbling Upper-Body Pose (Third-Person School Court Polish!)
            if (InteractiveBasketball.JumpShotPoseTimer > 0f)
            {
                if (leftArm != null) leftArm.localRotation = Quaternion.Slerp(leftArm.localRotation, Quaternion.Euler(-140f, 0f, 12f), Time.deltaTime * 18f);
                if (rightArm != null) rightArm.localRotation = Quaternion.Slerp(rightArm.localRotation, Quaternion.Euler(-148f, 0f, -10f), Time.deltaTime * 18f);
                if (leftElbow != null) leftElbow.localRotation = Quaternion.Slerp(leftElbow.localRotation, Quaternion.Euler(-22f, 0f, 0f), Time.deltaTime * 18f);
                if (rightElbow != null) rightElbow.localRotation = Quaternion.Slerp(rightElbow.localRotation, Quaternion.Euler(-18f, 0f, 0f), Time.deltaTime * 18f);
            }
            else if (InteractiveBasketball.IsPlayerHoldingBall)
            {
                float dribbleArm = moving ? Mathf.Sin(Time.time * 10.5f) * 26f : 0f;
                if (rightArm != null) rightArm.localRotation = Quaternion.Slerp(rightArm.localRotation, Quaternion.Euler(-58f + dribbleArm, 0f, -10f), Time.deltaTime * 16f);
                if (rightElbow != null) rightElbow.localRotation = Quaternion.Slerp(rightElbow.localRotation, Quaternion.Euler(-48f - dribbleArm * 0.5f, 0f, 0f), Time.deltaTime * 16f);
                if (!moving && leftArm != null) leftArm.localRotation = Quaternion.Slerp(leftArm.localRotation, Quaternion.Euler(-52f, 0f, 16f), Time.deltaTime * 12f);
            }
        }
    }
}
