using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace SweetOnline {
    public class App : MonoBehaviour {
        public static App Instance { get; private set; }
        Canvas canvas; GameObject screen;
        void Awake() { if (Instance != null && Instance != this) { Destroy(gameObject); return; } Instance = this; DontDestroyOnLoad(gameObject); Application.targetFrameRate = 60; canvas = UiKit.Canvas(); ShowIntro(); }
        void ShowIntro() { Clear(); var root = Root(); var title = UiKit.Label(root, "甜蜜联机", 56, Theme.GoldBright, true); title.alignment = TextAnchor.MiddleCenter; title.rectTransform.anchorMin = new Vector2(.2f,.52f); title.rectTransform.anchorMax = new Vector2(.8f,.68f); title.rectTransform.offsetMin = Vector2.zero; title.rectTransform.offsetMax = Vector2.zero; var sub = UiKit.Label(root, "两个人一起玩，一起制造回忆", 22, Theme.InkSecondary); sub.alignment = TextAnchor.MiddleCenter; sub.rectTransform.anchorMin = new Vector2(.2f,.42f); sub.rectTransform.anchorMax = new Vector2(.8f,.52f); sub.rectTransform.offsetMin = Vector2.zero; sub.rectTransform.offsetMax = Vector2.zero; StartCoroutine(IntroNext()); }
        IEnumerator IntroNext() { yield return new WaitForSeconds(2.6f); if (Store.IsAuthenticated) StartCoroutine(LoadMe(true)); else ShowLogin(); }
        void ShowLogin() { Clear(); var root = Root(); var title = UiKit.Label(root, "登录甜蜜联机", 36, Theme.Ink, true); title.rectTransform.anchoredPosition = new Vector2(0, 190); var user = UiKit.Input(root, "账号"); user.rectTransform.anchoredPosition = new Vector2(0, 80); var pass = UiKit.Input(root, "密码", true); pass.rectTransform.anchoredPosition = new Vector2(0, 0); var btn = UiKit.Button(root, "登录", new Vector2(420, 68), () => StartCoroutine(Login(user.text, pass.text))); btn.transform.localPosition = new Vector2(0, -100); }
        IEnumerator Login(string username, string password) { string json = "{\"username\":" + Net.Quote(username) + ",\"password\":" + Net.Quote(password) + "}"; string raw = null; string error = null; yield return Net.Post("/auth/login", json, x => raw = x, x => error = x); if (!string.IsNullOrEmpty(error)) { Debug.LogWarning(error); yield break; } string data = Net.ExtractData(raw); var box = JsonUtility.FromJson<UserToken>(data); if (box != null) { Store.SetToken(box.token); Store.SetUser(box.user); ShowLobby(); } }
        IEnumerator LoadMe(bool authenticated) { string raw = null; string error = null; yield return Net.Get("/me", x => raw = x, x => error = x); if (!string.IsNullOrEmpty(error)) { Store.ClearSession(); ShowLogin(); yield break; } Store.SetUser(JsonUtility.FromJson<UserData>(Net.ExtractData(raw))); ShowLobby(); }
        void ShowLobby() { Clear(); var root = Root(); var name = Store.User == null ? "玩家" : Store.User.nickname; var coins = Store.User == null ? 0 : Store.User.coins; var title = UiKit.Label(root, "大厅", 40, Theme.Ink, true); title.rectTransform.anchoredPosition = new Vector2(-600, 280); var info = UiKit.Label(root, name + "\n金币 " + coins + "   Lv." + (Store.User == null ? 1 : Store.User.level), 26, Theme.Ink); info.rectTransform.anchoredPosition = new Vector2(-470, 150); var start = UiKit.Button(root, "开始匹配", new Vector2(360, 82), () => Show("Mode")); start.transform.localPosition = new Vector2(400, -220); var version = UiKit.Label(root, "v" + Application.version, 18, Theme.InkSecondary); version.rectTransform.anchoredPosition = new Vector2(650, -320); }
        public void Show(string name) { if (name == "Lobby") ShowLobby(); else if (name == "Login") ShowLogin(); else ShowLobby(); }
        GameObject Root() { screen = new GameObject("Screen"); screen.transform.SetParent(canvas.transform, false); var rt = screen.AddComponent<RectTransform>(); rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero; var bg = screen.AddComponent<Image>(); bg.color = Theme.Background; return screen; }
        void Clear() { if (screen != null) Destroy(screen); }
        [System.Serializable] class UserToken { public string token; public UserData user; }
    }
}
