extends Area3D
## Loot pickup: ammo, medkit or armor plate. Walk over it to collect.

var main: Node3D
var kind := "ammo"
var mesh: MeshInstance3D
var t := randf() * TAU


func setup(m: Node3D) -> void:
	main = m
	monitoring = true
	collision_layer = 0
	collision_mask = 2   # player layer

	var col := CollisionShape3D.new()
	var shape := SphereShape3D.new()
	shape.radius = 1.4
	col.shape = shape
	add_child(col)

	kind = ["ammo", "medkit", "armor"][randi() % 3]
	mesh = MeshInstance3D.new()
	var bm := BoxMesh.new()
	bm.size = Vector3(0.4, 0.4, 0.4)
	mesh.mesh = bm
	var mat := StandardMaterial3D.new()
	match kind:
		"ammo":
			mat.albedo_color = Color(0.75, 0.6, 0.2)
		"medkit":
			mat.albedo_color = Color(0.9, 0.25, 0.25)
		"armor":
			mat.albedo_color = Color(0.3, 0.55, 0.95)
	mesh.material_override = mat
	mesh.position.y = 0.6
	add_child(mesh)

	body_entered.connect(_on_body)


func _process(delta: float) -> void:
	t += delta * 2.0
	if mesh:
		mesh.rotation.y = t


func _on_body(body: Node3D) -> void:
	if body.name != "Player":
		return
	match kind:
		"ammo":
			body.add_ammo()
		"medkit":
			body.heal(60.0)
		"armor":
			body.add_armor(50.0)
	queue_free()
