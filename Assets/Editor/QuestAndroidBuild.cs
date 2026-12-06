using System.IO;
using UnityEditor;
using UnityEditor.Android;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

public static class QuestAndroidBuild
{
    private static readonly string[] BuildScenes =
    {
        "Assets/Scenes/MainMenu.unity",
        "Assets/Scenes/PlayScene.unity"
    };

    public static void Build()
    {
        foreach (string scene in BuildScenes)
        {
            if (!File.Exists(scene))
            {
                throw new FileNotFoundException("Scene required for the Quest build was not found.", scene);
            }
        }

        if (!EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android))
        {
            throw new BuildFailedException("Unity could not switch the active target to Android.");
        }

        PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.Android, "com.fruitninjavr.quest");
        PlayerSettings.SetScriptingBackend(BuildTargetGroup.Android, ScriptingImplementation.IL2CPP);
        PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
        PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel32;
        PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevel34;
        AndroidExternalToolsSettings.jdkRootPath = string.Empty;
        EditorUserBuildSettings.buildAppBundle = false;

        const string outputPath = "build/Quest/FruitNinjaVR_Quest.apk";
        Directory.CreateDirectory(Path.GetDirectoryName(outputPath));

        BuildReport report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            scenes = BuildScenes,
            locationPathName = outputPath,
            target = BuildTarget.Android,
            options = BuildOptions.None
        });

        if (report.summary.result != BuildResult.Succeeded)
        {
            throw new BuildFailedException($"Quest APK build finished with status {report.summary.result}.");
        }

        Debug.Log($"Quest APK created at {Path.GetFullPath(outputPath)} ({report.summary.totalSize} bytes).");
    }
}
