extends Control
## 商城：皮肤 / 头像框，用金币购买。

const UI := preload("res://scripts/ui.gd")

var app = null
var _items: Array = []
var _owned_ids: Array = []
var _list: VBoxContainer = null
var _coins_label: Label = null
var _empty_label: Label = null
var _buying_id: int = -1
var _loaded: bool = false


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
	title_row.add_child(UI.heading("商城", 38))
	title_row.add_child(UI.pill("本地测试 · 示例数据", UI.GOLD) if bool(app.net.DEV_MOCK) else UI.pill("仅外观", UI.MUTED))

	root.add_child(UI.label("只卖外观，不影响对战数值。", 17, UI.MUTED))

	_empty_label = UI.label("正在加载商品…", 18, UI.MUTED)
	root.add_child(_empty_label)

	var scroll := UI.scroll(UI.vbox(14))
	root.add_child(scroll)
	_list = scroll.get_child(0) as VBoxContainer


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
	for c in _list.get_children():
		_list.remove_child(c)
		c.queue_free()
	_empty_label.visible = _items.is_empty()
	if _items.is_empty():
		_empty_label.text = "暂无商品"
		return
	for it in _items:
		if it is Dictionary:
			_list.add_child(_item_row(it))


func _type_label(t: String) -> String:
	if t == "skin":
		return "皮肤"
	if t == "frame":
		return "头像框"
	return "外观"


func _type_color(t: String) -> Color:
	if t == "frame":
		return UI.GOLD
	return UI.ACCENT


func _item_row(it: Dictionary) -> PanelContainer:
	var item_id: int = int(it.get("id", 0))
	var type: String = str(it.get("type", ""))
	var price: int = int(it.get("price", 0))
	var owned: bool = bool(it.get("owned", false)) or _owned_ids.has(item_id)
	var p := UI.panel(UI.PANEL, 20, UI.STROKE, 16)
	var row := UI.hbox(12)
	p.add_child(row)

	var swatch := ColorRect.new()
	swatch.color = _type_color(type)
	swatch.custom_minimum_size = Vector2(6, 64)
	swatch.size_flags_vertical = Control.SIZE_SHRINK_CENTER
	row.add_child(swatch)

	var col := UI.vbox(4)
	col.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	row.add_child(col)
	var name_row := UI.hbox(8)
	col.add_child(name_row)
	name_row.add_child(UI.label(str(it.get("name", "商品")), 21, UI.TEXT, true))
	name_row.add_child(UI.pill(_type_label(type), _type_color(type)))
	var desc: String = str(it.get("desc", it.get("description", "")))
	if desc != "":
		col.add_child(UI.label(desc, 14, UI.MUTED))

	var right := UI.vbox(6)
	row.add_child(right)
	var price_l := UI.label("已拥有" if owned else str(price) + " 金币", 17, UI.MUTED if owned else UI.GOLD, true)
	price_l.horizontal_alignment = HORIZONTAL_ALIGNMENT_RIGHT
	right.add_child(price_l)
	var buy := UI.small_button("已拥有" if owned else ("购买中…" if _buying_id == item_id else "购买"), not owned)
	buy.custom_minimum_size = Vector2(104, 44)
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
