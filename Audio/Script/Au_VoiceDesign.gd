extends Node

@export_range(0.01, 60.0, 0.01, "suffix:s")
var loop_delay: float = 0.05

@export_range(0.0, 5.0, 0.01, "suffix:s")
var random_delay_range: float = 0.15

@onready var _voice: AudioStreamPlayer2D = $AS_VO_Speak_Regular
@onready var _repeat_timer: Timer = $RepeatTimer


func _ready() -> void:
	_repeat_timer.timeout.connect(_play_syllable)


func start_voice() -> void:
	if not _repeat_timer.is_stopped():
		return

	var viewport := get_viewport()
	_voice.global_position = (
		viewport.get_canvas_transform().affine_inverse()
		* viewport.get_visible_rect().get_center()
	)
	_play_syllable()


func stop_voice() -> void:
	_repeat_timer.stop()
	_voice.stop()


func _play_syllable() -> void:
	_voice.play()
	_repeat_timer.start(loop_delay + randf_range(0.0, random_delay_range))
