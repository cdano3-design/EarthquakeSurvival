using UnityEngine;

namespace EarthquakeSurvival
{
    /// <summary>
    /// Sturdy table that enables the player to perform DROP, COVER, AND HOLD ON during Mission 2.
    /// </summary>
    public class CoverTable : Interactable
    {
        [Header("Safe Spot Identity")]
        public string coverSpotName = "Sturdy Dining Table";
        public string coverActionPrompt = "DROP, COVER, AND HOLD ON (Under Sturdy Table)";
        [TextArea(2, 3)]
        public string safeSpotReason = "You dropped low, covered your head and neck under a sturdy table, and are holding on until shaking stops.";

        [Header("Cover Anchors")]
        public Transform underTableAnchor;
        public Transform exitStandAnchor;
        public GameObject safeIndicatorRing;

        private bool playerUnderCover;
        private PlayerController cachedPlayer;
        private PlayerHealth cachedHealth;

        public bool IsPlayerUnderCover => playerUnderCover;

        private void Update()
        {
            if (safeIndicatorRing != null)
            {
                bool showRing = MissionManager.Instance != null &&
                                MissionManager.Instance.CurrentMission == MissionPhase.Mission2_EarthquakeAlert &&
                                !playerUnderCover;
                safeIndicatorRing.SetActive(showRing);

                if (showRing)
                {
                    float pulse = 1f + Mathf.Sin(Time.time * 5f) * 0.08f;
                    safeIndicatorRing.transform.localScale = new Vector3(pulse, 1f, pulse);
                }
            }
        }

        public override string GetPromptText()
        {
            if (playerUnderCover)
            {
                return $"[E] Stand Up (Leave {coverSpotName})";
            }
            return $"[E] {coverActionPrompt}";
        }

        public override void Interact(GameObject interactor)
        {
            cachedPlayer = interactor.GetComponent<PlayerController>();
            cachedHealth = interactor.GetComponent<PlayerHealth>();
            if (cachedPlayer == null) return;

            if (!playerUnderCover)
            {
                EnterCoverState();
            }
            else
            {
                // Warn if leaving cover while earthquake is still violently shaking
                if (EarthquakeSimulator.Instance != null && EarthquakeSimulator.Instance.IsEarthquakeActive)
                {
                    if (HUDManager.Instance != null)
                    {
                        HUDManager.Instance.ShowSafetyTip(
                            "HOLD ON!",
                            "Stay under cover until the shaking completely stops!",
                            true
                        );
                    }
                    if (ScoreManager.Instance != null)
                    {
                        ScoreManager.Instance.DeductScore(20, "Left cover too early");
                    }
                }
                ExitCoverState();
            }
        }

        private void EnterCoverState()
        {
            playerUnderCover = true;
            Vector3 anchorPos = underTableAnchor != null ? underTableAnchor.position : transform.position;
            cachedPlayer.EnterCover(anchorPos);

            if (cachedHealth != null)
            {
                cachedHealth.SetProtected(true);
            }

            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.PlayUIClick();
            }

            if (HUDManager.Instance != null)
            {
                HUDManager.Instance.ShowSafetyTip(
                    $"SAFE SPOT: {coverSpotName.ToUpper()}",
                    safeSpotReason,
                    false
                );
            }

            if (MissionManager.Instance != null)
            {
                MissionManager.Instance.OnPlayerTookCover();
            }
        }

        public void ExitCoverState()
        {
            if (!playerUnderCover) return;
            playerUnderCover = false;

            if (cachedPlayer != null)
            {
                Vector3? exitPos = exitStandAnchor != null ? exitStandAnchor.position : (Vector3?)null;
                cachedPlayer.ExitCover(exitPos);
            }

            if (cachedHealth != null)
            {
                cachedHealth.SetProtected(false);
            }
        }
    }
}
