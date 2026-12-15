extends CharacterBody3D

const WALK_SPEED := 4.2
const RUN_SPEED := 7.2
const ROTATION_SPEED := 14.0
const JUMP_HEIGHT := 1.45
const GRAVITY := -22.0

var camera_rig: Camera3D
var mobile_move := Vector2.ZERO
var mobile_run := false
var jump_requested := false
var omni_requested := false
var keyboard_jump := false
var keyboard_omni := false
var planar_velocity := Vector3.ZERO
var running := false
var was_grounded := false
var body_pivot: Node3D
var head_pivot: Node3D
var left_arm: Node3D
var right_arm: Node3D
var left_forearm: Node3D
var right_forearm: Node3D
var left_leg: Node3D
var right_leg: Node3D
var landing_pulse := 0.0
var activation_pulse := 0.0
var jump_pulse := 0.0

func _input(event: InputEvent) -> void:
	if event is InputEventKey and event.pressed and not event.echo:
		if event.keycode == KEY_SPACE:
			keyboard_jump = true
		elif event.keycode == KEY_Q:
			keyboard_omni = true

func _ready() -> void:
	floor_snap_length = 0.25
	floor_max_angle = deg_to_rad(48.0)
	_build_collision()
	_build_hero()
	was_grounded = is_on_floor()

func _material(color: Color, glow: bool = false) -> StandardMaterial3D:
	var material := StandardMaterial3D.new()
	material.albedo_color = color
	material.roughness = 0.72
	if glow:
		material.emission_enabled = true
		material.emission = color
		material.emission_energy_multiplier = 1.6
	return material

func _group(label: String, parent: Node3D, local_position: Vector3) -> Node3D:
	var node := Node3D.new()
	node.name = label
	node.position = local_position
	parent.add_child(node)
	return node

func _part(label: String, parent: Node3D, mesh: Mesh, local_position: Vector3, material: Material, scale: Vector3 = Vector3.ONE, local_rotation: Vector3 = Vector3.ZERO) -> void:
	var node := MeshInstance3D.new()
	node.name = label
	node.mesh = mesh
	node.position = local_position
	node.scale = scale
	node.rotation = local_rotation
	node.material_override = material
	parent.add_child(node)

func _box(label: String, parent: Node3D, local_position: Vector3, dimensions: Vector3, material: Material) -> void:
	var mesh := BoxMesh.new()
	mesh.size = dimensions
	_part(label, parent, mesh, local_position, material)

func _sphere(label: String, parent: Node3D, local_position: Vector3, dimensions: Vector3, material: Material) -> void:
	_part(label, parent, SphereMesh.new(), local_position, material, dimensions)

func _capsule(label: String, parent: Node3D, local_position: Vector3, radius: float, height: float, material: Material, scale: Vector3 = Vector3.ONE) -> void:
	var mesh := CapsuleMesh.new()
	mesh.radius = radius
	mesh.height = height
	_part(label, parent, mesh, local_position, material, scale)

func _cylinder(label: String, parent: Node3D, local_position: Vector3, radius: float, height: float, material: Material, local_rotation: Vector3 = Vector3.ZERO) -> void:
	var mesh := CylinderMesh.new()
	mesh.top_radius = radius
	mesh.bottom_radius = radius
	mesh.height = height
	_part(label, parent, mesh, local_position, material, Vector3.ONE, local_rotation)

func _build_collision() -> void:
	var collision := CollisionShape3D.new()
	var shape := CapsuleShape3D.new()
	shape.radius = 0.29
	shape.height = 1.85
	collision.shape = shape
	collision.position.y = 0.925
	add_child(collision)

func _build_hero() -> void:
	var skin := _material(Color(0.78, 0.55, 0.39))
	var hair := _material(Color(0.18, 0.11, 0.07))
	var black := _material(Color(0.045, 0.055, 0.065))
	var green := _material(Color(0.08, 0.43, 0.16))
	var pants := _material(Color(0.10, 0.13, 0.17))
	var white := _material(Color(0.84, 0.88, 0.86))
	var omni := _material(Color(0.05, 0.95, 0.25), true)
	body_pivot = _group("BodyPivot", self, Vector3(0.0, 0.99, 0.0))
	_capsule("Torso", body_pivot, Vector3(0.0, 0.02, 0.0), 0.29, 1.04, green, Vector3(1.0, 0.5, 0.52))
	_box("Inner shirt", body_pivot, Vector3(0.0, 0.03, 0.158), Vector3(0.23, 0.55, 0.035), black)
	_box("Belt", body_pivot, Vector3(0.0, -0.36, 0.0), Vector3(0.48, 0.09, 0.29), black)
	head_pivot = _group("Head", body_pivot, Vector3(0.0, 0.67, 0.0))
	_sphere("Face", head_pivot, Vector3.ZERO, Vector3(0.30, 0.37, 0.29), skin)
	_sphere("Hair cap", head_pivot, Vector3(0.0, 0.15, 0.0), Vector3(0.32, 0.22, 0.31), hair)
	_box("Hair fringe", head_pivot, Vector3(0.0, 0.10, 0.23), Vector3(0.28, 0.10, 0.10), hair)
	_sphere("Left eye", head_pivot, Vector3(-0.075, 0.015, 0.255), Vector3(0.045, 0.035, 0.018), black)
	_sphere("Right eye", head_pivot, Vector3(0.075, 0.015, 0.255), Vector3(0.045, 0.035, 0.018), black)
	left_arm = _group("LeftArmPivot", body_pivot, Vector3(-0.37, 0.37, 0.0))
	_capsule("Left upper arm", left_arm, Vector3(0.0, -0.22, 0.0), 0.075, 0.56, green)
	left_forearm = _group("LeftForearm", left_arm, Vector3(0.0, -0.40, 0.0))
	_capsule("Left forearm", left_forearm, Vector3(0.0, -0.18, 0.0), 0.06, 0.50, skin)
	_sphere("Left hand", left_forearm, Vector3(0.0, -0.39, 0.0), Vector3(0.14, 0.13, 0.12), skin)
	_box("Omnitrix strap", left_forearm, Vector3(0.0, -0.04, 0.0), Vector3(0.17, 0.11, 0.15), black)
	_cylinder("Omnitrix face", left_forearm, Vector3(0.0, -0.04, 0.085), 0.085, 0.025, omni, Vector3(deg_to_rad(90.0), 0.0, 0.0))
	right_arm = _group("RightArmPivot", body_pivot, Vector3(0.37, 0.37, 0.0))
	_capsule("Right upper arm", right_arm, Vector3(0.0, -0.22, 0.0), 0.075, 0.56, green)
	right_forearm = _group("RightForearm", right_arm, Vector3(0.0, -0.40, 0.0))
	_capsule("Right forearm", right_forearm, Vector3(0.0, -0.18, 0.0), 0.06, 0.50, skin)
	_sphere("Right hand", right_forearm, Vector3(0.0, -0.39, 0.0), Vector3(0.14, 0.13, 0.12), skin)
	left_leg = _group("LeftLegPivot", body_pivot, Vector3(-0.16, -0.05, 0.0))
	_capsule("Left thigh", left_leg, Vector3(0.0, -0.22, 0.0), 0.085, 0.48, pants)
	_capsule("Left lower leg", left_leg, Vector3(0.0, -0.62, 0.0), 0.065, 0.60, pants)
	_box("Left shoe", left_leg, Vector3(0.0, -0.95, 0.08), Vector3(0.25, 0.13, 0.39), white)
	right_leg = _group("RightLegPivot", body_pivot, Vector3(0.16, -0.05, 0.0))
	_capsule("Right thigh", right_leg, Vector3(0.0, -0.22, 0.0), 0.085, 0.48, pants)
	_capsule("Right lower leg", right_leg, Vector3(0.0, -0.62, 0.0), 0.065, 0.60, pants)
	_box("Right shoe", right_leg, Vector3(0.0, -0.95, 0.08), Vector3(0.25, 0.13, 0.39), white)

func set_camera(reference: Camera3D) -> void:
	camera_rig = reference

func set_mobile_move(value: Vector2) -> void:
	mobile_move = value.limit_length(1.0)

func set_mobile_run(held: bool) -> void:
	mobile_run = held

func request_jump() -> void:
	jump_requested = true

func request_omnitrix() -> void:
	omni_requested = true

func _physics_process(delta: float) -> void:
	var input_vector := mobile_move
	if input_vector.length_squared() < 0.001:
		input_vector = Vector2(float(Input.is_physical_key_pressed(KEY_D)) - float(Input.is_physical_key_pressed(KEY_A)), float(Input.is_physical_key_pressed(KEY_W)) - float(Input.is_physical_key_pressed(KEY_S)))
	input_vector = input_vector.limit_length(1.0)
	var yaw := rotation.y
	if camera_rig != null:
		yaw = float(camera_rig.call("get_yaw_radians"))
	var forward := Vector3(sin(yaw), 0.0, cos(yaw))
	var right := Vector3(cos(yaw), 0.0, -sin(yaw))
	var direction := (right * input_vector.x + forward * input_vector.y).limit_length(1.0)
	running = (Input.is_physical_key_pressed(KEY_SHIFT) or mobile_run) and direction.length_squared() > 0.01
	planar_velocity = direction * (RUN_SPEED if running else WALK_SPEED)
	velocity.x = planar_velocity.x
	velocity.z = planar_velocity.z
	if direction.length_squared() > 0.001:
		rotation.y = lerp_angle(rotation.y, atan2(direction.x, direction.z), 1.0 - exp(-ROTATION_SPEED * delta))
	if is_on_floor() and velocity.y < 0.0:
		velocity.y = -2.0
	if is_on_floor() and (jump_requested or keyboard_jump):
		velocity.y = sqrt(JUMP_HEIGHT * -2.0 * GRAVITY)
		jump_pulse = 1.0
	jump_requested = false
	keyboard_jump = false
	velocity.y += GRAVITY * delta
	move_and_slide()
	if omni_requested or keyboard_omni:
		activation_pulse = 1.0
	omni_requested = false
	keyboard_omni = false
	if not was_grounded and is_on_floor():
		landing_pulse = 1.0
	was_grounded = is_on_floor()

func _process(delta: float) -> void:
	var grounded := is_on_floor()
	var gait := clampf(planar_velocity.length() / RUN_SPEED, 0.0, 1.0)
	var cycle_speed := 12.5 if running else 8.2
	var phase := Time.get_ticks_msec() * 0.001 * cycle_speed
	var leg_swing := sin(phase) * 42.0 * gait
	var arm_swing := sin(phase + PI) * 34.0 * gait
	left_leg.rotation.x = deg_to_rad(leg_swing if grounded else -12.0)
	right_leg.rotation.x = deg_to_rad(-leg_swing if grounded else 12.0)
	left_arm.rotation.x = deg_to_rad(arm_swing if grounded else (-25.0 if velocity.y < -0.5 else -55.0))
	right_arm.rotation.x = deg_to_rad(-arm_swing if grounded else (-25.0 if velocity.y < -0.5 else -55.0))
	body_pivot.position.y = 0.99 + (sin(phase * 2.0) * 0.025 * gait if grounded else 0.0)
	var roll := deg_to_rad(sin(phase) * (5.0 if running else 2.0)) if grounded and gait > 0.1 else 0.0
	body_pivot.rotation.z = lerp_angle(body_pivot.rotation.z, roll, delta * 8.0)
	head_pivot.rotation.x = lerp_angle(head_pivot.rotation.x, deg_to_rad(8.0 if not grounded and velocity.y < -0.5 else 0.0), delta * 5.0)
	landing_pulse = move_toward(landing_pulse, 0.0, delta * 3.8)
	jump_pulse = move_toward(jump_pulse, 0.0, delta * 2.6)
	activation_pulse = move_toward(activation_pulse, 0.0, delta * 1.7)
	if jump_pulse > 0.0:
		left_arm.rotation.x = lerp(deg_to_rad(-55.0), deg_to_rad(-115.0), jump_pulse)
		right_arm.rotation.x = lerp(deg_to_rad(-55.0), deg_to_rad(-115.0), jump_pulse)
	if landing_pulse > 0.0:
		body_pivot.position.y = 0.99 - 0.12 * landing_pulse
	if activation_pulse > 0.0:
		left_arm.rotation.x = lerp(deg_to_rad(arm_swing), deg_to_rad(-72.0), activation_pulse)
		left_forearm.rotation.x = lerp(0.0, deg_to_rad(-36.0), activation_pulse)
