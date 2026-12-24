extends Control
## 模式选择（横屏）：横排大卡片，选中金色描边高亮，底部返回 + 开始匹配。

const UI := preload("res://scripts/ui.gd")

const MODES := [
	{"id": "snake", "name": "贪吃蛇", "desc": "20×20 棋盘，抢发光食物，活得最久分数最高的人获胜。", "players": "2-4 人", "available": true, "accent": Color(0.263, 0.902, 0.702)},
	{"id": "hide", "name": "躲猫猫", "desc": "变身道具躲藏，追捕者限时找人。", "players": "4-8 人", "available": false, "accent": Color(0.416, 0.659, 1.0)},
	{"id": "gun", "name": "枪战", "desc": "3D 场景中的快速对战，先拿够击杀数获胜。", "players": "4-8 人", "available": false, "accent": Color(1.0, 0.624, 0.353)},
	{"id": "parkour", "name": "酷跑", "desc": "障碍竞速，第一个冲过终点的人赢。", "players": "2-6 人", "available": false, "accent": Color(0.969, 0.561, 0.702)},
	{"id": "stage", "name": "闯关", "desc": "合作闯过机关关卡，全员到达终点通关。", "players": "2-4 人", "available": false, "accent": Color(0.60, 0.85, 0.35)},
	{"id": "maze", "name": "迷宫解密", "desc": "协作找线索，解开迷宫机关逃出去。", "players": "2-4 人", "available": false, "accent": Color(0.694, 0.549, 1.0)}
]

var app = null
var _selected_id: String = "snake"
var _cards: Dictionary = {}
var _cta: Button = null
var _cta_holder: Control = null
var _coins_lbl: Label = null


func _ready() -> void:
	var root := UI.vbox(14)
	var margin := UI.margin(root, 40, 24, 40, 24)
	add_child(margin)
	margin.set_anchors_and_offsets_preset(Control.PRESET_FULL_RECT)

	# 顶部栏
	var header := UI.hbox(14)
	root.add_child(header)
	var back := UI.small_button("‹ 返回大厅", false)
	back.custom_minimum_size = Vector2(120, 44)
	back.pressed.connect(func(): app.go("lobby"))
	header.add_child(back)
	var title_col := UI.vbox(0)
	header.add_child(title_col)
	title_col.add_child(UI.heading("选择模式", 34))
	title_col.add_child(UI.label("选好玩法后开始匹配，实时 3D 对战。", 14, UI.MUTED))
	header.add_child(UI.hspacer())
	_coins_lbl = UI.label("金币 " + UI.format_number(int(app.user.get("coins", 0))), 18, UI.GOLD, true)
	header.add_child(_coins_lbl)
	if bool(app.net.DEV_MOCK):
		header.add_child(UI.pill("本地测试 · 示例数据", UI.GOLD))

	# 横排大卡片
	var row := UI.hbox(16)
	var scroll := UI.hscroll(row)
	root.add_child(scroll)
	for i in range(MODES.size()):
		var m: Dictionary = MODES[i]
		var card := _mode_card(m, i)
		row.add_child(card)
		_cards[str(m["id"])] = card

	# 底部操作栏
	var bottom := UI.hbox(16)
	root.add_child(bottom)
	var hint_col := UI.vbox(2)
	hint_col.size_flags_vertical = Control.SIZE_SHRINK_CENTER
	bottom.add_child(hint_col)
	hint_col.add_child(UI.label("当前选择", 13, UI.MUTED))
	hint_col.add_child(UI.label("贪吃蛇 · 2-4 人实时对战", 19, UI.TEXT, true))
	bottom.add_child(UI.hspacer())
	var back2 := UI.button("返回", false, 20)
	back2.custom_minimum_size = Vector2(140, 58)
	back2.pressed.connect(func(): app.go("lobby"))
	bottom.add_child(back2)
	_cta_holder = Control.new()
	_cta_holder.custom_minimum_size = Vector2(330, 92)
	bottom.add_child(_cta_holder)
	var cta := UI.gold_cta("开始匹配", "贪吃蛇 · 2-4 人实时对战", 28)
	cta.pressed.connect(_on_start)
	_cta = cta
	_cta_holder.add_child(cta)
	cta.set_anchors_and_offsets_preset(Control.PRESET_FULL_RECT)

	_refresh_selection()


func on_mounted() -> void:
	pass


func _mode_available(id: String) -> bool:
	var conf: Dictionary = app.config
	var modes = conf.get("modes", [])
	if modes is Array:
		for item in modes:
			if item is Dictionary and str(item.get("id", "")) == id:
				return bool(item.get("enabled", false))
	return id == "snake"


func _mode_card(m: Dictionary, idx: int) -> Button:
	var id: String = str(m["id"])
	var available: bool = bool(m["available"]) and _mode_available(id)
	var accent: Color = m["accent"]
	var b := Button.new()
	b.focus_mode = Control.FOCUS_NONE
	b.custom_minimum_size = Vector2(262, 0)
	b.size_flags_vertical = Control.SIZE_EXPAND_FILL
	b.add_theme_stylebox_override("focus", StyleBoxEmpty.new())
	if available:
		b.pressed.connect(_on_pick.bind(id))
	else:
		b.pressed.connect(_on_locked.bind(str(m["name"])))

	var v := UI.vbox(10)
	v.mouse_filter = Control.MOUSE_FILTER_IGNORE
	# 顶行
	var top_row := UI.hbox(8)
	v.add_child(top_row)
	top_row.add_child(UI.pill("可玩" if available else "敬请期待", accent if available else UI.MUTED))
	top_row.add_child(UI.hspacer())
	var idx_lbl := UI.label(str(idx + 1).pad_zeros(2), 16, Color(1, 1, 1, 0.22), true)
	top_row.add_child(idx_lbl)

	var expand_top := Control.new()
	expand_top.size_flags_vertical = Control.SIZE_EXPAND_FILL
	expand_top.mouse_filter = Control.MOUSE_FILTER_IGNORE
	v.add_child(expand_top)

	# 图标块
	var emblem := PanelContainer.new()
	emblem.add_theme_stylebox_override("panel", UI.stylebox(Color(accent.r, accent.g, accent.b, 0.14), 24, Color(accent.r, accent.g, accent.b, 0.50), 1, 16))
	emblem.custom_minimum_size = Vector2(76, 76)
	emblem.size_flags_horizontal = Control.SIZE_SHRINK_BEGIN
	emblem.mouse_filter = Control.MOUSE_FILTER_IGNORE
	var glyph_text: String = str(m["name"]).substr(0, 1)
	var glyph := UI.label(glyph_text, 34, UI.TEXT if available else UI.MUTED, true)
	glyph.horizontal_alignment = HORIZONTAL_ALIGNMENT_CENTER
	glyph.vertical_alignment = VERTICAL_ALIGNMENT_CENTER
	emblem.add_child(glyph)
	v.add_child(emblem)

	var name_l := UI.label(str(m["name"]), 34, UI.TEXT if available else UI.MUTED, true)
	name_l.autowrap_mode = TextServer.AUTOWRAP_OFF
	v.add_child(name_l)
	v.add_child(UI.label(str(m["desc"]), 15, UI.MUTED if available else Color(0.45, 0.49, 0.57)))

	var expand_bottom := Control.new()
	expand_bottom.size_flags_vertical = Control.SIZE_EXPAND_FILL
	expand_bottom.mouse_filter = Control.MOUSE_FILTER_IGNORE
	v.add_child(expand_bottom)

	var bar := ColorRect.new()
	bar.color = accent if available else Color(1, 1, 1, 0.12)
	bar.custom_minimum_size = Vector2(0, 3)
	bar.mouse_filter = Control.MOUSE_FILTER_IGNORE
	v.add_child(bar)
	var players_l := UI.label(str(m["players"]), 14, UI.MUTED)
	v.add_child(players_l)

	var mg := UI.margin(v, 22, 22, 22, 22)
	mg.mouse_filter = Control.MOUSE_FILTER_IGNORE
	b.add_child(mg)
	mg.set_anchors_and_offsets_preset(Control.PRESET_FULL_RECT)
	b.set_meta("available", available)
	b.set_meta("name", str(m["name"]))
	return b


func _style_card(id: String, selected: bool) -> void:
	if not _cards.has(id):
		return
	var b: Button = _cards[id]
	var available: bool = bool(b.get_meta("available", false))
	if selected and available:
		var normal := UI.stylebox(Color(0.16, 0.13, 0.09, 0.90), 24, UI.GOLD, 3, 0)
		normal.shadow_color = Color(0.95, 0.55, 0.12, 0.35)
		normal.shadow_size = 14
		normal.shadow_offset = Vector2(0, 5)
		b.add_theme_stylebox_override("normal", normal)
		b.add_theme_stylebox_override("hover", UI.stylebox(Color(0.20, 0.16, 0.10, 0.94), 24, UI.GOLD.lightened(0.18), 3, 0))
		b.add_theme_stylebox_override("pressed", UI.stylebox(Color(0.18, 0.14, 0.09, 0.94), 24, UI.GOLD_DEEP, 3, 0))
	else:
		var border: Color = Color(1.0, 0.82, 0.48, 0.30) if available else UI.STROKE_SOFT
		var bg: Color = Color(0.08, 0.11, 0.17, 0.80) if available else Color(0.05, 0.065, 0.10, 0.60)
		var normal2 := UI.stylebox(bg, 24, border, 1, 0)
		normal2.shadow_color = Color(0, 0, 0, 0.30)
		normal2.shadow_size = 8
		b.add_theme_stylebox_override("normal", normal2)
		b.add_theme_stylebox_override("hover", UI.stylebox(Color(0.11, 0.14, 0.21, 0.90), 24, UI.GOLD, 2, 0))
		b.add_theme_stylebox_override("pressed", UI.stylebox(Color(0.13, 0.16, 0.24, 0.94), 24, UI.GOLD_DEEP, 2, 0))
	if selected and available:
		b.set_meta("selected", true)
	else:
		b.set_meta("selected", false)



func _refresh_selection() -> void:
	for m in MODES:
		_style_card(str(m["id"]), str(m["id"]) == _selected_id)


func _on_pick(id: String) -> void:
	if _selected_id == id:
		return
	_selected_id = id
	_refresh_selection()
	if _cta != null:
		app.toast("已选择：" + _mode_name(id))


func _mode_name(id: String) -> String:
	for m in MODES:
		if str(m["id"]) == id:
			return str(m["name"])
	return id


func _on_locked(mode_name: String) -> void:
	app.toast(mode_name + " 正在开发中，敬请期待")


func _on_start() -> void:
	if _selected_id == "snake" and _mode_available("snake"):
		app.pending_mode = "snake"
		app.go("queue")
