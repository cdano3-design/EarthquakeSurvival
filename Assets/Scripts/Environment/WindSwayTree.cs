using UnityEngine;

namespace EarthquakeSurvival
{
    /// <summary>
    /// Adds organic wind sway to trees & foliage across all 6 locations —
    /// gentle breeze in Sunny Day/Sunset, dramatic gusting tilt in Typhoon Storm!
    /// </summary>
    public class WindSwayTree : MonoBehaviour
    {
        private Quaternion baseRotation;
        private float phase;

        private void Start()
        {
            baseRotation = transform.localRotation;
            phase = Random.Range(0f, 20f);
        }

        private void Update()
        {
            bool storm = WeatherTimeManager.IsStorm;
            float amp = storm ? 7.5f : 1.8f;
            float freq = storm ? 3.2f : 1.15f;

            float sx = Mathf.Sin(Time.time * freq + phase) * amp;
            float sz = Mathf.Cos(Time.time * (freq * 0.78f) + phase) * (amp * 0.75f);
            transform.localRotation = baseRotation * Quaternion.Euler(sx, 0f, sz);
        }
    }
}
