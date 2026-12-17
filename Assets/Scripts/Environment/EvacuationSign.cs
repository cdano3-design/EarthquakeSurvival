using UnityEngine;

namespace EarthquakeSurvival
{
    /// <summary>
    /// Luminous green Evacuation Route signboard that gently pulses during evacuation missions
    /// to clearly guide players toward the safe open area.
    /// </summary>
    public class EvacuationSign : MonoBehaviour
    {
        public Renderer signFaceRenderer;
        public Color baseEmission = new Color(0.08f, 0.55f, 0.25f);
        public float pulseSpeed = 3.0f;

        private Material matInstance;

        private void Start()
        {
            if (signFaceRenderer != null)
            {
                matInstance = signFaceRenderer.material;
                matInstance.EnableKeyword("_EMISSION");
            }
        }

        private void Update()
        {
            if (matInstance == null) return;
            bool activePhase = MissionManager.Instance == null ||
                               MissionManager.Instance.CurrentMission >= MissionPhase.Mission3_Evacuation;
            float mult = activePhase ? (0.45f + 0.35f * (0.5f + 0.5f * Mathf.Sin(Time.time * pulseSpeed))) : 0.15f;
            matInstance.SetColor("_EmissionColor", baseEmission * mult);
        }
    }
}
