using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace EarthquakeSurvival.EditorTools
{
    /// <summary>
    /// Automatically opens MainMenu.unity when the Unity Editor is on an empty/untitled scene
    /// so pressing Play immediately starts EARTHQUAKE SURVIVAL.
    /// </summary>
    [InitializeOnLoad]
    public static class AutoOpenStartupScene
    {
        private const string MainMenuPath = "Assets/Scenes/MainMenu.unity";
        private const string GameplayPath = "Assets/Scenes/EarthquakeSurvival.unity";

        static AutoOpenStartupScene()
        {
            EditorApplication.delayCall += TryOpenMainMenuIfUntitled;
        }

        private static void TryOpenMainMenuIfUntitled()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            if (Application.isBatchMode) return;

            Scene active = SceneManager.GetActiveScene();
            if (string.IsNullOrEmpty(active.path) && System.IO.File.Exists(MainMenuPath))
            {
                EditorSceneManager.OpenScene(MainMenuPath, OpenSceneMode.Single);
                Debug.Log("[EarthquakeSurvival] Automatically loaded Assets/Scenes/MainMenu.unity. Press Play to start!");
            }
        }

        [MenuItem("Earthquake Survival/Open Main Menu Scene")]
        public static void OpenMainMenu()
        {
            if (System.IO.File.Exists(MainMenuPath))
            {
                EditorSceneManager.OpenScene(MainMenuPath, OpenSceneMode.Single);
            }
        }

        [MenuItem("Earthquake Survival/Open Gameplay Scene")]
        public static void OpenGameplay()
        {
            if (System.IO.File.Exists(GameplayPath))
            {
                EditorSceneManager.OpenScene(GameplayPath, OpenSceneMode.Single);
            }
        }
    }
}
