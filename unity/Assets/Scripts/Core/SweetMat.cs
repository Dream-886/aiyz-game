using UnityEngine;

namespace SweetOnline {
    /// <summary>
    /// 3D 材质统一入口。iOS 构建里没有场景引用的 Standard 着色器会被裁剪掉（Shader.Find 返回 null 导致进对局崩溃），
    /// 所以 Build.cs 会把 Standard 加入 Always Included Shaders 并在 Resources/Materials 里放一份基础材质；
    /// 这里优先用被常驻打包的着色器，确实拿不到时安全返回 null（调用方判空，不崩溃）。
    /// </summary>
    public static class SweetMat {
        static Shader shader;
        static bool tried;

        public static Shader StandardShader {
            get {
                if (!tried) {
                    tried = true;
                    shader = Shader.Find("Standard");
                    if (shader == null) {
                        var baseMat = Resources.Load<Material>("Materials/BaseStd");
                        if (baseMat != null) shader = baseMat.shader;
                    }
                    if (shader == null) shader = Shader.Find("Legacy Shaders/Diffuse");
                    if (shader == null) shader = Shader.Find("Sprites/Default");
                    if (shader == null) shader = Shader.Find("Unlit/Color");
                    if (shader == null) Debug.LogWarning("[SweetMat] 找不到可用着色器，3D 材质将是纯色/不可见");
                }
                return shader;
            }
        }

        public static Material New(Color color, float smoothness = 0.35f, float metallic = 0f) {
            var sh = StandardShader;
            if (sh == null) return null;
            var m = new Material(sh);
            if (m.HasProperty("_Color")) m.color = color;
            if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", smoothness);
            if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", metallic);
            if (m.HasProperty("_GlossyReflections")) m.SetFloat("_GlossyReflections", 1f);
            return m;
        }
    }
}
