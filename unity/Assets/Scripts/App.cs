using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace SweetOnline {
    /// <summary> 入口：挂载在 Build.cs 生成的 App 对象上。管理画布、页面切换与全局 Toast。 </summary>
    public class App : MonoBehaviour {
        public static App Instance { get; private set; }

        public static float W { get { return Store.Width; } }
        public static float H { get { return 720f; } }
        public static float Left { get { return 36f + Store.SafeLeft; } }
        public static float Right { get { return 36f + Store.SafeRight; } }
        public static float Top { get { return 22f + Store.SafeTop; } }
        public static float Bottom { get { return 22f + Store.SafeBottom; } }

        /// <summary> 各页面的构建函数（Screens/*.cs 注册）。 </summary>
        public static readonly Dictionary<string, Action<RectTransform>> Screens = new Dictionary<string, Action<RectTransform>>();

        public Canvas canvas;
        RectTransform screen;
        string current;
        Coroutine configRoutine;
        GameObject toast;
        Coroutine toastRoutine;
        GameObject busy;
        int toastSeq;
        string lastError = "";

        void OnGUI() {
            // 仅调试可见：运行期异常直接写屏（不依赖 Console）
            if (string.IsNullOrEmpty(lastError)) return;
            GUIStyle style = new GUIStyle(GUI.skin.label);
            style.fontSize = 18;
            style.normal.textColor = Color.white;
            style.wordWrap = true;
            GUI.Label(new Rect(20f, 20f, Screen.width - 40f, 140f), "[调试] " + lastError, style);
        }

        public void ReportError(string where, Exception e) {
            lastError = where + ": " + (e != null ? e.Message : "");
            Debug.LogError("[App] " + lastError);
        }

        void OnApplicationPause(bool paused) {
            if (!paused) lastError = "";
        }

        void Awake() {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            DontDestroyOnLoad(gameObject);
            Application.targetFrameRate = 60;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
            canvas = UiKit.Canvas("SweetCanvas");
            // 先注册页面（静态构造器），再进启动页
            IntroScreen.Register();
            LoginScreen.Register();
            LobbyScreen.Register();
            ProfileScreen.Register();
            CheckinScreen.Register();
            ShopScreen.Register();
            EventsScreen.Register();
            ModeScreen.Register();
            CharacterScreen.Register();
            GameScreen.Register();
            GunScreen.Register();
            ParkourScreen.Register();
            StageScreen.Register();
            MazeScreen.Register();
            Show("Intro");
        }

        void OnDestroy() {
            if (Instance == this) Instance = null;
        }

        /// <summary> 切到指定页面（页面内容由 Screens 字典里的构建函数生成）。 </summary>
        public void Show(string name) {
            if (string.IsNullOrEmpty(name)) return;
            if (!Screens.ContainsKey(name)) { Debug.LogWarning("[App] unknown screen: " + name); return; }
            if (screen != null) { Destroy(screen.gameObject); screen = null; }
            current = name;
            var root = MakeRoot();
            try {
                Screens[name](root);
            } catch (Exception e) {
                ReportError("build " + name, e);
                ShowErrorPage(root, name, e);
            }
            if (name == "Lobby") RefreshConfigAsync();
            if (name != "Intro" && name != "Login") lastError = "";
        }

        public string Current { get { return current; } }

        RectTransform MakeRoot() {
            // 根节点保持透明：2D 页面自己画糖果背景，角色/对局页要透出后面的 3D 世界
            var rt = UiKit.Root(canvas.transform, "Screen_" + current, Color.clear);
            screen = rt;
            return rt;
        }

        void ShowErrorPage(RectTransform root, string name, Exception e) {
            Debug.LogException(e);
            UiKit.Label(root, "页面出了点问题：" + name, Left, 280, W - Left - Right, 40, 28, Theme.GoldBright, TextAnchor.MiddleCenter, true);
            UiKit.Label(root, e.Message, Left, 330, W - Left - Right, 40, 18, Theme.InkSecondary, TextAnchor.MiddleCenter);
            // 把堆栈前几行也显示出来，真机日志拿不到时能直接定位
            string trace = (e.StackTrace ?? "").Replace("\r", "");
            string[] lines = trace.Split('\n');
            string show = "";
            for (int i = 0; i < lines.Length && i < 3; i++) show += lines[i].Trim() + "\n";
            UiKit.Label(root, show, Left, 372, W - Left - Right, 60, 13, Theme.InkSecondary, TextAnchor.UpperCenter);
            UiKit.Button(root, "回到大厅", (W - 260) / 2f, 470, 260, 64, () => Show(Store.IsAuthenticated ? "Lobby" : "Login"));
        }

        // ---------- 启动时拉取配置 /config（公告与模式启用状态） ----------

        public void RefreshConfigAsync() {
            if (configRoutine != null) StopCoroutine(configRoutine);
            configRoutine = StartCoroutine(RefreshConfig());
        }

        IEnumerator RefreshConfig() {
            yield return Net.Get("/config", result => {
                if (!result.Success) return;
                ConfigData cfg = null;
                try { cfg = JsonUtility.FromJson<ConfigData>(result.Data); } catch (Exception) { cfg = null; }
                if (cfg != null) Store.SetConfig(cfg);
            });
            configRoutine = null;
            // 大厅依赖公告/模式状态，刷新后重绘一次
            if (current == "Lobby") Show("Lobby");
        }

        // ---------- Toast ----------

        public void Toast(string message) {
            Toast(message, false);
        }

        public void Toast(string message, bool sticky) {
            if (string.IsNullOrEmpty(message)) return;
            toastSeq++;
            if (toast != null) Destroy(toast);
            if (toastRoutine != null) StopCoroutine(toastRoutine);
            float width = Mathf.Min(W - 160f, Mathf.Max(360f, message.Length * 24f + 80f));
            var panel = UiKit.Panel(canvas.transform, 0f, 0f, width, 56f, Theme.WithAlpha(Theme.PanelRaised, 0.97f), Theme.Gold, 18, 2);
            UI.PlaceBottom(panel.rectTransform, 60f);
            panel.raycastTarget = false;
            UiKit.LabelStretch(panel.transform, message, 22, Theme.Ink, TextAnchor.MiddleCenter);
            toast = panel.gameObject;
            if (!sticky) {
                int seq = toastSeq;
                toastRoutine = StartCoroutine(HideToast(seq));
            }
        }

        IEnumerator HideToast(int seq) {
            yield return new WaitForSeconds(2.4f);
            if (seq == toastSeq && toast != null) { Destroy(toast); toast = null; }
        }

        // ---------- 全屏忙碌遮罩 ----------

        public void SetBusy(bool on, string text = "处理中…") {
            if (busy != null) { Destroy(busy); busy = null; }
            if (!on) return;
            busy = UiKit.Root(canvas.transform, "Busy", new Color(0f, 0f, 0f, 0.45f)).gameObject;
            var panel = UiKit.Panel(busy.transform, (W - 320f) / 2f, 296f, 320f, 128f, Theme.Panel, Theme.Line, 22, 2);
            UiKit.LabelStretch(panel.transform, text, 24, Theme.GoldBright, TextAnchor.MiddleCenter, true);
        }

        // ---------- 通用：带 token 的请求若返回 unauthorized 则回登录页 ----------

        public bool HandleAuthFailure(ApiResult r) {
            if (r == null) return false;
            if (r.Code == "unauthorized") {
                Store.ClearSession();
                Toast("登录已过期，请重新登录");
                Show("Login");
                return true;
            }
            return false;
        }
    }

    /// <summary> 通用布局/组件小助手（坐标以 1624x720 的左上角为原点，按 App.W 自适应）。 </summary>
    public static class UI {
        public static void PlaceBottom(RectTransform rt, float bottom) {
            float w = rt.sizeDelta.x, h = rt.sizeDelta.y;
            rt.anchorMin = new Vector2(0.5f, 0f);
            rt.anchorMax = new Vector2(0.5f, 0f);
            rt.pivot = new Vector2(0.5f, 0f);
            rt.anchoredPosition = new Vector2(0f, bottom);
            rt.sizeDelta = new Vector2(w, h);
        }

        public static void PlaceTopCenter(RectTransform rt, float top) {
            float w = rt.sizeDelta.x, h = rt.sizeDelta.y;
            rt.anchorMin = new Vector2(0.5f, 1f);
            rt.anchorMax = new Vector2(0.5f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.anchoredPosition = new Vector2(0f, -top);
            rt.sizeDelta = new Vector2(w, h);
        }

        /// <summary> 顶栏：返回按钮 + 标题（左）+ 金币（右）。返回按钮不传则只放标题。 </summary>
        static Text currentCoins;

        /// <summary> 更新当前页顶栏的金币数值（如果在页面上）。 </summary>
        public static void SetCoins(int coins) {
            if (currentCoins != null) currentCoins.text = coins.ToString();
        }

        public static Text Header(RectTransform root, string title, string coins, Action onBack) {
            currentCoins = null;
            float left = App.Left, right = App.Right, top = App.Top;
            float x = left;
            if (onBack != null) {
                UiKit.Button(root, "‹ 返回", left, top, 120f, 48f, onBack, false, 20);
                x = left + 140f;
            }
            UiKit.Label(root, title, x, top, 520f, 48f, 32, Theme.GoldBright, TextAnchor.MiddleLeft, true);
            if (coins != null) currentCoins = CoinBadge(root, App.W - right - 240f - 150f, top + 2f, coins);
            return currentCoins;
        }

        public static Text CoinBadge(RectTransform root, float x, float y, string coins) {
            var panel = UiKit.Panel(root, x, y, 240f, 46f, Theme.WithAlpha(Theme.PanelRaised, 0.9f), Theme.Line, 23, 1);
            UiKit.Circle(panel.transform, 12f, 9f, 28f, Theme.Gold, Theme.GoldLight, 2);
            UiKit.Label(panel.transform, "金", 12f, 9f, 28f, 28f, 16, Theme.Background, TextAnchor.MiddleCenter, true);
            return UiKit.Label(panel.transform, coins, 48f, 0f, 180f, 46f, 22, Theme.GoldBright, TextAnchor.MiddleLeft, true);
        }

        /// <summary> 空状态 / 加载中文字占位。 </summary>
        public static Text State(RectTransform root, string text) {
            return UiKit.Label(root, text, App.Left, 340f, App.W - App.Left - App.Right, 60f, 24, Theme.InkSecondary, TextAnchor.MiddleCenter);
        }
    }
}
