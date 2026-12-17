using UnityEngine;

namespace EarthquakeSurvival
{
    /// <summary>
    /// Interactive front exit door that smoothly swings open for safe evacuation after the earthquake stops.
    /// </summary>
    public class ExitDoor : Interactable
    {
        [Header("Door Animation")]
        public Transform doorPivot;
        public float openAngle = 95f;
        public float openSpeed = 4.5f;

        private bool isOpen;
        private bool rewardedSafeExit;
        private Quaternion closedRotation;
        private Quaternion openRotation;

        private void Start()
        {
            promptMessage = "Open Emergency Exit Door";
            if (doorPivot == null) doorPivot = transform;
            closedRotation = doorPivot.localRotation;
            openRotation = closedRotation * Quaternion.Euler(0f, openAngle, 0f);
        }

        private void Update()
        {
            if (doorPivot == null) return;
            Quaternion target = isOpen ? openRotation : closedRotation;
            doorPivot.localRotation = Quaternion.Slerp(doorPivot.localRotation, target, Time.deltaTime * openSpeed);
        }

        public override string GetPromptText()
        {
            return isOpen ? "[E] Close Exit Door" : "[E] Open Emergency Exit Door";
        }

        public override void Interact(GameObject interactor)
        {
            // During active earthquake shaking, rushing outside risks falling glass & exterior masonry!
            if (EarthquakeSimulator.Instance != null && EarthquakeSimulator.Instance.IsEarthquakeActive)
            {
                if (AudioManager.Instance != null)
                {
                    AudioManager.Instance.PlayGlassShatter();
                    AudioManager.Instance.PlayHazardWarning();
                }
                if (ScoreManager.Instance != null)
                {
                    ScoreManager.Instance.DeductScore(40, "Rushed outside during active shaking!");
                    ScoreManager.Instance.RecordRushedOutsideMistake();
                    ScoreManager.Instance.RecordHazardHit();
                }
                PlayerHealth ph = interactor != null ? interactor.GetComponentInParent<PlayerHealth>() : null;
                if (ph != null)
                {
                    ph.TakeDamage(
                        26f,
                        "You rushed outside during the earthquake and were hit by falling glass and exterior facade debris!",
                        "PHIVOLCS Rule: NEVER run outside while shaking is happening! Shattered window glass and falling exterior masonry kill people at doorways. Stay indoors and DUCK, COVER, AND HOLD until shaking stops!"
                    );
                }
                if (HUDManager.Instance != null)
                {
                    HUDManager.Instance.ShowSafetyTip(
                        "PHIVOLCS WARNING — DO NOT RUSH OUTSIDE DURING SHAKING!",
                        "Falling glass and masonry hit people rushing out doorways! Stay inside and DUCK, COVER, AND HOLD until shaking completely stops!",
                        true
                    );
                }
                return;
            }

            // During Mission 1, remind them to finish collecting supplies before leaving
            if (MissionManager.Instance != null && MissionManager.Instance.CurrentMission == MissionPhase.Mission1_Preparedness)
            {
                if (HUDManager.Instance != null)
                {
                    HUDManager.Instance.ShowSafetyTip(
                        "PREPARE FIRST!",
                        "Finish collecting all 4 emergency supplies inside your house before heading outside.",
                        false
                    );
                }
                return;
            }

            isOpen = !isOpen;
            if (AudioManager.Instance != null) AudioManager.Instance.PlayUIClick();

            if (isOpen && !rewardedSafeExit && MissionManager.Instance != null &&
                MissionManager.Instance.CurrentMission >= MissionPhase.Mission3_Evacuation)
            {
                rewardedSafeExit = true;
                if (ScoreManager.Instance != null)
                {
                    ScoreManager.Instance.AddScore(75, "Used Safe Ground Exit (Avoided Elevator)");
                }
                if (HUDManager.Instance != null)
                {
                    HUDManager.Instance.ShowSafetyTip(
                        "SAFE EVACUATION STARTED",
                        "Follow the green EVACUATION ROUTE signs to the open Evacuation Center. Watch out for damaged buildings and falling debris!",
                        false
                    );
                }
            }
        }
    }
}
