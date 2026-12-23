"""Blender: grows the trees: a trunk with roots, boughs from the pictures of Tools/make_sprays.py on bent cards cut close to what is painted on them, three levels, a light caster of shadow, and the crossed cards of the far level.
blender --factory-startup -b -P Tools/make_wood.py -- Assets/Art/Trees <tree,tree|all> [picture to look at]
Run Tools/make_fir_cards.py afterwards: it paints the far level's pictures.
Normals lie between the card's own and outwards from the crown, so that light goes round a tree as it does in life. A face always points out of the crown; the game turns the normal when it is seen from within."""
import ast, bpy, math, os, sys
import numpy as np
from mathutils import Vector

args = sys.argv[sys.argv.index('--') + 1:]
out = os.path.abspath(args[0]); here = os.path.dirname(os.path.abspath(__file__))
SHEETS = next(ast.literal_eval(n.value) if False else eval(compile(ast.Expression(n.value), 'sheets', 'eval')) for n in ast.parse(open(here + '/make_sprays.py').read()).body if isinstance(n, ast.Assign) and n.targets[0].id == 'SHEETS')
scene = bpy.context.scene
for o in list(bpy.data.objects): bpy.data.objects.remove(o)
unit = lambda v: v / (np.linalg.norm(v) + 1e-9)
V = lambda *a: np.array(a, float)
UP = V(0, 0, 1)

class Sheet:
    """Where the leaves of each tile lie: `edge(tile, t0, t1)` is how far they reach to either side of the axis between two places along it."""
    def __init__(self, name):
        self.metres, self.tiles = SHEETS[name]; self.across = name == 'leafy'  # its boughs stand upright in the picture
        i = bpy.data.images.load(f'{out}/{name}_d.png'); a = np.empty(len(i.pixels), np.float32); i.pixels.foreach_get(a); a = a.reshape(i.size[1], i.size[0], 4)[..., 3] > .3; n = len(a); self.reach = {}
        for t, (l, b, w, h) in self.tiles.items():
            p = a[int(b * n):int((b + h) * n), int(l * n):int((l + w) * n)]; p = p if self.across else p.T  # rows run along the axis
            k = p.shape[1]; some = p.any(1); lo = np.where(some, p.argmax(1), k / 2) / k; hi = np.where(some, k - p[:, ::-1].argmax(1), k / 2) / k; self.reach[t] = (lo, hi)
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
    def card(self, sheet, tile, path, side, wide, rows, fold, crown, soft=.6, t0=0., t1=1.):
        """`path(t)`: the axis in space for t of the picture; `side`: across it. Two columns, the sides hanging by `fold` of their width. `crown(p)`: outwards there."""
        b = len(self.v); ts = [t0 + (t1 - t0) * i / rows for i in range(rows + 1)]; step = (t1 - t0) / rows; low = math.inf
        for i, t in enumerate(ts):
            lo, hi = sheet.edge(tile, max(t0, t - step * .55), min(t1, t + step * .55)); p = path(t); d = unit(path(min(1, t + .03)) - path(max(0, t - .03))); s = unit(side - d * np.dot(side, d)); up = np.cross(d, s)
            if up[2] < 0: up = -up
            for a in (lo, .5, hi):
                x = (a - .5) * wide; q = p + s * x - up * abs(x) * fold; self.v.append(q); self.uv.append(sheet.uv(tile, t, a))
                own = unit(up + s * np.sign(x) * fold); self.n.append((own, unit(crown(q))))
        for i in range(rows):
            for k in range(2):
                q = [b + i * 3 + k, b + i * 3 + k + 1, b + i * 3 + k + 4, b + i * 3 + k + 3]; g = np.cross(self.v[q[1]] - self.v[q[0]], self.v[q[3]] - self.v[q[0]]); to = sum(self.n[j][1] for j in q) + UP * .8
                self.f.append(tuple(q) if np.dot(g, to) > 0 else tuple(q[::-1])); self.m.append(1)
        for j in range(b, len(self.v)):
            own, away = self.n[j]; own = own if np.dot(own, away + UP * .8) > 0 else -own; self.n[j] = unit(own * (1 - soft) + away * soft + UP * .15)
    def make(self, name, skins):
        m = bpy.data.meshes.new(name); m.from_pydata([tuple(p) for p in self.v], [], self.f); idx = np.empty(len(m.loops), np.int32); m.loops.foreach_get('vertex_index', idx)
        m.uv_layers.new(name='UVMap').data.foreach_set('uv', np.array(self.uv, np.float32)[idx].ravel())
        for s in skins: m.materials.append(bpy.data.materials.get(s) or bpy.data.materials.new(s))
        m.polygons.foreach_set('material_index', self.m); m.polygons.foreach_set('use_smooth', [True] * len(self.f)); m.update(); m.normals_split_custom_set_from_vertices([tuple(x) for x in self.n])
        o = bpy.data.objects.new(name, m); scene.collection.objects.link(o); return o
    @property
    def faces(self): return sum(len(f) - 2 for f in self.f)

LEVELS = 4  # three to look at, and the one that casts the shadow

def trunk(rng, high, r0, lean, sway, rings, sides, tile, roots=.9, taper=.85):
    """The stem from a hand's breadth under the ground, with ridges running out into roots."""
    ph = rng.uniform(0, 6.28, 6); way = rng.uniform(0, 6.28)
    def at(h):
        t = h / high; o = lean * high * t ** 1.4; return V(math.cos(way) * o + sway * math.sin(t * 5 + ph[0]) * t, math.sin(way) * o + sway * math.sin(t * 4 + ph[1]) * t, h)
    thick = lambda h: r0 * max(0, 1 - max(0, h) / high) ** taper + .012
    def grow(mesh, rings, sides):
        hs = [-.35, .0, .10, .24, .5, 1.0][0 if rings > 8 else 1:] if rings > 5 else [-.35, .3]; hs = hs + [1.0 + (high - 1.0) * (i / (rings - 1)) ** 1.15 for i in range(1 if hs[-1] == 1.0 else 0, rings)]
        lobes = 5
        def flare(i, a):
            h = max(0, hs[i]); return 1 + roots * math.exp(-h / .22) * (.45 + .75 * max(0, math.cos(lobes * a + ph[2] + .5 * math.sin(a + ph[3])))) + .10 * math.exp(-h / 2) * math.cos(3 * a + ph[4])
        mesh.tube([at(h) if h > 0 else at(0) + V(0, 0, h) for h in hs], [thick(h) for h in hs], sides, tile, flare)
    return at, thick, grow

# ---------------------------------------------------------------- spruce
def spruce(seed, high, r0, bare, broad, lean, young=0., thin_=0.):
    """`bare`: metres of trunk under the living crown, with dead stubs; `broad`: how far the lowest boughs reach."""
    rng = np.random.default_rng(seed); s = Sheet('spruce'); U = lambda a, b: float(rng.uniform(a, b))
    at, thick, grow = trunk(rng, high, r0, lean, .10, 14, 12, 1.5); lods = [Mesh() for _ in range(LEVELS)]
    for m, (r, k) in zip(lods, ((14, 14), (9, 8), (4, 5), (4, 4))): grow(m, r, k)
    h = bare; turn = U(0, 6); count = 0; boughs = []
    while h < high - .55:
        t = (h - bare) / (high - bare); each = 5 if t > .15 else 4
        for k in range(each):
            a = turn + (k + U(-.22, .22)) / each * math.tau
            l = broad * ((1 - t) ** .74 * (.62 + .38 * min(1, (t + .06) / .16)) + .05) * U(.72, 1.14)
            if rng.random() < .06 + thin_ * (1 - t): l *= .45  # broken by snow, or shaded out
            boughs.append((h + U(-.14, .14), a, l, t))
        turn += 2.4; h += (.42 - .16 * t) * (1 - .25 * young) * U(.85, 1.15)
    for i, (h, a, l, t) in enumerate(boughs):
        out_ = V(math.cos(a), math.sin(a), 0); side = V(-math.sin(a), math.cos(a), 0); foot = at(max(.12, h)); r = thick(h)
        # Old boughs hang and lift their tips; young ones near the top reach up.
        rise, sag, lift = -.10 - .30 * (1 - t) ** 1.5 + .75 * t ** 1.5, .42 * (1 - t) + .05, .34 * (1 - t) + .05; turnaway = U(-.18, .18)
        lowest = foot[2]
        def path(q, l=l, foot=foot, out_=out_, side=side, rise=rise, sag=sag, lift=lift, r=r, w=turnaway): return foot + out_ * (r * .3 + l * q * (1 - .06 * abs(rise))) + side * l * w * q * q + UP * max(l * (rise * q - sag * q * q + lift * q ** 3), .06 - lowest + .10 * q)
        crown = lambda p, h=h: V(p[0] - at(h)[0], p[1] - at(h)[1], .35 * broad)
        tile = 'bough2' if t < .12 and rng.random() < .5 else ('bough0', 'bough1')[i % 2] if l > .9 else ('spray0', 'spray1')[i % 2]
        def ratio(tile): long, wide = s.size(tile); return wide / long
        fold = U(.30, .55) * (1 - .4 * t); dice = [rng.random() for _ in range(4)]
        for level, (keep, grow_, rows) in enumerate(((1, 1, 4 if l > 1.2 else 3), (.76, 1.12, 2), (.50, 1.38, 1), (.42, 1.45, 1))):
            m = lods[level]
            if (i * .618034 + seed * .1) % 1 >= keep: continue
            m.card(s, tile, path, side, l * ratio(tile) * grow_ * 1.12, rows, fold, crown)
            if level < 3 and l > .7 and t < .93:  # twigs that hang from it: along it, seen from the side, and across it, seen from without
                c = ('curtain0', 'curtain1')[i % 2]; deep = min(.66, .18 + .24 * l) * (1, 1.12, 1.35)[level]; f = 1 if dice[3] < .5 else -1
                hang(m, s, c, path(.14), path(.90), path(.55), deep, 0, lambda p, side=side, f=f: side * f + out_ * .2, dice[3], 1 if level == 2 else 2)
                if level < 2 or i % 3 == 0:
                    q = U(.45, .62); p = path(q); w = l * ratio(tile) * (.72 if level < 2 else 1.1); hang(m, s, c, p - side * w / 2, p + side * w / 2, p, deep * .9, fold, crown, dice[1], 2)
        if l > 1.3 and h < 5: lods[0].tube([path(q) - UP * .012 for q in (0, .12, .3, .5)], [.014 + .011 * l, .012 + .008 * l, .008 + .005 * l, .004], 4, .85)
    # Dead wood under the crown: stubs, and bare boughs where some light still falls.
    h = .7
    while h < bare + 1.2:
        a = U(0, 6.28); out_ = V(math.cos(a), math.sin(a), 0); side = V(-math.sin(a), math.cos(a), 0); foot = at(h); l = U(.10, .45) if rng.random() < .45 else U(.7, 1.5) * min(1, .5 + h / bare if bare else 1)
        path = lambda q: foot + out_ * (thick(h) * .6 + l * q) + UP * l * (-.12 * q - .22 * q * q)
        lods[0].tube([path(0), path(.5), path(1)] if l < .6 else [path(0), path(.25), path(.5)], [.006 + .011 * min(l, 1), .005 + .007 * min(l, 1), .004], 4, .85)
        if l < .6: lods[1].tube([path(0), path(1)], [.014, .006], 3, .85)
        if l > .6:
            for level in (0, 1): lods[level].card(s, ('dead0', 'dead1')[int(rng.integers(2))], path, side, l * .6, 2 - level, .2, lambda p: V(p[0], p[1], .4))
        h += U(.06, .26)
    top = at(high - .75)
    for level, m in enumerate(lods):
        for k in range(2 if level < 2 else 1):
            sd = V(math.cos(k * 1.57 + .4), math.sin(k * 1.57 + .4), 0); m.card(s, 'top', lambda q: top + UP * 1.15 * q, sd, .62, 1, .0, lambda p: V(p[0] - top[0], p[1] - top[1], .3), .8)
    return lods, ('spruce_bark', 'spruce_leaf')

def hang(m, s, tile, a, b, mid, deep, fold, crown, start, parts):
    """A curtain of twigs from a to b, its top edge going through mid, over 3/10 to all of the picture's length. Only what hangs is taken of the picture: the branch along its top would be a drawn line."""
    wide = np.linalg.norm(b - a); share = min(1, max(.3, wide / 1.9)); t0 = start * (1 - share); k = len(m.v); out_ = crown((a + b) / 2); ps = (a, mid, b) if parts == 2 else (a, b)
    down = -UP + .22 * unit(V(out_[0], out_[1], 0)); lo = s.edge(tile, t0, t0 + share)[0]; top = .5 + (.5 - .10); body = top - lo
    for i, p in enumerate(ps):
        p = p - UP * (.01 if p is mid else fold * wide * .25 + .01); x = i / (len(ps) - 1)
        for e in (0, 1): q = p + down * deep * e * (1 if e == 0 else (1, .95, .8)[int(x * 2)]); m.v.append(q); m.uv.append(s.uv(tile, t0 + share * x, top - body * e)); m.n.append(unit(unit(crown(q)) + UP * (.40 - .35 * e)))
    for i in range(len(ps) - 1):
        q = [k + i * 2, k + i * 2 + 1, k + i * 2 + 3, k + i * 2 + 2]; g = np.cross(m.v[q[1]] - m.v[q[0]], m.v[q[3]] - m.v[q[0]]); m.f.append(tuple(q) if np.dot(g, out_) > 0 else tuple(q[::-1])); m.m.append(1)

# ---------------------------------------------------------------- trees with leaves
def leafy(seed, kind, high, stems, r0, spread, first, reach, rise, droop, spray, gap, every, tile, top=1.):
    """`stems` from one foot leaning out by `spread`; side branches from `first` of the height, as long as `reach` where the crown is widest; sprays of leaves along them."""
    rng = np.random.default_rng(seed); s = Sheet('leafy'); U = lambda a, b: float(rng.uniform(a, b)); lods = [Mesh() for _ in range(LEVELS)]; mid = V(0, 0, high * (.5 + first * .4)); sprays = []; turn = U(0, 6)
    long, wide = s.size(kind + '0')
    def limb(pts, radii, sides, least=0): [m.tube(pts if k < 2 else pts[::2] if len(pts) > 4 else [pts[0], pts[-1]], radii if k < 2 else radii[::2] if len(pts) > 4 else [radii[0], radii[-1]], max(3, sides - 2 * k), tile) for k, m in enumerate(lods) if k <= least]
    for j in range(stems):
        a0 = turn + (j + U(-.25, .25)) / stems * math.tau; tall = high * (1 if j == 0 else U(.66, .95)); out0 = V(math.cos(a0), math.sin(a0), 0); lean = spread * (U(.6, 1.2) if stems > 1 else 1); ph = U(0, 6)
        stem = lambda q: out0 * (.12 * min(stems - 1, 1) + tall * lean * (q ** .8 if spread > .3 else q ** 1.2)) + V(math.sin(q * 5 + ph), math.cos(q * 4 + ph), 0) * .03 * tall * q + UP * tall * q * (1 - .5 * lean * lean * q)
        thick = lambda q: r0 * (1 if j == 0 else .75) * (1 - q) ** .8 + .006; n = 12
        for k, m in enumerate(lods):
            qs = np.linspace(0, 1, (n, 7, 4, 3)[k]); pts = [stem(q) for q in qs]; pts = [pts[0] - UP * .3] + pts; m.tube(pts, [thick(0)] + [thick(q) for q in qs], (10, 6, 4, 3)[k] if r0 > .05 else (6, 4, 3, 3)[k], tile, lambda i, a: 1.55 if i == 0 else 1.28 if i == 1 else 1)
        q = first; a = U(0, 6)
        while q < .97:
            t = (q - first) / (1 - first); l = reach * (math.sin(math.pi * min(1, (t * .82 + .18) ** .8)) ** .8 * .95 + .12) * U(.7, 1.15) * (1 if stems == 1 else .8); a += 2.4 + U(-.4, .4); o = V(math.cos(a), math.sin(a), 0)
            if stems > 1 and np.dot(o, out0) < -.3 and rng.random() < .6: o = unit(o + out0 * 1.2)
            foot = stem(q); up = rise * U(.8, 1.2) * (.6 + .7 * t); bend = droop * U(.7, 1.3)
            arm = lambda w, foot=foot, o=o, l=l, up=up, bend=bend: foot + o * l * w * (1 - .15 * up) + UP * l * (up * w - bend * w * w)
            limb([arm(w) for w in (0, .3, .65, 1)], [min(thick(q) * .7, .006 + .013 * l) * f for f in (1, .75, .5, .25)], 5, 1 if l > .9 else 0)
            w = .22 if l > 1 else .4; flip = 1
            while w < 1.02:
                d = unit(arm(min(1, w + .05)) - arm(w - .05)); side = unit(np.cross(d, UP)); flip = -flip; aim = unit(d * U(.5, 1) + side * flip * U(.2, .95) * (1 if w < .95 else .2) + UP * U(-.45, .75)); sprays.append((arm(min(1, w)), aim, U(.75, 1.15) * spray * (1 - .2 * w), t)); w += gap / l * U(.8, 1.2)
            q += every / tall * (1 + .4 * (1 - t)) * U(.8, 1.2)
        for k in range(2): sprays.append((stem(.93 + .05 * k), unit(stem(1) - stem(.9) + V(U(-.3, .3), U(-.3, .3), 0) * .3), spray * .9 * top, 1.))
    for i, (p, aim, l, t) in enumerate(sprays):
        roll = U(-1.1, 1.1); side = unit(np.cross(aim, UP + V(U(-.3, .3), U(-.3, .3), 0))); up = np.cross(side, aim); side = side * math.cos(roll) + up * math.sin(roll); hangs = U(.1, .5) * (droop + .3); foldby = U(.05, .35)
        crown = lambda q: (q - mid) * V(1, 1, .7)
        for level, (keep, grow_, rows) in enumerate(((1, 1, 2), (.60, 1.24, 1), (.28, 1.75, 1), (.22, 1.9, 1))):
            if (i * .618034) % 1 >= keep: continue
            big = l * grow_; path = lambda q, big=big: p + aim * big * (q - .06) - UP * hangs * big * q * q
            lods[level].card(s, f'{kind}{i % 2}', path, side, big * wide / long, rows, foldby, crown, .55)
    return lods, (('birch' if kind == 'birch' else 'alder') + '_bark', 'leafy_leaf')

TREES = {
    'fir_a': lambda: spruce(3, 19, .27, .55, 3.3, .012),                       # at the wood's edge or alone: boughs to the ground
    'fir_b': lambda: spruce(8, 21.5, .24, 7.5, 2.5, .02, thin_=.25),           # within the wood: the lower third dead
    'fir_c': lambda: spruce(5, 9.5, .115, .25, 1.9, .02, young=1),             # young
    'alder': lambda: leafy(2, 'alder', 10.5, 3, .13, .17, .16, 2.3, .55, .30, 1.05, .20, .19, .7),
    'birch': lambda: leafy(4, 'birch', 13, 1, .13, .025, .24, 2.5, .85, .75, 1.05, .19, .14, .7),
    'willow': lambda: leafy(6, 'willow', 3.8, 8, .035, .50, .22, .75, .60, .35, .90, .19, .16, .5),
}
wanted = list(TREES) if args[1] == 'all' else args[1].split(',')
made = {}
for name in wanted:
    lods, skins = TREES[name](); obs = [m.make(f'{name}_LOD{i}' if i < 3 else f'{name}_shadow', skins) for i, m in enumerate(lods)]
    h = max(max(v[2] for v in lods[0].v) * 1.02, 4.08 * max(max(abs(v[0]), abs(v[1])) for v in lods[0].v)); w = h / 2  # the picture is twice as high as wide
    vs, fs, uv = [], [], []
    for a in (0, math.pi / 3, 2 * math.pi / 3):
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
