using UnityEngine;

namespace EarthquakeSurvival
{
    /// <summary>
    /// Gently faces a floating 3D world label toward the active camera horizontally
    /// and hides distant labels cleanly so room/street signs stay crisp and uncluttered.
    /// </summary>
    public class BillboardLabel : MonoBehaviour
    {
        public float maxVisibleDistance = 24f;

        private Camera cachedCam;
        private MeshRenderer cachedRenderer;

        private void Awake()
        {
            cachedRenderer = GetComponent<MeshRenderer>();
        }

        private void LateUpdate()
        {
            if (cachedCam == null) cachedCam = Camera.main;
            if (cachedCam == null) return;

            Vector3 dir = transform.position - cachedCam.transform.position;
            float sqrDist = dir.sqrMagnitude;

            if (cachedRenderer != null)
            {
                bool shouldShow = sqrDist <= maxVisibleDistance * maxVisibleDistance;
                if (cachedRenderer.enabled != shouldShow) cachedRenderer.enabled = shouldShow;
                if (!shouldShow) return;
            }

            dir.y = 0f;
            if (dir.sqrMagnitude > 0.001f)
            {
                transform.rotation = Quaternion.LookRotation(dir);
            }
        }
    }
}
