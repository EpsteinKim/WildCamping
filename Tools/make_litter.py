"""Blender: the ground of the fir wood from above, two pictures that repeat. Tools/blender.sh --factory-startup -b -P Tools/make_litter.py -- <folder with the Poly Haven models> Assets/Art/Ground
forest_d.jpg, forest_n.jpg, forest_m.jpg (2.2 m): the scan of needles (forrest_ground_03, the first pictures of this name) in drifts, with needles, twigs, bark and cones strewn on it. Nearly the mean colour of the scan, a little greyer, so far woods stay as they were.
moss.png (1.2 m; tone, height, slope): cushions of moss_01, shoot by shoot."""
import os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from floor_parts import *
scan = bpy.data.images.load(f'{src}/forrest_ground_03/forest_d.jpg'); LUM = V(.2126, .7152, .0722)

def wave(L, seed, top, falls=1.):
    """Of about 1, repeats every L metres both ways."""
    k = np.random.default_rng(seed); w = [(a, b, k.uniform(0, 6.3), math.hypot(a, b) ** -falls * k.normal()) for a in range(-top, top + 1) for b in range(0, top + 1) if 0 < math.hypot(a, b) <= top]; n = math.sqrt(sum(q[3] ** 2 for q in w) / 2)
    return lambda x, y: sum(h * np.sin((a * x + b * y) * math.tau / L + f) for a, b, f, h in w) / n
def anywhere(L, keep=None):
    def spot():
        for _ in range(20):
            p = (U(0, L), U(0, L))
            if keep is None or keep(*p) > U(0, 1): return p
    return spot
def raise_(heap, start, lift):
    """What was laid on level ground since `start` lies on the drifts."""
    for v in heap.v[start:]: v[:, 2] += lift(v[:, 0].mean(), v[:, 1].mean())
def wrap(heap, L):
    """What leaves the picture on one side comes in on the other."""
    v, uv, tone = (np.concatenate(a) for a in (heap.v, heap.uv, heap.tone)); got = []
    for dx in (-L, 0, L):
        for dy in (-L, 0, L):
            t = (v + V(dx, dy, 0)).reshape(-1, 3, 3); see = ((t[..., :2].max(1) > -.01) & (t[..., :2].min(1) < L + .01)).all(1); got.append((t[see].reshape(-1, 3), uv.reshape(-1, 3, 2)[see].reshape(-1, 2), tone.reshape(-1, 3)[see].ravel()))
    heap.v, heap.uv, heap.tone = map(list, zip(*got))
def bed(heap, L, n, lift, tone):
    x, y = np.meshgrid(np.arange(n) * L / n, np.arange(n) * L / n); q = np.stack([x, y], -1).reshape(-1, 1, 2) + QUAD[None, :, :2] * L / n; q = q.reshape(-1, 2); heap.v.append(np.column_stack([q, lift(q[:, 0], q[:, 1])])); heap.uv.append(q / L); heap.tone.append(tone(q[:, 0], q[:, 1]))
def picture(L, size, heaps):
    for o in [o for o in bpy.data.objects if o.type != 'CAMERA']: bpy.data.objects.remove(o)
    mats = []
    for heap, skin in heaps: wrap(heap, L); heap.make(skin[0].name, skin[0]); mats.append(skin); m = skin[0].node_tree; g, x, z, e = m.nodes.new('ShaderNodeNewGeometry'), m.nodes.new('ShaderNodeSeparateXYZ'), m.nodes.new('ShaderNodeMath'), m.nodes.new('ShaderNodeEmission'); z.operation = 'MULTIPLY_ADD'; z.inputs[1].default_value = z.inputs[2].default_value = 1; m.links.new(g.outputs['Position'], x.inputs[0]); m.links.new(x.outputs[2], z.inputs[0]); m.links.new(z.outputs[0], e.inputs[0]); skin[2]['height'] = e
    camera(size, L); got = {k: shot(k, mats)[..., :3] for k in ('bare', 'lit', 'facing', 'height')}; light = got['lit'].mean(-1); n = got['facing'] * 2 - 1; n[..., 2] = np.maximum(n[..., 2], .6);  # steeper, and single pixels turn from sun and sky and are black
    return got['bare'], light / light.mean(), n / np.linalg.norm(n, axis=-1, keepdims=True), got['height'][..., 0] - 1
coded = lambda c: np.where(c <= .0031308, c * 12.92, 1.055 * np.maximum(c, 1e-9) ** (1 / 2.4) - .055)
def save(name, a):
    h, w = a.shape[:2]; a = np.dstack([a, np.ones((h, w))]) if a.shape[2] == 3 else a; j = bpy.data.images.new(name, w, h, alpha=True); j.pixels.foreach_set(np.clip(a, 0, 1).astype(np.float32).ravel()); j.file_format = 'PNG' if name.endswith('png') else 'JPEG'; j.filepath_raw = f'{out}/{name}'; j.save() if name.endswith('png') else j.save(quality=93)
def soft(a): f = np.fft.fftfreq(len(a)); return np.fft.ifft2(np.fft.fft2(a) * np.exp(-2 * (np.pi * 60) ** 2 * (f[:, None] ** 2 + f[None] ** 2))).real
share = lambda a, lo, hi: (a - np.percentile(a, lo)) / np.ptp(np.percentile(a, (lo, hi)))

# ---------------------------------------------------------------- needles
L = 2.2; drift, thin, low = wave(L, 3, 9, 1.1), wave(L, 4, 14, .7), wave(L, 5, 40, .6); lift = lambda x, y: .012 * drift(x, y) + .003 * thin(x, y); cones = Heap()
bed(soil, L, 260, lambda x, y: lift(x, y) + .0012 * low(x, y), lambda x, y: np.clip(1 + .28 * drift(x, y) + .15 * thin(x, y), .4, 1.7)); on = anywhere(L, lambda x, y: .55 + .4 * thin(x, y))
strew(60000, on, z=(.001, .010)); sprays(70, anywhere(L), (.5, 1.2)); bits(80, anywhere(L), (.10, .34)); bark(110, anywhere(L)); [cone(cones, V(*anywhere(L)(), .014), (U(0, 6.3), U(-.12, .12), U(0, 6.3)), U(.085, .125), U(.45, 1.15)) for _ in range(14)]; carpet(1500, anywhere(L, lambda x, y: (.8 * thin(x, y) + .5 * low(x, y) - 1.5) * 2), lambda *p: .002)
for h in (needle, spray, wood, flake, cones, moss): raise_(h, 0, lift)
skin = lambda name, *a, **k: material(name, *a, **k); green = lambda: skin('moss', P('moss_01', 'diff_2k.jpg'), P('moss_01', 'alpha_2k.png'), grade=(1, 1.02, .8))
bare, light, n, high = picture(L, 2048, [(soil, skin('soil', f'{src}/forrest_ground_03/forest_d.jpg')), (needle, skin('needle', None, colour=(.105, .060, .031))), (spray, skin('spray', art + '/Trees/spruce_d.png', 'own', grade=(1.5, .82, .44), grey=True)), (wood, skin('wood', P('dry_branches_medium_01', 'diff_2k.jpg'))), (flake, skin('flake', P('bark_debris_01', 'diff_2k.jpg'), grade=(.95, .8, .72))),
    (cones, skin('cone', None, colour=(.105, .064, .036))), (moss, green())])
old = np.empty(len(scan.pixels), np.float32); scan.pixels.foreach_get(old); old = old.reshape(-1, 4)[:, :3]; old = np.where(old <= .04045, old / 12.92, ((old + .055) / 1.055) ** 2.4).mean(0)
colour = bare * np.clip(light, .2, 1.5)[..., None]; tone = colour @ LUM; colour *= np.clip(tone / soft(tone), .3, 3)[..., None] ** .7; # single things keep their place against the rest a few steps off, where the small pictures even them out
colour *= old * V(.80, .95, 1.02) / colour.mean((0, 1))
# Needles that lie rot to a dark red brown; twigs without bark go grey and stay pale. As pale as the scan's soil the floor looked like sand in the sun (colours of photographs under spruces: red 1.4 to 1.7 of the green, blue .6).
ramp = lambda a, b, x: (lambda t: t * t * (3 - 2 * t))(np.clip((x - a) / (b - a), 0, 1)); twig = (ramp(1.22, 1.08, colour[..., 0] / np.maximum(colour[..., 1], 1e-4)) * ramp(.05, .10, colour @ LUM))[..., None]
colour *= V(.74, .69, .66) * (1 - twig) + twig; broad = soft(colour @ LUM); colour *= (broad.mean() / broad)[..., None] ** .9; save('forest_d.jpg', coded(colour)); n[..., :2] *= .8; n /= np.linalg.norm(n, axis=-1, keepdims=True); save('forest_n.jpg', n * .5 + .5)
level = np.clip(.14 + .62 * share(high, 4, 96), 0, 1); level -= .8 * (soft(level) - level.mean())  # without the drifts under them: Ground.hlsl makes high needles pale, and the drifts lay there like spots of sun, under cloud too
save('forest_m.jpg', np.dstack([np.full(light.shape, .11), np.clip(.35 + .6 * light, 0, 1), np.clip(level, 0, 1)])); tone = colour @ LUM; print('LITTER colour', colour.mean((0, 1)).round(3), 'tone 5/50/95', np.percentile(tone, (5, 50, 95)).round(3), 'height m', np.percentile(high, (1, 50, 99)).round(3))

# ---------------------------------------------------------------- moss
L = 1.2; moss, soil = Heap(), Heap(); middles = rng.uniform(0, L, (120, 2)); wide = rng.uniform(.05, .13, 120); wild = wave(L, 8, 12, .8)
def dome(x, y): d = np.abs(np.stack([x - middles[:, 0], y - middles[:, 1]])); d = np.minimum(d, L - d); return float((wide * .42 * np.sqrt(np.maximum(0, 1 - (d ** 2).sum(0) / wide ** 2))).max()) + .004 * float(wild(x, y))
carpet(42000, anywhere(L), dome, size=(1.0, 1.7), lean=.7, heap=moss); bed(soil, L, 4, lambda x, y: x * 0 - .012, lambda x, y: x * 0 + .3)
bare, light, n, high = picture(L, 1024, [(moss, green()), (soil, skin('soil', f'{src}/forrest_ground_03/forest_d.jpg'))])
tone = (bare @ LUM) * np.clip(light, .2, 1.6); tone = .5 * tone / soft(tone); high = share(high, .5, 99.5); slope = n[..., :2] / np.maximum(n[..., 2:], .35)
save('moss.png', np.dstack([tone, high, slope * .25 + .5]))
print('MOSS tone', np.percentile(tone, (5, 50, 95)).round(2), 'height', np.percentile(high, (5, 50, 95)).round(2), 'slope', np.abs(slope).mean().round(2)); print('LITTER DONE')
