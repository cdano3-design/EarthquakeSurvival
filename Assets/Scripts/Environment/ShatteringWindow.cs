using UnityEngine;

namespace EarthquakeSurvival
{
    /// <summary>
    /// Simulates a house/building glass window shattering into sparkling 3D physics glass shards
    /// during the Mission 2 earthquake, demonstrating why people must stay clear of glass windows!
    /// </summary>
    public class ShatteringWindow : MonoBehaviour
    {
        [Header("Window Parts")]
        public GameObject intactGlassPane;
        public Material glassShardMaterial;
        public Vector3 burstDirection = Vector3.back;
        public float shatterDelaySeconds = 3.6f;
        public int shardCount = 18;
        public bool showEducationalTip = true;

        private bool shattered;

        public void TriggerShatter()
        {
            if (shattered) return;
            shattered = true;
            float randomizedDelay = Mathf.Clamp(
                shatterDelaySeconds * Random.Range(0.45f, 1.65f) * DifficultyManager.FallingIntervalMultiplier,
                0.5f,
                Mathf.Max(3.5f, DifficultyManager.MainQuakeDuration - 1.5f)
            );
            Invoke(nameof(ExecuteShatter), randomizedDelay);
        }

        private void ExecuteShatter()
        {
            if (EarthquakeSimulator.Instance == null || !EarthquakeSimulator.Instance.HasEarthquakeStarted) return;
            if (intactGlassPane != null) intactGlassPane.SetActive(false);

            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.PlayGlassShatter();
            }

            Vector3 worldDir = transform.TransformDirection(burstDirection.normalized);
            for (int i = 0; i < shardCount; i++)
            {
                GameObject shard = GameObject.CreatePrimitive(PrimitiveType.Cube);
                shard.name = $"GlassShard_{i}";

                Vector3 jitter = new Vector3(
                    Random.Range(-0.95f, 0.95f),
                    Random.Range(-0.55f, 0.55f),
                    Random.Range(-0.08f, 0.08f)
                );
                shard.transform.position = transform.position + transform.TransformVector(jitter);
                shard.transform.rotation = Random.rotation;
                shard.transform.localScale = new Vector3(
                    Random.Range(0.08f, 0.24f),
                    Random.Range(0.08f, 0.22f),
                    0.025f
                );

                Renderer r = shard.GetComponent<Renderer>();
                if (r != null && glassShardMaterial != null) r.sharedMaterial = glassShardMaterial;

                Rigidbody rb = shard.AddComponent<Rigidbody>();
                rb.mass = 0.15f;
                Vector3 impulse = worldDir * Random.Range(1.8f, 4.4f) + Random.insideUnitSphere * 1.1f;
                rb.AddForce(impulse, ForceMode.Impulse);
                rb.AddTorque(Random.insideUnitSphere * 8f, ForceMode.Impulse);

                Destroy(shard, 18f);
            }

            if (showEducationalTip && HUDManager.Instance != null)
            {
                HUDManager.Instance.ShowSafetyTip(
                    "SHATTERING GLASS HAZARD!",
                    "Windows can shatter violently during earthquakes! Stay away from glass and keep holding on under your sturdy table!",
                    true
                );
            }
        }
    }
}
