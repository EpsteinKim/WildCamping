"""Blender: a new trunk for the wind-bent pine of the island and the pass. It was a fir's scan pulled to nearly three times its width: torn bark, a drawn-out band where scan and stem met, 24,789 triangles.
The old trunk is measured in slices square to its own line and woven anew from rings, foot and lean as they were; bark runs round in whole turns and is as tall as it is wide everywhere. Needles stay, the dead sticks are thinned by half.
As on an old mountain pine the foot runs out into roots, the grain winds round the lean and a few broken boughs are left. Plates and furrows of the bark are drawn by the shader (Pine.hlsl), which knows from the UV where it is: 3 pictures round the trunk, 24 plates; what has 100 added to u is dead wood.
Tools/blender.sh --factory-startup -b -P Tools/make_bent_tree.py -- <bent_tree.fbx> <new fbx>"""
import bpy, sys, os
import numpy as np
from mathutils import Vector
src, out = (os.path.abspath(p) for p in sys.argv[sys.argv.index('--') + 1:][:2])
for o in list(bpy.data.objects): bpy.data.objects.remove(o)
bpy.ops.import_scene.fbx(filepath=src)
TURNS = 3  # pictures of bark round the trunk: some 50 cm each at the foot, 37 at mid height
LEVELS = ((72, 48), (36, 28), (16, 12))  # rings, sides
TWIST = .15  # how far the grain goes sideways for each metre up
GROUND = .2  # the builders sink the tree by 25 cm
DEEP = .8  # so far the roots go on below the old foot, as they came, for ground that slopes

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

def stubs(v, uv, faces, N, sides):
    """What is left of dead boughs on the side the wind comes from: as thick as a thumb to a wrist, broken off within a foot."""
    rng = np.random.default_rng(5)
    for z, turn in ((1.15, 2.7), (1.75, 3.9), (2.35, 2.2), (2.9, 3.4), (3.5, 4.4)):
        long, thick, tilt, jag = rng.uniform(.10, .30), rng.uniform(.018, .034), rng.uniform(.1, .6), rng.uniform(-.03, .03, 8)
        if not sides: continue
        k = int(np.abs(line[:, 2] - z).argmin()); i = int(np.abs(S - run[k]).argmin()); t, u, w = frame[i]; out_ = u * np.cos(turn) + w * np.sin(turn); d = out_ + t * tilt; d /= np.linalg.norm(d); a = np.cross(d, t); a /= np.linalg.norm(a); b = np.cross(d, a)
        root = line[k] + out_ * (np.interp(turn / (2 * np.pi) * 48, np.arange(48), profile[i]) - .03); base = len(v)
        for q, r in ((0, 1.9), (.12, 1.25), (.5, 1), (1, .82)):
            for j in range(sides): e = 2 * np.pi * j / sides; side = a * np.cos(e) + b * np.sin(e); v.append(root + d * (long * q + (jag[j] if q == 1 else 0)) + side * thick * r); N.append(side); uv.append((100 + .2 * j / sides, long * q))
        v.append(root + d * (long - .02)); N.append(d); uv.append((100.1, long))
        faces += [(base + p * sides + j, base + p * sides + (j + 1) % sides, base + (p + 1) * sides + (j + 1) % sides, base + (p + 1) * sides + j) for p in range(3) for j in range(sides)] + [(base + 3 * sides + j, base + 3 * sides + (j + 1) % sides, base + 4 * sides) for j in range(sides)]

def thin_sticks(o):
    """The dead sticks had up to 125 triangles each: half do. Marks them as dead wood."""
    m = o.data; bark = [x.name for x in m.materials].index('bark')
    for p in m.polygons:
        if p.material_index == bark:
            for l in p.loop_indices: m.uv_layers[0].data[l].uv.x = m.uv_layers[0].data[l].uv.x % 1 + 100
    group = o.vertex_groups.new(name='sticks'); group.add(sorted({v for p in m.polygons if p.material_index == bark for v in p.vertices}), 1, 'REPLACE')
    d = o.modifiers.new('d', 'DECIMATE'); d.vertex_group = 'sticks'; share = sum(len(p.vertices) - 2 for p in m.polygons if p.material_index == bark) / sum(len(p.vertices) - 2 for p in m.polygons); d.ratio = 1 - .5 * share
    bpy.ops.object.select_all(action='DESELECT'); o.select_set(True); bpy.context.view_layer.objects.active = o; bpy.ops.object.modifier_apply(modifier='d'); o.vertex_groups.clear()
    # Thinned, a stick keeps the normals of the round one it was, some of them pointing into the wood: they are taken from its shape again.
    here = [tuple(x) for x in np.round(coords(m), 4)]; own = [n.vector.copy() for n in m.corner_normals]; sticks = [p for p in m.polygons if p.material_index == bark]; total = {}
    for p in sticks:
        for v in p.vertices: total[here[v]] = total.get(here[v], Vector()) + p.normal * p.area
    for p in sticks:
        for l, v in zip(p.loop_indices, p.vertices): n = total[here[v]].normalized(); own[l] = n if n.dot(p.normal) > 0 else p.normal
    m.normals_split_custom_set(own)

import bmesh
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
        line = smooth(np.array(line), 9)
        # The scan is torn below 90 cm and drew its middle half a metre aside, the whole foot with it: there the trunk goes on as it comes from above, a little steeper.
        k = int(np.searchsorted(line[:, 2], .9)); lean = (line[k + 6] - line[k]) / (line[k + 6, 2] - line[k, 2]); down = line[:k, 2:] - line[k, 2]; line[:k] = line[k] + down * (lean * (.6, .6, 1))
        run = np.r_[0, np.cumsum(np.linalg.norm(np.diff(line, axis=0), axis=1))]
        spot = lambda s: np.stack([np.interp(s, run, line[:, i]) for i in range(3)], -1)
        way = np.gradient(line, run, axis=0); way /= np.linalg.norm(way, axis=1)[:, None]
        S = np.linspace(0, run[-1], 121); profile = []  # how far the bark is from the line, 48 ways round, at 121 places
        frame = []
        for s in S:
            t = np.array([np.interp(s, run, way[:, i]) for i in range(3)]); t = t + (np.array([0, 0, 1]) - t) * np.clip((1.1 - s) / .7, 0, 1); t /= np.linalg.norm(t);  # flat rings at the foot: square to the lean, roots stood up like planks
            u = np.cross([0, 1, 0], t); u /= np.linalg.norm(u); w = np.cross(t, u); frame.append((t, u, w))
            d = at - spot(s); near = np.abs(d @ t) < .09; x, y = d[near] @ u, d[near] @ w; ang, r, g = np.arctan2(y, x), np.hypot(x, y), area[near]
            # Waves round the trunk, few where it is round, more at the roots; a little stiff, so that a hole in the scan does no harm.
            waves = 5 if s < 1 else 2; A = np.stack([np.ones_like(ang)] + [f(k * ang) for k in range(1, waves + 1) for f in (np.cos, np.sin)], 1); W = g[:, None]
            fit = np.linalg.solve(A.T @ (A * W) + np.diag([1e-6] + [g.sum() * .02] * (2 * waves)), A.T @ (g * r)) if near.sum() > 8 else np.zeros(2 * waves + 1)
            q = np.arange(48) / 48 * 2 * np.pi; profile.append(np.stack([np.ones_like(q)] + [f(k * q) for k in range(1, waves + 1) for f in (np.cos, np.sin)], 1) @ fit)
        profile = np.maximum(smooth(np.array(profile), 7), .012)
        # The scan's lowest hand's breadth is torn and has no roots.
        k0 = int(np.searchsorted(S, .45)); profile[:k0] = profile[k0]
        below = np.linspace(-DEEP, 0, 9)[:-1]; frame = [frame[0]] * 8 + frame; profile = np.r_[np.repeat(profile[:1], 8, 0), profile]; S = np.r_[below, S]; high0 = np.array([line[0][2] + s if s < 0 else spot(s)[2] for s in S])
        q = np.arange(48) / 48 * 2 * np.pi; rng = np.random.default_rng(11)
        flare = lambda h: np.where(h > GROUND, np.exp(-np.maximum(h - GROUND, 0) / .26), 1 + 3.6 * (GROUND - h))[:, None]  # under ground on at some 40 degrees: where it falls away, they must not end like a post
        low = lambda t: .2 * max(0, np.cos(t - np.radians(188)))  # at the pass the ground falls 43 cm a metre that way: begun as high as the rest, those roots stood off it and ended in a lump
        roots = sum(a * flare(high0 + low(t)) * np.exp(-((((q - t + np.pi) % (2 * np.pi)) - np.pi) / (w * (1 - .4 * np.minimum(flare(high0 + low(t)), 1.4)))) ** 2) for t, a, w in zip(np.arange(6) * np.pi / 3 + rng.uniform(-.3, .3, 6), (.36, .44, .30, .29, .33, .42), rng.uniform(.24, .36, 6)))
        wind = q[None] + TWIST / .25 * high0[:, None]; ridge = (np.sin(7 * wind) * .035 + np.sin(11 * wind + 1.3) * .022) * np.clip(1.3 - high0 / 4, .25, 1)[:, None]
        profile = profile * (1 + ridge) + roots + .05 * flare(high0); girth = 2 * np.pi * profile.mean(1)
        rise = np.r_[0, np.cumsum(np.diff(S) * TURNS / ((girth[1:] + girth[:-1]) / 2))]  # pictures of bark up to here
        print('BENT girth cm', [int(100 * girth[i]) for i in (8, 13, 18, 28, 48, 88, 127)], 'pictures up at metres', [(z, round(float(np.interp(z, high0, rise)), 1)) for z in (0, .25, 1, 2, 3, 5, 9)], round(rise[-1], 1))
    under = np.array([-.8, -.45, -.25, -.1])[::1 if rings > 20 else 2]; places = np.r_[under, S[-1] * np.linspace(0, 1, rings - len(under)) ** 1.6]; v, uv, faces = [], [], []  # closer at the foot
    on = lambda s: line[0] + np.array([0, 0, s]) if s < 0 else spot(s)
    for s in places:
        t, u, w = frame[int(np.abs(S - s).argmin())]; k = np.interp(s, S, np.arange(len(S))); i = min(int(k), len(S) - 2); r = profile[i] * (1 - k + i) + profile[i + 1] * (k - i)
        for j in range(sides + 1): q = (j % sides) / sides; e = 2 * np.pi * q; v.append(on(s) + (u * np.cos(e) + w * np.sin(e)) * np.interp(q * 48, np.arange(49), np.r_[r, r[:1]])); uv.append((j / sides * TURNS, np.interp(s, S, rise)))
    # Up a root the way is longer than up the axis: the picture is measured along the bark, down from where the roots begin.
    n = sides + 1; P = np.array(v).reshape(rings, n, 3); far = np.linalg.norm(np.diff(P, axis=0), axis=2); top = int(np.searchsorted(places, 1.3)); H = np.array(uv)[:, 1].reshape(rings, n)
    for i in range(top - 1, -1, -1): H[i] = H[i + 1] - far[i] * TURNS / np.interp((places[i] + places[i + 1]) / 2, S, girth)
    # And round the foot by the length of the bark, not by the angle: along the side of a root one plate was drawn out into streaks.
    round_ = np.linalg.norm(np.diff(P, axis=1), axis=2); round_ = np.c_[np.zeros(rings), np.cumsum(round_, 1)]; round_ /= round_[:, -1:]; share = np.clip((1.3 - places) / .5, 0, 1)[:, None]
    U = TURNS * (np.arange(n)[None] / sides * (1 - share) + round_ * share)
    uv = [(a + TWIST * h, h) for a, h in zip(U.ravel(), H.ravel())]
    faces = [(i * n + j, i * n + j + 1, (i + 1) * n + j + 1, (i + 1) * n + j) for i in range(rings - 1) for j in range(sides)]
    along = np.gradient(P, axis=0); ring = np.concatenate([P[:, -2:-1], P, P[:, 1:2]], 1); round_ = ring[:, 2:] - ring[:, :-2]; N = np.cross(round_, along); N /= np.linalg.norm(N, axis=2)[..., None] + 1e-9
    assert (np.sum(N[rings // 2] * (P[rings // 2] - P[rings // 2, :-1].mean(0)), 1) > 0).all(), 'inside out'
    N = list(N.reshape(-1, 3)); stubs(v, uv, faces, N, 6 if sides > 40 else 4 if sides > 20 else 0)
    new = bpy.data.meshes.new('trunk'); new.from_pydata([tuple(x) for x in v], [], faces); layer = new.uv_layers.new(name=m.uv_layers[0].name).data
    for p in new.polygons:
        p.use_smooth = True
        for l in p.loop_indices: layer[l].uv = uv[new.loops[l].vertex_index]
    for x in m.materials: new.materials.append(x)
    new.polygons.foreach_set('material_index', [[x.name for x in m.materials].index('bark')] * len(faces)); new.update(); new.normals_split_custom_set_from_vertices([tuple(x) for x in N])
    old = sum(len(p.vertices) - 2 for p in m.polygons)
    bm = bmesh.new(); bm.from_mesh(m); bm.verts.ensure_lookup_table(); bmesh.ops.delete(bm, geom=[bm.verts[i] for i in np.flatnonzero(mine)], context='VERTS'); bm.to_mesh(m); bm.free()
    thin_sticks(o)
    stem = bpy.data.objects.new('stem', new); bpy.context.scene.collection.objects.link(stem)
    bpy.ops.object.select_all(action='DESELECT'); stem.select_set(True); o.select_set(True); bpy.context.view_layer.objects.active = o; bpy.ops.object.join()
    b = bmesh.new(); b.from_mesh(o.data); bmesh.ops.delete(b, geom=[v for v in b.verts if not v.link_faces], context='VERTS'); b.to_mesh(o.data); b.free()  # points without a face
    print('BENT', o.name, old, '->', sum(len(p.vertices) - 2 for p in o.data.polygons), [x.name for x in o.data.materials])
bpy.ops.object.select_all(action='DESELECT')
for o in objects: o.select_set(True)
bpy.ops.export_scene.fbx(filepath=out, use_selection=True, object_types={'MESH'}, bake_space_transform=True, apply_scale_options='FBX_SCALE_UNITS', mesh_smooth_type='OFF', add_leaf_bones=False)
