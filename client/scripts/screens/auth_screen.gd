extends Control
## 登录 / 注册页（横屏左右分栏：左品牌视觉，右表单）。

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
var _title: Label
var _subtitle: Label
var _busy: bool = false


func _ready() -> void:
	var root := UI.hbox(40)
	var margin := UI.margin(root, 56, 42, 56, 42)
	add_child(margin)
	margin.set_anchors_and_offsets_preset(Control.PRESET_FULL_RECT)

	# ---------- 左：品牌视觉 ----------
	var left := UI.vbox(16)
	left.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	left.size_flags_vertical = Control.SIZE_EXPAND_FILL
	root.add_child(left)

	var brand_row := UI.hbox(14)
	left.add_child(brand_row)
	var logo := TextureRect.new()
	var tex = load("res://icon.svg")
	if tex != null:
		logo.texture = tex
	logo.expand_mode = TextureRect.EXPAND_IGNORE_SIZE
	logo.stretch_mode = TextureRect.STRETCH_KEEP_ASPECT_CENTERED
	logo.custom_minimum_size = Vector2(58, 58)
	logo.mouse_filter = Control.MOUSE_FILTER_IGNORE
	brand_row.add_child(logo)
	var brand_col := UI.vbox(0)
	brand_row.add_child(brand_col)
	brand_col.add_child(UI.label("AIYZ GAME", 26, UI.TEXT, true))
	brand_col.add_child(UI.label("3D 联机派对 · 和朋友一起玩", 14, UI.MUTED))

	left.add_child(UI.spacer(6))
	var big := UI.heading("落地成盒？\n不存在的。", 58)
	left.add_child(big)
	var sub := UI.label("登录后进入大厅，选模式、实时匹配、3D 对战，金币签到商城全都有。", 19, UI.MUTED)
	sub.custom_minimum_size = Vector2(0, 0)
	left.add_child(sub)

	var left_expand := Control.new()
	left_expand.size_flags_vertical = Control.SIZE_EXPAND_FILL
	left.add_child(left_expand)

	# 特性卡片
	var feats := UI.hbox(14)
	left.add_child(feats)
	feats.add_child(_feature("贪吃蛇", "20×20 棋盘 · 2-4 人实时对战", UI.GOLD))
	feats.add_child(_feature("金币", "签到 · 商城 · 活动奖励", UI.ACCENT))
	feats.add_child(_feature("联机", "真人对战 · 断线重连", UI.CYAN))

	var foot := UI.hbox(10)
	left.add_child(foot)
	foot.add_child(UI.label("v" + app.get_app_version(), 14, Color(0.50, 0.55, 0.64)))
	foot.add_child(UI.spacer(0))
	if bool(app.net.DEV_MOCK):
		foot.add_child(UI.pill("本地测试 · 示例数据", UI.GOLD))

	# ---------- 右：表单卡片 ----------
	var card := UI.panel(UI.PANEL_SOLID, 26, UI.STROKE, 0)
	card.custom_minimum_size = Vector2(580, 0)
	card.size_flags_vertical = Control.SIZE_EXPAND_FILL
	root.add_child(card)

	var scroll := ScrollContainer.new()
	scroll.horizontal_scroll_mode = ScrollContainer.SCROLL_MODE_DISABLED
	card.add_child(scroll)
	var col := UI.vbox(12)
	col.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	var inner := UI.margin(col, 28, 24, 28, 24)
	inner.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	scroll.add_child(inner)

	# 登录 / 注册切换
	var tabs := UI.panel(Color(0, 0, 0, 0.28), 16, Color(1, 1, 1, 0.06), 5)
	col.add_child(tabs)
	var tabs_row := UI.hbox(6)
	tabs.add_child(tabs_row)
	_tab_login = UI.button("登录", true, 19)
	_tab_login.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	_tab_login.custom_minimum_size = Vector2(0, 46)
	_tab_login.pressed.connect(_switch_mode.bind(true))
	tabs_row.add_child(_tab_login)
	_tab_register = UI.button("注册", false, 19)
	_tab_register.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	_tab_register.custom_minimum_size = Vector2(0, 46)
	_tab_register.pressed.connect(_switch_mode.bind(false))
	tabs_row.add_child(_tab_register)

	_title = UI.heading("欢迎回来", 32)
	col.add_child(_title)
	_subtitle = UI.label("登录后进入大厅，和朋友一起开一局。", 16, UI.MUTED)
	col.add_child(_subtitle)

	col.add_child(UI.label("用户名", 14, UI.MUTED))
	_username = UI.line_edit("3-20 位字母、数字或下划线")
	col.add_child(_username)

	col.add_child(UI.label("密码", 14, UI.MUTED))
	_password = UI.line_edit("至少 6 位", true)
	col.add_child(_password)

	var nr := VBoxContainer.new()
	nr.add_theme_constant_override("separation", 8)
	_nick_row = nr
	col.add_child(nr)
	nr.add_child(UI.label("昵称", 14, UI.MUTED))
	_nickname = UI.line_edit("1-16 个字，其他人看到的名字")
	nr.add_child(_nickname)

	_error = UI.label("", 15, UI.DANGER)
	_error.visible = false
	col.add_child(_error)

	_submit = UI.button("登录", true, 24)
	_submit.custom_minimum_size = Vector2(0, 60)
	_submit.pressed.connect(_on_submit)
	col.add_child(UI.spacer(2))
	col.add_child(_submit)

	var hint := UI.label("登录状态保存在手机本地，30 天内自动登录。", 13, Color(0.47, 0.52, 0.61))
	hint.horizontal_alignment = HORIZONTAL_ALIGNMENT_CENTER
	col.add_child(hint)
	_refresh_mode()


func _feature(title: String, desc: String, color: Color) -> PanelContainer:
	var p := UI.panel(Color(0.08, 0.11, 0.17, 0.72), 18, UI.STROKE, 14)
	p.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	var v := UI.vbox(4)
	p.add_child(v)
	var bar := ColorRect.new()
	bar.color = color
	bar.custom_minimum_size = Vector2(30, 4)
	bar.mouse_filter = Control.MOUSE_FILTER_IGNORE
	v.add_child(bar)
	v.add_child(UI.label(title, 21, UI.TEXT, true))
	v.add_child(UI.label(desc, 13, UI.MUTED))
	return p


func on_mounted() -> void:
	pass


func _switch_mode(login: bool) -> void:
	if _busy or _is_login == login:
		return
	_is_login = login
	_refresh_mode()


func _style_tab(btn: Button, active: bool) -> void:
	if active:
		btn.add_theme_stylebox_override("normal", UI.stylebox(UI.GOLD, 12, Color(1, 0.92, 0.68, 0.9), 1, 10))
		btn.add_theme_stylebox_override("hover", UI.stylebox(UI.GOLD.lightened(0.1), 12, Color(1, 0.95, 0.78, 0.95), 1, 10))
		btn.add_theme_stylebox_override("pressed", UI.stylebox(UI.GOLD_DEEP, 12, Color(1, 0.86, 0.56, 0.9), 1, 10))
		btn.add_theme_color_override("font_color", UI.ON_GOLD)
		btn.add_theme_color_override("font_hover_color", UI.ON_GOLD)
		btn.add_theme_color_override("font_pressed_color", UI.ON_GOLD)
	else:
		btn.add_theme_stylebox_override("normal", UI.stylebox(Color(1, 1, 1, 0.0), 12, Color(0, 0, 0, 0), 0, 10))
		btn.add_theme_stylebox_override("hover", UI.stylebox(Color(1, 1, 1, 0.06), 12, Color(0, 0, 0, 0), 0, 10))
		btn.add_theme_stylebox_override("pressed", UI.stylebox(Color(1, 1, 1, 0.10), 12, Color(0, 0, 0, 0), 0, 10))
		var c: Color = UI.MUTED
		btn.add_theme_color_override("font_color", c)
		btn.add_theme_color_override("font_hover_color", UI.TEXT)
		btn.add_theme_color_override("font_pressed_color", UI.TEXT)


func _refresh_mode() -> void:
	_style_tab(_tab_login, _is_login)
	_style_tab(_tab_register, not _is_login)
	_title.text = "欢迎回来" if _is_login else "创建账号"
	_subtitle.text = "登录后进入大厅，和朋友一起开一局。" if _is_login else "取个名字，马上加入 3D 对战大厅。"
	_nick_row.visible = not _is_login
	_submit.text = "登录进入大厅" if _is_login else "注册并进入大厅"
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
	_refresh_mode()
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
