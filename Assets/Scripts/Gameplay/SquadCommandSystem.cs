using UnityEngine;

namespace EarthquakeSurvival
{
    public enum SquadCommandMode
    {
        FollowMe,
        DropCoverHold,
        HoldSafePosition
    }

    /// <summary>
    /// Interactive DRRM Squad Command System ([G]):
    /// Lets the responder direct all rescued/following & nearby community residents:
    /// - FOLLOW ME: Escort survivors smoothly toward the Evacuation Center.
    /// - DROP, COVER & HOLD NOW!: Commands all following & nearby residents to kneel and protect their heads!
    ///   (Awards a DRRM Squad Leadership Bonus if issued during active shaking or an aftershock!)
    /// - HOLD SAFE POSITION: Keeps following residents safely parked while you extinguish fires or pry doors!
    /// </summary>
    public class SquadCommandSystem : MonoBehaviour
    {
        public static SquadCommandSystem Instance { get; private set; }

        private SquadCommandMode currentCommand = SquadCommandMode.FollowMe;
        private float lastCommandTime = -5f;
        private float lastQuakeBonusTime = -30f;

        public SquadCommandMode CurrentCommand => currentCommand;

        public string ShortLabel
        {
            get
            {
                switch (currentCommand)
                {
                    case SquadCommandMode.DropCoverHold: return "SQUAD [G]: DROP, COVER & HOLD!";
                    case SquadCommandMode.HoldSafePosition: return "SQUAD [G]: HOLD POSITION";
                    default: return "SQUAD [G]: FOLLOW ME";
                }
            }
        }

        private void Awake()
        {
            Instance = this;
        }

        private void Update()
        {
            if (GameManager.Instance != null && !GameManager.Instance.IsGameplayActive) return;

            if (Input.GetKeyDown(KeyCode.G) && Time.time - lastCommandTime > 0.35f)
            {
                lastCommandTime = Time.time;
                CycleCommand();
            }
        }

        public void CycleCommand()
        {
            int next = ((int)currentCommand + 1) % 3;
            currentCommand = (SquadCommandMode)next;

            if (AudioManager.Instance != null) AudioManager.Instance.PlayRadioBeep();
            if (FirstPersonToolViewmodel.Instance != null)
            {
                FirstPersonToolViewmodel.Instance.TriggerToolAction(HeldToolType.Whistle, 0.45f, 1.4f);
            }

            int affected = CountNearbyOrFollowingResidents();

            bool quakeNow = EarthquakeSimulator.Instance != null &&
                            (EarthquakeSimulator.Instance.IsEarthquakeActive || EarthquakeSimulator.Instance.IsAftershockActive);

            if (currentCommand == SquadCommandMode.DropCoverHold && quakeNow && affected > 0 && Time.time - lastQuakeBonusTime > 20f)
            {
                lastQuakeBonusTime = Time.time;
                if (ScoreManager.Instance != null)
                {
                    ScoreManager.Instance.AddScore(150, $"DRRM Squad Leadership — Commanded {affected} Resident(s) to Drop, Cover & Hold!");
                }
            }

            if (HUDManager.Instance != null)
            {
                switch (currentCommand)
                {
                    case SquadCommandMode.DropCoverHold:
                        HUDManager.Instance.ShowSafetyTip(
                            "SQUAD ORDER [G]: DROP, COVER & HOLD ON!",
                            $"Broadcasted protective drill to {affected} nearby/following resident(s)! Press [G] again to switch to HOLD POSITION or FOLLOW ME.",
                            false
                        );
                        break;
                    case SquadCommandMode.HoldSafePosition:
                        HUDManager.Instance.ShowSafetyTip(
                            "SQUAD ORDER [G]: HOLD SAFE POSITION",
                            $"Following residents will wait safely right where they are while you clear fires or jammed exits. Press [G] to resume FOLLOW ME.",
                            false
                        );
                        break;
                    default:
                        HUDManager.Instance.ShowSafetyTip(
                            "SQUAD ORDER [G]: FOLLOW ME!",
                            "All rescued residents are now walking & jogging behind you toward the Evacuation Center!",
                            false
                        );
                        break;
                }
            }
        }

        public int CountNearbyOrFollowingResidents()
        {
            int count = 0;
            PlayerController pc = FindFirstObjectByType<PlayerController>();
            Vector3 pPos = pc != null ? pc.transform.position : Vector3.zero;

            RescueNPC[] npcs = FindObjectsByType<RescueNPC>(FindObjectsSortMode.None);
            for (int i = 0; i < npcs.Length; i++)
            {
                if (npcs[i] == null || npcs[i].IsRescued) continue;
                if (npcs[i].State == NPCState.Following || Vector3.Distance(pPos, npcs[i].transform.position) < 22f)
                {
                    count++;
                }
            }
            return count;
        }
    }
}
