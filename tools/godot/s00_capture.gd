extends SceneTree
## Run with --script res://tools/godot/s00_capture.gd from the project root.

const OUT := "res://reports/SPRINT-00/dowody/"

func _initialize() -> void:
	capture.call_deferred()

func capture() -> void:
	var grid := preload("res://scenes/main.tscn").instantiate()
	root.add_child(grid)
	if not await save_frame("siatka"):
		quit(1)
		return
	grid.free()
	var tile := preload("res://assets/generated/test_tile.glb").instantiate()
	root.add_child(tile)
	var meshes := tile.find_children("*", "MeshInstance3D", true, false)
	if meshes.size() != 4:
		push_error("Expected four imported slabs")
		quit(1)
		return
	for node in meshes:
		var mesh := node as MeshInstance3D
		var material := mesh.get_active_material(0)
		if not material:
			push_error("Missing material on " + mesh.name)
			quit(1)
			return
		print(mesh.name, " | ", material.resource_name, " | bounds ", mesh.get_aabb(), " | center ", mesh.global_position)
	var camera := Camera3D.new()
	tile.add_child(camera)
	camera.position = Vector3(3, 3.2, 4)
	camera.look_at(Vector3(0, 0.1, 0))
	camera.projection = Camera3D.PROJECTION_ORTHOGONAL
	camera.size = 2.45
	camera.current = true
	var light := DirectionalLight3D.new()
	tile.add_child(light)
	light.rotation_degrees = Vector3(-55, -30, 0)
	light.light_energy = 1.6
	var env := Environment.new()
	env.background_mode = Environment.BG_COLOR
	env.background_color = Color("233140")
	env.ambient_light_source = Environment.AMBIENT_SOURCE_COLOR
	env.ambient_light_color = Color.WHITE
	env.ambient_light_energy = 0.5
	camera.environment = env
	var saved := await save_frame("plyty-glb")
	quit(0 if saved else 1)

func save_frame(stem: String) -> bool:
	await process_frame
	await RenderingServer.frame_post_draw
	var shot := root.get_texture().get_image()
	var status := shot.save_png(OUT + stem + ".png")
	print(stem, " | ", shot.get_size(), " | save ", error_string(status))
	return status == OK
