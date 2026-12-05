extends Node3D
const Layout = preload("res://scenes/room/layout.gd")
const Construction = preload("res://scenes/room/construction.gd")
@onready var camera = $Camera
@onready var visuals = $Architecture
@onready var hud = $HUD
var state := Construction.new()
var tool := "none"
var last_edge := Vector3i(-100,-100,-1)
var dirty := true

func _ready() -> void:
	hud.action.connect(choose)
func choose(id: String) -> void:
	match id:
		"wall","remove": tool=id
		"cancel": tool="none"
		"reset": camera.reset_view()
		"undo":
			var change:=state.undo()
			if not change.is_empty():
				visuals.set_built(change.edge,state.walls.has(change.edge))
	dirty=true
	visuals.ghost.hide()
	hud.update(tool,not state.history.is_empty())

func pick(screen: Vector2) -> Variant:
	if tool=="remove":
		var module = visuals.hit_built(camera.project_ray_origin(screen),camera.project_ray_normal(screen))
		if module!=null: return module
	var hit = Plane(Vector3.UP,0).intersects_ray(camera.project_ray_origin(screen),camera.project_ray_normal(screen))
	if hit==null or absf(hit.x)>9.45 or absf(hit.z)>9.45: return null
	return Layout.snap(hit)
func _process(_delta: float) -> void:
	if tool=="none" or camera.dragging or get_viewport().gui_get_hovered_control()!=null:
		visuals.ghost.hide()
		return
	var edge = pick(get_viewport().get_mouse_position())
	if edge==null:
		visuals.ghost.hide()
		return
	if dirty or edge!=last_edge or not visuals.ghost.visible:
		visuals.preview(edge,state.reason(edge,tool).is_empty())
		last_edge=edge
		dirty=false
func _unhandled_input(event: InputEvent) -> void:
	if event is InputEventKey and event.pressed and not event.echo:
		var action: String={KEY_1:"wall",KEY_2:"remove",KEY_Z:"undo",KEY_ESCAPE:"cancel",KEY_R:"reset"}.get(event.keycode,"")
		if action!="":
			choose(action)
			get_viewport().set_input_as_handled()
	if event is InputEventMouseButton and event.pressed:
		if camera.dragging or (event.button_mask & MOUSE_BUTTON_MASK_MIDDLE)!=0: return
		if hud.panel.get_global_rect().has_point(event.position):
			return
		if event.button_index==MOUSE_BUTTON_WHEEL_UP: camera.zoom(-1)
		elif event.button_index==MOUSE_BUTTON_WHEEL_DOWN: camera.zoom(1)
		elif event.button_index==MOUSE_BUTTON_RIGHT: choose("cancel")
		elif event.button_index==MOUSE_BUTTON_LEFT and tool!="none":
			var edge = pick(event.position)
			if edge==null:
				hud.say("Wskaż krawędź pola w komnacie")
				return
			var error:=state.apply(edge,tool)
			if error.is_empty():
				visuals.set_built(edge,state.walls.has(edge))
				hud.update(tool,true)
			else: hud.say(error)
			dirty=true
