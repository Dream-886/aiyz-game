using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace SweetOnline {
    /// <summary> 启动动画：蛋仔吉祥物 + 贴纸标题 + 进度条，约 2.6 秒后自动判定登录态。蛋仔糖果风。 </summary>
    public static class IntroScreen {
        static bool registered;

        public static void Register() {
            if (registered) return;
            registered = true;
            App.Screens["Intro"] = Build;
        }

        static void Build(RectTransform root) {
            var app = App.Instance;
            float W = App.W, H = App.H, cx = W / 2f;

            UiKit.CandyBackground(root, Theme.Sky1, Theme.Sky2);

            // 中间蛋仔舞台
            UiKit.Circle(root, cx - 210f, 330f, 420f, Theme.WithAlpha(Color.white, 0.55f), Color.clear, 0);
            UiKit.EggMascot(root, cx - 250f, 196f, 120f, 140f, Theme.Pink, false);
            UiKit.EggMascot(root, cx + 130f, 180f, 130f, 150f, Theme.Blue, false);
            var bigEgg = UiKit.EggMascot(root, cx - 135f, 70f, 270f, 310f, Theme.Yellow, true);

            var title = UiKit.Sticker(root, "甜蜜联机", cx - 400f, 392f, 800f, 120f, 92, Theme.Pink2, Color.white, 6);
            var sub = UiKit.Label(root, "SweetLink · 两个人一起玩，一起制造回忆", cx - 400f, 520f, 800f, 36f, 24, Theme.Ink, TextAnchor.MiddleCenter, true);

            // 进度条
            var track = UiKit.Panel(root, cx - 220f, 584f, 440f, 18f, Color.white, Color.white, 9, 2);
            const float trackW = 440f;
            var bar = UiKit.Panel(track.transform, 3f, 3f, 4f, 12f, Theme.Yellow, Theme.Yellow, 6, 0);
            UiKit.Label(root, "v" + Application.version, cx - 100f, H - 44f, 200f, 28f, 16, Theme.InkSecondary, TextAnchor.MiddleCenter, true);

            app.StartCoroutine(Animate(app, title, sub, bigEgg, bar, trackW - 6f));
            app.StartCoroutine(AfterIntro(app));
        }

        static IEnumerator Animate(App app, Text title, Text sub, RectTransform egg, UnityEngine.UI.Image bar, float fullWidth) {
            float dur = 2.4f, t = 0f;
            int lastPct = -1;
            while (t < dur && app != null && title != null && bar != null) {
                t += Time.deltaTime;
                float p = Mathf.Clamp01(t / dur);
                float eased = 1f - Mathf.Pow(1f - p, 2.2f);
                bar.rectTransform.sizeDelta = new Vector2(Mathf.Max(4f, fullWidth * eased), 12f);
                float a = Mathf.Clamp01(t / 0.35f) * (0.8f + 0.2f * Mathf.Sin(t * 3.2f));
                title.color = new Color(Theme.Pink2.r, Theme.Pink2.g, Theme.Pink2.b, a);
                if (egg != null) egg.localScale = Vector3.one * (1f + 0.04f * Mathf.Sin(t * 4.2f));
                int pct = Mathf.FloorToInt(p * 100f);
                if (pct != lastPct) {
                    lastPct = pct;
                    sub.text = "正在准备房间… " + pct + "%";
                }
                yield return null;
            }
            if (bar != null) bar.rectTransform.sizeDelta = new Vector2(fullWidth, 12f);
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
