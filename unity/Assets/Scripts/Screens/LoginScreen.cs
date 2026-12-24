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

            // ---------- 左侧品牌区 ----------
            float lx = App.Left + 10f;
            UiKit.Panel(root, lx, 150f, 620f, 420f, Theme.WithAlpha(Theme.Panel, 0.9f), Theme.Line, 28, 2);
            UiKit.Circle(root, lx + 40f, 190f, 140f, Theme.PanelRaised, Theme.Gold, 3);
            UiKit.Label(root, "♡", lx + 40f, 190f, 140f, 140f, 84, Theme.GoldBright, TextAnchor.MiddleCenter, true);
            UiKit.Label(root, "甜蜜联机", lx + 210f, 200f, 380f, 80f, 60, Theme.GoldBright, TextAnchor.MiddleLeft, true);
            UiKit.Label(root, "SweetLink · 3D 联机", lx + 214f, 280f, 380f, 36f, 22, Theme.InkSecondary);
            UiKit.Label(root, "躲猫猫 · 枪战 · 酷跑 · 闯关 · 迷宫解密", lx + 44f, 370f, 540f, 36f, 22, Theme.Ink);
            UiKit.Label(root, "和朋友们直接连到服务器，不在同一 WiFi 也能一起玩。", lx + 44f, 420f, 540f, 60f, 18, Theme.InkSecondary);
            UiKit.Label(root, "账号只用于本游戏，记住用户名和密码即可。", lx + 44f, 490f, 540f, 30f, 16, Theme.InkTertiary);

            // ---------- 右侧表单 ----------
            float pw = 520f, px = W - App.Right - pw;
            UiKit.Panel(root, px, 70f, pw, 590f, Theme.Panel, Theme.Line, 28, 2);

            UiKit.Label(root, registerMode ? "注册新账号" : "登录", px + 44f, 98f, pw - 88f, 56f, 36, Theme.Ink, TextAnchor.MiddleLeft, true);
            UiKit.Label(root, registerMode ? "用户名 3-20 位字母数字下划线，密码 6-64 位" : "使用你的账号登录", px + 44f, 152f, pw - 88f, 30f, 18, Theme.InkSecondary);

            float fx = px + 44f, fw = pw - 88f;
            float y = 200f;
            UiKit.Label(root, "用户名", fx, y, 200f, 24f, 18, Theme.InkSecondary);
            var user = UiKit.Input(root, "3-20 位字母 / 数字 / 下划线", fx, y + 28f, fw, 60f, false, 20);
            if (!string.IsNullOrEmpty(lastUsername)) user.text = lastUsername;
            y = 300f;
            UiKit.Label(root, "密码", fx, y, 200f, 24f, 18, Theme.InkSecondary);
            var pass = UiKit.Input(root, "6-64 位", fx, y + 28f, fw, 60f, true, 64);
            y = 400f;
            InputField nick = null;
            if (registerMode) {
                UiKit.Label(root, "昵称（1-16 个字符，可选，默认同用户名）", fx, y, fw, 24f, 18, Theme.InkSecondary);
                nick = UiKit.Input(root, "怎么称呼你", fx, y + 28f, fw, 60f, false, 16);
            }

            var status = UiKit.Label(root, "", fx, 512f, fw, 28f, 18, Theme.GoldBright, TextAnchor.MiddleLeft);
            Button submit = null;
            submit = UiKit.Button(root, registerMode ? "注册并进入大厅" : "登 录", fx, 548f, fw, 68f, () => {
                App.Instance.StartCoroutine(Submit(registerMode, user, pass, nick, submit, status));
            }, true, 26);

            UiKit.TextButton(root, registerMode ? "已有账号？去登录" : "还没有账号？去注册", px + 44f, 622f, pw - 88f, 34f, () => {
                lastUsername = UiKit.InputText(user);
                registerMode = !registerMode;
                App.Instance.Show("Login");
            }, 18, Theme.GoldLight);

            UiKit.Label(root, "v" + Application.version, App.Left, H - 40f, 200f, 26f, 16, Theme.InkTertiary);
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
