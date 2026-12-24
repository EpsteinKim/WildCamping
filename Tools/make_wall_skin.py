"""One skin out of the scans that run through each other in a face of the long climb (Tools/make_wall.py). Three steps, work files in ~/Library/Caches/WildCampingWork/wall-skin:
Tools/blender.sh --factory-startup -b -P Tools/make_wall_skin.py -- open p01 [fbx]                                                    the face as it is
uv run --no-project -q --with numpy --with scipy --with scikit-image python -I Tools/make_wall_skin.py weld p01                       what one can see of all pieces together, welded where they cross
Tools/blender.sh --factory-startup -b -P Tools/make_wall_skin.py -- close p01                                                         thinned to the triangles it had, its two near levels over those of Assets/Art/Climb/Wall/p01.fbx
The skin keeps to the old rock but for a hand's breadth beside a crossing. A trial: p01 lost a tenth of its hand holds (ART.md, rocks), so the game still has the pieces. Run `open` on the pieces only, not on a skin made here."""
import sys, os, time, math, numpy as np
bpy = None
try: import bpy
except ImportError: pass
args = sys.argv[sys.argv.index('--') + 1:] if '--' in sys.argv else sys.argv[1:]; step, name = args[:2]
WORK = os.path.expanduser('~/Library/Caches/WildCampingWork/wall-skin'); os.makedirs(WORK, exist_ok=True); HOME = os.path.join(os.path.dirname(os.path.abspath(__file__)), '../Assets/Art/Climb/Wall'); T0 = time.time()
CELL, REACH, SOFT = .035, .09, .05   # metres: the grid, how far beside a crossing the weld reaches, how round it is
def say(*a): print('SKIN', round(time.time() - T0), 's', *a, flush=True)

def open_():
    for o in list(bpy.data.objects): bpy.data.objects.remove(o)
    bpy.ops.import_scene.fbx(filepath=args[2] if len(args) > 2 else f'{HOME}/{name}.fbx'); o = next(o for o in bpy.data.objects if o.name.endswith('_LOD0')); me = o.data; me.transform(o.matrix_world); me.calc_loop_triangles()
    v = np.empty(len(me.vertices) * 3); me.vertices.foreach_get('co', v); t = np.empty(len(me.loop_triangles) * 3, int); me.loop_triangles.foreach_get('vertices', t); l = np.empty(len(t), int); me.loop_triangles.foreach_get('loops', l); uv = np.empty(len(me.loops) * 2); me.uv_layers.active.data.foreach_get('uv', uv); m = np.empty(len(t) // 3, int); me.loop_triangles.foreach_get('material_index', m)
    np.savez(f'{WORK}/{name}-old.npz', v=v.reshape(-1, 3), t=t.reshape(-1, 3), uv=uv.reshape(-1, 2)[l].reshape(-1, 3, 2), m=m, names=[x.name for x in me.materials])
    bpy.ops.wm.save_as_mainfile(filepath=f'{WORK}/{name}-old.blend'); say('OLD', len(t) // 3, 'triangles', v.reshape(-1, 3).min(0).round(2), v.reshape(-1, 3).max(0).round(2), [(o.name, len(o.data.polygons)) for o in bpy.data.objects if o.type == 'MESH'], [x.name for x in me.materials])

def samples(v, t, step):
    """Points on every triangle, no farther apart than `step`, with the triangle each lies on."""
    a, b, c = v[t[:, 0]], v[t[:, 1]], v[t[:, 2]]; far = np.maximum(np.maximum(np.linalg.norm(b - a, axis=1), np.linalg.norm(c - a, axis=1)), np.linalg.norm(c - b, axis=1)); n = np.clip(np.ceil(far / step).astype(int), 1, 60); P, I = [], []
    for k in np.unique(n):
        i = np.flatnonzero(n == k); u, w = np.meshgrid(np.arange(k + 1), np.arange(k + 1)); keep = u + w <= k; u, w = u[keep] / k, w[keep] / k
        P.append((a[i][:, None] + (b - a)[i][:, None] * u[None, :, None] + (c - a)[i][:, None] * w[None, :, None]).reshape(-1, 3)); I.append(np.repeat(i, len(u)))
    return np.concatenate(P).astype(np.float32), np.concatenate(I)

def weld():
    from scipy import ndimage as nd
    from scipy.sparse import coo_matrix
    from scipy.sparse.csgraph import connected_components
    from scipy.spatial import cKDTree
    from skimage.measure import marching_cubes
    d = np.load(f'{WORK}/{name}-old.npz'); v, t = d['v'], d['t']; _, same = np.unique(np.round(v, 4), axis=0, return_inverse=True); same = same.ravel(); f = same[t]
    _, part = connected_components(coo_matrix((np.ones(2 * len(f)), (np.r_[f[:, 0], f[:, 1]], np.r_[f[:, 1], f[:, 2]])), (same.max() + 1,) * 2), directed=False); part = part[f[:, 0]]
    normal = np.cross(v[t[:, 1]] - v[t[:, 0]], v[t[:, 2]] - v[t[:, 0]]); area = np.linalg.norm(normal, axis=1) / 2; normal /= 2 * area[:, None] + 1e-12
    say('parts', part.max() + 1, 'area m2', area.sum().round(), 'the largest', np.sort(np.bincount(part, area))[::-1][:12].round(1))
    P, I = samples(v, t, CELL * .5); low = v.min(0) - 6 * CELL; size = np.ceil((v.max(0) - low) / CELL).astype(int) + 7; q = ((P - low) / CELL + .5).astype(int); wall = np.zeros(size, bool); wall[tuple(q.T)] = True; say('cells', size, 'points', len(P))
    # Out is what light reaches from the front, from above and from the sides: whatever hides behind the first sheet is left out. A slanting ray comes in only where the front is free, or it would shine in behind the face.
    front = np.where(wall.any(1), wall.argmax(1), -1); gap = front < 0; front = front[tuple(nd.distance_transform_edt(gap, return_distances=False, return_indices=True))]; rock = ~gap; over = gap & ~np.maximum.accumulate(rock[:, ::-1], 1)[:, ::-1] & rock.any(1)[:, None]; front[over] = size[1]; free = np.arange(size[1])[None, :, None] < front[:, None]; thick = nd.binary_dilation(wall) | (~free & gap[:, None]); out = free.copy()
    def shift(a, sx, sz, edge): m = edge.copy(); m[max(sx, 0):a.shape[0] + min(sx, 0), max(sz, 0):a.shape[1] + min(sz, 0)] = a[max(-sx, 0):a.shape[0] - max(sx, 0), max(-sz, 0):a.shape[1] - max(sz, 0)]; return m
    for dx, dz in ((.6, .1), (-.6, .1), (.3, -.5), (-.3, -.5), (0, .9), (0, -.8), (1.2, 0), (-1.2, 0), (.5, .7), (-.5, .7), (0, -1.6)):
        lit = free[:, 0]; px = pz = 0
        for y in range(size[1]): nx, nz = round(dx * y), round(dz * y); lit = shift(lit, nx - px, nz - pz, free[:, y]) & ~thick[:, y]; px, pz = nx, nz; out[:, y] |= lit
    for dx, dy in ((0, 0), (.5, .2), (-.5, .2)):
        lit = free[:, :, -1]; px = py = 0
        for i, z in enumerate(range(size[2] - 1, -1, -1)): nx, ny = round(dx * i), round(dy * i); lit = shift(lit, nx - px, ny - py, free[:, :, z]) & ~thick[:, :, z]; px, py = nx, ny; out[:, :, z] |= lit
    out = nd.binary_dilation(out, iterations=4, mask=~wall); say('out', out.mean().round(3), 'of it only by slanting light', (out & ~free).mean().round(4))
    # Signed distance to the old rock in a band of six cells, plus outside.
    BAND = 6; seen = nd.binary_dilation(out, iterations=2)[tuple(q.T)]; P, I = P[seen], I[seen]; tree = cKDTree(P, balanced_tree=False); say('seen points', len(P))
    near = nd.binary_dilation(out, iterations=BAND) & nd.binary_dilation(~out, iterations=BAND); at = np.argwhere(near); X = (at * CELL + low).astype(np.float32); far, k = tree.query(X, workers=4, distance_upper_bound=BAND * CELL); lost = ~np.isfinite(far); k[lost] = 0; off = X - P[k]; flat = (off * normal[I[k]]).sum(1); side = np.sqrt(np.maximum(0, far ** 2 - flat ** 2)); dist = np.where(side < CELL * .4, np.abs(flat), far)
    outside = np.where(wall[near], flat > 0, out[near]); sd = np.where(out, BAND * CELL, -BAND * CELL).astype(np.float32); sd[near] = np.clip(np.where(outside, dist, -dist), -BAND * CELL, BAND * CELL); say('distance', len(at), 'cells, far from any rock', int(lost.sum()))
    # Two pieces cross where the skin passes from one to another and bends there; where they lie in one line nothing is to be done.
    a, b, _, _ = marching_cubes(sd, 0, gradient_direction='ascent'); far, k = tree.query(a * CELL + low, workers=4, distance_upper_bound=.1); ok = np.isfinite(far); k[~ok] = 0; i = I[k]; e = np.concatenate([b[:, :2], b[:, 1:]]); e = e[ok[e].all(1) & (part[i[e[:, 0]]] != part[i[e[:, 1]]]) & ((normal[i[e[:, 0]]] * normal[i[e[:, 1]]]).sum(1) < .87)]; say('crossings', len(e))
    away = np.full(size, 9, np.float32); away[near] = cKDTree(a[e].mean(1)).query(at, workers=4, distance_upper_bound=(REACH + CELL) / CELL + 1)[0] * CELL; w = np.clip(1 - (away - .5 * CELL) / REACH, 0, 1); w = w * w * (3 - 2 * w); w[w < 1e-4] = 0
    soft = nd.gaussian_filter(sd, SOFT / CELL); grain = np.random.default_rng(5).normal(size=size).astype(np.float32); rough = sum(nd.gaussian_filter(grain, s) * s ** 1.5 * a for s, a in ((1.2, .006), (3.5, .010))) * 3.7; new = sd * (1 - w) + (soft + rough) * w
    V, F, _, _ = marching_cubes(new, 0, gradient_direction='descent'); V = V * CELL + low; say('surface', len(F)); moved, _ = tree.query(V, workers=4, distance_upper_bound=.2); keep = (moved < .12)[F].all(1); F = F[keep]; used, F = np.unique(F, return_inverse=True); F = F.reshape(-1, 3); V, moved = V[used], moved[used]
    _, bit = connected_components(coo_matrix((np.ones(2 * len(F)), (np.r_[F[:, 0], F[:, 1]], np.r_[F[:, 1], F[:, 2]])), (len(V),) * 2), directed=False); many = np.bincount(bit[F[:, 0]]); say('loose bits', len(many), 'largest', np.sort(many)[::-1][:6]); F = F[many[bit[F[:, 0]]] >= 3000]; used, F = np.unique(F, return_inverse=True); F = F.reshape(-1, 3); V, moved = V[used], moved[used]; W = nd.map_coordinates(w, ((V - low) / CELL).T, order=1); n = np.cross(V[F[:, 1]] - V[F[:, 0]], V[F[:, 2]] - V[F[:, 0]]).sum(0); assert n[1] < 0 < n[2], 'inside out: hands and rays go through it'; say('SKIN', len(F), 'triangles; welded', round(float((W > .5).mean()) * 100), '% of the points; off the old rock mm, elsewhere', (np.percentile(moved[W < .05], (50, 95, 99.5)) * 1000).round(1), 'at the welds', (np.percentile(moved[W > .5], (50, 95, 99.5)) * 1000).round(1))
    np.savez(f'{WORK}/{name}-new.npz', v=V, f=F, part=part)

def close_():
    from mathutils.bvhtree import BVHTree
    from mathutils import Vector
    d, new = np.load(f'{WORK}/{name}-old.npz'), np.load(f'{WORK}/{name}-new.npz'); v, t, uv, m, part = d['v'], d['t'], d['uv'], d['m'], new['part']; scene = bpy.context.scene
    for o in list(bpy.data.objects): bpy.data.objects.remove(o)
    mats = [bpy.data.materials.new(str(n).split('.')[0]) for n in d['names']]; me = bpy.data.meshes.new(name); me.from_pydata(new['v'].tolist(), [], new['f'].tolist()); first = bpy.data.objects.new(name, me); scene.collection.objects.link(first)
    def less(o, called, ratio):
        c = bpy.data.objects.new(called, o.data.copy()); c.data.name = called; scene.collection.objects.link(c); c.modifiers.new('d', 'DECIMATE').ratio = min(1, ratio); bpy.context.view_layer.objects.active = c; bpy.ops.object.select_all(action='DESELECT'); c.select_set(True); bpy.ops.object.modifier_apply(modifier='d'); return c
    lod0 = less(first, name + '_LOD0', len(t) / len(new['f'])); bpy.data.objects.remove(first); me = lod0.data; say('LOD0', len(me.polygons))
    # Every triangle takes the picture of the piece it lies on; one that spans a weld takes none (a single point: Rind.cs marks it as not sharp, and Rock.hlsl then uses the mountain's rock alone).
    whole = BVHTree.FromPolygons(v.tolist(), t.tolist()); ids = [np.flatnonzero(part == p) for p in range(part.max() + 1)]; trees = {}
    def spot(p, x):
        if p not in trees: trees[p] = BVHTree.FromPolygons(v.tolist(), t[ids[p]].tolist())
        hit = trees[p].find_nearest(x); k = ids[p][hit[2]]; a, b, c = v[t[k]]; e, g, h = b - a, c - a, np.array(hit[0]) - a; E, G, H, r, s = e @ e, g @ g, e @ g, h @ e, h @ g; D = max(E * G - H * H, 1e-14); y, z = (G * r - H * s) / D, (E * s - H * r) / D; return uv[k][0] * (1 - y - z) + uv[k][1] * y + uv[k][2] * z, hit[3], m[k]
    for x in mats: me.materials.append(x)
    U = np.zeros((len(me.polygons) * 3, 2), np.float32); M = np.zeros(len(me.polygons), 'i4'); plain = 0; me.polygons.foreach_set('use_smooth', np.ones(len(me.polygons), bool))
    weld = np.zeros(len(me.vertices), bool)
    for i, p in enumerate(me.polygons):
        k = whole.find_nearest(p.center)[2]; got = [spot(part[k], me.vertices[j].co) for j in p.vertices]; M[i] = m[k]; U[i * 3:i * 3 + 3] = [g[0] for g in got]
        if max(g[1] for g in got) > .06: weld[list(p.vertices)] = True
    for i, p in enumerate(me.polygons):   # and those beside them, so that the picture fades out towards the weld
        if weld[list(p.vertices)].any(): U[i * 3 + 1:i * 3 + 3] = U[i * 3]; plain += 1
    me.polygons.foreach_set('material_index', M); me.uv_layers.new(name='UVMap').data.foreach_set('uv', U.ravel()); me.update(); say('without a picture of their own', plain)
    # The two far levels stay as they were: from there no crossing shows, and one skin with its many small arches does not go below 8,000 triangles.
    with bpy.data.libraries.load(f'{WORK}/{name}-old.blend') as (had, get): get.objects = [f'{name}_LOD2', f'{name}_LOD3']
    for o in get.objects:
        o.parent = None; scene.collection.objects.link(o)
        for s in o.material_slots: s.material = next(x for x in mats if x.name.split('.')[0] == s.material.name.split('.')[0])
    lods = [lod0, less(lod0, name + '_LOD1', .28), *get.objects]; bpy.ops.object.select_all(action='DESELECT')
    for o in lods: o.select_set(True)
    bpy.ops.export_scene.fbx(filepath=f'{HOME}/{name}.fbx', use_selection=True, object_types={'MESH'}, bake_space_transform=True, apply_scale_options='FBX_SCALE_UNITS', mesh_smooth_type='OFF', add_leaf_bones=False); say('FACE', name, [len(o.data.polygons) for o in lods], [round(x, 1) for x in lod0.dimensions])
if step == 'open': open_()
if step == 'weld': weld()
if step == 'close': close_()
