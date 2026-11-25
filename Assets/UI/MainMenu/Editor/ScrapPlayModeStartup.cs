using UnityEditor;
using UnityEditor.SceneManagement;

// Keep Play consistent for the team while allowing gameplay scenes to stay open for editing.
[InitializeOnLoad]
internal static class ScrapPlayModeStartup
{
    private const string MenuPath = "Assets/Scenes/MainMenu.unity";

    static ScrapPlayModeStartup()
    {
        EditorApplication.delayCall += Configure;
    }

    private static void Configure()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        var menu = AssetDatabase.LoadAssetAtPath<SceneAsset>(MenuPath);
        if (menu) EditorSceneManager.playModeStartScene = menu;
        ScrapDevelopmentArenaBuilder.SyncPlayStartScene();
    }
}
