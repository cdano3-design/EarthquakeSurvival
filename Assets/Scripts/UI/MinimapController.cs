using UnityEngine;

namespace EarthquakeSurvival
{
    /// <summary>
    /// Top-down orthographic Minimap camera smoothly tracking the player with [M] key
    /// zoom toggle between Local Street View (38m) and Full Barangay Overview (105m)!
    /// </summary>
    public class MinimapController : MonoBehaviour
    {
        public Transform playerTarget;
        public Transform playerArrowMarker;
        public float cameraHeight = 68f;
        public float localZoomSize = 38f;
        public float barangayZoomSize = 105f;

        private Camera minimapCam;
        private bool isOverviewMode;

        private void Awake()
        {
            minimapCam = GetComponent<Camera>();
        }

        private void Update()
        {
            if (GameManager.Instance != null && !GameManager.Instance.IsGameplayActive) return;

            if (Input.GetKeyDown(KeyCode.M))
            {
                isOverviewMode = !isOverviewMode;
                if (AudioManager.Instance != null) AudioManager.Instance.PlayUIClick();
            }

            if (minimapCam != null)
            {
                float targetSize = isOverviewMode ? barangayZoomSize : localZoomSize;
                minimapCam.orthographicSize = Mathf.Lerp(minimapCam.orthographicSize, targetSize, Time.deltaTime * 8f);
            }
        }

        private void LateUpdate()
        {
            if (playerTarget == null)
            {
                PlayerController pc = FindFirstObjectByType<PlayerController>();
                if (pc != null) playerTarget = pc.transform;
                if (playerTarget == null) return;
            }

            Vector3 targetCamPos = isOverviewMode
                ? new Vector3(-6f, cameraHeight, -12f)
                : new Vector3(playerTarget.position.x, cameraHeight, playerTarget.position.z);

            transform.position = Vector3.Lerp(transform.position, targetCamPos, Time.deltaTime * 8f);
            transform.rotation = Quaternion.Euler(90f, 0f, 0f);

            if (playerArrowMarker != null)
            {
                playerArrowMarker.position = new Vector3(playerTarget.position.x, 16f, playerTarget.position.z);
                playerArrowMarker.rotation = Quaternion.Euler(0f, playerTarget.eulerAngles.y, 0f);
                float arrowScale = isOverviewMode ? 2.4f : 1.0f;
                playerArrowMarker.localScale = Vector3.Lerp(playerArrowMarker.localScale, Vector3.one * arrowScale, Time.deltaTime * 8f);
            }
        }
    }
}
