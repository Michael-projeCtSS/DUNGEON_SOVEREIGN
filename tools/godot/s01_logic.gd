extends SceneTree
const State = preload("res://scenes/room/construction.gd")
const Layout = preload("res://scenes/room/layout.gd")
func _initialize() -> void:
	var state:=State.new()
	var edge:=Vector3i(5,4,0)
	var tests:={}
	tests["canonical_edge"]= Layout.edge_for(Vector2i(5,4),Vector2i(6,4))==Layout.edge_for(Vector2i(6,4),Vector2i(5,4))
	tests["outside"]=not state.apply(Vector3i(-1,4,0),"wall").is_empty()
	tests["reserved"]=not state.apply(Vector3i(4,2,1),"wall").is_empty()
	tests["empty_removal"]=not state.apply(edge,"remove").is_empty()
	tests["build"]=state.apply(edge,"wall").is_empty()
	tests["duplicate"]=not state.apply(edge,"wall").is_empty() and state.history.size()==1
	tests["remove"]=state.apply(edge,"remove").is_empty()
	state.undo()
	tests["restore"]=state.walls.has(edge)
	state.undo()
	tests["empty_undo"]=state.undo().is_empty() and state.walls.is_empty()
	# Across the empty row 4, every edge except the final one can be closed.
	for x in 8:
		if Layout.blocked(Vector2i(x,5)): continue
		tests["barrier_%d"%x]=state.apply(Vector3i(x,4,1),"wall").is_empty()
	tests["final_gap"]=state.apply(Vector3i(8,4,1),"wall")=="Ostatnie przejście do bossa"
	# Also isolate the entrance with only three edges; no nearby decorations are involved.
	state=State.new()
	state.apply(Vector3i(3,8,0),"wall")
	state.apply(Vector3i(4,8,0),"wall")
	tests["entry_cut"]=state.apply(Vector3i(4,7,1),"wall")=="Ostatnie przejście do bossa"
	var output:=OS.get_environment("DS_LOGIC_FILE")
	if output.is_empty(): output="res://reports/SPRINT-01/native/logika.json"
	var f:=FileAccess.open(output,FileAccess.WRITE)
	f.store_string(JSON.stringify(tests,"  "))
	f.close()
	print(JSON.stringify(tests))
	quit(1 if false in tests.values() else 0)
