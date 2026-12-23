extends Control
## 每日签到：7 天奖励，按北京时间每天一次（服务端判定）。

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
	_coins_label = UI.label("金币 " + UI.format_number(int(app.user.get("coins", 0))), 16, UI.GOLD, true)
	header.add_child(_coins_label)

	root.add_child(UI.heading("每日签到", 38))
	root.add_child(UI.label("每天签到领金币，连续 7 天奖励递增，中断一天从第 1 天重新计算。", 17, UI.MUTED))

	var card := UI.panel(Color(1, 1, 1, 0.07), 24, UI.STROKE, 20)
	root.add_child(card)
	var card_col := UI.vbox(14)
	card.add_child(card_col)

	_streak_label = UI.label("正在加载签到进度…", 24, UI.TEXT, true)
	card_col.add_child(_streak_label)
	_today_hint = UI.label("", 15, UI.MUTED)
	card_col.add_child(_today_hint)

	_days_row = UI.hbox(8)
	card_col.add_child(_days_row)
	card_col.add_child(UI.spacer(4))

	_msg = UI.label("", 16, UI.DANGER)
	_msg.visible = false
	card_col.add_child(_msg)

	_checkin_btn = UI.button("加载中…", true, 24)
	_checkin_btn.custom_minimum_size = Vector2(0, 66)
	_checkin_btn.disabled = true
	_checkin_btn.pressed.connect(_on_checkin)
	card_col.add_child(_checkin_btn)

	var note := UI.label("签到奖励由服务器统一发放并写入金币流水，修改手机时间无效。", 14, Color("#5b6784"))
	root.add_child(note)

	if app.net.DEV_MOCK:
		var mock_pill := UI.pill("本地测试 · 示例数据", UI.GOLD)
		root.add_child(mock_pill)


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
			Color(0.26, 0.9, 0.7, 0.16) if done else (Color(1.0, 0.78, 0.34, 0.16) if is_today else Color(1, 1, 1, 0.04)),
			16,
			UI.ACCENT if done else (UI.GOLD if is_today else Color(1, 1, 1, 0.07)),
			8
		)
		cell.size_flags_horizontal = Control.SIZE_EXPAND_FILL
		cell.custom_minimum_size = Vector2(0, 104)
		var v := UI.vbox(2)
		cell.add_child(v)
		var d_l := UI.label("第" + str(day) + "天", 12, UI.MUTED)
		d_l.horizontal_alignment = HORIZONTAL_ALIGNMENT_CENTER
		v.add_child(d_l)
		var r_l := UI.label(str(reward), 22, UI.GOLD if not done else UI.ACCENT, true)
		r_l.horizontal_alignment = HORIZONTAL_ALIGNMENT_CENTER
		v.add_child(r_l)
		var s_l := UI.label("已领" if done else ("今天" if is_today else "金币"), 11, UI.MUTED)
		s_l.horizontal_alignment = HORIZONTAL_ALIGNMENT_CENTER
		v.add_child(s_l)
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
