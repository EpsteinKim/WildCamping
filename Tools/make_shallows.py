"""Blender: reeds, sedge, water lilies and pondweed with LODs, and the one picture they share.
Sources: Foliage001, Foliage002 and LeafSet022 of ambientcg.com (CC0, 2K-JPG), each unpacked in a folder of its name.
blender --factory-startup -b -P Tools/make_shallows.py -- <folder with the sources> Assets/Art/Shallows"""
import bpy, sys, os, math
import numpy as np
from mathutils import Vector

src, out = (os.path.abspath(p) for p in sys.argv[sys.argv.index('--') + 1:][:2])
os.makedirs(out, exist_ok=True)
for o in list(bpy.data.objects): bpy.data.objects.remove(o)
N = 2048
colour, normal = np.zeros((N, N, 4), np.float32), np.tile(np.array([.5, .5, 1, 1], np.float32), (N, N, 1))
cells = {}  # name -> u0, v0, u1, v1, rows from the bottom

def picture(path):
    i = bpy.data.images.load(path); w, h = i.size
    a = np.empty(w * h * 4, np.float32); i.pixels.foreach_get(a)
    return a.reshape(h, w, 4)

def sheet(name):
    p = f'{src}/{name}/{name}_2K-JPG_'
    c = picture(p + 'Color.jpg'); c[..., 3] = picture(p + 'Opacity.jpg')[..., 0]
    return c, picture(p + 'NormalGL.jpg')

def sample(a, y, x):
    y0, x0 = np.clip(np.floor(y).astype(int), 0, a.shape[0] - 2), np.clip(np.floor(x).astype(int), 0, a.shape[1] - 2)
    v, u = np.clip(y - y0, 0, 1)[..., None], np.clip(x - x0, 0, 1)[..., None]
    return (a[y0, x0] * (1 - u) + a[y0, x0 + 1] * u) * (1 - v) + (a[y0 + 1, x0] * (1 - u) + a[y0 + 1, x0 + 1] * u) * v

def bleed(c):
    """Spreads the leaf's own colour under the cut-away part, or every edge gets a pale rim."""
    c = c.copy(); w = (c[..., 3] > .6).astype(np.float32); rgb = c[..., :3] * w[..., None]
    total, weight = rgb.copy(), w.copy()
    for k in range(40):
        for axis in (0, 1):
            total = total + np.roll(total, 1, axis) + np.roll(total, -1, axis); weight = weight + np.roll(weight, 1, axis) + np.roll(weight, -1, axis)
        s = max(weight.max(), 1); total /= s; weight /= s
        new = (w == 0) & (weight > 1e-8)
        c[new, :3] = total[new] / weight[new][:, None]
        total, weight, w = c[..., :3] * ((w > 0) | new)[..., None], ((w > 0) | new).astype(np.float32), ((w > 0) | new).astype(np.float32)
    return c

def put(name, x, y, c, n=None, inset=2):
    h, w = c.shape[:2]
    colour[y:y + h, x:x + w] = bleed(c)
    if n is not None: normal[y:y + h, x:x + w] = n; normal[y:y + h, x:x + w, 3] = 1
    cells[name] = ((x + inset) / N, (y + inset) / N, (x + w - inset) / N, (y + h - inset) / N)

# Blades, straightened: row by row from edge to edge.
c, n = sheet('Foliage001')
for k, (x0, x1, y0, y1) in enumerate(((72, 192, 188, 1850), (304, 376, 188, 1925), (1488, 1600, 188, 1820), (1664, 1960, 190, 1790))):
    H, W = 1024, 96
    rows, left, right = np.linspace(y0, y1, H), np.zeros(H), np.zeros(H)
    for j, y in enumerate(rows):
        on = np.nonzero(c[int(y), x0 - 8:x1 + 8, 3] > .5)[0]
        left[j], right[j] = (x0 - 8 + on[0], x0 - 8 + on[-1]) if len(on) else (left[j - 1], right[j - 1])
    middle, half = (left + right) / 2, (right - left) / 2
    soft = np.ones(25) / 25
    middle = np.convolve(np.pad(middle, 12, 'edge'), soft, 'valid'); widest = np.percentile(half, 95) * 1.12
    u = np.linspace(-1, 1, W)
    yy, xx = np.repeat(rows[:, None], W, 1), middle[:, None] + u[None] * widest
    p = sample(c, yy, xx); t = np.linspace(0, 1, H)[:, None]; edge = np.abs(u)[None]  # late in summer the tips dry out, from the point and the rims inwards
    dry = np.clip((t + .10 * edge + .03 * np.sin(t * 90 + k) - (.80, .70, .86, 2)[k]) / .14, 0, 1)[..., None]
    p[..., :3] = p[..., :3] * (1 - dry) + p[..., :3].mean(-1, keepdims=True) * np.array([1.45, 1.12, .68]) * dry
    put(f'blade{k}', 8 + k * 112, 8, p, sample(n, yy, xx))
# Plumes of reed, fuller and browner than the grass they come from.
c, n = sheet('Foliage002')
for k, (x0, x1) in enumerate(((760, 936), (1184, 1488))):
    part = c[760:1840, x0:x1]; h, w = 512, 160
    yy, xx = np.meshgrid(np.linspace(0, part.shape[0] - 1, h), np.linspace(0, part.shape[1] - 1, w), indexing='ij')
    p = sample(part, yy, xx); p[..., 3] = np.clip(np.maximum.reduce([np.roll(p[..., 3], s, 1) for s in (-1, 0, 1)]) * 1.25, 0, 1)
    p[..., :3] = p[..., :3].mean(-1, keepdims=True) * np.array([1.02, .82, .68])
    put(f'plume{k}', 470 + k * 176, 8, p)
# Floating leaves of pondweed.
c, n = sheet('LeafSet022')
for k, (x0, x1, y0, y1) in enumerate(((840, 1208, 72, 952), (832, 1208, 1096, 1976), (1464, 1848, 96, 976))):
    yy, xx = np.meshgrid(np.linspace(y0, y1, 448), np.linspace(x0 - 8, x1 + 8, 200), indexing='ij')
    p = sample(c, yy, xx); p[..., :3] *= np.array([.55, .55, .36]) if k else np.array([.62, .5, .3])  # in the sun they outshone the lilies
    put(f'oval{k}', 830 + k * 216, 8, p, sample(n, yy, xx))
# Stem: ribs along it and a darker ring at every joint.
v, u = np.meshgrid(np.linspace(0, 1, 1024), np.linspace(-1, 1, 32), indexing='ij')
rng = np.random.default_rng(4)
joint = np.exp(-((v * 6 % 1 - .5) / .02) ** 2)
grain = rng.normal(0, .05, 32)[None] + np.convolve(rng.normal(0, .2, 1024), np.ones(30) / 30, 'same')[:, None]
base = np.stack([.42 - .08 * v, .43 - .03 * v, .2 - .03 * v], -1) * (1 + grain)[..., None] * (1 - .4 * joint)[..., None]
put('stem', 1500, 8, np.dstack([base, np.ones_like(v)]).astype(np.float32))

put('dead', 1560 + 136, 8, np.dstack([base.mean(-1, keepdims=True) * np.array([1.75, 1.42, .95]), np.ones_like(v)]).astype(np.float32))
put('stalk', 1536, 8, np.dstack([base[:, :16] * np.array([.3, .27, .25]), np.ones_like(v[:, :16])]).astype(np.float32))

# Lily pads: wavy rim, a notch to the middle, veins that fork on the way out, rust and bites of beetles.
def noise(shape, cells_, seed):
    r = np.random.default_rng(seed); g = r.random((cells_ + 2, cells_ + 2)).astype(np.float32)[..., None]
    y, x = np.meshgrid(np.linspace(0, cells_, shape), np.linspace(0, cells_, shape), indexing='ij')
    return sample(g, y, x)[..., 0]
for k in range(3):
    S = 640; y, x = np.meshgrid(np.linspace(-1, 1, S), np.linspace(-1, 1, S), indexing='ij')
    r, a = np.hypot(x, y), np.arctan2(x, y)  # the notch opens towards +y
    cloudy = noise(S, 5, 10 + k) * .6 + noise(S, 17, 20 + k) * .4; fine = noise(S, 90, 30 + k)
    rim = .95 + .012 * np.sin(a * 7 + k) + .008 * np.sin(a * 13 + 2 * k)
    notch = np.abs(a) > .10 + .16 * np.clip(r - .05, 0, 1) + .03 * np.sin(r * 9)
    b = a * 11 / math.pi; near = np.abs(b - np.round(b)) * math.pi / 11 * r
    fork = np.abs(np.abs(b - np.round(b)) - np.clip(r - .45, 0, 1) * .55) * math.pi / 11 * r
    vein = np.maximum(np.exp(-(near / .006) ** 2) * np.clip(1.1 - r, 0, 1), np.exp(-(fork / .005) ** 2) * (r > .45) * .6)
    green = np.array([[.23, .33, .09], [.18, .29, .08], [.36, .33, .11]][k])
    p = green[None, None] * (.75 + .5 * cloudy + .18 * (fine - .5))[..., None]
    p = p * (1 + .35 * vein[..., None]) + vein[..., None] * np.array([.03, .035, .01])
    red = np.clip((r - .8) / .16, 0, 1) * (.35 + .5 * cloudy) + np.clip((noise(S, 24, 40 + k) - .8) / .08, 0, 1) * .7
    p = p * (1 - red[..., None]) + np.array([.3, .14, .06]) * red[..., None]
    bites = (noise(S, 13, 50 + k) > .93) & (r > .5)
    relief = cloudy * 3 + vein * .8; gy, gx = np.gradient(relief); m = np.dstack([-gx * 4, -gy * 4, np.ones_like(gx)]); m /= np.linalg.norm(m, axis=-1, keepdims=True)
    put(f'pad{k}', 8 + k * 656, 1060, np.dstack([p, (r < rim) & notch & ~bites]).astype(np.float32), np.dstack([m * .5 + .5, np.ones_like(r)]).astype(np.float32), 0)
# Petal, white with a green foot.
v, u = np.meshgrid(np.linspace(0, 1, 256), np.linspace(-1, 1, 128), indexing='ij')
wide = np.sin(np.clip(v, 0, 1) ** .75 * math.pi) ** .6 * .9 + .03
p = np.stack([.86 - .25 * (1 - v) ** 6, .86 - .1 * (1 - v) ** 6, .8 - .4 * (1 - v) ** 4], -1) * (.94 + .06 * np.cos(u * 14))[..., None]
put('petal', 1560, 8, np.dstack([p, np.abs(u) < wide]).astype(np.float32))

def save(name, a, fmt):
    j = bpy.data.images.new('o', a.shape[1], a.shape[0], alpha=True); j.pixels.foreach_set(np.clip(a, 0, 1).astype(np.float32).ravel())
    j.file_format = fmt; j.filepath_raw = f'{out}/{name}'; j.save(quality=93) if fmt == 'JPEG' else j.save()
save('shallows_d.png', colour, 'PNG'); save('shallows_n.jpg', normal, 'JPEG')

# ------------------------------------------------------------ models; z is up here

class Mesh:
    def __init__(self): self.points, self.faces, self.uv, self.roots, self.normals = [], [], [], [], []
    def strip(self, spine, across, cell, root, v0=0, v1=1, lift=.35):
        """A ribbon along `spine`; `across` is half its width as a vector at every point."""
        u0, w0, u1, w1 = cells[cell]; first = len(self.points)
        for i, (p, a) in enumerate(zip(spine, across)):
            t = i / (len(spine) - 1); d = spine[min(i + 1, len(spine) - 1)] - spine[max(i - 1, 0)]
            m = Vector(a).cross(d); m = (m.normalized() if m.length else Vector((0, 0, 1)))
            if m.z < 0: m = -m
            m = (m * (1 - lift) + Vector((0, 0, lift))).normalized()
            for s, u in ((-1, u0), (1, u1)):
                self.points.append(p + a * s); self.uv.append((u, w0 + (w1 - w0) * (v0 + (v1 - v0) * t))); self.roots.append(root); self.normals.append(m)
        for i in range(len(spine) - 1):
            k = first + i * 2; self.faces += [(k, k + 1, k + 3), (k, k + 3, k + 2)]
    def make(self, name):
        m = bpy.data.meshes.new(name); m.from_pydata(self.points, [], self.faces)
        a, b = m.uv_layers.new(name='UVMap'), m.uv_layers.new(name='Root')
        for l in m.loops: a.data[l.index].uv = self.uv[l.vertex_index]; b.data[l.index].uv = self.roots[l.vertex_index]
        m.materials.append(bpy.data.materials.get('shallows') or bpy.data.materials.new('shallows'))
        for p in m.polygons: p.use_smooth = True
        m.normals_split_custom_set_from_vertices(self.normals)
        o = bpy.data.objects.new(name, m); bpy.context.scene.collection.objects.link(o); return o

def flat(a): return Vector((math.cos(a), math.sin(a), 0))
# Blender's x, y, z becomes Unity's -x, z, y on the way through FBX.
def root_of(p): return (-p[0], -p[1])

def curve(start, way, length, rise, droop, steps):
    """A leaf that leaves at `rise` radians and bends over by `droop`."""
    pts, p = [start.copy()], start.copy()
    for i in range(steps):
        e = rise - droop * ((i + .5) / steps) ** 1.4; p = p + (way * math.cos(e) + Vector((0, 0, math.sin(e)))) * (length / steps); pts.append(p.copy())
    return pts

def reed(seed, level):
    r = np.random.default_rng(seed); m = Mesh(); count = (13, 8)[level]; grow = (1, 1.45)[level]
    for s in range(13):
        a, d = r.uniform(0, 6.28), .42 * math.sqrt(r.random()); at = flat(a) * d; high = r.uniform(1.75, 2.7); lean = flat(r.normal(1, .9)) * r.uniform(.05, .42)  # most of a clump leans one way, as the wind left it
        old, plume, turn, seeds = r.random() < .32, r.random() < .6, r.uniform(0, 6.28), r.random((9, 5)); snapped = r.uniform(.4, .7) if old and r.random() < .55 else 2; fall = flat(r.uniform(0, 6.28))
        if old: high *= .85
        if s >= count: continue
        def on(t):  # last year's stalks, some of them broken, the top hanging
            b = min(t, snapped); p = at + lean * b * b * high / 2 + Vector((0, 0, high * b)); return p if t <= snapped else p + (fall * .8 + Vector((0, 0, -.45))) * high * (t - snapped)
        root = root_of(at); ts = sorted({*np.linspace(0, 1, (6, 3)[level]), *([snapped] if snapped < 1 else [])}); spine = [on(t) for t in ts]
        for side in ((0, 1.57) if level == 0 else (turn,)):
            m.strip(spine, [flat(turn + side) * (.0048 * (1 - .6 * i / len(spine)) * grow) for i in range(len(spine))], 'dead' if old else 'stem', root)
        for k in range(8):
            q = seeds[k]; t = .3 + .66 * (k + q[0] * .5) / 8
            if level and k % 2: continue
            way = flat(turn + (k % 2) * math.pi + (q[1] - .5) * 1.1); start = on(t); length = (.34 + .22 * q[2]) * (1.15 - .5 * abs(t - .6))
            dead = old or (k < 2 and q[3] < .6); pts = curve(start, way, length, .95 if not dead else .2, .9 + q[4] * .9, (5, 2)[level])
            side = Vector((-way.y, way.x, 0)); w = (.013 + .006 * q[3]) * grow * (1.3 if level else 1)
            m.strip(pts, [side * w * (.35 if i == 0 else 1) for i in range(len(pts))], 'blade3' if dead else f'blade{int(q[2] * 2.99)}', root, .08)
        if plume:
            top = spine[-1]; way = flat(seeds[8][0] * 6.28); pts = curve(top - Vector((0, 0, .04)), way, .24 + .1 * seeds[8][1], 1.45, .9, (3, 2)[level])
            for side in ((0, 1.57) if level == 0 else (0,)):
                b = flat(seeds[8][0] * 6.28 + 1.57 + side * .8); m.strip(pts, [b * .03 * grow] * len(pts), f'plume{s % 2}', root)
    return m

def sedge(seed, level):
    r = np.random.default_rng(seed); m = Mesh(); keep = (64, 26, 10)[level]; grow = (1, 1.6, 3)[level]
    for s in range(64):
        a, q = r.uniform(0, 6.28), r.random(5)
        if s >= keep: continue
        way = flat(a); at = flat(a + (q[4] - .5)) * (.11 * math.sqrt(q[0])); length = .45 + .5 * q[1]
        pts = curve(at, way, length, 1.5 - .35 * q[2], .8 + 1.2 * q[3], (5, 3, 2)[level]); side = Vector((-way.y, way.x, 0))
        m.strip(pts, [side * .0052 * grow] * len(pts), 'blade3' if q[4] < .3 else f'blade{s % 3}', root_of(at * .5))
    return m

def disc(m, centre, size, turn, cell, tilt, rings, parts, high=0., wide=1., cup=.0):
    u0, v0, u1, v1 = cells[cell]; first = len(m.points); root = root_of(centre); t = Vector((math.cos(tilt[0]), math.sin(tilt[0]), 0)) * tilt[1]
    for j in range(rings + 1):
        for i in range(parts):
            a = i * 2 * math.pi / parts; k = j / rings * (1.03 if j == rings else 1); x, y = math.sin(a) * k, math.cos(a) * k
            p = Vector((x * size * wide * math.cos(turn) - y * size * math.sin(turn), x * size * wide * math.sin(turn) + y * size * math.cos(turn), 0))
            z = high + p.x * t.x + p.y * t.y + cup * size * k ** 4 * (.6 + .4 * math.sin(a * 3 + turn))
            m.points.append(centre + p + Vector((0, 0, z))); m.uv.append((u0 + (u1 - u0) * (.5 + x / 2), v0 + (v1 - v0) * (.5 + y / 2))); m.roots.append(root)
            m.normals.append(Vector((-t.x, -t.y, 1)).normalized())
    for j in range(rings):
        for i in range(parts):
            a, b, e, f = first + j * parts + i, first + j * parts + (i + 1) % parts, first + (j + 1) * parts + i, first + (j + 1) * parts + (i + 1) % parts
            if j: m.faces.append((a, b, f))
            m.faces.append((a, f, e))

def spread(r, count, reach, gap):
    spots = []
    for _ in range(4000):
        p = r.uniform(-reach, reach, 2); s = r.uniform(.6, 1)
        if np.hypot(*p) < reach and all(np.hypot(*(p - q[:2])) > gap * (s + q[2]) for q in spots): spots.append((*p, s))
        if len(spots) == count: break
    return spots

def lily(seed, level):
    r = np.random.default_rng(seed); m = Mesh()
    for i, (x, y, s) in enumerate(spread(r, 17, .85, .1)):
        q = r.random(5); at = Vector((x, y, 0)); lifted = q[0] < .16
        disc(m, at, .15 * s, q[1] * 6.28, f'pad{(0, 1, 0, 1, 2)[i % 5]}', (q[2] * 6.28, .3 if lifted else .03), (3, 1, 1)[level], (18, 10, 6)[level], .005 + .003 * (i % 3) + (.035 if lifted else 0), cup=.08 * q[3] if level == 0 else 0)
        if level == 0:  # the stalk, seen through clear water
            foot = at * .35 + Vector((0, 0, -.95)); m.strip([foot.lerp(at, t ** 1.6) * 1 + Vector((0, 0, 0)) if t < 1 else at for t in np.linspace(0, 1, 6)], [Vector((.0022, .0022, 0))] * 6, 'stalk', root_of(at))
    if seed % 2 == 0 and level < 2:
        at = Vector((.12, -.08, .035))
        for ring, (n_, e, size) in enumerate(((5, .25, .034), (6, .7, .032), (5, 1.15, .024))):
            if level and ring == 1: continue
            for i in range(n_):
                way = flat(i * 6.28 / n_ + ring * .5); pts = curve(at + way * .004, way, size, e, -.5, (3, 2)[level]); side = Vector((-way.y, way.x, 0))
                m.strip(pts, [side * size * .36] * len(pts), 'petal', root_of(at), lift=.6)
    return m

def pondweed(seed, level):
    r = np.random.default_rng(seed); m = Mesh()
    for i, (x, y, s) in enumerate(spread(r, (30, 30, 15)[level], .85, .045)):
        q = r.random(4); at = Vector((x, y, 0))
        disc(m, at, .06 * s * (1, 1, 1.4)[level], q[0] * 6.28, f'oval{i % 3}', (q[1] * 6.28, .05 + .12 * (q[2] < .15)), (2, 1, 1)[level], (10, 6, 4)[level], .008 + .003 * (i % 3), wide=.45)
    return m

def weed(seed, level):
    """A bunch a metre high that never reaches the air."""
    r = np.random.default_rng(seed); m = Mesh(); keep = (11, 7, 4)[level]
    for s in range(11):
        a, q = r.uniform(0, 6.28), r.random((12, 4))
        if s >= keep: continue
        at = flat(a) * .45 * math.sqrt(q[0][0]); high = .55 + .45 * q[0][1]; lean = flat(q[0][2] * 6.28) * .25; root = root_of(at)
        spine = [at + lean * t * t * high + Vector((0, 0, high * t)) for t in np.linspace(0, 1, 4)]
        m.strip(spine, [flat(a) * .003 * (1, 1.6, 3)[level]] * 4, 'stem', root)
        for k in range((11, 6, 4)[level]):
            t = .15 + .85 * k / (10, 5, 3)[level]; way = flat(k * 2.4 + a); p = at + lean * t * t * high + Vector((0, 0, high * t))
            pts = curve(p, way, (.1 + .05 * q[k][1]) * (1, 1.2, 1.7)[level], .8, .9, (2, 1, 1)[level]); side = Vector((-way.y, way.x, 0))
            m.strip(pts, [side * .016 * (1, 1.3, 2.2)[level]] * len(pts), f'oval{(k + s) % 2}', root)
    return m

def card(name, clump):
    """The clump from two sides as one picture, and crossed cards that show it."""
    scene = bpy.context.scene; scene.render.engine = 'CYCLES'; scene.cycles.samples = 48; scene.cycles.device = 'CPU'
    scene.render.film_transparent = True; scene.render.resolution_x, scene.render.resolution_y = 512, 1024; scene.view_settings.view_transform = 'Standard'
    mat = bpy.data.materials['shallows']; mat.use_nodes = True; nt = mat.node_tree; nt.nodes.clear()
    tex, emit, clear, mix, end, light = (nt.nodes.new('ShaderNode' + k) for k in ('TexImage', 'Emission', 'BsdfTransparent', 'MixShader', 'OutputMaterial', 'AmbientOcclusion'))
    tex.image = bpy.data.images.load(f'{out}/shallows_d.png'); light.inputs['Distance'].default_value = .12
    nt.links.new(tex.outputs['Color'], light.inputs['Color']); nt.links.new(light.outputs['Color'], emit.inputs['Color'])
    nt.links.new(tex.outputs['Alpha'], mix.inputs[0]); nt.links.new(clear.outputs[0], mix.inputs[1]); nt.links.new(emit.outputs[0], mix.inputs[2]); nt.links.new(mix.outputs[0], end.inputs['Surface'])
    cam = bpy.data.objects.new('cam', bpy.data.cameras.new('cam')); scene.collection.objects.link(cam); scene.camera = cam
    cam.data.type = 'ORTHO'; cam.data.ortho_scale = 3; both = np.zeros((1024, 1024, 4), np.float32)
    for o in scene.objects: o.hide_render = o is not clump and o is not cam
    for k in range(2):
        a = k * math.pi / 2; cam.location = (math.sin(a) * 6, -math.cos(a) * 6, 1.5); cam.rotation_euler = (math.pi / 2, 0, a)
        scene.render.filepath = f'{bpy.app.tempdir}/card{k}.png'; bpy.ops.render.render(write_still=True); p = picture(scene.render.filepath)
        p[..., 3] = np.clip(p[..., 3] * 1.7, 0, 1); both[:, k * 512:(k + 1) * 512] = bleed(p)
    save(name + '_card.png', both, 'PNG')
    m = Mesh()
    for k in range(2):
        a = k * math.pi / 2; way = flat(a); cells['card'] = (k / 2 + .004, 0, k / 2 + .496, 1)
        m.strip([Vector((0, 0, z)) for z in (0, 1, 2, 3)], [way * .75] * 4, 'card', (0, 0), lift=.5)
    for o in scene.objects: o.hide_render = False
    return m

def export(name, lods):
    bpy.ops.object.select_all(action='DESELECT')
    for o in lods: o.select_set(True)
    print('PLANT', name, [len(o.data.polygons) for o in lods], [round(d, 2) for d in lods[0].dimensions])
    bpy.ops.export_scene.fbx(filepath=f'{out}/{name}.fbx', use_selection=True, object_types={'MESH'}, bake_space_transform=True, apply_scale_options='FBX_SCALE_UNITS', mesh_smooth_type='OFF', add_leaf_bones=False)

for k in range(2):
    lods = [reed(k + 3, l).make(f'reed_{k}_LOD{l}') for l in range(2)]
    lods.append(card(f'reed_{k}', lods[0]).make(f'reed_{k}_LOD2')); export(f'reed_{k}', lods)
for name, build, seeds in (('sedge', sedge, (1, 2)), ('lily', lily, (2, 5)), ('pondweed', pondweed, (1,)), ('weed', weed, (1, 2))):
    for k, s in enumerate(seeds): export(f'{name}_{k}', [build(s, l).make(f'{name}_{k}_LOD{l}') for l in range(3)])

# One look at all of it.
scene = bpy.context.scene; x = -3.2
for o in scene.objects:
    if o.type == 'MESH': o.hide_render = not o.name.endswith('LOD0'); o.location.x = x if not o.hide_render else 0; x += 0 if o.hide_render else 1.25
scene.camera.location = (1, -9, 2.6); scene.camera.rotation_euler = (1.38, 0, 0); scene.camera.data.ortho_scale = 11
scene.render.resolution_x, scene.render.resolution_y = 1800, 800; scene.render.filepath = sys.argv[-1] if sys.argv[-1].endswith('.png') else f'{bpy.app.tempdir}/look.png'; bpy.ops.render.render(write_still=True)
print('SHALLOWS DONE')
