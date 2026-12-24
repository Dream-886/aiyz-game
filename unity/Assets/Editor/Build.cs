using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class Build
{
    public static void BuildIOS()
    {
        try
        {
            string projectRoot = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
            string repoRoot = Path.GetFullPath(Path.Combine(projectRoot, ".."));
            string version = Environment.GetEnvironmentVariable("APP_VERSION");
            if (string.IsNullOrEmpty(version))
            {
                string f = Path.Combine(repoRoot, "client", "VERSION");
                version = File.Exists(f) ? File.ReadAllText(f).Trim() : "1.0.0";
            }
            string buildNumber = Environment.GetEnvironmentVariable("BUILD_NUMBER");
            if (string.IsNullOrEmpty(buildNumber)) buildNumber = "1";

            Debug.Log("[Build] version=" + version + " build=" + buildNumber);

            PlayerSettings.companyName = "AIYZ";
            PlayerSettings.productName = "AIYZ GAME";
            try { PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.iOS, "cloud.aiyz.game"); }
            catch { PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.iOS, "cloud.aiyz.game"); }
            PlayerSettings.bundleVersion = version;
            PlayerSettings.iOS.buildNumber = buildNumber;
            PlayerSettings.iOS.targetOSVersionString = "15.0";
            PlayerSettings.iOS.sdkVersion = iOSSdkVersion.DeviceSDK;
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.LandscapeLeft;
            PlayerSettings.allowedAutorotateToPortrait = false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = true;
            PlayerSettings.allowedAutorotateToLandscapeRight = true;

            // 主场景（首次构建时用默认相机场景生成）
            Directory.CreateDirectory("Assets/Scenes");
            const string scenePath = "Assets/Scenes/Main.unity";
            if (!File.Exists(scenePath))
            {
                var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
                EditorSceneManager.SaveScene(scene, scenePath);
            }
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(scenePath, true) };

            string output = Path.Combine(projectRoot, "build", "iOS");
            if (Directory.Exists(output)) Directory.Delete(output, true);
            Directory.CreateDirectory(output);

            var opts = new BuildPlayerOptions
            {
                scenes = new[] { scenePath },
                locationPathName = output,
                target = BuildTarget.iOS,
                options = BuildOptions.None,
            };
            BuildReport report = BuildPipeline.BuildPlayer(opts);
            Debug.Log("[Build] result=" + report.summary.result + " output=" + output);
            AssetDatabase.SaveAssets();
            EditorApplication.Exit(report.summary.result == BuildResult.Succeeded ? 0 : 1);
        }
        catch (Exception e)
        {
            Debug.LogError("[Build] exception: " + e);
            EditorApplication.Exit(1);
        }
    }
}
