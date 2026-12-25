class_name UpgradeData
extends RefCounted
## Definições puras de upgrades permanentes.
## Facilita ajuste de custos, curvas de crescimento e adição de novos nós sem alterar a lógica.

const UPGRADE_ORDER: Array[String] = [
	"laser_damage",
	"blast_radius",
	"dash_tuning",
	"magnet_range",
	"auto_drones",
	"hull_regen",
]

const UPGRADES: Dictionary = {
	"laser_damage": {
		"id": "laser_damage",
		"name": "Dano do Laser",
		"desc": "Aumenta o DPS do feixe principal.",
		"base_cost": 25,
		"cost_growth": 1.55,
		"max_level": 15,
		"accent": "#06b6d4",
	},
	"blast_radius": {
		"id": "blast_radius",
		"name": "Área de Explosão",
		"desc": "Dano em área ao quebrar cada voxel.",
		"base_cost": 45,
		"cost_growth": 1.72,
		"max_level": 10,
		"accent": "#f59e0b",
	},
	"dash_tuning": {
		"id": "dash_tuning",
		"name": "Velocidade e Recarga do Dash",
		"desc": "Dash mais longo com cooldown menor.",
		"base_cost": 35,
		"cost_growth": 1.62,
		"max_level": 8,
		"accent": "#38bdf8",
	},
	"magnet_range": {
		"id": "magnet_range",
		"name": "Alcance do Ímã",
		"desc": "Atrai orbes de minério de mais longe.",
		"base_cost": 28,
		"cost_growth": 1.5,
		"max_level": 10,
		"accent": "#10b981",
	},
	"auto_drones": {
		"id": "auto_drones",
		"name": "Mini-Drones",
		"desc": "Adiciona drones autônomos e reforça seus lasers.",
		"base_cost": 65,
		"cost_growth": 1.85,
		"max_level": 6,
		"accent": "#22d3ee",
	},
	"hull_regen": {
		"id": "hull_regen",
		"name": "Vida Máxima e Regen",
		"desc": "Aumenta blindagem e regeneração passiva.",
		"base_cost": 30,
		"cost_growth": 1.58,
		"max_level": 12,
		"accent": "#fb7185",
	},
}


static func get_cost(upgrade_id: String, current_level: int) -> int:
	if not UPGRADES.has(upgrade_id):
		return 999999
	var def: Dictionary = UPGRADES[upgrade_id]
	var max_lv: int = int(def["max_level"])
	if current_level >= max_lv:
		return -1
	var base: float = float(def["base_cost"])
	var growth: float = float(def["cost_growth"])
	return int(round(base * pow(growth, float(current_level))))


static func get_player_stats(levels: Dictionary, boss_multiplier: float = 1.0) -> Dictionary:
	var lv_dmg: int = int(levels.get("laser_damage", 0))
	var lv_blast: int = int(levels.get("blast_radius", 0))
	var lv_dash: int = int(levels.get("dash_tuning", 0))
	var lv_mag: int = int(levels.get("magnet_range", 0))
	var lv_drone: int = int(levels.get("auto_drones", 0))
	var lv_hull: int = int(levels.get("hull_regen", 0))

	return {
		"laser_dps": (58.0 + lv_dmg * 26.0) * boss_multiplier,
		"laser_range": 11.5 + lv_dmg * 0.25,
		"blast_radius": 0.0 if lv_blast == 0 else (1.55 + lv_blast * 0.42),
		"blast_damage": (0.0 if lv_blast == 0 else (28.0 + lv_blast * 22.0)) * boss_multiplier,
		"dash_speed": 26.0 + lv_dash * 2.4,
		"dash_cooldown": maxf(0.45, 1.35 - lv_dash * 0.11),
		"dash_duration": 0.18 + lv_dash * 0.012,
		"magnet_range": 4.2 + lv_mag * 1.35,
		"drone_count": lv_drone,
		"drone_dps": (22.0 + lv_drone * 10.0) * boss_multiplier,
		"drone_speed": 4.8 + lv_drone * 0.65,
		"max_hp": 100.0 + lv_hull * 24.0,
		"hp_regen": 1.2 + lv_hull * 1.6,
	}


static func format_effect_preview(upgrade_id: String, current_level: int) -> String:
	match upgrade_id:
		"laser_damage":
			return "%d → %d DPS" % [int(58 + current_level * 26), int(58 + (current_level + 1) * 26)]
		"blast_radius":
			var curr: float = 0.0 if current_level == 0 else 1.55 + current_level * 0.42
			var next_val: float = 1.55 + (current_level + 1) * 0.42
			return "%.1fm → %.1fm" % [curr, next_val]
		"dash_tuning":
			var curr_cd: float = maxf(0.45, 1.35 - current_level * 0.11)
			var next_cd: float = maxf(0.45, 1.35 - (current_level + 1) * 0.11)
			return "%.2fs → %.2fs CD" % [curr_cd, next_cd]
		"magnet_range":
			return "%.1fm → %.1fm" % [4.2 + current_level * 1.35, 4.2 + (current_level + 1) * 1.35]
		"auto_drones":
			return "%d → %d drones" % [current_level, current_level + 1]
		"hull_regen":
			return "%d → %d HP" % [100 + current_level * 24, 100 + (current_level + 1) * 24]
	return ""
