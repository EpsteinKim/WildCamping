"""Blender: the rock at the fall, nine pieces of two scanned faces (rock_face_01 and _02, Poly Haven, CC0) as large as houses, sunk into each other, and the fallen blocks at their foot.
Tools/blender.sh --factory-startup -b -P Tools/make_fall_wall.py -- <cliff.fbx as make_cliff.py wrote it> <rock.npy> Assets/Art/Climb/fall_wall.fbx [folder for grey pictures]
rock.npy: the points of StreamBuilder's own wall as built (200 columns, 110 rows: right of the fall, out from the wall, over the pool). It stays behind all this and closes the gaps.
Here x is the right of one who looks at the fall, y goes into the wall, z up from the pool; in Unity the model looks along Brook.Face. Vertex colour green: 0 in corners, 1 on edges.
As in photographs of falls: a dark hollow behind the water, a great shoulder on either side that overhangs its foot, broad ledges on top of them, the upper wall set back, blocks as big as a man below."""
import bpy, bmesh, math, os, sys
import numpy as np
from mathutils import Matrix, Vector, kdtree
from mathutils.bvhtree import BVHTree
src, built, out, *pictures = sys.argv[sys.argv.index('--') + 1:]
SCENE = bpy.context.scene
def R(a, ax): return Matrix.Rotation(math.radians(a), 4, ax)
def smooth(a, b, x): t = np.clip((x - a) / (b - a), 0, 1); return t * t * (3 - 2 * t)
def points(m): c = np.empty(len(m.vertices) * 3); m.vertices.foreach_get('co', c); return c.reshape(-1, 3)
def put(m, c): m.vertices.foreach_set('co', np.asarray(c, np.float32).ravel()); m.update()

bpy.ops.wm.read_factory_settings(use_empty=True); bpy.ops.import_scene.fbx(filepath=os.path.abspath(src)); SCENE = bpy.context.scene
cliff = next(o for o in SCENE.objects if o.name == 'cliff_LOD0'); cliff.data.transform(cliff.matrix_world); cliff.matrix_world.identity()
for o in list(SCENE.objects):
    if o != cliff: bpy.data.objects.remove(o)
bm = bmesh.new(); bm.from_mesh(cliff.data); bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-5); bm.to_mesh(cliff.data); bm.free()
bpy.context.view_layer.objects.active = cliff; cliff.select_set(True); bpy.ops.mesh.separate(type='LOOSE')
scans = {} # upright again, about their middle, the small holes shut and the rim drawn into the hill
for o in SCENE.objects:
    c = points(o.data); n = len(o.data.polygons)
    if not 10000 < n < 35000 or np.ptp(c[:, 2]) < 4: continue
    name = 'broad' if n < 25000 else 'bedded' # rock_face_01, _02
    if name == 'bedded': o.data.transform(Matrix.Translation((-.3, -.1, .35)))
    bm = bmesh.new(); bm.from_mesh(o.data)
    left = {e for e in bm.edges if e.is_boundary}; loops = []
    while left:
        todo = [left.pop()]; loop = list(todo)
        while todo:
            for v in todo.pop().verts:
                for f in v.link_edges:
                    if f in left: left.discard(f); todo.append(f); loop.append(f)
        loops.append(loop)
    loops.sort(key=len)
    for loop in loops[:-1]: bmesh.ops.holes_fill(bm, edges=loop, sides=0)
    rim = [v.co.copy() for v in {v for e in loops[-1] for v in e.verts}]; tree = kdtree.KDTree(len(rim))
    for i, p in enumerate(rim): tree.insert(p, i)
    tree.balance()
    mid = (c.min(0) + c.max(0)) / 2
    for v in bm.verts:
        k = 1 - min(1, tree.find(v.co)[2] / .5); v.co.y += 2.1 * k * k * (3 - 2 * k)
    bmesh.ops.triangulate(bm, faces=bm.faces); bm.to_mesh(o.data); bm.free()
    o.data.transform(Matrix.Translation(-Vector(mid))); scans[name] = o.data; print('SCAN', name, n, np.ptp(c, 0).round(1), 'holes', len(loops) - 1)
for o in list(SCENE.objects): bpy.data.objects.remove(o)

q = np.load(built).reshape(200, 110, 3); wall = np.stack([-q[..., 0], -q[..., 1], q[..., 2]], -1).reshape(-1, 3)
across = -q[::-1, :, 0].mean(1); tops = q[::-1, :, 2].max(1)
brow = np.array([c[c[:, 2] > c[:, 2].max() - 1.2][:, 1].max() for c in q[::-1]]) # how far out the ground on top reaches
def crumbs(bm):
    """What hangs together in fewer than 120 triangles would float in the air."""
    left = set(bm.faces)
    while left:
        todo = [left.pop()]; part = list(todo)
        while todo:
            for e in todo.pop().edges:
                for f in e.link_faces:
                    if f in left: left.discard(f); todo.append(f); part.append(f)
        if len(part) < 120: bmesh.ops.delete(bm, geom=part, context='FACES')
def unfold(m, rounds=40):
    """Where the sheet doubles back on itself it stands out as a blade: such places are evened out until none is left."""
    bm = bmesh.new(); bm.from_mesh(m)
    for _ in range(rounds):
        bm.normal_update(); sharp = {v for e in bm.edges if len(e.link_faces) == 2 and e.link_faces[0].normal.dot(e.link_faces[1].normal) < -.1 for v in e.verts}
        if not sharp: break
        near = {e.other_vert(v) for v in sharp for e in v.link_edges} | sharp; to = {v: sum((e.other_vert(v).co for e in v.link_edges), Vector()) / len(v.link_edges) for v in near if not v.is_boundary}
        for v, p in to.items(): v.co = v.co.lerp(p, .7)
    bm.to_mesh(m); bm.free(); return len(sharp)
def ledge(x): return .55 + 2 * (1 - smooth(5, 17, np.abs(x))) # Brook.Ledge
# As StreamBuilder.Face sets it back.
low = ledge(wall[:, 0]); high = np.interp(wall[:, 0], across, tops); wall[:, 1] += 2.6 * smooth(low + 2.4, low + 4, wall[:, 2]) * smooth(high - 1, high - 4, wall[:, 2])
wallfaces = [f for i in range(199) for j in range(109) for f in ((i * 110 + j, i * 110 + j + 1, i * 110 + 111 + j), (i * 110 + j, i * 110 + 111 + j, i * 110 + 110 + j))]
WAY = np.array([(17, 11), (14, 5.8), (11, 3.6), (8, .6), (4, -1), (0, -1.2)]) # the way up to the ledge, right and out, the same on both sides

def way(c):
    """How far points are from the middle of the way."""
    p = np.stack([np.abs(c[:, 0]), -c[:, 1]], 1); near = np.full(len(p), 1e9)
    for a, b in zip(WAY, WAY[1:]): t = np.clip(((p - a) @ (b - a)) / ((b - a) @ (b - a)), 0, 1); near = np.minimum(near, np.linalg.norm(p - a - t[:, None] * (b - a), axis=1))
    return near
def piece(name, scan, x, ahead, z, size, yaw=0, tilt=0, roll=0, mirror=False):
    """Middle at x, its lower edge at z, its foremost tenth `ahead` of the wall's curve. Tilt leans its top out, roll turns it in its own plane."""
    m = scans[scan].copy()
    if mirror: m.transform(Matrix.Scale(-1, 4, (1, 0, 0))); m.flip_normals()
    m.transform(R(yaw, 'Z') @ R(tilt, 'X') @ R(roll, 'Y') @ Matrix.Scale(size, 4)); c = points(m)
    c += (x, 0, z - c[:, 2].min()); c[:, 1] += np.percentile(-c[:, 1] - c[:, 0]**2 / 42, 90) - ahead
    was = c.copy()
    # It bends back to the edge of the ground on top.
    top = np.interp(c[:, 0], across, tops); k = smooth(top - 3.5, top - .3, c[:, 2]); edge = np.interp(c[:, 0], across, brow)
    c[:, 1] += k * (np.maximum(c[:, 1], .9 - edge) - c[:, 1]); above = c[:, 2] > top - .25; c[:, 2] = np.minimum(c[:, 2], top - .25)
    # Clear of the falling water, and of the head of whoever walks behind it.
    mid = np.abs(c[:, 0]) < 3.6; c[mid, 1] = np.maximum(c[mid, 1], -1.5 - .3 * np.abs(c[mid, 0]))
    roof = ledge(c[:, 0]) + 2.5; under = (c[:, 2] < roof) & (z > 0); c[under, 2] = roof[under] + .15 * (c[under, 2] - roof[under])
    near = way(c) # the ends stand on the ground beside it
    # What was pressed flat or pushed in lies in folds: evened out with what is round it.
    e = np.empty(len(m.edges) * 2, int); m.edges.foreach_get('vertices', e); a, b = e.reshape(-1, 2).T; moved = np.clip(np.linalg.norm(c - was, axis=1) / .5, 0, 1)
    for i in range(14):
        s, w, k = np.zeros_like(c), np.zeros(len(c)), moved.copy()
        for f, t in ((a, b), (b, a)): np.add.at(s, f, c[t]); np.add.at(w, f, 1); np.maximum.at(k, f, moved[t] * .8)
        if i < 4: moved = k
        c += (s / np.maximum(w, 1)[:, None] - c) * (.6 * moved)[:, None]
    gone = above | (near < 1.6) & (c[:, 2] < roof - .5)
    put(m, c); bm = bmesh.new(); bm.from_mesh(m); bm.verts.ensure_lookup_table(); bmesh.ops.delete(bm, geom=[f for f in bm.faces if all(gone[v.index] for v in f.verts)], context='FACES'); bm.to_mesh(m); bm.free()
    o = bpy.data.objects.new(name, m); SCENE.collection.objects.link(o); print('PIECE', name, len(m.polygons), 'folds', unfold(m), c.min(0).round(1), c.max(0).round(1)); return o
P = lambda *a, **k: piece(*a, **k)
pieces = [
    P('recess', 'bedded', 0, -1.2, 3.6, 3.7, tilt=2),
    P('left shoulder', 'broad', -14, 3.6, 3.6, 3.0, yaw=30, roll=-5),
    P('right shoulder', 'bedded', 14.5, 3.4, 3.4, 4.4, yaw=-32, tilt=6, roll=7, mirror=True),
    P('brow', 'bedded', .5, 1.2, 17.5, 4.1, tilt=5, mirror=True),
    P('left above', 'bedded', -14.5, 1.6, 16.5, 4.3, yaw=32, roll=5),
    P('right above', 'broad', 11.5, 1.9, 13, 3.0, yaw=-26, roll=-16, mirror=True),
    P('left end', 'broad', -29, 3.0, -2, 3.9, yaw=52, roll=4, mirror=True),
    P('right end', 'broad', 25.5, 2.6, -2, 3.7, yaw=-48, roll=-6),
    P('left top', 'bedded', -30, 1.2, 13, 4.2, yaw=52, roll=8),
]

# Blocks: kind of rock, right, out, height of its top, size, turn. Along the rim of the ledge their tops lie level with it; three stand where the water comes down and part it.
rng = np.random.default_rng(4); blocks = []
def block(kind, x, o, top, size, yaw, flat=1.0, lean=6):
    if kind not in scans:
        old = set(SCENE.objects); bpy.ops.import_scene.fbx(filepath=os.path.abspath(f'Assets/Art/Cover/rock_{kind}.fbx'))
        for a in set(SCENE.objects) - old:
            if a.type == 'MESH' and a.name.split('.')[0].endswith('LOD1'): a.data.transform(a.matrix_world); scans[kind] = a.data
        for a in set(SCENE.objects) - old: bpy.data.objects.remove(a)
    m = scans[kind].copy(); m.materials.clear(); m.transform(R(yaw, 'Z') @ R(rng.uniform(-lean, lean), 'X') @ R(rng.uniform(-lean, lean), 'Y') @ Matrix.Diagonal((size, size, size * flat, 1)))
    c = points(m); c += (x, -o, top - np.percentile(c[:, 2], 97)); put(m, c); b = bpy.data.objects.new('block', m); SCENE.collection.objects.link(b); blocks.append(b)
for side in (-1, 1):
    x = 2.6 + (side > 0) * .5
    while x < 15:
        size = rng.uniform(1.0, 1.7); kind = int(rng.choice([2, 6, 9, 12])); a = 1 - float(smooth(8, 13.5, x))
        block(kind, side * x, x * x / 42 + 2.4 - 1.5 * a + rng.uniform(-.25, .35), float(ledge(x)) + rng.uniform(-.05, .12), size, rng.uniform(-25, 25) - side * x * 2.4 + 180 * rng.integers(2), 1.25, 4)
        if rng.random() < .8: block(int(rng.choice([1, 4, 10, 12])), side * (x + rng.uniform(-.6, .6)), x * x / 42 + 4.0 - 1.5 * a + rng.uniform(0, .8), rng.uniform(.25, 1.0), rng.uniform(.6, 1.35), rng.uniform(0, 360), 1.1, 14)
        x += size * 1.7
for kind, x, o, top, size, yaw in ((12, -1.5, 4.9, .75, 1.15, 20), (2, 1.1, 5.4, .4, 1.0, 100), (10, 2.6, 4.3, 1.1, 1.2, 200)): block(kind, x, o, top, size, yaw, 1.3)
# On the shoulders, and where the ends of the wall meet the ground, clear of the way.
for kind, x, o, top, size, yaw in ((1, -20.5, 14.5, 2.6, 1.5, 30), (12, 21, 15.5, 2.2, 1.6, 200), (6, 21.5, 13.2, 3.0, 1.2, 60), (4, -24.5, 19.5, 2.6, 1.3, 80), (6, 25.5, 21, 2.0, 1.4, 10)): block(kind, x, o, top, size, yaw, 1.2)

# Along the foot of the wall, behind the way, blocks lean half out of it, none further than one can pass.
for side in (-1, 1):
    x = 9.5
    while x < 25:
        size = rng.uniform(.7, 1.5); low = float(ledge(x)); near = wall[(np.abs(wall[:, 0] - side * x) < .9) & (wall[:, 2] > low + .5) & (wall[:, 2] < low + 2)]
        if len(near):
            block(int(rng.choice([0, 2, 6, 9, 12])), side * x, 0, low + rng.uniform(.5, 2.3), size, rng.uniform(0, 360), 1.3, 12); b = blocks[-1].data; c = points(b)
            c[:, 1] += near[:, 1].min() - rng.uniform(.25, .65) - np.percentile(c[:, 1], 3)
            body = c[(c[:, 2] > low + .25) & (c[:, 2] < low + 2.4)]
            while len(body) and way(body).min() < .95: c[:, 1] += .1; body[:, 1] += .1
            put(b, c)
        x += size * rng.uniform(1.1, 2.2)

# What nobody sees goes: tried from the ground before the fall, from the ledge and from the air.
V, F, own = [wall], [np.array(wallfaces)], []; n = len(wall)
for o in pieces + blocks:
    c = points(o.data); t = np.empty(len(o.data.polygons) * 3, int); o.data.polygons.foreach_get('vertices', t); own.append((o, sum(map(len, F)), len(t) // 3)); V.append(c); F.append(t.reshape(-1, 3) + n); n += len(c)
V = np.concatenate(V); F = np.concatenate(F); tree = BVHTree.FromPolygons(V.tolist(), F.tolist())
eyes = [(x, -o, z) for x, o, z in [(-22, 18, 2.5), (-9, 26, 2.2), (0, 32, 2), (6, 30, 2.5), (14, 24, 2.5), (22, 18, 3), (-14, 7, 2.6), (14, 7, 2.6), (-8, 1, 4.1), (8, 1, 4.1), (-3, -1, 4.2), (3, -1, 4.2), (-9, -1.6, 3.9), (9, -1.6, 3.9), (0, 60, 30), (-40, 50, 25), (40, 50, 25), (0, 90, 8)]]
for o, first, many in own:
    mids = V[F[first:first + many]].mean(1); seen = np.zeros(many, bool)
    for e in eyes:
        e = Vector(e)
        for i in np.flatnonzero(~seen):
            to = Vector(mids[i]) - e; far = to.length; hit = tree.ray_cast(e, to / far, far + .1)
            if hit[2] is not None and (hit[2] == first + i or hit[3] > far - .12): seen[i] = True
    t = F[first:first + many] - F[first:first + many].min()
    for _ in range(5): v = np.zeros(t.max() + 1, bool); v[t[seen].ravel()] = True; seen |= v[t].any(1)
    bm = bmesh.new(); bm.from_mesh(o.data); bm.faces.ensure_lookup_table(); bmesh.ops.delete(bm, geom=[bm.faces[i] for i in np.flatnonzero(~seen)], context='FACES'); crumbs(bm); bm.to_mesh(o.data); bm.free(); print('SEEN', o.name, many, int(seen.sum()))

def join(objects, name):
    bpy.ops.object.select_all(action='DESELECT')
    for o in objects: o.select_set(True)
    bpy.context.view_layer.objects.active = objects[0]
    if len(objects) > 1: bpy.ops.object.join()
    o = bpy.context.view_layer.objects.active; o.name = o.data.name = name; o.data.materials.clear(); return o
def less(o, name, many):
    c = bpy.data.objects.new(name, o.data.copy()); SCENE.collection.objects.link(c); bpy.context.view_layer.objects.active = c; d = c.modifiers.new('d', 'DECIMATE'); d.ratio = min(1, many / len(o.data.polygons)); bpy.ops.object.modifier_apply(modifier='d'); return c
def marks(o):
    me = o.data; n = len(me.vertices); co = points(me); no = np.empty(n * 3); me.vertices.foreach_get('normal', no); no = no.reshape(-1, 3); e = np.empty(len(me.edges) * 2, int); me.edges.foreach_get('vertices', e); a, b = e.reshape(-1, 2).T
    def mean(x):
        s = x.copy(); c = np.ones(n); np.add.at(s, a, x[b]); np.add.at(s, b, x[a]); np.add.at(c, a, 1); np.add.at(c, b, 1); return s / (c[:, None] if x.ndim > 1 else c)
    m = co
    for _ in range(5): m = mean(m)
    k = mean(((co - m) * no).sum(1)); k /= np.std(k) * 4; c = np.ones((n, 4), np.float32); c[:, 0] = 0; c[:, 1] = np.clip(.6 + k, 0, 1); c[:, 2:] = 0
    for old in list(me.color_attributes): me.color_attributes.remove(old)
    me.color_attributes.new('Col', 'FLOAT_COLOR', 'POINT').data.foreach_set('color', c.ravel())
rock, heap = join(pieces, 'rock'), join(blocks, 'heap'); done = []
for level, (a, b) in enumerate(((43000, 14000), (21500, 7000), (10500, 3000))):
    o = join([less(rock, 'a', a), less(heap, 'b', b)], f'fall_wall_LOD{level}'); print('FOLDS', level, unfold(o.data)); marks(o)
    for p in o.data.polygons: p.use_smooth = True
    if not o.data.uv_layers: o.data.uv_layers.new(name='UVMap')
    done.append(o)
for o in (rock, heap): bpy.data.objects.remove(o)
print('FALL WALL', [len(o.data.polygons) for o in done])
bpy.ops.object.select_all(action='DESELECT')
for o in done: o.select_set(True)
bpy.ops.export_scene.fbx(filepath=os.path.abspath(out), use_selection=True, object_types={'MESH'}, bake_space_transform=True, apply_scale_options='FBX_SCALE_UNITS', mesh_smooth_type='OFF', add_leaf_bones=False, colors_type='LINEAR')

if pictures:
    for o in done[1:]: o.hide_render = True
    def mesh(name, v, f): m = bpy.data.meshes.new(name); m.from_pydata(v, [], f); o = bpy.data.objects.new(name, m); SCENE.collection.objects.link(o); return o
    def dye(o, c, glow=0):
        m = bpy.data.materials.new('m'); m.use_nodes = True; b = next(n for n in m.node_tree.nodes if n.type == 'BSDF_PRINCIPLED'); b.inputs['Base Color'].default_value = (*c, 1); b.inputs['Emission Strength'].default_value = glow; o.data.materials.append(m)
    zs = np.linspace(0, 34, 20); water = mesh('water', [(s, -(1.85 + .9 * math.sqrt((34 - z) / 4.6)), z) for z in zs for s in (-1.7, 1.7)], [(2 * i, 2 * i + 1, 2 * i + 3, 2 * i + 2) for i in range(19)])
    dye(mesh('back', wall.tolist(), wallfaces), (.3, .3, .3)); dye(mesh('pool', [(-60, -60, 0), (60, -60, 0), (60, 20, 0), (-60, 20, 0)], [(0, 1, 2, 3)]), (.1, .13, .13)); dye(done[0], (.35, .35, .35)); dye(water, (1, 1, 1), .5)
    s = bpy.data.objects.new('sun', bpy.data.lights.new('sun', 'SUN')); s.data.energy = 2.6; s.data.angle = .02; s.rotation_euler = [math.radians(a) for a in (48, 0, 35)]; SCENE.collection.objects.link(s)
    w = bpy.data.worlds.new('w'); SCENE.world = w; w.use_nodes = True; b = next(n for n in w.node_tree.nodes if n.type == 'BACKGROUND'); b.inputs[0].default_value = (.6, .75, 1, 1); b.inputs[1].default_value = .55
    SCENE.render.engine = 'CYCLES'; SCENE.cycles.samples = 12; SCENE.cycles.use_denoising = True; SCENE.cycles.max_bounces = 2; SCENE.render.resolution_x, SCENE.render.resolution_y = 960, 540; SCENE.view_settings.view_transform = 'Standard'; SCENE.render.image_settings.file_format = 'JPEG'
    cam = bpy.data.objects.new('cam', bpy.data.cameras.new('cam')); SCENE.collection.objects.link(cam); cam.data.sensor_fit = 'VERTICAL'; SCENE.camera = cam
    for name, eye, to, fov in (('pool', (-6, -30, 2.5), (0, 0, 11), 75), ('stand', (9, -26, 2.2), (-1, 0, 9), 75), ('ledge', (-12, -11, 3.4), (-3, -2, 3.5), 75), ('behind', (-9, -.8, 3.9), (4, .5, 5.2), 75), ('far', (-25, -75, 9), (0, 0, 14), 35), ('up', (7, .3, 4.0), (-3, -1, 8), 75)):
        cam.location = eye; cam.rotation_euler = (Vector(to) - Vector(eye)).to_track_quat('-Z', 'Y').to_euler(); cam.data.angle = math.radians(fov); SCENE.render.filepath = f'{pictures[0]}/g_{name}.jpg'; bpy.ops.render.render(write_still=True)
