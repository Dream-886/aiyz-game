extends Control
## 结算页（横屏）：左侧我的成绩（名次/得分/本局金币/余额），右侧本局排名（自己高亮）。

const UI := preload("res://scripts/ui.gd")
const AvatarView := preload("res://scripts/avatar_view.gd")

var app = null
var _balance_box: Dictionary = {}


func _ready() -> void:
	app.net.ws_close()
	var root := UI.vbox(14)
	var margin := UI.margin(root, 44, 22, 44, 22)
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

	# ---------- 顶部 ----------
	var header := UI.hbox(12)
	root.add_child(header)
	header.add_child(UI.heading("对局结束", 36))
	header.add_child(UI.pill("贪吃蛇 · " + str(app.pending_match.get("roomId", "")), UI.ACCENT))
	header.add_child(UI.hspacer())
	if bool(app.net.DEV_MOCK):
		header.add_child(UI.pill("本地测试 · 示例数据", UI.GOLD))

	# ---------- 主体 ----------
	var body := UI.hbox(20)
	body.size_flags_vertical = Control.SIZE_EXPAND_FILL
	root.add_child(body)

	# 左：我的成绩
	var hero := UI.panel(Color(0.10, 0.085, 0.05, 0.86), 26, Color(1.0, 0.80, 0.42, 0.45), 24)
	hero.custom_minimum_size = Vector2(520, 0)
	hero.size_flags_vertical = Control.SIZE_EXPAND_FILL
	body.add_child(hero)
	var hero_col := UI.vbox(12)
	hero.add_child(hero_col)

	var hero_top := UI.hbox(10)
	hero_col.add_child(hero_top)
	hero_top.add_child(UI.pill("我的成绩", UI.GOLD))
	hero_top.add_child(UI.hspacer())
	var rank_text: String = "第 " + str(my_rank) + " 名" if my_rank > 0 else "已完成"
	var rank_color: Color = UI.GOLD if my_rank == 1 else UI.TEXT
	hero_col.add_child(UI.label("名次", 14, UI.MUTED))
	var rank_lbl := UI.label(rank_text, 72, rank_color, true)
	rank_lbl.autowrap_mode = TextServer.AUTOWRAP_OFF
	hero_col.add_child(rank_lbl)
	var rank_note := UI.label("恭喜拿下第一！" if my_rank == 1 else ("再接再厉，下一局稳了" if my_rank > 1 else "本局已结束"), 16, UI.MUTED)
	hero_col.add_child(rank_note)

	var expand := Control.new()
	expand.size_flags_vertical = Control.SIZE_EXPAND_FILL
	hero_col.add_child(expand)

	var stats := UI.hbox(12)
	hero_col.add_child(stats)
	stats.add_child(_stat_box("得分", str(my_score), UI.TEXT, "score"))
	stats.add_child(_stat_box("本局金币", "+" + str(my_coins), UI.GOLD, "reward"))
	stats.add_child(_stat_box("金币余额", UI.format_number(total_coins), UI.ACCENT, "balance"))

	# 右：本局排名
	var list_panel := UI.panel(UI.PANEL_SOLID, 26, UI.STROKE, 20)
	list_panel.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	list_panel.size_flags_vertical = Control.SIZE_EXPAND_FILL
	body.add_child(list_panel)
	var list_col := UI.vbox(10)
	list_panel.add_child(list_col)
	var list_head := UI.hbox(8)
	list_col.add_child(list_head)
	list_head.add_child(UI.label("本局排名", 20, UI.TEXT, true))
	list_head.add_child(UI.hspacer())
	list_head.add_child(UI.label(str(rankings.size()) + " 名玩家", 14, UI.MUTED))
	var scroll := UI.scroll(UI.vbox(8))
	list_col.add_child(scroll)
	var list: VBoxContainer = scroll.get_child(0) as VBoxContainer
	for r in rankings:
		if not (r is Dictionary):
			continue
		list.add_child(_rank_row(r, my_uid))

	# ---------- 底部 ----------
	var bottom := UI.hbox(16)
	root.add_child(bottom)
	var tip := UI.label("金币已自动计入账户，可在商城购买皮肤与头像框。", 15, UI.MUTED)
	tip.size_flags_vertical = Control.SIZE_SHRINK_CENTER
	bottom.add_child(tip)
	bottom.add_child(UI.hspacer())
	var back := UI.gold_cta("回大厅", "继续下一局", 26)
	back.custom_minimum_size = Vector2(280, 78)
	back.pressed.connect(_on_back)
	bottom.add_child(back)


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
	var p := UI.panel(Color(1, 1, 1, 0.05), 16, UI.STROKE_SOFT, 12)
	p.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	var v := UI.vbox(2)
	p.add_child(v)
	var t := UI.label(title, 13, UI.MUTED)
	t.horizontal_alignment = HORIZONTAL_ALIGNMENT_CENTER
	v.add_child(t)
	var val := UI.label(value, 24, color, true)
	val.horizontal_alignment = HORIZONTAL_ALIGNMENT_CENTER
	val.autowrap_mode = TextServer.AUTOWRAP_OFF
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
	var bg: Color = Color(0.20, 0.16, 0.08, 0.78) if is_me else Color(0.08, 0.11, 0.17, 0.72)
	var border: Color = UI.GOLD if is_me else UI.STROKE_SOFT
	var p := UI.panel(bg, 16, border, 10)
	if is_me:
		var sb := UI.stylebox(bg, 16, border, 2, 10)
		p.add_theme_stylebox_override("panel", sb)
	var row := UI.hbox(12)
	p.add_child(row)
	var rank_color: Color = UI.GOLD if rank == 1 else (Color("#c9d4e8") if rank == 2 else (Color("#d9a273") if rank == 3 else UI.MUTED))
	var rank_l := UI.label("#" + str(rank), 22, rank_color, true)
	rank_l.custom_minimum_size = Vector2(44, 0)
	rank_l.autowrap_mode = TextServer.AUTOWRAP_OFF
	row.add_child(rank_l)
	var av := AvatarView.new()
	row.add_child(av)
	av.setup(_avatar_for(uid, str(r.get("avatar", ""))), str(r.get("nickname", "玩家")), 40.0, false)
	var name_col := UI.vbox(1)
	name_col.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	row.add_child(name_col)
	var nick: String = str(r.get("nickname", "玩家"))
	var name_l := UI.label(nick + ("（你）" if is_me else ""), 17, UI.TEXT, is_me)
	name_l.autowrap_mode = TextServer.AUTOWRAP_OFF
	name_col.add_child(name_l)
	name_col.add_child(UI.label("得分 " + str(int(r.get("score", 0))), 13, UI.MUTED))
	var coins_l := UI.label("+" + str(int(r.get("coins", 0))) + " 金币", 16, UI.GOLD, true)
	coins_l.autowrap_mode = TextServer.AUTOWRAP_OFF
	row.add_child(coins_l)
	return p


func _on_back() -> void:
	app.go("lobby")
