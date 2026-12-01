class_name DynamicMixState
extends Resource


@export var name: StringName = &""

@export_range(
	0.0,
	10.0,
	0.05,
	"suffix:s"
)
var transition_duration: float = 1.0

@export var values: Array[DynamicMixValue] = []
