"""Blender: what lies on the floor of a fir wood, for GroundCover: litter and moss that climb the foot of a trunk, litter with twigs and flakes of bark, fallen branches, seedlings, low shrubs.
Tools/blender.sh --factory-startup -b -P Tools/make_floor.py -- <folder with the Poly Haven models> Assets/Art/Cover [picture.jpg]
One picture for all but the seedlings and the shrubs (floor_d.png, floor_n.jpg), looked at from above: moss_01, dry_branches_medium_01 and bark_debris_01 laid by thousands on the litter of Assets/Art/Ground. Seedlings wear the boughs of Assets/Art/Trees/spruce_d.png, shrubs the sprigs of Assets/Art/Camp/bilberry_d.png."""
import ast, os, sys
here = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, here)
from floor_parts import *
from mathutils.kdtree import KDTree
SIZE, METRES = 2048, 2.0
SPRAYS = next(eval(compile(ast.Expression(n.value), 'sheets', 'eval')) for n in ast.parse(open(here + '/make_sprays.py').read()).body if isinstance(n, ast.Assign) and getattr(n.targets[0], 'id', '') == 'SHEETS')['spruce'][1]
TILES = {'ring': (0, 1.5, 2, .5), 'cone': (.05, .8, .22, .64), 'long': (1.5, .5, .5, 1), 'litter0': (0, 0, .75, .75), 'litter1': (.75, 0, .75, .75), 'bark': (1.5, 0, .5, .5)}  # left, bottom, width, height in metres
# ---------------------------------------------------------------- the picture
def place(name, edge):
    """Where things may lie in a tile: `edge(px, py)` is above 0 there. Tries a few times, else None."""
    x, y, w, h = TILES[name]; m = .02
    def spot(least=0., x=x, y=y, w=w, h=h):
        for _ in range(12):
            p = (U(x + m, x + w - m), U(y + m, y + h - m))
            if edge(np.array(p[0]), np.array(p[1])) > least: return p
    return spot
def round_(name, seed, big, wild=.24):
    x, y, w, h = TILES[name]; cx, cy = x + w / 2, y + h / 2
    return lambda px, py: big - np.hypot((px - cx) / w * 2, (py - cy) / h * 2) + wild * rough(px * 1.3 + seed, py * 1.3, seed) + wild * .5 * rough(px * 4 + seed, py * 4, seed + 3)
for name, seed, big in (('litter0', 41, .50), ('litter1', 42, .40), ('long', 43, .45)):
    e = round_(name, seed, big); x, y, w, h = TILES[name]; mat_of(lambda a, b, e=e: e(a, b) - .04, x, y, w, h, 0, .95); s = place(name, e); loose = place(name, lambda a, b, e=e: e(a, b) + .28)
    strew(9000, s); strew(4500, loose); sprays(9, s); bits(9, s); bits(3, loose, (.10, .22)); bark(7, s)
    tuft = lambda a, b, e=e, seed=seed: np.minimum(e(a, b), rough(a * 3, b * 3, seed + 9) - .55); carpet(1500, place(name, tuft), lambda *p: .006)
x0, y0, _, _ = TILES['ring']; top = lambda px: .30 + .10 * rough(px, px * 0 + .3, 61); low = lambda px: .10 + .05 * rough(px, px * 0 + .8, 62)
band = lambda a, b: np.minimum(b - y0 - low(a), top(a) - (b - y0)); s = place('ring', band)
mat_of(lambda a, b: band(a, b) - .01, x0, y0, 2, .5, 0, .85); strew(15000, s); strew(5000, place('ring', lambda a, b: band(a, b) + .06)); sprays(10, lambda: s(.03)); bits(9, lambda: s(.02), (.08, .20)); bark(10, s)
green = lambda a, b: np.minimum(band(a, b), .35 * rough(a, b * 1.3, 63) + .12 * rough(a * 4, b * 4, 64) + (b - y0 - .26)); carpet(6000, place('ring', green), lambda *p: .012, lean=1.0)
x, y, w, h = TILES['bark']; soil_bark = Heap(); soil_bark.v.append(QUAD * V(w, h, 1) + V(x, y, .02)); soil_bark.uv.append(QUAD[:, :2]); soil_bark.tone.append(np.ones(6))

x, y, w, h = TILES['bark']; first = len(moss.tone); carpet(9000, lambda: (lambda p: p if rough(p[0] * 3, p[1] * 1.5, 72) > .25 else None)((U(x, x + w), U(y, y + h))), lambda *p: .03, size=(1.2, 2.0)); moss.tone[first:] = [t * .5 for t in moss.tone[first:]]  # on roots and fallen boughs; this tile gets no shade of its own
cones = Heap(); x, y, w, h = TILES['cone']; cone(cones, V(x + w / 2, y + h / 2 - .03, .1), (0, 0, math.pi / 2), .55)
mats = [material('moss', P('moss_01', 'diff_2k.jpg'), P('moss_01', 'alpha_2k.png'), grade=(.62, .72, .68)), material('wood', P('dry_branches_medium_01', 'diff_2k.jpg')), material('flake', P('bark_debris_01', 'diff_2k.jpg'), grade=(.9, .8, .75)),
        material('soil', art + '/Ground/forest_d.jpg'), material('needle', None, colour=(.062, .042, .026)), material('spray', art + '/Trees/spruce_d.png', 'own', grade=(1.02, .72, .48), grey=True), material('bark', art + '/Trees/spruce_bark_d.jpg', grade=(1.53, 1.79, 2.25)), material('cone', None, colour=(.105, .064, .036))]
for h_, (m, _, _) in zip((moss, wood, flake, soil, needle, spray, soil_bark, cones), mats): h_.make(m.name, m)

camera(SIZE, METRES)
bare, lit, facing = shot('bare', mats), shot('lit', mats), shot('facing', mats); seen = bare[..., 3] > .4; light = lit[..., :3].mean(-1); light = np.clip(light / light[seen].mean(), .25, 1.6); light[:int(SIZE * .25), int(SIZE * .75):] = 1
colour = bare[..., :3] * light[..., None]
for n, (x, y, w, h) in TILES.items(): q = SIZE / METRES; r = np.s_[int(y * q):int((y + h) * q), int(x * q):int((x + w) * q)]; print('TILE', n, 'covered', round(float(seen[r].mean()), 2), 'colour', colour[r][seen[r]].mean(0).round(3))
for _ in range(24):  # colour runs on beyond every edge, or the small pictures get black rims
    grown = np.zeros_like(colour); n = np.zeros(seen.shape)
    for d in ((0, 1), (0, -1), (1, 0), (-1, 0)): k = np.roll(seen, d, (0, 1)); grown += np.roll(colour, d, (0, 1)) * k[..., None]; n += k
    new = ~seen & (n > 0); colour[new] = grown[new] / n[new][:, None]; seen = seen | new
t_ = np.s_[:int(SIZE * .25), int(SIZE * .75):]; g = colour[t_].mean((0, 1)); colour[t_] = g * (np.maximum(colour[t_], 1e-4) / g) ** 1.35  # seen from standing height the scales on the roots ran into one brown
colour[~seen] = colour[seen].mean(0); colour = np.where(colour <= .0031308, colour * 12.92, 1.055 * np.maximum(colour, 1e-9) ** (1 / 2.4) - .055)
def save(name, a, fmt): j = bpy.data.images.new(name, SIZE, SIZE, alpha=True); j.pixels.foreach_set(np.clip(a, 0, 1).astype(np.float32).ravel()); j.file_format = fmt; j.filepath_raw = f'{out}/{name}'; j.save(quality=93) if fmt == 'JPEG' else j.save()
save('floor_d.png', np.dstack([colour, bare[..., 3]]), 'PNG'); facing[bare[..., 3] <= .4, :3] = (.5, .5, 1); n = facing[..., :3] * 2 - 1; n = n * V(.8, .8, 1)
q = int(TILES['bark'][2] * SIZE / METRES); i = bpy.data.images.load(art + '/Trees/spruce_bark_n.jpg'); i.scale(q, q); rough_ = np.empty(q * q * 4, np.float32); i.pixels.foreach_get(rough_); n[:q, -q:, :2] += (rough_.reshape(q, q, 4)[..., :2] * 2 - 1) * 2.2  # the bark tile, the lower right corner, is one flat sheet; its grade above takes back what the floor's tint (FloorBuilder) takes from the trunk's colour
n /= np.linalg.norm(n, axis=-1, keepdims=True); save('floor_n.jpg', np.dstack([n * .5 + .5, np.ones((SIZE, SIZE))]), 'JPEG')

# ---------------------------------------------------------------- the pieces
for o in list(bpy.data.objects): bpy.data.objects.remove(o)
def tile(name, inset=0.): x, y, w, h = TILES[name]; return lambda s, t: ((x + w * (inset + (1 - 2 * inset) * s)) / METRES, (y + h * (inset + (1 - 2 * inset) * t)) / METRES)
def flat(name, high, steps, curl=.0, rim=.008):
    w, h = TILES[name][2:]; got = []
    for n in steps:
        p = Piece(); p.sheet(lambda s, t: V((s - .5) * w, (t - .5) * h, rim + (high - rim) * max(0, 1 - (2 * s - 1) ** 2 - (2 * t - 1) ** 2) ** .6 * (1 + .35 * math.sin(s * 11 + t * 5) * math.sin(t * 9 + 1)) + curl * math.sin(s * 9 + t * 4) * math.sin(t * 7)), line(n), line(n), tile(name)); got.append(p)
    return got
def scatter(pieces, seed, reach):
    """Cones lying about in a heap near by: half a spindle each, its picture from above. Further off the ground's own will do."""
    k = np.random.default_rng(seed); u = tile('cone', .04)
    for _ in range(4):
        a, r, turn, long = k.uniform(0, 6.3), reach * k.uniform(.3, 1), k.uniform(0, 6.3), k.uniform(.085, .12); c, s_ = math.cos(turn), math.sin(turn); fat = lambda t: .17 * long * max(.12, math.sin(math.pi * (.06 + .9 * t))) ** .6
        def at(s, t): p = V((s - .5) * 2 * fat(t), (t - .5) * long, .010 + fat(t) * (1.0 * math.sin(math.pi * s) + .35)); return V(p[0] * c - p[1] * s_ + r * math.cos(a), p[0] * s_ + p[1] * c + r * math.sin(a), p[2])
        pieces[0].sheet(at, line(4), line(4), u, up=lambda s, t: ((s - .5) * 2 * c, (s - .5) * 2 * s_, 1.8))
    return pieces
def roots(p, count, along, across):
    """Roots that leave the trunk, sink and are gone."""
    x, y, w, h = TILES['bark']; k = np.random.default_rng(7)
    for i in range(count):
        a0, bend, far, wide = (i + k.uniform(-.25, .25)) * math.tau / 5, k.uniform(-.5, .5), k.uniform(1.15, 1.75), k.uniform(.10, .16)
        def at(s, t):
            r = .10 + (far - .10) * t; a = a0 + bend * t * t + .09 * math.sin(6 * t + i); half = wide * (1.25 - t) * (1 + .9 * max(0, .25 - t) * 4 * .5); o, n = V(math.cos(a), math.sin(a), 0), V(-math.sin(a), math.cos(a), 0); z = np.interp(r, (.10, .30, .5, .68, .95, 1.25, 2), (.42, .24, .16, .10, .045, .01, -.01))
            return o * r + n * half * (2 * s - 1) + UP * (z + half * .75 * math.sin(math.pi * s) * (1 - t ** 3) - .05 * abs(2 * s - 1) - .20 * t ** 3)
        p.sheet(at, line(across), line(along), lambda s, t: ((x + w * (.05 + .05 * i + .7 * (s if i % 2 else 1 - s))) / METRES, (y + h * (.03 + .94 * abs((t * along + 1) % 2 - 1))) / METRES))  # to and fro between the rows, or the scales are drawn out
def foot():
    """A low heap against a trunk of 1 m across at the ground, closed over its middle: trunks lean, and a ring stood off them. GroundCover scales it."""
    got = []; way = [(1.25, .0), (.95, .035), (.68, .085), (.42, .18), (.12, .30)]  # up to the roots: lower, one looked through under them
    for around, rows in ((20, (0, 1, 2, 3, 4)), (12, (0, 2, 4)), (8, (0, 3))):
        def at(s, t): r, z = [np.interp(t * 4, range(5), [q[k] for q in way]) for k in (0, 1)]; a = -s * math.tau; r = r * (1 + .10 * math.sin(3 * a + 1) * (1 - t) + .05 * math.sin(7 * a)); return V(math.cos(a) * r, math.sin(a) * r, z)
        p = Piece(); u = tile('ring'); p.sheet(at, line(around), [q / 4 for q in rows], lambda s, t: (s * 1.0, u(0, .06 + t * .90)[1]), up=lambda s, t: (math.cos(s * math.tau) * (.3 + .9 * t), -math.sin(s * math.tau) * (.3 + .9 * t), 1.1 - .6 * t)); got.append(p)
    roots(got[0], 5, 7, 4); roots(got[1], 5, 4, 2); return got
def lain(co):
    """A branch let down onto the ground all along, a third of it sunk: the scan arched over it. Where one twig crosses another they are pressed together."""
    near = KDTree(len(co)); [near.insert((c[0], c[1], 0), i) for i, c in enumerate(co)]; near.balance(); got = co.copy()
    for i, c in enumerate(co): z = co[[k for _, k, _ in near.find_range((c[0], c[1], 0), .022)], 2]; half = max(.002, np.ptp(z) / 2); thick = min(half, .024); got[i, 2] = (c[2] - (z.min() + z.max()) / 2) / half * thick + thick / 3
    return got
def branch(ks, wants):
    """The scanned branches lying down, thinned; their bark is a tile of the picture."""
    got = []; x, y, w, h = TILES['bark']
    for want in wants:
        p = Piece()
        for k, (at, turn) in ks:
            v, uv = BRANCHES[k]; spots, back = np.unique(np.round(v, 5), axis=0, return_inverse=True); v = lain(spots)[back.ravel()]; keys, idx = np.unique(np.round(np.hstack([v, uv]), 5), axis=0, return_inverse=True); f = idx.reshape(-1, 3)
            me = bpy.data.meshes.new('b'); me.from_pydata(keys[:, :3].tolist(), [], f.tolist()); me.uv_layers.new(name='u').data.foreach_set('uv', keys[f.ravel(), 3:].astype(np.float32).ravel()); o = bpy.data.objects.new('b', me); scene.collection.objects.link(o)
            d = o.modifiers.new('d', 'DECIMATE'); d.ratio = want / len(ks) / len(f); d.use_collapse_triangulate = True; done = o.evaluated_get(bpy.context.evaluated_depsgraph_get()).to_mesh(); m = Euler((0, 0, turn)).to_matrix(); u = done.uv_layers[0].data
            for g in done.polygons:
                b = len(p.v)
                for l in g.loop_indices: i = done.loops[l].vertex_index; q = done.vertices[i]; p.v.append(np.array(m @ q.co) + V(*at, 0)); p.n.append(np.array(m @ q.normal)); p.uv.append(((x + w * (u[l].uv[0] % 1)) / METRES, (y + h * (u[l].uv[1] % 1)) / METRES))
                p.f.append(tuple(range(b, len(p.v))))
            bpy.data.objects.remove(o)
        got.append(p)
    return got
def seedling(seed, high):
    """A spruce some knee high: an upright stem in needles, five branches to a whorl, a hand and a half between the whorls, short ones at the top that reach up, long ones below that lie out. Sprays of SHEETS (make_sprays.py), drawn for this size."""
    k = np.random.default_rng(seed); got = [Piece() for _ in range(3)]; stem = lambda z: V(.012 * math.sin(z * 5), .012 * math.cos(z * 4), z); tile = SPRAYS
    for n, (z, long, rise) in enumerate(((.09, .33, .12), (.23, .36, .25), (.37, .29, .45), (.50, .21, .7), (.62, .13, 1.0))):
        for i in range(5):
            a = n * 2.4 + (i + k.uniform(-.2, .2)) * math.tau / 5; l = long * high / .8 * k.uniform(.8, 1.12); o, s = V(math.cos(a), math.sin(a), 0), V(-math.sin(a), math.cos(a), 0); x, y, w, h = tile[f'young{(i + n) % 2}' if l > .24 else f'young{2 + (i + n) % 2}']
            foot = stem(z * high / .8 + k.uniform(-.015, .015)); half = l * h / w * 1.05
            at = lambda u, v, o=o, s=s, l=l, foot=foot, rise=rise, half=half: foot + o * l * u * (1 - .15 * rise) + s * half * (v - .5) + UP * l * (rise * u - (.30 - .18 * rise) * u * u * 1.6 + .10 * u ** 4 - .25 * abs(v - .5) * half / l)
            uv = lambda u, v, x=x, y=y, w=w, h=h: (x + w * u, y + h * v); up = lambda u, v, o=o: tuple(o * .5 + UP)
            got[0].sheet(at, line(2 if n < 3 else 1), line(2), uv, up); got[1].sheet(at, line(1), line(2), uv, up)
            x, y, w, h = tile['leader']; f = l * 1.6; got[0].sheet(lambda u, v, at=at: at(u, .5) + UP * .056 * (v - .45), line(2 if n < 3 else 1), line(1), lambda u, v, x=x, y=y, w=w, h=h, f=f: (x + w * (1 - f + f * u), y + h * v), up)  # needles stand all round a shoot: one card upright along each branch
            if i % 5 < 4: got[2].sheet(at, line(1), line(1), uv, up)
    x, y, w, h = tile['leader']  # the stem, upright from the ground to the tip; from afar a spray stood on end fills the middle
    for p, rows in zip(got, (4, 2, 1)):
        for i in range(2):
            a = i * math.pi / 2 + .4; d = V(math.cos(a), math.sin(a), 0); p.sheet(lambda u, v, d=d: stem(high * (1.04 * v - .02)) + d * .062 * (u - .5) * (1.15 - .35 * v), line(1), line(rows), lambda u, v: (x + w * v, y + h * u), lambda u, v, d=d: tuple(d * (u - .5) + UP * .6))
    for p in got[1:]:
        for i in range(2):
            a = i * math.pi / 2; d = V(math.cos(a), math.sin(a), 0); x, y, w, h = tile[f'young{i}']; p.sheet(lambda u, v, d=d: stem(high * v) + d * high * (.62 - .42 * v) * (u - .5), line(1), line(1), lambda u, v, x=x, y=y, w=w, h=h: (x + w * v, y + h * u), lambda u, v, d=d: tuple(d * (u - .5) + UP * .8))
    return got
def shrub(seed):
    """Low leafy growth, a hand to two high: two strips of bilberry thicket (bush0, bush1 of make_sprays.py), each bent in the middle. Strips of neighbours cross and close the patch."""
    k = np.random.default_rng(seed); got = []; stand = [(k.uniform(0, 6.3), .07, k.uniform(.12, .5), 'bush0'), (k.uniform(0, 6.3), .07, k.uniform(.12, .5), 'bush1')]
    for count, grow in ((2, 1), (1, 1.3), (1, 1.32)):
        p = Piece(); fold = .55 if grow < 1.32 else 0
        for a, r, lean, tile in stand[:count]:
            x, y, w, h = SPRAYS[tile]; out = V(math.cos(a), math.sin(a), 0); side = V(-out[1], out[0], 0); b = len(p.v)
            for s, t in ((.14, 0), (.5, 0), (.86, 0), (1, .45), (.76, 1), (.5, 1), (.24, 1), (0, .45)) if fold else ((.04, 0), (.96, 0), (.82, 1), (.18, 1)):
                p.v.append(out * (r + fold * .33 * abs(s - .5)) + side * .33 * grow * (s - .5) + (out * math.sin(lean) + UP * math.cos(lean)) * .155 * grow * t - UP * .005); p.uv.append((x + w * s, y + h * t)); p.n.append(out * .3 + side * (s - .5) * .5 + UP)
            p.f += [(b, b + 1, b + 5, b + 6, b + 7), (b + 1, b + 2, b + 3, b + 4, b + 5)] if fold else [(b, b + 1, b + 2, b + 3)]
        got.append(p)
    got[0] = sprigs(seed); return got
# Of the camp's bilberry (Assets/Art/Camp/bilberry_d.png, 1024 px), the two fresh ones without berries (a third has withered dark tips): foot, tip, length in metres with leaves of 2 cm, and the corners of a close outline on either side, as shares of the length.
SPRIGS = {'shoot': ((150, 560), (150, 985), .070, ((.255, .278), (.757, .309)), ((.104, .241), (.807, .228)))}
def sprigs(seed):
    """Bilberry near by: thin green stems from one root that stand apart, each in leaf nearly to the ground, with sprigs in turn to either side, crowded at the tip."""
    k = np.random.default_rng(seed); u = k.uniform; p = Piece()
    def sprig(name, foot, way, rise, big):
        f, t, long, left, right = SPRIGS[name]; f, t = V(*f), V(*t); far = t - f; long = long * big; across = V(-far[1], far[0]); flip = 1 if u() < .5 else -1
        out = V(math.cos(way), math.sin(way), 0); axis = out * math.cos(rise) + UP * math.sin(rise); side = V(-out[1], out[0], 0) * flip; up = UP * math.cos(rise) - out * math.sin(rise); roll = u(-.7, .7); side, up = side * math.cos(roll) + up * math.sin(roll), up * math.cos(roll) - side * math.sin(roll); b = len(p.v)
        for x, y in ((-.02, 0), (.98, 0), left[0], left[1], *((x, -y) for x, y in right)):
            p.v.append(foot + long * (axis * (x - .02) + side * y + up * (u(.15, .6) * abs(y) - .22 * x * x))); q = f + far * x + across * y; p.uv.append((q[0] / 1024, 1 - q[1] / 1024)); p.n.append(up * .5 + UP + out * .3 + side * y * .5)
        p.f += [(b, b + 2, b + 3, b + 1), (b, b + 4, b + 5, b + 1)]
    for i in range(6):
        way = i * 2.4 + u(-.4, .4); lean = u(.03, .38); tall = u(.09, .19); foot = V(math.cos(way), math.sin(way), 0) * (.02 + .035 * i ** .5 * u(.7, 1.3)); out = V(math.cos(way), math.sin(way), 0); bend = u(-.02, .02)
        at = lambda t: foot + out * tall * math.sin(lean) * t ** 1.4 + V(-out[1], out[0], 0) * bend * math.sin(math.pi * t) + UP * (tall * math.cos(lean) * t - .01 * (1 - t))
        for j in range(2):
            b = len(p.v); t = j
            for c in range(3): d = V(math.cos(c * 2.1 + way), math.sin(c * 2.1 + way), 0); p.v.append(at(t) + d * (.0026 - .0015 * t)); p.uv.append((.50 + .10 * c, .65 + .30 * t)); p.n.append(d + UP * .6)
            if j: p.f += [(b + c - 3, b + (c + 1) % 3 - 3, b + (c + 1) % 3, b + c) for c in range(3)]
        side = 1 if u() < .5 else -1
        for t in (.10, .42, .66, .86): side = -side; sprig('shoot', at(t), way + side * u(.5, 2.2), u(.45, 1.15), u(.6, 1.1))
        sprig('shoot', at(1), way + u(-.5, .5), u(.7, 1.15), u(.8, 1.15))
    return p
UP = V(0, 0, 1)
PIECES = {'foot_0': (foot(), 'floor'), 'litter_0': (scatter(flat('litter0', .02, (4, 2, 1), .008), 1, .30), 'floor'), 'litter_1': (flat('litter1', .02, (4, 2, 1), .008), 'floor'), 'litter_2': (scatter(flat('long', .02, (4, 2, 1), .008), 2, .24), 'floor'),
          'branch_0': (branch([(0, ((0, 0), .3))], (360, 120, 28)), 'floor'), 'branch_1': (branch([(1, ((0, 0), 0)), (2, ((.25, .1), 1.1))], (420, 130, 32)), 'floor'), 'seedling_0': (seedling(3, .8), 'seedling'), 'shrub_0': (shrub(4), ('shrub_near', 'shrub', 'shrub'))}
show = {}
for name, (lods, skin) in PIECES.items():
    show[name] = export(name, lods, skin)
print('FLOOR DONE')
