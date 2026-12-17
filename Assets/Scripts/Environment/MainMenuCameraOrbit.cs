using UnityEngine;

namespace EarthquakeSurvival
{
    /// <summary>
    /// Smooth cinematic camera orbit over the 3D neighborhood town for the Main Menu scene.
    /// </summary>
    public class MainMenuCameraOrbit : MonoBehaviour
    {
        public Vector3 lookTarget = new Vector3(12f, 2f, -16f);
        public float orbitRadius = 38f;
        public float height = 16f;
        public float orbitSpeed = 6.5f;

        private float angle;

        private void Update()
        {
            angle += orbitSpeed * Time.deltaTime;
            float rad = angle * Mathf.Deg2Rad;

            Vector3 pos = lookTarget + new Vector3(Mathf.Cos(rad) * orbitRadius, height, Mathf.Sin(rad) * orbitRadius);
            transform.position = pos;
            transform.LookAt(lookTarget);
        }
    }
}
