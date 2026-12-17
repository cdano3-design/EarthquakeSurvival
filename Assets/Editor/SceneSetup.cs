#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class SceneSetup
{
    [MenuItem("Tools/Earthquake Survival/Create Game Scene (and add to Build)")]
    public static void CreateScene()
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        new GameObject("GameBootstrap").AddComponent<GameBootstrap>();

        if (!AssetDatabase.IsValidFolder("Assets/Scenes"))
            AssetDatabase.CreateFolder("Assets", "Scenes");

        const string path = "Assets/Scenes/Main.unity";
        EditorSceneManager.SaveScene(scene, path);

        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(path, true) };
        PlayerSettings.productName = "Lindol - Earthquake Survival";

        EditorUtility.DisplayDialog("Earthquake Survival",
            "Scene created at " + path + " and added to Build Settings.\n\nPress PLAY to test the game.", "OK");
    }
}
#endif
