extends SceneTree
# Godot Movie Maker at 24 fps. Actions are synthesized through the viewport.
func _initialize() -> void: run.call_deferred()
func wait_frames(n: int) -> void:
	for i in n: await process_frame
func click_at(pos: Vector2, button:=MOUSE_BUTTON_LEFT) -> void:
	var motion:=InputEventMouseMotion.new()
	motion.position=pos
	root.push_input(motion,true)
	for pressed in [true,false]:
		var click:=InputEventMouseButton.new()
		click.position=pos
		click.button_index=button
		click.pressed=pressed
		root.push_input(click,true)
func run() -> void:
	change_scene_to_file(ProjectSettings.get_setting("application/run/main_scene"))
	await scene_changed
	var room:=current_scene
	await wait_frames(24)
	var btn: Button=room.hud.buttons.wall
	click_at(btn.get_global_transform_with_canvas()*(btn.size*.5))
	var pos: Vector2=room.camera.unproject_position(Vector3(3,0,0))
	root.warp_mouse(pos)
	await wait_frames(22)
	click_at(pos)
	await wait_frames(18)
	click_at(pos)
	await wait_frames(24)
	var undo: Button=room.hud.buttons.undo
	click_at(undo.get_global_transform_with_canvas()*(undo.size*.5))
	var cancel: Button=room.hud.buttons.cancel
	click_at(cancel.get_global_transform_with_canvas()*(cancel.size*.5))
	for i in 4:
		click_at(pos,MOUSE_BUTTON_WHEEL_UP)
		await wait_frames(5)
	await wait_frames(28)
	quit()
