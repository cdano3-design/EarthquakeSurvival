using UnityEngine;

namespace EarthquakeSurvival
{
    /// <summary>
    /// Gently drifts stylized clouds across the sky for atmospheric realism.
    /// </summary>
    public class CloudDrift : MonoBehaviour
    {
        public float speed = 0.85f;
        public float wrapMinX = -95f;
        public float wrapMaxX = 95f;

        private void Update()
        {
            Vector3 p = transform.position;
            p.x += speed * Time.deltaTime;
            if (p.x > wrapMaxX) p.x = wrapMinX;
            transform.position = p;
        }
    }
}
