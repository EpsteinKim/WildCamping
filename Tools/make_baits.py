"""Blender: the two baits seen closest, the grasshopper and the worm (hopper.fbx, worm.fbx, each with _d, _n, _m .png).
Tools/blender.sh --factory-startup -b -P Tools/make_baits.py -- Assets/Art/Tackle <scan.glb> [look <folder>]
The grasshopper is a scan of a real one, a female Oxya japonica (CC0, ffish.asia / floraZia.com; see CREDITS.md): the colour cube beside it is left out, the rest thinned, its colour and shape baked onto one picture.
A dried one has lost its green and its wings are bleached: both are given back after photographs of living ones.
The worm is a swept tube, as a worm is, 68 mm long; everything else is in its picture, after photographs of Lumbricus: dark purple-red from the head to behind the saddle, then paler, pink and let through by light at the tail, darker on the back.
Unity has y up and z along, the head at +z; the grasshopper stands on y = 0. Threaded.cs bends both round the hook."""
import sys, os
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), 'camp'))
import kit
from kit import *
args = sys.argv[sys.argv.index('--') + 1:]; kit.out = os.path.abspath(args[0]); clean()
LONG = .0375  # of the grasshopper with its feelers, as the one before: hand and hook hold it by its length

# ---------------------------------------------------------------- the grasshopper
def half(a): return (a[::2, ::2] + a[1::2, ::2] + a[::2, 1::2] + a[1::2, 1::2]) / 4
def sweep(o, least):
    """What hangs together by fewer faces than this goes."""
    b = bmesh.new(); b.from_mesh(o.data); seen = set(); crumbs = []
    for f in b.faces:
        if f in seen: continue
        part = [f]; seen.add(f)
        for g in part:
            for h in {h for e in g.edges for h in e.link_faces} - seen: seen.add(h); part.append(h)
        if len(part) < least: crumbs += part
    bmesh.ops.delete(b, geom=crumbs, context='FACES'); b.to_mesh(o.data); b.free()
def grasshopper(path):
    bpy.ops.import_scene.gltf(filepath=path); parts = [o for o in bpy.data.objects if o.type == 'MESH' and len(o.data.polygons) > 100]  # the cube has 12
    for o in parts: o.data.transform(o.matrix_world)
    for o in parts: o.parent = None; o.matrix_world = Matrix()
    high = join('high', parts); b = bmesh.new(); b.from_mesh(high.data); bmesh.ops.remove_doubles(b, verts=b.verts, dist=1e-5); b.to_mesh(high.data); b.free()
    v = np.array([p.co[:] for p in high.data.vertices]); lo, hi = v.min(0), v.max(0); k = LONG / (hi[0] - lo[0])
    # Head from -x to -y, which is Unity's +z; the middle of the thing over the origin.
    move(high, Matrix.Scale(k, 4) @ Matrix.Rotation(math.pi / 2, 4, 'Z') @ Matrix.Translation((-(lo[0] + hi[0]) / 2, -np.median(v[:, 1]), -lo[2])))
    # All six feet on the ground.
    v = np.array([p.co[:] for p in high.data.vertices]); fore, hind = v[v[:, 1] < 0], v[v[:, 1] > .004]; f, h = fore[fore[:, 2].argmin()], hind[hind[:, 2].argmin()]
    move(high, Matrix.Rotation(-math.atan2(h[2] - f[2], h[1] - f[1]), 4, 'X')); v = np.array([p.co[:] for p in high.data.vertices]); high.data.transform(Matrix.Translation((0, 0, -v[:, 2].min()))); v[:, 2] -= v[:, 2].min()
    for o in [o for o in bpy.data.objects if o is not high]: bpy.data.objects.remove(o)
    # The feelers are too thin to be woven: swept anew along the scan's own, a tenth of a millimetre thick.
    def feeler(p, side): return p[1] < -.0148 and p[0] < -.0006 if side < 0 else p[1] < -.0152 and p[0] > .0010
    paths = []
    for side in (-1, 1):
        w = np.array([p for p in v if feeler(p, side)]); root = w[np.abs(w[:, 0] - .0003).argmin()]; far = np.linalg.norm(w - root, axis=1)
        paths.append([root + (0, .0004, -.0001)] + [w[np.abs(far - d).argsort()[:16]].mean(0) for d in np.linspace(.0003, far.max() - .0001, 7)])
    # Crumbs and folds of the scan do not let it be thinned: the crumbs go, and the skin is woven anew.
    low = copy(high, 'low'); sweep(low, 500)
    apply(low, 'DISPLACE', strength=.00004, mid_level=0); apply(low, 'REMESH', mode='VOXEL', voxel_size=.00007)  # claws a little thicker, or they are torn
    b = bmesh.new(); b.from_mesh(low.data); bmesh.ops.delete(b, geom=[f for f in b.faces if any(feeler(f.calc_center_median(), k) for k in (-1, 1))], context='FACES'); b.to_mesh(low.data); b.free()  # only now: through a hole the weave runs out
    print('WOVEN', tris(low), flush=True); apply(low, 'DECIMATE', ratio=7600 / tris(low))
    sweep(low, 60)
    low = join('low', [low] + [tube(curve(p, 3), np.linspace(.00013, .00007, 22), 5, 'hopper') for p in paths])
    while low.data.uv_layers: low.data.uv_layers.remove(low.data.uv_layers[0])
    low.data.uv_layers.new(name='UVMap'); only(low); bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT')
    bpy.ops.uv.smart_project(angle_limit=math.radians(66), island_margin=.004); bpy.ops.object.mode_set(mode='OBJECT')
    low.data.materials.clear(); low.data.materials.append(material('hopper')); low.data.polygons.foreach_set('material_index', [0] * len(low.data.polygons)); low.data.polygons.foreach_set('use_smooth', [True] * len(low.data.polygons))
    p = bake(low, high, 'hopper', 1024, reach=.0004, kinds=('EMIT', 'NORMAL', 'AO'), samples=32); high.hide_render = True
    c = p['EMIT'].astype(float)  # a float picture: linear
    # Alive again: what was yellow turns to leaf green, what was bleached to the brown of a wing.
    most = np.maximum(c.max(-1), 1e-4); grey = c.mean(-1, keepdims=True); leaf = ease(.12, .5, 1 - c[..., 2] / np.maximum(c[..., 1], 1e-4)) * ease(-.42, -.14, (c[..., 1] - c[..., 0]) / most) * ease(.03, .12, most)
    dull = (1 - ease(.10, .45, (c.max(-1) - c.min(-1)) / most)) * ease(.05, .16, most)
    c = mix(c, grey * np.array((.70, 1.38, .22)), leaf * .80); c = mix(c, grey * np.array((.86, .62, .36)), dull * .8 * (1 - leaf)); c = np.clip(c, .012, .55)
    c, n, a = half(c), half(p['NORMAL']) * 2 - 1, half(p['AO'])[..., 0]; n /= np.maximum(np.linalg.norm(n, axis=-1, keepdims=True), 1e-4)
    light = half(leaf[..., None])[..., 0]
    save('hopper_d.png', srgb(c)); save('hopper_n.png', n * .5 + .5); save('hopper_m.png', mask(np.clip(a, .25, 1), .42 + .16 * light + .1 * (c.mean(-1) < .03)))
    bpy.data.objects.remove(high)
    for m in [m for m in bpy.data.materials if m.name != 'hopper']: bpy.data.materials.remove(m)
    return distances('hopper', low, (8100, 2000, 600))

# ---------------------------------------------------------------- the worm
RINGS, L = 128, .068
def worm():
    W, H = 256, 2048; rng = np.random.default_rng(4)
    t = ((np.arange(H) + .5) / H)[:, None]; q = ((np.arange(W) + .5) / W)[None, :]   # t: 0 the tail, 1 the head; q: round it, .25 the back
    back = .5 + .5 * np.sin(q * TAU)
    # Segments are not all alike: widest before the saddle, crowded at the tail.
    x = 1 - t[:, 0]; seg = RINGS * (.82 * x + .18 * x ** 3) + .12 * np.sin(x * 37) + .1 * np.sin(x * 83); f = (seg % 1)[:, None]; which = np.floor(seg).astype(int)
    own = rng.normal(0, 1, RINGS + 4)[which][:, None]
    groove = np.exp(-(np.minimum(f, 1 - f) / .13) ** 2); second = np.exp(-((f - .5) / .10) ** 2)   # each has a deep furrow and a faint one across its middle
    skin = noise(rng, (H, W), 5, 3); fine = noise(rng, (H, W), 1.2, 1.6); long = noise(rng, (H, W), 40, 10); saddle = ease(.645, .685, t + .006 * long) * ease(.785, .745, t + .006 * long)
    h = -.034 * groove * (1 - .75 * saddle) * (1 + .25 * own) - .012 * second * (1 - saddle) + .009 * skin + .005 * fine + .008 * saddle * noise(rng, (H, W), 3, 9)   # mm
    n = bumps(h, (TAU * 2.1 / W, L * 1000 / H))
    front = ease(.35, .95, t); dark = np.array((.105, .030, .034)); red = np.array((.27, .085, .066)); pink = np.array((.50, .235, .185)); pale = np.array((.58, .33, .26)); band = np.array((.33, .118, .075))
    c = mix(np.broadcast_to(pink, (H, W, 3)), red, np.clip(ease(.12, .62, t) + .10 * long, 0, 1) * np.ones((1, W))); c = mix(c, dark, front * (.35 + .65 * back)); c = mix(c, pale, .55 * (1 - back) ** 2 * (1 - .55 * front))
    vessel = np.exp(-((q - .25 + .004 * np.sin(t * 60)) / .018) ** 2) * (1 - ease(.5, .7, t)); c = mix(c, (.20, .028, .030), .55 * vessel)   # the blood runs in a line down the back
    c = mix(c, band, saddle * (.45 + .3 * (1 - back))); c = c * (1 - .15 * groove * (1 - .7 * saddle) + .08 * own * (1 - .6 * saddle) + .10 * skin)[..., None]
    gut = np.exp(-((q - .5) / .3) ** 2) * ease(.55, .35, t) * ease(-.2, 1.2, noise(rng, (H, W), 26, 14)); c = mix(c, (.10, .055, .035), .32 * gut)   # earth in it shows through behind
    save('worm_d.png', srgb(np.clip(half(c) * .74, .012, .8))); n = half(n) * 2 - 1; save('worm_n.png', n / np.linalg.norm(n, axis=-1, keepdims=True) * .5 + .5); save('worm_m.png', half(mask(1 - .45 * groove * (1 - saddle), np.clip(.80 - .16 * groove + .03 * skin - .06 * saddle, 0, 1))))
    def at(t): return np.array((math.sin(t * 7) * .008, -(t - .5) * L, .0024 + .0006 * math.sin(t * 11)))
    def radius(t):
        r = .0023 * max(0, math.sin(math.pi * min(max(t, .0006), .9994))) ** .32 * (.84 + .24 * float(ease(.1, .75, t)))
        return r * (1 + .10 * float(ease(.65, .68, t) * ease(.78, .75, t))) * (1 - .12 * float(ease(.93, 1, t))) * (1 + .05 * math.sin(t * 23) + .035 * math.sin(t * 41 + 1))
    lods = []
    for along, sides in ((110, 14), (56, 8), (22, 5)):
        ts = np.linspace(0, 1, along); ts = ts - .72 * np.sin(ts * TAU) / TAU; up_ = np.clip(ts, .002, .998); V, F, U = [], [], []  # closer at the ends, which are round
        for u in ts:
            p = at(u); d = at(min(1, u + .004)) - at(max(0, u - .004)); d /= np.linalg.norm(d); s = np.cross(d, (0, 0, 1)); s /= np.linalg.norm(s); up = np.cross(s, d); flat = 1 - .22 * float(ease(.3, .05, u))
            V += [p + (s * math.cos(a) * (2 - flat) + up * math.sin(a) * flat) * radius(u) for a in np.arange(sides) * TAU / sides]
        for i in range(along - 1):
            for k in range(sides): j = (k + 1) % sides; F.append((i * sides + k, i * sides + j, (i + 1) * sides + j, (i + 1) * sides + k)); U += [(k / sides, up_[i]), ((k + 1) / sides, up_[i]), ((k + 1) / sides, up_[i + 1]), (k / sides, up_[i + 1])]
        for i, ring in ((0, range(sides - 1, -1, -1)), (along - 1, range(sides))): F.append([i * sides + k for k in ring]); U += [(.25 + .03 * math.cos(k / sides * TAU), abs(i / (along - 1) - .006) + .004 * math.sin(k / sides * TAU)) for k in ring]
        o = mesh('worm', V, F, U, ['worm'], sharp=180); b = bmesh.new(); b.from_mesh(o.data); bmesh.ops.recalc_face_normals(b, faces=b.faces); b.to_mesh(o.data); b.free(); lods.append(o)
    return export('worm', lods)

hopper = grasshopper(os.path.abspath(args[1])); w = worm()
if 'look' in args:
    folder = args[args.index('look') + 1]; os.makedirs(folder, exist_ok=True); w.location.x = .03; hopper.location.x = -.005
    dress({'hopper': ('hopper', (1, 1, 1), 1), 'worm': ('worm', (1, 1, 1), 1)}); sky(floor=True)
    for i, (eye, at, lens) in enumerate((((-.09, -.02, .035), (0, 0, .006), 28), ((.0, -.05, .10), (.0, 0, .004), 28), ((.045, -.06, .07), (.03, 0, .002), 40), ((.05, -.045, .02), (.03, -.022, .002), 28))): shoot(f'{folder}/{i}.jpg', eye, at, lens, (1100, 800), 64)
print('BAITS MADE', flush=True)
