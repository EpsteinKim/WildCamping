"""Blender: grows the trees: a trunk with roots, boughs from the pictures of Tools/make_sprays.py on bent cards cut close to what is painted on them, three levels, a light caster of shadow, and the crossed cards of the far level.
Tools/blender.sh --factory-startup -b -P Tools/make_wood.py -- Assets/Art/Trees <tree,tree|all> [picture to look at]
Run Tools/make_fir_cards.py afterwards: it paints the far level's pictures.
Normals lie between the card's own and outwards from the crown, so that light goes round a tree as it does in life. A face always points out of the crown; the game turns the normal when it is seen from within."""
import ast, bpy, math, os, sys
import numpy as np
from mathutils import Vector

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from check_loose import Parts, split
args = sys.argv[sys.argv.index('--') + 1:]
out = os.path.abspath(args[0]); here = os.path.dirname(os.path.abspath(__file__))
SHEETS = next(eval(compile(ast.Expression(n.value), 'sheets', 'eval')) for n in ast.parse(open(here + '/make_sprays.py').read()).body if isinstance(n, ast.Assign) and n.targets[0].id == 'SHEETS')
scene = bpy.context.scene
for o in list(bpy.data.objects): bpy.data.objects.remove(o)
unit = lambda v: v / (np.linalg.norm(v) + 1e-9)
V = lambda *a: np.array(a, float)
UP = V(0, 0, 1)

class Sheet:
    """Where the leaves of each tile lie: `edge(tile, t0, t1)` is how far they reach to either side of the axis between two places along it."""
    def __init__(self, name):
        self.metres, self.tiles = SHEETS[name]; self.across = name == 'leafy'  # its boughs stand upright in the picture
        i = bpy.data.images.load(f'{out}/{name}_d.png'); a = np.empty(len(i.pixels), np.float32); i.pixels.foreach_get(a); a = a.reshape(i.size[1], i.size[0], 4)[..., 3] > .3; n = len(a); self.reach, self.ends, self.solid = {}, {}, a
        for t, (l, b, w, h) in self.tiles.items():
            p = a[int(b * n):int((b + h) * n), int(l * n):int((l + w) * n)]; p = p if self.across else p.T  # rows run along the axis
            k = p.shape[1]; some = p.any(1); lo = np.where(some, p.argmax(1), k / 2) / k; hi = np.where(some, k - p[:, ::-1].argmax(1), k / 2) / k; self.reach[t] = (lo, hi); on = np.flatnonzero(some); self.ends[t] = (max(0, on[0] / len(p) - .01), min(1, (on[-1] + 1) / len(p) + .01))
    def edge(self, tile, t0, t1):
        lo, hi = self.reach[tile]; n = len(lo); s = slice(max(0, int(t0 * n)), max(1, min(n, int(math.ceil(t1 * n))))); return max(0, lo[s].min() - .015), min(1, hi[s].max() + .015)
    def uv(self, tile, t, s):
        l, b, w, h = self.tiles[tile]; return (l + w * s, b + h * t) if self.across else (l + w * t, b + h * s)
    def size(self, tile):
        l, b, w, h = self.tiles[tile]; return (h * self.metres, w * self.metres) if self.across else (w * self.metres, h * self.metres)

class Mesh:
    def __init__(self): self.v, self.f, self.uv, self.n, self.m = [], [], [], [], []
    def tube(self, pts, radii, sides, tile, flare=None):
        """`flare(height above the first point, angle)`: how much thicker the foot is."""
        b = len(self.v); n = len(pts); run = 0; turns = max(1, round(math.tau * max(radii) / tile))
        side = unit(np.cross(pts[1] - pts[0], V(.31, .95, .02)))
        for i, p in enumerate(pts):
            d = unit(pts[min(i + 1, n - 1)] - pts[max(i - 1, 0)]); side = unit(side - d * np.dot(side, d)); o = np.cross(d, side)
            if i: run += np.linalg.norm(p - pts[i - 1])
            for k in range(sides + 1):
                a = k % sides / sides * math.tau; w = side * math.cos(a) + o * math.sin(a); r = radii[i] * (flare(i, a) if flare else 1)
                self.v.append(p + w * r); self.uv.append((k / sides * turns, run / tile)); self.n.append(w)
            if i: self.f += [(b + (i - 1) * (sides + 1) + k, b + (i - 1) * (sides + 1) + k + 1, b + i * (sides + 1) + k + 1, b + i * (sides + 1) + k) for k in range(sides)]; self.m += [0] * sides
    def card(self, sheet, tile, path, side, wide, rows, fold, crown, soft=.6, t0=0., t1=1., flat=False):
        """`path(t)`: the axis in space for t of the picture; `side`: across it, for a twisted card a function of t. Two columns, the sides hanging by `fold` of their width, or `flat`: one, cut closer for as many triangles. `crown(p)`: outwards there."""
        if flat: (t0, t1), fold = sheet.ends[tile], 0
        w = 2 if flat else 3; b = len(self.v); ts = [t0 + (t1 - t0) * i / rows for i in range(rows + 1)]; step = (t1 - t0) / rows; low = math.inf
        for i, t in enumerate(ts):
            lo, hi = sheet.edge(tile, max(t0, t - step * .55), min(t1, t + step * .55)); p = path(t); d = unit(path(min(1, t + .03)) - path(max(0, t - .03))); s = side(t) if callable(side) else side; s = unit(s - d * np.dot(s, d)); up = np.cross(d, s)
            if up[2] < 0: up = -up
            for a in ((lo, hi) if flat else (lo, .5, hi)):
                x = (a - .5) * wide; q = p + s * x - up * abs(x) * fold; self.v.append(q); self.uv.append(sheet.uv(tile, t, a))
                own = unit(up + s * np.sign(x) * fold); self.n.append((own, unit(crown(q))))
        for j in range(b, len(self.v)):
            own, away = self.n[j]; own = own if np.dot(own, away + UP * .8) > 0 else -own; self.n[j] = unit(own * (1 - soft) + away * soft + UP * .15)
        for i in range(rows):
            for k in range(w - 1):
                q = [b + i * w + k, b + i * w + k + 1, b + i * w + k + w + 1, b + i * w + k + w]; g = np.cross(self.v[q[2]] - self.v[q[0]], self.v[q[3]] - self.v[q[1]])
                self.f.append(tuple(q) if np.dot(g, sum(self.n[j] for j in q)) > 0 else tuple(q[::-1])); self.m.append(1)  # wound as they are lit: HDRP mirrors the normal of a face seen from behind
    def make(self, name, skins):
        m = bpy.data.meshes.new(name); m.from_pydata([tuple(p) for p in self.v], [], self.f); idx = np.empty(len(m.loops), np.int32); m.loops.foreach_get('vertex_index', idx)
        m.uv_layers.new(name='UVMap').data.foreach_set('uv', np.array(self.uv, np.float32)[idx].ravel())
        for s in skins: m.materials.append(bpy.data.materials.get(s) or bpy.data.materials.new(s))
        m.polygons.foreach_set('material_index', self.m); m.polygons.foreach_set('use_smooth', [True] * len(self.f)); m.update(); m.normals_split_custom_set_from_vertices([tuple(x) for x in self.n])
        o = bpy.data.objects.new(name, m); scene.collection.objects.link(o); return o
    @property
    def faces(self): return sum(len(f) - 2 for f in self.f)

def gather_in(m, name):
    """Moves every part that hangs in the air to the nearest one that does not: wood to wood, leaves to either."""
    from mathutils.bvhtree import BVHTree
    for turn in range(8):
        v, weld, parts, wood = split(np.array(m.v), [list(f) for f in m.f], [k == 0 for k in m.m]); all_ = Parts(v, parts, wood); held = all_.held(); loose = [k for k in range(len(parts)) if k not in held]
        if not loose: break
        trees = {w: BVHTree.FromPolygons([Vector(p) for p in v], [f for k in held if wood[k] or not w for f in parts[k]]) for w in (True, False)}; shift = np.zeros_like(v); far = 0
        for k in loose:
            to, p = min(((trees[wood[k]].find_nearest(p), p) for p in all_.points[k]), key=lambda x: x[0][3]); d = np.array(to[0] - p); far = max(far, np.linalg.norm(d)); shift[list({i for f in parts[k] for i in f})] = d
        m.v = [p + shift[w] for p, w in zip(m.v, weld)]; print('GATHERED', name, 'turn', turn, 'parts', len(loose), 'furthest %.2f' % far)

DEAD = 46  # dead branches of a tall fir
LEVELS = 4  # three to look at, and the one that casts the shadow

FIRS = os.path.expanduser('~/Library/Caches/WildCampingWork/forest-art/src/')  # fir_tree_01 and fir_sapling_medium, Poly Haven, CC0
def scan(model, stem, high, bare, broad, thicker):
    """What a fir is taken from: a scanned trunk with its foot, set to `high`; where the living branches of a modelled forest fir leave the trunk, how long they are and how they bend; its dead branches."""
    import bmesh
    kind = model.rsplit('_', 1)[0]
    with bpy.data.libraries.load(f'{FIRS}{kind}/{kind}.blend') as (a, b): b.objects = [model + '_LOD1'] + ([stem] if stem else [])
    source = b.objects[0]; names = [x.name.split('.')[0] for x in source.material_slots]; bm = bmesh.new(); bm.from_mesh(source.data); bmesh.ops.delete(bm, geom=[f for f in bm.faces if 'twig' in names[f.material_index]], context='FACES'); pieces, seen = [], set()
    for v in bm.verts:
        if v in seen or not v.link_faces: continue
        stack, piece = [v], []; seen.add(v)
        while stack:
            q = stack.pop(); piece.append(q)
            for e in q.link_edges:
                o = e.other_vert(q)
                if o not in seen: seen.add(o); stack.append(o)
        order = {q: i for i, q in enumerate(piece)}; pieces.append((np.array([q.co[:] for q in piece]), [[order[q] for q in f.verts] for f in {f for q in piece for f in q.link_faces}], 'dead' in names[piece[0].link_faces[0].material_index]))
    bm.free(); pieces.sort(key=lambda x: -np.ptp(x[0], 0).max()); own, own_faces, _ = pieces.pop(0)
    def middle(c):
        zs = np.linspace(c[:, 2].min() + .3, c[:, 2].max(), 30); near = [c[np.abs(c[:, 2] - z) < max(.1, np.ptp(c[:, 2]) / 40)] for z in zs]; near = [n[(lambda d: d < 1.3 * np.median(d))(np.hypot(*(n[:, :2] - np.median(n[:, :2], 0)).T))] if len(n) else n for n in near]; mid = np.array([(n[:, :2].min(0) + n[:, :2].max(0)) / 2 if len(n) else (0, 0) for n in near]); wide = np.array([np.median(np.hypot(*(n[:, :2] - m).T)) if len(n) else 0 for n, m in zip(near, mid)])
        return lambda z: V(np.interp(z, zs, mid[:, 0]), np.interp(z, zs, mid[:, 1]), z), lambda z: float(np.interp(z, zs, wide))
    was, _ = middle(own); tall = own[:, 2].max(); feet, dead = [], []
    for c, faces, gone in pieces:
        r = c - np.array([was(z) for z in c[:, 2]]) * V(1, 1, 0); far = np.hypot(r[:, 0], r[:, 1])
        if far.min() > .22 or np.ptp(c, 0).max() < .35: continue
        if gone: dead.append((c, faces)); continue
        i = far.argmin(); foot = r[i]; j = far.argmax(); long = far[j]; way = math.atan2(r[j, 1], r[j, 0]); out_, side = V(math.cos(way), math.sin(way), 0), V(-math.sin(way), math.cos(way), 0); d = r - foot; at_ = d @ out_ / long
        bins = [np.abs(at_ - q) < .12 for q in np.linspace(0, 1, 7)]; feet.append((foot[2], way, long, np.array([[(d[k] @ side).mean() / long, d[k][:, 2].mean() / long] if k.any() else (np.nan, np.nan) for k in bins])))
    c, faces = own.copy(), own_faces
    if stem: c, faces = np.array([v.co[:] for v in b.objects[1].data.vertices]), [list(f.vertices) for f in b.objects[1].data.polygons]
    c = c * V(thicker, thicker, high * .985 / c[:, 2].max()) - UP * .12; at, thick = middle(c); faces = no_stubs(c, faces, at, thick)
    lo, hi, most = min(f[0] for f in feet), max(f[0] for f in feet), max(f[2] for f in feet); real = [(bare + (z - lo) / (hi - lo) * (high - bare - .7), w, l / most * broad, curve) for z, w, l, curve in feet]
    dry = [(np.array([at(q[2] / lo * max(bare, 1.5) + 0) + (q - was(q[2])) * V(1, 1, 0) for q in c_]), f) for c_, f in dead]
    for o in list(b.objects): bpy.data.objects.remove(o)
    bpy.ops.outliner.orphans_purge(do_recursive=True); return at, thick, (c, faces), real, dry

def no_stubs(c, faces, at, thick):
    """Draws every broken stub of a scanned trunk into the spot of bark it grew from. Thinned with the rest it became a flat shard with smeared bark, and pressed against the trunk still a white splinter."""
    out = c - np.array([at(q[2]) for q in c]); r, a = np.hypot(out[:, 0], out[:, 1]), np.arctan2(out[:, 1], out[:, 0]); off = np.zeros(len(c), bool); top = list(range(len(c))); rims = {}
    for i in np.flatnonzero((c[:, 2] > .8) & (r > .9 * np.array([thick(q[2]) for q in c]))):   # against the bark round about, for a trunk is not round; its lower third, for a stub has more points than bark
        off[i] = r[i] > 1.07 * np.percentile(r[(np.abs(c[:, 2] - c[i, 2]) < .15) & (np.abs((a - a[i] + math.pi) % math.tau - math.pi) < .5)], 30)
    def head(i):
        while top[i] != i: top[i] = top[top[i]]; i = top[i]
        return i
    for f in faces:
        out = [i for i in f if off[i]]
        for i in out[1:]: top[head(i)] = head(out[0])
    for f in faces:
        out = [i for i in f if off[i]]
        if out: rims.setdefault(head(out[0]), set()).update(i for i in f if not off[i])
    for h, rim in rims.items(): c[h] = c[list(rim)].mean(0) if rim else at(c[h][2])
    left = [list(dict.fromkeys(head(i) if off[i] else i for i in f)) for f in faces]; print('STUBS', len(rims)); return [f for f in left if len(f) > 2]

def fewer(mesh, points, faces, want, uv, bend=lambda q: q):
    """Lays a scanned piece into the mesh with some `want` triangles; `uv(corners)` puts the bark on."""
    me = bpy.data.meshes.new('wood'); me.from_pydata(points.tolist(), [], faces); o = bpy.data.objects.new('wood', me); scene.collection.objects.link(o); d = o.modifiers.new('d', 'DECIMATE'); d.ratio = min(1, want / max(1, sum(len(f) - 2 for f in faces))); d.use_collapse_triangulate = True
    done = o.evaluated_get(bpy.context.evaluated_depsgraph_get()).to_mesh()
    for f in done.polygons:
        q = np.array([bend(V(*done.vertices[i].co)) for i in f.vertices]); b = len(mesh.v); mesh.v += list(q); mesh.n += [V(*done.vertices[i].normal) for i in f.vertices]; mesh.uv += [tuple(x) for x in uv(q)]; mesh.f.append(tuple(range(b, len(mesh.v)))); mesh.m.append(0)
    bpy.data.objects.remove(o)

# ---------------------------------------------------------------- spruce
TWIST = .16  # turns a metre: straight up, the eyes in the bark stood over one another in rows
EYES = eval(next(l for l in open(os.path.join(os.path.dirname(os.path.abspath(__file__)), 'make_barks.py')) if l.startswith('EYES = '))[7:])
def stubs(lods, at, top, rng):
    """Broken branches in the eyes of the bark (make_barks.py), 1 to 9 cm long, from the foot to `top`. Forest.Skin lays the picture twice round and 2.4 times on 1.5 m. Their place in the picture is 20 lower than any trunk's: so the pixel knows dead wood (Wind.hlsl)."""
    from mathutils.bvhtree import BVHTree
    skin = [BVHTree.FromPolygons([Vector(p) for p in m.v], [f for f, k in zip(m.f, m.m) if k == 0]) for m in lods[:2]]; count = 0
    for row in range(int(top / .625) + 1):
        for a, b, r in EYES:
            for half in (0, 1):
                z = .625 * (row + b); way = ((a + half) / 2 - TWIST * z) * math.tau
                if not .35 < z < top or rng.random() < .25: continue
                out_ = V(math.cos(way), math.sin(way), 0); side = V(-out_[1], out_[0], 0); long = rng.uniform(.06, .10) if rng.random() < .14 else rng.uniform(.015, .05); d = unit(out_ + UP * rng.uniform(-.45, .25) + side * rng.uniform(-.25, .25)); o = np.cross(d, side); wide = r * .00061 * rng.uniform(.75, 1); count += 1
                for m, tree, sides in zip(lods, skin, (4 if z < 3.6 else 3, 3)):
                    hit = tree.ray_cast(Vector(at(z)), Vector(out_))[0]
                    if hit is None or m is lods[1] and long < .02: continue
                    foot = np.array(hit) - out_ * .008; b_ = len(m.v); snap = rng.uniform(-.4, .4); rings = ((0, wide), (long + .008, wide * .62)) if sides == 4 else ((0, wide * 1.2), (long + .008, 0))
                    for h, w in rings:
                        for k in range(sides if w else 1):
                            q = side * math.cos(k / sides * math.tau) + o * math.sin(k / sides * math.tau); m.v.append(foot + d * (h + (snap * w * math.cos(k / sides * math.tau) if h else 0)) + q * w); m.n.append(unit(q + d * (.3 if h else 0))); m.uv.append((.04 * k, -20 + h))
                    new = [(b_ + k, b_ + (k + 1) % sides, b_ + sides + (k + 1) % sides, b_ + sides + k) for k in range(4)] + [(b_ + 4, b_ + 5, b_ + 6, b_ + 7)] if sides == 4 else [(b_ + k, b_ + (k + 1) % 3, b_ + 3) for k in range(3)]
                    for f in new:
                        g = np.cross(m.v[f[1]] - m.v[f[0]], m.v[f[2]] - m.v[f[0]]); m.f.append(f if np.dot(g, sum(m.v[i] for i in f) / len(f) - (foot + d * long / 2)) > 0 else f[::-1]); m.m.append(0)
    print('SNAGS', count)

def spread(m, points, faces, at, high, sides, rows, rng):
    """The foot of a spruce: from `high` metres down it widens in five to seven soft ridges that run out into the ground and are gone; no root lies bare. The bark goes on over it, broader as it does on old trees."""
    from mathutils.bvhtree import BVHTree
    tree = BVHTree.FromPolygons([Vector(p) for p in points], faces); n = int(rng.integers(5, 8)); ridges = [((i + rng.uniform(-.3, .3)) / n * math.tau, rng.uniform(.45, 1), rng.uniform(.20, .34)) for i in range(n)]; b = len(m.v); grid = []
    for k in range(sides + 1):
        a = k % sides / sides * math.tau; out_ = V(math.cos(a), math.sin(a), 0); ridge = max(w * math.exp(-(((a - c + math.pi) % math.tau - math.pi) / wide) ** 2) for c, w, wide in ridges); line = []
        for i in range(rows + 1):
            z = high * 1.06 - (high * 1.06 + .4) * (i / rows) ** .8; f = max(0, 1 - z / high); q = at(max(.6 * high, z)); own = np.hypot(*(np.array(tree.ray_cast(Vector(q), Vector(out_))[0]) - q)[:2])  # as wide as the scan while that is still a trunk, from under its bark to over it
            line.append(at(max(.3 * high, z)) * V(1, 1, 0) + UP * z + out_ * own * (1.012 - .03 * min(1, max(0, z / high - .9) / .16) + .22 * min(f, 1.2) ** 2 + .60 * ridge * min(f, 1.3) ** 1.8))
        grid.append(line)
    for k, line in enumerate(grid):
        v = line[0][2] / 1.5
        for i, p in enumerate(line):
            v -= np.linalg.norm(p - line[i - 1]) / 1.5 * min(1, np.hypot(*(line[0] - at(line[0][2]))[:2]) / np.hypot(*(p - at(max(.3 * high, p[2])))[:2])) ** .6 if i else 0; away = np.cross(grid[(k + 1) % sides][i] - grid[(k - 1) % sides][i], line[max(0, i - 1)] - line[min(rows, i + 1)]); m.v.append(p); m.n.append(unit(away)); m.uv.append((k / sides + TWIST * 1.5 * v, v))
    for k in range(sides):
        for i in range(rows): q = b + k * (rows + 1) + i; m.f.append((q, q + 1, q + rows + 2, q + rows + 1)); m.m.append(0)

def spruce(seed, high, thicker, bare, broad, model, stem=None, young=0., thin_=0., shaded=0., roof=1.):
    """`bare`: metres of trunk under the living crown, with dead stubs; `broad`: how far the lowest boughs reach; `shaded`: up to this share of the crown the boughs on the side of -x are short or dead, for the wood stands there (Forest.Shape turns the tree); `roof`: how much further the lowest metre of the shadow's boughs reaches. The sun comes from above, so it darkens the floor and not the tree itself; a wood of 200 firs a hectare let 29 % of the noon sun down, with 1.7 it is 20."""
    rng = np.random.default_rng(seed); s = Sheet('spruce'); U = lambda a, b: float(rng.uniform(a, b))
    at, thick, (points, faces), real, dry = scan(model, stem, high, bare, broad, thicker); lods = [Mesh() for _ in range(LEVELS)]
    def around(q):
        a = np.array([math.atan2(*(p - at(p[2]))[1::-1]) / math.tau for p in q]); return np.stack([np.where(a - a[0] > .5, a - 1, np.where(a - a[0] < -.5, a + 1, a)) + TWIST * q[:, 2], q[:, 2] / 1.5], 1)
    high_ = min(.85, max(.3, 3.6 * thick(.9))); body = [f for f in faces if max(points[i][2] for i in f) > .92 * high_]  # below, the scan ends in a skirt of ground
    for m, want, (sides, rows) in zip(lods, (620, 260, 55, 65) if young else (720, 340, 55, 65), ((28, 9), (14, 5), (8, 2), (6, 1))): fewer(m, points, body, want, around); spread(m, points, faces, at, high_, sides, rows, np.random.default_rng(seed + 60))
    if not young: stubs(lods, at, bare - .3 if bare > 2 else 2.6, np.random.default_rng(seed + 40))
    h = bare; turn = U(0, 6); count = 0; boughs = []
    top_ = high - .55 - .10 * young; jump = .14 - .10 * young  # a young one stands in open tiers, one a year, under a bare leader: of even boughs all the way up it was a cut-out cone
    while h < top_:
        t = (h - bare) / (high - bare); each = 5 if t > .15 else 4
        for k in range(each):
            a = turn + (k + U(-.22, .22)) / each * math.tau
            l = broad * ((1 - t) ** .74 * (.62 + .38 * min(1, (t + .06) / .16)) + .05) * U(.72, 1.14)
            if rng.random() < .06 + thin_ * (1 - t): l *= .45  # broken by snow, or shaded out
            if not any(abs(h - z) < .30 and abs((a - w + math.pi) % math.tau - math.pi) < .6 for z, w, _, _ in real): boughs.append((h + U(-jump, jump), a, l, t, None))  # where the model has no branch of its own
        turn += 2.4; h += (.42 - .16 * t) * (1 + (.20 - .30 * t) * young) * U(.85, 1.15)
    boughs += [(z, w, max(l * 1.15, .35), (z - bare) / (high - bare), curve) for z, w, l, curve in real if not young or z < top_]; boughs = [(z, w, l * (1 + .28 * young * math.cos(w - seed)), t, c) for z, w, l, t, c in boughs]; boughs.sort(key=lambda x: x[0]); print('FIR', model, 'branches', len(boughs), 'of the model', len(real), 'dead', len(dry))
    def ratio(tile): long, wide = s.size(tile); return wide / long
    gone = []
    for i, (h, a, l, t, curve) in enumerate(boughs):
        own = np.random.default_rng((seed, i)); free = min(1, 1.6 * (1 - t)); h += own.uniform(-.13, .13) * min(1, h) * free; l = min(l * (1 + own.uniform(-.22, .16) * free), broad * 1.25 * ((1 - t) ** .74 + .04)); drop, curl, roll = own.uniform(-.16, .10) * free, 1 + own.uniform(-.3, .6) * free, own.uniform(-.25, .25) * free  # no two alike: at one height, angle and length they stood as flat plates, one above the other. The top keeps its whorls
        dark = max(0, 1 - t / shaded) ** .5 * max(0, .25 - math.cos(a)) if shaded else 0; l *= 1 - .45 * min(1, dark)
        if own.random() < dark * 1.1:
            if h > 1.2: gone.append((h, a, l))
            continue
        out_ = V(math.cos(a), math.sin(a), 0); side = V(-math.sin(a), math.cos(a), 0); foot = at(max(.12, h)); r = thick(h)
        # Old boughs hang and lift their tips; young ones near the top reach up.
        rise, sag, lift = drop - .10 - .30 * (1 - t) ** 1.5 + .75 * t ** 1.5, (.42 * (1 - t) + .05) * curl, (.40 * (1 - t) + .05) * curl; turnaway = U(-.18, .18)
        lowest = foot[2]
        def path(q, l=l, foot=foot, out_=out_, side=side, rise=rise, sag=sag, lift=lift, r=r, w=turnaway): return foot + out_ * (r * .3 + l * q * (1 - .06 * abs(rise))) + side * l * w * q * q + UP * max(l * (rise * q - sag * q * q + lift * q ** 3), .06 - lowest + .10 * q)
        if curve is not None:  # bent as the model's branch is, its tip lifted a little less
            ok = ~np.isnan(curve[:, 0]); knots = np.linspace(0, 1, 7)[ok]; bend = curve[ok]
            def path(q, l=l, foot=foot, out_=out_, side=side, r=r, d=drop - .10, c=(.30 * (1 - t) + .04) * curl): x, y = np.interp(q, knots, bend[:, 0]), np.interp(q, knots, bend[:, 1]); return foot + out_ * (r * .3 + l * q) + side * l * x + UP * max(l * (y + d * q - c * q * q + c * q ** 3), .06 - lowest + .10 * q)
        kinks, knees = own.uniform(-.05, .05, (2, 3)) * l, np.linspace(0, 1, 5)  # no bough is straight between trunk and tip: along the top of the nearest ones ran a ruler's edge
        if foot[2] < 1.5: kinks[0] = abs(kinks[0])  # not into the ground
        def path(q, straight=path, side=side, z=np.r_[0, kinks[0], 0], y=np.r_[0, kinks[1], 0]): return straight(q) + UP * np.interp(q, knees, z) + side * np.interp(q, knees, y)
        crown = lambda p, h=h: V(p[0] - at(h)[0], p[1] - at(h)[1], .35 * broad)
        tile = 'bough2' if t < .12 and rng.random() < .5 else ('bough0', 'bough1')[i % 2] if l > .9 else ('spray0', 'spray1')[i % 2]
        fold = U(.30, .55) * (1 - .4 * t); dice = [rng.random() for _ in range(4)]
        for level, (keep, grow_, rows) in enumerate(((1, 1, 4 if l > 1.2 else 3), (.76, 1.12, 2), (.60 if young else .50 if len(boughs) < 200 else .46, 1.3, 2 if l > .7 else 1), (.42, 1.95 if shaded else 2.4, 1))):  # the shadow's few boughs are so much wider that they stop as much of the sun as the tree does: with 1.45 a quarter too little, and the wood's floor lay in the sun
            m = lods[level]
            under = level == 3 and roof > 1 and h < bare + 1.1
            if (i * .618034 + seed * .1) % 1 >= (1 if under else keep - .04 if level == 3 and roof > 1 else keep): continue
            hung = level < 3 and l > .7 and t < .93
            m.card(s, tile, (lambda q: foot + (path(q) - foot) * V(roof, roof, 1)) if under else path, side * math.cos(roll) + UP * math.sin(roll), l * ratio(tile) * grow_ * (1.12 + (.13 * young if level < 2 else 0)), min(rows, 3) if young else rows, fold, crown, flat=level == 2)  # the third level, 20 to 100 m off, bends too: one stiff card a bough was a shelf
            if young and level < 3 and l > .4:  # twigs within, on the other slant and hanging: one layer of flat boards, and the stem stood there like a pole
                lean = roll + (1.05 if i % 2 else -1.05); short = .62
                m.card(s, ('spray0', 'spray1')[(i + 1) % 2], lambda q: path(q * short) - UP * .16 * l * q, side * math.cos(lean) + UP * math.sin(lean), l * short * ratio('spray0') * 1.6 * grow_, 2 if level == 0 else 1, fold, crown, flat=level == 2)
            if hung:  # twigs that hang from it: along it, seen from the side, and across it, seen from without
                c = ('curtain0', 'curtain1')[i % 2]; deep = min(.66, .18 + .24 * l) * (1, 1.12, 1.35)[level]; f = 1 if dice[3] < .5 else -1
                hang(m, s, c, path(.14 if level < 2 else .03), path(.90), path(.55), deep, 0, lambda p, side=side, f=f: side * f + out_ * .2, dice[3], 2 if level < 2 or l > 1.2 else 1)
                if level < 2 or i % 3 == 0:
                    q = U(.45, .62); p = path(q); w = l * ratio(tile) * (.72 if level < 2 else 1.1); hang(m, s, c, p - side * w / 2, p + side * w / 2, p, deep * .9, fold, crown, dice[1], 2)
        if l > 1.3 and h < 5: lods[0].tube([path(q) - UP * .012 for q in ((0, .14, .36) if young else (0, .10, .22, .36))], [.009 + .006 * l, .007 + .004 * l, .005 + .002 * l, .003][:3 if young else 4], 3 if young else 4, .85)  # thicker or longer ones stood under the needles like an umbrella's ribs
    # Dead wood under the crown, where it stands on the model: thinned, the model's own branches were flat straps without a twig.
    def rod(m, pts, radii, sides):
        k = len(m.uv); m.tube(pts, radii, sides, .85); u0 = U(0, 1)
        for i in range(k, len(m.uv)): c = (i - k) % (sides + 1); m.uv[i] = (u0 + .2 * (c % sides) / sides, m.uv[i][1])  # a strip of the bark, there and back: no seam, and no side of one colour across
    def bare_twigs(on, side, l, nth):
        """The grey twigs of a dead branch, painted: rods as thin as they are were gone at ten paces, and the trunks stood naked."""
        for level, (rolls, grow_, rows) in enumerate((((.6, -.7), 1, 2), ((.5,), 1.2, 1), ((), 0, 0))):
            if level and nth % (1, 1, 3)[level] == 0: lods[level].tube([on(0), on(min(.92, 1.2 / l))], [(0, .015, .024)[level], (0, .007, .012)[level]], 3, .85)  # from 16 m the painted twigs melt away (alpha test) and the trunk stood a bare pole up to its crown: the branch itself as a rod about a pixel wide, for the triangles of the second card; the long ones broken off, or they stood out of the needles like poles
            for roll in rolls: lods[level].card(s, 'dead0', on, side * math.cos(roll) + UP * math.sin(roll), l * ratio('dead0') * 1.5 * grow_, rows, 0, lambda p: V(p[0], p[1], 1), flat=level > 0)
    # The model's dead branches point one way, as in a wind, and are few: taken more than once at other heights (one walks under the lowest), turned round the trunk by the golden angle, each longer or shorter and sagging more or less.
    more = [(c + (at(z) - at(c[np.hypot(*(c - np.array([at(x) for x in c[:, 2]])).T[:2]).argmin(), 2])), f) for (c, f), z in zip(dry * 2, np.linspace(2.6, bare + .8, DEAD - len(dry)))]
    for nth, (c, _) in enumerate(sorted(dry + more, key=lambda x: x[0][:, 2].mean()) if bare > 1 else ()):
        own = np.random.default_rng((seed, 900 + nth)); axis = np.array([at(z) for z in c[:, 2]]); q = (c - axis)[:, 0] + 1j * (c - axis)[:, 1]; far = abs(q); q = q * own.uniform(.75, 1.35) * np.exp(1j * (nth * 2.4 + own.uniform(-.5, .5) - np.angle(q[far.argmax()])))
        c = axis + np.stack([q.real, q.imag, c[:, 2] - axis[:, 2] - own.uniform(-.05, .5) * (far - far.min()) * (.3 + .7 * (far - far.min()) / max(.1, np.ptp(far)))], 1)
        far = np.hypot(*(c - np.array([at(z) for z in c[:, 2]])).T[:2]); foot, tip = c[far.argmin()], c[far.argmax()].copy(); tip[2] = max(tip[2], foot[2] - .7 * np.ptp(far)); way = unit((tip - foot) * V(1, 1, 0)); side = V(-way[1], way[0], 0)
        r = thick(foot[2])
        if foot[2] < 2.5: continue  # where one walks they are broken off: they were straps across the view
        longer = max(1, own.uniform(.6, .9) / max(.05, np.ptp(far))); tip = foot + (tip - foot) * longer
        l = max(.25, np.hypot(*(tip - at(foot[2]))[:2]) - r); foot = at(foot[2]) + way * r * .65; thin = .004 + .004 * min(l, 1.4); knots = (0, min(.3, (.35 * r + .06) / l), .55, 1)  # the second knot: just outside the bark, where the swollen foot ends
        bent = lambda q: c[np.abs(far - far.min() - q * np.ptp(far)).argsort()[:6]].mean(0)
        line = [foot + (tip - foot) * q + (((bent(q) - foot - (tip - foot) * q) * (.5 if longer == 1 and np.ptp(far) > .5 * np.ptp(c[:, 2]) else 0) + side * U(-.02, .02) * l) if .4 < q < 1 else 0) for q in knots]
        on = lambda q: V(*[np.interp(q, knots, [p[x] for p in line]) for x in range(3)])
        rod(lods[0], line, [thin * 2.4, thin * 1.1, thin * .75, .0015], 3); bare_twigs(on, side, l, nth)
    for nth, (h, a, l) in enumerate(gone):
        way = V(math.cos(a), math.sin(a), 0); l *= .8; foot = at(h) + way * thick(h) * .65
        on = lambda q: foot + way * l * q - UP * l * .30 * q * q
        rod(lods[0], [on(0), on(.5), on(1)], [.014, .007, .0015], 3); bare_twigs(on, V(-way[1], way[0], 0), l, nth)
    top = at(high - .75)
    for level, m in enumerate(lods):
        for k in range(1 if young else 2 if level < 2 else 1):
            sd = V(math.cos(k * 1.57 + .4), math.sin(k * 1.57 + .4), 0); m.card(s, 'top', lambda q: top + UP * 1.15 * q, sd, .50, 1, .0, lambda p: V(p[0] - top[0], p[1] - top[1], .3), .8)
    if young:  # upright: with its tip off the middle the three crossed cards of the far level, 20 m off for a small one, showed three leaders
        for m in lods:
            for i, v in enumerate(m.v): c = at(min(max(v[2], 0), high)); m.v[i] = V(v[0] - c[0], v[1] - c[1], v[2])
    return lods, ('spruce_bark', 'spruce_leaf')

def hang(m, s, tile, a, b, mid, deep, fold, crown, start, parts):
    """A curtain of twigs from a to b, its top edge going through mid, over 3/10 to all of the picture's length. Only what hangs is taken of the picture: the branch along its top would be a drawn line."""
    wide = np.linalg.norm(b - a); share = min(1, max(.3, wide / 1.9)); t0 = start * (1 - share); k = len(m.v); out_ = crown((a + b) / 2); ps = (a, mid, b) if parts == 2 else (a, b)
    down = -UP + .22 * unit(V(out_[0], out_[1], 0)); lo = s.edge(tile, t0, t0 + share)[0]; top = .5 + (.5 - .10); body = top - lo
    for i, p in enumerate(ps):
        p = p - UP * (.01 if p is mid else fold * wide * .25 + .01); x = i / (len(ps) - 1)
        for e in (0, 1): q = p + down * deep * e * ((.3, 1.15, .25) if parts == 2 else (1, .8, .8))[int(x * 2)]; m.v.append(q); m.uv.append(s.uv(tile, t0 + share * x, top - body * e)); m.n.append(unit(unit(crown(q)) + UP * (.40 - .35 * e)))
    for i in range(len(ps) - 1):
        q = [k + i * 2, k + i * 2 + 1, k + i * 2 + 3, k + i * 2 + 2]; g = np.cross(m.v[q[1]] - m.v[q[0]], m.v[q[3]] - m.v[q[0]]); m.f.append(tuple(q) if np.dot(g, out_) > 0 else tuple(q[::-1])); m.m.append(1)

# ---------------------------------------------------------------- trees with leaves
HIDDEN = .08  # share of the seen leaves that may be lost with hidden cards
SOURCE = os.path.expanduser('~/Library/Caches/WildCampingWork/forest-art/src/jacaranda_tree/jacaranda_tree.blend')  # Poly Haven, CC0

def gather(points, count, rng):
    """k-means: `count` tufts of the leaves."""
    at = points[rng.choice(len(points), count, replace=False)]
    for _ in range(8):
        own = np.concatenate([((c[:, None] - at[None]) ** 2).sum(-1).argmin(1) for c in np.array_split(points, 40)]); total = np.zeros_like(at); np.add.at(total, own, points); n = np.bincount(own, minlength=count)[:, None]; at = np.where(n > 0, total / np.maximum(n, 1), at)
    return [points[own == k] for k in range(count) if (own == k).sum() > 2]

def shown(m, sheet, first, each):
    """How often each card of `each` faces, from face `first` on, is the first leaf that an eye round the tree meets."""
    from mathutils.bvhtree import BVHTree
    tris, own = [], []
    for k, f in enumerate(m.f[first:]): tris += [(f[0], f[1], f[2]), (f[0], f[2], f[3])]; own += [k // each] * 2
    v, uv = np.array(m.v), np.array(m.uv); tree = BVHTree.FromPolygons([Vector(p) for p in v], tris); count = np.zeros(own[-1] + 1, int); n = len(sheet.solid); high = v[:, 2].max(); r = np.hypot(v[:, 0], v[:, 1]).max()
    for d in range(16):
        a = d * math.tau / 16; eye, side = V(math.cos(a), math.sin(a), 0) * (r + 6) + UP * 1.65, V(-math.sin(a), math.cos(a), 0)
        for x in np.linspace(-r, r, 70):
            for z in np.linspace(.1, high, 70):
                p = Vector(eye); go = Vector(unit(side * x + UP * z - eye)); left = 60
                while left:
                    hit, _, f, _ = tree.ray_cast(p, go); left -= 1
                    if hit is None: break
                    A, B, C = v[list(tris[f])]; e, g, h = B - A, C - A, np.array(hit) - A; q = np.array([[e @ e, e @ g], [e @ g, g @ g]]); s, t = np.linalg.solve(q, (h @ e, h @ g)); U_ = uv[list(tris[f])]; u = U_[0] * (1 - s - t) + U_[1] * s + U_[2] * t
                    if sheet.solid[min(n - 1, max(0, int(u[1] * n))), min(n - 1, max(0, int(u[0] * n)))]: count[own[f]] += 1; break
                    p = hit + go * 1e-4
    return count

def bones():
    """The modelled tree: its stems as a mesh; its branches, drawn there as rings of points, as lines with a thickness, each with the place in the tree it starts from; and where its leaves sit."""
    with bpy.data.libraries.load(SOURCE) as (a, b): b.objects = ['jacaranda_tree_trunk_LOD1', 'jacaranda_tree_geometry_nodes', 'jacaranda_tree_LOD1']
    trunk, twigs, whole = (o.data for o in b.objects)
    def got(what, name, wide, kind): a = np.empty(len(what) * wide, kind); what.foreach_get(name, a); return a.reshape(-1, wide) if wide > 1 else a
    stems = got(trunk.vertices, 'co', 3, np.float32).astype(float), [tuple(p.vertices) for p in trunk.polygons]
    leaf = got(whole.polygons, 'material_index', 1, np.int32) == [m.name.endswith('_leaves') for m in whole.materials].index(True); leaves = got(whole.polygons, 'center', 3, np.float32)[leaf].astype(float); leaves = leaves[np.random.default_rng(1).choice(len(leaves), 16000, replace=False)]
    co, q, uv = got(twigs.vertices, 'co', 3, np.float32).astype(float), got(twigs.loops, 'vertex_index', 1, np.int32).reshape(-1, 4), got(twigs.uv_layers.active.data, 'uv', 2, np.float32).reshape(-1, 4, 2)
    pairs, flat = np.stack([q, np.roll(q, -1, 1)], -1).reshape(-1, 2), (np.abs(uv[..., 1] - np.roll(uv[..., 1], -1, 1)) < 1e-4).ravel(); low = np.arange(len(co))
    while True:
        new = low.copy(); m = low[pairs[flat]].min(1); np.minimum.at(new, pairs[flat, 0], m); np.minimum.at(new, pairs[flat, 1], m); new = new[new]
        if (new == low).all(): break
        low = new
    _, own, n = np.unique(low, return_inverse=True, return_counts=True); mid = np.zeros((len(n), 3)); np.add.at(mid, own, co); mid /= n[:, None]; thick = np.zeros(len(n)); np.add.at(thick, own, np.linalg.norm(co - mid[own], axis=1)); thick /= n
    near = [set() for _ in n]; [(near[x].add(y), near[y].add(x)) for x, y in own[pairs[~flat]] if x != y]
    # outwards from the stems, always along the thickest first: what goes on from a ring is the thickest of what follows it, the others branch off there
    import heapq
    from mathutils.kdtree import KDTree
    tree = KDTree(len(stems[0])); [tree.insert(p, i) for i, p in enumerate(stems[0])]; tree.balance(); before = {}
    heap = [(-thick[i], i, None) for i in range(len(n)) if len(near[i]) == 1 and thick[i] > .03 and tree.find(mid[i])[2] < .3]; heapq.heapify(heap); after = {}
    while heap:
        _, i, by = heapq.heappop(heap)
        if i in before: continue
        before[i] = by; after.setdefault(by, []).append(i); [heapq.heappush(heap, (-thick[k], k, i)) for k in near[i] if k not in before]
    lines, todo = [], [(None, i) for i in after[None]]
    while todo:
        by, i = todo.pop(); line = [i] if by is None else [by, i]
        while line[-1] in after: first, *rest = after[line[-1]]; todo += [(line[-1], k) for k in rest]; line.append(first)
        r = np.minimum.accumulate(thick[line[1:]] if by is not None else thick[line]); lines.append((mid[line], np.r_[r[:1], r] if by is not None else r))
    print('ALDER rings', len(n), 'reached', len(before), 'lines', len(lines)); [bpy.data.objects.remove(o) for o in b.objects]; bpy.ops.outliner.orphans_purge(do_recursive=True)
    return stems, lines, leaves

BONES = []
def alder(seed, name, size, turn, spray):
    """The stems and branches of a modelled broadleaf tree with four stems from one stool, drawn out to the slender build of a grey alder by a brook (`size`; below 0: its mirror picture); where its leaves sat, in flat storeys, sprays of real alder leaves."""
    if not BONES: BONES.append(bones())
    (c, faces), lines, leaves = BONES[0]
    rng = np.random.default_rng(seed); s = Sheet('leafy'); U = lambda a, b: float(rng.uniform(a, b)); lods = [Mesh() for _ in range(LEVELS)]; size, wide_ = V(*size), abs(size[0] * size[1]) ** .5; long, wide = s.size('alder0')
    spin = np.array([[math.cos(turn), math.sin(turn), 0], [-math.sin(turn), math.cos(turn), 0], [0, 0, 1]])
    own = np.random.default_rng(seed + 90); roots = [(k * math.tau / 5 + own.uniform(-.4, .4), own.uniform(.55, 1.15)) for k in range(5)]
    def set_(p):
        """A point of the scan in the tree. The scan's own roots end in a slab and stay under the ground; above it the stool runs out into five ridges, or the tree stood like a post."""
        q = p * size - UP * .1; high = q[..., 2:] - .05; foot = V(.04, .35, 0) * size; a = np.arctan2(q[..., 1:2] - foot[1], q[..., 0:1] - foot[0])
        ridge = sum(much * np.exp(-((a - at + math.pi) % math.tau - math.pi) ** 2 / .16) for at, much in roots)
        return (foot + (q - foot) * np.where(UP > 0, 1, 1 + np.interp(high, (-.2, 0, .07, .18, .4), (1.3, 1, .55, .2, 0)) * (.15 + .95 * ridge))) @ spin
    storeys = gather(leaves, 90, rng); leaves = np.concatenate([set_(q.mean(0)) + ((q - q.mean(0)) * V(1.65, 1.65, 1) * wide_) for q in storeys])  # drawn out with the tree the storeys would be as high as they are wide
    top = leaves[:, 2].max(); mid = V(leaves[:, 0].mean(), leaves[:, 1].mean(), leaves[:, 2].mean())
    me = bpy.data.meshes.new('wood'); me.from_pydata([tuple(p) for p in set_(c)], [], faces if size[0] * size[1] > 0 else [f[::-1] for f in faces])
    for level, (least, step, sides, most) in enumerate(((.012, 5, 5, 1900), (.03, 6, 3, 760), (.08, 8, 3, 330), (.1, 9, 3, 200))):
        m = lods[level]; o = bpy.data.objects.new('wood', me); scene.collection.objects.link(o); d = o.modifiers.new('d', 'DECIMATE'); d.ratio = most / (2 * len(faces)); d.use_collapse_triangulate = True
        done = o.evaluated_get(bpy.context.evaluated_depsgraph_get()).to_mesh()
        ax = (V(.04, .35, 0) * size) @ spin; near = [np.hypot(*(V(*v.co) - ax)[:2]) for v in done.vertices if .3 < v.co[2] < .5]; girth = float(np.median(near)) if near else .2
        # The bark goes three times round a stem, evenly along its surface. By the way it faces alone, all of a flat side had one place in the picture, which was drawn out there to bands.
        ways = np.array([math.atan2(v.normal[1], v.normal[0]) / math.tau for v in done.vertices]); i_, j_ = np.array([e.vertices[:] for e in done.edges]).T; co_ = np.array([v.co[:] for v in done.vertices])
        w_ = 1 / np.maximum(np.linalg.norm(co_[i_] - co_[j_], axis=1), .005) ** 2; over = np.round(ways[j_] - ways[i_]) * w_; a_ = np.diag(np.full(len(ways), 1e-3 * w_.mean())); b__ = a_.diagonal() * ways
        for x, y, q in ((i_, i_, w_), (j_, j_, w_), (i_, j_, -w_), (j_, i_, -w_)): np.add.at(a_, (x, y), q)
        np.add.at(b__, i_, -over); np.add.at(b__, j_, over); even = np.linalg.solve(a_, b__)
        for p in done.polygons:
            b_ = len(m.v); w = [done.vertices[i] for i in p.vertices]; u = [ways[i] for i in p.vertices]; bark = [even[i] for i in p.vertices]
            for v, a, e in zip(w, u, bark): m.v.append(V(*v.co)); m.n.append(V(*v.normal)); m.uv.append(((e - round(a - u[0])) * 3, v.co[2] / .3))
            c_, n_ = V(*p.center) - ax, p.normal
            if c_[2] < .4 and (n_[2] > .35 or c_[2] < .1):  # on a root's back the bark faces the sky, whatever its way: there it was drawn out like a fan. Laid on from above and from both sides, the grain runs out along the root
                way = min((at + turn for at, much in roots), key=lambda q: abs((math.atan2(c_[1], c_[0]) - q + math.pi) % math.tau - math.pi)); out, side = V(math.cos(way), math.sin(way), 0), V(-math.sin(way), math.cos(way), 0); lean = float(np.dot(V(*n_), side))
                for j, v in enumerate(w): q = V(*v.co) - ax; m.uv[b_ + j] = ((q @ side if n_[2] > abs(lean) else -math.copysign(1, lean) * q[2]) / .37, (q[2] - q @ out + girth) / .3)
            m.f.append(tuple(range(b_, len(m.v)))); m.m.append(0)
        bpy.data.objects.remove(o)
        for at, r in lines:
            k = int((r > least).sum())
            if k < 3 or np.linalg.norm(at[k - 1] - at[0]) < .5: continue
            take = np.unique(np.r_[0:k:step, k - 1]); m.tube(list(set_(at[take])), list(r[take] * wide_ * 1.15 + .002), sides if r[0] > .06 else 3, .3)
    crown = lambda q: (q - mid) * V(1, 1, .7)
    print('ALDER', name, 'wood', [m.faces for m in lods])
    for level, (count, grow, rows) in enumerate(((1680, .6, 1), (380, 1.2, 1), (165, 1.7, 1), (95, 2.1, 1))):
        cards = []; close = level < 2  # where every layer of leaves is paid for by the pixel
        for i, c in enumerate(gather(leaves, count, rng)):
            at = c.mean(0); axis = np.linalg.eigh(np.cov((c - at).T))[1][:, -1]; away = unit(crown(at)); axis = axis if np.dot(axis, away + UP * .5) > 0 else -axis; aim = unit((axis + away * .5) * V(1, 1, .5) + UP * .1)
            big = spray * grow * U(.8, 1.2) * (1 - .25 * max(0, at[2] / top - .6)); side = unit(np.cross(aim, UP + V(U(-.3, .3), U(-.3, .3), 0))); up = np.cross(side, aim); roll = U(-.6, .6); side = side * math.cos(roll) + up * math.sin(roll); hangs = U(.05, .2); foot = at - aim * big * .5
            twist = U(.6, 1.6) * rng.choice((-1, 1)); up = np.cross(side, aim); turned = lambda t, side=side, up=up, twist=twist: side * math.cos((t - .5) * twist) + up * math.sin((t - .5) * twist)  # a plane card seen from its edge was a bundle of straws
            cards.append((s, f'tip{i % 12}' if level == 0 else f'alder{i % 3}', lambda q, foot=foot, aim=aim, big=big, hangs=hangs: foot + aim * big * q - UP * hangs * big * q * q, turned if close else side, big * wide / long, 2 if close else rows, U(.05, .35), crown, .8))
        if close:  # what hides within the crown goes: the cards that together make up the last of what is seen
            trial = Mesh(); [trial.card(*c, flat=True) for c in cards]; often = shown(trial, s, 0, 2); order_ = np.argsort(often); gone = set(order_[np.cumsum(often[order_]) < HIDDEN * often.sum()].tolist()); print('ALDER', name, 'level', level, 'cards', len(cards), 'hidden', len(gone)); cards = [c for k, c in enumerate(cards) if k not in gone]
        for c in cards: lods[level].card(*c, flat=close)
    return lods, ('alder_bark', 'leafy_leaf')

TREES = {
    'fir_a': lambda: spruce(3, 19, 1.05, 1, 3.3, 'fir_tree_01_a', 'fir_tree_01_trunk_c', shaded=.5),   # at the wood's edge or alone: boughs to the ground, on one side
    'fir_b': lambda: spruce(8, 21.5, 1.15, 7.5, 2.7, 'fir_tree_01_b', 'fir_tree_01_trunk_a', thin_=.25, roof=1.7),              # within the wood: the lower third dead
    'fir_c': lambda: spruce(5, 9.5, 1.3, .25, 1.9, 'fir_sapling_medium_a', young=1),            # young
    'alder_a': lambda: alder(2, 'a', (.235, .285, .54), 0, 1.1),
    'alder_b': lambda: alder(4, 'b', (-.205, .24, .455), 2, 1.1),
    'alder_c': lambda: alder(6, 'c', (.205, .22, .36), 4, 1.0),
}
wanted = list(TREES) if args[1] == 'all' else args[1].split(',')
made = {}
for name in wanted:
    lods, skins = TREES[name](); [gather_in(m, f'{name} {i}') for i, m in enumerate(lods[:3])]; obs = [m.make(f'{name}_LOD{i}' if i < 3 else f'{name}_shadow', skins) for i, m in enumerate(lods)]
    h = max(max(v[2] for v in lods[0].v) * 1.02, 4.08 * max(max(abs(v[0]), abs(v[1])) for v in lods[0].v)); w = h / 2  # the picture is twice as high as wide
    vs, fs, uv = [], [], []
    for a in (0, math.pi / 3, -math.pi / 3):  # the right half of each towards +x, where fir_a has its low boughs
        dx, dy = math.cos(a) * w / 2, math.sin(a) * w / 2; b = len(vs); vs += [(-dx, -dy, 0), (dx, dy, 0), (dx, dy, h), (-dx, -dy, h)]; fs.append((b, b + 1, b + 2, b + 3)); uv += [(0, 0), (1, 0), (1, 1), (0, 1)]
    me = bpy.data.meshes.new(f'{name}_LOD3'); me.from_pydata(vs, [], fs); me.uv_layers.new(name='UVMap').data.foreach_set('uv', np.array(uv, np.float32).ravel()); me.materials.append(bpy.data.materials.new(f'{name}_card')); me.update()
    me.normals_split_custom_set_from_vertices([Vector((x * .5, y * .5, 1.5)).normalized() for x, y, z in vs]); card = bpy.data.objects.new(f'{name}_LOD3', me); scene.collection.objects.link(card); obs.append(card)
    print('WOOD', name, 'triangles', [m.faces for m in lods], 'leaves of them', [sum(2 for k in m.m if k) for m in lods], 'size', round(w, 2), round(h, 2))
    bpy.ops.object.select_all(action='DESELECT'); [o.select_set(True) for o in obs]
    bpy.ops.export_scene.fbx(filepath=f'{out}/{name}.fbx', use_selection=True, object_types={'MESH'}, bake_space_transform=True, apply_scale_options='FBX_SCALE_UNITS', mesh_smooth_type='OFF', add_leaf_bones=False); made[name] = obs

if len(args) > 2:
    def skin(m):
        m.use_nodes = True; t = m.node_tree; t.nodes.clear(); N, L = t.nodes.new, t.links.new; end = N('ShaderNodeOutputMaterial'); leaf = m.name.endswith('_leaf'); f = f'{out}/{m.name[:-5]}_d.png' if leaf else f'{out}/{m.name}_d.jpg'
        pic = N('ShaderNodeTexImage'); pic.image = bpy.data.images.load(f, check_existing=True); d = N('ShaderNodeBsdfDiffuse'); L(pic.outputs[0], d.inputs[0]); shader = d.outputs[0]
        if leaf:
            tr, a, clear, mix = N('ShaderNodeBsdfTranslucent'), N('ShaderNodeMixShader'), N('ShaderNodeBsdfTransparent'), N('ShaderNodeMixShader'); L(pic.outputs[0], tr.inputs[0]); a.inputs[0].default_value = .35; L(d.outputs[0], a.inputs[1]); L(tr.outputs[0], a.inputs[2]); L(pic.outputs[1], mix.inputs[0]); L(clear.outputs[0], mix.inputs[1]); L(a.outputs[0], mix.inputs[2]); shader = mix.outputs[0]
        L(shader, end.inputs[0])
    for m in bpy.data.materials:
        if m.name.endswith(('_leaf', '_bark')): skin(m)
    x = 0; cols = []
    for name, obs in made.items():
        for level in range(3):
            w = max(obs[level].dimensions[:2]); x += w / 2 + .3; obs[level].location = (x, 0, 0); x += w / 2 + .3
        obs[3].hide_render = obs[4].hide_render = True
    high = max(o[0].dimensions[2] for o in made.values())
    bpy.ops.mesh.primitive_plane_add(size=400); g = bpy.data.materials.new('g'); g.use_nodes = True; next(n for n in g.node_tree.nodes if n.type == 'BSDF_PRINCIPLED').inputs['Base Color'].default_value = (.12, .12, .06, 1); bpy.context.object.data.materials.append(g)
    bpy.ops.mesh.primitive_cylinder_add(radius=.2, depth=1.75, location=(.2, -2.5, .87))
    sun = bpy.data.objects.new('sun', bpy.data.lights.new('sun', 'SUN')); sun.data.energy = 4; sun.data.color = (1, .93, .82); sun.rotation_euler = (.9, 0, -.7); scene.collection.objects.link(sun)
    scene.world = bpy.data.worlds.new('w'); scene.world.use_nodes = True; bg = next(n for n in scene.world.node_tree.nodes if n.type == 'BACKGROUND'); bg.inputs[0].default_value = (.45, .6, .85, 1); bg.inputs[1].default_value = .9
    cam = bpy.data.objects.new('cam', bpy.data.cameras.new('cam')); scene.collection.objects.link(cam); scene.camera = cam; scene.render.engine = 'CYCLES'; c = scene.cycles; c.samples = 48; c.transparent_max_bounces = 32; c.max_bounces = 4
    try: p = bpy.context.preferences.addons['cycles'].preferences; p.compute_device_type = 'METAL'; p.get_devices(); [setattr(d, 'use', True) for d in p.devices]; c.device = 'GPU'
    except Exception: pass
    scene.view_settings.view_transform = 'AgX'; scene.render.image_settings.file_format = 'JPEG'
    def shot(f, at, to, lens, rx, ry): cam.location = at; cam.rotation_euler = (Vector(to) - Vector(at)).to_track_quat('-Z', 'Y').to_euler(); cam.data.angle = lens; scene.render.resolution_x, scene.render.resolution_y = rx, ry; scene.render.filepath = f; bpy.ops.render.render(write_still=True)
    base = os.path.abspath(args[2]); far = max(x, high * 1.6) * 1.0
    shot(base + '.jpg', (x / 2, -far, 1.7), (x / 2, 0, high * .47), 2 * math.atan(.55), 1600, 1000)
    o = next(iter(made.values()))[0]; r = max(o.dimensions[:2]) / 2; shot(base + '_near.jpg', (o.location.x + .8, -r - 3.2, 1.65), (o.location.x, 0, 2.6), 1.13, 1600, 1000)
print('WOOD DONE')
