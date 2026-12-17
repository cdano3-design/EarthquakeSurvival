using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace EarthquakeSurvival
{
    /// <summary>
    /// Transforms the opening cinematic flyover overlay into an authentic
    /// "DRRM NEWS 24 — LIVE PHIVOLCS SEISMIC BROADCAST" with a pulsing LIVE red dot,
    /// location-specific anchor headline, and scrolling breaking news ticker!
    /// </summary>
    public class NewsBroadcastIntroUI : MonoBehaviour
    {
        public Image liveDotImage;
        public Text headlineText;
        public Text tickerText;

        private string fullTicker = "";
        private float scrollTimer;

        private void OnEnable()
        {
            string scene = SceneManager.GetActiveScene().name;
            LocationInfo loc = LevelManager.GetBySceneName(scene);

            if (headlineText != null)
            {
                headlineText.text = $"BREAKING NEWS — {loc.displayName}: PHIVOLCS SEISMIC ALERT!";
            }

            fullTicker =
                $"  +++ PHIVOLCS ADVISORY ({loc.shortTag}): {loc.safeSpotsSummary}  +++  " +
                $"{loc.hazardsSummary}  +++  NDRRMC REMINDER: [3] Fire Extinguisher • [4] Crowbar • [R] Radio Dispatch • [T] Weather • [B] VR Mode  +++  [Press SPACE to Begin]  ";

            if (tickerText != null) tickerText.text = fullTicker;
        }

        private void Update()
        {
            if (liveDotImage != null)
            {
                float alpha = 0.35f + 0.65f * (0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 8f));
                liveDotImage.color = new Color(1f, 0.16f, 0.16f, alpha);
            }

            if (tickerText != null && !string.IsNullOrEmpty(fullTicker))
            {
                scrollTimer += Time.unscaledDeltaTime * 16f;
                int offset = Mathf.FloorToInt(scrollTimer) % fullTicker.Length;
                tickerText.text = fullTicker.Substring(offset) + fullTicker.Substring(0, offset);
            }
        }
    }
}
