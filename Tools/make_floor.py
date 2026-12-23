"""Blender: what lies on the floor of a fir wood, for GroundCover: litter and moss that climb the foot of a trunk, litter with twigs and flakes of bark, fallen branches, seedlings, cushions of moss, low shrubs.
Tools/blender.sh --factory-startup -b -P Tools/make_floor.py -- <folder with the Poly Haven models> Assets/Art/Cover [picture.jpg]
One picture for all but the seedlings and the shrubs (floor_d.png, floor_n.jpg), looked at from above: moss_01, dry_branches_medium_01 and bark_debris_01 laid by thousands on the litter of Assets/Art/Ground. Seedlings wear the boughs of Assets/Art/Trees/spruce_d.png, shrubs the sprigs of Assets/Art/Camp/bilberry_d.png."""
import os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from floor_parts import *
SIZE, METRES = 2048, 2.0
TILES = {'ring': (0, 1.5, 2, .5), 'cone': (.05, .8, .22, .64), 'shoots': (.34, .78, 1.1, .27), 'cushion': (.36, 1.1, .38, .38), 'long': (1.5, .5, .5, 1), 'litter0': (0, 0, .75, .75), 'litter1': (.75, 0, .75, .75), 'bark': (1.5, 0, .5, .5)}  # left, bottom, width, height in metres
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

x, y, w, h = TILES['shoots']; first = len(moss.tone)
for _ in range(1500):  # moss from the side, four times its size: rows of shoots, one before the other
    a = U(0, 1); k = int(rng.integers(len(STRANDS))); moss.add(STRANDS[k], V(x + U(.03, w - .03), y + .005 + a * .13, .5 - a * .3), (-math.pi / 2 + U(-.3, .3), U(-.5, .5), 0), U(2.6, 4.2), U(.55, 1.1) * (.5 + .8 * a))
x, y, w, h = TILES['cushion']; e = lambda a, b, x=x, y=y, w=w: .82 - np.hypot(a - x - w / 2, b - y - w / 2) / w * 2 + .3 * rough(a * 3, b * 3, 71)
carpet(9000, place('cushion', e), lambda a, b: .05 * min(1, max(0, float(e(np.array(a), np.array(b)))) * 2), size=(1.2, 2.0), lean=.9)
moss.tone[first:] = [t * 1.45 for t in moss.tone[first:]]  # as light as the moss that Ground.hlsl lays
x, y, w, h = TILES['bark']; first = len(moss.tone); carpet(9000, lambda: (lambda p: p if rough(p[0] * 3, p[1] * 1.5, 72) > .25 else None)((U(x, x + w), U(y, y + h))), lambda *p: .03, size=(1.2, 2.0)); moss.tone[first:] = [t * .5 for t in moss.tone[first:]]  # on roots and fallen boughs; this tile gets no shade of its own
cones = Heap(); x, y, w, h = TILES['cone']; cone(cones, V(x + w / 2, y + h / 2 - .03, .1), (0, 0, math.pi / 2), .55)
mats = [material('moss', P('moss_01', 'diff_2k.jpg'), P('moss_01', 'alpha_2k.png'), grade=(.72, .72, .62)), material('wood', P('dry_branches_medium_01', 'diff_2k.jpg')), material('flake', P('bark_debris_01', 'diff_2k.jpg'), grade=(.9, .8, .75)),
        material('soil', art + '/Ground/forest_d.jpg'), material('needle', None, colour=(.066, .038, .021)), material('spray', art + '/Trees/spruce_d.png', 'own', grade=(1.35, .74, .40), grey=True), material('bark', P('dry_branches_medium_01', 'diff_2k.jpg'), grade=(.72, .58, .48)), material('cone', None, colour=(.105, .064, .036))]
for h_, (m, _, _) in zip((moss, wood, flake, soil, needle, spray, soil_bark, cones), mats): h_.make(m.name, m)

camera(SIZE, METRES)
bare, lit, facing = shot('bare', mats), shot('lit', mats), shot('facing', mats); seen = bare[..., 3] > .4; light = lit[..., :3].mean(-1); light = np.clip(light / light[seen].mean(), .25, 1.6); light[:int(SIZE * .25), int(SIZE * .75):] = 1
colour = bare[..., :3] * light[..., None]
for n, (x, y, w, h) in TILES.items(): q = SIZE / METRES; r = np.s_[int(y * q):int((y + h) * q), int(x * q):int((x + w) * q)]; print('TILE', n, 'covered', round(float(seen[r].mean()), 2), 'colour', colour[r][seen[r]].mean(0).round(3))
for _ in range(24):  # colour runs on beyond every edge, or the small pictures get black rims
    grown = np.zeros_like(colour); n = np.zeros(seen.shape)
    for d in ((0, 1), (0, -1), (1, 0), (-1, 0)): k = np.roll(seen, d, (0, 1)); grown += np.roll(colour, d, (0, 1)) * k[..., None]; n += k
    new = ~seen & (n > 0); colour[new] = grown[new] / n[new][:, None]; seen = seen | new
colour[~seen] = colour[seen].mean(0); colour = np.where(colour <= .0031308, colour * 12.92, 1.055 * np.maximum(colour, 1e-9) ** (1 / 2.4) - .055)
def save(name, a, fmt): j = bpy.data.images.new(name, SIZE, SIZE, alpha=True); j.pixels.foreach_set(np.clip(a, 0, 1).astype(np.float32).ravel()); j.file_format = fmt; j.filepath_raw = f'{out}/{name}'; j.save(quality=93) if fmt == 'JPEG' else j.save()
save('floor_d.png', np.dstack([colour, bare[..., 3]]), 'PNG'); facing[bare[..., 3] <= .4, :3] = (.5, .5, 1); n = facing[..., :3] * 2 - 1; n = n * V(.8, .8, 1); n /= np.linalg.norm(n, axis=-1, keepdims=True); save('floor_n.jpg', np.dstack([n * .5 + .5, np.ones((SIZE, SIZE))]), 'JPEG')

# ---------------------------------------------------------------- the pieces
for o in list(bpy.data.objects): bpy.data.objects.remove(o)
class Piece:
    def __init__(self): self.v, self.f, self.uv, self.n = [], [], [], []
    def sheet(self, at, us, vs, uv, up=None):
        """A grid: `at(s, t)` in space, `uv(s, t)` in the picture; `up` is the normal, or None for the surface's own."""
        b = len(self.v)
        for t in vs:
            for s in us:
                p = at(s, t); self.v.append(p); self.uv.append(uv(s, t)); e = .01; g = np.cross(at(s + e, t) - at(s - e, t), at(s, t + e) - at(s, t - e)); g = g / (np.linalg.norm(g) + 1e-9); g = g if g[2] >= 0 or up else -g; q = V(*up(s, t)) if up else g; self.n.append(q / np.linalg.norm(q))
        w = len(us); self.f += [(b + j * w + i, b + j * w + i + 1, b + (j + 1) * w + i + 1, b + (j + 1) * w + i) for j in range(len(vs) - 1) for i in range(w - 1)]
    def make(self, name, skin):
        f = [q if np.dot(np.cross(self.v[q[1]] - self.v[q[0]], self.v[q[2]] - self.v[q[0]]), sum(self.n[i] for i in q)) >= 0 else q[::-1] for q in self.f]
        m = bpy.data.meshes.new(name); m.from_pydata([tuple(p) for p in self.v], [], f); at = np.empty(len(m.loops), np.int32); m.loops.foreach_get('vertex_index', at); m.uv_layers.new(name='UVMap').data.foreach_set('uv', np.array(self.uv, np.float32)[at].ravel()); m.materials.append(bpy.data.materials.get(skin) or bpy.data.materials.new(skin)); m.polygons.foreach_set('use_smooth', [True] * len(f)); m.update()
        m.normals_split_custom_set_from_vertices([tuple(x) for x in self.n]); o = bpy.data.objects.new(name, m); scene.collection.objects.link(o); return o
line = lambda n: [i / n for i in range(n + 1)]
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
        pieces[0].sheet(at, line(4), line(4), u, up=lambda s, t: ((s - .5) * 2 * c, (s - .5) * 2 * s_, .6))
    return pieces
def roots(p, count, along, across):
    """Roots that leave the trunk, sink and are gone."""
    x, y, w, h = TILES['bark']; k = np.random.default_rng(7)
    for i in range(count):
        a0, bend, far, wide = (i + k.uniform(-.25, .25)) * math.tau / 5, k.uniform(-.5, .5), k.uniform(1.15, 1.75), k.uniform(.10, .16)
        def at(s, t):
            r = .10 + (far - .10) * t; a = a0 + bend * t * t + .09 * math.sin(6 * t + i); half = wide * (1.25 - t) * (1 + .9 * max(0, .25 - t) * 4 * .5); o, n = V(math.cos(a), math.sin(a), 0), V(-math.sin(a), math.cos(a), 0); z = np.interp(r, (.10, .30, .5, .68, .95, 1.25, 2), (.42, .24, .16, .10, .045, .01, -.01))
            return o * r + n * half * (2 * s - 1) + UP * (z + half * .75 * math.sin(math.pi * s) * (1 - t ** 3) - .05 * abs(2 * s - 1) - .06 * t ** 4)
        p.sheet(at, line(across), line(along), lambda s, t: ((x + w * (.08 + .16 * i + .14 * s)) / METRES, (y + h * (.04 + .9 * t)) / METRES))
def foot():
    """A low heap against a trunk of 1 m across at the ground, closed over its middle: trunks lean, and a ring stood off them. GroundCover scales it."""
    got = []; way = [(1.25, -.05), (.95, .02), (.68, .08), (.42, .15), (.12, .19)]
    for around, rows in ((20, (0, 1, 2, 3, 4)), (12, (0, 2, 4)), (8, (0, 3))):
        def at(s, t): r, z = [np.interp(t * 4, range(5), [q[k] for q in way]) for k in (0, 1)]; a = -s * math.tau; r = r * (1 + .10 * math.sin(3 * a + 1) * (1 - t) + .05 * math.sin(7 * a)); return V(math.cos(a) * r, math.sin(a) * r, z)
        p = Piece(); u = tile('ring'); p.sheet(at, line(around), [q / 4 for q in rows], lambda s, t: (s * 1.0, u(0, .06 + t * .90)[1]), up=lambda s, t: (math.cos(s * math.tau) * (.3 + .9 * t), -math.sin(s * math.tau) * (.3 + .9 * t), 1.1 - .6 * t)); got.append(p)
    roots(got[0], 5, 7, 4); roots(got[1], 5, 4, 2); return got
def branch(ks, wants):
    """The scanned branches lying down, thinned; their bark is a tile of the picture."""
    got = []; x, y, w, h = TILES['bark']
    for want in wants:
        p = Piece()
        for k, (at, turn) in ks:
            v, uv = BRANCHES[k]; keys, idx = np.unique(np.round(np.hstack([v, uv]), 5), axis=0, return_inverse=True); f = idx.reshape(-1, 3)
            me = bpy.data.meshes.new('b'); me.from_pydata(keys[:, :3].tolist(), [], f.tolist()); me.uv_layers.new(name='u').data.foreach_set('uv', keys[f.ravel(), 3:].astype(np.float32).ravel()); o = bpy.data.objects.new('b', me); scene.collection.objects.link(o)
            d = o.modifiers.new('d', 'DECIMATE'); d.ratio = want / len(ks) / len(f); d.use_collapse_triangulate = True; done = o.evaluated_get(bpy.context.evaluated_depsgraph_get()).to_mesh(); m = Euler((0, 0, turn)).to_matrix(); u = done.uv_layers[0].data; low = min(q.co[2] for q in done.vertices)
            for g in done.polygons:
                b = len(p.v)
                for l in g.loop_indices: i = done.loops[l].vertex_index; q = done.vertices[i]; p.v.append(np.array(m @ (q.co - Vector((0, 0, low + .05)))) + V(*at, 0)); p.n.append(np.array(m @ q.normal)); p.uv.append(((x + w * (u[l].uv[0] % 1)) / METRES, (y + h * (u[l].uv[1] % 1)) / METRES))
                p.f.append(tuple(range(b, len(p.v))))
            bpy.data.objects.remove(o)
        got.append(p)
    return got
def seedling(seed, high):
    k = np.random.default_rng(seed); got = [Piece() for _ in range(3)]; h = .12 * high; turn = 0
    stem = lambda z: V(.02 * math.sin(z * 5), .02 * math.cos(z * 4), z)
    while h < high * .93:
        t = h / high; turn += 1.1
        for i in range(5):
            a = turn + (i + k.uniform(-.2, .2)) * math.tau / 5; l = high * (.42 * (1 - t) ** .8 + .06) * k.uniform(.75, 1.15); o = V(math.cos(a), math.sin(a), 0); s = V(-math.sin(a), math.cos(a), 0); rise = .25 + .6 * t; left = .25 * (i % 2)
            at = lambda u, v, o=o, s=s, l=l, h=h, rise=rise: stem(h) + o * l * u + s * l * .8 * (v - .5) + UP * l * (rise * u - .45 * u * u - .35 * abs(v - .5))
            uv = lambda u, v, left=left: ((left + .25 * u), .25 * v); up = lambda u, v, o=o: tuple(o * .5 + UP * 1.0)
            got[0].sheet(at, line(2), line(2), uv, up); got[1].sheet(at, line(1), line(2), uv, up)
            if i % 5 < 3: got[2].sheet(at, line(1), line(1), uv, up)
        h += high * .15 * (1 - .45 * t)
    # Boughs lying level vanish from the side: from afar two boughs stood on end, crossed, are the tree. Near by they are only the leader.
    for g, n, low, wide in zip(got, (2, 2, 2), (.62, .02, .02), (.2, .62, .72)):
        for i in range(n): a = i * math.pi / n; d = V(math.cos(a), math.sin(a), 0); g.sheet(lambda u, v, d=d: stem(high * (low + (1.05 - low) * u)) + d * high * wide * (v - .5), line(1), line(1), lambda u, v, i=i: (.25 * i + .25 * u, .25 * v), lambda u, v: (0, 0, 1))
    return got
def tuft():
    """A cushion of moss that stands a few centimetres above the ground, shoots all round its edge. They lean in and end below its top: seen from behind they are black."""
    got = []; k = np.random.default_rng(5); u = tile('shoots', .02)
    for n, cards in ((4, 9), (2, 5), (1, 0)):
        p = Piece(); high = .055; p.sheet(lambda s, t: V((s - .5) * .38, (t - .5) * .38, -.004 + high * max(0, 1 - ((2 * s - 1) ** 2 + (2 * t - 1) ** 2) / 1.1) ** .5 if n > 1 else .02), line(n), line(n), tile('cushion'), up=lambda s, t: (1.2 * (s - .5), 1.2 * (t - .5), 1))
        for i in range(cards):
            a = i * math.tau / cards; r, l = .140, .40 / cards + .035; o, s_ = V(math.cos(a), math.sin(a), 0), V(-math.sin(a), math.cos(a), 0); left = k.uniform(0, .75)
            p.sheet(lambda s, t, o=o, s_=s_: o * (r + .035 * (1 - t)) + s_ * l * 2 * (s - .5) + UP * (-.022 + .052 * t), line(1), line(1), lambda s, t, left=left: u(left + .22 * s, t), lambda s, t, o=o: tuple(o * .6 + UP))
        got.append(p)
    return got
def shrub(seed):
    """Low leafy growth, a hand to two high: sprigs of the scanned bilberry."""
    k = np.random.default_rng(seed); got = []; sprigs = ((.05, .41, .505, .95, False), (.012, .26, .02, .45, True)) # left, right, bottom, top in bilberry_d.png; the second hangs there
    stand = [(k.uniform(0, 6.3), .26 * math.sqrt(k.uniform(0, 1)), k.uniform(0, 6.3), k.uniform(.15, .8), k.uniform(.10, .19), i % 2) for i in range(16)]
    for count, grow in ((16, 1), (9, 1.2), (4, 1.45)):
        p = Piece()
        for a, r, turn, lean, high, kind in stand[:count]:
            l, r_, b, t_, hangs = sprigs[kind]; high *= grow; out = V(math.cos(turn), math.sin(turn), 0); side = V(-math.sin(turn), math.cos(turn), 0); foot = V(math.cos(a) * r, math.sin(a) * r, -.015); wide = high * (r_ - l) / (t_ - b)
            p.sheet(lambda s, t: foot + side * wide * (s - .5) + (out * math.sin(lean) + UP * math.cos(lean)) * high * t, line(1), line(1), lambda s, t: (l + (r_ - l) * s, t_ - (t_ - b) * t if hangs else b + (t_ - b) * t), lambda s, t: tuple(out * .3 + UP))
        got.append(p)
    return got
UP = V(0, 0, 1)
PIECES = {'foot_0': (foot(), 'floor'), 'litter_0': (scatter(flat('litter0', .02, (4, 2, 1), .008), 1, .30), 'floor'), 'litter_1': (flat('litter1', .02, (4, 2, 1), .008), 'floor'), 'litter_2': (scatter(flat('long', .02, (4, 2, 1), .008), 2, .24), 'floor'),
          'branch_0': (branch([(0, ((0, 0), .3))], (360, 150, 60)), 'floor'), 'branch_1': (branch([(1, ((0, 0), 0)), (2, ((.25, .1), 1.1))], (420, 180, 70)), 'floor'), 'seedling_0': (seedling(3, .8), 'seedling'), 'tuft_0': (tuft(), 'floor'), 'shrub_0': (shrub(4), 'shrub')}
show = {}
for name, (lods, skin) in PIECES.items():
    obs = [p.make(f'{name}_LOD{i}', skin) for i, p in enumerate(lods)]; print('FLOOR', name, [sum(len(f) - 2 for f in p.f) for p in lods], [round(d, 2) for d in obs[0].dimensions]); bpy.ops.object.select_all(action='DESELECT'); [o.select_set(True) for o in obs]
    bpy.ops.export_scene.fbx(filepath=f'{out}/{name}.fbx', use_selection=True, object_types={'MESH'}, bake_space_transform=True, apply_scale_options='FBX_SCALE_UNITS', mesh_smooth_type='OFF', add_leaf_bones=False); show[name] = obs
print('FLOOR DONE')
