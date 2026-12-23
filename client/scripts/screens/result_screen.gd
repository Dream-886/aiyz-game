extends Control
## 结算页：自己的名次、得分、金币，全部玩家排名，回大厅。

const UI := preload("res://scripts/ui.gd")
const AvatarView := preload("res://scripts/avatar_view.gd")

var app = null
var _balance_box: Dictionary = {}


func _ready() -> void:
	app.net.ws_close()
	var root := UI.vbox(16)
	var margin := UI.margin(root, 24, 58, 24, 34)
	add_child(margin)
	margin.set_anchors_and_offsets_preset(Control.PRESET_FULL_RECT)

	var res: Dictionary = app.last_result
	var rankings: Array = []
	var r_raw = res.get("rankings", [])
	if r_raw is Array:
		rankings = r_raw
	var my_uid: int = int(app.user.get("id", 0))
	var mine: Dictionary = {}
	for r in rankings:
		if r is Dictionary and int(r.get("userId", 0)) == my_uid:
			mine = r
	var my_rank: int = int(mine.get("rank", 0))
	var my_score: int = int(mine.get("score", 0))
	# 服务端 result.coins 是本局获得金币；排名里也有每人 coins，优先取自己的排名条目
	var my_coins: int = int(mine.get("coins", res.get("coins", 0)))
	var total_coins: int = int(app.user.get("coins", 0))

	var header := UI.hbox(10)
	root.add_child(header)
	header.add_child(UI.heading("对局结束", 40))
	header.add_child(UI.hspacer())
	var mock_pill := UI.pill("本地测试 · 示例数据", UI.GOLD)
	if not bool(app.net.DEV_MOCK):
		mock_pill.visible = false
	header.add_child(mock_pill)

	root.add_child(UI.label("贪吃蛇 · 房间 " + str(app.pending_match.get("roomId", "")), 16, UI.MUTED))

	# ---- 我的名次卡片 ----
	var hero := UI.panel(Color(1, 1, 1, 0.07), 26, UI.STROKE, 22)
	root.add_child(hero)
	var hero_col := UI.vbox(8)
	hero.add_child(hero_col)
	var rank_text: String = "第 " + str(my_rank) + " 名" if my_rank > 0 else "已完成"
	var rank_color: Color = UI.GOLD if my_rank == 1 else UI.TEXT
	var rank_lbl := UI.label(rank_text, 46, rank_color, true)
	rank_lbl.horizontal_alignment = HORIZONTAL_ALIGNMENT_CENTER
	hero_col.add_child(rank_lbl)
	var stats := UI.hbox(14)
	hero_col.add_child(stats)
	stats.add_child(_stat_box("得分", str(my_score), UI.TEXT, "score"))
	stats.add_child(_stat_box("本局金币", "+" + str(my_coins), UI.GOLD, "reward"))
	stats.add_child(_stat_box("金币余额", UI.format_number(total_coins), UI.ACCENT, "balance"))

	# ---- 排名列表 ----
	var list_title := UI.hbox(8)
	root.add_child(list_title)
	list_title.add_child(UI.label("本局排名", 20, UI.TEXT, true))
	list_title.add_child(UI.hspacer())
	list_title.add_child(UI.label(str(rankings.size()) + " 名玩家", 15, UI.MUTED))

	var scroll := UI.scroll(UI.vbox(10))
	root.add_child(scroll)
	var list: VBoxContainer = scroll.get_child(0) as VBoxContainer
	for r in rankings:
		if not (r is Dictionary):
			continue
		list.add_child(_rank_row(r, my_uid))

	var expand := Control.new()
	expand.size_flags_vertical = Control.SIZE_EXPAND_FILL
	root.add_child(expand)

	var back := UI.button("回大厅", true, 26)
	back.custom_minimum_size = Vector2(0, 74)
	back.pressed.connect(_on_back)
	root.add_child(back)


func on_mounted() -> void:
	_refresh_me()


func _refresh_me() -> void:
	var me: Dictionary = await app.net.fetch_me()
	if not is_instance_valid(self):
		return
	if me.get("ok", false) and me.get("data", {}) is Dictionary:
		app.apply_user(me.get("data", {}))
		var val = _balance_box.get("balance")
		if val != null and is_instance_valid(val):
			val.text = UI.format_number(int(app.user.get("coins", 0)))


func _stat_box(title: String, value: String, color: Color, key: String = "") -> PanelContainer:
	var p := UI.panel(Color(1, 1, 1, 0.04), 16, Color(1, 1, 1, 0.06), 12)
	p.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	var v := UI.vbox(2)
	p.add_child(v)
	var t := UI.label(title, 14, UI.MUTED)
	t.horizontal_alignment = HORIZONTAL_ALIGNMENT_CENTER
	v.add_child(t)
	var val := UI.label(value, 26, color, true)
	val.horizontal_alignment = HORIZONTAL_ALIGNMENT_CENTER
	v.add_child(val)
	if key != "":
		_balance_box[key] = val
	return p


func _avatar_for(uid: int, fallback: String = "") -> String:
	if fallback != "":
		return fallback
	if uid == int(app.user.get("id", 0)):
		return str(app.user.get("avatar", "avatar_1"))
	var players = app.pending_match.get("players", [])
	if players is Array:
		for p in players:
			if p is Dictionary and int(p.get("id", 0)) == uid:
				return str(p.get("avatar", "avatar_1"))
	return "avatar_1"


func _rank_row(r: Dictionary, my_uid: int) -> PanelContainer:
	var uid: int = int(r.get("userId", 0))
	var rank: int = int(r.get("rank", 0))
	var is_me: bool = uid == my_uid
	var p := UI.panel(Color(0.26, 0.9, 0.7, 0.10) if is_me else UI.PANEL, 18, UI.ACCENT if is_me else UI.STROKE, 12)
	var row := UI.hbox(12)
	p.add_child(row)
	var rank_color: Color = UI.GOLD if rank == 1 else (Color("#c9d4e8") if rank == 2 else (Color("#d9a273") if rank == 3 else UI.MUTED))
	var rank_l := UI.label("#" + str(rank), 24, rank_color, true)
	rank_l.custom_minimum_size = Vector2(48, 0)
	row.add_child(rank_l)
	var av := AvatarView.new()
	row.add_child(av)
	av.setup(_avatar_for(uid, str(r.get("avatar", ""))), str(r.get("nickname", "玩家")), 40.0, false)
	var name_col := UI.vbox(1)
	name_col.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	row.add_child(name_col)
	var nick: String = str(r.get("nickname", "玩家"))
	name_col.add_child(UI.label(nick + ("（你）" if is_me else ""), 18, UI.TEXT, is_me))
	name_col.add_child(UI.label("得分 " + str(int(r.get("score", 0))), 14, UI.MUTED))
	var coins_l := UI.label("+" + str(int(r.get("coins", 0))) + " 金币", 17, UI.GOLD, true)
	row.add_child(coins_l)
	return p


func _on_back() -> void:
	app.go("lobby")
