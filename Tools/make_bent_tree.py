"""Blender: a new trunk for the wind-bent pine of the island and the pass. It was a fir's scan pulled to nearly three times its width: torn bark, a drawn-out band where scan and stem met, 24,789 triangles.
The old trunk is measured in slices square to its own line and woven anew from rings, foot and lean as they were; bark runs round in whole turns and is as tall as it is wide everywhere. Boughs and needles stay.
Tools/blender.sh --factory-startup -b -P Tools/make_bent_tree.py -- <bent_tree.fbx> <new fbx>"""
import bpy, sys, os
import numpy as np
src, out = (os.path.abspath(p) for p in sys.argv[sys.argv.index('--') + 1:][:2])
for o in list(bpy.data.objects): bpy.data.objects.remove(o)
bpy.ops.import_scene.fbx(filepath=src)
TURNS = 3  # pictures of bark round the trunk: some 50 cm each at the foot, 37 at mid height
LEVELS = ((64, 24), (34, 14), (16, 8))  # rings, sides

def coords(m): a = np.empty(len(m.vertices) * 3, np.float32); m.vertices.foreach_get('co', a); return a.reshape(-1, 3).astype(float)

def trunk(m, co):
    """Vertices of the largest piece of bark, pieces welded by place."""
    key = np.unique(np.round(co, 4), axis=0, return_inverse=True)[1].ravel(); lab = np.arange(key.max() + 1)
    e = np.empty(len(m.edges) * 2, np.int64); m.edges.foreach_get('vertices', e); e = key[e.reshape(-1, 2)]
    while True:
        low = np.minimum(lab[e[:, 0]], lab[e[:, 1]]); new = lab.copy(); np.minimum.at(new, e[:, 0], low); np.minimum.at(new, e[:, 1], low); new = new[new]
        if (new == lab).all(): break
        lab = new
    isle = lab[key]; first = np.array([p.vertices[0] for p in m.polygons]); return isle == np.bincount(isle[first]).argmax()

def smooth(a, n):
    k = np.hanning(n + 2)[1:-1]; k /= k.sum(); p = np.concatenate([2 * a[:1] - a[n // 2:0:-1], a, 2 * a[-1:] - a[-2:-n // 2 - 1:-1]]); return np.stack([np.convolve(p[:, i], k, 'valid') for i in range(a.shape[1])], 1)

objects = sorted((o for o in bpy.data.objects if o.type == 'MESH'), key=lambda o: o.name)
line = None
for o, (rings, sides) in zip(objects, LEVELS):
    m = o.data; m.transform(o.matrix_world); o.matrix_world.identity(); co = coords(m); mine = trunk(m, co)
    if line is None:  # all levels are woven from the finest: they lie in one another when they change
        tris = np.array([t for p in m.polygons if mine[p.vertices[0]] for t in [(p.vertices[0], p.vertices[i], p.vertices[i + 1]) for i in range(1, len(p.vertices) - 1)]])
        a, b, c = (co[tris[:, i]] for i in range(3)); at = (a + b + c) / 3; area = np.linalg.norm(np.cross(b - a, c - a), axis=1)
        low, high = at[:, 2].min(), at[:, 2].max(); edge = np.linspace(low, high, 81); line = []
        for i in range(80):
            s = (at[:, 2] >= edge[i]) & (at[:, 2] <= edge[i + 1]); line.append(np.average(at[s], axis=0, weights=area[s]) if s.any() else line[-1])
        line = smooth(np.array(line), 9); run = np.r_[0, np.cumsum(np.linalg.norm(np.diff(line, axis=0), axis=1))]
        spot = lambda s: np.stack([np.interp(s, run, line[:, i]) for i in range(3)], -1)
        way = np.gradient(line, run, axis=0); way /= np.linalg.norm(way, axis=1)[:, None]
        S = np.linspace(0, run[-1], 121); profile = []  # how far the bark is from the line, 48 ways round, at 121 places
        frame = []
        for s in S:
            t = np.array([np.interp(s, run, way[:, i]) for i in range(3)]); t /= np.linalg.norm(t); u = np.cross([0, 1, 0], t); u /= np.linalg.norm(u); w = np.cross(t, u); frame.append((t, u, w))
            d = at - spot(s); near = np.abs(d @ t) < .09; x, y = d[near] @ u, d[near] @ w; ang, r, g = np.arctan2(y, x), np.hypot(x, y), area[near]
            # Waves round the trunk, few where it is round, more at the roots; a little stiff, so that a hole in the scan does no harm.
            waves = 5 if s < 1 else 2; A = np.stack([np.ones_like(ang)] + [f(k * ang) for k in range(1, waves + 1) for f in (np.cos, np.sin)], 1); W = g[:, None]
            fit = np.linalg.solve(A.T @ (A * W) + np.diag([1e-6] + [g.sum() * .02] * (2 * waves)), A.T @ (g * r)) if near.sum() > 8 else np.zeros(2 * waves + 1)
            q = np.arange(48) / 48 * 2 * np.pi; profile.append(np.stack([np.ones_like(q)] + [f(k * q) for k in range(1, waves + 1) for f in (np.cos, np.sin)], 1) @ fit)
        profile = np.maximum(smooth(np.array(profile), 7), .012); girth = 2 * np.pi * profile.mean(1)
        rise = np.r_[0, np.cumsum(np.diff(S) * TURNS / ((girth[1:] + girth[:-1]) / 2))]  # pictures of bark up to here
        print('BENT girth cm', [int(100 * girth[i]) for i in (0, 5, 10, 20, 40, 80, 119)], 'pictures up', round(rise[-1], 1))
    places = S[-1] * np.linspace(0, 1, rings) ** 1.35; places[-1] = S[-1]; v, uv, faces = [], [], []  # closer at the foot
    for s in places:
        t, u, w = frame[int(np.abs(S - s).argmin())]; k = np.interp(s, S, np.arange(len(S))); i = min(int(k), len(S) - 2); r = profile[i] * (1 - k + i) + profile[i + 1] * (k - i)
        for j in range(sides + 1): q = (j % sides) / sides; e = 2 * np.pi * q; v.append(spot(s) + (u * np.cos(e) + w * np.sin(e)) * np.interp(q * 48, np.arange(49), np.r_[r, r[:1]])); uv.append((j / sides * TURNS, np.interp(s, S, rise)))
    n = sides + 1; faces = [(i * n + j, i * n + j + 1, (i + 1) * n + j + 1, (i + 1) * n + j) for i in range(rings - 1) for j in range(sides)]
    P = np.array(v).reshape(rings, n, 3); along = np.gradient(P, axis=0); ring = np.concatenate([P[:, -2:-1], P, P[:, 1:2]], 1); round_ = ring[:, 2:] - ring[:, :-2]; N = np.cross(round_, along); N /= np.linalg.norm(N, axis=2)[..., None] + 1e-9
    assert (np.sum(N[rings // 2] * (P[rings // 2] - P[rings // 2, :-1].mean(0)), 1) > 0).all(), 'inside out'
    new = bpy.data.meshes.new('trunk'); new.from_pydata([tuple(x) for x in v], [], faces); layer = new.uv_layers.new(name=m.uv_layers[0].name).data
    for p in new.polygons:
        p.use_smooth = True
        for l in p.loop_indices: layer[l].uv = uv[new.loops[l].vertex_index]
    for x in m.materials: new.materials.append(x)
    new.polygons.foreach_set('material_index', [[x.name for x in m.materials].index('bark')] * len(faces)); new.update(); new.normals_split_custom_set_from_vertices([tuple(x) for x in N.reshape(-1, 3)])
    old = sum(len(p.vertices) - 2 for p in m.polygons)
    import bmesh
    bm = bmesh.new(); bm.from_mesh(m); bm.verts.ensure_lookup_table(); bmesh.ops.delete(bm, geom=[bm.verts[i] for i in np.flatnonzero(mine)], context='VERTS'); bm.to_mesh(m); bm.free()
    stem = bpy.data.objects.new('stem', new); bpy.context.scene.collection.objects.link(stem)
    bpy.ops.object.select_all(action='DESELECT'); stem.select_set(True); o.select_set(True); bpy.context.view_layer.objects.active = o; bpy.ops.object.join()
    print('BENT', o.name, old, '->', sum(len(p.vertices) - 2 for p in o.data.polygons), [x.name for x in o.data.materials])
bpy.ops.object.select_all(action='DESELECT')
for o in objects: o.select_set(True)
bpy.ops.export_scene.fbx(filepath=out, use_selection=True, object_types={'MESH'}, bake_space_transform=True, apply_scale_options='FBX_SCALE_UNITS', mesh_smooth_type='OFF', add_leaf_bones=False)
