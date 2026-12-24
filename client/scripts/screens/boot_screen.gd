extends Control
## 启动页（横屏）：品牌视觉 + 拉配置 / 自动登录。

const UI := preload("res://scripts/ui.gd")

var app = null
var _status: Label
var _retry: Button
var _busy: bool = false


func _ready() -> void:
	var root := VBoxContainer.new()
	root.alignment = BoxContainer.ALIGNMENT_CENTER
	root.add_theme_constant_override("separation", 14)
	add_child(root)
	root.set_anchors_and_offsets_preset(Control.PRESET_FULL_RECT)

	var center := CenterContainer.new()
	root.add_child(center)
	var col := UI.vbox(14)
	center.add_child(col)

	var logo_wrap := CenterContainer.new()
	col.add_child(logo_wrap)
	var logo := TextureRect.new()
	var tex = load("res://icon.svg")
	if tex != null:
		logo.texture = tex
	logo.expand_mode = TextureRect.EXPAND_IGNORE_SIZE
	logo.stretch_mode = TextureRect.STRETCH_KEEP_ASPECT_CENTERED
	logo.custom_minimum_size = Vector2(136, 136)
	logo.mouse_filter = Control.MOUSE_FILTER_IGNORE
	logo_wrap.add_child(logo)

	var title := UI.heading("AIYZ GAME", 58)
	title.horizontal_alignment = HORIZONTAL_ALIGNMENT_CENTER
	col.add_child(title)

	var line_row := UI.hbox(14)
	line_row.alignment = BoxContainer.ALIGNMENT_CENTER
	col.add_child(line_row)
	line_row.add_child(_deco_line())
	line_row.add_child(UI.label("3D 联机 · 和朋友一起开黑", 20, UI.GOLD))
	line_row.add_child(_deco_line())

	col.add_child(UI.spacer(18))

	var status_wrap := CenterContainer.new()
	col.add_child(status_wrap)
	_status = UI.label("正在连接服务器…", 18, UI.MUTED)
	status_wrap.add_child(_status)

	var retry_wrap := CenterContainer.new()
	retry_wrap.custom_minimum_size = Vector2(0, 76)
	col.add_child(retry_wrap)
	_retry = UI.button("重试", true, 20)
	_retry.custom_minimum_size = Vector2(220, 54)
	_retry.visible = false
	_retry.pressed.connect(_on_retry)
	retry_wrap.add_child(_retry)

	# 版本号（右下角，运行时读 res://VERSION）
	var ver := UI.label("v" + app.get_app_version(), 15, Color(0.52, 0.57, 0.66, 0.9))
	add_child(ver)
	ver.set_anchors_preset(Control.PRESET_BOTTOM_RIGHT)
	ver.offset_left = -220
	ver.offset_right = -28
	ver.offset_top = -46
	ver.offset_bottom = -18
	ver.horizontal_alignment = HORIZONTAL_ALIGNMENT_RIGHT

	# 左下角测试标记
	if bool(app.net.DEV_MOCK):
		var mock_lbl := UI.label("本地测试模式 · 示例数据", 14, UI.GOLD)
		add_child(mock_lbl)
		mock_lbl.set_anchors_preset(Control.PRESET_BOTTOM_LEFT)
		mock_lbl.offset_left = 28
		mock_lbl.offset_right = 360
		mock_lbl.offset_top = -46
		mock_lbl.offset_bottom = -18


func _deco_line() -> ColorRect:
	var c := ColorRect.new()
	c.color = Color(1.0, 0.78, 0.35, 0.55)
	c.custom_minimum_size = Vector2(90, 2)
	c.size_flags_vertical = Control.SIZE_SHRINK_CENTER
	c.mouse_filter = Control.MOUSE_FILTER_IGNORE
	return c


func on_mounted() -> void:
	_run()


func _on_retry() -> void:
	_run()


func _run() -> void:
	if _busy:
		return
	_busy = true
	_retry.visible = false
	_status.text = "正在连接服务器…"
	var cfg: Dictionary = await app.net.fetch_config()
	if not cfg.get("ok", false):
		_busy = false
		_status.text = "连接失败：" + str(cfg.get("message", "未知错误"))
		_retry.visible = true
		return
	app.config = cfg.get("data", {})
	var conf: Dictionary = app.config
	if bool(conf.get("maintenance", false)):
		_busy = false
		var notice: String = str(conf.get("notice", ""))
		_status.text = "服务器维护中" + ("\n" + notice if notice != "" else "")
		_retry.visible = true
		return
	if app.session_token != "":
		_status.text = "正在恢复登录…"
		var me: Dictionary = await app.net.fetch_me()
		if me.get("ok", false):
			app.apply_user(me.get("data", {}))
			_busy = false
			app.go("lobby")
			return
		app.clear_session()
	_busy = false
	app.go("auth")
