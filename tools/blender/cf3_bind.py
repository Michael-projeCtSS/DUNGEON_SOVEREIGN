"""Preserve original 4K unwrapped geometry. Use remeshed rig only as weight donor."""
import sys
sys.path.insert(0,'tools/blender')
from cf3_reference import *
o=source()
o.data.transform(o.matrix_world);o.matrix_world=Matrix.Identity(4)
bpy.context.view_layer.update()
o.name=k+'_Base'
out=r/'Import'/k
a0=H-(.15 if k=='Orc' else .157)
xc=.051
for side in [-1,1]:
 print('STATS eye surface',side,[round(o.ray_cast((side*(xc+i/1000),-2,a0),(0,1,0))[1].y,4) for i in [-25,-18,-10,0,10,18,25]],flush=True)
stats=dict(id=k,height=H,master=len(o.data.polygons),lod=[])
def active(ob):
 bpy.ops.object.select_all(action='DESELECT');ob.select_set(True);bpy.context.view_layer.objects.active=ob
def reduce(o,target):
 active(o)
 # Uniform quadric error across the entire body. Zero-weight protected
 # groups can freeze whole regions and starve joints of triangles.
 dec=o.modifiers.new('Preserve','DECIMATE');dec.ratio=target/len(o.data.polygons)
 bpy.ops.object.modifier_apply(modifier=dec.name)
 o.data.update()
 print('STATS LOD',len(o.data.polygons),flush=True)
reduce(o,294000 if k=='Orc' else 241000)
view(o,'Blender')
bpy.ops.import_scene.fbx(filepath=str(r/(k+'Rig.fbx')),use_anim=False)
donor=next(ob for ob in bpy.context.scene.objects if ob.type=='MESH' and ob!=o)
arm=donor.find_armature()
arm.animation_data_clear()
for bone in arm.pose.bones:bone.matrix_basis.identity()
bpy.context.view_layer.update()
co=bounds(donor);lo=co.min(0);hi=co.max(0)
scale=H/(hi[2]-lo[2])
arm.matrix_world=Matrix.Scale(scale,4)@arm.matrix_world
bpy.context.view_layer.update()
print('STATS arm',arm.matrix_world,'donor',bounds(donor).max(0),flush=True)
stats.update(bones=len(arm.data.bones),rigScale=float(scale),proxy=len(donor.data.polygons))
active(o)
for g in donor.vertex_groups:o.vertex_groups.new(name=g.name)
mod=o.modifiers.new('Weights','DATA_TRANSFER');mod.object=donor
mod.use_vert_data=True;mod.data_types_verts={'VGROUP_WEIGHTS'};mod.vert_mapping='POLYINTERP_NEAREST'
bpy.ops.object.modifier_apply(modifier=mod.name)
bpy.data.objects.remove(donor,do_unlink=True)
o.parent=arm;o.matrix_parent_inverse=arm.matrix_world.inverted()
bpy.context.view_layer.update()
x,y,z=bounds(o).T
ix=np.where((z>H-(.273 if k=='Orc' else .319))&(abs(x)<(.195 if k=='Orc' else .37)))[0].tolist()
for group in o.vertex_groups:group.remove(ix)
o.vertex_groups['mixamorig:Head'].add(ix,1,'REPLACE')
bpy.ops.object.vertex_group_limit_total(group_select_mode='ALL',limit=4)
bpy.ops.object.vertex_group_normalize_all(lock_active=False)
stats['unweighted']=sum(sum(g.weight for g in v.groups)<.99 for v in o.data.vertices)
print('STATS residual',stats['unweighted'],flush=True)
assert stats['unweighted']==0
o.modifiers.new('Bind','ARMATURE').object=arm
for im in list(bpy.data.images):
 if im.name not in {'Render Result','Viewer Node'} and not im.packed_file and im.has_data:im.pack()
bpy.ops.wm.save_as_mainfile(filepath=str(r/(k+'Bind.blend')))
(p/(k+'Bind.json')).write_text(json.dumps(stats,indent=2))