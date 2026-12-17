using UnityEngine;

namespace EarthquakeSurvival
{
    public enum WeatherTimeMode
    {
        SunnyDay = 0,
        GoldenSunset = 1,
        NightEmergency = 2,
        TyphoonStorm = 3
    }

    /// <summary>
    /// Persistent Dynamic Weather & Time-of-Day selection (toggleable on Main Menu OR anytime in-game with [T]):
    /// - Sunny Day: Clear bright daylight
    /// - Golden Sunset: Dramatic warm amber twilight & long shadows
    /// - Night Emergency: Dark night sky where [F] Flashlight & fire flames shine dramatically!
    /// - Typhoon Night Storm: Heavy 3D rain, gusting wind, lightning flashes & thunder rumble!
    /// </summary>
    public static class WeatherTimeManager
    {
        private const string PrefKey = "DRRM_WeatherTimeMode";

        public static WeatherTimeMode CurrentMode
        {
            get => (WeatherTimeMode)Mathf.Clamp(PlayerPrefs.GetInt(PrefKey, 0), 0, 3);
            set
            {
                PlayerPrefs.SetInt(PrefKey, (int)value);
                PlayerPrefs.Save();
            }
        }

        public static bool IsNightOrStorm => CurrentMode == WeatherTimeMode.NightEmergency || CurrentMode == WeatherTimeMode.TyphoonStorm;
        public static bool IsStorm => CurrentMode == WeatherTimeMode.TyphoonStorm;

        public static void CycleMode()
        {
            CurrentMode = (WeatherTimeMode)(((int)CurrentMode + 1) % 4);
        }

        public static string DisplayName => CurrentMode switch
        {
            WeatherTimeMode.GoldenSunset => "GOLDEN SUNSET",
            WeatherTimeMode.NightEmergency => "NIGHT EMERGENCY",
            WeatherTimeMode.TyphoonStorm => "TYPHOON STORM (RAIN + LIGHTNING)",
            _ => "SUNNY DAY"
        };

        public static string ShortHUDLabel => CurrentMode switch
        {
            WeatherTimeMode.GoldenSunset => "[T] SUNSET",
            WeatherTimeMode.NightEmergency => "[T] NIGHT",
            WeatherTimeMode.TyphoonStorm => "[T] STORM",
            _ => "[T] DAY"
        };

        public static Color ButtonColor => CurrentMode switch
        {
            WeatherTimeMode.GoldenSunset => new Color(0.84f, 0.44f, 0.14f),
            WeatherTimeMode.NightEmergency => new Color(0.14f, 0.20f, 0.44f),
            WeatherTimeMode.TyphoonStorm => new Color(0.18f, 0.28f, 0.36f),
            _ => new Color(0.20f, 0.56f, 0.78f)
        };
    }
}
