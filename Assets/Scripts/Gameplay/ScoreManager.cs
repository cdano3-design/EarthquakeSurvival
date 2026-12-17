using System.Text;
using UnityEngine;

namespace EarthquakeSurvival
{
    /// <summary>
    /// Decision-Based DRRM Score Manager rewarding real PHIVOLCS & NDRRMC safety decisions:
    /// - Ducked Immediately (<= 4.0s reaction bonus)
    /// - Did NOT Use Elevator / Stopped Escalator
    /// - Waited Until Shaking Stopped (did NOT rush outside)
    /// - Used Battery Flashlight During Power Outage (no candles/flames)
    /// - Shut Off Gas / Breaker, Bandaged Wounds, Survived Unpredictable Aftershocks & Passed Quiz!
    /// </summary>
    public class ScoreManager : MonoBehaviour
    {
        public static ScoreManager Instance { get; private set; }

        [Header("Score & Decision State")]
        public int totalScore;
        public int suppliesCollected;
        public int totalSupplies = 4;
        public bool performedDropCoverHold;
        public bool duckedImmediately;
        public bool evacuatedSafely;
        public bool aftershockSurvived;
        public int aftershocksSurvivedCount;
        public bool utilityShutoffDone;
        public bool usedFlashlightInOutage;
        public bool usedElevatorMistake;
        public bool rushedOutsideMistake;
        public int woundsBandaged;
        public int hazardHits;
        public int npcsRescued;
        public int totalNPCs = 6;
        public int reliefCratesCollected;
        public int totalReliefCrates = 3;
        public int hazardsMarked;
        public int totalHazards = 3;
        public int rubbleRescued;
        public int totalRubble = 2;
        public int panickersCalmed;
        public int totalPanickers = 2;
        public int quizCorrect;
        public int quizTotal = 5;

        private bool evacuationDecisionBonusAwarded;
        private int currentHeroStreak;
        private int bestHeroStreak;
        private float lastPositiveDecisionTime = -100f;
        private const float StreakWindowSeconds = 28f;

        public int CurrentHeroStreak => (Time.time - lastPositiveDecisionTime <= StreakWindowSeconds) ? currentHeroStreak : 0;
        public int BestHeroStreak => bestHeroStreak;
        public float StreakMultiplier
        {
            get
            {
                int s = CurrentHeroStreak;
                if (s >= 5) return 2.00f;
                if (s >= 3) return 1.50f;
                if (s >= 2) return 1.25f;
                return 1.00f;
            }
        }

        public void ResetHeroStreak()
        {
            currentHeroStreak = 0;
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
        }

        private void Start()
        {
            UpdateHUD();
        }

        public void AddScore(int points, string reason)
        {
            if (points >= 25)
            {
                if (Time.time - lastPositiveDecisionTime <= StreakWindowSeconds)
                {
                    currentHeroStreak++;
                }
                else
                {
                    currentHeroStreak = 1;
                }
                lastPositiveDecisionTime = Time.time;
                if (currentHeroStreak > bestHeroStreak) bestHeroStreak = currentHeroStreak;
            }

            float outfitBonus = ProgressionRewardManager.EquippedOutfit.scoreBonusMult;
            float streakMult = StreakMultiplier;
            int scaled = Mathf.RoundToInt(points * DifficultyManager.ScoreMultiplier * outfitBonus * streakMult);
            totalScore += scaled;
            if (HUDManager.Instance != null)
            {
                string streakTag = currentHeroStreak >= 2 ? $" [x{currentHeroStreak} STREAK!]" : "";
                HUDManager.Instance.ShowScoreDelta($"+{scaled} pts{streakTag}: {reason}", true);
            }
            UpdateHUD();
        }

        public void DeductScore(int points, string reason)
        {
            ResetHeroStreak();
            totalScore = Mathf.Max(0, totalScore - points);
            if (HUDManager.Instance != null)
            {
                HUDManager.Instance.ShowScoreDelta($"-{points} pts: {reason}", false);
            }
            UpdateHUD();
        }

        public void RecordSupplyCollected() => suppliesCollected++;
        public void RecordDropCoverHoldSuccess() => performedDropCoverHold = true;
        public void RecordDuckedImmediately()
        {
            if (duckedImmediately) return;
            duckedImmediately = true;
            AddScore(200, "PHIVOLCS Quick Reaction — Ducked Immediately!");
            AchievementManager.Unlock(AchievementId.QuickDucker);
        }
        public void RecordSafeEvacuation() => evacuatedSafely = true;
        public void RecordAftershockSurvived()
        {
            aftershockSurvived = true;
            aftershocksSurvivedCount++;
        }
        public void RecordUtilityShutoff() => utilityShutoffDone = true;
        public void RecordFlashlightInBlackout() => usedFlashlightInOutage = true;
        public void RecordElevatorMistake()
        {
            usedElevatorMistake = true;
            ResetHeroStreak();
        }
        public void RecordRushedOutsideMistake()
        {
            rushedOutsideMistake = true;
            ResetHeroStreak();
        }
        public void RecordWoundBandaged() => woundsBandaged++;
        public void RecordHazardHit()
        {
            hazardHits++;
            ResetHeroStreak();
        }
        public void RecordNPCRescued() => npcsRescued++;
        public void RecordReliefCrateCollected() => reliefCratesCollected++;
        public void RecordHazardMarked() => hazardsMarked++;

        public void AwardEvacuationDecisionBonuses()
        {
            if (evacuationDecisionBonusAwarded) return;
            evacuationDecisionBonusAwarded = true;

            if (!usedElevatorMistake)
            {
                AddScore(150, "NDRRMC Decision Bonus: Did NOT Use Elevator!");
            }
            if (!rushedOutsideMistake)
            {
                AddScore(125, "PHIVOLCS Decision Bonus: Waited Until Shaking Stopped!");
            }
        }

        public void RecordRubbleRescued()
        {
            rubbleRescued++;
            AchievementManager.Unlock(AchievementId.RubbleSavior);
            if (HUDManager.Instance != null) HUDManager.Instance.UpdateSideObjectives(rubbleRescued, totalRubble, panickersCalmed, totalPanickers);
        }
        public void RecordPanickerCalmed()
        {
            panickersCalmed++;
            AchievementManager.Unlock(AchievementId.CalmInChaos);
            if (HUDManager.Instance != null) HUDManager.Instance.UpdateSideObjectives(rubbleRescued, totalRubble, panickersCalmed, totalPanickers);
        }
        public void RecordQuizResult(int correct, int total)
        {
            quizCorrect = correct;
            quizTotal = total;
        }

        public string GetSafetyGrade()
        {
            if (totalScore >= 3200 && !usedElevatorMistake && !rushedOutsideMistake && hazardHits == 0 && quizCorrect >= 4)
                return "RANK S — PHIVOLCS / NDRRMC MASTER RESPONDER";
            if (totalScore >= 2400 && !usedElevatorMistake && hazardHits <= 1)
                return "RANK A — CERTIFIED DRRM LEADER";
            if (totalScore >= 1600)
                return "RANK B — PREPARED SURVIVOR";
            return "RANK C — DRRM SAFETY TRAINEE";
        }

        public string BuildSafetyKnowledgeReport()
        {
            int passedChecks = 0;
            const int totalChecks = 8;
            StringBuilder sb = new StringBuilder();

            if (duckedImmediately) passedChecks++;
            sb.AppendLine(duckedImmediately
                ? "[PASS +200] Quick Reaction: Ducked immediately when shaking began!"
                : "[TIP] Quick Reaction: Duck, Cover & Hold within 4s of first shaking.");

            bool elevatorOk = !usedElevatorMistake;
            if (elevatorOk) passedChecks++;
            sb.AppendLine(elevatorOk
                ? "[PASS +150] Elevator Safety: Did NOT use elevators or stopped escalators!"
                : "[MISTAKE] Elevator Safety: Attempted to use an elevator/escalator!");

            bool stayInsideOk = !rushedOutsideMistake;
            if (stayInsideOk) passedChecks++;
            sb.AppendLine(stayInsideOk
                ? "[PASS +125] Quake Discipline: Stayed under cover until shaking stopped!"
                : "[MISTAKE] Quake Discipline: Rushed toward exit during active shaking!");

            if (usedFlashlightInOutage) passedChecks++;
            sb.AppendLine(usedFlashlightInOutage
                ? "[PASS +100] Blackout Fire Safety: Used battery Flashlight [F] (no flames)!"
                : "[TIP] Blackout Safety: Press [F] for Flashlight during power outages.");

            bool hazardOk = hazardHits == 0;
            if (hazardOk) passedChecks++;
            sb.AppendLine(hazardOk
                ? $"[PASS] Hazard Avoidance: Zero hazard hits! ({aftershocksSurvivedCount} aftershock(s) survived)"
                : $"[REVIEW] Hazard Avoidance: Hit unsafe hazards {hazardHits} time(s).");

            bool rescueOk = npcsRescued >= totalNPCs;
            if (rescueOk) passedChecks++;
            sb.AppendLine(rescueOk
                ? $"[PASS] Community Rescue: Saved {npcsRescued}/{totalNPCs} | Rubble: {rubbleRescued} | Calmed: {panickersCalmed}"
                : $"[REVIEW] Community Rescue: Saved {npcsRescued}/{totalNPCs} people");

            bool reliefAndHazOk = reliefCratesCollected >= totalReliefCrates && hazardsMarked >= totalHazards;
            if (reliefAndHazOk) passedChecks++;
            sb.AppendLine($"[{(reliefAndHazOk ? "PASS" : "REVIEW")}] Relief Crates ({reliefCratesCollected}/{totalReliefCrates}) & Hazards Marked ({hazardsMarked}/{totalHazards})");

            bool quizOk = quizCorrect >= 4;
            if (quizOk) passedChecks++;
            sb.AppendLine(quizOk
                ? $"[PASS] PHIVOLCS/NDRRMC Level Quiz: {quizCorrect}/{quizTotal} Correct!"
                : $"[REVIEW] PHIVOLCS/NDRRMC Level Quiz: {quizCorrect}/{quizTotal} Correct");

            int pct = Mathf.RoundToInt((passedChecks / (float)totalChecks) * 100f);
            sb.Append($"Decision Mastery [{DifficultyManager.ShortTag}]: {pct}% ({passedChecks}/{totalChecks})");
            return sb.ToString();
        }

        private void UpdateHUD()
        {
            if (HUDManager.Instance != null)
            {
                HUDManager.Instance.UpdateScore(totalScore);
            }
        }
    }
}
