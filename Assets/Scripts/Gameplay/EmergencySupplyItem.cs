using UnityEngine;

namespace EarthquakeSurvival
{
    /// <summary>
    /// Collectible emergency supply item for Mission 1 (First-Aid Kit, Flashlight, Water, Emergency Bag).
    /// Updates Inventory Hotbar, equips visible 3D Go-Bag on Player Avatar, and unlocks [F] Flashlight, [H] Heal, & [Q] Whistle!
    /// </summary>
    public class EmergencySupplyItem : Interactable
    {
        [Header("Supply Item Settings")]
        public int slotIndex; // 0: FirstAid, 1: Flashlight, 2: Water, 3: GoBag
        public string itemName = "Emergency Supply";
        [TextArea(2, 4)]
        public string educationalTip = "Keep essential emergency supplies packed and easy to reach before a disaster strikes.";
        public int scoreValue = 100;
        public bool unlocksFlashlight;
        public bool unlocksFirstAid;
        public bool unlocksWater;
        public bool unlocksWhistleAndBag;
        public Transform visualRoot;
        public float bobAmplitude = 0.08f;
        public float bobSpeed = 2.4f;
        public float rotateSpeed = 35f;

        private bool isCollected;
        private Vector3 startLocalPos;

        public bool IsCollected => isCollected;

        private void Start()
        {
            promptMessage = $"Collect {itemName}";
            if (visualRoot != null) startLocalPos = visualRoot.localPosition;
        }

        private void Update()
        {
            if (isCollected || visualRoot == null) return;
            float offsetY = Mathf.Sin(Time.time * bobSpeed) * bobAmplitude;
            visualRoot.localPosition = startLocalPos + new Vector3(0f, offsetY, 0f);
            visualRoot.Rotate(Vector3.up, rotateSpeed * Time.deltaTime, Space.World);
        }

        public override bool CanInteract(GameObject interactor)
        {
            return !isCollected && base.CanInteract(interactor);
        }

        public override void Interact(GameObject interactor)
        {
            if (isCollected) return;
            isCollected = true;

            if (AudioManager.Instance != null) AudioManager.Instance.PlayPickup();

            string extra = "";
            if (unlocksFlashlight && PlayerFlashlight.Instance != null)
            {
                PlayerFlashlight.Instance.UnlockFlashlight();
                extra = " Press [F] anytime to toggle your Flashlight!";
            }
            if (unlocksFirstAid && PlayerTools.Instance != null)
            {
                PlayerTools.Instance.UnlockFirstAidKit();
                extra = " Press [H] anytime to bandage wounds & heal (+35% Safety)!";
            }
            if (unlocksWater && PlayerTools.Instance != null)
            {
                PlayerTools.Instance.UnlockWaterSupply();
                extra = " Press [1] anytime to drink Bottled Water (+45% Hydration)!";
            }
            if (unlocksWhistleAndBag)
            {
                if (PlayerTools.Instance != null) PlayerTools.Instance.UnlockWhistleAndFood();
                if (PlayerAvatarAnimator.Instance != null) PlayerAvatarAnimator.Instance.EquipGoBag();
                extra = " Unlocked [2] Food Rations & [Q] Rescue Whistle!";
            }

            if (ScoreManager.Instance != null)
            {
                ScoreManager.Instance.AddScore(scoreValue, $"Collected {itemName}");
                ScoreManager.Instance.RecordSupplyCollected();
            }

            if (HUDManager.Instance != null)
            {
                HUDManager.Instance.MarkInventorySlotCollected(slotIndex);
                HUDManager.Instance.ShowSafetyTip($"PREPAREDNESS: {itemName.ToUpper()}", educationalTip + extra, false);
            }

            if (MissionManager.Instance != null)
            {
                MissionManager.Instance.OnSupplyCollected(this);
            }

            gameObject.SetActive(false);
        }
    }
}
