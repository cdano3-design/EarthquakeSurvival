using System.Collections.Generic;
using UnityEngine;

namespace EarthquakeSurvival
{
    /// <summary>
    /// Simulates the Mission 2 main earthquake AND realistic, UNPREDICTABLE dynamic aftershocks
    /// throughout Missions 3-6, complete with Easy/Normal/Hard scaling, randomized Richter magnitudes,
    /// unpredictable timing, double-jolt tremors, and dynamic randomized falling objects!
    /// </summary>
    public class EarthquakeSimulator : MonoBehaviour
    {
        public static EarthquakeSimulator Instance { get; private set; }

        [Header("Main Earthquake Parameters")]
        public float quakeDuration = 16f;
        public float powerOutageAtSeconds = 6.5f;
        public float maxCameraShake = 0.25f;
        public float shakeFrequency = 26f;
        public float exposedDamagePerTick = 12f;
        public float exposedTickInterval = 2.6f;

        [Header("Aftershock Parameters")]
        public float aftershockDuration = 5.5f;
        public float aftershockShakeAmplitude = 0.14f;

        [Header("Scene References")]
        public PlayerController playerController;
        public PlayerHealth playerHealth;
        public CoverTable coverTable;
        public Light interiorLight;
        public Light secondaryInteriorLight;
        public ParticleSystem ceilingDustParticles;

        private readonly List<ShakeableObject> shakeables = new List<ShakeableObject>();
        private readonly List<IndoorFallingProp> fallingProps = new List<IndoorFallingProp>();
        private readonly List<ShatteringWindow> shatteringWindows = new List<ShatteringWindow>();
        private readonly List<CoverTable> allCoverSpots = new List<CoverTable>();

        private bool isEarthquakeActive;
        private bool hasEarthquakeStarted;
        private bool isAftershockActive;
        private bool isStrongAftershock;
        private bool isPowerOutageActive;
        private bool hasDoubleJolt;
        private float elapsedQuakeTime;
        private float currentIntensity;
        private float currentPeakMagnitude = 7.2f;
        private float exposedTimer;
        private float aftershockExposedTimer;
        private float coveredSeconds;
        private float aftershockCoveredSeconds;
        private float initialLight1Intensity = 4.5f;
        private float initialLight2Intensity = 3.8f;

        // Unpredictable aftershock & dynamic random falling object timers
        private float nextUnpredictableAftershockTimer = 40f;
        private float dynamicFallingObjectTimer = 1.2f;
        private int unpredictableAftershocksTriggered;
        private Material runtimeDebrisMat;

        public bool IsEarthquakeActive => isEarthquakeActive;
        public bool HasEarthquakeStarted => hasEarthquakeStarted;
        public bool IsAnyShakingActive => isEarthquakeActive || isAftershockActive;
        public bool IsAftershockActive => isAftershockActive;
        public bool IsStrongAftershock => isStrongAftershock;
        public bool IsPowerOutageActive => isPowerOutageActive;
        public float CurrentIntensity => currentIntensity;
        public float CurrentPeakMagnitude => currentPeakMagnitude;
        public float RemainingTime => Mathf.Max(0f, (isAftershockActive ? aftershockDuration : quakeDuration) - elapsedQuakeTime);

        public bool IsPlayerUnderAnyCoverSpot()
        {
            if (coverTable != null && coverTable.IsPlayerUnderCover) return true;
            for (int i = 0; i < allCoverSpots.Count; i++)
            {
                if (allCoverSpots[i] != null && allCoverSpots[i].IsPlayerUnderCover) return true;
            }
            return false;
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
        }

        private void Start()
        {
            if (playerController == null) playerController = FindFirstObjectByType<PlayerController>();
            if (playerHealth == null) playerHealth = FindFirstObjectByType<PlayerHealth>();
            if (coverTable == null) coverTable = FindFirstObjectByType<CoverTable>();

            shakeables.AddRange(FindObjectsByType<ShakeableObject>(FindObjectsSortMode.None));
            fallingProps.AddRange(FindObjectsByType<IndoorFallingProp>(FindObjectsSortMode.None));
            shatteringWindows.AddRange(FindObjectsByType<ShatteringWindow>(FindObjectsSortMode.None));
            allCoverSpots.AddRange(FindObjectsByType<CoverTable>(FindObjectsSortMode.None));

            if (interiorLight != null) initialLight1Intensity = interiorLight.intensity;
            if (secondaryInteriorLight != null) initialLight2Intensity = secondaryInteriorLight.intensity;

            // Apply Easy / Normal / Hard Difficulty Tuning!
            quakeDuration = DifficultyManager.MainQuakeDuration;
            maxCameraShake = DifficultyManager.MainQuakeShake;
            currentPeakMagnitude = DifficultyManager.MainQuakeMagnitude;
            powerOutageAtSeconds = Random.Range(quakeDuration * 0.28f, quakeDuration * 0.52f);

            switch (DifficultyManager.CurrentDifficulty)
            {
                case GameDifficulty.Easy:
                    exposedDamagePerTick = 9f;
                    exposedTickInterval = 3.2f;
                    break;
                case GameDifficulty.Hard:
                    exposedDamagePerTick = 16f;
                    exposedTickInterval = 2.0f;
                    break;
                default:
                    exposedDamagePerTick = 12f;
                    exposedTickInterval = 2.6f;
                    break;
            }

            ScheduleNextUnpredictableAftershock(true);
            CreateRuntimeDebrisMaterial();
        }

        private void CreateRuntimeDebrisMaterial()
        {
            Shader s = Shader.Find("Universal Render Pipeline/Lit");
            if (s == null) s = Shader.Find("Standard");
            if (s != null)
            {
                runtimeDebrisMat = new Material(s);
                Color c = new Color(0.54f, 0.50f, 0.45f);
                runtimeDebrisMat.color = c;
                if (runtimeDebrisMat.HasProperty("_BaseColor")) runtimeDebrisMat.SetColor("_BaseColor", c);
            }
        }

        private void ScheduleNextUnpredictableAftershock(bool initialAfterQuake)
        {
            float minD = DifficultyManager.AftershockMinDelay;
            float maxD = DifficultyManager.AftershockMaxDelay;
            // Realistic Omori-style clustering: occasional surprise quick cluster aftershock (25% chance)!
            if (!initialAfterQuake && Random.value < 0.25f)
            {
                nextUnpredictableAftershockTimer = Random.Range(minD * 0.55f, minD * 0.95f);
            }
            else
            {
                nextUnpredictableAftershockTimer = Random.Range(minD, maxD);
            }
        }

        public void StartEarthquake()
        {
            if (isEarthquakeActive) return;

            hasEarthquakeStarted = true;
            isEarthquakeActive = true;
            isAftershockActive = false;
            isPowerOutageActive = false;
            elapsedQuakeTime = 0f;
            exposedTimer = 1.5f;
            coveredSeconds = 0f;
            currentIntensity = 0.25f;
            currentPeakMagnitude = DifficultyManager.MainQuakeMagnitude + Random.Range(-0.15f, 0.20f);
            dynamicFallingObjectTimer = Random.Range(0.6f, 1.3f);

            // Trigger randomized indoor falling ceilings, lamps, TVs, shelves, lockers, shattering glass & ceiling dust!
            for (int i = 0; i < fallingProps.Count; i++)
            {
                if (fallingProps[i] != null) fallingProps[i].TriggerFall();
            }
            for (int i = 0; i < shatteringWindows.Count; i++)
            {
                if (shatteringWindows[i] != null) shatteringWindows[i].TriggerShatter();
            }

            if (ceilingDustParticles != null)
            {
                ceilingDustParticles.Play();
            }

            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.StartEarthquakeAudio(true, true);
            }

            if (HUDManager.Instance != null)
            {
                HUDManager.Instance.SetEarthquakeWarningActive(true, RemainingTime, false);
                HUDManager.Instance.ShowSafetyTip(
                    $"EARTHQUAKE ALERT (M {currentPeakMagnitude:0.0}) — DROP, COVER & HOLD ON!",
                    "Objects are falling randomly! Move immediately into a Safe Spot and press [E] (or press [C] anywhere) to DROP, COVER, AND HOLD ON!",
                    true
                );
            }
        }

        public void TriggerAftershock(bool strongAftershock = false, bool isUnpredictableRandom = false)
        {
            if (isEarthquakeActive || isAftershockActive) return;

            isAftershockActive = true;
            elapsedQuakeTime = 0f;
            aftershockCoveredSeconds = 0f;
            aftershockExposedTimer = 0f;

            // Randomize magnitude, duration, shake amplitude & double-jolt profile!
            float minM = DifficultyManager.AftershockMinMag;
            float maxM = DifficultyManager.AftershockMaxMag;
            if (strongAftershock)
            {
                currentPeakMagnitude = Random.Range(Mathf.Max(5.6f, minM + 0.5f), maxM);
            }
            else
            {
                currentPeakMagnitude = Random.Range(minM, maxM);
            }

            isStrongAftershock = strongAftershock || currentPeakMagnitude >= 5.6f;
            aftershockDuration = Random.Range(isStrongAftershock ? 5.5f : 3.6f, isStrongAftershock ? 8.4f : 6.2f);
            aftershockShakeAmplitude = Mathf.Lerp(0.08f, 0.24f, Mathf.InverseLerp(4.4f, 6.7f, currentPeakMagnitude));
            hasDoubleJolt = Random.value < 0.30f;
            currentIntensity = isStrongAftershock ? 0.88f : 0.62f;
            dynamicFallingObjectTimer = Random.Range(0.7f, 1.6f);

            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.StartEarthquakeAudio(true, false);
                if (isStrongAftershock) AudioManager.Instance.PlayVoiceStrongAftershock();
                else AudioManager.Instance.PlayVoiceAftershockAlert();
            }

            if (HUDManager.Instance != null)
            {
                string tag = isUnpredictableRandom ? "SUDDEN UNPREDICTABLE AFTERSHOCK" : "AFTERSHOCK ALERT";
                HUDManager.Instance.SetEarthquakeWarningActive(true, aftershockDuration, true);
                HUDManager.Instance.ShowSafetyTip(
                    $"{tag} (M {currentPeakMagnitude:0.0}) — PRESS [C]!",
                    isStrongAftershock
                        ? "Strong sudden aftershock! Loose debris may fall — press [C] to DROP, COVER & HOLD ON right away!"
                        : "Sudden tremor detected! Stay clear of damaged structures & press [C] to DROP, COVER & HOLD ON!",
                    true
                );
            }
        }

        private void Update()
        {
            if (GameManager.Instance != null && !GameManager.Instance.IsGameplayActive) return;

            // Realistic unpredictable aftershocks during outdoor evacuation/rescue/relief/patrol (Missions 3 to 6)!
            if (!isEarthquakeActive && !isAftershockActive)
            {
                UpdateUnpredictableAftershockScheduler();
                return;
            }

            elapsedQuakeTime += Time.deltaTime;

            if (isEarthquakeActive)
            {
                UpdateMainEarthquake();
            }
            else if (isAftershockActive)
            {
                UpdateAftershock();
            }
        }

        private void UpdateUnpredictableAftershockScheduler()
        {
            if (MissionManager.Instance == null) return;
            MissionPhase phase = MissionManager.Instance.CurrentMission;
            if (phase < MissionPhase.Mission3_Evacuation || phase == MissionPhase.AllCompleted) return;

            nextUnpredictableAftershockTimer -= Time.deltaTime;
            if (nextUnpredictableAftershockTimer <= 0f)
            {
                unpredictableAftershocksTriggered++;
                bool rollStrong = Random.value < (DifficultyManager.CurrentDifficulty == GameDifficulty.Hard ? 0.55f : 0.32f);
                TriggerAftershock(rollStrong, true);
                ScheduleNextUnpredictableAftershock(false);
            }
        }

        private void UpdateMainEarthquake()
        {
            float t = Mathf.Clamp01(elapsedQuakeTime / Mathf.Max(0.1f, quakeDuration));
            if (t < 0.14f) currentIntensity = Mathf.Lerp(0.25f, 1.0f, t / 0.14f);
            else if (t < 0.85f) currentIntensity = 0.85f + 0.15f * Mathf.Sin(elapsedQuakeTime * 4.8f);
            else currentIntensity = Mathf.Lerp(1.0f, 0f, (t - 0.85f) / 0.15f);

            // Power outage blackout at a randomized point during the earthquake!
            if (!isPowerOutageActive && elapsedQuakeTime >= powerOutageAtSeconds)
            {
                TriggerPowerOutage();
            }

            ApplyCameraShake(maxCameraShake);
            UpdateShakeableObjects();
            UpdateLightFlicker();
            EvaluatePlayerCover();
            UpdateDynamicRandomFallingObjects(true);

            if (HUDManager.Instance != null)
            {
                HUDManager.Instance.SetEarthquakeWarningActive(true, RemainingTime, false);
            }

            if (elapsedQuakeTime >= quakeDuration)
            {
                EndMainEarthquake();
            }
        }

        private void UpdateAftershock()
        {
            float t = Mathf.Clamp01(elapsedQuakeTime / Mathf.Max(0.1f, aftershockDuration));
            float baseWave = Mathf.Sin(t * Mathf.PI);
            if (hasDoubleJolt && t > 0.45f && t < 0.85f)
            {
                // Realistic surprise secondary jolt mid-aftershock!
                baseWave = Mathf.Max(baseWave, 0.85f * Mathf.Sin(((t - 0.45f) / 0.40f) * Mathf.PI));
            }
            currentIntensity = baseWave * (isStrongAftershock ? 0.92f : 0.68f);

            ApplyCameraShake(aftershockShakeAmplitude);
            UpdateShakeableObjects();

            bool playerCovered = IsPlayerUnderAnyCoverSpot() || (playerController != null && playerController.IsTakingCover);
            if (playerCovered)
            {
                aftershockCoveredSeconds += Time.deltaTime;
                aftershockExposedTimer = 0f;
            }
            else if (isStrongAftershock && elapsedQuakeTime > 2.4f)
            {
                // On strong unpredictable aftershocks (M >= 5.6), staying upright without [C] risks injury!
                aftershockExposedTimer += Time.deltaTime;
                if (aftershockExposedTimer >= 2.8f)
                {
                    aftershockExposedTimer = 0f;
                    if (playerHealth != null && !playerHealth.IsProtected)
                    {
                        playerHealth.TakeDamage(
                            8f,
                            "You remained standing exposed during a strong unpredictable aftershock.",
                            "When an unexpected aftershock hits, immediately press [C] to DROP, COVER, AND HOLD ON!"
                        );
                    }
                }
            }

            // Spawn dynamic random falling debris nearby during strong aftershocks!
            if (isStrongAftershock || DifficultyManager.CurrentDifficulty == GameDifficulty.Hard)
            {
                UpdateDynamicRandomFallingObjects(false);
            }

            if (HUDManager.Instance != null)
            {
                HUDManager.Instance.SetEarthquakeWarningActive(true, RemainingTime, true);
            }

            if (elapsedQuakeTime >= aftershockDuration)
            {
                EndAftershock();
            }
        }

        /// <summary>
        /// Dynamically spawns random falling objects (ceiling plaster, loose bricks, planks, tiles)
        /// around the player at unpredictable spots & intervals during active shaking!
        /// Never spawns directly on top of a player who is safely inside a Cover Safe Spot.
        /// </summary>
        private void UpdateDynamicRandomFallingObjects(bool isMainQuake)
        {
            if (playerController == null) return;

            dynamicFallingObjectTimer -= Time.deltaTime;
            if (dynamicFallingObjectTimer > 0f) return;

            float baseInterval = isMainQuake ? 1.55f : 2.15f;
            dynamicFallingObjectTimer = Mathf.Clamp(
                baseInterval * DifficultyManager.FallingIntervalMultiplier * Random.Range(0.45f, 1.55f),
                0.45f,
                4.0f
            );

            // Pick a randomized spot around the player (keep slightly wider ring if player is taking cover!)
            bool safeCovered = IsPlayerUnderAnyCoverSpot() || playerController.IsTakingCover;
            float minDist = safeCovered ? 3.2f : 1.4f;
            float maxDist = isMainQuake ? 6.8f : 9.5f;
            float angle = Random.Range(0f, Mathf.PI * 2f);
            float dist = Random.Range(minDist, maxDist);

            Vector3 spawnPos = playerController.transform.position + new Vector3(
                Mathf.Cos(angle) * dist,
                isMainQuake ? Random.Range(3.2f, 4.2f) : Random.Range(6.0f, 10.5f),
                Mathf.Sin(angle) * dist
            );

            int kind = Random.Range(0, 3);
            GameObject obj = GameObject.CreatePrimitive(kind == 2 ? PrimitiveType.Cylinder : PrimitiveType.Cube);
            obj.name = "DynamicRandomFallingObject";
            obj.transform.position = spawnPos;
            obj.transform.rotation = Random.rotation;

            if (kind == 0) // Ceiling plaster / concrete chunk
                obj.transform.localScale = new Vector3(Random.Range(0.24f, 0.55f), Random.Range(0.14f, 0.34f), Random.Range(0.24f, 0.52f));
            else if (kind == 1) // Falling ceiling tile / wooden plank
                obj.transform.localScale = new Vector3(Random.Range(0.65f, 1.15f), Random.Range(0.08f, 0.16f), Random.Range(0.32f, 0.65f));
            else // Loose pipe / light fixture fragment
                obj.transform.localScale = new Vector3(Random.Range(0.16f, 0.28f), Random.Range(0.38f, 0.72f), Random.Range(0.16f, 0.28f));

            Renderer r = obj.GetComponent<Renderer>();
            if (r != null && runtimeDebrisMat != null) r.sharedMaterial = runtimeDebrisMat;

            Rigidbody rb = obj.AddComponent<Rigidbody>();
            rb.mass = Random.Range(1.2f, 3.0f);
            rb.linearVelocity = new Vector3(Random.Range(-1.2f, 1.2f), -1.0f, Random.Range(-1.2f, 1.2f));
            rb.angularVelocity = Random.insideUnitSphere * Random.Range(3f, 7f);

            FallingDebris fd = obj.AddComponent<FallingDebris>();
            fd.damage = isMainQuake ? 10f : 12f;
            fd.pointPenalty = 20;
            fd.lifetime = 3.8f;
        }

        private void TriggerPowerOutage()
        {
            isPowerOutageActive = true;
            if (interiorLight != null) interiorLight.intensity = 0.25f;
            if (secondaryInteriorLight != null) secondaryInteriorLight.intensity = 0.18f;

            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.PlayPowerOutage();
                AudioManager.Instance.PlayVoicePowerOutage();
            }

            if (HUDManager.Instance != null)
            {
                HUDManager.Instance.ShowSafetyTip(
                    "POWER OUTAGE — USE YOUR FLASHLIGHT!",
                    "Power just went out! Press [F] to switch on your Emergency Flashlight — never light matches or candles during an earthquake due to possible gas leaks!",
                    true
                );
            }
        }

        private void ApplyCameraShake(float maxAmp)
        {
            if (playerController == null) return;
            float coverDamp = IsPlayerUnderAnyCoverSpot() ? 0.52f : 1.0f;
            float amp = maxAmp * currentIntensity * coverDamp;

            float sx = (Mathf.PerlinNoise(Time.time * shakeFrequency, 1.3f) - 0.5f) * 2f * amp;
            float sy = (Mathf.PerlinNoise(4.7f, Time.time * shakeFrequency) - 0.5f) * 2f * amp;
            float sz = (Mathf.PerlinNoise(Time.time * shakeFrequency * 0.7f, 9.1f) - 0.5f) * amp * 0.5f;

            playerController.SetCameraShakeOffset(new Vector3(sx, sy, sz));
        }

        private void UpdateShakeableObjects()
        {
            for (int i = 0; i < shakeables.Count; i++)
            {
                if (shakeables[i] != null) shakeables[i].ApplyShake(currentIntensity, Time.time);
            }
        }

        private void UpdateLightFlicker()
        {
            if (isPowerOutageActive) return;
            float flicker = Mathf.PerlinNoise(Time.time * 22f, 2.5f);
            float mult = Mathf.Lerp(0.25f, 1.25f, flicker);
            if (interiorLight != null) interiorLight.intensity = initialLight1Intensity * mult;
            if (secondaryInteriorLight != null) secondaryInteriorLight.intensity = initialLight2Intensity * mult;
        }

        private void EvaluatePlayerCover()
        {
            bool isUnderTable = IsPlayerUnderAnyCoverSpot();
            bool isManualCover = playerController != null && playerController.IsTakingCover;

            if (isUnderTable || isManualCover)
            {
                // PHIVOLCS Quick Reaction Bonus: ducked immediately within first 4.0 seconds of shaking!
                if (elapsedQuakeTime <= 4.0f && ScoreManager.Instance != null && !ScoreManager.Instance.duckedImmediately)
                {
                    ScoreManager.Instance.RecordDuckedImmediately();
                }
                coveredSeconds += Time.deltaTime;
                exposedTimer = 0f;
            }
            else if (elapsedQuakeTime > 3.8f)
            {
                exposedTimer += Time.deltaTime;
                if (exposedTimer >= exposedTickInterval)
                {
                    exposedTimer = 0f;
                    if (ScoreManager.Instance != null)
                    {
                        ScoreManager.Instance.DeductScore(25, "Exposed during earthquake shaking");
                        ScoreManager.Instance.RecordHazardHit();
                    }
                    if (playerHealth != null)
                    {
                        playerHealth.TakeDamage(
                            exposedDamagePerTick,
                            "You stayed standing exposed during violent earthquake shaking instead of ducking under cover, and were struck by falling ceiling panels and fixtures!",
                            "PHIVOLCS Tip: Immediately DUCK, COVER, AND HOLD inside a Safe Spot (or press [C]) the moment shaking starts!"
                        );
                    }
                }
            }
        }

        private void EndMainEarthquake()
        {
            isEarthquakeActive = false;
            currentIntensity = 0f;

            if (playerController != null) playerController.SetCameraShakeOffset(Vector3.zero);
            for (int i = 0; i < shakeables.Count; i++)
            {
                if (shakeables[i] != null) shakeables[i].ResetTransform();
            }

            if (ceilingDustParticles != null) ceilingDustParticles.Stop();

            if (interiorLight != null) interiorLight.intensity = 0.55f;
            if (secondaryInteriorLight != null) secondaryInteriorLight.intensity = 0.45f;

            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.StopEarthquakeAudio();
                AudioManager.Instance.PlayVoiceEvacuateNow();
            }
            if (HUDManager.Instance != null) HUDManager.Instance.SetEarthquakeWarningActive(false, 0f, false);

            bool succeededCover = coveredSeconds >= 3.5f ||
                                  IsPlayerUnderAnyCoverSpot() ||
                                  (playerController != null && playerController.IsTakingCover);
            for (int i = 0; i < allCoverSpots.Count; i++)
            {
                if (allCoverSpots[i] != null && allCoverSpots[i].IsPlayerUnderCover)
                {
                    allCoverSpots[i].ExitCoverState();
                }
            }
            if (coverTable != null && coverTable.IsPlayerUnderCover)
            {
                coverTable.ExitCoverState();
            }
            else if (playerController != null && playerController.IsTakingCover)
            {
                playerController.ExitCover();
            }

            ScheduleNextUnpredictableAftershock(true);

            if (MissionManager.Instance != null)
            {
                MissionManager.Instance.OnEarthquakeEnded(succeededCover);
            }
        }

        private void EndAftershock()
        {
            isAftershockActive = false;
            currentIntensity = 0f;

            if (playerController != null) playerController.SetCameraShakeOffset(Vector3.zero);
            for (int i = 0; i < shakeables.Count; i++)
            {
                if (shakeables[i] != null) shakeables[i].ResetTransform();
            }

            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.StopEarthquakeAudio();
            }
            if (HUDManager.Instance != null) HUDManager.Instance.SetEarthquakeWarningActive(false, 0f, true);

            if (ScoreManager.Instance != null)
            {
                if (aftershockCoveredSeconds >= 1.5f)
                {
                    int pts = isStrongAftershock ? 175 : 135;
                    ScoreManager.Instance.AddScore(pts, $"Survived M {currentPeakMagnitude:0.0} Aftershock (DROP-COVER-HOLD)!");
                }
                else
                {
                    ScoreManager.Instance.AddScore(75, $"Survived M {currentPeakMagnitude:0.0} Aftershock!");
                }
                ScoreManager.Instance.RecordAftershockSurvived();
            }

            if (playerController != null && playerController.IsTakingCover)
            {
                playerController.ExitCover();
            }

            if (HUDManager.Instance != null)
            {
                HUDManager.Instance.ShowSafetyTip(
                    $"AFTERSHOCK PASSED (M {currentPeakMagnitude:0.0})",
                    "Stay alert — real aftershocks are unpredictable and can strike again anytime! Continue safely toward your objective.",
                    false
                );
            }
        }
    }
}
