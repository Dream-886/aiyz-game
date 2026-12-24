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
            UiKit.Label(root, "甜蜜联机", L, App.Top - 4f, 260f, 52f, 34f, Theme.GoldBright, TextAnchor.MiddleLeft, true);
            var tag = UiKit.Panel(root, L + 186f, App.Top + 22f, 110f, 32f, Theme.WithAlpha(Theme.PanelRaised, 0.9f), Theme.Line, 16, 1);
            UiKit.LabelStretch(tag.transform, "SweetLink", 16, Theme.InkSecondary, TextAnchor.MiddleCenter);

            float coins = user == null ? 0 : user.coins;
            float rx = W - R;
            UI.CoinBadge(root, rx - 240f, App.Top, coins.ToString()); // 大厅顶栏：页面重绘时更新
            var lv = UiKit.Panel(root, rx - 240f - 130f - 12f, App.Top, 130f, 46f, Theme.WithAlpha(Theme.PanelRaised, 0.9f), Theme.Line, 23, 1);
            UiKit.LabelStretch(lv.transform, "Lv." + (user == null ? 1 : user.level), 22, Theme.Ink, TextAnchor.MiddleCenter, true);

            // ---------- 左侧玩家卡 ----------
            float cardW = 380f, cardH = 470f, cardY = 120f;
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

            // ---------- 右侧入口栏 ----------
            float sideW = 200f, sideX = W - R - sideW;
            float sideY = 120f;
            SideButton(root, sideX, sideY, sideW, "我的", "个人资料", () => App.Instance.Show("Profile"));
            SideButton(root, sideX, sideY + 98f, sideW, "签到", "每日领金币", () => App.Instance.Show("Checkin"));
            SideButton(root, sideX, sideY + 196f, sideW, "商城", "皮肤与头像框", () => App.Instance.Show("Shop"));
            SideButton(root, sideX, sideY + 294f, sideW, "活动", "任务领奖", () => App.Instance.Show("Events"));
            UiKit.Button(root, "退出登录", sideX, H - App.Bottom - 70f, sideW, 54f, () => App.Instance.StartCoroutine(Logout()), false, 20);
            UiKit.Label(root, "v" + Application.version, sideX, H - App.Bottom - 100f, sideW, 26f, 16, Theme.InkTertiary, TextAnchor.MiddleCenter);

            // ---------- 中部 ----------
            float midX = L + cardW + 24f, midW = W - R - sideW - 24f - midX;
            if (midW < 600f) midW = 600f;

            // 公告条
            var noticeBar = UiKit.Panel(root, midX, 120f, midW, 52f, Theme.WithAlpha(Theme.PanelRaised, 0.9f), Theme.Line, 14, 1);
            UiKit.Circle(root, midX + 18f, 136f, 20f, Theme.Gold, Theme.GoldLight, 1);
            UiKit.Label(root, "公告", midX + 50f, 120f, 60f, 52f, 18, Theme.GoldLight, TextAnchor.MiddleLeft, true);
            string notice = cfg != null && !string.IsNullOrEmpty(cfg.notice) ? cfg.notice : "欢迎来到甜蜜联机！";
            UiKit.Label(root, notice, midX + 110f, 120f, midW - 140f, 52f, 20, Theme.Ink, TextAnchor.MiddleLeft);
            if (cfg != null && cfg.maintenance) {
                UiKit.Label(root, "服务器维护中，部分功能可能暂不可用", midX, 178f, midW, 26f, 16, Theme.GoldBright);
            }

            // 模式卡片：2 列，按 /config.modes 顺序显示（未启用显示"敬请期待"）
            float gy = 202f, gap = 16f, cols = 2f;
            float gw = (midW - gap) / cols, gh = 112f;
            ModeData[] modes = cfg != null && cfg.modes != null && cfg.modes.Length > 0 ? cfg.modes : DefaultModes();
            for (int i = 0; i < modes.Length && i < 6; i++) {
                ModeData m = modes[i];
                float mx = midX + (i % 2) * (gw + gap), my = gy + (i / 2) * (gh + gap);
                bool enabled = m.enabled;
                UiKit.Panel(root, mx, my, gw, gh, enabled ? Theme.Panel : Theme.WithAlpha(Theme.Panel, 0.7f), enabled ? Theme.Gold : Theme.Line, 20, enabled ? 2 : 1);
                UiKit.Circle(root, mx + 20f, my + 26f, 60f, enabled ? Theme.Gold : Theme.PanelRaised, enabled ? Theme.GoldBright : Theme.Line, 2);
                UiKit.Label(root, ModeIcon(m.id), mx + 20f, my + 26f, 60f, 60f, 26, enabled ? Theme.Background : Theme.InkSecondary, TextAnchor.MiddleCenter, true);
                UiKit.Label(root, m.name, mx + 96f, my + 18f, gw - 210f, 42f, 28, enabled ? Theme.Ink : Theme.InkSecondary, TextAnchor.MiddleLeft, true);
                UiKit.Label(root, enabled ? ("联机 · 最多 " + m.players + " 人") : "敬请期待", mx + 96f, my + 60f, gw - 210f, 30f, 18, enabled ? Theme.Teal : Theme.InkTertiary, TextAnchor.MiddleLeft);
                if (enabled) {
                    var on = UiKit.Panel(root, mx + gw - 112f, my + 36f, 92f, 40f, Theme.WithAlpha(Theme.Gold, 0.18f), Theme.Gold, 20, 1);
                    UiKit.LabelStretch(on.transform, "可游玩", 16, Theme.GoldBright, TextAnchor.MiddleCenter, true);
                } else {
                    var off = UiKit.Panel(root, mx + gw - 104f, my + 36f, 84f, 40f, Theme.PanelRaised, Theme.Line, 20, 1);
                    UiKit.LabelStretch(off.transform, "未开放", 16, Theme.InkTertiary, TextAnchor.MiddleCenter);
                }
            }

            // ---------- 开始匹配 ----------
            float bw = 300f, bh = 84f;
            UiKit.Button(root, "开始匹配", W - R - bw, H - App.Bottom - bh - 40f, bw, bh, () => App.Instance.Show("Mode"), true, 30);
            UiKit.Label(root, "选择玩法后匹配进入房间", W - R - bw - 40f, H - App.Bottom - bh - 5f, bw + 40f, 26f, 16, Theme.InkTertiary, TextAnchor.MiddleRight);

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
