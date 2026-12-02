extends CanvasLayer
## HUD + touch input: dynamic joystick (left half), look area (right half),
## action buttons, health/armor bars, ammo, alive counter, zone timer, kill
## feed, damage flash and the result screen with restart.

var main: Node3D
var player: CharacterBody3D
var zone: Node3D

var move := Vector2.ZERO
var joy_id := -1
var look_id := -1
var look_last := Vector2.ZERO
var joy_center := Vector2.ZERO
const JOY_R := 130.0

var joy_base: Panel
var joy_knob: Panel
var hp_fill: ColorRect
var armor_fill: ColorRect
var ammo_label: Label
var alive_label: Label
var timer_label: Label
var feed_label: Label
var crosshair: ColorRect
var flash: ColorRect
var result_panel: Control
var fire_btn: Button
var ads_btn: Button
var buttons: Array[Button] = []


func setup(m: Node3D, p: CharacterBody3D) -> void:
	main = m
	player = p
	zone = m.zone
	_build()
	refresh_ammo()
	refresh_vitals()
	set_alive(main.alive)


func _vp() -> Vector2:
	return get_viewport().get_visible_rect().size


func _panel(parent: Control, color: Color, r: Rect2, radius := 0) -> Panel:
	var p := Panel.new()
	var sb := StyleBoxFlat.new()
	sb.bg_color = color
	sb.set_corner_radius_all(radius)
	p.add_theme_stylebox_override("panel", sb)
	p.position = r.position
	p.size = r.size
	p.mouse_filter = Control.MOUSE_FILTER_IGNORE
	parent.add_child(p)
	return p


func _label(parent: Control, text: String, size: int, pos: Vector2, align := HORIZONTAL_ALIGNMENT_LEFT) -> Label:
	var l := Label.new()
	l.text = text
	l.add_theme_font_size_override("font_size", size)
	l.position = pos
	l.horizontal_alignment = align
	l.mouse_filter = Control.MOUSE_FILTER_IGNORE
	parent.add_child(l)
	return l


func _build() -> void:
	layer = 10
	var root := Control.new()
	root.set_anchors_preset(Control.PRESET_FULL_RECT)
	root.mouse_filter = Control.MOUSE_FILTER_IGNORE
	add_child(root)

	flash = ColorRect.new()
	flash.color = Color(0.8, 0.1, 0.1, 0.0)
	flash.set_anchors_preset(Control.PRESET_FULL_RECT)
	flash.mouse_filter = Control.MOUSE_FILTER_IGNORE
	root.add_child(flash)

	_panel(root, Color(0, 0, 0, 0.35), Rect2(Vector2(16, _vp().y - 78), Vector2(240, 22)))
	hp_fill = ColorRect.new()
	hp_fill.color = Color(0.35, 0.9, 0.4)
	hp_fill.position = Vector2(19, _vp().y - 75)
	hp_fill.size = Vector2(234, 16)
	hp_fill.mouse_filter = Control.MOUSE_FILTER_IGNORE
	root.add_child(hp_fill)

	_panel(root, Color(0, 0, 0, 0.35), Rect2(Vector2(16, _vp().y - 106), Vector2(240, 22)))
	armor_fill = ColorRect.new()
	armor_fill.color = Color(0.35, 0.65, 0.95)
	armor_fill.position = Vector2(19, _vp().y - 103)
	armor_fill.size = Vector2(234, 16)
	armor_fill.mouse_filter = Control.MOUSE_FILTER_IGNORE
	root.add_child(armor_fill)

	ammo_label = _label(root, "AR-77  30 / 150", 26, Vector2(_vp().x - 340, _vp().y - 100), HORIZONTAL_ALIGNMENT_RIGHT)
	ammo_label.size = Vector2(320, 40)

	alive_label = _label(root, "ALIVE 16", 26, Vector2(20, 12))
	timer_label = _label(root, "ZONE 0:18", 26, Vector2(_vp().x / 2 - 90, 12))
	feed_label = _label(root, "", 22, Vector2(_vp().x - 480, 60), HORIZONTAL_ALIGNMENT_RIGHT)
	feed_label.size = Vector2(460, 40)

	crosshair = ColorRect.new()
	crosshair.color = Color(1, 1, 1, 0.7)
	crosshair.size = Vector2(6, 6)
	crosshair.mouse_filter = Control.MOUSE_FILTER_IGNORE
	root.add_child(crosshair)

	# joystick visuals (hidden until touched)
	joy_base = _panel(root, Color(1, 1, 1, 0.10), Rect2(Vector2.ZERO, Vector2(220, 220)), 110)
	joy_knob = _panel(root, Color(1, 1, 1, 0.4), Rect2(Vector2.ZERO, Vector2(90, 90)), 45)
	joy_base.visible = false

	# action buttons (regular Buttons: touch works via mouse emulation)
	var bs := 150
	fire_btn = _button(root, "FIRE", Rect2(Vector2(_vp().x - bs - 30, _vp().y - bs - 60), Vector2(bs, bs)), Color(0.85, 0.25, 0.2, 0.5))
	ads_btn = _button(root, "ADS", Rect2(Vector2(_vp().x - bs - 200, _vp().y - bs + 20), Vector2(100, 100)), Color(0.25, 0.5, 0.9, 0.5))
	fire_btn.button_down.connect(func(): Ctrl.fire = true)
	fire_btn.button_up.connect(func(): Ctrl.fire = false)
	ads_btn.button_down.connect(func(): Ctrl.ads = true)
	ads_btn.button_up.connect(func(): Ctrl.ads = false)
	_button(root, "JUMP", Rect2(Vector2(_vp().x - 110, _vp().y - bs - 110), Vector2(100, 100)), Color(0.3, 0.7, 0.4, 0.5)).pressed.connect(func(): Ctrl.jump = true)
	_button(root, "CRCH", Rect2(Vector2(_vp().x - 230, _vp().y - 70), Vector2(100, 100)), Color(0.5, 0.5, 0.55, 0.5)).pressed.connect(func(): Ctrl.crouch = true)
	_button(root, "RLD", Rect2(Vector2(_vp().x - 330, _vp().y - 90), Vector2(100, 100)), Color(0.8, 0.65, 0.2, 0.5)).pressed.connect(func(): Ctrl.reload = true)
	_button(root, "NADE", Rect2(Vector2(_vp().x - 330, _vp().y - 200), Vector2(100, 100)), Color(0.5, 0.75, 0.3, 0.5)).pressed.connect(func(): Ctrl.nade = true)
	_button(root, "SWAP", Rect2(Vector2(_vp().x - 460, _vp().y - 90), Vector2(110, 100)), Color(0.6, 0.4, 0.8, 0.5)).pressed.connect(func(): player._swap("pistol" if player.slot == "rifle" else "rifle"))

	# result screen (hidden)
	result_panel = Control.new()
	result_panel.set_anchors_preset(Control.PRESET_FULL_RECT)
	result_panel.visible = false
	add_child(result_panel)
	var dim := ColorRect.new()
	dim.color = Color(0, 0, 0, 0.7)
	dim.set_anchors_preset(Control.PRESET_FULL_RECT)
	result_panel.add_child(dim)
	var txt := Label.new()
	txt.name = "ResultText"
	txt.add_theme_font_size_override("font_size", 44)
	txt.set_anchors_preset(Control.PRESET_FULL_RECT)
	txt.horizontal_alignment = HORIZONTAL_ALIGNMENT_CENTER
	txt.vertical_alignment = VERTICAL_ALIGNMENT_CENTER
	result_panel.add_child(txt)
	var again := Button.new()
	again.text = "PLAY AGAIN"
	again.add_theme_font_size_override("font_size", 30)
	again.position = Vector2(_vp().x / 2 - 120, _vp().y / 2 + 60)
	again.size = Vector2(240, 70)
	again.pressed.connect(func(): get_tree().reload_current_scene())
	result_panel.add_child(again)


func _button(parent: Control, text: String, r: Rect2, color: Color) -> Button:
	var b := Button.new()
	buttons.append(b)
	b.text = text
	b.add_theme_font_size_override("font_size", 24)
	b.position = r.position
	b.size = r.size
	b.add_theme_color_override("font_color", Color(1, 1, 1, 0.9))
	var sb := StyleBoxFlat.new()
	sb.bg_color = color
	sb.set_corner_radius_all(14)
	b.add_theme_stylebox_override("normal", sb)
	b.add_theme_stylebox_override("pressed", sb)
	b.add_theme_stylebox_override("hover", sb)
	b.add_theme_stylebox_override("focus", sb)
	parent.add_child(b)
	return b


# ------------------------------------------------------------------ touch
func _input(event: InputEvent) -> void:
	if not Ctrl.enabled:
		return
	if event is InputEventScreenTouch:
		var t := event as InputEventScreenTouch
		if t.pressed:
			_touch_begin(t.index, t.position)
		else:
			_touch_end(t.index)
	elif event is InputEventScreenDrag:
		var d := event as InputEventScreenDrag
		if d.index == joy_id:
			_joy_move(d.position)
		elif d.index == look_id:
			Ctrl.look_delta += d.position - look_last
			look_last = d.position
	elif event is InputEventMouseButton and event.button_index == MOUSE_BUTTON_LEFT and DisplayServer.get_name() != "Android":
		# desktop fallback for the joystick half
		if event.pressed and event.position.x < _vp().x * 0.4 and joy_id == -1:
			_touch_begin(99, event.position)
		elif not event.pressed and joy_id == 99:
			_touch_end(99)


func _touch_begin(id: int, pos: Vector2) -> void:
	if _over_button(pos):
		return
	if pos.x < _vp().x * 0.42 and joy_id == -1:
		joy_id = id
		joy_center = pos
		joy_base.visible = true
		joy_base.position = pos - joy_base.size / 2.0
		joy_knob.position = joy_center - joy_knob.size / 2.0
	elif pos.x >= _vp().x * 0.42 and look_id == -1:
		look_id = id
		look_last = pos


func _touch_end(id: int) -> void:
	if id == joy_id:
		joy_id = -1
		move = Vector2.ZERO
		Ctrl.move = Vector2.ZERO
		Ctrl.sprint = false
		joy_base.visible = false
	if id == look_id:
		look_id = -1


func _joy_move(pos: Vector2) -> void:
	var d := pos - joy_center
	if d.length() > JOY_R:
		joy_center += d.normalized() * (d.length() - JOY_R)
		d = d.normalized() * JOY_R
	move = d / JOY_R
	Ctrl.move = move
	Ctrl.sprint = move.y > 0.9 and absf(move.x) < 0.4
	joy_base.position = joy_center - joy_base.size / 2.0
	joy_knob.position = joy_center + d - joy_knob.size / 2.0


func _over_button(pos: Vector2) -> bool:
	for b in buttons:
		if b.visible and b.get_global_rect().has_point(pos):
			return true
	return false


# ------------------------------------------------------------------ update
func _process(_delta: float) -> void:
	crosshair.position = _vp() / 2.0 - Vector2(3, 3)
	var target := 18.0 if (player and player.cam and player.cam.fov < 60.0) else 30.0
	var s := lerpf(crosshair.size.x, target, 0.2)
	crosshair.size = Vector2(s, s)
	if flash.color.a > 0.0:
		flash.color.a = maxf(0.0, flash.color.a - _delta * 1.5)
	if zone:
		var t := int(maxf(0.0, zone.wait if zone.collapsing <= 0.0 else zone.collapsing))
		timer_label.text = ("ZONE SHRINKS IN " if zone.collapsing <= 0.0 else "ZONE SHRINKING ") + "%d:%02d" % [t / 60, t % 60]


func refresh_ammo() -> void:
	if not player:
		return
	var w: Dictionary = player.weapons[player.slot]
	ammo_label.text = "%s  %d / %d   NADE x%d" % [w["name"], w["mag"], w["res"], player.nades]


func refresh_vitals() -> void:
	if not player:
		return
	hp_fill.size.x = 234.0 * clampf(player.health / 100.0, 0.0, 1.0)
	armor_fill.size.x = 234.0 * clampf(player.armor / 100.0, 0.0, 1.0)


func set_alive(n: int) -> void:
	alive_label.text = "ALIVE %d" % n


func flash_damage() -> void:
	flash.color.a = 0.4


func push_feed(msg: String) -> void:
	feed_label.text = msg


func show_result(win: bool) -> void:
	Ctrl.enabled = false
	result_panel.visible = true
	var txt: Label = result_panel.get_node("ResultText")
	txt.text = "VICTORY!\n#1 of %d" % (main.BOT_COUNT + 1) if win else "DEFEAT\nYou were eliminated"
	if win:
		txt.add_theme_color_override("font_color", Color(1.0, 0.9, 0.4))
