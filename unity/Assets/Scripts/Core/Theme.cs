using UnityEngine;

namespace SweetOnline {
    public static class Theme {
        public static readonly Color Gold = Hex("e8c477");
        public static readonly Color GoldLight = Hex("f6e3b4");
        public static readonly Color GoldBright = Hex("ffe49a");
        public static readonly Color Background = Hex("0a0f1b");
        public static readonly Color Panel = Hex("121a2b");
        public static readonly Color PanelRaised = Hex("18233a");
        public static readonly Color Ink = Hex("f3ebd9");
        public static readonly Color InkSecondary = Hex("c3b79e");
        public static readonly Color InkTertiary = Hex("8d8370");
        public static readonly Color Line = new Color(0.91f, 0.77f, 0.47f, 0.26f);
        public static readonly Color Teal = Hex("3fe0c8");
        public static readonly Color Dim = Hex("5c5448");

        public static Font Regular { get { return Resources.Load<Font>("Fonts/NotoSansSC-Regular"); } }
        public static Font Bold { get { return Resources.Load<Font>("Fonts/NotoSansSC-Bold"); } }

        public static Color Hex(string value) {
            Color c;
            if (!ColorUtility.TryParseHtmlString("#" + value, out c)) return Color.white;
            return c;
        }

        public static Color WithAlpha(Color c, float a) { c.a = a; return c; }
    }

    /// <summary> 1x1 纯色 Sprite，给 Button 等需要 Graphic 的组件用，避免每个控件生成 Texture2D。 </summary>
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
    }
}
