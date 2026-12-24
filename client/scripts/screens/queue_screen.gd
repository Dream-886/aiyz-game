extends Control
## 匹配排队页（横屏）：连接 WS → queue.join → 等待 matched，可取消。

const UI := preload("res://scripts/ui.gd")

var app = null
var _status: Label
var _dots: Label
var _elapsed_label: Label
var _cancel: Button
var _spin: Control
var _joined: bool = false
var _leaving: bool = false
var _elapsed: float = 0.0
var _connected: bool = false
var _need: int = 2
var _mode_name: String = "贪吃蛇"


func _ready() -> void:
	var center := CenterContainer.new()
	add_child(center)
	center.set_anchors_and_offsets_preset(Control.PRESET_FULL_RECT)

	var panel := UI.panel(UI.PANEL_SOLID, 28, UI.STROKE, 30)
	panel.custom_minimum_size = Vector2(860, 0)
	center.add_child(panel)

	var row := UI.hbox(34)
	panel.add_child(row)

	# 左：文字信息
	var left := UI.vbox(12)
	left.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	left.size_flags_vertical = Control.SIZE_SHRINK_CENTER
	row.add_child(left)

	var top := UI.hbox(8)
	left.add_child(top)
	top.add_child(UI.pill("匹配中", UI.GOLD))
	top.add_child(UI.pill(_mode_name, UI.ACCENT))
	top.add_child(UI.hspacer())
	if bool(app.net.DEV_MOCK):
		top.add_child(UI.pill("本地测试 · 示例数据", UI.GOLD))

	left.add_child(UI.heading("正在寻找对手", 40))
	var mode_desc := UI.label(_mode_name + " · 2-4 人 · 满 2 人即开局", 17, UI.MUTED)
	left.add_child(mode_desc)
	left.add_child(UI.divider())
	_status = UI.label("正在连接服务器…", 18, UI.TEXT)
	left.add_child(_status)
	_dots = UI.label("搜索对手", 15, UI.MUTED)
	left.add_child(_dots)
	_elapsed_label = UI.label("已等待 0 秒", 14, Color(0.50, 0.55, 0.64))
	left.add_child(_elapsed_label)
	left.add_child(UI.spacer(6))
	_cancel = UI.button("取消匹配", false, 19)
	_cancel.custom_minimum_size = Vector2(220, 50)
	_cancel.size_flags_horizontal = Control.SIZE_SHRINK_BEGIN
	_cancel.pressed.connect(_on_cancel)
	left.add_child(_cancel)

	# 右：脉冲圆环
	var ring_wrap := CenterContainer.new()
	ring_wrap.custom_minimum_size = Vector2(220, 0)
	row.add_child(ring_wrap)
	var ring_panel := PanelContainer.new()
	ring_panel.add_theme_stylebox_override("panel", UI.stylebox(Color(1.0, 0.78, 0.35, 0.14), 999, Color(1.0, 0.82, 0.48, 0.55), 2, 46))
	ring_wrap.add_child(ring_panel)
	var ring_inner := PanelContainer.new()
	ring_inner.add_theme_stylebox_override("panel", UI.stylebox(UI.GOLD, 999, Color(0, 0, 0, 0), 0, 26))
	ring_panel.add_child(ring_inner)
	var ring_lbl := UI.label("蛇", 36, UI.ON_GOLD, true)
	ring_lbl.horizontal_alignment = HORIZONTAL_ALIGNMENT_CENTER
	ring_lbl.vertical_alignment = VERTICAL_ALIGNMENT_CENTER
	ring_inner.add_child(ring_lbl)
	_spin = ring_panel

	app.net.ws_message.connect(_on_ws_message)
	app.net.ws_state_changed.connect(_on_ws_state)
	call_deferred("_start")


func _start() -> void:
	app.net.ws_connect()
	if app.net.is_ws_open():
		_connected = true
		_join()
	else:
		_status.text = "正在连接服务器…"
		# 6 秒内连不上就提示
		var timer := get_tree().create_timer(6.0)
		timer.timeout.connect(_on_connect_timeout)


func _on_connect_timeout() -> void:
	if not _connected and not _leaving:
		_status.text = "连接服务器超时，请检查网络后重试"
		_cancel.text = "返回模式选择"


func on_mounted() -> void:
	pass


func _join() -> void:
	if _joined or _leaving:
		return
	_joined = true
	_status.text = "正在寻找对手…"
	app.net.ws_send({"t": "queue.join", "mode": app.pending_mode})


func _process(delta: float) -> void:
	if _leaving:
		return
	_elapsed += delta
	if _joined:
		_elapsed_label.text = "已等待 " + str(int(_elapsed)) + " 秒"
		var n: int = int(_elapsed * 2.5) % 4
		var suffix: String = ""
		for i in range(n):
			suffix += " ."
		_dots.text = "搜索对手" + suffix
	if _spin != null:
		var t: float = Time.get_ticks_msec() / 1000.0
		var pulse: float = 0.86 + 0.14 * sin(t * 4.0)
		_spin.pivot_offset = _spin.size * 0.5
		_spin.scale = Vector2(pulse, pulse)
		_spin.modulate.a = 0.78 + 0.22 * sin(t * 4.0)


func _on_ws_state(state: String) -> void:
	if _leaving:
		return
	if state == "open":
		_connected = true
		_join()
	elif state == "closed" or state == "error":
		if not _joined:
			_status.text = "无法连接服务器，请点下方按钮返回重试"
		else:
			_status.text = "连接已断开，请返回重试"
		_cancel.text = "返回模式选择"


func _on_ws_message(msg: Dictionary) -> void:
	if _leaving:
		return
	var t: String = str(msg.get("t", ""))
	if t == "hello":
		if not _joined and _connected:
			_join()
	elif t == "queue.joined":
		_need = int(msg.get("need", 2))
		_status.text = "正在寻找对手…（满 " + str(_need) + " 人开局）"
		_dots.visible = true
	elif t == "matched":
		_joined = false
		_leaving = true
		app.pending_match = msg.duplicate(true)
		app.toast("匹配成功，正在进入游戏…")
		app.go("game")
	elif t == "error":
		var code: String = str(msg.get("code", ""))
		var message: String = str(msg.get("message", "匹配失败"))
		app.toast(message)
		if code == "in_room":
			_leaving = true
			app.net.ws_close()
			app.go("lobby")


func _on_cancel() -> void:
	if _leaving:
		return
	_leaving = true
	if _joined:
		app.net.ws_send({"t": "queue.leave"})
	app.net.ws_close()
	app.go("mode")
