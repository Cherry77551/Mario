#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class PhoneSceneSetup
{
    private const string PhoneScenePath = "Assets/Scenes/PhoneController.unity";
    private const string GameScenePath = "Assets/Scenes/SampleScene.unity";
    private const string AndroidAppId = "com.defaultcompany.mariophone";

    [InitializeOnLoadMethod]
    private static void Init()
    {
        EditorApplication.delayCall += () =>
        {
            EnsureAndroidTarget();
            EnsureBuildScenes();
        };
    }

    private static void EnsureAndroidTarget()
    {
        bool needBackend = PlayerSettings.GetScriptingBackend(BuildTargetGroup.Android) != ScriptingImplementation.IL2CPP;
        bool needArch = PlayerSettings.Android.targetArchitectures != AndroidArchitecture.ARM64;
        bool needId = PlayerSettings.GetApplicationIdentifier(BuildTargetGroup.Android) != AndroidAppId;
        if (!needBackend && !needArch && !needId) return;

        PlayerSettings.SetScriptingBackend(BuildTargetGroup.Android, ScriptingImplementation.IL2CPP);
        PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
        PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.Android, AndroidAppId);
        AssetDatabase.SaveAssets();
        Debug.Log("PhoneSceneSetup: Android target set to IL2CPP / ARM64, package=" + AndroidAppId);
    }

    [MenuItem("Mario/Fix Android Target (IL2CPP ARM64)")]
    private static void FixAndroidTargetMenu()
    {
        PlayerSettings.SetScriptingBackend(BuildTargetGroup.Android, ScriptingImplementation.IL2CPP);
        PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
        PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.Android, AndroidAppId);
        AssetDatabase.SaveAssets();
        Debug.Log("PhoneSceneSetup: Android target set to IL2CPP / ARM64, package=" + AndroidAppId);
    }

    private static void EnsureBuildScenes()
    {
        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(PhoneScenePath) == null) return;

        EditorBuildSettingsScene[] current = EditorBuildSettings.scenes;
        bool ok = current.Length >= 2
                  && current[0].path == PhoneScenePath && current[0].enabled
                  && current[1].path == GameScenePath && current[1].enabled;
        if (ok) return;

        EditorBuildSettings.scenes = new[]
        {
            new EditorBuildSettingsScene(PhoneScenePath, true),
            new EditorBuildSettingsScene(GameScenePath, true)
        };
        Debug.Log("PhoneSceneSetup: PhoneController is now build scene 0, SampleScene is scene 1");
    }

    [MenuItem("Mario/Open PhoneController Scene")]
    private static void OpenPhoneScene()
    {
        if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
        {
            EditorSceneManager.OpenScene(PhoneScenePath);
        }
    }

    [MenuItem("Mario/Open Game Scene")]
    private static void OpenGameScene()
    {
        if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
        {
            EditorSceneManager.OpenScene(GameScenePath);
        }
    }
}
#endif
