using UnityEngine;

namespace EarthquakeSurvival
{
    /// <summary>
    /// Controls the 3D Community Emergency Siren Tower's rotating red alert beacon
    /// whenever the earthquake or aftershock warning siren is active.
    /// </summary>
    public class SirenTowerBeacon : MonoBehaviour
    {
        public Transform rotatingBeaconHead;
        public Renderer beaconLensRenderer;
        public Light alertLight;
        public float spinSpeed = 320f;

        private Material lensMat;

        private void Start()
        {
            if (beaconLensRenderer != null)
            {
                lensMat = beaconLensRenderer.material;
                lensMat.EnableKeyword("_EMISSION");
            }
        }

        private void Update()
        {
            bool sirenActive = EarthquakeSimulator.Instance != null &&
                               (EarthquakeSimulator.Instance.IsEarthquakeActive || EarthquakeSimulator.Instance.IsAftershockActive);

            if (alertLight != null) alertLight.enabled = sirenActive;

            if (sirenActive && rotatingBeaconHead != null)
            {
                rotatingBeaconHead.Rotate(Vector3.up, spinSpeed * Time.deltaTime, Space.World);
            }

            if (lensMat != null)
            {
                float pulse = sirenActive ? (1.2f + 1.4f * (0.5f + 0.5f * Mathf.Sin(Time.time * 10f))) : 0.15f;
                lensMat.SetColor("_EmissionColor", new Color(1f, 0.14f, 0.10f) * pulse);
            }
        }
    }
}
