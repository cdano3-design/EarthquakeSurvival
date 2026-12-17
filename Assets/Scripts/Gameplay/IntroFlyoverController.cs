using UnityEngine;

namespace EarthquakeSurvival
{
    /// <summary>
    /// Smooth 4.5-second skippable ([Space]) cinematic town flyover intro when a game starts,
    /// sweeping over the neighborhood before smoothly handing control to the Player!
    /// </summary>
    public class IntroFlyoverController : MonoBehaviour
    {
        public Camera flyoverCamera;
        public Camera playerCamera;
        public GameObject introBannerOverlay;
        public float duration = 4.5f;

        public Vector3 startPos = new Vector3(-28f, 18f, -44f);
        public Vector3 endPos = new Vector3(4f, 9f, -18f);
        public Vector3 lookStart = new Vector3(16f, 2f, -20f);
        public Vector3 lookEnd = new Vector3(0f, 2.2f, 0f);

        private float elapsed;
        private bool finished;

        private void Start()
        {
            if (flyoverCamera == null || playerCamera == null)
            {
                FinishIntro();
                return;
            }

            flyoverCamera.enabled = true;
            playerCamera.enabled = false;
            if (introBannerOverlay != null) introBannerOverlay.SetActive(true);
            if (GameManager.Instance != null) GameManager.Instance.SetIntroPlaying(true);

            flyoverCamera.transform.position = startPos;
            flyoverCamera.transform.LookAt(lookStart);
        }

        private void Update()
        {
            if (finished) return;

            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / Mathf.Max(0.1f, duration));
            float smooth = t * t * (3f - 2f * t);

            if (flyoverCamera != null)
            {
                flyoverCamera.transform.position = Vector3.Lerp(startPos, endPos, smooth);
                Vector3 lookTarget = Vector3.Lerp(lookStart, lookEnd, smooth);
                flyoverCamera.transform.LookAt(lookTarget);
            }

            if (elapsed >= duration || Input.GetKeyDown(KeyCode.Space) || Input.GetMouseButtonDown(0))
            {
                FinishIntro();
            }
        }

        private void FinishIntro()
        {
            if (finished) return;
            finished = true;

            if (flyoverCamera != null) flyoverCamera.gameObject.SetActive(false);
            if (playerCamera != null) playerCamera.enabled = true;
            if (introBannerOverlay != null) introBannerOverlay.SetActive(false);
            if (GameManager.Instance != null) GameManager.Instance.SetIntroPlaying(false);
        }
    }
}
