"""Blender: what lies in the trader's boat, in the boat's own space (Assets/Art/Boat/boat.fbx: the bow towards -y): two crates, one under a tarpaulin, a basket, a jug, a folded blanket, a hand steelyard and the tally board.
Tools/blender.sh --factory-startup -b -P Tools/make_trader.py -- <folder with Poly Haven sources> Assets/Art [picture.png]
Pictures: Tools/make_trader_pictures.py. One mesh a level, three materials: trader, tarp, blanket."""
import bpy, sys, os, math
import numpy as np
from mathutils import Matrix, Vector
args = sys.argv[sys.argv.index('--') + 1:]; src, art = (os.path.abspath(p) for p in args[:2])
bpy.ops.wm.read_factory_settings(use_empty=True); scene = bpy.context.scene
def mat(n): return bpy.data.materials.get(n) or bpy.data.materials.new(n)
def link(o): scene.collection.objects.link(o); return o
def only(o): bpy.ops.object.select_all(action='DESELECT'); o.select_set(True); bpy.context.view_layer.objects.active = o
def coords(m): a = np.empty(len(m.vertices) * 3, np.float32); m.vertices.foreach_get('co', a); return a.reshape(-1, 3)
def join(name, obs):
    bpy.ops.object.select_all(action='DESELECT')
    for o in obs: o.select_set(True)
    bpy.context.view_layer.objects.active = obs[0]; bpy.ops.object.join(); obs[0].name = obs[0].data.name = name; return obs[0]
def make(name, verts, faces, uvs, material, smooth=True):
    m = bpy.data.meshes.new(name); m.from_pydata([tuple(v) for v in verts], [], faces); m.uv_layers.new(name='UVMap').data.foreach_set('uv', np.array([c for f in uvs for c in f], np.float32).ravel())
    m.materials.append(mat(material)); m.polygons.foreach_set('use_smooth', [smooth] * len(faces)); m.update(); return link(bpy.data.objects.new(name, m))
def reduce(o, tris):
    many = sum(len(p.vertices) - 2 for p in o.data.polygons)
    if many > tris: only(o); d = o.modifiers.new('d', 'DECIMATE'); d.ratio = tris / many; bpy.ops.object.modifier_apply(modifier='d')
    return o

def prop(asset, quarter, tris, pick=lambda n: True):
    """A Poly Haven model, its foot at the origin, its picture moved to its quarter of the sheet."""
    with bpy.data.libraries.load(f'{src}/{asset}/{asset}.blend') as (a, b): b.objects = list(a.objects)
    made = []
    for o in [o for o in b.objects if o and o.type == 'MESH' and pick(o.name)]:
        c = link(bpy.data.objects.new('prop', o.data.copy())); c.data.transform(o.matrix_basis if o.parent is None else o.parent.matrix_basis @ o.matrix_parent_inverse @ o.matrix_basis); c.data.uv_layers[0].name = 'UVMap'; made.append(c)
    o = join(asset, made); uv = o.data.uv_layers[0].data; a = np.empty(len(uv) * 2, np.float32); uv.foreach_get('uv', a); a = a.reshape(-1, 2)
    print('UV', asset, a.min(0), a.max(0)); a = (np.clip(a, .001, .999) + quarter) / 2; uv.foreach_set('uv', a.ravel())
    o.data.materials.clear(); o.data.materials.append(mat('trader')); c = coords(o.data); lo, hi = c.min(0), c.max(0); o.data.transform(Matrix.Translation((-(lo[0] + hi[0]) / 2, -(lo[1] + hi[1]) / 2, -lo[2])))
    return reduce(o, tris)
def put(o, at, turn=0, scale=1, tip=(0, 0)): o.data.transform(Matrix.Translation(at) @ Matrix.Rotation(turn, 4, 'Z') @ Matrix.Rotation(tip[0], 4, 'X') @ Matrix.Rotation(tip[1], 4, 'Y') @ Matrix.Scale(scale, 4)); return o
def copy(o): return link(bpy.data.objects.new(o.name, o.data.copy()))

# Swatches of the last quarter: paper, board, brass, iron (make_trader_pictures.py).
PAPER, BOARD, BRASS, IRON = (.5, .8125, .5, 1), (.815, .935, .5, 1), (.945, .995, .76, .99), (.945, .995, .51, .74)
def at(s, u, v): return s[0] + (s[1] - s[0]) * u, s[2] + (s[3] - s[2]) * v

def lathe(name, line, swatch, sides=28):
    """Turned about z from (radius, height)."""
    vs, fs, uv = [], [], []; n = len(line)
    for i in range(sides + 1):
        a = i / sides * 2 * math.pi; vs += [(r * math.cos(a), r * math.sin(a), z) for r, z in line]
    for i in range(sides):
        for k in range(n - 1): fs.append((i * n + k, (i + 1) * n + k, (i + 1) * n + k + 1, i * n + k + 1)); uv.append([at(swatch, u / sides, v / (n - 1)) for u, v in ((i, k), (i + 1, k), (i + 1, k + 1), (i, k + 1))])
    o = make(name, vs, fs, uv, 'trader'); only(o); bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT'); bpy.ops.mesh.remove_doubles(threshold=1e-5); bpy.ops.object.mode_set(mode='OBJECT'); return o
def rod(name, pts, r, swatch, sides=8):
    pts = [Vector(p) for p in pts]; vs, fs, uv = [], [], []
    for i, p in enumerate(pts):
        t = (pts[min(i + 1, len(pts) - 1)] - pts[max(i - 1, 0)]).normalized(); a = t.orthogonal().normalized() if i == 0 else (a - t * a.dot(t)).normalized(); b = t.cross(a); q = r(i / (len(pts) - 1)) if callable(r) else r
        vs += [p + (a * math.cos(k / sides * 2 * math.pi) + b * math.sin(k / sides * 2 * math.pi)) * q for k in range(sides)]
    for i in range(len(pts) - 1):
        for k in range(sides): j = (k + 1) % sides; fs.append((i * sides + k, i * sides + j, (i + 1) * sides + j, (i + 1) * sides + k)); uv.append([at(swatch, u / sides, v / (len(pts) - 1)) for u, v in ((k, i), (k + 1, i), (k + 1, i + 1), (k, i + 1))])
    for ring, end in ((range(sides)[::-1], 0), (range(sides), len(pts) - 1)): fs.append(tuple(end * sides + k for k in ring)); uv.append([at(swatch, .5 + .4 * math.cos(k), .5 + .1 * math.sin(k)) for k in range(sides)])
    return make(name, vs, fs, uv, 'trader')
def slab(name, size, swatch, bevel=.004):
    x, y, z = (s / 2 for s in size); vs = [(i * x, j * y, k * z) for i in (-1, 1) for j in (-1, 1) for k in (-1, 1)]; fs = [(0, 1, 3, 2), (4, 6, 7, 5), (0, 4, 5, 1), (2, 3, 7, 6), (0, 2, 6, 4), (1, 5, 7, 3)]
    o = make(name, vs, fs, [[at(swatch, .5 + vs[v][a] / max(size) * .9, .5 + vs[v][b] / max(size)) for v in f] for f, (a, b) in zip(fs, ((1, 2), (1, 2), (0, 2), (0, 2), (0, 1), (0, 1)))], 'trader', False)
    only(o); bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT'); bpy.ops.mesh.normals_make_consistent(inside=False); bpy.ops.object.mode_set(mode='OBJECT')
    b = o.modifiers.new('b', 'BEVEL'); b.width = bevel; b.segments = 2; bpy.ops.object.modifier_apply(modifier='b'); return o

FLOOR = -.055; S = .8
crate = prop('wooden_crate_02', (0, 0), 3600)
rear = put(copy(crate), (.0, .62, FLOOR), math.radians(90 + 1.5), .52) # a small one: the trader's feet stand behind it
front = put(crate, (0, -.46, FLOOR), math.radians(90 - 2), S)
lid = coords(front.data)[:, 2].max()
basket = put(prop('wicker_basket_02', (1, 0), 3800), (.2, -1.1, .195), .5, 1.0)
jug = put(prop('jug_01', (0, 1), 1500), (-.12, -.74, lid), 2.4, .85)

# A wool blanket folded in four and again in two: one cloth going to and fro, the folds round.
def folded(wide, deep, thick, layers, n=7):
    line = []; h = thick / layers; rnd = np.random.default_rng(2)
    for l in range(layers):
        y0, y1 = (-deep / 2, deep / 2) if l % 2 == 0 else (deep / 2, -deep / 2); r = h / 2; s = 1 if y1 > y0 else -1; out = rnd.uniform(-.012, .008)
        for k in range(n): t = k / (n - 1); line.append((y0 + (y1 + s * out - y0) * t, h * (l + .5) + .004 * math.sin(t * 5 + l)))
        if l < layers - 1: line += [(y1 + s * out + s * r * math.sin(a), h * (l + .5) + r - r * math.cos(a)) for a in (.8, 1.57, 2.35)]
    w = 14; vs, fs, uv = [], [], []; far = np.concatenate([[0], np.cumsum(np.hypot(*np.diff(np.array(line), axis=0).T))]); t2 = h * .46
    for side in (1, -1):
        for j, (y, z) in enumerate(line):
            a, b = np.array(line[max(j - 1, 0)]), np.array(line[min(j + 1, len(line) - 1)]); t = (b - a) / np.linalg.norm(b - a)
            for i in range(w + 1): x = (i / w - .5) * wide; sag = -.006 * (abs(i / w - .5) * 2) ** 6; vs.append((x + .004 * math.sin(j * .7), y - t[1] * t2 * side, z + t[0] * t2 * side + sag * (z / thick)))
    row = w + 1; m = len(line) * row
    for j in range(len(line) - 1):
        for i in range(w):
            q = (j * row + i, j * row + i + 1, (j + 1) * row + i + 1, (j + 1) * row + i); c = [(.05 + (v % row) / w * wide * .55, .05 + far[v // row] * .55) for v in q]
            fs += [q, tuple(v + m for v in q[::-1])]; uv += [c, c[::-1]]
    edge = [(j * row, (j + 1) * row) for j in range(len(line) - 1)]
    for a, b in edge:
        for o, flip in ((0, False), (w, True)): q = (a + o, b + o, b + o + m, a + o + m); fs.append(q[::-1] if flip else q); uv.append([(.05 + .01 * (v >= m), .05 + far[(v % m) // row] * .55) for v in fs[-1]])
    for j, flip in ((0, True), (len(line) - 1, False)):
        for i in range(w): q = (j * row + i, j * row + i + 1, j * row + i + 1 + m, j * row + i + m); fs.append(q[::-1] if flip else q); uv.append([(.05 + (v % row) / w * wide * .55, .05 + far[j] * .55 + .01 * (v >= m)) for v in fs[-1]])
    return make('blanket', vs, fs, uv, 'blanket')
blanket = put(folded(.34, .27, .085, 5), (.02, -.24, lid + .002), .12)

# The steelyard: a rod with a pan on three cords at the thick end and a weight on the arm, laid down on the lid.
y = -.52; pan = put(lathe('pan', [(.0, .0), (.03, .0008), (.06, .004), (.085, .012), (.098, .022), (.1, .0235), (.099, .0245), (.096, .0235), (.083, .0135), (.058, .0055), (.03, .0022), (0, .0014)], BRASS), (.07, y, lid + .001), 0, 1)
beam = rod('beam', [(-.17, y + .1 - i * .004, lid + .007 + (i / 12) * .018) for i in range(1)] + [(-.17 + i * .034, y + .1 - i * .017, lid + .0065 + .0014 * i) for i in range(1, 13)], lambda t: .0045 + .0035 * t, BOARD, 10)
weight = put(lathe('weight', [(0, 0), (.016, 0), (.019, .004), (.0195, .02), (.016, .03), (.007, .034), (.005, .04), (.007, .044), (.004, .049), (0, .05)], IRON, 18), (-.1, y - .02, lid), 0, 1)
cords = [rod('cord', [Vector((.07 + .097 * math.cos(a), y + .097 * math.sin(a), lid + .025)).lerp(Vector((.2, y - .075, lid + .024)), t) + Vector((0, .012 * math.sin(t * 9 + a), .012 * math.sin(math.pi * t) - .022 * t * (1 - t))) for t in np.linspace(0, 1, 9)], .0012, BOARD, 5) for a in (.4, 2.5, 4.6)]

# The tally board stands on the front thwart against the stem, its face to whoever comes from the land.
W, H = .3, .48
board = slab('board', (W + .05, .016, H + .05), BOARD)
paper = make('paper', [((i / 8 - .5) * W, -.0095 - .0015 * math.sin(i * 1.1 + j * .6) - .004 * (j == 0) * (i in (0, 1)), (j / 8 - .5) * H) for j in range(9) for i in range(9)], [(j * 9 + i, j * 9 + i + 1, j * 9 + i + 10, j * 9 + i + 9) for j in range(8) for i in range(8)],
    [[at(PAPER, (v % 9) / 8, (v // 9) / 8) for v in (j * 9 + i, j * 9 + i + 1, j * 9 + i + 10, j * 9 + i + 9)] for j in range(8) for i in range(8)], 'trader')
nails = [put(lathe('nail', [(0, .003), (.003, .0025), (.005, 0)], IRON, 8), (x, -.0115, z), 0, 1, (math.radians(90), 0)) for x in (-W / 2 + .012, W / 2 - .012) for z in (-H / 2 + .012, H / 2 - .012)]
sign = put(join('sign', [board, paper] + nails), (-.17, -1.2, .195 + .26), math.radians(-6), 1, (math.radians(-14), 0))

# A pole at the stern with the bell on an iron arm and a strip of red cloth: by it one tells this boat from one's own across the beach.
pole = rod('pole', [(.3 + .004 * math.sin(i), 1.72, -.02 + i * .19) for i in range(11)], lambda t: .019 - .006 * t, BOARD, 10)
arm = rod('arm', [(.3, 1.72, 1.36), (.3, 1.64, 1.385), (.3, 1.56, 1.385), (.3, 1.525, 1.365)], .005, IRON)
bell = put(lathe('bell', [(.0, .098), (.012, .098), (.02, .094), (.028, .083), (.031, .06), (.035, .035), (.044, .012), (.054, .001), (.056, .0), (.052, .002), (.042, .013), (.032, .035), (.027, .06), (.02, .08), (0, .085)][::-1], BRASS), (.3, 1.525, 1.262))
clapper = put(lathe('clapper', [(0, 0), (.007, .003), (.009, .01), (.006, .018), (.002, .024), (.002, .08)], IRON, 10), (.303, 1.527, 1.255))
fx, fy = 26, 16; r2 = fx + 1
flag = make('flag', [(.3, 1.735 + i / fx * .62, 1.86 - j / fy * .3) for j in range(fy + 1) for i in range(r2)], [(j * r2 + i, j * r2 + i + 1, (j + 1) * r2 + i + 1, (j + 1) * r2 + i) for j in range(fy) for i in range(fx)],
    [[(.02 + (v // r2) / fy * .09, .1 + (v % r2) / fx * .3) for v in (j * r2 + i, j * r2 + i + 1, (j + 1) * r2 + i + 1, (j + 1) * r2 + i)] for j in range(fy) for i in range(fx)], 'blanket')
g = flag.vertex_groups.new(name='pin'); g.add([j * r2 for j in range(fy + 1)], 1, 'REPLACE'); k = flag.modifiers.new('c', 'CLOTH'); k.settings.vertex_group_mass = 'pin'; k.settings.quality = 8; k.settings.bending_stiffness = 1; k.settings.air_damping = 4; k.point_cache.frame_end = 110
breeze = link(bpy.data.objects.new('breeze', None)); only(breeze); breeze.location = (-1.6, .6, 1.4); breeze.rotation_euler = Vector((.75, 1, .1)).to_track_quat('Z', 'Y').to_euler(); bpy.ops.object.forcefield_toggle(); breeze.field.type = 'WIND'; breeze.field.strength = 650; breeze.field.noise = 1.5; breeze.field.seed = 4

# The tarpaulin falls over the rear crate.
bpy.ops.import_scene.fbx(filepath=f'{art}/Boat/boat.fbx'); hull = next(o for o in scene.objects if o.name == 'boat_LOD1'); hull.data.transform(hull.matrix_world); hull.parent = None; hull.matrix_world = Matrix()
for o in [o for o in scene.objects if o.name.startswith('boat_') and o is not hull]: bpy.data.objects.remove(o)
c = coords(rear.data); lo, hi = c.min(0), c.max(0); nx, ny = 40, 48; wx, wy = .62, .82
vs = [((i / nx - .5) * wx, .64 + (j / ny - .5) * wy, float(hi[2]) + .012) for j in range(ny + 1) for i in range(nx + 1)]; r = nx + 1
cloth = make('tarp', vs, [(j * r + i, j * r + i + 1, (j + 1) * r + i + 1, (j + 1) * r + i) for j in range(ny) for i in range(nx)], [[(.06 + (v % r) / nx * .4, .1 + (v // r) / ny * .52) for v in (j * r + i, j * r + i + 1, (j + 1) * r + i + 1, (j + 1) * r + i)] for j in range(ny) for i in range(nx)], 'tarp')
cloth.data.transform(Matrix.Translation((0, .62, 0)) @ Matrix.Rotation(.07, 4, 'Z') @ Matrix.Translation((0, -.62, 0)))
box = slab('box', (float(hi[0] - lo[0]), float(hi[1] - lo[1]), float(hi[2] - lo[2])), BOARD, .012); box.data.transform(Matrix.Translation(Vector((lo + hi) / 2)))
for o in (box, hull): only(o); o.modifiers.new('c', 'COLLISION'); o.collision.thickness_outer = .006; o.collision.cloth_friction = 70
k = cloth.modifiers.new('c', 'CLOTH'); k.settings.effector_weights.wind = 0; s = k.settings; s.quality = 10; s.mass = .45; s.tension_stiffness = s.compression_stiffness = 25; s.bending_stiffness = 2.2; s.air_damping = 2; k.collision_settings.distance_min = .005; k.collision_settings.collision_quality = 4; k.collision_settings.use_self_collision = True; k.collision_settings.self_distance_min = .004
k.point_cache.frame_end = 110
for f in range(1, 111): scene.frame_set(f)
only(cloth); bpy.ops.object.modifier_apply(modifier='c')
only(flag); bpy.ops.object.modifier_apply(modifier='c'); bpy.data.objects.remove(breeze); print('FLAG', coords(flag.data).min(0), coords(flag.data).max(0))
q = coords(cloth.data); print('TARP', q.min(0), q.max(0))
bpy.data.objects.remove(box)
def reduced(o, name, tris):
    c = copy(o); c.name = c.data.name = name; reduce(c, tris); only(c); bpy.ops.mesh.customdata_custom_splitnormals_clear()
    bpy.ops.object.shade_smooth_by_angle(angle=.7); bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT'); bpy.ops.mesh.delete_loose(); bpy.ops.object.mode_set(mode='OBJECT'); return c
cargo = join('trader_cargo_LOD0', [front, rear, basket, jug, blanket, pan, beam, weight, sign, cloth, pole, arm, bell, clapper] + cords)
levels = [cargo, reduced(cargo, 'trader_cargo_LOD1', 6500), reduced(cargo, 'trader_cargo_LOD2', 1300)]
flag.data.transform(Matrix.Translation((-.3, -1.72, 0))); flag.location = (.3, 1.72, 0); flag.name = flag.data.name = 'trader_flag' # by itself, its middle in the pole: the game swings it
bpy.ops.object.select_all(action='DESELECT')
for o in levels + [flag]: o.select_set(True)
print('TRADER', [(o.name, sum(len(p.vertices) - 2 for p in o.data.polygons), [m.name for m in o.data.materials]) for o in levels])
bpy.ops.export_scene.fbx(filepath=f'{art}/Places/trader_cargo.fbx', use_selection=True, object_types={'MESH'}, bake_space_transform=True, apply_scale_options='FBX_SCALE_UNITS', mesh_smooth_type='OFF', add_leaf_bones=False)

if len(args) > 2:
    for o in levels[1:]: o.hide_render = True
    def look(name, d, normal=None, mask=None, tint=(1, 1, 1)):
        m = mat(name); m.use_nodes = True; t = m.node_tree; b = next(x for x in t.nodes if x.type == 'BSDF_PRINCIPLED'); i = t.nodes.new('ShaderNodeTexImage'); i.image = bpy.data.images.load(d); t.links.new(i.outputs[0], b.inputs['Base Color'])
        if mask: k = t.nodes.new('ShaderNodeTexImage'); k.image = bpy.data.images.load(mask); k.image.colorspace_settings.name = 'Non-Color'; s = t.nodes.new('ShaderNodeSeparateColor'); t.links.new(k.outputs[0], s.inputs[0]); t.links.new(s.outputs[0], b.inputs['Metallic']); v = t.nodes.new('ShaderNodeMath'); v.operation = 'SUBTRACT'; v.inputs[0].default_value = 1; t.links.new(k.outputs[1], v.inputs[1]); t.links.new(v.outputs[0], b.inputs['Roughness'])
        else: b.inputs['Roughness'].default_value = .8
        if normal: k = t.nodes.new('ShaderNodeTexImage'); k.image = bpy.data.images.load(normal); k.image.colorspace_settings.name = 'Non-Color'; nm = t.nodes.new('ShaderNodeNormalMap'); t.links.new(k.outputs[0], nm.inputs[1]); t.links.new(nm.outputs[0], b.inputs['Normal'])
    P = f'{art}/Places/trader_'; look('trader', P + 'd.jpg', P + 'n.jpg', P + 'm.png'); C = f'{art}/Camp/'; look('tarp', C + 'tarp_d.jpg', C + 'tarp_n.jpg'); look('blanket', C + 'blanket_d.jpg', C + 'blanket_n.jpg')
    for m in hull.data.materials:
        if m.name.startswith(('boat', 'planks')): look(m.name, f'{art}/Places/planks_grey_d.jpg')
    w = bpy.data.worlds.new('w'); scene.world = w; w.use_nodes = True; w.node_tree.nodes['Background'].inputs[0].default_value = (.55, .65, .8, 1); w.node_tree.nodes['Background'].inputs[1].default_value = .7
    sun = link(bpy.data.objects.new('sun', bpy.data.lights.new('sun', 'SUN'))); sun.data.energy = 3.2; sun.rotation_euler = (.9, .2, -.7)
    cam = link(bpy.data.objects.new('cam', bpy.data.cameras.new('cam'))); scene.camera = cam; cam.data.lens = 30
    scene.render.engine = 'CYCLES'; scene.cycles.samples = 40; scene.render.resolution_x, scene.render.resolution_y = 1100, 760
    for i, (eye, to) in enumerate((((-1.0, -3.1, 1.5), (0, -.6, .1)), ((3.4, -1.9, 1.6), (0, .7, .7)))):
        cam.location = eye; cam.rotation_euler = (Vector(to) - Vector(eye)).to_track_quat('-Z', 'Y').to_euler(); scene.render.filepath = args[2].replace('.png', f'_{i}.png'); bpy.ops.render.render(write_still=True)
print('TRADER DONE')
