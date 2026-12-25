extends Node3D
## Orquestrador principal do Core Breaker 3D.
## Gerencia estados (TITLE / PLAYING), câmera dinâmica isométrica com lerp e screen shake,
## drones autônomos e ciclo de invocação/derrota do Boss.

@onready var world: VoxelWorld = $World
@onready var player: PlayerMiner = $Player
@onready var boss: GeometricBoss = $Boss
@onready var camera: Camera3D = $Camera3D
@onready var drones_root: Node3D = $Drones
@onready var ui: GameUI = $UI

var _auto_drone_scene: PackedScene = preload("res://scenes/auto_drone.tscn")
var _playing: bool = false
var _shake_strength: float = 0.0
var _camera_offset := Vector3(0.0, 18.5, 16.5)
var _orbit_time: float = 0.0


func _ready() -> void:
	_setup_environment()
	player.global_position = world.get_safe_spawn_position()
	player.setup(world, camera, boss)
	boss.setup(player, world)
	ui.set_camera_ref(camera)

	world.block_damaged.connect(_on_block_damaged)
	world.block_broken.connect(_on_block_broken)
	world.explosion_triggered.connect(_add_screen_shake)

	player.hp_changed.connect(ui.update_player_hp)
	player.player_died.connect(_on_player_died)
	player.laser_hit_effect.connect(func(_pos: Vector3, intensity: float) -> void: _add_screen_shake(intensity))

	boss.boss_hp_changed.connect(func(hp: float, max_hp: float, tier: int) -> void: ui.update_boss_bar(true, hp, max_hp, tier))
	boss.boss_damaged.connect(func(pos: Vector3, amt: float) -> void:
		if amt >= 3.0:
			ui.spawn_floating_number(pos, "-%d" % int(round(amt)), Color("#fb7185"))
	)
	boss.boss_defeated.connect(_on_boss_defeated)
	boss.screen_shake_requested.connect(_add_screen_shake)

	ui.play_pressed.connect(_start_game)
	ui.summon_boss_pressed.connect(_summon_boss)
	ui.upgrade_purchased.connect(_on_upgrade_purchased)
	ui.reset_save_pressed.connect(_on_reset_save)

	_rebuild_drones()
	ui.show_title_mode()


func _setup_environment() -> void:
	if has_node("WorldEnvironment"):
		return
	var env := Environment.new()
	env.background_mode = Environment.BG_COLOR
	env.background_color = Color("#090d14")
	env.ambient_light_source = Environment.AMBIENT_SOURCE_COLOR
	env.ambient_light_color = Color("#6a83a8")
	env.ambient_light_energy = 0.55
	env.tonemap_mode = Environment.TONE_MAPPER_ACES
	env.glow_enabled = true
	env.glow_intensity = 0.6
	env.glow_bloom = 0.22
	env.fog_enabled = true
	env.fog_mode = Environment.FOG_MODE_EXPONENTIAL
	env.fog_light_color = Color("#0b101a")
	env.fog_density = 0.016

	var we := WorldEnvironment.new()
	we.name = "WorldEnvironment"
	we.environment = env
	add_child(we)


func _unhandled_input(event: InputEvent) -> void:
	if not _playing:
		return
	if event.is_action_pressed("toggle_upgrades"):
		ui.toggle_upgrades()
	elif event.is_action_pressed("summon_boss"):
		_summon_boss()


func _process(delta: float) -> void:
	var drone_positions: Array[Vector3] = []
	for child: Node in drones_root.get_children():
		if child is Node3D:
			drone_positions.append((child as Node3D).global_position)

	var stats: Dictionary = SaveManager.get_stats()
	world.update_world(delta, player.global_position, float(stats["magnet_range"]), drone_positions)
	ui.update_dash_ratio(player.get_dash_ready_ratio())

	_update_camera(delta)


func _update_camera(delta: float) -> void:
	var desired_pos: Vector3
	var look_target: Vector3
	if not _playing:
		_orbit_time += delta * 0.22
		desired_pos = Vector3(cos(_orbit_time) * 20.0, 16.5, sin(_orbit_time) * 20.0)
		look_target = Vector3(0.0, -1.8, 0.0)
	else:
		desired_pos = player.global_position + _camera_offset
		look_target = player.global_position + Vector3(0.0, -0.5, -1.0)

	camera.global_position = camera.global_position.lerp(desired_pos, clampf(delta * 6.0, 0.0, 1.0))

	if _shake_strength > 0.001:
		camera.global_position += Vector3(
			randf_range(-_shake_strength, _shake_strength),
			randf_range(-_shake_strength, _shake_strength),
			0.0
		)
		_shake_strength = maxf(0.0, _shake_strength - delta * 2.4)

	camera.look_at(look_target, Vector3.UP)


func _start_game() -> void:
	_playing = true
	player.input_enabled = true
	player.sync_stats(true)
	ui.show_play_mode()


func _summon_boss() -> void:
	if boss.active or SaveManager.boss_charge < 100.0:
		return
	SaveManager.consume_boss_charge()
	boss.spawn(SaveManager.boss_tier)


func _on_block_damaged(pos: Vector3, amount: float, color: Color) -> void:
	ui.spawn_floating_number(pos, "-%d" % int(round(amount)), color.lightened(0.25))


func _on_block_broken(pos: Vector3, value: int, charge_gain: float, _layer: int, color: Color) -> void:
	SaveManager.register_block_broken(charge_gain)
	ui.spawn_floating_number(pos + Vector3(0.0, 1.0, 0.0), "+%d" % value, color)
	_add_screen_shake(0.16)


func _on_player_died() -> void:
	# Regra de ouro: morrer NÃO apaga upgrades nem minérios.
	boss.despawn()
	ui.update_boss_bar(false)
	player.global_position = world.get_safe_spawn_position()
	player.sync_stats(true)
	_add_screen_shake(0.55)


func _on_boss_defeated(_pos: Vector3, _finished_tier: int) -> void:
	SaveManager.register_boss_defeated()
	ui.update_boss_bar(false)
	player.sync_stats(true)
	world.rebuild_grid(SaveManager.boss_tier)


func _on_upgrade_purchased(_upgrade_id: String) -> void:
	player.sync_stats(false)
	_rebuild_drones()


func _rebuild_drones() -> void:
	for child: Node in drones_root.get_children():
		child.queue_free()
	var count: int = int(SaveManager.get_stats()["drone_count"])
	for i: int in range(count):
		var drone: AutoDrone = _auto_drone_scene.instantiate() as AutoDrone
		drones_root.add_child(drone)
		drone.setup(world, player, i, count)


func _on_reset_save() -> void:
	boss.despawn()
	ui.update_boss_bar(false)
	SaveManager.reset_save()
	player.global_position = world.get_safe_spawn_position()
	player.sync_stats(true)
	_rebuild_drones()
	world.rebuild_grid(SaveManager.boss_tier)


func _add_screen_shake(amount: float) -> void:
	_shake_strength = minf(1.2, maxf(_shake_strength, amount))
