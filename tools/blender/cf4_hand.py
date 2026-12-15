"""Anatomical corrections for the approved CP003 source. Units: metres in bind space."""
from mathutils import Vector
import bpy
import numpy as np


def fingers(o,arm,stats):
    # Three long digits in this specific model. Never add a fifth finger.
    bpy.ops.object.select_all(action='DESELECT')
    bpy.context.view_layer.objects.active=arm
    arm.select_set(True)
    inv=arm.matrix_world.inverted()
    bpy.ops.object.mode_set(mode='EDIT')
    eb=arm.data.edit_bones
    info={}
    for side,sign in [('Left',1),('Right',-1)]:
        hand='mixamorig:'+side+'Hand'
        guide=eb[hand+'Middle1'].z_axis.copy()
        for j,(name,y,end) in enumerate([('Index',.086,1.255),('Middle',.131,1.27),('Ring',.174,1.252)]):
            parent=eb[hand]
            prev=None
            lengths=[1.095,1.147,1.206,end,end+.017]
            for i in range(4):
                tag=hand+name+str(i+1)
                b=eb.get(tag) or eb.new(tag)
                b.use_connect=False
                b.parent=parent
                b.head=prev if prev is not None else inv@Vector((sign*lengths[0],y,1.908))
                b.tail=inv@Vector((sign*lengths[i+1],y,1.909-.002*i))
                b.align_roll(guide)
                b.use_connect=i>0
                prev=b.tail.copy()
                parent=b
            info[hand+name]=dict(joints=lengths[:4],samples=0)
    bpy.ops.object.mode_set(mode='OBJECT')
    xyz=np.array([v.co[:] for v in o.data.vertices])
    for name in info:
        for i in ['1','2','3']:
            if not o.vertex_groups.get(name+i):o.vertex_groups.new(name=name+i)
    for side,sign in [('Left',1),('Right',-1)]:
        hand='mixamorig:'+side+'Hand'
        # Assign distal vertices by connectivity rather than separating with planes.
        # Smooth metacarpal influence into the intact palm.
        ids=set(np.flatnonzero(xyz[:,0]*sign>1.135).tolist())
        links={v:[] for v in ids}
        for e in o.data.edges:
            a,b=e.vertices
            if a in ids and b in ids:links[a].append(b);links[b].append(a)
        label={}
        parts=[]
        while ids:
            todo=[ids.pop()];comp=[]
            while todo:
                a=todo.pop();comp.append(a)
                for b in links[a]:
                    if b in ids:ids.remove(b);todo.append(b)
            parts.append(comp)
        parts.sort(key=lambda c:xyz[c,1].mean())
        print('STATS distal',side,[len(q) for q in parts],flush=True)
        if len(parts)!=3:raise ValueError('Check interdigital bridges before skin transfer')
        for q,digit in zip(parts,['Index','Middle','Ring']):
            for v in q:label[v]=digit
        near=np.flatnonzero((xyz[:,0]*sign>1.070)&(xyz[:,1]>.055)).tolist()
        for g in o.vertex_groups:g.remove(near)
        for v in near:
            x,y,z=xyz[v];x*=sign
            digit=label.get(v,'Index' if y<.109 else 'Middle' if y<.152 else 'Ring')
            name=hand+digit;info[name]['samples']+=1
            g=[hand]+[name+str(i) for i in range(1,4)]
            for j,(center,span) in enumerate([(1.095,.025),(1.147,.017),(1.206,.013)]):
                if x>center+span:continue
                t=max(0.,min(1.,.5+.5*(x-center)/span));t=t*t*(3-2*t)
                for group,w in ((g[j],1-t),(g[j+1],t)):
                    if w>1e-6:o.vertex_groups[group].add([v],float(w),'REPLACE')
                break
            else:o.vertex_groups[g[3]].add([v],1,'REPLACE')
    stats.update(digits=info,bones=len(arm.data.bones))
