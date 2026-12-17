using System.Text;
using UnityEngine;

namespace EarthquakeSurvival
{
    public enum AchievementId
    {
        QuickDucker = 0,
        FirefighterHero = 1,
        BreachAndRescue = 2,
        RubbleSavior = 3,
        CalmInChaos = 4,
        NoElevatorDiscipline = 5,
        StormSurvivor = 6,
        PHIVOLCSScholar = 7
    }

    public struct AchievementInfo
    {
        public AchievementId id;
        public string title;
        public string description;
    }

    /// <summary>
    /// Persistent 8-Badge DRRM Achievement System awarding live in-game golden badge toasts
    /// and displaying career badges in the Main Menu Wardrobe / Achievements panel!
    /// </summary>
    public static class AchievementManager
    {
        private const string PrefPrefix = "DRRM_Ach_";

        public static readonly AchievementInfo[] All =
        {
            new AchievementInfo { id = AchievementId.QuickDucker, title = "QUICK DUCKER", description = "Ducked into cover within 4s of earthquake shaking!" },
            new AchievementInfo { id = AchievementId.FirefighterHero, title = "FIREFIGHTER HERO", description = "Extinguished a post-quake fire using [3] Fire Extinguisher!" },
            new AchievementInfo { id = AchievementId.BreachAndRescue, title = "BREACH & RESCUE", description = "Pried open a jammed door using [4] Rescue Crowbar!" },
            new AchievementInfo { id = AchievementId.RubbleSavior, title = "RUBBLE SAVIOR", description = "Cleared debris to free a survivor trapped under rubble!" },
            new AchievementInfo { id = AchievementId.CalmInChaos, title = "CALM IN THE CHAOS", description = "Intercepted & calmed a panicking resident running to danger!" },
            new AchievementInfo { id = AchievementId.NoElevatorDiscipline, title = "NO-ELEVATOR DISCIPLINE", description = "Completed a level without ever using an elevator/escalator!" },
            new AchievementInfo { id = AchievementId.StormSurvivor, title = "NIGHT / STORM SURVIVOR", description = "Completed a level during Night Emergency or Typhoon Storm!" },
            new AchievementInfo { id = AchievementId.PHIVOLCSScholar, title = "PHIVOLCS SCHOLAR", description = "Scored 5/5 (100%) on a PHIVOLCS / NDRRMC Level Quiz!" }
        };

        public static bool IsUnlocked(AchievementId id)
        {
            return PlayerPrefs.GetInt(PrefPrefix + (int)id, 0) == 1;
        }

        public static void Unlock(AchievementId id)
        {
            if (IsUnlocked(id)) return;
            PlayerPrefs.SetInt(PrefPrefix + (int)id, 1);
            PlayerPrefs.Save();

            AchievementInfo info = All[(int)id];
            if (AudioManager.Instance != null) AudioManager.Instance.PlayQuizCorrect();
            if (HUDManager.Instance != null)
            {
                HUDManager.Instance.ShowAchievementToast(info.title, info.description);
            }
        }

        public static int UnlockedCount()
        {
            int c = 0;
            for (int i = 0; i < All.Length; i++)
                if (IsUnlocked(All[i].id)) c++;
            return c;
        }

        public static string BuildBadgeSummaryLine()
        {
            StringBuilder sb = new StringBuilder();
            sb.Append($"ACHIEVEMENT BADGES ({UnlockedCount()}/{All.Length}): ");
            bool any = false;
            for (int i = 0; i < All.Length; i++)
            {
                if (IsUnlocked(All[i].id))
                {
                    if (any) sb.Append(" • ");
                    sb.Append($"[★ {All[i].title}]");
                    any = true;
                }
            }
            if (!any) sb.Append("Complete actions in-game to unlock badges!");
            return sb.ToString();
        }
    }
}
