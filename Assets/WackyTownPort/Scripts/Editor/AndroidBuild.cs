using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace WackyTown.Tools
{
    // Builds the game as an Android APK for sideloading onto a phone: arm64, IL2CPP, the Game scene only, written to
    // Builds/Android/WackyTown-<version>.apk. Run Wacky Town > Build Android APK in the Editor, or from the project folder:
    //   Unity.exe -batchmode -nographics -quit -projectPath . -executeMethod WackyTown.Tools.AndroidBuild.BuildApk -logFile Builds\Android\build.log
    // It needs Android Build Support for this Unity version (Unity Hub > Installs > Add modules), which brings the SDK, NDK and JDK.
    // The APK is signed with Unity's debug key, so it installs by sideloading, not from Google Play. The Windows updater is left out
    // of the build by GitHubUpdater.cs and FrontEnd.cs. The Editor goes back to the platform it was on when the build is done.
    public static class AndroidBuild
    {
        [MenuItem("Wacky Town/Build Android APK")]
        public static void BuildApk()
        {
            if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Android, BuildTarget.Android))
            {
                Fail("Android Build Support is not installed for this Unity version. Add it in Unity Hub.");
                return;
            }

            string projectFolder = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
            string outputFolder = Path.Combine(projectFolder, "Builds", "Android");
            string apkPath = Path.Combine(outputFolder, "WackyTown-" + PlayerSettings.bundleVersion + ".apk");
            Directory.CreateDirectory(outputFolder);

            BuildTarget previous = EditorUserBuildSettings.activeBuildTarget;
            if (previous != BuildTarget.Android &&
                !EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android))
            {
                Fail("Could not switch the project to Android.");
                return;
            }
            EditorUserBuildSettings.buildAppBundle = false;

            BuildReport report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { GameBuildSetup.GameScenePath },
                locationPathName = apkPath,
                target = BuildTarget.Android,
                targetGroup = BuildTargetGroup.Android,
                options = BuildOptions.None
            });
            BuildSummary summary = report.summary;

            if (previous != BuildTarget.Android)
                EditorUserBuildSettings.SwitchActiveBuildTarget(BuildPipeline.GetBuildTargetGroup(previous), previous);

            if (summary.result != BuildResult.Succeeded)
            {
                Fail("The build " + summary.result + " with " + summary.totalErrors + " error(s). See the Console or the build log.");
                return;
            }
            string message = "Built " + apkPath + " (" + (new FileInfo(apkPath).Length / 1048576.0).ToString("0.0") + " MB in " +
                             summary.totalTime.TotalMinutes.ToString("0.0") + " min).";
            Debug.Log("Android build: " + message);
            if (!Application.isBatchMode) EditorUtility.DisplayDialog("Android build", message, "OK");
        }

        static void Fail(string message)
        {
            Debug.LogError("Android build failed: " + message);
            if (Application.isBatchMode) EditorApplication.Exit(1);
            else EditorUtility.DisplayDialog("Android build", message, "OK");
        }
    }
}
