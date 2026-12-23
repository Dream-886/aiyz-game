extends Node
## 网络层：按 docs/contract.md 接 REST + WebSocket。
## 默认连真服务器（https://game.aiyz.cloud）；设置环境变量 GAME_MOCK=1 或
## GAME_SMOKE=1 时走本地假后端（mock_backend.gd），用于本地开发和 CI 自检。

signal ws_message(msg: Dictionary)
signal ws_state_changed(state: String)

var DEV_MOCK: bool = OS.get_environment("GAME_MOCK") == "1" or OS.get_environment("GAME_SMOKE") == "1"
const API_BASE := "https://game.aiyz.cloud/game-api"
const WS_BASE := "wss://game.aiyz.cloud/game-ws"
const HTTP_TIMEOUT := 15.0
const PING_INTERVAL := 10.0

var token: String = ""
var mock = null
var _ws: WebSocketPeer = null
var _ws_connected: bool = false
var _ping_accum: float = 0.0


func _ready() -> void:
	set_process(true)
	if DEV_MOCK:
		mock = preload("res://scripts/mock_backend.gd").new()
		mock.name = "MockBackend"
		add_child(mock)
		mock.ws_message.connect(_on_mock_message)
		mock.ws_state_changed.connect(_on_mock_state)


func _on_mock_message(msg: Dictionary) -> void:
	ws_message.emit(msg)


func _on_mock_state(state: String) -> void:
	ws_state_changed.emit(state)


func _process(delta: float) -> void:
	if DEV_MOCK:
		return
	if _ws == null:
		return
	_ws.poll()
	var st: int = _ws.get_ready_state()
	if st == WebSocketPeer.STATE_OPEN:
		if not _ws_connected:
			_ws_connected = true
			_ping_accum = 0.0
			ws_state_changed.emit("open")
		while _ws.get_available_packet_count() > 0:
			var pkt: PackedByteArray = _ws.get_packet()
			var parsed = JSON.parse_string(pkt.get_string_from_utf8())
			if parsed is Dictionary:
				ws_message.emit(parsed)
		_ping_accum += delta
		if _ping_accum >= PING_INTERVAL:
			_ping_accum = 0.0
			ws_send({"t": "ping", "ts": int(Time.get_unix_time_from_system() * 1000.0)})
	elif st == WebSocketPeer.STATE_CLOSED:
		if _ws_connected:
			_ws_connected = false
			ws_state_changed.emit("closed")
		_ws = null


# ============================================================
# REST
# ============================================================

func _req(method: String, path: String, body = null) -> Dictionary:
	if DEV_MOCK:
		return await mock.rest(method, path, body)
	var http := HTTPRequest.new()
	add_child(http)
	http.timeout = HTTP_TIMEOUT
	var headers := PackedStringArray(["Content-Type: application/json", "Accept: application/json"])
	if token != "":
		headers.append("Authorization: Bearer " + token)
	var payload: String = ""
	if body != null:
		payload = JSON.stringify(body)
	var err: int = http.request(API_BASE + path, headers, _http_method(method), payload)
	if err != OK:
		http.queue_free()
		return {"ok": false, "error": "network", "message": "无法连接服务器，请检查网络"}
	var res: Array = await http.request_completed
	http.queue_free()
	var code: int = int(res[1])
	var body_bytes: PackedByteArray = res[3]
	var text: String = body_bytes.get_string_from_utf8()
	var parsed = JSON.parse_string(text)
	if parsed is Dictionary:
		if parsed.has("ok"):
			return parsed
		if code >= 200 and code < 300:
			return {"ok": true, "data": parsed}
		return {"ok": false, "error": "http_" + str(code), "message": str(parsed.get("message", "请求失败"))}
	if code >= 200 and code < 300:
		return {"ok": true, "data": {}}
	return {"ok": false, "error": "http_" + str(code), "message": "服务器返回异常（" + str(code) + "）"}


func _http_method(method: String) -> int:
	if method == "POST":
		return HTTPClient.METHOD_POST
	if method == "PUT":
		return HTTPClient.METHOD_PUT
	if method == "DELETE":
		return HTTPClient.METHOD_DELETE
	if method == "PATCH":
		return HTTPClient.METHOD_PATCH
	return HTTPClient.METHOD_GET


func fetch_config() -> Dictionary:
	return await _req("GET", "/config")


func register(username: String, password: String, nickname: String) -> Dictionary:
	return await _req("POST", "/auth/register", {"username": username, "password": password, "nickname": nickname})


func login(username: String, password: String) -> Dictionary:
	return await _req("POST", "/auth/login", {"username": username, "password": password})


func logout() -> Dictionary:
	return await _req("POST", "/auth/logout", {})


func fetch_me() -> Dictionary:
	return await _req("GET", "/me")


func update_profile(nickname: String, avatar: String) -> Dictionary:
	var body: Dictionary = {}
	if nickname != "":
		body["nickname"] = nickname
	if avatar != "":
		body["avatar"] = avatar
	return await _req("POST", "/me/profile", body)


func fetch_checkin() -> Dictionary:
	return await _req("GET", "/checkin")


func do_checkin() -> Dictionary:
	return await _req("POST", "/checkin", {})


func fetch_shop() -> Dictionary:
	return await _req("GET", "/shop")


func buy_item(item_id: int) -> Dictionary:
	return await _req("POST", "/shop/buy", {"itemId": item_id})


func fetch_me_items() -> Dictionary:
	return await _req("GET", "/me/items")


func fetch_events() -> Dictionary:
	return await _req("GET", "/events")


func claim_event(event_id: int) -> Dictionary:
	return await _req("POST", "/events/" + str(event_id) + "/claim", {})


# ============================================================
# WebSocket
# ============================================================

func ws_connect() -> void:
	if DEV_MOCK:
		mock.ws_connect(token)
		return
	ws_close()
	_ws = WebSocketPeer.new()
	var url: String = WS_BASE + "?token=" + token.uri_encode()
	var err: int = _ws.connect_to_url(url)
	if err != OK:
		_ws = null
		ws_state_changed.emit("error")


func ws_close() -> void:
	if DEV_MOCK:
		mock.ws_close()
		return
	if _ws != null:
		_ws.close()
		_ws = null
	if _ws_connected:
		_ws_connected = false
		ws_state_changed.emit("closed")


func ws_send(msg: Dictionary) -> bool:
	if DEV_MOCK:
		mock.ws_send(msg)
		return true
	if _ws == null or _ws.get_ready_state() != WebSocketPeer.STATE_OPEN:
		return false
	var err: int = _ws.send_text(JSON.stringify(msg))
	return err == OK


func is_ws_open() -> bool:
	if DEV_MOCK:
		return mock != null and bool(mock._ws_open)
	return _ws != null and _ws.get_ready_state() == WebSocketPeer.STATE_OPEN
