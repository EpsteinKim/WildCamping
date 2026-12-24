"""Blender: short turf for GroundCover, as pictures of a strip of grass (turf_d.png, turf_n.jpg) on small leaning cards with a few real blades between, in three kinds: short, tall with last year's stalks, both closed over two metres, and a single tuft for the sides of paths, the rim of gravel and the wood.
blender --factory-startup -b -P Tools/make_turf.py -- Assets/Art/Cover [picture.jpg]"""
import bpy, sys, os, math
import numpy as np
from mathutils import Vector
args = sys.argv[sys.argv.index('--') + 1:]; out = os.path.abspath(args[0]); scene = bpy.context.scene
for o in list(bpy.data.objects): bpy.data.objects.remove(o)
WIDE, HIGH, ROWS, TUFTS = 1.2, .3, 4, 8  # metres of one strip; four strips above one another; tufts side by side in each

# Albedo, linear: where the blade leaves the ground, its middle, its tip.
GREENS = [((.065, .065, .028), (.044, .090, .018), (.080, .125, .032)), ((.07, .065, .03), (.060, .104, .022), (.115, .135, .045)), ((.052, .056, .026), (.032, .070, .018), (.056, .098, .026)), ((.08, .072, .034), (.080, .108, .028), (.17, .145, .06))]
STRAW = ((.12, .085, .045), (.24, .175, .095), (.30, .235, .14)); SEED = ((.27, .20, .11), (.36, .28, .165), (.43, .35, .215))  # ripe heads are the palest thing in a meadow
THATCH = ((.030, .022, .013), (.085, .060, .033), (.15, .11, .062))
BROAD = [((.05, .055, .022), (.036, .070, .013), (.055, .092, .018)), ((.05, .055, .024), (.050, .080, .022), (.074, .106, .032)), ((.08, .042, .024), (.046, .070, .014), (.095, .068, .022))]  # plantain, lady's mantle, sorrel

def blade(rng, x, y, high, wide, way, bend, colour, steps, broad=False):
    """One bent blade: points, faces of a ribbon whose flat side looks to -y, a colour per point."""
    pts, cols = [], []; p = np.array([x, y, -.01]); e = math.pi / 2; w = np.array([math.cos(way), math.sin(way) * .6, 0]); tone = rng.uniform(.75, 1.2)
    for i in range(steps + 1):
        t = i / steps; half = wide / 2 * (max(.12 * (1 - t), math.sin(math.pi * t ** 1.25) ** 1.2) if broad else (1 - t ** 2.2) ** .8) + .00025; d = np.array([math.cos(e) * w[0], math.cos(e) * w[1], math.sin(e)]); s = np.array([d[2], 0, -d[0]]); s /= np.linalg.norm(s) + 1e-9
        k = np.array(colour[0]) * (1 - min(1, t * 3)) + np.array(colour[1]) * min(1, t * 3) if t < .5 else np.array(colour[1]) * (2 - 2 * t) + np.array(colour[2]) * (2 * t - 1)
        for q in (-1, 1): pts.append(p + s * half * q); cols.append(np.append(k * tone * ((.8 + .35 * (q > 0)) if broad else (.92 + .16 * (q > 0))), 1))
        p = p + d * high / steps; e -= bend / steps * (1 + t)
    return pts, [(2 * i, 2 * i + 1, 2 * i + 3, 2 * i + 2) for i in range(steps)], cols

def strip(rng, kind):
    v, f, c = [], [], []; foot = np.random.default_rng(kind + 70)
    full = kind in (1, 3)  # tall grass: two tufts in each place, so that half as many cards carry it
    count, low, top, straw, lie = ((640, .06, .17, .07, .7), (1120, .10, .27, .12, .6), (230, .05, .19, .45, 1.1), (880, .08, .22, .14, .8))[kind]
    for _ in range(count):
        tuft = int(rng.integers(TUFTS)); off = float(np.clip(rng.normal(0, .3), -.8, .8)); half = rng.choice([-.5, .5]) if full else 0; x = (tuft + .5 + half * .36 + off * (.3 if full else .42)) * WIDE / TUFTS; y = rng.uniform(0, .12); clump = (.65 + .35 * math.sin((tuft + half) * (4.1 if full else 2.4) + kind)) * (1 - .5 * off * off); high = rng.uniform(low, top) * clump; dead = rng.random() < straw
        p, g, k = blade(rng, x, y, high, rng.uniform(.0014, .0032) * (1.25 if full else 1), (0 if rng.normal(off, .35) > 0 else math.pi) + rng.uniform(-.8, .8), (rng.uniform(.1, lie) + abs(off) * .9) * (1.5 if dead else 1), STRAW if dead else GREENS[int(rng.integers(4))], 6)
        # Seen from above the foot of a tuft is round: what stands at its sides comes out of the ground further back. All from one line, or from under the ground, cards looked cut off with scissors.
        rise = .008 + .075 * off * off + foot.uniform(0, .014); shade = 1 - .3 * y / .12; b = len(v); f += [tuple(b + i for i in q) for q in g]; c += [np.append(q[:3] * shade * (.45 + .55 * min(1, max(0, z[2]) / .05)), 1) for q, z in zip(k, p)]; v += [q + np.array([0, 0, rise]) for q in p]
    for _ in range(count // 3):  # last year's leaves hang round it, curled down to the ground
        off = float(np.clip(foot.normal(0, .38), -.95, .95)); x = (int(foot.integers(TUFTS)) + .5 + off * .42) * WIDE / TUFTS; long = foot.uniform(.02, .06)
        p, g, k = blade(foot, x, foot.uniform(-.01, .03), long, foot.uniform(.0014, .003), (0 if foot.normal(off, .3) > 0 else math.pi) + foot.uniform(-.8, .8), foot.uniform(1, 2.1), THATCH, 5); rise = .004 + .075 * off * off + foot.uniform(0, .016)
        b = len(v); v += [np.array([q[0], q[1], max(-.008, q[2] + rise)]) for q in p]; f += [tuple(b + i for i in q) for q in g]; c += k
    for tuft in ((1, 4, 6), (), (1, 6), ())[kind]:  # low broad leaves fill the turf between the grasses: of blades alone it looked sown
        sort = BROAD[int(foot.integers(3))]
        for i in range(9):
            x, long, wide, way, bend = (tuft + .5 + foot.uniform(-.2, .2)) * WIDE / TUFTS, foot.uniform(.05, .095), foot.uniform(.009, .016), (0 if i % 2 else math.pi) + foot.uniform(-.7, .7), foot.uniform(.9, 1.9); y = foot.uniform(-.02, .10); lift = .010 + .06 * y / .1
            for size, tint, front in ((wide, 1, 0), (.0013, 1.5, .0008)):  # the leaf and its midrib
                p, g, k = blade(foot, x, y - front, long, size, way, bend, [tuple(tint * q for q in shade) for shade in sort], 12, front == 0); b = len(v); v += [q + np.array([0, 0, lift]) for q in p]; f += [tuple(b + i for i in q) for q in g]; c += k
    if kind in (1, 3):  # stalks with seeds, most of them last year's
        for _ in range(46 if kind == 3 else 16):
            x = (rng.integers(TUFTS) + rng.uniform(.25, .75)) * WIDE / TUFTS; high = rng.uniform(.17, .275); lean = rng.uniform(-.35, .35); way = 0 if lean > 0 else math.pi; colour = STRAW if rng.random() < .7 else GREENS[3]
            p, g, k = blade(rng, x, .0, high, .0014, way, abs(lean), colour, 6); b = len(v); v += p; f += [tuple(b + i for i in q) for q in g]; c += k
            top_ = (p[-1] + p[-2]) / 2; d = top_ - (p[-3] + p[-4]) / 2; d /= np.linalg.norm(d)
            long = rng.uniform(.045, .085); loose = rng.choice([.0012, .0045])  # a tight ear or an open one, of single thin grains: a spindle of broad ones was a stick with teeth
            for j in range(26):
                t = j / 26; side = 1 if j % 2 else -1; at = top_ - d * long * t; at[0] += side * rng.uniform(.3, 1) * loose * math.sin(math.pi * min(1, t * .85 + .12)); p, g, k = blade(rng, at[0], at[1] - .001, rng.uniform(.005, .009), .0016, 0 if side > 0 else math.pi, .3, SEED, 2)
                p = [q + np.array([0, 0, at[2] + .01]) for q in p]; b = len(v); v += p; f += [tuple(b + i for i in q) for q in g]; c += k
    return v, f, c

def paint(name, value):
    m = bpy.data.materials.new(name); m.use_nodes = True; t = m.node_tree; t.nodes.clear(); e, o = t.nodes.new('ShaderNodeEmission'), t.nodes.new('ShaderNodeOutputMaterial'); t.links.new(e.outputs[0], o.inputs[0])
    if value == 'colour': a = t.nodes.new('ShaderNodeVertexColor'); a.layer_name = 'Col'; t.links.new(a.outputs[0], e.inputs[0])
    else:  # the bare side the camera sees, as a normal picture
        a, s = t.nodes.new('ShaderNodeVertexColor'), t.nodes.new('ShaderNodeSeparateColor'); a.layer_name = 'Lie'; t.links.new(a.outputs[0], e.inputs[0]); t.nodes.remove(s)
    return m
colour, lie = paint('colour', 'colour'), paint('lie', 'lie'); strips = []
for kind in range(ROWS):
    rng = np.random.default_rng(kind + 7); v, f, c = strip(rng, kind); m = bpy.data.meshes.new('strip'); m.from_pydata([tuple(p + np.array([0, 0, kind * HIGH + .012])) for p in v], [], f)
    a, b = m.color_attributes.new('Col', 'FLOAT_COLOR', 'POINT'), m.color_attributes.new('Lie', 'FLOAT_COLOR', 'POINT'); a.data.foreach_set('color', np.array(c).ravel()); turn = np.repeat(rng.uniform(-.45, .45, len(v) // 2 + 1), 2)[:len(v)] + np.tile([-.25, .25], len(v) // 2)
    b.data.foreach_set('color', np.stack([turn * .5 + .5, np.full(len(v), .5), np.sqrt(np.clip(1 - turn ** 2, 0, 1)) * .5 + .5, np.ones(len(v))], -1).ravel())
    m.materials.append(colour); o = bpy.data.objects.new('strip', m); scene.collection.objects.link(o); strips.append(o)
cam = bpy.data.objects.new('cam', bpy.data.cameras.new('cam')); scene.collection.objects.link(cam); scene.camera = cam; cam.data.type = 'ORTHO'; cam.data.ortho_scale = WIDE; cam.location = (WIDE / 2, -3, ROWS * HIGH / 2); cam.rotation_euler = (math.pi / 2, 0, 0)
scene.render.engine = 'CYCLES'; scene.cycles.device = 'CPU'; scene.cycles.samples = 32; scene.render.film_transparent = True; scene.render.resolution_x = scene.render.resolution_y = 2048
def shoot(transform):
    scene.view_settings.view_transform = transform; scene.render.filepath = f'{bpy.app.tempdir}/turf.png'; bpy.ops.render.render(write_still=True); i = bpy.data.images.load(scene.render.filepath, check_existing=False); a = np.empty(2048 * 2048 * 4, np.float32); i.pixels.foreach_get(a); return a.reshape(2048, 2048, 4)
def save(name, a, fmt):
    j = bpy.data.images.new(name, 2048, 2048, alpha=True); j.pixels.foreach_set(np.clip(a, 0, 1).astype(np.float32).ravel()); j.file_format = fmt; j.filepath_raw = f'{out}/{name}'; j.save(quality=92) if fmt == 'JPEG' else j.save()
def spread(a):
    """The colour of the blades under the holes between them, so that no pale or dark rim is mixed in from afar."""
    rgb, w = a[..., :3] * a[..., 3:], a[..., 3:].copy(); full = np.zeros_like(rgb); got = np.zeros_like(w); size = 2048; levels = [(rgb, w)]
    while size > 1: r, k = levels[-1]; h = lambda q: (q[::2, ::2] + q[1::2, ::2] + q[::2, 1::2] + q[1::2, 1::2]) / 4; levels.append((h(r), h(k))); size //= 2
    low = levels[-1][0] / np.maximum(levels[-1][1], 1e-6)
    for r, k in levels[-2::-1]: low = low.repeat(2, 0).repeat(2, 1); t = np.clip(k * 4, 0, 1); low = low * (1 - t) + r / np.maximum(k, 1e-6) * t
    return np.dstack([low, a[..., 3]])
art = spread(shoot('Standard')); save('turf_d.png', art, 'PNG')
for o in strips: o.data.materials[0] = lie
n = shoot('Raw'); n = spread(n); n[..., 3] = 1; save('turf_n.jpg', n, 'JPEG')
for o in strips: bpy.data.objects.remove(o)

# Nine tenths of a square card were holes, and each is looked at before it is thrown away. So its four corners follow the blades; one pixel in a hundred may be cut off.
FOOT, fits = .004, {}
def fit(kind, first, n):
    """Corners (across 0..1, up 0..1) of the least card round n tufts of a strip, lower left, lower right, upper left, upper right, and how much of the square it had was blades."""
    if (kind, first, n) in fits: return fits[kind, first, n]
    size = 2048 // ROWS; cell = 2048 // TUFTS; y, x = np.nonzero(art[kind * size:(kind + 1) * size, first * cell:(first + n) * cell, 3] > .35); x = (x + .5) / (n * cell); y = (y + .5) / size
    top = min(((k + a / 2, a, k) for a in np.linspace(-.6, .6, 25) for k in [np.quantile(y - a * x, .99) + .006]))
    side = [max(((s * (k + a * top[0] / 2), a, k) for a in np.linspace(-1, 1, 41) for k in [np.quantile(x - a * y, .01 if s > 0 else .99) - s * .004])) for s in (1, -1)]
    up = [(k + a * top[2]) / (1 - a * top[1]) for _, a, k in side]
    corners = [(k + a * FOOT, FOOT) for _, a, k in side] + [(q, top[2] + top[1] * q) for q in up]; fits[kind, first, n] = [(min(1, max(0, q)), min(.985, h)) for q, h in corners], len(x) / (size * n * cell); return fits[kind, first, n]
def waist(kind, first, n):
    """The same with a third pair of corners between foot and top: tall grass is a fan of blades with a few ears far above it."""
    if (kind, first, n, 3) in fits: return fits[kind, first, n, 3]
    size = 2048 // ROWS; cell = 2048 // TUFTS; y, x = np.nonzero(art[kind * size:(kind + 1) * size, first * cell:(first + n) * cell, 3] > .35); leaf = len(x) / (size * n * cell); x = (x + .5) / (n * cell); y = (y + .5) / size; top = min(.985, np.quantile(y, .997) + .004); best = (9,)
    for h in np.linspace(FOOT + .15, top - .1, 16):
        ends = []; under, over = y < h - .01, y > h + .01
        for s, q in ((0, x), (1, 1 - x)):  # the right side is the left one of the mirrored picture
            side = (-1,)
            for w in np.linspace(0, .5, 26):
                low, high = (min(.5, np.quantile(w + (q[k] - w) * (far - h) / (y[k] - h), .008) - .004) if k.any() else w for k, far in ((under, FOOT), (over, top)))
                if min(low, high) < -.02: continue  # that corner would have to lie outside the picture
                low, high = max(0, low), max(0, high)
                side = max(side, ((low + w) * (h - FOOT) / 2 + (w + high) * (top - h) / 2, low, w, high))
            ends.append(side)
        a, b = ends; left = (top - FOOT) - a[0] - b[0]
        if left < best[0]: best = (left, [(a[1], FOOT), (1 - b[1], FOOT), (a[2], h), (1 - b[2], h), (a[3], top), (1 - b[3], top)])
    fits[kind, first, n, 3] = best[1], leaf; return fits[kind, first, n, 3]
def area(c): cross = lambda u, v: abs(u[0] * v[1] - u[1] * v[0]) / 2; c = [np.array(p) for p in c]; return sum(cross(c[i + 1] - c[i], c[i + 3] - c[i]) + cross(c[i + 3] - c[i], c[i + 2] - c[i]) for i in range(0, len(c) - 2, 2))
class Patch:
    def __init__(self): self.v, self.f, self.uv, self.n, self.was, self.now, self.leaf = [], [], [], [], 0, 0, 0
    def card(self, rng, at, turn, wide, kind, grow, lean, shape):
        side = np.array([math.cos(turn), math.sin(turn), 0]); face = np.array([-side[1], side[0], 0]); n = max(1, round(wide * TUFTS / WIDE)); first = int(rng.integers(TUFTS - n + 1)); wide = 1.2 * n * WIDE / TUFTS; b = len(self.v); tall = HIGH * grow
        corners, leaf = shape(kind, first, n); square = wide * tall * (1 + grow) / 2; self.was += square; self.now += square * area(corners); self.leaf += square * leaf
        for x, h in corners:
            t = (h - FOOT) / (.985 - FOOT); q = x - .5
            self.v.append(np.array([*at, 0]) + side * wide * q * (1 + (grow - 1) * t) + face * lean * t + np.array([0, 0, (tall + .012) * t - .012])); self.uv.append(((first + x * n) / TUFTS, (kind + h) / ROWS)); up = np.array([0, 0, 1]) + face * .35 * np.sign(lean) + side * q * .3; self.n.append(up / np.linalg.norm(up))
        self.f += [(b + i, b + i + 1, b + i + 3, b + i + 2) for i in range(0, len(corners) - 2, 2)]
    def make(self, name):
        m = bpy.data.meshes.new(name); m.from_pydata([tuple(p) for p in self.v], [], self.f); u = m.uv_layers.new(name='UVMap')
        for l in m.loops: u.data[l.index].uv = self.uv[l.vertex_index]
        m.materials.append(bpy.data.materials.get('turf') or bpy.data.materials.new('turf'))
        for p in m.polygons: p.use_smooth = True
        m.normals_split_custom_set_from_vertices([tuple(q) for q in self.n]); o = bpy.data.objects.new(name, m); scene.collection.objects.link(o); return o

SORTS = ((0, 0, 0, 2), (1, 3, 1, 3), (1, 3, 2, 3))
shown = []
def meadow(rng, k, count):
    """Where each card stands, which way it turns, how tall it is and how far it leans. Grass stands in heaps of all sizes that lean apart, with low blades between: spaced evenly it looked planted."""
    land = np.random.default_rng(k + 71)  # the same heaps at every level, so that none jumps
    heaps = [(land.uniform(-.85, .85, 2), land.lognormal(-.25, .75)) for _ in range(30)]; heaps = [(c, min(w, 3.2)) for c, w in heaps if np.hypot(*c) < .88]; share = np.array([w for _, w in heaps]); share = np.cumsum(share / share.sum()); cards = []; turns = land.uniform()
    while len(cards) < count:
        if len(cards) % 5 < 3:
            turns += .618034; c, w = heaps[int(np.searchsorted(share, turns % 1))];  # by turns, not by dice: with few cards the big heaps came out bare
            wide = .045 + .06 * math.sqrt(w); d = rng.normal(0, wide, 2); q = c + d; out = np.hypot(*d) / wide
            card = (q, math.atan2(d[1], d[0]) - math.pi / 2 + rng.normal(0, .5), rng.uniform(.6, 1.05) * (.72 + .16 * min(w, 2.4)) * (1.1 - .15 * min(out, 2)), .11 * min(out, 2) + rng.uniform(-.03, .05))
        else: q = rng.uniform(-.95, .95, 2); card = (q, rng.uniform(0, math.tau), rng.uniform(.35, .72), rng.uniform(-.24, .24))
        if np.hypot(*q) < .97: cards.append(card)
    return cards
for k, sort in enumerate(SORTS):
    lods = []
    for level, (count, wide) in enumerate((((194, .15), (60, .30), (16, .6)), ((97, .15), (60, .15), (16, .3)), ((24, .15), (10, .15), (5, .15)))[k]):
        rng = np.random.default_rng(k * 10 + 3); p = Patch(); spots = []; shape = waist if k and level < (2 if k == 2 else 1) else fit
        while k == 2 and len(spots) < count:  # a tuft crowds in the middle
            q = rng.normal(0, .14, 2)
            if np.hypot(*q) < .34 and all(np.hypot(*(q - s)) > .1 / math.sqrt(count) for s in spots): spots.append(q)
        for i, (q, turn, grow, lean) in enumerate(meadow(rng, k, count) if k < 2 else ()): p.card(rng, q, turn, wide, sort[i % 4], grow, lean, shape)
        for i, q in enumerate(spots): r = np.hypot(*q); p.card(rng, q, rng.uniform(0, math.tau), wide, sort[i % 4], rng.uniform(.45, 1.15) * (1 - .3 * r), rng.uniform(-.24, .24), shape)
        lods.append(p.make(f'grass_{k}_LOD{level}')); print('CARDS', k, level, f'{p.was:.2f} -> {p.now:.2f} m2, blades {p.leaf:.2f}, holes {1 - p.leaf / p.was:.0%} -> {1 - p.leaf / p.now:.0%}')
    bpy.ops.object.select_all(action='DESELECT')
    for o in lods: o.select_set(True)
    print('TURF', k, [len(o.data.polygons) * 2 for o in lods], [round(d, 2) for d in lods[0].dimensions])
    bpy.ops.export_scene.fbx(filepath=f'{out}/grass_{k}.fbx', use_selection=True, object_types={'MESH'}, bake_space_transform=True, apply_scale_options='FBX_SCALE_UNITS', mesh_smooth_type='OFF', add_leaf_bones=False); shown.append(lods)

if len(args) > 1:  # a meadow as the player sees it, on bare brown ground
    m = bpy.data.materials['turf']; m.use_nodes = True; t = m.node_tree; t.nodes.clear(); pic = t.nodes.new('ShaderNodeTexImage'); pic.image = bpy.data.images.load(f'{out}/turf_d.png'); d, tr, add, cl, mix, end = (t.nodes.new('ShaderNode' + s) for s in ('BsdfDiffuse', 'BsdfTranslucent', 'AddShader', 'BsdfTransparent', 'MixShader', 'OutputMaterial'))
    for s in (d, tr): t.links.new(pic.outputs[0], s.inputs[0])
    mx = t.nodes.new('ShaderNodeMixShader'); mx.inputs[0].default_value = .3; t.links.new(d.outputs[0], mx.inputs[1]); t.links.new(tr.outputs[0], mx.inputs[2]); t.links.new(pic.outputs[1], mix.inputs[0]); t.links.new(cl.outputs[0], mix.inputs[1]); t.links.new(mx.outputs[0], mix.inputs[2]); t.links.new(mix.outputs[0], end.inputs[0])
    rng = np.random.default_rng(1); scene.render.film_transparent = False
    for i in range(-11, 12):
        for j in range(0, 24):
            y = j * 1.15 - 1; o = bpy.data.objects.new('p', shown[int(rng.choice([0, 0, 1, 2] if i > -2 else [2, 2, 0]))][0 if y < 10 else 1 if y < 20 else 2].data); s = rng.uniform(.75, 1.35)
            if i < -2 and rng.random() < .5: continue
            o.location = (i * 1.15 + rng.uniform(-.5, .5), y + rng.uniform(-.5, .5), 0); o.scale = (s, s, s); o.rotation_euler.z = rng.uniform(0, 6.28); scene.collection.objects.link(o)
    for l in shown:
        for o in l: o.hide_render = True
    bpy.ops.mesh.primitive_plane_add(size=80); g = bpy.data.materials.new('g'); g.use_nodes = True; b = next(n for n in g.node_tree.nodes if n.type == 'BSDF_PRINCIPLED'); q = g.node_tree.nodes.new('ShaderNodeTexImage'); q.image = bpy.data.images.load(os.path.abspath('Assets/Art/Ground/grass_d.jpg')); mp, co = g.node_tree.nodes.new('ShaderNodeMapping'), g.node_tree.nodes.new('ShaderNodeTexCoord'); mp.inputs['Scale'].default_value = (33, 33, 33); g.node_tree.links.new(co.outputs['UV'], mp.inputs[0]); g.node_tree.links.new(mp.outputs[0], q.inputs[0]); g.node_tree.links.new(q.outputs[0], b.inputs['Base Color']); b.inputs['Roughness'].default_value = 1; bpy.context.object.data.materials.append(g)
    sun = bpy.data.objects.new('sun', bpy.data.lights.new('sun', 'SUN')); sun.data.energy = 4; sun.rotation_euler = (.7, .3, 0); scene.collection.objects.link(sun); w = scene.world or bpy.data.worlds.new('w'); scene.world = w; w.use_nodes = True; bg = next(n for n in w.node_tree.nodes if n.type == 'BACKGROUND'); bg.inputs[0].default_value = (.45, .6, .85, 1); bg.inputs[1].default_value = .9
    cam.data.type = 'PERSP'; cam.data.angle = math.radians(80); cam.location = (0, -2, 1.65); cam.rotation_euler = (math.radians(72), 0, 0); scene.render.resolution_x, scene.render.resolution_y = 1600, 900; scene.view_settings.view_transform = 'AgX'; scene.view_settings.exposure = 1.1; scene.cycles.transparent_max_bounces = 64; scene.render.image_settings.file_format = 'JPEG'; scene.render.filepath = os.path.abspath(args[1]); bpy.ops.render.render(write_still=True)
print('TURF DONE')
