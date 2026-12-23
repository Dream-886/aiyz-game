extends Control
## 登录 / 注册页。

const UI := preload("res://scripts/ui.gd")

var app = null
var _is_login: bool = true
var _tab_login: Button
var _tab_register: Button
var _username: LineEdit
var _password: LineEdit
var _nickname: LineEdit
var _nick_row: Control
var _error: Label
var _submit: Button
var _busy: bool = false


func _ready() -> void:
	var scroll := ScrollContainer.new()
	scroll.horizontal_scroll_mode = ScrollContainer.SCROLL_MODE_DISABLED
	add_child(scroll)
	scroll.set_anchors_and_offsets_preset(Control.PRESET_FULL_RECT)

	var col := VBoxContainer.new()
	col.add_theme_constant_override("separation", 14)
	col.size_flags_horizontal = Control.SIZE_EXPAND_FILL

	var inner := UI.margin(col, 26, 72, 26, 36)
	inner.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	scroll.add_child(inner)

	var logo := UI.pill("AIYZ GAME", UI.ACCENT)
	col.add_child(logo)
	col.add_child(UI.heading("欢迎回来", 40))
	col.add_child(UI.label("登录后进入大厅，和朋友一起开一局。", 18, UI.MUTED))
	col.add_child(UI.spacer(10))

	# 登录 / 注册切换
	var tabs := UI.panel(Color(1, 1, 1, 0.04), 18, Color(1, 1, 1, 0), 6)
	col.add_child(tabs)
	var tabs_row := UI.hbox(6)
	tabs.add_child(tabs_row)
	_tab_login = UI.button("登录", true, 20)
	_tab_login.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	_tab_login.pressed.connect(_switch_mode.bind(true))
	tabs_row.add_child(_tab_login)
	_tab_register = UI.button("注册", false, 20)
	_tab_register.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	_tab_register.pressed.connect(_switch_mode.bind(false))
	tabs_row.add_child(_tab_register)

	col.add_child(UI.spacer(6))
	col.add_child(UI.label("用户名", 16, UI.MUTED))
	_username = UI.line_edit("3-20 位字母、数字或下划线")
	col.add_child(_username)

	col.add_child(UI.label("密码", 16, UI.MUTED))
	_password = UI.line_edit("至少 6 位", true)
	col.add_child(_password)

	var nr := VBoxContainer.new()
	nr.add_theme_constant_override("separation", 8)
	_nick_row = nr
	col.add_child(nr)
	nr.add_child(UI.label("昵称", 16, UI.MUTED))
	_nickname = UI.line_edit("1-16 个字，其他人看到的名字")
	nr.add_child(_nickname)

	_error = UI.label("", 16, UI.DANGER)
	_error.visible = false
	col.add_child(_error)

	_submit = UI.button("登录", true, 24)
	_submit.pressed.connect(_on_submit)
	col.add_child(UI.spacer(4))
	col.add_child(_submit)

	var hint := UI.label("登录状态会保存在手机本地，30 天内自动登录。", 14, Color("#5b6784"))
	hint.horizontal_alignment = HORIZONTAL_ALIGNMENT_CENTER
	col.add_child(UI.spacer(6))
	col.add_child(hint)
	if app != null and app.net.DEV_MOCK:
		var mock_hint := UI.label("本地测试模式 · 示例数据（任意合法输入都能登录）", 14, UI.GOLD)
		mock_hint.horizontal_alignment = HORIZONTAL_ALIGNMENT_CENTER
		col.add_child(mock_hint)
	_refresh_mode()


func on_mounted() -> void:
	pass


func _switch_mode(login: bool) -> void:
	if _busy or _is_login == login:
		return
	_is_login = login
	_refresh_mode()


func _style_tab(btn: Button, active: bool) -> void:
	btn.add_theme_stylebox_override("normal", UI.stylebox(UI.ACCENT if active else Color(1, 1, 1, 0.0), 14, Color(0, 0, 0, 0), 0, 12))
	btn.add_theme_stylebox_override("hover", UI.stylebox(UI.ACCENT if active else Color(1, 1, 1, 0.06), 14, Color(0, 0, 0, 0), 0, 12))
	btn.add_theme_stylebox_override("pressed", UI.stylebox(UI.ACCENT if active else Color(1, 1, 1, 0.1), 14, Color(0, 0, 0, 0), 0, 12))
	var c: Color = UI.ON_ACCENT if active else UI.MUTED
	btn.add_theme_color_override("font_color", c)
	btn.add_theme_color_override("font_hover_color", c)
	btn.add_theme_color_override("font_pressed_color", c)


func _refresh_mode() -> void:
	_style_tab(_tab_login, _is_login)
	_style_tab(_tab_register, not _is_login)
	_nick_row.visible = not _is_login
	_submit.text = "登录" if _is_login else "注册并进入大厅"
	_error.visible = false


func _show_error(msg: String) -> void:
	_error.text = msg
	_error.visible = true


func _on_submit() -> void:
	if _busy:
		return
	var uname: String = _username.text.strip_edges()
	var passwd: String = _password.text
	var nick: String = _nickname.text.strip_edges()
	if uname == "":
		_show_error("请输入用户名")
		return
	if passwd.length() < 6:
		_show_error("密码至少 6 位")
		return
	if not _is_login and nick == "":
		_show_error("请输入昵称")
		return
	_busy = true
	_submit.disabled = true
	_submit.text = "请稍候…"
	_error.visible = false
	var res: Dictionary
	if _is_login:
		res = await app.net.login(uname, passwd)
	else:
		res = await app.net.register(uname, passwd, nick)
	_busy = false
	_submit.disabled = false
	_submit.text = "登录" if _is_login else "注册并进入大厅"
	if not res.get("ok", false):
		_show_error(str(res.get("message", "请求失败，请稍后再试")))
		return
	var data = res.get("data", {})
	if not (data is Dictionary):
		_show_error("服务器返回数据异常")
		return
	var d: Dictionary = data
	var token: String = str(d.get("token", ""))
	var u = d.get("user", {})
	if token == "" or not (u is Dictionary):
		_show_error("服务器返回数据异常")
		return
	app.set_session(token, u)
	app.go("lobby")
