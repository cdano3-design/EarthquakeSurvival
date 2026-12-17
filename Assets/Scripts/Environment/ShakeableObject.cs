using UnityEngine;

namespace EarthquakeSurvival
{
    public enum ShakeMotionType
    {
        Vibration,
        Sway,
        Combined
    }

    /// <summary>
    /// Makes furniture, lamps, trees, streetlights, and props realistically vibrate or sway
    /// during the earthquake simulation.
    /// </summary>
    public class ShakeableObject : MonoBehaviour
    {
        public ShakeMotionType motionType = ShakeMotionType.Combined;
        public float positionAmplitude = 0.06f;
        public float rotationAmplitude = 5.5f;
        public float frequency = 16f;

        private Vector3 initialLocalPosition;
        private Quaternion initialLocalRotation;
        private float phaseOffset;

        private void Awake()
        {
            initialLocalPosition = transform.localPosition;
            initialLocalRotation = transform.localRotation;
            phaseOffset = Random.Range(0f, 100f);
        }

        public void ApplyShake(float intensity, float time)
        {
            float t = time * frequency + phaseOffset;

            if (motionType == ShakeMotionType.Vibration || motionType == ShakeMotionType.Combined)
            {
                float ox = Mathf.Sin(t * 1.13f) * positionAmplitude * intensity;
                float oz = Mathf.Cos(t * 1.37f) * positionAmplitude * intensity;
                transform.localPosition = initialLocalPosition + new Vector3(ox, 0f, oz);
            }

            if (motionType == ShakeMotionType.Sway || motionType == ShakeMotionType.Combined)
            {
                float rx = Mathf.Sin(t * 0.65f) * rotationAmplitude * intensity;
                float rz = Mathf.Cos(t * 0.78f) * rotationAmplitude * intensity;
                transform.localRotation = initialLocalRotation * Quaternion.Euler(rx, 0f, rz);
            }
        }

        public void ResetTransform()
        {
            transform.localPosition = initialLocalPosition;
            transform.localRotation = initialLocalRotation;
        }
    }
}
