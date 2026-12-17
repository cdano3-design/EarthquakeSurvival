using UnityEngine;

namespace EarthquakeSurvival
{
    /// <summary>
    /// Interactive DRRM Post-Earthquake Hazard Inspection Spot for Mission 6.
    /// Players place bright warning cones & caution tags around major damaged sites so residents stay safe!
    /// </summary>
    public class HazardWarningPoint : Interactable
    {
        public string siteName = "Damaged Apartment Block";
        [TextArea(2, 3)]
        public string inspectionTip = "Marking unsafe buildings with clear hazard cones prevents residents from re-entering before structural engineers inspect them!";
        public GameObject unplacedBeaconRing;
        public GameObject placedConeVisual;
        public GameObject minimapMarker;
        public TextMesh statusLabel;
        public int scoreValue = 120;

        private bool isMarked;

        public bool IsMarked => isMarked;

        private void Start()
        {
            promptMessage = $"Place DRRM Hazard Warning Cone ({siteName})";
            if (placedConeVisual != null) placedConeVisual.SetActive(false);
            if (statusLabel != null) statusLabel.gameObject.SetActive(false);
        }

        private void Update()
        {
            bool mission6Active = MissionManager.Instance != null &&
                                  MissionManager.Instance.CurrentMission == MissionPhase.Mission6_HazardInspection;

            if (statusLabel != null)
            {
                bool showLabel = isMarked || mission6Active;
                if (statusLabel.gameObject.activeSelf != showLabel)
                {
                    statusLabel.gameObject.SetActive(showLabel);
                }
            }

            if (unplacedBeaconRing != null)
            {
                unplacedBeaconRing.SetActive(!isMarked && mission6Active);
                if (!isMarked && mission6Active)
                {
                    float s = 1f + Mathf.Sin(Time.time * 4.5f) * 0.1f;
                    unplacedBeaconRing.transform.localScale = new Vector3(s, 1f, s);
                }
            }
            if (minimapMarker != null) minimapMarker.SetActive(!isMarked && mission6Active);
        }

        public override bool CanInteract(GameObject interactor)
        {
            if (isMarked) return false;
            if (MissionManager.Instance == null || MissionManager.Instance.CurrentMission != MissionPhase.Mission6_HazardInspection)
                return false;
            return base.CanInteract(interactor);
        }

        public override string GetPromptText()
        {
            return $"[E] Mark Hazard with DRRM Warning Cone — {siteName}";
        }

        public override void Interact(GameObject interactor)
        {
            if (isMarked) return;
            isMarked = true;

            if (placedConeVisual != null) placedConeVisual.SetActive(true);
            if (unplacedBeaconRing != null) unplacedBeaconRing.SetActive(false);
            if (minimapMarker != null) minimapMarker.SetActive(false);
            if (statusLabel != null)
            {
                statusLabel.text = $"{siteName}\n[HAZARD MARKED SAFE!]";
                statusLabel.color = new Color(0.35f, 1f, 0.58f);
            }

            if (AudioManager.Instance != null) AudioManager.Instance.PlayBreakerSwitch();
            if (ScoreManager.Instance != null) ScoreManager.Instance.AddScore(scoreValue, $"Marked Hazard: {siteName}");
            if (HUDManager.Instance != null)
            {
                HUDManager.Instance.ShowSafetyTip($"HAZARD INSPECTED: {siteName.ToUpper()}", inspectionTip, false);
            }

            if (MissionManager.Instance != null)
            {
                MissionManager.Instance.OnHazardMarked(this);
            }
        }
    }
}
