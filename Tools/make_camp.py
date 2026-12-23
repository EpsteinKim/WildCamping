"""Blender: camp props with LODs. Poly Haven models are converted; logs, tarp, sleeping bag and ropes are made here.
blender --factory-startup -b -P Tools/make_camp.py -- <folder with the Poly Haven sources> Assets/Art/Camp"""
import bpy, sys, os, math
import numpy as np
from mathutils import Matrix, Vector, noise

src, out = (os.path.abspath(p) for p in sys.argv[sys.argv.index('--') + 1:][:2])
scene = bpy.context.scene
for o in list(bpy.data.objects): bpy.data.objects.remove(o)

# --- pictures
# Made better elsewhere since: Tools/make_firewood.py, make_tent.py, make_gear.py. What this script still makes of them is not written.
ELSEWHERE = {'log', 'split', 'rings', 'hatchet', 'tarp', 'bag', 'seat', 'split_0', 'split_1', 'split_2', 'coals', 'ash'}
def pixels(path):
    i = bpy.data.images.load(path); a = np.empty(len(i.pixels), np.float32); i.pixels.foreach_get(a)
    return i.size[:], a.reshape(-1, 4)

def save(name, size, data):
    jpg = name.endswith('jpg')
    if name.rsplit('_', 1)[0] in ELSEWHERE: return
    j = bpy.data.images.new('out', *size, alpha=True); j.pixels.foreach_set(np.clip(data, 0, 1).astype(np.float32).ravel())
    j.file_format = 'JPEG' if jpg else 'PNG'; j.filepath_raw = f'{out}/{name}'; j.save(quality=92) if jpg else j.save()

def textures(asset, name, metal='metal', rough='rough', ext='exr', part=''):
    t = f'{src}/{asset}/textures/{asset}_{part}'
    size, c = pixels(t + ('diff_2k.png' if ext == 'png' else 'diff_2k.jpg'))
    cut = os.path.exists(t + 'opacity_2k.png')
    if cut: c[:, 3] = pixels(t + 'opacity_2k.png')[1][:, 0]
    save(name + ('_d.png' if cut else '_d.jpg'), size, c)
    _, n = pixels(t + f'nor_gl_2k.{ext}'); n[:, 3] = 1; save(name + '_n.jpg', size, n)
    mask = np.ones_like(c); mask[:, 0] = 0
    if metal: mask[:, 0] = pixels(t + f'{metal}_2k.{ext}')[1][:, 0]
    mask[:, 3] = 1 - pixels(t + f'{rough}_2k.{ext}')[1][:, 0]
    save(name + '_m.png', size, mask)

textures('folding_wooden_stool', 'stool'); textures('brass_pot_01', 'pot'); textures('modified_thermos', 'thermos'); textures('hatchet', 'hatchet')
textures('dry_branches_medium_01', 'branch', metal=None); textures('Lantern_01', 'lantern', 'metallic', 'roughness', 'png', 'brass_')
for asset, name in (('pine_bark', 'log'), ('rough_wood', 'split'), ('rough_linen', 'cloth'), ('burned_ground_01', 'ash')):
    size, c = pixels(f'{src}/{asset}/textures/{asset}_diff_2k.jpg')
    if name == 'cloth':  # grey, so that one weave serves every fabric colour
        g = c[:, :3].mean(1); c[:, :3] = np.clip(g / g.mean() * .75, 0, 1)[:, None]
    if name == 'ash':  # pale ash in the middle, soot towards the stones
        w, h = size; y, x = np.mgrid[0:h, 0:w]; x = x / w * 2 - 1; y = y / h * 2 - 1
        a = np.arctan2(y, x); r = np.hypot(x, y) + .05 * np.sin(a * 5 + 1) + .04 * np.sin(a * 11) + .03 * np.sin(a * 23 + 2)
        pale = np.clip(1.15 - r / .75, 0, 1).ravel()[:, None]
        c[:, :3] = c[:, :3] * .4 * (1 - pale) + (c[:, :3].mean(1, keepdims=True) * .8 + .2) * pale
    save(name + '_d.jpg', size, c)
    size, n = pixels(f'{src}/{asset}/textures/{asset}_nor_gl_2k.jpg'); save(name + '_n.jpg', size, n)

# Sawn end of a log: growth rings, a darker heart and drying cracks.
N = 1024; y, x = np.mgrid[0:N, 0:N]; x = x / N * 2 - 1; y = y / N * 2 - 1; a = np.arctan2(y, x)
r = np.hypot(x * 1.04, y) * (1 + .03 * np.sin(a * 3 + 1) + .015 * np.sin(a * 7))
rng = np.random.default_rng(4); ring = np.interp(r * 26 % 1, (0, .75, .93, 1), (1, .86, .62, 1)) * (1 + .12 * np.interp(r * 26, np.arange(40), rng.uniform(-1, 1, 40)))
crack = np.ones_like(r)
for k in range(13):
    at = rng.uniform(-math.pi, math.pi); wide = rng.uniform(.004, .014)
    off = np.abs((a - at - .05 * np.sin(r * 9 + k) + math.pi) % (2 * math.pi) - math.pi) * r
    crack = np.minimum(crack, np.clip(off / wide + np.clip(rng.uniform(.1, .6) - r, 0, 1) * 9, .25, 1))
shade = ring * crack * (.8 + .2 * np.clip(r * 2, 0, 1)) + rng.normal(0, .025, r.shape)
save('rings_d.jpg', (N, N), np.dstack([shade * .74, shade * .55, shade * .36, np.ones_like(r)]))

# --- meshes
def material(name): return bpy.data.materials.get(name) or bpy.data.materials.new(name)

def load(asset, pick=lambda n: True):
    with bpy.data.libraries.load(f'{src}/{asset}/{asset}.blend') as (a, b): b.objects = a.objects
    made = []
    for o in b.objects:
        if not o or o.type != 'MESH' or not pick(o.name): continue
        o.parent = None; o.modifiers.clear(); o.data.transform(o.matrix_basis); o.matrix_basis = Matrix()
        o.data.uv_layers[0].name = 'UVMap'; scene.collection.objects.link(o); made.append(o)
    return made

def dress(o, name):
    o.data.materials.clear(); o.data.materials.append(material(name)); o.data.polygons.foreach_set('material_index', [0] * len(o.data.polygons)); return o

def join(name, parts):
    bpy.ops.object.select_all(action='DESELECT')
    for o in parts: o.select_set(True)
    bpy.context.view_layer.objects.active = parts[0]
    if len(parts) > 1: bpy.ops.object.join()
    parts[0].name = parts[0].data.name = name
    return parts[0]

def tris(o): return sum(len(p.vertices) - 2 for p in o.data.polygons)

def decimated(obj, name, faces):
    o = obj.copy(); o.data = obj.data.copy(); o.name = o.data.name = name; scene.collection.objects.link(o)
    m = o.modifiers.new('d', 'DECIMATE'); m.ratio = min(1, faces / tris(o))
    bpy.context.view_layer.objects.active = o; bpy.ops.object.select_all(action='DESELECT'); o.select_set(True)
    bpy.ops.object.modifier_apply(modifier='d')
    return o

def export(name, obj, counts):
    if name in ELSEWHERE: bpy.data.objects.remove(obj); return
    b = np.array([v.co[:] for v in obj.data.vertices])
    lods = [decimated(obj, f'{name}_LOD{i}', n) for i, n in enumerate(counts)]; bpy.data.objects.remove(obj)
    bpy.ops.object.select_all(action='DESELECT')
    for o in lods: o.select_set(True)
    print('CAMP', name, [tris(o) for o in lods], b.min(0).round(3), b.max(0).round(3), [m.name for m in lods[0].data.materials])
    bpy.ops.export_scene.fbx(filepath=f'{out}/{name}.fbx', use_selection=True, object_types={'MESH'}, bake_space_transform=True, apply_scale_options='FBX_SCALE_UNITS', mesh_smooth_type='OFF', add_leaf_bones=False)
    for o in lods: o.hide_render = True
    lods[0].hide_render = False; shown.append(lods[0])
shown = []

def mesh(name, verts, faces, uvs, mats, index, smooth=True):
    """uvs: one per face corner"""
    m = bpy.data.meshes.new(name); m.from_pydata([tuple(v) for v in verts], [], faces); m.uv_layers.new(name='UVMap')
    m.uv_layers[0].data.foreach_set('uv', np.array(uvs, np.float32).ravel())
    for n in mats: m.materials.append(material(n))
    m.polygons.foreach_set('material_index', index); m.polygons.foreach_set('use_smooth', [smooth] * len(m.polygons)); m.validate(); m.update()
    o = bpy.data.objects.new(name, m); scene.collection.objects.link(o); return o

def tube(name, path, radii, sides, mat, tile=.3, rough=0):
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
    for end, ring in ((0, range(sides)), (len(path) - 1, range(sides - 1, -1, -1))):
        F.append(tuple(end * sides + k for k in ring)); U += [(.5 + .48 * math.cos(k / sides * math.tau), .5 + .48 * math.sin(k / sides * math.tau)) for k in ring]
    o = mesh(name, V, F, U, [mat, 'rings'], [0] * (len(F) - 2) + [1, 1])
    for p in o.data.polygons[-2:]: p.use_smooth = False
    return o

def line(a, b, n, sag=0): return [Vector(a).lerp(Vector(b), i / n) - Vector((0, 0, sag * 4 * (i / n) * (1 - i / n))) for i in range(n + 1)]

# Converted models. The pot's mesh comes from make_camplife.py, without its lid.
for asset, name, counts in (('folding_wooden_stool', 'stool', (7000, 1500, 300)), ('modified_thermos', 'thermos', (8000, 1400, 260)), ('hatchet', 'hatchet', (5500, 1000, 220))):
    export(name, dress(join(name, load(asset)), name), counts)
lantern = [dress(o, 'glass' if 'glass' in o.name else 'lantern') for o in load('Lantern_01')]
export('lantern', join('lantern', sorted(lantern, key=lambda o: 'glass' in o.data.materials[0].name)), (14000, 3500, 600))
for k, o in enumerate(load('dry_branches_medium_01', lambda n: n[-2:] in ('_b', '_c'))):
    b = np.array([v.co[:] for v in o.data.vertices]); o.data.transform(Matrix.Translation(tuple(-(b.min(0) + b.max(0)) / 2)))
    export(f'branch_{k}', dress(o, 'branch'), (3500, 900, 200))

# Split firewood, lying along y: a wedge of bark with two torn faces and sawn ends.
def split(name, seed, span, R, L):
    rows, arc, flat = 22, 10, 7
    V, F, U, I = [], [], [], []
    n = arc + 1 + flat * 2 - 1  # outline: arc, then in to the heart and back out
    heart = None
    for i in range(rows + 1):
        t = i / rows; twist = .12 * (t - .5) * math.sin(seed); bend = .012 * math.sin(t * 3 + seed)
        for k in range(n):
            if k <= arc:
                a = -span / 2 + span * k / arc; rr = R * (1 + .05 * noise.noise((math.cos(a) * 2, math.sin(a) * 2 + seed, t * 3)))
            else:
                s = (k - arc) / flat; a = span / 2 if s <= 1 else -span / 2; s = abs(1 - s)
                fibre = noise.noise((s * 7 + seed, t * 1.6, a * 3)) * .10 + noise.noise((s * 22, t * 3 + seed, a)) * .035
                rr = R * max(s, .02); a += fibre * R / max(rr, R * .25) * (1 if a > 0 else -1) * min(1, 4 * s * (1 - s) + .25)
            p = Vector((math.cos(a + twist) * rr - R * .55 + bend, (t - .5) * L, math.sin(a + twist) * rr))
            p.y += .006 * noise.noise((p.x * 30, p.z * 30, seed + i // rows)) if i in (0, rows) else 0
            V.append(p)
    for i in range(rows):
        for k in range(n):
            b = (k + 1) % n; bark = k < arc
            F.append((i * n + k, i * n + b, (i + 1) * n + b, (i + 1) * n + k)); I.append(0 if bark else 1)
            u0, u1 = ((k / arc, (k + 1) / arc) if bark else ((k - arc) / flat, (k + 1 - arc) / flat))
            s = .55 if bark else .16; o = seed * .37; U += [(u0 * s + o, i / rows * .8 + o), (u1 * s + o, i / rows * .8 + o), (u1 * s + o, (i + 1) / rows * .8 + o), (u0 * s + o, (i + 1) / rows * .8 + o)]
    for end in (0, rows):
        ring = list(range(n)) if end else list(range(n - 1, -1, -1))
        # fan from the outline's middle keeps the concave heart valid
        c = len(V); V.append(sum((V[end * n + k] for k in range(n)), Vector()) / n)
        uv = lambda v: (.5 + (v.x + R * .55) / R * .47, .5 + v.z / R * .47)
        for q in range(n):
            a, b = end * n + ring[q], end * n + ring[(q + 1) % n]; F.append((c, a, b)); I.append(2); U += [uv(V[c]), uv(V[a]), uv(V[b])]
    o = mesh(name, V, F, U, ['log', 'split', 'rings'], I)
    # bmesh repairs the winding, and hard edges keep bark, wood and ends apart
    import bmesh
    b = bmesh.new(); b.from_mesh(o.data); bmesh.ops.recalc_face_normals(b, faces=b.faces)
    for e in b.edges: e.smooth = len(e.link_faces) == 2 and e.link_faces[0].material_index == e.link_faces[1].material_index and e.calc_face_angle(0) < 1
    b.to_mesh(o.data); b.free(); return o
for k, (span, R, L) in enumerate(((1.5, .11, .40), (2.0, .085, .42), (1.15, .12, .38))): export(f'split_{k}', split(f'split_{k}', k * 2.3 + 1, span, R, L), (1400, 500, 120))

seat = tube('seat', [(.02 * math.sin(i * .25), -.8 + i * .05, .01 * math.sin(i * .4)) for i in range(33)], [.19 + .008 * math.sin(i * .7) for i in range(33)], 36, 'log', .55, .12)
export('seat', seat, (2500, 800, 180))
stick = [(.012 * math.sin(t * 5) * (1 - t), t * 1.15, .01 * math.sin(t * 8 + 1) * (1 - t)) for t in np.linspace(0, 1, 30)]
export('stick', join('stick', [tube('a', stick[:20], [.0085 - .00012 * i for i in range(20)], 10, 'log', .12, .25), tube('b', stick[19:], list(np.linspace(.0058, .0008, 11)), 10, 'split', .12, .1)]), (900, 300, 100))

# A low heap of broken charcoal.
parts = []; rng = np.random.default_rng(9)
for k in range(230):
    r, a = .27 * rng.random() ** .55, rng.uniform(0, math.tau); size = rng.uniform(.011, .031)
    bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=2, radius=size); o = bpy.context.object
    for v in o.data.vertices: v.co *= 1 + .9 * noise.noise(v.co * 45 + Vector((k, 0, 0)))
    o.data.transform(Matrix.Translation((r * math.cos(a), r * math.sin(a), .03 + .055 * (1 - (r / .27) ** 2) * rng.random())) @ Matrix.Rotation(a * 3, 4, (1, .4, .2)) @ Matrix.Diagonal((1, rng.uniform(.6, 1.6), .7, 1)))
    parts.append(dress(o, 'ember'))
export('coals', join('coals', parts), (9000, 3000, 700))

# The floor of the fire pit.
V, F, U = [(0, 0, .03)], [], []
for i in range(1, 15):
    for k in range(40):
        a, r = k / 40 * math.tau, i / 14 * .5; V.append((r * math.cos(a), r * math.sin(a), .034 * (1 - (r / .5) ** 2) - .02 * (i == 14) + .012 * noise.noise((r * math.cos(a) * 9, r * math.sin(a) * 9, 2))))
        q = (1 + (i - 1) * 40 + k, 1 + (i - 1) * 40 + (k + 1) % 40); F.append((0, *q) if i == 1 else (q[0] - 40, q[0], q[1], q[1] - 40))
for f in F: U += [(.5 + V[v][0] * .98, .5 + V[v][1] * .98) for v in f]
export('ash', mesh('ash', V, F, U, ['ash'], [0] * len(F)), (1100, 400, 100))

# --- cloth
def simulate(o, frames, pins, grow, stiff=15, mass=.3):
    bpy.context.view_layer.objects.active = o
    g = o.vertex_groups.new(name='pin'); g.add(pins, 1, 'REPLACE')
    bpy.ops.mesh.primitive_plane_add(size=8); f = bpy.context.object; f.modifiers.new('c', 'COLLISION'); f.collision.thickness_outer = .004
    m = o.modifiers.new('cloth', 'CLOTH'); s = m.settings; s.quality = 8; s.mass = mass; s.tension_stiffness = s.compression_stiffness = stiff; s.shear_stiffness = 5; s.bending_stiffness = .35
    s.vertex_group_mass = 'pin'; s.shrink_min = -grow; s.air_damping = 4
    m.collision_settings.distance_min = .004; m.point_cache.frame_end = frames
    for i in range(1, frames + 1): scene.frame_set(i)
    e = o.evaluated_get(bpy.context.evaluated_depsgraph_get()); baked = bpy.data.meshes.new_from_object(e); o.modifiers.clear(); o.data = baked; scene.frame_set(1)
    bpy.data.objects.remove(f)
    baked.polygons.foreach_set('use_smooth', [True] * len(baked.polygons)); return o

# Tarp over a ridge rope: 2.5 m along y, opening at both ends.
n, half, high, side = 72, 1.25, 1.28, 1.02
V, F, U, pins = [], [], [], []
for j in range(n + 1):
    for i in range(n + 1):
        s = i / n * 2 - 1; t = j / n; V.append((s * side, (t * 2 - 1) * half, high * (1 - abs(s)) + .05 * abs(s) - .05 * 4 * t * (1 - t) * (1 - abs(s))))
        if i == n // 2 or (i in (0, n) and j in (0, n // 2, n)): pins.append(j * (n + 1) + i)
        if i < n and j < n:
            F.append((j * (n + 1) + i, j * (n + 1) + i + 1, (j + 1) * (n + 1) + i + 1, (j + 1) * (n + 1) + i)); U += [(a / n * 4, b / n * 3.2) for a, b in ((i, j), (i + 1, j), (i + 1, j + 1), (i, j + 1))]
tarp = simulate(mesh('tarp', V, F, U, ['tarp'], [0] * len(F)), 60, pins, .035)
parts = [tarp]
# Each end stands on two poles crossed under the ridge, in line with the edges of the cloth: whoever lies inside looks out between them.
for e in (-1, 1):
    y = e * (half + .05)
    for s in (-1, 1):
        a, b = Vector((s * (side + .10), y + e * .02, -.2)), Vector((-s * .07, y + s * .022, high + .11))
        parts.append(tube('pole', [a.lerp(b, i / 12) + Vector((.011 * math.sin(i * .9 + s), .008 * math.sin(i * 1.7 + e), 0)) for i in range(13)], [.023 - .0007 * i for i in range(13)], 10, 'log', .25, .2))
        parts.append(tube('guy', line((0, y, high + .03), (s * 1.3, e * (half + .92), .03), 10, .02), [.0028] * 11, 5, 'rope', .05))
        parts.append(tube('peg', line((s * 1.38, e * (half + .98), .07), (s * 1.2, e * (half + .83), -.2), 2), [.011, .01, .003], 8, 'split', .1))
    # The lashing where they cross.
    parts.append(tube('lashing', [(.034 * math.cos(i * 1.05), y + .045 * math.sin(i * 1.05), high + .012 + i * .0022) for i in range(25)], [.0035] * 25, 5, 'rope', .05))
parts.append(tube('ridge', line((0, -half - .06, high + .012), (0, half + .06, high + .012), 16, .05), [.0035] * 17, 6, 'rope', .05))
for s in (-1, 1):
    for q in (-1, 0, 1):
        parts.append(tube('tie', line((s * side, q * half, .05), (s * (side + .16), q * (half + .04), .02), 2), [.0028] * 3, 5, 'rope', .05))
        parts.append(tube('peg', line((s * (side + .19), q * (half + .05), .07), (s * (side + .1), q * (half + .03), -.2), 2), [.011, .01, .003], 8, 'split', .1))
export('tarp', join('tarp', parts), (9500, 3000, 700))

def cushion(name, wide, long, high, mat, puffs, taper=0, seed=0):
    """A filled cover: stitched across into `puffs` tubes, creased along the stitches, flat where it lies."""
    nx, ny = int(wide / .011), int(long / .011); V, F, U = [], [], []
    for k in range(2):
        for j in range(ny + 1):
            for i in range(nx + 1):
                s, t = i / nx * 2 - 1, j / ny * 2 - 1
                s, t = math.sin(s * math.pi / 2), math.sin(t * math.pi / 2) if puffs == 1 else t
                w = wide / 2 * (1 - taper * max(0, -t) ** 1.6) * (1 - .1 * max(0, abs(t) - .86) ** 2 / .02 * .6); x, y = s * w, t * long / 2
                rim = max(0, 1 - abs(s) ** 3.2) ** .5 * max(0, 1 - abs(t) ** (3 if puffs == 1 else 26)) ** .5
                tube_ = (t + 1) / 2 * puffs + .06 * noise.noise((x * 6, t * 3, seed)); ph = abs(math.sin(tube_ * math.pi)) if puffs > 1 else 1
                puff = .42 + .58 * ph ** .55
                # gathers run away from each stitch and die out on top of the puff
                crease = noise.noise((x * 42, tube_ * .7, seed)) * .0065 * (1 - ph * .75) + noise.noise((x * 9, y * 9, seed + 5)) * .012
                z = .004 + (high * rim * puff + crease * rim if k else .006 * (1 - rim))
                V.append((x, y + .004 * noise.noise((x * 12, y * 5, seed)), z))
                if i < nx and j < ny:
                    q = [(i, j), (i + 1, j), (i + 1, j + 1), (i, j + 1)]; q = q if k else q[::-1]
                    F.append(tuple(k * (nx + 1) * (ny + 1) + b * (nx + 1) + a for a, b in q)); U += [(a * .011 / .5, b * .011 / .5) for a, b in q]
    return mesh(name, V, F, U, [mat], [0] * len(F))
bag = cushion('bag', .78, 1.98, .125, 'bag', 13, .34); bag.data.transform(Matrix.Translation((0, 0, .012)))
pillow = cushion('pillow', .46, .30, .13, 'pillow', 1, 0, 3); pillow.data.transform(Matrix.Translation((0, .80, .105)) @ Matrix.Rotation(.12, 4, 'X'))
bpy.ops.mesh.primitive_cube_add(); mat = bpy.context.object; mat.data.transform(Matrix.Translation((0, 0, .003)) @ Matrix.Diagonal((.34, 1.02, .009, 1))); dress(mat, 'mat')
export('bag', join('bag', [bag, pillow, mat]), (14000, 3500, 700))
print('CAMP DONE')

if '--look' in sys.argv:
    x = 0
    for o in shown:
        o.location = (x % 6, -(x // 6) * 3.2, 0) if o.dimensions.y > .9 else (x % 6, -(x // 6) * 3.2, 0); x += 1
        if max(o.dimensions) < .5: o.scale = (2,) * 3
        for m in o.data.materials:
            m.use_nodes = True; b = next(n for n in m.node_tree.nodes if n.type == 'BSDF_PRINCIPLED'); p = next((f'{out}/{m.name}_d.{e}' for e in ('jpg', 'png') if os.path.exists(f'{out}/{m.name}_d.{e}')), f'{out}/cloth_d.jpg')
            t = m.node_tree.nodes.new('ShaderNodeTexImage'); t.image = bpy.data.images.load(p); m.node_tree.links.new(t.outputs[0], b.inputs['Base Color'])
    bpy.ops.mesh.primitive_plane_add(size=60, location=(0, 0, -.25))
    bpy.ops.object.light_add(type='SUN', rotation=(.9, .3, .4)); bpy.context.object.data.energy = 4
    scene.world = bpy.data.worlds.new('w'); scene.world.use_nodes = True; scene.world.node_tree.nodes[0].inputs[0].default_value = (.5, .6, .7, 1)
    bpy.ops.object.camera_add(location=(2.5, -13, 8)); cam = bpy.context.object; cam.rotation_euler = (Vector((2.5, -3.6, .2)) - cam.location).to_track_quat('-Z', 'Y').to_euler(); cam.data.lens = 50; scene.camera = cam
    scene.render.engine = 'CYCLES'; scene.cycles.samples = 32; scene.render.resolution_x = 1800; scene.render.resolution_y = 1200; scene.render.image_settings.file_format = 'JPEG'
    scene.render.filepath = sys.argv[-1]; bpy.ops.render.render(write_still=True)
