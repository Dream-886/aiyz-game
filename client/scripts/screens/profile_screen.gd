extends Control
## 个人主页：昵称/头像修改、战绩、退出登录。

const UI := preload("res://scripts/ui.gd")
const AvatarView := preload("res://scripts/avatar_view.gd")

var app = null
var _selected_avatar: String = "avatar_1"
var _avatar_btn: Dictionary = {}
var _avatar_preview = null
var _nick_edit: LineEdit = null
var _save_btn: Button = null
var _stats_row: HBoxContainer = null
var _busy: bool = false


func _ready() -> void:
	_selected_avatar = str(app.user.get("avatar", "avatar_1"))
	var root := UI.vbox(16)
	var margin := UI.margin(root, 24, 58, 24, 34)
	add_child(margin)
	margin.set_anchors_and_offsets_preset(Control.PRESET_FULL_RECT)

	var header := UI.hbox(12)
	root.add_child(header)
	var back := UI.small_button("返回大厅", false)
	back.pressed.connect(func(): app.go("lobby"))
	header.add_child(back)
	header.add_child(UI.hspacer())
	var mock_pill := UI.pill("本地测试 · 示例数据", UI.GOLD)
	if not bool(app.net.DEV_MOCK):
		mock_pill.visible = false
	header.add_child(mock_pill)

	root.add_child(UI.heading("个人主页", 38))

	var scroll := UI.scroll(UI.vbox(16))
	root.add_child(scroll)
	var col: VBoxContainer = scroll.get_child(0) as VBoxContainer

	# ---- 资料卡 ----
	var card := UI.panel(Color(1, 1, 1, 0.07), 24, UI.STROKE, 20)
	col.add_child(card)
	var card_col := UI.vbox(14)
	card.add_child(card_col)

	var top_row := UI.hbox(16)
	card_col.add_child(top_row)
	var preview_wrap := CenterContainer.new()
	preview_wrap.custom_minimum_size = Vector2(96, 96)
	top_row.add_child(preview_wrap)
	_avatar_preview = AvatarView.new()
	preview_wrap.add_child(_avatar_preview)
	_avatar_preview.setup(_selected_avatar, str(app.user.get("nickname", "玩家")), 92.0, false)

	var info_col := UI.vbox(4)
	info_col.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	top_row.add_child(info_col)
	info_col.add_child(UI.label(str(app.user.get("nickname", "玩家")), 26, UI.TEXT, true))
	info_col.add_child(UI.label("@" + str(app.user.get("username", "")), 16, UI.MUTED))
	info_col.add_child(UI.label("Lv." + str(int(app.user.get("level", 1))) + "  ·  " + str(int(app.user.get("exp", 0))) + " 经验", 15, UI.MUTED))

	card_col.add_child(UI.divider())
	card_col.add_child(UI.label("昵称", 16, UI.MUTED))
	_nick_edit = UI.line_edit("1-16 个字")
	_nick_edit.text = str(app.user.get("nickname", ""))
	_nick_edit.max_length = 16
	card_col.add_child(_nick_edit)

	card_col.add_child(UI.label("头像", 16, UI.MUTED))
	var avatar_grid := GridContainer.new()
	avatar_grid.columns = 4
	avatar_grid.add_theme_constant_override("h_separation", 10)
	avatar_grid.add_theme_constant_override("v_separation", 10)
	card_col.add_child(avatar_grid)
	for i in range(UI.AVATAR_IDS.size()):
		var aid: String = str(UI.AVATAR_IDS[i])
		avatar_grid.add_child(_avatar_option(aid))

	_save_btn = UI.button("保存修改", true, 22)
	_save_btn.pressed.connect(_on_save)
	card_col.add_child(_save_btn)

	# ---- 战绩 ----
	col.add_child(UI.label("我的战绩", 20, UI.TEXT, true))
	_stats_row = UI.hbox(12)
	col.add_child(_stats_row)
	_fill_stats()

	# ---- 退出登录 ----
	col.add_child(UI.spacer(8))
	var logout_btn := UI.button("退出登录", false, 20)
	logout_btn.add_theme_color_override("font_color", UI.DANGER)
	logout_btn.add_theme_color_override("font_hover_color", UI.DANGER)
	logout_btn.add_theme_color_override("font_pressed_color", UI.DANGER)
	logout_btn.pressed.connect(_on_logout)
	col.add_child(logout_btn)

	_refresh_selection()


func on_mounted() -> void:
	_refresh_me()


func _refresh_me() -> void:
	var me: Dictionary = await app.net.fetch_me()
	if not is_instance_valid(self):
		return
	if me.get("ok", false) and me.get("data", {}) is Dictionary:
		app.apply_user(me.get("data", {}))
		if _stats_row != null:
			_fill_stats()
		if _avatar_preview != null:
			_avatar_preview.setup(_selected_avatar, str(app.user.get("nickname", "玩家")), 92.0, false)


func _fill_stats() -> void:
	for c in _stats_row.get_children():
		_stats_row.remove_child(c)
		c.queue_free()
	var u: Dictionary = app.user
	_stats_row.add_child(_stat("胜场", str(int(u.get("wins", 0))), UI.ACCENT))
	_stats_row.add_child(_stat("总局数", str(int(u.get("matches", 0))), UI.TEXT))
	_stats_row.add_child(_stat("等级", "Lv." + str(int(u.get("level", 1))), UI.GOLD))
	_stats_row.add_child(_stat("金币", UI.format_number(int(u.get("coins", 0))), UI.GOLD))


func _stat(title: String, value: String, color: Color) -> PanelContainer:
	var p := UI.panel(UI.PANEL, 16, UI.STROKE, 12)
	p.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	var v := UI.vbox(2)
	p.add_child(v)
	var t := UI.label(title, 13, UI.MUTED)
	t.horizontal_alignment = HORIZONTAL_ALIGNMENT_CENTER
	v.add_child(t)
	var val := UI.label(value, 22, color, true)
	val.horizontal_alignment = HORIZONTAL_ALIGNMENT_CENTER
	v.add_child(val)
	return p


func _avatar_option(aid: String) -> Button:
	var b := Button.new()
	b.focus_mode = Control.FOCUS_NONE
	b.custom_minimum_size = Vector2(0, 82)
	b.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	b.pressed.connect(_select_avatar.bind(aid))
	_avatar_btn[aid] = b
	var cc := CenterContainer.new()
	cc.mouse_filter = Control.MOUSE_FILTER_IGNORE
	b.add_child(cc)
	cc.set_anchors_and_offsets_preset(Control.PRESET_FULL_RECT)
	var av := AvatarView.new()
	cc.add_child(av)
	av.setup(aid, str(app.user.get("nickname", "玩家")), 52.0, false)
	return b


func _select_avatar(aid: String) -> void:
	_selected_avatar = aid
	_refresh_selection()
	if _avatar_preview != null:
		_avatar_preview.setup(_selected_avatar, _nick_edit.text if _nick_edit != null else str(app.user.get("nickname", "玩家")), 92.0, false)


func _refresh_selection() -> void:
	for aid in _avatar_btn.keys():
		var b: Button = _avatar_btn[aid]
		var selected: bool = str(aid) == _selected_avatar
		b.add_theme_stylebox_override("normal", UI.stylebox(Color(0.26, 0.9, 0.7, 0.18) if selected else Color(1, 1, 1, 0.04), 18, UI.ACCENT if selected else Color(1, 1, 1, 0.08), 2 if selected else 1, 4))
		b.add_theme_stylebox_override("hover", UI.stylebox(Color(0.26, 0.9, 0.7, 0.24) if selected else Color(1, 1, 1, 0.09), 18, UI.ACCENT if selected else Color(1, 1, 1, 0.12), 2 if selected else 1, 4))
		b.add_theme_stylebox_override("pressed", UI.stylebox(Color(0.26, 0.9, 0.7, 0.28), 18, UI.ACCENT, 2, 4))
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
