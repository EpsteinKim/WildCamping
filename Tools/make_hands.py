"""Blender: first-person arms from a hand scan (sources in CREDITS.md), a jacket sleeve, and the reel and cork of the rod.
Game axes in Blender: fingers -Y, back of the hand +Z, wrist at the origin, elbow and shoulder along +Y.
blender --factory-startup -b -P Tools/make_hands.py -- <hand scan .glb> <folder with Diffuse.jpg and nor_gl.jpg of terlenka> Assets/Art/Hands"""
import bpy, sys, os, math
import numpy as np
from mathutils import Vector, Matrix

scan, cloth, out = (os.path.abspath(p) for p in sys.argv[sys.argv.index('--') + 1:][:3])
scene = bpy.context.scene
SCALE, FORE, UPPER = .19 / 661, .27, .3
# Joints in a 1500 pixel picture of the palm, 1000 scan units wide: base, two joints, tip.
WRIST = (672, 1055)
JOINTS = {'thumb': ((880, 945), (1003, 795), (1086, 663), (1200, 556)), 'index': ((812, 622), (882, 365), (906, 238), (918, 104)), 'middle': ((667, 640), (680, 350), (684, 203), (687, 66)),
          'ring': ((556, 660), (512, 420), (484, 279), (487, 147)), 'little': ((452, 700), (362, 525), (330, 448), (318, 340))}

def coords(o):
    a = np.empty(len(o.data.vertices) * 3, np.float32); o.data.vertices.foreach_get('co', a); return a.reshape(-1, 3)
def only(*os):
    bpy.ops.object.select_all(action='DESELECT'); [o.select_set(True) for o in os]; bpy.context.view_layer.objects.active = os[0]
def ramp(x, a, b): t = np.clip((x - a) / (b - a), 0, 1); return t * t * (3 - 2 * t)
def read(i): a = np.empty(len(i.pixels), np.float32); i.pixels.foreach_get(a); return a.reshape(i.size[1], i.size[0], 4)
def save(name, a, kind='JPEG'):
    h, w = a.shape[:2]; j = bpy.data.images.new('o', w, h, alpha=kind == 'PNG'); o = np.ones((h, w, 4), np.float32); o[..., :a.shape[2]] = np.clip(a, 0, 1)
    j.colorspace_settings.name = 'sRGB' if name[-2:] == '_d' else 'Non-Color'
    j.pixels.foreach_set(o.ravel()); j.file_format = kind; j.filepath_raw = f'{out}/{name}.' + ('png' if kind == 'PNG' else 'jpg'); j.save(quality=93) if kind == 'JPEG' else j.save()
def blur(a, r):
    for ax in (0, 1):
        c = np.cumsum(np.pad(a, [(r + 1, r) if k == ax else (0, 0) for k in range(a.ndim)], 'edge'), ax, dtype=np.float64)
        a = (np.take(c, range(2 * r + 1, c.shape[ax]), ax) - np.take(c, range(0, c.shape[ax] - 2 * r - 1), ax)) / (2 * r + 1)
    return a.astype(np.float32)
def export(name, objs):
    only(*objs); bpy.ops.export_scene.fbx(filepath=f'{out}/{name}.fbx', use_selection=True, object_types={'MESH', 'ARMATURE', 'EMPTY'}, apply_scale_options='FBX_SCALE_UNITS', mesh_smooth_type='OFF', add_leaf_bones=False, bake_anim=False, use_armature_deform_only=False)
    print('HANDS', name, [(o.name, sum(len(f.vertices) - 2 for f in o.data.polygons)) for o in objs if o.type == 'MESH'])
def material(name): return bpy.data.materials.get(name) or bpy.data.materials.new(name)
def mesh(name, v, f, mat, uv=None):
    m = bpy.data.meshes.new(name); m.from_pydata([tuple(map(float, x)) for x in v], [], f); m.materials.append(material(mat)); o = bpy.data.objects.new(name, m); scene.collection.objects.link(o)
    if uv is not None:
        l = m.uv_layers.new(name='UVMap'); l.data.foreach_set('uv', np.array([uv[i] for p in f for i in p], np.float32).ravel())
    m.polygons.foreach_set('use_smooth', [True] * len(f)); m.update(); return o
def grid(rings, sides):
    """Faces of a tube whose rings have one more vertex than sides, for the texture seam."""
    n = sides + 1; return [(r * n + s, r * n + s + 1, (r + 1) * n + s + 1, (r + 1) * n + s) for r in range(rings - 1) for s in range(sides)]

# ---- the scan, turned and scaled; joints at half depth under their pixels
for o in list(bpy.data.objects): bpy.data.objects.remove(o)
bpy.ops.import_scene.gltf(filepath=scan); hand = next(o for o in bpy.data.objects if o.type == 'MESH')
only(hand); bpy.ops.object.parent_clear(type='CLEAR_KEEP_TRANSFORM'); bpy.ops.object.transform_apply(); [bpy.data.objects.remove(o) for o in list(bpy.data.objects) if o != hand]
hand.data.transform(Matrix.Scale(1, 4)); p = coords(hand); middle = (p.min(0) + p.max(0)) / 2
bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT'); bpy.ops.mesh.remove_doubles(threshold=.01); bpy.ops.object.mode_set(mode='OBJECT')
def under(px, back=.5):
    x, z = middle[0] + (px[0] - 750) / 1.5, middle[2] - (px[1] - 750) / 1.5
    a = hand.ray_cast(Vector((x, middle[1] - 900, z)), Vector((0, 1, 0))); b = hand.ray_cast(Vector((x, middle[1] + 900, z)), Vector((0, -1, 0)))
    return np.array((x, a[1].y + (b[1].y - a[1].y) * back, z)), (b[1].y - a[1].y) / 2
at = {}
for n, pts in JOINTS.items():
    for k, q in enumerate(pts):
        inner = q if k < 3 else tuple(np.array(q) * .88 + np.array(pts[2]) * .12)  # a ray just inside the tip
        c, r = under(inner, .55 if k < 3 else .5); tip = under(inner)[0]
        if k == 3: c = tip + (tip - at[n, 2][0]) * .13
        at[n, k] = (c, r)
wrist = under(WRIST)[0]
turn = np.array(((1, 0, 0), (0, 0, -1), (0, 1, 0)), float) * SCALE  # x stays, up becomes -y, the back becomes +z
place = lambda q: turn @ (np.asarray(q) - wrist)
v = (coords(hand) - wrist) @ turn.T; hand.data.vertices.foreach_set('co', v.astype(np.float32).ravel()); hand.data.update(); hand.name = 'skin'
joints = {k: Vector(place(c)) for k, (c, r) in at.items()}
for n in JOINTS:
    q = [joints[n, k] for k in range(4)]
    print('JOINT', n, 'root', [round(x, 4) for x in (-q[0].x, q[0].z, -q[0].y)], 'lengths', [round((q[k + 1] - q[k]).length, 4) for k in range(3)], 'radius', [round(at[n, k][1] * SCALE, 4) for k in range(4)], 'aim', [round(x, 3) for x in (lambda d: (-d.x, d.z, -d.y))((q[1] - q[0]).normalized())])
hand.data.polygons.foreach_set('use_smooth', [True] * len(hand.data.polygons))

# ---- skin textures: the photo at twice its size, its own fine relief, pores, and shiny nails
i = next(i for i in bpy.data.images if i.size[0]); i.scale(2048, 2048); c = read(i)[..., :3].copy(); size = 2048
grey = c.mean(-1); used = blur((grey > .02).astype(np.float32), 8) > .5
flat = np.clip(grey[used].mean() / np.maximum(blur(grey, 130), .05), .6, 1.7) ** .45; d = c * flat[..., None]
d = np.clip(d * np.array((1.0, .99, .98)), 0, 1); sharp = blur(grey, 2); d = np.clip(d + (grey - sharp)[..., None] * .5, 0, 1); save('skin_d', d)
where = bpy.data.images.new('where', size, size, float_buffer=True); where.colorspace_settings.name = 'Non-Color'
m = material('skin'); m.use_nodes = True; t = m.node_tree; n = t.nodes.new('ShaderNodeTexImage'); n.image = where; t.nodes.active = n; g, e = t.nodes.new('ShaderNodeNewGeometry'), t.nodes.new('ShaderNodeEmission')
t.links.new(g.outputs['Position'], e.inputs[0]); t.links.new(e.outputs[0], next(x for x in t.nodes if x.type == 'OUTPUT_MATERIAL').inputs[0])
hand.data.materials.clear(); hand.data.materials.append(m)
scene.render.engine = 'CYCLES'; scene.cycles.samples = 1; only(hand); bpy.ops.object.bake(type='EMIT', margin=8); pos = read(where)[..., :3]
nails = np.zeros((size, size), np.float32)
for n in JOINTS:
    a, b = np.array(joints[n, 2]), np.array(joints[n, 3]); along = (b - a) / np.linalg.norm(b - a); up = np.array((0, 0, 1.)) if n != 'thumb' else np.array((.75, 0, .65)); up -= along * (up @ along); up /= np.linalg.norm(up); side = np.cross(along, up)
    L, r = np.linalg.norm(b - a), at[n, 3][1] * SCALE; q = pos - (a + along * L * .76); x, y, z = q @ side / (r * .62), q @ along / (L * .23), q @ up / r
    nails = np.maximum(nails, (1 - ramp(np.maximum(np.abs(x), np.abs(y)) ** 2 * .6 + (x * x + y * y) * .4, .75, 1.05)) * (z > .15) * (np.abs(z) < 2))
rng = np.random.default_rng(3); pores = blur(rng.random((size, size), np.float32), 1) - .5
h = (grey - blur(grey, 3)) * 1.1 + (blur(grey, 3) - blur(grey, 12)) * 1.0 + pores * .035
h = h * (1 - nails * .85); gx, gy = (np.roll(h, -1, 1) - np.roll(h, 1, 1)), (np.roll(h, -1, 0) - np.roll(h, 1, 0)); k = np.stack([-gx * 5, -gy * 5, np.ones_like(h)], -1); k /= np.linalg.norm(k, axis=-1, keepdims=True); save('skin_n', k * .5 + .5)
creases = np.clip((blur(grey, 10) - grey) * 6, 0, 1)
save('skin_m', np.stack([np.zeros_like(h), 1 - creases * .5, np.zeros_like(h), np.clip(.40 + pores * .25 + (grey - blur(grey, 10)) * .6 + nails * .3, 0, 1)], -1), 'PNG')
for a, b in (('Diffuse', 'cloth_d'), ('nor_gl', 'cloth_n')): save(b, read(bpy.data.images.load(f'{cloth}/{a}.jpg'))[..., :3])

# Cork: pale brown grain with dark pits drawn out round the handle, and the joints between its rings.
def noise(n, w, seed): r = np.random.default_rng(seed).random((n, n), np.float32); r = np.tile(r, (2, 2)); r = blur(r, w)[n // 2:n // 2 + n, n // 2:n // 2 + n]; r -= r.mean(); return r / r.std()
fine, broad, pits = noise(1024, 2, 1), noise(1024, 14, 2), noise(1024, 3, 4) + .6 * noise(1024, 7, 5)
hole = ramp(pits, 1.75, 2.3); ring = np.exp(-(((np.arange(1024) * 8 / 1024) % 1 - .5) / .012) ** 2)[:, None] * np.ones((1, 1024), np.float32)
tone = np.array((.60, .42, .255))[None, None] * (1 + .07 * fine + .07 * broad)[..., None]; save('cork_d', tone * (1 - .62 * hole)[..., None] * (1 - .3 * ring)[..., None])
h = .012 * fine - .16 * hole - .05 * ring; k = np.stack([(np.roll(h, 1, 1) - np.roll(h, -1, 1)) * 6, (np.roll(h, 1, 0) - np.roll(h, -1, 0)) * 6, np.ones_like(h)], -1); save('cork_n', k / np.linalg.norm(k, axis=-1, keepdims=True) * .5 + .5)

# ---- sleeve: a tube from the shoulder to the cuff, with folds that gather above the cuff and at the elbow
def sleeve():
    rings, sides = 190, 80; L = FORE + UPPER; hem = .012; v, uv = [], []
    ys = np.concatenate([np.linspace(L, hem, rings - 34), hem - .004 * np.sin(np.linspace(.2, math.pi / 2, 4)), np.linspace(hem - .002, hem + .05, 30)])
    back = np.arange(rings) >= rings - 30
    for k, y in enumerate(ys):
        for s in range(sides + 1):
            a = s / sides * 2 * math.pi; ca, sa = math.cos(a), math.sin(a); pa = np.array((ca, sa)) * 1.3
            r = np.interp(y, (0, .03, .1, .2, .27, .34, .57), (.039, .041, .046, .053, .055, .057, .064))
            wide, thick = 1.06, .92
            # Folds run round the arm, broken up and slanted; deepest behind the cuff and on both sides of the elbow.
            deep = .0042 * math.exp(-((y - .085) / .04) ** 2) + .0042 * math.exp(-((y - .27) / .06) ** 2) + .0011
            some = lambda x: float(ramp(np.array(math.sin(x)), -.35, .75)); w = 1.25 * math.sin(y * 150 + 2.9 * math.sin(a + .6) + 1.1 * math.sin(2 * a + y * 33)) * some(a + y * 41 + .8 * math.sin(y * 90)) + .9 * math.sin(y * 118 - 3.3 * math.sin(a - 1.2) + y * y * 60) * some(a * 2 - y * 57 + 2.2) + .6 * math.sin(y * 70 + 2 * a) * some(a - y * 23 + 4) + .25 * math.sin(3 * a + y * 60)
            w = 1 - abs(w) ** .8 * .9 if w < 0 else 1 + w * .25  # creases sharper than the bulges between them
            calm = ramp(np.array(y), hem + .028, hem + .05)  # the sewn hem is stiff
            r += deep * (w - .7) * float(calm)
            if y < hem + .0285 and not back[k]: r += .0014 * float(ramp(np.array(y), hem + .0285, hem + .0255)); r -= .0011 * math.exp(-((y - hem - .022) / .0012) ** 2)  # a doubled hem and its seam
            if back[k]: r -= .0035
            v.append((ca * r * wide, y, sa * r * thick)); uv.append((s / sides * 3, y * 9))
    o = mesh('sleeve', v, [f[::-1] for f in grid(rings, sides)], 'sleeve', uv); return o
coat = sleeve()

# ---- bones and weights
def rig(side):
    a = bpy.data.objects.new('arm', bpy.data.armatures.new('arm')); scene.collection.objects.link(a); only(a); bpy.ops.object.mode_set(mode='EDIT'); e = a.data.edit_bones
    def bone(n, f, t, parent): b = e.new(n); b.head, b.tail, b.parent = f, t, parent; return b
    up = bone('upper', (0, FORE + UPPER, 0), (0, FORE, 0), None); fore = bone('fore', (0, FORE, 0), (0, 0, 0), up); palm = bone('hand', (0, 0, 0), joints['middle', 0], fore)
    for n in JOINTS:
        last = palm
        for k in range(3): last = bone(f'{n}_{k + 1}', joints[n, k], joints[n, k + 1], last)
        bone(f'{n}_tip', joints[n, 3], joints[n, 3] * 1.05 - joints[n, 2] * .05, last).use_deform = False
    bpy.ops.object.mode_set(mode='OBJECT'); return a
arm = rig(1)
v = coords(hand); near = np.abs(v[:, 0]) < .02; print('PALM', [(z, round(float(v[near & (np.abs(v[:, 1] + z) < .006), 2].min()), 4)) for z in (.03, .05, .07, .085)])
only(hand, arm); bpy.context.view_layer.objects.active = arm; arm.data.bones['upper'].use_deform = False; bpy.ops.object.parent_set(type='ARMATURE_AUTO'); arm.data.bones['upper'].use_deform = True
print('HEAT', len(hand.vertex_groups), sum(1 for x in hand.data.vertices if not x.groups))
v = coords(hand); names = [g.name for g in hand.vertex_groups]; W = np.zeros((len(v), len(names)))
for x in hand.data.vertices:
    for g in x.groups: W[x.index, g.group] = g.weight
# The wrist bends over a short stretch, and nothing past it belongs to the forearm.
f, q = names.index('fore'), names.index('hand'); t = ramp(v[:, 1], -.012, .022); W[:, f] = 0; rest = W.sum(1, keepdims=True); W = W / np.maximum(rest, 1e-6); W[rest[:, 0] < 1e-6, q] = 1; W *= (1 - t)[:, None]; W[:, f] = t
edges = np.empty(len(hand.data.edges) * 2, np.int32); hand.data.edges.foreach_get('vertices', edges); ea, eb = edges.reshape(-1, 2).T
for _ in range(3):  # soften the steps between bones
    s, c = W.copy(), np.ones(len(v)); np.add.at(s, ea, W[eb]); np.add.at(s, eb, W[ea]); np.add.at(c, ea, 1); np.add.at(c, eb, 1); W = .5 * W + .5 * s / c[:, None]
keep = np.sort(W, 1)[:, -4][:, None]; W[W < np.maximum(keep, .01)] = 0; W /= W.sum(1, keepdims=True)
for k, n in enumerate(names):
    g = hand.vertex_groups[k]; g.remove(range(len(v)))
    for i in np.flatnonzero(W[:, k]): g.add([int(i)], float(W[i, k]), 'REPLACE')
y = coords(coat)[:, 1]; t = ramp(y, FORE - .055, FORE + .055); up, fo = coat.vertex_groups.new(name='upper'), coat.vertex_groups.new(name='fore')
for i in range(len(y)): up.add([i], float(t[i]), 'REPLACE'); fo.add([i], float(1 - t[i]), 'REPLACE')
coat.parent = arm; coat.modifiers.new('rig', 'ARMATURE').object = arm
hand.data.materials.clear(); hand.data.materials.append(material('skin'))
export('arm_R', [arm, hand, coat])
if os.environ.get('KEEP'): bpy.ops.wm.save_as_mainfile(filepath=f"{os.environ['KEEP']}/arm.blend")
# The left arm is the mirror image.
for o in (hand, coat): o.data.transform(Matrix.Scale(-1, 4, (1, 0, 0))); o.data.flip_normals()
only(arm); bpy.ops.object.mode_set(mode='EDIT')
for b in arm.data.edit_bones: b.use_connect = False
for b in arm.data.edit_bones: b.head, b.tail = Vector((-b.head.x, b.head.y, b.head.z)), Vector((-b.tail.x, b.tail.y, b.tail.z))
bpy.ops.object.mode_set(mode='OBJECT'); export('arm_L', [arm, hand, coat])

# ---- rod handle and reel, in the rod's own frame: tip towards -Y, reel below at -Z, metres
def lathe(name, prof, mat, sides=32, axis='y', at=(0, 0, 0)):
    """prof: (along, radius); along the rod, or along x for axis 'x'."""
    v, uv = [], []
    for l, r in prof:
        for s in range(sides + 1):
            a = s / sides * 2 * math.pi; q = (math.cos(a) * r, -l, math.sin(a) * r) if axis == 'y' else (l, math.cos(a) * r, math.sin(a) * r); v.append(np.add(q, at)); uv.append((s / sides * 1.4, l * 12))
    f = grid(len(prof), sides); return mesh(name, v, f if axis == 'x' else f, mat, uv)
def rounded(l0, l1, r, b=.002): return [(l0, r * .3), (l0, r - b), (l0 + b * .3, r - b * .3), (l0 + b, r), (l1 - b, r), (l1 - b * .3, r - b * .3), (l1, r - b), (l1, r * .3)]
def tube(name, pts, r, mat, sides=10):
    pts = [Vector(q) for q in pts]; v, uv = [], []; side = None
    for k, q in enumerate(pts):
        d = (pts[min(k + 1, len(pts) - 1)] - pts[max(k - 1, 0)]).normalized(); side = (side or (Vector((0, 0, 1)) if abs(d.z) < .9 else Vector((1, 0, 0)))); side = (side - d * side.dot(d)).normalized(); u = d.cross(side)
        for s in range(sides + 1): a = s / sides * 2 * math.pi; rr = r[k] if isinstance(r, (list, tuple)) else r; v.append(q + side * math.cos(a) * rr + u * math.sin(a) * rr); uv.append((s / sides, k * .2))
    return mesh(name, v, grid(len(pts), sides), mat, uv)
def join(name, parts, origin=(0, 0, 0)):
    only(*parts); bpy.ops.object.join() if len(parts) > 1 else None; o = bpy.context.object; bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT'); bpy.ops.mesh.normals_make_consistent(inside=False); bpy.ops.object.mode_set(mode='OBJECT')
    o.name = o.data.name = name; o.data.transform(Matrix.Translation(-Vector(origin))); o.location = origin
    o.data.set_sharp_from_angle(angle=math.radians(38)); return o
rings = lambda a, b, n: [(a + (b - a) * k / n, 0) for k in range(n + 1)]
cork = [lathe('c', [(-.055, .005), (-.055, .0125), (-.052, .0138), (-.02, .0142), (.04, .0128), (.098, .0126), (.1, .011)], 'cork'), lathe('c', [(.222, .011), (.224, .0128), (.25, .0134), (.285, .0122), (.312, .0092), (.315, .006)], 'cork')]
dark = [lathe('d', rounded(-.072, -.053, .0146, .004), 'rubber'), lathe('d', [(.099, .006), (.1, .0122), (.112, .0126), (.118, .0118), (.2, .0118), (.204, .0124), (.2235, .0124), (.2235, .006)], 'dark')] + [lathe('d', rounded(z, z + .0035, .0133, .0008), 'metal') for z in (.1, .2055, .2185)] + [lathe('d', [(.314, .0055), (.316, .0082), (.325, .0075), (.34, .006), (.341, .003)], 'dark')]
handle = join('handle', cork + dark)
X, Z = .155, -.083  # the reel's foot along the rod, and the height of its axis
P = lambda l, z, x=0: (x, -l, z)
foot = [tube('f', [P(.118, -.0125), P(.14, -.0135), P(.17, -.0135), P(.196, -.0125)], [.0022, .0034, .0034, .0022], 'dark'), tube('f', [P(X, -.012), P(X - .001, -.03), P(X - .004, -.045), P(X - .004, -.062)], [.0048, .0042, .0046, .008], 'dark', 14)]
body = [lathe('b', [(.12, .004), (.1215, .012), (.128, .0185), (.142, .0205), (.158, .0195), (.166, .0155), (.167, .008)], 'dark', 36, 'y', (0, 0, Z)), lathe('b', rounded(-.0235, .019, .0135, .003), 'dark', 32, 'x', (0, -.145, Z)), lathe('b', rounded(.018, .0215, .0105, .001), 'metal', 28, 'x', (0, -.145, Z))]
reel = join('reel', foot + body)
bail = [P(.187, Z + math.sin(a) * .0265, math.cos(a) * .0265) for a in ()]
arc = [(math.cos(a) * .029, -.19 - .034 * math.sin(a), Z + .004) for a in np.linspace(0, math.pi, 22)]
rotor = join('rotor', [lathe('r', [(.1675, .009), (.168, .0205), (.171, .0222), (.181, .0222), (.183, .0205), (.183, .012)], 'dark', 40, 'y', (0, 0, Z)), tube('r', [P(.175, Z, .022), P(.185, Z + .002, .0275), P(.193, Z + .004, .029)], [.005, .004, .0028], 'dark'), tube('r', [P(.175, Z, -.022), P(.185, Z + .002, -.0275), P(.193, Z + .004, -.029)], [.005, .004, .0028], 'dark'), tube('r', arc, .0011, 'metal')], (0, -.175, Z))
spool = join('spool', [lathe('s', [(.184, .008), (.184, .019), (.186, .0198), (.1875, .0185), (.1885, .0165)], 'metal', 40, 'y', (0, 0, Z)), lathe('s', [(.1885, .0168)] + [(.1885 + k * .00125, .0171 + (k % 2) * .0003) for k in range(1, 14)] + [(.206, .0168)], 'line', 40, 'y', (0, 0, Z)), lathe('s', [(.2055, .0165), (.207, .0195), (.209, .0198), (.2105, .0175), (.2105, .0115), (.212, .0112), (.2185, .0108), (.2195, .0095), (.2195, 0)], 'metal', 40, 'y', (0, 0, Z))], (0, 0, Z))
# The crank sits on the left of the angler; game x is -X here.
ax = .0235; crank = join('crank', [lathe('k', rounded(ax, ax + .008, .006, .001), 'metal', 20, 'x', (0, -.145, Z)), tube('k', [(ax + .007, -.145, Z), (ax + .011, -.145, Z - .012), (ax + .0125, -.145, Z - .03), (ax + .0125, -.145, Z - .046)], [.0042, .0034, .003, .004], 'metal', 12), lathe('k', [(ax + .011, .002), (ax + .015, .0042), (ax + .017, .0068), (ax + .023, .0092), (ax + .031, .0096), (ax + .038, .0082), (ax + .0405, .0055), (ax + .041, 0)], 'rubber', 24, 'x', (0, -.145, Z - .046))], (0, -.145, Z))
knob = bpy.data.objects.new('knob', None); scene.collection.objects.link(knob); knob.parent = crank; knob.location = (ax + .026, 0, -.046)
export('rod', [handle, reel, rotor, spool, crank, knob])
if os.environ.get('KEEP'): bpy.ops.wm.save_as_mainfile(filepath=f"{os.environ['KEEP']}/rod.blend")
