using UnityEngine;

namespace EarthquakeSurvival
{
    public enum StaffInteractionRole
    {
        DRRMQuizOfficer,
        ParamedicHealer,
        FirefighterBriefing
    }

    /// <summary>
    /// Makes the DRRM Officer, Paramedic Nurse, and Firefighter at the Evacuation Safe Zone
    /// directly interactable with [E] — allowing players to talk to the DRRM Officer to start
    /// the Safety Knowledge Check Quiz, receive first-aid healing, or get hazard briefings.
    /// </summary>
    public class DRRMStaffInteractable : Interactable
    {
        public StaffInteractionRole role = StaffInteractionRole.DRRMQuizOfficer;
        public string staffName = "DRRM Officer";

        private bool quizStartedFromOfficer;

        public override bool CanInteract(GameObject interactor)
        {
            return base.CanInteract(interactor);
        }

        public override string GetPromptText()
        {
            switch (role)
            {
                case StaffInteractionRole.DRRMQuizOfficer:
                    if (MissionManager.Instance != null && MissionManager.Instance.ReadyForFinalQuiz)
                    {
                        return $"[E] Answer {staffName}'s 5-Question DRRM Certification Exam";
                    }
                    return $"[E] Talk to {staffName} (Barangay DRRM Briefing)";

                case StaffInteractionRole.ParamedicHealer:
                    return $"[E] {staffName} — Medical First-Aid Checkup (Restore Safety 100%)";

                case StaffInteractionRole.FirefighterBriefing:
                    return $"[E] Talk to {staffName} (Aftershock & Gas-Leak Safety Tip)";
            }
            return base.GetPromptText();
        }

        public override void Interact(GameObject interactor)
        {
            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.PlayUIClick();
            }

            switch (role)
            {
                case StaffInteractionRole.DRRMQuizOfficer:
                    HandleDRRMOfficer(interactor);
                    break;

                case StaffInteractionRole.ParamedicHealer:
                    PlayerHealth health = interactor.GetComponent<PlayerHealth>();
                    if (health != null)
                    {
                        health.StopBleedingAndHeal(health.maxHealth);
                    }
                    if (PlayerTools.Instance != null)
                    {
                        PlayerTools.Instance.RestockSupplies(false, false, true);
                    }
                    if (AudioManager.Instance != null) AudioManager.Instance.PlayBandageWrap();
                    if (HUDManager.Instance != null)
                    {
                        HUDManager.Instance.ShowSafetyTip(
                            "PARAMEDIC FIRST-AID CHECKUP",
                            "Wounds bandaged, bleeding stopped, Safety Health restored to 100%, and your sterile bandages have been refilled!",
                            false
                        );
                    }
                    break;

                case StaffInteractionRole.FirefighterBriefing:
                    if (HUDManager.Instance != null)
                    {
                        HUDManager.Instance.ShowSafetyTip(
                            "FIREFIGHTER HAZARD BRIEFING",
                            "Never light matches, lighters, or candles after an earthquake — damaged pipes can leak gas! Use your [F] Flashlight and stay away from sparking power poles.",
                            false
                        );
                    }
                    break;
            }
        }

        private void HandleDRRMOfficer(GameObject interactor)
        {
            if (MissionManager.Instance != null)
            {
                // Ensure Mission 3 registers arrival if player ran directly to Officer
                if (MissionManager.Instance.CurrentMission == MissionPhase.Mission3_Evacuation)
                {
                    MissionManager.Instance.OnPlayerInsideSafeZone();
                    return;
                }

                if (MissionManager.Instance.ReadyForFinalQuiz)
                {
                    if (!quizStartedFromOfficer && GameManager.Instance != null)
                    {
                        quizStartedFromOfficer = true;
                        GameManager.Instance.StartDRRMQuiz();
                    }
                    return;
                }

                MissionPhase phase = MissionManager.Instance.CurrentMission;
                string briefing = phase == MissionPhase.Mission4_RescueCommunity
                    ? $"{MissionManager.Instance.RemainingNPCCount} resident(s) across the Barangay still need guidance! Press [M] to zoom out your Minimap and [Q] for your Rescue Whistle!"
                    : phase == MissionPhase.Mission5_ReliefLogistics
                        ? "We need all 3 Emergency Relief Supply Crates from the Health Clinic, Barangay Hall, and Fire Station delivered here!"
                        : phase == MissionPhase.Mission6_HazardInspection
                            ? "Please place DRRM Warning Cones at all 3 major damaged hazard sites around the Barangay, then return to me for your DRRM Certification Exam!"
                            : "Follow your mission tracker and stay alert for aftershocks!";

                if (HUDManager.Instance != null)
                {
                    HUDManager.Instance.ShowSafetyTip("DRRM COMMANDER BRIEFING", briefing, false);
                }
            }
        }
    }
}
