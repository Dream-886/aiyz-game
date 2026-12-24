extends RefCounted
## 统一 UI 风格与控件工厂（横屏 1560×720）。
## 风格：深色玻璃 + 金属描边 + 金色高亮（和平精英 / 金铲铲融合方向）。
## 字体：NotoSansSC Regular/Bold，通过 Theme + ThemeDB fallback 全局生效。

const BG_TOP := Color(0.043, 0.063, 0.118)
const BG_BOTTOM := Color(0.016, 0.022, 0.039)
const PANEL := Color(0.075, 0.102, 0.161, 0.78)
const PANEL_SOLID := Color(0.062, 0.086, 0.137, 0.94)
const PANEL_STRONG := Color(0.098, 0.133, 0.204, 0.92)
const STROKE := Color(1.0, 0.82, 0.48, 0.22)
const STROKE_SOFT := Color(1.0, 1.0, 1.0, 0.09)
const TEXT := Color(0.945, 0.957, 0.980)
const MUTED := Color(0.596, 0.643, 0.733)
const ACCENT := Color(0.263, 0.867, 0.788)
const ON_ACCENT := Color(0.024, 0.125, 0.094)
const GOLD := Color(1.0, 0.765, 0.298)
const GOLD_DEEP := Color(0.929, 0.573, 0.157)
const ORANGE := Color(1.0, 0.533, 0.180)
const ON_GOLD := Color(0.169, 0.082, 0.012)
const DANGER := Color(1.0, 0.365, 0.451)
const CYAN := Color(0.416, 0.659, 1.0)
const VIOLET := Color(0.694, 0.549, 1.0)
const AVATAR_COLORS := [
	Color(0.243, 0.902, 0.690), Color(1.0, 0.624, 0.353), Color(0.416, 0.659, 1.0), Color(1.0, 0.435, 0.569),
	Color(0.694, 0.549, 1.0), Color(1.0, 0.820, 0.400), Color(0.302, 0.816, 0.882), Color(0.969, 0.561, 0.702)
]
const AVATAR_IDS := ["avatar_1", "avatar_2", "avatar_3", "avatar_4", "avatar_5", "avatar_6", "avatar_7", "avatar_8"]
const FONT_REGULAR_PATH := "res://assets/fonts/NotoSansSC-Regular.ttf"
const FONT_BOLD_PATH := "res://assets/fonts/NotoSansSC-Bold.ttf"

static var _font_regular: Font = null
static var _font_bold: Font = null


static func font_regular() -> Font:
	if _font_regular == null:
		_font_regular = load(FONT_REGULAR_PATH)
	return _font_regular


static func font_bold() -> Font:
	if _font_bold == null:
		_font_bold = load(FONT_BOLD_PATH)
		if _font_bold == null:
			_font_bold = font_regular()
	return _font_bold


static func get_font(bold: bool = false) -> Font:
	return font_bold() if bold else font_regular()


static func apply_font(c: Control, bold: bool = false) -> void:
	var f := get_font(bold)
	if f != null:
		c.add_theme_font_override("font", f)


static func make_theme() -> Theme:
	var t := Theme.new()
	var reg := font_regular()
	var bold := font_bold()
	if reg == null:
		return t
	t.default_font = reg
	t.default_font_size = 18
	var types := [
		"Label", "Button", "LinkButton", "LineEdit", "TextEdit", "RichTextLabel",
		"OptionButton", "CheckBox", "CheckButton", "MenuButton", "PopupMenu",
		"TooltipLabel", "Tree", "ItemList", "TabBar", "TabContainer", "ProgressBar"
	]
	for type_name in types:
		var tn: String = str(type_name)
		t.set_font("font", tn, reg)
		t.set_font("normal_font", tn, reg)
		t.set_font("bold_font", tn, bold)
		t.set_font("italics_font", tn, reg)
		t.set_font("bold_italics_font", tn, bold)
		t.set_font("mono_font", tn, reg)
		if bold != null:
			t.set_font("title_font", tn, bold)
	return t


static func stylebox(bg: Color, radius: int = 20, border: Color = Color(1, 1, 1, 0), border_width: int = 1, pad: int = 16) -> StyleBoxFlat:
	var sb := StyleBoxFlat.new()
	sb.bg_color = bg
	sb.corner_radius_top_left = radius
	sb.corner_radius_top_right = radius
	sb.corner_radius_bottom_left = radius
	sb.corner_radius_bottom_right = radius
	if border.a > 0.0 and border_width > 0:
		sb.border_color = border
		sb.border_width_left = border_width
		sb.border_width_right = border_width
		sb.border_width_top = border_width
		sb.border_width_bottom = border_width
	sb.content_margin_left = pad
	sb.content_margin_right = pad
	sb.content_margin_top = pad
	sb.content_margin_bottom = pad
	return sb


static func glass_stylebox(bg: Color = PANEL, radius: int = 22, border: Color = STROKE, border_width: int = 1, pad: int = 16) -> StyleBoxFlat:
	var sb := stylebox(bg, radius, border, border_width, pad)
	sb.shadow_color = Color(0, 0, 0, 0.32)
	sb.shadow_size = 8
	sb.shadow_offset = Vector2(0, 3)
	return sb


static func panel(bg: Color = PANEL, radius: int = 22, border: Color = STROKE, pad: int = 16) -> PanelContainer:
	var p := PanelContainer.new()
	p.add_theme_stylebox_override("panel", glass_stylebox(bg, radius, border, 1, pad))
	return p


static func glass_panel(pad: int = 22, radius: int = 24) -> PanelContainer:
	return panel(PANEL, radius, STROKE, pad)


static func label(text: String, size: int = 20, color: Color = TEXT, bold: bool = false) -> Label:
	var l := Label.new()
	l.text = text
	l.add_theme_font_size_override("font_size", size)
	l.add_theme_color_override("font_color", color)
	apply_font(l, bold)
	l.autowrap_mode = TextServer.AUTOWRAP_WORD_SMART
	return l


static func heading(text: String, size: int = 34) -> Label:
	return label(text, size, TEXT, true)


static func gold_text(text: String, size: int = 20) -> Label:
	return label(text, size, GOLD, true)


static func button(text: String, primary: bool = true, font_size: int = 22) -> Button:
	var b := Button.new()
	b.text = text
	b.focus_mode = Control.FOCUS_NONE
	b.add_theme_font_size_override("font_size", font_size)
	apply_font(b, true)
	b.custom_minimum_size = Vector2(0, 58)
	if primary:
		# 金色主按钮
		var normal := stylebox(GOLD, 16, Color(1.0, 0.90, 0.62, 0.85), 1, 14)
		normal.shadow_color = Color(0.95, 0.55, 0.12, 0.35)
		normal.shadow_size = 10
		normal.shadow_offset = Vector2(0, 4)
		b.add_theme_stylebox_override("normal", normal)
		b.add_theme_stylebox_override("hover", stylebox(GOLD.lightened(0.12), 16, Color(1, 0.95, 0.75, 0.95), 1, 14))
		b.add_theme_stylebox_override("pressed", stylebox(GOLD_DEEP.darkened(0.08), 16, Color(1, 0.85, 0.55, 0.8), 1, 14))
		b.add_theme_stylebox_override("disabled", stylebox(Color(0.28, 0.30, 0.36, 0.55), 16, Color(1, 1, 1, 0.06), 1, 14))
		b.add_theme_stylebox_override("focus", StyleBoxEmpty.new())
		b.add_theme_color_override("font_color", ON_GOLD)
		b.add_theme_color_override("font_hover_color", ON_GOLD)
		b.add_theme_color_override("font_pressed_color", ON_GOLD)
		b.add_theme_color_override("font_focus_color", ON_GOLD)
		b.add_theme_color_override("font_disabled_color", Color(0.62, 0.65, 0.72))
	else:
		var ghost := stylebox(PANEL, 16, STROKE, 1, 14)
		ghost.shadow_color = Color(0, 0, 0, 0.25)
		ghost.shadow_size = 4
		b.add_theme_stylebox_override("normal", ghost)
		b.add_theme_stylebox_override("hover", stylebox(Color(0.13, 0.17, 0.25, 0.90), 16, GOLD, 1, 14))
		b.add_theme_stylebox_override("pressed", stylebox(Color(0.16, 0.20, 0.28, 0.95), 16, GOLD, 1, 14))
		b.add_theme_stylebox_override("disabled", stylebox(Color(0.10, 0.12, 0.16, 0.55), 16, Color(1, 1, 1, 0.05), 1, 14))
		b.add_theme_stylebox_override("focus", StyleBoxEmpty.new())
		b.add_theme_color_override("font_color", TEXT)
		b.add_theme_color_override("font_hover_color", GOLD)
		b.add_theme_color_override("font_pressed_color", GOLD)
		b.add_theme_color_override("font_focus_color", TEXT)
		b.add_theme_color_override("font_disabled_color", Color(0.45, 0.49, 0.57))
	return b


static func small_button(text: String, primary: bool = false) -> Button:
	var b := button(text, primary, 16)
	b.custom_minimum_size = Vector2(0, 42)
	return b


static func gold_cta(text: String, sub: String = "", font_size: int = 30) -> Button:
	var b := Button.new()
	b.focus_mode = Control.FOCUS_NONE
	b.custom_minimum_size = Vector2(320, 92)
	b.text = ""
	var normal := stylebox(GOLD, 20, Color(1.0, 0.91, 0.64, 0.9), 2, 0)
	normal.shadow_color = Color(0.95, 0.52, 0.10, 0.45)
	normal.shadow_size = 16
	normal.shadow_offset = Vector2(0, 5)
	b.add_theme_stylebox_override("normal", normal)
	b.add_theme_stylebox_override("hover", stylebox(GOLD.lightened(0.10), 20, Color(1, 0.96, 0.78, 1.0), 2, 0))
	b.add_theme_stylebox_override("pressed", stylebox(GOLD_DEEP, 20, Color(1, 0.84, 0.52, 0.85), 2, 0))
	b.add_theme_stylebox_override("disabled", stylebox(Color(0.28, 0.30, 0.36, 0.55), 20, Color(1, 1, 1, 0.06), 2, 0))
	b.add_theme_stylebox_override("focus", StyleBoxEmpty.new())
	var v := VBoxContainer.new()
	v.mouse_filter = Control.MOUSE_FILTER_IGNORE
	v.alignment = BoxContainer.ALIGNMENT_CENTER
	v.add_theme_constant_override("separation", 2)
	var main_l := label(text, font_size, ON_GOLD, true)
	main_l.horizontal_alignment = HORIZONTAL_ALIGNMENT_CENTER
	main_l.autowrap_mode = TextServer.AUTOWRAP_OFF
	v.add_child(main_l)
	if sub != "":
		var sub_l := label(sub, 14, Color(0.30, 0.17, 0.03, 0.85), true)
		sub_l.horizontal_alignment = HORIZONTAL_ALIGNMENT_CENTER
		sub_l.autowrap_mode = TextServer.AUTOWRAP_OFF
		v.add_child(sub_l)
	var m := MarginContainer.new()
	m.mouse_filter = Control.MOUSE_FILTER_IGNORE
	m.add_theme_constant_override("margin_left", 18)
	m.add_theme_constant_override("margin_right", 18)
	m.add_theme_constant_override("margin_top", 10)
	m.add_theme_constant_override("margin_bottom", 10)
	m.add_child(v)
	b.add_child(m)
	m.set_anchors_and_offsets_preset(Control.PRESET_FULL_RECT)
	return b


static func vbox(sep: int = 12) -> VBoxContainer:
	var v := VBoxContainer.new()
	v.add_theme_constant_override("separation", sep)
	return v


static func hbox(sep: int = 12) -> HBoxContainer:
	var h := HBoxContainer.new()
	h.add_theme_constant_override("separation", sep)
	return h


static func spacer(h: float = 16.0) -> Control:
	var s := Control.new()
	s.custom_minimum_size = Vector2(0, h)
	s.mouse_filter = Control.MOUSE_FILTER_IGNORE
	return s


static func hspacer() -> Control:
	var s := Control.new()
	s.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	s.mouse_filter = Control.MOUSE_FILTER_IGNORE
	return s


static func margin(child: Control, l: int = 20, t: int = 20, r: int = 20, b: int = 20) -> MarginContainer:
	var m := MarginContainer.new()
	m.add_theme_constant_override("margin_left", l)
	m.add_theme_constant_override("margin_top", t)
	m.add_theme_constant_override("margin_right", r)
	m.add_theme_constant_override("margin_bottom", b)
	if child != null:
		m.add_child(child)
	return m


static func page(child: Control, pad: int = 20) -> MarginContainer:
	var m := margin(child, pad, pad + 12, pad, pad + 12)
	m.set_anchors_and_offsets_preset(Control.PRESET_FULL_RECT)
	return m


static func scroll(child: Control) -> ScrollContainer:
	var s := ScrollContainer.new()
	s.horizontal_scroll_mode = ScrollContainer.SCROLL_MODE_DISABLED
	s.vertical_scroll_mode = ScrollContainer.SCROLL_MODE_AUTO
	s.size_flags_vertical = Control.SIZE_EXPAND_FILL
	s.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	if child != null:
		child.size_flags_horizontal = Control.SIZE_EXPAND_FILL
		s.add_child(child)
	return s


static func hscroll(child: Control) -> ScrollContainer:
	var s := ScrollContainer.new()
	s.horizontal_scroll_mode = ScrollContainer.SCROLL_MODE_AUTO
	s.vertical_scroll_mode = ScrollContainer.SCROLL_MODE_DISABLED
	s.size_flags_vertical = Control.SIZE_EXPAND_FILL
	s.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	if child != null:
		child.size_flags_vertical = Control.SIZE_EXPAND_FILL
		s.add_child(child)
	return s


static func line_edit(placeholder: String, secret: bool = false) -> LineEdit:
	var e := LineEdit.new()
	e.placeholder_text = placeholder
	e.secret = secret
	e.custom_minimum_size = Vector2(0, 52)
	e.add_theme_font_size_override("font_size", 19)
	apply_font(e, false)
	e.add_theme_color_override("font_color", TEXT)
	e.add_theme_color_override("font_placeholder_color", Color(0.48, 0.53, 0.62))
	e.add_theme_color_override("caret_color", GOLD)
	e.add_theme_stylebox_override("normal", stylebox(Color(1, 1, 1, 0.05), 14, STROKE_SOFT, 1, 13))
	e.add_theme_stylebox_override("focus", stylebox(Color(1, 1, 1, 0.07), 14, GOLD, 1, 13))
	e.add_theme_stylebox_override("read_only", stylebox(Color(1, 1, 1, 0.03), 14, STROKE_SOFT, 1, 13))
	return e


static func divider() -> ColorRect:
	var c := ColorRect.new()
	c.color = Color(1, 1, 1, 0.09)
	c.custom_minimum_size = Vector2(0, 1)
	c.mouse_filter = Control.MOUSE_FILTER_IGNORE
	return c


static func vdivider() -> ColorRect:
	var c := ColorRect.new()
	c.color = Color(1, 1, 1, 0.09)
	c.custom_minimum_size = Vector2(1, 0)
	c.mouse_filter = Control.MOUSE_FILTER_IGNORE
	return c


static func pill(text: String, color: Color = ACCENT) -> PanelContainer:
	var p := PanelContainer.new()
	p.add_theme_stylebox_override("panel", stylebox(Color(color.r, color.g, color.b, 0.14), 999, Color(color.r, color.g, color.b, 0.50), 1, 8))
	var l := label(text, 14, color, true)
	l.autowrap_mode = TextServer.AUTOWRAP_OFF
	p.add_child(l)
	p.size_flags_horizontal = Control.SIZE_SHRINK_BEGIN
	p.size_flags_vertical = Control.SIZE_SHRINK_CENTER
	return p


static func dot(color: Color, px: float = 10.0) -> ColorRect:
	var c := ColorRect.new()
	c.color = color
	c.custom_minimum_size = Vector2(px, px)
	c.size_flags_vertical = Control.SIZE_SHRINK_CENTER
	c.mouse_filter = Control.MOUSE_FILTER_IGNORE
	return c


static func progress_bar(value: float, max_value: float, color: Color = GOLD, height: int = 10) -> ProgressBar:
	var bar := ProgressBar.new()
	bar.min_value = 0.0
	bar.max_value = maxf(max_value, 0.001)
	bar.value = clampf(value, 0.0, max_value)
	bar.show_percentage = false
	bar.custom_minimum_size = Vector2(0, height)
	bar.add_theme_stylebox_override("background", stylebox(Color(1, 1, 1, 0.08), 999, Color(0, 0, 0, 0), 0, 0))
	bar.add_theme_stylebox_override("fill", stylebox(color, 999, Color(0, 0, 0, 0), 0, 0))
	return bar


static func avatar_index(avatar_id: String) -> int:
	var i := AVATAR_IDS.find(avatar_id)
	if i < 0:
		i = 0
	return i


static func avatar_color(avatar_id: String) -> Color:
	var c: Color = AVATAR_COLORS[avatar_index(avatar_id)]
	return c


static func format_number(n: int) -> String:
	var s := str(n)
	var out := ""
	var count := 0
	for i in range(s.length() - 1, -1, -1):
		out = s.substr(i, 1) + out
		count += 1
		if count % 3 == 0 and i > 0:
			out = "," + out
	return out
