using UnityEngine;

namespace EarthquakeSurvival
{
    public enum GameDifficulty
    {
        Easy = 0,
        Normal = 1,
        Hard = 2
    }

    /// <summary>
    /// Full 3-Tier Difficulty Manager (Easy / Normal / Hard) controlling:
    /// - Earthquake Magnitude, Duration & Shake Intensity
    /// - Falling Object Frequency & Randomness Intensity
    /// - Unpredictable Aftershock Frequency & Magnitude Range
    /// - Damage, Bleeding Risk, Water/Food Drain & Score Multiplier
    /// </summary>
    public static class DifficultyManager
    {
        private const string PrefKey = "DRRM_DifficultyTier";

        public static GameDifficulty CurrentDifficulty
        {
            get => (GameDifficulty)Mathf.Clamp(PlayerPrefs.GetInt(PrefKey, (int)GameDifficulty.Normal), 0, 2);
            set
            {
                PlayerPrefs.SetInt(PrefKey, (int)value);
                PlayerPrefs.Save();
            }
        }

        // Backward-compatible property for existing references
        public static bool IsRealisticDrill
        {
            get => CurrentDifficulty == GameDifficulty.Hard;
            set => CurrentDifficulty = value ? GameDifficulty.Hard : GameDifficulty.Normal;
        }

        public static void CycleDifficulty()
        {
            int next = ((int)CurrentDifficulty + 1) % 3;
            CurrentDifficulty = (GameDifficulty)next;
        }

        public static string ShortTag => CurrentDifficulty switch
        {
            GameDifficulty.Easy => "EASY",
            GameDifficulty.Hard => "HARD",
            _ => "NORMAL"
        };

        public static string ModeDisplayName => CurrentDifficulty switch
        {
            GameDifficulty.Easy => "EASY  (M 6.5 • Mild Aftershocks • 0.85x PTS)",
            GameDifficulty.Hard => "HARD  (M 7.8 • Intense Random Quakes • 1.6x PTS)",
            _ => "NORMAL  (M 7.2 • Realistic Aftershocks • 1.0x PTS)"
        };

        public static Color ModeAccentColor => CurrentDifficulty switch
        {
            GameDifficulty.Easy => new Color(0.16f, 0.66f, 0.38f),
            GameDifficulty.Hard => new Color(0.80f, 0.18f, 0.18f),
            _ => new Color(0.80f, 0.52f, 0.12f)
        };

        public static float ScoreMultiplier => CurrentDifficulty switch
        {
            GameDifficulty.Easy => 0.85f,
            GameDifficulty.Hard => 1.60f,
            _ => 1.00f
        };

        public static float DamageMultiplier => CurrentDifficulty switch
        {
            GameDifficulty.Easy => 0.65f,
            GameDifficulty.Hard => 1.45f,
            _ => 1.00f
        };

        public static float SurvivalDrainMultiplier => CurrentDifficulty switch
        {
            GameDifficulty.Easy => 0.65f,
            GameDifficulty.Hard => 1.35f,
            _ => 1.00f
        };

        // Main Quake Parameters
        public static float MainQuakeMagnitude => CurrentDifficulty switch
        {
            GameDifficulty.Easy => 6.5f,
            GameDifficulty.Hard => 7.8f,
            _ => 7.2f
        };

        public static float MainQuakeDuration => CurrentDifficulty switch
        {
            GameDifficulty.Easy => 13.0f,
            GameDifficulty.Hard => 20.0f,
            _ => 16.0f
        };

        public static float MainQuakeShake => CurrentDifficulty switch
        {
            GameDifficulty.Easy => 0.18f,
            GameDifficulty.Hard => 0.34f,
            _ => 0.25f
        };

        // Random Falling Object Speed Multiplier (lower = faster/more frequent falling objects)
        public static float FallingIntervalMultiplier => CurrentDifficulty switch
        {
            GameDifficulty.Easy => 1.45f,
            GameDifficulty.Hard => 0.62f,
            _ => 1.00f
        };

        // Unpredictable Aftershock Timing & Strength
        public static float AftershockMinDelay => CurrentDifficulty switch
        {
            GameDifficulty.Easy => 52f,
            GameDifficulty.Hard => 18f,
            _ => 30f
        };

        public static float AftershockMaxDelay => CurrentDifficulty switch
        {
            GameDifficulty.Easy => 86f,
            GameDifficulty.Hard => 38f,
            _ => 58f
        };

        public static float AftershockMinMag => CurrentDifficulty switch
        {
            GameDifficulty.Easy => 4.4f,
            GameDifficulty.Hard => 5.4f,
            _ => 4.8f
        };

        public static float AftershockMaxMag => CurrentDifficulty switch
        {
            GameDifficulty.Easy => 5.2f,
            GameDifficulty.Hard => 6.7f,
            _ => 6.1f
        };
    }
}
