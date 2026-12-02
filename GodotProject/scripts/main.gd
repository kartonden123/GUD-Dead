extends Node3D
## GUD Dead (Godot edition) - match orchestrator.
## Builds the island, spawns the player, bots, loot and the zone; tracks the
## alive counter, kill feed and win/lose; restarts the scene.

const MAP := 300.0
const BOT_COUNT := 15
const LOOT_COUNT := 40

var player: CharacterBody3D
var player_script: GDScript
var alive: int = BOT_COUNT + 1
var match_over := false
var hud: CanvasLayer
var zone: Node3D
var rng := RandomNumberGenerator.new()

var bot_script := preload("res://scripts/bot.gd")
var pickup_script := preload("res://scripts/pickup.gd")


func _ready() -> void:
	rng.seed = 20241202
	_build_environment()
	_build_terrain()
	_scatter_props()

	player_script = preload("res://scripts/player.gd")
	player = CharacterBody3D.new()
	player.name = "Player"
	player.set_script(player_script)
	add_child(player)
	player.setup(self)
	var p := rng.randf_range(-MAP * 0.35, MAP * 0.35)
	player.global_position = Vector3(p, 2.0, p)

	zone = preload("res://scripts/zone.gd").new()
	add_child(zone)

	for i in BOT_COUNT:
		var bot := CharacterBody3D.new()
		bot.set_script(bot_script)
		add_child(bot)
		bot.add_to_group("bots")
		bot.global_position = Vector3(rng.randf_range(-120, 120), 2.0, rng.randf_range(-120, 120))
		bot.setup(self, i, player)

	for i in LOOT_COUNT:
		var loot := Area3D.new()
		loot.set_script(pickup_script)
		add_child(loot)
		loot.global_position = Vector3(rng.randf_range(-130, 130), 1.0, rng.randf_range(-130, 130))
		loot.setup(self)

	hud = preload("res://scripts/hud.gd").new()
	add_child(hud)
	hud.setup(self, player)


func random_point() -> Vector3:
	return Vector3(rng.randf_range(-130, 130), 0.0, rng.randf_range(-130, 130))


func bot_died(id: int, killer: String) -> void:
	if match_over:
		return
	alive = maxi(1, alive - 1)
	if hud:
		hud.push_feed(killer)
		hud.set_alive(alive)
	if alive <= 1 and is_instance_valid(player) and not player.dead:
		match_over = true
		hud.show_result(true)


func player_died() -> void:
	if match_over:
		return
	match_over = true
	alive = maxi(1, alive - 1)
	hud.show_result(false)


# ------------------------------------------------------------------ world
func _build_environment() -> void:
	var sun := DirectionalLight3D.new()
	sun.rotation_degrees = Vector3(-52, -35, 0)
	sun.light_energy = 1.15
	sun.light_color = Color(1.0, 0.96, 0.88)
	sun.shadow_enabled = true
	add_child(sun)

	var we := WorldEnvironment.new()
	var env := Environment.new()
	env.background_mode = Environment.BG_COLOR
	env.background_color = Color(0.52, 0.66, 0.82)
	env.ambient_light_source = Environment.AMBIENT_SOURCE_SKY
	env.ambient_light_energy = 1.0
	env.fog_enabled = true
	env.fog_light_color = Color(0.6, 0.7, 0.8)
	env.fog_density = 0.004
	we.environment = env
	add_child(we)


func _build_terrain() -> void:
	var ground := StaticBody3D.new()
	var mesh := MeshInstance3D.new()
	var box := BoxMesh.new()
	box.size = Vector3(MAP, 1.0, MAP)
	mesh.mesh = box
	var mat := StandardMaterial3D.new()
	mat.albedo_color = Color(0.36, 0.5, 0.28)
	mesh.material_override = mat
	ground.add_child(mesh)
	var col := CollisionShape3D.new()
	var shape := BoxShape3D.new()
	shape.size = Vector3(MAP, 1.0, MAP)
	col.shape = shape
	col.position = Vector3(0, -0.5, 0)
	ground.add_child(col)
	add_child(ground)


func _mat(c: Color) -> StandardMaterial3D:
	var m := StandardMaterial3D.new()
	m.albedo_color = c
	return m


func _scatter_props() -> void:
	for i in 70:
		var s := rng.randf_range(1.0, 4.0)
		_static_box(Vector3(rng.randf_range(-140, 140), s / 2.0, rng.randf_range(-140, 140)),
			Vector3(s, s, s), _mat(Color(0.62, 0.6, 0.56)))
	for i in 60:
		var pos := Vector3(rng.randf_range(-145, 145), 0.0, rng.randf_range(-145, 145))
		var h := rng.randf_range(4.0, 7.0)
		var trunk := StaticBody3D.new()
		trunk.position = pos
		var tm := MeshInstance3D.new()
		var cm := CylinderMesh.new()
		cm.top_radius = 0.25
		cm.bottom_radius = 0.35
		cm.height = h
		tm.mesh = cm
		tm.material_override = _mat(Color(0.35, 0.24, 0.14))
		tm.position.y = h / 2.0
		trunk.add_child(tm)
		var crown := MeshInstance3D.new()
		var sph := SphereMesh.new()
		sph.radius = rng.randf_range(1.4, 2.2)
		sph.height = sph.radius * 2.0
		crown.mesh = sph
		crown.material_override = _mat(Color(0.16, 0.4 + rng.randf() * 0.15, 0.16))
		crown.position.y = h + sph.radius * 0.4
		trunk.add_child(crown)
		var col := CollisionShape3D.new()
		var shape := CylinderShape3D.new()
		shape.radius = 0.4
		shape.height = h
		col.shape = shape
		col.position.y = h / 2.0
		trunk.add_child(col)
		add_child(trunk)


func _static_box(pos: Vector3, size: Vector3, m: Material) -> void:
	var body := StaticBody3D.new()
	body.position = pos
	var mesh := MeshInstance3D.new()
	var bm := BoxMesh.new()
	bm.size = size
	mesh.mesh = bm
	mesh.material_override = m
	body.add_child(mesh)
	var col := CollisionShape3D.new()
	var shape := BoxShape3D.new()
	shape.size = size
	col.shape = shape
	body.add_child(col)
	add_child(body)


func spawn_tracer(from: Vector3, to: Vector3) -> void:
	var dir := to - from
	if dir.length() < 0.2:
		return
	var mi := MeshInstance3D.new()
	var cm := CylinderMesh.new()
	cm.top_radius = 0.02
	cm.bottom_radius = 0.02
	cm.height = dir.length()
	cm.radial_segments = 4
	mi.mesh = cm
	var mat := StandardMaterial3D.new()
	mat.albedo_color = Color(1.0, 0.9, 0.5)
	mat.shading_mode = BaseMaterial3D.SHADING_MODE_UNSHADED
	mi.material_override = mat
	add_child(mi)
	mi.global_position = (from + to) * 0.5
	var up := Vector3.UP if absf(dir.normalized().y) < 0.99 else Vector3(0, 0, 1)
	mi.look_at(to, up)
	mi.rotate_object_local(Vector3(1, 0, 0), PI / 2.0)
	get_tree().create_timer(0.06).timeout.connect(mi.queue_free)
