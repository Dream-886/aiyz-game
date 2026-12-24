using System;
using UnityEngine;
using UnityEngine.UI;

namespace SweetOnline {
    /// <summary>
    /// 模式选择页（P1 占位）：只展示 5 个玩法与当前开放状态，不调用 queue.join、不连 WS。
    /// 躲猫猫标“开发中”，其余“敬请期待”；/config.modes 里 enabled 的模式才可点击。
    /// </summary>
    public static class ModeScreen {
        static bool registered;

        public static void Register() {
            if (registered) return;
            registered = true;
            App.Screens["Mode"] = Build;
        }

        struct ModeInfo {
            public string Id, Name, Tag, Desc;
            public ModeInfo(string id, string name, string tag, string desc) { Id = id; Name = name; Tag = tag; Desc = desc; }
        }

        public static void Build(RectTransform root) {
            float W = App.W, L = App.Left, R = App.Right;
            UI.Header(root, "选择玩法", Store.User == null ? "0" : Store.User.coins.ToString(), () => App.Instance.Show("Lobby"));

            UiKit.Label(root, "P1 阶段仅大厅与账号系统开放，P2 起开放联机玩法。", L, 68f, W - L - R, 30f, 18, Theme.InkSecondary, TextAnchor.MiddleLeft);

            ModeInfo[] modes = {
                new ModeInfo("hide", "躲猫猫", "开发中", "1 人变身道具躲藏，其他人限时寻找（8 人）"),
                new ModeInfo("gun", "枪战", "敬请期待", "队对抗战，先拿下一局胜利（8 人）"),
                new ModeInfo("parkour", "酷跑", "敬请期待", "跑酷竞速，按到达顺序排名（4 人）"),
                new ModeInfo("maze", "迷宫解密", "敬请期待", "合作走出迷宫，解开机关（4 人）"),
            };
            ConfigData cfg = Store.Config;
            float gap = 18f, cw = (W - L - R - gap * 3f) / 4f, ch = 420f, y = 120f;
            for (int i = 0; i < modes.Length; i++) {
                ModeInfo m = modes[i];
                float x = L + i * (cw + gap);
                bool enabled = false;
                if (cfg != null && cfg.modes != null) {
                    for (int k = 0; k < cfg.modes.Length; k++) if (cfg.modes[k].id == m.Id && cfg.modes[k].enabled) enabled = true;
                }
                bool building = m.Id == "hide" && !enabled;
                Color border = building ? Theme.Gold : Theme.Line;
                var card = UiKit.Panel(root, x, y, cw, ch, Theme.WithAlpha(Theme.Panel, enabled ? 0.95f : 0.82f), border, 26, building ? 2 : 1);

                UiKit.Circle(card.transform, (cw - 110f) / 2f, 34f, 110f, building ? Theme.Gold : Theme.PanelRaised, building ? Theme.GoldBright : Theme.Line, 3);
                UiKit.Label(card.transform, m.Name.Substring(0, 1), (cw - 110f) / 2f, 34f, 110f, 110f, 48, building ? Theme.Background : Theme.InkSecondary, TextAnchor.MiddleCenter, true);

                UiKit.Label(card.transform, m.Name, 0f, 168f, cw, 48f, 32, enabled ? Theme.Ink : Theme.InkSecondary, TextAnchor.MiddleCenter, true);
                var tag = UiKit.Panel(card.transform, (cw - 120f) / 2f, 224f, 120f, 36f, building ? Theme.Gold : Theme.PanelRaised, building ? Theme.GoldBright : Theme.Line, 18, 1);
                UiKit.LabelStretch(tag.transform, enabled ? "开放中" : m.Tag, 18, building ? Theme.Background : (enabled ? Theme.Teal : Theme.InkTertiary), TextAnchor.MiddleCenter, true);
                UiKit.Label(card.transform, m.Desc, 26f, 280f, cw - 52f, 80f, 18, Theme.InkSecondary, TextAnchor.UpperCenter);

                Button b = UiKit.Button(card.transform, enabled ? "进入匹配" : (building ? "即将开放" : "敬请期待"), 30f, 356f, cw - 60f, 50f, null, enabled, 20);
                if (enabled) {
                    b.onClick.AddListener(() => App.Instance.Toast("联机玩法将在下一阶段接入"));
                } else {
                    b.interactable = false;
                }
            }

            // 右下角开始匹配入口（与大厅一致的位置，P1 点击提示）
            UiKit.Button(root, "开始匹配", W - R - 300f, 720f - App.Bottom - 84f - 30f, 300f, 84f, () => App.Instance.Toast("P1 阶段暂未开放匹配，先选一个玩法吧"), true, 30);
        }
    }
}
