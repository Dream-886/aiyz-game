using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace SweetOnline {
    /// <summary> 登录 / 注册页。左：品牌展示；右：表单卡片。登录/注册超时 25 秒。 </summary>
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
            float W = App.W, H = App.H;
            // 全屏手游背景：深海蓝底 + 金色光晕，避免网页式白卡堆叠。
            UiKit.Image(root, "DeepBg", 0f, 0f, W, H, Theme.Background);
            var glow = UiKit.Image(root, "GoldGlow", 80f, 80f, 760f, 560f, Theme.WithAlpha(Theme.Gold, 0.12f));
            glow.sprite = Tex.Glow; glow.type = UnityEngine.UI.Image.Type.Simple;
            var shade = UiKit.Image(root, "Shade", 0f, 0f, W, H, Theme.WithAlpha(Theme.Background, 0.25f));

            // 左侧品牌区，像游戏启动页而不是说明文档。
            float lx = App.Left + 56f;
            UiKit.Label(root, "SWEETLINK", lx, 58f, 300f, 28f, 16, Theme.Gold, TextAnchor.MiddleLeft, true);
            UiKit.Circle(root, lx, 142f, 112f, Theme.Gold, Theme.GoldBright, 3);
            UiKit.Label(root, "♡", lx, 142f, 112f, 112f, 68, Theme.Background, TextAnchor.MiddleCenter, true);
            UiKit.Label(root, "甜蜜联机", lx, 286f, 610f, 82f, 62, Theme.GoldBright, TextAnchor.MiddleLeft, true);
            UiKit.Label(root, "两个人一起玩，一起制造回忆", lx + 4f, 372f, 520f, 34f, 22, Theme.Ink);
            UiKit.Label(root, "躲猫猫 · 枪战 · 酷跑 · 闯关 · 迷宫解密", lx + 4f, 430f, 560f, 30f, 17, Theme.InkSecondary);
            UiKit.Label(root, "和朋友一起进入同一个游戏世界", lx + 4f, 476f, 500f, 30f, 16, Theme.InkTertiary);

            // 右侧轻玻璃登录面板，紧凑、聚焦、带手游 CTA。
            float pw = 430f, px = W - App.Right - 132f - pw;
            UiKit.Panel(root, px, 76f, pw, registerMode ? 566f : 510f, Theme.WithAlpha(Theme.Panel, 0.94f), Theme.Line, 24, 2);
            UiKit.Label(root, registerMode ? "创建账号" : "欢迎回来", px + 38f, 112f, pw - 76f, 48f, 34, Theme.Ink, TextAnchor.MiddleLeft, true);
            UiKit.Label(root, registerMode ? "加入甜蜜联机，和朋友一起玩" : "登录后继续你的游戏旅程", px + 40f, 164f, pw - 80f, 28f, 17, Theme.InkSecondary);
            float fx = px + 38f, fw = pw - 76f;
            float y = 222f;
            UiKit.Label(root, "账号", fx, y, fw, 22f, 15, Theme.InkTertiary);
            var user = UiKit.Input(root, "输入账号", fx, y + 26f, fw, 58f, false, 20, 20);
            if (!string.IsNullOrEmpty(lastUsername)) user.text = lastUsername;
            y = 316f;
            UiKit.Label(root, "密码", fx, y, fw, 22f, 15, Theme.InkTertiary);
            var pass = UiKit.Input(root, "输入密码", fx, y + 26f, fw, 58f, true, 64, 20);
            y = 410f;
            InputField nick = null;
            if (registerMode) {
                UiKit.Label(root, "昵称", fx, y, fw, 22f, 15, Theme.InkTertiary);
                nick = UiKit.Input(root, "输入游戏昵称", fx, y + 26f, fw, 58f, false, 16, 20);
                y = 492f;
            }
            var status = UiKit.Label(root, "", fx, y, fw, 24f, 15, Theme.GoldBright, TextAnchor.MiddleLeft);
            float buttonY = y + 34f;
            Button submit = null;
            submit = UiKit.Button(root, registerMode ? "注册并进入" : "登 录", fx, buttonY, fw, 64f, () => {
                App.Instance.StartCoroutine(Submit(registerMode, user, pass, nick, submit, status));
            }, true, 24);
            UiKit.TextButton(root, registerMode ? "已有账号？去登录" : "还没有账号？去注册", fx, buttonY + 76f, fw, 28f, () => {
                lastUsername = UiKit.InputText(user); registerMode = !registerMode; App.Instance.Show("Login");
            }, 16, Theme.GoldLight);
            UiKit.Label(root, "v" + Application.version, App.Left, H - 38f, 180f, 24f, 15, Theme.InkTertiary);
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
