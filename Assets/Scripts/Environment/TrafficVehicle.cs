using UnityEngine;

namespace EarthquakeSurvival
{
    /// <summary>
    /// Enhanced neighborhood traffic vehicle cruising along Main Avenue:
    /// - Physically spins all 4 wheels proportionally to speed
    /// - Safely brakes with bright glowing red brake lights & flashing amber hazard blinkers
    ///   during earthquakes/aftershocks or when the player OR any rescued resident crosses ahead
    /// - Illuminates real 3D headlights automatically during Night Emergency / Typhoon Storm weather!
    /// </summary>
    public class TrafficVehicle : MonoBehaviour
    {
        public float cruiseSpeed = 7.5f;
        public float minX = -62f;
        public float maxX = 64f;
        public int direction = 1; // +1 = East, -1 = West
        public Renderer[] brakeLightRenderers;
        public Renderer[] hazardLightRenderers;
        public Transform[] wheelTransforms;
        public Light headlightSpot;

        private float currentSpeed;
        private Transform playerTransform;
        private Material[] brakeMats;
        private Material[] hazardMats;

        private void Start()
        {
            currentSpeed = cruiseSpeed;
            PlayerController pc = FindFirstObjectByType<PlayerController>();
            if (pc != null) playerTransform = pc.transform;

            if (brakeLightRenderers != null)
            {
                brakeMats = new Material[brakeLightRenderers.Length];
                for (int i = 0; i < brakeLightRenderers.Length; i++)
                {
                    if (brakeLightRenderers[i] != null)
                    {
                        brakeMats[i] = brakeLightRenderers[i].material;
                        brakeMats[i].EnableKeyword("_EMISSION");
                    }
                }
            }

            if (hazardLightRenderers != null)
            {
                hazardMats = new Material[hazardLightRenderers.Length];
                for (int i = 0; i < hazardLightRenderers.Length; i++)
                {
                    if (hazardLightRenderers[i] != null)
                    {
                        hazardMats[i] = hazardLightRenderers[i].material;
                        hazardMats[i].EnableKeyword("_EMISSION");
                    }
                }
            }
        }

        private void Update()
        {
            if (GameManager.Instance != null && !GameManager.Instance.IsGameplayActive) return;

            bool quakeNow = EarthquakeSimulator.Instance != null &&
                            (EarthquakeSimulator.Instance.IsEarthquakeActive || EarthquakeSimulator.Instance.IsAftershockActive);

            bool pedestrianBlocking = IsPositionInFront(playerTransform != null ? playerTransform.position : Vector3.one * 9999f);

            // Also politely yield to any walking rescued residents crossing the street!
            if (!pedestrianBlocking && MissionManager.Instance != null)
            {
                var npcs = MissionManager.Instance.rescueNPCs;
                for (int i = 0; i < npcs.Count; i++)
                {
                    if (npcs[i] != null && npcs[i].State == NPCState.Following && IsPositionInFront(npcs[i].transform.position))
                    {
                        pedestrianBlocking = true;
                        break;
                    }
                }
            }

            bool braking = quakeNow || pedestrianBlocking;
            float targetSpeed = braking ? 0f : cruiseSpeed;
            currentSpeed = Mathf.MoveTowards(currentSpeed, targetSpeed, Time.deltaTime * (braking ? 14f : 5.5f));

            UpdateLights(braking, quakeNow);

            if (currentSpeed > 0.05f)
            {
                Vector3 pos = transform.position;
                pos.x += direction * currentSpeed * Time.deltaTime;
                if (direction > 0 && pos.x > maxX) pos.x = minX;
                else if (direction < 0 && pos.x < minX) pos.x = maxX;
                transform.position = pos;

                // Spin all 4 wheels realistically proportional to forward speed!
                if (wheelTransforms != null)
                {
                    float deg = (currentSpeed / 0.34f) * Mathf.Rad2Deg * Time.deltaTime;
                    for (int i = 0; i < wheelTransforms.Length; i++)
                    {
                        if (wheelTransforms[i] != null)
                        {
                            wheelTransforms[i].Rotate(Vector3.up, deg, Space.Self);
                        }
                    }
                }
            }
        }

        private bool IsPositionInFront(Vector3 worldPos)
        {
            Vector3 toTarget = worldPos - transform.position;
            float forwardDist = Vector3.Dot(toTarget, transform.forward);
            float sideDist = Mathf.Abs(Vector3.Dot(toTarget, transform.right));
            return forwardDist > 0.4f && forwardDist < 9.5f && sideDist < 3.4f;
        }

        private void UpdateLights(bool braking, bool quakeNow)
        {
            if (brakeMats != null)
            {
                Color em = braking ? new Color(1f, 0.08f, 0.06f) * 3.0f : new Color(0.25f, 0.03f, 0.03f);
                for (int i = 0; i < brakeMats.Length; i++)
                {
                    if (brakeMats[i] != null) brakeMats[i].SetColor("_EmissionColor", em);
                }
            }

            if (hazardMats != null)
            {
                bool blinkOn = (quakeNow || braking) && (Mathf.Sin(Time.time * 10f) > 0f);
                Color amb = blinkOn ? new Color(1f, 0.62f, 0.05f) * 2.8f : new Color(0.18f, 0.10f, 0.02f);
                for (int i = 0; i < hazardMats.Length; i++)
                {
                    if (hazardMats[i] != null) hazardMats[i].SetColor("_EmissionColor", amb);
                }
            }

            if (headlightSpot != null)
            {
                bool darkMode = WeatherTimeManager.IsNightOrStorm ||
                                (EarthquakeSimulator.Instance != null && EarthquakeSimulator.Instance.IsPowerOutageActive);
                headlightSpot.enabled = darkMode;
            }
        }
    }
}
