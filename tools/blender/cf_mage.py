"""Private, non-destructive master and gameplay LODs. Run via cf_mage_job.py."""
from pathlib import Path
import bpy, sys, json, hashlib
import numpy as np
from mathutils import Vector
from math import pi
root=Path.cwd()
src=Path(sys.argv[-1])
master=root/'.local/CF2'
out=root/'Unity/DUNGEON SOVEREIGN/Assets/DungeonSovereign/Art/CFMesh/Court'
out.mkdir(parents=True,exist_ok=True)
proof=root/'reports/U09-CF/review/cp002'
data=[]
def draw(o,tex,name,hi):
    s=bpy.context.scene
    s.render.engine='CYCLES'
    s.cycles.device='CPU'
    s.cycles.samples=3
    s.cycles.use_denoising=False
    s.view_settings.view_transform='Standard'
    s.world=bpy.data.worlds.new('Studio');s.world.color=(.025,.032,.044)
    c=bpy.data.cameras.new("Check"); camera=bpy.data.objects.new("Check",c)
    s.collection.objects.link(camera);s.camera=camera;c.type='ORTHO'
    camera.rotation_euler=(pi/2,0,0)
    old=o.data.materials[0]
    mat=bpy.data.materials.new('Check');mat.use_nodes=True
    t=mat.node_tree;t.nodes.clear()
    im=t.nodes.new('ShaderNodeTexImage');im.image=tex
    e=t.nodes.new('ShaderNodeEmission');t.links.new(im.outputs['Color'],e.inputs['Color'])
    t.links.new(e.outputs[0],t.nodes.new('ShaderNodeOutputMaterial').inputs[0])
    o.data.materials[0]=mat
    camera.location=(0,-6,hi-.172);c.ortho_scale=.54*16/9
    s.render.resolution_x=2560;s.render.resolution_y=1440;s.render.resolution_percentage=100
    s.render.image_settings.file_format='PNG';s.render.image_settings.color_mode='RGB'
    s.render.filepath=str(proof/(name+'.png'));bpy.ops.render.render(write_still=True)
    o.data.materials[0]=old
    bpy.data.objects.remove(camera,do_unlink=True)

for file in [root/'.local/meshyCF/HERO-MAGE.glb',src/'.local/meshy/heroes/rig/HERO-MAGE.fbx']:
    bpy.ops.wm.read_factory_settings(use_empty=True)
    raw=file.suffix=='.glb'
    if raw:bpy.ops.import_scene.gltf(filepath=str(file))
    else:bpy.ops.import_scene.fbx(filepath=str(file),use_anim=False)
    o=next(v for v in bpy.context.scene.objects if v.type=='MESH')
    a=o.find_armature()
    if a:
        a.animation_data_clear()
        for b in a.pose.bones:b.matrix_basis.identity()
    bpy.context.view_layer.update()
    w=np.array([tuple(o.matrix_world@v.co) for v in o.data.vertices])
    lo=w.min(0);hi=w.max(0)
    if raw:
        o.location+=Vector((0,0,-lo[2]))
        tex=next(n for n in o.data.materials[0].node_tree.nodes if n.type=='BSDF_PRINCIPLED').inputs['Base Color'].links[0].from_node.image
    else:
        tex=next(i for i in bpy.data.images if 'basecolor' in i.name.lower())
    data.append({'sha256':hashlib.sha256(file.read_bytes()).hexdigest(),'file':file.name,'size':file.stat().st_size,'min':lo.tolist(),'max':hi.tolist(),'tex':list(tex.size),'tri':len(o.data.polygons)})
    draw(o,tex,'Meshy' if raw else 'Blender',hi[2]-lo[2])
    if raw:continue
    for ob in bpy.context.selected_objects:ob.select_set(False)
    o.select_set(True);a.select_set(True);bpy.context.view_layer.objects.active=o
    head=next(b.name for b in a.data.bones if b.name.endswith(':Head'))
    # Only the cranium above the jaw. Keep hands away from this mask.
    skull=[int(i) for i in np.where((w[:,2]>hi[2]-.226)&(np.abs(w[:,0])<.17))[0]]
    changed=sum(o.vertex_groups[head].index not in [g.group for g in o.data.vertices[i].groups if g.weight>.999] for i in skull)
    for group in o.vertex_groups:group.remove(skull)
    o.vertex_groups[head].add(skull,1,'REPLACE')
    data[-1].update(cranium=len(skull),reweighted=changed)
    bpy.ops.wm.save_as_mainfile(filepath=str(master/'Mage.blend'))
    for i,ratio in enumerate([1,.56,.27]):
        original=o.data;o.data=original.copy()
        if i:
            protect=o.vertex_groups.new(name='LOD_cost')
            protect.add(skull,1,'REPLACE')
            dec=o.modifiers.new('Silhouette','DECIMATE');dec.ratio=ratio
            dec.vertex_group=protect.name;dec.invert_vertex_group=True;dec.vertex_group_factor=32
            bpy.ops.object.modifier_move_to_index(modifier=dec.name,index=0)
            bpy.ops.object.modifier_apply(modifier=dec.name)
            o.vertex_groups.remove(o.vertex_groups["LOD_cost"])
        data.append(dict(lod=i,tri=len(o.data.polygons),verts=len(o.data.vertices),uv=len(o.data.uv_layers)))
        bpy.ops.export_scene.fbx(filepath=str(out/f'Mage{i}.fbx'),use_selection=True,object_types={'ARMATURE','MESH'},add_leaf_bones=False,bake_anim=False,apply_unit_scale=True,apply_scale_options='FBX_SCALE_NONE',axis_forward='-Z',axis_up='Y',use_tspace=True,path_mode='STRIP')
        o.data=original
(proof/'mage.json').write_text(json.dumps(data,indent=2))
print('RESULT',data)
