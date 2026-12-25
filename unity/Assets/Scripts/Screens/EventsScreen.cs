using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace SweetOnline {
    /// <summary> 活动（蛋仔糖果风）：GET /events（data 为顶层数组，需 WrapArray 后解析），POST /events/:id/claim 领奖。 </summary>
    public static class EventsScreen {
        static bool registered;

        public static void Register() {
            if (registered) return;
            registered = true;
            App.Screens["Events"] = Build;
        }

        static void Build(RectTransform root) {
            float W = App.W, L = App.Left, R = App.Right;
            UserData user = Store.User;

            UiKit.CandyBackground(root, Theme.SkyTop, Theme.SkyBottom);
            UI.Header(root, "活动", user == null ? "0" : user.coins.ToString(), () => App.Instance.Show("Lobby"));

            var list = UiKit.Node(root, "EventList", L, 92f, W - L - R, 600f);
            var state = UI.State(root, "加载中…");
            App.Instance.StartCoroutine(Load(list, state));
        }

        static IEnumerator Load(RectTransform list, Text state) {
            var app = App.Instance;
            state.gameObject.SetActive(true);
            state.text = "加载中…";
            ApiResult result = null;
            yield return Net.Get("/events", r => result = r);
            if (app == null) yield break;
            if (result == null || !result.Success) {
                if (app.HandleAuthFailure(result)) yield break;
                state.text = result != null ? result.Message : "加载失败";
                yield break;
            }
            EventList parsed = null;
            try { parsed = JsonUtility.FromJson<EventList>(Net.WrapArray(Net.AsArray(result.Data))); } catch (Exception) { parsed = null; }
            EventData[] items = parsed != null && parsed.items != null ? parsed.items : new EventData[0];
            state.gameObject.SetActive(false);
            Render(list, items, state);
            if (items.Length == 0) { state.gameObject.SetActive(true); state.text = "暂时没有进行中的活动，过几天再来看看"; }
        }

        static string RuleText(EventData e) {
            if (e.rule == "wins") return "累计胜场";
            if (e.rule == "play_matches") return "累计对局";
            return e.rule ?? "任务";
        }

        static string RewardText(EventData e) {
            return e.rewardType == "coins" ? (e.reward + " 金币") : (e.reward + " 个奖励");
        }

        static void Render(RectTransform list, EventData[] items, Text state) {
            for (int i = list.childCount - 1; i >= 0; i--) UnityEngine.Object.Destroy(list.GetChild(i).gameObject);
            float w = list.sizeDelta.x, rowH = 112f, gap = 14f;
            float maxH = 4 * (rowH + gap) - gap;
            for (int i = 0; i < items.Length && i < 4; i++) {
                EventData e = items[i];
                float y = i * (rowH + gap);
                var card = UiKit.Card(list, 0f, y, w, rowH, 26);

                UiKit.Circle(card.transform, 20f, 24f, 64f, e.rule == "wins" ? Theme.WithAlpha(Theme.Yellow, 0.55f) : Theme.WithAlpha(Theme.Pink, 0.28f), Color.white, 3);
                UiKit.Label(card.transform, e.rule == "wins" ? "胜" : "战", 20f, 24f, 64f, 64f, 28, e.rule == "wins" ? Theme.AmberDeep : Theme.Pink2, TextAnchor.MiddleCenter, true);

                UiKit.Label(card.transform, e.title ?? "活动", 100f, 16f, w - 500f, 34f, 22, Theme.Ink, TextAnchor.MiddleLeft, true);
                string desc = (string.IsNullOrEmpty(e.desc) ? "" : e.desc + " · ") + RuleText(e) + " " + e.target + " 领 " + RewardText(e);
                UiKit.Label(card.transform, desc, 100f, 54f, w - 500f, 28f, 15, Theme.InkSecondary, TextAnchor.MiddleLeft);

                // 进度条
                float barW = 280f, barX = w - barW - 170f - 24f;
                UiKit.Label(card.transform, "进度 " + System.Math.Min(e.progress, e.target) + " / " + e.target, barX, 28f, barW, 26f, 15, Theme.InkSecondary, TextAnchor.MiddleLeft, true);
                var track = UiKit.Panel(card.transform, barX, 64f, barW, 16f, Color.white, Theme.Line, 8, 2);
                float ratio = e.target > 0 ? Mathf.Clamp01((float)e.progress / e.target) : 0f;
                if (ratio > 0.02f) UiKit.Panel(track.transform, 2f, 2f, Mathf.Max(6f, (barW - 8f) * ratio), 12f, e.claimed ? Theme.Mint : Theme.Yellow, e.claimed ? Theme.Mint : Theme.Yellow, 6, 0);

                float bx = w - 160f - 22f, by = (rowH - 48f) / 2f;
                if (e.claimed) {
                    UiKit.Button(card.transform, "已领取", bx, by, 160f, 48f, null, false, 18).interactable = false;
                } else if (e.progress < e.target) {
                    var b = UiKit.Button(card.transform, "未达成", bx, by, 160f, 48f, null, false, 18);
                    b.interactable = false;
                } else {
                    Button claim = UiKit.CandyButton(card.transform, "领取奖励", bx, by, 160f, 48f, null, Theme.Yellow, Theme.YellowShade, Theme.AmberDeep, 19);
                    EventData captured = e;
                    claim.onClick.AddListener(() => App.Instance.StartCoroutine(Claim(captured, claim, list, state)));
                }
            }
            list.sizeDelta = new Vector2(w, Mathf.Max(1f, Math.Min(maxH, items.Length * (rowH + gap))));
        }

        static IEnumerator Claim(EventData e, Button claim, RectTransform list, Text state) {
            var app = App.Instance;
            claim.interactable = false;
            var label = claim.GetComponentInChildren<Text>();
            if (label != null) label.text = "领取中…";
            ApiResult result = null;
            yield return Net.Post("/events/" + e.id + "/claim", "{}", r => result = r);
            if (app == null) yield break;
            if (result == null || !result.Success) {
                if (app.HandleAuthFailure(result)) yield break;
                app.Toast(result != null ? result.Message : "领取失败");
            } else {
                ClaimResult res = null;
                try { res = JsonUtility.FromJson<ClaimResult>(result.Data); } catch (Exception) { res = null; }
                if (res != null) {
                    app.Toast("领取成功：" + RewardText(e) + "，当前金币 " + res.coins);
                    if (Store.User != null) Store.User.coins = res.coins;
                    UI.SetCoins(res.coins);
                } else {
                    app.Toast("领取成功");
                }
            }
            yield return Reload(list, state);
        }

        static IEnumerator Reload(RectTransform list, Text state) {
            var app = App.Instance;
            ApiResult me = null;
            yield return Net.Get("/me", r => me = r);
            if (me != null && me.Success) {
                try { UserData u = JsonUtility.FromJson<UserData>(me.Data); if (u != null) { Store.SetUser(u); UI.SetCoins(u.coins); } } catch (Exception) { }
            }
            ApiResult ev = null;
            yield return Net.Get("/events", r => ev = r);
            if (app == null) yield break;
            if (ev != null && ev.Success) {
                EventList parsed = null;
                try { parsed = JsonUtility.FromJson<EventList>(Net.WrapArray(Net.AsArray(ev.Data))); } catch (Exception) { parsed = null; }
                if (parsed != null && parsed.items != null) {
                    Render(list, parsed.items, state);
                    state.gameObject.SetActive(parsed.items.Length == 0);
                    if (parsed.items.Length == 0) state.text = "暂时没有进行中的活动，过几天再来看看";
                }
            }
        }
    }
}
