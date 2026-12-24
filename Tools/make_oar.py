"""Blender: the boat's oar, one piece of wood with a leather where it turns in the rowlock, all on one picture of its own.
Tools/blender.sh --factory-startup -b -P Tools/make_oar.py -- Assets/Art/Boat <folder with diff.jpg, nor_gl.jpg, rough.jpg of Poly Haven's hinoki_planks at 4k> [look <folder>]
Origin where it lies in the rowlock, the blade to +z and upright, in Unity's axes and metres. The hands hold it round z -.63 to -.5, radius 16.5 mm (Boat.Grip).
The picture, 512 by 2048: on the left the shaft from the end of the handle to 38 cm outside the rowlock, all round, 20 px/cm, the leather in its place;
on the right the shaft further out (10 px/cm along) and over it the blade (16 px/cm), both faces alike. No texel is used twice on one side."""
import bpy, sys, os, math
import numpy as np
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), 'camp'))
import kit
from kit import picture, save, linear, srgb, mix, ease, noise, over, bumps, mask, sample, TAU

args = sys.argv[sys.argv.index('--') + 1:]; out = kit.out = os.path.abspath(args[0]); src = os.path.abspath(args[1]); kit.clean()
W, H = 512, 2048
END, CUT, NECK, TIP = -.645, .379, 1.33, 2.004         # metres along the oar: the handle's end, where the left column stops, where the blade begins, its tip
A, B0, B1, LOW, HIGH = 296, 304, 510, 930, 944           # columns and rows of the picture
HALF = .069                                              # the blade's half width in the picture
rng = np.random.default_rng(12); y, x = np.mgrid[0:H, 0:W] + .5
near, far, blade = x < (A + B0) / 2, (x > (A + B0) / 2) & (y < (LOW + HIGH) / 2), (x > (A + B0) / 2) & (y > (LOW + HIGH) / 2)
z = np.where(near, END + y / H * (CUT - END), np.where(far, CUT + y / LOW * (NECK - CUT), NECK + (y - HIGH) / (H - HIGH) * (TIP - NECK)))
s = np.where(near, x / A, (x - B0) / (B1 - B0)); wide = np.where(blade, (s - .5) * 2 * HALF, 0)   # share of the way round, or across the blade in metres

# ---------------------------------------------------------------- the wood: two plain boards of the scan, the one with the flames for the blade
def board(top, bottom, start, length):
    """A board of the scan by its place in its picture (shares from above); `start`: where along it the oar begins."""
    def get(kind):
        p = picture(f'{src}/{kind}.jpg')[..., :3]; u = start + length
        def at(q): return sample(p, u, 1 - (top + (bottom - top) * q))
        t = ease(0, .13, s)[..., None]; return at((s % 1) / 1.13 + .115) * t + at(s / 1.13 + 1 / 1.13 * .999 + .0) * (1 - t) if wraps else at(s)
    return get
SIDE = 1.89
wraps = True; shaft = board(583 / 1500, 684 / 1500, 300 / 1500, np.where(near, z - END, (CUT - END) + (z - CUT) * .8) / SIDE)
wraps_shaft = {k: shaft(k) for k in ('diff', 'nor_gl', 'rough')}
wraps = False; leaf = board(352 / 1500, 456 / 1500, 700 / 1500, (z - NECK) / SIDE)
pick = {k: np.where(blade[..., None], leaf(k), wraps_shaft[k]) for k in wraps_shaft}
c, n, dull = linear(pick['diff']), pick['nor_gl'], pick['rough'][..., 0]; n = np.stack([n[..., 1], 1 - n[..., 0], n[..., 2]], -1)
m = lambda *r: noise(rng, (H, W), *r)
lum = c.mean(-1); grain = lum / kit.blur(lum, 60, 12)   # the fibres without the board's own light and shade

# ---------------------------------------------------------------- what the years did: grey where sun and rain had it, brown under the hands and the leather, checks at the tip
honey = (c * .5 + lum[..., None] * .5) * np.array((1.10, .93, .76)) * .74; silver = np.array((.122, .111, .095)) * grain[..., None] ** 2.1
held = ease(-.36, -.47, z + .03 * m(60, 14)); greasy = np.exp(-((np.abs(z) - .08) / .055).clip(0) ** 2) * (np.abs(z) > .07)
grey = np.clip(.80 + .13 * m(150, 14) + .07 * m(40, 3) - .75 * held - .55 * greasy, 0, 1); wood = mix(honey, silver, grey)
wood *= (1 + .09 * m(110, 16) + .05 * m(14, 1.2))[..., None]
wood *= (1 - ease(1.3, 2.6, m(60, 1.0)) * .38 * (1 - held))[..., None]                       # weathered fibres that stand open, dark with dirt
wood = wood * mix(np.ones(3), (.50, .43, .37), held) * (1 - .30 * held * ease(.2, 1.6, m(34, 9)))[..., None] * mix(np.ones(3), (.56, .49, .42), greasy)
soaked = ease(1.02, 1.42, z + .05 * m(50, 9)); wood *= mix(np.ones(3), (.76, .77, .72), soaked)   # it stands in water every day
edge = blade * ease(HALF * .72, HALF * .95, np.abs(wide)) + ease(1.955, 1.995, z + .006 * m(6, 6)); edge = np.clip(edge + .25 * m(8, 5) * (edge > .05), 0, 1); wood *= (1 + .38 * edge * blade)[..., None]   # knocked pale on stones
deep = np.zeros((H, W))
def check(at, start, end, half, column, size):
    """A crack along the grain: a dark hair that wanders a little and runs out at both ends."""
    q = np.linspace(0, 1, 60); way = np.cumsum(np.random.default_rng(int(at * 1e4) + 3).standard_normal(60)) * .00035; line = np.interp(z, start + (end - start) * q, way); t = np.clip((z - start) / (end - start), 0, 1)
    fade = np.where((z > start) & (z < end), np.minimum(1, 6 * np.minimum(t, 1 - t if end < 1.99 else 1)), 0); return column * fade * np.exp(-(((s - at) * size - line) / half) ** 2)
for at, a, b in ((.31, 1.86, 2.01), (.57, 1.79, 2.01), (.83, 1.90, 2.01), (.44, 1.45, 1.61)): deep += check(at, a, b, .0007, blade, 2 * HALF)
for at, a, b in ((.18, -.33, -.12), (.62, -.44, -.27), (.36, .12, .33), (.88, .17, .37)): deep += check(at, a, b, .00055, near, .148)
for at, a, b in ((.3, .52, .83), (.7, .9, 1.22)): deep += check(at, a, b, .0008, far, .13)
wood *= (1 - .80 * np.clip(deep, 0, 1))[..., None]
smooth = np.clip(.16 + .25 * (1 - dull) + .34 * held + .22 * greasy + .06 * soaked - .06 * edge, .05, .9)
height = .10 * (grain - 1) * 4 * (1 - .8 * held) - .9 * np.clip(deep, 0, 1) + .02 * m(3, 1) * (1 - held)
bump = over(mix(n, (.5, .5, 1), .35 + .5 * held), bumps(height, (.5, .5)))

# ---------------------------------------------------------------- the leather: oxhide, oiled, scuffed pale where it turns in the iron, its seam upwards with a cross stitch
hide = near & (np.abs(z) < .0815); cell, seam_, own = kit.cells(np.random.default_rng(4), 256, 74, 74, 256, .9); pores = np.tile(seam_, (H // 256, W // 256))
skin = np.array((.060, .032, .018)) * (1 + .22 * m(26, 22) + .10 * m(5, 5))[..., None] * (.62 + .38 * ease(0, 1.2, pores))[..., None]
rubbed = np.exp(-(z / .030) ** 2) * np.clip(.55 + .20 * m(1.5, 26) + .16 * m(9, 30) + .3 * np.cos(TAU * (s - .75)), 0, 1); skin = mix(skin, (.120, .078, .050), .6 * rubbed) * (1 - .45 * ease(.070, .0795, np.abs(z)))[..., None]
off = (s - .25) * .148; joint = np.exp(-(off / .0008) ** 2); step = (z / .009 + .5) % 1 - .5
stitch = (np.abs(off) < .0062) * np.exp(-(((step * .009 - off * .55 * np.sign(np.floor(z / .009 + .5) % 2 - .5)) / .00075) ** 2)); hole = np.exp(-((np.abs(off) - .0062) / .0009) ** 2 - (step * .009 / .001) ** 2)
skin = mix(skin * (1 - .8 * np.clip(joint + hole, 0, 1))[..., None], np.array((.30, .235, .15)) * (.8 + .2 * m(2, 2))[..., None], np.clip(stitch, 0, 1))
rise = .10 * ease(0, 1.4, pores) - .55 * joint + .45 * stitch - .5 * hole + .10 * m(30, 4) * .5
t = hide.astype(float); colour = mix(wood, skin, t); smooth = np.where(hide, np.clip(.40 + .20 * rubbed - .22 * stitch - .1 * joint, 0, 1), smooth); bump = mix(bump, bumps(rise, (.5, .5)), t)
shade = 1 - .5 * np.exp(-(np.abs(np.abs(z) - .0815) / .006) ** 2) * near * ~hide - .5 * np.clip(deep, 0, 1); colour *= (1 - .35 * (1 - shade))[..., None]
save('oar_d.jpg', srgb(colour)); save('oar_n.jpg', bump); save('oar_m.png', mask(np.clip(shade, 0, 1), smooth, 1))

# Water on it, laid on as long as it has not dried (Boat.soaked): red under .5 darkens, blue over .5 makes it shine. The blade is wet all over, the neck in runs.
k = 8; zz = z[k // 2::k, k // 2::k]; r2 = np.random.default_rng(6); f = lambda *r: noise(r2, zz.shape, *r); wet = ease(1.16, 1.36, zz + .09 * f(9, 1.5) + .03 * f(2, 1)) * (.86 + .14 * np.clip(f(6, 3), -1, 1)) * ~near[k // 2::k, k // 2::k]
save('oar_wet.png', np.stack([.5 - .39 * wet, np.full_like(wet, .5), .5 + .42 * wet, np.full_like(wet, .5)], -1))

# ---------------------------------------------------------------- the form
N = 24; q = np.arange(N) * TAU / N
half = lambda z: np.interp(z, (1.33, 1.38, 1.5, 1.68, 1.94, 1.975, 1.992, 2), (.0190, .022, .050, .066, .065, .060, .050, .040)); ridge = lambda z: np.interp(z, (1.33, 1.38, 1.55, 1.8, 2), (.0190, .018, .0135, .0085, .006))   # the shaft flattens into the ridge of the blade
V, F, U = [], [], []
def strip(rings, where, u):
    """Rings joined one to the next; `where`: z to a share of the picture's height, `u(point, share round)`: across it."""
    b = len(V); V.extend((-p[0], -p[2], p[1]) for r in rings for p in r)
    for i in range(len(rings) - 1):
        for a in range(N):
            j = (a + 1) % N; F.append((b + i * N + a, b + i * N + j, b + (i + 1) * N + j, b + (i + 1) * N + a))
            U.extend((u(rings[r][e % N], e / N) / W, where(rings[r][0][2]) / H) for r, e in ((i, a), (i, a + 1), (i + 1, a + 1), (i + 1, a)))
rows_near, rows_far, rows_blade = (lambda z: (z - END) / (CUT - END) * H), (lambda z: (z - CUT) / (NECK - CUT) * LOW), (lambda z: HIGH + (z - NECK) / (TIP - NECK) * (H - HIGH))
turn = lambda z, r: [(r * math.cos(a), r * math.sin(a), z) for a in q]; round_ = lambda left, right: lambda p, e: left + (right - left) * e
strip([turn(z, r) for z, r in ((-.6400, .0001), (-.6398, .0075), (-.6385, .0118), (-.6355, .0147), (-.6300, .0165), (-.565, .0168), (-.5, .0165), (-.482, .0180), (-.462, .0215), (-.445, .0227), (-.3, .0235), (0, .0235), (CUT, .0222))], rows_near, round_(0, A))
strip([turn(z, r) for z, r in ((CUT, .0222), (.6, .021), (1.0, .0198), (1.28, .0188), (NECK, .0190))], rows_far, round_(B0, B1))
rings = []
for l in (NECK, 1.36, 1.40, 1.45, 1.5, 1.56, 1.63, 1.7, 1.78, 1.86, 1.94, 1.975, 1.992, 2):
    flat = float(ease(1.33, 1.56, l)); ring = []
    for a in q:
        e, g = math.cos(a), math.sin(a); rim = .0035 + (ridge(l) - .0035) * math.exp(-(g * half(l) / .017) ** 2)   # a ridge down the middle, thin towards the edges
        ring.append((ridge(l) * e * (1 - flat) + math.copysign(rim * abs(e) ** .45, e) * flat, half(l) * g, l))
    rings.append(ring)
rings.append([(p[0] * .05, p[1] * .9, 2.0015) for p in rings[-1]])
strip(rings, rows_blade, lambda p, e: B0 + (B1 - B0) * (.5 + p[1] / 2 / HALF))
strip([turn(z, r) for z, r in ((-.0805, .0225), (-.0800, .0252), (-.0780, .0268), (0, .0270), (.0780, .0268), (.0800, .0252), (.0805, .0225))], rows_near, round_(0, A))
oar = kit.mesh('oar', V, F, U, ['oar'], sharp=60)
import bmesh
b = bmesh.new(); b.from_mesh(oar.data); bmesh.ops.remove_doubles(b, verts=b.verts, dist=1e-6); bmesh.ops.recalc_face_normals(b, faces=b.faces); b.to_mesh(oar.data); b.free()
kit.export('oar', [oar, kit.thinned(oar, 'far', 300)])
if 'look' in args:
    folder = args[args.index('look') + 1]; os.makedirs(folder, exist_ok=True); kit.dress({'oar': ('oar', (1, 1, 1), 1)}); kit.sky((.7, .5, .4), 4)
    oar.data.transform(kit.Matrix.Translation((0, 0, .35)))
    for i, (eye, at, lens) in enumerate((((.45, .95, .95), (0, .30, .35), 45), ((.28, .55, .75), (0, .56, .35), 32), ((.25, .02, .72), (0, .0, .36), 32), ((1.0, -1.5, .75), (0, -1.6, .35), 45))): kit.shoot(f'{folder}/{i}.jpg', eye, at, lens, (1300, 860), 32)
print('OAR DONE')
