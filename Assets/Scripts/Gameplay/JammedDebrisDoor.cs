using UnityEngine;

namespace EarthquakeSurvival
{
    /// <summary>
    /// Post-quake warped / jammed emergency supply gate or doorway!
    /// Press [4] (Rescue Crowbar) or [E] nearby to pry it open (+150 pts), restock emergency supplies,
    /// and unlock the BREACH & RESCUE Achievement Badge!
    /// </summary>
    public class JammedDebrisDoor : Interactable
    {
        [Header("Door Parts")]
        public string doorTitle = "Jammed Emergency Supply Gate";
        public Transform doorPivot;
        public Collider blockingCollider;
        public GameObject debrisWedgeVisual;
        public TextMesh statusLabel;
        public int pryBonusPoints = 150;

        private bool isPriedOpen;
        private Quaternion closedRot;
        private Quaternion openRot;

        public bool IsPriedOpen => isPriedOpen;

        private void Start()
        {
            promptMessage = $"[4] or [E] Pry Open {doorTitle} (Rescue Crowbar)";
            if (doorPivot != null)
            {
                closedRot = doorPivot.localRotation;
                openRot = closedRot * Quaternion.Euler(0f, 108f, 0f);
            }
        }

        private void Update()
        {
            if (isPriedOpen && doorPivot != null)
            {
                doorPivot.localRotation = Quaternion.Slerp(doorPivot.localRotation, openRot, Time.deltaTime * 5f);
            }
        }

        public override bool CanInteract(GameObject interactor)
        {
            if (isPriedOpen) return false;
            if (MissionManager.Instance != null && MissionManager.Instance.CurrentMission < MissionPhase.Mission3_Evacuation)
                return false;
            return base.CanInteract(interactor);
        }

        public override string GetPromptText()
        {
            return $"[E] or [4] Use Rescue Crowbar to Pry Open {doorTitle} (+{pryBonusPoints} pts)";
        }

        public override void Interact(GameObject interactor)
        {
            PryOpen();
        }

        public bool PryOpen()
        {
            if (isPriedOpen) return false;
            isPriedOpen = true;

            if (blockingCollider != null) blockingCollider.enabled = false;
            if (debrisWedgeVisual != null) debrisWedgeVisual.SetActive(false);
            if (statusLabel != null)
            {
                statusLabel.text = $"{doorTitle}\n(PRIED OPEN — CLEAR!)";
                statusLabel.color = new Color(0.42f, 1f, 0.65f);
            }

            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.PlayCrowbarPry();
                AudioManager.Instance.PlayPickup();
            }
            if (ScoreManager.Instance != null)
            {
                ScoreManager.Instance.AddScore(pryBonusPoints, $"Crowbar Breach: {doorTitle}!");
            }
            if (PlayerTools.Instance != null)
            {
                PlayerTools.Instance.RestockSupplies(true, true, true);
            }
            AchievementManager.Unlock(AchievementId.BreachAndRescue);

            if (HUDManager.Instance != null)
            {
                HUDManager.Instance.ShowSafetyTip(
                    $"CROWBAR BREACH — {doorTitle.ToUpper()} OPENED!",
                    "You pried open the quake-warped door frame and recovered Emergency Water, Food & Sterile Bandages inside!",
                    false
                );
            }
            return true;
        }
    }
}
