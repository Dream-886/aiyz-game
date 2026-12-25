using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace SweetOnline {
    /// <summary> 登录 / 注册页（蛋仔糖果风）：左品牌 + 蛋仔吉祥物；右白色圆角登录卡。登录/注册超时 25 秒。 </summary>
    public static class LoginScreen {
        static bool registered;
        static bool registerMode;
        static string lastUsername = "";

        public static void Register() {
            if (registered) return;
            registered = true;
            App.Screens["Login"] = Build;
        }

        static void Build(RectTransform root) {
            float W = App.W, H = App.H, L = App.Left, R = App.Right;

            UiKit.CandyBackground(root, Theme.Sky1, Theme.Sky2);

            // ---------- 左侧品牌区 ----------
            UiKit.Pill(root, L + 4f, 62f, 148f, 42f, "SweetLink", Color.white, Theme.Pink2, 18);
            UiKit.Sticker(root, "甜蜜联机", L - 4f, 116f, 720f, 132f, 92, Theme.Pink2, Color.white, 6, TextAnchor.MiddleLeft);
            UiKit.Label(root, "两个人一起玩，一起制造回忆", L + 6f, 258f, 640f, 38f, 26, Theme.Ink, TextAnchor.MiddleLeft, true);

            // 玩法小胶囊
            string[] chips = { "躲猫猫", "枪战", "酷跑", "闯关", "迷宫解密" };
            float[] chipW = { 112f, 92f, 92f, 92f, 126f };
            float chipX = L + 4f;
            for (int i = 0; i < chips.Length; i++) {
                UiKit.Pill(root, chipX, 318f, chipW[i], 38f, chips[i], Theme.WithAlpha(Color.white, 0.92f), Theme.Ink, 16);
                chipX += chipW[i] + 10f;
            }

            // 蛋仔吉祥物 + 糖果舞台
            UiKit.Circle(root, L + 40f, 470f, 420f, Theme.WithAlpha(Color.white, 0.5f), Color.clear, 0);
            UiKit.Circle(root, L + 130f, 540f, 260f, Theme.WithAlpha(Theme.Pink, 0.18f), Color.clear, 0);
            UiKit.EggMascot(root, L + 90f, 424f, 190f, 220f, Theme.Yellow, true);
            UiKit.EggMascot(root, L + 270f, 478f, 130f, 152f, Theme.Pink, false);
            UiKit.EggMascot(root, L + 398f, 462f, 140f, 162f, Theme.Blue, false);

            // ---------- 右侧白色登录卡 ----------
            float pw = 470f, px = W - R - 96f - pw;
            float pfh = registerMode ? 612f : 512f;
            float py = Mathf.Max(40f, (H - pfh) / 2f - 10f);
            var card = UiKit.Card(root, px, py, pw, pfh, 34);
            float fx = 44f, fw = pw - 88f;

            UiKit.Label(card.transform, registerMode ? "创建账号" : "欢迎回来", fx, 30f, fw, 54f, 40, Theme.Pink2, TextAnchor.MiddleLeft, true);
            UiKit.Label(card.transform, registerMode ? "加入甜蜜联机，和朋友一起玩" : "登录后继续你的游戏旅程", fx + 2f, 86f, fw, 28f, 18, Theme.InkSecondary, TextAnchor.MiddleLeft);

            float fy = 134f;
            UiKit.Label(card.transform, "账号", fx, fy, fw, 24f, 18, Theme.InkSecondary, TextAnchor.MiddleLeft, true);
            var user = UiKit.Input(card.transform, "输入账号", fx, fy + 28f, fw, 58f, false, 20, 20);
            if (!string.IsNullOrEmpty(lastUsername)) user.text = lastUsername;
            fy += 102f;

            UiKit.Label(card.transform, "密码", fx, fy, fw, 24f, 18, Theme.InkSecondary, TextAnchor.MiddleLeft, true);
            var pass = UiKit.Input(card.transform, "输入密码", fx, fy + 28f, fw, 58f, true, 64, 20);
            fy += 102f;

            InputField nick = null;
            if (registerMode) {
                UiKit.Label(card.transform, "昵称", fx, fy, fw, 24f, 18, Theme.InkSecondary, TextAnchor.MiddleLeft, true);
                nick = UiKit.Input(card.transform, "输入游戏昵称", fx, fy + 28f, fw, 58f, false, 16, 20);
                fy += 102f;
            }

            var status = UiKit.Label(card.transform, "", fx, fy + 2f, fw, 26f, 16, Theme.Pink2, TextAnchor.MiddleLeft, true);
            Button submit = null;
            submit = UiKit.CandyButton(card.transform, registerMode ? "注册并进入" : "开始游戏", fx, fy + 38f, fw, 72f, () => {
                App.Instance.StartCoroutine(Submit(registerMode, user, pass, nick, submit, status));
            }, Theme.Yellow, Theme.YellowShade, Theme.AmberDeep, 28);

            UiKit.TextButton(card.transform, registerMode ? "已有账号？去登录" : "还没有账号？去注册", fx, fy + 128f, fw, 30f, () => {
                lastUsername = UiKit.InputText(user); registerMode = !registerMode; App.Instance.Show("Login");
            }, 18, Theme.Pink2);

            UiKit.Label(root, "v" + Application.version, L + 4f, H - 40f, 180f, 26f, 15, Theme.InkSecondary, TextAnchor.MiddleLeft, true);
        }

        static IEnumerator Submit(bool isRegister, InputField user, InputField pass, InputField nick, Button submit, Text status) {
            var app = App.Instance;
            string username = UiKit.InputText(user).Trim();
            string password = UiKit.InputText(pass);
            string nickname = nick == null ? "" : UiKit.InputText(nick).Trim();
            lastUsername = username;

            if (username.Length < 3 || username.Length > 20) { SetStatus(status, "用户名需 3-20 位"); yield break; }
            if (password.Length < 6 || password.Length > 64) { SetStatus(status, "密码需 6-64 位"); yield break; }
            if (isRegister && nickname.Length > 16) { SetStatus(status, "昵称需 1-16 个字符"); yield break; }

            if (submit != null) submit.interactable = false;
            SetStatus(status, "正在连接服务器…");
            ApiResult result = null;
            if (isRegister) {
                string body = "{\"username\":" + Net.Quote(username) + ",\"password\":" + Net.Quote(password) + ",\"nickname\":" + Net.Quote(nickname) + "}";
                yield return Net.PostAuth("/auth/register", body, r => result = r);
            } else {
                string body = "{\"username\":" + Net.Quote(username) + ",\"password\":" + Net.Quote(password) + "}";
                yield return Net.PostAuth("/auth/login", body, r => result = r);
            }
            if (app == null) yield break;
            if (submit != null) submit.interactable = true;

            if (result == null || !result.Success) {
                string msg = result != null ? result.Message : "请求失败，请稍后再试";
                if (result != null && result.Code == "invalid_username") msg = "用户名需 3-20 位字母、数字或下划线";
                else if (result != null && result.Code == "invalid_password") msg = "密码需 6-64 位";
                else if (result != null && result.Code == "invalid_nickname") msg = "昵称需 1-16 个字符";
                SetStatus(status, msg);
                app.Toast(msg);
                yield break;
            }
            UserToken box = null;
            try { box = JsonUtility.FromJson<UserToken>(result.Data); } catch (Exception) { box = null; }
            if (box == null || string.IsNullOrEmpty(box.token) || box.user == null) {
                SetStatus(status, "登录返回数据异常，请稍后再试");
                yield break;
            }
            Store.SignIn(box);
            app.Show("Lobby");
        }

        static void SetStatus(Text status, string text) {
            if (status != null) status.text = text ?? "";
        }
    }
}
