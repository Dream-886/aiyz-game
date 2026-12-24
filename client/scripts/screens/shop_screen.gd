extends Control
## 商城（横屏）：3 列卡片网格，金币购买皮肤 / 头像框。

const UI := preload("res://scripts/ui.gd")

var app = null
var _items: Array = []
var _owned_ids: Array = []
var _grid: GridContainer = null
var _coins_label: Label = null
var _empty_label: Label = null
var _buying_id: int = -1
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
	header.add_child(UI.heading("商城", 34))
	header.add_child(UI.label("只卖外观，不影响对战数值", 14, UI.MUTED))
	header.add_child(UI.hspacer())
	_coins_label = UI.label("金币 " + UI.format_number(int(app.user.get("coins", 0))), 19, UI.GOLD, true)
	header.add_child(_coins_label)
	if bool(app.net.DEV_MOCK):
		header.add_child(UI.pill("本地测试 · 示例数据", UI.GOLD))

	_empty_label = UI.label("正在加载商品…", 18, UI.MUTED)
	root.add_child(_empty_label)

	var scroll := UI.scroll(UI.vbox(12))
	root.add_child(scroll)
	var wrap: VBoxContainer = scroll.get_child(0) as VBoxContainer
	_grid = GridContainer.new()
	_grid.columns = 3
	_grid.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	_grid.add_theme_constant_override("h_separation", 16)
	_grid.add_theme_constant_override("v_separation", 16)
	wrap.add_child(_grid)


func on_mounted() -> void:
	_load()


func _load() -> void:
	var res: Dictionary = await app.net.fetch_shop()
	if not is_instance_valid(self):
		return
	if not res.get("ok", false):
		_empty_label.text = "加载失败：" + str(res.get("message", "请稍后重试"))
		_empty_label.visible = true
		return
	var data = res.get("data", [])
	if not (data is Array):
		data = []
	_items = data
	_owned_ids = []
	for it in _items:
		if it is Dictionary and bool(it.get("owned", false)):
			_owned_ids.append(int(it.get("id", 0)))
	_loaded = true
	_render()


func _render() -> void:
	_coins_label.text = "金币 " + UI.format_number(int(app.user.get("coins", 0)))
	for c in _grid.get_children():
		_grid.remove_child(c)
		c.queue_free()
	_empty_label.visible = _items.is_empty()
	if _items.is_empty():
		_empty_label.text = "暂无商品，敬请期待"
		return
	for it in _items:
		if it is Dictionary:
			_grid.add_child(_item_row(it))


func _type_label(t: String) -> String:
	if t == "skin":
		return "角色皮肤"
	if t == "frame":
		return "头像框"
	return "外观"


func _type_color(t: String) -> Color:
	if t == "frame":
		return UI.GOLD
	return UI.ACCENT


func _type_glyph(t: String) -> String:
	if t == "skin":
		return "皮"
	if t == "frame":
		return "框"
	return "物"


func _item_row(it: Dictionary) -> PanelContainer:
	var item_id: int = int(it.get("id", 0))
	var type: String = str(it.get("type", ""))
	var price: int = int(it.get("price", 0))
	var owned: bool = bool(it.get("owned", false)) or _owned_ids.has(item_id)
	var color := _type_color(type)
	var p := UI.panel(Color(0.085, 0.115, 0.18, 0.84), 22, UI.GOLD if owned else UI.STROKE, 16)
	p.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	p.custom_minimum_size = Vector2(0, 176)
	var row := UI.hbox(14)
	p.add_child(row)

	var emblem := PanelContainer.new()
	emblem.add_theme_stylebox_override("panel", UI.stylebox(Color(color.r, color.g, color.b, 0.16), 18, Color(color.r, color.g, color.b, 0.55), 1, 10))
	emblem.custom_minimum_size = Vector2(64, 64)
	emblem.size_flags_vertical = Control.SIZE_SHRINK_CENTER
	var glyph := UI.label(_type_glyph(type), 26, color, true)
	glyph.horizontal_alignment = HORIZONTAL_ALIGNMENT_CENTER
	glyph.vertical_alignment = VERTICAL_ALIGNMENT_CENTER
	emblem.add_child(glyph)
	row.add_child(emblem)

	var col := UI.vbox(5)
	col.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	col.size_flags_vertical = Control.SIZE_SHRINK_CENTER
	row.add_child(col)
	var name_row := UI.hbox(8)
	col.add_child(name_row)
	var name_l := UI.label(str(it.get("name", "商品")), 21, UI.TEXT, true)
	name_l.autowrap_mode = TextServer.AUTOWRAP_OFF
	name_row.add_child(name_l)
	name_row.add_child(UI.pill(_type_label(type), color))
	var desc: String = str(it.get("desc", it.get("description", "")))
	if desc != "":
		var dl := UI.label(desc, 14, UI.MUTED)
		col.add_child(dl)

	var right := UI.vbox(6)
	right.size_flags_vertical = Control.SIZE_SHRINK_CENTER
	row.add_child(right)
	var price_l := UI.label("已拥有" if owned else str(price) + " 金币", 17, UI.MUTED if owned else UI.GOLD, true)
	price_l.horizontal_alignment = HORIZONTAL_ALIGNMENT_CENTER
	price_l.autowrap_mode = TextServer.AUTOWRAP_OFF
	right.add_child(price_l)
	var buy := UI.small_button("已拥有" if owned else ("购买中…" if _buying_id == item_id else "购买"), not owned)
	buy.custom_minimum_size = Vector2(112, 44)
	buy.disabled = owned or _buying_id == item_id
	if not owned:
		buy.pressed.connect(_on_buy.bind(item_id))
	right.add_child(buy)
	return p


func _on_buy(item_id: int) -> void:
	if _buying_id >= 0:
		return
	_buying_id = item_id
	_render()
	var res: Dictionary = await app.net.buy_item(item_id)
	_buying_id = -1
	if not is_instance_valid(self):
		return
	if res.get("ok", false):
		var d = res.get("data", {})
		if d is Dictionary:
			app.user["coins"] = int(d.get("coins", app.user.get("coins", 0)))
			var owned = d.get("owned", [])
			if owned is Array:
				_owned_ids = owned.duplicate()
			app.apply_user(app.user)
		for it in _items:
			if it is Dictionary and _owned_ids.has(int(it.get("id", 0))):
				it["owned"] = true
		app.toast("购买成功")
	else:
		var err: String = str(res.get("error", ""))
		if err == "insufficient_coins":
			app.toast("金币不足，去签到或玩一局赚金币吧")
		elif err == "already_owned":
			if not _owned_ids.has(item_id):
				_owned_ids.append(item_id)
			for it in _items:
				if it is Dictionary and int(it.get("id", 0)) == item_id:
					it["owned"] = true
			app.toast("已经拥有该物品")
		else:
			app.toast(str(res.get("message", "购买失败")))
	_render()
