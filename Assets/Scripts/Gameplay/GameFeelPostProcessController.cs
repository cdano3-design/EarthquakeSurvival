using System.Collections;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace EarthquakeSurvival
{
    /// <summary>
    /// High-impact Game Feel & Polish controller providing:
    /// - Low-Health Blurred Vision (URP Gaussian DepthOfField + Chromatic Aberration + Crimson Heartbeat Vignette)
    /// - Heartbeat Audio synced dynamically to low health (<= 38% HP)
    /// - Brief Dramatic Slow-Mo when Close to Death (critical hit <= 35% HP or fatal impact)
    /// - Ambient Crying / Distress audio during active earthquakes and rescue missions!
    /// </summary>
    public class GameFeelPostProcessController : MonoBehaviour
    {
        public static GameFeelPostProcessController Instance { get; private set; }

        [Header("Low-Health Thresholds")]
        public float lowHealthThreshold = 0.38f;
        public float criticalSlowMoThreshold = 0.35f;

        private PlayerHealth playerHealth;
        private Volume globalVolume;
        private DepthOfField dof;
        private Vignette vignette;
        private ChromaticAberration chromatic;
        private ColorAdjustments colorAdj;

        private float baseVignetteIntensity = 0.16f;
        private float baseSaturation = 12f;
        private float currentBlurSeverity;

        private Coroutine slowMoRoutine;
        private bool fatalSlowMoInProgress;
        private float lastNearDeathSlowMoTime = -10f;
        private float nextCryAmbientTimer = 8f;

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
            playerHealth = FindFirstObjectByType<PlayerHealth>();
            globalVolume = FindFirstObjectByType<Volume>();

            if (globalVolume != null && globalVolume.profile != null)
            {
                // Accessing .profile creates an isolated runtime instance so the project asset is never modified
                VolumeProfile runtimeProfile = globalVolume.profile;

                if (!runtimeProfile.TryGet(out dof))
                    dof = runtimeProfile.Add<DepthOfField>(true);
                dof.mode.Override(DepthOfFieldMode.Gaussian);
                dof.gaussianStart.Override(35f);
                dof.gaussianEnd.Override(60f);
                dof.gaussianMaxRadius.Override(0.5f);
                dof.active = false;

                if (!runtimeProfile.TryGet(out vignette))
                    vignette = runtimeProfile.Add<Vignette>(true);
                baseVignetteIntensity = vignette.intensity.value;

                if (!runtimeProfile.TryGet(out chromatic))
                    chromatic = runtimeProfile.Add<ChromaticAberration>(true);
                chromatic.intensity.Override(0f);
                chromatic.active = false;

                if (runtimeProfile.TryGet(out colorAdj))
                {
                    baseSaturation = colorAdj.saturation.value;
                }
            }

            nextCryAmbientTimer = Random.Range(6f, 12f);
        }

        private void OnDestroy()
        {
            if (Time.timeScale > 0f && Time.timeScale < 1f)
            {
                Time.timeScale = 1f;
                Time.fixedDeltaTime = 0.02f;
            }
        }

        private void Update()
        {
            bool gameplayRunning = GameManager.Instance == null || GameManager.Instance.CurrentState == GameState.Playing;
            if (!gameplayRunning)
            {
                if (AudioManager.Instance != null) AudioManager.Instance.StopLowHealthHeartbeat();
                return;
            }

            UpdateLowHealthBlurAndHeartbeat();
            UpdateCryingDistressAmbient();
        }

        private void UpdateLowHealthBlurAndHeartbeat()
        {
            if (playerHealth == null) return;

            float hp = playerHealth.HealthPercent;
            float targetSeverity = hp <= lowHealthThreshold
                ? Mathf.Clamp01((lowHealthThreshold - hp) / Mathf.Max(0.05f, lowHealthThreshold - 0.06f))
                : 0f;

            currentBlurSeverity = Mathf.Lerp(currentBlurSeverity, targetSeverity, Time.unscaledDeltaTime * 3.5f);

            // Drive Heartbeat Audio!
            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.UpdateLowHealthHeartbeat(hp);
            }

            // Heartbeat-synced pulse wave (speeds up as HP drops)
            float pulseFreq = Mathf.Lerp(1.05f, 1.55f, currentBlurSeverity) * Mathf.PI * 2f;
            float heartbeatWave = 0.5f + 0.5f * Mathf.Pow(Mathf.Max(0f, Mathf.Sin(Time.unscaledTime * pulseFreq)), 3f);

            // 1. Blurred Screen via URP Gaussian DepthOfField
            if (dof != null)
            {
                bool shouldBlur = currentBlurSeverity > 0.02f;
                dof.active = shouldBlur;
                if (shouldBlur)
                {
                    float blurBoost = currentBlurSeverity + heartbeatWave * 0.14f * currentBlurSeverity;
                    dof.gaussianStart.Override(Mathf.Lerp(18f, 0.15f, Mathf.Clamp01(blurBoost)));
                    dof.gaussianEnd.Override(Mathf.Lerp(36f, 3.8f, Mathf.Clamp01(blurBoost)));
                    dof.gaussianMaxRadius.Override(Mathf.Lerp(0.55f, 1.50f, Mathf.Clamp01(blurBoost)));
                }
            }

            // 2. Crimson Tunnel-Vision Vignette pulsing with Heartbeat
            if (vignette != null)
            {
                if (currentBlurSeverity > 0.02f)
                {
                    float vigVal = Mathf.Lerp(baseVignetteIntensity, 0.52f, currentBlurSeverity) + heartbeatWave * 0.10f * currentBlurSeverity;
                    vignette.intensity.Override(Mathf.Clamp(vigVal, 0f, 0.68f));
                    vignette.color.Override(Color.Lerp(Color.black, new Color(0.55f, 0.02f, 0.02f), currentBlurSeverity * 0.85f));
                }
                else
                {
                    vignette.intensity.Override(baseVignetteIntensity);
                    vignette.color.Override(Color.black);
                }
            }

            // 3. Dizzy Chromatic Aberration edge when critically low HP
            if (chromatic != null)
            {
                chromatic.active = currentBlurSeverity > 0.05f;
                if (chromatic.active)
                {
                    chromatic.intensity.Override(Mathf.Lerp(0f, 0.48f, currentBlurSeverity));
                }
            }

            // 4. Slight Desaturation when near death
            if (colorAdj != null)
            {
                colorAdj.saturation.Override(Mathf.Lerp(baseSaturation, -36f, currentBlurSeverity));
            }
        }

        private void UpdateCryingDistressAmbient()
        {
            if (AudioManager.Instance == null || MissionManager.Instance == null) return;
            if (GameManager.Instance != null && !GameManager.Instance.IsGameplayActive) return;

            bool quakeNow = EarthquakeSimulator.Instance != null &&
                            (EarthquakeSimulator.Instance.IsEarthquakeActive || EarthquakeSimulator.Instance.IsAftershockActive);
            bool rescuePhaseWithWaiting = MissionManager.Instance.CurrentMission >= MissionPhase.Mission3_Evacuation &&
                                          MissionManager.Instance.RemainingNPCCount > 0;

            if (!quakeNow && !rescuePhaseWithWaiting) return;

            nextCryAmbientTimer -= Time.deltaTime;
            if (nextCryAmbientTimer <= 0f)
            {
                float vol = quakeNow ? 0.58f : 0.36f;
                AudioManager.Instance.PlayCryingDistress(vol);
                nextCryAmbientTimer = quakeNow ? Random.Range(11f, 17f) : Random.Range(26f, 44f);
            }
        }

        /// <summary>
        /// Triggers a brief dramatic slow-motion pulse when the player survives a critical hit (<= 35% HP).
        /// </summary>
        public void TriggerNearDeathSlowMo(float durationRealSeconds = 1.05f, float minTimeScale = 0.28f)
        {
            if (fatalSlowMoInProgress) return;
            if (Time.unscaledTime - lastNearDeathSlowMoTime < 4.5f) return;
            lastNearDeathSlowMoTime = Time.unscaledTime;

            if (slowMoRoutine != null) StopCoroutine(slowMoRoutine);
            slowMoRoutine = StartCoroutine(NearDeathSlowMoRoutine(durationRealSeconds, minTimeScale));
        }

        private IEnumerator NearDeathSlowMoRoutine(float duration, float minScale)
        {
            Time.timeScale = minScale;
            Time.fixedDeltaTime = 0.02f * minScale;

            float holdTime = duration * 0.42f;
            float elapsed = 0f;
            while (elapsed < holdTime)
            {
                if (GameManager.Instance != null && GameManager.Instance.CurrentState != GameState.Playing)
                    yield break;
                elapsed += Time.unscaledDeltaTime;
                yield return null;
            }

            // Smoothly ramp back to 1.0x normal speed!
            float rampTime = duration * 0.58f;
            elapsed = 0f;
            while (elapsed < rampTime)
            {
                if (GameManager.Instance != null && GameManager.Instance.CurrentState != GameState.Playing)
                    yield break;
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / Mathf.Max(0.05f, rampTime));
                float s = Mathf.Lerp(minScale, 1.0f, t * t);
                Time.timeScale = s;
                Time.fixedDeltaTime = 0.02f * s;
                yield return null;
            }

            if (GameManager.Instance == null || GameManager.Instance.CurrentState == GameState.Playing)
            {
                Time.timeScale = 1f;
                Time.fixedDeltaTime = 0.02f;
            }
            slowMoRoutine = null;
        }

        /// <summary>
        /// Plays a brief dramatic 0.55s slow-mo impact right as the fatal blow hits, then opens Game Over!
        /// </summary>
        public void TriggerFatalSlowMoAndGameOver(string reason, string safetyTip)
        {
            if (fatalSlowMoInProgress) return;
            fatalSlowMoInProgress = true;
            if (slowMoRoutine != null) StopCoroutine(slowMoRoutine);
            StartCoroutine(FatalSlowMoRoutine(reason, safetyTip));
        }

        private IEnumerator FatalSlowMoRoutine(string reason, string safetyTip)
        {
            Time.timeScale = 0.20f;
            Time.fixedDeltaTime = 0.02f * 0.20f;
            if (dof != null)
            {
                dof.active = true;
                dof.gaussianStart.Override(0.1f);
                dof.gaussianEnd.Override(3.0f);
                dof.gaussianMaxRadius.Override(1.5f);
            }

            yield return new WaitForSecondsRealtime(0.55f);

            Time.fixedDeltaTime = 0.02f;
            if (AudioManager.Instance != null) AudioManager.Instance.StopLowHealthHeartbeat();
            if (GameManager.Instance != null)
            {
                GameManager.Instance.TriggerGameOver(reason, safetyTip);
            }
        }
    }
}
