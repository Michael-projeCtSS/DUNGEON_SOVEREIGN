extends SceneTree
# Wall-clock intervals from the normal rendered main scene, with automated viewport input.
var intervals: Array[float]=[]
var room: Node
func _initialize() -> void: run.call_deferred()
func run() -> void:
	change_scene_to_file(ProjectSettings.get_setting("application/run/main_scene"))
	await scene_changed
	room=current_scene
	await RenderingServer.frame_post_draw
	var captured_size:=root.get_texture().get_image().get_size()
	var warm_start:=Time.get_ticks_msec()
	while Time.get_ticks_msec()-warm_start<2000: await process_frame
	var last:=Time.get_ticks_usec()
	var start:=last
	var actions:=0
	var max_objects:=0
	var max_draws:=0
	var max_primitives:=0
	var max_render_bytes:=0
	var max_gap:=0.0
	var construction_count:=0
	var undo_count:=0
	while last-start<20_000_000:
		await process_frame
		var now:=Time.get_ticks_usec()
		var dt:=(now-last)/1000.0
		intervals.append(dt)
		max_gap=maxf(max_gap,dt)
		last=now
		var phase:=int((now-start)/500000)
		if phase>=actions:
			actions=phase+1
			match phase%4:
				0:
					room.choose("wall")
					var point: Vector2=room.camera.unproject_position(Vector3(1,0,0))
					for pressed in [true,false]:
						var click:=InputEventMouseButton.new()
						click.button_index=MOUSE_BUTTON_LEFT
						click.position=point
						click.pressed=pressed
						root.push_input(click,true)
					if not room.state.walls.is_empty(): construction_count+=1
				1: room.camera.zoom(-1)
				2:
					room.choose("undo")
					if room.state.walls.is_empty(): undo_count+=1
				3: room.choose("reset")
			max_objects=maxi(max_objects,int(Performance.get_monitor(Performance.RENDER_TOTAL_OBJECTS_IN_FRAME)))
			max_primitives=maxi(max_primitives,int(Performance.get_monitor(Performance.RENDER_TOTAL_PRIMITIVES_IN_FRAME)))
			max_draws=maxi(max_draws,int(Performance.get_monitor(Performance.RENDER_TOTAL_DRAW_CALLS_IN_FRAME)))
			max_render_bytes=maxi(max_render_bytes,int(Performance.get_monitor(Performance.RENDER_VIDEO_MEM_USED)))
	var total:=(last-start)/1000000.0
	intervals.sort()
	var p99:=intervals[ceili(.99*intervals.size())-1]
	var result:={"seconds":total,"frames":intervals.size(),"mean_fps":intervals.size()/total,"p99_frame_ms":p99,"max_frame_ms":max_gap,"frames_over_33ms":intervals.filter(func(t):return t>33.33).size(),"window":str(DisplayServer.window_get_size()),"viewport":str(root.get_texture().get_size()),"vsync_mode":DisplayServer.window_get_vsync_mode(),"max_fps":Engine.max_fps,"gpu":RenderingServer.get_video_adapter_name(),"max_objects_sampled":max_objects,"max_draw_calls_sampled":max_draws,"renderer_memory_estimate_bytes":max_render_bytes,"placements":construction_count,"undos":undo_count}
	var output:=OS.get_environment("DS_PERFORMANCE_FILE")
	if output.is_empty(): output="res://reports/SPRINT-01/native/performance.json"
	var f:=FileAccess.open(output,FileAccess.WRITE)
	result["max_primitives_sampled"]=max_primitives
	result["renderer"]=RenderingServer.get_current_rendering_method()
	result["framebuffer_readback"]=str(captured_size)
	f.store_string(JSON.stringify(result,"  "))
	f.close()
	print(JSON.stringify(result))
	quit()
