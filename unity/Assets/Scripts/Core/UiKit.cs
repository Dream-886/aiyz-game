using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace SweetOnline {
    /// <summary> 代码生成 UI 的小工具集：所有坐标以 1566x720 横屏参考分辨率布局。蛋仔派对糖果风。 </summary>
    public static class UiKit {
        const int RefW = 1566, RefH = 720;

        public static Canvas Canvas(string name = "SweetCanvas") {
            var go = new GameObject(name);
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 0;
            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(RefW, RefH);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 1f;
            go.AddComponent<GraphicRaycaster>();
            EnsureEventSystem();
            return canvas;
        }

        public static void EnsureEventSystem() {
            if (UnityEngine.Object.FindObjectOfType<EventSystem>() != null) return;
            var go = new GameObject("EventSystem");
            go.AddComponent<EventSystem>();
            go.AddComponent<StandaloneInputModule>();
            UnityEngine.Object.DontDestroyOnLoad(go);
        }

        /// <summary> 全屏根节点（子节点用 左上角为原点 的锚点布局）。 </summary>
        public static RectTransform Root(Transform parent, string name, Color color) {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            if (color.a > 0f) {
                var image = go.AddComponent<Image>();
                image.color = color;
                image.raycastTarget = false;
            }
            return rt;
        }

        /// <summary> 建一个节点，返回 RectTransform。pivot 默认左上角。 </summary>
        public static RectTransform Node(Transform parent, string name, float x, float y, float w, float h, Vector2? pivot = null) {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            Place(rt, x, y, w, h, pivot);
            return rt;
        }

        public static void Place(RectTransform rt, float x, float y, float w, float h, Vector2? pivot = null) {
            var p = pivot ?? new Vector2(0f, 1f);
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = p;
            rt.anchoredPosition = new Vector2(x, -y);
            rt.sizeDelta = new Vector2(w, h);
        }

        /// <summary> 铺满父节点（可带四边内缩）。 </summary>
        public static RectTransform Stretch(Transform parent, string name, float inset = 0f) {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(inset, inset);
            rt.offsetMax = new Vector2(-inset, -inset);
            return rt;
        }

        // ---------- 基础图形 ----------

        /// <summary> 纯色图块。注意 Image.color 会与 sprite 的 alpha 相乘，sprite 里的颜色透明时这里再怎么设也不显示。 </summary>
        public static Image Image(Transform parent, string name, float x, float y, float w, float h, Color color) {
            var rt = Node(parent, name, x, y, w, h);
            var image = rt.gameObject.AddComponent<Image>();
            image.sprite = Tex.White;
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        public static Image ImageStretch(Transform parent, string name, Color color, float inset = 0f) {
            var rt = Stretch(parent, name, inset);
            var image = rt.gameObject.AddComponent<Image>();
            image.sprite = Tex.White;
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        /// <summary> 生成九宫格圆角/描边矩形 Sprite（缓存 key 含尺寸与圆角）。 </summary>
        public static Sprite Rounded(int size, int corner, Color fill, Color border, int borderWidth) {
            string key = size + "|" + corner + "|" + ColorUtility.ToHtmlStringRGBA(fill) + "|" + ColorUtility.ToHtmlStringRGBA(border) + "|" + borderWidth;
            Sprite sp;
            if (SpriteCache.TryGetValue(key, out sp) && sp != null) return sp;

            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;
            var px = new Color[size * size];
            float half = size * 0.5f;
            float r = Mathf.Min(corner, half);
            for (int y = 0; y < size; y++) {
                for (int x = 0; x < size; x++) {
                    float dx = Mathf.Max(0f, Mathf.Abs(x + 0.5f - half) - (half - r));
                    float dy = Mathf.Max(0f, Mathf.Abs(y + 0.5f - half) - (half - r));
                    float d = Mathf.Sqrt(dx * dx + dy * dy);          // 到圆角中心的距离
                    float cover = Mathf.Clamp01(r - d + 0.5f);        // 1=内部，0=外部，边缘抗锯齿
                    Color c = Color.clear;
                    if (borderWidth > 0 && border.a > 0f) {
                        float inner = Mathf.Clamp01(r - borderWidth - d + 0.5f);
                        float bw = Mathf.Clamp01(cover - inner);
                        c = Color.Lerp(new Color(fill.r, fill.g, fill.b, fill.a * inner), border, bw);
                        c.a = Mathf.Max(fill.a * inner, border.a * bw);
                        c = new Color(
                            (fill.r * fill.a * inner + border.r * border.a * bw) / Mathf.Max(0.0001f, c.a),
                            (fill.g * fill.a * inner + border.g * border.a * bw) / Mathf.Max(0.0001f, c.a),
                            (fill.b * fill.a * inner + border.b * border.a * bw) / Mathf.Max(0.0001f, c.a),
                            c.a);
                    } else {
                        c = new Color(fill.r, fill.g, fill.b, fill.a * cover);
                    }
                    px[y * size + x] = c;
                }
            }
            tex.SetPixels(px);
            tex.Apply();
            float b = Mathf.Max(borderWidth + 1, corner * 0.5f + 1);
            sp = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(b, b, b, b));
            sp.name = key;
            SpriteCache[key] = sp;
            return sp;
        }
        static readonly Dictionary<string, Sprite> SpriteCache = new Dictionary<string, Sprite>();

        /// <summary> 圆角面板（可带描边）。 </summary>
        public static Image Panel(Transform parent, float x, float y, float w, float h, Color fill, Color border, int radius = 18, int borderWidth = 2) {
            var image = Image(parent, "Panel", x, y, w, h, Color.white);
            image.sprite = Rounded(Mathf.Max(2 * (radius + 4), 16), radius, fill, border, borderWidth);
            image.type = UnityEngine.UI.Image.Type.Sliced;
            return image;
        }

        /// <summary> 贴边的圆角面板：left/top/right/bottom 为四边内缩。 </summary>
        public static Image PanelStretch(Transform parent, float left, float top, float right, float bottom, Color fill, Color border, int radius = 18, int borderWidth = 0) {
            var go = new GameObject("Panel", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(left, bottom);
            rt.offsetMax = new Vector2(-right, -top);
            var image = go.AddComponent<Image>();
            image.sprite = Rounded(Mathf.Max(2 * (radius + 4), 16), radius, fill, border, borderWidth);
            image.type = UnityEngine.UI.Image.Type.Sliced;
            image.color = Color.white;
            return image;
        }

        public static Image Circle(Transform parent, float x, float y, float d, Color fill, Color border, int borderWidth) {
            var image = Image(parent, "Circle", x, y, d, d, Color.white);
            image.sprite = Rounded(Mathf.Max(16, Mathf.CeilToInt(d)), Mathf.CeilToInt(d * 0.5f), fill, border, borderWidth);
            return image;
        }

        public static Image CircleStretch(Transform parent, Transform atParent, Color fill, float inset = 0f) {
            var image = ImageStretch(atParent, "Circle", Color.white, inset);
            image.sprite = Rounded(64, 32, fill, Color.clear, 0);
            return image;
        }

        public static Image ImageFill(Transform parent, Sprite sprite, Color color) {
            var go = new GameObject("Image", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
            var image = go.AddComponent<Image>();
            image.sprite = sprite;
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        // ---------- 蛋仔糖果风组件 ----------

        /// <summary> 全屏糖果渐变背景 + 云朵/彩点装饰。top 为屏幕上边颜色。 </summary>
        public static void CandyBackground(RectTransform root, Color top, Color bottom) {
            var bg = ImageFill(root, Tex.VerticalGradient(top, bottom), Color.white);
            bg.gameObject.name = "CandyBg";
            // 柔和云朵
            Circle(root, -120f, 430f, 340f, Theme.WithAlpha(Color.white, 0.55f), Color.clear, 0);
            Circle(root, 60f, 500f, 250f, Theme.WithAlpha(Color.white, 0.5f), Color.clear, 0);
            Circle(root, 1180f, -110f, 420f, Theme.WithAlpha(Color.white, 0.45f), Color.clear, 0);
            Circle(root, 1000f, -40f, 240f, Theme.WithAlpha(Color.white, 0.4f), Color.clear, 0);
            // 彩色糖点
            Circle(root, 150f, 96f, 22f, Theme.WithAlpha(Theme.Pink, 0.35f), Color.clear, 0);
            Circle(root, 460f, 44f, 14f, Theme.WithAlpha(Theme.Yellow, 0.75f), Color.clear, 0);
            Circle(root, 900f, 70f, 18f, Theme.WithAlpha(Theme.Blue, 0.4f), Color.clear, 0);
            Circle(root, 1380f, 150f, 26f, Theme.WithAlpha(Theme.Mint, 0.45f), Color.clear, 0);
            Circle(root, 1460f, 560f, 16f, Theme.WithAlpha(Theme.Purple, 0.35f), Color.clear, 0);
            Circle(root, 700f, 660f, 20f, Theme.WithAlpha(Theme.Pink, 0.25f), Color.clear, 0);
        }

        /// <summary> 白色圆角卡片 + 柔和底部投影（不设 raycastTarget，卡片内可放按钮）。 </summary>
        public static Image Card(Transform parent, float x, float y, float w, float h, int radius = 30) {
            var shadow = Panel(parent, x, y + 6f, w, h, Theme.CardShadow, Color.clear, radius, 0);
            shadow.name = "CardShadow";
            shadow.raycastTarget = false;
            var card = Panel(parent, x, y, w, h, Color.white, Color.white, radius, 3);
            card.name = "Card";
            return card;
        }

        /// <summary> 贴纸式标题：粗体 + 白色厚描边 + 轻投影，像印在画面上的贴纸字。 </summary>
        public static Text Sticker(Transform parent, string text, float x, float y, float w, float h, int size, Color fill, Color outline, int outlineWidth = 4, TextAnchor align = TextAnchor.MiddleCenter) {
            var label = Label(parent, text, x, y, w, h, size, fill, align, true);
            var o = label.gameObject.AddComponent<Outline>();
            o.effectColor = outline;
            o.effectDistance = new Vector2(outlineWidth, -outlineWidth);
            o.useGraphicAlpha = true;
            var sh = label.gameObject.AddComponent<Shadow>();
            sh.effectColor = new Color(0.35f, 0.2f, 0.3f, 0.22f);
            sh.effectDistance = new Vector2(0f, -outlineWidth - 2f);
            label.raycastTarget = false;
            return label;
        }

        /// <summary> 小胶囊（白色半透明底 + 文字）。 </summary>
        public static Image Pill(Transform parent, float x, float y, float w, float h, string text, Color fill, Color ink, int fontSize = 16) {
            var p = Panel(parent, x, y, w, h, fill, Color.white, Mathf.RoundToInt(h * 0.5f), 2);
            LabelStretch(p.transform, text, fontSize, ink, TextAnchor.MiddleCenter, true);
            return p;
        }

        /// <summary> 糖果大按钮：圆角胶囊 + 白描边 + 底部厚阴影。返回的 Button 在正面（targetGraphic 为正面图）。 </summary>
        public static Button CandyButton(Transform parent, string text, float x, float y, float w, float h, Action click, Color fill, Color shade, Color ink, int fontSize, Color? border = null) {
            var holder = Node(parent, "Button_" + text, x, y, w, h);
            int radius = Mathf.Min(44, Mathf.RoundToInt(h * 0.5f));
            var baseShadow = Panel(holder, 0f, 6f, w, h, shade, shade, radius, 0);
            baseShadow.raycastTarget = false;
            var face = Panel(holder, 0f, 0f, w, h, fill, border ?? Color.white, radius, 3);
            face.raycastTarget = true;
            face.gameObject.name = "ButtonFace_" + text;
            var button = face.gameObject.AddComponent<Button>();
            button.targetGraphic = face;
            var colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(0.95f, 0.95f, 0.95f, 1f);
            colors.pressedColor = new Color(0.78f, 0.78f, 0.78f, 1f);
            colors.disabledColor = new Color(0.72f, 0.72f, 0.72f, 0.65f);
            colors.fadeDuration = 0.06f;
            button.colors = colors;
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            if (click != null) button.onClick.AddListener(() => click());
            var label = LabelStretch(face.transform, text, fontSize, ink, TextAnchor.MiddleCenter, true);
            var sh = label.gameObject.AddComponent<Shadow>();
            sh.effectColor = new Color(1f, 1f, 1f, 0.35f);
            sh.effectDistance = new Vector2(0f, -2f);
            label.raycastTarget = false;
            return button;
        }

        /// <summary> 2D 蛋仔吉祥物：蛋形身体 + 眼睛/腮红/嘴 + 可选蝴蝶结。 </summary>
        public static RectTransform EggMascot(Transform parent, float x, float y, float w, float h, Color body, bool bow = true) {
            var egg = Node(parent, "EggMascot", x, y, w, h);
            var bodyImg = Image(egg, "EggBody", 0f, 0f, w, h, Color.white);
            bodyImg.sprite = Tex.Egg(body, Color.white);
            bodyImg.type = UnityEngine.UI.Image.Type.Simple;
            // 眼睛
            float eyeW = w * 0.15f, eyeH = h * 0.19f;
            float eyeY = h * 0.34f;
            float eyeLX = w * 0.27f, eyeRX = w * 0.58f;
            var eL = Image(egg, "EyeL", eyeLX, eyeY, eyeW, eyeH, Color.white);
            eL.sprite = Rounded(32, 16, Color.white, Color.clear, 0);
            var eR = Image(egg, "EyeR", eyeRX, eyeY, eyeW, eyeH, Color.white);
            eR.sprite = Rounded(32, 16, Color.white, Color.clear, 0);
            var pL = Image(egg, "PupilL", eyeLX + eyeW * 0.34f, eyeY + eyeH * 0.36f, eyeW * 0.5f, eyeH * 0.52f, Theme.Ink);
            pL.sprite = Rounded(16, 8, Theme.Ink, Color.clear, 0);
            var pR = Image(egg, "PupilR", eyeRX + eyeW * 0.34f, eyeY + eyeH * 0.36f, eyeW * 0.5f, eyeH * 0.52f, Theme.Ink);
            pR.sprite = Rounded(16, 8, Theme.Ink, Color.clear, 0);
            var hL = Circle(egg, eyeLX + eyeW * 0.4f, eyeY + eyeH * 0.42f, eyeW * 0.2f, Color.white, Color.clear, 0);
            hL.raycastTarget = false;
            var hR = Circle(egg, eyeRX + eyeW * 0.4f, eyeY + eyeH * 0.42f, eyeW * 0.2f, Color.white, Color.clear, 0);
            hR.raycastTarget = false;
            // 腮红
            Circle(egg, w * 0.12f, h * 0.53f, w * 0.17f, new Color(1f, 0.45f, 0.58f, 0.55f), Color.clear, 0);
            Circle(egg, w * 0.72f, h * 0.53f, w * 0.17f, new Color(1f, 0.45f, 0.58f, 0.55f), Color.clear, 0);
            // 嘴
            var mouth = Image(egg, "Mouth", w * 0.44f, h * 0.53f, w * 0.12f, h * 0.05f, Theme.Hex("e0566e"));
            mouth.sprite = Rounded(16, 8, Theme.Hex("e0566e"), Color.clear, 0);
            if (bow) {
                float bw = w * 0.24f;
                float by = h * 0.04f;
                float bx = w * 0.60f;
                Circle(egg, bx, by, bw, Theme.Pink2, Color.white, 2);
                Circle(egg, bx + bw * 0.62f, by, bw, Theme.Pink2, Color.white, 2);
                Circle(egg, bx + bw * 0.36f, by + bw * 0.18f, bw * 0.56f, Theme.Pink, Color.white, 2);
            }
            return egg;
        }

        // ---------- 文本 ----------

        public static Text Label(Transform parent, string text, float x, float y, float w, float h, int size, Color color, TextAnchor align = TextAnchor.MiddleLeft, bool bold = false) {
            var rt = Node(parent, "Label", x, y, w, h);
            var label = rt.gameObject.AddComponent<Text>();
            label.text = text;
            label.font = bold ? Theme.Bold : Theme.Regular;
            label.fontSize = size;
            label.color = color;
            label.alignment = align;
            label.horizontalOverflow = HorizontalWrapMode.Wrap;
            label.verticalOverflow = VerticalWrapMode.Truncate;
            label.supportRichText = true;
            label.raycastTarget = false;
            return label;
        }

        public static Text LabelStretch(Transform parent, string text, int size, Color color, TextAnchor align = TextAnchor.MiddleCenter, bool bold = false, float inset = 0f) {
            var rt = Stretch(parent, "Label", inset);
            var label = rt.gameObject.AddComponent<Text>();
            label.text = text;
            label.font = bold ? Theme.Bold : Theme.Regular;
            label.fontSize = size;
            label.color = color;
            label.alignment = align;
            label.horizontalOverflow = HorizontalWrapMode.Wrap;
            label.verticalOverflow = VerticalWrapMode.Truncate;
            label.supportRichText = true;
            label.raycastTarget = false;
            return label;
        }

        // ---------- 交互控件 ----------

        public static Button Button(Transform parent, string text, float x, float y, float w, float h, Action click, bool primary = true, int fontSize = 24) {
            if (primary) return CandyButton(parent, text, x, y, w, h, click, Theme.Yellow, Theme.YellowShade, Theme.AmberDeep, fontSize);
            return CandyButton(parent, text, x, y, w, h, click, Color.white, Theme.Hex("c9d9ec"), Theme.Pink2, fontSize, Color.white);
        }

        public static Button TextButton(Transform parent, string text, float x, float y, float w, float h, Action click, int fontSize = 18, Color? color = null) {
            var go = Node(parent, "TextButton_" + text, x, y, w, h);
            var image = go.gameObject.AddComponent<Image>();
            image.color = new Color(0f, 0f, 0f, 0f);
            image.raycastTarget = true;
            var button = go.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            var colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(0.9f, 0.9f, 0.9f, 1f);
            colors.pressedColor = new Color(0.7f, 0.7f, 0.7f, 1f);
            colors.fadeDuration = 0.06f;
            button.colors = colors;
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            if (click != null) button.onClick.AddListener(() => click());
            LabelStretch(go, text, fontSize, color ?? Theme.Pink2, TextAnchor.MiddleCenter, true);
            return button;
        }

        public static InputField Input(Transform parent, string placeholder, float x, float y, float w, float h, bool password = false, int maxLength = 32, int fontSize = 22) {
            var image = Panel(parent, x, y, w, h, Theme.Cream, Theme.Line, 20, 2);
            image.raycastTarget = true;
            image.gameObject.name = "Input_" + placeholder;
            var field = image.gameObject.AddComponent<InputField>();
            field.targetGraphic = image;
            field.transition = Selectable.Transition.ColorTint;
            var colors = field.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = Color.white;
            colors.selectedColor = Color.white;
            colors.pressedColor = Color.white;
            colors.fadeDuration = 0.06f;
            field.colors = colors;

            var textRt = Node(image.transform, "Text", 0f, 0f, 0f, 0f);
            textRt.anchorMin = new Vector2(0f, 0f); textRt.anchorMax = new Vector2(1f, 1f);
            textRt.offsetMin = new Vector2(20f, 0f); textRt.offsetMax = new Vector2(-20f, 0f);
            textRt.pivot = new Vector2(0.5f, 0.5f);
            var text = textRt.gameObject.AddComponent<Text>();
            text.font = Theme.Regular;
            text.fontSize = fontSize;
            text.color = Theme.Ink;
            text.alignment = TextAnchor.MiddleLeft;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Truncate;
            text.supportRichText = false;
            text.raycastTarget = false;

            var hintRt = Node(image.transform, "Placeholder", 0f, 0f, 0f, 0f);
            hintRt.anchorMin = new Vector2(0f, 0f); hintRt.anchorMax = new Vector2(1f, 1f);
            hintRt.offsetMin = new Vector2(20f, 0f); hintRt.offsetMax = new Vector2(-20f, 0f);
            hintRt.pivot = new Vector2(0.5f, 0.5f);
            var hint = hintRt.gameObject.AddComponent<Text>();
            hint.font = Theme.Regular;
            hint.fontSize = fontSize;
            hint.color = Theme.InkTertiary;
            hint.alignment = TextAnchor.MiddleLeft;
            hint.text = placeholder;
            hint.horizontalOverflow = HorizontalWrapMode.Overflow;
            hint.verticalOverflow = VerticalWrapMode.Truncate;
            hint.supportRichText = false;
            hint.raycastTarget = false;

            field.textComponent = text;
            field.placeholder = hint;
            field.contentType = password ? InputField.ContentType.Password : InputField.ContentType.Standard;
            field.characterLimit = maxLength;
            field.customCaretColor = true;
            field.caretColor = Theme.Pink2;
            field.selectionColor = Theme.WithAlpha(Theme.Pink, 0.3f);
            field.text = "";
            return field;
        }

        public static string InputText(InputField field) { return field == null || field.text == null ? "" : field.text; }

        /// <summary> 头像圆底 + 昵称首字（服务端无头像图片，按约定用首字+糖果色绘制）。 </summary>
        public static Image Avatar(Transform parent, float x, float y, float d, UserData user, Color border, int borderWidth = 2) {
            var colors = new[] { Theme.Pink, Theme.Yellow, Theme.Blue, Theme.Mint, Theme.Purple, Theme.Orange, Theme.Pink2, Theme.Hex("6bc0ff"), Theme.Hex("ffb84d") };
            int idx = 0;
            if (user != null && !string.IsNullOrEmpty(user.avatar)) {
                int.TryParse(user.avatar.Replace("avatar_", ""), out idx);
                idx = Mathf.Abs(idx - 1) % colors.Length;
            }
            Color fill = colors[idx];
            var circle = Circle(parent, x, y, d, fill, border, borderWidth);
            string nick = user == null ? "?" : (string.IsNullOrEmpty(user.nickname) ? user.username : user.nickname);
            string ch = string.IsNullOrEmpty(nick) ? "?" : nick.Substring(0, 1).ToUpper();
            var label = LabelStretch(circle.transform, ch, Mathf.RoundToInt(d * 0.46f), Color.white, TextAnchor.MiddleCenter, true);
            var sh = label.gameObject.AddComponent<Shadow>();
            sh.effectColor = new Color(0.3f, 0.1f, 0.2f, 0.25f);
            sh.effectDistance = new Vector2(0f, -2f);
            return circle;
        }

        /// <summary> 在面板内画标题条：自定义标题 + 关闭按钮。返回关闭按钮。 </summary>
        public static Button Sheet(Transform parent, string title, string subtitle, float x, float y, float w, float h, Action onClose) {
            var panel = Card(parent, x, y, w, h, 26);
            Label(panel.transform, title, 40f, 26f, w - 240f, 48f, 32, Theme.Pink2, TextAnchor.MiddleLeft, true);
            if (!string.IsNullOrEmpty(subtitle)) {
                Label(panel.transform, subtitle, 40f, 72f, w - 240f, 28f, 18, Theme.InkSecondary);
            }
            var close = Button(panel.transform, "返回", w - 150f, 26f, 110f, 44f, onClose, false, 18);
            return close;
        }
    }
}
