extends Node
## 应用根节点：全局状态、会话持久化、界面状态机、Toast。

const NetScript := preload("res://scripts/net.gd")
const UI := preload("res://scripts/ui.gd")
const SCREEN_SCRIPTS := {
	"boot": preload("res://scripts/screens/boot_screen.gd"),
	"auth": preload("res://scripts/screens/auth_screen.gd"),
	"lobby": preload("res://scripts/screens/lobby_screen.gd"),
	"mode": preload("res://scripts/screens/mode_screen.gd"),
	"queue": preload("res://scripts/screens/queue_screen.gd"),
	"game": preload("res://scripts/screens/game_screen.gd"),
	"result": preload("res://scripts/screens/result_screen.gd"),
	"profile": preload("res://scripts/screens/profile_screen.gd"),
	"checkin": preload("res://scripts/screens/checkin_screen.gd"),
	"shop": preload("res://scripts/screens/shop_screen.gd"),
	"events": preload("res://scripts/screens/events_screen.gd")
}
const SESSION_PATH := "user://session.json"

var net = null
var user: Dictionary = {}
var config: Dictionary = {}
var session_token: String = ""
var pending_mode: String = "snake"
var pending_match: Dictionary = {}
var last_result: Dictionary = {}
var current_screen: Control = null
var ui_layer: Control = null
var screen_host: Control = null
var fx_layer: Control = null
var bg: TextureRect = null
var _toast_seq: int = 0
var _smoke: bool = false
var _version: String = ""


func _ready() -> void:
	_smoke = OS.get_environment("GAME_SMOKE") == "1" or OS.get_cmdline_user_args().has("--smoke")
	net = NetScript.new()
	net.name = "Net"
	add_child(net)
	_apply_theme()
	_build_backdrop()
	_load_session()
	call_deferred("_apply_safe_area")
	var win := get_window()
	if win != null:
		win.size_changed.connect(_apply_safe_area)
	go("boot")
	if _smoke:
		call_deferred("_run_smoke")


# ============================================================
# 无头自检：GAME_SMOKE=1 或命令行 `-- --smoke`
# 仅在 DEV_MOCK 下运行，走一遍 启动→登录→各页面→匹配→对局→结算→回大厅
# ============================================================

func _run_smoke() -> void:
	if not bool(net.DEV_MOCK):
		print("[smoke] 只支持 DEV_MOCK 模式")
		get_tree().quit(1)
		return
	print("[smoke] start")
	await _smoke_wait(1.2)
	if current_screen == null:
		print("[smoke] FAIL: boot screen missing")
		get_tree().quit(1)
		return
	var res: Dictionary = await net.login("smoke_user", "123456")
	if not res.get("ok", false):
		print("[smoke] FAIL login: ", res)
		get_tree().quit(1)
		return
	var d = res.get("data", {})
	if not (d is Dictionary):
		print("[smoke] FAIL login data")
		get_tree().quit(1)
		return
	var dd: Dictionary = d
	set_session(str(dd.get("token", "")), dd.get("user", {}))
	print("[smoke] logged in, user=", user.get("nickname", ""))
	go("lobby")
	await _smoke_wait(0.7)
	go("profile")
	await _smoke_wait(0.7)
	go("checkin")
	await _smoke_wait(0.7)
	go("shop")
	await _smoke_wait(0.7)
	go("events")
	await _smoke_wait(0.7)
	go("mode")
	await _smoke_wait(0.5)
	pending_mode = "snake"
	pending_match = {}
	last_result = {}
	print("[smoke] queue")
	go("queue")
	# mock：排队 0.9s → matched → 进游戏 → room.ready → 倒计时 3s → 对局（蛇直走撞墙死亡）→ result
	var waited: float = 0.0
	while last_result.is_empty() and waited < 25.0:
		await _smoke_wait(0.5)
		waited += 0.5
	if last_result.is_empty():
		print("[smoke] FAIL: result not received (screen=", _smoke_screen(), ")")
		get_tree().quit(1)
		return
	print("[smoke] got result, rankings=", last_result.get("rankings", []).size())
	await _smoke_wait(1.0)
	go("lobby")
	await _smoke_wait(0.8)
	print("[smoke] OK coins=", int(user.get("coins", 0)), " screen=", _smoke_screen())
	get_tree().quit(0)


func _smoke_screen() -> String:
	if current_screen == null:
		return "none"
	var sc = current_screen.get_script()
	if sc != null and sc.resource_path != "":
		return str(sc.resource_path).get_file()
	return "unknown"


func _smoke_wait(sec: float) -> void:
	await get_tree().create_timer(sec).timeout


func get_app_version() -> String:
	if _version == "":
		var v: String = FileAccess.get_file_as_string("res://VERSION")
		v = v.strip_edges()
		if v == "":
			v = "1.0.0"
		_version = v
	return _version


func _apply_theme() -> void:
	var reg := UI.font_regular()
	if reg != null:
		ThemeDB.fallback_font = reg
		ThemeDB.fallback_font_size = 18


func _build_backdrop() -> void:
	bg = TextureRect.new()
	bg.mouse_filter = Control.MOUSE_FILTER_IGNORE
	bg.expand_mode = TextureRect.EXPAND_IGNORE_SIZE
	bg.stretch_mode = TextureRect.STRETCH_SCALE
	var grad := Gradient.new()
	grad.offsets = PackedFloat32Array([0.0, 0.55, 1.0])
	grad.colors = PackedColorArray([UI.BG_TOP, Color("#0b1726"), UI.BG_BOTTOM])
	var tex := GradientTexture2D.new()
	tex.gradient = grad
	tex.width = 64
	tex.height = 128
	tex.fill = GradientTexture2D.FILL_LINEAR
	tex.fill_from = Vector2(0.0, 0.0)
	tex.fill_to = Vector2(0.4, 1.0)
	bg.texture = tex
	add_child(bg)
	bg.set_anchors_and_offsets_preset(Control.PRESET_FULL_RECT)

	fx_layer = Control.new()
	fx_layer.mouse_filter = Control.MOUSE_FILTER_IGNORE
	add_child(fx_layer)
	fx_layer.set_anchors_and_offsets_preset(Control.PRESET_FULL_RECT)

	# 右上角暖金氛围光
	var g1 := Gradient.new()
	g1.offsets = PackedFloat32Array([0.0, 0.5, 1.0])
	g1.colors = PackedColorArray([Color(1.0, 0.72, 0.28, 0.20), Color(1.0, 0.72, 0.28, 0.05), Color(1.0, 0.72, 0.28, 0.0)])
	var t1 := GradientTexture2D.new()
	t1.gradient = g1
	t1.fill = GradientTexture2D.FILL_RADIAL
	t1.fill_from = Vector2(0.5, 0.5)
	t1.fill_to = Vector2(1.0, 0.5)
	t1.width = 64
	t1.height = 64
	var glow1 := TextureRect.new()
	glow1.texture = t1
	glow1.mouse_filter = Control.MOUSE_FILTER_IGNORE
	glow1.expand_mode = TextureRect.EXPAND_IGNORE_SIZE
	glow1.stretch_mode = TextureRect.STRETCH_SCALE
	glow1.set_anchors_preset(Control.PRESET_TOP_RIGHT)
	glow1.offset_left = -900
	glow1.offset_right = 240
	glow1.offset_top = -340
	glow1.offset_bottom = 600
	fx_layer.add_child(glow1)

	# 左下角青绿氛围光
	var g2 := Gradient.new()
	g2.offsets = PackedFloat32Array([0.0, 0.55, 1.0])
	g2.colors = PackedColorArray([Color(0.24, 0.82, 0.74, 0.16), Color(0.24, 0.82, 0.74, 0.04), Color(0.24, 0.82, 0.74, 0.0)])
	var t2 := GradientTexture2D.new()
	t2.gradient = g2
	t2.fill = GradientTexture2D.FILL_RADIAL
	t2.fill_from = Vector2(0.5, 0.5)
	t2.fill_to = Vector2(1.0, 0.5)
	t2.width = 64
	t2.height = 64
	var glow2 := TextureRect.new()
	glow2.texture = t2
	glow2.mouse_filter = Control.MOUSE_FILTER_IGNORE
	glow2.expand_mode = TextureRect.EXPAND_IGNORE_SIZE
	glow2.stretch_mode = TextureRect.STRETCH_SCALE
	glow2.set_anchors_preset(Control.PRESET_BOTTOM_LEFT)
	glow2.offset_left = -320
	glow2.offset_right = 640
	glow2.offset_top = -420
	glow2.offset_bottom = 340
	fx_layer.add_child(glow2)

	ui_layer = Control.new()
	ui_layer.mouse_filter = Control.MOUSE_FILTER_IGNORE
	add_child(ui_layer)
	ui_layer.set_anchors_and_offsets_preset(Control.PRESET_FULL_RECT)
	var theme2 := UI.make_theme()
	if theme2 != null:
		ui_layer.theme = theme2

	# 安全区容器：刘海屏横屏时自动避让
	screen_host = Control.new()
	screen_host.mouse_filter = Control.MOUSE_FILTER_IGNORE
	ui_layer.add_child(screen_host)
	screen_host.set_anchors_and_offsets_preset(Control.PRESET_FULL_RECT)


func _apply_safe_area() -> void:
	if screen_host == null:
		return
	var win := get_window()
	if win == null:
		return
	var win_size: Vector2 = Vector2(win.size)
	if win_size.x <= 0.0 or win_size.y <= 0.0:
		return
	var vp: Vector2 = get_viewport().get_visible_rect().size
	if vp.x <= 0.0 or vp.y <= 0.0:
		return
	var safe: Rect2i = DisplayServer.get_display_safe_area()
	if safe.size.x <= 0 or safe.size.y <= 0:
		return
	var sx: float = vp.x / win_size.x
	var sy: float = vp.y / win_size.y
	var left_in: float = maxf(0.0, float(safe.position.x) * sx)
	var top_in: float = maxf(0.0, float(safe.position.y) * sy)
	var right_in: float = maxf(0.0, float(win_size.x - float(safe.position.x + safe.size.x)) * sx)
	var bottom_in: float = maxf(0.0, float(win_size.y - float(safe.position.y + safe.size.y)) * sy)
	# 防止异常值把界面压扁
	var max_x: float = vp.x * 0.18
	var max_y: float = vp.y * 0.18
	screen_host.offset_left = minf(left_in, max_x)
	screen_host.offset_top = minf(top_in, max_y)
	screen_host.offset_right = -minf(right_in, max_x)
	screen_host.offset_bottom = -minf(bottom_in, max_y)


func go(screen: String, _data: Dictionary = {}) -> void:
	if not SCREEN_SCRIPTS.has(screen):
		push_error("Unknown screen: " + screen)
		return
	if current_screen != null and is_instance_valid(current_screen):
		current_screen.queue_free()
		current_screen = null
	if bg != null:
		bg.visible = screen != "game"
	if fx_layer != null:
		fx_layer.visible = screen != "game"
	var s = SCREEN_SCRIPTS[screen].new()
	s.app = self
	current_screen = s
	if screen_host != null:
		screen_host.add_child(s)
	else:
		ui_layer.add_child(s)
	s.set_anchors_and_offsets_preset(Control.PRESET_FULL_RECT)
	s.call_deferred("on_mounted")


func toast(msg: String) -> void:
	if ui_layer == null:
		return
	_toast_seq += 1
	var my_seq: int = _toast_seq
	var wrap := CenterContainer.new()
	wrap.mouse_filter = Control.MOUSE_FILTER_IGNORE
	wrap.set_anchors_and_offsets_preset(Control.PRESET_FULL_RECT)
	wrap.offset_bottom = -150
	var p := PanelContainer.new()
	p.mouse_filter = Control.MOUSE_FILTER_IGNORE
	p.add_theme_stylebox_override("panel", UI.stylebox(Color(0.06, 0.08, 0.14, 0.94), 18, UI.STROKE, 1, 14))
	var l := UI.label(msg, 18, UI.TEXT)
	l.autowrap_mode = TextServer.AUTOWRAP_OFF
	p.add_child(l)
	wrap.add_child(p)
	ui_layer.add_child(wrap)
	await get_tree().create_timer(1.9).timeout
	if is_instance_valid(wrap) and my_seq <= _toast_seq:
		wrap.queue_free()


# ============================================================
# 会话
# ============================================================

func _load_session() -> void:
	if not FileAccess.file_exists(SESSION_PATH):
		return
	var f := FileAccess.open(SESSION_PATH, FileAccess.READ)
	if f == null:
		return
	var text: String = f.get_as_text()
	f.close()
	var parsed = JSON.parse_string(text)
	if not (parsed is Dictionary):
		return
	session_token = str(parsed.get("token", ""))
	var cached = parsed.get("user", {})
	if cached is Dictionary and not cached.is_empty():
		user = cached
	if session_token != "":
		net.token = session_token


func _save_session() -> void:
	var f := FileAccess.open(SESSION_PATH, FileAccess.WRITE)
	if f == null:
		return
	f.store_string(JSON.stringify({"token": session_token, "user": user}))
	f.close()


func set_session(token: String, user_data: Dictionary) -> void:
	session_token = token
	net.token = token
	user = user_data
	_save_session()


func apply_user(user_data: Dictionary) -> void:
	if user_data.is_empty():
		return
	user = user_data
	_save_session()


func clear_session() -> void:
	session_token = ""
	net.token = ""
	user = {}
	if FileAccess.file_exists(SESSION_PATH):
		DirAccess.remove_absolute(ProjectSettings.globalize_path(SESSION_PATH))


func sign_out() -> void:
	await net.logout()
	net.ws_close()
	clear_session()
	go("auth")


func set_bg_visible(v: bool) -> void:
	if bg != null:
		bg.visible = v
	if fx_layer != null:
		fx_layer.visible = v
