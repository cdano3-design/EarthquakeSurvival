using UnityEngine;

namespace EarthquakeSurvival
{
    /// <summary>
    /// Graceful ambient sky bird flock circling high overhead — and scattering frantically upward
    /// whenever an earthquake or aftershock strikes (authentic animal seismic response)!
    /// </summary>
    public class AmbientBirdFlock : MonoBehaviour
    {
        public Vector3 orbitCenter = new Vector3(0f, 24f, -12f);
        public float orbitRadius = 32f;
        public float orbitSpeed = 0.28f;
        public Transform[] leftWings;
        public Transform[] rightWings;

        private float angle;
        private float scatterAltitude;

        private void Start()
        {
            angle = Random.Range(0f, Mathf.PI * 2f);
        }

        private void Update()
        {
            bool quakeNow = EarthquakeSimulator.Instance != null &&
                            (EarthquakeSimulator.Instance.IsEarthquakeActive || EarthquakeSimulator.Instance.IsAftershockActive);
            float spd = quakeNow ? orbitSpeed * 2.6f : orbitSpeed;
            scatterAltitude = Mathf.Lerp(scatterAltitude, quakeNow ? 14f : 0f, Time.deltaTime * 2.2f);

            angle += spd * Time.deltaTime;
            Vector3 nextPos = orbitCenter + new Vector3(
                Mathf.Cos(angle) * orbitRadius,
                scatterAltitude + Mathf.Sin(angle * 2.3f) * 2.0f,
                Mathf.Sin(angle) * orbitRadius
            );

            Vector3 dir = nextPos - transform.position;
            if (dir.sqrMagnitude > 0.001f)
            {
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(dir.normalized), Time.deltaTime * 5f);
            }
            transform.position = nextPos;

            float flapRate = quakeNow ? 16f : 7.5f;
            float flapAngle = Mathf.Sin(Time.time * flapRate) * (quakeNow ? 42f : 24f);
            if (leftWings != null)
            {
                for (int i = 0; i < leftWings.Length; i++)
                    if (leftWings[i] != null) leftWings[i].localRotation = Quaternion.Euler(0f, 0f, flapAngle);
            }
            if (rightWings != null)
            {
                for (int i = 0; i < rightWings.Length; i++)
                    if (rightWings[i] != null) rightWings[i].localRotation = Quaternion.Euler(0f, 0f, -flapAngle);
            }
        }
    }
}
