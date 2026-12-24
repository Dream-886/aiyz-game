using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace SweetOnline {
    /// <summary> 每日签到：7 天奖励轨道，数据全部来自服务端（GET /checkin、POST /checkin），不本地推算。 </summary>
    public static class CheckinScreen {
        static bool registered;

        public static void Register() {
            if (registered) return;
            registered = true;
            App.Screens["Checkin"] = Build;
        }

        static void Build(RectTransform root) {
            float W = App.W, L = App.Left, R = App.Right;
            UserData user = Store.User;
            UI.Header(root, "每日签到", user == null ? "0" : user.coins.ToString(), () => App.Instance.Show("Lobby"));

            float cw = Mathf.Min(W - L - R, 1300f), cx = (W - cw) / 2f, cy = 96f;
            UiKit.Panel(root, cx, cy, cw, 580f, Theme.WithAlpha(Theme.Panel, 0.95f), Theme.Line, 26, 2);

            var streak = UiKit.Label(root, "加载中…", cx + 40f, cy + 24f, cw - 80f, 44f, 28, Theme.Ink, TextAnchor.MiddleLeft, true);
            UiKit.Label(root, "连续签到奖励更多，第 7 天可得 50 金币（按北京时间每日重置）", cx + 40f, cy + 70f, cw - 80f, 30f, 18, Theme.InkSecondary, TextAnchor.MiddleLeft);

            // 7 天轨道容器（数据回来后填充）
            var track = UiKit.Node(root, "Days", cx + 30f, cy + 120f, cw - 60f, 300f);
            var status = UiKit.Label(root, "", cx + 40f, cy + 440f, cw - 80f, 30f, 18, Theme.GoldBright, TextAnchor.MiddleLeft);

            Button checkBtn = null;
            checkBtn = UiKit.Button(root, "加载中…", cx + (cw - 360f) / 2f, cy + 486f, 360f, 68f, () => {
                App.Instance.StartCoroutine(DoCheckin(checkBtn, status, streak, track));
            }, true, 26);
            checkBtn.interactable = false;

            App.Instance.StartCoroutine(Load(checkBtn, status, streak, track));
        }

        static IEnumerator Load(Button checkBtn, Text status, Text streak, RectTransform track) {
            var app = App.Instance;
            ApiResult result = null;
            yield return Net.Get("/checkin", r => result = r);
            if (app == null) yield break;
            if (result == null || !result.Success) {
                if (app.HandleAuthFailure(result)) yield break;
                status.text = result != null ? result.Message : "加载失败";
                var label = checkBtn.GetComponentInChildren<Text>();
                if (label != null) label.text = "重新加载";
                checkBtn.interactable = true;
                checkBtn.onClick.RemoveAllListeners();
                checkBtn.onClick.AddListener(() => {
                    checkBtn.interactable = false;
                    app.StartCoroutine(Load(checkBtn, status, streak, track));
                });
                yield break;
            }
            CheckinData data = null;
            try { data = JsonUtility.FromJson<CheckinData>(result.Data); } catch (Exception) { data = null; }
            if (data == null || data.days == null || data.days.Length == 0) {
                status.text = "签到数据异常，请稍后再试";
                checkBtn.interactable = true;
                yield break;
            }
            // 恢复按钮的签到行为
            checkBtn.onClick.RemoveAllListeners();
            checkBtn.onClick.AddListener(() => {
                app.StartCoroutine(DoCheckin(checkBtn, status, streak, track));
            });
            Render(data, checkBtn, status, streak, track);
        }

        static void Render(CheckinData data, Button checkBtn, Text status, Text streak, RectTransform track) {
            streak.text = "已连续签到 " + data.streak + " 天";
            for (int i = track.childCount - 1; i >= 0; i--) UnityEngine.Object.Destroy(track.GetChild(i).gameObject);

            float total = track.sizeDelta.x, gap = 12f;
            int n = data.days.Length;
            float cellW = (total - gap * (n - 1)) / n, cellH = 250f;
            for (int i = 0; i < n; i++) {
                CheckinDay d = data.days[i];
                float x = i * (cellW + gap);
                bool isToday = d.day == data.todayIndex;
                bool done = d.day < data.todayIndex || (d.day == data.todayIndex && !data.canCheckin);
                Color fill = isToday ? Theme.WithAlpha(Theme.Gold, 0.18f) : Theme.WithAlpha(Theme.PanelRaised, 0.9f);
                Color border = isToday ? Theme.GoldBright : (done ? Theme.WithAlpha(Theme.Gold, 0.55f) : Theme.Line);
                var panel = UiKit.Panel(track, x, 20f, cellW, cellH, fill, border, 20, isToday ? 3 : 1);
                UiKit.Label(panel.transform, "第 " + d.day + " 天", 0f, 16f, cellW, 30f, 18, isToday ? Theme.GoldBright : Theme.InkSecondary, TextAnchor.MiddleCenter, isToday);
                UiKit.Circle(panel.transform, (cellW - 64f) / 2f, 56f, 64f, done ? Theme.Gold : Theme.PanelRaised, done ? Theme.GoldLight : Theme.Line, 2);
                UiKit.Label(panel.transform, done ? "✓" : "金", (cellW - 64f) / 2f, 56f, 64f, 64f, 28, done ? Theme.Background : Theme.InkSecondary, TextAnchor.MiddleCenter, true);
                UiKit.Label(panel.transform, "+" + d.reward, 0f, 132f, cellW, 48f, 30, done ? Theme.InkSecondary : Theme.GoldBright, TextAnchor.MiddleCenter, true);
                UiKit.Label(panel.transform, "金币", 0f, 178f, cellW, 28f, 16, Theme.InkSecondary, TextAnchor.MiddleCenter);
                if (isToday) {
                    var tag = UiKit.Panel(panel.transform, (cellW - 96f) / 2f, -10f, 96f, 30f, Theme.Gold, Theme.GoldBright, 15, 1);
                    UiKit.LabelStretch(tag.transform, "今天", 16, Theme.Background, TextAnchor.MiddleCenter, true);
                }
                if (done) UiKit.Label(panel.transform, "已签到", 0f, 214f, cellW, 24f, 15, Theme.InkTertiary, TextAnchor.MiddleCenter);
            }

            var label = checkBtn.GetComponentInChildren<Text>();
            if (data.canCheckin) {
                checkBtn.interactable = true;
                int idx = Mathf.Clamp(data.todayIndex - 1, 0, n - 1);
                label.text = "立即签到（+" + data.days[idx].reward + " 金币）";
                status.text = "今天还没签到，点击下方按钮领取奖励";
            } else {
                checkBtn.interactable = false;
                label.text = "今日已签到";
                status.text = "明天再来，连续签到奖励更多";
            }
        }

        static IEnumerator DoCheckin(Button checkBtn, Text status, Text streak, RectTransform track) {
            var app = App.Instance;
            checkBtn.interactable = false;
            checkBtn.GetComponentInChildren<Text>().text = "正在签到…";
            status.text = "正在签到…";
            ApiResult result = null;
            yield return Net.Post("/checkin", "{}", r => result = r);
            if (app == null) yield break;
            string keep = "";
            if (result == null || !result.Success) {
                if (app.HandleAuthFailure(result)) yield break;
                keep = result != null ? result.Message : "签到失败";
                app.Toast(keep);
            } else {
                CheckinResult res = null;
                try { res = JsonUtility.FromJson<CheckinResult>(result.Data); } catch (Exception) { res = null; }
                if (res != null) {
                    keep = "签到成功，获得 " + res.reward + " 金币，当前连续 " + res.streak + " 天";
                    app.Toast("签到成功 +" + res.reward + " 金币");
                    if (Store.User != null) Store.User.coins = res.coins;
                }
            }
            // 重新拉取签到状态与用户数据（金币），刷新顶栏
            ApiResult state = null;
            yield return Net.Get("/checkin", r => state = r);
            if (app == null) yield break;
            if (state != null && state.Success) {
                CheckinData data = null;
                try { data = JsonUtility.FromJson<CheckinData>(state.Data); } catch (Exception) { data = null; }
                if (data != null && data.days != null) {
                    Render(data, checkBtn, status, streak, track);
                    if (!string.IsNullOrEmpty(keep)) status.text = keep;
                }
            }
            ApiResult me = null;
            yield return Net.Get("/me", r => me = r);
            if (me != null && me.Success) {
                try {
                    UserData u = JsonUtility.FromJson<UserData>(me.Data);
                    if (u != null) { Store.SetUser(u); UI.SetCoins(u.coins); }
                } catch (Exception) { }
            }
        }
    }
}
