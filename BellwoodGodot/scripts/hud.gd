extends CanvasLayer

const TOUCH_SCRIPT = preload("res://scripts/touch_controls.gd")

func configure(player: CharacterBody3D, camera_rig: Camera3D) -> void:
	var panel := Panel.new()
	panel.name = "Info Panel"
	panel.position = Vector2(18.0, 18.0)
	panel.size = Vector2(350.0, 132.0)
	panel.mouse_filter = Control.MOUSE_FILTER_IGNORE
	var style := StyleBoxFlat.new()
	style.bg_color = Color(0.035, 0.045, 0.055, 0.78)
	style.border_color = Color(0.28, 0.40, 0.32, 0.8)
	style.set_border_width_all(1)
	style.set_corner_radius_all(8)
	panel.add_theme_stylebox_override("panel", style)
	add_child(panel)
	var title := Label.new()
	title.position = Vector2(14.0, 8.0)
	title.size = Vector2(320.0, 30.0)
	title.text = "BELLWOOD — GAMEPLAY BETA"
	title.add_theme_font_size_override("font_size", 22)
	title.add_theme_color_override("font_color", Color.WHITE)
	panel.add_child(title)
	var mobile := OS.has_feature("mobile") or DisplayServer.is_touchscreen_available()
	var lines := ["Joystick: mover     Zona derecha: cámara", "Botones: correr, saltar y Omnitrix", "Prototipo — personaje provisional"] if mobile else ["WASD  Mover     SHIFT  Correr", "SPACE  Saltar     Q  Activar Omnitrix", "Mouse  Cámara     ESC  Liberar cursor"]
	for index in range(lines.size()):
		var label := Label.new()
		label.position = Vector2(14.0, 43.0 + index * 22.0)
		label.size = Vector2(320.0, 22.0)
		label.text = lines[index]
		label.add_theme_font_size_override("font_size", 14)
		label.add_theme_color_override("font_color", Color.WHITE)
		panel.add_child(label)
	var controls := Control.new()
	controls.name = "Mobile Controls"
	controls.set_script(TOUCH_SCRIPT)
	controls.set_anchors_and_offsets_preset(Control.PRESET_FULL_RECT)
	add_child(controls)
	controls.call("configure", player, camera_rig)
