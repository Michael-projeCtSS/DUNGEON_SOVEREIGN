extends Node3D
const Layout = preload("res://scenes/room/layout.gd")
const NAMES := ["floor","wall","pillar","entrance","torch","dais","chest","trap","boss","tank","healer","ranger","mage","duelist","standard","arch"]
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
	if id in ["pillar","wall","entrance","dais","torch","standard","trap"]:
		dress_masonry(node)
	return node

var cutaway := preload("res://scenes/room/architecture_visibility.gd").new()

var masonry := {}
func masonry_material(base: StandardMaterial3D) -> StandardMaterial3D:
	if masonry.has(base): return masonry[base]
	var m:=base.duplicate() as StandardMaterial3D
	m.uv1_triplanar=true
	m.uv1_world_triplanar=true
	m.uv1_scale=Vector3.ONE*.28
	m.albedo_color=Color("#9197a3") if base.resource_name in ["cap","sand"] else Color("#768393")
	m.albedo_texture=preload("res://assets/generated/s01a/basalt.webp")
	masonry[base]=m
	return m

func dress_masonry(model: Node3D) -> void:
	var meshes:=model.find_children("*","MeshInstance3D",true,false)
	if model is MeshInstance3D: meshes.append(model)
	for child in meshes:
		for index in child.mesh.get_surface_count():
			var base=child.get_active_material(index)
			if base is StandardMaterial3D and base.resource_name in ["ash","cap","sand","basalt","slate"]:
				child.set_surface_override_material(index,masonry_material(base))

func boundary(id: String, at: Vector3, yaw: float, normal: Vector3) -> void:
	var model:=spawn(id,at,yaw)
	cutaway.register(model,normal)

func lantern(at: Vector3, tint: Color, energy: float, reach: float) -> void:
	var light:=OmniLight3D.new()
	add_child(light)
	light.position=at
	light.light_color=tint
	light.light_energy=energy
	light.omni_range=reach

func paving(at: Vector3, stone: Material) -> void:
	var tile:=spawn("floor",at)
	var parts:=tile.find_children("*","MeshInstance3D",true,false)
	if tile is MeshInstance3D: parts.append(tile)
	for part in parts:
		for i in part.mesh.get_surface_count():
			if part.get_active_material(i).resource_name=="paving":
				part.set_surface_override_material(i,stone)

func _ready() -> void:
	add_child(cutaway)
	for id in NAMES:
		kit[id]=load("res://assets/generated/s01a/%s.glb"%id)
	var stone:=ShaderMaterial.new()
	stone.shader=preload("res://scenes/room/hewn_slate.gdshader")
	stone.set_shader_parameter("slate",preload("res://assets/generated/s01a/slate.webp"))
	stone.set_shader_parameter("basalt",preload("res://assets/generated/s01a/basalt.webp"))
	for z in Layout.SIZE:
		for x in Layout.SIZE: paving(Layout.center(Vector2i(x,z)),stone)
	for normal: Vector3 in [Vector3.BACK,Vector3.LEFT,Vector3.FORWARD,Vector3.RIGHT]:
		var right:=Vector3(normal.z,0,-normal.x)
		var heading:=atan2(-normal.x,-normal.z)
		for index in range(-4,5):
			var at:=normal*9.0+right*index*2.0
			var gate:=normal==Vector3.BACK and index==0
			var id: String="entrance" if gate else ("arch" if absi(index)%3==1 else "wall")
			boundary(id,at,heading,normal)
			if absi(index)==2: boundary("standard",at-normal*.38,heading,normal)
		for shift in [-9,-3,3]:
			boundary("pillar",normal*9+right*shift,heading,normal)
	# Fragments of the sunken outer cloister frame the playable bay.
	for side in [-1,1]:
		for i in range(-4,5):
			for point in [Vector3(i*2,-2.32,side*13), Vector3(side*13,-2.32,i*2)]:
				if absf(point.x)<3.5 and point.z>0: continue
				var outward:=Vector3(signf(point.x),0,0) if absf(point.x)>12 else Vector3(0,0,signf(point.z))
				var heading:=atan2(-outward.x,-outward.z)
				if i%3==0:
					boundary("pillar",point,heading,outward)
				else:
					spawn("wall",point,heading,Vector3(1,.26+.10*absi(i%3),1))
	# A descending passage continues beyond the threshold, outside the building grid.
	for step in range(5):
		for lane in range(-1,2): paving(Vector3(lane*2,-.12*(step+1),10+step*2),stone)
	for side in [-1,1]:
		for z in [11,15,19]:
			boundary("arch",Vector3(side*3.35,-.65,z),-side*PI/2,Vector3.BACK)
	spawn("dais",Layout.center(Layout.BOSS))
	figures["boss"]=spawn("boss",Layout.center(Layout.BOSS)+Vector3.UP*.43,.24)
	var facing: Dictionary={"tank":.20,"healer":.54,"duelist":-.53,"mage":-.24,"ranger":.72}
	for role in Layout.PARTY:
		figures[role]=spawn(role,Layout.center(Layout.PARTY[role]),facing[role])
	for c: Vector2i in Layout.CHESTS: spawn("chest",Layout.center(c),-.4)
	spawn("trap",Layout.center(Layout.TRAP))
	for c: Vector2i in Layout.TORCHES:
		var pos:=Layout.center(c)
		spawn("torch",pos)
		lantern(pos+Vector3.UP*1.82,Color("#ffaa5c"),1.75,6.2)
	lantern(Layout.center(Layout.BOSS)+Vector3(1,2.4,-1.7),Color("#66dae6"),2.8,5.5)
	lantern(Vector3(-.8,3.8,5.2),Color("#f8dea8"),1.22,5.4)
	lantern(Layout.center(Layout.TRAP)+Vector3.UP*.7,Color("#44e5ea"),1.4,2.8)
	var ground:=MeshInstance3D.new()
	var plane:=PlaneMesh.new()
	plane.size=Vector2(220,220)
	ground.mesh=plane
	var ground_mat:=StandardMaterial3D.new()
	ground_mat.albedo_texture=preload("res://assets/generated/s01a/basalt.webp")
	ground_mat.uv1_scale=Vector3(24,24,1)
	ground_mat.albedo_color=Color("#394252")
	ground.material_override=ground_mat
	ground.position.y=-2.35
	add_child(ground)
	var sun:=DirectionalLight3D.new()
	add_child(sun)
	sun.rotation_degrees=Vector3(-49,-32,0)
	sun.light_color=Color("#ffe3c3")
	sun.light_energy=.56
	sun.shadow_enabled=true
	var world:=WorldEnvironment.new()
	var env:=Environment.new()
	env.background_mode=Environment.BG_COLOR
	env.background_color=Color("#243548")
	env.ambient_light_source=Environment.AMBIENT_SOURCE_COLOR
	env.ambient_light_color=Color("#c5d5ef")
	env.ambient_light_energy=.41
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
		cutaway.register(node,Vector3.ZERO)
	elif not present and built.has(edge):
		cutaway.modules.erase(built[edge])
		built[edge].queue_free()
		built.erase(edge)

func _process(delta: float) -> void:
	var camera:=get_viewport().get_camera_3d()
	if camera: cutaway.update(camera,figures,delta)

func hit_built(origin: Vector3, ray: Vector3) -> Variant:
	var nearest = null
	var distance := INF
	for edge in built:
		var node: Node3D=built[edge]
		var inv:=node.global_transform.affine_inverse()
		var hit = AABB(Vector3(-1,0,-.37),Vector3(2,3.12,.74)).intersects_ray(inv*origin,inv.basis*ray)
		if hit!=null:
			var depth:=origin.distance_to(node.global_transform*Vector3(hit))
			if depth<distance:
				distance=depth
				nearest=edge
	return nearest
