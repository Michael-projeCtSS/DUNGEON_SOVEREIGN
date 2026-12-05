extends "res://tools/godot/s01_review.gd"
const DEST := "res://reports/SPRINT-01A/native/"

func capture(id: String) -> void:
	await process_frame
	await RenderingServer.frame_post_draw
	var img:=root.get_texture().get_image()
	if img.save_webp(DEST+id+".webp",true,.91)!=OK: failed=true

func settle(sec := .45) -> void:
	await create_timer(sec).timeout

func drag_button(pos: Vector2, down: bool) -> void:
	var event:=InputEventMouseButton.new()
	event.position=pos
	event.button_index=MOUSE_BUTTON_MIDDLE
	event.pressed=down
	root.push_input(event,true)

func run() -> void:
	DirAccess.make_dir_recursive_absolute(ProjectSettings.globalize_path(DEST))
	change_scene_to_file(ProjectSettings.get_setting("application/run/main_scene"))
	await scene_changed
	room=current_scene
	var c=room.camera
	var v=room.visuals
	var state=room.state
	var hud=room.hud
	var renderer:=RenderingServer.get_current_rendering_method()
	hover(Vector2(400,200))
	await settle(.8)
	await capture(renderer)
	if OS.get_cmdline_user_args().has("renderer"):
		quit()
		return
	check("F5",room.name=="FirstRoom","Scena startowa projektu")
	var valid:=true
	for id in v.NAMES:
		var inst: Node=v.kit[id].instantiate()
		var meshes:=inst.find_children("*","MeshInstance3D",true,false)
		if inst is MeshInstance3D: meshes.append(inst)
		if meshes.is_empty(): valid=false
		for mesh in meshes:
			for i in mesh.mesh.get_surface_count():
				if mesh.get_active_material(i)==null: valid=false
		inst.free()
	check("materials",valid and v.figures.size()==6,"Wszystkie powierzchnie GLB mają materiał. Sześć instancji postaci")
	var angle0: float=c.yaw
	key(KEY_E,true)
	var swept:=0.0
	for i in 12:
		var y: float=c.yaw
		await settle(.42)
		swept+=absf(wrapf(c.yaw-y,-180,180))
	key(KEY_E,false)
	check("orbit",swept>=360,"Obrót E %.1f°"%swept)
	key(KEY_Q,true)
	var initial: float=c.target_yaw
	await settle(.18)
	key(KEY_Q,false)
	check("reverse",wrapf(c.target_yaw-initial,-180,180)<-3,"Przeciwny obrót Q")
	for angle in [0,90,180,270]:
		c.set_view(Vector3.ZERO,angle,41,21.8)
		await settle()
		await capture("azymut-%d"%angle)
		var exposure_ok:=true
		for node: Node3D in v.cutaway.modules:
			var reg: Dictionary=v.cutaway.modules[node]
			var dot: float=reg.normal.dot(c.global_basis.z.slide(Vector3.UP).normalized())
			if dot>.25 and node.scale.y>.12*reg.height: exposure_ok=false
			if dot<-.25 and node.scale.y<.92*reg.height: exposure_ok=false
		check("widok-%d"%angle,exposure_ok,"Przednie moduły obniżone, przeciwległa ściana pełnej wysokości")
		var orientation: Vector3=-c.global_basis.z.slide(Vector3.UP).normalized()
		key(KEY_W,true)
		await settle(.13)
		key(KEY_W,false)
		check("ruch-%d"%angle,c.target_focus.dot(orientation)>.25,"W zgodne z osią widoku")
		for projection in [false,true]:
			c.perspective_view=projection
			c.set_view(Vector3.ZERO,angle,29 if projection else 59,18)
			var edge:=Vector3i(5,4,0)
			var pos: Vector2=c.unproject_position(Layout.edge_center(edge))
			tap(KEY_1)
			mouse(pos)
			tap(KEY_ESCAPE)
			await frames(2)
			var placed: bool=state.walls.has(edge)
			tap(KEY_2)
			mouse(c.unproject_position(Layout.edge_center(edge)+Vector3.UP*.15))
			var removed: bool=state.walls.is_empty()
			tap(KEY_Z)
			var restored: bool=state.walls.has(edge)
			tap(KEY_Z)
			tap(KEY_ESCAPE)
			check("krawedz-%d-%s"%[angle,projection],placed and removed and restored and state.history.is_empty(),"Budowa, rozbiórka i oba cofnięcia po projekcji na ekran")
		c.perspective_view=false
	c.reset_view()
	tap(KEY_1)
	var center: Vector2=c.unproject_position(Vector3.ZERO)
	drag_button(center,true)
	var motion:=InputEventMouseMotion.new()
	motion.position=center
	motion.relative=Vector2(110,-43)
	root.push_input(motion,true)
	mouse(center)
	var acquired: bool=c.dragging
	drag_button(center,false)
	await settle()
	check("drag",acquired and not c.dragging and absf(c.yaw-angle0)>20 and c.pitch<35 and state.walls.is_empty(),"Przeciągnięcie ŚPM z LPM w trakcie, bez budowy")
	tap(KEY_ESCAPE)
	tap(KEY_R)
	for i in 24: mouse(center,MOUSE_BUTTON_WHEEL_UP)
	var smooth_zoom: bool=c.size>c.target_span
	await settle(.85)
	var near_ok: bool=absf(c.size-c.detail_size)<.02
	for i in 40: mouse(center,MOUSE_BUTTON_WHEEL_DOWN)
	await settle(.85)
	var far_ok: bool=absf(c.size-c.strategic_limit)<.02
	for sign_i in [-1,1]:
		drag_button(center,true)
		motion.relative=Vector2(0,sign_i*1200)
		root.push_input(motion,true)
		drag_button(center,false)
		await settle()
		check("pitch-"+str(sign_i),absf(c.pitch-(c.PITCH_MIN if sign_i<0 else c.PITCH_MAX))<.35 and c.position.y>0,"Bezpieczna granica nachylenia")
	tap(KEY_R)
	check("zoom-reset",near_ok and far_ok and smooth_zoom and c.focus.is_zero_approx() and is_equal_approx(c.yaw,c.default_yaw) and is_equal_approx(c.pitch,c.default_pitch) and is_equal_approx(c.size,c.overview_size),"Dwa ograniczenia zoomu, interpolacja, pełny reset R")
	var btn: Button=hud.buttons.wall
	var btn_pos:=btn.get_global_transform_with_canvas()*(btn.size*.5)
	mouse(btn_pos)
	mouse(btn_pos,MOUSE_BUTTON_WHEEL_UP)
	drag_button(btn_pos,true)
	var shielded: bool=not c.dragging
	drag_button(btn_pos,false)
	check("hud",shielded and room.tool=="wall" and state.walls.is_empty() and is_equal_approx(c.target_span,c.overview_size),"Przycisk GUI przechwytuje kliknięcie, ŚPM i rolkę")
	c.set_view(Vector3.ZERO,136,38,17)
	var edge:=Vector3i(5,4,0)
	var pos: Vector2=c.unproject_position(Layout.edge_center(edge))
	hover(pos)
	await settle()
	check("preview",v.ghost.visible and room.last_edge==edge,"Podgląd pod kursorem po obrocie")
	await capture("budowa-podglad")
	mouse(pos)
	await frames(3)
	mouse(pos)
	check("duplicate",state.history.size()==1 and hud.message.visible,"Powtórne umieszczenie odrzucone")
	await capture("budowa-zajete")
	tap(KEY_ESCAPE)
	hud.message.hide()
	await capture("budowa")
	tap(KEY_Z)
	await capture("cofniecie")
	tap(KEY_R)
	tap(KEY_1)
	var gates=[Vector3i(3,8,0),Vector3i(4,8,0),Vector3i(4,7,1)]
	for gate in gates: mouse(c.unproject_position(Layout.edge_center(gate)))
	check("entry",state.walls.size()==2 and state.reason(gates[2],"wall")=="Ostatnie przejście do bossa","Ostatnia droga od wejścia odrzucona")
	tap(KEY_Z)
	tap(KEY_Z)
	tap(KEY_ESCAPE)
	hud.message.hide()
	c.set_view(Vector3(0,0,3.8),5,24,17)
	v.cutaway.enabled=false
	await settle(.65)
	await capture("pelne-mury")
	v.cutaway.enabled=true
	await settle(.65)
	await capture("odsloniete")
	check("cutaway",v.cutaway.cut_count>0 and state.walls.is_empty() and state.history.is_empty(),"Prezentacja ścian niezależna od danych i historii")
	c.set_view(Vector3.ZERO,0,24,17)
	var barrier:=Vector3i(4,5,1)
	var barrier_pos: Vector3=Layout.edge_center(barrier)
	tap(KEY_1)
	mouse(c.unproject_position(barrier_pos))
	await settle(.6)
	var shields_actor: bool=v.built.has(barrier) and v.built[barrier].scale.y<.15
	c.set_view(Vector3.ZERO,180,24,17)
	await settle(.6)
	tap(KEY_2)
	var h: float=v.built[barrier].scale.y if v.built.has(barrier) else 0.0
	mouse(c.unproject_position(barrier_pos+Vector3.UP*2.7*h))
	check("mur-jednostka",shields_actor and state.walls.is_empty(),"Mur przed tankiem obniżony. Rozbiórka w górnej części renderowanego muru po obrocie")
	tap(KEY_Z)
	tap(KEY_Z)
	tap(KEY_ESCAPE)
	for projection in [false,true]:
		c.perspective_view=projection
		c.set_view(Vector3.ZERO,c.default_yaw,c.default_pitch,c.overview_size)
		await settle(.5)
		await capture("perspektywa" if projection else "ortho")
	c.perspective_view=false
	for shot in [["taktyczny",Vector3(0,0,.7),25,42,14],["boss",Vector3(0,0,-4),22,26,5.4],["druzyna",Vector3(0,0,4.2),20,26,7.8],["material",Vector3(-6,0,-7),-15,28,5.2]]:
		c.set_view(shot[1],shot[2],shot[3],shot[4])
		await settle(.6)
		await capture(shot[0])
	for role: String in Layout.PARTY:
		c.set_view(Layout.center(Layout.PARTY[role]),15,26,4.2)
		await settle(.45)
		await capture(role)
	var f:=FileAccess.open(DEST+"interakcje.json",FileAccess.WRITE)
	f.store_string(JSON.stringify(results,"  "))
	f.close()
	print(JSON.stringify(results))
	quit(1 if failed else 0)
