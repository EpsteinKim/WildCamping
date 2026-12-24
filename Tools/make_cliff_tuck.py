"""Blender: lays the open edges of the practice cliff's scans down on the rock behind them. A sheet that ends a few centimetres before another one stood out as a pale corner of paper, most of all overhead.
Before that the closing body behind the scans (make_cliff_back.py) is cut away wherever it stands before a scan: in 129 places of the climbed face it came out as a flat bluish flake with straight sides.
Tools/blender.sh --factory-startup -b -P Tools/make_cliff_tuck.py -- <cliff.fbx> <cliff.fbx to write>          once, after make_cliff_plate.py"""
import bpy, bmesh, sys, numpy as np
from mathutils import Vector
from mathutils.bvhtree import BVHTree
from mathutils.kdtree import KDTree
src, out = sys.argv[-2:]; DEEP = .12
for o in list(bpy.data.objects): bpy.data.objects.remove(o)
bpy.ops.import_scene.fbx(filepath=src, colors_type='LINEAR'); lods = sorted((o for o in bpy.data.objects if o.type == 'MESH'), key=lambda o: o.name)
def earth(x, y): f = np.clip((abs(x) - 3.5) / 2.5, 0, 1); b = y - 2.5 * f; return np.clip((b - 2) / 2, 0, 1) * 4.1 + np.clip((b - 4.2) / 3, 0, 1) * (6.1 - 1.7 * f)   # ClimbBuilder.Dig
def trim(me, size):
    b = bmesh.new(); b.from_mesh(me); bmesh.ops.triangulate(b, faces=b.faces); paint = b.loops.layers.float_color[0]
    def kind(f): c = [l[paint] for l in f.loops]; return 0 if max(k[0] for k in c) > .05 else 1 if max(abs(k[1] - .62) for k in c) < .002 else 2   # a scan, a plate in a slit (make_cliff_plate.py), the closing body
    b.verts.index_update(); at = [tuple(x.co) for x in b.verts]; scan = BVHTree.FromPolygons(at, [[x.index for x in f.verts] for f in b.faces if kind(f) == 0]); was = len(b.faces)
    def before(p, n): h = scan.ray_cast(p - n * .0005, -n, .15); return h[3] if h[0] is not None and h[1].dot(n) > .2 else 0
    body = [f for f in b.faces if kind(f) == 2]; part = []
    for turn in range(6):
        gone, part = [], []
        for f in body:
            if f.calc_area() < 1e-8: continue
            n = f.normal; c = [x.co for x in f.verts]; m = sum(c, Vector()) / 3; look = [before(q, n) > 0 for q in (*c, *((c[k] + c[k - 1]) / 2 for k in range(3)), m, *((m + q) / 2 for q in c))]
            if all(look): gone.append(f)
            elif any(look): part.append(f)
        bmesh.ops.delete(b, geom=gone, context='FACES')
        long = list({e for f in part for e in f.edges if e.calc_length() > size})
        if turn == 5 or not long: break
        mark = {f for e in long for f in e.link_faces}; new = bmesh.ops.subdivide_edges(b, edges=long, cuts=1)['geom_inner']; touched = {f for e in new if e.is_valid for f in e.link_faces} | {f for f in mark if f.is_valid}
        bmesh.ops.triangulate(b, faces=[f for f in touched if len(f.verts) > 3]); b.normal_update(); body = [f for f in {g for x in {x for f in touched if f.is_valid for x in f.verts} for g in x.link_faces} if kind(f) == 2]
    push = {}
    for f in part:
        if f.is_valid:
            for x in f.verts:
                d = before(x.co, f.normal)
                if d: push[x] = x.co - f.normal * (d + .015)
    for x, q in push.items(): x.co = q
    bmesh.ops.delete(b, geom=[f for f in b.faces if all(x.co.z < earth(x.co.x, x.co.y) - 1 for x in f.verts)], context='FACES')   # a metre deep in the ground: pays for most of the new cuts
    b.normal_update(); body = {f for f in b.faces if kind(f) == 2}   # what was cut up within one plane becomes one piece again
    bmesh.ops.dissolve_limit(b, angle_limit=.035, use_dissolve_boundaries=False, verts=[x for x in b.verts if x.link_faces and all(f in body for f in x.link_faces)], edges=[e for e in b.edges if len(e.link_faces) == 2 and all(f in body for f in e.link_faces)], delimit=set()); bmesh.ops.triangulate(b, faces=[f for f in b.faces if len(f.verts) > 3])
    bmesh.ops.delete(b, geom=[x for x in b.verts if not x.link_faces], context='VERTS'); print('TRIM', me.name, was, 'triangles, now', len(b.faces), 'pushed', len(push), flush=True); b.to_mesh(me); b.free()
for o in lods:
    o.data.transform(o.matrix_world); o.matrix_world.identity(); me = o.data
    if o is not lods[2]: trim(me, .10 if o is lods[0] else .18)
    b = bmesh.new(); b.from_mesh(me); loose = [x for x in b.verts if not x.link_faces]; bmesh.ops.delete(b, geom=loose, context='VERTS'); b.to_mesh(me); b.free()
    me.calc_loop_triangles(); v = np.empty(len(me.vertices) * 3); me.vertices.foreach_get('co', v); v = v.reshape(-1, 3); t = np.empty(len(me.loop_triangles) * 3, int); me.loop_triangles.foreach_get('vertices', t); t = t.reshape(-1, 3)
    _, first, same = np.unique(np.round(v, 4), axis=0, return_index=True, return_inverse=True); same = same.ravel(); at = v[first]; f = same[t]; f = f[(f[:, 0] != f[:, 1]) & (f[:, 1] != f[:, 2]) & (f[:, 0] != f[:, 2])]; m = len(at)
    n = np.cross(at[f[:, 1]] - at[f[:, 0]], at[f[:, 2]] - at[f[:, 0]]); N = np.zeros((m, 3)); [np.add.at(N, f[:, k], n) for k in range(3)]; N /= np.linalg.norm(N, axis=1, keepdims=True) + 1e-12
    label = np.arange(m)   # which sheet a point belongs to
    while True:
        low = label[f].min(1); new = label.copy(); [np.minimum.at(new, f[:, k], low) for k in range(3)]; new = new[new]
        if (new == label).all(): break
        label = new
    part = label[f[:, 0]]; u, count = np.unique(np.sort(np.concatenate([f[:, :2], f[:, 1:], f[:, ::2]]), 1), axis=0, return_counts=True); edge = np.unique(u[count == 1]); tree = {}
    move = np.zeros((m, 3)); many = 0; gaps = []
    for i in edge:
        k = label[i]
        if k not in tree: tree[k] = BVHTree.FromPolygons(at.tolist(), f[part != k].tolist())
        h = tree[k].ray_cast(Vector(at[i]) + Vector(N[i]) * .001, Vector(-N[i]), DEEP)
        if h[0] is None or np.dot(h[1], N[i]) < .2 or h[3] < .004: continue
        gaps.append(h[3]); move[i] = -N[i] * (h[3] + .010); many += 1
    moved = np.flatnonzero(np.abs(move).sum(1)); far = np.linalg.norm(move, axis=1); near = KDTree(len(moved)); [near.insert(at[i], int(i)) for i in moved]; near.balance(); reach = np.maximum(.05, far * 2.5)
    for i in range(m):   # the sheet bends down to its edge over two and a half times as much as it stands off
        if far[i] > 0: continue
        best, w = None, 0
        for co, j, d in near.find_range(at[i], .30):
            if label[j] == label[i] and d < reach[j] and (x := (1 - d / reach[j]) ** 2 * far[j]) > w: best, w = move[j] * (1 - d / reach[j]) ** 2, x
        if best is not None: move[i] = best
    me.vertices.foreach_set('co', (v + move[same]).astype(np.float32).ravel()); me.update()
    b = bmesh.new(); b.from_mesh(me); b.normal_update(); bmesh.ops.delete(b, geom=[f for f in b.faces if f.calc_area() < 1e-7], context='FACES'); b.to_mesh(me); b.free()   # what the cuts left without area
    print('TUCK', o.name, 'loose points', len(loose), 'edge points', len(edge), 'laid down', many, 'stood off cm', np.percentile(np.array(gaps) * 100, (10, 50, 90)).round(1) if gaps else '', 'points moved', int((np.abs(move).sum(1) > 0).sum()), 'of', m, flush=True)
bpy.ops.object.select_all(action='DESELECT')
for o in lods:
    o.select_set(True)
    for m in o.data.materials: m.name = m.name.split('.')[0]
print('TUCK wrote', [len(o.data.polygons) for o in lods], [(c.name, c.data_type, c.domain) for c in lods[0].data.color_attributes], len(lods[0].data.uv_layers))
bpy.ops.export_scene.fbx(filepath=out, use_selection=True, object_types={'MESH'}, bake_space_transform=True, apply_scale_options='FBX_SCALE_UNITS', mesh_smooth_type='OFF', add_leaf_bones=False, colors_type='LINEAR')
