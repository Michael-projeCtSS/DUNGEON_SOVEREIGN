extends Camera3D
@export_range(10,38) var overview_size := 21.8
@export_range(8,22) var detail_size := 15.0
@export var angle_offset := Vector3(15,21,19)
var focus := Vector3.ZERO
func _ready() -> void:
	projection=PROJECTION_ORTHOGONAL
	reset_view()
func reset_view() -> void:
	size=overview_size
	focus=Vector3.ZERO
	update_view()
func update_view() -> void:
	position=focus+angle_offset
	look_at(focus)
func zoom(step: float) -> void:
	var before:=size
	size=clampf(size+step*1.6,detail_size,overview_size+2)
	focus.z=clampf(focus.z+(before-size)*.22,-5,5)
	update_view()
func _process(delta: float) -> void:
	if get_viewport().gui_get_hovered_control() != null: return
	var axes := Vector2(
		float(Input.is_key_pressed(KEY_D) or Input.is_key_pressed(KEY_RIGHT))-float(Input.is_key_pressed(KEY_A) or Input.is_key_pressed(KEY_LEFT)),
		float(Input.is_key_pressed(KEY_S) or Input.is_key_pressed(KEY_DOWN))-float(Input.is_key_pressed(KEY_W) or Input.is_key_pressed(KEY_UP)))
	if axes.is_zero_approx(): return
	var right := global_basis.x.slide(Vector3.UP).normalized()
	var back := global_basis.z.slide(Vector3.UP).normalized()
	var shift := (right*axes.x+back*axes.y).normalized()*delta*size*0.65
	focus=(focus+shift).clamp(Vector3(-5,0,-5),Vector3(5,0,5))
	update_view()
