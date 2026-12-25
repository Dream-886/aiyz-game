using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace SweetOnline {
    /// <summary>
    /// 酷跑（三跑道跑酷）样板：Kenney CC0 低模 + 糖果色 Box 场景。
    /// 玩法：三跑道换道 / 跳跃 / 滑行，躲障碍、吃金币，速度 5.5→10，60 秒或撞障碍结算。
    /// 模型依赖 Core/KenneyModels.Spawn（由小肥鱼提供），Spawn 返回 null 时用 Box 兜底，保证不崩。
    /// </summary>
    public static class ParkourScreen {
        static bool registered;
        public static void Register() { if (registered) return; registered = true; App.Screens["Parkour"] = Build; }
        static void Build(RectTransform root) { root.gameObject.AddComponent<ParkourRuntime>().Init(root); }

        class ParkourRuntime : MonoBehaviour {
            // ---- 场景常量 ----
            const float LaneX0 = -2.3f, LaneStep = 2.3f;          // 三跑道 x：-2.3 / 0 / 2.3
            const float PlayerZ = -9f;                             // 玩家固定 z，世界向后滚
            const float GroundY = 0f;                              // 玩家脚底基准
            const float SpeedStart = 5.5f, SpeedMax = 10f;
            const float TimeLimit = 60f;                           // 一局 60 秒
            const float SpawnAhead = 55f;                          // 向前生成距离（z = PlayerZ + 55）
            const float Despawn = -16f;                            // 滚过该 z 后回收
            const int DecorGap = 9f;                               // 路旁装饰间隔（米）

            // ---- 引用 ----
            RectTransform ui; Camera cam; Transform worldRoot;
            Transform player; SweetJoystick stick;
            Text hudText, tipText;

            // ---- 运行状态 ----
            int lane = 1;                                          // 0..2
            float laneCd;                                          // 换道冷却
            float vy;                                              // 跳跃速度
            bool onGround = true, sliding, dead, ended;
            float timeLeft = TimeLimit, speed = SpeedStart, distance, coins;
            float slideTimer;                                      // 滑行剩余时间（0.5s）
            Vector3 playerBaseScale = Vector3.one;                 // 玩家初始缩放（滑行/恢复用）

            // ---- 向前生成、向后滚动的实体 ----
            class Item { public Transform go; public float z; public int kind; public int lane; }
            // kind：0 低矮可跳过 / 1 高栏需滑行 / 2 整堵需换道 / 3 金币
            List<Item> items = new List<Item>();
            float nextSpawnZ;                                      // 下一个障碍生成点
            float nextDecorZ;                                      // 下一个装饰生成点
            List<GameObject> decor = new List<GameObject>();

            public void Init(RectTransform r) {
                ui = r;
                GunScreen.BeginWorld(r, "Parkour");                // RuntimeWorld 根，离开自动销毁
                var wr = r.Find("Parkour_RuntimeWorld");           // BeginWorld 创建的世界根节点
                worldRoot = wr != null ? wr : r;
                if (WorldStage.Instance != null) WorldStage.Instance.gameObject.SetActive(false);

                cam = Camera.main;
                if (cam != null) {
                    cam.transform.position = new Vector3(0f, 4.2f, -18f);   // 后上方追尾相机
                    cam.transform.LookAt(new Vector3(0f, 1.2f, -5f));
                    cam.fieldOfView = 55f;
                }

                stick = SweetJoystick.Create(r, App.Left + 10f, SweetJoystick.BottomY());
                BuildWorld();
                BuildHud();
            }

            // ---------- 3D 场景 ----------
            void BuildWorld() {
                // 跑道底色：糖果奶油长条
                GunScreen.Box("ParkourGround", new Vector3(0f, -0.1f, 20f), new Vector3(9f, 0.2f, 90f), new Color(1f, 0.93f, 0.82f));
                // 三条跑道色带（薄荷/粉/薄荷交替，蛋仔糖果色）
                Color[] laneCols = { new Color(0.72f, 0.95f, 0.86f), new Color(1f, 0.82f, 0.9f), new Color(0.72f, 0.95f, 0.86f) };
                for (int i = 0; i < 3; i++)
                    GunScreen.Box("Lane" + i, new Vector3(LaneX(i), 0.03f, 20f), new Vector3(2f, 0.05f, 90f), laneCols[i]);
                // 两侧护栏底色长条（Kenney 围栏沿 z 摆在其上）
                GunScreen.Box("RailL", new Vector3(-4.2f, 0.35f, 20f), new Vector3(0.3f, 0.7f, 90f), Theme.Pink);
                GunScreen.Box("RailR", new Vector3(4.2f, 0.35f, 20f), new Vector3(0.3f, 0.7f, 90f), Theme.Pink);

                // 玩家：Kenney 蛋仔角色；Spawn 失败时用旧蛋仔兜底
                // Kenney 角色约 0.9 单位高（脚底在 y=0），放大 1.8 倍 ≈ 1.6m 高
                player = SpawnModel("Models/kenney/platformer/character-oobi", new Vector3(0f, 0f, PlayerZ), 0f, 1.8f);
                if (player == null) player = GunScreen.Egg("Runner", new Vector3(0f, 0.75f, PlayerZ));
                // 注意：scale=1 是估的，Kenney FBX 单位尺寸需真机验证，必要时调 KenneyModels.Spawn 的 scale 参数
                playerBaseScale = player != null ? player.localScale : Vector3.one;

                nextSpawnZ = PlayerZ + 18f;   // 首个障碍留一点缓冲
                nextDecorZ = PlayerZ + 8f;
                SpawnDecor();                 // 先铺一段装饰
            }

            /// <summary> 生成一个 Kenney 模型，失败返回 null（调用方兜底）。 </summary>
            Transform SpawnModel(string path, Vector3 pos, float yaw, float scale) {
                var go = KenneyModels.Spawn(path, pos, yaw, scale, worldRoot);
                return go == null ? null : go.transform;
            }

            /// <summary> 生成障碍/金币类实体并登记；kind 见 Item 注释。模型失败时用 Box 占位（颜色区分类型）。 </summary>
            void SpawnItem(int kind, int ln, float z) {
                float x = LaneX(ln);
                Transform go = null;
                Color fallback = Color.gray;
                // Kenney 模型脚底在 y=0：模型直接放 y=modelY；兜底 Box 是中心定位，需要放半高
                float modelY = 0f, modelScale = 1f;
                string modelPath = null;
                Vector3 fallbackCenter = new Vector3(x, 0.45f, z), fallbackScale = new Vector3(1f, 0.9f, 1f);
                switch (kind) {
                    case 0: // 低矮：木箱（0.5 单位高 ×1.8 = 0.9m），跳一下就能过
                        modelPath = "Models/kenney/platformer/crate"; modelY = 0f; modelScale = 1.8f;
                        fallback = new Color(0.98f, 0.62f, 0.45f); fallbackCenter.y = 0.45f; fallbackScale = new Vector3(1f, 0.9f, 1f);
                        break;
                    case 1: // 高栏：racing 路障（原始 0.25×0.13×0.12 很小，放大 7 倍 ≈ 1.75×0.9），抬到 1.15m 高，必须滑行通过
                        modelPath = "Models/kenney/racing/barrierRed"; modelY = 1.15f; modelScale = 7f;
                        fallback = new Color(1f, 0.45f, 0.5f); fallbackCenter.y = 1.4f; fallbackScale = new Vector3(1.8f, 0.5f, 0.3f);
                        break;
                    case 2: // 整堵：crate-strong 放大 3 倍（1.8m 高 × 1.8m 宽），只能换道
                        modelPath = "Models/kenney/platformer/crate-strong"; modelY = 0f; modelScale = 3f;
                        fallback = new Color(0.65f, 0.5f, 0.9f); fallbackCenter.y = 0.9f; fallbackScale = new Vector3(1.8f, 1.8f, 1.2f);
                        break;
                    case 3: // 金币：0.4 单位高 ×2.2 ≈ 0.88m，悬空
                        modelPath = "Models/kenney/platformer/coin-gold"; modelY = 0.9f; modelScale = 2.2f;
                        fallback = Theme.Gold; fallbackCenter.y = 1.25f; fallbackScale = new Vector3(0.5f, 0.5f, 0.15f);
                        break;
                }
                if (modelPath != null) go = SpawnModel(modelPath, new Vector3(x, modelY, z), 0f, modelScale);
                if (go == null) { // 兜底 Box：颜色和高度按 kind 区分，保证玩法仍可测
                    var box = GunScreen.Box("Item" + kind, fallbackCenter, fallbackScale, fallback);
                    go = box.transform;
                }
                items.Add(new Item { go = go, z = z, kind = kind, lane = ln });
            }

            /// <summary> 路旁装饰：Kenney 树/围栏/甜品/路障交替，每 DecorGap 米一件。 </summary>
            void SpawnDecor() {
                // 每项：模型路径 / 缩放 / 落地高度（Kenney 模型脚底在 y=0，需按实际尺寸放大）
                string[] models = {
                    "Models/kenney/platformer/tree-pine-small",
                    "Models/kenney/platformer/fence-straight",
                    "Models/kenney/food/donut",
                    "Models/kenney/food/cupcake",
                    "Models/kenney/racing/barrierWhite",
                    "Models/kenney/platformer/star",
                };
                float[] scales = { 2.2f, 2.4f, 4.0f, 3.5f, 6.0f, 3.0f };
                float[] liftY = { 0f, 0f, 0.4f, 0.2f, 0f, 1.0f };
                for (int i = 0; i < 3; i++) {   // 一次铺 3 件
                    if (nextDecorZ > Despawn + SpawnAhead + 30f) break;
                    for (int side = -1; side <= 1; side += 2) {
                        int midx = Mathf.Abs((int)(nextDecorZ / DecorGap) + (side > 0 ? 3 : 0)) % models.Length;
                        var t = SpawnModel(models[midx], new Vector3(side * 5.4f, liftY[midx], nextDecorZ), side > 0 ? 90f : -90f, scales[midx]);
                        if (t != null) decor.Add(t.gameObject);
                    }
                    nextDecorZ += DecorGap;
                }
            }

            /// <summary> 障碍生成：同一 z 上随机 1~2 条道放障碍（绝不三条全堵），可附带金币串。 </summary>
            void SpawnObstacleRow() {
                int[] perm = { UnityEngine.Random.Range(0, 3), UnityEngine.Random.Range(0, 3), UnityEngine.Random.Range(0, 3) };
                int count = UnityEngine.Random.value < 0.45f ? 2 : 1;          // 最多两条道被堵
                var used = new HashSet<int>();
                for (int i = 0; i < count; i++) {
                    int ln = perm[i];
                    if (used.Contains(ln)) continue;
                    used.Add(ln);
                    float roll = UnityEngine.Random.value;
                    int kind = roll < 0.45f ? 0 : roll < 0.75f ? 1 : 2;        // 低矮 45% / 高栏 30% / 整堵 25%
                    SpawnItem(kind, ln, nextSpawnZ);
                }
                // 空闲道上放一串金币（3 枚）：找一条真正没被占用的道
                int freeLane = 0;
                for (int l = 0; l < 3; l++) { if (!used.Contains(l)) { freeLane = l; break; } }
                if (UnityEngine.Random.value < 0.7f)
                    for (int c = 0; c < 3; c++)
                        SpawnItem(3, freeLane, nextSpawnZ + 2f + c * 1.6f);

                nextSpawnZ += UnityEngine.Random.Range(9f, 14f);               // 下一排间距随速度略调
            }

            // ---------- HUD（半透明 Pill，透出 3D） ----------
            void BuildHud() {
                // 左上：标题贴纸 + 返回模式
                UiKit.Sticker(ui, "酷跑", App.Left, App.Top + 44f, 150f, 52f, 30, Theme.Pink, Color.white, 4);
                UiKit.Button(ui, "‹ 返回模式", App.Left + 170f, App.Top + 50f, 170f, 44f, () => GunScreen.Exit(cam), false, 18);
                // 顶部居中：计时 · 距离 · 金币（白色半透明胶囊，透出 3D）
                var hudPill = UiKit.Panel(ui, (App.W - 480f) / 2f, App.Top + 2f, 480f, 46f, Theme.WithAlpha(Color.white, 0.92f), Color.white, 23, 2);
                hudText = UiKit.LabelStretch(hudPill.transform, "", 20, Theme.Ink, TextAnchor.MiddleCenter, true);
                // 底部居中提示
                var tipPill = UiKit.Panel(ui, (App.W - 500f) / 2f, App.H - 62f, 500f, 38f, Theme.WithAlpha(Color.white, 0.88f), Color.white, 19, 2);
                tipText = UiKit.LabelStretch(tipPill.transform, "左右换道 · 跳过箱子 · 滑过高栏", 15, Theme.InkSecondary, TextAnchor.MiddleCenter, true);
                // 左下摇杆已由 Init 创建
                // 右下：跳跃 / 滑行两个大按钮
                UiKit.CandyButton(ui, "跳跃", App.W - App.Right - 200f, App.H - 210f, 200f, 76f, Jump, Theme.Yellow, Theme.YellowShade, Theme.AmberDeep, 28);
                UiKit.CandyButton(ui, "滑行", App.W - App.Right - 200f, App.H - 120f, 200f, 76f, StartSlide, Theme.Blue, Theme.BlueShade, Color.white, 28);
            }

            // ---------- 每帧 ----------
            void Update() {
                if (dead || ended) return;
                timeLeft -= Time.deltaTime;
                speed = Mathf.Min(SpeedMax, SpeedStart + distance * 0.03f);
                distance += speed * Time.deltaTime;
                if (timeLeft <= 0f) { EndRun(); return; }

                // 生成：障碍排 + 装饰，随相机前移
                while (nextSpawnZ < PlayerZ + SpawnAhead) SpawnObstacleRow();
                if (nextDecorZ < PlayerZ + SpawnAhead + 20f) SpawnDecor();

                // 世界向后滚动：直接移动每个实体，玩家保持 z=PlayerZ
                float step = speed * Time.deltaTime;
                for (int i = items.Count - 1; i >= 0; i--) {
                    var it = items[i];
                    it.z -= step;
                    var p = it.go.position; p.z = it.z; it.go.position = p;
                    if (it.go != null && it.kind == 3) it.go.Rotate(0f, 180f * Time.deltaTime, 0f);   // 金币自转
                    if (it.z < Despawn) { Destroy(it.go.gameObject); items.RemoveAt(i); continue; }
                    if (HitTest(it)) { EndRun(); return; }
                }
                for (int i = decor.Count - 1; i >= 0; i--) {
                    var d = decor[i].transform;
                    d.position += Vector3.back * step;
                    if (d.position.z < Despawn) { Destroy(decor[i]); decor.RemoveAt(i); }
                }

                HandleInput();
                UpdatePlayer(step);

                if (hudText != null)
                    hudText.text = "时间 " + Mathf.CeilToInt(Mathf.Max(0f, timeLeft)) + "s　距离 " + Mathf.FloorToInt(distance) + "m　金币 " + Mathf.FloorToInt(coins);
            }

            // ---------- 输入：换道 / 跳跃 / 滑行 ----------
            void HandleInput() {
                laneCd -= Time.deltaTime;
                float x = Input.GetAxisRaw("Horizontal") + (stick != null ? stick.Value.x : 0f);
                if (laneCd <= 0f && Mathf.Abs(x) > 0.5f) {
                    int next = lane;
                    if (x > 0f && lane < 2) next = lane + 1;
                    else if (x < 0f && lane > 0) next = lane - 1;
                    if (next != lane) { lane = next; laneCd = 0.25f; }
                }
                if (Input.GetKeyDown(KeyCode.Space)) Jump();
                if (Input.GetKeyDown(KeyCode.S) || (stick != null && stick.Value.y < -0.6f)) StartSlide();
                // 触屏换道统一走摇杆左右（不再用像素坐标判断屏幕区域，避免和按钮/摇杆冲突）
            }

            void ChangeLane(int dir) {
                if (laneCd > 0f) return;
                int next = Mathf.Clamp(lane + dir, 0, 2);
                if (next != lane) { lane = next; laneCd = 0.25f; }
            }

            void Jump() { if (onGround && !sliding) { vy = 6.2f; onGround = false; } }

            void StartSlide() {
                if (sliding) return;
                sliding = true; slideTimer = 0.5f;                  // 滑行持续 0.5 秒
                if (player != null) player.localScale = new Vector3(playerBaseScale.x * 1.1f, playerBaseScale.y * 0.55f, playerBaseScale.z * 1.1f);   // 压低模型
            }

            /// <summary> 玩家横向平滑插值 + 跳跃抛物线 + 滑行计时。 </summary>
            void UpdatePlayer(float step) {
                if (player == null) return;
                float targetX = LaneX(lane);
                Vector3 p = player.position;
                p.x = Mathf.MoveTowards(p.x, targetX, 7f * Time.deltaTime);   // 换道平滑移动
                p.z = PlayerZ;
                if (!onGround) {
                    vy -= 13f * Time.deltaTime;
                    p.y += vy * Time.deltaTime;
                    if (p.y <= 0f) { p.y = 0f; vy = 0f; onGround = true; }
                }
                if (sliding) {
                    slideTimer -= Time.deltaTime;
                    if (slideTimer <= 0f) { sliding = false; player.localScale = playerBaseScale; }
                }
                // 换道时的轻微倾斜，增加动感
                float tilt = Mathf.Clamp((targetX - p.x) * -0.25f, -0.2f, 0.2f);
                player.rotation = Quaternion.Euler(0f, 0f, tilt * 57f);
                player.position = p;
            }

            // ---------- 碰撞判定（简单位置/高度，不用物理引擎） ----------
            bool HitTest(Item it) {
                if (player == null || it.go == null) return false;
                float px = player.position.x, py = player.position.y, pz = PlayerZ;
                if (Mathf.Abs(it.go.position.x - px) > 0.9f) return false;       // 不在同一条道
                if (Mathf.Abs(it.go.position.z - pz) > 0.9f) return false;       // 深度不够近
                if (it.kind == 3) {                                              // 金币：碰到即收
                    coins += 1f;
                    it.go.position = new Vector3(0f, -50f, 0f);                  // 移出视野
                    it.z = Despawn - 1f;                                         // 下一帧回收
                    return false;
                }
                if (it.kind == 0) return py < 0.55f;                             // 低矮：没跳起来（脚底高度不够）才算撞
                if (it.kind == 1) return !sliding;                               // 高栏：必须滑行
                return true;                                                      // 整堵：只能换道
            }

            // ---------- 结束与结算 ----------
            void EndRun() {
                if (ended) return;
                ended = true; dead = true;
                if (tipText != null) tipText.text = "本次跑了 " + Mathf.FloorToInt(distance) + "m";
                ShowResult();
            }

            void ShowResult() {
                // 白色圆角结算面板（盖在最上层）
                UiKit.Panel(ui, (App.W - 520f) / 2f, 200f, 520f, 300f, Color.white, Theme.Pink, 26, 3);
                UiKit.Label(ui, "酷跑结算", (App.W - 460f) / 2f, 250f, 460f, 46f, 30f, Theme.Ink, TextAnchor.MiddleCenter, true);
                UiKit.Label(ui, "距离：" + Mathf.FloorToInt(distance) + "m", (App.W - 460f) / 2f, 310f, 460f, 34f, 22f, Theme.Pink2, TextAnchor.MiddleCenter, true);
                UiKit.Label(ui, "金币：+" + Mathf.FloorToInt(coins), (App.W - 460f) / 2f, 350f, 460f, 34f, 22f, Theme.Orange, TextAnchor.MiddleCenter, true);
                UiKit.Button(ui, "再来一局", (App.W - 420f) / 2f, 400f, 190f, 58f, () => App.Instance.Show("Parkour"), true, 20);
                UiKit.Button(ui, "返回模式", (App.W - 420f) / 2f + 210f, 400f, 190f, 58f, () => GunScreen.Exit(cam), false, 20);
            }

            // ---------- 生命周期清理 ----------
            void OnDestroy() {
                GunScreen.EndWorld();                                   // 销毁 RuntimeWorld，不残留
                if (WorldStage.Instance != null) WorldStage.Instance.gameObject.SetActive(true);
                if (cam != null) {                                      // 相机复位到全局默认视角
                    cam.transform.position = new Vector3(0f, 1.2f, -10f);
                    cam.transform.rotation = Quaternion.identity;
                    cam.fieldOfView = 40f;
                }
                items.Clear(); decor.Clear();
            }

            static float LaneX(int lane) { return LaneX0 + lane * LaneStep; }
        }
    }
}