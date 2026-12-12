using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

/// <summary>
/// Builds the Cup Toss Android APK (ARM64) for the PICO Emulator.
///
/// Every build increments the Unity PlayerSettings version and writes the APK to
///   C:\Projets\Build_PICO-Space-Program-MR_Aquarium\&lt;BuildName&gt;_&lt;version&gt;.apk
/// e.g. CupToss_0.1.1.apk
///
/// Batch mode:
///   Unity.exe -batchmode -nographics -quit -projectPath &lt;project&gt; -executeMethod CupTossApkBuilder.BuildApk
/// </summary>
public static class CupTossApkBuilder
{
    public const string BuildName = "CupToss";
    private const string OutputDir = "C:\\Projets\\Build_PICO-Space-Program-MR_Aquarium";

    [MenuItem("CupToss/Build APK (increment version)")]
    public static void BuildApk()
    {
        EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android);
        PlayerSettings.SetScriptingDefineSymbols(NamedBuildTarget.Android, "PICO_SPATIALIZER;ENABLE_PICO_XR_SDK");
        PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel29;
        PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevelAuto;
        // PXR SDK requires the plain Activity entry point (not GameActivity).
        PlayerSettings.Android.applicationEntry = AndroidApplicationEntry.Activity;
        PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
        PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.Android, "com.picospaceprogram.cuptoss");
        PlayerSettings.productName = BuildName;

        // Increment the PlayerSettings version for this build and use it in the file name.
        string version = IncrementVersion(PlayerSettings.bundleVersion);
        PlayerSettings.bundleVersion = version;
        PlayerSettings.Android.bundleVersionCode = PlayerSettings.Android.bundleVersionCode + 1;

        string outputPath = OutputDir + "\\" + BuildName + "_" + version + ".apk";
        System.IO.Directory.CreateDirectory(OutputDir);

        var scenes = new[] { "Assets/Scenes/SampleScene.unity" };
        var report = BuildPipeline.BuildPlayer(scenes, outputPath, BuildTarget.Android, BuildOptions.None);
        if (report.summary.result == BuildResult.Succeeded)
        {
            Debug.Log("[CupToss] APK built: " + outputPath + " (" + report.summary.totalSize + " bytes)");
        }
        else
        {
            Debug.LogError("[CupToss] APK build failed: " + report.summary.result);
            EditorApplication.Exit(1);
        }
    }

    /// <summary>Bumps the patch segment: 0.1.0 -&gt; 0.1.1. Defaults to 0.1.0 when empty/invalid.</summary>
    private static string IncrementVersion(string current)
    {
        var parts = (string.IsNullOrEmpty(current) ? "0.1.0" : current).Split('.');
        int major = parts.Length > 0 && int.TryParse(parts[0], out var a) ? a : 0;
        int minor = parts.Length > 1 && int.TryParse(parts[1], out var b) ? b : 1;
        int patch = parts.Length > 2 && int.TryParse(parts[2], out var c) ? c : 0;
        return major + "." + minor + "." + (patch + 1);
    }
}
