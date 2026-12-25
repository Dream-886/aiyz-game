using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace SweetOnline {
    /// <summary>躲猫猫对局页，支持在线匹配和单人练习。</summary>
    public static class GameScreen {
        static bool registered;
        public static void Register() { if (registered) return; registered = true; App.Screens["Game"] = Build; }

        static void Build(RectTransform root) {
            // 根节点保持透明，3D 地图从相机透出来；HUD 用糖果风面板叠在上面
            var runtime = root.gameObject.AddComponent<GameRuntime>();
            runtime.Build(root);
        }

        class GameRuntime : MonoBehaviour {
            const string WsUri = "wss://game.aiyz.cloud/game-ws?token=";
            MapData map;
            GameObject mapObject;
            Transform localPlayer;
            readonly Dictionary<int, Transform> remotePlayers = new Dictionary<int, Transform>();
            SweetWebSocket ws;
            Text phaseText, identityText, hintText, matchText, actionText;
            GameObject matchPanel, resultPanel;
            Joystick joystick;
            Camera cam;
            RectTransform uiRoot;
            Vector3 cameraVelocity;
            bool practice, hidden, ended, seekPhase;
            int seq;
            float speed = 3.2f, practiceLeft = 110f, phaseLeft;
            string role = "hider";
            int nearbyProp = -1;
            int remaining = 7;

            public void Build(RectTransform root) {
                uiRoot = root;
                try { map = MapCatalog.CandyWarehouse(); } catch (Exception e) { Debug.LogException(e); }
                WorldStage stage = WorldStage.Ensure();
                if (stage != null) stage.gameObject.SetActive(false);
                try { BuildHud(root); } catch (Exception e) { Debug.LogException(e); }
                try { BuildWorld(); } catch (Exception e) { Debug.LogException(e); }
                try { BuildMatchPanel(root); } catch (Exception e) { Debug.LogException(e); }
                cam = Camera.main;
                if (cam != null) { cam.fieldOfView = 52f; cam.transform.position = new Vector3(0f, 7.5f, -11f); cam.transform.rotation = Quaternion.LookRotation(new Vector3(0f, 1f, 0f) - new Vector3(0f, 7.5f, -11f)); }
                try { StartOnline(); } catch (Exception e) { Debug.LogException(e); ShowMessage("联机暂不可用，可点「单人练习」"); }
            }

            void OnDestroy() {
                if (ws != null) {
                    try { if (ws.IsOpen) ws.Send("{\"t\":\"queue.leave\"}"); } catch (Exception) { }
                    try { ws.Dispose(); } catch (Exception) { }
                    ws = null;
                }
                if (mapObject != null) { Destroy(mapObject); mapObject = null; }
                localPlayer = null;
                remotePlayers.Clear();
                if (WorldStage.Instance != null) WorldStage.Instance.gameObject.SetActive(true);
                if (cam != null) {
                    cam.transform.position = new Vector3(0f, 1.2f, -10f);
                    cam.transform.rotation = Quaternion.identity;
                    cam.fieldOfView = 40f;
                }
            }

            void BuildHud(RectTransform root) {
                UiKit.Sticker(root, "躲猫猫大作战", App.Left - 4f, App.Top - 10f, 320f, 52f, 30, Color.white, Theme.Pink2, 3, TextAnchor.MiddleLeft);
                var phasePill = UiKit.Panel(root, App.Left + 310f, App.Top + 2f, 250f, 40f, Theme.WithAlpha(Color.white, 0.92f), Color.white, 20, 2);
                phaseText = UiKit.LabelStretch(phasePill.transform, "匹配中", 17, Theme.Ink, TextAnchor.MiddleCenter, true);
                var idPill = UiKit.Panel(root, App.W - App.Right - 300f, App.Top + 2f, 300f, 40f, Theme.WithAlpha(Color.white, 0.92f), Color.white, 20, 2);
                identityText = UiKit.LabelStretch(idPill.transform, "身份：等待分配", 16, Theme.Ink, TextAnchor.MiddleCenter, true);
                var hintPill = UiKit.Panel(root, (App.W - 460f) * 0.5f, App.H - 58f, 460f, 38f, Theme.WithAlpha(Color.white, 0.88f), Color.white, 19, 2);
                hintText = UiKit.LabelStretch(hintPill.transform, "靠近道具后可以藏身", 15, Theme.InkSecondary, TextAnchor.MiddleCenter, true);
                actionText = UiKit.Button(root, "藏身", App.W - App.Right - 190f, App.H - 120f, 190f, 72f, DoAction, true, 26).GetComponentInChildren<Text>();
                // 返回大厅放左上标题下方，左下整块留给虚拟摇杆
                UiKit.Button(root, "返回大厅", App.Left, App.Top + 46f, 132f, 40f, LeaveGame, false, 16);
                float jd = 168f;
                var joyCircle = UiKit.Circle(root, App.Left + 10f, App.H - 56f - jd, jd, new Color(1f, 1f, 1f, 0.42f), Color.white, 3);
                joyCircle.raycastTarget = true;
                UiKit.Circle(joyCircle.transform, jd * 0.5f - 30f, jd * 0.5f - 30f, 60f, Theme.WithAlpha(Theme.Yellow, 0.9f), Color.white, 3);
                joystick = joyCircle.gameObject.AddComponent<Joystick>();
            }

            void BuildWorld() {
                if (map == null) map = MapCatalog.CandyWarehouse();
                try { mapObject = MapBuilder.Build(map); }
                catch (Exception e) {
                    Debug.LogException(e);
                    mapObject = new GameObject("Map_Fallback");
                }
                Vector2 spawn = map == null ? Vector2.zero : map.seekerSpawn;
                localPlayer = CreatePlayer("LocalPlayer", new Vector3(spawn.x, .75f, spawn.y), PlayerColor());
            }

            Transform CreatePlayer(string name, Vector3 position, Color color) {
                var stage = WorldStage.Ensure();
                GameObject go = null;
                if (stage != null && stage.CharacterRoot != null) go = Instantiate(stage.CharacterRoot.gameObject);
                if (go == null) { go = GameObject.CreatePrimitive(PrimitiveType.Sphere); go.transform.localScale = new Vector3(.8f, 1.1f, .8f); }
                go.name = name; go.transform.position = position; go.SetActive(true);
                // 只给蛋形身体换色，眼睛/腮红/蝴蝶结保持原色；拿走自己的材质实例，避免影响原舞台
                var body = go.transform.Find("EggBody");
                if (body != null) {
                    var bodyRenderer = body.GetComponent<Renderer>();
                    if (bodyRenderer != null) {
                        var mat = SweetMat.New(color, .55f);
                        if (mat != null) bodyRenderer.material = mat;
                        else if (bodyRenderer.sharedMaterial != null) bodyRenderer.material.color = color;
                    }
                }
                // 挂到地图根下，离开或异常时一起销毁，不残留在场景里
                if (mapObject != null) go.transform.SetParent(mapObject.transform, true);
                return go.transform;
            }

            void BuildMatchPanel(RectTransform root) {
                matchPanel = UiKit.Panel(root, (App.W - 470f) * .5f, 235f, 470f, 220f, new Color(1f,1f,1f,.94f), new Color(1f,.72f,.3f), 24, 2).gameObject;
                matchText = UiKit.Label(matchPanel.transform as RectTransform, "正在匹配躲猫猫…", 24f, 24f, 422f, 42f, 24, new Color(.30f,.22f,.35f), TextAnchor.MiddleCenter, true);
                UiKit.Label(matchPanel.transform as RectTransform, "在线匹配需要至少 2 名玩家", 24f, 72f, 422f, 28f, 15, new Color(.48f,.40f,.54f), TextAnchor.MiddleCenter);
                UiKit.Button(matchPanel.transform as RectTransform, "单人练习", 40f, 128f, 180f, 54f, StartPractice, true, 18);
                UiKit.Button(matchPanel.transform as RectTransform, "取消", 250f, 128f, 180f, 54f, LeaveGame, false, 18);
            }

            void StartOnline() {
                if (!Store.IsAuthenticated) { StartPractice(); return; }
                ws = new SweetWebSocket();
                if (!ws.Connect(WsUri + Uri.EscapeDataString(Store.Token))) { ShowMessage("连接失败，可点「单人练习」先试玩"); return; }
                ws.Send("{\"t\":\"queue.join\",\"mode\":\"hide\"}");
                ShowMessage("正在匹配躲猫猫…");
            }

            void StartPractice() {
                practice = true; if (matchPanel != null) matchPanel.SetActive(false);
                role = "hider"; phaseLeft = 20f; practiceLeft = 110f; SetHud("躲藏阶段", "身份：躲藏者"); ShowMessage("单人练习已开始");
            }

            void Update() {
                ConsumeNetwork();
                if (ended || localPlayer == null) return;
                if (practice) UpdatePractice();
                else SendCurrentInput();
                UpdateCamera();
                UpdateActionAvailability();
            }

            void UpdatePractice() {
                float dt = Time.deltaTime;
                practiceLeft -= dt; phaseLeft -= dt;
                if (phaseLeft <= 0f && !seekPhase) { seekPhase = true; phaseLeft = 90f; SetHud("抓捕阶段", "身份：躲藏者"); ShowMessage("抓捕阶段开始"); }
                if (practiceLeft <= 0f) Finish("hiders", "躲藏者胜利");
                MoveLocal(dt);
            }

            void SendCurrentInput() {
                Vector2 stick = joystick == null ? Vector2.zero : joystick.Value;
                float x = Input.GetAxisRaw("Horizontal") + stick.x;
                float z = Input.GetAxisRaw("Vertical") + stick.y;
                Vector3 direction = new Vector3(x, 0f, z);
                if (direction.sqrMagnitude > 1f) direction.Normalize();
                if (direction.sqrMagnitude > .001f) SendInput(direction);
            }

            void MoveLocal(float dt) {
                Vector2 stick = joystick == null ? Vector2.zero : joystick.Value;
                float x = Input.GetAxisRaw("Horizontal") + stick.x;
                float z = Input.GetAxisRaw("Vertical") + stick.y;
                Vector3 direction = new Vector3(x, 0f, z);
                if (direction.sqrMagnitude > 1f) direction.Normalize();
                if (direction.sqrMagnitude < .001f || hidden) return;
                localPlayer.position += direction * speed * dt;
                localPlayer.position = new Vector3(Mathf.Clamp(localPlayer.position.x, -map.halfX + .45f, map.halfX - .45f), localPlayer.position.y, Mathf.Clamp(localPlayer.position.z, -map.halfZ + .45f, map.halfZ - .45f));
                localPlayer.forward = direction;
            }

            void ConsumeNetwork() {
                if (ws == null) return;
                string json;
                while (ws.TryDequeue(out json)) HandleMessage(json);
                if (!ws.IsOpen && !practice && !string.IsNullOrEmpty(ws.LastError)) { ShowMessage("网络已断开，可切换单人练习"); ws.LastError = null; }
            }

            void HandleMessage(string json) {
                try {
                    var envelope = JsonUtility.FromJson<MessageEnvelope>(json);
                    if (envelope == null || string.IsNullOrEmpty(envelope.t)) return;
                    if (envelope.t == "queue.joined") { ShowMessage("正在匹配，等待其他玩家…"); return; }
                    if (envelope.t == "matched") { ws.Send("{\"t\":\"room.ready\"}"); ShowMessage("房间已找到，正在准备场景…"); return; }
                    if (envelope.t == "room.state") {
                        var state = JsonUtility.FromJson<RoomStateMessage>(json);
                        if (state != null && state.phase == "playing" && matchPanel != null && matchPanel.activeSelf) matchPanel.SetActive(false);
                        SetHud(state == null ? "准备中" : state.phase, "身份：等待分配");
                        return;
                    }
                    if (envelope.t == "snapshot") {
                        if (matchPanel != null && matchPanel.activeSelf) matchPanel.SetActive(false);
                        ApplySnapshot(JsonUtility.FromJson<SnapshotMessage>(json));
                        return;
                    }
                    if (envelope.t == "event") { var evt = JsonUtility.FromJson<EventMessage>(json); ShowMessage(EventText(evt)); return; }
                    if (envelope.t == "result") { var result = JsonUtility.FromJson<ResultMessage>(json); if (result != null) Finish(result.winner, result.winner == "hiders" ? "躲藏者胜利" : "抓捕者胜利"); return; }
                    if (envelope.t == "error" || envelope.t == "action.result") { var error = JsonUtility.FromJson<ErrorMessage>(json); if (error != null) ShowMessage(string.IsNullOrEmpty(error.message) ? "服务器返回了错误" : error.message); }
                } catch (Exception e) { Debug.LogWarning("hide ws message ignored: " + e.Message); }
            }

            void ApplySnapshot(SnapshotMessage message) {
                if (message == null || message.state == null) return;
                var state = message.state; phaseLeft = state.phaseLeft; remaining = 0;
                int localId = Store.User == null ? -1 : Store.User.id;
                for (int i = 0; state.players != null && i < state.players.Length; i++) {
                    PlayerSnapshot p = state.players[i]; if (!p.caught && p.role == "hider") remaining++;
                    if (p.uid == localId) { role = p.role; hidden = p.morphed; SetHud(state.phase, "身份：" + (role == "seeker" ? "抓捕者" : "躲藏者")); ApplyLocalSnapshot(p); } else ApplyRemoteSnapshot(p);
                }
                if (state.winner != null && state.winner.Length > 0) Finish(state.winner, state.winner == "hiders" ? "躲藏者胜利" : "抓捕者胜利");
            }

            void ApplyLocalSnapshot(PlayerSnapshot p) { if (localPlayer == null) return; Vector3 target = new Vector3(p.x, localPlayer.position.y, p.z); localPlayer.position = Vector3.Lerp(localPlayer.position, target, .55f); localPlayer.gameObject.SetActive(!p.morphed && !p.caught); }
            void ApplyRemoteSnapshot(PlayerSnapshot p) {
                Transform target; if (!remotePlayers.TryGetValue(p.uid, out target) || target == null) { target = CreatePlayer("Remote_" + p.uid, new Vector3(p.x,.75f,p.z), PlayerColor()); remotePlayers[p.uid] = target; }
                target.position = Vector3.Lerp(target.position, new Vector3(p.x, target.position.y, p.z), .4f); target.gameObject.SetActive(!p.caught && !p.morphed);
            }

            void UpdateActionAvailability() {
                nearbyProp = -1; float best = 1.9f;
                if (map != null && map.hideSpots != null && localPlayer != null && role == "hider" && !hidden) for (int i = 0; i < map.hideSpots.Length; i++) { float d = Vector2.Distance(new Vector2(localPlayer.position.x, localPlayer.position.z), new Vector2(map.hideSpots[i].x, map.hideSpots[i].z)); if (d < best) { best = d; nearbyProp = i; } }
                if (actionText != null) actionText.text = role == "seeker" ? "扫描" : (hidden ? "现身" : (nearbyProp >= 0 ? "藏身" : "靠近道具"));
            }

            void DoAction() {
                if (role == "seeker") { SendAction("scan"); return; }
                if (hidden) { hidden = false; localPlayer.gameObject.SetActive(true); SendAction("unmorph"); ShowMessage("已现身"); return; }
                if (nearbyProp < 0) { ShowMessage("靠近木桶、灌木或木箱后才能藏身"); return; }
                hidden = true; localPlayer.gameObject.SetActive(false); SendAction("morph"); ShowMessage("已藏身");
            }

            void SendAction(string action) { if (ws != null && ws.IsOpen) ws.Send("{\"t\":\"action\",\"action\":\"" + action + "\"}"); }
            void SendInput(Vector3 direction) { if (ws != null && ws.IsOpen) ws.Send("{\"t\":\"input\",\"seq\":" + (++seq) + ",\"x\":" + direction.x.ToString("0.###", System.Globalization.CultureInfo.InvariantCulture) + ",\"z\":" + direction.z.ToString("0.###", System.Globalization.CultureInfo.InvariantCulture) + "}"); }

            void UpdateCamera() { if (cam == null || localPlayer == null) return; Vector3 desired = localPlayer.position + new Vector3(0f, 9f, -10f); cam.transform.position = Vector3.SmoothDamp(cam.transform.position, desired, ref cameraVelocity, .18f); cam.transform.LookAt(localPlayer.position + Vector3.up * .3f); }
            void SetHud(string phase, string identity) { if (phaseText != null) phaseText.text = phase + " · " + Mathf.Max(0, Mathf.CeilToInt(phaseLeft)) + "s"; if (identityText != null) identityText.text = identity + "  剩余 " + remaining + " 人"; }
            void ShowMessage(string text) { if (hintText != null) hintText.text = text; if (matchText != null && matchPanel != null && matchPanel.activeSelf) matchText.text = text; }
            string EventText(EventMessage evt) { if (evt == null) return ""; if (evt.kind == "morph") return "玩家藏身了"; if (evt.kind == "unmorph") return "玩家现身了"; if (evt.kind == "scan") return "扫描完成"; if (evt.kind == "catch") return "有玩家被抓住了"; if (evt.kind == "phase") return evt.phase == "seek" ? "抓捕阶段开始" : "躲藏阶段开始"; if (evt.kind == "end") return "对局结束"; return "对局事件"; }

            void Finish(string winner, string title) { ended = true; if (resultPanel != null) Destroy(resultPanel); resultPanel = UiKit.Panel(uiRoot, (App.W - 500f) * .5f, 220f, 500f, 250f, new Color(1f,1f,1f,.96f), new Color(1f,.72f,.3f), 24, 2).gameObject; UiKit.Label(resultPanel.transform as RectTransform, title, 24f, 25f, 452f, 50f, 30, new Color(.30f,.22f,.35f), TextAnchor.MiddleCenter, true); UiKit.Label(resultPanel.transform as RectTransform, "奖励金币与对局记录会在结算后同步", 24f, 88f, 452f, 30f, 15, new Color(.48f,.40f,.54f), TextAnchor.MiddleCenter); UiKit.Button(resultPanel.transform as RectTransform, "返回大厅", 125f, 150f, 250f, 58f, LeaveGame, true, 19); }
            void LeaveGame() { App.Instance.Show("Lobby"); }
            static Color PlayerColor() { Color[] colors = { new Color(1f,.55f,.68f), new Color(1f,.78f,.28f), new Color(.42f,.75f,1f), new Color(.55f,.9f,.7f) }; return colors[Mathf.Clamp(PlayerPrefs.GetInt("sweet_egg_color", 0), 0, colors.Length - 1)]; }
            static void AddBox(string name, Vector3 pos, Vector3 scale, Color color) { var box = GameObject.CreatePrimitive(PrimitiveType.Cube); box.name = name; box.transform.position = pos; box.transform.localScale = scale; box.GetComponent<Renderer>().material.color = color; }
        }

        [Serializable] class MessageEnvelope { public string t; }
        [Serializable] class RoomStateMessage { public string phase; public int countdown; }
        [Serializable] class SnapshotMessage { public string t; public SnapshotState state; }
        [Serializable] class SnapshotState { public string phase; public float phaseLeft; public string winner; public PlayerSnapshot[] players; }
        [Serializable] class PlayerSnapshot { public int uid; public string role; public float x; public float z; public bool morphed; public int propIdx; public bool caught; public bool reveal; }
        [Serializable] class EventMessage { public string kind; public string phase; }
        [Serializable] class ResultMessage { public string winner; }
        [Serializable] class ErrorMessage { public bool ok = true; public string message; }

        class Joystick : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler {
            RectTransform rect; public Vector2 Value { get; private set; }
            void Awake() { rect = transform as RectTransform; }
            public void OnPointerDown(PointerEventData data) { UpdateValue(data); }
            public void OnDrag(PointerEventData data) { UpdateValue(data); }
            public void OnPointerUp(PointerEventData data) { Value = Vector2.zero; }
            void UpdateValue(PointerEventData data) {
                Vector2 local;
                if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(rect, data.position, data.pressEventCamera, out local)) return;
                Vector2 center = rect.rect.center; // pivot 为左上角时，中心不在 (0,0)
                Vector2 delta = local - center;
                Value = Vector2.ClampMagnitude(delta / (rect.rect.width * .5f), 1f);
            }
        }
    }
}
