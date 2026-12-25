using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace SweetOnline {
    /// <summary>
    /// 大厅（蛋仔糖果风）：左上玩家卡，中间「躲猫猫 大作战」主推卡 + 蛋仔舞台，右侧圆气泡入口 我的/签到/商城/活动，
    /// 右下「开始游戏」→ 角色选择 → 模式选择 → 对局。大厅不直接放模式卡片。进大厅后后台刷新 /me 与 /config。
    /// </summary>
    public static class LobbyScreen {
        static bool registered;

        public static void Register() {
            if (registered) return;
            registered = true;
            App.Screens["Lobby"] = Build;
        }

        static void Build(RectTransform root) {
            float W = App.W, H = App.H, L = App.Left, R = App.Right, top = App.Top;
            UserData user = Store.User;
            ConfigData cfg = Store.Config;

            UiKit.CandyBackground(root, Theme.Sky1, Theme.Sky2);

            // ---------- 顶栏：品牌 + 金币/Lv/设置 ----------
            UiKit.Sticker(root, "甜蜜联机", L - 4f, top - 12f, 220f, 52f, 34, Theme.Pink2, Color.white, 4, TextAnchor.MiddleLeft);
            UiKit.Pill(root, L + 158f, top + 4f, 112f, 34f, "SweetLink", Color.white, Theme.Pink2, 15);

            float gearD = 54f;
            float gearX = W - R - gearD;
            float lvX = gearX - 10f - 96f;
            float coinX = lvX - 10f - 240f;
            var gear = UiKit.Circle(root, gearX, top + 2f, gearD, Color.white, Color.white, 2);
            UiKit.LabelStretch(gear.transform, "设", 22, Theme.Pink2, TextAnchor.MiddleCenter, true);
            MakeClickable(gear, () => App.Instance.Show("Profile"));
            UiKit.Pill(root, lvX, top + 6f, 96f, 46f, "Lv." + (user == null ? 1 : user.level), Theme.WithAlpha(Color.white, 0.94f), Theme.Ink, 20);
            float coins = user == null ? 0 : user.coins;
            UI.CoinBadge(root, coinX, top + 6f, coins.ToString());

            // ---------- 左侧玩家卡 ----------
            float pw = 360f, ph = 486f, py = 112f;
            var card = UiKit.Card(root, L, py, pw, ph, 30);
            UiKit.Avatar(card.transform, (pw - 116f) / 2f, 30f, 116f, user, Theme.Pink, 4);
            UiKit.Label(card.transform, Store.DisplayName, 16f, 168f, pw - 32f, 46f, 30, Theme.Ink, TextAnchor.MiddleCenter, true);
            UiKit.Label(card.transform, "@" + (user == null ? "" : user.username), 16f, 214f, pw - 32f, 28f, 17, Theme.InkSecondary, TextAnchor.MiddleCenter);

            Stat(card.transform, 24f, 258f, 150f, 92f, "场次", user == null ? 0 : user.matches, Theme.Pink2);
            Stat(card.transform, 186f, 258f, 150f, 92f, "胜场", user == null ? 0 : user.wins, Theme.Blue);

            int level = user == null ? 1 : Mathf.Max(1, user.level);
            int exp = user == null ? 0 : user.exp;
            int next = level * 100;
            UiKit.Label(card.transform, "经验  " + exp + " / " + next, 24f, 376f, pw - 48f, 28f, 16, Theme.InkSecondary, TextAnchor.MiddleLeft, true);
            var track = UiKit.Panel(card.transform, 24f, 410f, pw - 48f, 18f, Color.white, Theme.Line, 9, 2);
            float ratio = next > 0 ? Mathf.Clamp01((float)exp / next) : 0f;
            if (ratio > 0.02f) UiKit.Panel(track.transform, 3f, 3f, Mathf.Max(6f, (pw - 54f) * ratio), 12f, Theme.Yellow, Theme.Yellow, 6, 0);

            // ---------- 右侧圆气泡入口 ----------
            float rx = W - R - 104f;
            RoundEntry(root, rx, 122f, "我", "我的", Theme.Yellow, Theme.AmberDeep, () => App.Instance.Show("Profile"));
            RoundEntry(root, rx, 248f, "签", "签到", Theme.Pink, Color.white, () => App.Instance.Show("Checkin"));
            RoundEntry(root, rx, 374f, "商", "商城", Theme.Mint, Color.white, () => App.Instance.Show("Shop"));
            RoundEntry(root, rx, 500f, "活", "活动", Theme.Purple, Color.white, () => App.Instance.Show("Events"));

            // ---------- 中间主推卡 ----------
            float midX = L + pw + 28f;
            float midW = W - R - 104f - 24f - midX;
            float heroY = 112f, heroH = 424f;
            var hero = UiKit.Card(root, midX, heroY, midW, heroH, 34);

            float eggZone = 340f;
            float textW = Mathf.Max(280f, midW - eggZone - 40f);
            UiKit.Label(hero.transform, "本周主推玩法", 40f, 30f, 300f, 28f, 18, Theme.Pink2, TextAnchor.MiddleLeft, true);
            UiKit.Sticker(hero.transform, "躲猫猫 大作战", 32f, 60f, 620f, 104f, 62, Theme.Pink2, Color.white, 5, TextAnchor.MiddleLeft);
            UiKit.Label(hero.transform, "藏起来，观察，抓住你的朋友。", 42f, 162f, 560f, 34f, 22, Theme.Ink, TextAnchor.MiddleLeft, true);

            float statW = Mathf.Clamp((midW - 40f - eggZone - 28f) / 3f, 96f, 148f);
            float statX = 40f;
            Stat(hero.transform, statX, 216f, statW, 88f, "人数", 8, Theme.Pink2);
            statX += statW + 14f;
            Stat(hero.transform, statX, 216f, statW, 88f, "躲藏", 20, Theme.Blue);
            statX += statW + 14f;
            Stat(hero.transform, statX, 216f, statW, 88f, "抓捕", 90, Theme.Orange);

            // 蛋仔舞台（主推卡右侧，贴着卡片右边摆，窄屏也不压住数据卡）
            float ex = midW - 320f;
            UiKit.Circle(hero.transform, ex, 38f, 300f, Theme.WithAlpha(Theme.Pink, 0.14f), Color.clear, 0);
            UiKit.Circle(hero.transform, ex + 18f, 58f, 264f, Color.white, Color.white, 3);
            UiKit.EggMascot(hero.transform, ex + 24f, 70f, 228f, 252f, Theme.Yellow, true);
            UiKit.EggMascot(hero.transform, ex + 4f, 246f, 96f, 112f, Theme.Pink, false);
            UiKit.EggMascot(hero.transform, ex + 198f, 236f, 92f, 108f, Theme.Blue, false);

            // 公告条
            string notice = cfg != null && !string.IsNullOrEmpty(cfg.notice) ? cfg.notice : "欢迎来到甜蜜联机！";
            var noticeBar = UiKit.Panel(hero.transform, 36f, heroH - 72f, midW - 72f, 48f, Theme.Cream, Theme.Line, 24, 2);
            UiKit.Pill(noticeBar.transform, 8f, 7f, 76f, 34f, "公告", Theme.Pink, Color.white, 16);
            var noticeText = UiKit.Label(noticeBar.transform, notice, 96f, 0f, midW - 72f - 120f, 48f, 17, Theme.InkSecondary, TextAnchor.MiddleLeft, true);
            noticeText.horizontalOverflow = HorizontalWrapMode.Wrap;
            if (cfg != null && cfg.maintenance) {
                UiKit.Pill(hero.transform, midW - 230f, 26f, 190f, 36f, "服务器维护中", Theme.Pink2, Color.white, 16);
            }

            // ---------- 底部：开始游戏 ----------
            float bw = 372f, bh = 96f;
            float bx = midX + midW - bw;
            float by = 566f;
            UiKit.CandyButton(root, "开始游戏", bx, by, bw, bh, () => App.Instance.Show("Character"), Theme.Yellow, Theme.YellowShade, Theme.AmberDeep, 42);
            UiKit.Label(root, "2-8 人 · 实时匹配", bx - 250f, by + 36f, 230f, 30f, 20, Theme.InkSecondary, TextAnchor.MiddleRight, true);

            UiKit.Label(root, "v" + Application.version, L, H - App.Bottom - 20f, 180f, 24f, 15, Theme.InkSecondary, TextAnchor.MiddleLeft, true);

            // 进大厅后刷新用户数据与配置
            App.Instance.StartCoroutine(RefreshMe());
        }

        static void Stat(Transform parent, float x, float y, float w, float h, string label, int value, Color valueColor) {
            var p = UiKit.Panel(parent, x, y, w, h, Theme.Cream, Theme.Line, 20, 2);
            UiKit.Label(p.transform, value.ToString(), 0f, 8f, w, 46f, 32, valueColor, TextAnchor.MiddleCenter, true);
            UiKit.Label(p.transform, label, 0f, 56f, w, 26f, 16, Theme.InkSecondary, TextAnchor.MiddleCenter, true);
        }

        static void RoundEntry(RectTransform root, float x, float y, string glyph, string label, Color fill, Color ink, Action click) {
            UiKit.Circle(root, x + 4f, y + 8f, 92f, new Color(0.45f, 0.3f, 0.4f, 0.15f), Color.clear, 0);
            var circle = UiKit.Circle(root, x, y, 92f, fill, Color.white, 4);
            // 大字在上、小标签在下，分开排避免重叠
            UiKit.Label(circle.transform, glyph, 0f, 8f, 92f, 44f, 34, ink, TextAnchor.MiddleCenter, true);
            UiKit.Label(circle.transform, label, 0f, 52f, 92f, 28f, 15, ink, TextAnchor.MiddleCenter, true);
            MakeClickable(circle, click);
        }

        static void MakeClickable(Image target, Action click) {
            target.raycastTarget = true;
            var bt = target.gameObject.AddComponent<Button>();
            bt.targetGraphic = target;
            var colors = bt.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(0.93f, 0.93f, 0.93f, 1f);
            colors.pressedColor = new Color(0.78f, 0.78f, 0.78f, 1f);
            colors.fadeDuration = 0.06f;
            bt.colors = colors;
            bt.navigation = new Navigation { mode = Navigation.Mode.None };
            if (click != null) bt.onClick.AddListener(() => click());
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
    }
}
