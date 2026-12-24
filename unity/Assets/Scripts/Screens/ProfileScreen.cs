using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace SweetOnline {
    /// <summary> 我的：展示账号资料与战绩，可改昵称与头像编号（avatar_1..avatar_9）。 </summary>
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
            UI.Header(root, "我的", user.coins.ToString(), () => App.Instance.Show("Lobby"));

            // 左：资料卡
            float lw = 520f, lx = L, ly = 96f;
            UiKit.Panel(root, lx, ly, lw, 580f, Theme.WithAlpha(Theme.Panel, 0.95f), Theme.Line, 26, 2);
            UiKit.Avatar(root, lx + (lw - 140f) / 2f, ly + 34f, 140f, user, Theme.Gold, 3);
            UiKit.Label(root, Store.DisplayName, lx, ly + 192f, lw, 50f, 34, Theme.Ink, TextAnchor.MiddleCenter, true);
            UiKit.Label(root, "@" + user.username, lx, ly + 242f, lw, 30f, 18, Theme.InkSecondary, TextAnchor.MiddleCenter);
            UiKit.Label(root, "玩家编号 " + user.id, lx, ly + 272f, lw, 28f, 16, Theme.InkTertiary, TextAnchor.MiddleCenter);
            UiKit.Label(root, "注册于 " + ShortDate(user.createdAt), lx, ly + 300f, lw, 28f, 16, Theme.InkTertiary, TextAnchor.MiddleCenter);

            float sy = ly + 352f, sw = (lw - 80f) / 3f;
            Stat(root, lx + 20f, sy, sw, "等级", "Lv." + Mathf.Max(1, user.level));
            Stat(root, lx + 40f + sw, sy, sw, "场次", user.matches.ToString());
            Stat(root, lx + 60f + sw * 2f, sy, sw, "胜场", user.wins.ToString());

            // 右：编辑区
            float rx = lx + lw + 28f, rw = W - R - rx;
            UiKit.Panel(root, rx, 96f, rw, 580f, Theme.Panel, Theme.Line, 26, 2);
            UiKit.Label(root, "修改资料", rx + 36f, 122f, rw - 72f, 44f, 28, Theme.GoldBright, TextAnchor.MiddleLeft, true);

            UiKit.Label(root, "昵称（1-16 个字符）", rx + 36f, 186f, rw - 72f, 26f, 18, Theme.InkSecondary);
            var nick = UiKit.Input(root, "输入新昵称", rx + 36f, 220f, rw - 72f, 60f, false, 16);
            nick.text = user.nickname ?? "";

            UiKit.Label(root, "头像", rx + 36f, 300f, rw - 72f, 26f, 18, Theme.InkSecondary);
            int current = ParseAvatar(user.avatar);
            int[] chosen = { current };
            float cell = 78f, gap = 12f, ax = rx + 36f, ay = 334f;
            var marks = new Image[9];
            for (int i = 1; i <= 9; i++) {
                int idx = i;
                float x = ax + ((i - 1) % 9) * (cell + gap), y = ay;
                // 选中环画在头像外圈（九宫格描边，透明填充）；透明按钮叠在最上层负责点击
                var holder = UiKit.Node(root, "AvatarOption" + i, x, y, cell, cell);
                var ring = UiKit.Panel(holder, 0f, 0f, cell, cell, Color.clear, Theme.GoldBright, (int)(cell / 2f), 3);
                ring.raycastTarget = false;
                ring.gameObject.AddComponent<CanvasGroup>().alpha = (i == current) ? 1f : 0f;
                marks[i - 1] = ring;
                var hit = UiKit.ImageStretch(holder, "Hit", new Color(0f, 0f, 0f, 0f));
                hit.raycastTarget = true;
                var uv = holder.gameObject.AddComponent<Button>();
                uv.targetGraphic = hit;
                uv.transition = Selectable.Transition.None;
                uv.navigation = new Navigation { mode = Navigation.Mode.None };
                uv.onClick.AddListener(() => {
                    chosen[0] = idx;
                    for (int k = 0; k < 9; k++) marks[k].GetComponent<CanvasGroup>().alpha = (k + 1 == idx) ? 1f : 0f;
                });
                var tmp = new UserData { avatar = "avatar_" + i, nickname = Store.DisplayName };
                var pic = UiKit.Avatar(holder, 5f, 5f, cell - 10f, tmp, Theme.Line, 2);
                pic.raycastTarget = false;
                // 文本先加再挪到最后，保证画在环下面
                foreach (Transform child in pic.transform) child.SetAsFirstSibling();
                pic.transform.SetSiblingIndex(1);
            }

            var status = UiKit.Label(root, "", rx + 36f, 474f, rw - 72f, 30f, 18, Theme.GoldBright, TextAnchor.MiddleLeft);
            Button save = null;
            save = UiKit.Button(root, "保存资料", rx + 36f, 520f, rw - 72f, 64f, () => {
                App.Instance.StartCoroutine(Save(nick, () => "avatar_" + chosen[0], save, status));
            }, true, 24);

            UiKit.Label(root, "头像按编号显示为昵称首字圆标，改昵称后首字同步变化。", rx + 36f, 606f, rw - 72f, 30f, 16, Theme.InkTertiary);
        }

        static void Stat(RectTransform root, float x, float y, float w, string label, string value) {
            UiKit.Panel(root, x, y, w, 100f, Theme.WithAlpha(Theme.PanelRaised, 0.9f), Theme.Line, 16, 1);
            UiKit.Label(root, value, x, y + 10f, w, 46f, 30, Theme.GoldBright, TextAnchor.MiddleCenter, true);
            UiKit.Label(root, label, x, y + 58f, w, 26f, 16, Theme.InkSecondary, TextAnchor.MiddleCenter);
        }

        static int ParseAvatar(string avatar) {
            int n = 1;
            if (!string.IsNullOrEmpty(avatar)) int.TryParse(avatar.Replace("avatar_", ""), out n);
            return Mathf.Clamp(n, 1, 9);
        }

        static string ShortDate(string iso) {
            if (string.IsNullOrEmpty(iso)) return "-";
            // 服务端返回 ISO(UTC)：2026-12-24T01:00:00.000Z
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
    }
}
