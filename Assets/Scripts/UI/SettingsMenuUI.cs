using UnityEngine;
using UnityEngine.UI;

namespace EarthquakeSurvival
{
    /// <summary>
    /// Reusable Settings panel controlling Master Volume, Music Volume, and Mouse Sensitivity,
    /// persisted across sessions via PlayerPrefs.
    /// </summary>
    public class SettingsMenuUI : MonoBehaviour
    {
        [Header("Panel References")]
        public GameObject settingsPanel;
        public GameObject returnToPanel;

        [Header("Sliders & Labels")]
        public Slider masterVolumeSlider;
        public Text masterVolumeValueText;
        public Slider bgmVolumeSlider;
        public Text bgmVolumeValueText;
        public Slider sensitivitySlider;
        public Text sensitivityValueText;
        public Button backButton;

        private PlayerController cachedPlayer;

        private void Start()
        {
            cachedPlayer = FindFirstObjectByType<PlayerController>();

            float master = PlayerPrefs.GetFloat(AudioManager.PrefMasterVolume, 0.90f);
            float bgm = PlayerPrefs.GetFloat(AudioManager.PrefBGMVolume, 0.28f);
            float sens = PlayerPrefs.GetFloat(PlayerController.PrefMouseSensitivity, 2.0f);

            if (masterVolumeSlider != null)
            {
                masterVolumeSlider.minValue = 0f;
                masterVolumeSlider.maxValue = 1f;
                masterVolumeSlider.value = master;
                masterVolumeSlider.onValueChanged.AddListener(OnMasterChanged);
            }

            if (bgmVolumeSlider != null)
            {
                bgmVolumeSlider.minValue = 0f;
                bgmVolumeSlider.maxValue = 1f;
                bgmVolumeSlider.value = bgm;
                bgmVolumeSlider.onValueChanged.AddListener(OnBGMChanged);
            }

            if (sensitivitySlider != null)
            {
                sensitivitySlider.minValue = 0.5f;
                sensitivitySlider.maxValue = 5.0f;
                sensitivitySlider.value = sens;
                sensitivitySlider.onValueChanged.AddListener(OnSensitivityChanged);
            }

            if (backButton != null)
            {
                backButton.onClick.AddListener(CloseSettings);
            }

            RefreshLabels(master, bgm, sens);
            if (settingsPanel != null) settingsPanel.SetActive(false);
        }

        public void OpenSettings()
        {
            if (AudioManager.Instance != null) AudioManager.Instance.PlayUIClick();
            if (returnToPanel != null) returnToPanel.SetActive(false);
            if (settingsPanel != null) settingsPanel.SetActive(true);
        }

        public void CloseSettings()
        {
            if (AudioManager.Instance != null) AudioManager.Instance.PlayUIClick();
            PlayerPrefs.Save();
            if (settingsPanel != null) settingsPanel.SetActive(false);
            if (returnToPanel != null) returnToPanel.SetActive(true);
        }

        private void OnMasterChanged(float val)
        {
            if (AudioManager.Instance != null) AudioManager.Instance.SetMasterVolume(val);
            else AudioListener.volume = val;
            PlayerPrefs.SetFloat(AudioManager.PrefMasterVolume, val);
            if (masterVolumeValueText != null) masterVolumeValueText.text = $"{Mathf.RoundToInt(val * 100f)}%";
        }

        private void OnBGMChanged(float val)
        {
            if (AudioManager.Instance != null) AudioManager.Instance.SetBGMVolume(val);
            PlayerPrefs.SetFloat(AudioManager.PrefBGMVolume, val);
            if (bgmVolumeValueText != null) bgmVolumeValueText.text = $"{Mathf.RoundToInt(val * 100f)}%";
        }

        private void OnSensitivityChanged(float val)
        {
            if (cachedPlayer == null) cachedPlayer = FindFirstObjectByType<PlayerController>();
            if (cachedPlayer != null) cachedPlayer.SetMouseSensitivity(val);
            PlayerPrefs.SetFloat(PlayerController.PrefMouseSensitivity, val);
            if (sensitivityValueText != null) sensitivityValueText.text = $"{val:0.0}x";
        }

        private void RefreshLabels(float master, float bgm, float sens)
        {
            if (masterVolumeValueText != null) masterVolumeValueText.text = $"{Mathf.RoundToInt(master * 100f)}%";
            if (bgmVolumeValueText != null) bgmVolumeValueText.text = $"{Mathf.RoundToInt(bgm * 100f)}%";
            if (sensitivityValueText != null) sensitivityValueText.text = $"{sens:0.0}x";
        }
    }
}
