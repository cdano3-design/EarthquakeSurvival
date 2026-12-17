using UnityEngine;

namespace EarthquakeSurvival
{
    /// <summary>
    /// Tall glowing translucent vertical sky beacon highlighting the active outdoor objective
    /// (Evacuation Center or next Community NPC) so players always have crisp visual guidance.
    /// </summary>
    public class ObjectiveBeacon : MonoBehaviour
    {
        public Renderer beamRenderer;
        public float pulseSpeed = 3.2f;

        private Material beamMat;

        private void Awake()
        {
            if (beamRenderer != null)
            {
                beamMat = beamRenderer.material;
                beamMat.EnableKeyword("_EMISSION");
            }
        }

        private void Update()
        {
            if (!gameObject.activeInHierarchy) return;
            float s = 0.85f + 0.18f * Mathf.Sin(Time.time * pulseSpeed);
            transform.localScale = new Vector3(s, 1f, s);
            transform.Rotate(Vector3.up, 35f * Time.deltaTime, Space.World);
        }

        public void SetTarget(Vector3 worldPos, Color beaconColor, bool visible)
        {
            gameObject.SetActive(visible);
            if (!visible) return;

            transform.position = new Vector3(worldPos.x, 0.2f, worldPos.z);
            if (beamMat != null)
            {
                Color c = new Color(beaconColor.r, beaconColor.g, beaconColor.b, 0.28f);
                beamMat.color = c;
                if (beamMat.HasProperty("_BaseColor")) beamMat.SetColor("_BaseColor", c);
                if (beamMat.HasProperty("_EmissionColor")) beamMat.SetColor("_EmissionColor", beaconColor * 1.4f);
            }
        }
    }
}
