extends Node3D

const PLAYER_SCRIPT = preload("res://scripts/player.gd")
const CAMERA_SCRIPT = preload("res://scripts/camera_rig.gd")
const HUD_SCRIPT = preload("res://scripts/hud.gd")

var player: CharacterBody3D
var camera_rig: Camera3D
var asphalt: StandardMaterial3D
var sidewalk: StandardMaterial3D
var concrete: StandardMaterial3D
var glass: StandardMaterial3D
var green: StandardMaterial3D
var white: StandardMaterial3D
var yellow: StandardMaterial3D

func _ready() -> void:
	_make_materials()
	_make_environment()
	_make_city()
	player = CharacterBody3D.new()
	player.name = "Player - Ben placeholder"
	player.position = Vector3(0.0, 0.08, 0.0)
	player.set_script(PLAYER_SCRIPT)
	add_child(player)
	camera_rig = Camera3D.new()
	camera_rig.name = "Third Person Camera"
	camera_rig.set_script(CAMERA_SCRIPT)
	add_child(camera_rig)
	camera_rig.call("set_target", player)
	player.call("set_camera", camera_rig)
	var hud := CanvasLayer.new()
	hud.name = "Gameplay HUD"
	hud.set_script(HUD_SCRIPT)
	add_child(hud)
	hud.call("configure", player, camera_rig)

func _mat(color: Color, glow: bool = false) -> StandardMaterial3D:
	var material := StandardMaterial3D.new()
	material.albedo_color = color
	material.roughness = 0.82
	if glow:
		material.emission_enabled = true
		material.emission = color
		material.emission_energy_multiplier = 1.25
	return material

func _make_materials() -> void:
	asphalt = _mat(Color(0.20, 0.22, 0.23))
	sidewalk = _mat(Color(0.52, 0.53, 0.50))
	concrete = _mat(Color(0.55, 0.59, 0.61))
	glass = _mat(Color(0.12, 0.24, 0.29))
	green = _mat(Color(0.08, 0.42, 0.16))
	white = _mat(Color(0.88, 0.88, 0.82))
	yellow = _mat(Color(0.92, 0.72, 0.12))

func _make_environment() -> void:
	var environment := Environment.new()
	environment.background_mode = Environment.BG_COLOR
	environment.background_color = Color(0.65, 0.72, 0.78)
	environment.ambient_light_source = Environment.AMBIENT_SOURCE_COLOR
	environment.ambient_light_color = Color(0.52, 0.56, 0.60)
	environment.ambient_light_energy = 0.8
	var world_environment := WorldEnvironment.new()
	world_environment.environment = environment
	add_child(world_environment)
	var sun := DirectionalLight3D.new()
	sun.name = "Sun - Soft Daylight"
	sun.rotation_degrees = Vector3(-48.0, -32.0, 0.0)
	sun.light_energy = 1.15
	add_child(sun)

func _make_city() -> void:
	_static_box("Test Block - Ground", Vector3(0.0, -0.25, 0.0), Vector3(90.0, 0.5, 90.0), asphalt)
	_static_box("Main road", Vector3(0.0, 0.015, -9.0), Vector3(90.0, 0.03, 9.0), asphalt)
	_static_box("Cross road", Vector3(12.0, 0.02, 0.0), Vector3(9.0, 0.04, 90.0), asphalt)
	_static_box("Sidewalk north", Vector3(0.0, 0.06, -3.8), Vector3(90.0, 0.12, 1.4), sidewalk)
	_static_box("Sidewalk south", Vector3(0.0, 0.06, -14.2), Vector3(90.0, 0.12, 1.4), sidewalk)
	_static_box("Sidewalk east", Vector3(7.2, 0.06, 0.0), Vector3(1.4, 0.12, 90.0), sidewalk)
	_static_box("Sidewalk west", Vector3(16.8, 0.06, 0.0), Vector3(1.4, 0.12, 90.0), sidewalk)
	for index in range(12):
		_visual_box("Main road dashed lane marking", Vector3(-2.4, 0.042, -48.0 + index * 7.8), Vector3(0.16, 0.018, 3.6), yellow)
	for index in range(7):
		_visual_box("Crosswalk stripe", Vector3(8.2 + index * 1.25, 0.052, -9.0), Vector3(0.58, 0.018, 4.2), white)
	for index in range(5):
		_visual_box("Parking bay marking", Vector3(-32.0 + index * 16.0, 0.052, -25.5), Vector3(0.12, 0.018, 5.0), white)
	_building("Corner shop - placeholder", Vector3(-22.0, 0.0, -20.0), Vector3(12.0, 6.0, 10.0))
	_building("Apartment block - placeholder", Vector3(28.0, 0.0, -22.0), Vector3(14.0, 12.0, 12.0))
	_building("Low office - placeholder", Vector3(-25.0, 0.0, 21.0), Vector3(16.0, 8.0, 13.0))
	_building("Warehouse - placeholder", Vector3(28.0, 0.0, 22.0), Vector3(18.0, 8.0, 15.0))
	var metal := _mat(Color(0.10, 0.12, 0.13))
	var lamp := _mat(Color(1.0, 0.82, 0.55), true)
	for index in range(6):
		var z := -32.0 + index * 12.0
		_visual_cylinder("Street lamp pole", Vector3(-4.5, 2.2, z), 0.06, 4.4, metal)
		_visual_box("Street lamp head", Vector3(-4.5, 4.4, z + 0.65), Vector3(0.65, 0.12, 0.35), lamp)
	var trunk := _mat(Color(0.25, 0.16, 0.09))
	var leaves := _mat(Color(0.12, 0.32, 0.14))
	var tree_spots: Array[Vector3] = [
		Vector3(-38.0, 0.0, -30.0),
		Vector3(-38.0, 0.0, 22.0),
		Vector3(38.0, 0.0, -30.0),
		Vector3(39.0, 0.0, 30.0),
		Vector3(-7.0, 0.0, 34.0)
	]
	for spot in tree_spots:
		_visual_cylinder("Tree trunk", spot + Vector3.UP * 1.3, 0.125, 2.6, trunk)
		_visual_sphere("Tree canopy", spot + Vector3.UP * 3.25, Vector3(1.3, 1.3, 1.3), leaves)

func _static_box(label: String, position: Vector3, dimensions: Vector3, material: Material) -> void:
	var body := StaticBody3D.new()
	body.name = label
	body.position = position
	var visual := MeshInstance3D.new()
	var mesh := BoxMesh.new()
	mesh.size = dimensions
	visual.mesh = mesh
	visual.material_override = material
	body.add_child(visual)
	var collision := CollisionShape3D.new()
	var shape := BoxShape3D.new()
	shape.size = dimensions
	collision.shape = shape
	body.add_child(collision)
	add_child(body)

func _visual_box(label: String, position: Vector3, dimensions: Vector3, material: Material, parent: Node = null) -> void:
	var visual := MeshInstance3D.new()
	visual.name = label
	var mesh := BoxMesh.new()
	mesh.size = dimensions
	visual.mesh = mesh
	visual.material_override = material
	visual.position = position
	if parent == null:
		add_child(visual)
	else:
		parent.add_child(visual)

func _building(label: String, position: Vector3, dimensions: Vector3) -> void:
	var building := StaticBody3D.new()
	building.name = label
	building.position = position
	var shell := MeshInstance3D.new()
	var shell_mesh := BoxMesh.new()
	shell_mesh.size = dimensions
	shell.mesh = shell_mesh
	shell.material_override = concrete
	shell.position.y = dimensions.y * 0.5
	building.add_child(shell)
	var collision := CollisionShape3D.new()
	var shape := BoxShape3D.new()
	shape.size = dimensions
	collision.shape = shape
	collision.position.y = dimensions.y * 0.5
	building.add_child(collision)
	var floors := maxi(1, roundi(dimensions.y / 3.0))
	for floor_index in range(floors):
		for window_index in range(-1, 2):
			var pane := MeshInstance3D.new()
			pane.name = "Window - placeholder"
			var pane_mesh := BoxMesh.new()
			pane_mesh.size = Vector3(minf(1.8, dimensions.x * 0.16), 1.15, 0.08)
			pane.mesh = pane_mesh
			pane.material_override = glass
			pane.position = Vector3(window_index * dimensions.x * 0.26, 1.55 + floor_index * 2.8, -dimensions.z * 0.505)
			building.add_child(pane)
	_visual_box("Green sign band - placeholder", Vector3(0.0, 1.05, -dimensions.z * 0.51), Vector3(dimensions.x * 0.72, 0.24, 0.09), green, building)
	add_child(building)

func _visual_cylinder(label: String, position: Vector3, radius: float, height: float, material: Material) -> void:
	var visual := MeshInstance3D.new()
	visual.name = label
	var mesh := CylinderMesh.new()
	mesh.top_radius = radius
	mesh.bottom_radius = radius
	mesh.height = height
	visual.mesh = mesh
	visual.material_override = material
	visual.position = position
	add_child(visual)

func _visual_sphere(label: String, position: Vector3, dimensions: Vector3, material: Material) -> void:
	var visual := MeshInstance3D.new()
	visual.name = label
	visual.mesh = SphereMesh.new()
	visual.material_override = material
	visual.position = position
	visual.scale = dimensions
	add_child(visual)
