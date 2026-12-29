"""Blender: the small tackle seen a hand from the eye: the spoon, the jointed wooden minnow, the dry fly, the float and the fly reel.
Tools/blender.sh --factory-startup -b -P Tools/make_tackle.py -- Assets/Art/Tackle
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

# Places in the picture of the flies (make_flyskin.py): plain white for bodies; a barb and a hair, each its own column, v from root to tip.
plain = lambda i, k, n, c: (.953 + .02 * k / c, .84 + .04 * i / n)
def barb(rnd): u = rnd.uniform(.02, .46); return lambda i, k, n, c: (u + .004 * k / c, .79 + .17 * i / (n - 1))
def strand(rnd): u = rnd.uniform(.912, .992); return lambda i, k, n, c: (u, .01 + .73 * i / (n - 1))
PLAIN = {'feather': plain, 'wing': plain, 'hair': plain}
Q = 1  # how much of a fly is made: 1 in the hand, less for the rod and the water (flies)
few = lambda n: max(2, round(n * Q))
class Solid:
    def __init__(s): s.v, s.f, s.m, s.mats, s.uv = [], [], [], [], []
    def slot(s, name):
        if name not in s.mats: s.mats.append(name)
        return s.mats.index(name)
    def loft(s, rings, mat, caps=True, paint=None, loop=False, lay=None):
        """Closed rings of equal size joined one to the next, and with `loop` the last to the first (a ring of a lathe), else capped.
        `paint(centre)` may name another material face by face. `lay` (ring, corner of n) gives the place in the picture."""
        n, c, base = len(rings), len(rings[0]), len(s.v)
        for r in rings: s.v += [(-p[0], -p[2], p[1]) for p in r]  # Unity's axes into Blender's, as make_boat.py
        along = [0]  # texture: u round the ring, v along the length, as make_hands.py lays the cork
        for a, b in zip(rings, rings[1:] + rings[:1]): along.append(along[-1] + np.linalg.norm(np.mean(b, 0) - np.mean(a, 0)))
        def put(face, cap=False, last=False):
            centre = np.mean([rings[q // c][q % c] for q in face], 0)
            s.f.append([base + q for q in face]); s.m.append(s.slot(paint(centre) if paint else mat))
            ks = [q % c for q in face]; seam = 0 in ks and c - 1 in ks
            if lay or mat in PLAIN: s.uv.append([(lay or PLAIN[mat])(q // c, c if seam and q % c == 0 else q % c, n, c) for q in face]); return
            if cap: s.uv.append([(rings[q // c][q % c][0] * 12, rings[q // c][q % c][1] * 12) for q in face]); return
            u, v = (1, 1 / .066) if mat == 'anchor_rope' else (1.4, 12)   # the camp's cord: one turn of its strands to the picture, as on the boat's painter
            s.uv.append([((c if seam and q % c == 0 else q % c) / c * u, along[n if last and q // c == 0 else q // c] * v) for q in face])
        for i in range(n if loop else n - 1):
            for k in range(c): j = (k + 1) % c; i1 = (i + 1) % n; put((i * c + k, i * c + j, i1 * c + j, i1 * c + k), last=i == n - 1)
        if caps and not loop:
            for i in (0, n - 1): put(tuple(i * c + k for k in range(c)), True)
    def tube(s, points, radii, mat, sides=8, paint=None, caps=True, lay=None):
        pts = [np.array(p, float) for p in points]; rings = []; side = None
        if Q < 1: sides = max(3, round(sides * .6)); pts = pts[::2] + pts[-1:] * (len(pts) % 2 == 0) if len(pts) > 5 else pts
        for i, p in enumerate(pts):
            d = pts[min(i + 1, len(pts) - 1)] - pts[max(i - 1, 0)]; d /= np.linalg.norm(d)
            if side is None: side = np.cross(d, (0, 1, 0) if abs(d[1]) < .9 else (1, 0, 0))
            side = side - d * side.dot(d); side /= np.linalg.norm(side); up = np.cross(side, d); r = radii(i / (len(pts) - 1)) if callable(radii) else radii
            rx, ry = r if hasattr(r, '__len__') else (r, r)
            rings.append([p + side * math.cos(q) * rx + up * math.sin(q) * ry for q in np.arange(sides) * TAU / sides])
        s.loft(rings, mat, caps, paint, lay=lay)
    def lathe(s, profile, mat, sides=32, axis=1, at=(0, 0, 0), paint=None, loop=False):
        """profile: (along, radius) about axis 0 x, 1 y or 2 z; with `loop` a closed section, which leaves the middle open."""
        def ring(l, r):
            out = []
            for q in np.arange(sides) * TAU / sides:
                p = [0., 0., 0.]; p[axis] = l; p[(axis + 1) % 3] = math.cos(q) * r; p[(axis + 2) % 3] = math.sin(q) * r; out.append(np.add(p, at))
            return out
        s.loft([ring(l, max(r, 1e-5)) for l, r in profile], mat, True, paint, loop)
    def card(s, points, mat, lay):
        """One sheet, seen from both sides: rows of points and `lay(across, along)`, both 0 to 1, for the picture."""
        base, h, w = len(s.v), len(points), len(points[0]); s.v += [(-p[0], -p[2], p[1]) for row in points for p in row]
        for i in range(h - 1):
            for k in range(w - 1):
                q = ((i, k), (i, k + 1), (i + 1, k + 1), (i + 1, k)); s.f.append([base + a * w + b for a, b in q]); s.m.append(s.slot(mat)); s.uv.append([lay(b / (w - 1), a / (h - 1)) for a, b in q])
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

def hook(s, size, eye_at=(0, 0, 0), turn=0, up=-1, wire=None, eye=True, gape=.36, leg=.42, bend=9, sides=6):
    """A hook with an eye at `eye_at`, shank along -z, the bend and point towards `up` (-1 down) turned `turn` degrees about z."""
    w = wire or size * .045; c, sn = math.cos(math.radians(turn)), math.sin(math.radians(turn))
    def P(x, y, z): y *= -up; return np.add(eye_at, (x * c - y * sn, x * sn + y * c, z))
    gape = size * gape
    path = [P(0, 0, -size * i / 6) for i in range(7)]
    path += [P(0, -gape / 2 * (1 - math.cos(a)), -size - gape / 2 * math.sin(a) * 1.15) for a in np.linspace(.3, math.pi, bend)]
    path += [P(0, -gape * (1 - .06 * t), -size + size * leg * t) for t in np.linspace(.1, 1, 5)]
    s.tube(path, lambda t: w * (1 if t < .78 else max(.08, ((1 - t) / .22) ** .7)), 'steel', sides)
    b = lambda y, z: P(0, -gape * y, -size * (1 - leg + z * leg / .42))  # so far behind the point
    s.tube([b(.97, .09), b(.89, .17), b(.79, .24)], lambda t: w * (.6 - .5 * t), 'steel', 5)  # the barb, a sliver cut up out of the wire, its tip away from the point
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

brng = np.random.default_rng(61)
def slip(s, root, tip, wide, aside, bow, cup, tile, narrow=.10, nx=5, nz=9, face=(1, 0, 0)):
    """A wing: the end of a real feather, gathered at the thread and opening. `aside` is the side it leans and bows to, `cup` how far its edges curl that way."""
    root, tip = np.array(root, float), np.array(tip, float); way = tip - root; way /= np.linalg.norm(way); face = np.array(face, float) * aside; face -= way * face.dot(way); face /= np.linalg.norm(face); across = np.cross(way, face)
    rows = []
    for t in np.linspace(0, 1, nz):
        o = narrow + (1 - narrow) * math.sin(math.pi / 2 * min(1, t * 1.9)) ** 1.2
        rows.append([root + (tip - root) * t + across * q * wide / 2 * o + face * (bow * math.sin(math.pi * t) + cup * q * q * o * (.4 + .6 * t) + .00012 * math.sin(q * 5 + t * 4)) for q in np.linspace(-1, 1, nx)])
    u0, u1, v0, v1 = tile; s.card(rows, 'wing', lambda a, b: (u0 + (u1 - u0) * a, v0 + (v1 - v0) * b))
BARRED, WHITE = (.004, .496, .02, .746), (.505, .87, .02, .746)

def fuzz(s, n, r, back, front, long, mat='feather', about=None, mid=lambda z: .0004):
    """Dubbing teased out: short fibres that lie back along the body, all round or `about` one side."""
    for i in range(few(n)):
        z = brng.uniform(back, front); a = brng.uniform(0, TAU) if about is None else brng.normal(*about); d = np.array((math.cos(a), math.sin(a), 0)); at = np.array((0, mid(z), z)) + d * r(z) * .85; l = long * brng.uniform(.5, 1.2); e = brng.uniform(.25, 1.0)
        s.tube([at, at + (d * math.sin(e) - np.array((0, 0, math.cos(e)))) * l], lambda t: .000045 / Q ** .5 * (1 - .6 * t), mat, 3, caps=False)
def coils(r, back, front, turns, thick):
    """The yarn or dubbed thread, turn beside turn: what makes the body, round and closed at its end."""
    return lambda z: r(z) * (1 - thick + thick * abs(math.sin(math.pi * turns * (z - back) / (front - back))) ** .6)
def taper(r, back, front, end=.3):
    """Closed to a point at the bend, thickest two thirds forward, drawn in under the head."""
    def f(z): t = min(1, max(0, (z - back) / (front - back))); return r * (min(1, t / .10) ** .5 * (1 - (1 - end) * max(0, 1 - t / .62) ** 1.4) * (1 - .35 * max(0, (t - .8) / .2) ** 2) + .06)
    return f
def dressed(s, r, back, front, turns, thick):
    c = coils(r, back, front, turns, thick); s.tube([(0, .0004, z) for z in np.linspace(back, front, turns * 5 + 1)], lambda t: c(back + (front - back) * t), 'feather', 10)
def stem(s, back, front, turns, r, mat='feather', thick=.00009):
    """The feather's own stem, wound over the body: the barbs rise from it."""
    s.tube([(math.cos(a) * r(z), .0004 + math.sin(a) * r(z), z) for a, z in zip(np.linspace(0, turns * TAU, turns * 12 + 1), np.linspace(back, front, turns * 12 + 1))], thick, mat, 4)
def export(objs):
    bpy.ops.object.select_all(action='DESELECT')
    for o in objs: o.select_set(True)
    for o in objs: print('TACKLE', o.name, sum(len(p.vertices) - 2 for p in o.data.polygons), [round(x * 1000, 1) for x in o.dimensions], 'mm', list(o.data.materials.keys()))
    bpy.ops.export_scene.fbx(filepath=f'{out}/tackle.fbx', use_selection=True, object_types={'MESH'}, bake_space_transform=True, apply_scale_options='FBX_SCALE_UNITS', mesh_smooth_type='OFF', add_leaf_bones=False)

made = []

# ---------------------------------------------------------------- the two lures, after photographs of a 7 cm balsa minnow and hammered spoons. They share one picture, lures_d/n/m.png, 512 x 512 at some 70 px/cm:
# the minnow's body unrolled in the upper half (nose left, belly at both edges), the spoon's two faces below it, the lip and a patch of bare wood to their right.
class Lure(Solid):
    def skin(s, rings, lay, mat='lure', ends=None):
        """Closed rings joined one to the next. lay(ring, column, first column of the face) says where in the picture; `ends` the same for a point of the two caps, None for no caps."""
        n, c, base = len(rings), len(rings[0]), len(s.v)
        for r in rings: s.v += [(-p[0], -p[2], p[1]) for p in r]
        for i in range(n - 1):
            for k in range(c):
                j = (k + 1) % c
                s.f.append([base + q for q in (i * c + k, i * c + j, (i + 1) * c + j, (i + 1) * c + k)]); s.m.append(s.slot(mat))
                s.uv.append([lay(i, k, k), lay(i, k + 1, k), lay(i + 1, k + 1, k), lay(i + 1, k, k)])
        for i in (0, n - 1) if ends else ():
            s.f.append([base + i * c + k for k in range(c)]); s.m.append(s.slot(mat)); s.uv.append([ends(p) for p in rings[i]])
    def treble(s, size, top, bend=6):
        """Three points bent from one shank that hangs by its eye at `top` and trails along -z."""
        w = .00012 + size * .022; at = lambda a, r, z: np.add(top, (math.sin(a) * r, -math.cos(a) * r, z)); gape = size * .46
        s.ring(np.add(top, (0, 0, -.0010)), (1, 0, 0), .0011, w * .85, 'steel', sides=5, steps=9)
        s.tube([at(0, 0, -z) for z in (.0019, .0026, size * .6, size * .84)], lambda t: w * (1.7 if t < .8 else 1.3), 'steel', 6)
        for a in np.arange(3) * TAU / 3:
            way = [at(a, 0, -size * .7)] + [at(a, gape / 2 * (1 - math.cos(q)) + w * .4, -size * .84 - gape * .56 * math.sin(q)) for q in np.linspace(.35, math.pi, bend)] + [at(a, gape * r + w * .4, -size * z) for r, z in ((1.0, .7), (.95, .52), (.9, .4))]
            s.tube(way, lambda t: w * (1 if t < .75 else max(.12, (1 - t) / .25)), 'steel', 5)
            s.tube([at(a, gape * .97, -size * .5), at(a, gape * .74, -size * .6)], lambda t: w * (.75 - .6 * t), 'steel', 4)  # the barb

ACROSS = 512
def noise(shape, cell, seed):
    """Smooth noise of -1 to 1, its lumps `cell` = (rows, columns) picture points large."""
    r = np.random.default_rng(seed); g = r.uniform(-1, 1, (int(shape[0] / cell[0]) + 3, int(shape[1] / cell[1]) + 3))
    y, x = np.arange(shape[0]) / cell[0], np.arange(shape[1]) / cell[1]; i, j = y.astype(int), x.astype(int); f = lambda t: t * t * (3 - 2 * t)
    a, b = f(y - i)[:, None], f(x - j)[None]; i, j = i[:, None], j[None]
    return (g[i, j] * (1 - a) + g[i + 1, j] * a) * (1 - b) + (g[i, j + 1] * (1 - a) + g[i + 1, j + 1] * a) * b
def step(a, b, x): t = np.clip((x - a) / (b - a), 0, 1); return t * t * (3 - 2 * t)
def over(under, colour, much): return under + (np.array(colour, float) - under) * np.asarray(much)[..., None]
def png(name, rgba):
    import zlib, struct
    rows = b''.join(b'\0' + r.tobytes() for r in (np.clip(rgba, 0, 1) * 255 + .5).astype(np.uint8))
    part = lambda k, d: struct.pack('>I', len(d)) + k + d + struct.pack('>I', zlib.crc32(k + d))
    open(f'{out}/{name}.png', 'wb').write(b'\x89PNG\r\n\x1a\n' + part(b'IHDR', struct.pack('>2I5B', rgba.shape[1], rgba.shape[0], 8, 6, 0, 0, 0)) + part(b'IDAT', zlib.compress(rows, 9)) + part(b'IEND', b''))
def bumps(h, mm):
    """Heights in mm to a normal picture; rows run down the picture, its green up. `mm` is the size of a point (rows, columns)."""
    dy, dx = np.gradient(h, *mm); n = np.stack([-dx, dy, np.ones_like(h)], -1); n /= np.linalg.norm(n, axis=-1, keepdims=True); return n * .5 + .5

# --- the wooden minnow, 70 mm in two pieces: a slim body, wire through it from the nose loop to the tail loop, a clear lip in a slot of the chin
N = .035
def tall(t): return .0059 * math.sin(math.pi * min(1, (t + .003) ** .62 * .985)) ** .62 + .0013 * t + .0002
def broad(t): return tall(t) * (.66 - .16 * t)
def high(t): return .0009 * math.sin(math.pi * t) - .0004  # the back a little arched
s = Lure(); COLS = 20
def piece(ts, cut):
    """`cut`(t): the share of its width left, a wedge at the joint."""
    rings = []
    for t in ts:
        less = cut(t); w, h = broad(t) * less, tall(t) * (1 - .5 * max(0, .72 - less)); q = -math.pi / 2 + np.arange(COLS) * TAU / COLS
        rings.append([(math.copysign(abs(math.cos(a)) ** .88, math.cos(a)) * w, high(t) + math.sin(a) * h, N - t * 2 * N) for a in q])
    s.skin(rings, lambda i, k, _: (ts[i], .5 + .5 * k / COLS), ends=lambda p: (.89 + p[0] * 13.6, .12 + p[1] * 13.6))
piece([0, .008, .02, .04, .07, .115, .18, .25, .33, .4, .44, .463, .476, .482], lambda t: 1 - .74 * max(0, (t - .425) / .057) ** 1.8)
piece([.528, .534, .547, .57, .62, .74, .81, .88, .94, .98, 1], lambda t: 1 - .74 * max(0, (.585 - t) / .057) ** 1.8)
ring = lambda y, z, r=.0015, normal=(1, 0, 0): s.ring((0, y, z), normal, r, .00034, 'steel', sides=5, steps=12)
ring(high(0), N + .0011)  # where the line ties on
ring(high(.5), N - .482 * 2 * N - .0009); ring(high(.5), N - .528 * 2 * N + .0009, normal=(0, 1, 0))  # the joint: two screw eyes linked
belly = high(.3) - tall(.3); ring(belly - .0005, N - .3 * 2 * N)
s.treble(.0118, (0, belly - .0014, N - .3 * 2 * N - .0002))
ring(high(1), -N - .0010); s.ring((0, high(1), -N - .0042), (0, 1, 0), .0021, .0003, 'steel', turns=1.8, rise=.0006, sides=5, steps=11)
s.treble(.0118, (0, high(1), -N - .0056))
LIP = 40; rings = []  # a thin plate, .8 mm, rounded in front, its edge the brightest of it
A_LIP = [0, .2, .4, .56, .7, .82, .91, .97, 1]
def wide_lip(a): return (.0036 + .0019 * math.sin(math.pi * min(1, a * 1.1) / 2)) * math.sqrt(max(.004, 1 - max(0, (a - .42) / .58) ** 2.3))
for a in A_LIP:
    z, y = N - .0052 + a * .0125 * math.cos(LIP * math.pi / 180), high(.05) - .0026 - a * .0125 * math.sin(LIP * math.pi / 180)
    w = wide_lip(a); cup = lambda x: .0007 * (x / .0055) ** 2
    xs = np.linspace(-1, 1, 7) * w
    rings.append([(x, y + cup(x) + .0004, z) for x in xs] + [(x, y + cup(x) - .0004, z) for x in xs[::-1]])
def lay_lip(i, k, first): x = rings[i][k % 14][0]; x += np.sign(round(x, 6)) * .0008 * (k % 14 > 6); return .885 + x * 13.6, .30 + A_LIP[i] * .17
s.skin(rings, lay_lip, 'lip', ends=lambda p: (.885 + p[0] * 13.6, (.31 if p[2] < N else .46) + p[1] * 5))
made.append(s.done('minnow', 40))

def minnow_paint():
    """256 rows from the back edge of the picture's upper half down: v = 1 at the top is the belly again."""
    H = 256; t = (np.arange(ACROSS) + .5) / ACROSS; a = 1 - (np.arange(H) + .5) / H; T, A = np.meshgrid(t, a); P = lambda cell, seed: noise((H, ACROSS), cell, seed)
    along = T * 70; girth = np.array([4.1 * (tall(x) + broad(x)) / 2 * 1530 for x in t])[None] / 1000  # mm round the body there
    girth = np.array([math.pi * (tall(x) + broad(x)) * 1000 for x in t])[None]; up = -np.cos(TAU * A)
    around = np.minimum(A, 1 - A) * girth  # mm from the belly line
    grain = P((2.2, 60), 1) * .6 + P((1.3, 26), 2) * .4; cloud = P((26, 40), 3); spray = P((1.2, 1.2), 4)
    b = up + cloud * .16 + spray * .10 + grain * .05
    dark, pale = step(-.05, .82, b), 1 - step(-.86, -.05, b)
    col = np.ones((H, ACROSS, 3)) * (.66, .60, .41); col = over(col, (.86, .82, .72), pale); col = over(col, (.13, .17, .12), dark)
    for k in range(8):  # parr marks, breathed on
        at = 17.5 + k * 6.6; d = np.hypot((along - at) / 1.7, (up - .12) / .62); col = over(col, (.22, .27, .22), .34 * (1 - step(.35, 1.15, d + spray * .12)))
    net = np.minimum(np.abs(np.sin(math.pi * (along + around) / 1.05)), np.abs(np.sin(math.pi * (along - around) / 1.05)))  # sprayed through a net, as such scales are
    scales = (1 - step(.10, .42, net)) * step(-.75, -.2, up) * (1 - .55 * step(.5, .95, up)) * step(.13, .22, T) * np.clip(.6 + .5 * cloud + .3 * spray, .1, 1)
    col = over(col, (.20, .22, .15), scales * .34); col *= (1 + grain * .05)[..., None]
    eye = np.arccos(-.22) / TAU; d = np.hypot(along - 7.6, (np.minimum(A, 1 - A) - eye) * girth)
    throat = np.hypot((along - 9.5) / 8.5, (up + .80) / .34); col = over(col, (.66, .27, .10), .6 * (1 - step(.1, 1.1, throat + spray * .16 + cloud * .2)))
    gill = np.hypot(along - 9.2, (np.minimum(A, 1 - A) - eye + .035) * girth); arc = (1 - step(.1, 1.5, np.abs(gill - 5.4) + spray * .2)) * step(8.6, 12.4, along) * step(-.75, -.1, up) * (1 - step(.3, .8, up)); col = over(col, (.17, .13, .08), arc * .5)
    col = over(col, (.05, .05, .04), 1 - step(1.95, 2.2, d)); col = over(col, (.80, .58, .13), 1 - step(1.7, 1.9, d)); col = over(col, (.03, .03, .03), 1 - step(1.0, 1.15, d))
    # Wear: chips down to the white ground and the wood where hooks knock, at the joint, the nose and the lip's slot; arcs the hooks have drawn.
    near = np.exp(-((along - 21) ** 2 + around ** 2) / 18) + np.exp(-((along - 27.5) ** 2 / 9 + (around - 3.2) ** 2 / 5)) * .9 + np.exp(-(along - 33.2) ** 2 / .6) * .8 + np.exp(-(along - 37.5) ** 2 / .6) * .8 + np.exp(-(along / 1.1) ** 2) + np.exp(-((along - 69) / 1.6) ** 2) * .9
    lump = P((5, 6), 5) * .6 + P((2.2, 2.6), 6) * .4; chip = lump * .62 + near * .78; wood, ground = step(.80, .84, chip), step(.71, .75, chip)
    col = over(col, (.80, .77, .70), ground); col = over(col, (.60, .45, .28), wood); col *= (1 + wood * grain * .15)[..., None]
    r = np.random.default_rng(8); cut = np.zeros_like(T); rr = np.hypot(along - 21, around); bearing = np.arctan2(around, along - 21)
    for k in range(13):
        m, l, side = r.uniform(.15, .95), r.uniform(.12, .35), r.integers(2); cut = np.maximum(cut, (1 - step(.07, .17, np.abs(rr - r.uniform(7.6, 10.2)))) * (np.abs(bearing - m) < l) * ((A > .5) == side) * r.uniform(.4, 1))
    col = over(col, (.78, .74, .64), cut * .55)
    h = -.05 * ground - .06 * wood - .02 * cut + grain * .0012; smooth = .80 + cloud * .04 + grain * .03 - scales * .02; smooth = np.where(ground > .5, .35, smooth); smooth = np.where(wood > .5, .22, smooth) - cut * .2
    return col, bumps(h, (30 / H, 70 / ACROSS)), np.zeros_like(T), smooth

# --- the spoon: a cupped blade 55 mm of hammered metal, brass outside with one half under red lacquer, nickelled in the hollow, a hole and a split ring at each end
L = .055; HOLE = L / 2 - .0034
def blade(t, x):
    """Height of the hollow's face at t (0 nose to 1 tail) and x (-1 to 1 across): hollow upwards, with a little twist of the leaf."""
    return (x * x - 1) * .07 * L * math.sin(math.pi * t) + .03 * L * math.sin(TAU * t) + .02 * L * x * math.sin(math.pi * t)
def half(t): return (.158 * max(0, math.sin(math.pi * t ** 1.3 * .97 + .03)) ** .7 + .018) * L * (1 - max(0, 1 - t / .035) ** 2 * .75) * (1 - max(0, (t - .97) / .03) ** 2 * .6)
s = Lure(); ts = [0, .008, .02, .04, .07, .11, .16] + list(np.linspace(.22, .82, 9)) + [.88, .92, .95, .97, .985, .994, 1]; xs = np.linspace(-1, 1, 11); THICK = .0010; rings = []; PX = 62 / 512 * 100 # of the picture's width per metre
for t in ts:
    w, z = half(t), L / 2 - t * L; b = min(.00025, w * .3); y = lambda x: blade(t, x / w)
    top = [(x * (w - b), y(x * (w - b)), z) for x in xs]; under = [(x, q - THICK, z) for x, q, _ in top[::-1]]
    rings.append(top + [(w, y(w) - .3 * THICK, z), (w, y(w) - .7 * THICK, z)] + under + [(-w, y(-w) - .7 * THICK, z), (-w, y(-w) - .3 * THICK, z)])
def lay_blade(i, k, first):
    """The hollow and the rim in the lowest quarter of the picture, the outside in the one above it."""
    c = 26; x = rings[i][k % c][0]; u = .005 + ts[i] * L * PX
    if 13 <= first < 23 : return u, .375 + x * PX
    if first in (10, 11, 12): x = rings[i][10][0] + (k - 10) * .0004
    if first in (23, 24, 25): x = rings[i][0][0] - (c - k) * .0004
    return u, .125 + x * PX
s.skin(rings, lay_blade, ends=lambda p: (.3 + p[0] * PX, .125 + p[1] * PX))
o = s.done('spoon', 30)
for end in (1, -1):  # the holes
    t = .5 - end * HOLE / L; bpy.ops.mesh.primitive_cylinder_add(vertices=12, radius=.0012, depth=.01, location=(0, -end * HOLE, blade(t, 0))); cutter = bpy.context.object
    for l in cutter.data.uv_layers.active.data: l.uv = (.3 + l.uv[0] * .04, .125 + l.uv[1] * .01)
    cutter.data.materials.append(bpy.data.materials['lure']); m = o.modifiers.new('hole', 'BOOLEAN'); (m.object, m.operation, m.solver) = (cutter, 'DIFFERENCE', 'EXACT')
    bpy.context.view_layer.objects.active = o; bpy.ops.object.modifier_apply(modifier='hole'); bpy.data.objects.remove(cutter)
b = bmesh.new(); b.from_mesh(o.data); bmesh.ops.triangulate(b, faces=b.faces); bmesh.ops.dissolve_degenerate(b, dist=2e-5, edges=b.edges); b.to_mesh(o.data); b.free()  # slivers the cut leaves
s = Lure(); nose, tail = HOLE + .0028, -HOLE - .0028
for z in (nose, tail): s.ring((-.0003, blade(.5 - z / L, 0) if abs(z) < L / 2 else .0002, z), (1, 0, 0), .0028, .00036, 'steel', turns=1.8, rise=.0008, sides=5, steps=15)
s.treble(.0175, (0, .0002, tail - .0027), 9)
wires = s.done('wires', 40); bpy.ops.object.select_all(action='DESELECT'); wires.select_set(True); o.select_set(True); bpy.context.view_layer.objects.active = o; bpy.ops.object.join(); made.append(o)

def spoon_paint(outside):
    H = 128; mm = 1000 / (PX * 512); u = (np.arange(ACROSS) + .5) / ACROSS; v = .125 - (np.arange(H) + .5) / 512 + .125; U, V = np.meshgrid(u, v)
    z, x = (U - .005) / PX * 1000, (V - .125) / PX * 1000; P = lambda cell, seed: noise((H, ACROSS), cell, seed + 20 * outside)
    r = np.random.default_rng(31 + outside); far = np.full(U.shape, 9.); step_ = 2.05  # hammer marks: shallow bowls side by side, a ridge where two meet
    for i in range(-1, 30):
        for k in range(-7, 8):
            px, py = (i + .5 * (k % 2)) * step_ + r.normal(0, .34), k * step_ * .87 + r.normal(0, .34); far = np.minimum(far, ((z - px) ** 2 + (x - py) ** 2) * r.uniform(.7, 1.45))
    # Twice as deep as real: the game's metal mirrors a plain sky, no dark bank for each facet to catch.
    dent = far / 4.2 * (1 if outside else .8); rim = np.array([half(min(max(q, 0), 1)) * 1000 for q in z[0] / (L * 1000)])[None] - np.abs(x)
    rim = np.minimum(rim, np.minimum(z, 55 - z)); inner = step(.15, .7, rim); dent = dent * inner + .1 * (1 - inner)  # the edge is ground smooth: dented, it was a broken white line
    cloud, fine = P((22, 30), 11), P((2, 2.4), 12); lump = P((5, 6), 13) * .6 + P((2, 2.4), 14) * .4
    base = (.95, .87, .62) if outside else (.84, .83, .80); col = np.ones((H, ACROSS, 3)) * base; tarnish = np.clip(.38 + cloud * .35 + lump * .2 + (.6 - far) * .3, 0, 1)  # it stays in the bowls, the ridges are rubbed bright
    col = over(col, (.62, .44, .22) if outside else (.55, .50, .42), tarnish * .4); metal = np.ones_like(U); smooth = .90 - tarnish * .12 + fine * .02; h = dent.copy()
    lines = P((1.1, 34), 15); smooth -= np.clip(lines - .45, 0, 1) * .25
    if outside:  # clear red lacquer over one half, the metal shining through it, gone at the rim, round the holes and here and there on a ridge
        side = step(-.12, .12, x - .5 * np.sin(z / 9.) + .1); holes = np.minimum(np.hypot(z - 3.4, x), np.hypot(z - 51.6, x))
        worn = lump * .45 * (1 - .8 * np.exp(-np.maximum(rim, 0) / .6)) + np.exp(-np.maximum(rim, 0) / .55) * 1.05 + np.exp(-np.maximum(holes - 1.2, 0) / .7) * .8 + np.clip(far - .75, 0, .6) * .75
        paint = side * (1 - step(.60, .66, worn)); lip_ = side * (1 - step(.50, .56, worn))
        col = over(col, (.62, .05, .05), paint); col *= (1 + paint * cloud * .10)[..., None]; smooth = np.where(paint > .5, .88 + cloud * .04, smooth); h += .05 * paint
    return col, bumps(h, (mm, mm)), metal, smooth, 1 - .4 * inner  # the last: how much of the sky a dent sees round the blade's own normal (lures_b, bent normals); one that mirrors beside it is dark, as from a wooded bank

d, n, m = np.ones((512, 512, 4)), np.ones((512, 512, 4)) * (.5, .5, 1, 1), np.ones((512, 512, 4)) * (0, 1, 1, .8)
for rows, got in ((slice(0, 256), minnow_paint()), (slice(256, 384), spoon_paint(1)), (slice(384, 512), spoon_paint(0))):
    d[rows, :, :3], n[rows, :, :3], m[rows, :, 0], m[rows, :, 3] = got[:4]
    if len(got) > 4: m[rows, :, 1] = got[4]
yy, xx = np.mgrid[256:512, 400:512]; wood = slice(384, 512), slice(400, 512)
d[wood][..., :3] = np.array((.17, .18, .13)) * (1 + noise((128, 112), (3, 20), 41) * .15)[..., None]; n[wood][..., :3] = (.5, .5, 1); m[wood][..., 0] = 0; m[wood][..., 1] = 1; m[wood][..., 3] = .4  # the ends at the joint, painted once
box = slice(256, 384), slice(400, 512); v = 1 - (np.arange(256, 384) + .5) / 512; a = np.clip((v - .30) / .17, 0, 1); x = ((np.arange(400, 512) + .5) / 512 - .885) / 13.6 * 1000
w = np.array([wide_lip(q) * 1000 for q in a])[:, None]; edge = np.minimum(w - np.abs(x)[None], (1.0 - a[:, None]) * 12.5)
haze = noise((128, 112), (12, 14), 42) * .5 + noise((128, 112), (2, 9), 43) * .5
d[box] = (.93, .90, .80, 0); d[box][..., 3] = .10 + .05 * haze + .17 * (1 - step(.05, .4, edge)); n[box][..., :3] = (.5, .5, 1); m[box][..., 0] = 0; m[box][..., 1] = 1; m[box][..., 3] = .92 - .1 * np.clip(haze, 0, 1)
png('lures_d', d); png('lures_n', n); png('lures_m', m); png('lures_b', np.ones((8, 8, 4)) * (.5, .5, 1, 1))

rng.normal(size=88)  # the numbers the dry fly took here before it moved down to the others: what follows keeps its own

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
s = Solid(); hook(s, .012, up=1, wire=.00042, gape=.56, leg=.28, bend=22, sides=10); made.append(s.done('baithook', 60))

# ---------------------------------------------------------------- the boat's anchor: a river stone of some 12 kg, a scan (Assets/Art/Cover/rock_9, rock_moss_set_02) worn round, in a sling of rope:
# two bands crossed under it, drawn tight from bulge to bulge up to the wraps that hold them, over these the eye the anchor rope is tied to.
# It lies on the bed: the origin is under the stone; the rope goes through the eye 0.21 m above it (Anchoring.Tie).
def cobble(path, size, faces, rounds=40):
    """The scan at a size (x, y up, z), its edges worn down as a river does it; its own picture stays on it."""
    had = set(bpy.data.objects); bpy.ops.import_scene.fbx(filepath=path); new = [o for o in bpy.data.objects if o not in had]; o = next(o for o in new if o.name.endswith('LOD0'))
    o.data.transform(o.matrix_world); o.parent = None; o.matrix_world.identity(); [bpy.data.objects.remove(p) for p in new if p is not o]
    b = bmesh.new(); b.from_mesh(o.data); bmesh.ops.remove_doubles(b, verts=b.verts, dist=1e-5); b.to_mesh(o.data); b.free()
    bpy.ops.object.select_all(action='DESELECT'); o.select_set(True); bpy.context.view_layer.objects.active = o
    fit = lambda: (lambda c: o.data.vertices.foreach_set('co', ((c - (c.min(0) + c.max(0)) / 2) / np.ptp(c, 0) * np.array((size[0], size[2], size[1])) + (0, 0, size[1] / 2)).ravel()))(np.array([v.co[:] for v in o.data.vertices]))
    fit(); m = o.modifiers.new('worn', 'SMOOTH'); m.factor, m.iterations = .5, rounds; bpy.ops.object.modifier_apply(modifier='worn')
    m = o.modifiers.new('thin', 'DECIMATE'); m.ratio = faces / len(o.data.polygons); bpy.ops.object.modifier_apply(modifier='thin'); fit()
    o.data.materials.clear(); o.data.materials.append(bpy.data.materials.get('anchor_stone') or bpy.data.materials.new('anchor_stone')); o.data.polygons.foreach_set('material_index', [0] * len(o.data.polygons)); o.data.update()
    bpy.ops.object.shade_smooth(); return o
def taut(o, turn, over, wire):
    """The way of a rope drawn tight round the stone in the upright plane turned `turn`, held at the height `over` on the axis: the hull of its section, which spans the hollows."""
    c, sn = math.cos(turn), math.sin(turn); v = np.array([(-p.co.x, p.co.z, -p.co.y) for p in o.data.vertices]); d = v[:, 0] * -sn + v[:, 2] * c; at = [(0, over)]
    for e in o.data.edges:
        i, j = e.vertices
        if d[i] * d[j] < 0: p = v[i] + (v[j] - v[i]) * d[i] / (d[i] - d[j]); at.append((p[0] * c + p[2] * sn, p[1]))
    def chain(points):
        k = []
        for p in points:
            while len(k) > 1 and (k[-1][0] - k[-2][0]) * (p[1] - k[-2][1]) - (k[-1][1] - k[-2][1]) * (p[0] - k[-2][0]) <= 0: k.pop()
            k.append(p)
        return k[:-1]
    at = sorted(set(at)); ring = np.array(chain(at) + chain(at[::-1])); ring = np.roll(ring, -int(ring[:, 1].argmax()), 0); ring = np.vstack([ring, ring[:1]])
    far = np.concatenate([[0], np.cumsum(np.linalg.norm(np.diff(ring, axis=0), axis=1))]); ring = np.stack([np.interp(np.linspace(0, far[-1], 45), far, ring[:, k]) for k in (0, 1)], 1)
    way = np.roll(ring[:-1], -1, 0) - np.roll(ring[:-1], 1, 0); way = np.vstack([way, way[:1]]); out_ = np.stack([way[:, 1], -way[:, 0]], 1) / np.linalg.norm(way, axis=1)[:, None]; ring = ring + out_ * wire * .8; ring[[0, -1]] = (0, over)
    return [(p[0] * c, p[1], p[0] * sn) for p in ring]
rock = cobble(f'{out}/../Cover/rock_9.fbx', (.30, .145, .20), 1700); ROPE = .0072
s = Solid()
for turn in (.16, 1.45): s.tube(taut(rock, turn, .156, ROPE), ROPE, 'anchor_rope', 8, caps=False)
s.tube([(math.cos(q) * .0125, .153 + .0315 * q / (3.6 * TAU), math.sin(q) * .0125) for q in np.linspace(0, 3.6 * TAU, 46)], ROPE, 'anchor_rope', 8)   # the wraps
s.tube([(.0055 * math.cos(math.pi * t) + .029 * math.sin(TAU * t) * math.sin(math.pi * t) ** .6, .172 + .066 * math.sin(math.pi * t) ** .8, .003 * math.cos(math.pi * t)) for t in np.linspace(0, 1, 23)], ROPE, 'anchor_rope', 8)   # the eye
s.tube([(.010, .176, .008), (.024, .178, .022), (.040, .170, .036), (.052, .157, .046), (.058, .146, .052)], lambda t: ROPE * (1 + .5 * max(0, t - .7) / .3), 'anchor_rope', 8)   # the short end, opened by the years
sling = s.done('anchorstone', 60)
bpy.ops.object.select_all(action='DESELECT'); rock.select_set(True); sling.select_set(True); bpy.context.view_layer.objects.active = sling; bpy.ops.object.join(); made.append(sling)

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
# The bag apart, with the same origin, so that the code can let it hang deeper under a fish's weight. After photographs of knotless nets: six-sided
# holes of 13 mm in rubbered cord of 1.7 mm (1.2 mm, thinner than a pixel two metres off, fell to black dots under the ripples), a veil one sees through, drawn over the hoop so that the aluminium shows between; a thicker hem a hand under it; two sheets sewn
# together down both sides and along the bottom, which is a line and not a point; upright folds, for the net is as wide below as at the hoop. The holes are a cut-out picture
# (net_d.png): its middle 97 % is the net, u 6 times round, v down; the strip at the top is whole and is what the seams wear.
NW, NH, TILE, SPAN = 512, 1024, TAU * HR / 6 * 1000, 620.  # mm: the picture's width and the length of net on its 97 %
def net_picture():
    y, x = np.mgrid[0:NH, 0:NW] + .5; x = x / NW * TILE; y = y / NH / .97 * SPAN; nx = 20; px = TILE / nx; py = px * .92; ny = int(SPAN / .97 / py) + 3
    r = np.random.default_rng(3); off = r.normal(0, .055, (ny, nx, 2)) * px; near = np.full((3, NH, NW), 9e9)
    j0 = np.floor(y / py).astype(int); i0 = np.floor(x / px).astype(int)
    for dj in (-1, 0, 1, 2):
        for di in (-2, -1, 0, 1, 2):
            j = j0 + dj; i = i0 + di; o = off[np.clip(j, 0, ny - 1), i % nx]
            d = np.hypot((i + .5 * (j % 2)) * px + o[..., 0] - x, j * py + o[..., 1] - y); near = np.sort(np.concatenate([near, d[None]]), 0)[:3]
    edge = (near[1] - near[0]) / 2 * 1.08; joint = np.exp(-(near[2] - near[0]) / 1.1); w = .84 + .36 * joint
    a = np.clip((w - edge) / .5 + .5, 0, 1); shade = .74 + .26 * np.clip(1 - (edge / w) ** 2, 0, 1) - .10 * np.clip(noise((NH, NW), (9, 4), 9), -1, 1)
    whole = (np.arange(NH) + .5) / NH > .973; a[whole] = 1; shade[whole] = .8 + .2 * np.sin(np.arange(NW) / NW * TAU * 40)[None]
    png('net_d', np.dstack([shade] * 3 + [a])[::-1])
net_picture()
s = Solid(); AROUND = 84
def bag(a, t):  # a round the hoop, t from the rim (0) to the bottom (1); under the hoop it falls straight, sags back towards the pole a little and closes to a seam along x
    q = a + .35 * math.sin(2 * a + .7) + .25 * t * math.sin(3 * a); fold = .55 * (1 - 1.7 * abs(math.sin(3.5 * q + .4)) ** .6) + .45 * math.sin(11 * q + 2.3) + .2 * math.sin(19 * a); f = .030 * step(.02, .45, t) * fold * (1 - .5 * step(.8, 1, t))
    rx, rz = HR * (1 - .03 * step(0, .1, t) - .30 * t ** 1.4), HR * (1 - .04 * step(0, .1, t)) * max(0, 1 - t ** 2.7) ** .62
    x, z = math.cos(a) * (rx + f), math.sin(a) * (rz + f * min(1, rz / .08)); return (x, -.012 - .418 * t * (1 - .30 * t * t * math.cos(a) ** 2) + .006 * fold * t * (1 - t) * 4, z - .04 * t + .02 * math.sin(2.6 * t) * math.sin(a * 2 + 1) * t)
def lap(a, q):  # over the hoop, q from its inside (0) to its outside (1)
    w = math.radians(-150 + 285 * q); r = HR + .0098 * math.sin(w); return (math.cos(a) * r, .0098 * math.cos(w), math.sin(a) * r)
rows = [lambda a, q=q: lap(a, q) for q in np.linspace(0, 1, 8)] + [lambda a, t=t: bag(a, t) for t in np.r_[.03, .08, np.linspace(.14, .9, 14), .95, .98, 1]]
turns = np.arange(AROUND + 1) * TAU / AROUND; grid = np.array([[row(a) for a in turns] for row in rows]); down = np.concatenate([[0], np.cumsum(np.linalg.norm(np.diff(grid, axis=0), axis=2).mean(1))])
print('NET length', round(down[-1], 3), 'm of', SPAN / 1000, flush=True)
base = len(s.v); s.v += [(-p[0], -p[2], p[1]) for p in grid.reshape(-1, 3)]; W = AROUND + 1
for i in range(len(rows) - 1):
    for k in range(AROUND):
        q = [(i, k), (i, k + 1), (i + 1, k + 1), (i + 1, k)]; s.f.append([base + r * W + c for r, c in q]); s.m.append(s.slot('cord')); s.uv.append([(c / AROUND * 6, min(.97, down[r] * 1000 / SPAN * .97)) for r, c in q])
sewn = len(s.uv); hem = .13
s.tube([np.multiply(bag(a, hem), (1.004, 1, 1.004)) for a in turns], .0024, 'cord', 4, caps=False)
side = lambda a: [bag(a, t) for t in np.linspace(hem, .97, 12)]
s.tube(side(0) + [bag(a, 1) for a in np.linspace(.35, math.pi - .35, 9)] + side(math.pi)[::-1], .0017, 'cord', 4)
s.uv[sewn:] = [[(u, .98 + .015 * (v * 9 % 1)) for u, v in f] for f in s.uv[sewn:]]
made.append(s.done('netbag', 100))

# ---------------------------------------------------------------- the flies, all made here twice: whole for the hand (`fly`), and with a third or less of it for the rod and the water (`fly_far`).
# The dry fly of the box; the midge, slim, sparse, without wings; the mayfly with long tails and tall wings; the caddis with a wing of deer hair laid back over a body wound with hackle from end to end, its butts clipped
# over the eye; the white moth, wound the same, with two slips of a white quill swept back; the caddis larva, humped, in rings, brown plates behind a small head, no tail. After photographs of the insect and of the pattern.
def bent(s):
    """The hook, its small eye bent down."""
    hook(s, .011, (0, 0, 0), up=-1, wire=.00025, eye=False, bend=14, sides=8); s.ring((0, -.00022, .00042), (1, 0, 0), .00048, .00017, 'steel', sides=6, steps=18 if Q == 1 else 9, turns=1.02)
def thread(s, back, front, big, small, mat='rib', y=.0004):
    """A head of wound thread: turn beside turn, running down to the eye."""
    s.tube([(0, y - .0002 * t, back + (front - back) * t) for t in np.linspace(0, 1, 21)], lambda t: (small + (big - small) * math.sin(math.pi / 2 * min(1, (1 - t) * 1.25)) * min(1, .55 + t * 5)) * (1 + .05 * math.sin(t * TAU * 5)), mat, 10)
def hackled(s, back, front, turns, n, low, high, r, loose=.45):
    n = few(n)
    for i in range(n):
        t = (i + crng.uniform(-3, 3) * loose * n / 170) / (n - 1); t = min(1, max(0, t)); a = t * turns * TAU; z = back + (front - back) * t; up = max(0, math.sin(a))
        long = (low + (high - low) * up) * (.72 + .28 * t) * crng.uniform(.75, 1.1); b = a + crng.normal(0, loose); d = np.array((math.cos(b), math.sin(b), -.10 + crng.normal(0, .16)))
        if max(up, d[1]) > .12: continue  # clipped on top, where the wing lies: in its shade they were black twigs
        at = np.array((math.cos(a) * r(z), .0004 + math.sin(a) * r(z), z)); s.tube([at, at + d * long * .55, at + d * long + (0, 0, -.00025)], lambda t: .00006 / Q ** .6 * (1 - .75 * t), 'feather', 3, caps=False, lay=barb(crng))
def collar(s, back, front, n, long):
    """The hackle of a dry fly: several turns close together before and behind the wing, the barbs standing out all round."""
    s.tube([(0, .0004, back), (0, .0004, (back + front) / 2), (0, .0004, front)], .00052, 'feather', 8)
    for i in range(few(n)):
        a = crng.uniform(0, TAU); z = crng.uniform(back, front); l = long * crng.uniform(.82, 1.08); d = np.array((math.cos(a), math.sin(a), crng.normal(-.04, .13))); at = np.array((0, .0004, z)) + (d[0] * .0004, d[1] * .0004, 0)
        s.tube([at, at + d * l * .55, at + d * l + (0, 0, -.0003 * crng.uniform(0, 2))], lambda t: .000075 / Q ** .6 * (1 - .8 * t), 'feather', 3, caps=False, lay=barb(crng))
def dry(name, tails, tail_long, spread, body_r, hackle_n, hackle_r, wing_tall):
    s = Solid(); bent(s); H = .011
    for i in range(tails):
        q = (i - (tails - 1) / 2) * spread; s.tube([(0, .0004, -H + .0008), (math.sin(q) * tail_long * .5, .0011, -H - tail_long * .5), (math.sin(q) * tail_long, .0013 + .0003 * (i % 2), -H - tail_long * math.cos(q))], lambda t: .00010 * (1 - .8 * t), 'feather', 4)
    r = taper(body_r, -.0112, -.0040); dressed(s, r, -.0112, -.0040, 13, .13); fuzz(s, 160, r, -.0110, -.0052, .0006); stem(s, -.0106, -.0044, 5, r, 'rib', .00007)
    if wing_tall:
        for side in (-1, 1): slip(s, (side * .0002, .0007, -.0031), (side * .0030, wing_tall * (1 + .03 * side), -.0036 - side * .0016), wing_tall * .34, side, .0007, -.0005, BARRED)  # a bunch of barred barbs, split in two
    collar(s, -.0048, -.0009, hackle_n, hackle_r); thread(s, -.0010, -.0003, .00055, .00030); return s.done(name, 60)
def caddis(name):
    s = Solid(); bent(s); r = taper(.00092, -.0112, -.0019); dressed(s, r, -.0112, -.0019, 15, .16); fuzz(s, 260, r, -.0111, -.0021, .0008); stem(s, -.0104, -.0026, 7, r); hackled(s, -.0104, -.0022, 7, 190, .0047, .0024, r)
    for i in range(few(230)):  # the wing: hairs from one tie, spread like a tent, their tips past the bend
        a = float(np.clip(crng.normal(0, .27), -.6, .6)); e = math.radians(crng.uniform(3, 32)) - .25 * abs(a); long = crng.normal(.0125, .0008) - .0015 * abs(a)
        root = np.array((crng.normal(0, .0004), .0007 + crng.uniform(0, .0009), -.0018)); d = np.array((math.sin(a), math.sin(e), -math.cos(a) * math.cos(e)))
        s.tube([root, root + d * long * .5 + (0, .0004, 0), root + d * long], lambda t: .000088 / Q ** .6 * (1 - .8 * t ** 2), 'hair', 3, caps=False, lay=strand(crng))
    for i in range(few(150)):  # their butts, cut short before the tie: the same bundle, flaring out over the eye and hiding the neck
        a = crng.normal(0, .55); e = crng.uniform(-.12, .95); d = np.array((math.sin(a) * math.cos(e), math.sin(e), math.cos(a) * math.cos(e))); root = np.array((d[0] * .0006, .0007 + .0007 * math.sin(max(0, e)), -.0016))
        s.tube([root, root + d * crng.uniform(.0021, .0027) * (1 - .25 * abs(a))], .00011 / Q ** .5, 'hair', 3, lay=strand(crng))
    s.tube([(0, .0006, -.0021), (0, .0006, -.0017), (0, .0006, -.0014)], lambda t: .00090 + .00006 * math.sin(math.pi * t), 'rib', 12); thread(s, -.0015, -.0001, .00058, .00034); return s.done(name, 60)
def moth(name):
    s = Solid(); bent(s); r = taper(.00086, -.0113, -.0018); dressed(s, r, -.0113, -.0018, 17, .09); fuzz(s, 380, r, -.0112, -.0020, .0008, about=(-math.pi / 2, .75))  # none on the back: in the wing's shade each was a black dash on white
    stem(s, -.0104, -.0022, 8, r); hackled(s, -.0104, -.0022, 8, 200, .0056, .0007, r)
    for side in (-1, 1): slip(s, (side * .0002, .0009, -.0018), (side * .0021, .0046, -.0124), .0034, side, .0006, -.0009, WHITE, .10, 7, 12 if Q == 1 else 6)  # two slips of a white quill back to back, tied in at a point
    thread(s, -.0023, -.0002, .00060, .00030, 'varnish', .0005); return s.done(name, 60)
def larva(name):
    s = Solid(); H = .011; hump = lambda z: .0019 * math.sin(math.pi * min(1, -z / H)); w = .00026
    s.tube([(0, hump(z), z) for z in np.linspace(0, -H, 14)] + [(0, -.00198 * (1 - math.cos(a)), -H - .0023 * math.sin(a)) for a in np.linspace(.3, math.pi, 14)] + [(0, -.00396 * (1 - .06 * t), -H + .0046 * t) for t in np.linspace(.1, 1, 5)], lambda t: w * (1 if t < .84 else max(.08, ((1 - t) / .16) ** .7)), 'steel', 8)
    s.ring((0, -.00022, .00042), (1, 0, 0), .00048, .00017, 'steel', sides=6, steps=18 if Q == 1 else 9, turns=1.02)
    BACK, LONG = -.0122, .0082
    girth = lambda z: min(.00116, .00016 + .00108 * math.sin(math.pi * min(1, max(0, (z - BACK) / LONG) * .62)) ** .7) * (1 - .26 * max(0, (z + .0042) / .0030) ** 1.2)  # the thorax narrows to the head
    rings = lambda z: girth(z) * (.86 + .14 * abs(math.sin(math.pi * 9.5 * min(1, (z - BACK) / LONG) ** .92)) ** .5)
    round_ = lambda center, z, radius, a: (math.sin(a) * radius, center + math.cos(a) * radius, z)
    zs = np.linspace(-.0121, -.0012, 92 if Q == 1 else 40); K = 16 if Q == 1 else 9
    s.loft([[round_(hump(z) - .0001, z, rings(z), TAU * k / K + math.pi) for k in range(K)] for z in zs], 'feather', lay=lambda i, k, n, c: (.505 + .365 * k / c, .785 + .18 * min(.98, (zs[i] - BACK) / LONG)) if zs[i] < -.0042 else (.505, .80))
    fuzz(s, 150, rings, -.0118, -.0044, .00022, about=(-math.pi / 2, .8), mid=hump); fuzz(s, 260, girth, -.0043, -.0014, .00045, about=(-math.pi / 2, .9), mid=hump)  # the thorax of teased dubbing
    def shield(z0, z1, wrap, rise):
        """A plate let into the back and wrapped down the sides, its corners round."""
        rows = []
        for t in np.linspace(0, 1, 7 if Q == 1 else 3):
            z = z0 + (z1 - z0) * t; reach = wrap * (1 - .16 * abs(2 * t - 1) ** 3)
            rows.append([round_(hump(z) - .0001, z, girth(z) * (.95 + rise * min(1, t / .2, (1 - t) / .2) ** .5 * min(1, (1 - abs(q)) / .2) ** .5 + (.05 if 0 < t < 1 else 0)), q * reach) for q in np.linspace(-1, 1, 13 if Q == 1 else 7)])
        s.card(rows, 'plate', lambda a, b: (a, b))
    shield(-.0044, -.0036, 1.75, .045); shield(-.0035, -.0026, 1.95, .055); shield(-.0025, -.0015, 2.15, .06)
    zh = np.linspace(-.00150, -.00005, 15); s.tube([(0, hump(z) - .0001 - .0002 * t, z) for t, z in zip(np.linspace(0, 1, 15), zh)], lambda t: .00064 * math.sqrt(max(.10, 1 - (t * 1.6 - .66) ** 2)) * (1 + .035 * math.sin(t * TAU * 6)), 'plate', 14)
    for z, big in ((-.0039, 1.15), (-.0029, 1.0), (-.0020, .82)):  # legs: soft fibres, no two alike, hanging back
        for side in (-1, 1):
            y = hump(z); o, f, l = crng.uniform(.8, 1.35), crng.normal(-.3, .5), big * crng.uniform(.85, 1.15); root = np.array((0, y, z)); knots = root + (np.array([(side * .0006, y - .0007, z), (side * .0013 * o, y - .0011, z + .0003 * f), (side * .0017 * o, y - .0020, z + .0007 * f), (side * .0016 * o, y - .0028, z - .0005 + .0011 * f)]) - root) * l
            s.tube([(1 - t) ** 3 * knots[0] + 3 * t * (1 - t) ** 2 * knots[1] + 3 * t * t * (1 - t) * knots[2] + t ** 3 * knots[3] for t in np.linspace(0, 1, 9)], lambda t: .00013 * (1 - .75 * t), 'amber', 5, caps=False)
    for k in range(8):  # the gills: a soft tuft of pale down under each ring
        z0 = -.0113 + k * .00086
        for i in range(few(20)): a = -math.pi / 2 + crng.normal(0, .5); z = z0 + crng.normal(0, .00012); y = hump(z); d = np.array((math.cos(a), math.sin(a), crng.normal(-.35, .3))); at = np.array((0, y, z)) + d * rings(z) * .8; l = crng.uniform(.0005, .0011); s.tube([at, at + d * l], lambda t: .00004 / Q ** .5 * (1 - .5 * t), 'feather', 3, caps=False)
    return s.done(name, 50)
for Q, far in ((1, ''), (.27, '_far')):
    crng = np.random.default_rng(57); brng = np.random.default_rng(61)
    made += [dry('fly' + far, 7, .009, .10, .00074, 210, .0058, .0098), dry('fly_small' + far, 0, 0, 0, .00066, 80, .0042, 0), dry('fly_large' + far, 3, .014, .16, .00078, 220, .0066, .0120), caddis('fly_caddis' + far), moth('fly_moth' + far), larva('larva' + far)]
Q = 1

export(made)
