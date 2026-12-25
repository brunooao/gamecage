extends Node
## Autoload responsável pela persistência automática em user://savegame.json.
## Regra de ouro: morrer nunca apaga minérios, upgrades ou multiplicadores.

signal data_changed

const SAVE_PATH: String = "user://savegame.json"
const SAVE_VERSION: int = 1

var ore: int = 0
var total_mined_blocks: int = 0
var boss_tier: int = 1
var boss_multiplier: float = 1.0
var boss_charge: float = 0.0
var upgrade_levels: Dictionary = {}

var _save_dirty: bool = false
var _autosave_timer: float = 0.0


func _ready() -> void:
	_reset_in_memory()
	load_game()


func _process(delta: float) -> void:
	if _save_dirty:
		_autosave_timer += delta
		if _autosave_timer >= 0.75:
			save_game()


func _reset_in_memory() -> void:
	ore = 0
	total_mined_blocks = 0
	boss_tier = 1
	boss_multiplier = 1.0
	boss_charge = 0.0
	upgrade_levels = {}
	for key: String in UpgradeData.UPGRADE_ORDER:
		upgrade_levels[key] = 0


func add_ore(amount: int) -> void:
	if amount <= 0:
		return
	var gained: int = int(round(float(amount) * boss_multiplier))
	ore += gained
	_mark_dirty()
	data_changed.emit()


func register_block_broken(charge_gain: float) -> void:
	total_mined_blocks += 1
	boss_charge = clampf(boss_charge + charge_gain, 0.0, 100.0)
	_mark_dirty()
	data_changed.emit()


func consume_boss_charge() -> void:
	boss_charge = 0.0
	_mark_dirty()
	data_changed.emit()


func register_boss_defeated() -> void:
	boss_tier += 1
	boss_multiplier = snappedf(boss_multiplier * 1.35, 0.01)
	boss_charge = 0.0
	save_game()
	data_changed.emit()


func get_upgrade_level(upgrade_id: String) -> int:
	return int(upgrade_levels.get(upgrade_id, 0))


func can_buy_upgrade(upgrade_id: String) -> bool:
	var cost: int = UpgradeData.get_cost(upgrade_id, get_upgrade_level(upgrade_id))
	return cost >= 0 and ore >= cost


func buy_upgrade(upgrade_id: String) -> bool:
	var level: int = get_upgrade_level(upgrade_id)
	var cost: int = UpgradeData.get_cost(upgrade_id, level)
	if cost < 0 or ore < cost:
		return false
	ore -= cost
	upgrade_levels[upgrade_id] = level + 1
	save_game()
	data_changed.emit()
	return true


func get_stats() -> Dictionary:
	return UpgradeData.get_player_stats(upgrade_levels, boss_multiplier)


func _mark_dirty() -> void:
	_save_dirty = true


func save_game() -> void:
	_save_dirty = false
	_autosave_timer = 0.0
	var payload: Dictionary = {
		"version": SAVE_VERSION,
		"ore": ore,
		"total_mined_blocks": total_mined_blocks,
		"boss_tier": boss_tier,
		"boss_multiplier": boss_multiplier,
		"boss_charge": boss_charge,
		"upgrade_levels": upgrade_levels,
	}
	var file: FileAccess = FileAccess.open(SAVE_PATH, FileAccess.WRITE)
	if file == null:
		push_warning("SaveManager: falha ao abrir %s para escrita." % SAVE_PATH)
		return
	file.store_string(JSON.stringify(payload, "\t"))
	file.close()


func load_game() -> void:
	if not FileAccess.file_exists(SAVE_PATH):
		return
	var file: FileAccess = FileAccess.open(SAVE_PATH, FileAccess.READ)
	if file == null:
		return
	var raw: String = file.get_as_text()
	file.close()
	var parsed: Variant = JSON.parse_string(raw)
	if typeof(parsed) != TYPE_DICTIONARY:
		return
	var data: Dictionary = parsed
	if int(data.get("version", 0)) != SAVE_VERSION:
		return
	ore = int(data.get("ore", 0))
	total_mined_blocks = int(data.get("total_mined_blocks", 0))
	boss_tier = maxi(1, int(data.get("boss_tier", 1)))
	boss_multiplier = maxf(1.0, float(data.get("boss_multiplier", 1.0)))
	boss_charge = clampf(float(data.get("boss_charge", 0.0)), 0.0, 100.0)
	var saved_upgrades: Variant = data.get("upgrade_levels", {})
	if typeof(saved_upgrades) == TYPE_DICTIONARY:
		for key: String in UpgradeData.UPGRADE_ORDER:
			upgrade_levels[key] = maxi(0, int(saved_upgrades.get(key, 0)))
	data_changed.emit()


func reset_save() -> void:
	_reset_in_memory()
	if FileAccess.file_exists(SAVE_PATH):
		DirAccess.remove_absolute(ProjectSettings.globalize_path(SAVE_PATH))
	save_game()
	data_changed.emit()
