extends Node3D
## Technical scene: build grid with placeholder geometry, not final artwork.
const N: int = 9
var tiles: Dictionary = {}
var camera: Camera3D
var tile_mat: StandardMaterial3D
var wall_mat: StandardMaterial3D

func _ready() -> void:
    tile_mat = StandardMaterial3D.new()
    tile_mat.albedo_color = Color("56616a")
    wall_mat = StandardMaterial3D.new()
    wall_mat.albedo_color = Color("9b8464")
    for x in range(N):
        for z in range(N):
            add_box(Vector3(x * 2, -0.15, z * 2), Vector3(1.94, 0.3, 1.94), tile_mat)
    camera = Camera3D.new()
    add_child(camera)
    camera.position = Vector3(24, 23, 24)
    camera.look_at(Vector3(8, 0, 8))
    camera.projection = Camera3D.PROJECTION_ORTHOGONAL
    camera.size = 27.0
    camera.current = true
    var light := DirectionalLight3D.new()
    add_child(light)
    light.rotation_degrees = Vector3(-55, -35, 0)
    light.shadow_enabled = true
    var env := WorldEnvironment.new()
    env.environment = Environment.new()
    env.environment.background_mode = Environment.BG_COLOR
    env.environment.background_color = Color("17212c")
    env.environment.ambient_light_source = Environment.AMBIENT_SOURCE_COLOR
    env.environment.ambient_light_color = Color("a0b7d1")
    env.environment.ambient_light_energy = 0.6
    add_child(env)
    var layer := CanvasLayer.new()
    add_child(layer)
    var label := Label.new()
    label.position = Vector2(24, 18)
    label.text = "DUNGEON SOVEREIGN | S00 technical grid\nLMB: build wall   RMB: remove wall   Wheel: zoom"
    layer.add_child(label)

func add_box(pos: Vector3, dims: Vector3, mat: Material) -> MeshInstance3D:
    var node := MeshInstance3D.new()
    var box := BoxMesh.new()
    box.size = dims
    node.mesh = box
    node.material_override = mat
    add_child(node)
    node.position = pos
    return node

func _unhandled_input(event: InputEvent) -> void:
    if event is InputEventMouseButton and event.pressed:
        if event.button_index == MOUSE_BUTTON_WHEEL_UP:
            camera.size = maxf(10.0, camera.size - 2.0)
            return
        if event.button_index == MOUSE_BUTTON_WHEEL_DOWN:
            camera.size = minf(40.0, camera.size + 2.0)
            return
        var start: Vector3 = camera.project_ray_origin(event.position)
        var direction: Vector3 = camera.project_ray_normal(event.position)
        var hit = Plane(Vector3.UP, 0.0).intersects_ray(start, direction)
        if hit == null:
            return
        var key := Vector2i(roundi(hit.x / 2.0), roundi(hit.z / 2.0))
        if key.x < 0 or key.y < 0 or key.x >= N or key.y >= N:
            return
        if event.button_index == MOUSE_BUTTON_LEFT and not tiles.has(key):
            tiles[key] = add_box(Vector3(key.x * 2, 1, key.y * 2), Vector3(1.9, 2, 1.9), wall_mat)
        elif event.button_index == MOUSE_BUTTON_RIGHT and tiles.has(key):
            tiles[key].queue_free()
            tiles.erase(key)
