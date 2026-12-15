"""Blender: the faces of the long climb, one per pitch, laid from the same Poly Haven scans as the practice cliff.
blender --factory-startup -b -P Tools/make_wall.py -- <folder with the .blend sources> Assets/Art/Climb/Wall [name ...]
A face looks along -y, its foot is at z = 0 and the ground on top starts at y = DEPTH(height). WallBuilder.cs knows the same names, heights and widths.
Every scan is freed of its own lean by a shear, which keeps level treads level, bent over one smooth wall, and sinks at its rim into its neighbours."""
import bpy, bmesh, sys, os, math
import numpy as np
from mathutils import Vector, kdtree
from mathutils.bvhtree import BVHTree

args = sys.argv[sys.argv.index('--') + 1:]
src, out = (os.path.abspath(p) for p in args[:2])
os.makedirs(out, exist_ok=True)
scene = bpy.context.scene
for o in list(bpy.data.objects): bpy.data.objects.remove(o)

# name: height, width, lean in degrees, seed, share of the smoother scan, bulge
FACES = {
    'p01': (14, 15, 76, 1, .15, .5), 'p02': (17, 14, 77, 2, .2, .7), 'p03': (12, 13, 76, 3, .15, .5), 'p04': (13, 13, 77, 4, .2, .6),
    'p05': (16, 15, 78, 5, .2, .8), 'p06': (15, 14, 77, 6, .2, .6), 'p07': (19, 15, 78, 7, .2, .8), 'p08': (18, 14, 77, 8, .2, .7),
    'p09': (18, 14, 78, 9, .25, .7), 'p10': (17, 15, 77, 10, .2, .8), 'p11': (19, 14, 78, 11, .25, .7), 'p12': (14, 14, 77, 12, .2, .6),
    'd03': (25, 14, 82, 21, .4, .9), 'd09': (24, 14, 82, 22, .4, .9), 'd11': (25, 14, 83, 23, .4, .9),
}

def source(asset, obj):
    with bpy.data.libraries.load(f'{src}/{asset}/{asset}.blend') as (a, b): b.objects = [obj]
    o = b.objects[0]; o.modifiers.clear(); me = o.data
    bm = bmesh.new(); bm.from_mesh(me); bmesh.ops.triangulate(bm, faces=bm.faces[:]); bm.to_mesh(me)
    rim = np.array([v.co for v in bm.verts if v.is_boundary]); bm.free()
    co = np.empty(len(me.vertices) * 3); me.vertices.foreach_get('co', co); co = co.reshape(-1, 3)
    tri = np.empty(len(me.polygons) * 3, int); me.polygons.foreach_get('vertices', tri)
    uv = np.empty(len(me.loops) * 2); me.uv_layers.active.data.foreach_get('uv', uv)
    # Out of the wall, without the lean and the large shape of the scan.
    x, z = co[:, 0], co[:, 2]; mx, mz = (x.min() + x.max()) / 2, (z.min() + z.max()) / 2; x = x - mx; z = z - mz
    terms = np.stack([x**i * z**j for i in range(4) for j in range(4 - i)], 1)
    fit = np.linalg.lstsq(terms, -co[:, 1], rcond=None)[0]
    off = -co[:, 1] - terms @ fit
    tree = kdtree.KDTree(len(rim))
    for i, p in enumerate(rim): tree.insert((p[0] - mx, 0, p[2] - mz), i)
    tree.balance()
    edge = np.array([tree.find((a, 0, b))[2] for a, b in zip(x, z)])
    print('SCAN', asset, len(tri) // 3, [round(float(v.max() - v.min()), 2) for v in (x, off, z)], 'relief', np.round(np.percentile(off, [2, 25, 75, 98]), 2))
    return dict(name=asset, x=x, z=z, off=off, edge=edge, tri=tri.reshape(-1, 3), uv=uv.reshape(-1, 3, 2), wide=x.max() - x.min(), high=z.max() - z.min())

scans = [source('rock_face_01', 'rock_face_01'), source('rock_face_02', 'rock_face_02'), source('mountainside', 'mountainside_LOD2')]
mats = [bpy.data.materials.new(s['name']) for s in scans]

def smooth(a, b, x): t = np.clip((x - a) / (b - a), 0, 1); return t * t * (3 - 2 * t)

def build(name, H, W, lean, seed, plain, bulge):
    rng = np.random.default_rng(seed)
    slope = math.tan(math.radians(90 - lean)); R = .55; back = 3.6
    ph = rng.uniform(0, 6.28, 8)
    def relief(u, h):
        """Large shape: ribs and corners across, steeper and flatter belts upwards. Metres towards the climber."""
        r = bulge * (np.sin(u * .55 + ph[0] + h * .10) * .5 + np.sin(u * 1.13 + ph[1] - h * .07) * .3) + bulge * (np.sin(h * .52 + ph[2] + u * .12) * .45 + np.sin(h * 1.05 + ph[3]) * .22)
        return r * smooth(0, 2.5, H - h) * (.35 + .65 * smooth(-1, 2, h))
    def wall(u, v, off):
        """v runs up the wall, over the lip and back along the ground on top."""
        over = np.clip((v - (H - R)) / (R * math.pi / 2), 0, 1); a = over * math.pi / 2; flat = np.maximum(0, v - (H - R) - R * math.pi / 2)
        h = np.minimum(v, H - R)
        y = h * slope + R * (1 - np.cos(a)) + flat; z = h + R * np.sin(a) - np.maximum(0, flat - back + 1.5) * .45
        side = np.maximum(0, np.abs(u) - W / 2 + 2.2); y = y + side**2 * .32
        tame = 1 - .72 * smooth(0, 1, over)
        o = off * tame
        return u, y - relief(u, z) * (1 - over) - o * np.cos(a), z + o * np.sin(a)
    V, T, UV, M = [], [], [], []; n = 0; total = H - R + R * math.pi / 2 + back
    def lay(k, cu, cv, size, deep):
        nonlocal n
        s = scans[k]
        flip = -1 if rng.random() < .5 else 1
        turn = math.radians(rng.uniform(-9, 9)); c, d = math.cos(turn), math.sin(turn)
        x, z = s['x'] * flip * size, s['z'] * size
        tu, tv = cu + x * c - z * d, cv + x * d + z * c
        sink = (1 - smooth(0, 1.0, s['edge'] * size)) * 1.1
        off = s['off'] * size * (.9 if k < 2 else .75) + rng.uniform(-.12, .12) - sink - deep
        f = s['tri']; w = s['uv']
        if flip < 0: f = f[:, ::-1]; w = w[:, ::-1]
        keep = ((tv[f].min(1) < total) & (tv[f].max(1) > -1.5) & (np.abs(tu[f]).min(1) < W / 2 + 1.6) & (s['edge'][f].max(1) * size > .12))
        V.append(np.stack(wall(tu, tv, off), 1)); T.append(f[keep] + n); UV.append(w[keep]); M.append(np.full(keep.sum(), k)); n += len(x)
    # A plain layer behind, so that no hole in a scan or between two of them looks through.
    for cv in np.arange(1.5, total + 3, 4.2):
        for cu in np.arange(-W / 2, W / 2 + 4, 4.4): lay(2, cu, cv, .8, .45)
    v = -1.6
    while v < total:
        u = -W / 2 - rng.uniform(0, 2)
        while u < W / 2 + 1:
            k = 2 if rng.random() < plain or abs(u) > W / 2 - 1.5 and rng.random() < .5 else int(rng.random() < .5)
            size = rng.uniform(.95, 1.35) if k < 2 else rng.uniform(.62, .85)
            wide = scans[k]['wide'] * size
            lay(k, u + wide * .36, v + scans[k]['high'] * size * .36 + rng.uniform(-.4, .4), size, 0)
            u += wide * .68
        v += 3.1
    V = np.concatenate(V); T = np.concatenate(T); UV = np.concatenate(UV); M = np.concatenate(M)

    # Keep only what can be seen: the first thing hit from many sides, and its neighbours.
    tree = BVHTree.FromPolygons(V.tolist(), T.tolist())
    seen = np.zeros(len(T), bool); cell = .045
    us = np.arange(-W / 2 - 1.6, W / 2 + 1.6, cell); hs = np.arange(-1.4, H + 2.5, cell)
    for dx, dz in ((0, .0), (.55, .1), (-.55, .1), (0, .9), (0, -.7)):
        way = Vector((-dx, 1, -dz)).normalized()
        for a in us:
            for b in hs:
                hit = tree.ray_cast(Vector((a + dx * 9 * 1, b * slope - 9, b + dz * 9)), way)
                if hit[2] is not None: seen[hit[2]] = True
    for a in us:
        for b in np.arange(-1, H * slope + back + 1, cell):
            hit = tree.ray_cast(Vector((a, b, H + 4)), Vector((0, 0, -1)))
            if hit[2] is not None: seen[hit[2]] = True
    for _ in range(2):
        near = np.zeros(len(V), bool); near[T[seen].ravel()] = True; seen |= near[T].any(1)
    T, UV, M = T[seen], UV[seen], M[seen]
    used, T = np.unique(T, return_inverse=True); T = T.reshape(-1, 3); V = V[used]
    me = bpy.data.meshes.new(name + '_LOD0'); me.from_pydata(V.tolist(), [], T.tolist())
    for m in mats: me.materials.append(m)
    me.polygons.foreach_set('material_index', M.astype('i4')); me.uv_layers.new(name='UVMap').data.foreach_set('uv', UV.ravel())
    me.polygons.foreach_set('use_smooth', np.ones(len(T), bool)); me.update()
    o = bpy.data.objects.new(me.name, me); scene.collection.objects.link(o)
    first = len(T); per = H * W
    def less(o, name, ratio):
        c = bpy.data.objects.new(name, o.data.copy()); c.data.name = name; scene.collection.objects.link(c)
        c.modifiers.new('d', 'DECIMATE').ratio = min(1, ratio); bpy.context.view_layer.objects.active = c
        bpy.ops.object.select_all(action='DESELECT'); c.select_set(True); bpy.ops.object.modifier_apply(modifier='d'); return c
    lod0 = less(o, name + '_LOD0', per * 330 / first); bpy.data.objects.remove(o); lod0.name = lod0.data.name = name + '_LOD0'
    n0 = len(lod0.data.polygons)
    lods = [lod0, less(lod0, name + '_LOD1', .28), less(lod0, name + '_LOD2', .06), less(lod0, name + '_LOD3', .012)]
    bpy.ops.object.select_all(action='DESELECT')
    for o in lods: o.select_set(True)
    print('FACE', name, 'all', first, [len(o.data.polygons) for o in lods], [round(x, 1) for x in lods[0].dimensions], flush=True)
    bpy.ops.export_scene.fbx(filepath=f'{out}/{name}.fbx', use_selection=True, object_types={'MESH'}, bake_space_transform=True, apply_scale_options='FBX_SCALE_UNITS', mesh_smooth_type='OFF', add_leaf_bones=False)
    if os.environ.get('KEEP'): bpy.ops.wm.save_as_mainfile(filepath=f"{os.environ['KEEP']}/{name}.blend")
    for o in lods: bpy.data.objects.remove(o)

for name in args[2:] or FACES: build(name, *FACES[name])
