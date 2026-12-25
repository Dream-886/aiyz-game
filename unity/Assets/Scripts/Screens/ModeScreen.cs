using System;
using UnityEngine;
using UnityEngine.UI;

namespace SweetOnline {
    /// <summary>
    /// 模式选择页（蛋仔糖果风）：由大厅「开始游戏」→ 角色选择后进入。横排 5 张糖果色卡片，
    /// 躲猫猫默认选中并可进入对局（GameScreen），其余模式「敬请期待」。
    /// </summary>
    public static class ModeScreen {
        static bool registered;

        static readonly string[] Ids = { "hide", "gun", "parkour", "stage", "maze" };
        static readonly string[] Names = { "躲猫猫", "枪战", "酷跑", "闯关", "迷宫解密" };
        static readonly string[] Tags = { "开发中", "敬请期待", "敬请期待", "敬请期待", "敬请期待" };
        static readonly string[] Descs = {
            "变身为木桶、灌木、木箱藏进仓库，别被抓住",
            "团队对抗，先拿下一局胜利",
            "跑酷竞速，按到达顺序排名",
            "剧情闯关，逐关挑战",
            "进入迷宫，解开机关找到出口",
        };
        static readonly string[] Art = { "躲", "枪", "跑", "闯", "迷" };
        static readonly string[] Players = { "2-8 人", "2-8 人", "1-4 人", "1-4 人", "1-4 人" };
        static readonly Color[] ArtFills = { Theme.Yellow, Theme.Hex("ff9a6b"), Theme.Purple, Theme.Blue, Theme.Mint };
        static readonly Color[] ArtInks = { Theme.AmberDeep, Color.white, Color.white, Color.white, Color.white };

        public static void Register() {
            if (registered) return;
            registered = true;
            App.Screens["Mode"] = Build;
        }

        static bool IsOpen(ModeData[] modes, string id) {
            if (modes == null) return false;
            for (int i = 0; i < modes.Length; i++) if (modes[i] != null && modes[i].id == id && modes[i].enabled) return true;
            return false;
        }

        public static void Build(RectTransform root) {
            float W = App.W, H = App.H, L = App.Left, R = App.Right;
            ConfigData cfg = Store.Config;
            ModeData[] modes = cfg != null ? cfg.modes : null;

            UiKit.CandyBackground(root, Theme.SkyTop, Theme.SkyBottom);

            // ---------- 顶栏：返回 + 居中贴纸标题 + 金币 ----------
            UiKit.Button(root, "‹ 返回大厅", L, App.Top, 160f, 48f, () => App.Instance.Show("Character"), false, 20);
            float tw = 420f;
            UiKit.Sticker(root, "选择模式", (W - tw) / 2f, App.Top - 12f, tw, 68f, 46, Theme.Pink2, Color.white, 5);
            UiKit.Label(root, "SELECT MODE", (W - tw) / 2f, App.Top + 54f, tw, 22f, 14, Theme.InkSecondary, TextAnchor.MiddleCenter, true);
            UI.CoinBadge(root, W - R - 240f, App.Top + 4f, Store.User == null ? "0" : Store.User.coins.ToString());

            // ---------- 5 张糖果卡横排 ----------
            float gap = 16f, n = 5f;
            float cw = Mathf.Min(280f, (W - L - R - gap * (n - 1f)) / n);
            float ch = 418f, cx0 = (W - (cw * n + gap * (n - 1f))) / 2f, cy = 134f;

            // 底部信息条 + 开始按钮
            float startW = 300f, stGap = 18f, barW = 690f, bh = 84f;
            float totalW = barW + stGap + startW;
            float bx = (W - totalW) / 2f, by = H - 22f - bh - 18f;
            var bar = UiKit.Card(root, bx, by, barW, bh, 42);
            var infoTitle = UiKit.Label(bar.transform, "", 32f, 12f, barW - 64f, 32f, 22, Theme.Pink2, TextAnchor.MiddleLeft, true);
            var infoDesc = UiKit.Label(bar.transform, "", 32f, 44f, barW - 64f, 26f, 15, Theme.InkSecondary, TextAnchor.MiddleLeft);

            int selected = 0;
            var cards = new Image[Ids.Length];
            var openFlags = new bool[Ids.Length];
            var buildingFlags = new bool[Ids.Length];
            for (int i = 0; i < Ids.Length; i++) {
                openFlags[i] = IsOpen(modes, Ids[i]);
                buildingFlags[i] = Ids[i] == "hide" && !openFlags[i];
            }

            Action refresh = null;
            refresh = () => {
                for (int i = 0; i < cards.Length; i++) {
                    if (cards[i] == null) continue;
                    bool sel = i == selected;
                    Color border = sel ? Theme.Pink2 : Color.white;
                    cards[i].sprite = UiKit.Rounded(64, 28, Color.white, border, sel ? 6 : 3);
                    cards[i].type = UnityEngine.UI.Image.Type.Sliced;
                }
                bool open = openFlags[selected];
                bool building = buildingFlags[selected];
                infoTitle.text = "当前模式 · " + Names[selected];
                infoDesc.text = (open ? "可玩" : (building ? "开发中" : "敬请期待")) + " · " + Descs[selected];
            };

            for (int i = 0; i < Ids.Length; i++) {
                string id = Ids[i];
                bool open = openFlags[i];
                bool building = buildingFlags[i];
                bool hot = open || building;
                int idx = i;

                float x = cx0 + i * (cw + gap);
                Image card = UiKit.Card(root, x, cy, cw, ch, 28);
                cards[i] = card;

                // 整卡可点：透明命中层放最上层
                var hit = UiKit.ImageStretch(card.transform, "Hit", new Color(0f, 0f, 0f, 0f));
                hit.raycastTarget = true;
                var btn = card.gameObject.AddComponent<Button>();
                btn.targetGraphic = hit;
                btn.transition = Selectable.Transition.None;
                btn.navigation = new Navigation { mode = Navigation.Mode.None };
                btn.onClick.AddListener(() => {
                    selected = idx;
                    refresh();
                    if (idx != 0) App.Instance.Toast(Names[idx] + " · 敬请期待");
                });
                hit.transform.SetAsLastSibling();

                // 右上角状态标签
                string tagText = open ? "可玩" : Tags[i];
                Color tagFill = (open || building) ? Theme.Pink2 : Theme.Cream;
                Color tagInk = (open || building) ? Color.white : Theme.InkTertiary;
                var tagPill = UiKit.Panel(card.transform, cw - 102f, 14f, 88f, 28f, tagFill, Color.white, 14, 2);
                UiKit.LabelStretch(tagPill.transform, tagText, 14, tagInk, TextAnchor.MiddleCenter, true);

                // 彩色大字符图标
                float artD = 136f;
                UiKit.Panel(card.transform, (cw - artD) / 2f, 30f, artD, artD, ArtFills[i], Color.white, 36, 4);
                UiKit.Label(card.transform, Art[i], (cw - artD) / 2f, 30f, artD, artD, 64, ArtInks[i], TextAnchor.MiddleCenter, true);

                // 名称 + 描述 + 人数 + 底部提示
                UiKit.Label(card.transform, Names[i], 16f, 186f, cw - 32f, 40f, 26, hot ? Theme.Ink : Theme.InkSecondary, TextAnchor.MiddleCenter, true);
                UiKit.Label(card.transform, Descs[i], 18f, 232f, cw - 36f, 52f, 14, Theme.InkSecondary, TextAnchor.UpperCenter);
                UiKit.Label(card.transform, Players[i] + " · " + (open ? "3D 实时" : (building ? "即将上线" : "未开放")), 16f, 300f, cw - 32f, 24f, 14,
                    hot ? Theme.Pink2 : Theme.InkTertiary, TextAnchor.MiddleCenter, true);
                UiKit.Label(card.transform, hot ? "点击选择" : "敬请期待", 16f, 352f, cw - 32f, 24f, 14,
                    hot ? Theme.Ink : Theme.InkTertiary, TextAnchor.MiddleCenter, true);
            }
            refresh();

            Button start = UiKit.CandyButton(root, "开始游戏", bx + barW + stGap, by, startW, bh, () => {
                if (selected == 0) App.Instance.Show("Game");
                else App.Instance.Toast(Names[selected] + " · 敬请期待");
            }, Theme.Yellow, Theme.YellowShade, Theme.AmberDeep, 32);
        }
    }
}
