using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class Build
{
    /// <summary>
    /// 代码里动态创建的材质用 Shader.Find("Standard")，但场景没有引用它时 Unity 会把它从包里裁剪掉（iOS 运行时为 null）。
    /// 这里把 Standard 加入 Always Included Shaders，并在 Resources/Materials 放一份基础材质确保着色器进包。
    /// </summary>
    static void ValidateResources()
    {
        string modelsPath = Path.Combine(Application.dataPath, "Resources", "Models");
        string texturesPath = Path.Combine(Application.dataPath, "Resources", "Textures");
        int fbxCount = Directory.Exists(modelsPath) ? Directory.GetFiles(modelsPath, "*.fbx", SearchOption.AllDirectories).Length : 0;
        int colormapCount = 0;
        if (Directory.Exists(texturesPath))
        {
            foreach (string file in Directory.GetFiles(texturesPath, "colormap_*.png", SearchOption.TopDirectoryOnly)) colormapCount++;
        }
        Debug.Log("[Build] Resources models FBX=" + fbxCount + " colormaps=" + colormapCount + " (Resources 自动打入 Player 包)");
        if (fbxCount == 0) Debug.LogWarning("[Build] Resources/Models 下未找到 FBX 模型");
        if (colormapCount == 0) Debug.LogWarning("[Build] Resources/Textures 下未找到 colormap_*.png 调色板");
    }

    static void EnsureIncludedShadersAndMaterials()
    {
        try
        {
            string[] shaderNames = { "Standard", "Sprites/Default", "UI/Default" };
            var gs = AssetDatabase.LoadAssetAtPath<UnityEngine.Object>("ProjectSettings/GraphicsSettings.asset");
            if (gs != null)
            {
                var so = new SerializedObject(gs);
                var arr = so.FindProperty("m_AlwaysIncludedShaders");
                if (arr != null && arr.isArray)
                {
                    bool changed = false;
                    for (int i = 0; i < shaderNames.Length; i++)
                    {
                        var sh = Shader.Find(shaderNames[i]);
                        if (sh == null) continue;
                        bool has = false;
                        for (int k = 0; k < arr.arraySize; k++)
                        {
                            if (arr.GetArrayElementAtIndex(k).objectReferenceValue == sh) { has = true; break; }
                        }
                        if (!has)
                        {
                            arr.InsertArrayElementAtIndex(arr.arraySize);
                            arr.GetArrayElementAtIndex(arr.arraySize - 1).objectReferenceValue = sh;
                            changed = true;
                        }
                    }
                    if (changed)
                    {
                        so.ApplyModifiedProperties();
                        AssetDatabase.SaveAssets();
                        Debug.Log("[Build] always-included shaders updated");
                    }
                }
            }
            var std = Shader.Find("Standard");
            if (std != null)
            {
                Directory.CreateDirectory("Assets/Resources/Materials");
                const string matPath = "Assets/Resources/Materials/BaseStd.mat";
                if (!File.Exists(matPath))
                {
                    var mat = new Material(std);
                    mat.name = "BaseStd";
                    mat.color = Color.white;
                    AssetDatabase.CreateAsset(mat, matPath);
                    AssetDatabase.SaveAssets();
                    AssetDatabase.Refresh();
                    Debug.Log("[Build] created Resources/Materials/BaseStd.mat");
                }
            }
            else
            {
                Debug.LogWarning("[Build] Standard shader not found while preparing runtime materials");
            }
        }
        catch (Exception e)
        {
            Debug.LogWarning("[Build] EnsureIncludedShadersAndMaterials failed: " + e.Message);
        }
    }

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

            Directory.CreateDirectory("Assets/Scenes");
            const string scenePath = "Assets/Scenes/Main.unity";
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            camGo.transform.position = new Vector3(0f, 1.2f, -10f);
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.74f, 0.91f, 0.98f, 1f);
            cam.orthographic = false;
            cam.fieldOfView = 40f;
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = 100f;
            camGo.AddComponent<AudioListener>();

            ValidateResources();
            EnsureIncludedShadersAndMaterials();

            var lightGo = new GameObject("Candy Key Light");
            lightGo.transform.rotation = Quaternion.Euler(35f, -25f, 0f);
            var light = lightGo.AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1.2f;
            RenderSettings.ambientLight = new Color(.72f, .78f, .9f);

            var stageGo = new GameObject("World Stage");
            var stageType = Type.GetType("SweetOnline.WorldStage, Assembly-CSharp");
            if (stageType != null) stageGo.AddComponent(stageType);
            else Debug.LogWarning("[Build] SweetOnline.WorldStage not found - scene has no 3D stage");

            var appGo = new GameObject("App");
            var appType = Type.GetType("SweetOnline.App, Assembly-CSharp");
            if (appType != null) appGo.AddComponent(appType);
            else Debug.LogWarning("[Build] SweetOnline.App not found - scene has no app bootstrap");
            EditorSceneManager.SaveScene(scene, scenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(scenePath, true) };

            string output = Path.Combine(projectRoot, "build", "iOS");
            if (Directory.Exists(output)) Directory.Delete(output, true);
            Directory.CreateDirectory(output);
            var opts = new BuildPlayerOptions { scenes = new[] { scenePath }, locationPathName = output, target = BuildTarget.iOS, options = BuildOptions.None };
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
