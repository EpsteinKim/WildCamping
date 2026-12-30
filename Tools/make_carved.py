"""Blender: the lure one whittles by the fire (Carving, Whittling): slim and stout body, what is fixed to them, the stick they are cut from, the knife (carved.fbx),
and one picture for all of it: carved_d.png (bare wood and the rest), carved_n.png, carved_m.png, carved_p.png (red: how pale the ash makes it, green: how dark the soot, blue: from which fish on it is scratched, alpha: resin over the pebble).
Tools/blender.sh --factory-startup -b -P Tools/make_carved.py -- Assets/Art/Tackle [look <folder>]
After photographs of hand-carved plugs of 6 to 9 cm. What makes them look real: thickest a third behind the nose, then a long taper to a tail cut off blunt; flat facets of the knife, not a turned round;
wire screw eyes and bronzed trebles as wide as the body is high; a lip bent from tin; thin paint rubbed into the grain, gone where teeth and hooks reach.
Written in Unity's axes: nose at +z, back up, metres; the line's ring where the minnow has it (Angler.LureRing)."""
import sys, os, math
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), 'camp'))
import kit
from kit import *
args = sys.argv[sys.argv.index('--') + 1:]; kit.out = os.path.abspath(args[0]); clean()
N, NOSE = 512, .035; BODY = .78   # the picture; the body's skin lies in its upper half, this much of its width

# ---------------------------------------------------------------- the picture: rows run up. Lower half: handle | bark over blade | ends, tin, bronze, pebble over feather | hoof of nothing
rng = np.random.default_rng(5); n_ = lambda h, w, a, b: noise(rng, (h, w), a, b)
WOOD = np.array((.58, .43, .265))
col = np.ones((N, N, 3)) * WOOD; paint = np.zeros((N, N, 4)); metal = np.zeros((N, N)); smooth = np.full((N, N), .3); rise = np.zeros((N, N))
grain = .6 * n_(N, N, 1.1, 38) + .4 * n_(N, N, .7, 12)   # along the picture's width, as all wood here lies
rings_ = np.sin(np.linspace(0, 44, N)[:, None] + 1.6 * n_(N, N, 40, 90)); col = col * (1 + .10 * grain + .07 * rings_)[..., None]; rise += .012 * grain
W = int(N * BODY); body = slice(N // 2, N), slice(0, W); H = N // 2
t = np.broadcast_to((np.arange(W) + .5) / W, (H, W)); a = np.broadcast_to(((np.arange(H) + .5) / H)[:, None], (H, W)); up = -np.cos(TAU * a)   # -1 the belly's seam, 1 the back
rough = n_(H, W, 2, 5); patch = n_(H, W, 14, 22); g = .35 * grain[body] + .8 * n_(H, W, .55, 16); brushed = n_(H, W, 1.0, 45)   # thin paint: gone from the raised threads of the wood, thicker and thinner by the stroke, never in clouds
pale = np.clip(.88 + .03 * patch + .05 * brushed - .55 * np.clip(g - .85, 0, 2) - .10 * np.clip(rough, 0, 3), 0, 1); dark = np.clip(.98 + .015 * brushed - .50 * np.clip(g - 1.15, 0, 2) - .03 * np.clip(rough, 0, 3), 0, 1)
dark *= 1 - .30 * ease(-.55, -.95, up + .08 * rough)   # rubbed on from the back: the belly keeps some of the wood
eye = .5 - np.arccos(np.clip(.28, -1, 1)) / TAU; far = np.minimum(np.hypot((t - .105) * 70, (a - (.5 - .20)) * 30), np.hypot((t - .105) * 70, (a - (.5 + .20)) * 30))   # mm, about
dot, ring_ = ease(1.35, 1.1, far), ease(2.3, 2.05, far)
gill = np.abs(np.hypot((t - .10) * 70, (np.abs(a - .5) - .20) * 30) - 6.2); cut = ease(.42, .22, gill) * ease(.155, .175, t) * ease(.42, .36, np.abs(a - .5)) * ease(.10, .13, np.abs(a - .5))   # a gill scratched with the point
pale = pale * (1 - ring_) * (1 - .8 * cut); dark = dark * (1 - ring_) * (1 - .9 * cut); c = col[body]; c = mix(c, (.030, .022, .017), dot); col[body] = c
rise[body] += -.10 * cut - .16 * dot; smooth[body] = np.clip(.33 + .06 * patch + .045 * rough + .05 * brushed, .14, .56)
paint[body][..., 0] = 0
teeth = np.zeros((H, W)); r2 = np.random.default_rng(17); yy, xx = np.mgrid[0:H, 0:W]
for k in range(14):   # each fish: two short rows of scratches across the flanks where its jaws closed, a few of them long where it shook
    at, side = r2.normal(.50, .17), r2.choice((.26, .74)); lean = r2.normal(0, .5); order = 1 - k / 16
    for row in (-1, 1):
        for j in range(r2.integers(3, 6)):
            x0 = (np.clip(at, .16, .9) + row * r2.uniform(.03, .055)) * W + r2.normal(0, 5); y0 = (side + (j - 2) * .055 + r2.normal(0, .012)) * H; long_ = r2.uniform(5, 12) * (2.2 if r2.random() < .18 else 1); ang = lean + r2.normal(0, .25)
            dx, dy = xx - x0, yy - y0; u = dx * math.cos(ang) + dy * math.sin(ang); v = -dx * math.sin(ang) + dy * math.cos(ang); wide = 1.25 * np.sqrt(np.clip(1 - (u / long_) ** 2, 0, 1))
            hit = (np.abs(u) < long_) & (np.abs(v) < wide); teeth = np.where(hit, np.maximum(teeth, order), teeth)
chip = n_(H, W, 2.6, 3.4) + 1.6 * np.exp(-((t - .33) / .05) ** 2) * ease(-.5, -.9, up) + 1.4 * ease(.05, 0, t) + 1.2 * ease(.95, 1, t)   # where the belly's hooks knock, at the nose and the tail
teeth = np.maximum(teeth, .9 * ease(2.3, 4.2, chip)); paint[body] = np.stack([pale, dark, teeth, ease(1, .8, np.hypot((t - .47) * 70 / 5.2, np.minimum(a, 1 - a) * 30 / 2.9) + .05 * rough)], -1)
def part(x0, y0, x1, y1): return slice(int(y0 * N), int(y1 * N)), slice(int(x0 * N), int(x1 * N))
def fill(q, colour, m, s, more=0, high=0):
    h, w = q[0].stop - q[0].start, q[1].stop - q[1].start; col[q] = np.array(colour) * (1 + more)[..., None] if np.ndim(more) else np.ones((h, w, 3)) * colour; metal[q] = m; smooth[q] = s; rise[q] = high
q = part(0, .25, .5, .5); h, w = 128, 256; hold = ease(.0, .35, np.linspace(0, 1, w))[None] * ease(1, .7, np.linspace(0, 1, w))[None]
fill(q, (.50, .33, .175), 0, .46 + .10 * hold + .02 * n_(h, w, 3, 9), .10 * grain[q] - .22 * hold * np.clip(.7 + .3 * n_(h, w, 9, 16), 0, 1) - .05 * np.clip(n_(h, w, 1, 7), 1, 3), .008 * grain[q])   # curly birch, dark where the hand has it
q = part(.5, .25, 1, .5); lent = np.clip(n_(h, w, 1.6, 1.2) - 1.7, 0, 1); fill(q, (.150, .105, .070), 0, .22, .20 * n_(h, w, 3, 14) + .12 * n_(h, w, 1, 2) + 1.3 * lent, .05 * n_(h, w, 3, 9) + .10 * lent)   # alder bark with its pores
q = part(0, .125, .5, .25); h = 64; y = np.linspace(0, 1, h)[:, None]; bevel = ease(.2, .17, y); hone = n_(h, w, 9, .5)
rs = np.random.default_rng(31); fine = noise(rs, (h, w), 14, .5); coarse = noise(rs, (h, w), 10, 1.1); stain = np.clip(noise(rs, (h, w), 5, 9) - .5, 0, 1.2) * (1 - bevel); spine = ease(.86, .90, y)
fill(q, (.36, .325, .28), 1 - (spine > .5) * np.ones((h, w)), np.clip(.36 + .16 * bevel + .018 * fine + .02 * np.clip(coarse, -1, 2) * (1 - bevel) - .12 * stain - .14 * spine, .12, .8), .70 * bevel + .02 * fine - .12 * stain - .50 * spine, .006 * fine * (1 - spine))   # carbon steel: the flat dull from the stone, scratched across and stained by sap, warm enough that a blue sky leaves it grey; the ground bevel brighter; the back never polished, under its dark skin
q = part(.5, .125, .625, .25); w = 64; yy, xx = np.mgrid[0:h, 0:w]; d = np.hypot(xx - 30, yy - 33); fill(q, WOOD * 1.12, 0, .22, .10 * np.sin(d * 1.5) + .05 * n_(h, w, 1, 1), .02 * n_(h, w, 1.5, 1.5))   # end grain
q = part(.625, .125, .75, .25); fill(q, (.60, .60, .585), 1, np.clip(.48 + .09 * n_(h, w, 6, 6), .25, .7), .06 * n_(h, w, 7, 7) - .25 * np.clip(n_(h, w, 3, 3) - 1.3, 0, 1), .012 * n_(h, w, 7, 7))   # tin of an old can
q = part(.75, .125, .875, .25); fill(q, (.235, .165, .095), 1, .58, .08 * n_(h, w, 5, 5))   # bronzed hooks
q = part(.875, .125, 1, .25); fill(q, (.20, .195, .185), 0, .42, .12 * n_(h, w, 4, 4) + .1 * n_(h, w, 1, 1))   # a pebble
q = part(0, 0, 1, .125); w = N; x = np.linspace(0, 1, w)[None]; y = np.abs(np.linspace(-1, 1, h))[:, None]; bars = ease(-.25, .25, np.sin(x * 46 - y * 2.2) + .25 * n_(h, w, 2, 2))
fill(q, (.115, .085, .058), 0, .3, 1.7 * bars * ease(1, .75, y) + .18 * np.sin((x * 200 + y * 26) * TAU / 2) + .1 * n_(h, w, 1, 3)); col[q] = mix(col[q], (.42, .37, .28), np.broadcast_to(ease(.10, .05, y), (h, w)))   # a barred feather with its quill
q = part(.965, .5, 1, 1); h, w = q[0].stop - q[0].start, q[1].stop - q[1].start; fill(q, (.20, .040, .030), 0, .34, .25 * np.sin(np.linspace(0, 60 * TAU, h))[:, None] + .1 * n_(h, w, 1, 1), .02 * np.sin(np.linspace(0, 60 * TAU, h))[:, None] * np.ones((h, w)))   # waxed thread
q = part(.885, .5, .96, 1); h, w = q[0].stop - q[0].start, q[1].stop - q[1].start; x = np.linspace(0, 1, w)[None]; y = np.linspace(0, 1, h)[:, None]; inside = ease(.47, .53, x); rim = np.minimum(np.abs(x - .5), np.minimum(x, 1 - x)) * 4   # a shaving from its outer end up: outer face, inner face; its torn rims browner
fill(q, WOOD * 1.06, 0, .3, .13 * n_(h, w, 30, .8) - .16 * inside - .34 * ease(.45, .05, rim), .010 * n_(h, w, 30, .8)); shade = np.ones((N, N)); shade[q] = (1 - .30 * inside) * (1 - .25 * y)   # what is rolled up lies in its own shadow: in the mask, not in the colour
save('carved_d.png', srgb(col)); save('carved_n.png', bumps(rise, (.18, .18))); save('carved_m.png', np.stack([metal, shade, np.zeros_like(metal), np.clip(smooth, 0, 1)], -1)); save('carved_p.png', paint)

# ---------------------------------------------------------------- the forms
def whole(b):
    """Every closed part with its outside out: on a thin blade Blender guesses wrong."""
    left = set(b.faces)
    while left:
        todo = [left.pop()]; part = []
        while todo:
            f = todo.pop(); part.append(f)
            for e in f.edges:
                for g in e.link_faces:
                    if g in left: left.discard(g); todo.append(g)
        if sum(f.verts[0].co.dot(f.verts[1].co.cross(f.verts[2].co)) for f in part) < 0: bmesh.ops.reverse_faces(b, faces=part)
class Form:
    def __init__(s): s.v, s.f, s.uv = [], [], []
    def loft(s, rings, lay, ends=None):
        """Closed rings joined one to the next; lay(ring, corner 0..count) and ends(point) give the place in the picture."""
        c, b = len(rings[0]), len(s.v)
        for r in rings: s.v += [(-p[0], -p[2], p[1]) for p in r]   # Unity's axes into Blender's
        for i in range(len(rings) - 1):
            for k in range(c): j = (k + 1) % c; s.f.append([b + i * c + k, b + i * c + j, b + (i + 1) * c + j, b + (i + 1) * c + k]); s.uv.append([lay(i, k), lay(i, k + 1), lay(i + 1, k + 1), lay(i + 1, k)])
        if ends:
            for i in (0, len(rings) - 1): s.f.append([b + i * c + k for k in range(c)]); s.uv.append([ends(p) for p in rings[i]])
    def wire(s, points, r, box=(.76, .135, .11, .11), sides=7):
        P = [np.array(p, float) for p in points]; side = None; out = []; n = len(P)
        for i, p in enumerate(P):
            d = P[min(i + 1, n - 1)] - P[max(i - 1, 0)]; d /= np.linalg.norm(d); side = np.cross(d, (0, 1, 0) if abs(d[1]) < .9 else (1, 0, 0)) if side is None else side - d * side.dot(d); side /= np.linalg.norm(side); u = np.cross(side, d); R = r(i / (n - 1)) if callable(r) else r
            out.append([p + (side * math.cos(q) + u * math.sin(q)) * R for q in np.arange(sides) * TAU / sides])
        s.loft(out, lambda i, k: (box[0] + box[2] * i / n, box[1] + box[3] * k / sides), lambda p: (box[0] + box[2] * .5 + p[0], box[1] + box[3] * .5 + p[1]))
    def ring(s, at, r, wire, turn=0, turns=1.0, steps=16):
        """In the plane of y and z; turned about z."""
        c, q = math.cos(turn), math.sin(turn); k = int(steps * turns); s.wire([(at[0] - math.sin(w) * r * q + .0005 * w / TAU * (turns > 1), at[1] + math.sin(w) * r * c, at[2] + math.cos(w) * r) for w in np.linspace(0, TAU * turns, k + 1)], wire)
    def treble(s, at, size, lean):
        """Three hooks on one shank that hangs from `at` along -z, leant down by `lean` degrees."""
        c, q = math.cos(math.radians(lean)), math.sin(math.radians(lean)); tip = lambda x, y, z: (at[0] + x, at[1] + y * c + z * q, at[2] + z * c - y * q); w = size * .040; g = size * .40
        s.wire([tip(0, 0, 0), tip(0, 0, -size * .55), tip(0, 0, -size * .72)], w * 1.35)
        for k in range(3):
            b = math.radians(90 + 120 * k); o = lambda y, z: tip(math.cos(b) * y, math.sin(b) * y, z); m = [(0, -.5 * size)] + [(g / 2 * (1 - math.cos(e)), -size * .80 - g / 2 * 1.1 * math.sin(e)) for e in np.linspace(.15, math.pi, 11)] + [(g * .98, -size * .66), (g * .93, -size * .52)]
            s.wire([o(*p) for p in m], lambda f: w * (1 if f < .86 else max(.08, (1 - f) / .14))); s.wire([o(g * .95, -size * .60), o(g * .80, -size * .66)], lambda f: w * (.6 - .5 * f), sides=4)
    def done(s, name, sharp=60): 
        o = mesh(name, s.v, s.f, [c for f in s.uv for c in f], ['carved'], sharp=sharp); b = bmesh.new(); b.from_mesh(o.data); bmesh.ops.remove_doubles(b, verts=b.verts, dist=1e-7); bmesh.ops.triangulate(b, faces=b.faces); bmesh.ops.dissolve_degenerate(b, dist=3e-5, edges=b.edges); bmesh.ops.triangulate(b, faces=b.faces); bmesh.ops.recalc_face_normals(b, faces=b.faces); whole(b); b.to_mesh(o.data); b.free(); return o
place = lambda x, y, w, h, k: lambda p: (x + w * (.5 + p[0] * k), y + h * (.5 + p[1] * k))
END = place(.505, .13, .115, .115, 48)

class Shape:
    """high, wide: half the height and width where it is thickest, tail: how much of it the cut-off tail has, m; seed of the knife."""
    def __init__(s, long_, high, wide, tail, seed, M=8, uneven=.034, stroke=(.14, .27), corner=110):
        s.long, s.high, s.wide, s.tail, s.corner = long_, high, wide, tail, corner; r = np.random.default_rng(seed); s.at = (np.arange(M) + .5 + r.uniform(-.26, .26, M)) / M * TAU; s.cuts = []
        for k in range(M):   # each facet was made in three to five strokes; between them its plane breaks
            c = [0, .06 + r.uniform(0, .03)]
            while c[-1] < .86: c.append(c[-1] + r.uniform(*stroke))
            s.cuts.append((np.array(c[:-1] + [1.]) if c[-1] > .97 else np.array(c + [1.]), r.normal(0, uneven, 16)))
    def full(s, t): return np.where(t < .33, .36 + .64 * np.sin(np.pi / 2 * np.clip(t / .33, 0, 1)) ** .72, s.tail + (1 - s.tail) * (.5 + .5 * np.cos(np.pi * np.clip((t - .33) / .67, 0, 1))) ** .9)
    def r(s, t, a):
        """How far the wood reaches at t (0 nose to 1 tail) towards the angle a (0 to the right, a quarter turn up)."""
        total = 0
        for k, b in enumerate(s.at):
            c = math.cos(a - b)
            if c <= .05: continue
            cuts, off = s.cuts[k]; reach = [math.hypot(s.wide * math.cos(b), s.high * math.sin(b)) * float(s.full(q)) * (1 + off[i]) for i, q in enumerate(cuts)]; total += (c / np.interp(t, cuts, reach)) ** s.corner
        return total ** (-1 / s.corner) * (1 - .30 * max(0, 1 - t / .012) - .16 * max(0, 1 - (1 - t) / .010))
    def ring(s, t, cols): return [(math.cos(a) * s.r(t, a), math.sin(a) * s.r(t, a) - .0004 - .0010 * float(s.full(np.array(t))) * (s.high / .006), NOSE - t * s.long) for a in -math.pi / 2 + np.arange(cols) * TAU / cols]
    def body(s, name, rows, cols):
        ts = np.concatenate([[0, .006, .013, .03], np.linspace(.055, .955, rows), [.98, .991, 1]]); f = Form(); rings = [s.ring(t, cols) for t in ts]
        disc = lambda q, dz: [(math.cos(a) * .0008, math.sin(a) * .0008 + np.mean([p[1] for p in q]), q[0][2] + dz) for a in -math.pi / 2 + np.arange(cols) * TAU / cols]   # the cut ends: a flat facet's points in one line would make faces without area
        f.loft(rings, lambda i, k: ((.5 + ts[i] * (W - 1)) / N, .5 + .5 * (.004 + .992 * k / cols)))
        for q, dz in ((rings[0], .0002), (rings[-1], -.0001)): pair = [q, disc(q, dz)]; f.loft(pair, lambda i, k: END(pair[i][k % cols]), END); return f.done(name, 75)
    def fit(s, name, hook):
        f = Form(); tail = NOSE - s.long; belly = min(p[1] for p in s.ring(.36, 24)); at = NOSE - .36 * s.long
        f.ring((0, .0005, NOSE + .0011), .0016, .00036); f.ring((0, belly - .0007, at), .0015, .00034); f.ring((0, 0, tail - .0011), .0016, .00036); f.ring((0, 0, tail - .0038), .0019, .0003, math.pi / 2, 1.7)
        f.treble((0, belly - .0020, at), hook, 38); f.treble((0, 0, tail - .0052), hook, 4)
        chin = min(p[1] for p in s.ring(.07, 24)); z0, y0 = NOSE - .07 * s.long - .002, chin + .0022; long_, wide = .0135 + .05 * (s.high - .0056), .0052 + .35 * (s.wide - .0046); rings = []   # the lip, set into a cut of the chin
        for u in np.linspace(0, 1, 9):
            w = wide * (.62 + .38 * math.sin(math.pi / 2 * min(1, u * 1.6))) * math.sqrt(max(.03, 1 - max(0, (u - .55) / .45) ** 2.4)); mid = lambda x: np.array((x, y0 - math.sin(.72) * u * long_ + .0006 * (x / wide) ** 2, z0 + math.cos(.72) * u * long_)); xs = np.linspace(-w, w, 7); rings.append([mid(x) + (0, .00026, .0002) for x in xs] + [mid(x) - (0, .00026, .0002) for x in xs[::-1]])
        f.loft(rings, lambda i, k: (.63 + .115 * (.5 + rings[i][k % 14][0] * 40 + .02 * (k % 14 > 6)), .13 + .112 * i / 8), place(.63, .13, .112, .112, 42)); return f.done(name, 40)
slim, stout = Shape(.070, .0056, .0046, .44, 3), Shape(.062, .0088, .0076, .40, 8, 11, .014, (.09, .15), 55); made = []   # the stout one was gone over with short strokes, or its outline had kinks
for name, s, hook in (('slim', slim, .0125), ('stout', stout, .0145)):
    b, f = s.body(name, 52, 56), s.fit(name + '_fit', hook); low = join(name + '_low', [s.body('b', 11, 14), copy(f)]); far = thinned(low, name + '_far', 1500); q = bmesh.new(); q.from_mesh(far.data); bmesh.ops.dissolve_degenerate(q, dist=2e-5, edges=q.edges); bmesh.ops.triangulate(q, faces=q.faces); q.to_mesh(far.data); q.free(); bpy.data.objects.remove(low); made += [b, f, far]

# The stick: bark, its rings in order from the end that is worked, so that it is peeled by leaving some out (Whittling); and the cone of bare wood where the bark ends.
rng3 = np.random.default_rng(3); bump = rng3.normal(0, .03, (60, 16)); f = Form(); zs = np.concatenate([np.linspace(.0385, 0, 12), np.linspace(-.0035, -.0385, 11), [-.05, -.065, -.082, -.1, -.117, -.133, -.15, -.165]]); RB = .0100
f.loft([[(math.cos(a) * RB * (1 + bump[i, k] + .05 * math.sin(2 * a + 9 * z)), math.sin(a) * RB * (1 + bump[i, k]), z) for k, a in enumerate(np.arange(16) * TAU / 16)] for i, z in enumerate(zs)], lambda i, k: (.505 + .99 * (abs(((zs[i] + .2) / .1) % 2 - 1)) * .5, .2505 + .249 * k / 16), END); made.append(f.done('stick', 50))
rr = np.random.default_rng(6).normal(0, .05, 9); f = Form(); f.loft([[(math.cos(a) * r * (1 + rr[k]), math.sin(a) * r * (1 + rr[k]), z) for k, a in enumerate(np.arange(9) * TAU / 9)] for z, r in ((-.002, .0088), (0, .0101), (.004, .0088), (.013, .0040), (.0135, .0030))], lambda i, k: (.80 + .02 * i, .52 + .45 * k / 9), END); made.append(f.done('shoulder', 20))
# The knife, 19 cm: the handle's middle at 0, blade along +z, edge down.
f = Form(); zs = np.concatenate([[-.0530, -.0525, -.0505], np.linspace(-.045, .045, 15), [.0500, .0515, .0518]]); C = 20
def grip_(z, k): u = (z + .053) / .105; q = -math.pi / 2 + TAU * k / C; h, w = .0128 + .0016 * math.cos(u * TAU) - .0012 * u, .0098 + .0010 * math.cos(u * TAU * 1.0); e = min(1, .55 + 90 * min(z + .0532, .0521 - z)); s_ = lambda x: math.copysign(abs(x) ** .85, x); return (s_(math.cos(q)) * w * e, s_(math.sin(q)) * h * e - .0010 * math.sin(u * math.pi), z)
f.loft([[grip_(z, k) for k in range(C)] for z in zs], lambda i, k: (.004 + .492 * (zs[i] + .053) / .105, .254 + .242 * k / C), lambda p: (.25 + p[0] * 4, .375 + p[1] * 4))
rings = []
for u in np.linspace(0, 1, 16):   # the back straight, the edge sweeping up to the point; flat sides and one narrow bevel ground at the edge: with it halfway up the blade was a little dagger
    z = .050 + .082 * u; top = .0082 - .0022 * ease(.8, 1, u); low = -.0100 + (top + .0100) * max(0, (u - .52) / .48) ** 2.3; low = min(low, top - .0012); tall = top - low; th = .00125 * (1 - .5 * ease(.5, 1, u)); mid = low + tall * .2
    rings.append([(-th, top, z), (th, top, z), (th, mid, z), (.00012, low, z), (-.00012, low, z), (-th, mid, z)])
RU = [.93, .93, .2, .02, 0, .2]; f.loft(rings, lambda i, k: (.004 + .49 * i / 15, .129 + .117 * RU[k % 6]), lambda p: (.25 + p[0] * 5, .2 + p[1])); made.append(f.done('knife', 28))
# A pebble as large as a pea half, and two narrow barred feathers for the tail, their butts at 0, lying back along -z.
f = Form(); f.loft([[(math.cos(a) * .0030 * math.sin(e) * 1.0, math.sin(a) * .0022 * math.sin(e), .0038 * math.cos(e)) for a in np.arange(10) * TAU / 10] for e in np.linspace(.12, math.pi - .12, 8)], lambda i, k: (.885 + .1 * i / 8, .135 + .1 * k / 10), place(.88, .13, .11, .11, 80)); made.append(f.done('pebble'))
f = Form()
for side in (-1, 1):
    pts = []
    for i, u in enumerate(np.linspace(0, 1, 15)):
        w = .0029 * (math.sin(math.pi * min(1, u * 1.02 + .06)) ** .6) * (1 - .30 * ((i * 7 + side) % 5 == 0)) + .0005; w = min(w, .0009 + .0020 * float(ease(.12, .30, u))); bow = side * (.0010 + .0042 * u ** 1.6); pts.append((u, w, bow))
    f.loft([[(bow + .00010, w, -.034 * u - .0012 * (1 if i % 2 else 0)), (bow + .00022 * (1 - u), 0, -.034 * u), (bow + .00010, -w, -.034 * u - .0012 * (1 if i % 2 else 0)), (bow - .00010, -w, -.034 * u), (bow - .00022 * (1 - u) - .00005, 0, -.034 * u), (bow - .00010, w, -.034 * u)] for i, (u, w, bow) in enumerate(pts)],
        lambda i, k: (.01 + .98 * i / 14, (.12, .0625, .007, .005, .0625, .118, .12)[k]), lambda p: (.02 + p[0] * 9, .0625 + p[1] * 9))
ts = np.linspace(0, 1, 13); f.loft([[(math.cos(a) * (.00135 + .00022 * (i % 2)) * (.72 if i in (0, 12) else 1), math.sin(a) * (.00125 + .00022 * (i % 2)) * (.72 if i in (0, 12) else 1), .0006 - .0056 * u) for a in np.arange(10) * TAU / 10] for i, u in enumerate(ts)], lambda i, k: (.970 + .026 * i / 12, .52 + .46 * k / 10), lambda p: (.982 + p[0] * 8, .75 + p[1] * 8))   # bound on with thread
made.append(f.done('vanes', 50))
# What the knife takes off (Shavings): a curl of wood that starts at 0 and rolls up over itself, its axis along x; a flake of bark, its outside up.
f = Form(); rings = []
R0 = .0068   # an open roll of a ribbon 5 mm wide: a tight and wide one read as a chip
for u in np.linspace(0, 1, 37):
    q = u * 2.3 * TAU; r = R0 - .0042 * u; w = .0024 * (.30 + .70 * math.sin(math.pi * min(1, .10 + u * .9)) ** .6) * (1 + .12 * math.sin(u * 23)); x = .0085 * u ** 1.2; p = lambda x_, r_: (x_, R0 - r_ * math.cos(q), r_ * math.sin(q))
    rings.append([p(x - w, r), p(x + w, r), p(x + w, r - .0002), p(x - w, r - .0002)])
f.loft(rings, lambda i, k: (.885 + .075 * (.02, .47, .53, .97, .985)[k], .51 + .48 * i / 36), lambda p: (.89 + p[0] * 2, .52 + p[1] * 2)); made.append(f.done('curl'))
f = Form(); f.loft([[(x * w, .0008 - 42 * (x * w) ** 2 + y, z) for x, y in ((-1, 0), (-.4, .0005), (.4, .0004), (1, 0), (.9, -.0005), (-.9, -.0005))] for z, w in ((-.0058, .0012), (-.0045, .0030), (-.001, .0036), (.003, .0031), (.0055, .0020), (.0064, .0008))], lambda i, k: (.55 + .07 * i / 5, .30 + (0, .012, .026, .038, .041, .078, .081)[k]), place(.56, .30, .1, .1, 30)); made.append(f.done('flake', 50))
for o in made: print('CARVED', o.name, tris(o), [round(x * 1000, 1) for x in o.dimensions], flush=True)
only(*made); bpy.ops.export_scene.fbx(filepath=f'{kit.out}/carved.fbx', use_selection=True, object_types={'MESH'}, bake_space_transform=True, apply_scale_options='FBX_SCALE_UNITS', mesh_smooth_type='OFF', add_leaf_bones=False)

# ---------------------------------------------------------------- a look at it: the grey form, bare, pale, dark, bitten
if 'look' in args:
    folder = args[args.index('look') + 1]; os.makedirs(folder, exist_ok=True)
    def worn(dark_, fish, weighted):
        p = paint[..., 1 if dark_ else 0] * (1 - ((paint[..., 2] > 1 - (fish + .5) / 16) & (paint[..., 2] > 0)))[...] if fish else paint[..., 1 if dark_ else 0]
        q = mix(col, (.040, .035, .031) if dark_ else (.66, .635, .575), p); return mix(q, (.16, .075, .022), paint[..., 3] * weighted)
    def skin(name, c, grey=False):
        m = material(name); m.use_nodes = True; b = next(n for n in m.node_tree.nodes if n.type == 'BSDF_PRINCIPLED')
        if grey: b.inputs['Base Color'].default_value = (.4, .4, .4, 1); b.inputs['Roughness'].default_value = .6; return m
        save(f'{name}.png', srgb(c), folder); T = m.node_tree; I = lambda path, srgb_: (lambda n: (setattr(n, 'image', bpy.data.images.load(path)), setattr(n.image.colorspace_settings, 'name', 'sRGB' if srgb_ else 'Non-Color'), setattr(n.image, 'alpha_mode', 'CHANNEL_PACKED'), n)[-1])(T.nodes.new('ShaderNodeTexImage'))
        T.links.new(I(f'{folder}/{name}.png', True).outputs[0], b.inputs['Base Color']); x = T.nodes.new('ShaderNodeNormalMap'); T.links.new(I(f'{kit.out}/carved_n.png', False).outputs[0], x.inputs['Color']); T.links.new(x.outputs[0], b.inputs['Normal'])
        k = I(f'{kit.out}/carved_m.png', False); s = T.nodes.new('ShaderNodeSeparateColor'); T.links.new(k.outputs[0], s.inputs[0]); T.links.new(s.outputs[0], b.inputs['Metallic']); v = T.nodes.new('ShaderNodeMath'); v.operation = 'SUBTRACT'; v.inputs[0].default_value = 1; T.links.new(k.outputs[1], v.inputs[1]); T.links.new(v.outputs[0], b.inputs['Roughness']); return m
    looks = dict(grey=skin('g', col, True), raw=skin('raw', col), pale=skin('pale', worn(0, 0, 0)), dark=skin('dark', worn(1, 0, 0)), bitten=skin('bitten', worn(0, 9, 1)), worn=skin('worn', worn(1, 7, 1)))
    by = {o.name: o for o in made}
    for o in made: o.hide_render = True
    def put(names, look, at, turn=0, roll=0):
        for n in names:
            c = copy(by[n]); c.hide_render = False; c.data.materials.clear(); c.data.materials.append(looks[look]); c.data.transform(Matrix.Translation(at) @ Matrix.Rotation(turn, 4, 'Z') @ Matrix.Rotation(roll, 4, 'Y'))
    side = math.pi / 2
    for i, (kind, dy) in enumerate((('slim', 0), ('stout', .036))):
        for j, look in enumerate(('grey', 'pale', 'dark', 'bitten' if i == 0 else 'worn')): put([kind, kind + '_fit'] + (['vanes'] if 0 else []), look, ((j - 1.5) * .10, dy, .012), side)
    put(['knife'], 'raw', (-.10, -.05, .004), side, side); put(['stick'], 'raw', (.13, -.055, .010), side); put(['slim_far'], 'pale', (.02, -.04, .012), side); put(['stout_far'], 'dark', (.02, -.075, .012), side)
    put(['curl'], 'raw', (.045, -.092, .001), .5); put(['curl'], 'raw', (.018, -.100, .001), 2.2); put(['flake'], 'raw', (.065, -.085, .002), .9); v = copy(by['vanes']); v.hide_render = False; v.data.materials.clear(); v.data.materials.append(looks['raw']); v.data.transform(Matrix.Translation((-.03, -.085, .006)) @ Matrix.Rotation(side, 4, 'Z') @ Matrix.Rotation(side, 4, 'Y'))
    sky((.75, .15, .5), 3.0, ground=(.30, .29, .27)); scene.render.engine = 'CYCLES'; scene.cycles.samples = 40; scene.cycles.device = 'CPU'; scene.render.resolution_x, scene.render.resolution_y = 1920, 1080; scene.view_settings.view_transform = 'Standard'
    cam = bpy.data.objects.new('cam', bpy.data.cameras.new('cam')); scene.collection.objects.link(cam); scene.camera = cam; cam.data.clip_start = .005
    for name, eye_, to, lens in (('all', (0, -.30, .34), (0, -.018, 0), 38), ('near', (-.02, -.10, .13), (0, .016, .01), 38), ('low', (-.19, -.10, .045), (-.10, .02, .012), 50), ('bits', (.012, -.150, .07), (.012, -.085, .004), 45)):
        cam.location = eye_; cam.rotation_euler = (Vector(to) - Vector(eye_)).to_track_quat('-Z', 'Y').to_euler(); cam.data.lens = lens; scene.render.filepath = f'{folder}/{name}.png'; bpy.ops.render.render(write_still=True)
print('CARVED DONE')
