extends Camera3D
## Orthographic size is the visible vertical span. Perspective uses the same span at the pivot.
@export var overview_size := 21.8
@export_range(3,10) var detail_size := 4.2
@export_range(25,40) var strategic_limit := 29.0
@export_range(0.1,2.0) var pan_speed := 0.72
@export_range(30,180) var orbit_speed := 82.0
@export_range(0.05,0.8) var mouse_sensitivity := 0.28
@export_range(3,25) var response := 13.0
@export var default_yaw := 38.3
@export var default_pitch := 43.0
@export_range(28,55) var perspective_fov := 38.0
@export var perspective_view := false
const PITCH_MIN := 24.0
const PITCH_MAX := 74.0
var focus := Vector3.ZERO
var yaw := 0.0
var pitch := 43.0
var target_focus := Vector3.ZERO
var target_yaw := 0.0
var target_pitch := 43.0
var target_span := 21.8
var dragging := false

func _ready() -> void:
	fov=perspective_fov
	reset_view()
func reset_view() -> void:
	dragging=false
	set_view(Vector3.ZERO,default_yaw,default_pitch,overview_size)
func set_view(point: Vector3, heading: float, incline: float, span: float) -> void:
	target_focus=point.clamp(Vector3(-9,0,-9),Vector3(9,0,9))
	target_yaw=wrapf(heading,-180.0,180.0)
	target_pitch=clampf(incline,PITCH_MIN,PITCH_MAX)
	target_span=clampf(span,detail_size,strategic_limit)
	focus=target_focus
	yaw=target_yaw
	pitch=target_pitch
	size=target_span
	update_view()
func update_view() -> void:
	projection=PROJECTION_PERSPECTIVE if perspective_view else PROJECTION_ORTHOGONAL
	var h:=deg_to_rad(yaw)
	var v:=deg_to_rad(pitch)
	var distance:=size/(2.0*tan(deg_to_rad(perspective_fov)*.5))
	var pivot:=focus+Vector3.UP*lerpf(1.42,.77,clampf((size-detail_size)/(overview_size-detail_size),0,1))
	position=pivot+Vector3(sin(h)*cos(v),sin(v),cos(h)*cos(v))*distance
	look_at(pivot)
func zoom(step: float) -> void:
	target_span=clampf(target_span*pow(1.16,step),detail_size,strategic_limit)
func _input(event: InputEvent) -> void:
	# Continue an already acquired drag across HUD; release even over the toolbar.
	if not dragging: return
	if event is InputEventMouseMotion:
		target_yaw=wrapf(target_yaw-event.relative.x*mouse_sensitivity,-180,180)
		target_pitch=clampf(target_pitch+event.relative.y*mouse_sensitivity,PITCH_MIN,PITCH_MAX)
		get_viewport().set_input_as_handled()
	elif event is InputEventMouseButton:
		if event.button_index==MOUSE_BUTTON_MIDDLE and not event.pressed:
			dragging=false
		get_viewport().set_input_as_handled()
func _unhandled_input(event: InputEvent) -> void:
	if event is InputEventMouseButton and event.button_index==MOUSE_BUTTON_MIDDLE and event.pressed:
		if get_viewport().gui_get_hovered_control()==null:
			dragging=true
			get_viewport().set_input_as_handled()
func _notification(what: int) -> void:
	if what==NOTIFICATION_APPLICATION_FOCUS_OUT:
		dragging=false
func _process(delta: float) -> void:
	if not dragging and get_viewport().gui_get_hovered_control()==null:
		var turn:=int(Input.is_key_pressed(KEY_E))-int(Input.is_key_pressed(KEY_Q))
		var tilt:=int(Input.is_key_pressed(KEY_PAGEUP))-int(Input.is_key_pressed(KEY_PAGEDOWN))
		target_yaw=wrapf(target_yaw+turn*orbit_speed*delta,-180,180)
		target_pitch=clampf(target_pitch+tilt*orbit_speed*.55*delta,PITCH_MIN,PITCH_MAX)
		var axes:=Vector2(
			int(Input.is_key_pressed(KEY_D) or Input.is_key_pressed(KEY_RIGHT))-int(Input.is_key_pressed(KEY_A) or Input.is_key_pressed(KEY_LEFT)),
			int(Input.is_key_pressed(KEY_S) or Input.is_key_pressed(KEY_DOWN))-int(Input.is_key_pressed(KEY_W) or Input.is_key_pressed(KEY_UP)))
		var right:=global_basis.x.slide(Vector3.UP).normalized()
		var back:=global_basis.z.slide(Vector3.UP).normalized()
		var shift:=(right*axes.x+back*axes.y).normalized()*delta*target_span*pan_speed
		target_focus=(target_focus+shift).clamp(Vector3(-9,0,-9),Vector3(9,0,9))
	var t:=1.0-exp(-response*delta)
	yaw=rad_to_deg(lerp_angle(deg_to_rad(yaw),deg_to_rad(target_yaw),t))
	pitch=lerpf(pitch,target_pitch,t)
	size=lerpf(size,target_span,t)
	focus=focus.lerp(target_focus,t)
	update_view()
