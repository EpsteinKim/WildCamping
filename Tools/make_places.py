"""Blender: the hut, the bent tree, drowned firs, cairn and props of the places to find.
blender --factory-startup -b -P Tools/make_places.py -- <folder with Poly Haven sources> Assets/Art
Firs and stones are reworked from the finished models in Assets/Art/Trees and Assets/Art/Cover."""
import bpy, sys, os, math
import numpy as np
from mathutils import Matrix, Vector

src, art = (os.path.abspath(p) for p in sys.argv[sys.argv.index('--') + 1:][:2])
out = art + '/Places'; os.makedirs(out, exist_ok=True)
scene = bpy.context.scene
for o in list(bpy.data.objects): bpy.data.objects.remove(o)

# ---------------------------------------------------------------- pictures

def pixels(path):
    i = bpy.data.images.load(path); a = np.empty(len(i.pixels), np.float32); i.pixels.foreach_get(a); return i, a.reshape(-1, 4)

def save(name, size, data):
    j = bpy.data.images.new('out', *size, alpha=name.endswith('png')); j.pixels.foreach_set(np.clip(data, 0, 1).astype(np.float32).ravel())
    j.file_format = 'PNG' if name.endswith('png') else 'JPEG'; j.filepath_raw = f'{out}/{name}'; j.save(quality=92) if name.endswith('jpg') else j.save()

def picture(path, name, change=None):
    i, a = pixels(path); a = a.copy()
    if change: a = change(a)
    save(name, i.size, a)

def pale(a):  # bark that has stood dead for years: grey, bleached, streaked by its own texture
    g = a[:, :3].mean(1, keepdims=True); a[:, :3] = (g * .85 + a[:, :3] * .15) * np.array([1.0, .97, .92]) * 2.1 + .1; return a

# ---------------------------------------------------------------- meshes

def mat(name): return bpy.data.materials.get(name) or bpy.data.materials.new(name)

def objects(path):
    had = set(bpy.data.objects); bpy.ops.import_scene.fbx(filepath=path)
    new = [o for o in bpy.data.objects if o not in had and o.type == 'MESH']
    for o in new: o.data.transform(o.matrix_world); o.matrix_world = Matrix()
    return sorted(new, key=lambda o: o.name)

def coords(m):
    a = np.empty(len(m.vertices) * 3, np.float32); m.vertices.foreach_get('co', a); return a.reshape(-1, 3)

def islands(m):
    e = np.empty(len(m.edges) * 2, np.int64); m.edges.foreach_get('vertices', e); e = e.reshape(-1, 2); label = np.arange(len(m.vertices))
    while True:
        low = np.minimum(label[e[:, 0]], label[e[:, 1]]); new = label.copy()
        np.minimum.at(new, e[:, 0], low); np.minimum.at(new, e[:, 1], low); new = new[new]
        if (new == label).all(): return np.unique(label, return_inverse=True)[1]
        label = new

def drop(o, gone):
    """Delete the marked vertices."""
    import bmesh
    b = bmesh.new(); b.from_mesh(o.data); b.verts.ensure_lookup_table()
    bmesh.ops.delete(b, geom=[b.verts[i] for i in np.flatnonzero(gone)], context='VERTS'); b.to_mesh(o.data); b.free()

def slot_of_vertex(m):
    s = np.zeros(len(m.vertices), int)
    for p in m.polygons:
        for v in p.vertices: s[v] = p.material_index
    return s

def make(name, verts, faces, uvs, mats, slots, smooth=False):
    m = bpy.data.meshes.new(name); m.from_pydata(verts, [], faces)
    m.uv_layers.new(name='UVMap').data.foreach_set('uv', np.array([c for f in uvs for c in f], np.float32).ravel())
    for x in mats: m.materials.append(mat(x))
    m.polygons.foreach_set('material_index', slots); m.polygons.foreach_set('use_smooth', [smooth] * len(faces)); m.update()
    o = bpy.data.objects.new(name, m); scene.collection.objects.link(o); return o

def join(name, obs):
    bpy.ops.object.select_all(action='DESELECT')
    for o in obs: o.select_set(True)
    bpy.context.view_layer.objects.active = obs[0]
    if len(obs) > 1: bpy.ops.object.join()
    obs[0].name = obs[0].data.name = name; return obs[0]

def copy(o, name): c = bpy.data.objects.new(name, o.data.copy()); c.data.name = name; scene.collection.objects.link(c); return c

def decimated(o, name, faces):
    c = copy(o, name); d = c.modifiers.new('d', 'DECIMATE'); d.ratio = min(1, faces / len(c.data.polygons))
    bpy.ops.object.select_all(action='DESELECT'); c.select_set(True); bpy.context.view_layer.objects.active = c; bpy.ops.object.modifier_apply(modifier='d'); return c

def export(name, obs):
    bpy.ops.object.select_all(action='DESELECT')
    for o in obs: o.select_set(True)
    print('PLACES', name, [(o.name, sum(len(p.vertices) - 2 for p in o.data.polygons)) for o in obs], [round(x, 2) for x in obs[0].dimensions])
    bpy.ops.export_scene.fbx(filepath=f'{out}/{name}.fbx', use_selection=True, object_types={'MESH'}, bake_space_transform=True, apply_scale_options='FBX_SCALE_UNITS', mesh_smooth_type='OFF', add_leaf_bones=False)
    for o in obs: bpy.data.objects.remove(o)

# ---------------------------------------------------------------- trees

def wood(o):
    """Group the fir's materials into bark and twig."""
    for i, m in enumerate(o.data.materials): o.data.materials[i] = mat('twig' if 'twig' in m.name else 'bark')

firs = {k: objects(f'{art}/Trees/fir_{k}.fbx') for k in 'abc'}
H = 14.1
lods = []
for level, o in enumerate(firs['b'][:3]):
    o = copy(o, f'bent_tree_LOD{level}'); wood(o); m = o.data; co = coords(m); isle = islands(m); slots = slot_of_vertex(m); n = isle.max() + 1
    twig = np.array([m.materials[s].name == 'twig' for s in slots])
    mid = np.stack([np.bincount(isle, co[:, k]) for k in range(3)], 1) / np.bincount(isle)[:, None]; mid = mid[isle]
    rng = np.random.default_rng(4); luck = rng.random(n)[isle]
    # The wind comes from -x: needles on that side are gone, what is left trails downwind.
    gone = twig & ((mid[:, 0] < -.25) & (luck < .93) | (mid[:, 2] < 3.2) & (luck < .5))
    co = np.where(twig[:, None], mid + (co - mid) * (1.5, 1.6, 1.9)[level], co)  # fuller, to read as one dark flag from a distance
    t = np.clip(co[:, 2] / H, 0, 1); r = np.hypot(co[:, 0], co[:, 1]); core = np.clip(1 - r / .45, 0, 1)
    x = np.where(co[:, 0] < 0, co[:, 0] * .42, co[:, 0] * 1.3); y = co[:, 1] * .85
    x = x + np.clip(r - .3, 0, None) ** 1.25 * .38
    x, y = x * (1 + core * 1.7 * (1 - t)), y * (1 + core * 1.7 * (1 - t))
    lean = 5.6 * t ** 1.55; slope = 5.6 * 1.55 * t ** .55 / H
    z = co[:, 2] * (1 - .17 * t) - x * slope * .55
    co = np.stack([x + lean, y + .35 * np.sin(t * 7), z], 1).astype(np.float32)
    m.vertices.foreach_set('co', co.ravel()); drop(o, gone); lods.append(o)
export('bent_tree', lods)

for k, (kind, top) in enumerate((('a', 12.5), ('b', 14), ('c', 9))):
    o = copy(firs[kind][0], f'dead_fir_{k}_LOD0'); m = o.data; trunk = np.array(['trunk' in m.materials[s].name for s in slot_of_vertex(m)]); wood(o); co = coords(m); isle = islands(m); n = isle.max() + 1
    twig = np.array([m.materials[s].name == 'twig' for s in slot_of_vertex(m)]); rng = np.random.default_rng(20 + k); luck = rng.random(n)[isle]
    r = np.hypot(co[:, 0], co[:, 1]); far = np.bincount(isle, r)[isle] / np.bincount(isle)[isle]; high = np.bincount(isle, co[:, 2])[isle] / np.bincount(isle)[isle]
    gone = twig | ~trunk & (far > .25) & (luck < .4 + .3 * (high < 4)) | (co[:, 2] > top + .5 * np.sin(co[:, 0] * 31) + .3 * np.sin(co[:, 1] * 47))
    cut = (.9 + 1.4 * rng.random(n))[isle]  # branches snapped at different lengths
    gone |= ~trunk & (r > cut)
    co[:, 2] -= np.clip(r - .2, 0, None) ** 1.6 * .16
    co[:, 0] += .25 * np.sin(co[:, 2] * .35 + k * 2)
    m.vertices.foreach_set('co', co.ravel()); drop(o, gone)
    for i in range(len(m.materials)): m.materials[i] = mat('deadwood')
    export(f'dead_fir_{k}', [o, decimated(o, f'dead_fir_{k}_LOD1', 6000), decimated(o, f'dead_fir_{k}_LOD2', 1500)])
picture(f'{art}/Trees/bark_d.jpg', 'deadwood_d.jpg', pale)

with bpy.data.libraries.load(f'{src}/dead_tree_trunk_02/dead_tree_trunk_02.blend') as (a, b): b.objects = list(a.objects)
snag = next(o for o in b.objects if o.type == 'MESH'); snag.parent = None; snag.modifiers.clear(); snag = copy(snag, 'snag_src')
b = np.array([v[:] for v in snag.bound_box]); snag.data.transform(Matrix.Translation(-(b.min(0) + b.max(0)) / 2 * np.array([1, 1, 1])))
snag.data.materials.clear(); snag.data.materials.append(mat('snag'))
export('snag', [decimated(snag, 'snag_LOD0', 12000), decimated(snag, 'snag_LOD1', 3000), decimated(snag, 'snag_LOD2', 600)])
picture(f'{src}/dead_tree_trunk_02/textures/dead_tree_trunk_02_diff_2k.jpg', 'snag_d.jpg'); picture(f'{src}/dead_tree_trunk_02/textures/dead_tree_trunk_02_nor_gl_2k.jpg', 'snag_n.jpg')

# ---------------------------------------------------------------- stones

rocks = [next(o for o in objects(f'{art}/Cover/rock_{i}.fbx') if o.name.endswith('LOD1')) for i in range(6, 13)]
def stone(rng, at, size, turn, tilt=(0, 0)):
    """One stone laid on its flat side: size = length, width, height."""
    o = copy(rocks[rng.integers(len(rocks))], 'stone'); b = np.array([v[:] for v in o.bound_box]); d = b.max(0) - b.min(0)
    # Longest side first, whatever way the scan lies.
    turn0 = Matrix.Rotation(math.pi / 2, 4, 'Z') if d[1] > d[0] else Matrix(); d = np.array([max(d[0], d[1]), min(d[0], d[1]), d[2]])
    o.data.transform(Matrix.Translation(at) @ Matrix.Rotation(turn, 4, 'Z') @ Matrix.Rotation(tilt[0], 4, 'X') @ Matrix.Rotation(tilt[1], 4, 'Y')
        @ Matrix.Diagonal((*(np.array(size) / d), 1)) @ turn0 @ Matrix.Translation(-Vector((b.min(0) + b.max(0)) / 2)))
    o.data.materials.clear(); o.data.materials.append(mat('stone')); return o

def pile(name, stones, faces):
    full = join(name + '_src', stones); export(name, [decimated(full, f'{name}_LOD{i}', f) for i, f in enumerate(faces)]); bpy.data.objects.remove(full)

rng = np.random.default_rng(7); stones = []; z = 0
while z < 3.05:
    h = rng.uniform(.12, .2) * (1 - z * .07); r = 1.3 * (1 - z / 3.6) ** .9 + .06; a = rng.uniform(0, 6)
    end = a + 2 * math.pi
    while a < end:
        l = rng.uniform(.3, .55) * (1 - z * .1); w = rng.uniform(.3, .42) * (1 - z * .09); rr = max(0, r - w / 2)
        stones.append(stone(rng, (math.cos(a) * rr, math.sin(a) * rr, z + h / 2), (l, w, h * 1.25), a + math.pi / 2 + rng.normal(0, .15), (rng.normal(.1, .06), rng.normal(0, .05))))
        a += l * .93 / max(rr, .12)
    if r > .4: stones.append(stone(rng, (0, 0, z + h / 2), (r * 1.2, r * 1.1, h * 1.3), rng.uniform(0, 6)))
    z += h * .93
stones.append(stone(rng, (.02, 0, z + .21), (.24, .2, .55), 1, (.1, .05)))
for i in range(14):
    a = rng.uniform(0, 6.3); d = rng.uniform(1.5, 2.4); s = rng.uniform(.12, .34); stones.append(stone(rng, (math.cos(a) * d, math.sin(a) * d, s * .12), (s, s * .8, s * .5), a))
pile('cairn', stones, (90000, 20000, 2200))

# A knee-high ring someone stacked against the wind, open on the sheltered side (+x).
rng = np.random.default_rng(12); stones = []
for layer in range(6):
    a = .75 + layer * .1
    while a < 2 * math.pi - .75 - layer * .1:
        l, w, h = rng.uniform(.35, .65), rng.uniform(.28, .4), rng.uniform(.16, .22)
        r = 1.9 + rng.normal(0, .04); stones.append(stone(rng, (math.cos(a) * r, math.sin(a) * r, layer * .15 + .04), (l, w, h * 1.2), a + math.pi / 2 + rng.normal(0, .2), (rng.normal(0, .08), rng.normal(0, .08)))); a += l * .82 / r
pile('windbreak', stones, (40000, 10000, 1200))

rng = np.random.default_rng(5); stones = []
for i in range(10):
    a = i * .628 + rng.normal(0, .06); s = rng.uniform(.2, .29); stones.append(stone(rng, (math.cos(a) * .46, math.sin(a) * .46, .05), (s, s * .8, s * .75), a + 1.57, (rng.normal(0, .1), 0)))
ring = join('ring', stones)
def stick(p, q, r, name='char', sides=7):
    p, q = Vector(p), Vector(q); d = (q - p).normalized(); u = d.orthogonal().normalized(); w = d.cross(u); vs, fs, uv = [], [], []; n = 6
    for i in range(n + 1):
        c = p.lerp(q, i / n) + u * rng.normal(0, r * .25); rr = r * rng.uniform(.8, 1.05) * (1 - .25 * i / n)
        for s in range(sides + 1): a = s * 2 * math.pi / sides; vs.append(c + (u * math.cos(a) + w * math.sin(a)) * rr)
    for i in range(n):
        for s in range(sides):
            a = i * (sides + 1) + s; fs.append((a, a + 1, a + sides + 2, a + sides + 1)); L = (q - p).length
            uv.append([(s / sides * .25, i / n * L), ((s + 1) / sides * .25, i / n * L), ((s + 1) / sides * .25, (i + 1) / n * L), (s / sides * .25, (i + 1) / n * L)])
    for e in (0, n): b = e * (sides + 1); fs.append(tuple(range(b, b + sides))[::-1 if e == 0 else 1]); uv.append([(.5, .5)] * sides)
    return make('stick', vs, fs, uv, [name], [0] * len(fs), True)
parts = [ring] + [stick((math.cos(a) * .3, math.sin(a) * .3, .04), (math.cos(a + 2.7) * .16, math.sin(a + 2.7) * .16, .07), .025) for a in (0, 1.3, 2.2, 3.9, 5.1)]
vs, fs, uv = [(0, 0, .035)], [], []
for i in range(20): a = i * math.pi / 10; vs.append((math.cos(a) * .42, math.sin(a) * .42, rng.uniform(-.02, .01)))
for i in range(20): fs.append((0, i + 1, (i + 1) % 20 + 1)); uv.append([(v[0], v[1]) for v in (vs[0], vs[i + 1], vs[(i + 1) % 20 + 1])])
parts.append(make('ash', vs, fs, uv, ['ash'], [0] * 20, True)); full = join('firering_src', parts)
export('firering', [decimated(full, 'firering_LOD0', 14000), decimated(full, 'firering_LOD1', 3000), decimated(full, 'firering_LOD2', 500)])

# ---------------------------------------------------------------- hut

rng = np.random.default_rng(31)
GREY = [(i / 5 + .006, (i + 1) / 5 - .006) for i in range(5)]; WARM = [(.165, .308), (.318, .452), (.462, .59), (.602, .735), (.745, .873)]
class Build:
    def __init__(s): s.v, s.f, s.uv, s.m = [], [], [], []
    def board(s, a, b, across, thick, kind, rough=.004):
        """A board from a to b; `across` is its full width vector, `thick` its full thickness vector. Grain runs along it."""
        a, b, w, t = (np.array(x, float) for x in (a, b, across, thick)); n = len(s.v)
        for end in (a, b):
            for i, j in ((-.5, -.5), (.5, -.5), (.5, .5), (-.5, .5)): s.v.append(end + w * i + t * j + rng.normal(0, rough, 3))
        u0, u1 = (GREY if kind == 0 else WARM)[rng.integers(5)]; L = np.linalg.norm(b - a) / 2.2; v0 = rng.uniform(0, 1)
        # The plank pictures are 2.2 m tall; thin edges reuse a sliver of the same board.
        e = u0 + (u1 - u0) * .12
        quads = [((0, 1, 5, 4), u0, u1), ((2, 3, 7, 6), u0, u1), ((1, 2, 6, 5), u0, e), ((3, 0, 4, 7), u0, e)]
        right = np.dot(np.cross(b - a, w), t) > 0
        for q, p0, p1 in quads:
            c = [(p0, v0), (p1, v0), (p1, v0 + L), (p0, v0 + L)]
            s.add(q if right else q[::-1], c if right else c[::-1], kind, n)
        for q in ((3, 2, 1, 0), (4, 5, 6, 7)):
            s.add(q if right else q[::-1], [(u0, v0), (u1, v0), (u1, v0 + .02), (u0, v0 + .02)], kind, n)
    def add(s, q, c, kind, n): s.f.append(tuple(n + i for i in q)); s.uv.append(c); s.m.append(kind)
    def beam(s, a, b, size, kind=0):
        d = np.array(b, float) - a; d /= np.linalg.norm(d); w = np.cross(d, (0, 0, 1) if abs(d[2]) < .9 else (0, 1, 0)); w /= np.linalg.norm(w); t = np.cross(d, w)
        s.board(a, b, w * size, t * size, kind, .006)
    def done(s, name, mats): return make(name, [tuple(v) for v in s.v], s.f, s.uv, mats, s.m)

W, D, EAVE, RIDGE, FLOOR = 1.75, 1.5, 2.0, 3.0, .2  # half width, half depth, heights
roof_at = lambda x: RIDGE - (RIDGE - EAVE) * abs(x) / W
door, window = (-.02, .9, FLOOR, 2.02), (-1.22, -.58, 1.12, 1.66)
hut = Build()
def wall(p0, p1, out_, openings=(), gable=False):
    p0, p1, out_ = np.array(p0, float), np.array(p1, float), np.array(out_, float); length = np.linalg.norm(p1 - p0); along = (p1 - p0) / length; s = 0
    while s < length - .02:
        w = min(rng.uniform(.15, .22), length - s); mid = p0 + along * (s + w / 2); x = mid[0]
        top = (roof_at(x) if gable else EAVE) - .03; spans = [(.06 + rng.uniform(0, .05), top)]
        for x0, x1, z0, z1 in openings:
            if x0 - .03 < x < x1 + .03: spans = [p for a, b in spans for p in ((a, z0), (z1, b)) if p[1] - p[0] > .06]
        for a, b in spans: hut.board((*mid[:2], a), (*(mid[:2] + out_[:2] * rng.normal(0, .004)), b), along * (w - rng.uniform(.001, .008)), out_ * .024, 0)
        s += w
wall((-W, -D, 0), (W, -D, 0), (0, -1, 0), (door, window), True); wall((W, D, 0), (-W, D, 0), (0, 1, 0), (), True)
wall((-W, D, 0), (-W, -D, 0), (-1, 0, 0)); wall((W, -D, 0), (W, D, 0), (1, 0, 0))
for x in (-W + .07, W - .07):
    for y in (-D + .07, 0, D - .07): hut.beam((x, y, -.35), (x, y, EAVE - .02), .12)
    hut.beam((x, -D - .62, EAVE), (x, D + .2, EAVE), .11); hut.beam((x, -D + .07, 1.05), (x, D - .07, 1.05), .07)
for y in (-D + .07, D - .07):
    hut.beam((-W, y, EAVE), (W, y, EAVE), .1)
hut.beam((0, -D - .72, RIDGE - .1), (0, D + .25, RIDGE - .1), .13)
for y in (-D - .6, -D + .1, 0, D - .1):
    for s in (-1, 1): hut.beam((0, y, RIDGE - .04), (s * (W + .3), y, roof_at(W + .3) - .07), .08)
for s in (-1, 1):  # roof: boards down the slope, every second one lying on its neighbours
    d = np.array([s * W, 0, EAVE - RIDGE]); d /= np.linalg.norm(d); up = np.array([s * -d[2], 0, s * d[0]]); y, i = -D - .72, 0
    while y < D + .3:
        w = rng.uniform(.17, .22); lift = .02 + .026 * (i % 2); length = np.hypot(W, RIDGE - EAVE) * (W + .38) / W + rng.uniform(-.05, .05)
        a = np.array([0, y + w / 2, RIDGE]) + up * lift; hut.board(a, a + d * length + up * rng.normal(0, .006), (0, w * (1.12 if i % 2 else 1.02), 0), up * .022, 0); y += w * .97; i += 1
    hut.board((s * .07, -D - .75, RIDGE + .035), (s * .07, D + .32, RIDGE + .035), d * .17, up * .02, 0)
y = -D + .02
while y < D - .05:  # floor
    w = rng.uniform(.17, .21); hut.board((-W + .02, y + w / 2, FLOOR - .015), (W - .02, y + w / 2, FLOOR - .015), (0, w - .008, 0), (0, 0, .03), 1, .002); y += w
for x in (-1, 0, 1): hut.beam((x * 1.3, -D, FLOOR - .1), (x * 1.3, D, FLOOR - .1), .12)
# Frames, the door hanging open, a step
x0, x1, z0, z1 = door
hut.beam((x0 - .03, -D - .02, z0 - .1), (x0 - .03, -D - .02, z1 + .03), .07); hut.beam((x1 + .03, -D - .02, z0 - .1), (x1 + .03, -D - .02, z1 + .03), .07); hut.beam((x0 - .1, -D - .02, z1 + .04), (x1 + .1, -D - .02, z1 + .04), .08)
swing = math.radians(112); along = np.array([-math.cos(swing), -math.sin(swing), -.012]); face = np.array([along[1], -along[0], 0]); hinge = np.array([x1, -D - .06, 0])
for i in range(5): c = hinge + along * (.09 + i * .178); hut.board(c + (0, 0, z0 + .03), c + (0, 0, z1 - .03 - rng.uniform(0, .02)), along * .172, face * .024, 0)
for z in (.5, 1.65): hut.board(hinge + along * .02 + face * .024 + (0, 0, z), hinge + along * .88 + face * .024 + (0, 0, z), (0, 0, .11), face * .022, 0)
hut.board((x0 - .05, -D - .28, .07), (x1 + .05, -D - .28, .07), (0, .3, 0), (0, 0, .06), 0)
x0, x1, z0, z1 = window
for a, b in (((x0, z0), (x1, z0)), ((x0, z1), (x1, z1)), ((x0, z0), (x0, z1)), ((x1, z0), (x1, z1)), (((x0 + x1) / 2, z0), ((x0 + x1) / 2, z1)), ((x0, (z0 + z1) / 2), (x1, (z0 + z1) / 2))):
    hut.beam((a[0], -D - .01, a[1]), (b[0], -D - .01, b[1]), .055 if a[0] != (x0 + x1) / 2 and a[1] != (z0 + z1) / 2 else .03)
# Bunk, table, shelf, bench
def slab(x0, x1, y0, y1, z, n, kind=1, thick=.028):
    w = (y1 - y0) / n
    for i in range(n): hut.board((x0 + rng.uniform(-.015, .015), y0 + w * (i + .5), z), (x1 + rng.uniform(-.015, .015), y0 + w * (i + .5), z), (0, w - .008, 0), (0, 0, thick), kind, .002)
def legs(x0, x1, y0, y1, z, size):
    for x in (x0, x1):
        for y in (y0, y1): hut.beam((x, y, FLOOR), (x, y, z), size, 1)
        hut.beam((x, y0, z - .05), (x, y1, z - .05), size * .8, 1)
slab(-1.68, .42, .72, 1.42, .58, 4); legs(-1.6, .34, .78, 1.36, .56, .07); hut.board((-1.68, .7, .6), (.42, .7, .6), (0, 0, .16), (0, .028, 0), 1)
slab(-1.6, -.5, -1.4, -.82, .93, 3); legs(-1.52, -.58, -1.34, -.88, .915, .055)
slab(-1.0, .1, 1.3, 1.46, 1.62, 1); hut.board((-.95, 1.38, 1.5), (-.95, 1.38, 1.6), (.03, 0, 0), (0, .14, 0), 1); hut.board((.05, 1.38, 1.5), (.05, 1.38, 1.6), (.03, 0, 0), (0, .14, 0), 1)
slab(-1.45, -.3, -D - .48, -D - .16, .44, 2, 0, .045)
for x in (-1.25, -.5): hut.beam((x, -D - .32, -.1), (x, -D - .32, .42), .2)
shell = hut.done('hut', ['planks_grey', 'planks_warm'])

def tube(points, r, name, sides=8, per=1.0, closed=False):
    pts = [Vector(p) for p in points]; n = len(pts); vs, fs, uv = [], [], []; length = 0; side = None
    for i, p in enumerate(pts):
        d = (pts[min(i + 1, n - 1)] - pts[max(i - 1, 0)]).normalized(); side = (side - d * side.dot(d)).normalized() if side else d.orthogonal().normalized(); w = d.cross(side)
        if i: length += (p - pts[i - 1]).length
        for s in range(sides + 1): a = s * 2 * math.pi / sides; vs.append(p + (side * math.cos(a) + w * math.sin(a)) * r); uv.append((s / sides, length / per))
    for i in range(n - 1):
        for s in range(sides): a = i * (sides + 1) + s; fs.append((a, a + 1, a + sides + 2, a + sides + 1))
    return make('tube', vs, fs, [[uv[i] for i in f] for f in fs], [name], [0] * len(fs), True)

def cushion(at, size, name):  # a folded blanket: rounded slabs, each a little askew
    made = []
    for k in range(3):
        bpy.ops.mesh.primitive_cube_add(size=1); o = bpy.context.object; o.data.transform(Matrix.Diagonal((size[0], size[1], size[2] / 3 * 1.05, 1)))
        b = o.modifiers.new('b', 'BEVEL'); b.width = size[2] / 3 * .48; b.segments = 4
        s = o.modifiers.new('s', 'SUBSURF'); s.subdivision_type = 'SIMPLE'; s.levels = 2; bpy.ops.object.modifier_apply(modifier='b'); bpy.ops.object.modifier_apply(modifier='s')
        co = coords(o.data); co[:, 2] += .008 * np.sin(co[:, 0] * 17 + k) * np.sin(co[:, 1] * 13 + k * 2); o.data.vertices.foreach_set('co', co.ravel())
        o.data.transform(Matrix.Translation((at[0] + rng.normal(0, .012), at[1] + rng.normal(0, .012), at[2] + size[2] / 3 * (k + .5))) @ Matrix.Rotation(rng.normal(0, .03), 4, 'Z'))
        for p in o.data.polygons: p.use_smooth = True
        bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT'); bpy.ops.uv.cube_project(cube_size=.35); bpy.ops.object.mode_set(mode='OBJECT')
        o.data.uv_layers[0].name = 'UVMap'; o.data.materials.append(mat(name)); made.append(o)
    return join('blanket', made)

def prop(asset, at, turn=0, scale=1, pick=lambda n: True):
    with bpy.data.libraries.load(f'{src}/{asset}/{asset}.blend') as (a, b): b.objects = list(a.objects)
    obs = [o for o in b.objects if o and o.type == 'MESH' and pick(o.name)]; made = []
    bpy.context.view_layer.update()
    for o in obs:
        c = copy(o, 'prop'); c.data.transform(o.matrix_basis if o.parent is None else o.parent.matrix_basis @ o.matrix_parent_inverse @ o.matrix_basis)
        if not c.data.uv_layers: print('NO UV', asset, o.name)
        elif c.data.uv_layers[0].name != 'UVMap': c.data.uv_layers[0].name = 'UVMap'
        made.append(c)
    o = join(asset, made)
    co = coords(o.data); lo, hi = co.min(0), co.max(0)
    o.data.transform(Matrix.Translation(at) @ Matrix.Rotation(turn, 4, 'Z') @ Matrix.Scale(scale, 4) @ Matrix.Translation((-(lo[0] + hi[0]) / 2, -(lo[1] + hi[1]) / 2, -lo[2])))
    for i, m in enumerate(o.data.materials): o.data.materials[i] = mat('lantern' if asset == 'Lantern_01' else asset)
    return o

things = [cushion((-1.35, 1.06, .6), (.5, .56, .2), 'blanket'),
    prop('barrel_stove', (1.12, .82, FLOOR), 2.6, pick=lambda n: 'LOD' not in n), prop('wooden_stool_01', (-.85, -.45, FLOOR), .4), prop('wooden_bucket_01', (.62, 1.2, FLOOR), .7, .8),
    prop('can_rusted', (-.75, 1.38, 1.635), .3), prop('can_rusted', (-.6, 1.37, 1.635), 2), prop('can_rusted', (-.66, -1.1, .945), 4),
    tube([(1.12, .82, 1.05), (1.12, .82, 1.6), (1.12, .83, 2.4), (1.12, .83, 3.05)], .055, 'iron', 12), tube([(1.12, .83, 3.0), (1.12, .83, 3.09)], .085, 'iron', 12)]
loops = []
for i in range(9 * 28):
    a = i * 2 * math.pi / 28; k = i / 252; loops.append((1.66 - .035 * math.sin(i * .12) - .05 * k, -.55 + math.sin(a) * (.15 + .012 * math.sin(i * .21)), 1.32 + math.cos(a) * (.27 + .015 * math.sin(i * .17)) - .02 * k))
things.append(tube(loops, .0075, 'rope', 6, .05)); things.append(tube([(1.74, -.55, 1.6), (1.6, -.55, 1.61)], .014, 'planks_warm', 8))
# Firewood under the eave on the +x side, split pieces: bark on the round side, clean wood on the two flat ones.
wv = Build(); pieces = []
for row in range(5):
    for i in range(9 - row // 2):
        r = rng.uniform(.065, .085); y = -1.15 + i * .15 + (row % 2) * .07; z = .04 + row * .115; L = rng.uniform(.34, .4); turn = rng.uniform(0, 6.28); x0 = W + .06 + rng.uniform(0, .04); vs, fs, uv, sl = [], [], [], []; n = 6; ring_ = [(0, 0)] + [(math.cos(-.9 + 1.8 * k / n) * r * 1.5, math.sin(-.9 + 1.8 * k / n) * r * 1.5) for k in range(n + 1)]
        for x in (x0, x0 + L):
            for a, b in ring_: a -= r * .8; vs.append((x, y + a * math.cos(turn) - b * math.sin(turn), z + a * math.sin(turn) + b * math.cos(turn)))
        c = len(ring_); s0, s1 = WARM[rng.integers(5)]
        for k in range(c):
            j = (k + 1) % c; fs.append((k, j, j + c, k + c)); bark = 0 < k < c - 1; sl.append(0 if bark else 1)
            uv.append([(k / 14, 0), ((k + 1) / 14, 0), ((k + 1) / 14, L), (k / 14, L)] if bark else [(s0, 0), (s1, 0), (s1, L / 2), (s0, L / 2)])
        for end in (tuple(range(c))[::-1], tuple(range(c, 2 * c))): fs.append(end); sl.append(1); uv.append([(s0 + (s1 - s0) * (.5 + ring_[q % c][0] * 3), .3 + ring_[q % c][1] * .5) for q in end])
        pieces.append(make('log', vs, fs, uv, ['bark', 'planks_warm'], sl))
things.append(join('firewood', pieces)); inside = decimated(join('things_src', things), 'hut_things', 34000)

block = Build()
def box(x0, x1, y0, y1, z0, z1): block.board((x0, (y0 + y1) / 2, (z0 + z1) / 2), (x1, (y0 + y1) / 2, (z0 + z1) / 2), (0, y1 - y0, 0), (0, 0, z1 - z0), 0, 0)
x0, x1, _, z1 = door; t = .05
box(-W, W, -D, D, -.4, FLOOR); box(-W, x0, -D - t, -D + t, 0, 2.9); box(x1, W, -D - t, -D + t, 0, 2.9); box(x0, x1, -D - t, -D + t, z1, 2.9); box(-W, W, D - t, D + t, 0, 2.9)
box(-W - t, -W + t, -D, D, 0, 2.1); box(W - t, W + t, -D, D, 0, 2.1); box(-1.7, .42, .7, 1.45, FLOOR, .6); box(-1.6, -.5, -1.4, -.82, .88, .95); box(.82, 1.42, .52, 1.12, FLOOR, 1.1)
box(W + .05, W + .48, -1.25, .2, -.1, .55); box(x0 - .05, x1 + .05, -D - .43, -D, -.2, .1); box(-1.45, -.3, -D - .48, -D - .16, 0, .46)
block.board((hinge + along * .02 + (0, 0, 1.1)), (hinge + along * .9 + (0, 0, 1.1)), (0, 0, 1.8), face * .05, 0, 0)
for s in (-1, 1): d = np.array([s * (W + .38), 0, (EAVE - RIDGE) * (W + .38) / W]); block.board((0, -.2, RIDGE), d + np.array([0, -.2, RIDGE]), (0, 2 * D + 1, 0), np.array([s * -d[2], 0, s * d[0]]) / np.linalg.norm(d) * .06, 0, 0)
export('hut', [shell, inside, block.done('hut_COL', ['planks_grey'])])

# The lantern hangs from its handle: origin at the top.
o = prop('Lantern_01', (0, 0, 0)); top = coords(o.data)[:, 2].max(); o.data.transform(Matrix.Translation((0, 0, -top))); export('lantern', [decimated(o, 'lantern', 9000)])
export('can', [prop('can_rusted', (0, 0, 0))])

# One sheet of paper, 14.8 x 21 cm, that has been folded and carried.
nx, ny = 14, 20; vs = [((i / nx - .5) * .148, (j / ny - .5) * .21, .0035 * math.sin(i / nx * 3.1 + .4) + .006 * abs(j / ny - .5) ** 1.5 * 2 + .0012 * math.sin(i * .9 + j * .6)) for j in range(ny + 1) for i in range(nx + 1)]
fs = [(a, a + 1, a + nx + 2, a + nx + 1) for j in range(ny) for i in range(nx) for a in [j * (nx + 1) + i]]
export('page', [make('page', vs, fs, [[(v % (nx + 1) / nx, v // (nx + 1) / ny) for v in f] for f in fs], ['page'], [0] * len(fs), True)])

# ---------------------------------------------------------------- pictures of the materials
for a, b in (('wood_planks_grey', 'planks_grey'), ('old_planks_02', 'planks_warm')):
    picture(f'{src}/{a}/textures/{a}_diff_2k.jpg', b + '_d.jpg', (lambda a: (a.__setitem__((slice(None), slice(0, 3)), a[:, :3] * 1.35), a)[1]) if b == 'planks_grey' else None); picture(f'{src}/{a}/textures/{a}_nor_gl_2k.jpg', b + '_n.jpg')
for a in ('wooden_stool_01', 'barrel_stove', 'wooden_bucket_01', 'can_rusted'):
    picture(f'{src}/{a}/textures/{a}_diff_1k.jpg', a + '_d.jpg'); picture(f'{src}/{a}/textures/{a}_nor_gl_1k.jpg', a + '_n.jpg')
L = f'{src}/Lantern_01/textures/Lantern_01_brass_'; i, c = pixels(L + 'diff_1k.png'); c = c.copy(); c[:, 3] = pixels(L + 'opacity_1k.png')[1][:, 0]; save('lantern_d.png', i.size, c); picture(L + 'nor_gl_1k.png', 'lantern_n.jpg')
y, x = np.mgrid[0:64, 0:64] / 64; s = .5 + .5 * np.sin((x * 2 + y) * 2 * math.pi * 2); g = (.35 + .3 * s)[..., None] * np.array([1, .86, .62]); save('rope_d.png', (64, 64), np.concatenate([g, np.ones((64, 64, 1))], 2).reshape(-1, 4))
d = np.hypot(x - .492, y - .492) * 2; g = (np.clip(1 - d, 0, 1) ** 3 * .6 + np.exp(-d * d * 60) * .9)[..., None]; save('glow_d.png', (64, 64), np.concatenate([np.ones((64, 64, 3)), g], 2).reshape(-1, 4))
print('PLACES DONE')
