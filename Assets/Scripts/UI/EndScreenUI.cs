using UnityEngine;
using UnityEngine.UI;

namespace EarthquakeSurvival
{
    /// <summary>
    /// Controls both the Game Completion (Victory) Screen and the Game Over Screen,
    /// displaying:
    /// - Decision-Based Score Audit (Ducked Immediately, Avoided Elevator, Waited Until Shaking Stopped, etc.)
    /// - Exact Real Reason Why the Player Died (on Game Over)
    /// - Official PHIVOLCS & NDRRMC "DO's and DON'Ts" tailored to the current location on BOTH Victory and Game Over!
    /// </summary>
    public class EndScreenUI : MonoBehaviour
    {
        public static EndScreenUI Instance { get; private set; }

        [Header("Victory Panel")]
        public GameObject victoryPanel;
        public Text victoryTitleText;
        public Text victoryScoreText;
        public Text victoryMissionsText;
        public Text victoryGradeText;
        public Text safetyKnowledgeResultsText;
        public Text victoryDosDontsText;
        public Button playAgainButton;
        public Button nextLocationButton;
        public Text nextLocationButtonText;
        public Button victoryMainMenuButton;

        [Header("Game Over Panel")]
        public GameObject gameOverPanel;
        public Text gameOverReasonText;
        public Text gameOverTipText;
        public Text gameOverDosDontsText;
        public Text gameOverStatsText;
        public Button retryButton;
        public Button gameOverMainMenuButton;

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
            if (victoryPanel != null) victoryPanel.SetActive(false);
            if (gameOverPanel != null) gameOverPanel.SetActive(false);

            if (playAgainButton != null) playAgainButton.onClick.AddListener(OnRestart);
            if (nextLocationButton != null) nextLocationButton.onClick.AddListener(OnNextLocation);
            if (victoryMainMenuButton != null) victoryMainMenuButton.onClick.AddListener(OnMainMenu);
            if (retryButton != null) retryButton.onClick.AddListener(OnRestart);
            if (gameOverMainMenuButton != null) gameOverMainMenuButton.onClick.AddListener(OnMainMenu);
        }

        public void ShowVictory(int totalScore, int completedMissions, int totalMissions, string grade, string knowledgeResults, float playTime)
        {
            if (gameOverPanel != null) gameOverPanel.SetActive(false);
            if (victoryPanel != null)
            {
                victoryPanel.SetActive(true);
                victoryPanel.transform.SetAsLastSibling();
            }

            int mins = Mathf.FloorToInt(playTime / 60f);
            int secs = Mathf.FloorToInt(playTime % 60f);

            string activeScene = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
            LocationInfo currentLoc = LevelManager.GetBySceneName(activeScene);

            if (victoryTitleText != null)
                victoryTitleText.text = $"{currentLoc.displayName} — SURVIVOR CERTIFIED!";
            if (victoryScoreText != null)
                victoryScoreText.text = $"TOTAL SCORE: {totalScore} pts   |   DIFFICULTY: {DifficultyManager.ShortTag}   |   TIME: {mins:00}:{secs:00}";
            if (victoryMissionsText != null)
                victoryMissionsText.text = $"MISSIONS COMPLETED: {completedMissions} / {totalMissions}";
            if (victoryGradeText != null)
                victoryGradeText.text = grade;
            if (safetyKnowledgeResultsText != null)
                safetyKnowledgeResultsText.text = knowledgeResults;
            if (victoryDosDontsText != null)
                victoryDosDontsText.text = DRRMGuideDatabase.GetDosAndDonts(activeScene);

            if (nextLocationButton != null)
            {
                bool hasNext = LevelManager.HasNextLocation(activeScene);
                nextLocationButton.gameObject.SetActive(hasNext);
                if (hasNext && nextLocationButtonText != null)
                {
                    LocationInfo nextLoc = LevelManager.GetNextLocation(activeScene);
                    nextLocationButtonText.text = $"NEXT: {nextLoc.shortTag} ->";
                }
            }
        }

        public void ShowGameOver(string reason, string safetyTip, int score, int completedMissions)
        {
            if (victoryPanel != null) victoryPanel.SetActive(false);
            if (gameOverPanel != null)
            {
                gameOverPanel.SetActive(true);
                gameOverPanel.transform.SetAsLastSibling();
            }

            string activeScene = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
            LocationInfo currentLoc = LevelManager.GetBySceneName(activeScene);

            if (gameOverReasonText != null)
                gameOverReasonText.text = $"CAUSE OF DEATH: {reason}";
            if (gameOverTipText != null)
                gameOverTipText.text = $"PHIVOLCS / NDRRMC SAFETY LESSON:\n{safetyTip}";
            if (gameOverDosDontsText != null)
                gameOverDosDontsText.text = DRRMGuideDatabase.GetDosAndDonts(activeScene);
            if (gameOverStatsText != null)
                gameOverStatsText.text = $"{currentLoc.displayName} [{DifficultyManager.ShortTag}]   |   Score: {score} pts   |   Missions Completed: {completedMissions} / 6";
        }

        private void OnRestart()
        {
            if (GameManager.Instance != null) GameManager.Instance.RestartGame();
        }

        private void OnNextLocation()
        {
            if (GameManager.Instance != null) GameManager.Instance.LoadNextLocation();
        }

        private void OnMainMenu()
        {
            if (GameManager.Instance != null) GameManager.Instance.LoadMainMenu();
        }
    }
}
