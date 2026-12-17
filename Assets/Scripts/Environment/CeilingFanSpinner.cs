using UnityEngine;

namespace EarthquakeSurvival
{
    /// <summary>
    /// Smoothly spins classroom ceiling fan blades during normal class,
    /// and realistically coasts to a halt when the earthquake triggers a power outage!
    /// </summary>
    public class CeilingFanSpinner : MonoBehaviour
    {
        public Transform bladesHub;
        public float normalSpinSpeed = 240f;

        private float currentSpeed;

        private void Start()
        {
            currentSpeed = normalSpinSpeed;
        }

        private void Update()
        {
            if (bladesHub == null) return;
            if (GameManager.Instance != null && !GameManager.Instance.IsGameplayActive) return;

            bool powerOut = EarthquakeSimulator.Instance != null && EarthquakeSimulator.Instance.IsPowerOutageActive;
            float target = powerOut ? 0f : normalSpinSpeed;
            currentSpeed = Mathf.MoveTowards(currentSpeed, target, Time.deltaTime * (powerOut ? 65f : 120f));

            if (currentSpeed > 0.5f)
            {
                bladesHub.Rotate(Vector3.up, currentSpeed * Time.deltaTime, Space.Self);
            }
        }
    }
}
