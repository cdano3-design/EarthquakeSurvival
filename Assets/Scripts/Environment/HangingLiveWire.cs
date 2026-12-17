using UnityEngine;

namespace EarthquakeSurvival
{
    /// <summary>
    /// Renders a realistic sagging, swaying hanging electrical wire strung from a utility pole
    /// down to a fallen pole or dangling tip, whipping during earthquakes & emitting live sparks.
    /// </summary>
    [RequireComponent(typeof(LineRenderer))]
    public class HangingLiveWire : MonoBehaviour
    {
        public Transform anchorStart;
        public Transform anchorEnd;
        public Transform sparkTipTransform;
        public int segments = 12;
        public float sagAmount = 1.6f;
        public float swayAmplitude = 0.22f;
        public float swaySpeed = 2.6f;

        private LineRenderer line;
        private float phase;

        private void Awake()
        {
            line = GetComponent<LineRenderer>();
            line.positionCount = Mathf.Max(3, segments);
            line.useWorldSpace = true;
            phase = Random.Range(0f, 10f);
        }

        private void LateUpdate()
        {
            if (line == null || anchorStart == null || anchorEnd == null) return;

            bool quakeNow = EarthquakeSimulator.Instance != null &&
                            (EarthquakeSimulator.Instance.IsEarthquakeActive || EarthquakeSimulator.Instance.IsAftershockActive);

            float swayMult = quakeNow ? 3.2f : 1.0f;
            float freq = quakeNow ? swaySpeed * 2.8f : swaySpeed;
            Vector3 p0 = anchorStart.position;
            Vector3 p1 = anchorEnd.position;

            int count = line.positionCount;
            for (int i = 0; i < count; i++)
            {
                float t = i / (float)(count - 1);
                Vector3 pos = Vector3.Lerp(p0, p1, t);
                // Parabolic catenary sag + wind/quake sway
                float arch = 4f * t * (1f - t);
                pos.y -= sagAmount * arch;
                float sway = Mathf.Sin(Time.time * freq + phase + t * 2.5f) * swayAmplitude * swayMult * arch;
                pos.x += sway;
                pos.z += sway * 0.6f;
                line.SetPosition(i, pos);
            }

            if (sparkTipTransform != null)
            {
                sparkTipTransform.position = line.GetPosition(count - 1);
            }
        }
    }
}
