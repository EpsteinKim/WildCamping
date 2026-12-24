"""Blender: what is found in the forest and what it is cooked, carried and split with, with LODs. Adds to Assets/Art/Camp.
blender --factory-startup -b -P Tools/make_camplife.py -- <Poly Haven folder> <Objaverse folder> Assets/Art/Camp [--look picture.jpg]"""
import bpy, bmesh, sys, os, math
import numpy as np
from mathutils import Matrix, Vector, noise

args = sys.argv[sys.argv.index('--') + 1:]
src, scans, out = (os.path.abspath(p) for p in args[:3])
scene = bpy.context.scene
for o in list(bpy.data.objects): bpy.data.objects.remove(o)
rng = np.random.default_rng(6)
shown = []

# --- pictures
def pixels(image):
    a = np.empty(len(image.pixels), np.float32); image.pixels.foreach_get(a)
    return image.size[:], a.reshape(-1, 4)

def save(name, size, data, small=0):
    jpg = name.endswith('jpg')
    j = bpy.data.images.new('out', *size, alpha=True); j.pixels.foreach_set(np.clip(data, 0, 1).astype(np.float32).ravel())
    if small and size[0] > small: j.scale(small, small)
    j.file_format = 'JPEG' if jpg else 'PNG'; j.filepath_raw = f'{out}/{name}'; j.save(quality=92) if jpg else j.save()

def flat(shape, colour): return np.dstack([np.full(shape, c, np.float32) for c in colour] + [np.ones(shape, np.float32)])

# --- meshes
def material(name): return bpy.data.materials.get(name) or bpy.data.materials.new(name)

def dress(o, name):
    o.data.materials.clear(); o.data.materials.append(material(name)); o.data.polygons.foreach_set('material_index', [0] * len(o.data.polygons)); return o

def join(name, parts):
    bpy.ops.object.select_all(action='DESELECT')
    for o in parts: o.select_set(True)
    bpy.context.view_layer.objects.active = parts[0]
    if len(parts) > 1: bpy.ops.object.join()
    parts[0].name = parts[0].data.name = name
    return parts[0]

def copy(o, m=Matrix()):
    c = o.copy(); c.data = o.data.copy(); c.data.transform(m); scene.collection.objects.link(c); return c

def tris(o): return sum(len(p.vertices) - 2 for p in o.data.polygons)
def box(o): b = np.array([v.co[:] for v in o.data.vertices]); return b.min(0), b.max(0)

def decimated(obj, name, faces):
    o = copy(obj); o.name = o.data.name = name
    m = o.modifiers.new('d', 'DECIMATE'); m.ratio = min(1, faces / tris(o))
    bpy.context.view_layer.objects.active = o; bpy.ops.object.select_all(action='DESELECT'); o.select_set(True)
    bpy.ops.object.modifier_apply(modifier='d')
    return o

def export(name, obj, counts):
    if name in ('crane', 'hanger', 'round', 'half'): bpy.data.objects.remove(obj); return  # made better by Tools/make_firewood.py
    lo, hi = box(obj)
    lods = [decimated(obj, f'{name}_LOD{i}', n) for i, n in enumerate(counts)]; bpy.data.objects.remove(obj)
    bpy.ops.object.select_all(action='DESELECT')
    for o in lods: o.select_set(True)
    print('CAMP', name, [tris(o) for o in lods], lo.round(3), hi.round(3), [m.name for m in lods[0].data.materials])
    bpy.ops.export_scene.fbx(filepath=f'{out}/{name}.fbx', use_selection=True, object_types={'MESH'}, bake_space_transform=True, apply_scale_options='FBX_SCALE_UNITS', mesh_smooth_type='OFF', add_leaf_bones=False)
    for o in lods: o.hide_render = True
    lods[0].hide_render = False; shown.append(lods[0])

def mesh(name, verts, faces, uvs, mats, index, smooth=True):
    """uvs: one per face corner"""
    m = bpy.data.meshes.new(name); m.from_pydata([tuple(v) for v in verts], [], faces); m.uv_layers.new(name='UVMap')
    m.uv_layers[0].data.foreach_set('uv', np.array(uvs, np.float32).ravel())
    for n in mats: m.materials.append(material(n))
    m.polygons.foreach_set('material_index', index); m.polygons.foreach_set('use_smooth', [smooth] * len(m.polygons)); m.validate(); m.update()
    o = bpy.data.objects.new(name, m); scene.collection.objects.link(o); return o

def tube(path, radii, sides, mat, end='rings', tile=.3, rough=0):
    path = [Vector(p) for p in path]; V, F, U = [], [], []; far = 0
    up = Vector((0, 0, 1)) if abs((path[-1] - path[0]).normalized().z) < .9 else Vector((1, 0, 0))
    for i, p in enumerate(path):
        d = (path[min(i + 1, len(path) - 1)] - path[max(i - 1, 0)]).normalized(); s = d.cross(up).normalized(); t = s.cross(d)
        if i: far += (p - path[i - 1]).length
        for k in range(sides):
            a = k / sides * math.tau; q = s * math.cos(a) + t * math.sin(a)
            V.append(p + q * radii[i] * (1 + rough * noise.noise((p + q * .05) * 14)))
            if i < len(path) - 1:
                b = (k + 1) % sides; F.append((i * sides + k, i * sides + b, (i + 1) * sides + b, (i + 1) * sides + k)[::-1])
                L = (path[i + 1] - p).length; w = max(1, round(math.tau * radii[0] / tile)) if radii[0] > .03 else .25
                U += [(k / sides * w, far / tile), ((k + 1) / sides * w, far / tile), ((k + 1) / sides * w, (far + L) / tile), (k / sides * w, (far + L) / tile)][::-1]
    for e, ring in ((0, range(sides)), (len(path) - 1, range(sides - 1, -1, -1))):
        F.append(tuple(e * sides + k for k in ring)); U += [(.5 + .48 * math.cos(k / sides * math.tau), .5 + .48 * math.sin(k / sides * math.tau)) for k in ring]
    o = mesh('tube', V, F, U, [mat] if mat == end else [mat, end], [0] * (len(F) - 2) + [mat != end] * 2)
    for p in o.data.polygons[-2:]: p.use_smooth = False
    return o

def lathe(profile, sides, mat):
    """profile: (radius, height) from the middle of the outside bottom, over the rim, to the middle of the inside."""
    V, F, U = [], [], []
    for i, (r, z) in enumerate(profile):
        for k in range(sides): a = k / sides * math.tau; V.append((r * math.cos(a), r * math.sin(a), z))
        if i == len(profile) - 1: break
        for k in range(sides):
            b = (k + 1) % sides; F.append((i * sides + k, i * sides + b, (i + 1) * sides + b, (i + 1) * sides + k)); U += [(k / sides, i / 9), ((k + 1) / sides, i / 9), ((k + 1) / sides, (i + 1) / 9), (k / sides, (i + 1) / 9)]
    o = mesh('lathe', V, F, U, [mat], [0] * len(F)); b = bmesh.new(); b.from_mesh(o.data); bmesh.ops.remove_doubles(b, verts=b.verts, dist=1e-5); bmesh.ops.recalc_face_normals(b, faces=b.faces)
    for e in b.edges: e.smooth = e.calc_face_angle(0) < .9
    b.to_mesh(o.data); b.free(); return o

# --- mushrooms, from scans
def scan(uid, mat, high, tint=None, keep=lambda o: True):
    before = set(bpy.data.objects); bpy.ops.import_scene.gltf(filepath=f'{scans}/{uid}.glb'); bpy.context.view_layer.update()
    new = [o for o in bpy.data.objects if o not in before]; parts = [o for o in new if o.type == 'MESH' and keep(o)]
    pics = {}
    for m in {m for o in parts for m in o.data.materials if m}:
        b = next((n for n in m.node_tree.nodes if n.type == 'BSDF_PRINCIPLED'), None)
        if not b: pics.setdefault('d', next(n.image for n in m.node_tree.nodes if n.type == 'TEX_IMAGE')); continue  # stored as unlit
        def behind(socket):
            todo = [l.from_node for l in socket.links]
            while todo:
                n = todo.pop()
                if n.type == 'TEX_IMAGE': return n.image
                todo += [l.from_node for s in n.inputs for l in s.links]
        for key, socket in (('d', 'Base Color'), ('n', 'Normal')):
            if key not in pics and (i := behind(b.inputs[socket])): pics[key] = i
        print('SCAN', mat, m.name, {k: (i.name, tuple(i.size)) for k, i in pics.items()})
    for key, i in pics.items():
        size, c = pixels(i)
        if key == 'd' and tint is not None: c[:, :3] = tint(c[:, :3])
        cut = key == 'd' and c[:, 3].min() < .5
        save(f'{mat}_{key}.' + ('png' if cut else 'jpg'), size, c, 1024)
    for o in parts: o.data = o.data.copy(); o.data.transform(o.matrix_world); o.parent = None; o.matrix_world = Matrix(); o.data.uv_layers[0].name = 'UVMap'
    o = dress(join(mat, parts), mat)
    for other in [x for x in bpy.data.objects if x not in before and x != o]: bpy.data.objects.remove(other)
    b = bmesh.new(); b.from_mesh(o.data); bmesh.ops.remove_doubles(b, verts=b.verts, dist=1e-4 * max(o.dimensions)); b.to_mesh(o.data); b.free()
    lo, hi = box(o); s = high / (hi[2] - lo[2]); foot = np.array([v.co[:] for v in o.data.vertices]); foot = foot[foot[:, 2] < lo[2] + (hi[2] - lo[2]) * .15].mean(0)
    o.data.transform(Matrix.Scale(s, 4) @ Matrix.Translation((-foot[0], -foot[1], -lo[2]))); return o

def brown(c):  # this one was lit too yellow
    g = c.mean(1, keepdims=True); warm = np.clip((c[:, :1] - c[:, 2:3]) * 2.2, 0, 1)
    return c * (1 - warm) + (g * np.array([1.12, .68, .40])) * warm
export('porcini_0', scan('5b44bf5273414a8193df3033c9cddb5e', 'porcini', .145, keep=lambda o: len(o.data.polygons) > 100), (6000, 1500, 300))
export('porcini_1', scan('d4ce6c6ce6e5449485936f9efb46a97c', 'bolete', .115, brown), (4000, 1000, 240))

# A slice through a mushroom: cream flesh, brown skin along the cap.
half = [(.0, .0), (.013, .001), (.0155, .010), (.0135, .024), (.012, .034), (.014, .038), (.027, .037), (.032, .041), (.031, .048), (.024, .057), (.012, .0625), (0, .064)]
ring = half + [(-x, y) for x, y in half[-2:0:-1]]
V = [(x, y - .032, z) for z in (-.0025, .0025) for x, y in ring]; n = len(ring); F, U, I = [tuple(range(n))[::-1], tuple(range(n, 2 * n))], [], [0, 0]
for f in F: U += [(ring[v % n][0] * 12 + .5, ring[v % n][1] * 12 + .1) for v in f]
for k in range(n):
    b = (k + 1) % n; F.append((k, b, n + b, n + k)); U += [(.5, .5)] * 4; I.append(1 if ring[k][1] > .0405 and ring[b][1] > .0405 else 0)
export('slice', mesh('slice', V, F, U, ['flesh', 'capskin'], I, False), (100,))

# --- bilberry
leafy = scan('2d6ec794ac5c45939a7f23cb9d219e10', 'bilberry', .33)
def berry(at, r, mat='berry'):
    o = lathe([(0, -r), (r * .5, -r * .87), (r * .87, -r * .5), (r, 0), (r * .87, r * .5), (r * .55, r * .84), (r * .46, r * .95), (r * .36, r * .84), (0, r * .78)], 12, mat)
    o.data.transform(Matrix.Translation(at) @ Matrix.Rotation(rng.uniform(0, 6), 4, 'Z') @ Matrix.Rotation(rng.uniform(.4, 2.6), 4, 'X')); return o
stems = []
for k in range(6):
    a = k / 6 * math.tau + rng.uniform(-.3, .3); r = rng.uniform(.04, .12)
    stems.append(copy(leafy, Matrix.Translation((r * math.cos(a), r * math.sin(a), -.02)) @ Matrix.Rotation(a, 4, 'Z') @ Matrix.Rotation(rng.uniform(.15, .5), 4, 'Y') @ Matrix.Rotation(rng.uniform(0, 6), 4, 'Z') @ Matrix.Scale(rng.uniform(.65, 1), 4)))
bpy.data.objects.remove(leafy)
bush = join('bush', stems); P = np.array([v.co[:] for v in bush.data.vertices]); outer = P[(np.hypot(P[:, 0], P[:, 1]) > .1) & (P[:, 2] > .09)]
export('bilberry', bush, (9000, 3600, 1100))
export('bilberries', join('b', [berry(Vector(p) + Vector((0, 0, -.008)), rng.uniform(.0048, .006)) for p in outer[rng.choice(len(outer), 46, replace=False)]]), (4600, 900, 180))
pile = []
for k in range(17):
    a, r = k * 2.4, .0062 * math.sqrt(k) * 1.35; pile.append(berry((r * math.cos(a), r * math.sin(a), .006 + max(0, .011 - r * .45)), rng.uniform(.0055, .0066)))
export('berries', join('b', pile), (2600, 600))
export('berries_loose', join('b', [berry((.078 * math.sqrt(k / 22) * math.cos(k * 2.4), .078 * math.sqrt(k / 22) * math.sin(k * 2.4), 0), .006, 'berry') for k in range(1, 23)]), (1500, 500))

# --- wild garlic
N = 1024; y, x = np.mgrid[0:N, 0:N] / N; across = np.abs(x * 2 - 1); chance = np.random.default_rng(61)
def cloud(high, wide):
    """Soft spots of that size in pixels, spread 1 about 0."""
    f = np.fft.rfft2(chance.standard_normal((N, N))) * np.exp(-2 * math.pi ** 2 * ((np.fft.fftfreq(N)[:, None] * high) ** 2 + (np.fft.rfftfreq(N)[None] * wide) ** 2)); f = np.fft.irfft2(f, (N, N)); return f / f.std()
# Veins run side by side from stalk to tip, finer and closer towards the edge; the blade puckers a little between them.
run = across ** .85 * 15 + .10 * cloud(160, 60); vein = np.abs((run % 1) - .5) * 2; line = np.clip((vein - .80) / .20, 0, 1); fine = np.clip((np.abs((run * 3 % 1) - .5) * 2 - .7) / .3, 0, 1)
pucker = cloud(26, 9) * (1 - line); blot = cloud(90, 50); speck = np.clip(cloud(3, 3) - 3.1, 0, 1) + np.clip(cloud(9, 7) - 3.2, 0, 1) * 1.5
leaf = flat((N, N), (.165, .30, .085)) * (1 + .035 * blot + .05 * pucker - .06 * fine + .16 * line + .03 * cloud(2, 1))[..., None]
leaf[..., :3] += np.clip(blot, 0, 2)[..., None] * np.array([.011, .008, -.003]); tip = np.clip((y - .86 + .02 * blot) / .14, 0, 1) ** 2
leaf[..., :3] = leaf[..., :3] * (1 - tip[..., None] * .55) + np.array([.42, .40, .14]) * .55 * tip[..., None]; leaf[..., :3] = leaf[..., :3] * (1 - np.clip(speck, 0, .8)[..., None]) + np.array([.24, .17, .07]) * np.clip(speck, 0, .8)[..., None]
rib = np.exp(-(across / .035) ** 2); pale = np.clip(1 - y / .22, 0, 1)
leaf[..., :3] = leaf[..., :3] * (1 - .40 * rib[..., None]) + np.array([.34, .47, .19]) * .40 * rib[..., None]
leaf[..., :3] = leaf[..., :3] * (1 - pale[..., None] * .7) + np.array([.55, .66, .36]) * .7 * pale[..., None]; leaf[..., 3] = 1
save('garlic_d.jpg', (N, N), leaf, 512)
high = pucker * 1.1 - line * 2.2 - fine * .5 - rib * 9 + cloud(60, 30) * 3; dy, dx = np.gradient(high); save('garlic_n.jpg', (N, N), np.dstack([.5 - dx * .30, .5 - dy * .30, np.full((N, N), .97), np.ones((N, N))]), 512)
if '--leaf' in args: sys.exit()   # only the picture of the garlic

def blade(long, wide, lean, droop, turn, at=(0, 0, 0), curl=.3):
    """A stalk that opens into a lance-shaped leaf, folded a little along its middle."""
    rows, cols = 16, 6; V, F, U = [], [], []; p = Vector((0, 0, 0)); a = lean
    for i in range(rows + 1):
        t = i / rows; s = max(0, (t - .3) / .7); w = wide * (.07 if s <= 0 else max(.07, math.sin(math.pi * s ** .72) ** .85)) if t < 1 else 0
        for k in range(cols + 1):
            u = k / cols * 2 - 1; off = u * w / 2
            V.append(p + Vector((off, 0, 0)) + Vector((0, -math.sin(a), math.cos(a))).cross(Vector((1, 0, 0))) * (-abs(u) * w * curl + .05 * w * math.sin(t * 21 + u)))
            if i < rows and k < cols: q = [(k, i), (k + 1, i), (k + 1, i + 1), (k, i + 1)]; F.append(tuple(j * (cols + 1) + c for c, j in q)); U += [(c / cols, j / rows) for c, j in q]
        p = p + Vector((0, math.sin(a), math.cos(a))) * long / rows; a += droop / rows
    o = mesh('blade', V, F, U, ['garlic'], [0] * len(F)); o.data.transform(Matrix.Translation(at) @ Matrix.Rotation(turn, 4, 'Z')); return o

def umbel(at, high, turn):
    top = Vector(at) + Vector((.012, .0, high)); parts = [tube([Vector(at).lerp(top, t) + Vector((.01 * math.sin(t * 3), 0, 0)) for t in np.linspace(0, 1, 7)], [.0016] * 7, 5, 'stalk', 'stalk')]
    for k in range(13):
        z = 1 - k / 13 * 1.15; a = k * 2.4 + turn; d = Vector((math.cos(a) * math.sqrt(max(0, 1 - z * z)), math.sin(a) * math.sqrt(max(0, 1 - z * z)), z)); c = top + d * .017
        parts.append(tube([top, c], [.0005, .0005], 3, 'stalk', 'stalk')); s = d.orthogonal().normalized(); t = d.cross(s); V, F = [c], []
        for j in range(6):
            b = j / 6 * math.tau; e = s * math.cos(b) + t * math.sin(b); g = s * -math.sin(b) + t * math.cos(b); m = len(V); V += [c + e * .0045 + g * .0019, c + e * .0095 + d * .002, c + e * .0045 - g * .0019]; F += [(0, m, m + 1, m + 2)]
        parts.append(mesh('star', V, F, [(0, 0)] * (4 * len(F)), ['petal'], [0] * len(F), False))
    return parts
for k in range(2):
    parts = []
    for j in range(9 + k * 3):
        a = j * 2.4 + k; r = .011 * math.sqrt(j); parts.append(blade(rng.uniform(.19, .27), rng.uniform(.042, .058), rng.uniform(.12, .5), rng.uniform(.5, 1.25), a + rng.uniform(-.3, .3), (r * math.cos(a), r * math.sin(a), -.01)))
    if k == 0: parts += umbel((.01, .01, 0), .27, 0) + umbel((-.02, .015, 0), .23, 2)
    export(f'garlic_{k}', join('g', parts), (3000, 1100, 320))
bunch = []
for i in range(5):
    g = blade(.2, .046, .04 * i, .15, 0); g.data.transform(Matrix.Translation(((i - 2) * .006, 0, .004 + i * .003)) @ Matrix.Rotation((i - 2) * .13, 4, 'Z') @ Matrix.Translation((0, -.1, 0)) @ Matrix.Rotation(-math.pi / 2, 4, 'X')); bunch.append(g)
export('garlic_bunch', join('g', bunch), (1100, 400))
bits = []
for k in range(9):
    a = k * 2.4; r = .075 * math.sqrt((k + .5) / 9); g = blade(.07, .02, 1.5, .25, rng.uniform(0, 6)); g.data.transform(Matrix.Translation((r * math.cos(a), r * math.sin(a), 0))); bits.append(g)
export('garlic_loose', join('g', bits), (1800, 600))

# --- a steak of trout
N = 256; y, x = np.mgrid[0:N, 0:N] / N * 2 - 1; r = np.hypot(x, y); a = np.arctan2(y, x)
meat = flat((N, N), (.86, .62, .50)); flake = .5 + .5 * np.sin(r * 34 + 2.5 * np.sin(a * 2)); meat[..., :3] *= (.86 + .14 * flake)[..., None]; line_ = np.exp(-(x / .03) ** 2) * .25; meat[..., :3] = meat[..., :3] * (1 - line_[..., None]) + line_[..., None]
skin = np.clip((r - .93) / .03, 0, 1)[..., None]; meat[..., :3] = meat[..., :3] * (1 - skin) + np.where(y[..., None] > .1, np.array([.36, .34, .25]), np.array([.66, .62, .54])) * skin; meat[..., 3] = 1
save('steak_d.jpg', (N, N), meat)  # replaced since by Tools/make_steak.py: run it after this script
V, F, U = [], [], []; n = 22
for z in (-.016, -.013, .013, .016):
    s = .94 if abs(z) > .014 else 1
    for k in range(n):
        a = k / n * math.tau; b = math.sin(a); V.append((.019 * math.cos(a) * s * (1 + .06 * noise.noise((math.cos(a), b, z * 40))), z, .030 * b * s))
for j in range(3):
    for k in range(n): b = (k + 1) % n; F.append((j * n + k, j * n + b, (j + 1) * n + b, (j + 1) * n + k)); U += [(.5 + .49 * math.cos(q / n * math.tau), .5 + .49 * math.sin(q / n * math.tau)) for q in (k, k + 1, k + 1, k)]
for j, order in ((0, range(n - 1, -1, -1)), (3, range(n))): F.append(tuple(j * n + k for k in order)[::-1]); U += [(.5 + .455 * math.cos(k / n * math.tau), .5 + .455 * math.sin(k / n * math.tau)) for k in list(order)[::-1]]
steak = mesh('steak', V, F, U, ['steak'], [0] * len(F)); b = bmesh.new(); b.from_mesh(steak.data); bmesh.ops.recalc_face_normals(b, faces=b.faces)
for e in b.edges: e.smooth = e.calc_face_angle(0) < .7
b.to_mesh(steak.data); b.free(); export('steak', steak, (200,))  # replaced since by Tools/make_steak.py (rounded, thinner): run it after this script

# --- pot, lid, bowl, spoon
def haven(asset, name, pick=lambda n: True, pictures=True):
    with bpy.data.libraries.load(f'{src}/{asset}/{asset}.blend') as (a, b): b.objects = [n for n in a.objects if pick(n)]
    made = []
    for o in b.objects:
        if not o or o.type != 'MESH': continue
        o.parent = None; o.modifiers.clear(); o.data.transform(o.matrix_basis); o.matrix_basis = Matrix(); o.data.uv_layers[0].name = 'UVMap'; scene.collection.objects.link(o); made.append(o)
    if pictures:
        import glob
        def pic(kind): return bpy.data.images.load(glob.glob(f'{src}/{asset}/textures/{asset}_{kind}_*')[0])
        size, c = pixels(pic('diff')); save(name + '_d.jpg', size, c); size, n = pixels(pic('nor_gl')); n[:, 3] = 1; save(name + '_n.jpg', size, n)
        size, g = pixels(pic('rough')); m = np.ones_like(g); m[:, 0] = 0; m[:, 3] = 1 - g[:, 0]; save(name + '_m.png', size, m)
    return dress(join(name, made), name)
small = Matrix.Scale(.72, 4)
pot = haven('brass_pot_01', 'pot', lambda n: 'lid' not in n, False); pot.data.transform(small); lo, hi = box(pot); print('POT', lo, hi)
wide = hi[0]; ears = []
for s in (-1, 1):  # riveted ears for the bail
    ears.append(tube([(s * (wide - .001), 0, hi[2] - .028), (s * (wide + .006), 0, hi[2] - .022), (s * (wide + .008), 0, hi[2] - .008)], [.007, .0065, .005], 8, 'steel', 'steel'))
export('pot', join('pot', [pot] + ears), (4200, 1000, 260))
bail = [(math.cos(t) * (wide + .009), 0, math.sin(t) * .115) for t in np.linspace(0, math.pi, 27)]
export('bail', tube(bail, [.0024] * 27, 8, 'steel', 'steel'), (900, 300, 100))  # its axle is the origin
lid = haven('brass_pot_01', 'pot', lambda n: 'lid' in n, False); lid.data.transform(small); lo, hi = box(lid); lid.data.transform(Matrix.Translation((0, 0, -lo[2]))); export('lid', lid, (2000, 600, 160))
# The bowl is turned in Tools/make_birch_bowl.py (the burl wooden_bowl_02 read as papier-mache).
spoon = haven('wooden_spoon', 'spoon'); lo, hi = box(spoon); P = np.array([v.co[:] for v in spoon.data.vertices]); print('SPOON', lo, hi, 'wide end', 'low' if np.ptp(P[P[:, 1] < lo[1] + .05][:, 0]) > np.ptp(P[P[:, 1] > hi[1] - .05][:, 0]) else 'high')
spoon.data.transform(Matrix.Translation((-(lo[0] + hi[0]) / 2, -lo[1], -lo[2]))); export('spoon', spoon, (2600, 600, 160))
export('cup', lathe([(0, 0), (.026, 0), (.029, .002), (.0345, .05), (.0355, .056), (.0362, .0565), (.0355, .0575), (.0335, .056), (.0325, .05), (.027, .004), (0, .003)], 40, 'steel'), (900, 400, 120))

# The surface of a soup, radius 1.
V, F, U = [(0, 0, 0)], [], []
for i in range(1, 9):
    for k in range(32): a, r = k / 32 * math.tau, i / 8; V.append((r * math.cos(a), r * math.sin(a), 0)); q = (1 + (i - 1) * 32 + k, 1 + (i - 1) * 32 + (k + 1) % 32); F.append((0, *q) if i == 1 else (q[0] - 32, q[0], q[1], q[1] - 32))
for f in F: U += [(.5 + V[v][0] / 2, .5 + V[v][1] / 2) for v in f]
export('broth', mesh('broth', V, F, U, ['broth'], [0] * len(F)), (500,))

# --- the crane over the fire: a forked stick, a long pole weighted at its butt, and a hook with notches.
# The tip of the pole is above the origin, the pole comes from +x.
tip, fork = Vector((0, 0, 1.18)), Vector((.86, 0, .92)); butt = fork + (fork - tip) * 1.16; butt.z = .035
pole = [tip.lerp(butt, t) + Vector((-.05, 0, .0)) * (1 - t) + Vector((0, .02 * math.sin(t * 7), .03 * math.sin(t * math.pi))) for t in np.linspace(0, 1, 24)]
parts = [tube(pole, [.0125 + .012 * t for t in np.linspace(0, 1, 24)], 10, 'log', 'rings', .25, .22)]
stem = [(.86 + .012 * math.sin(t * 4), .012 * math.sin(t * 6), -.22 + t * 1.02) for t in np.linspace(0, 1, 12)]; parts.append(tube(stem, [.021 - .004 * t for t in np.linspace(0, 1, 12)], 10, 'log', 'rings', .25, .2))
for s in (-1, 1): parts.append(tube([(.862, s * .004, .74), (.865, s * .03, .83), (.868, s * .052, .93), (.872, s * .062, 1.02)], [.016, .0145, .013, .0115], 9, 'log', 'rings', .25, .2))
export('crane', join('crane', parts), (2600, 800, 200))
hook = [(.004 * math.sin(t * 9), .006 * math.sin(t * 5), t * .66) for t in np.linspace(0, 1, 18)]
parts = [tube(hook, [.0078 + .0012 * t for t in np.linspace(0, 1, 18)], 9, 'log', 'split', .2, .2), tube([(0, 0, .012), (.014, 0, .004), (.03, 0, .010), (.038, 0, .030)], [.0078, .0072, .006, .0042], 8, 'log', 'split', .2, .1)]
for k in range(6): parts.append(tube([(.002, .007, .06 + k * .1), (.0135, .007, .078 + k * .1)], [.0052, .003], 6, 'split', 'split', .1))
export('hanger', join('hanger', parts), (1800, 600, 160))  # the pot's bail lies in the hook, at the origin

# --- firewood to split
L, R = .34, .105
export('round', tube([(.004 * math.sin(i * .6), -L / 2 + i * L / 8, 0) for i in range(9)], [R * (1 + .03 * math.sin(i * 1.1)) for i in range(9)], 30, 'log', 'rings', .55, .1), (900, 300, 90))
def halfround(seed):
    rows, arc, flat_ = 14, 14, 10; V, F, U, I = [], [], [], []; n = arc + flat_
    for i in range(rows + 1):
        t = i / rows
        for k in range(n):
            if k <= arc: a = -math.pi / 2 + math.pi * k / arc; V.append((math.cos(a) * R * (1 + .04 * noise.noise((math.cos(a) * 2, math.sin(a) * 2, t * 3 + seed))), (t - .5) * L, math.sin(a) * R))
            else: s = 1 - 2 * (k - arc) / flat_; V.append((.011 * noise.noise((s * 5, t * 1.4, seed)) + .004 * noise.noise((s * 18, t * 2.5, seed)), (t - .5) * L, s * R))
    for i in range(rows):
        for k in range(n):
            b = (k + 1) % n; bark = k < arc; F.append((i * n + k, i * n + b, (i + 1) * n + b, (i + 1) * n + k)); I.append(0 if bark else 1)
            u0, u1 = (k / arc * .55, (k + 1) / arc * .55) if bark else ((k - arc) / flat_ * .35, (k + 1 - arc) / flat_ * .35); U += [(u0, i / rows * .7), (u1, i / rows * .7), (u1, (i + 1) / rows * .7), (u0, (i + 1) / rows * .7)]
    for e in (0, rows): F.append(tuple(e * n + k for k in range(n))); I.append(2); U += [(.5 + V[e * n + k][0] / R * .47, .5 + V[e * n + k][2] / R * .47) for k in range(n)]
    o = mesh('half', V, F, U, ['log', 'split', 'rings'], I); b = bmesh.new(); b.from_mesh(o.data); bmesh.ops.recalc_face_normals(b, faces=b.faces)
    for e in b.edges: e.smooth = len(e.link_faces) == 2 and e.link_faces[0].material_index == e.link_faces[1].material_index and e.calc_face_angle(0) < 1
    b.to_mesh(o.data); b.free(); return o
export('half', halfround(2), (900, 300, 90))

# --- a bundle of dry twigs, and the cloth the finds lie on
bpy.ops.import_scene.fbx(filepath=f'{out}/branch_0.fbx'); twig = next(o for o in bpy.context.selected_objects if o.name.endswith('LOD2')); twig.data.transform(twig.matrix_world); twig.parent = None; twig.matrix_world = Matrix()
lo, hi = box(twig); long = int(np.argmax(hi - lo)); turn = {0: Matrix.Rotation(math.pi / 2, 4, 'Z'), 1: Matrix(), 2: Matrix.Rotation(math.pi / 2, 4, 'X')}[long]; s = .2 / (hi - lo)[long]
parts = [dress(copy(twig, Matrix.Translation((.009 * math.cos(k * 2.4) * math.sqrt(k / 3), rng.uniform(-.015, .015), .012 + .009 * math.sin(k * 2.4) * math.sqrt(k / 3))) @ Matrix.Rotation(rng.uniform(-.12, .12), 4, 'Z') @ Matrix.Rotation(rng.uniform(0, 6), 4, 'Y') @ Matrix.Diagonal((s * .7, s, s * .7, 1)) @ turn), 'branch') for k in range(9)]
for o in [o for o in bpy.data.objects if o.name.startswith('branch_0') and o not in parts]: bpy.data.objects.remove(o)
parts.append(tube([(.021 * math.cos(t), .004 * math.sin(t * .5), .012 + .019 * math.sin(t)) for t in np.linspace(0, math.tau * 2, 34)], [.0014] * 34, 5, 'rope', 'rope'))
export('bundle', join('bundle', parts), (2400, 700))
n, side = 44, .34; V, F, U = [], [], []
for j in range(n + 1):
    for i in range(n + 1):
        x, y = (i / n - .5) * side, (j / n - .5) * side; r = math.hypot(x, y); edge = max(abs(x), abs(y)) / (side / 2)
        # flat in the palm, folds running out to corners that hang
        z = -.42 * max(0, r - .085) ** 1.35 + .010 * edge ** 2 * math.sin(math.atan2(y, x) * 7 + 2 * math.sin(r * 20)) * min(1, r / .1) + .003 * noise.noise((x * 30, y * 30, 1))
        V.append((x * (1 - .10 * edge ** 3), y * (1 - .10 * edge ** 3), z))
        if i < n and j < n: q = [(i, j), (i + 1, j), (i + 1, j + 1), (i, j + 1)]; F.append(tuple(b * (n + 1) + a for a, b in q)); U += [(a / n * .7, b / n * .7) for a, b in q]
export('cloth', mesh('cloth', V, F, U, ['linen'], [0] * len(F)), (3800, 1000))
print('CAMP LIFE DONE')

if '--look' in args:
    tint = {'steel': (.55, .56, .57), 'berry': (.03, .035, .09), 'stalk': (.25, .4, .12), 'petal': (.9, .9, .88), 'flesh': (.85, .78, .62), 'capskin': (.3, .14, .06), 'broth': (.5, .35, .15), 'linen': (.6, .55, .45), 'rope': (.5, .44, .32)}
    for k, o in enumerate(shown):
        s = .8 / max(o.dimensions); lo, hi = box(o); o.location = (k % 7 - s * (lo[0] + hi[0]) / 2, -(k // 7) * 1.1 - s * (lo[1] + hi[1]) / 2, -lo[2] * s); o.scale = (s,) * 3
        for m in o.data.materials:
            m.use_nodes = True; b = next(n for n in m.node_tree.nodes if n.type == 'BSDF_PRINCIPLED'); p = next((f'{out}/{m.name}_d.{e}' for e in ('jpg', 'png') if os.path.exists(f'{out}/{m.name}_d.{e}')), None)
            if m.name in tint: b.inputs['Base Color'].default_value = (*tint[m.name], 1)
            elif p and not b.inputs['Base Color'].links:
                t = m.node_tree.nodes.new('ShaderNodeTexImage'); t.image = bpy.data.images.load(p); m.node_tree.links.new(t.outputs[0], b.inputs['Base Color'])
                if p.endswith('png'): m.node_tree.links.new(t.outputs[1], b.inputs['Alpha'])
    bpy.ops.object.light_add(type='SUN', rotation=(.7, .2, .5)); bpy.context.object.data.energy = 3.5
    scene.world = bpy.data.worlds.new('w'); scene.world.use_nodes = True; scene.world.node_tree.nodes[0].inputs[0].default_value = (.55, .6, .68, 1)
    rows = -(-len(shown) // 7); mid = Vector((3, -(rows - 1) * .55, .2))
    bpy.ops.object.camera_add(location=mid + Vector((0, -6, 7.5))); cam = bpy.context.object; cam.rotation_euler = (mid - cam.location).to_track_quat('-Z', 'Y').to_euler(); cam.data.type = 'ORTHO'; cam.data.ortho_scale = 7.6; scene.camera = cam
    scene.render.engine = 'CYCLES'; scene.cycles.samples = 32; scene.render.resolution_x = 2000; scene.render.resolution_y = int(2000 * (rows * 1.0 + .5) / 7.6); scene.render.image_settings.file_format = 'JPEG'
    scene.render.filepath = args[args.index('--look') + 1]; bpy.ops.render.render(write_still=True)
