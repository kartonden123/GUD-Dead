extends CharacterBody3D
## Battle-royale bot: wanders inside the zone, engages the player on sight
## with inaccurate bursts, dies and reports to the match controller.

var main: Node3D
var bot_id := 0
var hp := 100.0
var target_pos := Vector3.ZERO
var repath := 0.0
var fire_cd := 1.0
var burst := 0
var scan := 0.0
var player: CharacterBody3D
var visual: MeshInstance3D
var _target_visible := false
var _dead := false


func setup(m: Node3D, id: int, p: CharacterBody3D) -> void:
	main = m
	bot_id = id
	player = p
	collision_layer = 4
	collision_mask = 1 | 2

	var shape := CollisionShape3D.new()
	var capsule := CapsuleShape3D.new()
	capsule.radius = 0.38
	capsule.height = 1.9
	shape.shape = capsule
	shape.position.y = 0.95
	add_child(shape)

	visual = MeshInstance3D.new()
	var mesh := CapsuleMesh.new()
	mesh.radius = 0.35
	mesh.height = 1.8
	visual.mesh = mesh
	var mat := StandardMaterial3D.new()
	mat.albedo_color = Color(0.45 + randf() * 0.3, 0.45, 0.35 + randf() * 0.2)
	visual.material_override = mat
	visual.position.y = 0.95
	add_child(visual)

	target_pos = main.random_point()


func _physics_process(delta: float) -> void:
	if main.match_over or _dead:
		return
	var z: Node3D = main.zone
	# zone damage
	if z and z.dist_out(global_position) > 0.0:
		hp -= z.dps() * delta
		if hp <= 0.0:
			die("The zone")
			return

	scan -= delta
	if scan <= 0.0:
		scan = 0.6
		_target_visible = false
		if player and not player.dead and global_position.distance_to(player.global_position) < 55.0:
			if _los_ok():
				_engage()
		elif global_position.distance_to(target_pos) < 2.0 or repath <= 0.0:
			repath = randf_range(3.0, 7.0)
			var ang := randf() * TAU
			var r: float = sqrt(randf()) * maxf(10.0, z.radius - 12.0) if z else 60.0
			target_pos = (z.center if z else Vector3.ZERO) + Vector3(cos(ang) * r, 0, sin(ang) * r)
	repath -= delta

	var dest := player.global_position if _target_visible else target_pos
	var to := dest - global_position
	to.y = 0.0
	if to.length() > (16.0 if _target_visible else 1.5):
		velocity = to.normalized() * 3.6
		move_and_slide()
		velocity.y = -4.0
		move_and_slide()

	fire_cd -= delta
	if _target_visible and fire_cd <= 0.0:
		_shoot()


func _los_ok() -> bool:
	var from := global_position + Vector3(0, 1.5, 0)
	var to := player.global_position + Vector3(0, 1.2, 0)
	var q := PhysicsRayQueryParameters3D.create(from, to)
	q.exclude = [get_rid()]
	q.collision_mask = 1
	var hit := get_world_3d().direct_space_state.intersect_ray(q)
	return hit.is_empty()


func _engage() -> void:
	_target_visible = true
	if global_position.distance_to(player.global_position) > 30.0:
		target_pos = player.global_position


func _shoot() -> void:
	if burst <= 0:
		burst = 3
	burst -= 1
	fire_cd = 0.15 if burst > 0 else randf_range(1.0, 2.2)

	var from := global_position + Vector3(0, 1.45, 0)
	var aim := player.global_position + Vector3(0, 1.1, 0)
	var dir := (aim - from).normalized()
	dir = (dir + Vector3(randf_range(-0.06, 0.06), randf_range(-0.04, 0.04), randf_range(-0.06, 0.06))).normalized()

	var q := PhysicsRayQueryParameters3D.create(from, from + dir * 90.0)
	q.exclude = [get_rid()]
	q.collision_mask = 1 | 2
	var hit := get_world_3d().direct_space_state.intersect_ray(q)
	if hit:
		main.spawn_tracer(from, hit["position"])
		var col = hit["collider"]
		if col == player:
			player.take_damage(randf_range(8.0, 14.0))
	else:
		main.spawn_tracer(from, from + dir * 90.0)


func take_damage(amount: float, by_player: bool) -> void:
	if _dead:
		return
	hp -= amount
	if hp <= 0.0:
		die("You" if by_player else "A bot")


func die(killer: String) -> void:
	if _dead or not main:
		return
	_dead = true
	main.bot_died(bot_id, killer + " knocked out Bot_%d" % bot_id)
	queue_free()
