using System;
using UnityEngine;

namespace SweetOnline {
    [Serializable]
    public class UserData {
        public int id;
        public string username;
        public string nickname;
        public string avatar;
        public int coins;
        public int level;
        public int exp;
        public int wins;
        public int matches;
        public string createdAt;
    }

    [Serializable]
    public class UserToken {
        public string token;
        public UserData user;
    }

    [Serializable]
    public class ConfigData {
        public string minVersion;
        public bool maintenance;
        public string notice;
        public ModeData[] modes;
    }

    [Serializable]
    public class ModeData {
        public string id;
        public string name;
        public bool enabled;
        public int players;
    }

    [Serializable]
    public class CheckinDay {
        public int day;
        public int reward;
    }

    [Serializable]
    public class CheckinData {
        public bool canCheckin;
        public int streak;
        public int todayIndex;
        public CheckinDay[] days;
    }

    [Serializable]
    public class CheckinResult {
        public int reward;
        public int coins;
        public int streak;
        public int todayIndex;
    }

    [Serializable]
    public class ShopItem {
        public int id;
        public string type;
        public string name;
        public string desc;
        public int price;
        public string icon;
        public bool owned;
    }

    [Serializable]
    public class ShopList {
        public ShopItem[] items;
    }

    [Serializable]
    public class BuyResult {
        public int coins;
        public int[] owned;
    }

    [Serializable]
    public class EventData {
        public int id;
        public string title;
        public string desc;
        public string startAt;
        public string endAt;
        public string rule;
        public int progress;
        public int target;
        public int reward;
        public string rewardType;
        public bool claimed;
    }

    [Serializable]
    public class EventList {
        public EventData[] items;
    }

    [Serializable]
    public class ClaimResult {
        public int reward;
        public int coins;
    }

    /// <summary> 全局状态：token/用户/配置，以及构建 UI 时要用的参考宽度、安全区。 </summary>
    public static class Store {
        const string TokenKey = "sweet_token";

        public static string Token { get { return PlayerPrefs.GetString(TokenKey, ""); } }
        public static UserData User { get; private set; }
        public static ConfigData Config { get; private set; }
        public static bool IsAuthenticated { get { return !string.IsNullOrEmpty(Token); } }

        public static void SetToken(string token) { PlayerPrefs.SetString(TokenKey, token ?? ""); PlayerPrefs.Save(); }
        public static void SetUser(UserData user) { User = user; }
        public static void SetConfig(ConfigData config) { Config = config; }
        public static void ClearSession() {
            PlayerPrefs.DeleteKey(TokenKey);
            PlayerPrefs.Save();
            User = null;
        }

        /// <summary> 登录/注册成功：保存 token 与用户。 </summary>
        public static void SignIn(UserToken box) {
            SetToken(box.token);
            SetUser(box.user);
        }

        /// <summary> 昵称（空则回退用户名，再回退"玩家"）。 </summary>
        public static string DisplayName {
            get {
                if (User != null) {
                    if (!string.IsNullOrEmpty(User.nickname)) return User.nickname;
                    if (!string.IsNullOrEmpty(User.username)) return User.username;
                }
                return "玩家";
            }
        }

        /// <summary> 构建 UI 时的画布宽度：横屏 1536~1624 按实际屏宽（16:9~19.5:9），其余按 1624x720 参考。高度固定 720。 </summary>
        public static float Width {
            get {
                float aspect = Screen.height > 0 ? (float)Screen.width / Screen.height : 1624f / 720f;
                if (aspect >= 2.1f && aspect <= 2.35f) {
                    float w = 720f * aspect;
                    if (w > 1520f) return w;
                }
                return 1624f;
            }
        }

        /// <summary> 横屏刘海安全区（按 720 高度折算），布局元素贴边时要让开。 </summary>
        public static float SafeLeft { get { return SafeEdge(true); } }
        public static float SafeRight { get { return SafeEdge(false); } }
        public static float SafeTop { get { return SafeVertical(true); } }
        public static float SafeBottom { get { return SafeVertical(false); } }

        static float SafeEdge(bool left) {
            if (Screen.width <= 0) return 0f;
            Rect safe = Screen.safeArea;
            float w = Screen.width;
            float px = left ? safe.xMin : (w - safe.xMax);
            return Mathf.Max(0f, px / w * Width - (left ? 32f : 20f));
        }
        static float SafeVertical(bool top) {
            if (Screen.height <= 0) return 0f;
            Rect safe = Screen.safeArea;
            float h = Screen.height;
            float px = top ? (h - safe.yMax) : safe.yMin;
            return Mathf.Max(0f, px / h * 720f - (top ? 0f : 8f));
        }
    }
}
