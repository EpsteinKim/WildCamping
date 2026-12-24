"""Blender: the red wool blanket airing by the tent, by which the camp is known from the boat 90 m off: hung by simulation over a sagging rope between two pairs of crossed poles.
Tools/blender.sh --factory-startup -b -P Tools/make_airer.py -- Assets/Art/Camp [wool] [shape] [view <folder>]
A single camp blanket, 2.0 m over the rope (across the picture) and 1.5 m along it, 5 mm thick; the longer part hangs on the side of the lake (-x)."""
import sys, os
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import make_tent, kit
from make_tent import *
args = sys.argv[sys.argv.index('--') + 1:]
LONG, WIDE, HIGH, POST, SAG = 2.0, 1.5, 1.72, 1.12, .075
def rope_at(y): return HIGH - SAG * (1 - (min(abs(y), POST) / POST) ** 2)

def wool():
    """Fulled wool, 1024 px: threads felted together, two cream bands at each end, a yarn sewn round the ends."""
    N = 1024; rng = np.random.default_rng(31); m = lambda *r: noise(rng, (N, N), *r); j, i = (np.mgrid[0:N, 0:N] + .5) / N; x, y = i * LONG, j * WIDE; MM = (LONG * 1000 / N, WIDE * 1000 / N)
    end = np.minimum(x, LONG - x); side = np.minimum(y, WIDE - y); weft = .0012 * m(50, 50) + .0005 * m(2, 1)   # a band's edge runs with the weft
    red, cream, dark = (linear(np.array(c) / 255) for c in ((112, 33, 29), (190, 174, 142), (62, 26, 23)))
    band = ease(-.001, .001, end + weft - .13) * ease(.001, -.001, end + weft - .30) + ease(-.001, .001, end + weft - .345) * ease(.001, -.001, end + weft - .385)
    c = mix(np.broadcast_to(red, (N, N, 3)), cream, np.clip(band, 0, 1))
    # Yarns of uneven dye, neps and pilling; a little faded along the middle fold, grey where hands and the ground touch the ends.
    c = c * (1 + .015 * m(.6, 9) + .02 * m(9, .6) + .06 * m(1, 1) + .05 * m(3, 3) + .05 * m(60, 60))[..., None]; c = mix(c, c * .8 + cream * .1, .35 * np.exp(-((x - LONG / 2) / .09) ** 2)); c = mix(c, c * np.array((.72, .66, .58)), .5 * ease(.10, 0, end + .03 * m(20, 20)))
    c = mix(c, c * 1.35 + .02, ease(2.6, 3.4, m(.8, .8)) * .6)
    sewn = ((np.abs((y / .011) % 1 - .5) < .09) & (end < .011) | (end < .003)) | ((np.abs((x / .011) % 1 - .5) < .09) & (side < .011) | (side < .003)); c = np.where(sewn[..., None], dark * (1 + .15 * m(1, 1))[..., None], c)
    h = .20 * m(1, 1) + .22 * m(2.2, 2.2) + .04 * m(4, .6) + .5 * m(9, 9) + 1.0 * m(26, 26) + .7 * sewn
    save('blanket_d.jpg', srgb(c)); save('blanket_n.jpg', bumps(h, MM)); save('blanket_m.png', mask(np.ones((N, N)), np.clip(.09 + .015 * m(6, 6), .03, .16))[::2, ::2]); save('blanket_t.png', np.full((64, 64), .97))
if 'wool' in args: wool(); print('WOOL', flush=True)

NX, NY = 144, 108; R = .017; FRONT = 1.18   # what hangs on the side of the lake
def draped():
    """The rope sags under the wool and draws its top together: the folds run down from there."""
    V, F, U, pins = [], [], [], []; over_ = lambda t: FRONT - .105 * t + .02 * t * t   # thrown on by hand: askew, and pushed together towards one end
    for j in range(NY + 1):
        t = j / NY * 2 - 1
        for i in range(NX + 1):
            s = i / NX * LONG - over_(t); a = abs(s); top = .60 * t + .08 * t * t + .02 * math.sin(t * 7 + 1); y = top + (t * WIDE / 2 * .93 - top) * (1 - math.exp(-a / 1.1))
            loose = 1.5 - t; wave_ = loose * (.055 * perlin.noise(Vector((t * 3.4 - s * .5, 3.1, .5))) + .03 * perlin.noise(Vector((t * 7.5 + s * .4, 7.7, 2))))
            q = min(a / R, 1.37); down = max(0, a - 1.37 * R)   # round the rope and its own thickness, then down; what is bunched stands up from the rope
            V.append((math.copysign(R * math.sin(q) + down * math.sin(.20), s) + wave_ * min(1, a / .2), y, rope_at(y) + .008 - R * (1 - math.cos(q)) - down * math.cos(.20) + .27 * max(0, wave_) * math.exp(-a / .05) * (1 - t ** 8)))
            if a < .02: pins.append(len(V) - 1)
            if i < NX and j < NY: F.append((j * (NX + 1) + i, j * (NX + 1) + i + 1, (j + 1) * (NX + 1) + i + 1, (j + 1) * (NX + 1) + i)); U += [(q / NX, r / NY) for q, r in ((i, j), (i + 1, j), (i + 1, j + 1), (i, j + 1))]
    o = mesh('wool', V, F, U, ['blanket'], sharp=180); g = o.vertex_groups.new(name='pin'); g.add(pins, 1, 'REPLACE')
    rope = tube([(0, y, rope_at(y)) for y in np.linspace(-1, 1, 21)], .006, 10, 'cord'); rope.modifiers.new('c', 'COLLISION'); rope.collision.thickness_outer = .003
    m = o.modifiers.new('cloth', 'CLOTH'); s = m.settings; s.quality = 12; s.mass = .35; s.tension_stiffness = s.compression_stiffness = 40; s.shear_stiffness = 12; s.bending_stiffness = 9; s.vertex_group_mass = 'pin'; s.air_damping = 2; m.point_cache.frame_end = 160
    c = m.collision_settings; c.distance_min = .003; c.use_self_collision = True; c.self_distance_min = .004
    for i in range(1, 161): scene.frame_set(i)
    b = bpy.data.meshes.new_from_object(o.evaluated_get(bpy.context.evaluated_depsgraph_get())); w = bpy.data.objects.new('wool', b); scene.collection.objects.link(w); [bpy.data.objects.remove(q) for q in (o, rope)]; scene.frame_set(1); b.polygons.foreach_set('use_smooth', [True] * len(b.polygons)); return w

def sheet(P, far, near, beside):
    """The cloth on fewer of its own threads, so that the bands stay straight: every `far`th row, every `near`th by the rope, every `beside`th across."""
    top = int(round(FRONT / LONG * NX)); I = sorted({*range(0, NX + 1, far), *range(top - 8, top + 9, near)}); J = range(0, NY + 1, beside); n = len(I); V = [P[j, i] for j in J for i in I]; F, U = [], []
    for b in range(len(J) - 1):
        for a in range(n - 1): F.append((b * n + a, b * n + a + 1, (b + 1) * n + a + 1, (b + 1) * n + a)); U += [(I[q] / NX, J[r] / NY) for q, r in ((a, b), (a + 1, b), (a + 1, b + 1), (a, b + 1))]
    return mesh('w', V, F, U, ['blanket'], sharp=180)

if 'shape' in args:
    wool_ = draped(); P = np.array([v.co[:] for v in wool_.data.vertices]).reshape(NY + 1, NX + 1, 3)
    # Heavy cloth lets its narrow pleats run together on the way down: the simulation kept them to the hem, which came out as a flight of steps.
    for i in range(NX + 1):
        wide = 4 * min(1, float(HIGH - P[:, i, 2].mean()) / .6); r = np.arange(-21, 22); k = np.exp(-r ** 2 / (2 * wide ** 2 + 1e-6)); k /= k.sum()
        long = np.concatenate([2 * P[0, i] - P[21:0:-1, i], P[:, i], 2 * P[-1, i] - P[-2:-23:-1, i]]); P[:, i] = np.stack([np.convolve(long[:, a], k, 'valid') for a in range(3)], 1)
    # Thick wool remembers how it lay: by simulation alone every fold and both edges fell as if along a ruler.
    for j in range(NY + 1):
        for i in range(NX + 1):
            (x, y, z), down = P[j, i], HIGH - P[j, i, 2]; side = 5.3 if i < FRONT / LONG * NX else 0; n = lambda *q: perlin.noise(Vector(q)); P[j, i] += (.028 * min(1, down / .4) * n(y * 2.6, z * 2.1, .3) + .060 * min(1, down / .45) * n(y * 3.4 + .3 * z, z * .5, 9.1), .10 * min(1, down / .5) * n(y * 1.1, z * 1.9 + 3, 2.3) + .06 * abs(j / NY * 2 - 1) ** 5 * min(1, down / .25) * n(y, z * 2.6, side + 7.4), 0)   # both halves alike, or one comes through the other
    # Felted wool does not end along a ruler: the hems run in and out by a centimetre, more at the corners.
    for i, e in ((0, 1), (NX, -1)):
        for j in range(NY + 1):
            for k in range(6): P[j, i + e * k, 2] += (1 - k / 6) * (.026 * perlin.noise(Vector((j / NY * 7, i, 1.7))) + .009 * perlin.noise(Vector((j / NY * 23, i, 4.1))) + .018 * abs(j / NY * 2 - 1) ** 6)
    print('WOOL hangs', P.min((0, 1)).round(3), P.max((0, 1)).round(3), flush=True); rims, hard, thin = [], [], []
    # A bead along every edge makes the wool as thick as it is.
    def rim(p, uv, r=.0026):
        o = tube(p, r, 5, 'blanket', caps=False); l = o.data.uv_layers[0].data; far = np.linspace(0, 1, len(p)); n = 0
        for f in o.data.polygons:
            k = f.index // 5; [setattr(l[c], 'uv', uv(far[k + (q in (1, 2))], (f.index % 5 + (q > 1)) * .0005)) for q, c in enumerate(f.loop_indices)]
        rims.append(o)
    for i, u in ((0, .0005), (NX, .997)): rim(P[::2, i], lambda q, a, u=u: (u + a, q))
    for j, v in ((0, .0005), (NY, .997)): rim(P[j, ::2], lambda q, a, v=v: (q, v + a))
    for n, (i, j) in enumerate(((0, 9), (0, 31), (0, 34), (0, 77), (NX, 14), (NX, 52), (NX, 57), (NX, 96))):   # stitches that came loose
        a = P[j, i]; long = .03 + .012 * (n * 5 % 4); rim([a + np.array([.004 * math.sin(n + 4 * t), .011 * math.sin(2 * n + 3 * t) * t, .004 - long * t]) for t in np.linspace(0, 1, 5)], lambda q, a, i=i, j=j: (.0005 + a if i == 0 else .997 + a, (j + 2 * q) / NY), .0011)
    for n, e in enumerate((-1, 1)):
        y = e * POST
        for s in (-1, 1):
            a, b = Vector((s * .58, y + e * .05, -.18)), Vector((-s * .077, y + s * .021, HIGH + .24)); hard += branch([a.lerp(b, t) for t in np.linspace(0, 1, 6)], .023, .0145, 90 + 2 * n + s, 12, 9)
        x = Vector((0, y, HIGH + .003)); thin += [turns(x, (0, 0, 1), (.036, (1, 0, 0)), .042, 6, .0074, .0036, .4), turns(x + Vector((0, 0, .002)), (1, 0, 0), (.026, (0, 0, 1)), .012, 3, .0074, .0036, 1)]
        at, notch = stake((.05 * e, e * (POST + 1.05), 0), (0, e, 0), 40 + n); thin.append(at); thin += tied(x + Vector((0, e * .03, .02)), notch, 70 + n)
    thin.append(cord([(0, y, rope_at(y) + (0 if abs(y) > .8 else -.002)) for y in np.linspace(-POST - .02, POST + .02, 13)], .005, 7))
    hard, thin = join('hard', hard), join('thin', thin); rims = join('rims', rims); lods = []
    for soft, edge, stiff, fine in (((4, 1, 2), 1100, 1700, 1800), ((8, 2, 3), 700, 800, 900), ((16, 4, 6), 0, 260, 0)):
        lods.append(join('airer', [sheet(P, *soft), thinned(hard, 'h', stiff)] + ([thinned(rims, 'r', edge)] if edge else []) + ([thinned(thin, 't', fine)] if fine else []))); lods[-1].data.set_sharp_from_angle(angle=math.radians(75))
    for o in (wool_, hard, thin, rims): bpy.data.objects.remove(o)
    export('airer', lods)

if 'view' in args:
    clean(); [bpy.data.meshes.remove(m) for m in list(bpy.data.meshes)]; folder = args[args.index('view') + 1]; sky((.8, 0, -.9), 4.2); bpy.ops.import_scene.fbx(filepath=f'{kit.out}/airer.fbx')
    for o in bpy.data.objects:
        if '_LOD' in o.name: o.hide_render = not o.name.endswith('LOD0')
    if 'grey' not in args: dress()
    shoot(folder + '/airer.jpg', (-3.6, -1.5, 1.6), (0, 0, .95), 42); shoot(folder + '/airer-side.jpg', (-.9, -3.3, 1.6), (0, -.2, 1), 42); shoot(folder + '/airer-close.jpg', (-.95, -.75, 1.75), (0, -.2, 1.45), 42)
print('AIRER DONE')
