using UnityEngine;

namespace EarthquakeSurvival
{
    /// <summary>
    /// Alternates red and blue emergency lightbar beacons on the DRRM Ambulance and Fire Truck.
    /// </summary>
    public class EmergencyLightbar : MonoBehaviour
    {
        public Renderer redBeaconRenderer;
        public Renderer blueBeaconRenderer;
        public Light emergencyPointLight;
        public float flashFrequency = 5.5f;

        private Material redMat;
        private Material blueMat;

        private void Start()
        {
            if (redBeaconRenderer != null)
            {
                redMat = redBeaconRenderer.material;
                redMat.EnableKeyword("_EMISSION");
            }
            if (blueBeaconRenderer != null)
            {
                blueMat = blueBeaconRenderer.material;
                blueMat.EnableKeyword("_EMISSION");
            }
        }

        private void Update()
        {
            bool redOn = Mathf.Sin(Time.time * flashFrequency * Mathf.PI) > 0f;

            if (redMat != null)
            {
                Color r = redOn ? new Color(1f, 0.12f, 0.10f) * 2.6f : new Color(0.25f, 0.04f, 0.04f);
                redMat.SetColor("_EmissionColor", r);
            }

            if (blueMat != null)
            {
                Color b = !redOn ? new Color(0.12f, 0.45f, 1f) * 2.6f : new Color(0.04f, 0.08f, 0.25f);
                blueMat.SetColor("_EmissionColor", b);
            }

            if (emergencyPointLight != null)
            {
                emergencyPointLight.color = redOn ? new Color(1f, 0.25f, 0.2f) : new Color(0.25f, 0.55f, 1f);
            }
        }
    }
}
