using UnityEngine;

namespace EarthquakeSurvival
{
    /// <summary>
    /// Gently waves the Philippine National Flag in the breeze, with stronger fluttering
    /// during Typhoon Night Storm weather!
    /// </summary>
    public class FlagWaveAnimator : MonoBehaviour
    {
        public float baseWaveSpeed = 3.2f;
        public float baseWaveAngle = 7.5f;

        private Quaternion baseLocalRot;
        private float phase;

        private void Start()
        {
            baseLocalRot = transform.localRotation;
            phase = Random.Range(0f, 6.28f);
        }

        private void Update()
        {
            if (Time.timeScale <= 0.001f) return;

            bool storm = WeatherTimeManager.IsStorm;
            float speed = storm ? baseWaveSpeed * 2.2f : baseWaveSpeed;
            float amp = storm ? baseWaveAngle * 1.9f : baseWaveAngle;
            float yaw = Mathf.Sin(Time.time * speed + phase) * amp;
            float roll = Mathf.Cos(Time.time * speed * 1.4f + phase) * (amp * 0.25f);
            transform.localRotation = baseLocalRot * Quaternion.Euler(0f, yaw, roll);
        }
    }
}
