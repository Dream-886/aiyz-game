extends Node
## DEV_MOCK 本地假后端：和 docs/contract.md 同结构的 REST + WS 消息，
## 内含一个贪吃蛇本地模拟，方便服务端未上线时把全部流程跑通。
## 注意：这里的业务数据都是「示例数据」，仅用于界面联调。

signal ws_message(msg: Dictionary)
signal ws_state_changed(state: String)

const GRID_W := 20
const GRID_H := 20
const TICK := 0.2
const BOT_UID := 9002

var tokens: Dictionary = {}
var user: Dictionary = {
	"id": 1,
	"username": "dream",
	"nickname": "Dream",
	"avatar": "avatar_1",
	"coins": 140,
	"level": 3,
	"exp": 40,
	"wins": 2,
	"matches": 5,
	"createdAt": "2026-12-24T01:00:00.000Z"
}
var _owned: Array = []
var _checkin_streak: int = 2
var _checked_today: bool = false
var _checkin_days: Array = [
	{"day": 1, "reward": 10}, {"day": 2, "reward": 10}, {"day": 3, "reward": 15},
	{"day": 4, "reward": 15}, {"day": 5, "reward": 20}, {"day": 6, "reward": 20},
	{"day": 7, "reward": 50}
]
var _events: Array = [
	{"id": 1, "title": "新手见面礼", "desc": "登录即可领取 20 金币", "startAt": "2026-12-01T00:00:00.000Z", "endAt": "2027-01-31T23:59:59.000Z", "rule": "登录一次", "progress": 1, "target": 1, "reward": 20, "rewardType": "coins", "claimed": false},
	{"id": 2, "title": "贪吃蛇初体验", "desc": "完成 3 局贪吃蛇", "startAt": "2026-12-01T00:00:00.000Z", "endAt": "2027-01-31T23:59:59.000Z", "rule": "完成对局 3 局", "progress": 1, "target": 3, "reward": 30, "rewardType": "coins", "claimed": false},
	{"id": 3, "title": "签到达人", "desc": "连续签到 7 天", "startAt": "2026-12-01T00:00:00.000Z", "endAt": "2027-01-31T23:59:59.000Z", "rule": "连续签到 7 天", "progress": 2, "target": 7, "reward": 50, "rewardType": "coins", "claimed": false}
]
var _shop: Array = [
	{"id": 101, "type": "skin", "name": "霓虹绿", "desc": "薄荷绿发光蛇身", "price": 80, "icon": "", "owned": false},
	{"id": 102, "type": "skin", "name": "烈焰橙", "desc": "橙红渐变蛇身", "price": 120, "icon": "", "owned": false},
	{"id": 103, "type": "frame", "name": "星光头像框", "desc": "金色描边头像框", "price": 150, "icon": "", "owned": false},
	{"id": 104, "type": "skin", "name": "深海蓝", "desc": "冷静的深蓝蛇身", "price": 100, "icon": "", "owned": false}
]

# ---- WS 模拟状态 ----
var _ws_open: bool = false
var _hello_pending: bool = false
var _phase: String = "idle"  # idle / queue / waiting / countdown / playing / ended
var _queue_timer: float = 0.0
var _countdown_elapsed: float = 0.0
var _countdown_sent: int = 0
var _sim_accum: float = 0.0
var _sim_elapsed: float = 0.0
var _tick: int = 0
var _snakes: Array = []
var _foods: Array = []
var _seed: int = 20261224


func _ready() -> void:
	set_process(true)


# ============================================================
# REST（示例数据）
# ============================================================

func rest(method: String, path: String, body) -> Dictionary:
	await get_tree().process_frame
	await get_tree().create_timer(0.12).timeout
	var p: String = path
	if p.contains("?"):
		p = p.split("?")[0]
	if method == "GET" and p == "/config":
		return _ok({
			"minVersion": "1.0.0",
			"maintenance": false,
			"notice": "",
			"modes": [{"id": "snake", "name": "贪吃蛇", "enabled": true, "players": 4}]
		})
	if method == "POST" and p == "/auth/register":
		return _mock_register(body)
	if method == "POST" and p == "/auth/login":
		return _mock_login(body)
	if method == "POST" and p == "/auth/logout":
		return _ok({})
	if method == "GET" and p == "/me":
		return _ok(user.duplicate(true))
	if method == "POST" and p == "/me/profile":
		if body is Dictionary:
			if body.has("nickname") and str(body["nickname"]).strip_edges() != "":
				user["nickname"] = str(body["nickname"]).strip_edges().substr(0, 16)
			if body.has("avatar") and str(body["avatar"]) != "":
				user["avatar"] = str(body["avatar"])
		return _ok(user.duplicate(true))
	if method == "GET" and p == "/checkin":
		var idx: int = _checkin_streak + 1 if _checked_today == false else _checkin_streak
		idx = clampi(idx, 1, 7)
		return _ok({
			"canCheckin": not _checked_today,
			"streak": _checkin_streak,
			"todayIndex": idx,
			"days": _checkin_days.duplicate(true)
		})
	if method == "POST" and p == "/checkin":
		if _checked_today:
			return _fail(409, "already_checked", "今天已经签到过了")
		_checked_today = true
		_checkin_streak = clampi(_checkin_streak + 1, 1, 7)
		var reward: int = int(_checkin_days[_checkin_streak - 1]["reward"])
		user["coins"] = int(user["coins"]) + reward
		return _ok({"reward": reward, "coins": int(user["coins"]), "streak": _checkin_streak})
	if method == "GET" and p == "/shop":
		var out: Array = []
		for it in _shop:
			var d: Dictionary = it.duplicate(true)
			d["owned"] = _owned.has(int(d["id"]))
			out.append(d)
		return _ok(out)
	if method == "POST" and p == "/shop/buy":
		var item_id: int = int(body.get("itemId", 0)) if body is Dictionary else 0
		var target: Dictionary = {}
		for it in _shop:
			if int(it["id"]) == item_id:
				target = it
				break
		if target.is_empty():
			return _fail(404, "item_not_found", "商品不存在")
		if _owned.has(item_id):
			return _fail(409, "already_owned", "已经拥有该物品")
		var price: int = int(target["price"])
		if int(user["coins"]) < price:
			return _fail(400, "insufficient_coins", "金币不足")
		user["coins"] = int(user["coins"]) - price
		_owned.append(item_id)
		return _ok({"coins": int(user["coins"]), "owned": _owned.duplicate()})
	if method == "GET" and p == "/me/items":
		return _ok({"items": _owned.duplicate()})
	if method == "GET" and p == "/events":
		return _ok(_events.duplicate(true))
	if method == "POST" and p.begins_with("/events/") and p.ends_with("/claim"):
		var seg := p.split("/")
		var eid: int = int(seg[2]) if seg.size() >= 3 else 0
		for ev in _events:
			if int(ev["id"]) == eid:
				if bool(ev["claimed"]):
					return _fail(409, "already_claimed", "已经领取过了")
				if int(ev["progress"]) < int(ev["target"]):
					return _fail(400, "not_completed", "任务尚未完成")
				ev["claimed"] = true
				var reward2: int = int(ev["reward"])
				user["coins"] = int(user["coins"]) + reward2
				return _ok({"reward": reward2, "coins": int(user["coins"])})
		return _fail(404, "event_not_found", "活动不存在")
	return _fail(404, "not_found", "接口不存在：" + p)


func _mock_register(body) -> Dictionary:
	if not (body is Dictionary):
		return _fail(400, "bad_request", "参数错误")
	var uname: String = str(body.get("username", "")).strip_edges()
	var passwd: String = str(body.get("password", ""))
	var nick: String = str(body.get("nickname", "")).strip_edges()
	var re := RegEx.new()
	re.compile("^[A-Za-z0-9_]{3,20}$")
	if re.search(uname) == null and uname != "dream":
		return _fail(400, "invalid_username", "用户名需为 3-20 位字母数字下划线")
	if passwd.length() < 6:
		return _fail(400, "invalid_password", "密码至少 6 位")
	if nick == "":
		return _fail(400, "invalid_nickname", "请填写昵称")
	user["username"] = uname
	user["nickname"] = nick.substr(0, 16)
	user["avatar"] = "avatar_1"
	user["coins"] = 100
	user["level"] = 1
	user["exp"] = 0
	user["wins"] = 0
	user["matches"] = 0
	var token := "mock-token-" + str(Time.get_unix_time_from_system())
	tokens[token] = user["id"]
	return _ok({"token": token, "user": user.duplicate(true)})


func _mock_login(body) -> Dictionary:
	if not (body is Dictionary):
		return _fail(400, "bad_request", "参数错误")
	var uname: String = str(body.get("username", "")).strip_edges()
	var passwd: String = str(body.get("password", ""))
	if uname == "" or passwd.length() < 6:
		return _fail(401, "invalid_credentials", "用户名或密码错误（密码至少 6 位）")
	if user["username"] != uname:
		user["username"] = uname
		user["nickname"] = uname.substr(0, 16)
	var token := "mock-token-" + str(Time.get_unix_time_from_system())
	tokens[token] = user["id"]
	return _ok({"token": token, "user": user.duplicate(true)})


func _ok(data) -> Dictionary:
	return {"ok": true, "data": data}


func _fail(code: int, error: String, message: String) -> Dictionary:
	return {"ok": false, "error": error, "message": message, "status": code}


# ============================================================
# WS 模拟
# ============================================================

func ws_connect(_token: String) -> void:
	if _ws_open:
		return
	_ws_open = true
	_hello_pending = true
	set_process(true)


func ws_close() -> void:
	_ws_open = false
	_phase = "idle"
	_snakes = []
	_foods = []
	ws_state_changed.emit("closed")


func ws_send(msg: Dictionary) -> void:
	if not _ws_open:
		return
	var t: String = str(msg.get("t", ""))
	if t == "ping":
		ws_message.emit({"t": "pong", "ts": msg.get("ts", 0)})
	elif t == "queue.join":
		_phase = "queue"
		_queue_timer = 0.9
		ws_message.emit({"t": "queue.joined", "mode": str(msg.get("mode", "snake")), "need": 2})
	elif t == "queue.leave":
		_phase = "idle"
		_snakes = []
		_foods = []
		ws_message.emit({"t": "queue.left"})
	elif t == "room.ready":
		if _phase == "waiting":
			_begin_countdown()
	elif t == "input":
		if _phase == "playing" and _snakes.size() > 0:
			var d: Vector2i = _dir_from_name(str(msg.get("dir", "")))
			if d != Vector2i.ZERO:
				_snakes[0]["pending_dir"] = d


func _process(delta: float) -> void:
	if not _ws_open:
		return
	if _hello_pending:
		_hello_pending = false
		ws_state_changed.emit("open")
		ws_message.emit({"t": "hello", "user": user.duplicate(true)})
	if _phase == "queue":
		_queue_timer -= delta
		if _queue_timer <= 0.0:
			_start_match()
	elif _phase == "countdown":
		_countdown_elapsed += delta
		var remain: int = int(ceil(3.0 - _countdown_elapsed))
		remain = clampi(remain, 0, 3)
		if remain != _countdown_sent and remain > 0:
			_countdown_sent = remain
			_emit_room_state("countdown", remain)
		if _countdown_elapsed >= 3.0:
			_start_playing()
	elif _phase == "playing":
		_sim_elapsed += delta
		_sim_accum += delta
		while _sim_accum >= TICK and _phase == "playing":
			_sim_accum -= TICK
			_step_sim()
			_emit_snapshot()
		if _phase == "playing" and _sim_elapsed >= 40.0:
			_finish_match()


func _start_match() -> void:
	_phase = "waiting"
	_seed = 20261224
	var me_name: String = str(user["nickname"])
	ws_message.emit({
		"t": "matched",
		"roomId": "r-mock01",
		"mode": "snake",
		"seed": _seed,
		"players": [
			{"id": int(user["id"]), "nickname": me_name, "avatar": str(user["avatar"])},
			{"id": BOT_UID, "nickname": "鱼丸", "avatar": "avatar_5"}
		]
	})
	_emit_room_state("waiting", 0)


func _begin_countdown() -> void:
	_phase = "countdown"
	_countdown_elapsed = 0.0
	_countdown_sent = 3
	_emit_room_state("countdown", 3)


func _emit_room_state(phase: String, countdown: int) -> void:
	var players: Array = [
		{"id": int(user["id"]), "nickname": str(user["nickname"]), "avatar": str(user["avatar"]), "ready": phase != "waiting"},
		{"id": BOT_UID, "nickname": "鱼丸", "avatar": "avatar_5", "ready": phase != "waiting"}
	]
	ws_message.emit({"t": "room.state", "phase": phase, "countdown": countdown, "players": players})


func _start_playing() -> void:
	_phase = "playing"
	_sim_accum = 0.0
	_sim_elapsed = 0.0
	_tick = 0
	_snakes = [
		{"uid": int(user["id"]), "nickname": str(user["nickname"]), "alive": true, "body": [Vector2i(8, 10), Vector2i(7, 10), Vector2i(6, 10)], "dir": Vector2i(1, 0), "pending_dir": Vector2i(1, 0), "score": 0},
		{"uid": BOT_UID, "nickname": "鱼丸", "alive": true, "body": [Vector2i(11, 10), Vector2i(12, 10), Vector2i(13, 10)], "dir": Vector2i(-1, 0), "pending_dir": Vector2i(-1, 0), "score": 0}
	]
	_foods = []
	for i in range(3):
		_spawn_food()
	_emit_room_state("playing", 0)
	_emit_snapshot()


func _dir_from_name(dir_name: String) -> Vector2i:
	match dir_name:
		"up":
			return Vector2i(0, -1)
		"down":
			return Vector2i(0, 1)
		"left":
			return Vector2i(-1, 0)
		"right":
			return Vector2i(1, 0)
	return Vector2i.ZERO


func _occupied(cell: Vector2i) -> bool:
	for s in _snakes:
		for b in s["body"]:
			if b == cell:
				return true
	for f in _foods:
		if f == cell:
			return true
	return false


func _spawn_food() -> void:
	var rng := RandomNumberGenerator.new()
	rng.seed = _seed + _tick * 131 + _foods.size() * 17 + 7
	var tries: int = 0
	while tries < 200:
		var c := Vector2i(rng.randi_range(0, GRID_W - 1), rng.randi_range(0, GRID_H - 1))
		if not _occupied(c):
			_foods.append(c)
			return
		tries += 1


func _step_sim() -> void:
	_tick += 1
	for idx in range(_snakes.size()):
		var s: Dictionary = _snakes[idx]
		if not bool(s["alive"]):
			continue
		var cur: Vector2i = s["dir"]
		var want: Vector2i = s["pending_dir"]
		if want != Vector2i.ZERO and want != -cur:
			s["dir"] = want
		var dir: Vector2i = s["dir"]
		if idx == 1:
			dir = _bot_dir(s)
			s["dir"] = dir
		var body: Array = s["body"]
		var head: Vector2i = body[0]
		var next: Vector2i = head + dir
		var hit: bool = next.x < 0 or next.x >= GRID_W or next.y < 0 or next.y >= GRID_H
		if not hit:
			for other in _snakes:
				var ob: Array = other["body"]
				var limit: int = ob.size()
				if int(other["uid"]) == int(s["uid"]) and limit > 1:
					limit -= 1
				for i in range(limit):
					if ob[i] == next:
						hit = true
						break
				if hit:
					break
		if hit:
			s["alive"] = false
			continue
		var ate: bool = _foods.has(next)
		if ate:
			_foods.erase(next)
			s["score"] = int(s["score"]) + 1
		body.push_front(next)
		if not ate:
			body.pop_back()
		else:
			_spawn_food()
	# 结束判定：任何一条蛇死亡或时间到
	var player_dead: bool = not bool(_snakes[0]["alive"])
	var bot_dead: bool = not bool(_snakes[1]["alive"])
	if player_dead or bot_dead:
		_finish_match()


func _bot_dir(s: Dictionary) -> Vector2i:
	var cur: Vector2i = s["dir"]
	var head: Vector2i = s["body"][0]
	var options: Array = [cur, Vector2i(cur.y, -cur.x), Vector2i(-cur.y, cur.x)]
	for d in options:
		var dv: Vector2i = d
		if dv == -cur:
			continue
		var nxt: Vector2i = head + dv
		if nxt.x < 0 or nxt.x >= GRID_W or nxt.y < 0 or nxt.y >= GRID_H:
			continue
		if _occupied(nxt) and not _foods.has(nxt):
			continue
		return dv
	return cur


func _emit_snapshot() -> void:
	var snakes_out: Array = []
	for s in _snakes:
		var body_out: Array = []
		for b in s["body"]:
			var v: Vector2i = b
			body_out.append([v.x, v.y])
		snakes_out.append({"uid": int(s["uid"]), "alive": bool(s["alive"]), "body": body_out})
	var foods_out: Array = []
	for f in _foods:
		var fv: Vector2i = f
		foods_out.append([fv.x, fv.y])
	ws_message.emit({
		"t": "snapshot",
		"tick": _tick,
		"state": {"grid": {"w": GRID_W, "h": GRID_H}, "foods": foods_out, "snakes": snakes_out}
	})


func _finish_match() -> void:
	if _phase == "ended":
		return
	_phase = "ended"
	var my_award: int = 0
	var sorted: Array = []
	for s in _snakes:
		sorted.append(s)
	sorted.sort_custom(func(a, b): return int(a["score"]) > int(b["score"]) or (int(a["score"]) == int(b["score"]) and bool(a["alive"]) and not bool(b["alive"])))
	var rankings: Array = []
	for i in range(sorted.size()):
		var s: Dictionary = sorted[i]
		var rank: int = i + 1
		var coins: int = 10
		if rank == 1:
			coins = 40
		elif rank == 2:
			coins = 25
		elif rank == 3:
			coins = 15
		if int(s["uid"]) == int(user["id"]):
			my_award = coins
			user["coins"] = int(user["coins"]) + coins
			user["matches"] = int(user["matches"]) + 1
			if rank == 1:
				user["wins"] = int(user["wins"]) + 1
			user["exp"] = int(user["exp"]) + 10
		rankings.append({
			"userId": int(s["uid"]),
			"nickname": str(s["nickname"]),
			"avatar": "avatar_5" if int(s["uid"]) == BOT_UID else str(user["avatar"]),
			"rank": rank,
			"score": int(s["score"]),
			"coins": coins
		})
	# 更新活动进度（示例）
	for ev in _events:
		if int(ev["id"]) == 2 and not bool(ev["claimed"]):
			ev["progress"] = mini(int(ev["progress"]) + 1, int(ev["target"]))
	# 与服务端一致：result.coins 是本局获得的金币，不是余额
	ws_message.emit({"t": "result", "rankings": rankings, "coins": my_award})
