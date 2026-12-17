using UnityEngine;

namespace EarthquakeSurvival
{
    /// <summary>
    /// Simulates a realistic post-earthquake Coastal Flood / Tsunami Surge!
    /// - During the earthquake (Mission 2): authentic ocean drawback (receding sea warning!)
    /// - After the earthquake (Mission 3+): towering foamy tsunami wave wall, ocean spray mist,
    ///   and rushing floodwater sheets + scattered surging puddles flowing across the coastal road!
    /// </summary>
    public class TsunamiCoastalHazard : MonoBehaviour
    {
        [Header("Ocean & Surge Settings")]
        public Transform waterPlane;
        public Transform waveCrestVisual;
        public Transform waveWallVisual;
        public Transform roadFloodSheet;
        public Transform[] scatteredRoadPuddles;
        public ParticleSystem surgeSprayParticles;

        public float baseWaterX = 122f;
        public float surgeInwardDistance = 8f;
        public float calmWaterY = -0.35f;
        public float surgeWaterY = 0.95f;
        public float warningTriggerX = 76f;
        public float floodDangerX = 88f;
        public float safeElevationY = 2.0f;
        public float waveSpeed = 1.6f;
        public bool isSeasideTsunamiLevel = false;

        private Transform playerTransform;
        private PlayerHealth playerHealth;
        private bool warningPlayed;
        private float lastWarningTime = -30f;
        private float lastFloodDamageTime = -10f;
        private float currentWaterY;
        private float currentSurgeOffset;
        private float roadFloodBlend;
        private Vector3[] puddleBasePos;
        private Vector3[] puddleBaseScale;

        private void Start()
        {
            currentWaterY = calmWaterY;
            PlayerController pc = FindFirstObjectByType<PlayerController>();
            if (pc != null)
            {
                playerTransform = pc.transform;
                playerHealth = pc.GetComponent<PlayerHealth>();
            }

            if (scatteredRoadPuddles != null && scatteredRoadPuddles.Length > 0)
            {
                puddleBasePos = new Vector3[scatteredRoadPuddles.Length];
                puddleBaseScale = new Vector3[scatteredRoadPuddles.Length];
                for (int i = 0; i < scatteredRoadPuddles.Length; i++)
                {
                    if (scatteredRoadPuddles[i] == null) continue;
                    puddleBasePos[i] = scatteredRoadPuddles[i].position;
                    puddleBaseScale[i] = scatteredRoadPuddles[i].localScale;
                    scatteredRoadPuddles[i].gameObject.SetActive(false);
                }
            }
            if (roadFloodSheet != null) roadFloodSheet.gameObject.SetActive(false);
            if (waveWallVisual != null) waveWallVisual.gameObject.SetActive(false);
            if (surgeSprayParticles != null) surgeSprayParticles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        }

        private void Update()
        {
            if (waterPlane == null) return;

            bool quakeShaking = EarthquakeSimulator.Instance != null && EarthquakeSimulator.Instance.IsEarthquakeActive;
            bool postQuake = MissionManager.Instance != null &&
                             MissionManager.Instance.CurrentMission >= MissionPhase.Mission3_Evacuation;

            // Authentic Tsunami Natural Warning: Ocean briefly recedes (draws back) during the main coastal earthquake!
            float drawbackOffset = (isSeasideTsunamiLevel && quakeShaking && !postQuake) ? -11.5f : 0f;
            float targetY = postQuake ? surgeWaterY : (quakeShaking && isSeasideTsunamiLevel ? calmWaterY - 0.35f : calmWaterY);
            float riseRate = isSeasideTsunamiLevel ? 0.24f : 0.45f;
            currentWaterY = Mathf.Lerp(currentWaterY, targetY, Time.deltaTime * riseRate);

            float targetOffset = postQuake ? surgeInwardDistance : drawbackOffset;
            currentSurgeOffset = Mathf.Lerp(currentSurgeOffset, targetOffset, Time.deltaTime * (isSeasideTsunamiLevel ? 0.28f : 0.6f));

            // Realistic multi-wave surge oscillation (primary swell + secondary choppy bore)
            float wave = Mathf.Sin(Time.time * waveSpeed) * (postQuake ? (isSeasideTsunamiLevel ? 0.48f : 0.24f) : 0.08f)
                       + (postQuake && isSeasideTsunamiLevel ? Mathf.Sin(Time.time * waveSpeed * 2.1f) * 0.16f : 0f);
            float surgeX = postQuake
                ? (Mathf.Sin(Time.time * 0.85f) * (isSeasideTsunamiLevel ? 5.2f : 3.5f) + Mathf.Sin(Time.time * 1.75f) * 1.4f)
                : 0f;

            Vector3 wp = waterPlane.position;
            wp.y = currentWaterY + wave;
            wp.x = baseWaterX - currentSurgeOffset + surgeX;
            waterPlane.position = wp;

            // Foaming white tsunami wave crest + towering rolling wave bore wall + spray mist!
            if (waveCrestVisual != null)
            {
                waveCrestVisual.gameObject.SetActive(postQuake);
                if (postQuake)
                {
                    Vector3 cp = waveCrestVisual.position;
                    cp.y = currentWaterY + 0.68f + wave * 1.35f;
                    cp.x = floodDangerX - (currentSurgeOffset * 0.48f) + surgeX * 0.85f;
                    waveCrestVisual.position = cp;
                }
            }

            if (waveWallVisual != null)
            {
                waveWallVisual.gameObject.SetActive(postQuake);
                if (postQuake)
                {
                    Vector3 wwp = waveWallVisual.position;
                    wwp.y = currentWaterY + 0.95f + wave * 1.15f;
                    wwp.x = floodDangerX + 2.4f - (currentSurgeOffset * 0.45f) + surgeX * 0.85f;
                    waveWallVisual.position = wwp;
                }
            }

            if (surgeSprayParticles != null)
            {
                if (postQuake && !surgeSprayParticles.isPlaying) surgeSprayParticles.Play();
                else if (!postQuake && surgeSprayParticles.isPlaying) surgeSprayParticles.Stop();
                if (postQuake && waveCrestVisual != null)
                {
                    Vector3 sp = surgeSprayParticles.transform.position;
                    sp.x = waveCrestVisual.position.x - 1.0f;
                    sp.y = currentWaterY + 1.4f;
                    surgeSprayParticles.transform.position = sp;
                }
            }

            // Rushing Coastal Road Floodwater Sheet & Scattered Surging Road Puddles!
            roadFloodBlend = Mathf.MoveTowards(roadFloodBlend, postQuake ? 1f : 0f, Time.deltaTime * 0.24f);
            if (roadFloodSheet != null)
            {
                bool showFlood = roadFloodBlend > 0.03f;
                if (roadFloodSheet.gameObject.activeSelf != showFlood) roadFloodSheet.gameObject.SetActive(showFlood);
                if (showFlood)
                {
                    Vector3 rp = roadFloodSheet.position;
                    rp.y = Mathf.Lerp(-0.08f, 0.28f, roadFloodBlend) + Mathf.Sin(Time.time * 2.4f) * 0.045f;
                    rp.x = Mathf.Lerp(20f, 7.5f, roadFloodBlend) + Mathf.Sin(Time.time * 1.2f) * 2.2f;
                    roadFloodSheet.position = rp;
                }
            }

            if (scatteredRoadPuddles != null && puddleBasePos != null)
            {
                bool showPuddles = roadFloodBlend > 0.08f;
                for (int i = 0; i < scatteredRoadPuddles.Length; i++)
                {
                    Transform pud = scatteredRoadPuddles[i];
                    if (pud == null) continue;
                    if (pud.gameObject.activeSelf != showPuddles) pud.gameObject.SetActive(showPuddles);
                    if (!showPuddles) continue;

                    float phase = Time.time * 1.9f + i * 0.75f;
                    float spread = Mathf.SmoothStep(0.15f, 1.0f, Mathf.Clamp01((roadFloodBlend - (i % 5) * 0.08f) * 1.4f));
                    float pulse = 1f + Mathf.Sin(phase) * 0.14f;
                    pud.localScale = new Vector3(puddleBaseScale[i].x * spread * pulse, puddleBaseScale[i].y, puddleBaseScale[i].z * spread * pulse);
                    pud.position = new Vector3(
                        puddleBasePos[i].x - Mathf.Sin(phase * 0.65f) * 0.85f * spread,
                        puddleBasePos[i].y + Mathf.Sin(phase) * 0.025f,
                        puddleBasePos[i].z + Mathf.Cos(phase * 0.55f) * 0.35f
                    );
                }
            }

            if (!postQuake || playerTransform == null) return;
            if (GameManager.Instance != null && !GameManager.Instance.IsGameplayActive) return;

            bool inWarningZone = playerTransform.position.x >= warningTriggerX && playerTransform.position.y < safeElevationY;

            // Player in low coastal zone after a major earthquake!
            if (inWarningZone && Time.time - lastWarningTime > 15f)
            {
                lastWarningTime = Time.time;
                if (!warningPlayed)
                {
                    warningPlayed = true;
                    if (AudioManager.Instance != null) AudioManager.Instance.PlayVoiceTsunamiWarning();
                }
                else if (AudioManager.Instance != null)
                {
                    AudioManager.Instance.PlayHazardWarning();
                }

                if (HUDManager.Instance != null)
                {
                    HUDManager.Instance.ShowSafetyTip(
                        "TSUNAMI & COASTAL FLOOD WARNING!",
                        isSeasideTsunamiLevel
                            ? "The tsunami wave is surging and flooding the coastal road! Sprint UP the hill evacuation ramp to the Highland Safe Zone (+8m)!"
                            : "You are near the sea after a major earthquake! Rising waves & coastal flooding are dangerous — move immediately INLAND to higher ground!",
                        true
                    );
                }
            }

            // Stepping into the surged coastal floodwater
            bool submergedInSurge = (playerTransform.position.x >= floodDangerX && playerTransform.position.y < safeElevationY) ||
                                    (isSeasideTsunamiLevel && playerTransform.position.y < currentWaterY - 0.15f);

            if (submergedInSurge && Time.time - lastFloodDamageTime > 2.2f)
            {
                lastFloodDamageTime = Time.time;
                if (ScoreManager.Instance != null)
                {
                    ScoreManager.Instance.DeductScore(35, "Caught in Rising Tsunami Surge!");
                    ScoreManager.Instance.RecordHazardHit();
                }
                if (playerHealth != null)
                {
                    playerHealth.TakeDamage(
                        15f,
                        "You were caught in rising coastal tsunami floodwaters near the shoreline.",
                        "After any strong earthquake near the sea, evacuate immediately uphill and inland to High Ground!"
                    );
                }
            }
        }
    }
}
