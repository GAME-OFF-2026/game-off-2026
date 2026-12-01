@tool
class_name DynamicMixBus
extends Resource


var _bus_name: StringName = &"Master"


func _get_property_list() -> Array[Dictionary]:
	var bus_names: PackedStringArray = []

	for bus_index: int in range(AudioServer.bus_count):
		bus_names.append(
			AudioServer.get_bus_name(bus_index)
		)

	return [
		{
			"name": "bus_name",
			"type": TYPE_STRING_NAME,
			"hint": PROPERTY_HINT_ENUM,
			"hint_string": ",".join(bus_names),
			"usage": PROPERTY_USAGE_DEFAULT,
		}
	]


func _get(property: StringName) -> Variant:
	if property == &"bus_name":
		return _bus_name

	return null


func _set(
	property: StringName,
	value: Variant
) -> bool:
	if property == &"bus_name":
		_bus_name = StringName(value)
		emit_changed()
		return true

	return false


func GetBusName() -> StringName:
	return _bus_name
