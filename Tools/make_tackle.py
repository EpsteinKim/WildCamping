"""Blender: the small tackle seen a hand from the eye: the spoon, the jointed wooden minnow, the dry fly, the float and the fly reel.
/Applications/Blender.app/Contents/MacOS/Blender -b --factory-startup -P Tools/make_tackle.py -- Assets/Art/Tackle
Measures are in Unity's axes and metres, each piece about its own origin, which is where the code holds it:
the spoon and the minnow have their nose at +z and the line ties on in front; the fly's hook eye is at the origin with the shank along -z;
the float's waterline is at y = 0; the fly reel turns about y, its foot towards +x where the rod is.
Every material slot is a name (steel, brass, feather, ...) that Angler gives its own paint at run time."""
import bpy, bmesh, sys, os, math
import numpy as np

out = os.path.abspath(sys.argv[sys.argv.index('--') + 1]); os.makedirs(out, exist_ok=True)
for o in list(bpy.data.objects): bpy.data.objects.remove(o)
rng = np.random.default_rng(5)
TAU = 2 * math.pi

class Solid:
    def __init__(s): s.v, s.f, s.m, s.mats, s.uv = [], [], [], [], []
    def slot(s, name):
        if name not in s.mats: s.mats.append(name)
        return s.mats.index(name)
    def loft(s, rings, mat, caps=True, paint=None, loop=False):
        """Closed rings of equal size joined one to the next, and with `loop` the last to the first (a ring of a lathe), else capped.
        `paint(centre)` may name another material face by face."""
        n, c, base = len(rings), len(rings[0]), len(s.v)
        for r in rings: s.v += [(-p[0], -p[2], p[1]) for p in r]  # Unity's axes into Blender's, as make_boat.py
        along = [0]  # texture: u round the ring, v along the length, as make_hands.py lays the cork
        for a, b in zip(rings, rings[1:] + rings[:1]): along.append(along[-1] + np.linalg.norm(np.mean(b, 0) - np.mean(a, 0)))
        def put(face, cap=False, last=False):
            centre = np.mean([rings[q // c][q % c] for q in face], 0)
            s.f.append([base + q for q in face]); s.m.append(s.slot(paint(centre) if paint else mat))
            ks = [q % c for q in face]; seam = 0 in ks and c - 1 in ks
            if cap: s.uv.append([(rings[q // c][q % c][0] * 12, rings[q // c][q % c][1] * 12) for q in face]); return
            s.uv.append([((c if seam and q % c == 0 else q % c) / c * 1.4, along[n if last and q // c == 0 else q // c] * 12) for q in face])
        for i in range(n if loop else n - 1):
            for k in range(c): j = (k + 1) % c; i1 = (i + 1) % n; put((i * c + k, i * c + j, i1 * c + j, i1 * c + k), last=i == n - 1)
        if caps and not loop:
            for i in (0, n - 1): put(tuple(i * c + k for k in range(c)), True)
    def tube(s, points, radii, mat, sides=8, paint=None, caps=True):
        pts = [np.array(p, float) for p in points]; rings = []; side = None
        for i, p in enumerate(pts):
            d = pts[min(i + 1, len(pts) - 1)] - pts[max(i - 1, 0)]; d /= np.linalg.norm(d)
            if side is None: side = np.cross(d, (0, 1, 0) if abs(d[1]) < .9 else (1, 0, 0))
            side = side - d * side.dot(d); side /= np.linalg.norm(side); up = np.cross(side, d); r = radii(i / (len(pts) - 1)) if callable(radii) else radii
            rx, ry = r if hasattr(r, '__len__') else (r, r)
            rings.append([p + side * math.cos(q) * rx + up * math.sin(q) * ry for q in np.arange(sides) * TAU / sides])
        s.loft(rings, mat, caps, paint)
    def lathe(s, profile, mat, sides=32, axis=1, at=(0, 0, 0), paint=None, loop=False):
        """profile: (along, radius) about axis 0 x, 1 y or 2 z; with `loop` a closed section, which leaves the middle open."""
        def ring(l, r):
            out = []
            for q in np.arange(sides) * TAU / sides:
                p = [0., 0., 0.]; p[axis] = l; p[(axis + 1) % 3] = math.cos(q) * r; p[(axis + 2) % 3] = math.sin(q) * r; out.append(np.add(p, at))
            return out
        s.loft([ring(l, max(r, 1e-5)) for l, r in profile], mat, True, paint, loop)
    def ring(s, centre, normal, radius, wire, mat, turns=1, rise=0, sides=6, steps=24):
        """A wire ring; with turns > 1 and some rise, a split ring."""
        n = np.array(normal, float); n /= np.linalg.norm(n); a = np.cross(n, (0, 1, 0) if abs(n[1]) < .9 else (1, 0, 0)); a /= np.linalg.norm(a); b = np.cross(n, a)
        k = int(steps * turns); pts = [np.add(centre, a * math.cos(t) * radius + b * math.sin(t) * radius + n * rise * t / TAU) for t in np.linspace(0, TAU * turns, k + 1)]
        s.tube(pts, wire, mat, sides)
    def done(s, name, smooth=40):
        m = bpy.data.meshes.new(name); m.from_pydata([tuple(map(float, v)) for v in s.v], [], s.f)
        m.uv_layers.new(name='UVMap').data.foreach_set('uv', np.array([c for f in s.uv for c in f], np.float32).ravel())
        for x in s.mats: m.materials.append(bpy.data.materials.get(x) or bpy.data.materials.new(x))
        m.polygons.foreach_set('material_index', s.m); m.update()
        b = bmesh.new(); b.from_mesh(m); bmesh.ops.remove_doubles(b, verts=b.verts, dist=1e-7); bmesh.ops.recalc_face_normals(b, faces=b.faces); b.to_mesh(m); b.free()
        o = bpy.data.objects.new(name, m); bpy.context.scene.collection.objects.link(o)
        bpy.ops.object.select_all(action='DESELECT'); o.select_set(True); bpy.context.view_layer.objects.active = o
        bpy.ops.object.shade_smooth_by_angle(angle=math.radians(smooth)); return o

def hook(s, size, eye_at=(0, 0, 0), turn=0, up=-1, wire=None, eye=True, gape=.36, leg=.42):
    """A hook with an eye at `eye_at`, shank along -z, the bend and point towards `up` (-1 down) turned `turn` degrees about z."""
    w = wire or size * .045; c, sn = math.cos(math.radians(turn)), math.sin(math.radians(turn))
    def P(x, y, z): y *= -up; return np.add(eye_at, (x * c - y * sn, x * sn + y * c, z))
    gape = size * gape
    path = [P(0, 0, -size * i / 6) for i in range(7)]
    path += [P(0, -gape / 2 * (1 - math.cos(a)), -size - gape / 2 * math.sin(a) * 1.15) for a in np.linspace(.3, math.pi, 9)]
    path += [P(0, -gape * (1 - .06 * t), -size + size * leg * t) for t in np.linspace(.1, 1, 5)]
    s.tube(path, lambda t: w * (1 if t < .78 else max(.25, (1 - t) / .22)), 'steel', 6)
    s.tube([P(0, -gape * .96, -size * .66), P(0, -gape * .8, -size * .74), P(0, -gape * .93, -size * .8)], lambda t: w * (.8 - .55 * t), 'steel', 5)  # the barb
    if eye: s.ring(P(0, size * .07, size * .02), P(1, 0, 0) - np.array(P(0, 0, 0)), size * .07, w * .8, 'steel', steps=14)

def plume(s, root, tip, wide, bow, n, bare=.12, quill=.00016, barb='wing', stem='wing'):
    """A feather from `root` to `tip`: a stem with single barbs along both sides, lying in the plane of the stem and z (or x, for one along z)."""
    root, tip = np.array(root, float), np.array(tip, float); way = tip - root; long = np.linalg.norm(way); way /= long
    side = np.array((0, 0, 1.)) if abs(way[2]) < .7 else np.array((1., 0, 0)); side -= way * side.dot(way); side /= np.linalg.norm(side); out = np.cross(way, side)
    at = lambda t: root + (tip - root) * t - side * bow * math.sin(math.pi * t) * (abs(way[2]) < .7)
    s.tube([at(t) for t in np.linspace(0, 1, 10)], lambda t: quill * (1 - .75 * t), stem, 5)
    prng = np.random.default_rng(n)
    for i in range(n):
        t = bare + (1 - bare) * i / (n - 1) * .97; w = wide * min(1, .55 + 2.2 * (t - bare)) * (1 - max(0, (t - .55) / .45) ** 2 * .75)
        for k in (-1, 1):
            r = w * prng.uniform(.86, 1.06); lean = .75 + .5 * t; p = at(t)
            pts = [p, p + side * k * r * .55 + way * r * .5 * lean + out * r * .06, p + side * k * r + way * r * 1.15 * lean + out * r * .22]
            broad = lambda q: (1 - bare) * long / n * .6 * (1 - .7 * q)
            s.tube(pts, (lambda q: (broad(q), quill * .22)) if abs(way[2]) > .7 else (lambda q: (quill * .22, broad(q))), barb, 4)

def treble(s, size, top):
    """Three hooks on one shank hanging from a ring at `top`, bends below."""
    for i in range(3): hook(s, size, top, i * 120, -1, eye=i == 0)

def export(objs):
    bpy.ops.object.select_all(action='DESELECT')
    for o in objs: o.select_set(True)
    for o in objs: print('TACKLE', o.name, sum(len(p.vertices) - 2 for p in o.data.polygons), [round(x * 1000, 1) for x in o.dimensions], 'mm', list(o.data.materials.keys()))
    bpy.ops.export_scene.fbx(filepath=f'{out}/tackle.fbx', use_selection=True, object_types={'MESH'}, bake_space_transform=True, apply_scale_options='FBX_SCALE_UNITS', mesh_smooth_type='OFF', add_leaf_bones=False)

made = []

# ---------------------------------------------------------------- the spoon: a cupped, polished blade 55 mm, split rings at both ends and a treble
s = Solid(); L = .055
def blade(t, x):
    """Height of the polished face at t (0 nose to 1 tail) and x (-1 to 1 across): hollow upwards, with a little twist of the leaf."""
    return (x * x - 1) * .07 * L * math.sin(math.pi * t) + .03 * L * math.sin(TAU * t) + .02 * L * x * math.sin(math.pi * t)
rings = []
for t in np.linspace(0, 1, 40):
    wide = (.17 * max(0, math.sin(math.pi * t ** 1.3 * .97 + .03)) ** .7 + .018) * L; z = L / 2 - t * L
    top = [(x * wide, blade(t, x), z) for x in np.linspace(-1, 1, 25)]
    under = [(x * wide, blade(t, x) - .0007 - .0005 * (1 - x * x), z) for x in np.linspace(1, -1, 25)]
    rings.append(top + under[1:-1])
s.loft(rings, 'brass')
stripe = []  # a red stripe painted in the hollow, a hair above the metal
for t in np.linspace((L / 2 - .015) / L, (L / 2 + .009) / L, 16):
    z = L / 2 - t * L; w = .0026 * max(.04, 1 - ((z - .003) / .012) ** 2); wide = (.17 * max(0, math.sin(math.pi * t ** 1.3 * .97 + .03)) ** .7 + .018) * L
    stripe.append([(x, blade(t, x / wide) + .00012, z) for x in np.linspace(-w, w, 7)] + [(x, blade(t, x / wide) + .00004, z) for x in np.linspace(w, -w, 7)[1:-1]])
s.loft(stripe, 'red')
s.slot('nickel')
s.ring((0, .0004, L / 2 + .0028), (1, 0, 0), .0034, .00042, 'steel', turns=1.85, rise=.0007)
s.ring((0, .0006, -L / 2 - .0028), (1, 0, 0), .0034, .00042, 'steel', turns=1.85, rise=.0007)
treble(s, .011, (0, .0006, -L / 2 - .0062))
o = s.done('spoon', 30)
names = o.data.materials.keys()  # the back of the blade, every face looking down, is plain nickel
for p in o.data.polygons:
    if names[p.material_index] == 'brass' and p.normal.z < -.3: p.material_index = names.index('nickel')
made.append(o)

# ---------------------------------------------------------------- the wooden minnow: 70 mm in two pieces joined by screw eyes, a clear lip, painted eyes and two trebles
s = Solid(); N = .036
def height(t): return .0068 * max(0, math.sin(math.pi * min(1, t ** .78))) ** .55 + .0004
def width(t): return height(t) * (.62 - .2 * t)
def paint(p):
    t = (N - p[2]) / (2 * N); h = height(min(max(t, 0), 1)); y = p[1] / max(h, 1e-4)
    if .14 < t < .18 and -.5 < y < .45: return 'gill'
    return 'back' if y > .38 else 'belly' if y < -.45 else 'flank'
def piece(t0, t1):
    rings = []
    for t in np.linspace(t0, t1, 18):
        z, h, w = N - t * 2 * N, height(t), width(t)
        rings.append([(math.cos(q) * w * (1 - .12 * math.sin(q)), math.sin(q) * h, z) for q in np.arange(20) * TAU / 20])
    s.loft(rings, 'flank', paint=paint)
piece(.005, .5); piece(.53, .995)
# the tail fin, flat
s.tube([(0, 0, -N + .0005), (0, 0, -N - .006)], lambda t: (.0004, .0018 + .0034 * t), 'back', 8)
for side in (-1, 1):
    x = side * (width(.1) - .0002)
    s.lathe([(0, .0026), (.0004, .0026), (.0006, .0024)], 'eyewhite', 16, 0, (x, .0012, N - .0075)) if side > 0 else s.lathe([(0, .0026), (-.0004, .0026), (-.0006, .0024)], 'eyewhite', 16, 0, (x, .0012, N - .0075))
    s.lathe([(0, .0014), (side * .0007, .0013), (side * .00085, .0008)], 'pupil', 12, 0, (x + side * .00035, .0012, N - .0075))
# the lip: a rounded clear plate sloping down from the chin
lip = []
for k, a in enumerate(np.linspace(0, 1, 10)):
    z, y = N - .0015 + a * .011 * math.cos(math.radians(38)), -.0035 - a * .011 * math.sin(math.radians(38))
    w = .0056 * math.sqrt(max(0, 1 - (a / 1.02) ** 4)) + .0012
    lip.append([(x, y + .0004 * (1 - (x / w) ** 2), z) for x in np.linspace(-w, w, 9)] + [(x, y - .0006, z) for x in np.linspace(w, -w, 9)[1:-1]])
s.loft(lip, 'lip')
s.ring((0, -.0047, N + .0045), (1, 0, 0), .0016, .00035, 'steel')  # where the line ties on, through the lip
# the joint: two screw eyes linked
s.ring((0, 0, N - .5 * 2 * N - .0003), (0, 1, 0), .0016, .00032, 'steel'); s.ring((0, 0, N - .53 * 2 * N + .0003), (1, 0, 0), .0016, .00032, 'steel')
for t, z in ((.35, 0), (.97, 1)):
    zz = N - t * 2 * N; top = (0, -height(t) - .0021 if z == 0 else -.0002, zz if z == 0 else -N - .0017)
    s.ring((0, top[1] + .0017, top[2]), (1, 0, 0) if z == 0 else (0, 1, 0), .0014, .0003, 'steel')
    treble(s, .0085, top)
made.append(s.done('minnow', 35))

# ---------------------------------------------------------------- the dry fly on a size 14 hook: tail, ribbed body, wings standing up, a full hackle
s = Solid(); H = .011
hook(s, H, (0, 0, 0), up=-1, wire=.00028)
for i in range(7):  # tail fibres
    q = (i - 3) * .09; s.tube([(0, .0001, -H + .0008), (math.sin(q) * .009, .0013 + .0002 * (i % 2), -H - .0085 * math.cos(q))], lambda t: .00011 * (1 - .8 * t), 'feather', 4)
body = [(0, .0004 + .0001 * t, -H + .0006 + t * .0074) for t in np.linspace(0, 1, 14)]
s.tube(body, lambda t: .00045 + .0005 * math.sin(math.pi * min(1, t * .9 + .1)) ** .6, 'feather', 10)
s.tube([(math.cos(a) * .0009, .0004 + math.sin(a) * .0009, -H + .0016 + a / TAU * .0013) for a in np.linspace(0, TAU * 4.2, 90)], .0001, 'rib', 4, caps=True)
s.tube([(0, .0004, -.0019), (0, .0004, -.0004)], .0007, 'rib', 8)  # the thread head
for side in (-1, 1): plume(s, (side * .0005, .0010, -.0034), (side * .0034, .0104, -.0046), .0021, .0009, 26)  # wings: two slips of a white feather, split
for i in range(44):  # hackle: fibres all round, a little back and staggered
    a = i * TAU / 44 + rng.normal(0, .05); r = .0058 + rng.normal(0, .0006); z0 = -.0024 + (i % 3) * .00045
    d = np.array((math.cos(a), math.sin(a), -.12)); s.tube([(0, .0004, z0), np.add((0, .0004, z0), d * r)], lambda t: .00009 * (1 - .85 * t), 'feather', 3)
made.append(s.done('fly', 60))

# ---------------------------------------------------------------- the float: a pear of balsa on a keel, a black waist ring, fluorescent top, banded antenna and a luminous tip
s = Solid()
def float_paint(p):
    y = p[1]
    if y < -.051: return 'stem'
    if -.0035 < y < .0005: return 'band'
    if .071 < y < .079: return 'white'
    if y > .1: return 'tip'
    return 'white' if y < -.0035 else 'bright'
prof = [(-.078, 0), (-.0782, .0012), (-.075, .0016), (-.056, .0018), (-.052, .0024)]
prof += [(-.0495 + k * .0019, .025 * math.sin(math.pi * min(1, (k * .0019 + .0005) / .087) ** .62) ** .7 + .0016) for k in range(1, 47)]
prof += [(.040, .0102), (.0425, .0068), (.044, .0057)] + [(y, .0055) for y in (.05, .06, .07, .071, .079, .08, .09, .1)] + [(.103, .0059), (.118, .0058), (.121, .0046), (.1225, .0022), (.1228, 0)]  # rings at every change of paint
s.lathe(prof, 'white', 28, 1, paint=float_paint)
s.ring((0, -.0805, 0), (1, 0, 0), .0018, .0004, 'steel')  # the eye the line runs through
made.append(s.done('float', 50))

# ---------------------------------------------------------------- the fly reel: 76 mm, a dark frame with its foot; and what turns in it: a ported spool of yellow line, its rim and handle
s = Solid(); R, W = .038, .013  # radius and half width
s.lathe([(W, 0), (W, R - .001), (W - .0006, R), (W - .0016, R), (W - .0022, R - .001), (W - .0022, 0)], 'frame', 48, 1)  # back plate
for a in (.6, 2.4, 4.2):  # pillars of the cage
    if abs(math.cos(a) - 1) < .2: continue
    s.tube([(math.cos(a) * (R - .002), W - .002, math.sin(a) * (R - .002)), (math.cos(a) * (R - .002), -W + .0018, math.sin(a) * (R - .002))], .0016, 'frame', 8)
s.tube([(R - .002, W - .006, 0), (R + .0055, W - .006, 0)], (.0035, .0045), 'frame', 8)  # the stem
s.tube([(R + .006, W - .006, .022), (R + .0064, W - .006, 0), (R + .006, W - .006, -.022)], (.0012, .0045), 'frame', 8)  # the foot in the rod's seat
made.append(s.done('flyreel', 40))
s = Solid()
s.lathe([(-W, .0045), (-W, .0105), (-W + .0014, .011), (-W + .0014, .0045)], 'frame', 32, 1, loop=True)  # front hub
s.lathe([(-W, R - .0055), (-W, R - .0005), (-W + .0006, R), (-W + .0016, R), (-W + .0016, R - .0055)], 'frame', 48, 1, loop=True)  # front rim
for i in range(5):  # spokes between, leaving the ports open
    a = i * TAU / 5 + .3; s.tube([(math.cos(a) * .0102, -W + .0007, math.sin(a) * .0102), (math.cos(a) * (R - .005), -W + .0007, math.sin(a) * (R - .005))], (.0035, .0007), 'frame', 6)
s.lathe([(-W + .0016, 0), (-W + .0016, .0085), (W - .0022, .0085), (W - .0022, 0)], 'frame', 24, 1)  # arbor
s.lathe([(-W + .0019, .0086)] + [(-W + .0019 + k * .0012, .0305 + .0004 * (k % 2)) for k in range(1, 18)] + [(W - .0026, .0086)], 'line', 48, 1)
s.lathe([(-W - .0012, 0), (-W - .0012, .0034), (-W, .0045), (-W, 0)], 'steel', 20, 1)  # the cap over the axle
s.tube([(.026, -W, 0), (.026, -W - .006, 0), (.026, -W - .0175, 0)], lambda t: .0022 + .0018 * (t > .3), 'grip', 12)  # the handle
made.append(s.done('flyspool', 40))

# ---------------------------------------------------------------- rod guides, in the frame of the blank: the blank runs along +z through the origin's
# line of feet, the guide hangs below (-y) from feet at y = 0, which the code puts on the underside of the blank.
# Sizes are for a ring of 10 mm; the code scales each guide to its place. Wraps are one unit cylinder, scaled about the blank.
def guide_ring(s, ri, H, z=0, legs=True):
    """A ring with a hard insert, its centre H below the feet, on an A of two legs to flat feet along the blank."""
    s.lathe([(z - .0012, ri + .0002), (z - .0012, ri + .0011), (z + .0012, ri + .0011), (z + .0012, ri + .0002), (z, ri - .0001)], 'insert', 32, 2, (0, -H, 0), loop=True)
    s.lathe([(z - .0008, ri + .0011), (z - .0008, ri + .0018), (z + .0008, ri + .0018), (z + .0008, ri + .0011)], 'frame', 32, 2, (0, -H, 0), loop=True)
    if not legs: return
    top = -H + ri + .0016
    for side in (-1, 1):
        s.tube([(0, top, z + side * .0004), (0, top * .45, z + side * .005), (0, -.0004, z + side * .0085)], .00055, 'frame', 6)
        s.tube([(0, -.0004, z + side * .0082), (0, -.0003, z + side * .0135)], (.0011, .00035), 'frame', 6)  # the foot, flat on the blank
s = Solid(); guide_ring(s, .005, .0115); made.append(s.done('guide', 40))
s = Solid()  # the snake guides of a fly rod: one wire twisted into a loop
pts = []
for u in np.linspace(0, 1, 40):
    a = math.pi * u; pts.append((.0032 * math.sin(2 * a) * .9, -.0085 * math.sin(a) ** .8, -.0095 * math.cos(a)))
s.tube([(0, -.0003, -.0135)] + pts + [(0, -.0003, .0135)], .00045, 'snake', 6)
made.append(s.done('snake', 50))
s = Solid()  # the tip top: a small ring on a tube over the end of the blank
guide_ring(s, .0015, .0028, legs=False)
s.tube([(0, .0012, -.009), (0, .0012, -.0004), (0, -.0004, .0002)], lambda t: .0019 - .0005 * t, 'frame', 10)
s.tube([(0, .0001, 0), (0, -.0012, 0)], .0006, 'frame', 6)
made.append(s.done('tiptop', 40))
s = Solid()  # a thread wrap: radius 1, from z -0.5 to 0.5; the ends taper onto the blank
s.lathe([(-.5, .98), (-.47, 1.0), (.47, 1.0), (.5, .98)], 'wrap', 16, 2)
made.append(s.done('wrap', 50))

# ---------------------------------------------------------------- the fly rod's own butt, in the rod's frame (z from the butt towards the tip, the reel below):
# a cap, an up-locking reel seat of walnut between metal hoods under the fly reel, a full-wells cork grip, a winding check.
s = Solid()
s.lathe([(-.004, 0), (-.004, .009), (-.0025, .0118), (.006, .0122), (.006, 0)], 'frame', 32, 2)
s.lathe([(.006, 0), (.006, .0098), (.058, .0098), (.058, 0)], 'wood', 32, 2)
s.lathe([(.005, .0099), (.0055, .0122), (.016, .0122), (.019, .0099)], 'frame', 32, 2, loop=True)  # the fixed hood
s.lathe([(.044, .0099), (.047, .0122), (.056, .0122), (.0565, .0099)], 'frame', 32, 2, loop=True)  # the sliding hood
for z in (.057, .0605):  # two locking rings, knurled
    s.lathe([(z, .0098)] + [(z + .0005 + k * .00025, .0128 + .0003 * (k % 2)) for k in range(12)] + [(z + .0035, .0098)], 'frame', 40, 2, loop=True)
prof = [(.064, .0098), (.0645, .0112)] + [(z, .0112 + .0024 * math.sin(math.pi * min(1, (z - .064) / .06)) ** 2 * (z < .12) + (.0026 * math.sin(math.pi * (z - .12) / .13) if z >= .12 else 0) - .001 * max(0, (z - .22) / .03)) for z in np.linspace(.07, .248, 40)] + [(.2495, .0092), (.25, .006)]
s.lathe(prof, 'cork', 40, 2)
s.lathe([(.249, .006), (.249, .0088), (.255, .0084), (.256, .006)], 'steel', 32, 2, loop=True)
made.append(s.done('flygrip', 40))

# ---------------------------------------------------------------- the float rig's hook, size 8, as Tube.Hook has it: eye at the origin, shank along -z, point up
s = Solid(); hook(s, .012, up=1, wire=.00042, gape=.56, leg=.28); made.append(s.done('baithook', 60))

# ---------------------------------------------------------------- a worm 68 mm long, as TackleBuilder had it: ringed, darker on the back, the paler saddle a third along
s = Solid()
def worm_at(t): return np.array((math.sin(t * 7) * .008, .0024 + .0006 * math.sin(t * 11), (t - .5) * .068))
def worm_r(t):
    r = .0023 * max(0, math.sin(math.pi * min(max(t, .015), .985))) ** .32
    r *= 1 + .06 * abs(math.sin(t * math.pi * 52))  # the rings
    return r * (1.12 if .24 < t < .36 else 1) * (1 - .12 * max(0, (t - .8) / .2))
ts = np.linspace(0, 1, 260)
rings = []
for k, t in enumerate(ts):
    p = worm_at(t); d = worm_at(min(1, t + .004)) - worm_at(max(0, t - .004)); d /= np.linalg.norm(d)
    side = np.cross(d, (0, 1, 0)); side /= np.linalg.norm(side); up = np.cross(side, d); r = worm_r(t)
    rings.append([p + side * math.cos(q) * r * 1.05 + up * math.sin(q) * r * (.9 if t > .8 else 1) for q in np.arange(14) * TAU / 14])
def worm_paint(p):
    t = p[2] / .068 + .5
    if .24 < t < .36: return 'worm_saddle'
    return 'worm' if p[1] > worm_at(min(max(t, 0), 1))[1] - .0006 else 'worm_belly'
s.loft(rings, 'worm', paint=worm_paint)
made.append(s.done('worm', 60))

# ---------------------------------------------------------------- the boat's anchor: a river stone of some 12 kg in a sling of rope, bands crossed under it and knotted on top
# round an eye the anchor rope is tied to. It lies on the bed: the origin is under the stone; the rope goes through the eye 0.21 m above it (Anchoring.Tie).
s = Solid(); RX, RY, RZ = .15, .07, .1
def stone_r(d):
    """Distance from the stone's middle to its skin along the unit direction d: a flattened, slightly lumpy pebble."""
    e = (abs(d[0] / RX) ** 2.6 + abs(d[1] / RY) ** 2.6 + abs(d[2] / RZ) ** 2.6) ** (-1 / 2.6)
    return e * (1 + .05 * math.sin(3 * d[0] + 1.3) * math.cos(4 * d[2] + .4) + .03 * math.sin(7 * d[1] + 5 * d[0]))
middle = np.array((0, RY, 0))
rings = []
for lat in np.linspace(-math.pi / 2 + .02, math.pi / 2 - .02, 22):
    ring = []
    for lon in np.arange(36) * TAU / 36:
        d = np.array((math.cos(lat) * math.cos(lon), math.sin(lat), math.cos(lat) * math.sin(lon)))
        ring.append(middle + d * stone_r(d))
    rings.append(ring)
s.loft(rings, 'anchor_stone')
for plane in ((1, 0), (0, 1)):  # the two bands of the sling, a little sunk into the stone where they bear
    band = []
    for a in np.linspace(0, TAU, 49)[:-1]:
        d = np.array((math.sin(a) * plane[0], math.cos(a), math.sin(a) * plane[1])); band.append(middle + d * (stone_r(d) + .004))
    s.tube(band + band[:1], .0075, 'anchor_rope', 8)
top = middle + np.array((0, stone_r(np.array((0, 1, 0))) + .012, 0))
s.lathe([(-.016, .001), (-.012, .014), (0, .019), (.012, .014), (.016, .001)], 'anchor_rope', 16, 1, tuple(top))  # the knot
s.ring(tuple(top + np.array((0, .045, 0))), (0, 0, 1), .033, .008, 'anchor_rope', steps=28)  # the eye
made.append(s.done('anchorstone', 50))

# ---------------------------------------------------------------- the ledger: a pear lead of 25 g on a swivel (origin in its middle, the swivel up, towards the line),
# a forked hazel rest pushed into the bank (origin in the crotch of the fork, the shaft down 1 m), a glowing bead clipped to the rod tip (origin in its middle)
s = Solid()
s.lathe([(-.013, 0), (-.0125, .004), (-.009, .0085), (-.002, .0095), (.006, .007), (.011, .0035), (.0125, .0015), (.013, 0)], 'lead', 20, 1)
s.ring((0, .0155, 0), (1, 0, 0), .0025, .0005, 'steel', steps=14)
s.tube([(0, .018, 0), (0, .023, 0)], .0012, 'steel', 8)
s.ring((0, .0255, 0), (0, 0, 1), .0024, .0005, 'steel', steps=14)
made.append(s.done('sinker', 40))
s = Solid()
wob = lambda t: (math.sin(t * 9) * .004, 0, math.cos(t * 7) * .004)
s.tube([np.add((0, -1.0 + t * 0.985, 0), wob(t)) for t in np.linspace(0, 1, 16)], lambda t: .011 - .002 * t, 'hazel', 10)
for side in (-1, 1):
    s.tube([(0, -.015, 0), (side * .022, .02, 0), (side * .04, .065, .004)], lambda t: .0085 - .0035 * t, 'hazel', 8)
s.tube([(0, -1.02, 0), (0, -.97, 0)], .0115, 'hazel_cut', 10)  # the cut end, pale
made.append(s.done('rest', 40))
s = Solid()
s.lathe([(-.005, 0), (-.0045, .0022), (0, .0032), (.0045, .0022), (.005, 0)], 'glow', 16, 2)
s.ring((0, 0, -.006), (0, 0, 1), .0022, .0004, 'steel', steps=12)
made.append(s.done('bead', 50))

# ---------------------------------------------------------------- flies tied at camp, by size (Angler picks by the size chosen, and paints the feather the shade chosen):
# a small one dressed like a midge, slim with a sparse hackle and no wings; a large one like a mayfly, with long tails and tall wings. Their own numbers.
frng = np.random.default_rng(31)
def tied(name, tails, tail_long, body_r, hackle_n, hackle_r, wing_tall):
    s = Solid(); H = .011
    hook(s, H, (0, 0, 0), up=-1, wire=.00028)
    for i in range(tails):
        q = (i - (tails - 1) / 2) * (.16 if tails < 4 else .09)
        s.tube([(0, .0001, -H + .0008), (math.sin(q) * tail_long, .0013, -H - tail_long * math.cos(q))], lambda t: .00011 * (1 - .8 * t), 'feather', 4)
    body = [(0, .0004 + .0001 * t, -H + .0006 + t * .0074) for t in np.linspace(0, 1, 14)]
    s.tube(body, lambda t: body_r * (.5 + .5 * math.sin(math.pi * min(1, t * .9 + .1)) ** .6), 'feather', 10)
    s.tube([(math.cos(a) * body_r, .0004 + math.sin(a) * body_r, -H + .0016 + a / TAU * .0013) for a in np.linspace(0, TAU * 4.2, 90)], .0001, 'rib', 4, caps=True)
    s.tube([(0, .0004, -.0019), (0, .0004, -.0004)], .0007, 'rib', 8)
    if wing_tall > 0:
        for side in (-1, 1): plume(s, (side * .0005, .0010, -.0034), (side * .0028, wing_tall, -.0048), .0021, .0005, 30)
    for i in range(hackle_n):
        a = i * TAU / hackle_n + frng.normal(0, .05); r = hackle_r + frng.normal(0, .0005); z0 = -.0024 + (i % 3) * .00045
        d = np.array((math.cos(a), math.sin(a), -.12)); s.tube([(0, .0004, z0), np.add((0, .0004, z0), d * r)], lambda t: .00009 * (1 - .85 * t), 'feather', 3)
    made.append(s.done(name, 60))
tied('fly_small', 0, 0, .00075, 22, .0042, 0)
tied('fly_large', 3, .014, .00085, 48, .0066, .0125)

# ---------------------------------------------------------------- the feather that is wound into the hackle, 55 mm: the bare quill at the origin, the tip towards +z
s = Solid(); plume(s, (0, 0, 0), (0, 0, .055), .0075, 0, 44, .16, .0005, 'feather', 'quill'); made.append(s.done('hackle', 60))

# ---------------------------------------------------------------- the bobbin of the fly-tying thread: a turned wooden spool wound with dark thread (origin in its middle, its axis along y)
s = Solid()
s.lathe([(-.006, 0), (-.006, .0042), (-.0052, .0046), (-.0046, .0026), (.0046, .0026), (.0052, .0046), (.006, .0042), (.006, 0)], 'spool_wood', 24, 1)
s.lathe([(-.0045, .0026)] + [(-.0045 + k * .0009, .0036 + .00012 * (k % 2)) for k in range(1, 10)] + [(.0045, .0026)], 'thread', 32, 1)
made.append(s.done('bobbin', 40))

# ---------------------------------------------------------------- the nymph on a size 14 hook, as the dry fly's: a gold bead at the eye, a dubbed body tapering back,
# a dark wing case over the thorax, a few legs, short tails; and the indicator, a tuft of orange yarn on a little rubber ring (origin in its middle)
s = Solid(); H = .011
hook(s, H, (0, 0, 0), up=-1, wire=.00028)
s.lathe([(-.0021, .0001), (-.0019, .0011), (-.0011, .0018), (-.0003, .0011), (-.0001, .0001)], 'bead', 18, 2, (0, .0002, -.0004))
body = [(0, .0003, -H + .0004 + t * .0083) for t in np.linspace(0, 1, 16)]
s.tube(body, lambda t: .0005 + .0009 * t ** 1.3 + .00012 * math.sin(t * 40), 'feather', 10)
s.tube([(math.cos(a) * .0008, .0003 + math.sin(a) * .0008, -H + .0012 + a / TAU * .0012) for a in np.linspace(0, TAU * 4, 80)], .0001, 'rib', 4)
s.tube([(0, .0014, -.0062), (0, .0018, -.0042), (0, .0014, -.0026)], (.0013, .00035), 'rib', 8)  # the wing case
for side in (-1, 1):
    for k in range(2):
        z = -.0045 + k * .0012; s.tube([(side * .0008, -.0002, z), (side * .0028, -.0012, z - .0012), (side * .0034, -.0019, z - .0024)], lambda t: .00012 * (1 - .7 * t), 'feather', 3)
for i in range(3):
    q = (i - 1) * .3; s.tube([(0, .0003, -H + .0005), (math.sin(q) * .0035, .0006, -H - .0035)], lambda t: .0001 * (1 - .8 * t), 'feather', 3)
made.append(s.done('nymph', 50))
s = Solid()
yrng = np.random.default_rng(41)
for i in range(30):
    d = yrng.normal(0, 1, 3); d[1] = abs(d[1]) * 1.2; d /= np.linalg.norm(d)
    s.tube([(0, .002, 0), tuple(np.add((0, .002, 0), d * (.009 + yrng.normal(0, .0015))))], lambda t: .0011 * (1 - .5 * t), 'yarn', 5)
s.ring((0, .001, 0), (0, 1, 0), .0022, .0009, 'rubber', steps=16)
made.append(s.done('indicator', 50))

# ---------------------------------------------------------------- the landing net: a round hoop 50 cm across on a straight pole of 1.5 m with a cork grip,
# and a soft bag of knotted cord. Origin in the middle of the hoop, the hoop flat in x z; the pole leaves the yoke at -z bent 40 degrees up
# (as a net is held from a bank, the head then lies flat on the water); the end of the grip is at (0, 1.5 sin 40, -HR - 1.5 cos 40).
s = Solid(); HR = .25
s.ring((0, 0, 0), (0, 1, 0), HR, .008, 'netrim', steps=48, sides=8)  # bare aluminium: it catches the sky and reads on dark water and stones
up = np.array((0, math.sin(math.radians(40)), -math.cos(math.radians(40)))); yoke = np.array((0, 0, -HR))
s.tube([(0, 0, -HR + .03), yoke + (0, 0, -.025), yoke + up * .06], .011, 'netrim', 10)  # the yoke where hoop and pole meet, bent
s.tube([yoke + up * .05, yoke + up * 1.5], lambda t: .0115 + .0015 * t, 'netrim', 10)  # the same bare aluminium: a dark pole vanished under the water
s.tube([yoke + up * 1.27, yoke + up * 1.51], .0165, 'cork', 12)
made.append(s.done('net', 50))
# The bag apart, with the same origin, so that the code can let it hang deeper under a fish's weight: knotted pale cord, a diamond-ish mesh of
# 24 lines down and 8 round, a little thicker than real cord so that it reads at two metres against stones.
s = Solid()
def bag(a, t):  # a round the hoop, t from the rim (0) to the bottom (1): it sags back towards the pole a little
    r = HR * math.cos(t * math.pi / 2) ** .75
    return (math.cos(a) * r, -.42 * math.sin(t * math.pi / 2) - .012, math.sin(a) * r - .04 * t)
for k in range(24):
    a = k * TAU / 24; s.tube([bag(a + .08 * math.sin(t * 9), t) for t in np.linspace(0, .97, 14)], .0018, 'cord', 4)
for t in np.linspace(.1, .88, 8):
    s.tube([bag(a, t) for a in np.linspace(0, TAU, 49)], .0016, 'cord', 4, caps=False)
s.ring((0, -.004, 0), (0, 1, 0), HR, .0045, 'cord', steps=48, sides=6)  # the cord laced round the hoop
o = s.done('netbag', 100)
# Its cords' radius in the second UV (y 0), as make_dead_firs.py has it: Assets/Shaders/Twigs.hlsl (the Wet shader with _TWIGS) keeps them a pixel
# wide and lit as one, instead of breaking into dashes two metres off. The lace round the hoop is the thicker one.
thick = o.data.uv_layers.new(name='thick', do_init=False); vs = o.data.vertices
for poly in o.data.polygons:
    c = poly.center; r = .0045 if math.hypot(c.x, c.y) > HR - .012 and abs(c.z) < .012 else .0017
    for li in poly.loop_indices: thick.data[li].uv = (r, 0)
made.append(o)

export(made)
