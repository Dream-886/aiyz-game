using UnityEngine;

namespace SweetOnline {
    /// <summary>
    /// 统一的低模资源加载器，用于将 Kenney CC0 模型快速引入 3D 场景。
    /// 采用 Resources.Load 实例化 + 调色板材质覆盖，确保无白模且 DrawCall 低。
    /// </summary>
    public static class KenneyModels {
        // 材质缓存，每套 Kit 共享一个材质
        static System.Collections.Generic.Dictionary<string, Material> matCache = new System.Collections.Generic.Dictionary<string, Material>();

        /// <summary> 获取当前默认调色板（Platformer） </summary>
        public static Texture2D Colormap { get { return LoadColormap("platformer"); } }

        /// <summary>
        /// 在指定位置生成模型。
        /// resourcePath: "Models/kenney/platformer/character-oobi" 等
        /// yawDeg: 绕 Y 轴旋转度数
        /// scale: 统一缩放倍数
        /// </summary>
        public static GameObject Spawn(string resourcePath, Vector3 position, float yawDeg, float scale, Transform parent = null) {
            if (string.IsNullOrEmpty(resourcePath)) return null;

            GameObject prefab = Resources.Load<GameObject>(resourcePath);
            if (prefab == null) {
                Debug.LogWarning($"[KenneyModels] Resource not found: {resourcePath}");
                return null;
            }

            GameObject instance = UnityEngine.Object.Instantiate(prefab);
            instance.transform.localPosition = position;
            instance.transform.localRotation = Quaternion.Euler(0f, yawDeg, 0f);
            instance.transform.localScale = Vector3.one * scale;
            if (parent != null) instance.transform.SetParent(parent, true);

            // 材质覆盖：按 kit 加载调色板贴图；没有调色板的包（racing 无 colormap）保留 FBX 自带材质颜色
            string kit = "platformer";
            if (resourcePath.Contains("/racing/")) kit = "racing";
            else if (resourcePath.Contains("/food/")) kit = "food";

            Material mat = GetOrCreateMaterial(kit);
            if (mat != null) {
                Renderer[] renderers = instance.GetComponentsInChildren<Renderer>();
                foreach (var r in renderers) {
                    r.sharedMaterial = mat;
                }
            }

            return instance;
        }

        static Material GetOrCreateMaterial(string kit) {
            if (matCache.TryGetValue(kit, out Material cached) && cached != null) return cached;
            if (matCache.ContainsKey(kit)) return null; // 已经判定该 kit 无可用调色板，不再重试

            Texture2D tex = LoadColormap(kit);
            if (tex == null) {
                // racing 包本身用每模型独立贴图/材质颜色，不覆盖，保留 FBX 导入材质
                matCache[kit] = null;
                return null;
            }
            Material m = SweetMat.New(Color.white, 0.15f, 0f);
            if (m == null) { matCache[kit] = null; return null; }
            m.mainTexture = tex;
            m.color = Color.white;
            matCache[kit] = m;
            return m;
        }

        static Texture2D LoadColormap(string kit) {
            return Resources.Load<Texture2D>("Textures/colormap_" + kit);
        }
    }
}
