using UnityEngine;

namespace SweetOnline {
    public static class Theme {
        public static readonly Color Gold = Hex("e8c477");
        public static readonly Color GoldBright = Hex("ffe49a");
        public static readonly Color Background = Hex("0a0f1b");
        public static readonly Color Panel = Hex("121a2b");
        public static readonly Color PanelRaised = Hex("18233a");
        public static readonly Color Ink = Hex("f3ebd9");
        public static readonly Color InkSecondary = Hex("c3b79e");
        public static readonly Color Teal = Hex("3fe0c8");
        public static Font Regular { get { return Resources.Load<Font>("Fonts/NotoSansSC-Regular") ?? Font.CreateDynamicFontFromOSFont("Arial", 24); } }
        public static Font Bold { get { return Resources.Load<Font>("Fonts/NotoSansSC-Bold") ?? Regular; } }
        public static Color Hex(string value) { Color c; if (!ColorUtility.TryParseHtmlString("#" + value, out c)) return Color.white; return c; }
    }
}
