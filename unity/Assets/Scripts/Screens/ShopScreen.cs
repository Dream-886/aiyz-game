using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace SweetOnline {
    /// <summary> 商城：GET /shop（data 为顶层数组，需 WrapArray 后解析），POST /shop/buy {itemId}。 </summary>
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
            Text coinLabel = UI.Header(root, "商城", user == null ? "0" : user.coins.ToString(), () => App.Instance.Show("Lobby"));

            var grid = UiKit.Node(root, "ShopGrid", L, 100f, W - L - R, 580f);
            var state = UI.State(root, "加载中…");
            state.rectTransform.anchoredPosition = new Vector2(L, -340f);
            state.rectTransform.sizeDelta = new Vector2(W - L - R, 60f);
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
            float totalW = grid.sizeDelta.x, gap = 18f;
            int cols = 4;
            float cw = (totalW - gap * (cols - 1)) / cols, ch = 252f;
            float gridH = 0f;
            for (int i = 0; i < items.Length; i++) {
                ShopItem item = items[i];
                int col = i % cols, row = i / cols;
                float x = col * (cw + gap), y = row * (ch + gap);
                gridH = y + ch;
                var card = UiKit.Panel(grid, x, y, cw, ch, Theme.WithAlpha(Theme.Panel, 0.95f), item.owned ? Theme.WithAlpha(Theme.Teal, 0.6f) : Theme.Line, 22, 2);

                // 图标：按类型画圆标 + 文字标识
                bool skin = item.type == "skin";
                UiKit.Circle(card.transform, 22f, 20f, 84f, skin ? Theme.Gold : Theme.PanelRaised, skin ? Theme.GoldBright : Theme.Teal, 3);
                UiKit.Label(card.transform, skin ? "皮" : "框", 22f, 20f, 84f, 84f, 36, skin ? Theme.Background : Theme.Teal, TextAnchor.MiddleCenter, true);
                var typeTag = UiKit.Panel(card.transform, 118f, 22f, 76f, 28f, Theme.PanelRaised, Theme.Line, 14, 1);
                UiKit.LabelStretch(typeTag.transform, skin ? "皮肤" : "头像框", 14, Theme.InkSecondary, TextAnchor.MiddleCenter);

                UiKit.Label(card.transform, item.name ?? "未命名", 118f, 54f, cw - 132f, 38f, 24, Theme.Ink, TextAnchor.MiddleLeft, true);
                UiKit.Label(card.transform, item.desc ?? "", 22f, 108f, cw - 44f, 60f, 16, Theme.InkSecondary, TextAnchor.UpperLeft);

                // 价格
                UiKit.Circle(card.transform, 22f, 190f, 30f, Theme.Gold, Theme.GoldLight, 2);
                UiKit.Label(card.transform, "金", 22f, 190f, 30f, 30f, 16, Theme.Background, TextAnchor.MiddleCenter, true);
                UiKit.Label(card.transform, item.price.ToString(), 60f, 186f, 100f, 38f, 24, Theme.GoldBright, TextAnchor.MiddleLeft, true);

                Button buy = null;
                if (item.owned) {
                    UiKit.Button(card.transform, "已拥有", cw - 140f, 186f, 118f, 44f, null, false, 18).interactable = false;
                } else {
                    buy = UiKit.Button(card.transform, "购买", cw - 140f, 186f, 118f, 44f, null, true, 18);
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
                try { UserData u = JsonUtility.FromJson<UserData>(me.Data); if (u != null) Store.SetUser(u); } catch (Exception) { }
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
