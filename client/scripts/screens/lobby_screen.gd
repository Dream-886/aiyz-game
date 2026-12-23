extends Control
## 大厅：顶部头像/昵称/金币，入口（个人主页、签到、商城、活动），右下角「开始匹配」。

const UI := preload("res://scripts/ui.gd")
const AvatarView := preload("res://scripts/avatar_view.gd")

var app = null
var _coin_val: Label = null
var _wins_lbl: Label = null
var _name_lbl: Label = null
var _avatar_holder = null
var _refreshing: bool = false


func _ready() -> void:
	var root := UI.vbox(18)
	var margin := UI.margin(root, 24, 58, 24, 34)
	add_child(margin)
	margin.set_anchors_and_offsets_preset(Control.PRESET_FULL_RECT)

	var u: Dictionary = app.user
	var nickname: String = str(u.get("nickname", "玩家"))
	var avatar_id: String = str(u.get("avatar", "avatar_1"))
	var coins: int = int(u.get("coins", 0))
	var level: int = int(u.get("level", 1))
	var wins: int = int(u.get("wins", 0))

	# ---- 顶部信息栏 ----
	var top := UI.panel(Color(1, 1, 1, 0.07), 24, UI.STROKE, 16)
	root.add_child(top)
	var top_row := UI.hbox(14)
	top.add_child(top_row)
	var av := AvatarView.new()
	top_row.add_child(av)
	av.setup(avatar_id, nickname, 64.0, false)
	_avatar_holder = av
	var name_col := UI.vbox(2)
	name_col.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	top_row.add_child(name_col)
	_name_lbl = UI.label(nickname, 24, UI.TEXT, true)
	name_col.add_child(_name_lbl)
	_wins_lbl = UI.label("Lv." + str(level) + "  ·  " + str(wins) + " 场胜利", 15, UI.MUTED)
	name_col.add_child(_wins_lbl)
	var coin_col := UI.vbox(0)
	top_row.add_child(coin_col)
	var coin_cap := UI.label("金币", 13, UI.MUTED)
	coin_cap.horizontal_alignment = HORIZONTAL_ALIGNMENT_RIGHT
	coin_col.add_child(coin_cap)
	_coin_val = UI.label(UI.format_number(coins), 26, UI.GOLD, true)
	_coin_val.horizontal_alignment = HORIZONTAL_ALIGNMENT_RIGHT
	coin_col.add_child(_coin_val)

	# ---- 标题 ----
	var title_row := UI.hbox(10)
	root.add_child(title_row)
	title_row.add_child(UI.heading("大厅", 42))
	var mock_pill := UI.pill("本地测试 · 示例数据", UI.GOLD)
	if not bool(app.net.DEV_MOCK):
		mock_pill.visible = false
	title_row.add_child(mock_pill)

	var sub := UI.label("和朋友一起开一局，实时 3D 对战。", 18, UI.MUTED)
	root.add_child(sub)

	# ---- 入口 2x2 ----
	var grid := GridContainer.new()
	grid.columns = 2
	grid.add_theme_constant_override("h_separation", 14)
	grid.add_theme_constant_override("v_separation", 14)
	root.add_child(grid)
	grid.add_child(_entry_card("个人主页", "头像 · 昵称 · 战绩", "", UI.ACCENT, func(): app.go("profile")))
	grid.add_child(_entry_card("每日签到", "连续 7 天领金币", "", UI.GOLD, func(): app.go("checkin")))
	grid.add_child(_entry_card("商城", "皮肤 · 头像框", "", UI.ACCENT, func(): app.go("shop")))
	grid.add_child(_entry_card("活动中心", "做任务领奖励", "", Color("#6aa8ff"), func(): app.go("events")))

	var expand := Control.new()
	expand.size_flags_vertical = Control.SIZE_EXPAND_FILL
	root.add_child(expand)

	# ---- 开始匹配 ----
	var start := UI.button("开始匹配", true, 30)
	start.custom_minimum_size = Vector2(0, 82)
	start.pressed.connect(_on_start)
	root.add_child(start)
	var hint := UI.label("贪吃蛇 · 2-4 人实时对战 · 每局约 1-3 分钟", 15, UI.MUTED)
	hint.horizontal_alignment = HORIZONTAL_ALIGNMENT_CENTER
	root.add_child(hint)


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
	_coin_val.text = UI.format_number(int(app.user.get("coins", 0)))
	_wins_lbl.text = "Lv." + str(int(app.user.get("level", 1))) + "  ·  " + str(int(app.user.get("wins", 0))) + " 场胜利"
	_name_lbl.text = str(app.user.get("nickname", "玩家"))
	if _avatar_holder != null:
		_avatar_holder.setup(str(app.user.get("avatar", "avatar_1")), str(app.user.get("nickname", "玩家")), 64.0, false)


func _on_start() -> void:
	app.go("mode")


func _entry_card(title: String, desc: String, badge: String, accent: Color, cb: Callable) -> Button:
	var b := Button.new()
	b.focus_mode = Control.FOCUS_NONE
	b.custom_minimum_size = Vector2(0, 138)
	b.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	b.add_theme_stylebox_override("normal", UI.stylebox(UI.PANEL, 22, UI.STROKE, 1, 0))
	b.add_theme_stylebox_override("hover", UI.stylebox(Color(1, 1, 1, 0.10), 22, UI.STROKE, 1, 0))
	b.add_theme_stylebox_override("pressed", UI.stylebox(Color(1, 1, 1, 0.14), 22, UI.STROKE, 1, 0))
	b.add_theme_stylebox_override("focus", StyleBoxEmpty.new())
	b.pressed.connect(cb)

	var v := UI.vbox(6)
	v.mouse_filter = Control.MOUSE_FILTER_IGNORE
	var dot := ColorRect.new()
	dot.color = accent
	dot.custom_minimum_size = Vector2(26, 4)
	dot.mouse_filter = Control.MOUSE_FILTER_IGNORE
	v.add_child(dot)
	var title_row := UI.hbox(8)
	v.add_child(title_row)
	title_row.add_child(UI.label(title, 22, UI.TEXT, true))
	if badge != "":
		title_row.add_child(UI.pill(badge, UI.GOLD))
	var desc_l := UI.label(desc, 14, UI.MUTED)
	v.add_child(desc_l)
	var m := UI.margin(v, 18, 18, 18, 18)
	m.mouse_filter = Control.MOUSE_FILTER_IGNORE
	b.add_child(m)
	m.set_anchors_and_offsets_preset(Control.PRESET_FULL_RECT)
	return b
