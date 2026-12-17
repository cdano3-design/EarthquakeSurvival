using UnityEngine;
using UnityEngine.UI;

namespace EarthquakeSurvival
{
    /// <summary>
    /// Controls the Pause Menu triggered via [ESC]: Resume, Settings, Restart, Main Menu, Exit.
    /// </summary>
    public class PauseMenuUI : MonoBehaviour
    {
        public static PauseMenuUI Instance { get; private set; }

        [Header("UI References")]
        public GameObject pausePanel;
        public GameObject pauseButtonsCard;
        public SettingsMenuUI settingsMenu;
        public Button resumeButton;
        public Button settingsButton;
        public Button restartButton;
        public Button mainMenuButton;
        public Button exitButton;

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
            if (pausePanel != null) pausePanel.SetActive(false);

            if (resumeButton != null) resumeButton.onClick.AddListener(OnResumeClicked);
            if (settingsButton != null) settingsButton.onClick.AddListener(OnSettingsClicked);
            if (restartButton != null) restartButton.onClick.AddListener(OnRestartClicked);
            if (mainMenuButton != null) mainMenuButton.onClick.AddListener(OnMainMenuClicked);
            if (exitButton != null) exitButton.onClick.AddListener(OnExitClicked);
        }

        public void ShowPauseMenu(bool visible)
        {
            if (pausePanel != null) pausePanel.SetActive(visible);
            if (pauseButtonsCard != null) pauseButtonsCard.SetActive(visible);
            if (settingsMenu != null && settingsMenu.settingsPanel != null)
            {
                settingsMenu.settingsPanel.SetActive(false);
            }
        }

        private void OnResumeClicked()
        {
            if (GameManager.Instance != null) GameManager.Instance.ResumeGame();
        }

        private void OnSettingsClicked()
        {
            if (settingsMenu != null) settingsMenu.OpenSettings();
        }

        private void OnRestartClicked()
        {
            if (GameManager.Instance != null) GameManager.Instance.RestartGame();
        }

        private void OnMainMenuClicked()
        {
            if (GameManager.Instance != null) GameManager.Instance.LoadMainMenu();
        }

        private void OnExitClicked()
        {
            if (GameManager.Instance != null) GameManager.Instance.QuitGame();
        }
    }
}
