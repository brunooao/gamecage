class_name VoxelWorld
extends Node3D
## Gerencia a arena 3D voxel destrutível, camadas de profundidade, rachaduras,
## estilhaços 3D e orbes magnéticos de recurso.

signal block_damaged(world_pos: Vector3, amount: float, color: Color)
signal block_broken(world_pos: Vector3, value: int, charge_gain: float, depth_layer: int, color: Color)
signal explosion_triggered(intensity: float)

const GRID_X: int = 10
const GRID_Z: int = 10
const GRID_DEPTH: int = 5
const VOXEL_SIZE: float = 1.65

var _voxels: Dictionary = {} # Vector3i -> Dictionary
var _orbs: Array[Dictionary] = []
var _debris: Array[Dictionary] = []
var _rng := RandomNumberGenerator.new()

var _voxel_root: Node3D
var _fx_root: Node3D
var _platform_mesh: MeshInstance3D
var _box_mesh: BoxMesh
var _orb_mesh: SphereMesh
var _debris_mesh: BoxMesh


func _ready() -> void:
	_rng.randomize()
	_voxel_root = Node3D.new()
	_voxel_root.name = "Voxels"
	add_child(_voxel_root)

	_fx_root = Node3D.new()
	_fx_root.name = "FX"
	add_child(_fx_root)

	_box_mesh = BoxMesh.new()
	_box_mesh.size = Vector3.ONE * (VOXEL_SIZE - 0.08)

	_orb_mesh = SphereMesh.new()
	_orb_mesh.radius = 0.24
	_orb_mesh.height = 0.48
	_orb_mesh.radial_segments = 8
	_orb_mesh.rings = 4

	_debris_mesh = BoxMesh.new()
	_debris_mesh.size = Vector3.ONE * 0.28

	_build_base_platform()
	rebuild_grid(SaveManager.boss_tier)


func _build_base_platform() -> void:
	_platform_mesh = MeshInstance3D.new()
	var plat_mesh := CylinderMesh.new()
	plat_mesh.top_radius = 16.5
	plat_mesh.bottom_radius = 18.0
	plat_mesh.height = 1.0
	plat_mesh.radial_segments = 16
	_platform_mesh.mesh = plat_mesh
	_platform_mesh.position = Vector3(0.0, -float(GRID_DEPTH) * VOXEL_SIZE - 0.85, 0.0)

	var mat := StandardMaterial3D.new()
	mat.albedo_color = Color("#0f1724")
	mat.roughness = 0.88
	mat.metallic = 0.22
	_platform_mesh.material_override = mat
	add_child(_platform_mesh)

	# Anel de borda da arena de escavação (referência visual limpa).
	var rim := MeshInstance3D.new()
	var torus := TorusMesh.new()
	torus.inner_radius = 11.4
	torus.outer_radius = 11.8
	torus.rings = 24
	torus.ring_segments = 6
	rim.mesh = torus
	rim.position = Vector3(0.0, 0.05, 0.0)
	var rim_mat := StandardMaterial3D.new()
	rim_mat.albedo_color = Color("#1e293b")
	rim_mat.emission_enabled = true
	rim_mat.emission = Color("#06b6d4")
	rim_mat.emission_energy_multiplier = 0.65
	rim_mat.roughness = 0.3
	rim_mat.metallic = 0.7
	rim.material_override = rim_mat
	add_child(rim)

	# Piso amplo da base segura ao norte (spawn).
	var base_pad := MeshInstance3D.new()
	var pad_mesh := CylinderMesh.new()
	pad_mesh.top_radius = 2.6
	pad_mesh.bottom_radius = 3.0
	pad_mesh.height = 0.26
	pad_mesh.radial_segments = 8
	base_pad.mesh = pad_mesh
	base_pad.position = Vector3(0.0, 0.13, -11.8)
	var pad_mat := StandardMaterial3D.new()
	pad_mat.albedo_color = Color("#122334")
	pad_mat.emission_enabled = true
	pad_mat.emission = Color("#22d3ee")
	pad_mat.emission_energy_multiplier = 0.85
	pad_mat.roughness = 0.35
	pad_mat.metallic = 0.6
	base_pad.material_override = pad_mat
	add_child(base_pad)


func get_safe_spawn_position() -> Vector3:
	return Vector3(0.0, 1.35, -11.8)


func rebuild_grid(tier: int) -> void:
	for child: Node in _voxel_root.get_children():
		child.queue_free()
	_voxels.clear()

	for gx: int in range(GRID_X):
		for gz: int in range(GRID_Z):
			for gy: int in range(GRID_DEPTH):
				var cell := Vector3i(gx, gy, gz)
				_spawn_voxel(cell, tier)


func _cell_to_world(cell: Vector3i) -> Vector3:
	var half_x: float = float(GRID_X - 1) * 0.5
	var half_z: float = float(GRID_Z - 1) * 0.5
	return Vector3(
		(float(cell.x) - half_x) * VOXEL_SIZE,
		-float(cell.y) * VOXEL_SIZE - 0.8,
		(float(cell.z) - half_z) * VOXEL_SIZE
	)


func _spawn_voxel(cell: Vector3i, tier: int) -> void:
	var def: Dictionary = BlockData.pick_random_for_depth(cell.y, tier, _rng)
	var world_pos: Vector3 = _cell_to_world(cell)

	var body := StaticBody3D.new()
	body.position = world_pos
	body.collision_layer = 1
	body.collision_mask = 0
	body.set_meta("cell", cell)

	var mesh_inst := MeshInstance3D.new()
	mesh_inst.mesh = _box_mesh

	var mat := StandardMaterial3D.new()
	mat.albedo_color = def["color"]
	mat.roughness = float(def["roughness"])
	mat.metallic = float(def["metallic"])
	mat.emission_enabled = true
	mat.emission = def["emissive"]
	mat.emission_energy_multiplier = float(def["emission_energy"])
	mesh_inst.material_override = mat
	body.add_child(mesh_inst)

	var col := CollisionShape3D.new()
	var shape := BoxShape3D.new()
	shape.size = Vector3.ONE * VOXEL_SIZE
	col.shape = shape
	body.add_child(col)

	_voxel_root.add_child(body)
	_voxels[cell] = {
		"cell": cell,
		"body": body,
		"mesh": mesh_inst,
		"mat": mat,
		"base_pos": world_pos,
		"base_emission": float(def["emission_energy"]),
		"base_color": def["color"],
		"emissive": def["emissive"],
		"hp": float(def["max_hp"]),
		"max_hp": float(def["max_hp"]),
		"value": int(def["value"]),
		"charge": float(def["charge"]),
		"layer": int(def["layer"]),
		"shake_timer": 0.0,
		"hit_flash": 0.0,
	}


func damage_voxel_body(body: Node3D, damage: float, blast_radius: float = 0.0, blast_damage: float = 0.0) -> bool:
	if body == null or not body.has_meta("cell"):
		return false
	var cell: Vector3i = body.get_meta("cell")
	return damage_cell(cell, damage, blast_radius, blast_damage, true)


func damage_cell(cell: Vector3i, damage: float, blast_radius: float = 0.0, blast_damage: float = 0.0, show_number: bool = true) -> bool:
	if not _voxels.has(cell):
		return false
	var v: Dictionary = _voxels[cell]
	v["hp"] = float(v["hp"]) - damage
	v["shake_timer"] = 0.14
	v["hit_flash"] = 0.12

	var world_pos: Vector3 = v["base_pos"]
	var emissive: Color = v["emissive"]
	var layer: int = int(v["layer"])
	if show_number and damage >= 4.0:
		block_damaged.emit(world_pos + Vector3(0.0, 0.9, 0.0), damage, emissive)

	if float(v["hp"]) <= 0.0:
		_break_voxel(cell, blast_radius, blast_damage)
		return true

	# Feedback visual progressivo (rachadura/escurecimento e leve compressão).
	var ratio: float = clampf(float(v["hp"]) / float(v["max_hp"]), 0.0, 1.0)
	var mesh_inst: MeshInstance3D = v["mesh"]
	mesh_inst.scale = Vector3.ONE * lerpf(0.84, 1.0, ratio)
	var mat: StandardMaterial3D = v["mat"]
	mat.albedo_color = (v["base_color"] as Color).lerp(Color("#0c0f15"), (1.0 - ratio) * 0.45)
	if randf() < 0.25:
		AudioManager.play_mine_hit(layer)
	return false


func _break_voxel(cell: Vector3i, blast_radius: float, blast_damage: float) -> void:
	if not _voxels.has(cell):
		return
	var v: Dictionary = _voxels[cell]
	var pos: Vector3 = v["base_pos"]
	var color: Color = v["base_color"]
	var emissive: Color = v["emissive"]
	var value: int = int(v["value"])
	var charge: float = float(v["charge"])
	var layer: int = int(v["layer"])

	var body: StaticBody3D = v["body"]
	body.queue_free()
	_voxels.erase(cell)

	_spawn_debris(pos, color, emissive, 7)
	_spawn_orb(pos + Vector3(0.0, 0.45, 0.0), value, emissive)
	AudioManager.play_block_break(layer)
	block_broken.emit(pos, value, charge, layer, emissive)

	if blast_radius > 0.1 and blast_damage > 0.1:
		AudioManager.play_explosion()
		explosion_triggered.emit(0.28)
		var keys_copy: Array = _voxels.keys()
		for other_cell_v: Variant in keys_copy:
			var other_cell: Vector3i = other_cell_v
			if not _voxels.has(other_cell):
				continue
			var other_pos: Vector3 = _voxels[other_cell]["base_pos"]
			if other_pos.distance_to(pos) <= blast_radius:
				damage_cell(other_cell, blast_damage, 0.0, 0.0, false)

	# Quando sobrar poucos blocos na grade, regenera o próximo setor automaticamente.
	if _voxels.size() <= 14:
		rebuild_grid(SaveManager.boss_tier)


func find_nearest_voxel_body(origin: Vector3, max_dist: float = 16.0) -> StaticBody3D:
	var best_body: StaticBody3D = null
	var best_d2: float = max_dist * max_dist
	for cell: Vector3i in _voxels.keys():
		var v: Dictionary = _voxels[cell]
		var pos: Vector3 = v["base_pos"]
		var d2: float = origin.distance_squared_to(pos)
		if d2 < best_d2:
			best_d2 = d2
			best_body = v["body"]
	return best_body


func _spawn_debris(pos: Vector3, base_color: Color, emissive: Color, count: int) -> void:
	for _i: int in range(count):
		var m := MeshInstance3D.new()
		m.mesh = _debris_mesh
		var mat := StandardMaterial3D.new()
		mat.albedo_color = base_color
		mat.emission_enabled = true
		mat.emission = emissive
		mat.emission_energy_multiplier = 0.7
		m.material_override = mat
		m.position = pos + Vector3(_rng.randf_range(-0.4, 0.4), _rng.randf_range(0.0, 0.5), _rng.randf_range(-0.4, 0.4))
		m.scale = Vector3.ONE * _rng.randf_range(0.45, 1.05)
		_fx_root.add_child(m)
		_debris.append({
			"node": m,
			"vel": Vector3(_rng.randf_range(-4.8, 4.8), _rng.randf_range(3.5, 8.2), _rng.randf_range(-4.8, 4.8)),
			"rot": Vector3(_rng.randf_range(-8.0, 8.0), _rng.randf_range(-8.0, 8.0), _rng.randf_range(-8.0, 8.0)),
			"life": _rng.randf_range(0.35, 0.72),
			"max_life": 0.72,
		})


func spawn_burst(pos: Vector3, color: Color, count: int = 24, speed: float = 11.0) -> void:
	for _i: int in range(count):
		var m := MeshInstance3D.new()
		m.mesh = _debris_mesh
		var mat := StandardMaterial3D.new()
		mat.albedo_color = color
		mat.emission_enabled = true
		mat.emission = color
		mat.emission_energy_multiplier = 1.9
		m.material_override = mat
		m.position = pos
		m.scale = Vector3.ONE * _rng.randf_range(0.6, 1.45)
		_fx_root.add_child(m)
		var dir := Vector3(_rng.randf_range(-1.0, 1.0), _rng.randf_range(0.2, 1.2), _rng.randf_range(-1.0, 1.0)).normalized()
		_debris.append({
			"node": m,
			"vel": dir * _rng.randf_range(speed * 0.45, speed),
			"rot": Vector3(_rng.randf_range(-10.0, 10.0), _rng.randf_range(-10.0, 10.0), _rng.randf_range(-10.0, 10.0)),
			"life": _rng.randf_range(0.55, 1.15),
			"max_life": 1.15,
		})


func _spawn_orb(pos: Vector3, value: int, color: Color) -> void:
	var m := MeshInstance3D.new()
	m.mesh = _orb_mesh
	var mat := StandardMaterial3D.new()
	mat.albedo_color = color
	mat.emission_enabled = true
	mat.emission = color
	mat.emission_energy_multiplier = 2.0
	mat.roughness = 0.2
	m.material_override = mat
	m.position = pos
	_fx_root.add_child(m)
	_orbs.append({
		"node": m,
		"value": value,
		"vel": Vector3(_rng.randf_range(-2.2, 2.2), 4.2, _rng.randf_range(-2.2, 2.2)),
		"age": 0.0,
	})


func update_world(delta: float, player_pos: Vector3, magnet_range: float, drone_positions: Array[Vector3]) -> void:
	# Tremor e flash nos voxels danificados.
	for cell: Vector3i in _voxels.keys():
		var v: Dictionary = _voxels[cell]
		var mesh_inst: MeshInstance3D = v["mesh"]
		var mat: StandardMaterial3D = v["mat"]
		var shake: float = float(v["shake_timer"])
		if shake > 0.0:
			shake = maxf(0.0, shake - delta)
			v["shake_timer"] = shake
			mesh_inst.position = Vector3(_rng.randf_range(-0.08, 0.08), _rng.randf_range(-0.04, 0.04), _rng.randf_range(-0.08, 0.08))
		else:
			mesh_inst.position = Vector3.ZERO

		var flash: float = float(v["hit_flash"])
		if flash > 0.0:
			flash = maxf(0.0, flash - delta)
			v["hit_flash"] = flash
			mat.emission_energy_multiplier = float(v["base_emission"]) + 2.4 * (flash / 0.12)
		else:
			mat.emission_energy_multiplier = float(v["base_emission"])

	# Física e magnetismo dos orbes.
	for i: int in range(_orbs.size() - 1, -1, -1):
		var orb: Dictionary = _orbs[i]
		var node: MeshInstance3D = orb["node"]
		var vel: Vector3 = orb["vel"]
		var age: float = float(orb["age"]) + delta
		orb["age"] = age

		var target_pos: Vector3 = player_pos
		var best_dist: float = node.position.distance_to(player_pos)
		for dp: Vector3 in drone_positions:
			var dd: float = node.position.distance_to(dp)
			if dd < best_dist:
				best_dist = dd
				target_pos = dp

		if best_dist <= magnet_range and age > 0.12:
			var pull: Vector3 = (target_pos - node.position).normalized()
			vel = vel.lerp(pull * 18.0, clampf(delta * 10.0, 0.0, 1.0))
		else:
			vel.y -= 13.0 * delta
			if node.position.y < 0.35:
				node.position.y = 0.35
				vel.y = absf(vel.y) * 0.32
				vel.x *= 0.9
				vel.z *= 0.9

		node.position += vel * delta
		orb["vel"] = vel
		node.rotation.y += delta * 3.0

		if best_dist < 1.15:
			SaveManager.add_ore(int(orb["value"]))
			AudioManager.play_pickup()
			node.queue_free()
			_orbs.remove_at(i)

	# Estilhaços 3D.
	for i: int in range(_debris.size() - 1, -1, -1):
		var d: Dictionary = _debris[i]
		var life: float = float(d["life"]) - delta
		d["life"] = life
		var node: MeshInstance3D = d["node"]
		if life <= 0.0:
			node.queue_free()
			_debris.remove_at(i)
			continue
		var vel: Vector3 = d["vel"]
		vel.y -= 19.0 * delta
		d["vel"] = vel
		node.position += vel * delta
		var rot: Vector3 = d["rot"]
		node.rotation += rot * delta
		var s: float = clampf(life / float(d["max_life"]), 0.0, 1.0)
		node.scale = Vector3.ONE * s * 0.9
