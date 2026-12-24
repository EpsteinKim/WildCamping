"""Blender: closes the slits of the practice cliff. Its scans are open sheets laid into each other, and between two of them a finger's breadth of black showed, just where hands hold.
Tools/blender.sh --factory-startup -b -P Tools/make_cliff_plate.py -- <cliff.fbx> <cliff.fbx to write>          once, after make_cliff_back.py
... <cliff.fbx> <cliff.fbx to write> again          once more after make_cliff_tuck.py, with other looks: closes three quarters of the 249 places the first round missed
Looks at the rock from half a metre to a metre and a half off, all over; wherever one sees into the dark through a hole no wider than a hand, a piece of dark rock is set just behind its rim, as a real crack has a floor."""
import bpy, sys, numpy as np
from mathutils import Vector
from mathutils.bvhtree import BVHTree
from mathutils.kdtree import KDTree
args = sys.argv[sys.argv.index('--') + 1:]; src, out = args[:2]; again = 'again' in args
for o in list(bpy.data.objects): bpy.data.objects.remove(o)
bpy.ops.import_scene.fbx(filepath=src, colors_type='LINEAR'); lods = sorted((o for o in bpy.data.objects if o.type == 'MESH'), key=lambda o: o.name)
for o in lods: o.data.transform(o.matrix_world); o.matrix_world.identity()
def shape(o):
    me = o.data; me.calc_loop_triangles(); v = np.empty(len(me.vertices) * 3); me.vertices.foreach_get('co', v); t = np.empty(len(me.loop_triangles) * 3, int); me.loop_triangles.foreach_get('vertices', t); return v.reshape(-1, 3), t.reshape(-1, 3)
def normals(v, t): n = np.cross(v[t[:, 1]] - v[t[:, 0]], v[t[:, 2]] - v[t[:, 0]]); a = np.linalg.norm(n, axis=1); return n / (a[:, None] + 1e-12), a
def earth(x, y): f = np.clip((abs(x) - 3.5) / 2.5, 0, 1); b = y - 2.5 * f; return np.clip((b - 2) / 2, 0, 1) * 4.1 + np.clip((b - 4.2) / 3, 0, 1) * (6.1 - 1.7 * f) + .25   # ClimbBuilder.Dig: what lies under it nobody sees
v, t = shape(lods[0]); n, area = normals(v, t); rock = BVHTree.FromPolygons(v.tolist(), t.tolist()); rng = np.random.default_rng(11 if again else 2); mid = v[t].mean(1)
SKY = np.array([(np.sin(a) * np.cos(b), -np.cos(a) * np.cos(b), np.sin(b)) for a in np.radians((-75, -45, -15, 15, 45, 75)) for b in np.radians((15, 45, 75))])
def free(tree, p): return sum(tree.ray_cast(Vector(p), Vector(s), 30)[2] is None for s in SKY)
w = area * (np.abs(mid[:, 0]) < 11.5) * (mid[:, 2] > .2) * (mid[:, 2] > earth(mid[:, 0], mid[:, 1])) * (n[:, 1] < .2); looks = []
for k in rng.choice(len(t), 200000, p=w / w.sum()):
    p = mid[k]; d = n[k] + np.array((0, -1.2, .1)) + rng.normal(size=3) * .6; eye = p + d / np.linalg.norm(d) * rng.uniform(.5, 1.6)
    if eye[1] > p[1] or eye[2] < .4: continue
    h = rock.ray_cast(Vector(eye), Vector(p - eye), 9)
    if h[2] is None or abs(h[3] - np.linalg.norm(p - eye)) > .05 or free(rock, eye) < 9: continue   # not from inside the rock
    for q in p + rng.normal(size=(30, 3)) * .12: looks.append((*eye, *(q - eye)))
looks = np.array(looks); far = np.linalg.norm(looks[:, 3:], axis=1); way = looks[:, 3:] / far[:, None]
def see(tree, n):
    """How far each look goes, and whether it ends inside the rock, where no light comes: the back of a sheet under the open sky is only rock."""
    go, dark = np.full(len(looks), 99.), np.zeros(len(looks), bool); q = looks[:, :3] + looks[:, 3:]; open_ = (q[:, 2] > earth(q[:, 0], q[:, 1]) + .1) & (q[:, 2] > .1)
    for i in range(len(looks)):
        h = tree.ray_cast(Vector(looks[i, :3]), Vector(way[i]), 30)
        if h[2] is not None: go[i] = h[3]
        if open_[i] and go[i] > far[i] + .03 and (h[2] is None or h[2] < len(t) and n[h[2]] @ way[i] > .02):
            p = looks[i, :3] + way[i] * (min(go[i], far[i] + .4) - .02); dark[i] = free(tree, p) < 4
    return go, dark
def rim(i):
    """The rock round this look into the dark, in eight directions, or None: then it is not a hole in the face but the space under a block, or a crack too fine to matter."""
    side = np.cross(way[i], (0, 0, 1)); side /= np.linalg.norm(side); up = np.cross(side, way[i]); found, wide = [], []
    for a in np.arange(8) * np.pi / 4:
        to = side * np.cos(a) + up * np.sin(a)
        for s in (.01, .02, .035, .05, .07, .1, .14):
            d = looks[i, 3:] + to * s; k = np.linalg.norm(d); h = rock.ray_cast(Vector(looks[i, :3]), Vector(d / k), 30)
            if h[2] is not None and abs(h[3] - far[i]) < .25: found.append(np.array(h[0]) + to * .012); wide.append(s); break
        else: found.append(None)   # a long slit runs on that way: the next piece takes over there
    if len(wide) < 6 or np.sort(wide)[-3] < .02: return None
    deep = np.mean([(k - looks[i, :3]) @ way[i] for k in found if k is not None])
    return np.array([looks[i, :3] + looks[i, 3:] / far[i] * deep + (side * np.cos(a) + up * np.sin(a)) * .14 if k is None else k for a, k in zip(np.arange(8) * np.pi / 4, found)]) + way[i] * .025
go, leak = see(rock, n); print('PLATE into the dark anywhere', leak.sum()); rims = {i: k for i in np.flatnonzero(leak) if (k := rim(i)) is not None}; leak[:] = False; leak[list(rims)] = True; q = (looks[:, :3] + looks[:, 3:])[leak]; print('PLATE looks', len(looks), 'into a slit', leak.sum(), 'places', len(np.unique(np.round(q / .3), axis=0)), flush=True)
V, F = [], []
# First every open edge by such a hole that lies in front of another sheet is drawn on to it, and a little through it. From behind it would stick out of the face in splinters.
_, same = np.unique(np.round(v, 4), axis=0, return_inverse=True); f = same.ravel()[t]; m = f.max() + 1; at = np.zeros((m, 3)); at[f] = v[t]; parent = np.arange(m)
def root(a):
    while parent[a] != a: parent[a] = parent[parent[a]]; a = parent[a]
    return a
for a, b, c in f: parent[root(a)] = root(b); parent[root(b)] = root(c)
part = np.array([root(a) for a in f[:, 0]]); pairs = np.sort(np.concatenate([f[:, :2], f[:, 1:], f[:, ::2]]), 1); u, count = np.unique(pairs, axis=0, return_counts=True); owner = {tuple(e): k % len(f) for k, e in enumerate(pairs)}
spots = KDTree(len(q)); [spots.insert(x, i) for i, x in enumerate(q)]; spots.balance(); others = {}
def beyond(a, k):
    if k not in others: others[k] = BVHTree.FromPolygons(at.tolist(), f[part != k].tolist())
    h = others[k].find_nearest(Vector(at[a]), .15); return None if h[0] is None or (at[a] - np.array(h[0])) @ np.array(h[1]) < 0 else np.array(h[0]) + (np.array(h[0]) - at[a]) / max(h[3], 1e-3) * .03
for a, b in u[count == 1]:
    if min(spots.find(x)[2] for x in (at[a], at[b], (at[a] + at[b]) / 2)) > .1: continue
    k = part[owner[a, b]]; c, d = beyond(a, k), beyond(b, k)
    if c is not None and d is not None and np.linalg.norm(c - d) < 3 * np.linalg.norm(at[a] - at[b]) + .03: n_ = len(V); V += [at[a], at[b], d, c]; F += [(n_, n_ + 1, n_ + 2), (n_, n_ + 2, n_ + 3)]
print('PLATE edges drawn on', len(F) // 2, flush=True)
def now(): T = np.array(F) + len(v); A, B = np.concatenate([v, np.array(V)]), np.concatenate([t, T]); return see(BVHTree.FromPolygons(A.tolist(), B.tolist()), normals(A, B)[0])
def clear():
    """Takes out what stands before good rock more often than it closes a hole."""
    global F
    A, B = np.concatenate([v, np.array(V)]), np.concatenate([t, np.array(F) + len(v)]); tree = BVHTree.FromPolygons(A.tolist(), B.tolist()); shuts, hides = np.zeros(len(F)), np.zeros(len(F))
    for i in range(len(looks)):
        h = tree.ray_cast(Vector(looks[i, :3]), Vector(way[i]), 30)
        if h[2] is not None and h[2] >= len(t) and (leak[i] or h[3] < go[i] - .03): (shuts if leak[i] else hides)[(h[2] - len(t)) ] += 1
    keep = hides <= shuts; F = [q for k, q in enumerate(F) if keep[k]]; return int((~keep).sum())
for turn in range(4):
    left = np.flatnonzero(leak & now()[1]); _, one = np.unique(np.round((looks[left, :3] + looks[left, 3:]) / .12), axis=0, return_index=True)
    for i in left[one]: k = len(V); m = len(rims[i]); V += [rims[i].mean(0) + way[i] * .03, *rims[i]]; F += [(k, k + 1 + j, k + 1 + (j + 1) % m) for j in range(m)]
    print('PLATE holes left', len(left), 'pieces', len(one), 'triangles taken out', clear(), flush=True)
def seam(eye, fwd, up, ys, xs, step, reach):
    """A slit as the climber sees it, along the points xs, ys of a picture 640 by 360 with 65 degrees from top to bottom: rim is joined to rim, in front of the turned-up back of a sheet between them."""
    eye, fwd, up = np.array(eye), np.array(fwd), np.array(up); side = np.cross(fwd, up); row = []; k = len(V)
    for y in np.arange(ys[0], ys[-1], step):
        line = []
        for x in np.linspace(-reach, reach, 31):
            d = fwd + (side * (np.interp(y, ys, xs) + x - 320) + up * (180 - y)) / 180 * np.tan(np.radians(32.5)); d /= np.linalg.norm(d); h = rock.ray_cast(Vector(eye), Vector(d), 9); line.append((d, h[3] or 9, h[2] is not None and n[h[2]] @ d > 0))
        far_ = np.array([k_[1] for k_ in line]); turned = np.array([k_[2] for k_ in line]); r = l = c = int(np.argmax(turned * 9 + far_))   # the back of a sheet, or else the deepest place
        while r < len(line) - 1 and (turned[r] or far_[r] > far_[c] - .07): r += 1
        while l > 0 and (turned[l] or far_[l] > far_[r] + .06): l -= 1
        deep = min((far_[l] + far_[r]) / 2, far_[l:r + 1][turned[l:r + 1]].min(initial=9) - .012) + rng.normal() * .004
        row.append([eye + line[max(l - 1, 0)][0] * (far_[l] + .012), eye + line[l][0] * deep, eye + line[r][0] * deep, eye + line[min(r + 1, len(line) - 1)][0] * (far_[r] + .012)])
    V.extend(q for w in row for q in w)
    for j in range(len(row) - 1):
        for i in (0, 1, 2): a = k + 4 * j + i; F.extend([(a, a + 4, a + 5), (a, a + 5, a + 1)])
    print('PLATE seam', 6 * (len(row) - 1), 'triangles')
# From the eye of a beginner on the first holds (HandsCheck `Down` and `Sleeves`): under the left hand, and over the head.
if not again: seam((-2.0204, 1.0483, 1.9149), (.0242, .3431, -.9390), (.0645, .9368, .3439), (66, 75, 110, 175, 235, 300, 340, 360), (165, 165, 188, 230, 290, 342, 372, 372), 8, 30)
if not again: seam((-2.2671, 1.2493, 2.0220), (-.1642, .6229, .7649), (.1937, -.7399, .6442), (288, 294, 339, 345), (226, 230, 262, 266), 3, 15)
go2, leak2 = now(); used = sorted({a for q in F for a in q}); new = {a: k for k, a in enumerate(used)}; V = np.array(V)[used]; F = [[new[a] for a in q] for q in F]
print('PLATE', len(F), 'triangles; into a slit now', (leak2 & leak).sum(), '; good rock now behind a plate', round(100 * ((go2 < go - .03) & ~leak).sum() / (~leak).sum(), 3), '%', flush=True)
if 'only' in sys.argv: sys.exit()
for o in lods[:2]:   # from where the third level is shown no slit is seen
    me = bpy.data.meshes.new('plate'); me.from_pydata(V.tolist(), [], F); me.polygons.foreach_set('use_smooth', np.ones(len(F), bool)); me.uv_layers.new(name=o.data.uv_layers.active.name)   # no picture of its own: only the valley's rock, hence red .02 (at 0 Rock.hlsl takes it for the north face, whose pictures this material lacks) and green .62 (lower, earth and moss gather on it as in a hollow, and it is as black as the slit was)
    c = me.color_attributes.new(name=o.data.color_attributes[0].name, type=o.data.color_attributes[0].data_type, domain=o.data.color_attributes[0].domain); c.data.foreach_set('color', np.tile(np.array((.02, .62, 1, 0), np.float32), len(c.data)))
    for m in o.data.materials: me.materials.append(m)
    p = bpy.data.objects.new('plate', me); bpy.context.scene.collection.objects.link(p); bpy.ops.object.select_all(action='DESELECT'); p.select_set(True); o.select_set(True); bpy.context.view_layer.objects.active = o; bpy.ops.object.join()
bpy.ops.object.select_all(action='DESELECT')
for o in lods:
    o.select_set(True)
    for m in o.data.materials: m.name = m.name.split('.')[0]
print('PLATE wrote', [len(o.data.polygons) for o in lods], [(c.name, c.data_type, c.domain) for c in lods[0].data.color_attributes], len(lods[0].data.uv_layers))
bpy.ops.export_scene.fbx(filepath=out, use_selection=True, object_types={'MESH'}, bake_space_transform=True, apply_scale_options='FBX_SCALE_UNITS', mesh_smooth_type='OFF', add_leaf_bones=False, colors_type='LINEAR')
