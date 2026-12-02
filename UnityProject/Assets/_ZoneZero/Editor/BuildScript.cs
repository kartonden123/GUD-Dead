using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace ZoneZero.EditorTools
{
    /// <summary>Headless build entry point for CI (game-ci/unity-builder).
    /// Method: ZoneZero.EditorTools.BuildScript.BuildAndroid</summary>
    public static class BuildScript
    {
        public static string BuildAndroid()
        {
            ProjectBootstrap.EnsureProject();
            ConfigureAndroidPlayer();

            string outDir = "Build";
            Directory.CreateDirectory(outDir);
            string outputPath = Path.Combine(outDir, "GUDDead.apk");

            var scenes = new EditorBuildSettingsScene[EditorBuildSettings.scenes.Length];
            for (int i = 0; i < scenes.Length; i++) scenes[i] = EditorBuildSettings.scenes[i];
            if (scenes.Length == 0)
            {
                Debug.LogError("[ZoneZero] No scenes in build settings.");
                return null;
            }

            var options = new BuildPlayerOptions
            {
                scenes = System.Array.ConvertAll(scenes, s => s.path),
                target = BuildTarget.Android,
                locationPathName = outputPath,
            };

            BuildReport report = BuildPipeline.BuildPlayer(options);
            if (report.summary.result != BuildResult.Succeeded)
            {
                Debug.LogError($"[ZoneZero] Build failed: {report.summary.result}, errors: {report.summary.totalErrors}");
                return null;
            }

            Debug.Log($"[ZoneZero] Build OK: {outputPath} ({report.summary.totalSize / 1048576} MB)");
            return outputPath;
        }

        private static void ConfigureAndroidPlayer()
        {
            PlayerSettings.companyName = "GUD";
            PlayerSettings.productName = "GUD Dead";

#if UNITY_ANDROID
            PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.Android, "com.guddead.game");
            PlayerSettings.SetScriptingBackend(BuildTargetGroup.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel26; // Android 8.0
            PlayerSettings.Android.targetSdkVersion = (AndroidSdkVersions)34;
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARMv7 | AndroidArchitecture.ARM64;

            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Landscape;
            PlayerSettings.allowedAutorotateToLandscapeLeft = true;
            PlayerSettings.allowedAutorotateToLandscapeRight = true;
            PlayerSettings.allowedAutorotateToPortrait = false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;

            PlayerSettings.colorSpace = ColorSpace.Linear;
            PlayerSettings.stripEngineCode = true;
            PlayerSettings.gcIncremental = true;
#endif
        }
    }
}
