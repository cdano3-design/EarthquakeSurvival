using UnityEngine;

namespace EarthquakeSurvival
{
    /// <summary>
    /// Marks an unsafe hazard area (damaged building facade, leaning power pole, skylight,
    /// or falling debris zone). Damages & deducts points if entered and drops RANDOMIZED
    /// physics debris (varying shapes, sizes, timing & trajectories — intensified during aftershocks & Hard mode!).
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class HazardZone : MonoBehaviour
    {
        [Header("Hazard Info")]
        public string hazardTitle = "DAMAGED STRUCTURE HAZARD";
        [TextArea(2, 3)]
        public string safetyMessage = "Stay away from cracked walls, damaged structures, and falling debris during evacuation!";
        public float damageAmount = 16f;
        public int pointPenalty = 30;
        public bool activeOnlyDuringEarthquake;

        [Header("Randomized Falling Debris Spawner")]
        public bool spawnFallingDebris = true;
        public float spawnInterval = 2.6f;
        public float spawnHeight = 6.5f;
        public Vector2 spawnAreaSize = new Vector2(4.5f, 3.0f);
        public Material debrisMaterial;

        private float spawnTimer;
        private float nextRandomDelay = 1.5f;
        private float lastTriggerTime = -10f;

        private void Start()
        {
            Collider col = GetComponent<Collider>();
            if (col != null) col.isTrigger = true;
            ScheduleNextRandomDrop();
        }

        private void ScheduleNextRandomDrop()
        {
            bool quakeNow = EarthquakeSimulator.Instance != null &&
                            (EarthquakeSimulator.Instance.IsEarthquakeActive || EarthquakeSimulator.Instance.IsAftershockActive);
            float quakeSpeedup = quakeNow ? 0.42f : 1.0f;
            float baseDelay = spawnInterval * DifficultyManager.FallingIntervalMultiplier * quakeSpeedup;
            nextRandomDelay = Mathf.Clamp(baseDelay * Random.Range(0.45f, 1.60f), 0.35f, 8.0f);
        }

        private void Update()
        {
            if (!spawnFallingDebris) return;
            if (GameManager.Instance != null && !GameManager.Instance.IsGameplayActive) return;

            // STRICT RULE: NEVER spawn any falling objects unless the earthquake has started AND shaking is active!
            if (EarthquakeSimulator.Instance == null || !EarthquakeSimulator.Instance.HasEarthquakeStarted)
                return;

            bool shakingNow = activeOnlyDuringEarthquake
                ? EarthquakeSimulator.Instance.IsEarthquakeActive
                : EarthquakeSimulator.Instance.IsAnyShakingActive;
            if (!shakingNow) return;

            spawnTimer += Time.deltaTime;
            if (spawnTimer >= nextRandomDelay)
            {
                spawnTimer = 0f;
                SpawnRandomDebrisObject();
                ScheduleNextRandomDrop();
            }
        }

        private void SpawnRandomDebrisObject()
        {
            // Randomize falling object type: jagged concrete chunk, wooden beam/plank, ceiling slab, or heavy block!
            int variant = Random.Range(0, 4);
            PrimitiveType shape = variant == 3 ? PrimitiveType.Cylinder : PrimitiveType.Cube;
            GameObject chunk = GameObject.CreatePrimitive(shape);
            chunk.name = "RandomFallingDebris";

            float rx = Random.Range(-spawnAreaSize.x * 0.5f, spawnAreaSize.x * 0.5f);
            float rz = Random.Range(-spawnAreaSize.y * 0.5f, spawnAreaSize.y * 0.5f);
            float ry = spawnHeight + Random.Range(-0.6f, 1.4f);
            chunk.transform.position = transform.position + new Vector3(rx, ry, rz);
            chunk.transform.rotation = Random.rotation;

            switch (variant)
            {
                case 0: // Irregular masonry rubble chunk
                    chunk.transform.localScale = new Vector3(Random.Range(0.28f, 0.62f), Random.Range(0.20f, 0.48f), Random.Range(0.28f, 0.58f));
                    break;
                case 1: // Thin flat ceiling tile / glass pane slab
                    chunk.transform.localScale = new Vector3(Random.Range(0.55f, 1.05f), Random.Range(0.06f, 0.14f), Random.Range(0.45f, 0.90f));
                    break;
                case 2: // Long falling beam / plank / sign bar
                    chunk.transform.localScale = new Vector3(Random.Range(0.95f, 1.65f), Random.Range(0.14f, 0.24f), Random.Range(0.18f, 0.30f));
                    break;
                default: // Cylindrical pipe / pole fragment
                    chunk.transform.localScale = new Vector3(Random.Range(0.18f, 0.32f), Random.Range(0.45f, 0.85f), Random.Range(0.18f, 0.32f));
                    break;
            }

            if (debrisMaterial != null)
            {
                Renderer r = chunk.GetComponent<Renderer>();
                if (r != null) r.sharedMaterial = debrisMaterial;
            }

            Rigidbody rb = chunk.AddComponent<Rigidbody>();
            rb.mass = Random.Range(1.4f, 3.8f);
            rb.linearVelocity = new Vector3(Random.Range(-1.4f, 1.4f), Random.Range(-0.8f, 0.2f), Random.Range(-1.4f, 1.4f));
            rb.angularVelocity = Random.insideUnitSphere * Random.Range(2.5f, 6.5f);

            FallingDebris fd = chunk.AddComponent<FallingDebris>();
            fd.damage = damageAmount;
            fd.pointPenalty = pointPenalty;
            fd.lifetime = Random.Range(2.8f, 4.2f);
        }

        private void OnTriggerStay(Collider other)
        {
            if (GameManager.Instance != null && !GameManager.Instance.IsGameplayActive) return;

            if (activeOnlyDuringEarthquake)
            {
                if (EarthquakeSimulator.Instance == null || !EarthquakeSimulator.Instance.IsEarthquakeActive)
                    return;
            }
            else
            {
                if (MissionManager.Instance != null && MissionManager.Instance.CurrentMission < MissionPhase.Mission3_Evacuation)
                    return;
            }

            PlayerHealth health = other.GetComponentInParent<PlayerHealth>();
            if (health == null || health.IsProtected) return;

            if (Time.time - lastTriggerTime < 2.2f) return;
            lastTriggerTime = Time.time;

            if (ScoreManager.Instance != null)
            {
                ScoreManager.Instance.DeductScore(pointPenalty, $"Entered {hazardTitle}");
                ScoreManager.Instance.RecordHazardHit();
            }

            string deathReason = hazardTitle.Contains("GLASS") || hazardTitle.Contains("SKYLIGHT")
                ? $"You walked into the {hazardTitle} and were struck by falling shattered glass!"
                : hazardTitle.Contains("CHEMICAL")
                    ? $"You stepped into the {hazardTitle} and were overcome by toxic post-quake lab fumes!"
                    : hazardTitle.Contains("SERVER") || hazardTitle.Contains("WIRE") || hazardTitle.Contains("POLE")
                        ? $"You walked too close to the {hazardTitle} and suffered a high-voltage electrical shock!"
                        : hazardTitle.Contains("PIER") || hazardTitle.Contains("UNDERTOW")
                            ? $"You ran onto the {hazardTitle} and were swept away by surging coastal tsunami currents!"
                            : $"You entered the unsafe {hazardTitle} and were struck by collapsing earthquake debris!";

            health.TakeDamage(
                damageAmount,
                deathReason,
                safetyMessage
            );
        }
    }
}
