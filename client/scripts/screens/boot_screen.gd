extends Control
## 启动页：读取配置 → 自动登录 → 进入大厅或登录页。

const UI := preload("res://scripts/ui.gd")

var app = null
var _status: Label
var _retry: Button
var _busy: bool = false


func _ready() -> void:
	var root := VBoxContainer.new()
	root.alignment = BoxContainer.ALIGNMENT_CENTER
	root.add_theme_constant_override("separation", 18)
	add_child(root)
	root.set_anchors_and_offsets_preset(Control.PRESET_FULL_RECT)

	var logo_wrap := CenterContainer.new()
	root.add_child(logo_wrap)
	var logo := TextureRect.new()
	var tex = load("res://icon.svg")
	if tex != null:
		logo.texture = tex
	logo.expand_mode = TextureRect.EXPAND_IGNORE_SIZE
	logo.stretch_mode = TextureRect.STRETCH_KEEP_ASPECT_CENTERED
	logo.custom_minimum_size = Vector2(132, 132)
	logo.mouse_filter = Control.MOUSE_FILTER_IGNORE
	logo_wrap.add_child(logo)

	var title := UI.heading("AIYZ GAME", 46)
	title.horizontal_alignment = HORIZONTAL_ALIGNMENT_CENTER
	root.add_child(title)

	var sub := UI.label("3D 联机 · 和朋友一起玩", 20, UI.MUTED)
	sub.horizontal_alignment = HORIZONTAL_ALIGNMENT_CENTER
	root.add_child(sub)

	root.add_child(UI.spacer(28))

	var status_wrap := CenterContainer.new()
	root.add_child(status_wrap)
	_status = UI.label("正在连接服务器…", 18, UI.MUTED)
	status_wrap.add_child(_status)

	var retry_wrap := CenterContainer.new()
	retry_wrap.custom_minimum_size = Vector2(0, 80)
	root.add_child(retry_wrap)
	_retry = UI.button("重试", true, 20)
	_retry.custom_minimum_size = Vector2(220, 54)
	_retry.visible = false
	_retry.pressed.connect(_on_retry)
	retry_wrap.add_child(_retry)

	var foot := UI.label("本地测试模式（示例数据）" if app != null and app.net.DEV_MOCK else "v1.0.0", 15, Color("#5b6784"))
	foot.horizontal_alignment = HORIZONTAL_ALIGNMENT_CENTER
	root.add_child(UI.spacer(40))
	root.add_child(foot)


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
