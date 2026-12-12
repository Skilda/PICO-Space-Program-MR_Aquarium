using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

/// <summary>
/// Builds the Cup Toss Android APK (ARM64) for the PICO Emulator.
/// Batch mode:
///   Unity.exe -batchmode -nographics -quit -projectPath &lt;project&gt; -executeMethod CupTossApkBuilder.BuildApk
/// </summary>
public static class CupTossApkBuilder
{
    private const string OutputPath = @"C:\Projets\Build_PICO-Space-Program-MR_Aquarium\CupToss.apk";

    [MenuItem("CupToss/Build APK")]
    public static void BuildApk()
    {
        EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android);
        PlayerSettings.SetScriptingDefineSymbols(NamedBuildTarget.Android, "PICO_SPATIALIZER;ENABLE_PICO_XR_SDK");
        PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel29;
        PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevelAuto;
        PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.Android, "com.picospaceprogram.cuptoss");
        PlayerSettings.productName = "CupToss";
        // PXR SDK requires the plain Activity entry point (not GameActivity).
        PlayerSettings.Android.applicationEntry = AndroidApplicationEntry.Activity;
        PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;

        var scenes = new[] { "Assets/Scenes/SampleScene.unity" };
        var report = BuildPipeline.BuildPlayer(scenes, OutputPath, BuildTarget.Android, BuildOptions.None);
        if (report.summary.result == BuildResult.Succeeded)
        {
            Debug.Log("[CupToss] APK built: " + OutputPath + " (" + report.summary.totalSize + " bytes)");
        }
        else
        {
            Debug.LogError("[CupToss] APK build failed: " + report.summary.result);
            EditorApplication.Exit(1);
        }
    }
}
