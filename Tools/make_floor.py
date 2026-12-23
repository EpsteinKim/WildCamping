"""Blender: what lies on the floor of a fir wood, for GroundCover: litter and moss that climb the foot of a trunk, cushions of moss, litter with twigs and flakes of bark, fallen branches, seedlings.
Tools/blender.sh --factory-startup -b -P Tools/make_floor.py -- <folder with the Poly Haven models> Assets/Art/Cover [picture.jpg]
One picture for all but the seedlings (floor_d.png, floor_n.jpg), looked at from above: moss_01, dry_branches_medium_01 and bark_debris_01 laid by thousands on the litter of Assets/Art/Ground. Seedlings wear the boughs of Assets/Art/Trees/spruce_d.png."""
import bpy, math, os, sys
import numpy as np
from mathutils import Euler, Vector
args = sys.argv[sys.argv.index('--') + 1:]; src, out = os.path.abspath(args[0]), os.path.abspath(args[1]); art = os.path.dirname(out); rng = np.random.default_rng(11); scene = bpy.context.scene
for o in list(bpy.data.objects): bpy.data.objects.remove(o)
SIZE, METRES = 2048, 2.0
TILES = {'ring': (0, 1.5, 2, .5), 'moss0': (0, .75, .75, .75), 'moss1': (.75, .75, .75, .75), 'long': (1.5, .5, .5, 1), 'litter0': (0, 0, .75, .75), 'litter1': (.75, 0, .75, .75), 'bark': (1.5, 0, .5, .5)}  # left, bottom, width, height in metres
U = lambda a, b: float(rng.uniform(a, b)); V = lambda *a: np.array(a, float)

# ---------------------------------------------------------------- sources
def take(model, names):
    with bpy.data.libraries.load(f'{src}/{model}/{model}.blend') as (a, b): b.objects = [n for n in a.objects if n in names]
    got = {}
    for o in b.objects:
        m = o.data; m.calc_loop_triangles(); tri = np.array([t.loops[:] for t in m.loop_triangles]); at = np.empty(len(m.loops), np.int32); m.loops.foreach_get('vertex_index', at); co = np.empty(len(m.vertices) * 3, np.float32); m.vertices.foreach_get('co', co); uv = np.empty(len(m.loops) * 2, np.float32); m.uv_layers.active.data.foreach_get('uv', uv)
        got[o.name] = (co.reshape(-1, 3)[at[tri.ravel()]], uv.reshape(-1, 2)[tri.ravel()]); bpy.data.objects.remove(o)
    return [got[n] for n in names]
STRANDS = take('moss_01', [f'moss_01_{k}_LOD0' for k in 'abcdefghi'] + ['moss_01_tall_a_LOD0', 'moss_01_tall_b_LOD0'])
BRANCHES = take('dry_branches_medium_01', [f'dry_branches_medium_01_{k}' for k in 'abc'])
FLAKES = take('bark_debris_01', [f'bark_debris_01_{k}_LOD3' for k in 'abcd'])

class Heap:
    """Triangles of one source picture, each corner with its place in it and a tone."""
    def __init__(self): self.v, self.uv, self.tone = [], [], []
    def add(self, piece, at, turn, size, tone=1.):
        v, uv = piece; m = np.array(Euler(turn).to_matrix()); self.v.append(v @ m.T * size + at); self.uv.append(uv); self.tone.append(np.full(len(v), tone))
    def make(self, name, mat):
        v, uv, tone = np.concatenate(self.v), np.concatenate(self.uv), np.concatenate(self.tone); n = len(v); m = bpy.data.meshes.new(name); m.vertices.add(n); m.loops.add(n); m.polygons.add(n // 3)
        m.vertices.foreach_set('co', v.astype(np.float32).ravel()); m.loops.foreach_set('vertex_index', np.arange(n)); m.polygons.foreach_set('loop_start', np.arange(0, n, 3)); m.update(calc_edges=True)
        m.uv_layers.new(name='UVMap').data.foreach_set('uv', uv.astype(np.float32).ravel()); m.color_attributes.new('tone', 'FLOAT_COLOR', 'POINT').data.foreach_set('color', np.repeat(tone.astype(np.float32)[:, None], 4, 1).ravel()); m.materials.append(mat); scene.collection.objects.link(bpy.data.objects.new(name, m)); print('HEAP', name, n // 3)
moss, wood, flake, soil, needle, spray = (Heap() for _ in range(6))

QUAD = V((0, 0, 0), (1, 0, 0), (1, 1, 0), (0, 0, 0), (1, 1, 0), (0, 1, 0))
def rough(x, y, seed):  # of about 1, repeats every 2 m along x
    k = np.random.default_rng(seed); s = np.zeros(np.broadcast(x, y).shape)
    for f in (1, 2, 3, 5, 8, 13, 21): s = s + np.sin(x * math.pi * f + k.uniform(0, 6.3) + 1.7 * np.sin(y * math.pi * f * .9 + k.uniform(0, 6.3))) * f ** -.7
    return s * .45
def mat_of(inside, x, y, w, h, z, tone, cell=.012):
    """Ground from the picture of the wood's floor wherever `inside(px, py)` is above 0; its top is uneven."""
    for i in range(int(w / cell)):
        xs = x + (i + .5) * cell; ys = y + (np.arange(int(h / cell)) + .5) * cell
        for yy in ys[inside(np.full(len(ys), xs), ys) > 0]:
            q = QUAD * V(cell * 1.02, cell * 1.02, 1) + V(xs - cell / 2, yy - cell / 2, z); soil.v.append(q); soil.uv.append(q[:, :2] / 2); soil.tone.append(np.full(6, tone))
def strew(n, spot, tone=1., long=(.011, .025), z=(.004, .02)):
    """Single needles, brown and pale."""
    for _ in range(n):
        p = spot()
        if p is None: continue
        w, l, t = U(0, 6.3), U(*long), U(-.12, .12); d = V(math.cos(w) * l, math.sin(w) * l, t * l); s = V(-math.sin(w), math.cos(w), 0) * U(.0005, .0008); a = V(*p, U(*z)); b = a + d
        needle.v.append(np.array([a - s, a + s, b + s, a - s, b + s, b - s])); needle.uv.append(np.zeros((6, 2))); needle.tone.append(np.full(6, tone * U(.45, 1.5) * (2.2 if rng.random() < .06 else 1)))
def carpet(n, spot, lift, size=(1.1, 1.9), lean=.8):
    for _ in range(n):
        p = spot()
        if p is None: continue
        k = int(rng.integers(len(STRANDS))); moss.add(STRANDS[k], V(*p, lift(*p) - .004), (U(-lean, lean), U(-lean, lean), U(0, 6.3)), U(*size), U(.6, 1.3) * (1 + .35 * float(rough(np.array(p[0]) * 5, np.array(p[1]) * 5, 77))))
def sprays(n, spot, tone=(.7, 1.3)):
    """Shed twigs of the trees above, brown by now."""
    for _ in range(n):
        p = spot()
        if p is None: continue
        l, b = [(0, 0), (.25, 0)][int(rng.integers(2))]; long = U(.16, .30); m = np.array(Euler((U(-.2, .2), U(-.1, .1), U(0, 6.3))).to_matrix())
        spray.v.append((QUAD - V(.5, .5, 0)) * long @ m.T + V(*p, U(.012, .03))); spray.uv.append(QUAD[:, :2] * .25 + V(l, b)); spray.tone.append(np.full(6, U(*tone)))
def bits(n, spot, size=(.12, .32)):
    for _ in range(n):
        p = spot()
        if p is None: continue
        wood.add(BRANCHES[int(rng.integers(3))], V(*p, .015), (0, U(0, 6.3), U(0, 6.3)), U(*size), U(.7, 1.3))
def bark(n, spot):
    for _ in range(n):
        p = spot()
        if p is not None: flake.add(FLAKES[int(rng.integers(4))], V(*p, .01), (U(-.2, .2), U(-.2, .2), U(0, 6.3)), U(.10, .24), U(.5, .8))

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
for k in (0, 1):
    name = f'moss{k}'; e = round_(name, 31 + k, .60, .42); dome = lambda px, py, e=e: .05 * min(1, max(0, float(e(np.array(px), np.array(py)))) * 2.2) + .012 * float(rough(np.array(px) * 4, np.array(py) * 4, 5))
    x, y, w, h = TILES[name]; mat_of(lambda a, b, e=e: e(a, b) - .06, x, y, w, h, -.01, .42); s = place(name, e); carpet(11000, s, dome); strew(420, s, z=(.05, .08)); sprays(2, lambda: s(.3)); bits(2, lambda: s(.35), (.08, .14))
for name, seed, big in (('litter0', 41, .50), ('litter1', 42, .40), ('long', 43, .45)):
    e = round_(name, seed, big); x, y, w, h = TILES[name]; mat_of(lambda a, b, e=e: e(a, b) - .04, x, y, w, h, 0, .95); s = place(name, e); loose = place(name, lambda a, b, e=e: e(a, b) + .28)
    strew(9000, s); strew(4500, loose); sprays(9, s); bits(9, s); bits(3, loose, (.10, .22)); bark(7, s)
    tuft = lambda a, b, e=e, seed=seed: np.minimum(e(a, b), rough(a * 3, b * 3, seed + 9) - .55); carpet(1500, place(name, tuft), lambda *p: .006)
x0, y0, _, _ = TILES['ring']; top = lambda px: .30 + .10 * rough(px, px * 0 + .3, 61); low = lambda px: .10 + .05 * rough(px, px * 0 + .8, 62)
band = lambda a, b: np.minimum(b - y0 - low(a), top(a) - (b - y0)); s = place('ring', band)
mat_of(lambda a, b: band(a, b) - .01, x0, y0, 2, .5, 0, .85); strew(15000, s); strew(5000, place('ring', lambda a, b: band(a, b) + .06)); sprays(10, lambda: s(.03)); bits(9, lambda: s(.02), (.08, .20)); bark(10, s)
green = lambda a, b: np.minimum(band(a, b), .35 * rough(a, b * 1.3, 63) + (b - y0 - .20)); carpet(9000, place('ring', green), lambda *p: .012, lean=1.0)
x, y, w, h = TILES['bark']; soil_bark = Heap(); soil_bark.v.append(QUAD * V(w, h, 1) + V(x, y, .02)); soil_bark.uv.append(QUAD[:, :2]); soil_bark.tone.append(np.ones(6))

def material(name, picture, cut=None, colour=None, grade=(1, 1, 1), grey=False):
    m = bpy.data.materials.new(name); m.use_nodes = True; t = m.node_tree; t.nodes.clear(); N, L = t.nodes.new, t.links.new
    end, mix, clear, tone = N('ShaderNodeOutputMaterial'), N('ShaderNodeMixShader'), N('ShaderNodeBsdfTransparent'), N('ShaderNodeVertexColor'); tone.layer_name = 'tone'; mix.inputs[0].default_value = 1
    shade, tint = N('ShaderNodeVectorMath'), N('ShaderNodeVectorMath'); shade.operation = tint.operation = 'MULTIPLY'; tint.inputs[1].default_value = grade; L(tone.outputs[0], shade.inputs[1]); L(tint.outputs[0], shade.inputs[0])
    if colour: tint.inputs[0].default_value = colour
    else:
        pic = N('ShaderNodeTexImage'); pic.image = bpy.data.images.load(picture); one = N('ShaderNodeRGBToBW'); L(pic.outputs[0], one.inputs[0]); L((one if grey else pic).outputs[0], tint.inputs[0])
        if cut == 'own': L(pic.outputs[1], mix.inputs[0])
        elif cut: c = N('ShaderNodeTexImage'); c.image = bpy.data.images.load(cut); c.image.colorspace_settings.name = 'Non-Color'; L(c.outputs[0], mix.inputs[0])
    bare, lit, facing = N('ShaderNodeEmission'), N('ShaderNodeBsdfDiffuse'), N('ShaderNodeEmission'); L(shade.outputs[0], bare.inputs[0]); lit.inputs[0].default_value = (.5, .5, .5, 1)
    sep, flip, com, half = N('ShaderNodeSeparateXYZ'), N('ShaderNodeMath'), N('ShaderNodeCombineXYZ'), N('ShaderNodeVectorMath'); flip.operation = 'ABSOLUTE'; half.operation = 'MULTIPLY_ADD'; half.inputs[1].default_value = half.inputs[2].default_value = (.5, .5, .5)
    L(N('ShaderNodeNewGeometry').outputs['Normal'], sep.inputs[0]); L(sep.outputs[2], flip.inputs[0]); L(sep.outputs[0], com.inputs[0]); L(sep.outputs[1], com.inputs[1]); L(flip.outputs[0], com.inputs[2]); L(com.outputs[0], half.inputs[0]); L(half.outputs[0], facing.inputs[0])
    L(clear.outputs[0], mix.inputs[1]); L(mix.outputs[0], end.inputs[0]); return m, mix, {'bare': bare, 'lit': lit, 'facing': facing}
P = lambda model, end: f'{src}/{model}/textures/{model}_{end}'
mats = [material('moss', P('moss_01', 'diff_2k.jpg'), P('moss_01', 'alpha_2k.png'), grade=(1, 1.02, .8)), material('wood', P('dry_branches_medium_01', 'diff_2k.jpg')), material('flake', P('bark_debris_01', 'diff_2k.jpg'), grade=(.9, .8, .75)),
        material('soil', art + '/Ground/forest_d.jpg'), material('needle', None, colour=(.066, .038, .021)), material('spray', art + '/Trees/spruce_d.png', 'own', grade=(1.35, .74, .40), grey=True), material('bark', P('dry_branches_medium_01', 'diff_2k.jpg'))]
for h_, (m, _, _) in zip((moss, wood, flake, soil, needle, spray, soil_bark), mats): h_.make(m.name, m)

scene.render.engine = 'CYCLES'; c = scene.cycles; c.samples = 64; c.transparent_max_bounces = 48; c.max_bounces = 2; c.use_denoising = False; c.pixel_filter_type = 'GAUSSIAN'; c.filter_width = 1.2
try: p = bpy.context.preferences.addons['cycles'].preferences; p.compute_device_type = 'METAL'; p.get_devices(); [setattr(d, 'use', True) for d in p.devices]; c.device = 'GPU'
except Exception as e: print('no GPU', e)
scene.world = bpy.data.worlds.new('w'); scene.world.use_nodes = True; scene.render.film_transparent = True; scene.view_settings.view_transform = 'Raw'
s_ = scene.render.image_settings; s_.file_format = 'OPEN_EXR'; s_.color_mode = 'RGBA'; s_.color_depth = '32'; scene.render.resolution_x = scene.render.resolution_y = SIZE
cam = bpy.data.objects.new('cam', bpy.data.cameras.new('cam')); scene.collection.objects.link(cam); scene.camera = cam; cam.data.type = 'ORTHO'; cam.data.ortho_scale = METRES; cam.location = (METRES / 2, METRES / 2, 3)
def shot(what):
    for m, mix, ends in mats: m.node_tree.links.new(ends[what].outputs[0], mix.inputs[2])
    scene.render.filepath = f'{bpy.app.tempdir}{what}.exr'; bpy.ops.render.render(write_still=True); i = bpy.data.images.load(scene.render.filepath); a = np.empty(len(i.pixels), np.float32); i.pixels.foreach_get(a); a = a.reshape(SIZE, SIZE, 4); a[..., :3] /= np.maximum(a[..., 3:], 1e-4); return a
bare, lit, facing = shot('bare'), shot('lit'), shot('facing'); seen = bare[..., 3] > .4; light = lit[..., :3].mean(-1); light = np.clip(light / light[seen].mean(), .25, 1.6); light[:int(SIZE * .25), int(SIZE * .75):] = 1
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
def foot():
    """A low heap against a trunk of 1 m across at the ground, closed over its middle: trunks lean, and a ring stood off them. GroundCover scales it."""
    got = []; way = [(1.25, -.05), (.95, .02), (.68, .08), (.42, .15), (.12, .19)]
    for around, rows in ((20, (0, 1, 2, 3, 4)), (12, (0, 2, 4)), (8, (0, 3))):
        def at(s, t): r, z = [np.interp(t * 4, range(5), [q[k] for q in way]) for k in (0, 1)]; a = -s * math.tau; r = r * (1 + .10 * math.sin(3 * a + 1) * (1 - t) + .05 * math.sin(7 * a)); return V(math.cos(a) * r, math.sin(a) * r, z)
        p = Piece(); u = tile('ring'); p.sheet(at, line(around), [q / 4 for q in rows], lambda s, t: (s * 1.0, u(0, .06 + t * .90)[1]), up=lambda s, t: (math.cos(s * math.tau) * (.3 + .9 * t), -math.sin(s * math.tau) * (.3 + .9 * t), 1.1 - .6 * t)); got.append(p)
    return got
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
                for l in g.loop_indices: i = done.loops[l].vertex_index; q = done.vertices[i]; p.v.append(np.array(m @ (q.co - Vector((0, 0, low + .02)))) + V(*at, 0)); p.n.append(np.array(m @ q.normal)); p.uv.append(((x + w * (u[l].uv[0] % 1)) / METRES, (y + h * (u[l].uv[1] % 1)) / METRES))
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
    for g, n in zip(got, (3, 2, 1)):
        for i in range(n): a = i * math.pi / n; d = V(math.cos(a), math.sin(a), 0); g.sheet(lambda u, v, d=d: stem(high * (.35 + .72 * u)) + d * high * .34 * (v - .5), line(1), line(1), lambda u, v: (.5 + .25 * u, .25 * v), lambda u, v: (0, 0, 1))
    return got
UP = V(0, 0, 1)
PIECES = {'foot_0': (foot(), 'floor'), 'moss_0': (flat('moss0', .10, (6, 3, 2), rim=-.03), 'floor'), 'moss_1': (flat('moss1', .07, (6, 3, 2), rim=-.03), 'floor'), 'litter_0': (flat('litter0', .02, (4, 2, 1), .008), 'floor'), 'litter_1': (flat('litter1', .02, (4, 2, 1), .008), 'floor'), 'litter_2': (flat('long', .02, (4, 2, 1), .008), 'floor'),
          'branch_0': (branch([(0, ((0, 0), .3))], (360, 150, 60)), 'floor'), 'branch_1': (branch([(1, ((0, 0), 0)), (2, ((.25, .1), 1.1))], (420, 180, 70)), 'floor'), 'seedling_0': (seedling(3, .8), 'seedling')}
show = {}
for name, (lods, skin) in PIECES.items():
    obs = [p.make(f'{name}_LOD{i}', skin) for i, p in enumerate(lods)]; print('FLOOR', name, [sum(len(f) - 2 for f in p.f) for p in lods], [round(d, 2) for d in obs[0].dimensions]); bpy.ops.object.select_all(action='DESELECT'); [o.select_set(True) for o in obs]
    bpy.ops.export_scene.fbx(filepath=f'{out}/{name}.fbx', use_selection=True, object_types={'MESH'}, bake_space_transform=True, apply_scale_options='FBX_SCALE_UNITS', mesh_smooth_type='OFF', add_leaf_bones=False); show[name] = obs
print('FLOOR DONE')
