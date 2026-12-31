"""Blender: pictures of whole boughs, laid together from scanned needles and leaves, for the cards of the trees that Tools/make_wood.py grows.
blender --factory-startup -b -P Tools/make_sprays.py -- <spruce|leafy> <folder with the ambientCG scans> Assets/Art/Trees
Each picture is an atlas; SHEETS says what lies where, and make_wood.py reads it from here (with ast). A bough lies with its foot at the left edge (leafy: at the bottom) of its tile."""
import math, os, sys
import numpy as np

# tile name: left, bottom, width, height, all as parts of the sheet; and how many metres the sheet is wide
SHEETS = {
    'spruce': (4.0, {'bough0': (0, .75, .5, .25), 'bough1': (.5, .75, .5, .25), 'bough2': (0, .5, .5, .25), 'curtain0': (.5, .5, .5, .25),
                     'curtain1': (0, .25, .5, .25), 'young0': (.5, .25, .1875, .125), 'young1': (.5, .375, .1875, .125), 'young2': (.6875, .25, .125, .125), 'young3': (.8125, .25, .1875, .125), 'leader': (.6875, .375, .3125, .03125),
                     'spray0': (0, 0, .25, .25), 'spray1': (.25, 0, .25, .25), 'top': (.5, 0, .25, .25), 'bush0': (.75, .125, .25, .125), 'bush1': (.75, 0, .25, .125), 'dead0': (.6875, .408, .3125, .09)}),
    'leafy': (2.4, {**{f'alder{k}': (k / 3, .5, 1 / 3, .5) for k in range(3)}, **{f'tip{k}': (k % 6 / 6, k // 6 / 4, 1 / 6, .25) for k in range(12)}}),  # whole sprays for the farther levels, tips for the nearest
}

import bpy
kind, scans, out = sys.argv[sys.argv.index('--') + 1:][:3]
scans, out = os.path.abspath(scans), os.path.abspath(out)
SIZE = 2048
metres, tiles = SHEETS[kind]
rng = np.random.default_rng(5)
for o in list(bpy.data.objects): bpy.data.objects.remove(o)
scene = bpy.context.scene

# ---- what is laid: (picture, foot, tip, half width) in pixels from the upper left
NEEDLES = [((1143, 465), (1155, 205), 52), ((1668, 530), (1705, 95), 50), ((990, 1385), (1300, 1085), 48), ((972, 1150), (1025, 840), 45), ((1640, 1520), (1925, 1305), 45), ((1585, 1610), (1325, 1350), 48), ((1625, 1360), (1715, 970), 50), ((1650, 530), (1355, 345), 48)]
BERRY = [((204, 383), (381, 101), 71), ((390, 440), (372, 698), 100), ((153, 600), (152, 1000), 138)]  # sprigs of the camp's bilberry
PICS = {'bilberry': tuple(os.path.dirname(os.path.dirname(os.path.abspath(__file__))) + '/Assets/Art/Camp/bilberry_' + end for end in ('d.png', 'n.jpg'))}
def leaf(l, t, r, b): return (((l + r) / 2, b), ((l + r) / 2, t), (r - l) / 2)
ALDER = [leaf(*b) for b in ((123, 28, 556, 668), (123, 728, 556, 1368), (804, 28, 1219, 668), (804, 728, 1219, 1368), (1367, 28, 1999, 668), (1368, 728, 2000, 1368))]  # as make_alder_sources.py lays them: four upper sides, two under sides

class Lay:
    """Collects cards of one source picture, and one mesh of plain wood."""
    def __init__(self): self.v, self.f, self.uv, self.tone = [], [], [], []
    def card(self, at, way, long, wide, src, size, z, tilt=0., pitch=0., bow=0., tone=1.):
        """A strip of two quads from `at` along `way` (radians in the sheet), turned about its own axis by tilt, rising by pitch, and bowed down towards its tip."""
        (fx, fy), (tx, ty), hw = src; b = len(self.v)
        ax = np.array([math.cos(way) * math.cos(pitch), math.sin(way) * math.cos(pitch), math.sin(pitch)])
        side = np.array([-math.sin(way), math.cos(way), 0]) ; up = np.cross(ax, side); side = side * math.cos(tilt) + up * math.sin(tilt)
        px, py = ty - fy, -(tx - fx); n = math.hypot(px, py); px, py = px / n * hw, py / n * hw  # across, in the picture
        for i in range(3):
            t = i / 2; p = np.array([at[0], at[1], z]) + ax * long * t; p[2] -= bow * long * t * t
            for s in (1, -1):
                self.v.append(tuple(p + side * s * wide / 2)); self.uv.append(((fx + (tx - fx) * t + px * s) / size[0], 1 - (fy + (ty - fy) * t + py * s) / size[1]))
        self.f += [(b, b + 1, b + 3, b + 2), (b + 2, b + 3, b + 5, b + 4)]; self.tone += [tone] * 6
    def wood(self, pts, r0, r1, tone=1.):
        b = len(self.v); n = len(pts)
        for i, p in enumerate(pts):
            d = np.array(pts[min(i + 1, n - 1)]) - np.array(pts[max(i - 1, 0)]); d /= np.linalg.norm(d) + 1e-9
            a = np.array([-d[1], d[0], 0]); a /= np.linalg.norm(a) + 1e-9; u = np.cross(d, a); r = r0 + (r1 - r0) * i / (n - 1)
            for k in range(5):
                w = k / 5 * math.tau; self.v.append(tuple(np.array(p) + (a * math.cos(w) + u * math.sin(w)) * r)); self.uv.append((k / 5, i * .3)); self.tone.append(tone)
            if i: self.f += [(b + (i - 1) * 5 + k, b + (i - 1) * 5 + (k + 1) % 5, b + i * 5 + (k + 1) % 5, b + i * 5 + k) for k in range(5)]
    def make(self, name, mat):
        m = bpy.data.meshes.new(name); m.from_pydata(self.v, [], self.f); l = m.uv_layers.new(name='UVMap'); a = m.color_attributes.new('tone', 'FLOAT_COLOR', 'POINT')
        idx = np.empty(len(m.loops), np.int32); m.loops.foreach_get('vertex_index', idx); l.data.foreach_set('uv', np.array(self.uv, np.float32)[idx].ravel())
        a.data.foreach_set('color', np.repeat(np.array(self.tone, np.float32)[:, None], 4, 1).ravel()); m.materials.append(mat)
        o = bpy.data.objects.new(name, m); scene.collection.objects.link(o); return o

lays = {}
def lay(n): return lays.setdefault(n, Lay())
W = lay('wood')
U = lambda a, b: float(rng.uniform(a, b))
def pick(l): return l[int(rng.integers(len(l)))]

# ---------------------------------------------------------------- spruce
def needles(at, way, long, z, tone, wide=.046, pitch=0.):
    """One axis clothed in needles: shoots one behind the other."""
    p, w = np.array(at, float), way; n = max(1, round(long / .085)); pts = [(*p, z - .006)]
    for i in range(n):
        end = i == n - 1; l = long / n * (1.15 if end else 1.55)
        lay('twig').card(p, w, l, wide * U(.9, 1.25), pick(NEEDLES), (2048, 2048), z + U(-.004, .008), U(-.4, .4), pitch, tone=tone * U(.85, 1.12) * (1.2 if end else 1))
        w += U(-.06, .06); p = p + np.array([math.cos(w), math.sin(w)]) * long / n; z += pitch * long / n; pts.append((*p, z - .006))
    lay('stalk').wood([(a, b, c + .009) for a, b, c in pts], .0024, .0012, .6)  # its red-brown bark shows between the needles

def sprig(at, way, long, z, tone):
    """A twig and its side shoots, each a brush of its own with dark between: whole scanned sprigs, shrunk to fit, had needles of 5 mm and looked like cypress. A little narrower than life (4.5 cm): on trees half their model's size wider ones looked like cypress again."""
    needles(at, way, long, z, tone, .040); p, t, side = np.array(at, float), .12, 1 if rng.random() < .5 else -1
    while t < .8:
        l = long * U(.38, .55) * (1.1 - t)
        if l > .035: needles(p + np.array([math.cos(way), math.sin(way)]) * long * t, way + side * U(.7, .95), l, z - U(.004, .02), tone * U(.8, 1.05), .034)
        side = -side; t += .040 / long * U(.8, 1.2)

def bough(x, y, long, wide, sparse, bare=.10, z=0.):
    """A main axis with side branches on both sides that carry their own; the oldest wood at the foot is bare."""
    axis = []; w = U(-.05, .05); p = np.array([x + .01, y]); n = 40
    for i in range(n + 1): axis.append((*p, z)); w = w * .93 + U(-.04, .04) - (p[1] - y) * .3; p = p + np.array([math.cos(w), math.sin(w)]) * (long * .93 / n)
    W.wood(axis, .013, .003)
    for i in range(int(n * .3), n, 3): needles(axis[i][:2], math.atan2(axis[min(n, i + 3)][1] - axis[i][1], axis[min(n, i + 3)][0] - axis[i][0]), long * .08, z + .014, .75 + .4 * i / n, .05)
    t, side = bare, 1
    while t < .99:
        i = min(n - 1, int(t * n)); a = np.array(axis[i][:2]); reach = wide * (min(1, (t + .10) * 2.8) * (1 - t) ** .7 * 1.12 + .12) * U(.72, 1.1)
        if rng.random() > sparse * (1 if t > .3 else 1.6):
            way = side * U(.70, 1.05) * (1 - .3 * t); zz = z + U(-.04, .02); inner = .58 + .5 * t
            q = a.copy(); w = way; m = max(1, int(reach / .10)); pts = [(*q, zz)]
            for k in range(m):
                q = q + np.array([math.cos(w), math.sin(w)]) * reach / m * (1 if k < m - 1 else .55); w -= side * U(.0, .05); pts.append((*q, zz)); out_ = (k + 1) / m
                if k < m - 1:
                    for s in (1, -1):
                        if rng.random() > sparse * .8: sprig(q, w + s * U(.45, .8), max(.12, reach * .5 * (1 - k / m) * U(.8, 1.2)), zz + U(-.04, 0), inner * (.78 + .32 * out_))
            sprig(pts[-2][:2], w, max(.16, min(.32, reach * .62)), zz + .01, inner * 1.12)
            needles(a, way, reach * .6, zz + .004, inner * .85)
            W.wood(pts, .005, .002)
        side = -side; t += .042 / long * U(.8, 1.3)

def curtain(x, y, long, deep, sparse):
    """Seen from the side: a branch along the top with twigs that hang from it."""
    W.wood([(x + long * i / 24, y - .02 * math.sin(i / 24 * 3), 0) for i in range(25)], .009, .004)
    for k in range(int(long / .1)): needles((x + k * .1, y - .01), U(-.05, .05), .1, .012, .9)
    t = .05
    while t < .95:  # nearer the tile's edges the side shoots were cut off straight
        if rng.random() > sparse:
            l = deep * (.35 + .65 * rng.random() ** .7) * (1 - .5 * t ** 3) * min(1, .4 + t * 3); w = -math.pi / 2 + U(-.10, .20); q = np.array([x + long * t, y - .01]); z = U(-.05, .04); tone = .62 + .4 * rng.random(); far = 0
            while far < l:
                s = min(.30, max(.14, (l - far) * .7)) * U(.85, 1.1); sprig(q, w + U(-.12, .12), s, z - far * .05, tone * (.85 + .3 * far / l)); q = q + np.array([math.cos(w), math.sin(w)]) * s * .5; far += s * .5
            needles((x + long * t, y - .01), w, l * .8, z + .01, tone)
        t += .034 / long * 2 * U(.7, 1.4)

def dead(x, y, long, wide):
    """Bare grey twigs, a beard of lichen here and there."""
    def go(p, w, l, r, deep):
        n = max(3, int(l / .06)); pts = [(*p, 0)]; q = np.array(p, float)
        for i in range(n):
            q = q + np.array([math.cos(w), math.sin(w)]) * l / n; w += U(-.13, .13); pts.append((*q, U(-.01, .01)))
            if deep and i > 0 and rng.random() < .75: go(q, w + (1 if rng.random() < .5 else -1) * U(.5, 1.1), l * U(.18, .42) * (1 - i / n * .6) * wide, r * .5, deep - 1)
        lay('grey').wood(pts, r, r * .3)
    go((x + .01, y), U(-.05, .05), long, .010, 2)

def brittle(x, y, long, high, seed):
    """A dead branch from under the crown: grey, its fine twigs still on it, half as thick again as they grow, or they are gone at ten paces, some broken short."""
    k = np.random.default_rng(seed); u = lambda a, b: float(k.uniform(a, b)); q = np.array([x + .01, y]); w, t, side = 0., 0., 1; pts = [(*q, 0)]
    def twig(p, a, l, r, deep):
        n = max(2, int(l / .035)); line = [(*p, 0)]; p = np.array(p, float)
        for i in range(n):
            p = p + np.array([math.cos(a), math.sin(a)]) * l / n; a += u(-.12, .12) - .10 * (a > 0) + .10 * (a < 0); line.append((*p, u(-.006, .006)))
            if deep and u(0, 1) < .8: twig(p, a + (1 if i % 2 else -1) * u(.5, .9), l * u(.3, .6) * (1 - .6 * i / n), r * .8, 0)
        lay('grey').wood(line, r, r * .5)
    while t < 1:
        step = u(.018, .034); q = q + np.array([math.cos(w), math.sin(w)]) * step; t += step / long; w += u(-.09, .09) - (q[1] - y) * .9; pts.append((*q, 0)); side = -side
        if t > .10 and u(0, 1) < .92: a = u(.75, 1.15); twig(q, w + side * a, min((high / 2 - abs(q[1] - y)) / math.sin(a), high * .62 * (1.15 - .75 * t)) * u(.5, 1), .0028, 1)
    lay('grey').wood(pts, .006, .002)

def young(x, y, w, h, seed):
    """A branch of a tree some knee high, twice as large as life: single shoots, each clothed in needles, in pairs along the first. `h` of one shoot's width: the leader."""
    global rng
    kept, rng = rng, np.random.default_rng(seed); long, thin = w * .94, h < .2; t = .14
    def shoot(p, way, l, tone, wide, z):
        p = np.array(p, float); n = max(1, round(l / .25)); pts = [(*p, z + .004)]
        for i in range(n):
            lay('twig').card(p, way, l / n * (1.1 if i == n - 1 else 1.5), wide * U(.92, 1.15), pick(NEEDLES), (2048, 2048), z + U(-.004, .006), U(-.3, .3), tone=tone * U(.75, 1.15) * (1.3 if i == n - 1 else 1))
            way += U(-.05, .05) * (.2 if thin else 1); p = p + np.array([math.cos(way), math.sin(way)]) * l / n; pts.append((*p, z + .004))
        lay('stalk').wood(pts, *((.010, .0012) if thin else (.0036, .0016)))  # seen from above its bark shows between the needles
    shoot((x + .01, y + h / 2), 0, long, .95, .10 if thin else .112, .02)
    while not thin and t < .86:
        for s in (1, -1):
            a = U(.70, .92); l = min(h * .46 / math.sin(a), long * (1 - t) * .95) * U(.72, 1) * min(1, .55 + 2 * t); q = (x + long * t, y + h / 2); shoot(q, s * a, l, .85, .105, U(-.02, .01))
        t += .2 * w ** -.4 * U(.8, 1.1)
    rng = kept

def bush(x, y, w, h, seed):
    """A strip of bilberry thicket, foot below, 36 cm wide in life: stems side by side, bare at the foot, their small sprigs into one another, a ragged top."""
    k = np.random.default_rng(seed); u = lambda a, b: float(k.uniform(a, b)); many = 9
    for i in range(many):
        s = (i + u(.1, .9)) / many; tall = h * u(.50, .92) * (1 - .62 * abs(2 * s - 1) ** 2); way = math.pi / 2 + (.5 - s) * .9 + u(-.15, .15); z = u(-.12, .12); n = 6; first = int(k.integers(1, 4)); side = 1 if u(0, 1) < .5 else -1
        p = np.array([x + w * (.15 + .70 * s), y + .003]); pts = [(*p, z)]
        for j in range(n):
            p = p + np.array([math.cos(way), math.sin(way)]) * tall * .85 / n; way += u(-.22, .22) + (math.pi / 2 - way) * .15; pts.append((*p, z)); side = -side
            if j < first: continue
            for turn, big in (((side * u(.5, 1.), u(.45, .75)),) + (((-side * u(.7, 1.2), u(.35, .55)),) if u(0, 1) < .35 else ())) if j < n - 1 else ((u(-.2, .2), .7),):
                src = BERRY[int(k.integers(3))]; far = math.dist(src[0], src[1]); long = far * .0006 * w * big; a = way + turn
                room = (y + h * .985 - p[1]) / max(.2, math.sin(a)); long = min(long, max(.05, room)); lay('bilberry').card(p, a, long, long * 2 * src[2] / far * (1 if u(0, 1) < .5 else -1), src, (1024, 1024), z + u(.002, .02), u(-.5, .5), tone=u(.7, 1.2) * (.6 + .55 * j / n))
        W.wood(pts, .0055, .0025, 1.8)

# ---------------------------------------------------------------- leaves
def leafy(x, y, long, wide, leaves, name, size, leaf_long, ratio, gap, hang):
    """A twig from the bottom upwards with side twigs, leaves standing off in turn on both sides."""
    def twig(p, w, l, r, deep, z, tone):
        n = max(3, int(l / gap)); q = np.array(p, float); pts = [(*q, z)]; side = 1 if rng.random() < .5 else -1; first = w
        for i in range(n):
            q = q + np.array([math.cos(w), math.sin(w)]) * l / n; w += U(-.09, .09) + (first - w) * .2 + (math.pi / 2 - w) * .03; pts.append((*q, z)); side = -side; t = i / n
            if deep and t > .03 and rng.random() < (.95 if deep > 1 else .42): twig(q, w + side * U(.55, 1.05), l * U(.42, .68) * (1 - t * .6) * (wide if deep > 1 else .8), r * .5, deep - 1, z + U(-.10, .06), tone * U(.72, 1.15))
            if t > (.3 if deep == 2 else .05) or i == n - 1:
                s = leaf_long * U(.6, 1.12); way = w + (-side * U(.5, 1.25) if i < n - 1 else U(-.3, .3))
                lay(name).card(q, way, s, s * ratio * U(.9, 1.1), pick(leaves), size, z + U(0, .03), U(-.85, .85), U(-.5, .25) * hang, U(0, .25), tone * U(.78, 1.18))
        W.wood(pts, r, r * .35, .9)
    twig((x, y), math.pi / 2, long, .006, 2, 0, 1.)

for name, (l, b, w, h) in tiles.items():
    x, y, w, h = l * metres, b * metres, w * metres, h * metres; mid = y + h / 2
    if name.startswith('bough'): bough(x, mid, w * .94, h * .38, (.06, .02, .30)[int(name[-1])])
    elif name.startswith('curtain'): curtain(x + .02, y + h - .07, w * .95, h * .82, (.05, .3)[int(name[-1])])
    elif name.startswith('young') or name == 'leader':
        if name == 'young0': dead(x, mid, 1.8, 1); lays.pop('grey')  # drawn for nothing: the sprays after it keep the chance they were made with
        young(x, y, w, h, 40 + len(name) + ord(name[-1]))
    elif name.startswith('bush'): bush(x, y, w, h, int(name[-1]))
    elif name == 'dead0': brittle(x, mid, w * .95, h * .94, 12)
    elif name.startswith('spray'): bough(x, mid, w * .92, h * .36, .05, .08)
    elif name == 'top':
        # The leader stands up with whorls of short shoots, seen from the side, foot at the left.
        needles((x + .01, mid), 0, w * .92, .02, 1.05)
        for t in np.arange(.06, .8, .055):
            for s in (1, -1): sprig((x + w * t, mid), s * U(.75, 1.05), h * .40 * (1 - t) * U(.7, 1.1) + .07, U(-.02, .02), .95)
    elif name.startswith(('alder', 'tip')): leafy(x + w / 2, y + .01, h * .84, .62, ALDER, 'alder', (2048, 2048), .066, .74, .036, .9)

# ---------------------------------------------------------------- the three pictures: bare colour, sky light, normal
PICS |= {'twig': (f'{out}/twig_d.png', f'{out}/twig_n.jpg', None), 'alder': (f'{scans}/AlderLeaves/AlderLeaves_',)}
GRADE = {'twig': (.70, .86, .74), 'alder': (1.6, 1.55, 1.25), 'wood': (1, 1, 1), 'grey': (1.0, 1.27, 1.05), 'bilberry': (1, 1, 1), 'stalk': (1.8, 1.15, .78)}  # the grey of dead twigs is brownish here: Forest.Skin tints the sheet towards blue, and they were lilac
mats = {}
def material(name):
    m = bpy.data.materials.new(name); m.use_nodes = True; t = m.node_tree; t.nodes.clear(); N, L = t.nodes.new, t.links.new
    end, mix, clear, tone = N('ShaderNodeOutputMaterial'), N('ShaderNodeMixShader'), N('ShaderNodeBsdfTransparent'), N('ShaderNodeVertexColor'); tone.layer_name = 'tone'
    grade = N('ShaderNodeVectorMath'); grade.operation = 'MULTIPLY'; shade = N('ShaderNodeVectorMath'); shade.operation = 'MULTIPLY'; L(tone.outputs[0], shade.inputs[1]); grade.inputs[1].default_value = GRADE[name]
    L(grade.outputs[0], shade.inputs[0]); normal = N('ShaderNodeNewGeometry').outputs['Normal']
    if name in ('wood', 'grey', 'stalk'): grade.inputs[0].default_value = (.115, .085, .062); mix.inputs[0].default_value = 1
    else:
        p = PICS[name]; pic = N('ShaderNodeTexImage'); pic.image = bpy.data.images.load(p[0] if len(p) > 1 else p[0] + 'Color.jpg'); L(pic.outputs[0], grade.inputs[0])
        if len(p) > 1: L(pic.outputs[1], mix.inputs[0])
        else: cut = N('ShaderNodeTexImage'); cut.image = bpy.data.images.load(p[0] + 'Opacity.jpg'); cut.image.colorspace_settings.name = 'Non-Color'; L(cut.outputs[0], mix.inputs[0])
        bump = N('ShaderNodeTexImage'); bump.image = bpy.data.images.load(p[1] if len(p) > 1 else p[0] + 'NormalGL.jpg'); bump.image.colorspace_settings.name = 'Non-Color'
        nm = N('ShaderNodeNormalMap'); L(bump.outputs[0], nm.inputs['Color']); normal = nm.outputs[0]
    bare, lit, facing = N('ShaderNodeEmission'), N('ShaderNodeBsdfDiffuse'), N('ShaderNodeEmission'); L(shade.outputs[0], bare.inputs[0]); lit.inputs[0].default_value = (.5, .5, .5, 1)
    sep = N('ShaderNodeSeparateXYZ'); L(normal, sep.inputs[0]); flip = N('ShaderNodeMath'); flip.operation = 'ABSOLUTE'; L(sep.outputs[2], flip.inputs[0]); com = N('ShaderNodeCombineXYZ'); L(sep.outputs[0], com.inputs[0]); L(sep.outputs[1], com.inputs[1]); L(flip.outputs[0], com.inputs[2])
    half = N('ShaderNodeVectorMath'); half.operation = 'MULTIPLY_ADD'; half.inputs[1].default_value = half.inputs[2].default_value = (.5, .5, .5); L(com.outputs[0], half.inputs[0]); L(half.outputs[0], facing.inputs[0])
    L(clear.outputs[0], mix.inputs[1]); L(mix.outputs[0], end.inputs[0]); mats[name] = (m, mix, {'bare': bare, 'lit': lit, 'facing': facing}); return m
for n, l in lays.items():
    if l.v: l.make(n, material(n))
print('SPRAYS', kind, {n: len(l.f) for n, l in lays.items()})

scene.render.engine = 'CYCLES'; c = scene.cycles; c.samples = 96; c.transparent_max_bounces = 48; c.max_bounces = 2; c.use_denoising = False; c.pixel_filter_type = 'GAUSSIAN'; c.filter_width = .9 if kind == 'spruce' else 1.2
c.device = 'CPU'  # on the graphics card it took 7 GB and was stopped for memory (2026-12-31)
scene.world = bpy.data.worlds.new('w'); scene.world.use_nodes = True
scene.render.film_transparent = True; scene.view_settings.view_transform = 'Raw'
scene.render.image_settings.file_format = 'OPEN_EXR'; scene.render.image_settings.color_mode = 'RGBA'; scene.render.image_settings.color_depth = '32'
scene.render.resolution_x = scene.render.resolution_y = SIZE; scene.render.resolution_percentage = 100
cam = bpy.data.objects.new('cam', bpy.data.cameras.new('cam')); scene.collection.objects.link(cam); scene.camera = cam
cam.data.type = 'ORTHO'; cam.data.ortho_scale = metres; cam.location = (metres / 2, metres / 2, 5)
def shot(what):
    for m, mix, ends in mats.values(): m.node_tree.links.new(ends[what].outputs[0], mix.inputs[2])
    scene.render.filepath = f'{bpy.app.tempdir}{what}.exr'; bpy.ops.render.render(write_still=True)
    i = bpy.data.images.load(scene.render.filepath); a = np.empty(len(i.pixels), np.float32); i.pixels.foreach_get(a); a = a.reshape(SIZE, SIZE, 4); a[..., :3] /= np.maximum(a[..., 3:], 1e-4); return a
bare, lit, facing = shot('bare'), shot('lit'), shot('facing')
seen = bare[..., 3] > .4
light = lit[..., :3].mean(-1); light /= light[seen].mean(); old = np.clip(1 + (light - 1) * (1.8 if kind == 'spruce' else 1), .14, 1.9)
colour = bare[..., :3] * old[..., None]
if kind == 'spruce':  # deep in a spruce's bough it is nearly black, and each shoot stands out from the dark; on the whole of the colour the trees and their far cards were set to (linear)
    firs = seen.copy(); firs[:SIZE // 4, SIZE * 3 // 4:] = False  # not the bilberry
    deep = bare[..., :3] * np.clip(1 + (light - 1) * 2.2, .10, 2.6)[..., None]; colour[firs] = deep[firs] * (np.array([.051, .0795, .0198]) / deep[firs].mean(0))
    colour = np.minimum(colour, np.percentile(colour[firs], 99.7, axis=0))  # lone pixels at the needles' edges glared
colour = np.where(colour <= .0031308, colour * 12.92, 1.055 * np.maximum(colour, 1e-9) ** (1 / 2.4) - .055)
def save(name, a, fmt):
    j = bpy.data.images.new(name, SIZE, SIZE, alpha=True); j.pixels.foreach_set(np.clip(a, 0, 1).astype(np.float32).ravel()); j.file_format = fmt; j.filepath_raw = f'{out}/{name}'; j.save(quality=93) if fmt == 'JPEG' else j.save()
save(f'{kind}_d.png', np.dstack([colour, bare[..., 3]]), 'PNG')
facing[~seen, :3] = (.5, .5, 1); n = facing[..., :3] * 2 - 1; n /= np.linalg.norm(n, axis=-1, keepdims=True)
save(f'{kind}_n.jpg', np.dstack([n * .5 + .5, np.ones((SIZE, SIZE))]), 'JPEG')
print('SPRAYS DONE', kind, 'covered', {t: round(float((bare[int(b * SIZE):int((b + h) * SIZE), int(l * SIZE):int((l + w) * SIZE), 3] > .4).mean()), 2) for t, (l, b, w, h) in tiles.items()})
