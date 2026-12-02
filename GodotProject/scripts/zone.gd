extends Node3D
## Shrinking storm zone: phased waits and collapses, damage outside the circle,
## translucent wall visual. main.gd and bots query center/radius/dps.

const START_R := 110.0
const MIN_R := 10.0
const WAITS := [18.0, 16.0, 14.0, 12.0, 10.0]
const DURS := [40.0, 35.0, 30.0, 25.0, 20.0]

var center := Vector3.ZERO
var radius := START_R
var phase := 0
var wait: float = WAITS[0]
var collapsing := 0.0
var from_r := 0.0
var to_r := 0.0
var from_c := Vector3.ZERO
var to_c := Vector3.ZERO
var wall: MeshInstance3D
var dps_tick := 0.0


func _ready() -> void:
	wall = MeshInstance3D.new()
	var mesh := CylinderMesh.new()
	mesh.top_radius = 1.0
	mesh.bottom_radius = 1.0
	mesh.height = 1.0
	mesh.radial_segments = 48
	wall.mesh = mesh
	var mat := StandardMaterial3D.new()
	mat.albedo_color = Color(0.3, 0.9, 1.0, 0.14)
	mat.transparency = BaseMaterial3D.TRANSPARENCY_ALPHA
	mat.cull_mode = BaseMaterial3D.CULL_DISABLED
	mat.shading_mode = BaseMaterial3D.SHADING_MODE_UNSHADED
	wall.material_override = mat
	wall.position.y = 30.0
	add_child(wall)
	_update_wall()


func _update_wall() -> void:
	wall.scale = Vector3(radius, 60.0, radius)
	wall.position = Vector3(center.x, 30.0, center.z)


func _process(delta: float) -> void:
	if collapsing > 0.0:
		collapsing -= delta
		var t := 1.0 - clampf(collapsing / DURS[mini(phase, DURS.size() - 1)], 0.0, 1.0)
		center = from_c.lerp(to_c, t)
		radius = lerpf(from_r, to_r, t)
		_update_wall()
		if collapsing <= 0.0:
			phase += 1
			if phase < WAITS.size():
				wait = WAITS[phase]
	elif phase < WAITS.size():
		wait -= delta
		if wait <= 0.0:
			_start_collapse()


func _start_collapse() -> void:
	from_c = center
	from_r = radius
	to_r = maxf(MIN_R, radius * randf_range(0.5, 0.62))
	var ang := randf() * TAU
	var shift := (radius - to_r) * 0.5
	to_c = center + Vector3(cos(ang) * shift, 0, sin(ang) * shift)
	collapsing = DURS[mini(phase, DURS.size() - 1)]


func dps() -> float:
	return 1.0 + 2.0 * phase


func dist_out(pos: Vector3) -> float:
	var d := Vector2(pos.x - center.x, pos.z - center.z).length()
	return maxf(0.0, d - radius)
