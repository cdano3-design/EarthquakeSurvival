using UnityEngine;

namespace EarthquakeSurvival
{
    /// <summary>
    /// Interactive Main Gas Valve & Electrical Circuit Breaker inside the kitchen.
    /// Shutting it off after the earthquake stops prevents post-quake fires & gas leaks (+100 pts DRRM bonus!).
    /// </summary>
    public class UtilityShutoff : Interactable
    {
        [Header("Visual Components")]
        public Transform switchLever;
        public Renderer indicatorRenderer;
        public int bonusPoints = 100;

        private bool isShutOff;
        private Material indicatorMat;

        public bool IsShutOff => isShutOff;

        private void Start()
        {
            promptMessage = "Shut Off Main Gas & Electrical Breaker";
            if (indicatorRenderer != null)
            {
                indicatorMat = indicatorRenderer.material;
                indicatorMat.EnableKeyword("_EMISSION");
                SetIndicatorColor(new Color(1f, 0.22f, 0.16f));
            }
        }

        private void Update()
        {
            if (switchLever != null)
            {
                Quaternion target = isShutOff ? Quaternion.Euler(45f, 0f, 0f) : Quaternion.Euler(-45f, 0f, 0f);
                switchLever.localRotation = Quaternion.Slerp(switchLever.localRotation, target, Time.deltaTime * 10f);
            }
        }

        public override bool CanInteract(GameObject interactor)
        {
            return !isShutOff && base.CanInteract(interactor);
        }

        public override string GetPromptText()
        {
            return "[E] Shut Off Main Gas Valve & Electrical Breaker (Prevent Fire Hazard)";
        }

        public override void Interact(GameObject interactor)
        {
            if (isShutOff) return;

            if (MissionManager.Instance != null && MissionManager.Instance.CurrentMission < MissionPhase.Mission3_Evacuation)
            {
                if (HUDManager.Instance != null)
                {
                    HUDManager.Instance.ShowSafetyTip(
                        "UTILITY BREAKER BOX",
                        "Wait until AFTER the earthquake shaking stops to safely shut off gas and electricity before evacuating!",
                        false
                    );
                }
                return;
            }

            isShutOff = true;
            SetIndicatorColor(new Color(0.18f, 0.96f, 0.45f));

            if (AudioManager.Instance != null) AudioManager.Instance.PlayBreakerSwitch();
            if (ScoreManager.Instance != null)
            {
                ScoreManager.Instance.AddScore(bonusPoints, "Shut Off Main Gas & Electrical Breaker!");
                ScoreManager.Instance.RecordUtilityShutoff();
            }

            if (HUDManager.Instance != null)
            {
                HUDManager.Instance.ShowSafetyTip(
                    "FIRE PREVENTION BONUS (+100 PTS)!",
                    "Smart DRRM move! Turning off the main gas valve and electrical breaker before evacuating prevents post-earthquake fires and gas leaks!",
                    false
                );
            }
        }

        private void SetIndicatorColor(Color c)
        {
            if (indicatorMat == null) return;
            indicatorMat.color = c;
            if (indicatorMat.HasProperty("_BaseColor")) indicatorMat.SetColor("_BaseColor", c);
            if (indicatorMat.HasProperty("_EmissionColor")) indicatorMat.SetColor("_EmissionColor", c * 1.8f);
        }
    }
}
