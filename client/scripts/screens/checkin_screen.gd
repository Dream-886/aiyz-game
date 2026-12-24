extends Control
## 每日签到（横屏）：左侧连续签到状态与领取按钮，右侧 7 天奖励格子。

const UI := preload("res://scripts/ui.gd")

var app = null
var _data: Dictionary = {}
var _days_row: HBoxContainer = null
var _streak_label: Label = null
var _today_hint: Label = null
var _coins_label: Label = null
var _checkin_btn: Button = null
var _msg: Label = null
var _busy: bool = false
var _loaded: bool = false


func _ready() -> void:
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
	header.add_child(UI.heading("每日签到", 34))
	header.add_child(UI.spacer(0))
	header.add_child(UI.hspacer())
	_coins_label = UI.label("金币 " + UI.format_number(int(app.user.get("coins", 0))), 19, UI.GOLD, true)
	header.add_child(_coins_label)
	if bool(app.net.DEV_MOCK):
		header.add_child(UI.pill("本地测试 · 示例数据", UI.GOLD))

	var body := UI.hbox(18)
	body.size_flags_vertical = Control.SIZE_EXPAND_FILL
	root.add_child(body)

	# 左：状态与领取
	var left := UI.panel(Color(0.10, 0.085, 0.05, 0.84), 26, Color(1.0, 0.80, 0.42, 0.42), 24)
	left.custom_minimum_size = Vector2(430, 0)
	left.size_flags_vertical = Control.SIZE_EXPAND_FILL
	body.add_child(left)
	var left_col := UI.vbox(10)
	left.add_child(left_col)
	var pill_row := UI.hbox(8)
	left_col.add_child(pill_row)
	pill_row.add_child(UI.pill("每日签到", UI.GOLD))
	pill_row.add_child(UI.pill("北京时间每天一次", UI.MUTED))
	left_col.add_child(UI.spacer(4))
	_streak_label = UI.label("正在加载…", 36, UI.TEXT, true)
	_streak_label.autowrap_mode = TextServer.AUTOWRAP_OFF
	left_col.add_child(_streak_label)
	_today_hint = UI.label("", 16, UI.MUTED)
	left_col.add_child(_today_hint)
	var expand := Control.new()
	expand.size_flags_vertical = Control.SIZE_EXPAND_FILL
	left_col.add_child(expand)
	_msg = UI.label("", 15, UI.DANGER)
	_msg.visible = false
	left_col.add_child(_msg)
	_checkin_btn = UI.button("加载中…", true, 24)
	_checkin_btn.custom_minimum_size = Vector2(0, 64)
	_checkin_btn.disabled = true
	_checkin_btn.pressed.connect(_on_checkin)
	left_col.add_child(_checkin_btn)
	var note := UI.label("奖励由服务器发放并计入金币流水，改手机时间无效。", 12, Color(0.47, 0.52, 0.61))
	left_col.add_child(note)

	# 右：7 天奖励
	var right := UI.panel(UI.PANEL_SOLID, 26, UI.STROKE, 22)
	right.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	right.size_flags_vertical = Control.SIZE_EXPAND_FILL
	body.add_child(right)
	var right_col := UI.vbox(12)
	right.add_child(right_col)
	var rhead := UI.hbox(8)
	right_col.add_child(rhead)
	rhead.add_child(UI.label("7 天奖励", 20, UI.TEXT, true))
	rhead.add_child(UI.hspacer())
	rhead.add_child(UI.label("连续 7 天奖励递增，中断一天从第 1 天重新计算", 13, UI.MUTED))
	_days_row = UI.hbox(10)
	_days_row.size_flags_vertical = Control.SIZE_EXPAND_FILL
	right_col.add_child(_days_row)
	var legend := UI.hbox(16)
	right_col.add_child(legend)
	legend.add_child(_legend_item(UI.ACCENT, "已领取"))
	legend.add_child(_legend_item(UI.GOLD, "今天"))
	legend.add_child(_legend_item(Color(1, 1, 1, 0.28), "未到"))

	if app.net.DEV_MOCK:
		pass


func _legend_item(color: Color, text: String) -> HBoxContainer:
	var h := UI.hbox(6)
	h.add_child(UI.dot(color, 10.0))
	h.add_child(UI.label(text, 13, UI.MUTED))
	return h


func on_mounted() -> void:
	_load()


func _load() -> void:
	var res: Dictionary = await app.net.fetch_checkin()
	if not is_instance_valid(self):
		return
	if not res.get("ok", false):
		_streak_label.text = "加载失败"
		_today_hint.text = str(res.get("message", "请稍后重试"))
		_checkin_btn.text = "重新加载"
		_checkin_btn.disabled = false
		_loaded = false
		return
	var data = res.get("data", {})
	if not (data is Dictionary):
		return
	_data = data
	_loaded = true
	_render()


func _clear_days() -> void:
	for c in _days_row.get_children():
		_days_row.remove_child(c)
		c.queue_free()


func _render() -> void:
	var days: Array = []
	var raw_days = _data.get("days", [])
	if raw_days is Array:
		days = raw_days
	var today_index: int = int(_data.get("todayIndex", 1))
	var streak: int = int(_data.get("streak", 0))
	var can_checkin: bool = bool(_data.get("canCheckin", false))
	_streak_label.text = "已连续签到 " + str(streak) + " 天"
	_coins_label.text = "金币 " + UI.format_number(int(app.user.get("coins", 0)))

	_clear_days()
	var today_reward: int = 10
	for d in days:
		if not (d is Dictionary):
			continue
		var day: int = int(d.get("day", 1))
		var reward: int = int(d.get("reward", 0))
		if day == today_index:
			today_reward = reward
		var done: bool = day < today_index or (day == today_index and not can_checkin)
		var is_today: bool = day == today_index
		var cell := UI.panel(
			Color(0.26, 0.87, 0.79, 0.14) if done else (Color(1.0, 0.76, 0.30, 0.16) if is_today else Color(1, 1, 1, 0.04)),
			20,
			UI.ACCENT if done else (UI.GOLD if is_today else Color(1, 1, 1, 0.07)),
			14
		)
		cell.size_flags_horizontal = Control.SIZE_EXPAND_FILL
		cell.custom_minimum_size = Vector2(0, 120)
		var v := UI.vbox(4)
		v.alignment = BoxContainer.ALIGNMENT_CENTER
		cell.add_child(v)
		var d_l := UI.label("第 " + str(day) + " 天", 15, UI.MUTED)
		d_l.horizontal_alignment = HORIZONTAL_ALIGNMENT_CENTER
		d_l.autowrap_mode = TextServer.AUTOWRAP_OFF
		v.add_child(d_l)
		var r_l := UI.label(str(reward), 36, UI.GOLD if not done else UI.ACCENT, true)
		r_l.horizontal_alignment = HORIZONTAL_ALIGNMENT_CENTER
		r_l.autowrap_mode = TextServer.AUTOWRAP_OFF
		v.add_child(r_l)
		var s_l := UI.label("金币", 13, UI.MUTED)
		s_l.horizontal_alignment = HORIZONTAL_ALIGNMENT_CENTER
		s_l.autowrap_mode = TextServer.AUTOWRAP_OFF
		v.add_child(s_l)
		var tag := UI.pill("已领" if done else ("今天" if is_today else "未到"), UI.ACCENT if done else (UI.GOLD if is_today else UI.MUTED))
		tag.size_flags_horizontal = Control.SIZE_SHRINK_CENTER
		v.add_child(tag)
		_days_row.add_child(cell)

	if can_checkin:
		_today_hint.text = "今天可领第 " + str(today_index) + " 天奖励：+" + str(today_reward) + " 金币"
		_checkin_btn.text = "签到领取 +" + str(today_reward) + " 金币"
		_checkin_btn.disabled = false
	else:
		_today_hint.text = "今天已签到，明天再来。"
		_checkin_btn.text = "今天已签到"
		_checkin_btn.disabled = true
	_msg.visible = false


func _on_checkin() -> void:
	if _busy:
		return
	if not _loaded:
		_load()
		return
	_busy = true
	_checkin_btn.disabled = true
	_checkin_btn.text = "领取中…"
	var res: Dictionary = await app.net.do_checkin()
	_busy = false
	if not is_instance_valid(self):
		return
	if res.get("ok", false):
		var d = res.get("data", {})
		if d is Dictionary:
			var reward: int = int(d.get("reward", 0))
			app.user["coins"] = int(d.get("coins", app.user.get("coins", 0)))
			app.apply_user(app.user)
			app.toast("签到成功，金币 +" + str(reward))
		await _load()
	else:
		var err: String = str(res.get("error", ""))
		if err == "already_checked":
			app.toast("今天已经签到过了")
			await _load()
		else:
			app.toast(str(res.get("message", "签到失败，请稍后重试")))
			_msg.text = str(res.get("message", "签到失败，请稍后重试"))
			_msg.visible = true
			_checkin_btn.disabled = false
			_checkin_btn.text = "重新签到"
