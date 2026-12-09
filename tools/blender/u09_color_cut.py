"""U09 · remove faces whose base-colour texel matches a baked-in effect colour (TRELLIS bakes flames/spirit wisps from the
reference into solid geometry). Usage: blender -b --python u09_color_cut.py -- in.glb out.glb --hue 160 195 --smin 0.40 --vmin 0.55
Prints CUT <removed> <total>. Selection grows by one ring and drops islands < 20 faces left behind."""
import bpy, bmesh, sys, colorsys, numpy as np
a = sys.argv[sys.argv.index('--') + 1:]
src, dst = a[0], a[1]
def opt(n, d): return [float(x) for x in a[a.index(n) + 1:a.index(n) + 1 + len(d)]] if n in a else d
h0, h1 = opt('--hue', [160, 195]); smin, = opt('--smin', [0.40]); vmin, = opt('--vmin', [0.55])
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.gltf(filepath=src)
ob = [o for o in bpy.data.objects if o.type == 'MESH'][0]
mat = ob.data.materials[0]
img = next(n.image for n in mat.node_tree.nodes if n.type == 'TEX_IMAGE' and any(l.to_socket.name == 'Base Color' for l in n.outputs[0].links))
W, H = img.size; px = np.array(img.pixels[:], dtype=np.float32).reshape(H, W, img.channels)
bm = bmesh.new(); bm.from_mesh(ob.data); uv = bm.loops.layers.uv.active; bm.faces.ensure_lookup_table()
bad = set()
for f in bm.faces:
    u = sum(l[uv].uv.x for l in f.loops) / len(f.loops); v = sum(l[uv].uv.y for l in f.loops) / len(f.loops)
    r, g, b = px[min(H - 1, max(0, int(v * H))), min(W - 1, max(0, int(u * W)))][:3]
    hh, ss, vv = colorsys.rgb_to_hsv(float(r), float(g), float(b))
    if h0 <= hh * 360 <= h1 and ss >= smin and vv >= vmin: bad.add(f.index)
ring = {h.index for i in bad for e in bm.faces[i].edges for h in e.link_faces}
bad |= ring
bmesh.ops.delete(bm, geom=[bm.faces[i] for i in sorted(bad)], context='FACES')
bm.faces.ensure_lookup_table(); seen = set(); small = []
for f in bm.faces:
    if f.index in seen: continue
    st = [f]; comp = []; seen.add(f.index)
    while st:
        g = st.pop(); comp.append(g)
        for e in g.edges:
            for h in e.link_faces:
                if h.index not in seen: seen.add(h.index); st.append(h)
    if len(comp) < 20: small += comp
bmesh.ops.delete(bm, geom=small, context='FACES')
total = len(bm.faces) + len(bad) + len(small)
bm.to_mesh(ob.data); bm.free()
bpy.ops.export_scene.gltf(filepath=dst, export_format='GLB')
print('CUT', len(bad) + len(small), total)
