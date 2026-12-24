extends Control
## 大厅（横屏 1560×720）：
## 左上 头像/昵称/等级/经验条；右上 金币/点券 + 设置；右侧竖排入口；
## 左中 玩法卡片（贪吃蛇大图卡 + 敬请期待玩法）；右下 金色「开始匹配」；左下版本号。

const UI := preload("res://scripts/ui.gd")
const AvatarView := preload("res://scripts/avatar_view.gd")

const LOCKED_MODES := [
	{"id": "hide", "name": "躲猫猫", "color": UI.CYAN},
	{"id": "gun", "name": "枪战", "color": UI.ORANGE},
	{"id": "parkour", "name": "酷跑", "color": Color(0.969, 0.561, 0.702)},
	{"id": "stage", "name": "闯关", "color": Color(0.60, 0.85, 0.35)},
	{"id": "maze", "name": "迷宫解密", "color": UI.VIOLET}
]

var app = null
var _coin_val: Label = null
var _point_val: Label = null
var _name_lbl: Label = null
var _level_lbl = null
var _exp_lbl: Label = null
var _exp_bar: ProgressBar = null
var _avatar_holder = null
var _refreshing: bool = false


func _ready() -> void:
	var root := UI.vbox(16)
	var margin := UI.margin(root, 36, 24, 36, 24)
	add_child(margin)
	margin.set_anchors_and_offsets_preset(Control.PRESET_FULL_RECT)

	var u: Dictionary = app.user
	# ================= 顶部信息栏 =================
	var top := UI.hbox(14)
	root.add_child(top)

	var player_panel := UI.panel(UI.PANEL_SOLID, 24, UI.STROKE, 12)
	player_panel.size_flags_vertical = Control.SIZE_SHRINK_CENTER
	top.add_child(player_panel)
	var player_row := UI.hbox(14)
	player_panel.add_child(player_row)
	var av := AvatarView.new()
	player_row.add_child(av)
	av.setup(str(u.get("avatar", "avatar_1")), str(u.get("nickname", "玩家")), 68.0, false)
	_avatar_holder = av
	var name_col := UI.vbox(4)
	player_row.add_child(name_col)
	var name_row := UI.hbox(8)
	name_col.add_child(name_row)
	_name_lbl = UI.label(str(u.get("nickname", "玩家")), 24, UI.TEXT, true)
	name_row.add_child(_name_lbl)
	_level_lbl = UI.pill("Lv." + str(int(u.get("level", 1))), UI.GOLD)
	name_row.add_child(_level_lbl)
	var exp_row := UI.hbox(8)
	name_col.add_child(exp_row)
	var exp: int = int(u.get("exp", 0))
	_exp_bar = UI.progress_bar(float(exp % 100), 100.0, UI.GOLD, 8)
	_exp_bar.custom_minimum_size = Vector2(190, 8)
	_exp_bar.size_flags_vertical = Control.SIZE_SHRINK_CENTER
	exp_row.add_child(_exp_bar)
	_exp_lbl = UI.label("经验 " + str(exp % 100) + "/100", 13, UI.MUTED)
	exp_row.add_child(_exp_lbl)

	top.add_child(UI.hspacer())

	# 金币 / 点券
	var coin_chip := _currency_chip("金币", UI.format_number(int(u.get("coins", 0))), UI.GOLD, true)
	top.add_child(coin_chip)
	var point_chip := _currency_chip("点券", "0", UI.VIOLET, false)
	top.add_child(point_chip)
	_coin_val = coin_chip.get_meta("value_label")
	_point_val = point_chip.get_meta("value_label")

	var settings_btn := UI.small_button("设置", false)
	settings_btn.custom_minimum_size = Vector2(78, 46)
	settings_btn.size_flags_vertical = Control.SIZE_SHRINK_CENTER
	settings_btn.pressed.connect(_on_settings)
	top.add_child(settings_btn)

	# ================= 中间内容 =================
	var content := UI.hbox(22)
	content.size_flags_vertical = Control.SIZE_EXPAND_FILL
	root.add_child(content)

	var left := UI.vbox(14)
	left.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	left.size_flags_vertical = Control.SIZE_EXPAND_FILL
	content.add_child(left)

	# 贪吃蛇主玩法大卡片
	left.add_child(_hero_card())

	# 敬请期待玩法横排
	var locked_row := UI.hbox(12)
	left.add_child(locked_row)
	for m in LOCKED_MODES:
		locked_row.add_child(_locked_card(m))

	# 右侧竖排入口
	var menu := UI.vbox(12)
	menu.custom_minimum_size = Vector2(122, 0)
	menu.size_flags_vertical = Control.SIZE_SHRINK_CENTER
	content.add_child(menu)
	menu.add_child(_menu_tile("签到", "每日领金币", UI.GOLD, func(): app.go("checkin")))
	menu.add_child(_menu_tile("商城", "皮肤头像框", UI.ORANGE, func(): app.go("shop")))
	menu.add_child(_menu_tile("活动", "做任务领奖", UI.CYAN, func(): app.go("events")))
	menu.add_child(_menu_tile("我的", "资料与战绩", UI.VIOLET, func(): app.go("profile")))

	# ================= 底部 =================
	var bottom := UI.hbox(18)
	root.add_child(bottom)
	var foot_col := UI.vbox(4)
	foot_col.size_flags_vertical = Control.SIZE_SHRINK_CENTER
	bottom.add_child(foot_col)
	var foot_row := UI.hbox(10)
	foot_col.add_child(foot_row)
	foot_row.add_child(UI.dot(UI.ACCENT))
	foot_row.add_child(UI.label("和朋友一起实时对战", 15, UI.MUTED))
	var ver_row := UI.hbox(10)
	foot_col.add_child(ver_row)
	ver_row.add_child(UI.label("v" + app.get_app_version(), 13, Color(0.50, 0.55, 0.64)))
	if bool(app.net.DEV_MOCK):
		ver_row.add_child(UI.pill("本地测试 · 示例数据", UI.GOLD))
	bottom.add_child(UI.hspacer())
	var cta := UI.gold_cta("开始匹配", "贪吃蛇 · 2-4 人实时对战", 32)
	cta.pressed.connect(_on_start)
	bottom.add_child(cta)


func _currency_chip(title: String, value: String, color: Color, primary: bool) -> PanelContainer:
	var p := UI.panel(UI.PANEL_SOLID if primary else UI.PANEL, 22, UI.STROKE if primary else UI.STROKE_SOFT, 10)
	p.size_flags_vertical = Control.SIZE_SHRINK_CENTER
	var row := UI.hbox(10)
	p.add_child(row)
	var mark := PanelContainer.new()
	mark.add_theme_stylebox_override("panel", UI.stylebox(Color(color.r, color.g, color.b, 0.20), 999, Color(color.r, color.g, color.b, 0.65), 1, 6))
	mark.custom_minimum_size = Vector2(34, 34)
	mark.size_flags_vertical = Control.SIZE_SHRINK_CENTER
	var ml := UI.label("金" if primary else "券", 16, color, true)
	ml.horizontal_alignment = HORIZONTAL_ALIGNMENT_CENTER
	ml.vertical_alignment = VERTICAL_ALIGNMENT_CENTER
	mark.add_child(ml)
	row.add_child(mark)
	var col := UI.vbox(0)
	row.add_child(col)
	var t := UI.label(title, 12, UI.MUTED)
	t.autowrap_mode = TextServer.AUTOWRAP_OFF
	col.add_child(t)
	var val := UI.label(value, 22, color, true)
	val.autowrap_mode = TextServer.AUTOWRAP_OFF
	col.add_child(val)
	p.set_meta("value_label", val)
	return p


func _hero_card() -> Button:
	var b := Button.new()
	b.focus_mode = Control.FOCUS_NONE
	b.size_flags_vertical = Control.SIZE_EXPAND_FILL
	b.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	b.custom_minimum_size = Vector2(0, 240)
	var normal := UI.stylebox(Color(0.085, 0.115, 0.18, 0.86), 26, Color(1.0, 0.80, 0.42, 0.42), 2, 0)
	normal.shadow_color = Color(0, 0, 0, 0.40)
	normal.shadow_size = 14
	normal.shadow_offset = Vector2(0, 6)
	b.add_theme_stylebox_override("normal", normal)
	b.add_theme_stylebox_override("hover", UI.stylebox(Color(0.11, 0.15, 0.23, 0.92), 26, UI.GOLD, 2, 0))
	b.add_theme_stylebox_override("pressed", UI.stylebox(Color(0.13, 0.17, 0.26, 0.95), 26, UI.GOLD_DEEP, 2, 0))
	b.add_theme_stylebox_override("focus", StyleBoxEmpty.new())
	b.pressed.connect(func(): app.go("mode"))

	var v := UI.vbox(10)
	v.mouse_filter = Control.MOUSE_FILTER_IGNORE
	# 顶行标签
	var top_row := UI.hbox(10)
	v.add_child(top_row)
	top_row.add_child(UI.pill("主打玩法", UI.GOLD))
	top_row.add_child(UI.pill("可玩", UI.ACCENT))
	top_row.add_child(UI.hspacer())
	top_row.add_child(_snake_motif())

	v.add_child(UI.spacer(4))
	var title := UI.label("贪吃蛇大作战", 52, UI.TEXT, true)
	title.autowrap_mode = TextServer.AUTOWRAP_OFF
	v.add_child(title)
	var desc := UI.label("20×20 立体棋盘，抢发光食物变长，活得最久、分数最高的人获胜。支持 2-4 人实时匹配对战。", 18, UI.MUTED)
	v.add_child(desc)

	var expand := Control.new()
	expand.size_flags_vertical = Control.SIZE_EXPAND_FILL
	expand.mouse_filter = Control.MOUSE_FILTER_IGNORE
	v.add_child(expand)

	var tags := UI.hbox(10)
	v.add_child(tags)
	tags.add_child(UI.pill("2-4 人", UI.TEXT))
	tags.add_child(UI.pill("20×20 棋盘", UI.TEXT))
	tags.add_child(UI.pill("实时对战", UI.ACCENT))
	tags.add_child(UI.hspacer())
	var go_hint := UI.label("点击进入模式选择  ›", 17, UI.GOLD, true)
	go_hint.autowrap_mode = TextServer.AUTOWRAP_OFF
	tags.add_child(go_hint)

	var m := UI.margin(v, 28, 24, 28, 22)
	m.mouse_filter = Control.MOUSE_FILTER_IGNORE
	b.add_child(m)
	m.set_anchors_and_offsets_preset(Control.PRESET_FULL_RECT)
	return b


func _snake_motif() -> HBoxContainer:
	var row := UI.hbox(5)
	row.mouse_filter = Control.MOUSE_FILTER_IGNORE
	row.size_flags_vertical = Control.SIZE_SHRINK_CENTER
	var colors: Array = [UI.ACCENT, UI.ACCENT, UI.ACCENT, UI.GOLD, Color(1, 0.62, 0.3)]
	for i in range(5):
		var c := ColorRect.new()
		c.color = Color(colors[i])
		c.custom_minimum_size = Vector2(18, 18)
		c.mouse_filter = Control.MOUSE_FILTER_IGNORE
		row.add_child(c)
	return row


func _locked_card(m: Dictionary) -> Button:
	var b := Button.new()
	b.focus_mode = Control.FOCUS_NONE
	b.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	b.custom_minimum_size = Vector2(0, 88)
	b.add_theme_stylebox_override("normal", UI.stylebox(Color(0.07, 0.095, 0.15, 0.72), 18, UI.STROKE_SOFT, 1, 0))
	b.add_theme_stylebox_override("hover", UI.stylebox(Color(0.10, 0.13, 0.20, 0.85), 18, Color(1, 0.82, 0.48, 0.30), 1, 0))
	b.add_theme_stylebox_override("pressed", UI.stylebox(Color(0.12, 0.15, 0.23, 0.9), 18, UI.STROKE, 1, 0))
	b.add_theme_stylebox_override("focus", StyleBoxEmpty.new())
	b.pressed.connect(_on_locked.bind(str(m["name"])))
	var accent: Color = m["color"]
	var v := UI.vbox(4)
	v.mouse_filter = Control.MOUSE_FILTER_IGNORE
	var row := UI.hbox(8)
	v.add_child(row)
	var bar := ColorRect.new()
	bar.color = accent
	bar.custom_minimum_size = Vector2(5, 18)
	bar.size_flags_vertical = Control.SIZE_SHRINK_CENTER
	bar.mouse_filter = Control.MOUSE_FILTER_IGNORE
	row.add_child(bar)
	row.add_child(UI.label(str(m["name"]), 20, UI.TEXT, true))
	var st := UI.label("敬请期待", 13, UI.MUTED)
	v.add_child(st)
	var mg := UI.margin(v, 14, 12, 14, 12)
	mg.mouse_filter = Control.MOUSE_FILTER_IGNORE
	b.add_child(mg)
	mg.set_anchors_and_offsets_preset(Control.PRESET_FULL_RECT)
	return b


func _menu_tile(title: String, subtitle: String, color: Color, cb: Callable) -> Button:
	var b := Button.new()
	b.focus_mode = Control.FOCUS_NONE
	b.custom_minimum_size = Vector2(122, 86)
	var normal := UI.stylebox(UI.PANEL, 18, UI.STROKE, 1, 0)
	normal.shadow_color = Color(0, 0, 0, 0.28)
	normal.shadow_size = 6
	b.add_theme_stylebox_override("normal", normal)
	b.add_theme_stylebox_override("hover", UI.stylebox(Color(0.12, 0.16, 0.24, 0.92), 18, color, 1, 0))
	b.add_theme_stylebox_override("pressed", UI.stylebox(Color(0.15, 0.19, 0.28, 0.95), 18, color, 1, 0))
	b.add_theme_stylebox_override("focus", StyleBoxEmpty.new())
	b.pressed.connect(cb)

	var v := UI.vbox(4)
	v.mouse_filter = Control.MOUSE_FILTER_IGNORE
	v.alignment = BoxContainer.ALIGNMENT_CENTER
	var badge := PanelContainer.new()
	badge.add_theme_stylebox_override("panel", UI.stylebox(Color(color.r, color.g, color.b, 0.18), 14, Color(color.r, color.g, color.b, 0.65), 1, 6))
	badge.custom_minimum_size = Vector2(40, 40)
	badge.size_flags_horizontal = Control.SIZE_SHRINK_CENTER
	badge.mouse_filter = Control.MOUSE_FILTER_IGNORE
	var glyph := UI.label(title.substr(0, 1), 20, color, true)
	glyph.horizontal_alignment = HORIZONTAL_ALIGNMENT_CENTER
	glyph.vertical_alignment = VERTICAL_ALIGNMENT_CENTER
	badge.add_child(glyph)
	v.add_child(badge)
	var name_l := UI.label(title, 16, UI.TEXT, true)
	name_l.horizontal_alignment = HORIZONTAL_ALIGNMENT_CENTER
	name_l.autowrap_mode = TextServer.AUTOWRAP_OFF
	v.add_child(name_l)
	var m := UI.margin(v, 8, 8, 8, 8)
	m.mouse_filter = Control.MOUSE_FILTER_IGNORE
	b.add_child(m)
	m.set_anchors_and_offsets_preset(Control.PRESET_FULL_RECT)
	b.tooltip_text = subtitle
	return b


func on_mounted() -> void:
	_refresh_user()


func _refresh_user() -> void:
	if _refreshing:
		return
	_refreshing = true
	var me: Dictionary = await app.net.fetch_me()
	_refreshing = false
	if not is_instance_valid(self):
		return
	if not me.get("ok", false):
		return
	var u = me.get("data", {})
	if not (u is Dictionary) or u.is_empty():
		return
	app.apply_user(u)
	_refresh_view()


func _refresh_view() -> void:
	var coins: int = int(app.user.get("coins", 0))
	var exp: int = int(app.user.get("exp", 0))
	if _coin_val != null:
		_coin_val.text = UI.format_number(coins)
	if _name_lbl != null:
		_name_lbl.text = str(app.user.get("nickname", "玩家"))
	if _level_lbl != null:
		var lbl = _level_lbl.get_child(0)
		if lbl != null:
			lbl.text = "Lv." + str(int(app.user.get("level", 1)))
	if _exp_bar != null:
		_exp_bar.value = float(exp % 100)
	if _exp_lbl != null:
		_exp_lbl.text = "经验 " + str(exp % 100) + "/100"
	if _avatar_holder != null:
		_avatar_holder.setup(str(app.user.get("avatar", "avatar_1")), str(app.user.get("nickname", "玩家")), 68.0, false)


func _on_start() -> void:
	app.go("mode")


func _on_locked(mode_name: String) -> void:
	app.toast(mode_name + " 正在开发中，敬请期待")


func _on_settings() -> void:
	app.toast("设置：头像/昵称和退出登录请到「我的」")
