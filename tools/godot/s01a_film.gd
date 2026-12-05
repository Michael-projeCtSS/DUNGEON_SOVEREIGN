extends "res://tools/godot/s01_review.gd"
# Real viewport inputs, Movie Maker renders the active game at 24 fixed steps/s.
func run() -> void:
	change_scene_to_file(ProjectSettings.get_setting("application/run/main_scene"))
	await scene_changed
	room=current_scene
	var c=room.camera
	var center: Vector2=c.unproject_position(Vector3.ZERO)
	hover(center)
	await frames(24)
	key(KEY_E,true)
	await frames(106)
	key(KEY_E,false)
	await frames(12)
	key(KEY_PAGEDOWN,true)
	await frames(7)
	key(KEY_PAGEDOWN,false)
	for i in 4:
		mouse(center,MOUSE_BUTTON_WHEEL_UP)
		await frames(5)
	await frames(22)
	key(KEY_Q,true)
	await frames(15)
	key(KEY_Q,false)
	await frames(16)
	var edge:=Vector3i(5,4,0)
	var pos: Vector2=c.unproject_position(Layout.edge_center(edge))
	tap(KEY_1)
	hover(pos)
	await frames(18)
	mouse(pos)
	tap(KEY_ESCAPE)
	await frames(22)
	tap(KEY_Z)
	await frames(16)
	tap(KEY_R)
	await frames(24)
	quit()
