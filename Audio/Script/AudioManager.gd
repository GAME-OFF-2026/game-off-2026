extends Node

const FADE_OUT_SECONDS := 0.45

## Glisse les AudioStream ici. Utilise leur nom de ressource ou leur nom de fichier sans extension.
@export var sounds: Array[AudioStream] = []

var _players: Dictionary[StringName, AudioStreamPlayer2D] = {}
var _fade_outs: Dictionary[StringName, Dictionary] = {}


func _ready() -> void:
	for node in find_children("*", "AudioStreamPlayer2D", true, false):
		var player := node as AudioStreamPlayer2D
		_register_player(player.name, player)

	for stream in sounds:
		if stream == null:
			continue

		var sound_name := StringName(stream.resource_name)
		if sound_name.is_empty() and not stream.is_built_in():
			sound_name = StringName(stream.resource_path.get_file().get_basename())
		if sound_name.is_empty():
			push_warning("AudioScene : donne un nom à la ressource audio intégrée.")
			continue
		if _players.has(sound_name):
			push_warning("AudioScene : nom de son en double : %s." % sound_name)
			continue

		var player := AudioStreamPlayer2D.new()
		player.stream = stream
		player.attenuation = 0.0
		player.max_distance = 1000000.0
		player.panning_strength = 0.0
		player.area_mask = 0
		add_child(player)
		_register_player(sound_name, player)


func _register_player(sound_name: StringName, player: AudioStreamPlayer2D) -> void:
	if _players.has(sound_name):
		push_warning("AudioScene : nom de son en double : %s." % sound_name)
		return
	_players[sound_name] = player


func play_sound(sound_name: StringName, world_position: Variant = null) -> void:
	var player := _players.get(sound_name) as AudioStreamPlayer2D
	if player == null:
		push_warning("AudioScene : son introuvable : %s." % sound_name)
		return
	if player.stream == null:
		return

	_cancel_fade_out(sound_name, player)
	if world_position is Vector2:
		player.global_position = world_position

	var start_position := 0.0
	if String(sound_name).ends_with("_LP"):
		start_position = randf() * player.stream.get_length()
	player.play(start_position)


func stop_sound(sound_name: StringName) -> void:
	var player := _players.get(sound_name) as AudioStreamPlayer2D
	if player == null or not player.playing or _fade_outs.has(sound_name):
		return

	var original_volume := player.volume_db
	var fade := create_tween().set_pause_mode(Tween.TWEEN_PAUSE_PROCESS)
	_fade_outs[sound_name] = {"tween": fade, "volume_db": original_volume}
	fade.tween_property(player, "volume_linear", 0.0, FADE_OUT_SECONDS)
	fade.tween_callback(func() -> void:
		player.stop()
		player.volume_db = original_volume
		_fade_outs.erase(sound_name)
	)


func _cancel_fade_out(sound_name: StringName, player: AudioStreamPlayer2D) -> void:
	if not _fade_outs.has(sound_name):
		return

	var fade := _fade_outs[sound_name]
	fade.tween.kill()
	player.volume_db = fade.volume_db
	_fade_outs.erase(sound_name)


func follow_loop(sound_name: StringName, world_position: Vector2) -> void:
	var player := _players.get(sound_name) as AudioStreamPlayer2D
	if player == null:
		return
	player.global_position = world_position
	if player.playing:
		_cancel_fade_out(sound_name, player)
	else:
		play_sound(sound_name, world_position)
