extends CanvasLayer
signal action(id: String)
var tool_label: Label
var message: Label
var buttons := {}
var panel: PanelContainer
var timeout: Timer
func style(bg: Color, border: Color) -> StyleBoxFlat:
	var s:=StyleBoxFlat.new()
	s.bg_color=bg
	s.border_color=border
	s.set_border_width_all(1)
	s.set_corner_radius_all(5)
	s.content_margin_left=12
	s.content_margin_right=12
	s.content_margin_top=7
	s.content_margin_bottom=7
	return s
func _ready() -> void:
	panel=PanelContainer.new()
	add_child(panel)
	panel.set_anchors_and_offsets_preset(Control.PRESET_CENTER_BOTTOM)
	panel.grow_horizontal=Control.GROW_DIRECTION_BOTH
	panel.grow_vertical=Control.GROW_DIRECTION_BEGIN
	panel.offset_top=-71
	panel.offset_bottom=-17
	panel.add_theme_stylebox_override("panel",style(Color("#202333ef"),Color("#b28a58")))
	var row:=HBoxContainer.new()
	row.add_theme_constant_override("separation",7)
	panel.add_child(row)
	tool_label=Label.new()
	tool_label.custom_minimum_size.x=124
	tool_label.add_theme_color_override("font_color",Color("#f5d399"))
	row.add_child(tool_label)
	for entry in [["wall","Ściana  1"],["remove","Rozbierz  2"],["undo","Cofnij  Z"],["cancel","Anuluj  Esc"],["reset","Widok  R"]]:
		var button:=Button.new()
		button.text=entry[1]
		button.focus_mode=Control.FOCUS_NONE
		button.mouse_default_cursor_shape=Control.CURSOR_POINTING_HAND
		button.add_theme_font_size_override("font_size",15)
		button.add_theme_stylebox_override("normal",style(Color("#303446"),Color("#636276")))
		button.add_theme_stylebox_override("hover",style(Color("#4b4250"),Color("#f2c282")))
		button.add_theme_stylebox_override("pressed",style(Color("#64513d"),Color("#f2c282")))
		button.tooltip_text="WASD / strzałki · Q/E obrót · ŚPM przeciągnij · PgUp/PgDn kąt · kółko zoom · R przywraca widok" if entry[0]=="reset" else entry[1]
		row.add_child(button)
		buttons[entry[0]]=button
		button.pressed.connect(func(): action.emit(entry[0]))
	message=Label.new()
	add_child(message)
	message.set_anchors_and_offsets_preset(Control.PRESET_CENTER_BOTTOM)
	message.grow_horizontal=Control.GROW_DIRECTION_BOTH
	message.offset_top=-112
	message.offset_bottom=-82
	message.mouse_filter=Control.MOUSE_FILTER_IGNORE
	message.add_theme_stylebox_override("normal",style(Color("#30232bec"),Color("#af7759")))
	message.hide()
	timeout=Timer.new()
	timeout.one_shot=true
	timeout.wait_time=2.2
	add_child(timeout)
	timeout.timeout.connect(message.hide)
	update("none",false)
func update(tool: String, has_undo: bool) -> void:
	tool_label.text={"wall":"◆  Budowanie","remove":"◇  Rozbiórka","none":"◇  Oglądanie"}[tool]
	buttons.undo.disabled=not has_undo
	buttons.cancel.disabled=tool=="none"
	for id in ["wall","remove"]:
		buttons[id].modulate=Color("#ffe093") if id==tool else Color.WHITE
func say(text: String) -> void:
	message.text=text
	message.show()
	timeout.start()
