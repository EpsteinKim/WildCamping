"""Blender: what the traveller makes at the fire (Gear): the leather wound on the oars' handles, the strap it is made of in a roll, the pouch's cloth with a strip sewn on, and that cloth folded while it is sewn.
Tools/blender.sh --factory-startup -b -P Tools/make_mended.py -- Assets/Art/Boat Assets/Art/Camp [look <folder>]
No pictures of its own: the leather is that of the oar's own picture (make_oar.py), its twine the bleached wood on the same one; linen and rope are the camp's."""
import bpy, sys, os, math
import numpy as np
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), 'camp'))
import kit
from kit import TAU
from mathutils import noise, Vector

args = sys.argv[sys.argv.index('--') + 1:]; boat, camp = map(os.path.abspath, args[:2]); kit.clean()
unity = lambda p: (-p[0], -p[2], p[1])                     # a point in Unity's axes to Blender's
W, H, END, CUT, A = 512, 2048, -.645, .379, 296             # the oar's picture, as in make_oar.py
def on_oar(s, z): return s * A / W, (z - END) / (CUT - END)
def leather(along, across):
    """The oar's leather without its seam: to and fro over 7.7 cm of it."""
    q = along / .077 % 2; return on_oar(.40 + .52 * (q if q < 1 else 2 - q), .034 + across)
def sweep(sections, uv, mat, name):
    """A closed section carried along; uv(ring, corner) with corner up to n."""
    n = len(sections[0]); V = [unity(p) for r in sections for p in r]; F, U = [], []
    for i in range(len(sections) - 1):
        for a in range(n): j = (a + 1) % n; F.append((i * n + a, i * n + j, (i + 1) * n + j, (i + 1) * n + a)); U += [uv(i, a), uv(i, a + 1), uv(i + 1, a + 1), uv(i + 1, a)]
    F += [tuple(range(n))[::-1], tuple(range((len(sections) - 1) * n, len(sections) * n))]; U += [uv(0, a) for a in range(n)][::-1] + [uv(len(sections) - 1, a) for a in range(n)]
    o = kit.mesh(name, V, F, U, [mat], sharp=50); import bmesh; b = bmesh.new(); b.from_mesh(o.data); bmesh.ops.recalc_face_normals(b, faces=b.faces); b.to_mesh(o.data); b.free(); return o

# ---------------------------------------------------------------- leather wound on the handle, each turn a little over the last, held by twine at both ends
THICK, WIDE, PITCH, FROM, TO = .0009, .022, .016, -.632, -.456
bare = lambda z: float(np.interp(z, (-.6355, -.6300, -.565, -.5, -.482, -.462, -.445), (.0147, .0165, .0168, .0165, .0180, .0215, .0227)))
turns = (TO - FROM - WIDE) / PITCH; steps = int(turns * 30); w = (0, .0006, .003, .006, .0095, .015, WIDE)
high = lambda x: THICK * (2 - float(kit.ease(.006, .0095, x)))
rings = []
for k in range(steps + 1):
    a = k / 30 * TAU; z0 = FROM + PITCH * k / 30; ring = []
    for x, h in [(x, high(x) - (.0004 if x == 0 else 0)) for x in w] + [(WIDE, .0001), (0, THICK * .9)]:
        r = bare(z0 + x) + h; ring.append((r * math.cos(a), r * math.sin(a), z0 + x))
    rings.append(ring)
across = list(w) + [WIDE + .001, -.001]
wound = sweep(rings, lambda i, a: leather(i / 30 * TAU * .018, across[a % len(across)]), 'oar', 'wound')
def twine(start, r, many=6, thick=.0008):
    out = []
    for k in range(many * 20 + 1):
        a = k / 20 * TAU; z = start + k / 20 * thick * 1.9; rr = r(z); out.append([((rr + thick * math.cos(b)) * math.cos(a), (rr + thick * math.cos(b)) * math.sin(a), z + thick * math.sin(b)) for b in np.arange(5) * TAU / 5])
    return sweep(out, lambda i, a: on_oar(.1 + .8 * (i * .0055 / .148 % 1), .20 + a * .001), 'oar', 'twine')
over = lambda z: bare(z) + THICK * 1.9
grip = kit.join('grip', [wound, twine(FROM + .0005, over), twine(TO - .0105, over)])
zs = np.linspace(FROM, TO, 12); far = sweep([[(over(z) * math.cos(a), over(z) * math.sin(a), z) for a in np.arange(12) * TAU / 12] for z in zs], lambda i, a: on_oar(.40 + .52 * (1 - abs(a / 6 - 1)), .034 + .022 * (i % 2) + .001 * (a % 3) ** 2), 'oar', 'far')   # from afar a plain sleeve
kit.out = boat; kit.export('oar_wrap', [grip, far])

# ---------------------------------------------------------------- the strap in a roll, its cut edges pale; it leans back so that the turns are seen
def roll():
    t, gap, lean = .0017, .0021, math.radians(38); out, at, run = [], [], 0; ends = 8.2 * TAU; last = None
    path = [(.007 + gap * a / TAU + .00022 * math.sin(a * 1.37) + .00016 * math.sin(a * 2.9 + 1), a) for a in np.linspace(0, ends, 230)]; pts = [(r * math.cos(a), r * math.sin(a)) for r, a in path]
    d = np.array(pts[-1]) - pts[-2]; d /= np.linalg.norm(d); p = np.array(pts[-1])
    for k in range(9): c, s = math.cos(.10 - .02 * k), math.sin(.10 - .02 * k); d = np.array((d[0] * c - d[1] * s, d[0] * s + d[1] * c)); p = p + d * .0032; pts.append(tuple(p))   # the end stands off
    pts = np.array(pts); way = np.gradient(pts, axis=0); way /= np.linalg.norm(way, axis=1)[:, None]; side = np.stack([way[:, 1], -way[:, 0]], 1); along = np.concatenate([[0], np.cumsum(np.linalg.norm(np.diff(pts, axis=0), axis=1))])
    b = .00022; section = ((t / 2, -WIDE / 2 + b), (t / 2, WIDE / 2 - b), (t / 2 - b, WIDE / 2), (-t / 2 + b, WIDE / 2), (-t / 2, WIDE / 2 - b), (-t / 2, -WIDE / 2 + b), (-t / 2 + b, -WIDE / 2), (t / 2 - b, -WIDE / 2))
    for q, n, l in zip(pts, side, along):
        wave = .0011 * math.sin(l * 31) + .0007 * math.sin(l * 83) + .0004 * math.sin(l * 190)   # nobody rolls it quite level
        flat = [(q[0] + n[0] * x, q[1] + n[1] * x, -y - wave) for x, y in section]
        out.append([(x, y * math.cos(lean) - z * math.sin(lean), y * math.sin(lean) + z * math.cos(lean)) for x, y, z in flat])
    def uv(i, a):
        x, y = section[a % 8]; l = along[i]
        if a % 8 in (2, 3, 6, 7): q = l / .077 % 2; return on_oar(.40 + .52 * (q if q < 1 else 2 - q), .002 + x)
        return leather(l, y + WIDE / 2)
    return sweep(out, uv, 'oar', 'strap')
strap = roll(); kit.export('strap', [strap])

# ---------------------------------------------------------------- the pouch's cloth, a hand's breadth wider: a strip of older linen along two sides, sewn with running stitches
old, side = .34, .39; n = 48; low = -old / 2 * side / old; seam = side / 2 - .05
def hang(x, y):
    r = math.hypot(x, y); edge = max(abs(x), abs(y)) / (side / 2)
    z = -.42 * max(0, r - .100) ** 1.35 + .010 * edge ** 2 * math.sin(math.atan2(y, x) * 7 + 2 * math.sin(r * 20)) * min(1, r / .1) + .003 * noise.noise((x * 30, y * 30, 1))
    gather = .0012 * math.exp(-((max(x, y) - seam) / .0035) ** 2)   # the two edges folded under the seam
    return Vector((x * (1 - .10 * edge ** 3), y * (1 - .10 * edge ** 3), z + gather))
lines = sorted({*np.linspace(low, seam - .004, 41).round(5), round(seam - .002, 5), seam, round(seam + .002, 5), *np.linspace(seam + .004, side / 2, 8).round(5)}); n = len(lines)
V = [hang(x, y) for y in lines for x in lines]; F, U, I = [], [], []
for j in range(n - 1):
    for i in range(n - 1):
        q = [(i, j), (i + 1, j), (i + 1, j + 1), (i, j + 1)]; new = max(lines[i], lines[j]) >= seam - 1e-6; F.append(tuple(b * n + a for a, b in q)); I.append(int(new))
        U += [((lines[b] if new else lines[a]) / old * .7 + (.31 if new else 0), (lines[a] if new else lines[b]) / old * .7) for a, b in q]   # the strip was cut the other way of the weave
def stitches(points, up):
    """Short threads lying on the cloth, every other one under it."""
    out = []
    for a, b, k in points:
        a, b = Vector(a), Vector(b); m = (a + b) / 2 + Vector(up) * .0011; out.append(kit.tube([tuple(a - Vector(up) * .0004), tuple(m.lerp(a, .5)), tuple(m), tuple(m.lerp(b, .5)), tuple(b - Vector(up) * .0004)], .00055, 5, 'rope', tile=.1, caps=False))
    return out
rng = np.random.default_rng(3); marks = []
for flip in (0, 1):
    y = low + .006
    while y < seam - .002:
        l = .0052 + rng.uniform(-.0008, .0008); x = seam - .0022 + rng.uniform(-.0005, .0005); a, b = (x, y), (x + rng.uniform(-.0005, .0005), y + l); marks.append((hang(*a[::-1]) if flip else hang(*a), hang(*b[::-1]) if flip else hang(*b), 0)); y += l + .0042 + rng.uniform(-.0008, .0008)
cloth = kit.join('wide', [kit.mesh('wide', V, F, U, ['linen', 'linen_old'], I)] + stitches(marks, (0, 0, 1)))
kit.out = camp; kit.export('cloth_wide', [cloth, kit.thinned(cloth, 'far', 1800)])

# ---------------------------------------------------------------- the same cloth folded in the hand, the seam across its front
def droop(x, y, z, k=1):
    """Held by its left edge, the rest hangs and curls, each layer (k) its own way: waves run out to the free corners."""
    q = x / .086 + .5; free = q * q; low_ = .5 - y / .07
    return unity((x - .006 * free * low_, y - (.017 + .003 * k) * free - .010 * q ** 5 * low_ - .003 * math.sin(4.1 * q + k) * low_, z + .005 * math.sin(2.6 * q) + free * (.0052 * math.sin(y * 88 + k * .3) + .0105 * low_ * low_ + .003 * (k - 1)) + .0016 * math.sin(q * 11 + y * 60 + k * .4)))
def leaf(w, h, deep, back, seed, front):
    """One fold: soft edges all round, bulging a little. x to the right, y up, z away from the eye (Unity)."""
    a, b = 26, 20; V, F, U, I = [], [], [], []
    for face in (0, 1):
        for j in range(b + 1):
            for i in range(a + 1):
                u, v = i / a * 2 - 1, j / b * 2 - 1; rim = max(abs(u) ** 8, abs(v) ** 8); f = math.sqrt(max(0, 1 - rim)); x, y = u * w / 2 * (1 - .07 * v ** 6), v * h / 2 * (1 - .08 * u ** 6)
                bulge = deep / 2 * f + f * (.0022 * noise.noise((x * 45, y * 45, seed)) + .0012 * noise.noise((x * 130 + y * 60, y * 40, seed + 5))); sag = .0025 * math.sin(x * 38 + seed) * (1 - v) / 2
                V.append(droop(x, y + .0015 * noise.noise((x * 40, seed, 0)), back + sag + (bulge if face else -bulge), seed))
        base = face * (a + 1) * (b + 1)
        for j in range(b):
            for i in range(a):
                q = [(i, j), (i + 1, j), (i + 1, j + 1), (i, j + 1)]; q = q if face else q[::-1]; F.append(tuple(base + t * (a + 1) + s for s, t in q)); I.append(int(front and i >= 17)); U += [(s / a * w / old * .7 + seed * .13, t / b * h / old * .7 + seed * .21) for s, t in q]
    o = kit.mesh('leaf', V, F, U, ['linen', 'linen_old'], I, 60); import bmesh; m = bmesh.new(); m.from_mesh(o.data); bmesh.ops.remove_doubles(m, verts=m.verts, dist=2e-5); bmesh.ops.recalc_face_normals(m, faces=m.faces); m.to_mesh(o.data); m.free(); return o
WF, HF = .086, .070; leaves = [leaf(WF, HF, .0030, 0, 1, True), leaf(WF + .005, HF + .006, .0030, .0048, 2, False), leaf(WF + .001, HF + .011, .0030, .0096, 3, False), leaf(WF + .008, HF + .004, .0030, .0140, 4, False)]
x = WF * (17 / 26 - .5) - .0016; y = -HF / 2 + .005; marks = []
while y < HF / 2 - .008: l = .0052 + rng.uniform(-.0008, .0008); f = lambda y: droop(x + rng.uniform(-.0004, .0004), y, .0025 * math.sin(x * 38 + 1) * (1 - y * 2 / HF) / 2 - .0021 - .0022 * noise.noise((x * 45, y * 45, 1)) - .0012 * noise.noise((x * 130 + y * 60, y * 40, 6)) - .0005); marks.append((f(y), f(y + l), 0)); y += l + .0042
folded = kit.join('folded', leaves + stitches(marks, unity((0, 0, -1)))); kit.export('cloth_folded', [folded])

if 'look' in args:
    folder = args[args.index('look') + 1]; os.makedirs(folder, exist_ok=True)
    kit.dress({'oar': ('Boat/oar', (1, 1, 1), 1), 'linen': ('Camp/cloth', (.62, .55, .43), .1), 'linen_old': ('Camp/cloth', (.40, .37, .30), .1), 'rope': (None, (.55, .47, .33), .1)}, os.path.dirname(boat))
    kit.sky((.7, .5, .4), 4)
    for o, at in ((grip, (0, -.542, .3)), (strap, (.3, 0, .3)), (cloth, (.9, 0, .3)), (folded, (1.5, 0, .3))): o.data.transform(kit.Matrix.Translation(at))
    for i, (eye, at, lens) in enumerate((((.16, .02, .40), (0, 0, .3), 38), ((.3, -.15, .33), (.3, 0, .3), 28), ((.9, -.38, .75), (.9, 0, .28), 42), ((1.47, .22, .33), (1.5, 0, .3), 32))): kit.shoot(f'{folder}/{i}.jpg', eye, at, lens, (1200, 800), 32)
print('GEAR DONE')
