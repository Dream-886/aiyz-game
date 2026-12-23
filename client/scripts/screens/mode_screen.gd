extends Control
## 模式选择：贪吃蛇可玩，其余模式显示「敬请期待」。

const UI := preload("res://scripts/ui.gd")

const MODES := [
	{"id": "snake", "name": "贪吃蛇", "desc": "20×20 棋盘，抢发光食物，活得最久分数最高的人获胜。", "players": "2-4 人", "available": true, "accent": Color(0.263, 0.902, 0.702)},
	{"id": "hide", "name": "躲猫猫", "desc": "变身道具躲藏，追捕者限时找人。", "players": "4-8 人", "available": false, "accent": Color(0.416, 0.659, 1.0)},
	{"id": "gun", "name": "枪战", "desc": "3D 场景中的快速对战，先拿够击杀数获胜。", "players": "4-8 人", "available": false, "accent": Color(1.0, 0.624, 0.353)},
	{"id": "parkour", "name": "酷跑", "desc": "障碍竞速，第一个冲过终点的人赢。", "players": "2-6 人", "available": false, "accent": Color(0.969, 0.561, 0.702)},
	{"id": "stage", "name": "闯关", "desc": "合作闯过机关关卡，全员到达终点通关。", "players": "2-4 人", "available": false, "accent": Color(0.6, 0.85, 0.35)},
	{"id": "maze", "name": "迷宫解密", "desc": "协作找线索，解开迷宫机关逃出去。", "players": "2-4 人", "available": false, "accent": Color(0.694, 0.549, 1.0)}
]

var app = null


func _ready() -> void:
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

	root.add_child(UI.heading("选择模式", 38))
	root.add_child(UI.label("联机实时对战，选一个模式开始匹配。", 18, UI.MUTED))
	root.add_child(UI.spacer(2))

	var list := UI.vbox(14)
	var scroll := UI.scroll(list)
	root.add_child(scroll)

	for m in MODES:
		list.add_child(_mode_card(m))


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


func _mode_card(m: Dictionary) -> Button:
	var id: String = str(m["id"])
	var available: bool = bool(m["available"]) and _mode_available(id)
	var accent: Color = m["accent"]
	var b := Button.new()
	b.focus_mode = Control.FOCUS_NONE
	b.custom_minimum_size = Vector2(0, 138)
	b.add_theme_stylebox_override("normal", UI.stylebox(UI.PANEL if available else Color(1, 1, 1, 0.03), 22, UI.STROKE if available else Color(1, 1, 1, 0.06), 1, 0))
	b.add_theme_stylebox_override("hover", UI.stylebox(Color(1, 1, 1, 0.10), 22, UI.STROKE, 1, 0))
	b.add_theme_stylebox_override("pressed", UI.stylebox(Color(1, 1, 1, 0.14), 22, UI.STROKE, 1, 0))
	b.add_theme_stylebox_override("focus", StyleBoxEmpty.new())
	if available:
		b.pressed.connect(_on_mode.bind(id))
	else:
		b.pressed.connect(_on_locked.bind(str(m["name"])))

	var v := UI.vbox(6)
	v.mouse_filter = Control.MOUSE_FILTER_IGNORE
	var row := UI.hbox(10)
	v.add_child(row)
	row.add_child(UI.label(str(m["name"]), 26, UI.TEXT if available else UI.MUTED, true))
	var badge := UI.pill("可玩" if available else "敬请期待", accent if available else UI.MUTED)
	row.add_child(badge)
	row.add_child(UI.hspacer())
	var players := UI.label(str(m["players"]), 15, UI.MUTED)
	row.add_child(players)
	var desc := UI.label(str(m["desc"]), 15, UI.MUTED if available else Color("#6d7893"))
	v.add_child(desc)
	var bar := ColorRect.new()
	bar.color = accent if available else Color(1, 1, 1, 0.12)
	bar.custom_minimum_size = Vector2(0, 3)
	bar.mouse_filter = Control.MOUSE_FILTER_IGNORE
	v.add_child(UI.spacer(2))
	v.add_child(bar)
	var mg := UI.margin(v, 20, 18, 20, 18)
	mg.mouse_filter = Control.MOUSE_FILTER_IGNORE
	b.add_child(mg)
	mg.set_anchors_and_offsets_preset(Control.PRESET_FULL_RECT)
	return b


func _on_mode(id: String) -> void:
	if id == "snake":
		app.pending_mode = id
		app.go("queue")


func _on_locked(mode_name: String) -> void:
	app.toast(mode_name + " 正在开发中，敬请期待")
