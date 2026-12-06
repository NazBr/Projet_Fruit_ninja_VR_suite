using System.IO;
using UnityEditor;
using UnityEditor.AddressableAssets.Build;
using UnityEditor.AddressableAssets.Settings;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

public static class Part2Builds
{
    private const string PendingBuildTargetKey = "FruitNinjaVR.Part2.PendingBuildTarget";

    private static readonly string[] BuildScenes =
    {
        "Assets/Scenes/MainMenu.unity",
        "Assets/Scenes/PlayScene.unity"
    };

    static Part2Builds()
    {
        EditorApplication.delayCall += ResumePendingBuild;
    }

    [MenuItem("Fruit Ninja VR/Part 2/Build PCVR")]
    public static void BuildWindows()
    {
        BuildTarget target = BuildTarget.StandaloneWindows64;
        BuildTargetGroup group = BuildTargetGroup.Standalone;
        Build(target, group, "build/Part2/Windows/FruitNinjaVR_PCWindows.exe");
    }

    [MenuItem("Fruit Ninja VR/Part 2/Build Quest APK")]
    public static void BuildQuest()
    {
        BuildTarget target = BuildTarget.Android;
        BuildTargetGroup group = BuildTargetGroup.Android;
        PlayerSettings.SetApplicationIdentifier(group, "com.fruitninjavr.quest");
        PlayerSettings.SetScriptingBackend(group, ScriptingImplementation.IL2CPP);
        PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
        PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel32;
        PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevel34;
        EditorUserBuildSettings.buildAppBundle = false;
        Build(target, group, "build/Part2/Quest/FruitNinjaVR_Quest.apk");
    }

    private static void Build(BuildTarget target, BuildTargetGroup group, string outputPath)
    {
        foreach (string scene in BuildScenes)
        {
            if (!File.Exists(scene))
            {
                throw new BuildFailedException("Build scene not found: " + scene);
            }
        }

        if (EditorUserBuildSettings.activeBuildTarget != target)
        {
            SessionState.SetString(PendingBuildTargetKey, target.ToString());
            if (!EditorUserBuildSettings.SwitchActiveBuildTarget(group, target))
            {
                SessionState.EraseString(PendingBuildTargetKey);
                throw new BuildFailedException("Unity could not switch to build target " + target + ".");
            }

            return;
        }

        AddressablesPart2Setup.EnsureConfigured();
        AddressablesPart2Setup.SetBuildGroups(target);

        try
        {
            AddressableAssetSettings.BuildPlayerContent(out AddressablesPlayerBuildResult addressablesResult);
            if (!string.IsNullOrEmpty(addressablesResult.Error))
            {
                throw new BuildFailedException("Addressables build failed: " + addressablesResult.Error);
            }

            Directory.CreateDirectory(Path.GetDirectoryName(outputPath));
            EditorUserBuildSettings.development = true;

            BuildReport report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = BuildScenes,
                locationPathName = outputPath,
                target = target,
                options = BuildOptions.Development
            });

            if (report.summary.result != BuildResult.Succeeded)
            {
                throw new BuildFailedException(target + " build finished with status " + report.summary.result + ".");
            }

            Debug.Log("Part 2 build created at " + Path.GetFullPath(outputPath) + " (" + report.summary.totalSize + " bytes).");
        }
        finally
        {
            AddressablesPart2Setup.EnableAllGroups();
        }
    }

    private static void ResumePendingBuild()
    {
        string targetName = SessionState.GetString(PendingBuildTargetKey, string.Empty);
        if (string.IsNullOrEmpty(targetName) || !System.Enum.TryParse(targetName, out BuildTarget target))
        {
            return;
        }

        SessionState.EraseString(PendingBuildTargetKey);
        try
        {
            if (target == BuildTarget.Android)
            {
                BuildQuest();
            }
            else if (target == BuildTarget.StandaloneWindows64)
            {
                BuildWindows();
            }
        }
        catch (System.Exception exception)
        {
            Debug.LogException(exception);
        }
    }
}
