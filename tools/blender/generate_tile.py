"""Procedural starter asset; run only inside Blender, outputs an unapproved test GLB."""
from pathlib import Path
import bpy
root = Path(__file__).resolve().parents[2]
out = root / 'assets' / 'generated'; out.mkdir(parents=True, exist_ok=True)
bpy.ops.object.select_all(action='SELECT'); bpy.ops.object.delete(use_global=False)
mat = bpy.data.materials.new('Slate'); mat.diffuse_color = (.18,.23,.27,1)
if mat.node_tree is None:
    mat.use_nodes = True
shader = next(node for node in mat.node_tree.nodes if node.type == 'BSDF_PRINCIPLED')
shader.inputs['Base Color'].default_value = mat.diffuse_color
for i in range(2):
    for j in range(2):
        bpy.ops.mesh.primitive_cube_add(size=1, location=(i-.5,j-.5,.10))
        obj=bpy.context.object; obj.name=f'Tile_{i}_{j}'; obj.scale=(.96,.96,.20)
        bpy.ops.object.transform_apply(location=False,rotation=False,scale=True)
        bevel=obj.modifiers.new('Edge bevel','BEVEL'); bevel.width=.035; bevel.segments=2
        obj.data.materials.append(mat)
bpy.ops.wm.save_as_mainfile(filepath=str(root/'art'/'source'/'test_tile.blend'))
bpy.ops.export_scene.gltf(filepath=str(out/'test_tile.glb'), export_format='GLB', export_apply=True)
