using UnityEngine;

namespace EarthquakeSurvival
{
    /// <summary>
    /// Marks a basketball hoop ring as a valid target for player jump shots,
    /// animates the net swish, and live-updates the Gymnasium scoreboard!
    /// </summary>
    public class BasketballHoopTarget : MonoBehaviour
    {
        [Header("Hoop Geometry")]
        public Transform rimCenter;
        public Transform netTransform;
        public Vector3 courtForward = Vector3.right;

        [Header("Live Scoreboard (Optional)")]
        public TextMesh scoreboardText;
        public string scoreboardTitle = "SAN ISIDRO NHS GYM";
        public int homeScore = 78;
        public int guestScore = 74;

        private Vector3 netBaseScale = Vector3.one;
        private Vector3 netBaseLocalPos;
        private float swishTimer;

        private void Awake()
        {
            if (rimCenter == null) rimCenter = transform;
            if (netTransform != null)
            {
                netBaseScale = netTransform.localScale;
                netBaseLocalPos = netTransform.localPosition;
            }
        }

        public Vector3 GetRimWorldPosition()
        {
            return rimCenter != null ? rimCenter.position : transform.position;
        }

        public void OnBasketScored(int shotPoints)
        {
            swishTimer = 0.55f;

            // Keep both hoops on the same court synchronized on the live scoreboard
            BasketballHoopTarget[] allHoops = FindObjectsByType<BasketballHoopTarget>(FindObjectsSortMode.None);
            int nextScore = homeScore + shotPoints;
            for (int i = 0; i < allHoops.Length; i++)
            {
                if (allHoops[i] != null && allHoops[i].scoreboardText == scoreboardText)
                {
                    allHoops[i].homeScore = nextScore;
                }
            }

            if (scoreboardText != null)
            {
                scoreboardText.text = $"{scoreboardTitle}\nHOME {homeScore}  •  Q4 02:14  •  GUEST {guestScore}";
            }
        }

        private void Update()
        {
            if (swishTimer > 0f && netTransform != null)
            {
                swishTimer = Mathf.Max(0f, swishTimer - Time.deltaTime);
                float t = swishTimer / 0.55f;
                float wave = Mathf.Sin((1f - t) * Mathf.PI * 5f) * t;
                netTransform.localScale = new Vector3(
                    netBaseScale.x * (1f + 0.24f * Mathf.Abs(wave)),
                    netBaseScale.y * (1f - 0.16f * wave),
                    netBaseScale.z * (1f + 0.24f * Mathf.Abs(wave))
                );
                netTransform.localPosition = netBaseLocalPos + new Vector3(0f, -0.05f * Mathf.Abs(wave), 0f);

                if (swishTimer <= 0.001f)
                {
                    netTransform.localScale = netBaseScale;
                    netTransform.localPosition = netBaseLocalPos;
                }
            }
        }
    }
}
