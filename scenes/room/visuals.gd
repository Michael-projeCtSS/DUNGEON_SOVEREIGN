extends Node3D
const Layout = preload("res://scenes/room/layout.gd")
const NAMES := ["floor","wall","pillar","entrance","torch","dais","chest","trap","boss","tank","healer","ranger","mage","duelist","standard"]
var kit := {}
var built := {}
var figures := {}
var ghost: Node3D
var ghost_mats := {}

func spawn(id: String, at: Vector3, yaw:=0.0, sizing:=Vector3.ONE) -> Node3D:
	var node: Node3D=kit[id].instantiate()
	add_child(node)
	node.position=at
	node.rotation.y=yaw
	node.scale=sizing
	return node

func _ready() -> void:
	for id in NAMES: kit[id]=load("res://assets/generated/s01/%s.glb"%id)
	var stone:=ShaderMaterial.new()
	stone.shader=preload("res://scenes/room/hewn_slate.gdshader")
	for z in Layout.SIZE:
		for x in Layout.SIZE:
			var tile:=spawn("floor",Layout.center(Vector2i(x,z)),PI*.5*((x*7+z*13+x*z)%4))
			var parts:=tile.find_children("*","MeshInstance3D",true,false)
			if tile is MeshInstance3D: parts.append(tile)
			for part in parts:
				for surface in part.mesh.get_surface_count():
					if part.get_active_material(surface).resource_name=="paving":
						part.set_surface_override_material(surface,stone)
	for i in Layout.SIZE:
		var t: float=(i-4)*Layout.STEP
		spawn("wall",Vector3(t,0,-9))
		spawn("wall",Vector3(-9,0,t),PI/2)
		if i!=4: spawn("wall",Vector3(t,0,9),PI,Vector3(1,.25,1))
		spawn("wall",Vector3(9,0,t),-PI/2,Vector3(1,.25,1))
	for i in [-9,-3,3,9]:
		spawn("pillar",Vector3(i,0,-9))
		if i!=-9: spawn("pillar",Vector3(-9,0,i))
	spawn("entrance",Vector3(0,0,9))
	for column in [-2,0,2]:
		spawn("standard",Vector3(column,0,-8.60))
	spawn("dais",Layout.center(Layout.BOSS))
	figures["boss"]=spawn("boss",Layout.center(Layout.BOSS)+Vector3.UP*.45,-.18,Vector3.ONE*1.68)
	for role in Layout.PARTY:
		figures[role]=spawn(role,Layout.center(Layout.PARTY[role]),-1.6 if role=="tank" else -2.05,Vector3.ONE*1.14)
	for c: Vector2i in Layout.CHESTS: spawn("chest",Layout.center(c),-.4)
	spawn("trap",Layout.center(Layout.TRAP))
	for c: Vector2i in Layout.TORCHES:
		var t := spawn("torch",Layout.center(c))
		var light := OmniLight3D.new()
		t.add_child(light)
		light.position.y=1.6
		light.light_color=Color("#ffb263")
		light.light_energy=1.48
		light.omni_range=5
	# Dark bevelled foundation with a low brass line, visible below the tile lip.
	for layer in [0,1]:
		var base:=MeshInstance3D.new()
		var mesh:=BoxMesh.new()
		mesh.size=Vector3(18.35,.20 if layer==1 else .62,18.35)
		base.mesh=mesh
		var m:=StandardMaterial3D.new()
		m.albedo_color=Color("#866342") if layer==1 else Color("#363446")
		base.material_override=m
		base.position.y=-.37 if layer==1 else -.71
		add_child(base)
	var ground:=MeshInstance3D.new()
	var plane:=PlaneMesh.new()
	plane.size=Vector2(200,200)
	ground.mesh=plane
	var ground_mat:=StandardMaterial3D.new()
	ground_mat.albedo_color=Color("#1c2231")
	ground.material_override=ground_mat
	ground.position.y=-1.05
	add_child(ground)
	var sun:=DirectionalLight3D.new()
	add_child(sun)
	sun.rotation_degrees=Vector3(-54,-30,0)
	sun.light_color=Color("#ffdfb2")
	sun.light_energy=.68
	sun.shadow_enabled=true
	var world:=WorldEnvironment.new()
	var env:=Environment.new()
	env.background_mode=Environment.BG_COLOR
	env.background_color=Color("#263345")
	env.ambient_light_source=Environment.AMBIENT_SOURCE_COLOR
	env.ambient_light_color=Color("#c1cde3")
	env.ambient_light_energy=.38
	env.tonemap_mode=Environment.TONE_MAPPER_FILMIC
	world.environment=env
	add_child(world)
	for okay in [true,false]:
		var m:=StandardMaterial3D.new()
		m.shading_mode=BaseMaterial3D.SHADING_MODE_UNSHADED
		m.transparency=BaseMaterial3D.TRANSPARENCY_ALPHA
		m.albedo_color=Color(.10,1,.75,.66) if okay else Color(1,.14,.18,.76)
		ghost_mats[okay]=m
	ghost=spawn("wall",Vector3.ZERO)
	ghost.hide()

func position_wall(node: Node3D, edge: Vector3i) -> void:
	node.position=Layout.edge_center(edge)
	node.rotation.y=PI/2 if edge.z==0 else 0.0
func preview(edge: Vector3i, okay: bool) -> void:
	position_wall(ghost,edge)
	ghost.position.y=.045
	ghost.scale=Vector3(1.025,1.04,1.08)
	for mesh in ghost.find_children("*","MeshInstance3D",true,false):
		mesh.material_override=ghost_mats[okay]
		mesh.cast_shadow=GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
	if ghost is MeshInstance3D:
		ghost.set("material_override",ghost_mats[okay])
	ghost.show()
func set_built(edge: Vector3i, present: bool) -> void:
	if present and not built.has(edge):
		var node:=spawn("wall",Vector3.ZERO)
		position_wall(node,edge)
		built[edge]=node
	elif not present and built.has(edge):
		built[edge].queue_free()
		built.erase(edge)
