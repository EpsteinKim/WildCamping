"""Blender: the old reel and cork handle, and the cloth of the sleeve. The hands and sleeves are Tools/make_hands.sh; this goes when Angler holds the rods of make_rods.py.
blender --factory-startup -b -P Tools/make_hands.py -- <folder with Diffuse.jpg and nor_gl.jpg of terlenka> Assets/Art/Hands"""
import bpy, sys, os, math
import numpy as np
from mathutils import Vector, Matrix

cloth, out = (os.path.abspath(p) for p in sys.argv[sys.argv.index('--') + 1:][:2])
scene = bpy.context.scene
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

for o in list(bpy.data.objects): bpy.data.objects.remove(o)
for a, b in (('Diffuse', 'cloth_d'), ('nor_gl', 'cloth_n')): save(b, read(bpy.data.images.load(f'{cloth}/{a}.jpg'))[..., :3])

# Cork: pale brown grain with dark pits drawn out round the handle, and the joints between its rings.
def noise(n, w, seed): r = np.random.default_rng(seed).random((n, n), np.float32); r = np.tile(r, (2, 2)); r = blur(r, w)[n // 2:n // 2 + n, n // 2:n // 2 + n]; r -= r.mean(); return r / r.std()
fine, broad, pits = noise(1024, 2, 1), noise(1024, 14, 2), noise(1024, 3, 4) + .6 * noise(1024, 7, 5)
hole = ramp(pits, 1.75, 2.3); ring = np.exp(-(((np.arange(1024) * 8 / 1024) % 1 - .5) / .012) ** 2)[:, None] * np.ones((1, 1024), np.float32)
tone = np.array((.60, .42, .255))[None, None] * (1 + .07 * fine + .07 * broad)[..., None]; save('cork_d', tone * (1 - .62 * hole)[..., None] * (1 - .3 * ring)[..., None])
h = .012 * fine - .16 * hole - .05 * ring; k = np.stack([(np.roll(h, 1, 1) - np.roll(h, -1, 1)) * 6, (np.roll(h, 1, 0) - np.roll(h, -1, 0)) * 6, np.ones_like(h)], -1); save('cork_n', k / np.linalg.norm(k, axis=-1, keepdims=True) * .5 + .5)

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
cork = [lathe('c', [(.012, .005), (.012, .0125), (.015, .0138), (.03, .014), (.06, .0128), (.098, .0126), (.1, .011)], 'cork'), lathe('c', [(.222, .011), (.224, .0128), (.25, .0134), (.285, .0122), (.312, .0092), (.315, .006)], 'cork')]
dark = [lathe('d', rounded(-.004, .014, .0146, .004), 'rubber'), lathe('d', [(.099, .006), (.1, .0122), (.112, .0126), (.118, .0118), (.2, .0118), (.204, .0124), (.2235, .0124), (.2235, .006)], 'dark')] + [lathe('d', rounded(z, z + .0035, .0133, .0008), 'metal') for z in (.1, .2055, .2185)] + [lathe('d', [(.314, .0055), (.316, .0082), (.325, .0075), (.34, .006), (.341, .003)], 'dark')]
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
