extends CharacterBody3D
## Local player: FPS motor, two weapons (hitscan), grenades, health + armor.
## Desktop: WASD + mouse + LMB/R/G/Space/C. Mobile: read from Ctrl singleton.

const WALK := 4.5
const SPRINT := 7.5
const CROUCH_SPEED := 2.2
const JUMP := 6.5
const GRAVITY := 20.0

var weapons := {
	"rifle": {"name": "AR-77", "dmg": 24.0, "rpm": 600.0, "auto": true, "mag": 30, "mag_size": 30, "res": 150, "spread": 1.4, "reload": 2.0},
	"pistol": {"name": "P-11", "dmg": 20.0, "rpm": 320.0, "auto": false, "mag": 12, "mag_size": 12, "res": 72, "spread": 2.2, "reload": 1.5},
}
var slot := "rifle"
var health := 100.0
var armor := 0.0
var dead := false
var crouched := false

var cam: Camera3D
var main: Node3D
var pitch := 0.0
var yaw := 0.0
var vel_y := 0.0
var next_shot := 0.0
var reloading := 0.0
var nades := 2
var bob_t := 0.0
var vm: MeshInstance3D
var _fired_last := false
var _c_last := false
var _r_last := false
var _g_last := false


func setup(m: Node3D) -> void:
	main = m
	collision_layer = 2
	collision_mask = 1

	var shape := CollisionShape3D.new()
	var capsule := CapsuleShape3D.new()
	capsule.radius = 0.35
	capsule.height = 1.8
	shape.shape = capsule
	shape.position.y = 0.9
	add_child(shape)

	cam = Camera3D.new()
	cam.position = Vector3(0, 1.62, 0)
	cam.fov = 72.0
	cam.far = 500.0
	add_child(cam)
	cam.current = true

	vm = MeshInstance3D.new()
	var bm := BoxMesh.new()
	bm.size = Vector3(0.06, 0.08, 0.45)
	vm.mesh = bm
	var mat := StandardMaterial3D.new()
	mat.albedo_color = Color(0.2, 0.21, 0.24)
	vm.material_override = mat
	vm.position = Vector3(0.16, -0.15, -0.45)
	cam.add_child(vm)

	if DisplayServer.get_name() != "Android":
		Input.set_mouse_mode(Input.MOUSE_MODE_CAPTURED)


func _unhandled_input(event: InputEvent) -> void:
	if event is InputEventMouseMotion and Input.mouse_mode == Input.MOUSE_MODE_CAPTURED:
		yaw -= event.relative.x * 0.0022
		pitch = clampf(pitch - event.relative.y * 0.0022, -1.5, 1.5)


func _physics_process(delta: float) -> void:
	if dead:
		return
	var dt := get_physics_process_delta_time()

	# look (mobile drag comes from Ctrl)
	yaw -= Ctrl.look_delta.x * 0.0025
	pitch = clampf(pitch - Ctrl.look_delta.y * 0.0025, -1.5, 1.5)
	rotation.y = yaw
	cam.rotation.x = pitch

	var in_move := Ctrl.move if Ctrl.move.length() > 0.05 else _keyboard_move()
	var sprinting: bool = Ctrl.sprint or Input.is_key_pressed(KEY_SHIFT)
	var speed := CROUCH_SPEED if crouched else (SPRINT if (sprinting and in_move.y > 0.3) else WALK)
	var dir := (transform.basis * Vector3(in_move.x, 0, in_move.y)).normalized() * speed * clampf(in_move.length(), 0.0, 1.0)

	if is_on_floor():
		vel_y = -1.0
		if Ctrl.consume("jump") or Input.is_key_pressed(KEY_SPACE):
			vel_y = JUMP
	else:
		vel_y -= GRAVITY * dt
	velocity = Vector3(dir.x, vel_y, dir.z)
	move_and_slide()

	# head bob
	bob_t += dt * (11.0 if sprinting else 7.5) * clampf(in_move.length(), 0.0, 1.0)
	cam.position.y = (1.05 if crouched else 1.62) + sin(bob_t) * 0.02

	_handle_weapons(dt)
	_handle_grenade()
	Ctrl.look_delta = Vector2.ZERO


func _keyboard_move() -> Vector2:
	var v := Vector2.ZERO
	if Input.is_key_pressed(KEY_W): v.y += 1
	if Input.is_key_pressed(KEY_S): v.y -= 1
	if Input.is_key_pressed(KEY_D): v.x += 1
	if Input.is_key_pressed(KEY_A): v.x -= 1
	return v


func _handle_weapons(dt: float) -> void:
	var c_now := Input.is_key_pressed(KEY_C)
	if Ctrl.consume("crouch") or (c_now and not _c_last):
		crouched = not crouched
	_c_last = c_now
	var w: Dictionary = weapons[slot]

	var r_now := Input.is_key_pressed(KEY_R)
	if (Ctrl.consume("reload") or (r_now and not _r_last)) and w["mag"] < w["mag_size"] and w["res"] > 0:
		reloading = w["reload"]
	_r_last = r_now
	if reloading > 0.0:
		reloading -= dt
		if reloading <= 0.0:
			var need: int = w["mag_size"] - w["mag"]
			var take: int = mini(need, w["res"])
			w["mag"] += take
			w["res"] -= take
			if hud():
				hud().refresh_ammo()

	var trigger := Ctrl.fire or Input.is_mouse_button_pressed(MOUSE_BUTTON_LEFT)
	var semi_ok: bool = trigger and (w["auto"] or not _fired_last)
	_fired_last = trigger
	if semi_ok and reloading <= 0.0 and Time.get_ticks_msec() >= next_shot:
		if w["mag"] <= 0:
			next_shot = Time.get_ticks_msec() + 250
			if w["res"] > 0:
				reloading = w["reload"]
		else:
			_shoot(w)

	# ADS zoom
	var target_fov := 55.0 if (Ctrl.ads or Input.is_mouse_button_pressed(MOUSE_BUTTON_RIGHT)) else 72.0
	cam.fov = lerpf(cam.fov, target_fov, dt * 8.0)
	vm.position.z = lerpf(vm.position.z, -0.35 if target_fov < 60.0 else -0.45, dt * 8.0)

	# weapon swap
	if Input.is_key_pressed(KEY_1):
		_swap("rifle")
	if Input.is_key_pressed(KEY_2):
		_swap("pistol")


func _swap(s: String) -> void:
	if slot == s:
		return
	slot = s
	reloading = 0.0
	if hud():
		hud().refresh_ammo()


func _shoot(w: Dictionary) -> void:
	w["mag"] -= 1
	next_shot = Time.get_ticks_msec() + int(60000.0 / w["rpm"])
	pitch += w["spread"] * 0.002
	if hud():
		hud().refresh_ammo()

	var spread: float = deg_to_rad(w["spread"]) * (0.3 if cam.fov < 60.0 else 1.0)
	var origin := cam.global_position
	var dir := -cam.global_transform.basis.z
	dir = (dir + Vector3(randf_range(-spread, spread), randf_range(-spread, spread), 0)).normalized()
	var from := origin + dir * 0.5
	var to := origin + dir * 130.0

	var q := PhysicsRayQueryParameters3D.create(from, to)
	q.exclude = [get_rid()]
	var hit := get_world_3d().direct_space_state.intersect_ray(q)
	if hit:
		to = hit["position"]
		var bot = hit["collider"]
		if bot != null and bot.has_method("take_damage"):
			var head: bool = hit["position"].y > bot.global_position.y + 1.55
			bot.take_damage(w["dmg"] * (1.7 if head else 1.0), true)
	main.spawn_tracer(origin + dir * 0.6 + Vector3(0, -0.1, 0), to)


func _handle_grenade() -> void:
	var g_now := Input.is_key_pressed(KEY_G)
	var pressed := Ctrl.consume("nade") or (g_now and not _g_last)
	_g_last = g_now
	if not pressed or nades <= 0:
		return
	nades -= 1
	if hud():
		hud().refresh_ammo()
	var g := RigidBody3D.new()
	g.set_script(preload("res://scripts/grenade.gd"))
	get_parent().add_child(g)
	g.global_position = cam.global_position - cam.global_transform.basis.z * 0.6
	g.linear_velocity = (-cam.global_transform.basis.z * 16.0) + Vector3(0, 5.0, 0)


func take_damage(amount: float, attacker_is_bot: bool = true) -> void:
	if dead:
		return
	if armor > 0.0:
		var soaked: float = minf(armor, amount * 0.6)
		armor -= soaked
		amount -= soaked
	health -= amount
	if hud():
		hud().flash_damage()
		hud().refresh_vitals()
	if health <= 0.0:
		dead = true
		Ctrl.enabled = false
		main.player_died()


func heal(v: float) -> void:
	health = minf(100.0, health + v)
	if hud():
		hud().refresh_vitals()


func add_armor(v: float) -> void:
	armor = minf(100.0, armor + v)
	if hud():
		hud().refresh_vitals()


func add_ammo() -> void:
	for k in weapons:
		weapons[k]["res"] += 60
	if hud():
		hud().refresh_ammo()


func hud() -> CanvasLayer:
	return main.hud if main else null
