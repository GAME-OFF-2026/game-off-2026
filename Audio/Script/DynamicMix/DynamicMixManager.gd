class_name DynamicMixManager
extends Node


@export_group("Dynamic Mixing")

@export var categories: Array[DynamicMixCategory] = []
@export var states: Array[DynamicMixState] = []


@export_group("Debug")

@export var debug_dynamic_mix: bool = false


## Volume d'origine de chaque bus dans l'Audio Mixer.
## Exemple :
## Music = -6 dB dans le mixer
## State offset = -3 dB
## Résultat = -9 dB
var _base_bus_volumes_db: Dictionary = {}

## Tweens actuellement actifs, indexés par nom de bus.
var _tweens: Dictionary = {}

var _current_state: StringName = &""
var _editor_layout_path: String
var _editor_layout_hash: String


func _ready() -> void:
	_CacheBaseBusVolumes()
	if OS.has_feature("editor"):
		_WatchEditorLayout()


func _WatchEditorLayout() -> void:
	_editor_layout_path = ProjectSettings.get_setting("audio/buses/default_bus_layout")
	if _editor_layout_path.begins_with("uid://"):
		_editor_layout_path = ResourceUID.get_id_path(ResourceUID.text_to_id(_editor_layout_path))
	if not FileAccess.file_exists(_editor_layout_path):
		return

	_editor_layout_hash = FileAccess.get_sha256(_editor_layout_path)
	var timer := Timer.new()
	add_child(timer)
	timer.timeout.connect(_ReloadEditorFaders)
	timer.start(0.25)


func _ReloadEditorFaders() -> void:
	if not FileAccess.file_exists(_editor_layout_path):
		return
	var layout_hash := FileAccess.get_sha256(_editor_layout_path)
	if layout_hash.is_empty() or layout_hash == _editor_layout_hash:
		return

	var layout := ResourceLoader.load(_editor_layout_path, "AudioBusLayout", ResourceLoader.CACHE_MODE_IGNORE) as AudioBusLayout
	if layout == null:
		return
	_editor_layout_hash = layout_hash

	# Apply the saved faders by name without rebuilding the live bus graph.
	for property in layout.get_property_list():
		var key := String(property.name)
		if not key.begins_with("bus/") or not key.ends_with("/name"):
			continue
		var bus_name := StringName(layout.get(key))
		var bus_index := AudioServer.get_bus_index(bus_name)
		if bus_index < 0:
			continue

		var prefix := key.trim_suffix("name")
		var base_db := float(layout.get(prefix + "volume_db"))
		if _base_bus_volumes_db.has(bus_name):
			var offset_db := AudioServer.get_bus_volume_db(bus_index) - float(_base_bus_volumes_db[bus_name])
			_base_bus_volumes_db[bus_name] = base_db
			base_db += offset_db
		AudioServer.set_bus_volume_db(bus_index, base_db)
		AudioServer.set_bus_mute(bus_index, bool(layout.get(prefix + "mute")))
		AudioServer.set_bus_solo(bus_index, bool(layout.get(prefix + "solo")))
		AudioServer.set_bus_bypass_effects(bus_index, bool(layout.get(prefix + "bypass_fx")))


func SetState(
	state_name: StringName
) -> void:
	var state: DynamicMixState = _GetState(
		state_name
	)

	if state == null:
		push_warning(
			"DynamicMixManager : état introuvable : %s"
			% state_name
		)
		return

	_current_state = state_name

	if debug_dynamic_mix:
		print("")
		print("========== DYNAMIC MIX ==========")
		print("STATE : ", state_name)
		print(
			"TRANSITION : ",
			state.transition_duration,
			" sec"
		)

	# On construit la liste des offsets de cet état.
	#
	# Exemple :
	# Music -> -3 dB
	# Ambience -> -6 dB
	var state_offsets: Dictionary = {}

	for value: DynamicMixValue in state.values:
		if value == null:
			continue

		if value.category_name.is_empty():
			continue

		state_offsets[value.category_name] = (
			value.volume_offset_db
		)

	# On parcourt TOUTES les catégories.
	#
	# Si une catégorie n'est pas renseignée dans l'état,
	# son offset est automatiquement 0 dB.
	#
	# Elle revient donc à son mix de base.
	for category: DynamicMixCategory in categories:
		if category == null:
			continue

		if category.name.is_empty():
			continue

		var volume_offset_db: float = state_offsets.get(
			category.name,
			0.0
		)

		_ApplyCategory(
			category,
			volume_offset_db,
			state.transition_duration
		)

	if debug_dynamic_mix:
		print("=================================")


func _ApplyCategory(
	category: DynamicMixCategory,
	volume_offset_db: float,
	transition_duration: float
) -> void:
	if debug_dynamic_mix:
		print(
			"CATEGORY : ",
			category.name,
			" | OFFSET : ",
			volume_offset_db,
			" dB"
		)

	for dynamic_bus: DynamicMixBus in category.buses:
		if dynamic_bus == null:
			continue

		var bus_name: StringName = (
			dynamic_bus.GetBusName()
		)

		_ApplyBusVolume(
			bus_name,
			volume_offset_db,
			transition_duration
		)


func _ApplyBusVolume(
	bus_name: StringName,
	volume_offset_db: float,
	transition_duration: float
) -> void:
	var bus_index: int = AudioServer.get_bus_index(
		String(bus_name)
	)

	if bus_index == -1:
		push_warning(
			"DynamicMixManager : bus introuvable : %s"
			% bus_name
		)
		return

	# Si jamais le bus n'avait pas été trouvé au _ready,
	# on mémorise son volume actuel comme volume de base.
	if not _base_bus_volumes_db.has(bus_name):
		_base_bus_volumes_db[bus_name] = (
			AudioServer.get_bus_volume_db(
				bus_index
			)
		)

	var base_volume_db: float = (
		_base_bus_volumes_db[bus_name]
	)

	# IMPORTANT :
	# le volume de l'état est RELATIF au mix de base.
	var target_volume_db: float = (
		base_volume_db
		+ volume_offset_db
	)

	var current_volume_db: float = (
		AudioServer.get_bus_volume_db(
			bus_index
		)
	)

	_KillTween(bus_name)

	if debug_dynamic_mix:
		print(
			"    BUS : ",
			bus_name,
			" | BASE : ",
			base_volume_db,
			" dB",
			" | OFFSET : ",
			volume_offset_db,
			" dB",
			" | RESULTAT : ",
			target_volume_db,
			" dB"
		)

	if transition_duration <= 0.0:
		AudioServer.set_bus_volume_db(
			bus_index,
			target_volume_db
		)
		return

	var tween: Tween = create_tween()

	_tweens[bus_name] = tween

	tween.tween_method(
		func(offset_db: float) -> void:
			var live_bus_index := AudioServer.get_bus_index(bus_name)
			if live_bus_index >= 0:
				AudioServer.set_bus_volume_db(live_bus_index, float(_base_bus_volumes_db[bus_name]) + offset_db),
		current_volume_db - base_volume_db,
		volume_offset_db,
		transition_duration
	)

	tween.finished.connect(
		func() -> void:
			_tweens.erase(bus_name)
	)


func _CacheBaseBusVolumes() -> void:
	_base_bus_volumes_db.clear()

	for category: DynamicMixCategory in categories:
		if category == null:
			continue

		for dynamic_bus: DynamicMixBus in category.buses:
			if dynamic_bus == null:
				continue

			var bus_name: StringName = (
				dynamic_bus.GetBusName()
			)

			# Évite de mémoriser deux fois le même bus
			# s'il apparaît dans plusieurs catégories.
			if _base_bus_volumes_db.has(
				bus_name
			):
				continue

			var bus_index: int = (
				AudioServer.get_bus_index(
					String(bus_name)
				)
			)

			if bus_index == -1:
				push_warning(
					"DynamicMixManager : bus introuvable : %s"
					% bus_name
				)
				continue

			var base_volume_db: float = (
				AudioServer.get_bus_volume_db(
					bus_index
				)
			)

			_base_bus_volumes_db[bus_name] = (
				base_volume_db
			)

			if debug_dynamic_mix:
				print(
					"DYNAMIC MIX BASE | ",
					bus_name,
					" = ",
					base_volume_db,
					" dB"
				)


func RefreshBaseBusVolumes() -> void:
	# À utiliser uniquement si tu modifies volontairement
	# le mix de base pendant le jeu et que tu veux que
	# les nouvelles valeurs deviennent la nouvelle référence.
	_CacheBaseBusVolumes()


func ResetToBaseMix(
	transition_duration: float = 1.0
) -> void:
	_current_state = &""

	for category: DynamicMixCategory in categories:
		if category == null:
			continue

		_ApplyCategory(
			category,
			0.0,
			transition_duration
		)


func _GetState(
	state_name: StringName
) -> DynamicMixState:
	for state: DynamicMixState in states:
		if state == null:
			continue

		if state.name == state_name:
			return state

	return null


func _GetCategory(
	category_name: StringName
) -> DynamicMixCategory:
	for category: DynamicMixCategory in categories:
		if category == null:
			continue

		if category.name == category_name:
			return category

	return null


func _KillTween(
	bus_name: StringName
) -> void:
	var tween := _tweens.get(
		bus_name
	) as Tween

	if tween != null and tween.is_valid():
		tween.kill()

	_tweens.erase(bus_name)


func GetCurrentState() -> StringName:
	return _current_state
