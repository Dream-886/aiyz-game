using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace SweetOnline {
    /// <summary>
    /// 大厅：顶部品牌/资源条；左侧玩家卡；右侧入口栏（我的/签到/商城/活动/退出）；
    /// 中部公告 + 模式卡片；右下「开始匹配」。进大厅后后台刷新 /me 与 /config。
    /// </summary>
    public static class LobbyScreen {
        static bool registered;

        public static void Register() {
            if (registered) return;
            registered = true;
            App.Screens["Lobby"] = Build;
        }

        static void Build(RectTransform root) {
            float W = App.W, H = App.H, L = App.Left, R = App.Right;
            UserData user = Store.User;
            ConfigData cfg = Store.Config;

            // ---------- 顶栏 ----------
            UiKit.Label(root, "甜蜜联机", L, App.Top - 4f, 260f, 52f, 34, Theme.GoldBright, TextAnchor.MiddleLeft, true);
            var tag = UiKit.Panel(root, L + 186f, App.Top + 22f, 110f, 32f, Theme.WithAlpha(Theme.PanelRaised, 0.9f), Theme.Line, 16, 1);
            UiKit.LabelStretch(tag.transform, "SweetLink", 16, Theme.InkSecondary, TextAnchor.MiddleCenter);

            float coins = user == null ? 0 : user.coins;
            float rx = W - R;
            UI.CoinBadge(root, rx - 240f, App.Top, coins.ToString()); // 大厅顶栏：页面重绘时更新
            var lv = UiKit.Panel(root, rx - 240f - 130f - 12f, App.Top, 130f, 46f, Theme.WithAlpha(Theme.PanelRaised, 0.9f), Theme.Line, 23, 1);
            UiKit.LabelStretch(lv.transform, "Lv." + (user == null ? 1 : user.level), 22, Theme.Ink, TextAnchor.MiddleCenter, true);

            // ---------- 左侧玩家卡 ----------
            float cardW = 380f, cardH = 470f, cardY = 132f;
            var card = UiKit.Panel(root, L, cardY, cardW, cardH, Theme.WithAlpha(Theme.Panel, 0.95f), Theme.Line, 26, 2);
            UiKit.Avatar(card.transform, (cardW - 120f) / 2f, 34f, 120f, user, Theme.Gold, 3);
            UiKit.Label(root, Store.DisplayName, L, cardY + 170f, cardW, 50f, 34, Theme.Ink, TextAnchor.MiddleCenter, true);
            UiKit.Label(root, "@" + (user == null ? "" : user.username), L, cardY + 220f, cardW, 30f, 18, Theme.InkSecondary, TextAnchor.MiddleCenter);

            // 统计：场次 / 胜场
            float sy = cardY + 272f;
            Stat(root, L + 30f, sy, 155f, 96f, "场次", user == null ? 0 : user.matches);
            Stat(root, L + cardW - 185f, sy, 155f, 96f, "胜场", user == null ? 0 : user.wins);

            // 经验条
            float ey = cardY + 392f;
            int level = user == null ? 1 : Mathf.Max(1, user.level);
            int exp = user == null ? 0 : user.exp;
            int next = level * 100;
            UiKit.Label(root, "经验  " + exp + " / " + next, L + 30f, ey, cardW - 60f, 26f, 16, Theme.InkSecondary, TextAnchor.MiddleLeft);
            var track = UiKit.Panel(root, L + 30f, ey + 30f, cardW - 60f, 12f, Theme.PanelRaised, Theme.Line, 6, 1);
            float ratio = next > 0 ? Mathf.Clamp01((float)exp / next) : 0f;
            if (ratio > 0.02f) UiKit.Image(track.transform, "Fill", 2f, 2f, (cardW - 64f) * ratio, 8f, Theme.Gold);

            // ---------- 右侧功能 rail ----------
            float sideW = 96f, sideX = W - R - sideW;
            float sideY = 146f;
            SideButton(root, sideX, sideY, sideW, "我的", "资料", () => App.Instance.Show("Profile"));
            SideButton(root, sideX, sideY + 96f, sideW, "签到", "领金币", () => App.Instance.Show("Checkin"));
            SideButton(root, sideX, sideY + 192f, sideW, "商城", "装扮", () => App.Instance.Show("Shop"));
            SideButton(root, sideX, sideY + 288f, sideW, "活动", "领奖", () => App.Instance.Show("Events"));

            // ---------- 中部主推玩法 ----------
            float midX = L + cardW + 30f, midW = W - R - sideW - 30f - midX;
            float heroY = 132f, heroH = 298f;
            var hero = UiKit.Panel(root, midX, heroY, midW, heroH, Theme.WithAlpha(Theme.Panel, 0.92f), Theme.Gold, 24, 2);
            UiKit.Label(root, "本周主推玩法", midX + 28f, heroY + 24f, 220f, 28f, 16, Theme.Gold, TextAnchor.MiddleLeft, true);
            UiKit.Label(root, "躲猫猫 大作战", midX + 28f, heroY + 62f, midW - 56f, 58f, 42, Theme.GoldBright, TextAnchor.MiddleLeft, true);
            UiKit.Label(root, "藏起来，观察，抓住你的朋友。", midX + 30f, heroY + 126f, midW - 60f, 30f, 18, Theme.InkSecondary);
            string notice = cfg != null && !string.IsNullOrEmpty(cfg.notice) ? cfg.notice : "欢迎来到甜蜜联机！";
            UiKit.Label(root, notice, midX + 30f, heroY + 166f, midW - 60f, 28f, 15, Theme.InkTertiary);
            Stat(root, midX + 30f, heroY + 208f, 116f, 64f, "人数", 8);
            Stat(root, midX + 156f, heroY + 208f, 116f, 64f, "躲藏", 20);
            Stat(root, midX + 282f, heroY + 208f, 116f, 64f, "抓捕", 90);
            if (cfg != null && cfg.maintenance) UiKit.Label(root, "服务器维护中", midX + midW - 180f, heroY + 24f, 150f, 26f, 15, Theme.GoldBright, TextAnchor.MiddleRight);

            // ---------- 五个玩法小卡（固定产品顺序，不显示 snake） ----------
            float gy = 452f, gap = 10f, gw = (midW - gap * 4f) / 5f, gh = 94f;
            ModeData[] modes = DefaultModes();
            for (int i = 0; i < modes.Length; i++) {
                ModeData m = modes[i]; float mx = midX + i * (gw + gap);
                bool hot = i == 0;
                UiKit.Panel(root, mx, gy, gw, gh, hot ? Theme.WithAlpha(Theme.Gold, 0.16f) : Theme.WithAlpha(Theme.Panel, 0.88f), hot ? Theme.Gold : Theme.Line, 16, hot ? 2 : 1);
                UiKit.Label(root, ModeIcon(m.id), mx, gy + 10f, gw, 30f, 24, hot ? Theme.GoldBright : Theme.InkSecondary, TextAnchor.MiddleCenter, true);
                UiKit.Label(root, m.name, mx + 4f, gy + 43f, gw - 8f, 22f, 15, hot ? Theme.Ink : Theme.InkSecondary, TextAnchor.MiddleCenter, true);
                UiKit.Label(root, hot ? "开发中" : "敬请期待", mx + 4f, gy + 68f, gw - 8f, 18f, 12, hot ? Theme.Gold : Theme.InkTertiary, TextAnchor.MiddleCenter);
            }

            // ---------- 固定底部匹配栏 ----------
            float bw = 310f, bh = 78f, by = H - App.Bottom - bh - 20f;
            UiKit.Button(root, "开始匹配", W - R - bw, by, bw, bh, () => App.Instance.Show("Mode"), true, 28);
            UiKit.Label(root, "2-8 人 · 实时匹配", W - R - bw - 168f, by + 26f, 150f, 24f, 15, Theme.InkSecondary, TextAnchor.MiddleRight);
            UiKit.Label(root, "v" + Application.version, L, H - App.Bottom - 18f, 180f, 22f, 15, Theme.InkTertiary, TextAnchor.MiddleLeft);

            // 进大厅后刷新用户数据与配置
            App.Instance.StartCoroutine(RefreshMe());
        }

        static void Stat(RectTransform root, float x, float y, float w, float h, string label, int value) {
            var p = UiKit.Panel(root, x, y, w, h, Theme.WithAlpha(Theme.PanelRaised, 0.9f), Theme.Line, 16, 1);
            UiKit.Label(root, value.ToString(), x, y + 10f, w, 44f, 32, Theme.GoldBright, TextAnchor.MiddleCenter, true);
            UiKit.Label(root, label, x, y + 56f, w, 26f, 16, Theme.InkSecondary, TextAnchor.MiddleCenter);
        }

        static void SideButton(RectTransform root, float x, float y, float w, string title, string sub, Action click) {
            var p = UiKit.Panel(root, x, y, w, 86f, Theme.WithAlpha(Theme.Panel, 0.95f), Theme.Line, 20, 1);
            p.raycastTarget = true;
            var b = p.gameObject.AddComponent<Button>();
            b.targetGraphic = p;
            var colors = b.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(0.9f, 0.9f, 0.9f, 1f);
            colors.pressedColor = new Color(0.72f, 0.72f, 0.72f, 1f);
            colors.fadeDuration = 0.06f;
            b.colors = colors;
            b.navigation = new Navigation { mode = Navigation.Mode.None };
            if (click != null) b.onClick.AddListener(() => click());
            UiKit.Label(root, title, x + 20f, y + 10f, w - 30f, 42f, 26, Theme.Ink, TextAnchor.MiddleLeft, true);
            UiKit.Label(root, sub, x + 20f, y + 52f, w - 30f, 26f, 15, Theme.InkSecondary, TextAnchor.MiddleLeft);
        }

        static string ModeIcon(string id) {
            switch (id) {
                case "hide": return "躲";
                case "gun": return "枪";
                case "parkour": return "跑";
                case "stage": return "闯";
                case "maze": return "迷";
                case "snake": return "蛇";
                default: return "玩";
            }
        }

        static ModeData[] DefaultModes() {
            return new[] {
                new ModeData { id = "hide", name = "躲猫猫", enabled = false, players = 8 },
                new ModeData { id = "gun", name = "枪战", enabled = false, players = 8 },
                new ModeData { id = "parkour", name = "酷跑", enabled = false, players = 4 },
                new ModeData { id = "stage", name = "闯关", enabled = false, players = 4 },
                new ModeData { id = "maze", name = "迷宫解密", enabled = false, players = 4 },
            };
        }

        static IEnumerator RefreshMe() {
            var app = App.Instance;
            ApiResult result = null;
            yield return Net.Get("/me", r => result = r);
            if (app == null) yield break;
            if (result != null && result.Success) {
                UserData user = null;
                try { user = JsonUtility.FromJson<UserData>(result.Data); } catch (Exception) { user = null; }
                if (user != null) {
                    Store.SetUser(user);
                    // 当前仍在大厅才重绘，避免把用户从子页拉回来
                    if (app.Current == "Lobby") app.Show("Lobby");
                }
            } else if (app.HandleAuthFailure(result)) {
                // 已切到登录页
            }
        }

        static IEnumerator Logout() {
            var app = App.Instance;
            app.SetBusy(true, "正在退出…");
            ApiResult result = null;
            yield return Net.Post("/auth/logout", "{}", r => result = r);
            if (app == null) yield break;
            app.SetBusy(false);
            Store.ClearSession();
            app.Show("Login");
        }
    }
}
