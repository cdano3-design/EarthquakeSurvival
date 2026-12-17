using UnityEngine;

namespace EarthquakeSurvival
{
    /// <summary>
    /// Educational hazard interactable demonstrating why players must NEVER use elevators
    /// during or after an earthquake.
    /// </summary>
    public class ElevatorTrap : Interactable
    {
        [Header("Penalty Settings")]
        public int pointPenalty = 50;
        public float cooldown = 2.5f;

        private float lastInteractTime = -10f;

        private void Start()
        {
            promptMessage = "Use Building Elevator";
        }

        public override void Interact(GameObject interactor)
        {
            if (Time.time - lastInteractTime < cooldown) return;
            lastInteractTime = Time.time;

            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.PlayHazardWarning();
            }

            if (ScoreManager.Instance != null)
            {
                ScoreManager.Instance.DeductScore(pointPenalty, "Attempted to use elevator!");
                ScoreManager.Instance.RecordElevatorMistake();
            }

            if (HUDManager.Instance != null)
            {
                HUDManager.Instance.FlashDamageWarning();
                HUDManager.Instance.ShowSafetyTip(
                    "SAFETY VIOLATION: DO NOT USE ELEVATORS!",
                    "Never use elevators during or after an earthquake. Power failures or damaged shafts can trap you inside. Use the Emergency Exit Door instead!",
                    true
                );
            }
        }
    }
}
