"""Blender: a body for the practice cliff. make_cliff.py leaves six open sheets of scanned rock with their edges in the air: from the side one saw past them and through the gap behind.
Tools/blender.sh --factory-startup -b -P Tools/make_cliff_back.py -- <cliff.fbx as make_cliff.py wrote it> Assets/Art/Climb/cliff.fbx
The open edges of every sheet that stands are drawn back into the hill (+y) as broken rock. Vertex colours as Rock.hlsl reads them: red how sharp the scan is there, green 0 in corners, 1 on edges; blue 1: the valley's grey stone."""
import bpy, bmesh, sys, os, math
import numpy as np
from mathutils import Vector, noise
src, out = (os.path.abspath(p) for p in sys.argv[sys.argv.index('--') + 1:][:2])
bpy.ops.wm.read_factory_settings(use_empty=True); bpy.ops.import_scene.fbx(filepath=src)
cliff = next(o for o in bpy.context.scene.objects if o.name == 'cliff_LOD0')
for o in list(bpy.context.scene.objects):
    if o != cliff: bpy.data.objects.remove(o)
cliff.data.transform(cliff.matrix_world); cliff.matrix_world.identity()
for m in cliff.data.materials: m.name = m.name.split('.')[0]
side = next(i for i, m in enumerate(cliff.data.materials) if m.name == 'mountainside')

bm = bmesh.new(); bm.from_mesh(cliff.data); bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-5)
left = {e for e in bm.edges if len(e.link_faces) == 1}; loops = []
while left:
    todo = [left.pop()]; loop = list(todo)
    while todo:
        for v in todo.pop().verts:
            for f in v.link_edges:
                if f in left: left.discard(f); todo.append(f); loop.append(f)
    size = [max(v.co[i] for e in loop for v in e.verts) - min(v.co[i] for e in loop for v in e.verts) for i in range(3)]
    if size[2] > 3: loops.append(loop) # the ledge and the top lie flat

ROWS, FAR = 12, 11.5
def rough(p, t):
    """Moves a point of the back: beds and blocks as in the scans, nothing where it meets the sheet."""
    n = noise.noise_vector(p * .45) * .7 + noise.noise_vector(p * 1.3) * .3 + noise.noise_vector(p * 3.1) * .12
    step = math.floor(p.z * 1.4 + noise.noise(p * .3) * 1.5) * 12.9898
    n += Vector((1, 0, 0)) * ((math.sin(step) * 43758.5453) % 1 - .5) * .5
    return n * min(1, t * 5)
back = bmesh.new()
for loop in loops:
    row = {}; mid = sum((v.co.x for e in loop for v in e.verts)) / (2 * len(loop))
    def at(v, r):
        if (v, r) not in row:
            t = (r / ROWS) ** 1.3; p = v.co.copy()
            if r:
                low = 7.9 if abs(mid) > 3 else 9.6 # what the ground on top of it covers (ClimbBuilder.Dig)
                p = Vector((p.x + (p.x - mid) * (.22 * t if abs(mid) > 3 or p.z > 5 else 1.1 * min(1, t * 5)), # the pillar broadens at once, or one saw the slope behind between it and the flanks
                             p.y + (FAR - p.y) * t, p.z + (min(p.z, low) - p.z) * min(1, t * 1.6)))
                p += rough(p, t)
            row[v, r] = back.verts.new(p)
        return row[v, r]
    for e in loop:
        a, b = e.verts; f = e.link_faces[0]
        i = [v for v in f.verts].index(a)
        if f.verts[(i + 1) % len(f.verts)] == b: a, b = b, a # so that the back goes round the edge the same way the sheet does
        for r in range(ROWS): back.faces.new((at(a, r), at(b, r), at(b, r + 1), at(a, r + 1)))
bmesh.ops.triangulate(back, faces=back.faces)
uv = back.loops.layers.uv.new(cliff.data.uv_layers[0].name)
for f in back.faces:
    f.smooth = True
    for l in f.loops: l[uv].uv = (l.vert.co.y / 5 + l.vert.co.x / 9, l.vert.co.z / 5)
me = bpy.data.meshes.new('back'); back.to_mesh(me); body = bpy.data.objects.new('back', me); bpy.context.collection.objects.link(body)
for m in cliff.data.materials: me.materials.append(m)
bpy.context.view_layer.objects.active = body
d = body.modifiers.new('d', 'DECIMATE'); d.ratio = min(1, 14000 / len(me.polygons)); bpy.ops.object.modifier_apply(modifier='d')
for p in body.data.polygons: p.material_index = side

def colour(o, sharp):
    """Green: how far a vertex stands out from its neighbours, some rings wide."""
    me = o.data; n = len(me.vertices); co = np.empty(n * 3); me.vertices.foreach_get('co', co); co = co.reshape(-1, 3); no = np.empty(n * 3); me.vertices.foreach_get('normal', no); no = no.reshape(-1, 3)
    e = np.empty(len(me.edges) * 2, int); me.edges.foreach_get('vertices', e); a, b = e.reshape(-1, 2).T
    def mean(x):
        s = x.copy(); c = np.ones(n)
        np.add.at(s, a, x[b]); np.add.at(s, b, x[a]); np.add.at(c, a, 1); np.add.at(c, b, 1)
        return s / (c[:, None] if x.ndim > 1 else c)
    m = co
    for _ in range(6): m = mean(m)
    out_ = ((co - m) * no).sum(1); out_ = mean(mean(out_)); out_ /= np.std(out_) * 4
    c = np.ones((n, 4), np.float32); c[:, 0] = sharp; c[:, 1] = np.clip(.62 + out_, 0, 1); c[:, 2] = 1; c[:, 3] = 0
    me.color_attributes.new('Col', 'FLOAT_COLOR', 'POINT').data.foreach_set('color', c.ravel())
bm.to_mesh(cliff.data); colour(cliff, .5); colour(body, .02)
bpy.ops.object.select_all(action='DESELECT'); body.select_set(True); cliff.select_set(True); bpy.context.view_layer.objects.active = cliff; bpy.ops.object.join()
cliff.name = cliff.data.name = 'cliff_LOD0'

def lod(name, ratio):
    c = bpy.data.objects.new(name, cliff.data.copy()); c.data.name = name; bpy.context.collection.objects.link(c); bpy.context.view_layer.objects.active = c
    c.modifiers.new('d', 'DECIMATE').ratio = ratio; bpy.ops.object.modifier_apply(modifier='d'); return c
all_ = [cliff, lod('cliff_LOD1', .27), lod('cliff_LOD2', .055)]
bpy.ops.object.select_all(action='DESELECT')
for o in all_: o.select_set(True)
print('CLIFF', [len(o.data.polygons) for o in all_], [round(x, 2) for x in cliff.dimensions], 'loops', [len(l) for l in loops])
bpy.ops.export_scene.fbx(filepath=out, use_selection=True, object_types={'MESH'}, bake_space_transform=True, apply_scale_options='FBX_SCALE_UNITS', mesh_smooth_type='OFF', add_leaf_bones=False, colors_type='LINEAR')
