extends Control
## 圆形头像：按 avatar_1..avatar_8 取色，画昵称首字 + 可选头像框。

const UI := preload("res://scripts/ui.gd")

var avatar_id: String = "avatar_1"
var nickname: String = "玩家"
var has_frame: bool = false
var px: float = 72.0

func _init() -> void:
	mouse_filter = Control.MOUSE_FILTER_IGNORE
	resized.connect(queue_redraw)


func setup(p_avatar: String, p_nickname: String, p_size: float = 72.0, p_frame: bool = false) -> Control:
	avatar_id = p_avatar if p_avatar != "" else "avatar_1"
	nickname = p_nickname if p_nickname != "" else "玩家"
	px = p_size
	has_frame = p_frame
	custom_minimum_size = Vector2(px, px)
	queue_redraw()
	return self


func _draw() -> void:
	var r := minf(size.x, size.y) * 0.5
	var c := Vector2(size.x * 0.5, size.y * 0.5)
	var col: Color = UI.avatar_color(avatar_id)
	# 外圈
	draw_circle(c, r, Color(col.r, col.g, col.b, 0.22))
	# 主体
	draw_circle(c, r * 0.84, col)
	# 高光
	draw_circle(c + Vector2(-r * 0.24, -r * 0.28), r * 0.18, Color(1, 1, 1, 0.28))
	# 首字
	var font := get_theme_default_font()
	var ch := nickname.substr(0, 1)
	var fs := int(r * 0.72)
	var text_size := font.get_string_size(ch, HORIZONTAL_ALIGNMENT_LEFT, -1, fs)
	var baseline_y: float = c.y + (font.get_ascent(fs) - font.get_descent(fs)) * 0.5
	var pos := Vector2(c.x - text_size.x * 0.5, baseline_y)
	draw_string(font, pos, ch, HORIZONTAL_ALIGNMENT_LEFT, -1, fs, UI.ON_ACCENT)
	if has_frame:
		draw_arc(c, r * 0.94, 0.0, TAU, 48, UI.GOLD, maxf(2.0, r * 0.09), true)
