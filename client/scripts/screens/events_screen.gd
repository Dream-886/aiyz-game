extends Control
## 活动中心：任务进度、领取奖励。

const UI := preload("res://scripts/ui.gd")

var app = null
var _events: Array = []
var _list: VBoxContainer = null
var _coins_label: Label = null
var _empty_label: Label = null
var _claiming_id: int = -1


func _ready() -> void:
	var root := UI.vbox(14)
	var margin := UI.margin(root, 24, 58, 24, 34)
	add_child(margin)
	margin.set_anchors_and_offsets_preset(Control.PRESET_FULL_RECT)

	var header := UI.hbox(12)
	root.add_child(header)
	var back := UI.small_button("返回大厅", false)
	back.pressed.connect(func(): app.go("lobby"))
	header.add_child(back)
	header.add_child(UI.hspacer())
	_coins_label = UI.label("金币 " + UI.format_number(int(app.user.get("coins", 0))), 18, UI.GOLD, true)
	header.add_child(_coins_label)

	var title_row := UI.hbox(10)
	root.add_child(title_row)
	title_row.add_child(UI.heading("活动中心", 38))
	title_row.add_child(UI.pill("本地测试 · 示例数据", UI.GOLD) if bool(app.net.DEV_MOCK) else UI.pill("限时活动", UI.ACCENT))

	root.add_child(UI.label("完成任务后在这里领取金币奖励。", 17, UI.MUTED))

	_empty_label = UI.label("正在加载活动…", 18, UI.MUTED)
	root.add_child(_empty_label)

	var scroll := UI.scroll(UI.vbox(14))
	root.add_child(scroll)
	_list = scroll.get_child(0) as VBoxContainer


func on_mounted() -> void:
	_load()


func _load() -> void:
	var res: Dictionary = await app.net.fetch_events()
	if not is_instance_valid(self):
		return
	if not res.get("ok", false):
		_empty_label.text = "加载失败：" + str(res.get("message", "请稍后重试"))
		_empty_label.visible = true
		return
	var data = res.get("data", [])
	if not (data is Array):
		data = []
	_events = data
	_render()


func _render() -> void:
	_coins_label.text = "金币 " + UI.format_number(int(app.user.get("coins", 0)))
	for c in _list.get_children():
		_list.remove_child(c)
		c.queue_free()
	_empty_label.visible = _events.is_empty()
	if _events.is_empty():
		_empty_label.text = "暂无活动，敬请期待"
		return
	for ev in _events:
		if ev is Dictionary:
			_list.add_child(_event_card(ev))


func _rule_text(rule: String) -> String:
	match rule:
		"play_matches":
			return "完成对局"
		"wins":
			return "获得胜利"
		"checkin":
			return "每日签到"
		"login":
			return "登录游戏"
	return rule


func _event_card(ev: Dictionary) -> PanelContainer:
	var eid: int = int(ev.get("id", 0))
	var progress: int = int(ev.get("progress", 0))
	var target: int = int(ev.get("target", 1))
	if target < 1:
		target = 1
	var claimed: bool = bool(ev.get("claimed", false))
	var completed: bool = progress >= target
	var reward: int = int(ev.get("reward", 0))
	var p := UI.panel(UI.PANEL, 22, UI.STROKE, 18)
	var v := UI.vbox(10)
	p.add_child(v)

	var head := UI.hbox(8)
	v.add_child(head)
	head.add_child(UI.label(str(ev.get("title", "活动")), 22, UI.TEXT, true))
	head.add_child(UI.hspacer())
	if claimed:
		head.add_child(UI.pill("已领取", UI.MUTED))
	elif completed:
		head.add_child(UI.pill("可领取", UI.ACCENT))
	else:
		head.add_child(UI.pill("进行中", UI.GOLD))

	var desc: String = str(ev.get("desc", ""))
	if desc != "":
		v.add_child(UI.label(desc, 15, UI.MUTED))
	var rule: String = _rule_text(str(ev.get("rule", "")))
	if rule != "":
		v.add_child(UI.label("任务：" + rule, 15, UI.TEXT))

	var bar := ProgressBar.new()
	bar.min_value = 0.0
	bar.max_value = float(target)
	bar.value = float(mini(progress, target))
	bar.show_percentage = false
	bar.custom_minimum_size = Vector2(0, 10)
	bar.add_theme_stylebox_override("background", UI.stylebox(Color(1, 1, 1, 0.08), 999, Color(0, 0, 0, 0), 0, 0))
	bar.add_theme_stylebox_override("fill", UI.stylebox(UI.ACCENT if not claimed else UI.MUTED, 999, Color(0, 0, 0, 0), 0, 0))
	v.add_child(bar)

	var prog_row := UI.hbox(8)
	v.add_child(prog_row)
	prog_row.add_child(UI.label("进度 " + str(mini(progress, target)) + " / " + str(target), 14, UI.MUTED))
	prog_row.add_child(UI.hspacer())
	var end_at: String = str(ev.get("endAt", ""))
	if end_at.length() >= 10:
		prog_row.add_child(UI.label("截止 " + end_at.substr(0, 10), 14, UI.MUTED))

	var btn_text: String = "已领取"
	if not claimed and completed:
		btn_text = "领取 +" + str(reward) + " 金币"
	elif not claimed:
		btn_text = "未完成"
	if _claiming_id == eid:
		btn_text = "领取中…"
	var btn := UI.button(btn_text, completed and not claimed, 19)
	btn.custom_minimum_size = Vector2(0, 50)
	btn.disabled = claimed or not completed or _claiming_id == eid
	if not btn.disabled:
		btn.pressed.connect(_on_claim.bind(eid))
	v.add_child(btn)
	return p


func _on_claim(eid: int) -> void:
	if _claiming_id >= 0:
		return
	_claiming_id = eid
	_render()
	var res: Dictionary = await app.net.claim_event(eid)
	_claiming_id = -1
	if not is_instance_valid(self):
		return
	if res.get("ok", false):
		var reward_got: int = 0
		var d = res.get("data", {})
		if d is Dictionary:
			reward_got = int(d.get("reward", 0))
			app.user["coins"] = int(d.get("coins", app.user.get("coins", 0)))
			app.apply_user(app.user)
		for ev in _events:
			if ev is Dictionary and int(ev.get("id", 0)) == eid:
				ev["claimed"] = true
		app.toast("领取成功，金币 +" + str(reward_got))
	else:
		var err: String = str(res.get("error", ""))
		if err == "not_completed":
			app.toast("任务还没完成哦")
		elif err == "already_claimed":
			for ev in _events:
				if ev is Dictionary and int(ev.get("id", 0)) == eid:
					ev["claimed"] = true
			app.toast("奖励已经领过了")
		else:
			app.toast(str(res.get("message", "领取失败")))
	_render()
