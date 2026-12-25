class_name PlayerMiner
extends CharacterBody3D
## Drone/Minerador 3D controlado pelo jogador com WASD, mira no plano 3D via raycast do mouse,
## laser contínuo (botão esquerdo) e Dash (Espaço) com invencibilidade curta.

signal hp_changed(current_hp: float, max_hp: float)
signal player_died
signal laser_hit_effect(hit_pos: Vector3, intensity: float)

const MOVE_SPEED: float = 11.2
const ARENA_LIMIT: float = 14.5

var hp: float = 100.0
var max_hp: float = 100.0
var input_enabled: bool = false
var aim_point: Vector3 = Vector3.ZERO
var is_firing: bool = false

var _dash_timer: float = 0.0
var _dash_cooldown: float = 0.0
var _dash_dir: Vector3 = Vector3.FORWARD
var _invuln_timer: float = 0.0
var _hurt_flash: float = 0.0
var _world_ref: VoxelWorld
var _boss_ref: Node3D
var _camera_ref: Camera3D

var _visual_root: Node3D
var _hull_mat: StandardMaterial3D
var _laser_mesh: MeshInstance3D
var _thruster_ring: MeshInstance3D


func _ready() -> void:
	collision_layer = 2
	collision_mask = 1
	_build_visuals()
	sync_stats(true)


func setup(world: VoxelWorld, camera: Camera3D, boss: Node3D = null) -> void:
	_world_ref = world
	_camera_ref = camera
	_boss_ref = boss


func set_boss_ref(boss: Node3D) -> void:
	_boss_ref = boss


func sync_stats(heal_full: bool = false) -> void:
	var stats: Dictionary = SaveManager.get_stats()
	var old_max: float = max_hp
	max_hp = float(stats["max_hp"])
	if heal_full or hp <= 0.0:
		hp = max_hp
	elif max_hp > old_max:
		hp = minf(max_hp, hp + (max_hp - old_max))
	hp_changed.emit(hp, max_hp)


func _build_visuals() -> void:
	_visual_root = Node3D.new()
	_visual_root.name = "Visual"
	add_child(_visual_root)

	# Corpo principal metálico chanfrado (chassi).
	var body := MeshInstance3D.new()
	var body_mesh := BoxMesh.new()
	body_mesh.size = Vector3(1.1, 0.55, 1.3)
	body.mesh = body_mesh
	body.position = Vector3(0.0, 0.45, 0.0)
	_hull_mat = StandardMaterial3D.new()
	_hull_mat.albedo_color = Color("#d8e4f0")
	_hull_mat.roughness = 0.34
	_hull_mat.metallic = 0.72
	body.material_override = _hull_mat
	_visual_root.add_child(body)

	# Cúpula / visor emissivo.
	var visor := MeshInstance3D.new()
	var visor_mesh := SphereMesh.new()
	visor_mesh.radius = 0.36
	visor_mesh.height = 0.45
	visor.mesh = visor_mesh
	visor.position = Vector3(0.0, 0.72, -0.15)
	var visor_mat := StandardMaterial3D.new()
	visor_mat.albedo_color = Color("#06b6d4")
	visor_mat.emission_enabled = true
	visor_mat.emission = Color("#06b6d4")
	visor_mat.emission_energy_multiplier = 2.0
	visor_mat.roughness = 0.12
	visor.material_override = visor_mat
	_visual_root.add_child(visor)

	# Canhão frontal de laser.
	var barrel := MeshInstance3D.new()
	var barrel_mesh := CylinderMesh.new()
	barrel_mesh.top_radius = 0.11
	barrel_mesh.bottom_radius = 0.16
	barrel_mesh.height = 0.8
	barrel.mesh = barrel_mesh
	barrel.rotation_degrees = Vector3(90.0, 0.0, 0.0)
	barrel.position = Vector3(0.0, 0.45, -0.82)
	var barrel_mat := StandardMaterial3D.new()
	barrel_mat.albedo_color = Color("#1f2937")
	barrel_mat.roughness = 0.4
	barrel_mat.metallic = 0.85
	barrel.material_override = barrel_mat
	_visual_root.add_child(barrel)

	# Anel flutuador antigravidade.
	_thruster_ring = MeshInstance3D.new()
	var torus := TorusMesh.new()
	torus.inner_radius = 0.68
	torus.outer_radius = 0.82
	torus.rings = 16
	torus.ring_segments = 6
	_thruster_ring.mesh = torus
	_thruster_ring.position = Vector3(0.0, 0.18, 0.0)
	var ring_mat := StandardMaterial3D.new()
	ring_mat.albedo_color = Color("#0ea5e9")
	ring_mat.emission_enabled = true
	ring_mat.emission = Color("#22d3ee")
	ring_mat.emission_energy_multiplier = 1.6
	_thruster_ring.material_override = ring_mat
	_visual_root.add_child(_thruster_ring)

	# Feixe do laser (ajustado dinamicamente no espaço global).
	_laser_mesh = MeshInstance3D.new()
	var l_mesh := CylinderMesh.new()
	l_mesh.top_radius = 0.08
	l_mesh.bottom_radius = 0.11
	l_mesh.height = 1.0
	_laser_mesh.mesh = l_mesh
	var l_mat := StandardMaterial3D.new()
	l_mat.albedo_color = Color("#22d3ee")
	l_mat.emission_enabled = true
	l_mat.emission = Color("#06b6d4")
	l_mat.emission_energy_multiplier = 3.5
	l_mat.transparency = BaseMaterial3D.TRANSPARENCY_ALPHA
	_laser_mesh.material_override = l_mat
	_laser_mesh.visible = false
	_laser_mesh.top_level = true
	add_child(_laser_mesh)

	# Colisão física.
	var col := CollisionShape3D.new()
	var shape := SphereShape3D.new()
	shape.radius = 0.72
	col.shape = shape
	col.position = Vector3(0.0, 0.55, 0.0)
	add_child(col)


func _physics_process(delta: float) -> void:
	var stats: Dictionary = SaveManager.get_stats()

	# Flutuação suave mesmo na tela de título.
	_visual_root.position.y = sin(Time.get_ticks_msec() * 0.005) * 0.12
	_thruster_ring.rotation.y += delta * 2.4

	if _invuln_timer > 0.0:
		_invuln_timer = maxf(0.0, _invuln_timer - delta)
	if _dash_cooldown > 0.0:
		_dash_cooldown = maxf(0.0, _dash_cooldown - delta)
	if _hurt_flash > 0.0:
		_hurt_flash = maxf(0.0, _hurt_flash - delta)
		_hull_mat.albedo_color = Color("#ef4444").lerp(Color("#d8e4f0"), 1.0 - (_hurt_flash / 0.2))

	if not input_enabled:
		is_firing = false
		_laser_mesh.visible = false
		AudioManager.set_laser_active(false)
		return

	# Regeneração passiva contínua.
	if hp < max_hp:
		hp = minf(max_hp, hp + float(stats["hp_regen"]) * delta)
		hp_changed.emit(hp, max_hp)

	# Movimento WASD.
	var move_vec := Input.get_vector("move_left", "move_right", "move_forward", "move_back")
	var wish_dir := Vector3(move_vec.x, 0.0, move_vec.y)
	if wish_dir.length_squared() > 0.001:
		wish_dir = wish_dir.normalized()

	# Dash (Espaço).
	if Input.is_action_just_pressed("dash") and _dash_cooldown <= 0.0:
		_dash_dir = wish_dir if wish_dir.length_squared() > 0.01 else (-_visual_root.global_basis.z).normalized()
		_dash_dir.y = 0.0
		_dash_dir = _dash_dir.normalized()
		_dash_timer = float(stats["dash_duration"])
		_dash_cooldown = float(stats["dash_cooldown"])
		_invuln_timer = _dash_timer + 0.14
		AudioManager.play_dash()

	if _dash_timer > 0.0:
		_dash_timer = maxf(0.0, _dash_timer - delta)
		velocity = _dash_dir * float(stats["dash_speed"])
	else:
		velocity = velocity.lerp(wish_dir * MOVE_SPEED, clampf(delta * 12.0, 0.0, 1.0))

	velocity.y = 0.0
	move_and_slide()
	global_position.y = 1.25
	global_position.x = clampf(global_position.x, -ARENA_LIMIT, ARENA_LIMIT)
	global_position.z = clampf(global_position.z, -ARENA_LIMIT, ARENA_LIMIT)

	_update_mouse_aim()
	_update_laser(delta, stats)


func _update_mouse_aim() -> void:
	if _camera_ref == null:
		return
	var mouse_pos: Vector2 = get_viewport().get_mouse_position()
	var ray_orig: Vector3 = _camera_ref.project_ray_origin(mouse_pos)
	var ray_dir: Vector3 = _camera_ref.project_ray_normal(mouse_pos)
	var aim_plane := Plane(Vector3.UP, -0.2)
	var hit: Variant = aim_plane.intersects_ray(ray_orig, ray_dir)
	if hit != null:
		aim_point = hit
		var look_target := Vector3(aim_point.x, _visual_root.global_position.y, aim_point.z)
		if look_target.distance_squared_to(_visual_root.global_position) > 0.04:
			_visual_root.look_at(look_target, Vector3.UP)


func _update_laser(delta: float, stats: Dictionary) -> void:
	is_firing = Input.is_action_pressed("mine")
	AudioManager.set_laser_active(is_firing)
	if not is_firing:
		_laser_mesh.visible = false
		return

	var muzzle_pos: Vector3 = _visual_root.global_position + (-_visual_root.global_basis.z * 0.95) + Vector3(0.0, 0.42, 0.0)
	var max_range: float = float(stats["laser_range"])
	var raw_dir: Vector3 = (aim_point - muzzle_pos)
	if raw_dir.length_squared() < 0.01:
		raw_dir = -_visual_root.global_basis.z
	var aim_dir: Vector3 = raw_dir.normalized()

	var end_pos: Vector3 = muzzle_pos + aim_dir * max_range
	var space: PhysicsDirectSpaceState3D = get_world_3d().direct_space_state
	var query := PhysicsRayQueryParameters3D.create(muzzle_pos, end_pos)
	query.collision_mask = 1 | 4 # Voxels e Boss
	var result: Dictionary = space.intersect_ray(query)

	if not result.is_empty():
		end_pos = result["position"]
		var collider: Object = result["collider"]
		var dps: float = float(stats["laser_dps"])
		if collider is Node3D and (collider as Node3D).is_in_group("boss"):
			if _boss_ref != null and _boss_ref.has_method("take_damage"):
				_boss_ref.call("take_damage", dps * delta)
				laser_hit_effect.emit(end_pos, 0.08)
		elif _world_ref != null and collider is Node3D:
			_world_ref.damage_voxel_body(
				collider as Node3D,
				dps * delta,
				float(stats["blast_radius"]),
				float(stats["blast_damage"])
			)
			laser_hit_effect.emit(end_pos, 0.05)

	_position_beam(muzzle_pos, end_pos)


func _position_beam(from_pos: Vector3, to_pos: Vector3) -> void:
	var dist: float = from_pos.distance_to(to_pos)
	if dist < 0.05:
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


func take_damage(amount: float) -> void:
	if _invuln_timer > 0.0 or not input_enabled:
		return
	hp = maxf(0.0, hp - amount)
	_invuln_timer = 0.45
	_hurt_flash = 0.2
	AudioManager.play_player_hit()
	hp_changed.emit(hp, max_hp)
	if hp <= 0.0:
		player_died.emit()


func get_dash_ready_ratio() -> float:
	var stats: Dictionary = SaveManager.get_stats()
	var cd: float = float(stats["dash_cooldown"])
	if cd <= 0.001:
		return 1.0
	return clampf(1.0 - (_dash_cooldown / cd), 0.0, 1.0)
