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
            PlayerSettings.productName = "SweetLink";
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

            // 主场景：每次构建由代码生成（正交相机 + 挂 SweetOnline.App 的空对象），不依赖手工编辑场景
            Directory.CreateDirectory("Assets/Scenes");
            const string scenePath = "Assets/Scenes/Main.unity";
            {
                var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                var camGo = new GameObject("Main Camera");
                camGo.tag = "MainCamera";
                camGo.transform.position = new Vector3(0f, 0f, -10f);
                var cam = camGo.AddComponent<Camera>();
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = new Color(0.024f, 0.039f, 0.075f, 1f);
                cam.orthographic = true;
                cam.orthographicSize = 5f;
                camGo.AddComponent<AudioListener>();
                var appGo = new GameObject("App");
                var appType = Type.GetType("SweetOnline.App, Assembly-CSharp");
                if (appType != null) appGo.AddComponent(appType);
                else Debug.LogWarning("[Build] SweetOnline.App not found - scene has no app bootstrap");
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
