using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Creates a playable bootstrap scene automatically before a cloud build.
/// The runtime bootstrap then creates the temporary test circuit and controls.
/// </summary>
public sealed class APEXBuildSceneSetup : IPreprocessBuildWithReport
{
    private const string ScenePath = "Assets/Scenes/APEXDriving.unity";

    public int callbackOrder => -1000;

    public void OnPreprocessBuild(BuildReport report)
    {
        EnsureDrivingScene();
    }

    [MenuItem("APEX GP/Generate Driving Test Scene")]
    public static void EnsureDrivingScene()
    {
        string directory = Path.GetDirectoryName(ScenePath);
        if (!Directory.Exists(directory))
            Directory.CreateDirectory(directory);

        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
        GameObject bootstrap = new GameObject("APEX_Driving_Scene_Bootstrap");
        bootstrap.AddComponent<APEXDrivingSceneBootstrap>();
        EditorSceneManager.SaveScene(scene, ScenePath);

        EditorBuildSettings.scenes = new[]
        {
            new EditorBuildSettingsScene(ScenePath, true)
        };

        Debug.Log("APEX GP driving test scene generated: " + ScenePath);
    }
}
