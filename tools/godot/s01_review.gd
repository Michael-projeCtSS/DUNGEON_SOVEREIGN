extends SceneTree
# Automated viewport inputs run against the same main scene as F5.
const Layout = preload("res://scenes/room/layout.gd")
const OUT := "res://reports/SPRINT-01/native/"
var room: Node
var results := {}
var failed := false
func _initialize() -> void:
	run.call_deferred()
func check(id: String, ok: bool, detail: String) -> void:
	results[id]={"pass":ok,"detail":detail}
	if not ok:
		failed=true
		printerr(id," ",detail)
func frames(count: int) -> void:
	for i in count: await process_frame
func snap(name: String) -> void:
	await process_frame
	await RenderingServer.frame_post_draw
	var im:=root.get_texture().get_image()
	if im.save_png(OUT+name+".png")!=OK: failed=true
func mouse(pos: Vector2, button:=MOUSE_BUTTON_LEFT) -> void:
	var motion:=InputEventMouseMotion.new()
	motion.position=pos
	root.push_input(motion,true)
	for pressed in [true,false]:
		var e:=InputEventMouseButton.new()
		e.button_index=button
		e.position=pos
		e.pressed=pressed
		root.push_input(e,true)
func key(code: Key, pressed: bool) -> void:
	var e:=InputEventKey.new()
	e.keycode=code
	e.physical_keycode=code
	e.pressed=pressed
	Input.parse_input_event(e)
	Input.flush_buffered_events()
func tap(code: Key) -> void:
	key(code,true)
	key(code,false)
func hover(pos: Vector2) -> void:
	root.warp_mouse(pos)
	var e:=InputEventMouseMotion.new()
	e.position=pos
	root.push_input(e,true)
func run() -> void:
	DirAccess.make_dir_recursive_absolute(ProjectSettings.globalize_path(OUT))
	change_scene_to_file(ProjectSettings.get_setting("application/run/main_scene"))
	await scene_changed
	room=current_scene
	await frames(12)
	var camera=room.camera
	var v=room.visuals
	var hud=room.hud
	var state=room.state
	check("T02",room.name=="FirstRoom","Główna scena z project.godot")
	var assets_ok:=true
	for id in v.NAMES:
		var inst: Node = v.kit[id].instantiate()
		var meshes:=inst.find_children("*","MeshInstance3D",true,false)
		if inst is MeshInstance3D: meshes.append(inst)
		if meshes.is_empty(): assets_ok=false
		for mesh in meshes:
			for i in mesh.mesh.get_surface_count():
				if mesh.get_active_material(i)==null: assets_ok=false
		inst.free()
	check("T03",assets_ok,"15 GLB, siatki i materiały wszystkich powierzchni")
	check("T12",v.figures.size()==6 and Layout.PARTY.size()==5,"Boss i pięć osobnych modeli ról, trzy sylwetki DPS")
	var start_size: float=camera.size
	var center: Vector2=camera.unproject_position(Vector3.ZERO)
	hover(center)
	await snap("01-komnata")
	key(KEY_D,true)
	await frames(12)
	key(KEY_D,false)
	var moved: bool=camera.focus.length()>.05
	tap(KEY_R)
	for i in 8: mouse(center,MOUSE_BUTTON_WHEEL_UP)
	await frames(3)
	var close: bool=is_equal_approx(camera.size,camera.detail_size)
	await snap("02-zblizenie")
	camera.focus=Vector3(0,0,1.4)
	camera.size=12.4
	camera.update_view()
	await snap("03-druzyna")
	tap(KEY_R)
	await frames(1)
	check("T04",moved and close and is_equal_approx(camera.size,start_size) and camera.focus.is_zero_approx(),"Ruch D, ograniczenie kółka i reset przez zdarzenia wejściowe")
	var edge:=Vector3i(5,4,0)
	var pos: Vector2=camera.unproject_position(Layout.edge_center(edge))
	# UI positions transformed into the viewport coordinate system.
	var btn: Button=hud.buttons.wall
	var btn_pos:=btn.get_global_transform_with_canvas()* (btn.size*.5)
	mouse(btn_pos)
	mouse(btn_pos,MOUSE_BUTTON_WHEEL_UP)
	await frames(2)
	check("T11",room.tool=="wall" and state.walls.is_empty() and is_equal_approx(camera.size,start_size),"Kliknięcie i kółko nad przyciskiem, stan konstrukcji i zoom")
	hover(pos)
	await frames(3)
	check("preview_valid",v.ghost.visible and room.last_edge==edge,"Podgląd na wskazanej krawędzi")
	await snap("04-podglad")
	mouse(pos)
	await frames(2)
	check("T06",state.walls.has(edge) and v.built.has(edge),"Kliknięcie w komnacie: logika i model ściany")
	mouse(pos)
	await frames(2)
	check("T09",state.history.size()==1 and hud.message.visible,"Powtórne kliknięcie odrzucone")
	await snap("05-niedozwolone")
	tap(KEY_ESCAPE)
	hud.message.hide()
	await snap("06-zbudowano")
	tap(KEY_2)
	mouse(pos)
	await frames(1)
	check("T07",state.walls.is_empty() and not v.built.has(edge),"Tryb usuwania i kliknięcie w zbudowany moduł")
	tap(KEY_Z)
	var undo_remove: bool=state.walls.has(edge)
	tap(KEY_Z)
	tap(KEY_ESCAPE)
	await frames(2)
	check("T08",undo_remove and state.walls.is_empty() and state.history.is_empty(),"Cofnięcie usunięcia i budowy")
	await snap("07-cofniecie")
	tap(KEY_1)
	var gates: Array[Vector3i]=[Vector3i(3,8,0),Vector3i(4,8,0),Vector3i(4,7,1)]
	for gate in gates:
		mouse(camera.unproject_position(Layout.edge_center(gate)))
		await frames(1)
	check("T10",state.walls.size()==2 and state.reason(gates[2],"wall")=="Ostatnie przejście do bossa","Trzy próby przy wejściu. Ostatnie zamknięcie odrzucone")
	var f:=FileAccess.open(OUT+"interakcje.json",FileAccess.WRITE)
	f.store_string(JSON.stringify(results,"  "))
	f.close()
	print(JSON.stringify(results))
	quit(1 if failed else 0)
