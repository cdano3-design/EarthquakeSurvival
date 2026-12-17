using System.Collections;
using UnityEngine;

namespace EarthquakeSurvival
{
    /// <summary>
    /// Centralized audio manager handling background music, sweeping civil defense siren,
    /// seismic rumble, spoken DRRM emergency PA voiceovers with automatic ducking,
    /// footsteps, and UI/gameplay sound effects.
    /// </summary>
    public class AudioManager : MonoBehaviour
    {
        public static AudioManager Instance { get; private set; }

        public const string PrefMasterVolume = "DRRM_MasterVolume";
        public const string PrefBGMVolume = "DRRM_BGMVolume";

        [Header("Core Audio Clips")]
        public AudioClip bgmClip;
        public AudioClip earthquakeRumbleClip;
        public AudioClip warningAlarmClip;
        public AudioClip footstepClip;
        public AudioClip uiClickClip;
        public AudioClip pickupClip;
        public AudioClip missionCompleteClip;
        public AudioClip hazardWarningClip;
        public AudioClip npcSavedClip;
        public AudioClip victoryFanfareClip;
        public AudioClip flashlightClickClip;
        public AudioClip debrisCrashClip;
        public AudioClip powerOutageClip;
        public AudioClip quizCorrectClip;
        public AudioClip whistleClip;
        public AudioClip healChimeClip;
        public AudioClip breakerSwitchClip;
        public AudioClip helicopterLoopClip;
        public AudioClip glassShatterClip;
        public AudioClip electricBuzzClip;
        public AudioClip landslideRumbleClip;
        public AudioClip waveSurgeClip;
        public AudioClip drinkWaterClip;
        public AudioClip eatFoodClip;
        public AudioClip bandageWrapClip;
        public AudioClip heartbeatClip;
        public AudioClip cryingDistressClip;
        public AudioClip rainLoopClip;
        public AudioClip thunderClapClip;
        public AudioClip extinguisherSprayClip;
        public AudioClip crowbarPryClip;
        public AudioClip radioBeepClip;

        [Header("Spoken DRRM PA Voiceover Clips")]
        public AudioClip voEarthquakeAlert;
        public AudioClip voPowerOutage;
        public AudioClip voEvacuateNow;
        public AudioClip voAftershockAlert;
        public AudioClip voAllClearVictory;
        public AudioClip voMission5Relief;
        public AudioClip voMission6Hazards;
        public AudioClip voStrongAftershock;
        public AudioClip voTsunamiWarning;
        public AudioClip voLandslideWarning;
        public AudioClip voCarryThanks;

        [Header("Volume Settings")]
        [Range(0f, 1f)] public float masterVolume = 0.92f;
        [Range(0f, 1f)] public float bgmVolume = 0.26f;
        [Range(0f, 1f)] public float rumbleVolume = 0.72f;
        [Range(0f, 1f)] public float alarmVolume = 0.56f;
        [Range(0f, 1f)] public float voiceVolume = 1.0f;
        [Range(0f, 1f)] public float sfxVolume = 0.72f;
        [Range(0f, 1f)] public float footstepVolume = 0.45f;

        private AudioSource bgmSource;
        private AudioSource rumbleSource;
        private AudioSource alarmSource;
        private AudioSource voiceSource;
        private AudioSource sfxSource;
        private AudioSource footstepSource;
        private AudioSource heartbeatSource;
        private AudioSource cryingSource;
        private AudioSource rainSource;
        private bool bgmDucked;
        private bool bgmMutedExternally;
        private Coroutine delayedVoiceRoutine;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            masterVolume = PlayerPrefs.GetFloat(PrefMasterVolume, masterVolume);
            bgmVolume = PlayerPrefs.GetFloat(PrefBGMVolume, bgmVolume);
            AudioListener.volume = masterVolume;
            SetupAudioSources();
        }

        private void Start()
        {
            PlayBGM();
        }

        private void Update()
        {
            // Smart ducking: lower siren & rumble slightly while the PA voice speaks so every word is crystal clear!
            bool voiceSpeaking = voiceSource != null && voiceSource.isPlaying;
            if (alarmSource != null && alarmSource.isPlaying)
            {
                float targetAlarm = voiceSpeaking ? alarmVolume * 0.34f : alarmVolume;
                alarmSource.volume = Mathf.Lerp(alarmSource.volume, targetAlarm, Time.unscaledDeltaTime * 6f);
            }
            if (rumbleSource != null && rumbleSource.isPlaying)
            {
                float targetRumble = voiceSpeaking ? rumbleVolume * 0.42f : rumbleVolume;
                rumbleSource.volume = Mathf.Lerp(rumbleSource.volume, targetRumble, Time.unscaledDeltaTime * 6f);
            }
            if (bgmSource != null && bgmSource.isPlaying)
            {
                float targetBgm = bgmMutedExternally ? 0f : ((bgmDucked || voiceSpeaking) ? bgmVolume * 0.22f : bgmVolume);
                bgmSource.volume = Mathf.Lerp(bgmSource.volume, targetBgm, Time.unscaledDeltaTime * 5f);
            }
        }

        private void SetupAudioSources()
        {
            bgmSource = CreateSource("BGM_Source", true, bgmVolume);
            rumbleSource = CreateSource("Rumble_Source", true, rumbleVolume);
            alarmSource = CreateSource("Siren_Source", true, alarmVolume);
            voiceSource = CreateSource("PA_Voice_Source", false, voiceVolume);
            sfxSource = CreateSource("SFX_Source", false, sfxVolume);
            footstepSource = CreateSource("Footstep_Source", false, footstepVolume);
            heartbeatSource = CreateSource("Heartbeat_Source", true, 0f);
            cryingSource = CreateSource("CryingDistress_Source", false, 0.5f);
            rainSource = CreateSource("RainStorm_Source", true, 0.42f);
        }

        private AudioSource CreateSource(string sourceName, bool loop, float volume)
        {
            GameObject child = new GameObject(sourceName);
            child.transform.SetParent(transform, false);
            AudioSource source = child.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.loop = loop;
            source.volume = volume;
            source.spatialBlend = 0f;
            return source;
        }

        public void SetMasterVolume(float volume)
        {
            masterVolume = Mathf.Clamp01(volume);
            AudioListener.volume = masterVolume;
            PlayerPrefs.SetFloat(PrefMasterVolume, masterVolume);
        }

        public void SetBGMVolume(float volume)
        {
            bgmVolume = Mathf.Clamp01(volume);
            PlayerPrefs.SetFloat(PrefBGMVolume, bgmVolume);
            if (bgmSource != null)
            {
                bgmSource.volume = bgmDucked ? bgmVolume * 0.22f : bgmVolume;
            }
        }

        public void PlayBGM()
        {
            if (bgmSource == null || bgmClip == null) return;
            if (bgmSource.clip != bgmClip) bgmSource.clip = bgmClip;
            if (!bgmSource.isPlaying)
            {
                bgmSource.volume = bgmDucked ? bgmVolume * 0.22f : bgmVolume;
                bgmSource.Play();
            }
        }

        public void StartEarthquakeAudio(bool withSiren = true, bool triggerVoiceAlert = false)
        {
            if (rumbleSource != null && earthquakeRumbleClip != null)
            {
                rumbleSource.clip = earthquakeRumbleClip;
                rumbleSource.volume = rumbleVolume;
                if (!rumbleSource.isPlaying) rumbleSource.Play();
            }

            if (withSiren && alarmSource != null && warningAlarmClip != null)
            {
                alarmSource.clip = warningAlarmClip;
                alarmSource.volume = alarmVolume;
                if (!alarmSource.isPlaying) alarmSource.Play();
            }

            bgmDucked = true;

            if (triggerVoiceAlert && voEarthquakeAlert != null)
            {
                // Let the civil defense siren wail for 1.0s first, then start the emergency PA voice!
                PlayVoiceDelayed(voEarthquakeAlert, 1.0f);
            }
        }

        public void StopEarthquakeAudio()
        {
            if (rumbleSource != null && rumbleSource.isPlaying) rumbleSource.Stop();
            if (alarmSource != null && alarmSource.isPlaying) alarmSource.Stop();
            if (cryingSource != null && cryingSource.isPlaying) cryingSource.Stop();
            bgmDucked = false;
        }

        public void UpdateLowHealthHeartbeat(float healthPercent)
        {
            if (heartbeatSource == null || heartbeatClip == null) return;

            if (healthPercent <= 0.38f && healthPercent > 0f)
            {
                float severity = Mathf.Clamp01((0.38f - healthPercent) / 0.32f);
                if (heartbeatSource.clip != heartbeatClip) heartbeatSource.clip = heartbeatClip;
                if (!heartbeatSource.isPlaying) heartbeatSource.Play();

                heartbeatSource.volume = Mathf.Lerp(heartbeatSource.volume, Mathf.Lerp(0.32f, 0.92f, severity), Time.unscaledDeltaTime * 5f);
                heartbeatSource.pitch = Mathf.Lerp(0.95f, 1.48f, severity);
            }
            else if (heartbeatSource.isPlaying)
            {
                heartbeatSource.volume = Mathf.Lerp(heartbeatSource.volume, 0f, Time.unscaledDeltaTime * 5f);
                if (heartbeatSource.volume < 0.02f) heartbeatSource.Stop();
            }
        }

        public void StopLowHealthHeartbeat()
        {
            if (heartbeatSource != null && heartbeatSource.isPlaying)
            {
                heartbeatSource.Stop();
                heartbeatSource.volume = 0f;
            }
        }

        public void PlayCryingDistress(float volumeScale = 0.50f)
        {
            if (cryingSource == null || cryingDistressClip == null) return;
            if (voiceSource != null && voiceSource.isPlaying) return; // Don't talk over emergency PA announcements
            if (!cryingSource.isPlaying)
            {
                cryingSource.clip = cryingDistressClip;
                cryingSource.volume = Mathf.Clamp01(volumeScale);
                cryingSource.pitch = Random.Range(0.94f, 1.06f);
                cryingSource.Play();
            }
        }

        public void PlayVoicePowerOutage() => PlayVoiceDelayed(voPowerOutage, 0.45f);
        public void PlayVoiceEvacuateNow() => PlayVoiceDelayed(voEvacuateNow, 0.5f);
        public void PlayVoiceAftershockAlert() => PlayVoiceDelayed(voAftershockAlert, 0.85f);
        public void PlayVoiceAllClear() => PlayVoiceDelayed(voAllClearVictory, 0.2f);
        public void PlayVoiceMission5Relief() => PlayVoiceDelayed(voMission5Relief, 0.4f);
        public void PlayVoiceMission6Hazards() => PlayVoiceDelayed(voMission6Hazards, 0.4f);
        public void PlayVoiceStrongAftershock() => PlayVoiceDelayed(voStrongAftershock, 0.8f);
        public void PlayVoiceTsunamiWarning() => PlayVoiceDelayed(voTsunamiWarning, 0.25f);
        public void PlayVoiceLandslideWarning() => PlayVoiceDelayed(voLandslideWarning, 0.25f);
        public void PlayVoiceCarryThanks() => PlayVoiceDelayed(voCarryThanks, 0.15f);

        private void PlayVoiceDelayed(AudioClip clip, float delay)
        {
            if (clip == null || voiceSource == null) return;
            if (delayedVoiceRoutine != null) StopCoroutine(delayedVoiceRoutine);
            delayedVoiceRoutine = StartCoroutine(PlayVoiceRoutine(clip, delay));
        }

        private IEnumerator PlayVoiceRoutine(AudioClip clip, float delay)
        {
            if (delay > 0f) yield return new WaitForSecondsRealtime(delay);
            if (voiceSource != null && clip != null)
            {
                voiceSource.Stop();
                voiceSource.clip = clip;
                voiceSource.volume = voiceVolume;
                voiceSource.Play();
            }
        }

        public void PlayFootstep()
        {
            if (footstepSource == null || footstepClip == null) return;
            footstepSource.pitch = Random.Range(0.92f, 1.08f);
            footstepSource.PlayOneShot(footstepClip, footstepVolume);
        }

        public void PlayUIClick() => PlayOneShot(uiClickClip, sfxVolume);
        public void PlayPickup() => PlayOneShot(pickupClip, sfxVolume);
        public void PlayMissionComplete() => PlayOneShot(missionCompleteClip, sfxVolume);
        public void PlayHazardWarning() => PlayOneShot(hazardWarningClip, sfxVolume);
        public void PlayNPCSaved() => PlayOneShot(npcSavedClip, sfxVolume);
        public void PlayVictoryFanfare() => PlayOneShot(victoryFanfareClip, sfxVolume * 1.1f);
        public void PlayFlashlightClick() => PlayOneShot(flashlightClickClip, sfxVolume * 0.85f);
        public void PlayDebrisCrash() => PlayOneShot(debrisCrashClip, sfxVolume * 0.78f);
        public void PlayPowerOutage() => PlayOneShot(powerOutageClip, sfxVolume * 0.9f);
        public void PlayQuizCorrect() => PlayOneShot(quizCorrectClip, sfxVolume);
        public void PlayWhistle() => PlayOneShot(whistleClip, Mathf.Clamp01(sfxVolume * 1.15f));
        public void PlayHealChime() => PlayOneShot(healChimeClip, sfxVolume * 0.9f);
        public void PlayBreakerSwitch() => PlayOneShot(breakerSwitchClip, sfxVolume * 0.95f);
        public void PlayGlassShatter() => PlayOneShot(glassShatterClip, sfxVolume * 0.92f);
        public void PlayLandslideRumble() => PlayOneShot(landslideRumbleClip, sfxVolume * 0.85f);
        public void PlayDrinkWater() => PlayOneShot(drinkWaterClip, sfxVolume * 0.9f);
        public void PlayEatFood() => PlayOneShot(eatFoodClip, sfxVolume * 0.88f);
        public void PlayBandageWrap() => PlayOneShot(bandageWrapClip, sfxVolume * 0.92f);
        public void PlayThunderClap() => PlayOneShot(thunderClapClip, sfxVolume * 0.95f);
        public void PlayExtinguisherSpray() => PlayOneShot(extinguisherSprayClip, sfxVolume * 0.85f);
        public void PlayCrowbarPry() => PlayOneShot(crowbarPryClip, sfxVolume * 0.92f);
        public void PlayRadioBeep() => PlayOneShot(radioBeepClip, sfxVolume * 0.88f);

        public void SetBGMOverrideMuted(bool muted)
        {
            bgmMutedExternally = muted;
            if (bgmSource != null)
            {
                bgmSource.volume = muted ? 0f : (bgmDucked ? bgmVolume * 0.22f : bgmVolume);
            }
        }

        public void SetStormRainLoop(bool active)
        {
            if (rainSource == null || rainLoopClip == null) return;
            if (active)
            {
                if (rainSource.clip != rainLoopClip) rainSource.clip = rainLoopClip;
                rainSource.volume = 0.42f;
                if (!rainSource.isPlaying) rainSource.Play();
            }
            else if (rainSource.isPlaying)
            {
                rainSource.Stop();
            }
        }

        private void PlayOneShot(AudioClip clip, float volume)
        {
            if (sfxSource == null || clip == null) return;
            sfxSource.PlayOneShot(clip, Mathf.Clamp01(volume));
        }
    }
}
