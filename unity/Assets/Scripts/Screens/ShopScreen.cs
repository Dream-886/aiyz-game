using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace SweetOnline {
    /// <summary> 商城（蛋仔糖果风）：GET /shop（data 为顶层数组，需 WrapArray 后解析），POST /shop/buy {itemId}。 </summary>
    public static class ShopScreen {
        static bool registered;

        public static void Register() {
            if (registered) return;
            registered = true;
            App.Screens["Shop"] = Build;
        }

        static void Build(RectTransform root) {
            float W = App.W, L = App.Left, R = App.Right;
            UserData user = Store.User;

            UiKit.CandyBackground(root, Theme.SkyTop, Theme.SkyBottom);
            Text coinLabel = UI.Header(root, "商城", user == null ? "0" : user.coins.ToString(), () => App.Instance.Show("Lobby"));

            var grid = UiKit.Node(root, "ShopGrid", L, 92f, W - L - R, 590f);
            var state = UI.State(root, "加载中…");
            App.Instance.StartCoroutine(Load(grid, state, coinLabel));
        }

        static IEnumerator Load(RectTransform grid, Text state, Text coinLabel) {
            var app = App.Instance;
            state.gameObject.SetActive(true);
            state.text = "加载中…";
            ApiResult result = null;
            yield return Net.Get("/shop", r => result = r);
            if (app == null) yield break;
            if (result == null || !result.Success) {
                if (app.HandleAuthFailure(result)) yield break;
                state.text = result != null ? result.Message : "加载失败";
                yield break;
            }
            string arr = Net.AsArray(result.Data);
            ShopList list = null;
            try { list = JsonUtility.FromJson<ShopList>(Net.WrapArray(arr)); } catch (Exception) { list = null; }
            ShopItem[] items = list != null && list.items != null ? list.items : new ShopItem[0];
            if (items.Length == 0) { state.text = "商城暂时没有上架的商品"; yield break; }
            state.gameObject.SetActive(false);
            Render(grid, items, state, coinLabel);
        }

        static void Render(RectTransform grid, ShopItem[] items, Text state, Text coinLabel) {
            for (int i = grid.childCount - 1; i >= 0; i--) UnityEngine.Object.Destroy(grid.GetChild(i).gameObject);
            float totalW = grid.sizeDelta.x, gap = 14f;
            int cols = items.Length <= 4 ? Mathf.Max(1, items.Length) : 4;
            float cw = (totalW - gap * (cols - 1)) / cols, ch = 262f;
            float gridH = 0f;
            for (int i = 0; i < items.Length; i++) {
                ShopItem item = items[i];
                int col = i % cols, row = i / cols;
                float x = col * (cw + gap), y = row * (ch + gap);
                gridH = y + ch;
                bool skin = item.type == "skin";
                var card = UiKit.Card(grid, x, y, cw, ch, 24);
                if (item.owned) {
                    card.sprite = UiKit.Rounded(64, 24, Color.white, Theme.Mint, 5);
                    card.type = UnityEngine.UI.Image.Type.Sliced;
                }

                // 顶部图标区
                float iconD = 72f;
                UiKit.Circle(card.transform, (cw - iconD) / 2f, 18f, iconD, skin ? Theme.WithAlpha(Theme.Yellow, 0.5f) : Theme.WithAlpha(Theme.Mint, 0.4f), Color.white, 3);
                UiKit.Label(card.transform, skin ? "皮" : "框", (cw - iconD) / 2f, 18f, iconD, iconD, 32, skin ? Theme.AmberDeep : Theme.Hex("12815c"), TextAnchor.MiddleCenter, true);
                UiKit.Pill(card.transform, cw - 76f, 12f, 62f, 26f, skin ? "皮肤" : "头像框", Theme.Cream, Theme.InkSecondary, 13);

                UiKit.Label(card.transform, item.name ?? "未命名", 16f, 102f, cw - 32f, 30f, 21, Theme.Ink, TextAnchor.MiddleCenter, true);
                UiKit.Label(card.transform, item.desc ?? "", 18f, 136f, cw - 36f, 40f, 14, Theme.InkSecondary, TextAnchor.UpperCenter);

                // 价格胶囊
                var pricePill = UiKit.Panel(card.transform, 20f, 188f, 118f, 40f, Theme.Cream, Theme.Line, 20, 2);
                UiKit.Circle(pricePill.transform, 8f, 7f, 26f, Theme.Yellow, Color.white, 2);
                UiKit.Label(pricePill.transform, "金", 8f, 7f, 26f, 26f, 14, Theme.AmberDeep, TextAnchor.MiddleCenter, true);
                UiKit.Label(pricePill.transform, item.price.ToString(), 42f, 0f, 72f, 40f, 20, Theme.Pink2, TextAnchor.MiddleLeft, true);

                if (item.owned) {
                    UiKit.Button(card.transform, "已拥有", cw - 132f, 186f, 112f, 44f, null, false, 17).interactable = false;
                } else {
                    Button buy = UiKit.CandyButton(card.transform, "购买", cw - 132f, 186f, 112f, 44f, null, Theme.Yellow, Theme.YellowShade, Theme.AmberDeep, 18);
                    ShopItem captured = item;
                    buy.onClick.AddListener(() => App.Instance.StartCoroutine(Buy(captured, buy, grid, state, coinLabel)));
                }
            }
            grid.sizeDelta = new Vector2(totalW, gridH + 10f);
        }

        static void RefreshCoins(Text coinLabel) {
            UI.SetCoins(Store.User == null ? 0 : Store.User.coins);
        }

        static IEnumerator Buy(ShopItem item, Button buy, RectTransform grid, Text state, Text coinLabel) {
            var app = App.Instance;
            buy.interactable = false;
            var label = buy.GetComponentInChildren<Text>();
            if (label != null) label.text = "购买中…";
            string body = "{\"itemId\":" + item.id + "}";
            ApiResult result = null;
            yield return Net.Post("/shop/buy", body, r => result = r);
            if (app == null) yield break;
            if (result == null || !result.Success) {
                if (app.HandleAuthFailure(result)) yield break;
                string msg = result != null ? result.Message : "购买失败";
                app.Toast(msg);
            } else {
                app.Toast("购买成功：" + item.name);
            }
            // 无论成功/失败（如金币已变）都刷新用户与商城
            ApiResult me = null;
            yield return Net.Get("/me", r => me = r);
            if (me != null && me.Success) {
                try {
                    UserData u = JsonUtility.FromJson<UserData>(me.Data);
                    if (u != null) Store.SetUser(u);
                } catch (Exception) { }
            }
            ApiResult shop = null;
            yield return Net.Get("/shop", r => shop = r);
            if (app == null) yield break;
            if (shop != null && shop.Success) {
                ShopList list = null;
                try { list = JsonUtility.FromJson<ShopList>(Net.WrapArray(Net.AsArray(shop.Data))); } catch (Exception) { list = null; }
                if (list != null && list.items != null) {
                    RefreshCoins(coinLabel);
                    Render(grid, list.items, state, coinLabel);
                    yield break;
                }
            }
            app.Show("Shop");
        }
    }
}
