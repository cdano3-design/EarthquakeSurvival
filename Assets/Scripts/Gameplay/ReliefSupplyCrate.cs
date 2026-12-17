using UnityEngine;

namespace EarthquakeSurvival
{
    /// <summary>
    /// Emergency Relief Supply Crate collected from community depots (Health Clinic, Barangay Hall,
    /// Fire Station) during Mission 5 and delivered to the Evacuation Center Safe Zone.
    /// </summary>
    public class ReliefSupplyCrate : Interactable
    {
        public string crateName = "Medical Relief Crate";
        [TextArea(2, 3)]
        public string educationalTip = "Coordinated community relief logistics ensure evacuees have clean water, food, and medical supplies.";
        public Transform visualRoot;
        public GameObject beaconRing;
        public GameObject minimapMarker;
        public int pickupScore = 100;

        private bool isCollected;
        private Vector3 startLocalPos;

        public bool IsCollected => isCollected;

        private void Start()
        {
            promptMessage = $"Pick Up {crateName}";
            if (visualRoot != null) startLocalPos = visualRoot.localPosition;
        }

        private void Update()
        {
            bool mission5Active = MissionManager.Instance != null &&
                                  MissionManager.Instance.CurrentMission == MissionPhase.Mission5_ReliefLogistics;

            if (beaconRing != null) beaconRing.SetActive(!isCollected && mission5Active);
            if (minimapMarker != null) minimapMarker.SetActive(!isCollected && mission5Active);

            if (!isCollected && visualRoot != null && mission5Active)
            {
                float y = Mathf.Sin(Time.time * 2.6f) * 0.08f;
                visualRoot.localPosition = startLocalPos + new Vector3(0f, y, 0f);
                visualRoot.Rotate(Vector3.up, 28f * Time.deltaTime, Space.World);
            }
        }

        public override bool CanInteract(GameObject interactor)
        {
            if (isCollected) return false;
            if (MissionManager.Instance == null || MissionManager.Instance.CurrentMission != MissionPhase.Mission5_ReliefLogistics)
                return false;
            return base.CanInteract(interactor);
        }

        public override string GetPromptText()
        {
            return $"[E] Pick Up {crateName} (Deliver to Evacuation Center)";
        }

        public override void Interact(GameObject interactor)
        {
            if (isCollected) return;
            isCollected = true;

            if (AudioManager.Instance != null) AudioManager.Instance.PlayPickup();
            if (ScoreManager.Instance != null) ScoreManager.Instance.AddScore(pickupScore, $"Collected {crateName}");
            if (HUDManager.Instance != null)
            {
                HUDManager.Instance.ShowSafetyTip($"RELIEF LOGISTICS: {crateName.ToUpper()}", educationalTip, false);
            }

            if (MissionManager.Instance != null)
            {
                MissionManager.Instance.OnReliefCrateCollected(this);
            }

            if (beaconRing != null) beaconRing.SetActive(false);
            if (minimapMarker != null) minimapMarker.SetActive(false);
            gameObject.SetActive(false);
        }
    }
}
