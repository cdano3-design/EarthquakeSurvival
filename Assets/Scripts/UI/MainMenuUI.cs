using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace EarthquakeSurvival
{
    /// <summary>
    /// Controls the Main Menu UI: 6-Location / Level Selector (House, School, Mall, Office,
    /// Road/Bridge, Seaside Tsunami), Start Game, Difficulty Mode, Instructions, Settings, About, and Exit.
    /// </summary>
    public class MainMenuUI : MonoBehaviour
    {
        [Header("Scene Config")]
        public string gameplaySceneName = "EarthquakeSurvival";

        [Header("Panels")]
        public GameObject mainButtonsPanel;
        public GameObject locationSelectPanel;
        public GameObject instructionsPanel;
        public GameObject aboutPanel;
        public SettingsMenuUI settingsMenu;
        public OutfitWardrobeUI wardrobeUI;

        [Header("Buttons")]
        public Button startGameButton;
        public Text startGameButtonLabel;
        public Button difficultyButton;
        public Text difficultyButtonLabel;
        public Button wardrobeButton;
        public Text wardrobeButtonLabel;
        public Button vrModeButton;
        public Text vrModeButtonLabel;
        public Button weatherButton;
        public Text weatherButtonLabel;
        public Button instructionsButton;
        public Button settingsButton;
        public Button aboutButton;
        public Button exitGameButton;
        public Button closeInstructionsButton;
        public Button closeAboutButton;

        [Header("6-Location Selector UI")]
        public Button[] locationButtons;
        public Image[] locationButtonBackgrounds;
        public Text selectedLocationTitleText;
        public Text selectedLocationDescText;

        [Header("Leaderboard Display")]
        public Text leaderboardBodyText;

        private void Start()
        {
            Time.timeScale = 1f;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;

            ShowMainPanel();

            if (startGameButton != null) startGameButton.onClick.AddListener(OnStartGame);
            if (difficultyButton != null) difficultyButton.onClick.AddListener(OnToggleDifficulty);
            if (wardrobeButton != null) wardrobeButton.onClick.AddListener(OnShowWardrobe);
            if (vrModeButton != null) vrModeButton.onClick.AddListener(OnToggleVRMode);
            if (weatherButton != null) weatherButton.onClick.AddListener(OnToggleWeather);
            if (instructionsButton != null) instructionsButton.onClick.AddListener(OnShowInstructions);
            if (settingsButton != null) settingsButton.onClick.AddListener(OnShowSettings);
            if (aboutButton != null) aboutButton.onClick.AddListener(OnShowAbout);
            if (exitGameButton != null) exitGameButton.onClick.AddListener(OnExitGame);
            if (closeInstructionsButton != null) closeInstructionsButton.onClick.AddListener(ShowMainPanel);
            if (closeAboutButton != null) closeAboutButton.onClick.AddListener(ShowMainPanel);

            if (locationButtons != null)
            {
                for (int i = 0; i < locationButtons.Length; i++)
                {
                    int capturedIndex = i;
                    if (locationButtons[i] != null)
                    {
                        locationButtons[i].onClick.AddListener(() => OnSelectLocation(capturedIndex));
                    }
                }
            }

            RefreshDifficultyUI();
            RefreshLocationSelectorUI();
            RefreshVRModeUI();
            RefreshWeatherUI();

            if (leaderboardBodyText != null)
            {
                leaderboardBodyText.text = LeaderboardManager.BuildLeaderboardText();
            }
        }

        public void OnSelectLocation(int index)
        {
            PlayClick();
            LevelManager.SelectedLevelIndex = index;
            RefreshLocationSelectorUI();
        }

        private void RefreshLocationSelectorUI()
        {
            int selected = LevelManager.SelectedLevelIndex;
            LocationInfo info = LevelManager.CurrentSelected;

            int stars = LevelMasteryManager.GetStars(info.sceneName);
            int bestScore = LevelMasteryManager.GetBestScore(info.sceneName);
            string starsStr = LevelMasteryManager.FormatStars(stars);
            int totalStars = LevelMasteryManager.GetTotalCareerStars();
            int maxStars = LevelMasteryManager.GetMaxCareerStars();

            if (selectedLocationTitleText != null)
            {
                selectedLocationTitleText.text = $"{info.displayName}  {starsStr}   |   CAREER: {totalStars}/{maxStars} ★";
                selectedLocationTitleText.color = Color.Lerp(info.accentColor, Color.white, 0.35f);
            }

            if (selectedLocationDescText != null)
            {
                string bestLine = bestScore > 0 ? $"Best Score: {bestScore} pts  •  " : "";
                selectedLocationDescText.text = $"{bestLine}{info.subtitle}\n{info.safeSpotsSummary}\n{info.hazardsSummary}";
            }

            if (locationButtons != null)
            {
                for (int i = 0; i < locationButtons.Length && i < LevelManager.Locations.Length; i++)
                {
                    if (locationButtons[i] == null) continue;
                    Text btnTxt = locationButtons[i].GetComponentInChildren<Text>();
                    if (btnTxt != null)
                    {
                        LocationInfo loc = LevelManager.Locations[i];
                        string locStars = LevelMasteryManager.FormatStars(LevelMasteryManager.GetStars(loc.sceneName));
                        btnTxt.text = $"{loc.shortTag}  {locStars}\n{loc.subtitle}";
                    }
                }
            }

            if (startGameButtonLabel != null)
            {
                startGameButtonLabel.text = $"PLAY: {info.shortTag}";
            }

            if (locationButtonBackgrounds != null)
            {
                for (int i = 0; i < locationButtonBackgrounds.Length && i < LevelManager.Locations.Length; i++)
                {
                    if (locationButtonBackgrounds[i] == null) continue;
                    Color baseC = LevelManager.Locations[i].accentColor;
                    locationButtonBackgrounds[i].color = (i == selected)
                        ? new Color(Mathf.Min(1f, baseC.r * 1.25f), Mathf.Min(1f, baseC.g * 1.25f), Mathf.Min(1f, baseC.b * 1.25f), 1f)
                        : new Color(baseC.r * 0.45f, baseC.g * 0.45f, baseC.b * 0.45f, 0.92f);
                }
            }
        }

        private void OnToggleDifficulty()
        {
            PlayClick();
            DifficultyManager.CycleDifficulty();
            RefreshDifficultyUI();
        }

        private void OnToggleVRMode()
        {
            PlayClick();
            VRModeManager.CycleMode();
            RefreshVRModeUI();
        }

        private void OnToggleWeather()
        {
            PlayClick();
            WeatherTimeManager.CycleMode();
            RefreshWeatherUI();
        }

        private void RefreshWeatherUI()
        {
            if (weatherButtonLabel != null)
            {
                weatherButtonLabel.text = $"WEATHER: {WeatherTimeManager.DisplayName}";
            }
            if (weatherButton != null)
            {
                Image bg = weatherButton.GetComponent<Image>();
                if (bg != null) bg.color = WeatherTimeManager.ButtonColor;
            }
        }

        private void RefreshVRModeUI()
        {
            if (vrModeButtonLabel != null)
            {
                vrModeButtonLabel.text = $"VR MODE: {VRModeManager.DisplayName}";
            }
            if (vrModeButton != null)
            {
                Image bg = vrModeButton.GetComponent<Image>();
                if (bg != null) bg.color = VRModeManager.ButtonColor;
            }
        }

        private void RefreshDifficultyUI()
        {
            if (difficultyButtonLabel != null)
            {
                difficultyButtonLabel.text = $"DIFFICULTY: {DifficultyManager.ModeDisplayName}";
            }
            if (difficultyButton != null)
            {
                Image bg = difficultyButton.GetComponent<Image>();
                if (bg != null) bg.color = DifficultyManager.ModeAccentColor;
            }
        }

        public void ShowMainPanel()
        {
            PlayClick();
            if (mainButtonsPanel != null) mainButtonsPanel.SetActive(true);
            if (locationSelectPanel != null) locationSelectPanel.SetActive(true);
            if (instructionsPanel != null) instructionsPanel.SetActive(false);
            if (aboutPanel != null) aboutPanel.SetActive(false);
            if (wardrobeUI != null && wardrobeUI.wardrobePanel != null) wardrobeUI.wardrobePanel.SetActive(false);
            if (settingsMenu != null && settingsMenu.settingsPanel != null)
            {
                settingsMenu.settingsPanel.SetActive(false);
            }
            RefreshWardrobeButtonLabel();
        }

        private void RefreshWardrobeButtonLabel()
        {
            if (wardrobeButtonLabel != null)
            {
                var eq = ProgressionRewardManager.EquippedOutfit;
                int unlocked = ProgressionRewardManager.CountUnlockedOutfits();
                int total = ProgressionRewardManager.Outfits.Length;
                wardrobeButtonLabel.text = $"OUTFITS ({unlocked}/{total}): {eq.displayName}";
            }
        }

        private void OnShowWardrobe()
        {
            if (mainButtonsPanel != null) mainButtonsPanel.SetActive(false);
            if (locationSelectPanel != null) locationSelectPanel.SetActive(false);
            if (instructionsPanel != null) instructionsPanel.SetActive(false);
            if (aboutPanel != null) aboutPanel.SetActive(false);
            if (wardrobeUI != null) wardrobeUI.OpenWardrobe();
        }

        private void OnStartGame()
        {
            PlayClick();
            LevelManager.LoadLocation(LevelManager.SelectedLevelIndex);
        }

        private void OnShowInstructions()
        {
            PlayClick();
            if (mainButtonsPanel != null) mainButtonsPanel.SetActive(false);
            if (locationSelectPanel != null) locationSelectPanel.SetActive(false);
            if (instructionsPanel != null) instructionsPanel.SetActive(true);
            if (aboutPanel != null) aboutPanel.SetActive(false);
        }

        private void OnShowSettings()
        {
            if (instructionsPanel != null) instructionsPanel.SetActive(false);
            if (aboutPanel != null) aboutPanel.SetActive(false);
            if (locationSelectPanel != null) locationSelectPanel.SetActive(false);
            if (settingsMenu != null) settingsMenu.OpenSettings();
        }

        private void OnShowAbout()
        {
            PlayClick();
            if (mainButtonsPanel != null) mainButtonsPanel.SetActive(false);
            if (locationSelectPanel != null) locationSelectPanel.SetActive(false);
            if (instructionsPanel != null) instructionsPanel.SetActive(false);
            if (aboutPanel != null) aboutPanel.SetActive(true);
        }

        private void OnExitGame()
        {
            PlayClick();
            #if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
            #else
            Application.Quit();
            #endif
        }

        private void PlayClick()
        {
            if (AudioManager.Instance != null) AudioManager.Instance.PlayUIClick();
        }
    }
}
