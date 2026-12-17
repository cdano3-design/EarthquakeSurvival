using UnityEngine;
using UnityEngine.SceneManagement;

namespace EarthquakeSurvival
{
    public enum GameState
    {
        Playing,
        Paused,
        Quiz,
        Victory,
        GameOver
    }

    /// <summary>
    /// Top-level game state manager coordinating pause/resume, timer, cursor lock,
    /// DRRM Safety Quiz, Victory / Game Over transitions, and Scene Management.
    /// </summary>
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        [Header("Scene Names")]
        public string mainMenuSceneName = "MainMenu";
        public string gameplaySceneName = "EarthquakeSurvival";

        private GameState currentState = GameState.Playing;
        private float elapsedPlayTime;
        private bool isIntroPlaying;

        public GameState CurrentState => currentState;
        public bool IsGameplayActive => currentState == GameState.Playing && !isIntroPlaying;
        public float ElapsedPlayTime => elapsedPlayTime;

        public void SetIntroPlaying(bool playing)
        {
            isIntroPlaying = playing;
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
            Time.timeScale = 1f;
            currentState = GameState.Playing;
            SetCursorLocked(true);

            // Auto-attach all Mega Enhancement runtime systems across every playable scene!
            if (GetComponent<SquadCommandSystem>() == null) gameObject.AddComponent<SquadCommandSystem>();
            if (GetComponent<EvacuationPathGuide>() == null) gameObject.AddComponent<EvacuationPathGuide>();
            if (GetComponent<CompassAndPEISBarUI>() == null) gameObject.AddComponent<CompassAndPEISBarUI>();
            if (GetComponent<GoBagInventoryUI>() == null) gameObject.AddComponent<GoBagInventoryUI>();
            if (GetComponent<QuakeWorldEventsController>() == null) gameObject.AddComponent<QuakeWorldEventsController>();
        }

        private void Update()
        {
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                if (GoBagInventoryUI.Instance != null && GoBagInventoryUI.Instance.IsOpen)
                {
                    GoBagInventoryUI.Instance.CloseOverlay();
                    return;
                }
                if (currentState == GameState.Playing) PauseGame();
                else if (currentState == GameState.Paused) ResumeGame();
            }

            if (currentState == GameState.Playing)
            {
                elapsedPlayTime += Time.deltaTime;
                if (HUDManager.Instance != null) HUDManager.Instance.UpdateTimer(elapsedPlayTime);
            }
        }

        public void PauseGame()
        {
            if (currentState != GameState.Playing) return;
            currentState = GameState.Paused;
            Time.timeScale = 0f;
            SetCursorLocked(false);

            if (AudioManager.Instance != null) AudioManager.Instance.PlayUIClick();
            if (PauseMenuUI.Instance != null) PauseMenuUI.Instance.ShowPauseMenu(true);
        }

        public void ResumeGame()
        {
            if (currentState != GameState.Paused) return;
            currentState = GameState.Playing;
            Time.timeScale = 1f;
            SetCursorLocked(true);

            if (AudioManager.Instance != null) AudioManager.Instance.PlayUIClick();
            if (PauseMenuUI.Instance != null) PauseMenuUI.Instance.ShowPauseMenu(false);
        }

        public void StartDRRMQuiz()
        {
            if (currentState != GameState.Playing) return;
            currentState = GameState.Quiz;
            Time.timeScale = 0f;
            SetCursorLocked(false);

            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.StopEarthquakeAudio();
                AudioManager.Instance.PlayMissionComplete();
            }

            if (DRRMQuizUI.Instance != null)
            {
                DRRMQuizUI.Instance.StartQuiz();
            }
            else
            {
                TriggerVictory();
            }
        }

        public void TriggerVictory()
        {
            if (currentState == GameState.Victory || currentState == GameState.GameOver) return;
            currentState = GameState.Victory;
            Time.timeScale = 0f;
            SetCursorLocked(false);

            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.StopEarthquakeAudio();
                AudioManager.Instance.PlayVictoryFanfare();
            }

            if (EndScreenUI.Instance != null)
            {
                int score = ScoreManager.Instance != null ? ScoreManager.Instance.totalScore : 0;
                int rescued = ScoreManager.Instance != null ? (ScoreManager.Instance.npcsRescued + ScoreManager.Instance.rubbleRescued) : 0;
                string grade = ScoreManager.Instance != null ? ScoreManager.Instance.GetSafetyGrade() : "CERTIFIED";
                string shortRank = grade.Length >= 6 ? grade.Substring(0, 6) : grade;
                string activeScene = SceneManager.GetActiveScene().name;
                LocationInfo loc = LevelManager.GetBySceneName(activeScene);
                string modeTag = $"{loc.shortTag}-{DifficultyManager.ShortTag}";
                bool isNewHigh = LeaderboardManager.RecordRun(score, elapsedPlayTime, modeTag, shortRank);

                // Record persistent Career Progression, 3-Star Level Mastery, Achievements & Outfits!
                bool usedElev = ScoreManager.Instance != null && ScoreManager.Instance.usedElevatorMistake;
                bool rushedOut = ScoreManager.Instance != null && ScoreManager.Instance.rushedOutsideMistake;
                int hits = ScoreManager.Instance != null ? ScoreManager.Instance.hazardHits : 0;
                int quizOk = ScoreManager.Instance != null ? ScoreManager.Instance.quizCorrect : 0;
                int earnedStars = LevelMasteryManager.RecordLevelVictory(activeScene, score, usedElev, rushedOut, hits, quizOk);
                string starBanner = $"LEVEL MASTERY: {LevelMasteryManager.FormatStars(earnedStars)} ({earnedStars}/3 STARS)  |  CAREER: {LevelMasteryManager.GetTotalCareerStars()}/{LevelMasteryManager.GetMaxCareerStars()} ★";

                var newUnlocks = ProgressionRewardManager.RecordRunProgress(activeScene, score, rescued, true, grade.Contains("RANK S"));
                if (ScoreManager.Instance != null && !ScoreManager.Instance.usedElevatorMistake)
                    AchievementManager.Unlock(AchievementId.NoElevatorDiscipline);
                if (WeatherTimeManager.IsNightOrStorm)
                    AchievementManager.Unlock(AchievementId.StormSurvivor);
                if (ScoreManager.Instance != null && ScoreManager.Instance.quizCorrect >= ScoreManager.Instance.quizTotal)
                    AchievementManager.Unlock(AchievementId.PHIVOLCSScholar);

                string knowledge = ScoreManager.Instance != null ? ScoreManager.Instance.BuildSafetyKnowledgeReport() : "";
                if (newUnlocks.Count > 0)
                {
                    grade = $"{starBanner}\n★ NEW OUTFIT UNLOCKED: {string.Join(", ", newUnlocks)}! ★  |  {grade}";
                }
                else if (isNewHigh)
                {
                    grade = $"{starBanner}\n★ NEW HIGH SCORE! ★  {grade}";
                }
                else
                {
                    grade = $"{starBanner}\n{grade}";
                }
                EndScreenUI.Instance.ShowVictory(score, 6, 6, grade, knowledge, elapsedPlayTime);
            }
        }

        public void TriggerGameOver(string reason, string safetyTip)
        {
            if (currentState == GameState.Victory || currentState == GameState.GameOver) return;
            currentState = GameState.GameOver;
            Time.timeScale = 0f;
            SetCursorLocked(false);

            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.StopEarthquakeAudio();
                AudioManager.Instance.PlayHazardWarning();
            }

            if (EndScreenUI.Instance != null)
            {
                int score = ScoreManager.Instance != null ? ScoreManager.Instance.totalScore : 0;
                int rescued = ScoreManager.Instance != null ? (ScoreManager.Instance.npcsRescued + ScoreManager.Instance.rubbleRescued) : 0;
                int completed = MissionManager.Instance != null ? MissionManager.Instance.CompletedMissionCount : 0;
                // Even failed runs earn partial career points & rescues toward unlocking new outfits!
                var newUnlocks = ProgressionRewardManager.RecordRunProgress(SceneManager.GetActiveScene().name, score / 2, rescued, false, false);
                string finalTip = newUnlocks.Count > 0
                    ? $"{safetyTip}\n\n★ REWARD UNLOCKED: {string.Join(", ", newUnlocks)} (Equip in Main Menu Wardrobe!)"
                    : safetyTip;
                EndScreenUI.Instance.ShowGameOver(reason, finalTip, score, completed);
            }
        }

        public void RestartGame()
        {
            Time.timeScale = 1f;
            if (AudioManager.Instance != null) AudioManager.Instance.PlayUIClick();
            SceneManager.LoadScene(SceneManager.GetActiveScene().name);
        }

        public void LoadNextLocation()
        {
            Time.timeScale = 1f;
            SetCursorLocked(false);
            if (AudioManager.Instance != null) AudioManager.Instance.PlayUIClick();
            LevelManager.LoadNextLocation(SceneManager.GetActiveScene().name);
        }

        public void LoadMainMenu()
        {
            Time.timeScale = 1f;
            SetCursorLocked(false);
            if (AudioManager.Instance != null) AudioManager.Instance.PlayUIClick();
            SceneManager.LoadScene(mainMenuSceneName);
        }

        public void QuitGame()
        {
            Time.timeScale = 1f;
            if (AudioManager.Instance != null) AudioManager.Instance.PlayUIClick();
            #if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
            #else
            Application.Quit();
            #endif
        }

        public void SetCursorLocked(bool locked)
        {
            Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !locked;
        }
    }
}
