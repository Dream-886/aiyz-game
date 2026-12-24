extends Control
## 个人主页（横屏）：左侧昵称/头像修改，右侧战绩 + 退出登录。

const UI := preload("res://scripts/ui.gd")
const AvatarView := preload("res://scripts/avatar_view.gd")

var app = null
var _selected_avatar: String = "avatar_1"
var _avatar_btn: Dictionary = {}
var _avatar_preview = null
var _nick_edit: LineEdit = null
var _save_btn: Button = null
var _stats_grid: GridContainer = null
var _busy: bool = false


func _ready() -> void:
	_selected_avatar = str(app.user.get("avatar", "avatar_1"))
	var root := UI.vbox(14)
	var margin := UI.margin(root, 40, 22, 40, 22)
	add_child(margin)
	margin.set_anchors_and_offsets_preset(Control.PRESET_FULL_RECT)

	var header := UI.hbox(14)
	root.add_child(header)
	var back := UI.small_button("‹ 返回大厅", false)
	back.custom_minimum_size = Vector2(120, 44)
	back.pressed.connect(func(): app.go("lobby"))
	header.add_child(back)
	header.add_child(UI.heading("个人主页", 34))
	header.add_child(UI.hspacer())
	if bool(app.net.DEV_MOCK):
		header.add_child(UI.pill("本地测试 · 示例数据", UI.GOLD))

	var body := UI.hbox(20)
	body.size_flags_vertical = Control.SIZE_EXPAND_FILL
	root.add_child(body)

	# ---------- 左：资料编辑 ----------
	var card := UI.panel(UI.PANEL_SOLID, 26, UI.STROKE, 22)
	card.custom_minimum_size = Vector2(650, 0)
	card.size_flags_vertical = Control.SIZE_EXPAND_FILL
	body.add_child(card)
	var card_col := UI.vbox(10)
	card.add_child(card_col)

	var top_row := UI.hbox(16)
	card_col.add_child(top_row)
	var preview_wrap := CenterContainer.new()
	preview_wrap.custom_minimum_size = Vector2(92, 92)
	top_row.add_child(preview_wrap)
	_avatar_preview = AvatarView.new()
	preview_wrap.add_child(_avatar_preview)
	_avatar_preview.setup(_selected_avatar, str(app.user.get("nickname", "玩家")), 88.0, false)

	var info_col := UI.vbox(3)
	info_col.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	top_row.add_child(info_col)
	var name_row := UI.hbox(8)
	info_col.add_child(name_row)
	name_row.add_child(UI.label(str(app.user.get("nickname", "玩家")), 26, UI.TEXT, true))
	name_row.add_child(UI.pill("Lv." + str(int(app.user.get("level", 1))), UI.GOLD))
	info_col.add_child(UI.label("@" + str(app.user.get("username", "")), 15, UI.MUTED))
	info_col.add_child(UI.label("经验 " + str(int(app.user.get("exp", 0)) % 100) + "/100", 14, UI.MUTED))

	card_col.add_child(UI.divider())
	card_col.add_child(UI.label("昵称", 14, UI.MUTED))
	_nick_edit = UI.line_edit("1-16 个字")
	_nick_edit.text = str(app.user.get("nickname", ""))
	_nick_edit.max_length = 16
	card_col.add_child(_nick_edit)

	card_col.add_child(UI.label("头像（点击选择）", 14, UI.MUTED))
	var avatar_grid := GridContainer.new()
	avatar_grid.columns = 4
	avatar_grid.add_theme_constant_override("h_separation", 10)
	avatar_grid.add_theme_constant_override("v_separation", 10)
	card_col.add_child(avatar_grid)
	for i in range(UI.AVATAR_IDS.size()):
		var aid: String = str(UI.AVATAR_IDS[i])
		avatar_grid.add_child(_avatar_option(aid))

	var expand := Control.new()
	expand.size_flags_vertical = Control.SIZE_EXPAND_FILL
	card_col.add_child(expand)

	_save_btn = UI.button("保存修改", true, 21)
	_save_btn.custom_minimum_size = Vector2(0, 54)
	_save_btn.pressed.connect(_on_save)
	card_col.add_child(_save_btn)

	# ---------- 右：战绩 + 退出 ----------
	var right := UI.vbox(16)
	right.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	right.size_flags_vertical = Control.SIZE_EXPAND_FILL
	body.add_child(right)

	var stat_panel := UI.panel(UI.PANEL, 24, UI.STROKE, 20)
	stat_panel.size_flags_vertical = Control.SIZE_EXPAND_FILL
	right.add_child(stat_panel)
	var stat_col := UI.vbox(12)
	stat_panel.add_child(stat_col)
	var st_head := UI.hbox(8)
	stat_col.add_child(st_head)
	st_head.add_child(UI.label("我的战绩", 20, UI.TEXT, true))
	st_head.add_child(UI.hspacer())
	st_head.add_child(UI.label("金币与经验由对局、签到、活动获得", 13, UI.MUTED))
	_stats_grid = GridContainer.new()
	_stats_grid.columns = 2
	_stats_grid.size_flags_vertical = Control.SIZE_EXPAND_FILL
	_stats_grid.add_theme_constant_override("h_separation", 12)
	_stats_grid.add_theme_constant_override("v_separation", 12)
	stat_col.add_child(_stats_grid)
	_fill_stats()

	var action_row := UI.hbox(14)
	right.add_child(action_row)
	var ver := UI.label("客户端版本 v" + app.get_app_version(), 14, Color(0.50, 0.55, 0.64))
	ver.size_flags_vertical = Control.SIZE_SHRINK_CENTER
	action_row.add_child(ver)
	action_row.add_child(UI.hspacer())
	var logout_btn := UI.button("退出登录", false, 19)
	logout_btn.custom_minimum_size = Vector2(170, 52)
	logout_btn.add_theme_color_override("font_color", UI.DANGER)
	logout_btn.add_theme_color_override("font_hover_color", UI.DANGER)
	logout_btn.add_theme_color_override("font_pressed_color", UI.DANGER)
	logout_btn.pressed.connect(_on_logout)
	action_row.add_child(logout_btn)

	_refresh_selection()


func on_mounted() -> void:
	_refresh_me()


func _refresh_me() -> void:
	var me: Dictionary = await app.net.fetch_me()
	if not is_instance_valid(self):
		return
	if me.get("ok", false) and me.get("data", {}) is Dictionary:
		app.apply_user(me.get("data", {}))
		if _stats_grid != null:
			_fill_stats()
		if _avatar_preview != null:
			_avatar_preview.setup(_selected_avatar, str(app.user.get("nickname", "玩家")), 88.0, false)


func _fill_stats() -> void:
	for c in _stats_grid.get_children():
		_stats_grid.remove_child(c)
		c.queue_free()
	var u: Dictionary = app.user
	_stats_grid.add_child(_stat("胜场", str(int(u.get("wins", 0))), UI.GOLD, "赢下的对局"))
	_stats_grid.add_child(_stat("总局数", str(int(u.get("matches", 0))), UI.TEXT, "参与的对局"))
	_stats_grid.add_child(_stat("等级", "Lv." + str(int(u.get("level", 1))), UI.GOLD, "经验 " + str(int(u.get("exp", 0)) % 100) + "/100"))
	_stats_grid.add_child(_stat("金币", UI.format_number(int(u.get("coins", 0))), UI.GOLD, "可用于商城购买"))


func _stat(title: String, value: String, color: Color, sub: String = "") -> PanelContainer:
	var p := UI.panel(Color(0.09, 0.12, 0.19, 0.72), 18, UI.STROKE_SOFT, 14)
	p.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	p.size_flags_vertical = Control.SIZE_EXPAND_FILL
	var v := UI.vbox(2)
	v.alignment = BoxContainer.ALIGNMENT_CENTER
	p.add_child(v)
	var t := UI.label(title, 14, UI.MUTED)
	v.add_child(t)
	var val := UI.label(value, 30, color, true)
	val.autowrap_mode = TextServer.AUTOWRAP_OFF
	v.add_child(val)
	if sub != "":
		v.add_child(UI.label(sub, 12, Color(0.47, 0.52, 0.61)))
	return p


func _avatar_option(aid: String) -> Button:
	var b := Button.new()
	b.focus_mode = Control.FOCUS_NONE
	b.custom_minimum_size = Vector2(0, 68)
	b.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	b.pressed.connect(_select_avatar.bind(aid))
	_avatar_btn[aid] = b
	var cc := CenterContainer.new()
	cc.mouse_filter = Control.MOUSE_FILTER_IGNORE
	b.add_child(cc)
	cc.set_anchors_and_offsets_preset(Control.PRESET_FULL_RECT)
	var av := AvatarView.new()
	cc.add_child(av)
	av.setup(aid, str(app.user.get("nickname", "玩家")), 46.0, false)
	return b


func _select_avatar(aid: String) -> void:
	_selected_avatar = aid
	_refresh_selection()
	if _avatar_preview != null:
		_avatar_preview.setup(_selected_avatar, _nick_edit.text if _nick_edit != null else str(app.user.get("nickname", "玩家")), 88.0, false)


func _refresh_selection() -> void:
	for aid in _avatar_btn.keys():
		var b: Button = _avatar_btn[aid]
		var selected: bool = str(aid) == _selected_avatar
		var bg: Color = Color(1.0, 0.78, 0.34, 0.18) if selected else Color(1, 1, 1, 0.04)
		var border: Color = UI.GOLD if selected else Color(1, 1, 1, 0.08)
		b.add_theme_stylebox_override("normal", UI.stylebox(bg, 16, border, 2 if selected else 1, 4))
		b.add_theme_stylebox_override("hover", UI.stylebox(Color(1.0, 0.78, 0.34, 0.26) if selected else Color(1, 1, 1, 0.09), 16, UI.GOLD if selected else Color(1, 1, 1, 0.16), 2 if selected else 1, 4))
		b.add_theme_stylebox_override("pressed", UI.stylebox(Color(1.0, 0.78, 0.34, 0.30), 16, UI.GOLD, 2, 4))
		b.add_theme_stylebox_override("focus", StyleBoxEmpty.new())


func _on_save() -> void:
	if _busy:
		return
	var nick: String = _nick_edit.text.strip_edges()
	if nick == "":
		app.toast("昵称不能为空")
		return
	if nick.length() > 16:
		app.toast("昵称最多 16 个字")
		return
	_busy = true
	_save_btn.disabled = true
	_save_btn.text = "保存中…"
	var res: Dictionary = await app.net.update_profile(nick, _selected_avatar)
	_busy = false
	if not is_instance_valid(self):
		return
	_save_btn.disabled = false
	_save_btn.text = "保存修改"
	if not res.get("ok", false):
		app.toast(str(res.get("message", "保存失败")))
		return
	var u = res.get("data", {})
	if u is Dictionary and not u.is_empty():
		app.apply_user(u)
	app.toast("已保存")


func _on_logout() -> void:
	app.toast("已退出登录")
	app.sign_out()
