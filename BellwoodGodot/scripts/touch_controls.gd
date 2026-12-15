extends Control

var player: CharacterBody3D
var camera_rig: Camera3D
var joystick_id := -1
var camera_id := -1
var joystick_origin := Vector2.ZERO
var joystick_value := Vector2.ZERO
var roles: Dictionary = {}

func configure(target_player: CharacterBody3D, target_camera: Camera3D) -> void:
	player = target_player
	camera_rig = target_camera

func _draw() -> void:
	if not (OS.has_feature("mobile") or DisplayServer.is_touchscreen_available()):
		return
	var screen := get_viewport_rect().size
	var base := Vector2(112.0, screen.y - 112.0) if joystick_id == -1 else joystick_origin
	var knob := base + Vector2(joystick_value.x, -joystick_value.y) * 42.0
	draw_circle(base, 66.0, Color(0.05, 0.05, 0.05, 0.35))
	draw_circle(knob, 28.0, Color(0.28, 0.75, 0.28, 0.65))
	_draw_button(Vector2(screen.x - 105.0, screen.y - 150.0), "SALTAR", Color(0.10, 0.48, 0.18, 0.78))
	_draw_button(Vector2(screen.x - 205.0, screen.y - 92.0), "CORRER", Color(0.12, 0.24, 0.48, 0.78))
	_draw_button(Vector2(screen.x - 105.0, screen.y - 255.0), "OMNI", Color(0.04, 0.58, 0.22, 0.85))

func _draw_button(center: Vector2, label: String, color: Color) -> void:
	draw_circle(center, 43.0, color)
	var font := ThemeDB.fallback_font
	var width := font.get_string_size(label, HORIZONTAL_ALIGNMENT_LEFT, -1, 15).x
	draw_string(font, center + Vector2(-width * 0.5, 5.0), label, HORIZONTAL_ALIGNMENT_LEFT, -1, 15, Color.WHITE)

func _input(event: InputEvent) -> void:
	if not (OS.has_feature("mobile") or DisplayServer.is_touchscreen_available()):
		return
	if event is InputEventScreenTouch:
		if event.pressed:
			_start_touch(event.index, event.position)
		else:
			_end_touch(event.index)
	elif event is InputEventScreenDrag:
		if event.index == joystick_id:
			var stick_delta: Vector2 = (event.position - joystick_origin) / 68.0
			joystick_value = Vector2(stick_delta.x, -stick_delta.y).limit_length(1.0)
			player.call("set_mobile_move", joystick_value)
			queue_redraw()
		elif event.index == camera_id:
			camera_rig.call("apply_touch_delta", event.relative)

func _start_touch(index: int, position: Vector2) -> void:
	var screen := get_viewport_rect().size
	if position.distance_to(Vector2(screen.x - 105.0, screen.y - 150.0)) <= 43.0:
		roles[index] = "jump"
		player.call("request_jump")
		return
	if position.distance_to(Vector2(screen.x - 105.0, screen.y - 255.0)) <= 43.0:
		roles[index] = "omni"
		player.call("request_omnitrix")
		return
	if position.distance_to(Vector2(screen.x - 205.0, screen.y - 92.0)) <= 43.0:
		roles[index] = "run"
		player.call("set_mobile_run", true)
		return
	if position.x < screen.x * 0.46 and joystick_id == -1:
		joystick_id = index
		joystick_origin = position
		joystick_value = Vector2.ZERO
	elif position.x >= screen.x * 0.46 and camera_id == -1:
		camera_id = index
	queue_redraw()

func _end_touch(index: int) -> void:
	if roles.has(index):
		if roles[index] == "run":
			player.call("set_mobile_run", false)
		roles.erase(index)
	if index == joystick_id:
		joystick_id = -1
		joystick_value = Vector2.ZERO
		player.call("set_mobile_move", Vector2.ZERO)
	if index == camera_id:
		camera_id = -1
	queue_redraw()
