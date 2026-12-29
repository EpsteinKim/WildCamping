"""Blender: what a day in wind and smoke does to the pictures of the fish (Drying, DryFish.Skin): their own, dulled to leather and amber, and their own relief with the skin drawn into folds along the body.
Tools/blender.sh --factory-startup -b -P Tools/make_dryfish.py -- Assets/Art/Fish [look <folder>]
After photographs of dried roach, capelin and bream and of cod on a pole: a dark back, dull silver and amber in patches, the red gone, clouded dark eyes, long folds. Every fish lies otherwise in its picture, so the folds are laid by the place on the body."""
import sys, os, re
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), 'camp'))
import kit
from kit import *
args = sys.argv[sys.argv.index('--') + 1:]
art = kit.out = os.path.abspath(args[0]); N = 512
NAMES = sorted(f[:-7] for f in os.listdir(art) if f.endswith('.prefab'))
def small(name):
    a = picture(f'{art}/{name}'); a = a.reshape(a.shape[0], a.shape[1], -1); k = a.shape[0] // N; return a[:N * k, :N * k].reshape(N, k, N, k, -1).mean((1, 3))
v, u = (np.mgrid[0:N, 0:N] + .5) / N
eyes = ease(.925, .94, u) * ease(.165, .15, v)
rng = np.random.default_rng(12); m = lambda *r: noise(rng, (N, N), *r)
long = 2.4 * m(34, 4.5) + m(26, 2.2) + .4 * m(9, 3); patch = ease(-.6, 2.2, m(11, 5) + .5 * m(4, 2) + .3 * m(1, 1))
def leather(c, fin):
    """Shades drawn together, colours towards amber: what was white is parchment, what was dark stays dark."""
    L = (c @ np.array((.3, .55, .15))); t = np.clip(L, 0, 1) ** 1.15; t = .2 + .75 * t if fin else t
    amber = np.stack([np.interp(t, (0, .25, .6, 1), k) for k in ((.06, .24, .50, .62), (.053, .215, .455, .56), (.046, .17, .355, .44))], -1)
    c = mix(amber * ((1.3, 1.2, .8) if fin else (1., 1, 1)), c * ((.82, .82, .82) if fin else (.84, .79, .68)), np.full(L.shape, .3 if fin else .45))
    if not fin: c = mix(c, c * (.72, .6, .46), patch * .75); c = mix(c, c * .3 + .03, eyes)
    return np.clip(c, 0, 1)
def body(name):
    """The second model, one long: places (across, up, along from the snout), and its triangles with their places in the picture."""
    before = set(bpy.data.objects); bpy.ops.import_scene.fbx(filepath=f'{art}/{name}.fbx'); new = [o for o in bpy.data.objects if o not in before]
    o = sorted((o for o in new if o.type == 'MESH'), key=lambda o: o.name)[1]; p = np.array([tuple(o.matrix_world @ w.co) for w in o.data.vertices]); s = p[:, 1] if p[:, 1].max() > .5 else -p[:, 1]
    o.data.calc_loop_triangles(); uv = np.array([tuple(q.uv) for q in o.data.uv_layers[0].data]); fins = [k for k, q in enumerate(o.data.materials) if 'fin' in q.name]
    return new, o, np.stack([p[:, 0], p[:, 2], s], 1), [(uv[list(t.loops)], list(t.vertices)) for t in o.data.loop_triangles if t.material_index not in fins]
def folds(at, triangles):
    """Height of the folds, by the place on the body each texel shows."""
    place = np.zeros((N, N, 3)); there = np.zeros((N, N), bool)
    for q, k in triangles:
        a, b, c = q * N - .5; det = (b[0] - a[0]) * (c[1] - a[1]) - (c[0] - a[0]) * (b[1] - a[1])
        if abs(det) < 1e-9: continue
        lo, hi = np.maximum(np.floor(np.min((a, b, c), 0)).astype(int), 0), np.minimum(np.ceil(np.max((a, b, c), 0)).astype(int), N - 1)
        Y, X = np.mgrid[lo[1]:hi[1] + 1, lo[0]:hi[0] + 1]; g = ((X - a[0]) * (c[1] - a[1]) - (c[0] - a[0]) * (Y - a[1])) / det; h = ((b[0] - a[0]) * (Y - a[1]) - (X - a[0]) * (b[1] - a[1])) / det
        on = (g >= -.01) & (h >= -.01) & (g + h <= 1.01); place[Y[on], X[on]] = (1 - g - h)[on][:, None] * at[k[0]] + g[on][:, None] * at[k[1]] + h[on][:, None] * at[k[2]]; there[Y[on], X[on]] = True
    x, y, s = place[..., 0], place[..., 1], place[..., 2]; r, c = s * N, y * N * 1.1 + np.where(x > 0, 190, 0); i, j = np.floor(r).astype(int), np.floor(c).astype(int); r, c = r - i, c - j; L = lambda a, b: long[a % N, b % N]
    h = (L(i, j) * (1 - r) + L(i + 1, j) * r) * (1 - c) + (L(i, j + 1) * (1 - r) + L(i + 1, j + 1) * r) * c
    h = h * ease(.08, .22, s) * ease(.99, .85, s) * np.where(y < 0, 1.15, .8) * .17; inside = there.copy()
    for ax in (0, 1):
        for d in (1, -1): inside &= np.roll(there, d, ax)
    return mix(np.broadcast_to((.5, .5, 1), (N, N, 3)), bumps(h, (.5, .5)), inside * 1.)
clean(); made = {}
for name in NAMES:
    save(f'dry_{name}_d.jpg', leather(small(name + '_d.jpg')[..., :3], False))
    f = small(name + '_f.png'); save(f'dry_{name}_f.png', np.concatenate([leather(f[..., :3], True), f[..., 3:4]], -1))
    new, o, at, triangles = body(name); save(f'dry_{name}_n.jpg', over(small(name + '_n.jpg')[..., :3], folds(at, triangles)))
    for q in new: bpy.data.objects.remove(q)
print('DRY', NAMES, flush=True)
if 'look' in args:
    folder = args[args.index('look') + 1]; os.makedirs(folder, exist_ok=True); clean(); sky()
    E = lambda a, b, x: ease(a, b, np.asarray(x, float))
    def shrunk(p, R, dry=1):   # DryFish.Shrunk
        x, y0, s = p[:, 0].copy(), p[:, 1].copy(), np.clip(p[:, 2], 0, 1); cut = np.minimum(s * 20, 19.99); k = cut.astype(int); q = cut - k; of = lambda w: R[k, w] * (1 - q) + R[k + 1, w] * q
        y = y0 - of(0); below = -y / np.maximum(of(9), .01); above = y / np.maximum(of(1), .01)
        belly = E(.09, .24, s) * (1 - E(.6, .78, s)); body = E(.05, .2, s) * (1 - E(.86, .98, s)); throat = E(.02, .08, s) * (1 - E(.16, .3, s)); stem = 14 + np.argmin(R[14:18, 1] + R[14:18, 9]); knot = np.exp(-((s - stem / 20) / .03) ** 2)
        x *= 1 - dry * (np.maximum(.42 * belly, .35 * throat) * E(0, .75, below) + .16 * body * E(0, .45, above) * (1 - E(.6, 1, above)) + .34 * body + .18 * knot)
        y0 -= y * (np.where(y < 0, np.maximum(.42 * belly, .34 * throat) + .08 * body, .09 * body) + .16 * knot) * dry
        x += np.maximum(np.maximum(E(1.1, 1.7, below), E(1.1, 1.7, above)), E(.93, 1, s)) * dry * .009 * np.sin(s * 41 + y * 30); return x, y0
    for n, name in enumerate(('masu', 'trout', 'crucian', 'char')):
        if name not in NAMES: print('no', name); continue
        new, o, at, _ = body(name); s = at[:, 2]
        R = np.array([float(w) for w in re.findall(r'  - ([-\d.e]+)', re.search(r'  round:\n((?:  - [-\d.e]+\n)+)', open(f'{art}/{name}.prefab').read()).group(1))]).reshape(21, 10)
        for d in (0, 1):
            x, y = shrunk(at, R, d); c = copy(o, f'{name}{d}'); c.parent = None; c.matrix_world = Matrix(); c.modifiers.clear(); c.animation_data_clear()
            for w, X, Y, S in zip(c.data.vertices, x, y, s): w.co = (Y * .5 + n * .3 - .45 + (0 if d else 1.3), -X * .5, 1 - S * .5)
            c.data.materials.clear()
            for part in o.data.materials:
                fin = 'fin' in part.name; mat = bpy.data.materials.new('x'); mat.use_nodes = True; T = mat.node_tree; b = next(q for q in T.nodes if q.type == 'BSDF_PRINCIPLED'); b.inputs['Roughness'].default_value = .55 if d else .3; c.data.materials.append(mat)
                t = T.nodes.new('ShaderNodeTexImage'); t.image = bpy.data.images.load(f"{art}/{'dry_' if d else ''}{name}_{'f.png' if fin else 'd.jpg'}"); T.links.new(t.outputs[0], b.inputs['Base Color'])
                if fin: T.links.new(t.outputs[1], b.inputs['Alpha'])
                elif d:
                    t = T.nodes.new('ShaderNodeTexImage'); t.image = bpy.data.images.load(f'{art}/dry_{name}_n.jpg'); t.image.colorspace_settings.name = 'Non-Color'; w = T.nodes.new('ShaderNodeNormalMap'); T.links.new(t.outputs[0], w.inputs['Color']); T.links.new(w.outputs[0], b.inputs['Normal'])
        for o in new: bpy.data.objects.remove(o)
    shoot(f'{folder}/dry_0.jpg', (-.02, -2.2, .85), (-.02, 0, .75), 30); shoot(f'{folder}/dry_1.jpg', (1.3, -2.2, .85), (1.3, 0, .75), 30); shoot(f'{folder}/dry_2.jpg', (-.75, -1.2, .8), (-.03, 0, .75), 26)
