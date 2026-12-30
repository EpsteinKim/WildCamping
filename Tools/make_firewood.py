"""Blender: the camp's wood: bark, sawn ends and split faces, then the firewood, the rounds, the chopping block and the log to sit on.
Tools/blender.sh --factory-startup -b -P Tools/make_firewood.py -- <Poly Haven folder of Tools/camp/fetch.py> Assets/Art/Camp [pictures] [models] [crane] [wall] [shelf] [look <folder>]
Bark is Poly Haven's pine_bark (CC0) at half its size, as on a young tree; sawn ends and split faces are drawn here. `rings` holds four ends: grey, seasoned, fresh, stained."""
import sys, os, math
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), 'camp'))
import kit
from kit import *
args = sys.argv[sys.argv.index('--') + 1:]
src, kit.out = os.path.abspath(args[0]), os.path.abspath(args[1]); clean()
BARK = 1.0      # metres that the bark's picture is wide and high
DEEP = .011     # metres from its cracks to its plates
SPLIT = .5      # metres of the split faces' picture
def source(asset, kind): d = f'{src}/{asset}/{kind}'; return picture(d + ('.jpg' if os.path.exists(d + '.jpg') else '.png'))

# ---------------------------------------------------------------- pictures
def bark():
    d, n, a, r = (source('pine_bark', k)[..., :3] for k in ('Diffuse', 'nor_gl', 'AO', 'Rough')); c = linear(d); rng = np.random.default_rng(3); shape = c.shape[:2]
    # The scan was taken of an old red pine: less orange, greyer where rain runs, a little green low in the cracks.
    g = c.mean(-1, keepdims=True); c = g + (c - g) * .5; c = mix(c, g * np.array((.96, .92, .84)) * 1.15, np.clip(.35 + .3 * noise(rng, shape, 60, 25), 0, .8)); h = source('pine_bark', 'Displacement')[..., 0]
    low = ease(.5, .25, (h - h.min()) / np.ptp(h)); c = mix(c, np.array((.055, .06, .03)), low * np.clip(.25 + .3 * noise(rng, shape, 50, 50), 0, .5)); c *= .55 + .45 * a
    # Low sun washed it out to cream: the furrows keep dirt and are nearly black, the plates are a warm grey brown, as dark as pine is.
    q = h[..., None] if h.ndim == 2 else h; lo, hi = np.percentile(q, (4, 70)); c *= .18 + .82 * ease(lo, hi, q)
    save('log_d.jpg', srgb(c * .46)); save('log_n.jpg', n); save('log_m.png', mask(a[..., 0], np.clip((1 - r[..., 0]) * .55, .03, .3), (h - h.min()) / np.ptp(h)))   # blue: height, which Heat.hlsl may char by

def sawn():
    """Four ends of 1024: growth rings, heart, checks from drying, the marks of the saw, and the bark's own ring at the rim."""
    N = 1024; sheet = [np.zeros((2 * N, 2 * N, 3)) for _ in range(3)]; y, x = (np.mgrid[0:N, 0:N] + .5) / N * 2 - 1; x, y = x / .97, y / .97; far = np.hypot(x, y); MM = 105 / (N / 2 * .97)
    for k in range(4):
        rng = np.random.default_rng(40 + k); n = lambda *r: noise(rng, (N, N), *r); px, py = rng.uniform(-.1, .1, 2)
        a = np.arctan2(y - py, x - px); ray = np.hypot(x - px, y - py)
        # Rings are round at the heart and take the outline's shape towards the bark; every tree's own waves run through them all.
        rim = -(px * np.cos(a) + py * np.sin(a)) + np.sqrt(np.maximum(1 - (px * np.sin(a) - py * np.cos(a)) ** 2, .01)); r = ray / rim
        wave = sum(rng.uniform(.004, .014) / (j ** .6) * np.sin(j * a + rng.uniform(0, TAU)) for j in range(2, 9)); q = r * (1 + wave * 1.6 * r) + .0016 * n(9, 9)
        wide = np.clip(np.exp(rng.normal(0, .38, 90)) * np.interp(np.arange(90), (0, 6, 25, 60), (1.5, 1.7, 1, .55)), .3, 4); at = np.cumsum(wide); count = np.searchsorted(at, at[-1] * rng.uniform(.5, .62)); at = np.concatenate([[0], at[:count] / at[count - 1] * .945])
        i = np.clip(np.searchsorted(at, q) - 1, 0, count - 1); t = np.clip((q - at[i]) / (at[i + 1] - at[i]), 0, 1); dense = rng.uniform(.45, 1, count + 1)[i]
        late = ease(.35, .93, t) ** 1.7 * (1 - ease(.955, 1, t)) * dense   # summer wood darkens slowly and ends at a sharp line
        wood = q < .945; heart = ease(.62, .54, q + .02 * n(40, 40)); fine = .5 * n(.7, .7) + .5 * n(1.6, 1.6)
        rays = blur(rng.standard_normal((1, 4096)), 0, 1.2)[0]; rays /= rays.std(); rays = rays[((a / TAU + .5) * 4095).astype(int)]
        light, dark = np.array((.50, .345, .195)), np.array((.255, .135, .058)); c = mix(np.broadcast_to(light, (N, N, 3)), dark, np.clip(late * .82, 0, 1)); c = mix(c, c * np.array((.86, .72, .60)), heart * .8)
        c = c * (1 + .045 * rays + .05 * fine)[..., None]
        # The saw: shallow arcs, all from one side, a few of them deep.
        ang = rng.uniform(0, TAU); sx, sy = x * math.cos(ang) + y * math.sin(ang), -x * math.sin(ang) + y * math.cos(ang); arc = np.hypot(sx + 3.2, sy) * 105; band = blur(rng.standard_normal(4096), 1.6); band = band / band.std() + 1.2 * np.maximum(noise(rng, 4096, 5) - 1.3, 0)
        saw = np.interp(arc * 7 % 4096, np.arange(4096), band) * (.6 + .4 * n(50, 50)); c *= (1 + .035 * saw)[..., None]
        # Drying opens it along the rays, widest near the bark. One or two run to the heart.
        deep = np.zeros((N, N)); m = rng.integers(16, 26)
        for j in range(m):
            big = j < (1 if k % 2 else 2); turn = rng.uniform(-math.pi, math.pi); reach = .02 if big else rng.uniform(.3, .92); stop = .95 if big or rng.random() < .6 else rng.uniform(reach + .02, .96); width = (rng.uniform(2.6, 4.6) if big else rng.uniform(.4, 1.6)) / 105
            jag = np.interp(r, np.linspace(0, 1.2, 60), blur(rng.standard_normal(60), 1.2) * .035) * .6; off = np.abs((a - turn - jag + math.pi) % TAU - math.pi) * ray; w = width * ease(reach - .02, min(1, reach + .5), r) * ease(stop + .012, stop - .05, r) if not big else width * (.25 + .75 * r) * ease(.99, .95, r)
            deep = np.maximum(deep, np.clip(1.25 - off / np.maximum(w, 1e-4), 0, 1) * (w > 6e-4))
        # A stack that has lain a summer: grey, one end fresher than the other.
        # Weather: sun and rain turn the straw colour grey and fill the grain with dirt, most near the rim.
        grey, dirt = ((.9, .6), (.8, .5), (.12, .1), (.7, .5))[k]; g = c.mean(-1, keepdims=True); aged = g * np.array((1.13, .97, .75)) * .9
        c = mix(c, aged, np.clip(grey + .1 * n(45, 45) + .06 * n(6, 6), 0, 1)); c = mix(c, c * .45, np.clip(dirt * (.35 + .5 * ease(.4, .95, r)) + .18 * dirt * n(22, 22) + .1 * dirt * n(4, 4), 0, .85))
        if k == 3: blue = ease(.55, .72, r) * np.clip(.5 + .5 * np.interp(a, np.linspace(-math.pi, math.pi, 40), np.r_[(b := blur(rng.standard_normal(39), 2)) / b.std(), b[0] / b.std()]), 0, 1); c = mix(c, c * np.array((.5, .56, .62)), blue * .75)
        if k == 2:  # resin wells out of the young wood just under the bark
            wet = ease(1.3, 2.4, n(7, 7)) * ease(.8, .9, r) * wood; c = mix(c, c * np.array((.95, .66, .32)), wet)
        # Bast and bark.
        edge = .945 + .004 * n(5, 5); skin = np.clip((r - edge) / (1 - .945), 0, 1); layer = .5 + .5 * np.sin(skin * 21 + 1.5 * n(10, 10)); husk = mix(np.broadcast_to(np.array((.115, .062, .034)), (N, N, 3)), np.array((.045, .03, .021)), np.clip(layer * .8 + .15 * n(3, 3), 0, 1)); isbark = ease(-.02, .1, (r - edge) / .055)
        c = mix(c, husk * (1 + .15 * fine)[..., None], isbark); c = mix(c, np.array((.035, .02, .012)), np.exp(-((r - edge) / .005) ** 2) * .7); c = mix(c, np.array((.018, .012, .008)), deep * .93)
        h = .05 * late * (1 + 2 * grey) + .045 * saw + .02 * fine - 3.5 * blur(deep, .8, .8) - isbark * (.5 + .35 * layer + .25 * n(3, 3))
        b = (slice(k // 2 * N, k // 2 * N + N), slice(k % 2 * N, k % 2 * N + N)); sheet[0][b] = srgb(c); sheet[1][b] = bumps(h, (MM, MM)); sheet[2][b] = np.stack([1 - .85 * blur(deep, 1.5, 1.5) - .25 * isbark, np.clip(.2 - .1 * grey - .03 * late - .1 * deep + (.4 * wet if k == 2 else 0), .03, 1), r], -1)
    save('rings_d.jpg', sheet[0]); save('rings_n.jpg', sheet[1]); save('rings_m.png', mask(np.clip(sheet[2][..., 0], 0, 1), sheet[2][..., 1]))

def charred():
    """What Heat.hlsl lays over burning wood, 16 cm across and 36 cm along: red the checks between the blocks, green where ash stays, blue and alpha the slope across and along the wood.
    Taken from a photograph of a burnt cedar board, "Surface of Yakisugi" by japanese_craft_construction (CC BY 2.0), in <source>/yakisugi: its upper board, dark where the char has opened."""
    c = linear(source('yakisugi', 'Diffuse')[..., :3]).mean(-1)[::-1]; c = c[30:1500, 40:3600].T   # rows along the grain now
    W, H = 1024, 2048; mm = (160 / W, 360 / H); rng = np.random.default_rng(23)
    def shrunk(a, h, w):   # area average, one axis at a time
        for n in (h, w): e = np.linspace(0, len(a), n + 1); t = np.concatenate([np.zeros((1, a.shape[1])), np.cumsum(a, 0)]); i = np.minimum(e.astype(int), len(a) - 1); q = t[i] + (e - i)[:, None] * a[i]; a = (np.diff(q, axis=0) / np.diff(e)[:, None]).T
        return a
    mh, mw = 150, 90; c = shrunk(c, H + mh, W + mw); c = np.log(np.maximum(c, .004))
    for m in (mh, mw):   # its far edge runs into its near one, along a ragged line
        n = len(c) - m; t = np.linspace(-.35, 1.35, m)[:, None] + .3 * np.clip(noise(rng, (m, c.shape[1]), 5, 5), -1.5, 1.5) * np.sin(np.linspace(0, math.pi, m))[:, None]; t = ease(.3, .7, t); c = np.concatenate([c[:m] * t + c[n:] * (1 - t), c[m:n]]).T
    c = c - blur(c, 150, 150); c /= c.std(); near = c - blur(c, 26, 26)
    crack = ease(-.9, -2.3, near); soft = blur(crack, 3, 3); fine = near - blur(near, 5, 5)
    h = -1.5 * crack - 1.6 * soft - 2.4 * blur(crack, 9, 9) + .16 * fine; h = blur(h, .7, .7); s = bumps(h, mm)
    ash = np.clip(.42 + .13 * near + .10 * c + .20 * noise(rng, (H, W), 170, 60), 0, 1) * (1 - crack); save('char.png', np.stack([np.clip(.85 * crack + .5 * soft, 0, 1), ash, s[..., 0], s[..., 1]], -1))

def torn():
    """Where the wedge has run through: fibres along the wood, the year's rings as stripes, steps where a layer tore off, and one knot."""
    N = 2048; mm = SPLIT * 1000 / N; rng = np.random.default_rng(17); n = lambda *r: noise(rng, (N, N), *r); y, x = np.mgrid[0:N, 0:N] / N
    knot = [(.27, .62, .030), (.71, .17, .017)]; bend = .006 * n(300, 60) + .0022 * n(120, 18)
    for kx, ky, kr in knot: dx, dy = (x - kx + .5) % 1 - .5, (y - ky + .5) % 1 - .5; bend += np.sign(dx) * kr * 1.1 * np.exp(-np.abs(dx) / (kr * 1.8)) * np.exp(-(dy / (kr * 2.6)) ** 2)
    u = x - bend; count = 150; wide = np.exp(rng.normal(0, .4, count)); at = np.concatenate([[0], np.cumsum(wide) / wide.sum()]); q = u % 1; i = np.clip(np.searchsorted(at, q) - 1, 0, count - 1); t = (q - at[i]) / (at[i + 1] - at[i]); late = ease(.3, .92, t) ** 1.6 * (1 - ease(.95, 1, t)) * rng.uniform(.35, 1, count)[i]
    def along(a, k): return sample(a, x - bend * k, y)
    fibre = along(n(70, .8), 1); hair = along(n(26, .55), 1); broad = along(n(230, 9), 1)
    # A layer tears off in long tongues: steps between levels, running along the grain with ragged ends.
    level = 1.5 * along(n(260, 26), 1) + .75 * along(n(90, 7), 1) + .22 * fibre; step = np.floor(level * 1.15); inside = level * 1.15 - step; lip = np.exp(-inside / .06) ; h = .55 * (step + ease(0, .12, inside)) + .16 * fibre + .09 * hair + .12 * late + 1.1 * broad
    c = mix(np.broadcast_to(np.array((.50, .345, .20)), (N, N, 3)), np.array((.30, .165, .075)), late * .62); c = c * (1 + .10 * fibre + .055 * hair + .05 * broad)[..., None]; c = mix(c, c * np.array((.62, .52, .42)), lip * .32)
    tone = np.clip(.5 + .32 * along(n(320, 45), 1), 0, 1); c = mix(c, c * np.array((.93, .78, .62)), tone * .5)   # heartwood in one piece, sapwood in the next
    g = c.mean(-1, keepdims=True); c = mix(c, g * np.array((1.15, .97, .74)), np.clip(.7 + .2 * along(n(120, 30), 1), 0, .95)); c = mix(c, c * np.array((.62, .64, .68)), np.clip(.45 + .5 * along(n(160, 60), 1), 0, 1) * .7); c = mix(c, c * .5, np.clip(.16 * n(40, 22) + .1 * n(9, 5) + .04, 0, .5)); gap = ease(1.5, 2.4, along(n(120, 1.1), 1)); c = mix(c, np.array((.05, .03, .018)), gap * .8); h -= 1.2 * gap
    for kx, ky, kr in knot:
        dx, dy = (x - kx + .5) % 1 - .5, (y - ky + .5) % 1 - .5; e = np.hypot(dx, dy * .62) / kr * (1 + .06 * n(14, 14)); w = ease(1.05, .92, e); rr = .5 + .5 * np.sin(e * 24); kc = mix(np.broadcast_to(np.array((.24, .115, .045)), (N, N, 3)), np.array((.12, .05, .02)), rr); c = mix(c, kc, w); c = mix(c, np.array((.03, .018, .01)), np.exp(-((e - 1) / .07) ** 2) * .85); h = h * (1 - w) + w * (1.6 - e * 1.2 + .12 * rr)
    save('split_d.jpg', srgb(c)); save('split_n.jpg', bumps(h * .8, (mm, mm))); save('split_m.png', mask(np.clip(1 - .35 * lip - .6 * gap, 0, 1), np.clip(.17 + .04 * fibre - .08 * lip + .1 * late, .04, .5), np.clip((h - np.percentile(h, 1)) / (np.percentile(h, 99) - np.percentile(h, 1)), 0, 1)))
    return h

def scarred():
    """The top of the chopping block: the seasoned end, cut into by years of blows, most of them near the middle and across each other a little."""
    N = 1024; d, n = (picture(f'{kit.out}/rings_{k}.jpg')[N:, N:, :3] if k == 'd' else picture(f'{kit.out}/rings_{k}.jpg')[N:, N:, :3] for k in 'dn'); d = linear(d); rng = np.random.default_rng(77); y, x = (np.mgrid[0:N, 0:N] + .5) / N * 2 - 1; MM = 200 / (N / 2); cut = np.zeros((N, N)); fresh = np.zeros((N, N)); far = np.hypot(x, y)
    for k in range(120):
        px, py = rng.normal(0, .26, 2); t = rng.normal(.5, .33); long = rng.uniform(.10, .19); u, v = (x - px) * math.cos(t) + (y - py) * math.sin(t), -(x - px) * math.sin(t) + (y - py) * math.cos(t); w = rng.uniform(.0035, .011); s = np.clip(1 - np.abs(v) / (w * np.sqrt(np.clip(1 - (u / long) ** 2, 1e-4, 1))), 0, 1) * (np.abs(u) < long) * rng.uniform(.35, 1); cut = np.maximum(cut, s); fresh = np.where(s > .02, np.maximum(fresh, (rng.random() < .3) * s), fresh)
    m = lambda *r: noise(rng, (N, N), *r); beaten = np.exp(-(far / .5) ** 2) * np.clip(.7 + .3 * m(8, 8), 0, 1); c = mix(d, d.mean((0, 1)) * np.array((1.5, 1.35, 1.1)) * (1 + .14 * m(1.2, 1.2) + .1 * m(5, 5))[..., None], beaten * .55); c = mix(c, c * .28, np.clip(cut * 1.5, 0, 1) * (1 - .8 * fresh)); c = mix(c, np.array((.50, .36, .2)), fresh * .5); c = mix(c, c * .55, np.clip(.22 + .16 * m(60, 60) + .1 * m(14, 14), 0, .6))
    save('block_d.jpg', srgb(c)); save('block_n.jpg', over(n, bumps(-3.2 * blur(cut, .7, .7) + .22 * beaten * m(2.2, 2.2) - .1 * beaten * m(1, 1), (MM, MM)))); save('block_m.png', mask(np.clip(1 - .7 * blur(cut, 2, 2), 0, 1), np.clip(.13 + .02 * m(9, 9), .03, .3)))

def poles():
    """A thin stem that lost its bark and stood in the weather for years: Poly Haven's rough_wood, less of its great cracks."""
    d, n, a, r = (source('rough_wood', k)[..., :3] for k in ('Diffuse', 'nor_gl', 'AO', 'Rough')); rng = np.random.default_rng(5); c = linear(d); m = c.mean((0, 1)); g = c.mean(-1, keepdims=True); c = mix(c, g * np.array((1.12, .97, .78)), .5); c = mix(c, np.array((.085, .055, .035)), ease(.6, 1.5, noise(rng, c.shape[:2], 130, 40)) * .7)
    save('pole_d.jpg', srgb(c * 1.05)); save('pole_n.jpg', n); save('pole_m.png', mask(a[..., 0], np.clip((1 - r[..., 0]) * .6, .04, .4)))

if 'charred' in args: charred()
if 'bark' in args: bark()
if 'pictures' in args: bark(); charred(); sawn(); scarred(); poles(); print('WOOD PICTURES', flush=True)
H = torn()

# ---------------------------------------------------------------- shapes
high = source('pine_bark', 'Displacement')[..., 0]; high = (high - np.percentile(high, 1)) / (np.percentile(high, 99) - np.percentile(high, 1)); high = blur(np.clip(high, 0, 1), 1.5, 1.5)
def end_uv(k, x, y): return ((k % 2) + .5 + x * .485) / 2, ((k // 2) + .5 + y * .485) / 2

class Stem:
    """The outside of a piece of trunk along y: how far the bark stands from the middle at an angle and a height."""
    def __init__(s, seed, R, long, taper=.04, uneven=.03, knots=0):
        s.rng = np.random.default_rng(seed); s.R, s.long, s.taper = R, long, taper; s.off = s.rng.random(2); s.round = max(1, round(TAU * R / BARK * 2) / 2); s.wave = [(j, uneven / j ** .8 * s.rng.uniform(.4, 1), s.rng.uniform(0, TAU), s.rng.uniform(-1, 1)) for j in (2, 3, 5)]
        s.sweep = s.rng.uniform(-1, 1, 2) * .012 * long; s.knots = [(s.rng.uniform(0, TAU), s.rng.uniform(-.38, .38), s.rng.uniform(.014, .024)) for _ in range(knots)]
    def uv(s, a, t): return a / TAU * s.round + s.off[0], (t * s.long) / BARK + s.off[1]
    def radius(s, a, t):
        """t: -.5 to .5 along."""
        r = s.R * (1 - s.taper * t) * (1 + sum(w * np.sin(j * a + p + 2 * q * t) for j, w, p, q in s.wave))
        for ka, kt, kr in s.knots: d = np.hypot(((a - ka + math.pi) % TAU - math.pi) * s.R, (t - kt) * s.long) / kr; r = r + .011 * np.exp(-(d / 1.5) ** 2) - .006 * np.exp(-(d / .45) ** 4)
        return r - DEEP * (1 - sample(high, *s.uv(a, t))) * min(1, s.R / .12)
    def at(s, a, t, k=1.): r = s.radius(a, t) * k; bow = np.cos(np.pi * t); return np.stack([np.cos(a) * r + s.sweep[0] * bow, t * s.long + 0 * a, np.sin(a) * r + s.sweep[1] * bow], -1)

def quads(rows, cols, close, base=0):
    i, j = np.meshgrid(np.arange(rows - 1), np.arange(cols if close else cols - 1), indexing='ij'); i, j = i.ravel(), j.ravel(); k = (j + 1) % cols; return np.stack([i * cols + j, i * cols + k, (i + 1) * cols + k, (i + 1) * cols + j], -1) + base, i, j
def ends(s, V, F, U, I, rng, kinds, slope=.012, rings=(1, .93, .72, .45, .2), mat=1, wear=None):
    """Sawn faces closing a round whose outline is the stem's own. `wear`: how far the rim is worn or broken down, by angle and end."""
    c = s.cols; a = np.arange(c) / c * TAU
    for e, t in enumerate((-.5, .5)):
        lean = rng.uniform(-1, 1, 2) * slope; spin = rng.uniform(0, TAU); first = len(V)
        for k in rings:
            p = s.at(a, t, k); p[:, 1] += lean[0] * p[:, 0] / s.R + lean[1] * p[:, 2] / s.R
            if wear and k == 1: p[:, 1] -= math.copysign(1, t) * wear(a, e)
            V.extend(p)
        V.append(np.mean(V[-c:], 0)); mid = len(V) - 1
        def uv(ring, j): k = rings[ring]; return end_uv(kinds[e], math.cos(j / c * TAU + spin) * k, math.sin(j / c * TAU + spin) * k)
        for q in range(len(rings) - 1):
            for j in range(c):
                j1 = j + 1; f = [first + q * c + j, first + q * c + j1 % c, first + (q + 1) * c + j1 % c, first + (q + 1) * c + j]; w = [uv(q, j), uv(q, j1), uv(q + 1, j1), uv(q + 1, j)]
                if e: f, w = f[::-1], w[::-1]
                F.append(f); U.extend(w); I.append(mat)
        for j in range(c):
            f = [first + (len(rings) - 1) * c + j, first + (len(rings) - 1) * c + (j + 1) % c, mid]; w = [uv(len(rings) - 1, j), uv(len(rings) - 1, j + 1), end_uv(kinds[e], 0, 0)]
            if e: f, w = f[::-1], w[::-1]
            F.append(f); U.extend(w); I.append(mat)

def whole(name, s, cols, rows, kinds, mat='log', slope=.012, wear=None):
    """A round with bark all about and both ends sawn, as fine as the grid."""
    s.cols = cols; a = np.arange(cols) / cols * TAU; t = np.linspace(-.5, .5, rows); V = list(s.at(np.tile(a, rows), np.repeat(t, cols))); f, i, j = quads(rows, cols, True); F = [q[::-1] for q in f.tolist()]; U = []
    for r, k in zip(i, j):
        w = [s.uv(k / cols * TAU, t[r]), s.uv((k + 1) / cols * TAU, t[r]), s.uv((k + 1) / cols * TAU, t[r + 1]), s.uv(k / cols * TAU, t[r + 1])]; U.extend(w[::-1])
    I = [0] * len(F); rng = np.random.default_rng(int(s.R * 1e4)); ends(s, V, F, U, I, rng, kinds, slope, wear=wear); V = np.array(V)
    # The bark follows the saw's slope, more and more towards the cut, so that its last row ends on the sawn face and none stands over it.
    first = rows * cols; side = V[:first].reshape(rows, cols, 3)
    for e, row in ((0, 0), (1, rows - 1)): side[..., 1] += (V[first + e * (cols * 5 + 1):first + e * (cols * 5 + 1) + cols, 1] - side[row, :, 1]) * np.clip(1 - np.abs(np.arange(rows) - row) / (rows * .3), 0, 1)[:, None]
    for e, row in ((0, 0), (1, rows - 1)): V[row * cols:(row + 1) * cols] = V[first + e * (cols * 5 + 1):first + e * (cols * 5 + 1) + cols]
    return mesh(name, V, F, U, [mat, 'rings'], I, 40)

def cleft(name, seed, span, s, rows, arc, flat, kind, turn=0, shift=None):
    """Part of a round between two split faces that meet at the heart, or one face through it when the span is half the round. Bark on the outside."""
    rng = np.random.default_rng(seed); t = np.linspace(-.5, .5, rows); a = turn + np.linspace(-span / 2, span / 2, arc + 1); half = abs(span - math.pi) < .01; off = rng.random(4)
    def face(a0, k, inward):
        """Points from the bark at angle a0 to the heart, pushed out of the plane by the torn wood."""
        r0 = s.radius(np.full(rows, a0), t); q = np.linspace(1, 0, flat + 1)[None, :] * r0[:, None]; u = q / SPLIT + off[k]; v = np.broadcast_to((t[:, None] * s.long) / SPLIT + off[k + 2], u.shape)
        lump = (sample(H, u, v) - H.mean()) * .0014 + .006 * np.array([[perlin.noise(Vector((x * 9 + seed, y * s.long * 3.1, k * 5.))) for x in line] for line, y in zip(q, t)]); lump *= np.clip(q / (s.R * .25), .25, 1)
        n = np.array((-math.sin(a0), 0, math.cos(a0))) * inward; d = np.array((math.cos(a0), 0, math.sin(a0))); bow = np.cos(np.pi * t)[:, None]
        return d * q[..., None] + n * lump[..., None] + np.stack([s.sweep[0] * bow + 0 * q, t[:, None] * s.long + 0 * q, s.sweep[1] * bow + 0 * q], -1), np.stack([u, v], -1)
    skin = s.at(np.tile(a, rows), np.repeat(t, arc + 1)).reshape(rows, arc + 1, 3); su, sv = s.uv(np.tile(a, (rows, 1)), np.repeat(t[:, None], arc + 1, 1)); one, w1 = face(a[-1], 0, 1); two, w2 = face(a[0], 1, -1); one[:, 0], two[:, 0] = skin[:, -1], skin[:, 0]; heart = (one[:, -1] + two[:, -1]) / 2; one[:, -1] = two[:, -1] = heart
    V, F, U, I = [], [], [], []
    def sheet(P, W, m, flip):
        b = len(V); r, c = P.shape[:2]; V.extend(P.reshape(-1, 3)); f, i, j = quads(r, c, False, b)
        for q, x, y in zip(f.tolist(), i, j): w = [W[x, y], W[x, y + 1], W[x + 1, y + 1], W[x + 1, y]]; F.append(q[::-1] if flip else q); U.extend(w[::-1] if flip else w); I.append(m)
    sheet(skin, np.stack([su, sv], -1), 0, True); sheet(one, w1, 1, True); sheet(two, w2, 1, False)
    # Sawn ends: the wedge of the round's own end picture. A little of the fibres stands proud at the split edges.
    loop = [skin[:, k] for k in range(arc + 1)] + [one[:, k] for k in range(1, flat + 1)] + [two[:, k] for k in range(flat - 1, 0, -1)]; m = len(loop); mid = np.array([s.sweep[0], 0, s.sweep[1]])
    for e, row in ((0, 0), (1, -1)):
        P = np.array([l[row] for l in loop]); b = len(V); V.extend(P); C = P[:arc + 1].mean(0) * .5 + heart[row] * .5; G = np.c_[P[:, 0], P[:, 2], np.ones(m)]; plane = np.linalg.lstsq(G, P[:, 1], rcond=None)[0]; level = lambda q: np.c_[q[:, 0], q[:, [0, 2]] @ plane[:2] + plane[2], q[:, 2]]; Q = level(P + (C - P) * .05); V.extend(Q); size = s.radius(a, t[row]).mean()   # flat where the saw went, ragged only at its rim
        uv = [end_uv(kind[e], p[0] / size, p[2] / size) for p in np.vstack([P, Q])]
        for f in [[k, (k + 1) % m, m + (k + 1) % m, m + k] for k in range(m)] + [list(range(m, 2 * m))]: w = [uv[q] for q in f]; f = [b + q for q in f]; F.append(f if not e else f[::-1]); U.extend(w if not e else w[::-1]); I.append(2)
    V = np.array(V)
    if shift is not None: V = V + np.array(shift)
    o = mesh(name, V, F, U, ['log', 'split', 'rings'], I, 40); b = bmesh.new(); b.from_mesh(o.data); bmesh.ops.remove_doubles(b, verts=b.verts, dist=2e-5); bmesh.ops.recalc_face_normals(b, faces=b.faces); b.to_mesh(o.data); b.free()
    for p in o.data.polygons: p.use_smooth = True
    o.data.set_sharp_from_angle(angle=math.radians(40)); return o

def worn(name, s, wood, moss):
    """A log's own picture, round and along: bark, bare grey wood where `wood(a, t)` says so, moss where `moss(a, t)` is over 0. Gives how far the bark is gone and how thick the moss is, 0 to 1 each."""
    N = 2048; t, a = (np.mgrid[0:N, 0:N] + .5) / N; a = a * TAU; t = t - .5; rng = np.random.default_rng(8); m = lambda *r: noise(rng, (N, N), *r); B = {k: picture(f'{kit.out}/log_{k}.{"png" if k == "m" else "jpg"}') for k in 'dnm'}; P = {k: picture(f'{kit.out}/pole_{k}.{"png" if k == "m" else "jpg"}') for k in 'dnm'}
    u, v = s.uv(a, t); take = lambda D, k, x, y: sample(D[k], x, y)[..., :4 if k == 'm' else 3]; h = sample(high, u, v); MM = (TAU * s.R * 1000 / N, s.long * 1000 / N)
    # The picture of the wood is half a metre long: two places of it, changed for each other along cracks, or its knots come round three times.
    pu, pv = a / TAU * 3, t * s.long / .5 + .3; other = ease(-.08, .08, m(230, 60) + .15 * m(3, 40)); wooden = lambda k: mix(take(P, k, pu, pv), take(P, k, pu + 1.37, pv * .93 + .47), other)
    gone = ease(-.05, .05, wood(a, t) + .22 * m(60, 45) + .05 * m(14, 11) - .5 * (h - .5))   # it breaks off plate by plate, along the cracks between them
    c = linear(take(B, 'd', u, v)); c = mix(c, c.mean(-1, keepdims=True) * np.array((1.1, 1.0, .88)), .15); w = linear(wooden('d')); w = mix(w, w.mean(-1, keepdims=True) * np.array((1.14, 1.0, .85)), .45) * .5; w = mix(w, w * .62, np.clip(.2 + .25 * m(70, 120), 0, .6))
    c = mix(c, w, gone); lip = np.clip((blur(gone, 5, 5) - gone) * 2.2, 0, 1); c = mix(c, c * .4, np.clip((gone - blur(gone, 7, 7)) * 2.4, 0, 1)); c = mix(c, np.array((.13, .07, .04)), lip * .6)
    # Moss: the shoots of the forest's picture (make_litter.py: tone, height) at .7 of their size. Where little grows only the tallest stand, first in the cracks of the bark, and round them the bark is green with a film: no edge anywhere.
    M = picture(f'{kit.out}/../Ground/moss.png'); shoots = sample(M, a * s.R / .84, t * s.long / .84); tone, tall = shoots[..., 0] * 2, shoots[..., 1]
    grow = moss(a, t) + .16 * m(70, 55) + .09 * m(20, 16) + .05 * m(5, 5) + .22 * (.5 - h) * (1 - gone); thick = ease(0, .5, grow); g = ease(0, .10, grow - .55 * (1 - tall) + .12)
    film = ease(-.38, .12, grow) * (1 - g); c = mix(c, c * np.array((.72, .86, .42)), film * .75)
    leaf = mix(np.broadcast_to(np.array((.066, .080, .017)), c.shape), np.array((.120, .126, .026)), ease(-1, 1.2, m(45, 38) + .5 * m(8, 8))); leaf = mix(leaf, np.array((.105, .074, .030)), ease(.7, 1.9, m(28, 24) - .8 * thick))   # and some of it is dry
    c = mix(c, leaf * np.clip(tone ** 1.35, .22, 2)[..., None] * .7, g)
    n = mix(take(B, 'n', u, v), wooden('n'), gone); n = over(n, bumps(-3.5 * blur(gone, 4, 4) + g * (1.5 + 4 * tall), MM)); k = mix(take(B, 'm', u, v), wooden('m'), gone); polish = np.exp(-((a - math.pi / 2) / .5) ** 2) * gone
    save(name + '_d.jpg', srgb(c)); save(name + '_n.jpg', n); save(name + '_m.png', mask(np.clip((k[..., 1] - .4 * lip) * (1 - g * .6 * (1 - tall)), 0, 1), .6 * np.clip(k[..., 3] * (.55 + .45 * gone) + .2 * polish - .1 * g, .05, .5))); return blur(gone, 11, 9), blur(g * tall, 6, 6) * 1.6   # the edge of the bark is drawn by the normals: the grid of the log made petals of it

class Worn(Stem):
    def uv(s, a, t): return Stem.uv(s, a, t) if not getattr(s, 'own', None) else (a / TAU, t + .5)
    def radius(s, a, t):
        own, s.own = getattr(s, 'own', None), None; r = Stem.radius(s, a, t); s.own = own
        if own: gone, g = own; bare = s.R - DEEP * .8 + .0015 * np.sin(5 * a + 9 * t); v = np.clip(t + .5, .02, .98); x = sample(gone, a / TAU, v); r = r * (1 - x) + (bare * r / r + (r - s.R) * .25) * x + .005 * sample(g, a / TAU, v)   # not over the edge of the picture: the other end's bark stood round the sawn face as a plate
        return r

if 'models' in args:
    # The log to sit on, its middle at the origin: bark gone where people sit, moss only low on the side away from the fire: people sit here and it is dry.
    s = Worn(3, .19, 1.6, .06, .035, 2); up = lambda a: np.cos(a - math.pi / 2)
    s.own = worn('seat', s, lambda a, t: (up(a) - .84) * 2.2 - 1.5 * np.maximum(0, np.abs(t + .03) - .3) + .75 * np.exp(-((a - 5.6) / .5) ** 2 - ((t + .32) / .09) ** 2), lambda a, t: -.42 + .62 * np.exp(-((a - 3.75) / .62) ** 2) * (.75 + .5 * np.sin(t * 7 + 1)) + .5 * np.exp(-((a - 2.9) / .35) ** 2 - ((t - .36) / .1) ** 2))
    distances('seat', whole('seat', s, 190, 240, (1, 3), 'seat', .03, lambda a, e: .007 + .004 * np.sin(3 * a + e) * np.sin(7 * a + 2)), (9000, 2200, 260))
    # The block, standing on the ground, 0.38 m of it above.
    # Missed blows have broken its upper rim away in places.
    chips = ((.5, .10, .022), (1.35, .05, .012), (2.3, .16, .028), (3.6, .07, .016), (4.4, .12, .010), (5.5, .09, .024)); s = Stem(12, .195, .52, -.07, .045, 1); o = whole('block', s, 170, 110, (0, 0), wear=lambda a, e: e * (.004 + sum(d * np.exp(-((a - at) / w) ** 4) for at, w, d in chips))); m = o.data; m.materials.append(material('block')); top = [p for p in m.polygons if p.material_index == 1 and p.center.y > 0]; uv = m.uv_layers[0].data
    for p in top:
        p.material_index = 2
        for l in p.loop_indices: uv[l].uv = uv[l].uv * 2
    for v in m.vertices:
        if v.co.y > .24: d = math.hypot(v.co.x, v.co.z) / .195; v.co.y -= .006 * math.exp(-(d / .55) ** 2)   # hollowed by the blows
    move(o, Matrix.Translation((0, 0, .12)) @ Matrix.Rotation(math.pi / 2, 4, 'X')); distances('block', o, (6500, 1500, 220))
    # What the rods lean on (TackleBuilder.Rest): two forked sticks driven into the ground 0.95 m apart and a bar in their forks, its middle 1.02 m up. The bar lies in the forks, not through them.
    high_, parts = 1.02, []
    for k, (e, lean, one, two) in enumerate(((-1, .035, .12, .075), (1, -.02, .085, .11))):
        x = e * .47; seat_ = high_ - .062; side = 1 if k else -1   # the thicker prong goes on as the stem does, the other leaves it at a wider angle
        parts += branch([(x + lean, side * .02, -.25), (x + lean * .6, side * .012, .15), (x + lean * .2, -side * .006, .6), (x, 0, seat_ - .03), (x, -side * .013, seat_ + .02), (x - e * .004, -side * .030, high_), (x - e * .01, -side * .046, high_ + one)], .0185, .0115, 41 + k, 14, 5)
        parts += branch([(x, -side * .004, seat_ - .045), (x + e * .002, side * .010, seat_ + .005), (x + e * .006, side * .030, high_), (x + e * .014, side * .056, high_ + two)], .0145, .0095, 44 + k, 12, 1)
    parts += branch([(-.64, .002, high_ - .001), (-.47, 0, high_), (0, .003, high_ + .002), (.47, 0, high_), (.61, -.004, high_ + .002)], .0155, .0118, 47, 14, 5)
    distances('rodrest', join('rodrest', parts), (3000, 800, 180))
    # Three pieces for the pile and the fire, lying along y with the heart to the left of the origin as before.
    for k, (span, R, L, kind) in enumerate(((1.5, .112, .38, (0, 1)), (2.05, .078, .43, (1, 3)), (1.12, .128, .33, (3, 0)))): distances(f'split_{k}', cleft(f'split_{k}', 5 + k, span, Stem(20 + k, R, L, .05, .04, k % 2), 90, 46, 26, kind, 0, (-R * .55, 0, 0)), (4200, 1000, 160))
    distances('round', whole('round', Stem(31, .107, .34, .03, .035, 1), 150, 110, (0, 1)), (6000, 1300, 200))
    distances('half', cleft('half', 9, math.pi, Stem(31, .107, .34, .03, .035, 1), 90, 80, 44, (0, 1)), (4500, 1000, 160))
    print('WOOD MODELS', flush=True)

if 'models' in args or 'crane' in args[:args.index('look') if 'look' in args else None]:
    # Smoke and heat have been at it for many evenings: the points' red is what they leave of the wood's colour (Wet.hlsl, _SOOT).
    def sooted(name, o, counts, left, far=None):   # far: what the last look is made of, if not of o
        lods = [thinned(p, name, n) for p, n in zip((o, o, far or o), counts)]; [bpy.data.objects.remove(p) for p in (o, far) if p]
        for l in lods:
            c = l.data.color_attributes.new('Col', 'FLOAT_COLOR', 'POINT')
            for v, k in zip(l.data.vertices, c.data): x = min(1, max(.012, left(v.co, v.normal) * (1 + .5 * perlin.noise(v.co * 14) + .35 * perlin.noise(v.co * 45)))); k.color = (x, x, x, 1)
        export(name, lods, colors_type='LINEAR')
    HANG, SHAVED = 1.17, 1.175   # the height of the pole's tip over the ground (Pot.cs), and of the flat face shaved on it
    def over(p, n):   # black over the flames, on the side to them longer; brown at the fork, bare where the pole meets the ground
        if p.x < .085 and n.z > .5 and p.z > HANG: return .75   # where the knife was the wood is young
        way = Vector((0, 0, .3)) - p; off = math.hypot(p.x, p.y) - .3 * n.dot(way.normalized()); return .22 + .78 * float(ease(.30, 1.15, off)) ** 1.2
    # The crane over the fire, after photographs of such cranes in use (Paul Kirtley, "How to carve beaked notch pot hangers"): a crooked pole lies in a forked stick, stones hold its foot down, and its tip,
    # shaved flat, sits under the beak of a notch in the hanger, which so stands above the pole. The tip is above the origin, the pole comes from +x.
    pole, = branch([(.002, 0, 1.181), (.07, .003, 1.160), (.22, .016, 1.108), (.41, .036, 1.022), (.60, .026, .888), (.86, -.004, .700), (1.12, -.026, .530), (1.40, -.018, .345), (1.66, -.004, .170), (1.87, .004, .020)], .0135, .0255, 4, 16, 7, end=None)
    for v in pole.data.vertices:
        if v.co.x < .09: v.co.z = min(v.co.z, SHAVED + .03 * v.co.x)
    at = np.array([v.co[:] for v in pole.data.vertices]); at = at[abs(at[:, 0] - .86) < .012]; y, z = at[:, 1].mean(), at[:, 2].mean(); thick = np.ptp(at[:, 1]) / 2
    low = z - (thick + .012) / math.sin(math.radians(27))   # where the arms' middles meet, for the pole to rest on both
    parts = [pole] + branch([(.872, y + .012, -.22), (.857, y + .004, .08), (.868, y - .010, .34), (.861, y - .002, low - .05), (.861, y + .003, low), (.863, y + .036, low + .07), (.866, y + .068, low + .14), (.870, y + .080, low + .185)], .0225, .0105, 9, 16, 3, end=None)
    parts += branch([(.862, y + .002, low - .10), (.861, y + .001, low - .03), (.861, y - .008, low + .015), (.859, y - .037, low + .07), (.856, y - .063, low + .13), (.855, y - .070, low + .155)], .0085, .0115, 14, 14, 0, end=None)
    far = join('far', [copy(p) for p in parts])
    for x, side, up, long, r in ((.335, -.6, .8, .034, .0055), (.425, .75, .75, .085, .0085), (.70, -.9, -.2, .022, .0055), (1.01, .5, .95, .050, .0070), (1.30, -.7, .6, .024, .0065)):   # stubs of its twigs, broken off short: they lean towards the tip
        near = np.array([v.co[:] for v in pole.data.vertices]); c = Vector(near[abs(near[:, 0] - x) < .015].mean(0)); out_ = Vector((-.75, side, up)).normalized()
        parts.append(tube([c, c + out_ * (.012 + long * .5), c + out_ * (.012 + long) + Vector((0, 0, .004))], [r * 1.5, r, r * .8], 8, 'pole', None, .5, rough=.5, seed=x))
    print('CRANE fork', round(y, 3), round(z, 3), 'pole', round(thick, 4), 'arms meet', round(low, 3)); sooted('crane', join('crane', parts), (4200, 1100, 240), over, far)
    # The hanger: a stick whose own side limb is the hook, and six beaked notches a hand apart, open to the pole. A notch's beak is level with the pole's tip when its height is used.
    NOTCHES = [.06 + .1 * k for k in range(6)]; LONG = (.026, .034, .024, .038, .029, .033); DEEP_ = (.95, 1.08, .88, 1.12, 1.0, .9); SIDES = 14; cut = set()
    fine = [n + d for n in NOTCHES for d in (-.034, -.027, -.020, -.013, -.006, 0, .0006, .006)]; zs = sorted(fine + [q for q in np.arange(-.036, .606, .011) if min(abs(q - w) for w in fine) > .003])
    path = [Vector((.0125 * float(ease(.07, -.02, q)) + .0022 * math.sin(q * 13) * float(ease(.05, .2, q)), .004 * math.sin(q * 8 + .5) + .0015 * math.sin(q * 31), q)) for q in zs]
    radii = [.0117 - .0028 * q / .6 + .0011 * math.exp(-((q - .33) / .009) ** 2) + .0009 * math.exp(-((q - .115) / .008) ** 2) + .0010 * math.exp(-((q - .505) / .008) ** 2) for q in zs]
    stick = tube(path, radii, SIDES, 'pole', None, .3, rough=.06, seed=3)
    for i, (q, c, r) in enumerate(zip(zs, path, radii)):
        k = next((k for k, n in enumerate(NOTCHES) if n - LONG[k] < q < n + 1e-4), None)
        if k is None: continue
        n = NOTCHES[k]; most = c.x + r * (1 - DEEP_[k] * min(1, (q - n + LONG[k]) / (LONG[k] - .006)))   # a long slope into the wood, to its middle
        for v in stick.data.vertices[i * SIDES:(i + 1) * SIDES]:
            if v.co.x > most:
                v.co.x = most; cut.add(v.index)
                if q > n - 1e-4: v.co.z += .007   # behind the beak
    shaved = [stick.data.vertices[i].co.copy() for i in cut]
    limb = branch([(.012, .0, -.030), (.002, .0005, -.0135), (-.014, .002, .0015), (-.029, .001, .019), (-.040, -.002, .043)], .0095, .0068, 22, 12, 0, tile=.3, end=None)
    from mathutils.kdtree import KDTree
    tree = KDTree(len(shaved)); [tree.insert(q, i) for i, q in enumerate(shaved)]; tree.balance()
    def hook(p, n):   # its end hangs a hand above the fire's light: at .05 it still burned white. Soot is a dark brown grey, no black; the crotch, where the pot's bail rubs, is paler. The notches look down into the smoke and take the fire's light full on: pale, they were white rings on a black post
        dark = .25 + .20 * float(ease(.08, .60, p.z)) ** 1.3 + .35 * float(ease(.022, .010, p.length)); return dark * (.55 if n.x > -.3 and tree.find(p)[2] < .0015 else 1)
    sooted('hanger', join('hanger', [stick] + limb), (2600, 900, 160), hook)
    print('CRANE DONE', flush=True)
if 'models' in args or 'chips' in args[:args.index('look') if 'look' in args else None]:
    # What falls beside a chopping block: flat chips and flakes of bark, thick within a step of it, thin further out. The block stood on clean pebbles as if just set down.
    rng = np.random.default_rng(8); lods = []
    bits = []
    for k in range(84):
        far = .205 + min(rng.exponential(.17), .75); long = rng.uniform(.025, .095) * (1.25 - .5 * far); bits.append((rng.uniform(0, TAU), far, long, long * rng.uniform(.28, .6), rng.uniform(.0025, .008), rng.uniform(0, TAU), rng.normal(0, .11, 2), rng.random() < .35, rng.random(2), rng.uniform(.7, 1.25, 6)))
    for level, some in enumerate((bits, sorted(bits, key=lambda b: -b[2])[:36])):
        V, F, U, I = [], [], [], []
        for at, far, long, wide, thick, turn, lean, skin, off, rough in some:
            n = 6 if not level else 4; b = len(V); g = np.arange(n) / n * TAU + .4; x, y = np.cos(g) * long / 2 * rough[:n], np.sin(g) * wide / 2 * rough[:n][::-1]
            c, d = math.cos(turn), math.sin(turn); px, py = math.cos(at) * far + x * c - y * d, math.sin(at) * far + x * d + y * c; low = lean[0] * x + lean[1] * y; low -= low.min() + .001; scale = BARK if skin else SPLIT; uv = np.c_[y / scale + off[0], x / scale + off[1]]
            V += list(np.c_[px, py, low + thick * (1 - .6 * (x > 0))]); F.append([b + i for i in range(n)]); U += list(uv); I.append(int(skin))
            if not level:
                V += list(np.c_[px, py, low])
                for i in range(n): j = (i + 1) % n; F.append([b + n + i, b + n + j, b + j, b + i]); U += [uv[i] + (0, .0), uv[j], uv[j] + (thick / scale, 0), uv[i] + (thick / scale, 0)]; I.append(0 if not skin else 1)
        lods.append(mesh(f'chips_LOD{level}', np.array(V), F, U, ['split', 'log'], I, 30))
    export('chips', lods); print('CHIPS DONE', flush=True)

if 'wall' in args[:args.index('look') if 'look' in args else None]:
    # The wall of logs behind the fire that throws its warmth back to the seat, after the drawing in the US Army's survival manual and photographs of piled poles: seven thin logs
    # with their bark on, thick and thin ends by turns, between two pairs of stakes tied together over the top one. It leans away from the fire. Along x, the fire at -y; its own file is in Resources (ReflectorWall.cs).
    rng = np.random.default_rng(61); parts = []; z, HALF, LEAN = -.02, .47, .13; low = lambda y: y * LEAN; sizes = (.064, .057, .059, .050, .053, .046, .049)
    for k, r in enumerate(sizes):
        s = Stem(70 + k, r, rng.uniform(1.17, 1.36), .16, .05, 2); o = whole('log', s, 26, 40, (int(rng.integers(0, 4)), int(rng.integers(0, 2)))); z += r * .93
        turn = Matrix.Translation((rng.uniform(-.045, .045), low(z) + rng.uniform(-.004, .004), z)) @ Matrix.Rotation(rng.normal(0, .007), 4, 'Y') @ Matrix.Rotation(math.pi / 2 * (1 if k % 2 else -1), 4, 'Z') @ Matrix.Rotation(rng.uniform(0, TAU), 4, 'Y')
        parts.append(move(o, turn)); z += r * .93
    TOP = z; cords = []
    for e in (-1, 1):
        for side, tall in ((-1, .10), (1, .15)):   # before and behind; the front one is cut shorter
            x = e * HALF + side * .012 * e; out_ = lambda h, r: low(h) + side * (r + .017)
            parts += branch([(x + .010, out_(-.2, .058), -.2), (x, out_(.05, .062), .05), (x - .006, out_(.3, .054), .3), (x + .004, out_(TOP * .8, .046), TOP * .8), (x + .012 * e, out_(TOP, .043) - side * .004, TOP + tall + .02 * e)], .0205, .0165, 80 + e + 3 * side, 11, 3)
        # Three turns of cord round the pair over the top log, and its two ends.
        c = Vector((e * HALF, low(TOP), TOP + .012)); wide = .085
        loop = [c + Vector((math.cos(a) * .024 + .002 * math.sin(3 * a), math.sin(a) * wide, .0055 * a / TAU * 1.6 + .002 * math.sin(2 * a + e))) for a in np.linspace(0, TAU * 3, 31)]
        cords.append(tube(loop, .0032, 3, 'cord', None, .05, 1, seed=e)); knot = c + Vector((.024, -wide * .55, .018))
        cords.append(tube(curve([knot, knot + Vector((.012, -.010, .004)), knot + Vector((.016, -.012, -.03)), knot + Vector((.011, -.014, -.07))], 3), .003, 3, 'cord', None, .05, 1, seed=3 + e))
    tex, kit.out = kit.out, kit.out + '/Resources'; far = join('far', [copy(p) for p in parts]); near = thinned(join('wood', parts), 'near', 2980)   # no cord from afar
    print('WALL top', round(TOP, 3)); export('reflector', [join('reflector', [near] + cords)] + [thinned(far, 'reflector', n) for n in (1300, 230)]); kit.out = tex
    print('WALL DONE', flush=True)

if 'shelf' in args[:args.index('look') if 'look' in args else None]:
    # The low shelf by the tent for what is made and not in use (Shelf.cs): four stakes driven in, two crosspieces tied to them at each height, thin poles across those. Its front at -y.
    rng = np.random.default_rng(23); W, D, TIERS = .33, .15, (.17, .50); parts, cords = [], []
    for k, (x, y) in enumerate(((-W, -D), (W, -D), (-W, D), (W, D))):
        j = lambda: rng.normal(0, .005); parts += branch([(x + j() * 2, y + j() * 2, -.16), (x + j(), y + j(), .17), (x, y, .50), (x + j() * 2, y + j() * 2, .585 + rng.uniform(-.02, .035))], .0185, .0150, 110 + k, 9, 2)
    for t, h in enumerate(TIERS):
        for e in (-1, 1):   # inside the stakes, so that the load presses on the cord
            x = e * (W - .031); parts += branch([(x, -D - .055 - rng.uniform(0, .02), h), (x, 0, h + .002), (x, D + .05 + rng.uniform(0, .02), h)], .0145, .0125, 130 + 2 * t + e, 9, 1)
            for y in (-D, D):   # over the crosspiece and round the stake, crossing: twice each way
                c = Vector((e * (W - .0155), y, h)); path = [c + Vector((e * .0345 * math.sin(a), .0195 * math.cos(a) * (1 if a % (2 * TAU) < TAU else -1), .018 * math.cos(a) + .0035 * (a / TAU - 1.5))) for a in np.linspace(0, TAU * 4, 25)]
                cords.append(tube(path, .0027, 3, 'cord', None, .05, 1, seed=t + e))
        for k, y in enumerate(np.linspace(-D + .034, D - .034, 7)):
            r = rng.uniform(.0125, .0165); end = lambda: W + rng.uniform(.02, .075); a, b = -end(), end(); up = h + .0135 + r
            parts += branch([(a, y + rng.normal(0, .004), up), (0, y + rng.normal(0, .004), up - .003), (b, y + rng.normal(0, .004), up)] if k % 2 else [(b, y + rng.normal(0, .004), up), (0, y, up - .003), (a, y + rng.normal(0, .004), up)], r, r * .82, 150 + 10 * t + k, 9, 2)
    tex, kit.out = kit.out, kit.out + '/Resources'; far = join('far', [copy(q) for q in parts]); near = thinned(join('wood', parts), 'near', 1320)
    export('shelf', [join('shelf', [near] + cords)] + [thinned(far, 'shelf', n) for n in (1100, 460)]); kit.out = tex; print('SHELF DONE', flush=True)

if 'look' in args:
    clean(); [bpy.data.meshes.remove(m) for m in list(bpy.data.meshes)]; folder = args[args.index('look') + 1]; names = [a for a in args[args.index('look') + 2:]] or ['split_0', 'split_1', 'split_2', 'round', 'half', 'seat', 'block', 'crane']; sky(power=4.2)
    for n in names:
        was = set(bpy.data.objects); bpy.ops.import_scene.fbx(filepath=f'{kit.out}/{n}.fbx' if n not in ('reflector', 'shelf') else f'{kit.out}/Resources/{n}.fbx'); new = [o for o in bpy.data.objects if o not in was]
        for o in new: o.hide_render = not o.name.endswith('LOD0')
        o = next(o for o in new if o.name.endswith('LOD0')); o.parent = None; was_ = o.matrix_world.copy(); lie = {'split_0': (-.75, -.35, .06, 0), 'split_1': (-.72, -.62, .06, .3), 'split_2': (-.45, -.5, .06, -.2), 'round': (.05, -.55, .1, .5), 'half': (.4, -.65, .02, -.9), 'seat': (0, .45, .14, 1.5), 'block': (.85, -.25, 0, 0), 'crane': (-1.3, 1.1, 0, 0), 'rodrest': (0, 0, 0, 0), 'reflector': (0, 0, 0, 0), 'shelf': (0, 0, 0, 0)}[n]
        o.matrix_world = Matrix.Translation(lie[:3]) @ Matrix.Rotation(lie[3], 4, 'Z') @ (Matrix.Rotation(-math.pi / 2 if n.startswith(('split', 'half')) else 0, 4, 'Y')) @ was_
    if names == ['reflector']:
        dress()
        for n, eye, at in (('eye', (.3, -2.9, 1.1), (0, 0, .35)), ('near', (-.5, -.95, .75), (-.35, 0, .5)), ('side', (2.2, -.5, .8), (0, 0, .35)), ('back', (-.9, 1.9, 1.5), (0, 0, .35))): shoot(f'{folder}/wall{n}.jpg', eye, at, 40, (1200, 700))
        sys.exit()
    if names == ['shelf']:
        dress()
        for n, eye, at in (('eye', (.3, -1.5, 1.5), (0, 0, .3)), ('near', (-.55, -.55, .8), (-.25, 0, .45)), ('side', (1.4, -.3, .7), (0, 0, .3)), ('front', (0, -1.7, .45), (0, 0, .3))): shoot(f'{folder}/shelf{n}.jpg', eye, at, 36, (1200, 700))
        sys.exit()
    dress(); shoot(folder + '/wood.jpg', (.1, -2.3, 1.5), (.05, -.1, .15), 44); shoot(folder + '/wood-near.jpg', (-.15, -1.25, .6), (-.3, -.4, .05), 40); shoot(folder + '/wood-block.jpg', (.6, -1.1, .95), (.82, -.25, .3), 40)
print('WOOD DONE')
