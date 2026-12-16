"""Blender: the rowing boat and its oar, all made here. The planks use the hut's pictures (Assets/Art/Places/planks_*.jpg).
/Applications/Blender.app/Contents/MacOS/Blender -b --factory-startup -P Tools/make_boat.py -- Assets/Art/Boat
Measures are in Unity's axes: x right, y up from the waterline, z to the bow."""
import bpy, bmesh, sys, os, math
import numpy as np

out = os.path.abspath(sys.argv[sys.argv.index('--') + 1]); os.makedirs(out, exist_ok=True)
for o in list(bpy.data.objects): bpy.data.objects.remove(o)
rng = np.random.default_rng(8)
PLANK = [(i / 5 + .01, (i + 1) / 5 - .01) for i in range(5)]
STERN, BOW, STRAKES, SKIN = -1.9, 1.95, 6, .013

# ---------------------------------------------------------------- lines of the hull
def beam(z): return .68 * (1 - max(0, (z + .1) / 2.05) ** 2.4) if z > -.1 else .68 * (1 - .27 * ((-.1 - z) / 1.8) ** 2)
def sheer(z): return .32 + .17 * max(0, z / BOW) ** 2 + .07 * max(0, -z / 1.9) ** 2
def keel(z): return -.14 + .05 * max(0, -z / 1.9) ** 2 + (max(0, z - 1.15) / .8) ** 2.6 * .62
def skin(z, u, off=0):
    """The plank line at u, 0 keel to 1 sheer, moved outwards by `off`."""
    def at(u):
        b, k, h = beam(z) + .012, min(keel(z), sheer(z) - .02), sheer(z)
        a = u * math.pi / 2; return np.array([b * math.sin(a) ** .85, k + (h - k) * (1 - math.cos(a)) ** .92])
    p, q = at(u), at(min(1, u + .02)) - at(max(0, u - .02)); n = np.array([q[1], -q[0]]); n /= np.linalg.norm(n) + 1e-9
    return np.array([*(p + n * off), z])
def inside(z, y):
    """Half the width between the planks at a height."""
    lo, hi = 0, 1
    for _ in range(30): m = (lo + hi) / 2; lo, hi = (m, hi) if skin(z, m)[1] < y else (lo, m)
    return skin(z, lo, -SKIN)[0]

# ---------------------------------------------------------------- solids
class Solid:
    def __init__(s): s.v, s.f, s.uv, s.m, s.mats = [], [], [], [], []
    def slot(s, name):
        if name not in s.mats: s.mats.append(name)
        return s.mats.index(name)
    def loft(s, rings, mat, caps=True, plank=None, face=False):
        """Closed rings of equal size, joined one to the next. Grain runs from ring to ring."""
        n, c, base = len(rings), len(rings[0]), len(s.v); u0, u1 = plank or PLANK[rng.integers(5)]; v = rng.random(); m = s.slot(mat)
        for r in rings: s.v += [(-p[0], -p[2], p[1]) for p in r]
        along = [0]
        for a, b in zip(rings, rings[1:]): along.append(along[-1] + np.linalg.norm(np.mean(b, 0) - np.mean(a, 0)) / 2.2)
        edge = [0]
        for k in range(c): edge.append(edge[-1] + np.linalg.norm(np.subtract(rings[n // 2][(k + 1) % c], rings[n // 2][k])))
        wide = [u0 + (u1 - u0) * (1 - abs(2 * e / edge[-1] - 1)) for e in edge]
        for i in range(n - 1):
            for k in range(c):
                j = (k + 1) % c; s.f.append([base + q for q in (i * c + k, i * c + j, (i + 1) * c + j, (i + 1) * c + k)]); s.m.append(m)
                s.uv.append([(wide[k], v + along[i]), (wide[k + 1], v + along[i]), (wide[k + 1], v + along[i + 1]), (wide[k], v + along[i + 1])])
        if caps:
            for i in (0, n - 1): s.f.append([base + i * c + k for k in range(c)]); s.m.append(m); s.uv.append([(u0 + (u1 - u0) * (p[1] + .2) / .7, v + p[0] / 2.2) for p in rings[i]] if face else [(wide[k], v + .02 * (k % 2)) for k in range(c)])
    def board(s, a, b, across, thick, mat, rough=.002):
        a, b, w, t = (np.array(x, float) for x in (a, b, across, thick))
        s.loft([[e + w * i + t * j + rng.normal(0, rough, 3) for i, j in ((-.5, -.5), (.5, -.5), (.5, .5), (-.5, .5))] for e in (a, (a + b) / 2, b)], mat)
    def tube(s, points, radii, mat, sides=10, flat=None):
        pts = [np.array(p, float) for p in points]; rings = []; side = None
        for i, p in enumerate(pts):
            d = pts[min(i + 1, len(pts) - 1)] - pts[max(i - 1, 0)]; d /= np.linalg.norm(d)
            if side is None: side = np.cross(d, (0, 1, 0) if abs(d[1]) < .9 else (1, 0, 0))
            side = side - d * side.dot(d); side /= np.linalg.norm(side); up = np.cross(side, d); r = radii[i] if hasattr(radii, '__len__') else radii
            rx, ry = r if hasattr(r, '__len__') else (r, r)
            rings.append([p + side * math.cos(q) * rx + up * math.sin(q) * ry for q in np.arange(sides) * 2 * math.pi / sides])
        s.loft(rings, mat)
    def done(s, name, smooth=40):
        m = bpy.data.meshes.new(name); m.from_pydata([tuple(map(float, v)) for v in s.v], [], s.f)
        m.uv_layers.new(name='UVMap').data.foreach_set('uv', np.array([c for f in s.uv for c in f], np.float32).ravel())
        for x in s.mats: m.materials.append(bpy.data.materials.get(x) or bpy.data.materials.new(x))
        m.polygons.foreach_set('material_index', s.m); m.update()
        b = bmesh.new(); b.from_mesh(m); bmesh.ops.recalc_face_normals(b, faces=b.faces); b.to_mesh(m); b.free()
        o = bpy.data.objects.new(name, m); bpy.context.scene.collection.objects.link(o)
        bpy.ops.object.select_all(action='DESELECT'); o.select_set(True); bpy.context.view_layer.objects.active = o
        bpy.ops.object.shade_smooth_by_angle(angle=math.radians(smooth)); return o

def lod(o, name, faces):
    c = bpy.data.objects.new(name, o.data.copy()); bpy.context.scene.collection.objects.link(c); d = c.modifiers.new('d', 'DECIMATE'); d.ratio = min(1, faces / sum(len(p.vertices) - 2 for p in c.data.polygons))
    bpy.ops.object.select_all(action='DESELECT'); c.select_set(True); bpy.context.view_layer.objects.active = c; bpy.ops.object.modifier_apply(modifier='d'); return c

def export(name, obs):
    bpy.ops.object.select_all(action='DESELECT')
    for o in obs: o.select_set(True)
    print('BOAT', name, [(o.name, sum(len(p.vertices) - 2 for p in o.data.polygons), [round(x, 2) for x in o.dimensions]) for o in obs])
    bpy.ops.export_scene.fbx(filepath=f'{out}/{name}.fbx', use_selection=True, object_types={'MESH'}, bake_space_transform=True, apply_scale_options='FBX_SCALE_UNITS', mesh_smooth_type='OFF', add_leaf_bones=False)

# ---------------------------------------------------------------- the boat
b = Solid(); zs = np.concatenate([np.linspace(STERN, 1.1, 20), np.linspace(1.2, BOW - .015, 12)])
for s in (-1, 1):
    side = np.array([s, 1, 1])
    for i in range(STRAKES):
        u0, u1 = i / STRAKES - (.035 if i else 0), (i + 1) / STRAKES; rings = []  # the lap closes the seam
        for z in zs:
            # Each plank laps over the one below: its lower edge stands out by a plank's thickness.
            outer = [skin(z, u0 + (u1 - u0) * k / 3, SKIN * (1 - k / 3) if i else 0) for k in range(4)]; inner = [skin(z, u0 + (u1 - u0) * k / 3, SKIN * (1 - k / 3) * .15 * (i > 0) - SKIN) for k in (3, 2, 1, 0)]
            for p in outer + inner: p[0] = max(p[0], .004)
            rings.append([p * side for p in outer + inner])
        b.loft(rings, 'boat_paint', plank=PLANK[(i * 2 + (s > 0)) % 5])
    # Gunwale: a rail on either side of the top plank.
    rail = np.linspace(STERN - .02, BOW - .03, 26); path = [np.array([max(beam(z) + .008, .02), sheer(z) + .006, z]) for z in rail]
    rings = []
    for i, p in enumerate(path):
        d = path[min(i + 1, 25)] - path[max(i - 1, 0)]; d /= np.linalg.norm(d); w = np.array([d[2], 0, -d[0]]); w /= np.linalg.norm(w)
        rings.append([(p + w * x + np.array([0, y, 0])) * side for x, y in ((-.03, -.02), (.028, -.024), (.032, .008), (.024, .016), (-.026, .016), (-.03, .01))])
    b.loft(rings, 'boat_wood')
    for z in np.arange(-1.6, 1.5, .29):  # ribs
        us = np.linspace(.02, .97, 9); rings = []
        for u in us:
            p, q = skin(z, u, -SKIN), skin(z, u, -SKIN - .018); rings.append([np.array([c[0], c[1], z + w]) * side for c, w in ((p, -.013), (p, .013), (q, .011), (q, -.011))])
        b.loft(rings, 'boat_wood')
    # Where the oar lies: a block on the rail and an iron rowlock in it.
    x, y = beam(.4) + .004, sheer(.4) + .022; b.board((x * s, y + .012, .28), (x * s, y + .012, .52), (.062, 0, 0), (0, .03, 0), 'boat_wood')
    b.tube([(x * s, y + .02, .4), (x * s, y + .045, .4)], .009, 'boat_iron', 8)
    b.tube([(x * s, y + .045 + .042 - .042 * math.cos(a) + (.02 if abs(a) > 1.9 else 0), .4 + .038 * math.sin(a)) for a in np.linspace(-2.1, 2.1, 13)], .0065, 'boat_iron', 8)
b.loft([[(x, y, z) for x, y in ((-.016, -.185), (.016, -.185), (.016, keel(z) + .012), (-.016, keel(z) + .012))] for z in np.linspace(STERN, 1.12, 10)], 'boat_wood')  # keel, deeper aft where the bottom rises
b.tube([(0, keel(z) - .012, z + .012) for z in np.linspace(1.05, BOW - .02, 12)] + [(0, sheer(BOW) + .05, BOW + .02)], [(.02, .03)] * 13, 'boat_wood', 8)  # stem
lip = [skin(STERN, u) for u in np.linspace(0, 1, 10)]  # transom
ring = [np.array([p[0], p[1], 0]) for p in lip[::-1]] + [np.array([-p[0], p[1], 0]) for p in lip[1:]]
b.loft([[p + np.array([0, 0, z]) for p in ring] for z in (STERN - .012, STERN + .016)], 'boat_wood', face=True)
b.board((-.5, sheer(STERN) + .005, STERN), (.5, sheer(STERN) + .005, STERN), (0, 0, .045), (0, .03, 0), 'boat_wood')
FLOOR = -.065
for i in range(-2, 3):
    fits = [z for z in np.linspace(-1.75, 1.2, 60) if inside(z, FLOOR - .018) > abs(i) * .115 + .062]; b.board((i * .115, FLOOR - .009, fits[0]), (i * .115, FLOOR - .009, fits[-1]), (.105, 0, 0), (0, .018, 0), 'planks_grey')
for z, y, n in ((-1.5, .18, 3), (-.15, .18, 2), (1.1, .2, 2)):  # thwarts
    for k in range(n):
        zz = z + (k - (n - 1) / 2) * .135; w = min(inside(zz + e, y - .028) for e in (-.064, .064)) - .003; b.board((-w, y - .014, zz), (w, y - .014, zz), (0, 0, .128), (0, .028, 0), 'planks_warm')
    for s in (-1, 1): w0, w1 = (inside(z + e, y - .07) - .026 for e in (-.2, .2)); b.board((w0 * s, y - .045, z - .2), (w1 * s, y - .045, z + .2), (.024, 0, 0), (0, .034, 0), 'boat_wood')
b.tube([(0, FLOOR, -.15), (0, .155, -.15)], .022, 'boat_wood', 8)  # post under the middle thwart
coil = [(.02 + (.15 - .0005 * i) * math.cos(i * .42), FLOOR + .012 + .0011 * i, .72 + (.15 - .0005 * i) * math.sin(i * .42) * .8) for i in range(62)]
b.tube(coil + [(.1, .05, .95), (.03, .2, 1.28), (.02, .36, 1.6), (0, sheer(1.85) - .01, 1.86)], .0075, 'rope', 6)
b.tube([(.03 * math.cos(a), sheer(1.84) - .02 + .03 * math.sin(a), 1.87) for a in np.linspace(0, 6.1, 12)], .005, 'boat_iron', 6)
hull = b.done('boat_LOD0')

def shell(name, points, faces):
    m = bpy.data.meshes.new(name); m.from_pydata([(-p[0], -p[2], p[1]) for p in points], [], faces); m.uv_layers.new(name='UVMap'); o = bpy.data.objects.new(name, m); bpy.context.scene.collection.objects.link(o); return o
zl = np.linspace(STERN + .01, BOW - .05, 18)
solid = [(s * (beam(z) + .03), sheer(z) + .02, z) for z in zl[::3] for s in (-1, 1)] + [(s * beam(z) * .75, keel(z) + .1, z) for z in zl[:15:3] for s in (-1, 1)] + [(0, keel(z) - .03, z) for z in zl[:15:3]] + [(0, sheer(BOW), BOW + .03)]
col = shell('boat_COL', solid, []); k = bmesh.new(); k.from_mesh(col.data); bmesh.ops.convex_hull(k, input=k.verts); k.to_mesh(col.data); k.free()
# The lid that keeps the lake out: it spans the hull just under the rails and is never seen itself.
lid = shell('boat_LID', [(s * max(beam(z) - .002, .004), sheer(z) - .012, z) for z in zl for s in (-1, 1)], [(2 * i, 2 * i + 1, 2 * i + 3, 2 * i + 2) for i in range(17)])
if lid.data.polygons[0].normal.z < 0: lid.data.flip_normals()
export('boat', [hull, lod(hull, 'boat_LOD1', 3500), lod(hull, 'boat_LOD2', 600), col, lid])

# ---------------------------------------------------------------- the oar: origin where it lies in the rowlock, blade to +z and upright
o = Solid()
o.tube([(0, 0, z) for z in (-.64, -.632, -.5, -.49, -.3, 0, .6, 1.33, 1.48, 1.73)], [.013, .0165, .0165, .022, .0235, .0235, .021, .018, (.013, .017), (.006, .012)], 'boat_wood', 12)
o.tube([(0, 0, -.08), (0, 0, -.078), (0, 0, .078), (0, 0, .08)], [.024, .027, .027, .024], 'leather', 12)
half = lambda z: np.interp(z, (1.36, 1.48, 1.68, 1.96, 2), (.018, .052, .066, .064, .052))
o.loft([[np.array([x, y * half(z), z]) for x, y in ((.0055, -.92), (.0085, 0), (.0055, .92), (0, 1), (-.0055, .92), (-.0085, 0), (-.0055, -.92), (0, -1))] for z in np.linspace(1.36, 2, 12)], 'boat_paint')
oar = o.done('oar_LOD0'); export('oar', [oar, lod(oar, 'oar_LOD1', 160)])
for name, obs, at, to in (('boat', [hull], (-3.2, 3.6, -.5), (0, .1, .05)), ('oar', [oar], (-1.9, -.6, .8), (0, -.6, 0))):
    if '--look' not in sys.argv: break
    from mathutils import Vector
    import bpy as _b
    for x in bpy.data.objects: x.hide_render = x.type == 'MESH' and x not in obs
    cam = bpy.data.objects.new('c', bpy.data.cameras.new('c')); bpy.context.scene.collection.objects.link(cam); cam.location = at; cam.rotation_euler = (Vector(to) - Vector(at)).to_track_quat('-Z', 'Y').to_euler()
    sc = bpy.context.scene; sc.camera = cam; sc.render.engine = 'BLENDER_WORKBENCH'; sc.display.shading.show_cavity = True; sc.render.resolution_x, sc.render.resolution_y = 1400, 800; sc.render.filepath = sys.argv[sys.argv.index('--look') + 1] + f'/{name}.png'; bpy.ops.render.render(write_still=True)
print('BOAT DONE')
