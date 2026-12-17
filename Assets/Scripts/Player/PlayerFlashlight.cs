using UnityEngine;

namespace EarthquakeSurvival
{
    /// <summary>
    /// Usable Emergency Flashlight attached to the player camera.
    /// Unlocked upon collecting the Flashlight in Mission 1 and toggled with [F].
    /// Especially valuable during the Mission 2 earthquake power outage blackout!
    /// </summary>
    public class PlayerFlashlight : MonoBehaviour
    {
        public static PlayerFlashlight Instance { get; private set; }

        [Header("Flashlight References")]
        public Light spotLight;
        public bool isUnlocked;
        public bool isOn;

        private bool rewardedBlackoutUse;

        private void Awake()
        {
            Instance = this;
        }

        private void Start()
        {
            if (spotLight != null)
            {
                spotLight.enabled = false;
            }
            UpdateHUD();
        }

        private void Update()
        {
            if (!isUnlocked) return;
            if (GameManager.Instance != null && !GameManager.Instance.IsGameplayActive) return;

            if (Input.GetKeyDown(KeyCode.F))
            {
                ToggleFlashlight();
            }
        }

        public void UnlockFlashlight()
        {
            isUnlocked = true;
            UpdateHUD();
        }

        public void ToggleFlashlight()
        {
            if (!isUnlocked) return;
            isOn = !isOn;
            if (spotLight != null)
            {
                spotLight.enabled = isOn;
            }

            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.PlayFlashlightClick();
            }

            // Reward NDRRMC fire-safe use of battery flashlight during power blackout (no candles/matches!)
            if (isOn && !rewardedBlackoutUse && EarthquakeSimulator.Instance != null &&
                EarthquakeSimulator.Instance.IsPowerOutageActive)
            {
                rewardedBlackoutUse = true;
                if (ScoreManager.Instance != null)
                {
                    ScoreManager.Instance.RecordFlashlightInBlackout();
                    ScoreManager.Instance.AddScore(100, "NDRRMC Fire Safety: Used Flashlight in Blackout!");
                }
            }

            UpdateHUD();
        }

        private void UpdateHUD()
        {
            if (HUDManager.Instance != null)
            {
                HUDManager.Instance.UpdateFlashlightStatus(isUnlocked, isOn);
            }
        }
    }
}
