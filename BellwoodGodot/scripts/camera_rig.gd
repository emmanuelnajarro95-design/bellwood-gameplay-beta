extends Camera3D

var target: Node3D
var yaw := 0.0
var pitch := 13.0
var distance := 4.6
var min_pitch := -25.0
var max_pitch := 68.0
var follow_sharpness := 15.0

func set_target(new_target: Node3D) -> void:
	target = new_target
	if target != null:
		yaw = rad_to_deg(target.rotation.y)

func _ready() -> void:
	current = true
	if not OS.has_feature("mobile"):
		Input.mouse_mode = Input.MOUSE_MODE_CAPTURED

func _process(delta: float) -> void:
	if target == null:
		return
	var pitch_radians := deg_to_rad(pitch)
	var offset := Vector3(-sin(deg_to_rad(yaw)) * cos(pitch_radians), sin(pitch_radians), -cos(deg_to_rad(yaw)) * cos(pitch_radians)) * distance
	var focus := target.global_position + Vector3(0.0, 1.45, 0.0)
	var desired := focus + offset
	var query := PhysicsRayQueryParameters3D.create(focus, desired)
	query.exclude = [target.get_rid()]
	var hit := get_world_3d().direct_space_state.intersect_ray(query)
	if not hit.is_empty():
		desired = hit.position + (focus - desired).normalized() * 0.18
	var blend := 1.0 - exp(-follow_sharpness * delta)
	global_position = global_position.lerp(desired, blend)
	look_at(focus, Vector3.UP)

func _unhandled_input(event: InputEvent) -> void:
	if event is InputEventMouseMotion and Input.mouse_mode == Input.MOUSE_MODE_CAPTURED:
		yaw += event.relative.x * 0.0035 * 57.2958
		pitch = clampf(pitch - event.relative.y * 0.0035 * 57.2958, min_pitch, max_pitch)
	elif event is InputEventKey and event.pressed and not event.echo and event.keycode == KEY_ESCAPE:
		Input.mouse_mode = Input.MOUSE_MODE_VISIBLE if Input.mouse_mode == Input.MOUSE_MODE_CAPTURED else Input.MOUSE_MODE_CAPTURED
	elif event is InputEventMouseButton and event.pressed and Input.mouse_mode == Input.MOUSE_MODE_VISIBLE:
		Input.mouse_mode = Input.MOUSE_MODE_CAPTURED

func apply_touch_delta(delta: Vector2) -> void:
	yaw += delta.x * 0.16
	pitch = clampf(pitch - delta.y * 0.13, min_pitch, max_pitch)

func get_yaw_radians() -> float:
	return deg_to_rad(yaw)
