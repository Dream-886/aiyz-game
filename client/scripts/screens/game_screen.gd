extends Control
## 3D 贪吃蛇对局场景：3D 棋盘 + 蛇块插值 + 发光食物 + HUD + 滑动/方向键操作。

const UI := preload("res://scripts/ui.gd")
const AvatarView := preload("res://scripts/avatar_view.gd")

const CELL := 1.0
const DEFAULT_GRID := 20
const BLOCK_SIZE := 0.74
const PLAYER_COLORS := [
	Color(0.263, 0.902, 0.702), Color(1.0, 0.784, 0.341), Color(0.416, 0.659, 1.0), Color(1.0, 0.435, 0.569)
]

var app = null
var _world: Node3D = null
var _cam: Camera3D = null
var _grid_w: int = DEFAULT_GRID
var _grid_h: int = DEFAULT_GRID
var _block_mesh: BoxMesh = null
var _food_mesh: SphereMesh = null
var _food_mat: StandardMaterial3D = null
var _food_nodes: Array = []
var _snake_nodes: Dictionary = {}      # uid(int) -> Array[MeshInstance3D]
var _snake_mats: Dictionary = {}       # uid(int) -> StandardMaterial3D
var _players: Array = []               # [{id, nickname, avatar}]
var _player_chips: Dictionary = {}     # uid(int) -> {dot: ColorRect, label: Label, node: Control}
var _my_uid: int = 0
var _phase: String = "waiting"
var _seq: int = 0
var _swipe_start: Vector2 = Vector2.ZERO
var _swipe_active: bool = false
var _countdown_left: float = 0.0
var _countdown_shown: int = 0
var _ready_sent: bool = false
var _finished: bool = false
var _reconnect_attempts: int = 0
var _reconnecting: bool = false
var _length_label: Label = null
var _status_label: Label = null
var _countdown_label: Label = null
var _players_row: HBoxContainer = null
var _hud_root: Control = null
var _controls_root: Control = null
var _round_time: float = 0.0


func _ready() -> void:
	mouse_filter = Control.MOUSE_FILTER_IGNORE
	_setup_match_data()
	_build_3d()
	_build_hud()
	_build_controls()
	app.net.ws_message.connect(_on_ws_message)
	app.net.ws_state_changed.connect(_on_ws_state)
	call_deferred("_send_ready")


func on_mounted() -> void:
	pass


func _setup_match_data() -> void:
	var m: Dictionary = app.pending_match
	var players = m.get("players", [])
	if players is Array:
		for p in players:
			if p is Dictionary:
				_players.append(p)
	var me: Dictionary = app.user
	_my_uid = int(me.get("id", 0))
	if _players.is_empty():
		_players = [{"id": _my_uid, "nickname": str(me.get("nickname", "我")), "avatar": str(me.get("avatar", "avatar_1"))}]


func _send_ready() -> void:
	if _ready_sent:
		return
	_ready_sent = true
	if app.net.is_ws_open():
		app.net.ws_send({"t": "room.ready"})
		if _status_label != null:
			_status_label.text = "等待其他玩家准备…"
	else:
		app.net.ws_connect()
		await app.net.ws_state_changed
		if is_instance_valid(self) and app.net.is_ws_open():
			app.net.ws_send({"t": "room.ready"})
		elif is_instance_valid(self):
			_set_status("连接已断开，请返回大厅重试")


# ============================================================
# 3D 场景
# ============================================================

func _build_3d() -> void:
	_world = Node3D.new()
	_world.name = "SnakeWorld"
	add_child(_world)

	var env := Environment.new()
	env.background_mode = Environment.BG_COLOR
	env.background_color = Color("#07121c")
	env.ambient_light_source = Environment.AMBIENT_SOURCE_COLOR
	env.ambient_light_color = Color("#a9c7e6")
	env.ambient_light_energy = 0.6
	env.tonemap_mode = Environment.TONE_MAPPER_FILMIC
	var we := WorldEnvironment.new()
	we.environment = env
	_world.add_child(we)

	var light := DirectionalLight3D.new()
	light.light_color = Color(1.0, 0.96, 0.88)
	light.light_energy = 1.15
	light.rotation_degrees = Vector3(-54, -32, 0)
	light.shadow_enabled = false
	_world.add_child(light)

	var fill := DirectionalLight3D.new()
	fill.light_color = Color(0.45, 0.85, 0.78)
	fill.light_energy = 0.35
	fill.rotation_degrees = Vector3(-30, 140, 0)
	fill.shadow_enabled = false
	_world.add_child(fill)

	_cam = Camera3D.new()
	_cam.fov = 50.0
	_cam.near = 0.5
	_cam.far = 200.0
	_cam.current = true
	_world.add_child(_cam)
	_cam.position = Vector3(0.0, 20.8, 15.6)
	_cam.look_at(Vector3(0.0, 0.0, 0.6), Vector3.UP)

	# 棋盘底座
	var base_mesh := BoxMesh.new()
	base_mesh.size = Vector3(GRID_SIZE() + 1.0, 0.5, GRID_SIZE() + 1.0)
	var base := MeshInstance3D.new()
	base.mesh = base_mesh
	base.material_override = _make_mat(Color("#0c1a2c"), 0.0)
	base.position = Vector3(0.0, -0.28, 0.0)
	base.cast_shadow = 0
	_world.add_child(base)

	# 网格线
	var line_mat := _make_mat(Color("#1c3554"), 0.25)
	var half: float = GRID_SIZE() * 0.5
	for i in range(DEFAULT_GRID + 1):
		var off: float = -half + float(i) * CELL
		var lx := BoxMesh.new()
		lx.size = Vector3(0.035, 0.02, GRID_SIZE() * CELL)
		var mx := MeshInstance3D.new()
		mx.mesh = lx
		mx.material_override = line_mat
		mx.position = Vector3(off, 0.0, 0.0)
		mx.cast_shadow = 0
		_world.add_child(mx)
		var lz := BoxMesh.new()
		lz.size = Vector3(GRID_SIZE() * CELL, 0.02, 0.035)
		var mz := MeshInstance3D.new()
		mz.mesh = lz
		mz.material_override = line_mat
		mz.position = Vector3(0.0, 0.0, off)
		mz.cast_shadow = 0
		_world.add_child(mz)

	# 四周围墙
	var wall_mat := _make_mat(Color("#213f61"), 0.18)
	var wall_h: float = 0.85
	var wall_t: float = 0.5
	var span: float = GRID_SIZE() * CELL + wall_t
	var wall_specs: Array = [
		[Vector3(0.0, wall_h * 0.5, -half - wall_t * 0.5), Vector3(span, wall_h, wall_t)],
		[Vector3(0.0, wall_h * 0.5, half + wall_t * 0.5), Vector3(span, wall_h, wall_t)],
		[Vector3(-half - wall_t * 0.5, wall_h * 0.5, 0.0), Vector3(wall_t, wall_h, span)],
		[Vector3(half + wall_t * 0.5, wall_h * 0.5, 0.0), Vector3(wall_t, wall_h, span)]
	]
	for spec in wall_specs:
		var pos: Vector3 = spec[0]
		var siz: Vector3 = spec[1]
		var wm := BoxMesh.new()
		wm.size = siz
		var w := MeshInstance3D.new()
		w.mesh = wm
		w.material_override = wall_mat
		w.position = pos
		w.cast_shadow = 0
		_world.add_child(w)

	# 方块与食物共享网格
	_block_mesh = BoxMesh.new()
	_block_mesh.size = Vector3(BLOCK_SIZE, BLOCK_SIZE, BLOCK_SIZE)
	_food_mesh = SphereMesh.new()
	_food_mesh.radius = 0.3
	_food_mesh.height = 0.6
	_food_mesh.radial_segments = 16
	_food_mesh.rings = 8
	_food_mat = _make_mat(Color("#ffc857"), 1.1)


func GRID_SIZE() -> int:
	return DEFAULT_GRID


func _make_mat(col: Color, emission_energy: float) -> StandardMaterial3D:
	var m := StandardMaterial3D.new()
	m.albedo_color = col
	m.roughness = 0.38
	m.metallic = 0.0
	if emission_energy > 0.0:
		m.emission_enabled = true
		m.emission = col
		m.emission_energy_multiplier = emission_energy
	else:
		m.emission_enabled = false
	return m


func _cell_to_world(x: int, y: int) -> Vector3:
	return Vector3(
		(float(x) - float(_grid_w - 1) * 0.5) * CELL,
		0.42,
		(float(y) - float(_grid_h - 1) * 0.5) * CELL
	)


func _snake_material(uid: int) -> StandardMaterial3D:
	if _snake_mats.has(uid):
		return _snake_mats[uid]
	var idx: int = 0
	for i in range(_players.size()):
		var p: Dictionary = _players[i]
		if int(p.get("id", 0)) == uid:
			idx = i
			break
	var col: Color = PLAYER_COLORS[idx % PLAYER_COLORS.size()]
	var mat := _make_mat(col, 0.55)
	_snake_mats[uid] = mat
	return mat


func _apply_snapshot(state: Dictionary) -> void:
	var grid = state.get("grid", {})
	if grid is Dictionary:
		_grid_w = int(grid.get("w", DEFAULT_GRID))
		_grid_h = int(grid.get("h", DEFAULT_GRID))
	_update_foods(state.get("foods", []))
	var snakes = state.get("snakes", [])
	if snakes is Array:
		for s in snakes:
			if s is Dictionary:
				_update_snake(s)


func _update_foods(foods) -> void:
	var f_list: Array = []
	if foods is Array:
		f_list = foods
	while _food_nodes.size() < f_list.size():
		var mi := MeshInstance3D.new()
		mi.mesh = _food_mesh
		mi.material_override = _food_mat
		mi.cast_shadow = 0
		_world.add_child(mi)
		_food_nodes.append(mi)
	while _food_nodes.size() > f_list.size():
		var node = _food_nodes.pop_back()
		if is_instance_valid(node):
			node.queue_free()
	for i in range(f_list.size()):
		var f = f_list[i]
		if f is Array and f.size() >= 2:
			var fx: int = int(f[0])
			var fy: int = int(f[1])
			var node: MeshInstance3D = _food_nodes[i]
			var target: Vector3 = _cell_to_world(fx, fy) + Vector3(0.0, 0.16, 0.0)
			node.set_meta("target", target)
			if not bool(node.get_meta("placed", false)):
				node.position = target
				node.set_meta("placed", true)


func _update_snake(s: Dictionary) -> void:
	var uid: int = int(s.get("uid", 0))
	var alive: bool = bool(s.get("alive", true))
	var body = s.get("body", [])
	if not (body is Array):
		body = []
	var mat := _snake_material(uid)
	if alive:
		var idx: int = 0
		for i in range(_players.size()):
			var p: Dictionary = _players[i]
			if int(p.get("id", 0)) == uid:
				idx = i
				break
		var col: Color = PLAYER_COLORS[idx % PLAYER_COLORS.size()]
		mat.albedo_color = col
		mat.emission_enabled = true
		mat.emission = col
		mat.emission_energy_multiplier = 0.55
	else:
		mat.albedo_color = Color("#3a4557")
		mat.emission_enabled = false

	var nodes: Array = []
	if _snake_nodes.has(uid):
		nodes = _snake_nodes[uid]
	else:
		_snake_nodes[uid] = nodes

	while nodes.size() < body.size():
		var mi := MeshInstance3D.new()
		mi.mesh = _block_mesh
		mi.material_override = mat
		mi.cast_shadow = 0
		_world.add_child(mi)
		nodes.append(mi)
	while nodes.size() > body.size():
		var extra = nodes.pop_back()
		if is_instance_valid(extra):
			extra.queue_free()

	for i in range(body.size()):
		var cell = body[i]
		if not (cell is Array) or cell.size() < 2:
			continue
		var cx: int = int(cell[0])
		var cy: int = int(cell[1])
		var node: MeshInstance3D = nodes[i]
		var target: Vector3 = _cell_to_world(cx, cy)
		node.set_meta("target", target)
		if i == 0:
			node.scale = Vector3(1.14, 1.14, 1.14)
		else:
			node.scale = Vector3.ONE
		if not bool(node.get_meta("placed", false)):
			node.position = target
			node.set_meta("placed", true)

	if uid == _my_uid and _length_label != null:
		_length_label.text = "长度 " + str(body.size())


func _set_player_alive(uid: int, alive: bool) -> void:
	if not _player_chips.has(uid):
		return
	var chip: Dictionary = _player_chips[uid]
	var dot: ColorRect = chip["dot"]
	var lbl: Label = chip["label"]
	if alive:
		dot.modulate = Color(1, 1, 1, 1)
		lbl.add_theme_color_override("font_color", UI.TEXT)
	else:
		dot.modulate = Color(1, 1, 1, 0.25)
		lbl.add_theme_color_override("font_color", UI.MUTED)


# ============================================================
# HUD 与操作
# ============================================================

func _build_hud() -> void:
	_hud_root = Control.new()
	_hud_root.mouse_filter = Control.MOUSE_FILTER_IGNORE
	add_child(_hud_root)
	_hud_root.set_anchors_and_offsets_preset(Control.PRESET_FULL_RECT)

	# 顶部横条：左上房间信息 + 退出，右上玩家列表 + 长度
	var top_margin := MarginContainer.new()
	top_margin.mouse_filter = Control.MOUSE_FILTER_IGNORE
	top_margin.add_theme_constant_override("margin_left", 22)
	top_margin.add_theme_constant_override("margin_right", 22)
	top_margin.add_theme_constant_override("margin_top", 14)
	top_margin.add_theme_constant_override("margin_bottom", 4)
	_hud_root.add_child(top_margin)
	top_margin.set_anchors_preset(Control.PRESET_TOP_WIDE)
	top_margin.offset_left = 0
	top_margin.offset_right = 0
	top_margin.offset_top = 0
	top_margin.offset_bottom = 86

	var top_row := UI.hbox(10)
	top_row.mouse_filter = Control.MOUSE_FILTER_IGNORE
	top_margin.add_child(top_row)

	var room_id: String = str(app.pending_match.get("roomId", ""))
	var room_pill := UI.pill("贪吃蛇 · " + room_id, UI.GOLD)
	room_pill.size_flags_vertical = Control.SIZE_SHRINK_CENTER
	top_row.add_child(room_pill)
	var exit_btn := UI.small_button("退出", false)
	exit_btn.custom_minimum_size = Vector2(72, 40)
	exit_btn.size_flags_vertical = Control.SIZE_SHRINK_CENTER
	exit_btn.pressed.connect(_on_exit)
	top_row.add_child(exit_btn)
	top_row.add_child(UI.hspacer())

	_length_label = UI.label("长度 3", 24, UI.GOLD, true)
	_length_label.autowrap_mode = TextServer.AUTOWRAP_OFF
	_length_label.size_flags_vertical = Control.SIZE_SHRINK_CENTER
	top_row.add_child(_length_label)

	var players_panel := UI.panel(Color(0.03, 0.06, 0.11, 0.80), 16, UI.STROKE, 8)
	players_panel.size_flags_vertical = Control.SIZE_SHRINK_CENTER
	top_row.add_child(players_panel)
	_players_row = UI.hbox(12)
	players_panel.add_child(_players_row)
	_populate_players()

	# 顶部居中状态提示
	_status_label = UI.label("", 17, UI.TEXT)
	_status_label.horizontal_alignment = HORIZONTAL_ALIGNMENT_CENTER
	_hud_root.add_child(_status_label)
	_status_label.set_anchors_preset(Control.PRESET_CENTER_TOP)
	_status_label.offset_left = -320
	_status_label.offset_right = 320
	_status_label.offset_top = 92
	_status_label.offset_bottom = 126

	# 中央倒计时大数字
	_countdown_label = UI.label("", 150, UI.GOLD, true)
	_countdown_label.horizontal_alignment = HORIZONTAL_ALIGNMENT_CENTER
	_countdown_label.vertical_alignment = VERTICAL_ALIGNMENT_CENTER
	_countdown_label.visible = false
	_hud_root.add_child(_countdown_label)
	_countdown_label.set_anchors_preset(Control.PRESET_CENTER)
	_countdown_label.offset_left = -240
	_countdown_label.offset_right = 240
	_countdown_label.offset_top = -190
	_countdown_label.offset_bottom = 40

	# 右下角操作提示
	var map_hint := UI.label("滑动屏幕或点左下方向键转向", 14, Color(0.7, 0.76, 0.88, 0.85))
	map_hint.horizontal_alignment = HORIZONTAL_ALIGNMENT_RIGHT
	map_hint.autowrap_mode = TextServer.AUTOWRAP_OFF
	_hud_root.add_child(map_hint)
	map_hint.set_anchors_preset(Control.PRESET_BOTTOM_RIGHT)
	map_hint.offset_left = -420
	map_hint.offset_right = -24
	map_hint.offset_top = -46
	map_hint.offset_bottom = -18


func _populate_players() -> void:
	for p in _players:
		if not (p is Dictionary):
			continue
		var uid: int = int(p.get("id", 0))
		var nick: String = str(p.get("nickname", "玩家"))
		var chip := UI.hbox(6)
		chip.size_flags_horizontal = Control.SIZE_EXPAND_FILL
		_players_row.add_child(chip)
		var dot := ColorRect.new()
		dot.custom_minimum_size = Vector2(10, 10)
		dot.size_flags_vertical = Control.SIZE_SHRINK_CENTER
		var idx: int = 0
		for i in range(_players.size()):
			var pp: Dictionary = _players[i]
			if int(pp.get("id", 0)) == uid:
				idx = i
				break
		var dot_col: Color = PLAYER_COLORS[idx % PLAYER_COLORS.size()]
		dot.color = dot_col
		chip.add_child(dot)
		var name_text: String = nick + ("（你）" if uid == _my_uid else "")
		var lbl := UI.label(name_text, 15, UI.TEXT, uid == _my_uid)
		lbl.autowrap_mode = TextServer.AUTOWRAP_OFF
		chip.add_child(lbl)
		_player_chips[uid] = {"dot": dot, "label": lbl, "node": chip}


func _build_controls() -> void:
	_controls_root = Control.new()
	_controls_root.mouse_filter = Control.MOUSE_FILTER_IGNORE
	add_child(_controls_root)
	_controls_root.set_anchors_and_offsets_preset(Control.PRESET_FULL_RECT)

	# 左下角方向键
	var dpad_wrap := CenterContainer.new()
	dpad_wrap.mouse_filter = Control.MOUSE_FILTER_IGNORE
	_controls_root.add_child(dpad_wrap)
	dpad_wrap.set_anchors_preset(Control.PRESET_BOTTOM_LEFT)
	dpad_wrap.offset_left = 26
	dpad_wrap.offset_right = 26 + 232
	dpad_wrap.offset_top = -18 - 232
	dpad_wrap.offset_bottom = -18

	var grid := GridContainer.new()
	grid.columns = 3
	grid.add_theme_constant_override("h_separation", 8)
	grid.add_theme_constant_override("v_separation", 8)
	dpad_wrap.add_child(grid)

	grid.add_child(_dp_spacer())
	grid.add_child(_dp_button("▲", "up"))
	grid.add_child(_dp_spacer())
	grid.add_child(_dp_button("◀", "left"))
	grid.add_child(_dp_spacer())
	grid.add_child(_dp_button("▶", "right"))
	grid.add_child(_dp_spacer())
	grid.add_child(_dp_button("▼", "down"))
	grid.add_child(_dp_spacer())


func _dp_spacer() -> Control:
	var c := Control.new()
	c.custom_minimum_size = Vector2(72, 72)
	c.mouse_filter = Control.MOUSE_FILTER_IGNORE
	return c


func _dp_button(text: String, dir: String) -> Button:
	var b := Button.new()
	b.text = text
	b.focus_mode = Control.FOCUS_NONE
	b.custom_minimum_size = Vector2(72, 72)
	b.add_theme_font_size_override("font_size", 24)
	UI.apply_font(b, true)
	b.add_theme_stylebox_override("normal", UI.stylebox(Color(0.05, 0.08, 0.14, 0.72), 20, Color(1.0, 0.82, 0.48, 0.35), 1, 8))
	b.add_theme_stylebox_override("hover", UI.stylebox(Color(0.09, 0.13, 0.21, 0.84), 20, UI.GOLD, 1, 8))
	b.add_theme_stylebox_override("pressed", UI.stylebox(Color(1.0, 0.76, 0.30, 0.42), 20, UI.GOLD, 1, 8))
	b.add_theme_stylebox_override("focus", StyleBoxEmpty.new())
	b.add_theme_color_override("font_color", UI.TEXT)
	b.add_theme_color_override("font_pressed_color", UI.TEXT)
	b.pressed.connect(_send_dir.bind(dir))
	return b


# ============================================================
# 输入
# ============================================================

func _input(event: InputEvent) -> void:
	if _phase != "playing" or _finished:
		return
	if event is InputEventScreenTouch:
		var st := event as InputEventScreenTouch
		if st.pressed:
			_swipe_start = st.position
			_swipe_active = true
		elif _swipe_active:
			_swipe_active = false
			_resolve_swipe(st.position - _swipe_start)
	elif event is InputEventScreenDrag:
		var dr := event as InputEventScreenDrag
		if _swipe_active:
			var dd: Vector2 = dr.position - _swipe_start
			if dd.length() >= 72.0:
				_swipe_active = false
				_resolve_swipe(dd)


func _resolve_swipe(d: Vector2) -> void:
	if d.length() < 48.0:
		return
	if absf(d.x) > absf(d.y):
		_send_dir("right" if d.x > 0.0 else "left")
	else:
		_send_dir("down" if d.y > 0.0 else "up")


func _send_dir(dir: String) -> void:
	if _phase != "playing" or _finished:
		return
	_seq += 1
	app.net.ws_send({"t": "input", "seq": _seq, "dir": dir})


func _process(delta: float) -> void:
	if _world == null:
		return
	_round_time += delta
	# 方块平滑插值
	for uid in _snake_nodes.keys():
		var nodes: Array = _snake_nodes[uid]
		for i in range(nodes.size()):
			var n = nodes[i]
			if not is_instance_valid(n):
				continue
			var target: Vector3 = n.get_meta("target", n.position)
			n.position = n.position.lerp(target, minf(1.0, delta * 16.0))
	# 食物旋转 + 浮动
	for i in range(_food_nodes.size()):
		var f = _food_nodes[i]
		if not is_instance_valid(f):
			continue
		f.rotate_y(delta * 2.2)
		var base_target: Vector3 = f.get_meta("target", f.position)
		var bob: float = sin(_round_time * 3.0 + float(i)) * 0.08
		f.position.y = lerpf(f.position.y, base_target.y + bob, minf(1.0, delta * 10.0))
	# 倒计时
	if _phase == "countdown" and _countdown_left > 0.0:
		_countdown_left -= delta
		var num: int = int(ceil(maxf(_countdown_left, 0.0)))
		if num != _countdown_shown and num > 0:
			_countdown_shown = num
			_countdown_label.text = str(num)


# ============================================================
# WS 消息
# ============================================================

func _set_status(text: String) -> void:
	if _status_label != null:
		_status_label.text = text


func _on_ws_message(msg: Dictionary) -> void:
	if _finished:
		return
	var t: String = str(msg.get("t", ""))
	if t == "room.state":
		_on_room_state(msg)
	elif t == "snapshot":
		var state = msg.get("state", {})
		if state is Dictionary:
			_apply_snapshot(state)
			var snakes = state.get("snakes", [])
			if snakes is Array:
				for s in snakes:
					if s is Dictionary:
						_set_player_alive(int(s.get("uid", 0)), bool(s.get("alive", true)))
	elif t == "result":
		_on_result(msg)
	elif t == "error":
		_on_room_error(msg)


func _on_room_state(msg: Dictionary) -> void:
	var phase: String = str(msg.get("phase", ""))
	_phase = phase
	if phase == "waiting":
		_countdown_label.visible = false
		_set_status("等待其他玩家准备…")
	elif phase == "countdown":
		var cd = msg.get("countdown", 3)
		_countdown_left = float(int(cd)) if cd != null else 3.0
		_countdown_shown = int(ceil(_countdown_left))
		_countdown_label.text = str(_countdown_shown)
		_countdown_label.visible = true
		_countdown_label.modulate = Color(1, 1, 1, 1)
		_set_status("即将开始")
	elif phase == "playing":
		_countdown_label.visible = false
		_set_status("")
	elif phase == "ended":
		_countdown_label.visible = false
		_set_status("对局结束，结算中…")
	else:
		_countdown_label.visible = false


func _on_result(msg: Dictionary) -> void:
	if _finished:
		return
	_finished = true
	app.last_result = msg.duplicate(true)
	# 注意：服务端 result.coins 是「本局获得的金币」，不是余额；余额由结算页调 /me 刷新
	app.net.ws_close()
	app.go("result")


func _on_room_error(msg: Dictionary) -> void:
	var code: String = str(msg.get("code", ""))
	var message: String = str(msg.get("message", "对局出错"))
	if code == "room_cancelled" or code == "room_closed" or code == "kicked" or code == "removed" or code == "banned":
		_finished = true
		app.toast(message)
		app.net.ws_close()
		app.go("mode" if code == "room_cancelled" else "lobby")
	else:
		app.toast(message)


func _on_ws_state(state: String) -> void:
	if _finished:
		return
	if state == "open":
		_reconnect_attempts = 0
		if _phase == "waiting" and _ready_sent and app.net.is_ws_open():
			app.net.ws_send({"t": "room.ready"})
		return
	if state == "closed" or state == "error":
		if bool(app.net.DEV_MOCK):
			_set_status("连接已断开，请点右上角「退出」返回大厅")
			return
		_try_reconnect()


func _try_reconnect() -> void:
	if _finished or _reconnecting:
		return
	if _reconnect_attempts >= 3:
		_set_status("重连失败，请点右上角「退出」返回大厅")
		return
	_reconnect_attempts += 1
	_reconnecting = true
	_set_status("连接断开，正在重连（" + str(_reconnect_attempts) + "/3）…")
	var timer := get_tree().create_timer(2.0)
	timer.timeout.connect(_do_reconnect)


func _do_reconnect() -> void:
	_reconnecting = false
	if _finished:
		return
	app.net.ws_connect()


func _on_exit() -> void:
	if _finished:
		return
	_finished = true
	app.net.ws_close()
	app.toast("已退出对局")
	app.go("lobby")


func _exit_tree() -> void:
	# 场景节点随本节点一起释放
	pass
