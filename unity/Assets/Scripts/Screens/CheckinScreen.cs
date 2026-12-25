using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace SweetOnline {
    /// <summary> 每日签到（蛋仔糖果风）：7 天奖励轨道，数据全部来自服务端（GET /checkin、POST /checkin），不本地推算。 </summary>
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

            UiKit.CandyBackground(root, Theme.SkyTop, Theme.SkyBottom);
            UI.Header(root, "每日签到", user == null ? "0" : user.coins.ToString(), () => App.Instance.Show("Lobby"));

            float cw = Mathf.Min(W - L - R, 1240f), cx = (W - cw) / 2f, cy = 92f, ch = 600f;
            var card = UiKit.Card(root, cx, cy, cw, ch, 30);

            var streak = UiKit.Label(card.transform, "加载中…", 36f, 22f, cw - 72f, 46f, 28, Theme.Pink2, TextAnchor.MiddleLeft, true);
            var hint = UiKit.Label(card.transform, "连续 7 天可得 50 金币 · 每日 0 点重置", 38f, 68f, cw - 76f, 26f, 16, Theme.InkSecondary, TextAnchor.MiddleLeft);

            // 7 天轨道容器（数据回来后填充）
            var track = UiKit.Node(card.transform, "Days", 24f, 108f, cw - 48f, 300f);
            var status = UiKit.Label(card.transform, "", 36f, 468f, cw - 72f, 30f, 17, Theme.Pink2, TextAnchor.MiddleCenter, true);

            Button checkBtn = null;
            checkBtn = UiKit.CandyButton(card.transform, "加载中…", (cw - 380f) / 2f, 510f, 380f, 68f, () => {
                App.Instance.StartCoroutine(DoCheckin(checkBtn, status, streak, track));
            }, Theme.Yellow, Theme.YellowShade, Theme.AmberDeep, 26);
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
            checkBtn.onClick.RemoveAllListeners();
            checkBtn.onClick.AddListener(() => {
                app.StartCoroutine(DoCheckin(checkBtn, status, streak, track));
            });
            Render(data, checkBtn, status, streak, track);
        }

        static void Render(CheckinData data, Button checkBtn, Text status, Text streak, RectTransform track) {
            streak.text = "已连续签到 " + data.streak + " 天";
            for (int i = track.childCount - 1; i >= 0; i--) UnityEngine.Object.Destroy(track.GetChild(i).gameObject);

            float total = track.sizeDelta.x, gap = 10f;
            int n = data.days.Length;
            float cellW = (total - gap * (n - 1)) / n, cellH = 250f;
            for (int i = 0; i < n; i++) {
                CheckinDay d = data.days[i];
                float x = i * (cellW + gap);
                bool isToday = d.day == data.todayIndex;
                bool done = d.day < data.todayIndex || (d.day == data.todayIndex && !data.canCheckin);
                Color fill = isToday ? Theme.WithAlpha(Theme.Yellow, 0.22f) : Theme.Cream;
                Color border = isToday ? Theme.Pink2 : Theme.Line;
                var panel = UiKit.Panel(track, x, 16f, cellW, cellH, fill, border, 22, isToday ? 3 : 2);
                UiKit.Label(panel.transform, "第 " + d.day + " 天", 0f, 14f, cellW, 28f, 16, isToday ? Theme.Pink2 : Theme.InkSecondary, TextAnchor.MiddleCenter, true);
                float cd = Mathf.Min(68f, cellW - 40f);
                UiKit.Circle(panel.transform, (cellW - cd) / 2f, 54f, cd, done ? Theme.Yellow : Color.white, done ? Color.white : Theme.Line, 3);
                UiKit.Label(panel.transform, done ? "领" : "金", (cellW - cd) / 2f, 54f, cd, cd, 28, done ? Theme.AmberDeep : Theme.Pink, TextAnchor.MiddleCenter, true);
                UiKit.Label(panel.transform, "+" + d.reward, 0f, 130f, cellW, 42f, 26, done ? Theme.InkSecondary : Theme.Pink2, TextAnchor.MiddleCenter, true);
                if (isToday) {
                    var tagPill = UiKit.Panel(panel.transform, (cellW - 86f) / 2f, -12f, 86f, 26f, Theme.Pink2, Color.white, 13, 2);
                    UiKit.LabelStretch(tagPill.transform, "今天", 14, Color.white, TextAnchor.MiddleCenter, true);
                } else if (done) {
                    UiKit.Label(panel.transform, "已签到", 0f, 184f, cellW, 26f, 14, Theme.InkTertiary, TextAnchor.MiddleCenter, true);
                } else {
                    UiKit.Label(panel.transform, "待签到", 0f, 184f, cellW, 26f, 14, Theme.InkTertiary, TextAnchor.MiddleCenter, true);
                }
            }

            var label = checkBtn.GetComponentInChildren<Text>();
            if (data.canCheckin) {
                checkBtn.interactable = true;
                int idx = Mathf.Clamp(data.todayIndex - 1, 0, n - 1);
                label.text = "立即签到  +" + data.days[idx].reward + " 金币";
                status.text = "今日签到可领 " + data.days[idx].reward + " 金币";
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
                    UI.SetCoins(res.coins);
                }
            }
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
