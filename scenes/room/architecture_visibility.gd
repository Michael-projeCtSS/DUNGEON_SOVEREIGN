extends Node
## Only the render roots change height. The construction graph stays in room.state.
var enabled := true
var modules := {}
var cut_count := 0

func register(node: Node3D, outward: Vector3) -> void:
	modules[node] = {"normal":outward, "height":node.scale.y}

func update(camera: Camera3D, figures: Dictionary, delta: float) -> void:
	var direction := camera.global_basis.z.slide(Vector3.UP).normalized()
	var subjects: Array[Vector3] = []
	for unit: Node3D in figures.values():
		subjects.append(unit.global_position + Vector3.UP * 0.9)
	var weight := 1.0-exp(-14.0*delta)
	cut_count = 0
	for node: Node3D in modules:
		var record: Dictionary = modules[node]
		var normal: Vector3 = record.normal
		var cut := false
		if enabled:
			if not normal.is_zero_approx():
				var sight := direction
				if camera.projection == Camera3D.PROJECTION_PERSPECTIVE:
					sight = (camera.global_position-node.global_position).slide(Vector3.UP).normalized()
				cut = sight.dot(normal) > 0.09
			else:
				for point in subjects:
					if blocks_subject(camera,node,point):
						cut = true
						break
		if cut: cut_count += 1
		var h: float = record.height
		node.scale.y = lerpf(node.scale.y,h*(0.075 if cut else 1.0),weight)

func blocks_subject(camera: Camera3D, wall: Node3D, subject: Vector3) -> bool:
	var pixel := camera.unproject_position(subject)
	var origin := camera.project_ray_origin(pixel)
	var ray := camera.project_ray_normal(pixel)
	var inv := Transform3D(Basis(Vector3.UP,wall.rotation.y),wall.global_position).affine_inverse()
	var hit = AABB(Vector3(-1.06,0,-0.46),Vector3(2.12,3.2,0.92)).intersects_ray(inv*origin,inv.basis*ray)
	return hit != null and (inv*origin).distance_to(hit) < origin.distance_to(subject)
