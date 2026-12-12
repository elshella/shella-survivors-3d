#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

// Headless Android build entry point. The CI machine (GameCI) runs:
//   Unity -batchmode -quit -executeMethod BuildScript.PerformAndroidBuild
// or game-ci/unity-builder with buildMethod: BuildScript.PerformAndroidBuild.
// The scene is regenerated from code first, so the repo never needs a
// hand-made .unity file checked in.
// Output: build/Android/game.apk (debug-signed; a real keystore is wired
// up in a later milestone).
public static class BuildScript
{
    public static void PerformAndroidBuild()
    {
        SceneBuilder.BuildMainScene();

        PlayerSettings.companyName = "Shella";
        PlayerSettings.productName = "Shella Survivors 3D";
        PlayerSettings.bundleVersion = "0.1.0";
        PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.Android, "com.shella.survivors3d");
        PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
        PlayerSettings.allowedAutorotateToPortrait = true;
        PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
        PlayerSettings.allowedAutorotateToLandscapeLeft = false;
        PlayerSettings.allowedAutorotateToLandscapeRight = false;
        PlayerSettings.Android.useCustomKeystore = false;

        Directory.CreateDirectory("build/Android");
        var options = new BuildPlayerOptions
        {
            scenes = new[] { SceneBuilder.ScenePath },
            locationPathName = "build/Android/game.apk",
            target = BuildTarget.Android,
            options = BuildOptions.None
        };

        BuildReport report = BuildPipeline.BuildPlayer(options);
        Debug.Log("PerformAndroidBuild: " + report.summary.result
            + ", size=" + report.summary.totalSize + " bytes");
        if (report.summary.result != BuildResult.Succeeded)
            EditorApplication.Exit(1);
    }
}
#endif
