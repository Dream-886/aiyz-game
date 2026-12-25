using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace SweetOnline {
    /// <summary> 我的（蛋仔糖果风）：左白色资料卡（头像/昵称/战绩/退出登录），右白色编辑卡（改昵称与 9 选头像）。 </summary>
    public static class ProfileScreen {
        static bool registered;

        public static void Register() {
            if (registered) return;
            registered = true;
            App.Screens["Profile"] = Build;
        }

        static void Build(RectTransform root) {
            float W = App.W, L = App.Left, R = App.Right;
            UserData user = Store.User ?? new UserData { nickname = "玩家", username = "player", avatar = "avatar_1", level = 1 };

            UiKit.CandyBackground(root, Theme.SkyTop, Theme.SkyBottom);
            UI.Header(root, "我的", user.coins.ToString(), () => App.Instance.Show("Lobby"));

            // ---------- 左：资料卡 ----------
            float lw = 500f, lx = L, ly = 92f, lh = 600f;
            var cardL = UiKit.Card(root, lx, ly, lw, lh, 30);
            UiKit.Avatar(cardL.transform, (lw - 128f) / 2f, 30f, 128f, user, Theme.Pink, 4);
            UiKit.Label(cardL.transform, Store.DisplayName, 16f, 172f, lw - 32f, 46f, 30, Theme.Ink, TextAnchor.MiddleCenter, true);
            UiKit.Label(cardL.transform, "@" + user.username, 16f, 218f, lw - 32f, 26f, 18, Theme.InkSecondary, TextAnchor.MiddleCenter);
            UiKit.Label(cardL.transform, "玩家编号 " + user.id + "  ·  注册于 " + ShortDate(user.createdAt), 16f, 246f, lw - 32f, 24f, 14, Theme.InkTertiary, TextAnchor.MiddleCenter);

            float sy = 292f, sw = (lw - 32f - 36f) / 4f, sgap = 12f;
            Stat(cardL.transform, 16f, sy, sw, "等级", "Lv." + Mathf.Max(1, user.level));
            Stat(cardL.transform, 16f + (sw + sgap), sy, sw, "场次", user.matches.ToString());
            Stat(cardL.transform, 16f + (sw + sgap) * 2f, sy, sw, "胜场", user.wins.ToString());
            Stat(cardL.transform, 16f + (sw + sgap) * 3f, sy, sw, "经验", user.exp.ToString());

            // 退出登录（从大厅移到这里）
            Button logout = UiKit.Button(cardL.transform, "退出登录", 40f, lh - 96f, lw - 80f, 58f, null, false, 22);
            logout.onClick.AddListener(() => App.Instance.StartCoroutine(Logout(logout)));

            // ---------- 右：编辑区 ----------
            float rx = lx + lw + 24f, rw = W - R - rx;
            var cardR = UiKit.Card(root, rx, ly, rw, lh, 30);
            UiKit.Label(cardR.transform, "修改资料", 36f, 24f, rw - 72f, 44f, 28, Theme.Pink2, TextAnchor.MiddleLeft, true);

            UiKit.Label(cardR.transform, "昵称（1-16 个字符）", 36f, 84f, rw - 72f, 24f, 17, Theme.InkSecondary, TextAnchor.MiddleLeft, true);
            var nick = UiKit.Input(cardR.transform, "输入新昵称", 36f, 114f, 520f, 58f, false, 16, 20);
            nick.text = user.nickname ?? "";

            UiKit.Label(cardR.transform, "头像", 36f, 192f, rw - 72f, 24f, 17, Theme.InkSecondary, TextAnchor.MiddleLeft, true);
            int current = ParseAvatar(user.avatar);
            int[] chosen = { current };
            float cell = 60f, cgap = 10f, ax = 36f, ay = 224f;
            var marks = new CanvasGroup[9];
            for (int i = 1; i <= 9; i++) {
                int idx = i;
                float x = ax + ((i - 1) % 9) * (cell + cgap);
                var holder = UiKit.Node(cardR.transform, "AvatarOption" + i, x, ay, cell, cell);
                var ring = UiKit.Panel(holder, 0f, 0f, cell, cell, Color.clear, Theme.Pink2, (int)(cell / 2f), 4);
                ring.raycastTarget = false;
                var cg = ring.gameObject.AddComponent<CanvasGroup>();
                cg.alpha = (i == current) ? 1f : 0f;
                marks[i - 1] = cg;
                var tmp = new UserData { avatar = "avatar_" + i, nickname = Store.DisplayName };
                var pic = UiKit.Avatar(holder, 4f, 4f, cell - 8f, tmp, Theme.Line, 2);
                pic.raycastTarget = false;
                foreach (Transform child in pic.transform) child.SetAsFirstSibling();
                pic.transform.SetSiblingIndex(1);
                var hit = UiKit.ImageStretch(holder, "Hit", new Color(0f, 0f, 0f, 0f));
                hit.raycastTarget = true;
                var uv = holder.gameObject.AddComponent<Button>();
                uv.targetGraphic = hit;
                uv.transition = Selectable.Transition.None;
                uv.navigation = new Navigation { mode = Navigation.Mode.None };
                uv.onClick.AddListener(() => {
                    chosen[0] = idx;
                    for (int k = 0; k < 9; k++) marks[k].alpha = (k + 1 == idx) ? 1f : 0f;
                });
            }

            var status = UiKit.Label(cardR.transform, "", 36f, 320f, rw - 72f, 28f, 17, Theme.Pink2, TextAnchor.MiddleLeft, true);
            Button save = null;
            save = UiKit.CandyButton(cardR.transform, "保存资料", 36f, 372f, 420f, 66f, () => {
                App.Instance.StartCoroutine(Save(nick, () => "avatar_" + chosen[0], save, status));
            }, Theme.Yellow, Theme.YellowShade, Theme.AmberDeep, 26);
        }

        static void Stat(Transform parent, float x, float y, float w, string label, string value) {
            var p = UiKit.Panel(parent, x, y, w, 86f, Theme.Cream, Theme.Line, 18, 2);
            UiKit.Label(p.transform, value, 0f, 8f, w, 38f, 24, Theme.Pink2, TextAnchor.MiddleCenter, true);
            UiKit.Label(p.transform, label, 0f, 50f, w, 24f, 14, Theme.InkSecondary, TextAnchor.MiddleCenter, true);
        }

        static int ParseAvatar(string avatar) {
            int n = 1;
            if (!string.IsNullOrEmpty(avatar)) int.TryParse(avatar.Replace("avatar_", ""), out n);
            return Mathf.Clamp(n, 1, 9);
        }

        static string ShortDate(string iso) {
            if (string.IsNullOrEmpty(iso)) return "-";
            DateTime t;
            if (DateTime.TryParse(iso, null, System.Globalization.DateTimeStyles.AdjustToUniversal | System.Globalization.DateTimeStyles.AssumeUniversal, out t)) {
                return t.ToLocalTime().ToString("yyyy-MM-dd");
            }
            int idx = iso.IndexOf('T');
            return idx > 0 ? iso.Substring(0, idx) : iso;
        }

        static IEnumerator Save(InputField nickField, Func<string> avatarGetter, Button save, Text status) {
            var app = App.Instance;
            string nick = UiKit.InputText(nickField).Trim();
            string avatar = avatarGetter();
            if (nick.Length < 1 || nick.Length > 16) { status.text = "昵称需 1-16 个字符"; app.Toast("昵称需 1-16 个字符"); yield break; }
            if (save != null) save.interactable = false;
            status.text = "正在保存…";
            string body = "{\"nickname\":" + Net.Quote(nick) + ",\"avatar\":" + Net.Quote(avatar) + "}";
            ApiResult result = null;
            yield return Net.Post("/me/profile", body, r => result = r);
            if (app == null) yield break;
            if (save != null) save.interactable = true;
            if (result == null || !result.Success) {
                string msg = result != null ? result.Message : "保存失败";
                status.text = msg;
                app.Toast(msg);
                yield break;
            }
            UserData user = null;
            try { user = JsonUtility.FromJson<UserData>(result.Data); } catch (Exception) { user = null; }
            if (user != null) {
                Store.SetUser(user);
                app.Toast("资料已更新");
                app.Show("Profile");
            } else {
                status.text = "返回数据异常";
            }
        }

        static IEnumerator Logout(Button btn) {
            var app = App.Instance;
            if (btn != null) btn.interactable = false;
            var label = btn != null ? btn.GetComponentInChildren<Text>() : null;
            if (label != null) label.text = "正在退出…";
            ApiResult result = null;
            yield return Net.Post("/auth/logout", "{}", r => result = r);
            if (app == null) yield break;
            Store.ClearSession();
            app.Show("Login");
        }
    }
}
