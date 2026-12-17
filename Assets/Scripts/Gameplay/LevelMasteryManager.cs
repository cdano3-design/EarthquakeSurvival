using UnityEngine;

namespace EarthquakeSurvival
{
    /// <summary>
    /// Persistent 3-Star Mastery Rating & Best Score tracker across all 6 DRRM Locations!
    /// - ★☆☆ (1 Star): Survived and completed all 6 missions.
    /// - ★★☆ (2 Stars): Score >= 2,200 + Zero Elevator/Rush Mistakes + Quiz >= 3/5.
    /// - ★★★ (3 Stars): Score >= 3,000 + Zero Elevator/Rush Mistakes + Hazard Hits <= 1 + Quiz >= 4/5.
    /// Displayed on Main Menu Location Cards and Victory Screen!
    /// </summary>
    public static class LevelMasteryManager
    {
        private const string StarKeyPrefix = "DRRM_LevelStars_";
        private const string BestScoreKeyPrefix = "DRRM_LevelBestScore_";

        public static int EvaluateStars(int totalScore, bool usedElevatorMistake, bool rushedOutsideMistake, int hazardHits, int quizCorrect)
        {
            if (totalScore >= 3000 && !usedElevatorMistake && !rushedOutsideMistake && hazardHits <= 1 && quizCorrect >= 4)
                return 3;
            if (totalScore >= 2200 && !usedElevatorMistake && !rushedOutsideMistake && quizCorrect >= 3)
                return 2;
            return 1;
        }

        public static int RecordLevelVictory(string sceneName, int totalScore, bool usedElevatorMistake, bool rushedOutsideMistake, int hazardHits, int quizCorrect)
        {
            int earned = EvaluateStars(totalScore, usedElevatorMistake, rushedOutsideMistake, hazardHits, quizCorrect);
            int prevStars = GetStars(sceneName);
            if (earned > prevStars)
            {
                PlayerPrefs.SetInt(StarKeyPrefix + sceneName, earned);
            }

            int prevBest = GetBestScore(sceneName);
            if (totalScore > prevBest)
            {
                PlayerPrefs.SetInt(BestScoreKeyPrefix + sceneName, totalScore);
            }

            PlayerPrefs.Save();
            return earned;
        }

        public static int GetStars(string sceneName)
        {
            return Mathf.Clamp(PlayerPrefs.GetInt(StarKeyPrefix + sceneName, 0), 0, 3);
        }

        public static int GetBestScore(string sceneName)
        {
            return Mathf.Max(0, PlayerPrefs.GetInt(BestScoreKeyPrefix + sceneName, 0));
        }

        public static int GetTotalCareerStars()
        {
            int total = 0;
            for (int i = 0; i < LevelManager.Locations.Length; i++)
            {
                total += GetStars(LevelManager.Locations[i].sceneName);
            }
            return total;
        }

        public static int GetMaxCareerStars() => LevelManager.Locations.Length * 3;

        public static string FormatStars(int stars)
        {
            stars = Mathf.Clamp(stars, 0, 3);
            switch (stars)
            {
                case 3: return "★★★";
                case 2: return "★★☆";
                case 1: return "★☆☆";
                default: return "☆☆☆";
            }
        }
    }
}
