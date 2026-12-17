using UnityEngine;

namespace EarthquakeSurvival
{
    /// <summary>
    /// Simulates a mountainous Landslide Hazard along the North-West Mountain Ridge.
    /// Periodically launches physics-driven rolling boulders down the steep slope after the earthquake
    /// and plays a spoken DRRM Landslide Warning when the player nears the mountainside!
    /// </summary>
    public class LandslideZone : MonoBehaviour
    {
        [Header("Slope & Boulder Spawner")]
        public Material boulderMaterial;
        public float spawnInterval = 3.2f;
        public Vector3 spawnOriginOffset = new Vector3(0f, 18f, 16f);
        public float spawnSpreadX = 28f;
        public float warningTriggerZ = 56f;
        public float warningTriggerMaxX = -6f;

        private Transform playerTransform;
        private float spawnTimer;
        private bool voicePlayed;
        private float lastWarningTime = -30f;

        private void Start()
        {
            PlayerController pc = FindFirstObjectByType<PlayerController>();
            if (pc != null) playerTransform = pc.transform;
        }

        private void Update()
        {
            if (GameManager.Instance != null && !GameManager.Instance.IsGameplayActive) return;

            // STRICT RULE: Zero falling landslide boulders until the earthquake has actually started and shaking is active!
            if (EarthquakeSimulator.Instance == null || !EarthquakeSimulator.Instance.HasEarthquakeStarted)
                return;

            bool shakingNow = EarthquakeSimulator.Instance.IsAnyShakingActive;
            if (shakingNow)
            {
                float interval = EarthquakeSimulator.Instance.IsAftershockActive ? spawnInterval * 0.55f : spawnInterval;
                spawnTimer += Time.deltaTime;
                if (spawnTimer >= interval)
                {
                    spawnTimer = 0f;
                    SpawnRollingBoulder();
                }
            }

            bool postQuake = MissionManager.Instance != null &&
                             MissionManager.Instance.CurrentMission >= MissionPhase.Mission3_Evacuation;
            if (!postQuake) return;

            // Warn player if approaching the unstable mountainside
            if (playerTransform != null &&
                playerTransform.position.z >= warningTriggerZ &&
                playerTransform.position.x <= warningTriggerMaxX &&
                Time.time - lastWarningTime > 16f)
            {
                lastWarningTime = Time.time;
                if (!voicePlayed)
                {
                    voicePlayed = true;
                    if (AudioManager.Instance != null) AudioManager.Instance.PlayVoiceLandslideWarning();
                }
                else if (AudioManager.Instance != null)
                {
                    AudioManager.Instance.PlayLandslideRumble();
                }

                if (HUDManager.Instance != null)
                {
                    HUDManager.Instance.ShowSafetyTip(
                        "MOUNTAIN LANDSLIDE WARNING!",
                        "Steep mountain slopes become unstable after earthquakes and aftershocks! Stay away from hillsides and watch out for falling boulders!",
                        true
                    );
                }
            }
        }

        private void SpawnRollingBoulder()
        {
            // Only spawn boulders when player is somewhat in the northern half of the town (saves physics CPU!)
            if (playerTransform != null && playerTransform.position.z < -5f) return;

            GameObject rock = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            rock.name = "LandslideBoulder";

            float rx = Random.Range(-spawnSpreadX * 0.5f, spawnSpreadX * 0.5f);
            rock.transform.position = transform.position + spawnOriginOffset + new Vector3(rx, Random.Range(0f, 3f), Random.Range(-2f, 3f));
            float s = Random.Range(0.75f, 1.45f);
            rock.transform.localScale = new Vector3(s, s * Random.Range(0.75f, 1.05f), s * Random.Range(0.8f, 1.15f));

            if (boulderMaterial != null)
            {
                Renderer r = rock.GetComponent<Renderer>();
                if (r != null) r.sharedMaterial = boulderMaterial;
            }

            Rigidbody rb = rock.AddComponent<Rigidbody>();
            rb.mass = 8f;
            rb.AddForce(new Vector3(Random.Range(-1.5f, 1.5f), -2f, -9.5f), ForceMode.Impulse);
            rb.angularVelocity = Random.insideUnitSphere * 5f;

            FallingDebris fd = rock.AddComponent<FallingDebris>();
            fd.damage = 18f;
            fd.pointPenalty = 35;
            fd.lifetime = 6.5f;
        }
    }
}
