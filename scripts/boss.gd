class_name GeometricBoss
extends StaticBody3D
## Guardião Geométrico 3D com núcleo emissivo, anéis rotativos,
## ataques telegrafados no chão em vermelho, investidas e projéteis desviáveis.

signal boss_hp_changed(current_hp: float, max_hp: float, tier: int)
signal boss_defeated(world_pos: Vector3, tier: int)
signal boss_damaged(world_pos: Vector3, amount: float)
signal screen_shake_requested(intensity: float)

enum AttackState { IDLE, TELEGRAPH_SLAM, CHARGE, PROJECTILE_RING }

var active: bool = false
var tier: int = 1
var hp: float = 1200.0
var max_hp: float = 1200.0

var _state: AttackState = AttackState.IDLE
var _state_timer: float = 1.6
var _attack_cycle: int = 0
var _player_ref: PlayerMiner
var _world_ref: VoxelWorld
var _charge_target: Vector3 = Vector3.ZERO
var _telegraph_mesh: MeshInstance3D
var _projectiles: Array[Dictionary] = []

var _core_mesh: MeshInstance3D
var _ring_a: MeshInstance3D
var _ring_b: MeshInstance3D
var _proj_mesh: SphereMesh
var _hurt_flash: float = 0.0
var _core_mat: StandardMaterial3D


func _ready() -> void:
	collision_layer = 4
	collision_mask = 0
	add_to_group("boss")
	_proj_mesh = SphereMesh.new()
	_proj_mesh.radius = 0.36
	_proj_mesh.height = 0.72
	_build_visuals()
	visible = false
	set_physics_process(false)


func setup(player: PlayerMiner, world: VoxelWorld) -> void:
	_player_ref = player
	_world_ref = world


func _build_visuals() -> void:
	_core_mesh = MeshInstance3D.new()
	var ico := SphereMesh.new()
	ico.radius = 1.45
	ico.height = 2.9
	ico.radial_segments = 6
	ico.rings = 3
	_core_mesh.mesh = ico
	_core_mat = StandardMaterial3D.new()
	_core_mat.albedo_color = Color("#f43f5e")
	_core_mat.emission_enabled = true
	_core_mat.emission = Color("#fb7185")
	_core_mat.emission_energy_multiplier = 2.2
	_core_mat.roughness = 0.2
	_core_mat.metallic = 0.6
	_core_mesh.material_override = _core_mat
	add_child(_core_mesh)

	_ring_a = MeshInstance3D.new()
	var t_a := TorusMesh.new()
	t_a.inner_radius = 2.2
	t_a.outer_radius = 2.55
	t_a.rings = 16
	t_a.ring_segments = 4
	_ring_a.mesh = t_a
	var m_a := StandardMaterial3D.new()
	m_a.albedo_color = Color("#1e293b")
	m_a.emission_enabled = true
	m_a.emission = Color("#f59e0b")
	m_a.emission_energy_multiplier = 1.35
	m_a.metallic = 0.85
	m_a.roughness = 0.28
	_ring_a.material_override = m_a
	add_child(_ring_a)

	_ring_b = MeshInstance3D.new()
	var t_b := TorusMesh.new()
	t_b.inner_radius = 2.95
	t_b.outer_radius = 3.2
	t_b.rings = 12
	t_b.ring_segments = 4
	_ring_b.mesh = t_b
	var m_b := StandardMaterial3D.new()
	m_b.albedo_color = Color("#111827")
	m_b.emission_enabled = true
	m_b.emission = Color("#ef4444")
	m_b.emission_energy_multiplier = 1.2
	m_b.metallic = 0.8
	m_b.roughness = 0.32
	_ring_b.material_override = m_b
	add_child(_ring_b)

	# Indicador vermelho no chão (telegraph de impacto).
	_telegraph_mesh = MeshInstance3D.new()
	var disc := CylinderMesh.new()
	disc.top_radius = 4.6
	disc.bottom_radius = 4.6
	disc.height = 0.08
	_telegraph_mesh.mesh = disc
	var t_mat := StandardMaterial3D.new()
	t_mat.albedo_color = Color(0.95, 0.18, 0.26, 0.36)
	t_mat.emission_enabled = true
	t_mat.emission = Color("#ef4444")
	t_mat.emission_energy_multiplier = 2.2
	t_mat.transparency = BaseMaterial3D.TRANSPARENCY_ALPHA
	_telegraph_mesh.material_override = t_mat
	_telegraph_mesh.visible = false
	_telegraph_mesh.top_level = true
	add_child(_telegraph_mesh)

	var col := CollisionShape3D.new()
	var shape := SphereShape3D.new()
	shape.radius = 2.25
	col.shape = shape
	add_child(col)


func spawn(new_tier: int) -> void:
	tier = new_tier
	max_hp = 1100.0 * pow(1.62, float(tier - 1))
	hp = max_hp
	global_position = Vector3(0.0, 3.0, 4.0)
	_state = AttackState.IDLE
	_state_timer = 1.4
	_attack_cycle = 0
	active = true
	visible = true
	_telegraph_mesh.visible = false
	set_physics_process(true)
	_clear_projectiles()
	AudioManager.play_boss_telegraph()
	screen_shake_requested.emit(0.45)
	boss_hp_changed.emit(hp, max_hp, tier)


func despawn() -> void:
	active = false
	visible = false
	_telegraph_mesh.visible = false
	set_physics_process(false)
	_clear_projectiles()


func take_damage(amount: float) -> void:
	if not active:
		return
	hp = maxf(0.0, hp - amount)
	_hurt_flash = 0.12
	boss_damaged.emit(global_position + Vector3(0.0, 2.2, 0.0), amount)
	boss_hp_changed.emit(hp, max_hp, tier)
	if hp <= 0.0:
		_die()


func _die() -> void:
	var death_pos: Vector3 = global_position
	var finished_tier: int = tier
	active = false
	visible = false
	_telegraph_mesh.visible = false
	set_physics_process(false)
	_clear_projectiles()
	if _world_ref != null:
		_world_ref.spawn_burst(death_pos, Color("#f59e0b"), 34, 15.0)
		_world_ref.spawn_burst(death_pos, Color("#f43f5e"), 26, 12.0)
	AudioManager.play_boss_defeat()
	screen_shake_requested.emit(0.95)
	boss_defeated.emit(death_pos, finished_tier)


func _physics_process(delta: float) -> void:
	if not active or _player_ref == null:
		return

	_core_mesh.rotation.y += delta * 1.1
	_ring_a.rotation.x += delta * 1.6
	_ring_a.rotation.z += delta * 0.9
	_ring_b.rotation.y -= delta * 1.9
	_ring_b.rotation.x -= delta * 0.6

	if _hurt_flash > 0.0:
		_hurt_flash = maxf(0.0, _hurt_flash - delta)
		_core_mat.emission = Color("#ffffff").lerp(Color("#fb7185"), 1.0 - (_hurt_flash / 0.12))

	_state_timer -= delta

	match _state:
		AttackState.IDLE:
			var hover_target := Vector3(
				sin(Time.get_ticks_msec() * 0.0012) * 5.0,
				2.8 + sin(Time.get_ticks_msec() * 0.003) * 0.35,
				cos(Time.get_ticks_msec() * 0.001) * 4.0
			)
			global_position = global_position.lerp(hover_target, clampf(delta * 2.4, 0.0, 1.0))
			if _state_timer <= 0.0:
				_pick_next_attack()

		AttackState.TELEGRAPH_SLAM:
			_telegraph_mesh.global_position = Vector3(_charge_target.x, 0.25, _charge_target.z)
			var pulse: float = 0.8 + absf(sin(Time.get_ticks_msec() * 0.015)) * 0.25
			_telegraph_mesh.scale = Vector3(pulse, 1.0, pulse)
			global_position = global_position.lerp(Vector3(_charge_target.x, 5.2, _charge_target.z), clampf(delta * 5.0, 0.0, 1.0))
			if _state_timer <= 0.0:
				_telegraph_mesh.visible = false
				global_position = Vector3(_charge_target.x, 1.8, _charge_target.z)
				AudioManager.play_explosion()
				screen_shake_requested.emit(0.55)
				if _world_ref != null:
					_world_ref.spawn_burst(Vector3(_charge_target.x, 0.4, _charge_target.z), Color("#ef4444"), 18, 9.5)
				if _player_ref.global_position.distance_to(_charge_target) < 4.9:
					_player_ref.take_damage(20.0 + float(tier - 1) * 6.0)
				_state = AttackState.IDLE
				_state_timer = maxf(0.95, 1.55 - float(tier - 1) * 0.1)

		AttackState.CHARGE:
			var move_dir: Vector3 = (_charge_target - global_position)
			move_dir.y = 0.0
			if move_dir.length() > 0.35:
				global_position += move_dir.normalized() * (14.5 + float(tier - 1) * 1.8) * delta
			if _player_ref.global_position.distance_to(global_position) < 2.6:
				_player_ref.take_damage(16.0 + float(tier - 1) * 5.0)
			if _state_timer <= 0.0:
				_state = AttackState.IDLE
				_state_timer = 1.2

		AttackState.PROJECTILE_RING:
			if _state_timer <= 0.0:
				_state = AttackState.IDLE
				_state_timer = 1.35

	_update_projectiles(delta)


func _pick_next_attack() -> void:
	_attack_cycle = (_attack_cycle + 1) % 3
	match _attack_cycle:
		0:
			_state = AttackState.TELEGRAPH_SLAM
			_charge_target = Vector3(_player_ref.global_position.x, 0.25, _player_ref.global_position.z)
			_telegraph_mesh.visible = true
			_state_timer = 1.05
			AudioManager.play_boss_telegraph()
		1:
			_state = AttackState.PROJECTILE_RING
			_spawn_projectile_ring(8 + mini(8, tier * 2))
			_state_timer = 0.9
			AudioManager.play_boss_telegraph()
		2:
			_state = AttackState.CHARGE
			_charge_target = Vector3(_player_ref.global_position.x, 2.2, _player_ref.global_position.z)
			_state_timer = 0.95
			AudioManager.play_dash()


func _spawn_projectile_ring(count: int) -> void:
	var spd: float = 8.4 + float(tier - 1) * 1.1
	for i: int in range(count):
		var angle: float = (TAU / float(count)) * float(i)
		var dir := Vector3(cos(angle), 0.0, sin(angle))
		var m := MeshInstance3D.new()
		m.mesh = _proj_mesh
		var mat := StandardMaterial3D.new()
		mat.albedo_color = Color("#fb7185")
		mat.emission_enabled = true
		mat.emission = Color("#ef4444")
		mat.emission_energy_multiplier = 2.6
		m.material_override = mat
		m.position = Vector3(global_position.x, 1.35, global_position.z) + dir * 2.2
		m.top_level = true
		add_child(m)
		_projectiles.append({
			"node": m,
			"vel": dir * spd,
			"life": 3.4,
		})


func _update_projectiles(delta: float) -> void:
	for i: int in range(_projectiles.size() - 1, -1, -1):
		var p: Dictionary = _projectiles[i]
		var node: MeshInstance3D = p["node"]
		var life: float = float(p["life"]) - delta
		p["life"] = life
		if life <= 0.0:
			node.queue_free()
			_projectiles.remove_at(i)
			continue
		node.position += (p["vel"] as Vector3) * delta
		if _player_ref.global_position.distance_to(node.position) < 1.1:
			_player_ref.take_damage(12.0 + float(tier - 1) * 4.0)
			node.queue_free()
			_projectiles.remove_at(i)


func _clear_projectiles() -> void:
	for p: Dictionary in _projectiles:
		var node: MeshInstance3D = p["node"]
		if is_instance_valid(node):
			node.queue_free()
	_projectiles.clear()
