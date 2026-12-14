"""Blender background audit. Read-only FBXs, no scene or material edits on disk.
blender -b --factory-startup -P tools/blender/cf_audit.py -- <Art directory> <output.json>"""
import bpy, sys, json
from pathlib import Path
import numpy as np
from collections import Counter

root, out = map(Path, sys.argv[sys.argv.index('--')+1:])
out.parent.mkdir(exist_ok=True,parents=True)
def points(data,key,width,dtype=np.float32):
    a=np.empty(len(data)*width,dtype=dtype)
    data.foreach_get(key,a)
    return a.reshape(-1,width)
def audit(f):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=str(f.resolve()),use_anim=False)
    obs=bpy.context.scene.objects
    import hashlib
    with f.open('rb') as stream: digest=hashlib.file_digest(stream,'sha256').hexdigest()
    result=dict(sha256=digest,path=f.relative_to(root).as_posix(),meshes=[],bones=0)
    for o in obs:
        if o.type=='ARMATURE':
            result['bones']+=len(o.data.bones)
            if 'Bodies' in f.parts or 'U03F' in f.parts:
                result['joints']={b.name:[round(x,4) for x in o.matrix_world@b.head_local] for b in o.data.bones if not any(k in b.name for k in ('Index','Pinky','Thumb','Middle','Ring'))}
        if o.type!='MESH': continue
        m=o.data
        m.calc_loop_triangles()
        p=points(m.vertices,'co',3)
        p=p@np.array(o.matrix_world.to_3x3()).T+np.array(o.matrix_world.translation)
        tri=points(m.loop_triangles,'vertices',3,np.int32)
        t=p[tri]
        area=.5*np.linalg.norm(np.cross(t[:,1]-t[:,0],t[:,2]-t[:,0]),axis=1)
        w=np.array([sum(g.weight for g in v.groups if g.weight>0) for v in m.vertices])
        n=np.array([sum(g.weight>.0001 for g in v.groups) for v in m.vertices])
        r=dict(name=o.name,verts=len(p),tri=len(t),min=p.min(axis=0).round(4).tolist(),max=p.max(axis=0).round(4).tolist(),
               materials=len(o.material_slots),uv=len(m.uv_layers),degenerate=int((area<1e-11).sum()),skinned=bool(o.find_armature()),blendshapes=len(m.shape_keys.key_blocks)-1 if m.shape_keys else 0)
        if r['skinned']:r.update(unweighted=int((w<.001).sum()),nonunit=int((abs(w-1)>.01).sum()),over4=int((n>4).sum()))
        if m.uv_layers.active:
            uv=points(m.uv_layers.active.data,'uv',2)
            v=uv[points(m.loop_triangles,'loops',3,np.int32)]
            a,b=v[:,1]-v[:,0],v[:,2]-v[:,0]
            ua=.5*abs(a[:,0]*b[:,1]-a[:,1]*b[:,0])
            density=np.sqrt(ua[area>1e-9]/area[area>1e-9])
            r.update(uv_outside=int(((uv<-.001)|(uv>1.001)).any(axis=1).sum()),uv_flat=int((ua<1e-11).sum()),uv_area=round(float(ua.sum()),4),density_p10_50_90=np.percentile(density,[10,50,90]).round(4).tolist() if len(density) else [])
        result['meshes'].append(r)
    return result
rows=[]
for f in sorted(root.rglob('*.fbx')):
    if f.relative_to(root).parts[0] not in ('Characters','Equipment','Environment'): continue
    try: rows.append(audit(f))
    except Exception as e:rows.append(dict(path=f.relative_to(root).as_posix(),error=type(e).__name__+': '+str(e)[:150]))
    if len(rows)%10==0:out.write_text(json.dumps(rows,indent=1))
out.write_text(json.dumps(rows,indent=1))
print('AUDIT',len(rows),sum('error' in r for r in rows))