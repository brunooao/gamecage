class_name AutoDrone
extends Node3D
## Mini-drone 3D autônomo que orbita o jogador, mira automaticamente nos blocos
## mais próximos com seu próprio laser e auxilia na coleta de recursos.

var orbit_index: int = 0
var orbit_total: int = 1
var orbit_angle: float = 0.0

var _world_ref: VoxelWorld
var _player_ref: PlayerMiner
var _target_body: StaticBody3D
var _laser_mesh: MeshInstance3D
var _body_mesh: MeshInstance3D
var _fire_cooldown: float = 0.0


func _ready() -> void:
	_build_visuals()


func setup(world: VoxelWorld, player: PlayerMiner, idx: int, total: int) -> void:
	_world_ref = world
	_player_ref = player
	orbit_index = idx
	orbit_total = maxi(1, total)
	orbit_angle = (TAU / float(orbit_total)) * float(idx)


func _build_visuals() -> void:
	_body_mesh = MeshInstance3D.new()
	var oct := SphereMesh.new()
	oct.radius = 0.34
	oct.height = 0.56
	oct.radial_segments = 6
	oct.rings = 3
	_body_mesh.mesh = oct
	var mat := StandardMaterial3D.new()
	mat.albedo_color = Color("#1e293b")
	mat.emission_enabled = true
	mat.emission = Color("#38bdf8")
	mat.emission_energy_multiplier = 1.6
	mat.roughness = 0.28
	mat.metallic = 0.8
	_body_mesh.material_override = mat
	add_child(_body_mesh)

	var ring := MeshInstance3D.new()
	var torus := TorusMesh.new()
	torus.inner_radius = 0.4
	torus.outer_radius = 0.48
	torus.rings = 12
	torus.ring_segments = 4
	ring.mesh = torus
	var r_mat := StandardMaterial3D.new()
	r_mat.albedo_color = Color("#22d3ee")
	r_mat.emission_enabled = true
	r_mat.emission = Color("#06b6d4")
	r_mat.emission_energy_multiplier = 1.4
	ring.material_override = r_mat
	add_child(ring)

	_laser_mesh = MeshInstance3D.new()
	var l_mesh := CylinderMesh.new()
	l_mesh.top_radius = 0.04
	l_mesh.bottom_radius = 0.05
	l_mesh.height = 1.0
	_laser_mesh.mesh = l_mesh
	var l_mat := StandardMaterial3D.new()
	l_mat.albedo_color = Color("#38bdf8")
	l_mat.emission_enabled = true
	l_mat.emission = Color("#38bdf8")
	l_mat.emission_energy_multiplier = 2.8
	_laser_mesh.material_override = l_mat
	_laser_mesh.visible = false
	_laser_mesh.top_level = true
	add_child(_laser_mesh)


func _process(delta: float) -> void:
	if _player_ref == null or _world_ref == null:
		return

	var stats: Dictionary = SaveManager.get_stats()
	var speed: float = float(stats["drone_speed"])
	orbit_angle += delta * (speed * 0.38)
	var radius: float = 2.4 + float(orbit_index % 2) * 0.8
	var desired_pos: Vector3 = _player_ref.global_position + Vector3(
		cos(orbit_angle) * radius,
		0.85 + sin(orbit_angle * 2.0) * 0.25,
		sin(orbit_angle) * radius
	)
	global_position = global_position.lerp(desired_pos, clampf(delta * 6.5, 0.0, 1.0))
	_body_mesh.rotation.y += delta * 2.2

	if not _player_ref.input_enabled:
		_laser_mesh.visible = false
		return

	_fire_cooldown -= delta
	if _target_body == null or not is_instance_valid(_target_body) or _fire_cooldown <= 0.0:
		_target_body = _world_ref.find_nearest_voxel_body(global_position, 14.0)
		_fire_cooldown = 0.45

	if _target_body != null and is_instance_valid(_target_body):
		var target_pos: Vector3 = _target_body.global_position
		_position_beam(global_position, target_pos)
		_world_ref.damage_voxel_body(_target_body, float(stats["drone_dps"]) * delta, 0.0, 0.0)
	else:
		_laser_mesh.visible = false


func _position_beam(from_pos: Vector3, to_pos: Vector3) -> void:
	var dist: float = from_pos.distance_to(to_pos)
	if dist < 0.08:
		_laser_mesh.visible = false
		return
	_laser_mesh.visible = true
	_laser_mesh.global_position = (from_pos + to_pos) * 0.5
	var up_dir: Vector3 = (to_pos - from_pos).normalized()
	if absf(up_dir.dot(Vector3.UP)) > 0.99:
		_laser_mesh.global_basis = Basis()
	else:
		var right: Vector3 = up_dir.cross(Vector3.UP).normalized()
		var fwd: Vector3 = right.cross(up_dir).normalized()
		_laser_mesh.global_basis = Basis(right, up_dir, fwd)
	_laser_mesh.scale = Vector3(1.0, dist, 1.0)
