"""Blender: reeds, sedge, water lilies and pondweed with LODs, and the one picture they share.
Sources: LeafSet022 of ambientcg.com (CC0, 2K-JPG) unpacked in a folder of its name; and in a folder `reeds` three photographs from Wikimedia Commons, CC0:
leaves.jpg (New reeds at Broälven Nature Reserve 2, W.carter), plumes_1.jpg and plumes_2.jpg (20150316Phragmites australis1 and 2, AnRo0002);
and in a folder `lily` flower.jpg (Nymphaea alba (weiße Seerose), public domain), pads2.jpg and pads3.jpg (20170815Nymphaea alba1 and 20170623Nymphaea alba3, AnRo0002, CC0).
blender --factory-startup -b -P Tools/make_shallows.py -- <folder with the sources> Assets/Art/Shallows"""
import bpy, sys, os, math
import numpy as np
from mathutils import Quaternion, Vector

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

# Leaves of reed, straightened out of the photograph: the lower half, from the edge to the midrib, serves for both sides. The blade fills its picture from rim to rim; the mesh tapers.
def along(path, t):
    p = np.array(path, float); d = np.r_[0, np.cumsum(np.hypot(*np.diff(p, axis=0).T))]; d /= d[-1]; return np.interp(t, d, p[:, 0]), np.interp(t, d, p[:, 1])
def soft(a, size, axis): k = np.ones(size) / size; return np.apply_along_axis(lambda r: np.convolve(np.pad(r, size // 2, 'reflect'), k, 'valid'), axis, a)
photo = picture(f'{src}/reeds/leaves.jpg')[::-1]; grey = np.array([.21, .72, .07])
A = [[(150 + 2 * x, 100 + 2 * y) for x, y in side] for side in ([(945, 1052), (900, 1022), (830, 952), (740, 868), (640, 773), (520, 647), (430, 552), (350, 457), (270, 352), (165, 207), (40, 40)], [(940, 1045), (925, 1000), (905, 930), (870, 850), (800, 765), (700, 680), (560, 555), (440, 450), (300, 315), (165, 175), (40, 40)])]
B = [[(900 + 2.197 * x, 1300 + 2.197 * y) for x, y in side] for side in ([(700, 1000), (640, 962), (540, 911), (450, 866), (360, 822), (260, 780)], [(782, 1000), (740, 942), (660, 898), (560, 863), (470, 833), (370, 812), (260, 780)])]
H, half = 1024, 48; t, v = np.linspace(0, 1, H)[:, None], np.linspace(1, 0, half)[None]
def leaf_picture(sides, tone, ends, seed):
    (ax, ay), (bx, by) = (along(side, np.linspace(.04, ends, H)) for side in sides); k = .05 + .45 * (1 - v)  # from just inside the edge to the midrib
    p = sample(photo, ay[:, None] * (1 - k) + by[:, None] * k, ax[:, None] * (1 - k) + bx[:, None] * k)[..., :3]
    lum = p @ grey; veins = lum / soft(soft(lum, 41, 0), 21, 1); veins = np.clip(1 + (veins - 1) * 1.3, .7, 1.4)
    r = np.random.default_rng(seed); r0 = soft(r.normal(0, 1, (H, 1)), 121, 0) * 1.1; both = np.concatenate([veins, veins[:, ::-1] * .985], 1)
    u = np.abs(np.linspace(-1, 1, 2 * half))[None]; rib = np.exp(-(u / .035) ** 2) * (1 - t) ** .5
    c = np.array(tone)[None, None] * (both * (1 + .06 * r0) * (1 - .06 * u) * (.94 + .1 * t))[..., None]
    c = c * (1 - .3 * rib[..., None]) + np.array([.56, .6, .42]) * .3 * rib[..., None]
    dry = np.clip((t - .93 + .05 * u + .04 * r0) / .06, 0, 1)[..., None]; c = c * (1 - dry) + np.array([.55, .47, .33]) * both[..., None] * dry  # only the very point is dry in late summer
    m = np.dstack([np.linspace(-.3, .3, 2 * half)[None] * 0 + np.where(np.linspace(-1, 1, 2 * half) < 0, .2, -.2)[None] * np.ones((H, 1)) - np.gradient(both, axis=1) * 2.5, np.zeros((H, 2 * half)), np.ones((H, 2 * half))]); m /= np.linalg.norm(m, axis=-1, keepdims=True)
    return np.dstack([c, np.ones((H, 2 * half))]).astype(np.float32), np.dstack([m * .5 + .5, np.ones((H, 2 * half))]).astype(np.float32)
def full(name, x, y, c, n=None, rim=8):
    """A picture without holes runs on past its rims, or the gap darkens them from afar."""
    put(name, x - rim, y, np.pad(c, ((0, 0), (rim, rim), (0, 0)), 'edge'), None if n is None else np.pad(n, ((0, 0), (rim, rim), (0, 0)), 'edge'), rim + 1)
    u0, v0, u1, v1 = cells[name]; cells[name] = (u0, y / N, u1, (y + c.shape[0] - 2) / N)
for k, (sides, tone, ends) in enumerate(((A, (.40, .475, .335), .93), (B, (.375, .45, .33), .93), (B, (.45, .515, .31), .9), (A, (.56, .5, .37), .93))):
    full(f'blade{k}', 8 + k * 112, 8, *leaf_picture(sides, tone, ends, k))
# Plumes, cut out of a clear sky. In late summer they are redder and darker than these, which have stood through a winter.
for k, (name, x0, x1, y0, y1) in enumerate((('plumes_1', 1330, 1640, 280, 1010), ('plumes_2', 335, 560, 370, 830))):
    part = picture(f'{src}/reeds/{name}.jpg')[::-1][y0:y1, x0:x1][::-1]; h, w = 512, 160
    yy, xx = np.meshgrid(np.linspace(0, part.shape[0] - 1, h), np.linspace(0, part.shape[1] - 1, w), indexing='ij'); p = sample(part, yy, xx)
    a = np.clip((p[..., 0] - .93 * p[..., 2] - .0) / .14, 0, 1); high, wide = np.meshgrid(np.linspace(0, 1, h), np.linspace(0, 1, w), indexing='ij')
    if k == 0: a = a * (high > .13 * (wide > .28) + (wide - .6) * .5)  # a neighbour's plume looks in below
    p[..., :3] = p[..., :3] * np.array([.8, .79, .74]); p[..., 3] = a; put(f'plume{k}', 470 + k * 176, 8, p)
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

# The living stem: bleached at the foot, where its leaves have fallen, green above, a pale band under every joint.
v, u = np.meshgrid(np.linspace(0, 1, 1024), np.linspace(-1, 1, 32), indexing='ij'); up = np.clip((v - .12) / .33, 0, 1)[..., None]
knot = (v * 11) % 1; band = np.exp(-((knot - .5) / .02) ** 2)[..., None]; pale = np.exp(-((knot - .44) / .035) ** 2)[..., None]
p = (np.array([.58, .52, .38]) * (1 - up) + np.array([.42, .475, .29]) * up) * (1 + grain * .8 - .16 * u ** 2)[..., None]; p = p * (1 - .25 * pale) + np.array([.62, .6, .42]) * .25 * pale
full('culm', 1770, 8, np.dstack([p * (1 - .35 * band), np.ones_like(v)]).astype(np.float32))
p = np.array([.6, .54, .42]) * (1 + grain * 1.4 - .2 * u ** 2)[..., None] * (1 - .3 * band)
full('straw', 1830, 8, np.dstack([p, np.ones_like(v)]).astype(np.float32))
put('dead', 1560 + 136, 8, np.dstack([base.mean(-1, keepdims=True) * np.array([1.75, 1.42, .95]), np.ones_like(v)]).astype(np.float32))
put('stalk', 1536, 8, np.dstack([base[:, :16] * np.array([.3, .27, .25]), np.ones_like(v[:, :16])]).astype(np.float32))

# Leaves of the white water lily, spread out of the photographs from their heart to the rim.
def noise(shape, cells_, seed):
    r = np.random.default_rng(seed); g = r.random((cells_ + 2, cells_ + 2)).astype(np.float32)[..., None]
    y, x = np.meshgrid(np.linspace(0, cells_, shape), np.linspace(0, cells_, shape), indexing='ij')
    return sample(g, y, x)[..., 0]
PADS = (('pads3', 2.7778, (172, 530), [(197, 612), (235, 600), (270, 580), (295, 550), (302, 520), (290, 490), (262, 465), (225, 448), (180, 441), (135, 443), (95, 452), (60, 472), (38, 500), (34, 530), (50, 562), (85, 590), (125, 608), (165, 616), (178, 610)], (.27, .35, .17)),
        ('pads2', 3.3333, (690, 268), [(765, 370), (800, 345), (820, 300), (824, 260), (815, 215), (790, 175), (750, 148), (715, 138), (690, 140), (650, 143), (610, 160), (575, 190), (557, 225), (553, 265), (562, 305), (580, 335), (605, 362), (635, 374), (665, 366)], (.225, .335, .15)))  # the heart, and the rim from one side of the slit to the other
for k in range(3):
    S = 640; y, x = np.meshgrid(np.linspace(-1, 1, S), np.linspace(-1, 1, S), indexing='ij')
    r, a = np.hypot(x, y), np.arctan2(x, y); name, scale, heart, edge, tone = PADS[k % 2]; pic = picture(f'{src}/lily/{name}.jpg')[::-1]  # the slit opens towards +y
    rim = .955 + .010 * np.sin(a * 7 + k) + .007 * np.sin(a * 13 + 2 * k); slit = .035 + .07 * np.clip(r - .05, 0, 1) + .015 * np.sin(r * 9)
    ex, ey = along(edge, np.clip(((a % math.tau) - slit) / (math.tau - 2 * slit), 0, 1)); out_ = np.minimum(r / rim, 1) * .95
    p = sample(pic, (heart[1] + (ey - heart[1]) * out_) * scale, (heart[0] + (ex - heart[0]) * out_) * scale)[..., :3]; lum = p @ grey; broad = soft(soft(lum, 101, 0), 101, 1)
    fine = np.clip(lum / broad, .55, 1.5); tint = p / lum[..., None]; tint = np.clip(tint / tint[r < .9].mean(0), .6, 1.6); p = np.array(tone) * (fine * (broad / broad[r < .9].mean()) ** .3)[..., None] * tint ** .7  # the sun's shine and the sky's go, veins and spots stay
    if k == 2:  # an old leaf, as in old.jpg: yellow, brown from the rim inwards
        cloudy = noise(S, 5, 12) * .6 + noise(S, 17, 22) * .4; gone = np.clip((r + cloudy * .55 - 1.1) / .1, 0, 1)[..., None]; still = np.clip((noise(S, 4, 31) * .6 + noise(S, 11, 32) * .4 - .4) / .3, 0, 1)[..., None]; p = ((np.array([.36, .345, .14]) * (1 - still) + np.array([.27, .31, .13]) * still) * (1 - gone) + np.array([.14, .108, .07]) * gone) * fine[..., None]  # still green in places; one even yellow stood orange on the dark water
    gy, gx = np.gradient(soft(soft(fine, 5, 0), 5, 1) * 3); m = np.dstack([-gx * 4, -gy * 4, np.ones_like(gx)]); m /= np.linalg.norm(m, axis=-1, keepdims=True)
    put(f'pad{k}', 8 + k * 656, 1060, np.dstack([p, (r < rim) & (np.abs(a) > slit)]).astype(np.float32), np.dstack([m * .5 + .5, np.ones_like(r)]).astype(np.float32), 0)
# Petals from rim to rim, as the reed's leaves; the mesh gives them their shape. The sepals of a bud are the same, green. The yellow heart as it is.
pic = picture(f'{src}/lily/flower.jpg')[::-1]
for k, sides in enumerate((([(735, 250), (748, 195), (790, 150), (850, 115), (903, 86)], [(900, 310), (926, 250), (938, 190), (930, 140), (905, 86)]), ([(1000, 508), (1080, 540), (1150, 595), (1190, 650), (1203, 682)], [(950, 692), (1000, 703), (1080, 708), (1150, 702), (1201, 690)]))):
    t, v = np.linspace(0, .97, 256)[:, None], np.linspace(.04, .96, 48)[None]; (ax, ay), (bx, by) = (along([(q[0] * 1.3653, q[1] * 1.3653) for q in side], t) for side in sides)
    p = sample(pic, ay * (1 - v) + by * v, ax * (1 - v) + bx * v)[..., :3]; lum = p @ grey; p = p / lum[..., None] * (.8 * (lum / lum.mean()) ** .6)[..., None]; p = p * (1 - .12 * np.abs(np.linspace(-1, 1, 48))[None, :, None] ** 3)
    full(f'petal{k}', 1568 + k * 64, 8, np.dstack([p, np.ones_like(lum)]).astype(np.float32))
    if k: full('sepal', 1568, 280, np.dstack([p * np.array([.42, .46, .27]), np.ones_like(lum)]).astype(np.float32))
y, x = np.meshgrid(np.linspace(-1, 1, 128), np.linspace(-1, 1, 128), indexing='ij'); p = sample(pic, (500 + y * 132) * 1.3653, (700 + x * 132) * 1.3653); p[..., :3] *= .95; p[..., 3] = np.hypot(x, y) < .97 + .03 * np.sin(np.arctan2(x, y) * 15); put('heart', 1560, 560, p)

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
    def leaf(self, pts, half, cell, root, twist=0., lift=.35, form=((0, .1, .25, .55, .8, 1), (.5, .85, 1, .8, .45, 0))):
        """A leaf along `pts` that is widest a quarter of the way out and ends in a point; `twist` turns it over on its way."""
        u0, v0, u1, v1 = cells[cell]; first, n = len(self.points), len(pts) - 1
        for i, p in enumerate(pts):
            t = i / n; d = (pts[min(i + 1, n)] - pts[max(i - 1, 0)]).normalized(); a = Vector((-d.y, d.x, 0)); a = (a.normalized() if a.length > 1e-4 else Vector((1, 0, 0))); a = Quaternion(d, twist * t) @ a
            m = a.cross(d); m = -m if m.z < 0 else m; m = (m * (1 - lift) + Vector((0, 0, lift))).normalized(); w = half * (np.interp(t, *form) if n > 1 else 1.25)
            for s, u in (((0, (u0 + u1) / 2),) if i == n else ((-1, u0), (1, u1))): self.points.append(p + a * w * s); self.uv.append((u, v0 + (v1 - v0) * t)); self.roots.append(root); self.normals.append(m)
        for i in range(n):
            k = first + i * 2; self.faces += [(k, k + 1, k + 2)] if i == n - 1 else [(k, k + 1, k + 3), (k, k + 3, k + 2)]
    def make(self, name):
        turned = lambda f: (self.points[f[1]] - self.points[f[0]]).cross(self.points[f[2]] - self.points[f[0]]).dot(sum((self.normals[i] for i in f), Vector())) < 0  # the game turns the normal of a face seen from behind: wound the wrong way, leaves were lit from below
        m = bpy.data.meshes.new(name); m.from_pydata(self.points, [], [f[::-1] if turned(f) else f for f in self.faces])
        a, b = m.uv_layers.new(name='UVMap'), m.uv_layers.new(name='Root')
        for l in m.loops: a.data[l.index].uv = self.uv[l.vertex_index]; b.data[l.index].uv = self.roots[l.vertex_index]
        m.materials.append(bpy.data.materials.get('shallows') or bpy.data.materials.new('shallows'))
        for p in m.polygons: p.use_smooth = True
        m.normals_split_custom_set_from_vertices(self.normals)
        o = bpy.data.objects.new(name, m); bpy.context.scene.collection.objects.link(o); return o

def flat(a): return Vector((math.cos(a), math.sin(a), 0))
# Blender's x, y, z becomes Unity's -x, z, y on the way through FBX.
def root_of(p): return (-p[0], -p[1])

def curve(start, way, length, rise, droop, steps, power=1.4):
    """A leaf that leaves at `rise` radians and bends over by `droop`, the later the higher `power`."""
    pts, p = [start.copy()], start.copy()
    for i in range(steps):
        e = rise - droop * ((i + .5) / steps) ** power; p = p + (way * math.cos(e) + Vector((0, 0, math.sin(e)))) * (length / steps); pts.append(p.copy())
    return pts

LEE = 1.  # the side to which the wind has turned the leaves of a whole bed (Shallows.Sow)
def reed(seed, level):
    """Upright stems, bare and bleached below; stiff leaves that stand off at an angle and all turn to the lee; last year's stalks between them."""
    r = np.random.default_rng(seed); m = Mesh(); near = level == 0
    for s in range(15):
        a, d = r.uniform(0, 6.28), .42 * math.sqrt(r.random()); at = flat(a) * d; at = at - flat(LEE) * .12; high = r.uniform(1.8, 2.6) * (.62 if s % 5 == 4 else 1); lean = flat(r.normal(LEE, .6)) * r.uniform(.04, .3); q = r.random((11, 6)); g = r.random(5)
        if s >= (15, 12)[level]: continue
        root = root_of(at); on = lambda t: at + lean * t * t * high / 2 + Vector((0, 0, high * t))
        spine = [on(t) for t in np.linspace(0, 1, (4, 3)[level])]
        for side in ((0, 1.57) if near else (g[0] * 3,)): m.strip(spine, [flat(g[0] * 6 + side) * (.0046, .0056)[level] * (1 - .55 * i / len(spine)) for i in range(len(spine))], 'culm', root)
        count = (10, 9)[level]
        for k in range(count):
            t = .3 + .7 * (k + .6 * q[k][0]) / count; top = max(0, (t - .8) / .2); way = flat(LEE + (1 if k % 2 else -1) * (.45 + .8 * q[k][1]) + (math.pi if q[k][5] < .14 else 0))
            length = (.3 + .2 * q[k][2]) * (1 - .35 * top) * (.75 if t < .45 else 1); broken = q[k][3] < .16; half = .0105 + .0065 * q[k][4]; cell = f'blade{(0, 0, 1, 1, 2)[int(q[k][2] * 4.99)]}'
            pts = curve(on(t), way, length, .85 + .5 * top + .2 * q[k][0], 2.6 if broken else .15 + .8 * q[k][5], (4, 1)[level], 3 if broken else 1.4); m.leaf(pts, half * (1, 1.6)[level], cell, root, (q[k][1] - .5) * 2.4 if near else 0)
        if g[1] < .5 and s % 5 < 4:
            top = on(1); size = .24 + .08 * g[2]; pts = curve(top - Vector((0, 0, .05)), flat(LEE), size, 1.5, 1.1, (3, 1)[level])
            for side in ((.35, -.6) if near else (.35,)):  # the plume hangs from its stalk to one side
                b = flat(LEE + side + g[3] - .5) * size * .2; m.strip([p + b * .72 for p in pts], [b] * len(pts), f'plume{s % 2}', root, lift=.6)
    for s in range(16):
        a, d = r.uniform(0, 6.28), .5 * math.sqrt(r.random()); q = r.random(8); at = flat(a) * d; high = .35 + 1.15 * q[0] ** 1.5; lean = flat(q[1] * 6.28) * (.04 + .22 * q[2])
        if s >= (16, 9)[level]: continue
        for side in ((0, 1.57) if near else (0,)): m.strip([at, at + lean * high + Vector((0, 0, high))], [flat(q[3] * 6 + side) * (.0036, .005)[level]] * 2, 'straw', root_of(at))
        if near and s < 6: m.leaf(curve(at + (lean * high + Vector((0, 0, high))) * (.4 + .5 * q[4]), flat(LEE + (q[5] - .5) * 3), .25 + .15 * q[6], .1, 1.5, 3), .008, 'blade3', root_of(at), q[7] * 2)
    return m

def sedge(seed, level):
    r = np.random.default_rng(seed); m = Mesh(); keep = (64, 26, 10)[level]; grow = (1, 1.6, 3)[level]
    for s in range(64):
        a, q = r.uniform(0, 6.28), r.random(5)
        if s >= keep: continue
        way = flat(a); at = flat(a + (q[4] - .5)) * (.11 * math.sqrt(q[0])); length = .45 + .5 * q[1]
        pts = curve(at, way, length, 1.5 - .35 * q[2], .8 + 1.2 * q[3], (5, 3, 2)[level])
        m.leaf(pts, .0055 * grow, 'blade3' if q[4] < .22 else f'blade{s % 3}', root_of(at * .5))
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

PETAL = (0, .3, .6, .85, 1), (.45, .85, 1, .62, 0)
def lily(seed, level):
    r = np.random.default_rng(seed); m = Mesh()
    for i, (x, y, s) in enumerate(spread(r, 17, .85, .1)):
        q = r.random(5); at = Vector((x, y, 0)); lifted = q[0] < .16
        disc(m, at, .15 * s, q[1] * 6.28, f'pad{2 if i == 7 else i % 2}', (q[2] * 6.28, .14 if lifted else .03), (3, 1, 1)[level], (18, 10, 6)[level], .005 + .003 * (i % 3) + (.018 if lifted else 0), cup=.05 + .06 * q[3] if level == 0 else 0)
        if level == 0:  # the stalk, seen through clear water
            foot = at * .35 + Vector((0, 0, -.95)); m.strip([foot.lerp(at, t ** 1.6) * 1 + Vector((0, 0, 0)) if t < 1 else at for t in np.linspace(0, 1, 6)], [Vector((.0022, .0022, 0))] * 6, 'stalk', root_of(at))
    if level == 2: return m
    if seed % 2 == 0:  # open: three rings of pointed petals about a yellow heart, 13 cm across, flat on the water
        at = Vector((.12, -.08, .018))
        for ring, (n_, e, size) in enumerate(((8, .1, .066), (7, .5, .058), (5, .9, .046)) if level == 0 else ((7, .15, .066), (5, .7, .054))):
            for i in range(n_):
                q = r.random(3); way = flat((i + .25 * q[0]) * 6.28 / n_ + ring * .5); long = size * (.9 + .2 * q[1])
                m.leaf(curve(at + way * .006 + Vector((0, 0, ring * .003)), way, long, e + .15 * q[2], -.45, (3, 2)[level]), long * .24, f'petal{i % 2}', root_of(at), lift=.6, form=PETAL)
        disc(m, at + Vector((0, 0, .012)), .017, 0, 'heart', (0, 0), 1, (8, 4)[level], cup=.35)
    else:  # still shut
        at = Vector((-.1, .16, -.005)); lean = flat(2.) * .012
        for i in range(4): way = flat(i * 1.57 + .3); m.leaf([at + way * w + lean * z * 12 + Vector((0, 0, z)) for w, z in (((.004, 0), (.017, .022), (.013, .045), (.001, .068)) if level == 0 else ((.004, 0), (.016, .03), (.001, .068)))], .0155, 'sepal', root_of(at), lift=.2, form=PETAL)
        if level == 0: [m.leaf([at + flat(i * 2.1) * w + lean * z * 12 + Vector((0, 0, z)) for w, z in ((.004, .01), (.012, .04), (.001, .073))], .012, 'petal0', root_of(at), lift=.2, form=PETAL) for i in range(3)]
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
