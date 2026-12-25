class_name BlockData
extends RefCounted
## Definições de camadas/blocos voxel em dados puros para fácil balanceamento.
## Ordem de profundidade (layer 0 = topo):
## Terra -> Rocha -> Cobre -> Cristal Neon -> Núcleo Cósmico

const BLOCK_DEFS: Dictionary = {
	"soil": {
		"id": "soil",
		"name": "Terra Compacta",
		"layer": 0,
		"max_hp": 30.0,
		"value": 6,
		"charge": 5.0,
		"color": Color("#4a3a30"),
		"emissive": Color("#1a120d"),
		"emission_energy": 0.1,
		"roughness": 0.9,
		"metallic": 0.05,
	},
	"stone": {
		"id": "stone",
		"name": "Rocha Basáltica",
		"layer": 1,
		"max_hp": 72.0,
		"value": 14,
		"charge": 7.5,
		"color": Color("#384352"),
		"emissive": Color("#131a24"),
		"emission_energy": 0.12,
		"roughness": 0.82,
		"metallic": 0.15,
	},
	"copper": {
		"id": "copper",
		"name": "Veio de Cobre",
		"layer": 2,
		"max_hp": 145.0,
		"value": 30,
		"charge": 11.0,
		"color": Color("#b5653b"),
		"emissive": Color("#ff7b29"),
		"emission_energy": 0.55,
		"roughness": 0.4,
		"metallic": 0.72,
	},
	"crystal": {
		"id": "crystal",
		"name": "Cristal Neon",
		"layer": 3,
		"max_hp": 265.0,
		"value": 65,
		"charge": 16.0,
		"color": Color("#148aa8"),
		"emissive": Color("#06d6f5"),
		"emission_energy": 1.35,
		"roughness": 0.22,
		"metallic": 0.45,
	},
	"core": {
		"id": "core",
		"name": "Núcleo Cósmico",
		"layer": 4,
		"max_hp": 490.0,
		"value": 140,
		"charge": 24.0,
		"color": Color("#7c3a85"),
		"emissive": Color("#f59e0b"),
		"emission_energy": 1.85,
		"roughness": 0.18,
		"metallic": 0.85,
	},
}

const LAYER_ORDER: Array[String] = ["soil", "stone", "copper", "crystal", "core"]


static func get_block_for_depth(depth_index: int, tier: int = 1) -> Dictionary:
	var clamped_idx: int = clampi(depth_index, 0, LAYER_ORDER.size() - 1)
	var base: Dictionary = BLOCK_DEFS[LAYER_ORDER[clamped_idx]].duplicate(true)
	# Escala moderada por tier após derrotar o boss.
	var tier_mult: float = 1.0 + float(maxi(0, tier - 1)) * 0.42
	base["max_hp"] = float(base["max_hp"]) * tier_mult
	base["value"] = int(round(float(base["value"]) * (1.0 + float(maxi(0, tier - 1)) * 0.6)))
	return base


static func pick_random_for_depth(depth_index: int, tier: int = 1, rng: RandomNumberGenerator = null) -> Dictionary:
	var idx: int = clampi(depth_index, 0, LAYER_ORDER.size() - 1)
	var roll: float = rng.randf() if rng != null else randf()
	# Chance pequena de aparecer veio mais raro em camadas vizinhas.
	if roll > 0.86 and idx < LAYER_ORDER.size() - 1:
		idx += 1
	elif roll < 0.08 and idx > 0:
		idx -= 1
	return get_block_for_depth(idx, tier)
