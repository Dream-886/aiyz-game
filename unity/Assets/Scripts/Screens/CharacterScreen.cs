using UnityEngine;
using UnityEngine.UI;

namespace SweetOnline {
    /// <summary>
    /// 角色选择页（蛋仔糖果风）：左侧白色圆角卡选蛋仔配色，右侧透出 3D 舞台上的蛋仔（WorldStage 程序化模型）。
    /// 流程：大厅「开始游戏」→ 角色选择 →「开始匹配」→ 模式选择。
    /// </summary>
    public static class CharacterScreen {
        static bool registered;
        static WorldStage stage;
        static readonly Color[] Swatches = { new Color(1f, .55f, .68f), new Color(1f, .78f, .28f), new Color(.42f, .75f, 1f), new Color(.55f, .9f, .7f) };
        static readonly string[] Names = { "蜜桃粉", "奶油黄", "天空蓝", "薄荷绿" };

        public static void Register() {
            if (registered) return;
            registered = true;
            App.Screens["Character"] = Build;
        }

        static void ResetCamera() {
            var cam = Camera.main;
            if (cam == null) return;
            cam.transform.position = new Vector3(0f, 1.2f, -10f);
            cam.transform.rotation = Quaternion.identity;
            cam.fieldOfView = 40f;
        }

        static void Build(RectTransform root) {
            float w = App.W, h = App.H, left = App.Left, right = App.Right;

            // 3D 舞台（根节点透明，透出相机画面）
            ResetCamera();
            stage = WorldStage.Ensure();
            stage.gameObject.SetActive(true);
            stage.transform.position = new Vector3(1.8f, 1.32f, -3.1f);
            stage.transform.rotation = Quaternion.identity;
            stage.transform.localScale = Vector3.one * 1.12f;
            int current = Mathf.Clamp(PlayerPrefs.GetInt("sweet_egg_color", 0), 0, Swatches.Length - 1);
            stage.SelectColor(current);

            // 角落柔光装饰（不遮挡 3D 蛋仔）
            UiKit.Circle(root, -110f, 480f, 300f, Theme.WithAlpha(Color.white, 0.5f), Color.clear, 0);
            UiKit.Circle(root, w - 260f, -120f, 380f, Theme.WithAlpha(Color.white, 0.35f), Color.clear, 0);
            UiKit.Circle(root, w - 160f, 80f, 22f, Theme.WithAlpha(Theme.Yellow, 0.7f), Color.clear, 0);
            UiKit.Circle(root, 520f, 70f, 16f, Theme.WithAlpha(Theme.Pink, 0.5f), Color.clear, 0);

            // 顶栏返回 + 贴纸标题
            UiKit.Button(root, "‹ 返回大厅", left, App.Top, 160f, 48f, () => App.Instance.Show("Lobby"), false, 20);
            UiKit.Sticker(root, "选择你的蛋仔", left - 4f, 84f, 620f, 70f, 48, Theme.Pink2, Color.white, 5, TextAnchor.MiddleLeft);
            UiKit.Label(root, "换个颜色和装扮，再去开始匹配", left + 4f, 158f, 500f, 30f, 20, Theme.Ink, TextAnchor.MiddleLeft, true);

            // 左侧白色圆角卡：蛋仔颜色
            float cw = 430f, ch = 420f, cx = left, cy = 204f;
            var card = UiKit.Card(root, cx, cy, cw, ch, 30);
            UiKit.Label(card.transform, "蛋仔颜色", 28f, 22f, 240f, 34f, 24, Theme.Pink2, TextAnchor.MiddleLeft, true);
            UiKit.Label(card.transform, "点一下就能换上", cw - 190f, 26f, 160f, 28f, 15, Theme.InkSecondary, TextAnchor.MiddleRight);

            var rows = new Image[Swatches.Length];
            var checkMarks = new Text[Swatches.Length];
            var selected = new int[] { current };
            Text tipText = null;

            System.Action refresh = null;
            refresh = () => {
                for (int i = 0; i < rows.Length; i++) {
                    if (rows[i] == null) continue;
                    bool sel = i == selected[0];
                    rows[i].sprite = UiKit.Rounded(64, 22, sel ? Theme.WithAlpha(Theme.Pink, 0.16f) : Theme.Cream, sel ? Theme.Pink2 : Theme.Line, sel ? 4 : 2);
                    rows[i].type = UnityEngine.UI.Image.Type.Sliced;
                    if (checkMarks[i] != null) checkMarks[i].text = sel ? "已选" : "";
                }
                if (tipText != null) tipText.text = "3D 角色预览 · " + Names[selected[0]];
            };

            for (int i = 0; i < Swatches.Length; i++) {
                int idx = i;
                float y = 76f + i * 80f;
                var row = UiKit.Panel(card.transform, 20f, y, cw - 40f, 68f, Theme.Cream, Theme.Line, 22, 2);
                row.raycastTarget = true;
                rows[i] = row;
                UiKit.Circle(row.transform, 16f, 10f, 48f, Swatches[i], Color.white, 3);
                UiKit.Label(row.transform, Names[i], 80f, 0f, 150f, 68f, 23, Theme.Ink, TextAnchor.MiddleLeft, true);
                checkMarks[i] = UiKit.Label(row.transform, "", cw - 190f, 0f, 100f, 68f, 18, Theme.Pink2, TextAnchor.MiddleRight, true);
                var bt = row.gameObject.AddComponent<Button>();
                bt.targetGraphic = row;
                var colors = bt.colors;
                colors.normalColor = Color.white;
                colors.highlightedColor = new Color(0.95f, 0.95f, 0.95f, 1f);
                colors.pressedColor = new Color(0.82f, 0.82f, 0.82f, 1f);
                colors.fadeDuration = 0.06f;
                bt.colors = colors;
                bt.navigation = new Navigation { mode = Navigation.Mode.None };
                bt.onClick.AddListener(() => {
                    selected[0] = idx;
                    refresh();
                    if (stage != null) stage.SelectColor(idx);
                    PlayerPrefs.SetInt("sweet_egg_color", idx);
                    PlayerPrefs.Save();
                });
            }
            refresh();

            // 右下：开始匹配
            float bw = 340f, bh = 88f;
            float bx = w - right - bw, by = h - 116f;
            UiKit.Label(root, "选好蛋仔后进入模式选择", bx, by - 38f, bw, 30f, 17, Theme.Ink, TextAnchor.MiddleCenter, true);
            UiKit.CandyButton(root, "开始匹配", bx, by, bw, bh, () => App.Instance.Show("Mode"), Theme.Yellow, Theme.YellowShade, Theme.AmberDeep, 36);

            // 右上角小标签（原来放在右下会压住「开始匹配」按钮）
            var tip = UiKit.Panel(root, w - right - 280f, App.Top + 2f, 280f, 42f, Theme.WithAlpha(Color.white, 0.92f), Color.white, 21, 2);
            tipText = UiKit.LabelStretch(tip.transform, "3D 角色预览 · " + Names[current], 16, Theme.InkSecondary, TextAnchor.MiddleCenter, true);
        }
    }
}
