class_name GameUI
extends CanvasLayer
## HUD minimalista: tela de entrada imediata (PLAY sobre a cena 3D viva),
## barra de vida do boss no topo, números flutuantes projetados, painel de upgrades (U / TAB),
## botão de invocar boss e reset de save.

signal play_pressed
signal summon_boss_pressed
signal upgrade_purchased(upgrade_id: String)
signal reset_save_pressed

var _camera_ref: Camera3D

var _title_overlay: Control
var _hud_root: Control
var _ore_label: Label
var _tier_label: Label
var _hp_bar: ProgressBar
var _dash_bar: ProgressBar
var _charge_bar: ProgressBar
var _summon_btn: Button
var _boss_panel: Control
var _boss_bar: ProgressBar
var _boss_label: Label
var _upgrade_panel: Control
var _upgrade_list: VBoxContainer
var _floating_root: Control
var _floating_items: Array[Dictionary] = []


func _ready() -> void:
	layer = 10
	_build_ui()
	SaveManager.data_changed.connect(_refresh_all)
	_refresh_all()


func set_camera_ref(camera: Camera3D) -> void:
	_camera_ref = camera


func show_title_mode() -> void:
	_title_overlay.visible = true
	_hud_root.visible = false
	_upgrade_panel.visible = false


func show_play_mode() -> void:
	_title_overlay.visible = false
	_hud_root.visible = true
	_refresh_all()


func toggle_upgrades() -> void:
	if not _hud_root.visible:
		return
	_upgrade_panel.visible = not _upgrade_panel.visible
	if _upgrade_panel.visible:
		_refresh_upgrades()


func is_upgrades_open() -> bool:
	return _upgrade_panel.visible


func update_player_hp(current_hp: float, max_hp: float) -> void:
	_hp_bar.max_value = max_hp
	_hp_bar.value = current_hp


func update_dash_ratio(ratio: float) -> void:
	_dash_bar.value = ratio * 100.0


func update_boss_bar(visible_flag: bool, current_hp: float = 0.0, max_hp: float = 100.0, tier: int = 1) -> void:
	_boss_panel.visible = visible_flag
	if visible_flag:
		_boss_bar.max_value = maxf(1.0, max_hp)
		_boss_bar.value = current_hp
		_boss_label.text = "GUARDIÃO GEOMÉTRICO · TIER %d" % tier


func spawn_floating_number(world_pos: Vector3, text: String, color: Color) -> void:
	if _camera_ref == null or _floating_items.size() > 32:
		return
	var lbl := Label.new()
	lbl.text = text
	lbl.add_theme_color_override("font_color", color)
	lbl.add_theme_font_size_override("font_size", 18)
	_floating_root.add_child(lbl)
	_floating_items.append({
		"node": lbl,
		"pos": world_pos,
		"vel": Vector3(randf_range(-0.4, 0.4), 1.9, 0.0),
		"life": 0.65,
		"max_life": 0.65,
	})


func _process(delta: float) -> void:
	for i: int in range(_floating_items.size() - 1, -1, -1):
		var item: Dictionary = _floating_items[i]
		var life: float = float(item["life"]) - delta
		item["life"] = life
		var lbl: Label = item["node"]
		if life <= 0.0:
			lbl.queue_free()
			_floating_items.remove_at(i)
			continue
		var pos: Vector3 = (item["pos"] as Vector3) + (item["vel"] as Vector3) * delta
		item["pos"] = pos
		if _camera_ref != null and not _camera_ref.is_position_behind(pos):
			lbl.visible = true
			var sp: Vector2 = _camera_ref.unproject_position(pos)
			lbl.position = sp - Vector2(20.0, 12.0)
			lbl.modulate.a = clampf(life / float(item["max_life"]), 0.0, 1.0)
		else:
			lbl.visible = false


func _build_ui() -> void:
	_floating_root = Control.new()
	_floating_root.set_anchors_preset(Control.PRESET_FULL_RECT)
	_floating_root.mouse_filter = Control.MOUSE_FILTER_IGNORE
	add_child(_floating_root)

	# --- TELA INICIAL (PLAY direto sobre a cena 3D viva) ---
	_title_overlay = Control.new()
	_title_overlay.set_anchors_preset(Control.PRESET_FULL_RECT)
	add_child(_title_overlay)

	var title_box := VBoxContainer.new()
	title_box.set_anchors_preset(Control.PRESET_CENTER)
	title_box.offset_left = -220
	title_box.offset_right = 220
	title_box.offset_top = -90
	title_box.offset_bottom = 90
	title_box.alignment = BoxContainer.ALIGNMENT_CENTER
	title_box.add_theme_constant_override("separation", 18)
	_title_overlay.add_child(title_box)

	var title_lbl := Label.new()
	title_lbl.text = "CORE BREAKER 3D"
	title_lbl.horizontal_alignment = HORIZONTAL_ALIGNMENT_CENTER
	title_lbl.add_theme_font_size_override("font_size", 42)
	title_lbl.add_theme_color_override("font_color", Color("#f8fafc"))
	title_box.add_child(title_lbl)

	var play_btn := Button.new()
	play_btn.text = "PLAY"
	play_btn.custom_minimum_size = Vector2(200, 56)
	play_btn.size_flags_horizontal = Control.SIZE_SHRINK_CENTER
	play_btn.add_theme_font_size_override("font_size", 22)
	play_btn.pressed.connect(func() -> void: play_pressed.emit())
	title_box.add_child(play_btn)

	# --- HUD PRINCIPAL ---
	_hud_root = Control.new()
	_hud_root.set_anchors_preset(Control.PRESET_FULL_RECT)
	_hud_root.mouse_filter = Control.MOUSE_FILTER_IGNORE
	_hud_root.visible = false
	add_child(_hud_root)

	# Superior esquerdo: Minérios e Tier.
	var top_left := PanelContainer.new()
	top_left.position = Vector2(18, 18)
	_hud_root.add_child(top_left)
	var tl_vbox := VBoxContainer.new()
	tl_vbox.add_theme_constant_override("separation", 4)
	top_left.add_child(tl_vbox)
	_ore_label = Label.new()
	_ore_label.add_theme_font_size_override("font_size", 22)
	_ore_label.add_theme_color_override("font_color", Color("#f59e0b"))
	tl_vbox.add_child(_ore_label)
	_tier_label = Label.new()
	_tier_label.add_theme_font_size_override("font_size", 13)
	_tier_label.add_theme_color_override("font_color", Color("#94a3b8"))
	tl_vbox.add_child(_tier_label)

	# Topo central: Barra do Boss.
	_boss_panel = PanelContainer.new()
	_boss_panel.set_anchors_preset(Control.PRESET_CENTER_TOP)
	_boss_panel.offset_left = -220
	_boss_panel.offset_right = 220
	_boss_panel.offset_top = 18
	_boss_panel.offset_bottom = 70
	_boss_panel.visible = false
	_hud_root.add_child(_boss_panel)
	var boss_vbox := VBoxContainer.new()
	_boss_panel.add_child(boss_vbox)
	_boss_label = Label.new()
	_boss_label.horizontal_alignment = HORIZONTAL_ALIGNMENT_CENTER
	_boss_label.add_theme_color_override("font_color", Color("#fb7185"))
	boss_vbox.add_child(_boss_label)
	_boss_bar = ProgressBar.new()
	_boss_bar.show_percentage = false
	_boss_bar.custom_minimum_size = Vector2(0, 14)
	boss_vbox.add_child(_boss_bar)

	# Inferior esquerdo: Vida e Dash.
	var bottom_left := PanelContainer.new()
	bottom_left.set_anchors_preset(Control.PRESET_BOTTOM_LEFT)
	bottom_left.offset_left = 18
	bottom_left.offset_top = -92
	bottom_left.offset_right = 260
	bottom_left.offset_bottom = -18
	_hud_root.add_child(bottom_left)
	var bl_vbox := VBoxContainer.new()
	bottom_left.add_child(bl_vbox)
	var hp_lbl := Label.new()
	hp_lbl.text = "INTEGRIDADE"
	hp_lbl.add_theme_font_size_override("font_size", 11)
	bl_vbox.add_child(hp_lbl)
	_hp_bar = ProgressBar.new()
	_hp_bar.value = 100.0
	_hp_bar.show_percentage = false
	_hp_bar.custom_minimum_size = Vector2(0, 12)
	bl_vbox.add_child(_hp_bar)
	var dash_lbl := Label.new()
	dash_lbl.text = "DASH (ESPAÇO)"
	dash_lbl.add_theme_font_size_override("font_size", 11)
	bl_vbox.add_child(dash_lbl)
	_dash_bar = ProgressBar.new()
	_dash_bar.value = 100.0
	_dash_bar.show_percentage = false
	_dash_bar.custom_minimum_size = Vector2(0, 8)
	bl_vbox.add_child(_dash_bar)

	# Inferior direito: Carga do Boss + botões rápidos.
	var bottom_right := PanelContainer.new()
	bottom_right.set_anchors_preset(Control.PRESET_BOTTOM_RIGHT)
	bottom_right.offset_left = -280
	bottom_right.offset_top = -124
	bottom_right.offset_right = -18
	bottom_right.offset_bottom = -18
	_hud_root.add_child(bottom_right)
	var br_vbox := VBoxContainer.new()
	br_vbox.add_theme_constant_override("separation", 6)
	bottom_right.add_child(br_vbox)
	var charge_lbl := Label.new()
	charge_lbl.text = "CARGA DO GUARDIÃO"
	charge_lbl.add_theme_font_size_override("font_size", 11)
	br_vbox.add_child(charge_lbl)
	_charge_bar = ProgressBar.new()
	_charge_bar.max_value = 100.0
	_charge_bar.show_percentage = false
	_charge_bar.custom_minimum_size = Vector2(0, 10)
	br_vbox.add_child(_charge_bar)

	var btn_row := HBoxContainer.new()
	btn_row.add_theme_constant_override("separation", 8)
	br_vbox.add_child(btn_row)
	_summon_btn = Button.new()
	_summon_btn.text = "INVOCAR BOSS"
	_summon_btn.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	_summon_btn.pressed.connect(func() -> void: summon_boss_pressed.emit())
	btn_row.add_child(_summon_btn)

	var upg_btn := Button.new()
	upg_btn.text = "UPGRADES (U)"
	upg_btn.pressed.connect(toggle_upgrades)
	btn_row.add_child(upg_btn)

	# --- PAINEL DE UPGRADES ---
	_upgrade_panel = PanelContainer.new()
	_upgrade_panel.set_anchors_preset(Control.PRESET_CENTER)
	_upgrade_panel.offset_left = -260
	_upgrade_panel.offset_right = 260
	_upgrade_panel.offset_top = -240
	_upgrade_panel.offset_bottom = 240
	_upgrade_panel.visible = false
	_hud_root.add_child(_upgrade_panel)

	var up_outer := VBoxContainer.new()
	up_outer.add_theme_constant_override("separation", 10)
	_upgrade_panel.add_child(up_outer)

	var header := HBoxContainer.new()
	up_outer.add_child(header)
	var up_title := Label.new()
	up_title.text = "UPGRADES PERMANENTES"
	up_title.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	up_title.add_theme_font_size_override("font_size", 18)
	header.add_child(up_title)
	var close_btn := Button.new()
	close_btn.text = "Fechar"
	close_btn.pressed.connect(toggle_upgrades)
	header.add_child(close_btn)

	_upgrade_list = VBoxContainer.new()
	_upgrade_list.add_theme_constant_override("separation", 8)
	up_outer.add_child(_upgrade_list)

	var reset_btn := Button.new()
	reset_btn.text = "Resetar Save"
	reset_btn.pressed.connect(func() -> void: reset_save_pressed.emit())
	up_outer.add_child(reset_btn)


func _refresh_all() -> void:
	_ore_label.text = "%d Minério" % SaveManager.ore
	_tier_label.text = "Tier %d · x%.2f mult." % [SaveManager.boss_tier, SaveManager.boss_multiplier]
	_charge_bar.value = SaveManager.boss_charge
	_summon_btn.disabled = SaveManager.boss_charge < 100.0
	if _upgrade_panel.visible:
		_refresh_upgrades()


func _refresh_upgrades() -> void:
	for child: Node in _upgrade_list.get_children():
		child.queue_free()

	for id: String in UpgradeData.UPGRADE_ORDER:
		var def: Dictionary = UpgradeData.UPGRADES[id]
		var lv: int = SaveManager.get_upgrade_level(id)
		var cost: int = UpgradeData.get_cost(id, lv)
		var row := HBoxContainer.new()
		row.add_theme_constant_override("separation", 10)
		_upgrade_list.add_child(row)

		var info := VBoxContainer.new()
		info.size_flags_horizontal = Control.SIZE_EXPAND_FILL
		row.add_child(info)

		var name_lbl := Label.new()
		name_lbl.text = "%s (Nv. %d/%d)" % [str(def["name"]), lv, int(def["max_level"])]
		info.add_child(name_lbl)

		var preview_lbl := Label.new()
		preview_lbl.text = str(def["desc"]) if cost < 0 else UpgradeData.format_effect_preview(id, lv)
		preview_lbl.add_theme_font_size_override("font_size", 12)
		preview_lbl.add_theme_color_override("font_color", Color("#94a3b8"))
		info.add_child(preview_lbl)

		var buy_btn := Button.new()
		buy_btn.custom_minimum_size = Vector2(110, 38)
		if cost < 0:
			buy_btn.text = "MÁX"
			buy_btn.disabled = true
		else:
			buy_btn.text = "%d" % cost
			buy_btn.disabled = not SaveManager.can_buy_upgrade(id)
			buy_btn.pressed.connect(func() -> void:
				if SaveManager.buy_upgrade(id):
					AudioManager.play_upgrade()
					upgrade_purchased.emit(id)
			)
		row.add_child(buy_btn)
