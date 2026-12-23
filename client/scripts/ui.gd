extends RefCounted
## 统一 UI 风格与控件工厂。
## 深色 3D 游戏大厅风：深海军蓝底 + 玻璃感面板 + 薄荷绿强调色。

const BG_TOP := Color(0.043, 0.071, 0.149)
const BG_BOTTOM := Color(0.027, 0.075, 0.063)
const PANEL := Color(1, 1, 1, 0.06)
const PANEL_STRONG := Color(0.075, 0.110, 0.200)
const STROKE := Color(1, 1, 1, 0.10)
const TEXT := Color(0.933, 0.953, 1.0)
const MUTED := Color(0.553, 0.600, 0.710)
const ACCENT := Color(0.263, 0.902, 0.702)
const ON_ACCENT := Color(0.024, 0.125, 0.094)
const GOLD := Color(1.0, 0.784, 0.341)
const DANGER := Color(1.0, 0.365, 0.451)
const AVATAR_COLORS := [
	Color(0.243, 0.902, 0.690), Color(1.0, 0.624, 0.353), Color(0.416, 0.659, 1.0), Color(1.0, 0.435, 0.569),
	Color(0.694, 0.549, 1.0), Color(1.0, 0.820, 0.400), Color(0.302, 0.816, 0.882), Color(0.969, 0.561, 0.702)
]
const AVATAR_IDS := ["avatar_1", "avatar_2", "avatar_3", "avatar_4", "avatar_5", "avatar_6", "avatar_7", "avatar_8"]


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


static func panel(bg: Color = PANEL, radius: int = 22, border: Color = STROKE, pad: int = 16) -> PanelContainer:
	var p := PanelContainer.new()
	p.add_theme_stylebox_override("panel", stylebox(bg, radius, border, 1, pad))
	return p


static func label(text: String, size: int = 20, color: Color = TEXT, bold: bool = false) -> Label:
	var l := Label.new()
	l.text = text
	l.add_theme_font_size_override("font_size", size)
	l.add_theme_color_override("font_color", color)
	l.autowrap_mode = TextServer.AUTOWRAP_WORD_SMART
	if bold:
		l.add_theme_constant_override("outline_size", 1)
		l.add_theme_color_override("font_outline_color", color)
	return l


static func heading(text: String, size: int = 34) -> Label:
	return label(text, size, TEXT, true)


static func button(text: String, primary: bool = true, font_size: int = 22) -> Button:
	var b := Button.new()
	b.text = text
	b.focus_mode = Control.FOCUS_NONE
	b.add_theme_font_size_override("font_size", font_size)
	b.custom_minimum_size = Vector2(0, 58)
	if primary:
		b.add_theme_stylebox_override("normal", stylebox(ACCENT, 18, Color(0, 0, 0, 0), 0, 14))
		b.add_theme_stylebox_override("hover", stylebox(ACCENT.lightened(0.10), 18, Color(0, 0, 0, 0), 0, 14))
		b.add_theme_stylebox_override("pressed", stylebox(ACCENT.darkened(0.14), 18, Color(0, 0, 0, 0), 0, 14))
		b.add_theme_stylebox_override("disabled", stylebox(Color(1, 1, 1, 0.08), 18, Color(0, 0, 0, 0), 0, 14))
		b.add_theme_stylebox_override("focus", StyleBoxEmpty.new())
		b.add_theme_color_override("font_color", ON_ACCENT)
		b.add_theme_color_override("font_hover_color", ON_ACCENT)
		b.add_theme_color_override("font_pressed_color", ON_ACCENT)
		b.add_theme_color_override("font_focus_color", ON_ACCENT)
		b.add_theme_color_override("font_disabled_color", MUTED)
	else:
		b.add_theme_stylebox_override("normal", stylebox(PANEL, 18, STROKE, 1, 14))
		b.add_theme_stylebox_override("hover", stylebox(Color(1, 1, 1, 0.11), 18, STROKE, 1, 14))
		b.add_theme_stylebox_override("pressed", stylebox(Color(1, 1, 1, 0.15), 18, STROKE, 1, 14))
		b.add_theme_stylebox_override("disabled", stylebox(Color(1, 1, 1, 0.04), 18, Color(1, 1, 1, 0.05), 1, 14))
		b.add_theme_stylebox_override("focus", StyleBoxEmpty.new())
		b.add_theme_color_override("font_color", TEXT)
		b.add_theme_color_override("font_hover_color", TEXT)
		b.add_theme_color_override("font_pressed_color", TEXT)
		b.add_theme_color_override("font_focus_color", TEXT)
		b.add_theme_color_override("font_disabled_color", MUTED)
	return b


static func small_button(text: String, primary: bool = false) -> Button:
	var b := button(text, primary, 16)
	b.custom_minimum_size = Vector2(0, 42)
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
	return s


static func hspacer() -> Control:
	var s := Control.new()
	s.size_flags_horizontal = Control.SIZE_EXPAND_FILL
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
	if child != null:
		child.size_flags_horizontal = Control.SIZE_EXPAND_FILL
		s.add_child(child)
	return s


static func line_edit(placeholder: String, secret: bool = false) -> LineEdit:
	var e := LineEdit.new()
	e.placeholder_text = placeholder
	e.secret = secret
	e.custom_minimum_size = Vector2(0, 54)
	e.add_theme_font_size_override("font_size", 20)
	e.add_theme_color_override("font_color", TEXT)
	e.add_theme_color_override("font_placeholder_color", Color("#6d7893"))
	e.add_theme_stylebox_override("normal", stylebox(Color(1, 1, 1, 0.05), 16, STROKE, 1, 14))
	e.add_theme_stylebox_override("focus", stylebox(Color(1, 1, 1, 0.07), 16, ACCENT, 1, 14))
	e.add_theme_stylebox_override("read_only", stylebox(Color(1, 1, 1, 0.03), 16, STROKE, 1, 14))
	return e


static func divider() -> ColorRect:
	var c := ColorRect.new()
	c.color = Color(1, 1, 1, 0.08)
	c.custom_minimum_size = Vector2(0, 1)
	return c


static func pill(text: String, color: Color = ACCENT) -> PanelContainer:
	var p := PanelContainer.new()
	p.add_theme_stylebox_override("panel", stylebox(Color(color.r, color.g, color.b, 0.16), 999, Color(color.r, color.g, color.b, 0.45), 1, 8))
	var l := label(text, 15, color, true)
	l.autowrap_mode = TextServer.AUTOWRAP_OFF
	p.add_child(l)
	p.size_flags_horizontal = Control.SIZE_SHRINK_BEGIN
	return p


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
