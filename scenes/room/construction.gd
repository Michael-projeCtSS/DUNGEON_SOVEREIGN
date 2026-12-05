extends RefCounted
const Layout = preload("res://scenes/room/layout.gd")
var walls := {}
var history: Array[Dictionary] = []

func reason(edge: Vector3i, tool: String) -> String:
	var a := Vector2i(edge.x,edge.y)
	var b := Layout.other(edge)
	if not Layout.inside(a) or not Layout.inside(b):
		return "Granica komnaty"
	if tool == "remove":
		return "" if walls.has(edge) else "Tu nie ma zbudowanej ściany"
	if tool != "wall":
		return "Wybierz narzędzie"
	if walls.has(edge):
		return "Tu już stoi ściana"
	if Layout.blocked(a) or Layout.blocked(b):
		return "Miejsce zarezerwowane dla wyposażenia"
	if not reachable(edge):
		return "Ostatnie przejście do bossa"
	return ""

func reachable(extra: Vector3i) -> bool:
	var queue: Array[Vector2i] = [Layout.ENTRY]
	var visited := {Layout.ENTRY:true}
	var index := 0
	while index < queue.size():
		var here := queue[index]
		index += 1
		if here == Layout.GOAL:
			return true
		for delta: Vector2i in [Vector2i.LEFT,Vector2i.RIGHT,Vector2i.UP,Vector2i.DOWN]:
			var next := here+delta
			if not Layout.inside(next) or visited.has(next) or Layout.blocked(next):
				continue
			var edge := Layout.edge_for(here,next)
			if edge != extra and not walls.has(edge):
				queue.append(next)
				visited[next]=true
	return false

func apply(edge: Vector3i, tool: String) -> String:
	var error := reason(edge,tool)
	if error.is_empty():
		history.append({"edge":edge,"built":tool=="wall"})
		if tool=="wall": walls[edge]=true
		else: walls.erase(edge)
	return error

func undo() -> Dictionary:
	if history.is_empty(): return {}
	var change: Dictionary=history.pop_back()
	if change.built: walls.erase(change.edge)
	else: walls[change.edge]=true
	return change
