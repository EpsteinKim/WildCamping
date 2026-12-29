"""Blender: the forked stick a waiting rod lies in, peeled by hand at the fire (Making) and pushed into the bank (Rests): the stick, the bark that comes off it, and a strip of it in the fingers.
Tools/blender.sh --factory-startup -b -P Tools/make_rodfork.py -- Assets/Art/Camp [look <folder>]
After photographs of a forked twig, of mulberry bark drawn off in ribbons and of sticks peeled by beavers: smooth cream wood with small knots, a swelling under the fork, one prong going on as the stem does, a torn edge where
the bark stays on. Pictures are the camp's own: `pole` for the bark, `split` for the wood. Origin in the crotch, the shaft down."""
import sys, os, math
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), 'camp'))
import kit
from kit import *
args = sys.argv[sys.argv.index('--') + 1:]
kit.out = os.path.abspath(args[0]); clean()
LONG, BARK, PEELED = .78, .0009, -.215   # how long the shaft is, how thick the bark, down to where it is peeled
parts = branch([(.030, .012, -LONG), (.014, -.004, -.60), (-.006, .003, -.42), (.004, -.003, -.25), (0, .001, -.10), (0, 0, -.030), (.010, 0, .006), (.027, .002, .040), (.036, .003, .088)], .0112, .0062, 21, 16, 0)
side_ = branch([(.0005, 0, -.040), (-.005, 0, -.010), (-.019, -.001, .018), (-.036, -.003, .046), (-.042, -.004, .074)], .0082, .0054, 27, 14, 0)
for v in side_[0].data.vertices:   # it grows out of the stem, no end of it stands on the outside
    k = ease(-.004, -.034, v.co.z) * .6; v.co.x *= 1 - k; v.co.y *= 1 - k
parts += side_
fork = join('rodfork', parts); me = fork.data
for v in me.vertices:   # the wood swells where the two part
    k = math.exp(-((v.co.z + .022) / .020) ** 2); v.co.x *= 1 + .25 * k; v.co.y *= 1 + .16 * k
    for at, big in (((.010, -.008, -.13), .0022), ((-.010, .004, -.30), .0026), ((.034, -.004, .045), .0020), ((-.031, -.006, .036), .0017), ((.012, .007, -.47), .0028)):   # where a twig sat: a bump on one side, not a ring
        far = (v.co - Vector(at)).length; v.co += v.normal * big * math.exp(-(far / .0075) ** 2)
me.update()
torn = lambda x, y: PEELED + .010 * math.sin(math.atan2(y, x) * 2 + 1) + .006 * math.sin(math.atan2(y, x) * 5) - .02 * max(0, math.cos(math.atan2(y, x) - 2.2)) ** 6
under = lambda z, x, y: z < torn(x, y)
normals = [v.normal.copy() for v in me.vertices]; cap = [p.material_index for p in me.polygons]
bark = copy(fork, 'rodfork_bark')
for v, n in zip(bark.data.vertices, normals): v.co += n * BARK
b = bmesh.new(); b.from_mesh(bark.data); bmesh.ops.delete(b, geom=[f for f in b.faces if under(f.calc_center_median().z, *f.calc_center_median()[:2]) or f.material_index == 1], context='FACES'); b.to_mesh(bark.data); b.free()
low = set()
for p in me.polygons:
    if under(p.center.z, *p.center[:2]): low |= set(p.vertices)
    elif cap[p.index] == 0: p.material_index = 1   # peeled
for i in low: me.vertices[i].co += normals[i] * BARK
# The wood's picture is of split faces, coarser than a peeled stick: drawn along the stem, wide round it.
uv = me.uv_layers[0].data
for p in me.polygons:
    if p.material_index == 1 and cap[p.index] == 0:
        for l in p.loop_indices: uv[l].uv = (uv[l].uv[0] * .055 + .1, uv[l].uv[1] * .45)
fork = distances('rodfork', fork, (3600, 800, 170)); bark = distances('rodfork_bark', bark, (2400,))
# A strip: held in the fingers at the origin, its other end still on the stem above, its short free end curling away below.
V, F, U, I = [], [], [], []; n = 26; rng = np.random.default_rng(3); t = np.linspace(0, 1, n)
at = curve([(.010, 0, -.016), (.016, 0, -.010), (.009, 0, -.002), (0, 0, .004), (-.006, 0, .020), (-.010, 0, .040), (-.011, 0, .056)], 5); at = at[np.linspace(0, len(at) - 1, n).astype(int)]
wide = .0062 * (1 - .75 * np.abs(2 * t - 1) ** 5) * (1 + .09 * np.sin(t * 17) + .06 * np.sin(t * 41))
d = np.gradient(at, axis=0); d /= np.linalg.norm(d, axis=1)[:, None]; out_ = np.cross((0, 1, 0), d)
for side, mat in ((1, 0), (-1, 1)):
    base = len(V)
    for i in range(n):
        for j, q in enumerate((-1, -.4, .4, 1)): V.append(at[i] + np.array((0, q * wide[i], 0)) + out_[i] * (.0011 * (1 - q * q) + side * .00025))
    for i in range(n - 1):
        for j in range(3):
            a = base + i * 4 + j; q = (a, a + 1, a + 5, a + 4) if side > 0 else (a, a + 4, a + 5, a + 1); F.append(q); I.append(mat)
            for c in q: r, k = divmod(c - base, 4); U.append((k / 3 * .16, r / n * .14))
strip = distances('barkstrip', mesh('barkstrip', V, F, U, ['pole', 'split'], I), (400,))
if 'look' in args:
    folder = args[args.index('look') + 1]; os.makedirs(folder, exist_ok=True); dress({'split': ('split', (1.35, 1.33, 1.2), .8)}); sky()
    move(bark, Matrix.Translation((.16, 0, 0))); move(strip, Matrix.Translation((.27, 0, 0)))
    for o in (fork, bark, strip): move(o, Matrix.Translation((0, 0, .5)))
    shoot(f'{folder}/fork_0.jpg', (.13, -.55, .52), (.13, 0, .46), 40); shoot(f'{folder}/fork_1.jpg', (-.25, -.22, .62), (0, 0, .49), 40); shoot(f'{folder}/fork_2.jpg', (.1, -1.3, .5), (.1, 0, .2), 45)
