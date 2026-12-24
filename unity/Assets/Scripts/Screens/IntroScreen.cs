using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace SweetOnline {
    /// <summary> 启动动画：品牌字 + 副标题 + 进度条，约 2.6 秒后自动判定登录态。 </summary>
    public static class IntroScreen {
        static bool registered;

        public static void Register() {
            if (registered) return;
            registered = true;
            App.Screens["Intro"] = Build;
        }

        static void Build(RectTransform root) {
            var app = App.Instance;
            float W = App.W, cx = W / 2f;

            // 背景装饰：中心大圆 + 细环
            UiKit.Circle(root, cx - 330f, 360f - 330f, 660f, Theme.WithAlpha(Theme.Panel, 0.9f), Theme.WithAlpha(Theme.Line, 0.45f), 2);
            UiKit.Circle(root, cx - 170f, 360f - 170f, 340f, Theme.WithAlpha(Theme.PanelRaised, 0.9f), Theme.Gold, 3);

            var logo = UiKit.Label(root, "♡", cx - 80f, 360f - 90f, 160f, 180f, 120, Theme.GoldBright, TextAnchor.MiddleCenter, true);
            logo.raycastTarget = false;

            var title = UiKit.Label(root, "甜蜜联机", cx - 500f, 250f, 1000f, 110f, 84, Theme.GoldBright, TextAnchor.MiddleCenter, true);
            var sub = UiKit.Label(root, "SweetLink · 两个人一起玩，一起制造回忆", cx - 500f, 372f, 1000f, 40f, 24, Theme.InkSecondary, TextAnchor.MiddleCenter);

            // 进度条
            var track = UiKit.Panel(root, cx - 200f, 486f, 400f, 10f, Theme.PanelRaised, Theme.Line, 5, 1);
            const float trackW = 400f;
            var bar = UiKit.Image(track.transform, "Bar", 2f, 2f, 0f, 6f, Theme.Gold);
            UiKit.Label(root, "v" + Application.version, cx - 100f, 676f - 40f, 200f, 28f, 16, Theme.InkTertiary, TextAnchor.MiddleCenter);

            // 进度条动画（aria: 用缩放/宽度模拟）
            app.StartCoroutine(Animate(app, title, sub, logo, bar, trackW - 4f));
            app.StartCoroutine(AfterIntro(app));
        }

        static IEnumerator Animate(App app, Text title, Text sub, Text logo, UnityEngine.UI.Image bar, float fullWidth) {
            float dur = 2.4f, t = 0f;
            int lastPct = -1;
            while (t < dur && app != null && title != null && bar != null) {
                t += Time.deltaTime;
                float p = Mathf.Clamp01(t / dur);
                float eased = 1f - Mathf.Pow(1f - p, 2.2f);
                bar.rectTransform.sizeDelta = new Vector2(fullWidth * eased, 6f);
                float a = Mathf.Clamp01(t / 0.35f) * (0.75f + 0.25f * Mathf.Sin(t * 3.2f));
                title.color = new Color(Theme.GoldBright.r, Theme.GoldBright.g, Theme.GoldBright.b, a);
                logo.rectTransform.localScale = Vector3.one * (1f + 0.06f * Mathf.Sin(t * 3.2f));
                int pct = Mathf.FloorToInt(p * 100f);
                if (pct != lastPct) {
                    lastPct = pct;
                    sub.text = "正在准备房间… " + pct + "%";
                }
                yield return null;
            }
            if (bar != null) bar.rectTransform.sizeDelta = new Vector2(fullWidth, 6f);
        }

        static IEnumerator AfterIntro(App app) {
            yield return new WaitForSeconds(2.6f);
            if (app == null) yield break;
            if (!Store.IsAuthenticated) { app.Show("Login"); yield break; }

            // 有 token：先验证（/me 带 25s 冷启动超时要求），成功进大厅，失败清 token 回登录
            ApiResult result = null;
            yield return Net.GetAuth("/me", r => result = r);
            if (app == null) yield break;
            if (result != null && result.Success && !string.IsNullOrEmpty(result.Data)) {
                UserData user = null;
                try { user = JsonUtility.FromJson<UserData>(result.Data); } catch (Exception) { user = null; }
                if (user != null) {
                    Store.SetUser(user);
                    app.Show("Lobby");
                    yield break;
                }
            }
            if (result != null && result.Code == "network_error") {
                // 网络问题不清 token，回到登录页让用户重试
                app.Show("Login");
                app.Toast("无法验证登录状态，请检查网络后重新登录");
                yield break;
            }
            Store.ClearSession();
            app.Show("Login");
        }
    }
}
