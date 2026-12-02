extends RigidBody3D
## Grenade: ballistic arc, 3 s fuse, radial damage to bots and the player.

const DAMAGE := 110.0
const RADIUS := 7.0

var t := 0.0
var exploded := false


func _ready() -> void:
	collision_layer = 8
	collision_mask = 1 | 4
	var col := CollisionShape3D.new()
	var shape := SphereShape3D.new()
	shape.radius = 0.08
	col.shape = shape
	add_child(col)
	var mesh := MeshInstance3D.new()
	var sm := SphereMesh.new()
	sm.radius = 0.08
	sm.height = 0.16
	mesh.mesh = sm
	var mat := StandardMaterial3D.new()
	mat.albedo_color = Color(0.25, 0.35, 0.2)
	mesh.material_override = mat
	add_child(mesh)
	mass = 0.4


func _physics_process(delta: float) -> void:
	t += delta
	if t >= 3.0 and not exploded:
		_explode()


func _explode() -> void:
	exploded = true
	var root := get_parent()
	var flash := MeshInstance3D.new()
	var sm := SphereMesh.new()
	sm.radius = RADIUS * 0.4
	sm.height = RADIUS * 0.8
	flash.mesh = sm
	var mat := StandardMaterial3D.new()
	mat.albedo_color = Color(1.0, 0.6, 0.2, 0.7)
	mat.transparency = BaseMaterial3D.TRANSPARENCY_ALPHA
	mat.shading_mode = BaseMaterial3D.SHADING_MODE_UNSHADED
	flash.material_override = mat
	root.add_child(flash)
	flash.global_position = global_position
	get_tree().create_timer(0.25).timeout.connect(flash.queue_free)

	for bot in get_tree().get_nodes_in_group("bots"):
		var d: float = bot.global_position.distance_to(global_position)
		if d < RADIUS:
			bot.take_damage(DAMAGE * (1.0 - d / RADIUS), true)
	var player = root.player
	if player and not player.dead:
		var pd: float = player.global_position.distance_to(global_position)
		if pd < RADIUS:
			player.take_damage(DAMAGE * 0.6 * (1.0 - pd / RADIUS))
	queue_free()
