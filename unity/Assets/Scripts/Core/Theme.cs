using System.Collections.Generic;
using UnityEngine;

namespace SweetOnline {
    /// <summary> 蛋仔派对风糖果配色（对齐 designs/v4 预览图）。 </summary>
    public static class Theme {
        // 旧名字保留（别处引用），颜色已统一换成糖果色系。
        public static readonly Color Gold = Hex("ffd23f");
        public static readonly Color GoldLight = Hex("fff29a");
        public static readonly Color GoldBright = Hex("f08a00");
        public static readonly Color Background = Hex("3d2b2b");
        public static readonly Color Panel = Hex("ffffff");
        public static readonly Color PanelRaised = Hex("fff8ee");
        public static readonly Color Ink = Hex("3d2b2b");
        public static readonly Color InkSecondary = Hex("7b6670");
        public static readonly Color InkTertiary = Hex("a99aa3");
        public static readonly Color Line = Hex("ffd6e6");
        public static readonly Color Teal = Hex("4ee3b0");
        public static readonly Color Dim = Hex("cfc3c9");

        // 糖果色板
        public static readonly Color Pink = Hex("ff7db4");
        public static readonly Color Pink2 = Hex("ff4f97");
        public static readonly Color Yellow = Hex("ffd23f");
        public static readonly Color Orange = Hex("ff9a2e");
        public static readonly Color Mint = Hex("4ee3b0");
        public static readonly Color Purple = Hex("9b7bff");
        public static readonly Color Blue = Hex("4aa8ff");
        public static readonly Color Cream = Hex("fff8ee");
        public static readonly Color Sky1 = Hex("ffe9f2");
        public static readonly Color Sky2 = Hex("cfeaff");
        public static readonly Color SkyTop = Hex("e8f7ff");
        public static readonly Color SkyBottom = Hex("d6ecff");

        // 按钮的厚底阴影色 / 文字色
        public static readonly Color AmberDeep = Hex("6b3a00");
        public static readonly Color YellowShade = Hex("d98a00");
        public static readonly Color PinkShade = Hex("c93070");
        public static readonly Color BlueShade = Hex("2468c0");
        public static readonly Color MintShade = Hex("22a87a");
        public static readonly Color CardShadow = new Color(0.42f, 0.60f, 0.84f, 0.16f);

        public static Font Regular { get { return Resources.Load<Font>("Fonts/NotoSansSC-Regular"); } }
        public static Font Bold { get { return Resources.Load<Font>("Fonts/NotoSansSC-Bold"); } }

        public static Color Hex(string value) {
            Color c;
            if (!ColorUtility.TryParseHtmlString("#" + value, out c)) return Color.white;
            return c;
        }

        public static Color WithAlpha(Color c, float a) { c.a = a; return c; }

        /// <summary> 按 t（0..1）在两色之间取值，用于渐变。 </summary>
        public static Color Mix(Color a, Color b, float t) { return Color.Lerp(a, b, Mathf.Clamp01(t)); }
    }

    /// <summary> 程序化贴图/精灵：纯色、圆角、渐变、蛋形，全部代码生成，不依赖外部资源。 </summary>
    public static class Tex {
        static Sprite white;
        static Sprite clear;
        public static Sprite Clear {
            get {
                if (clear == null) {
                    var tex = new Texture2D(1, 1, TextureFormat.RGBA32, false);
                    tex.SetPixel(0, 0, new Color(1f, 1f, 1f, 0f));
                    tex.Apply();
                    clear = Sprite.Create(tex, new Rect(0, 0, 1, 1), new Vector2(0.5f, 0.5f), 1f);
                }
                return clear;
            }
        }
        public static Sprite White {
            get {
                if (white == null) {
                    var tex = new Texture2D(1, 1, TextureFormat.RGBA32, false);
                    tex.SetPixel(0, 0, Color.white);
                    tex.Apply();
                    white = Sprite.Create(tex, new Rect(0, 0, 1, 1), new Vector2(0.5f, 0.5f), 1f);
                }
                return white;
            }
        }

        static Sprite glow;
        /// <summary> 径向渐变（中心白→边缘透明），Image.color 着色后当柔和光晕用。 </summary>
        public static Sprite Glow {
            get {
                if (glow == null) {
                    const int n = 32;
                    var tex = new Texture2D(n, n, TextureFormat.RGBA32, false);
                    tex.wrapMode = TextureWrapMode.Clamp;
                    tex.filterMode = FilterMode.Bilinear;
                    var px = new Color[n * n];
                    for (int y = 0; y < n; y++) {
                        for (int x = 0; x < n; x++) {
                            float dx = (x + 0.5f) / n - 0.5f, dy = (y + 0.5f) / n - 0.5f;
                            float d = Mathf.Sqrt(dx * dx + dy * dy) * 2f;
                            float a = Mathf.Clamp01(1f - d);
                            a = a * a;
                            px[y * n + x] = new Color(1f, 1f, 1f, a);
                        }
                    }
                    tex.SetPixels(px);
                    tex.Apply();
                    glow = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 1f);
                }
                return glow;
            }
        }

        static Sprite vertical;
        /// <summary> 32x32 竖直渐变（顶部白→底部透明），用来给背景压暗和顶部高光。 </summary>
        public static Sprite VerticalFade {
            get {
                if (vertical == null) {
                    const int n = 32;
                    var tex = new Texture2D(n, n, TextureFormat.RGBA32, false);
                    tex.wrapMode = TextureWrapMode.Clamp;
                    tex.filterMode = FilterMode.Bilinear;
                    var px = new Color[n * n];
                    for (int y = 0; y < n; y++) {
                        float t = (float)y / (n - 1);
                        for (int x = 0; x < n; x++) px[y * n + x] = new Color(1f, 1f, 1f, t);
                    }
                    tex.SetPixels(px);
                    tex.Apply();
                    vertical = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 1f);
                }
                return vertical;
            }
        }

        static Sprite horizontal;
        /// <summary> 32x32 水平渐变（左白→右透明），用来给界面左右两侧压暗。 </summary>
        public static Sprite HorizontalFade {
            get {
                if (horizontal == null) {
                    const int n = 32;
                    var tex = new Texture2D(n, n, TextureFormat.RGBA32, false);
                    tex.wrapMode = TextureWrapMode.Clamp;
                    tex.filterMode = FilterMode.Bilinear;
                    var px = new Color[n * n];
                    for (int y = 0; y < n; y++) {
                        for (int x = 0; x < n; x++) {
                            float t = (float)x / (n - 1);
                            px[y * n + x] = new Color(1f, 1f, 1f, 1f - t);
                        }
                    }
                    tex.SetPixels(px);
                    tex.Apply();
                    horizontal = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 1f);
                }
                return horizontal;
            }
        }

        static readonly Dictionary<string, Sprite> GradCache = new Dictionary<string, Sprite>();
        /// <summary> 上下两色竖直渐变（铺满背景用）。top 在屏幕上边，bottom 在下边。 </summary>
        public static Sprite VerticalGradient(Color top, Color bottom) {
            string key = ColorUtility.ToHtmlStringRGBA(top) + ColorUtility.ToHtmlStringRGBA(bottom);
            Sprite sp;
            if (GradCache.TryGetValue(key, out sp) && sp != null) return sp;
            const int n = 64;
            var tex = new Texture2D(1, n, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;
            var px = new Color[n];
            for (int y = 0; y < n; y++) px[y] = Color.Lerp(bottom, top, (float)y / (n - 1));
            tex.SetPixels(px);
            tex.Apply();
            sp = Sprite.Create(tex, new Rect(0, 0, 1, n), new Vector2(0.5f, 0.5f), 100f);
            GradCache[key] = sp;
            return sp;
        }

        static readonly Dictionary<string, Sprite> EggCache = new Dictionary<string, Sprite>();
        /// <summary> 蛋形贴图（上窄下宽、圆润），带白色描边，给 2D 蛋仔吉祥物用。 </summary>
        public static Sprite Egg(Color body, Color outline) {
            string key = ColorUtility.ToHtmlStringRGBA(body) + ColorUtility.ToHtmlStringRGBA(outline);
            Sprite sp;
            if (EggCache.TryGetValue(key, out sp) && sp != null) return sp;
            const int n = 96;
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;
            var px = new Color[n * n];
            for (int y = 0; y < n; y++) {
                float ny = ((y + 0.5f) / n) * 2f - 1f; // -1 底 .. 1 顶
                float hw = Mathf.Sqrt(Mathf.Max(0f, 1f - ny * ny)) * (0.89f - 0.11f * ny);
                for (int x = 0; x < n; x++) {
                    float nx = ((x + 0.5f) / n) * 2f - 1f;
                    float d = hw - Mathf.Abs(nx);
                    float cover = Mathf.Clamp01(d / 0.025f + 0.5f);
                    Color c;
                    if (outline.a > 0f) {
                        float inner = Mathf.Clamp01((d - 0.085f) / 0.025f + 0.5f);
                        float bw = Mathf.Clamp01(cover - inner);
                        float a = Mathf.Max(body.a * inner, outline.a * bw);
                        if (a < 0.001f) { c = new Color(0f, 0f, 0f, 0f); }
                        else {
                            c = new Color(
                                (body.r * body.a * inner + outline.r * outline.a * bw) / a,
                                (body.g * body.a * inner + outline.g * outline.a * bw) / a,
                                (body.b * body.a * inner + outline.b * outline.a * bw) / a,
                                a);
                        }
                    } else {
                        c = new Color(body.r, body.g, body.b, body.a * cover);
                    }
                    px[y * n + x] = c;
                }
            }
            tex.SetPixels(px);
            tex.Apply();
            sp = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 100f);
            EggCache[key] = sp;
            return sp;
        }
    }
}
