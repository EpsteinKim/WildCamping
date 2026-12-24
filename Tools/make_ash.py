"""Blender: the ashes of the camp fire, from under the coals to the last grains between the pebbles outside the ring (ash.fbx, ash_d.png with holes, ash_n.jpg, ash_m.png).
Tools/blender.sh --factory-startup -b -P Tools/make_ash.py -- Assets/Art/Camp [look <folder>]
As in photographs of old hearths: a bed of fine powder with a loose litter of small curled flakes half sunk in it (thicker, they looked like torn paper from the seat), grey (near white in the photographs' sun, but then the pebbles beside it are paler still); black bits of char all through it, thickest round the logs and swept against the stones, worn through to scorched earth in places;
heaped a little at the feet of the stones, run out between them, and thinning to grains and soot. No light in the colours: the gaps are dark by the mask's G alone.
The coals (make_coals.py) and the logs (Campfire.Bed, Rake) stand on hearth_floor in kit.py, which within 30 cm of the middle must stay as it is."""
import sys, os
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), 'camp'))
import kit
from kit import *
args = sys.argv[sys.argv.index('--') + 1:]; kit.out = os.path.abspath(args[0]); clean()
WIDE, N, OUT = 1.5, 2048, .74   # metres the picture spans, its size, the radius of the mesh
rng = np.random.default_rng(11)

def smooth(x, y, size, k):
    """Noise at any points, one swing about `size` metres, spread one."""
    g = np.random.default_rng(k).standard_normal((64, 64)); g = blur(g, .6, .6); g /= g.std(); return sample(g, np.asarray(x) / size / 64 + .37 * k, np.asarray(y) / size / 64 + .61 * k)
def spill(x, y):
    """1 on the bed, 0 where the last grain lies: it runs out in tongues between the stones."""
    a = np.arctan2(y, x); return ease(.70, .43, np.hypot(x, y) + .035 * np.sin(5 * a + 1) + .025 * np.sin(11 * a + 4) + .030 * smooth(x, y, .06, 3))
def floor(x, y):
    # 12 mm more outside the logs: the shingle came through there, and half the ring held no ash.
    r = np.hypot(x, y); out_ = ease(.22, .32, r)
    return .012 * ease(.30, .40, r) * ease(.70, .56, r) + np.maximum(.005, hearth_floor(x, y) + out_ * ease(.72, .50, r) * (.0050 * smooth(x, y, .075, 1) + .0042 * smooth(x, y, .030, 2) + .0026 * smooth(x, y, .012, 4)))
def black(x, y):
    """Where char lies thick."""
    r = np.hypot(x, y); return np.clip(ease(.46, .20, r) + .9 * ease(-.1, 1.3, smooth(x, y, .075, 5)) + .8 * ease(.32, .42, r) * ease(-.4, .8, smooth(x, y, .05, 6)), 0, 1.3)
def worn(x, y):
    """1 where the earth shows through."""
    return ease(.35, 1.25, smooth(x, y, .10, 12) + .45 * smooth(x, y, .028, 13)) * ease(.20, .32, np.hypot(x, y))
def strewn(count, share):
    """Places, as thick as share(x, y) of 0..1 says."""
    x, y = (rng.uniform(-OUT, OUT, count) for _ in '12'); on = rng.random(count) < share(x, y); return x[on], y[on]

parts = []   # points, triangles, colour of each point (red < 0: loose ash between the flakes)
def add(p, f, c): parts.append((p.reshape(-1, 3), f, c.reshape(-1, 3)))
n = 620; g = np.linspace(-WIDE / 2, WIDE / 2, n); x, y = np.meshgrid(g, g); i = np.arange(n * n).reshape(n, n); a, b, c, d = i[:-1, :-1].ravel(), i[:-1, 1:].ravel(), i[1:, 1:].ravel(), i[1:, :-1].ravel()
add(np.stack([x, y, floor(x, y)], -1), np.concatenate([np.c_[a, b, c], np.c_[a, c, d]]), np.full((n * n, 3), -1.))

def laid(local, x, y, z, tilt, size):
    """Small shapes (count, points, 3) turned any way round, leaning by `tilt`, set down."""
    k = len(x); t, w = rng.uniform(0, TAU, k), rng.uniform(0, TAU, k); ax = np.stack([np.cos(w), np.sin(w), np.zeros(k)], -1); s, c = np.sin(t)[:, None], np.cos(t)[:, None]; p = local * size[:, None, None]
    p = np.stack([p[..., 0] * c - p[..., 1] * s, p[..., 0] * s + p[..., 1] * c, p[..., 2]], -1); ct, st = np.cos(tilt)[:, None, None], np.sin(tilt)[:, None, None]; ax = ax[:, None, :]
    p = p * ct + np.cross(np.broadcast_to(ax, p.shape), p) * st + ax * (p * ax).sum(-1, keepdims=True) * (1 - ct); return p + np.stack([x, y, z], -1)[:, None, :]
def many(f, count, points): return (f[None] + (np.arange(count) * points)[:, None, None]).reshape(-1, 3)

# Flakes: broken along the grain, curled across it.
x, y = strewn(38000, lambda x, y: spill(x, y) ** 3 * .9 * (1 - .88 * worn(x, y))); k = len(x); size = np.clip(np.exp(rng.normal(math.log(.0024), .62, k)), .0010, .009) * (.40 + .60 * ease(.62, .47, np.hypot(x, y))); K = 8; t = np.arange(K) / K * TAU + rng.uniform(-.22, .22, (k, K)); long_ = rng.uniform(1, 2.3, (k, 1))
r = (np.abs(np.cos(t)) ** 5 + np.abs(np.sin(t)) ** 5) ** (-1 / 5) * rng.uniform(.68, 1.12, (k, K)); u, v = r * np.cos(t) * long_, r * np.sin(t); curl = rng.normal(.22, .45, (k, 1)); bend = rng.normal(0, .05, (k, 1))
ring = lambda q: np.stack([u * q, v * q, curl * (v * q) ** 2 + bend * (u * q) ** 2 + rng.normal(0, .05, (k, K)) * q], -1); local = np.concatenate([np.zeros((k, 1, 3)), ring(.55), ring(1.)], 1)
j = np.arange(K); j2 = (j + 1) % K; f = np.concatenate([np.c_[0 * j, 1 + j, 1 + j2], np.c_[1 + j, 1 + K + j, 1 + K + j2], np.c_[1 + j, 1 + K + j2, 1 + j2]])
tone = np.clip(rng.normal(.27, .045, k), .13, .38); cool = rng.normal(0, 1, k) + .7 * smooth(x, y, .09, 7); tint = np.where(cool[:, None] > .5, (.97, .995, 1.0), np.where(cool[:, None] < -1.0, (1.06, .98, .90), (1.01, 1., .965))); half = rng.random(k) < .015 + .11 * np.clip(black(x, y), 0, 1); tone = np.where(half, rng.uniform(.03, .10, k), tone)
col = (tone[:, None] * tint)[:, None, :] * rng.uniform(.88, 1.10, (k, 1 + 2 * K, 1)) * np.clip(.96 + .11 * smooth(x, y, .11, 9) - .34 * np.clip(black(x, y), 0, 1), .4, 1.2)[:, None, None]; add(laid(local, x, y, floor(x, y) + rng.uniform(-.0035, .0040, k) + size * .10, np.abs(rng.normal(0, .55, k)), size), many(f, k, 1 + 2 * K), col)

# Char: blocks broken across the grain, and grains.
def lumps(level, count, share, low, high, spread, hide):
    bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=level); o = bpy.context.object; q = np.array([v.co[:] for v in o.data.vertices]); q /= np.linalg.norm(q, axis=1)[:, None]; f = np.array([tuple(p.vertices) for p in o.data.polygons]); bpy.data.objects.remove(o)
    x, y = strewn(count, share); k = len(x); s = np.stack([rng.uniform(1, 2.8, k), rng.uniform(.5, 1, k), rng.uniform(.4, .9, k)], -1); w = rng.normal(0, 1, (k, 5, 3)) * (1.6, 1, 1); w /= np.linalg.norm(w, axis=-1, keepdims=True); d = rng.uniform(.5, .95, (k, 1, 5)); a, b, c = rng.uniform(0, TAU, (k, 1)), rng.uniform(0, TAU, (k, 1)), rng.uniform(-.7, .7, (k, 1, 2))
    cut = np.concatenate([np.abs(q)[None].repeat(k, 0), np.clip(np.einsum('pc,knc->kpn', q, w), 0, None) / d], -1); p = q[None] * ((cut ** 40).sum(-1) ** (-1 / 40))[..., None]; p = p * (1 + .05 * np.sin(p[..., 1] * 17 + a) + .05 * np.sin(p[..., 2] * 21 + b) - .10 * np.exp(-((p[..., :1] - c + .05 * np.sin(p[..., 1:2] * 7)) / .06) ** 2).sum(-1) + rng.normal(0, .02, (k, len(q))))[..., None] * s[:, None, :]   # ridged along the grain, checked across it
    size = np.clip(np.exp(rng.normal(math.log((low * high) ** .5), spread, k)), low, high); grey = rng.random(k) ** 3 * .10; top = np.clip(p[..., 2] / s[:, None, 2] + rng.normal(0, .3, p.shape[:2]), 0, 1); tone = .014 + rng.random((k, 1)) * .012 + grey[:, None] * top   # dusted with ash on top
    add(laid(p, x, y, floor(x, y) + size * s[:, 2] * rng.uniform(-.2, 1.2, k) * hide, np.abs(rng.normal(0, .3, k)), size), many(f, k, len(q)), tone[..., None] * np.array((.985, .99, 1.)))
lumps(3, 3000, lambda x, y: ease(.60, .44, np.hypot(x, y)) * (.02 + .85 * np.clip(black(x, y), 0, 1.1) ** 2.2), .0025, .0105, .5, .6)
lumps(1, 42000, lambda x, y: spill(x, y) ** .8 * ease(.02, .3, spill(x, y)) * (.12 + .70 * black(x, y)) + .22 * ease(.74, .56, np.hypot(x, y)) * ease(.40, .52, np.hypot(x, y)), .0007, .0040, .5, .4)

P = np.concatenate([p for p, _, _ in parts]); at = np.cumsum([0] + [len(p) for p, _, _ in parts]); F = np.concatenate([f + o for (_, f, _), o in zip(parts, at)]); C = np.concatenate([c for _, _, c in parts])
m = bpy.data.meshes.new('high'); m.vertices.add(len(P)); m.vertices.foreach_set('co', P.ravel().astype(np.float32)); m.loops.add(len(F) * 3); m.loops.foreach_set('vertex_index', F.ravel().astype(np.int32)); m.polygons.add(len(F)); m.polygons.foreach_set('loop_start', np.arange(len(F), dtype=np.int32) * 3); m.update(calc_edges=True); m.polygons.foreach_set('use_smooth', [True] * len(F)); m.attributes.new('col', 'FLOAT_VECTOR', 'POINT').data.foreach_set('vector', C.ravel().astype(np.float32)); high = bpy.data.objects.new('high', m); scene.collection.objects.link(high); print('FINE', len(F), flush=True)

# The light one: the heaps and hollows without the flakes. The picture lies flat on it from above.
def flat(o):
    uv = o.data.uv_layers[0].data
    for l in o.data.loops: v = o.data.vertices[l.vertex_index].co; uv[l.index].uv = (.5 + v.x / WIDE, .5 + v.y / WIDE)
    return o
R, S = 44, 96; rim = [(OUT * (i / R) ** .9) for i in range(1, R + 1)]; v = np.array([(0, 0)] + [(q * math.cos(k * TAU / S), q * math.sin(k * TAU / S)) for q in rim for k in range(S)]); at = lambda i, k: 1 + i * S + k % S
f = [(0, at(0, k), at(0, k + 1)) for k in range(S)] + [q for i in range(R - 1) for k in range(S) for q in ((at(i, k), at(i + 1, k), at(i + 1, k + 1)), (at(i, k), at(i + 1, k + 1), at(i, k + 1)))]
low = mesh('ash', np.c_[v, floor(v[:, 0], v[:, 1]) + .001], f, [(0, 0)] * (3 * len(f)), ['ash'], sharp=180); lods = [flat(thinned(low, 'ash', n)) for n in (1060, 380, 96)]; bpy.data.objects.remove(low)

made = bake(lods[0], high, 'ash', N, .04, ('NORMAL', 'AO'), 48); m = material('tell'); m.use_nodes = True; t = m.node_tree; e, a = t.nodes.new('ShaderNodeEmission'), t.nodes.new('ShaderNodeAttribute'); a.attribute_name = 'col'; t.links.new(a.outputs['Vector'], e.inputs[0]); t.links.new(e.outputs[0], next(x for x in t.nodes if x.type == 'OUTPUT_MATERIAL').inputs[0]); high.data.materials.append(m)
for p in ('col',):   # colours below nothing are lost in a bake: loose ash is told by a second layer
    d = high.data.attributes['col']; q = np.empty(len(P) * 3, np.float32); d.data.foreach_get('vector', q); q = q.reshape(-1, 3); loose = q[:, 0] < 0; q[loose] = 0; d.data.foreach_set('vector', q.ravel()); col = bake(lods[0], high, 'ash', N, .04, ('EMIT',), 4)['EMIT']
    d.data.foreach_set('vector', np.repeat(~loose, 3).astype(np.float32)); thing = np.clip(bake(lods[0], high, 'ash', N, .04, ('EMIT',), 4)['EMIT'][..., 0], 0, 1)
bpy.data.objects.remove(high); print('BAKED', flush=True)

# ---------------------------------------------------------------- pictures
z = lambda *r: noise(rng, (N, N), *r); y, x = ((np.mgrid[0:N, 0:N] + .5) / N - .5) * WIDE; r = np.hypot(x, y); mm = WIDE * 1000 / N; bed = spill(x, y); dark = np.clip(black(x, y), 0, 1); fine = z(1, 1)
dust = np.array((.245, .237, .223)) * (1 + .10 * z(30, 30) + .08 * z(6, 6) + .16 * fine)[..., None]; dust = mix(dust, np.array((.055, .053, .052)) * (1 + .35 * fine)[..., None].clip(.3, 2), np.clip(ease(.25, 1.7, z(1.5, 1.5) + 1.2 * dark) * .8, 0, 1)); dust = mix(dust, np.array((.10, .073, .052)) * (1 + .3 * fine)[..., None].clip(.3, 2), np.maximum(ease(.75, .35, bed), worn(x, y)) * .85)   # scorched earth in the last of it
c = mix(dust, col / np.maximum(thing, .2)[..., None] * (1 + .06 * z(2.5, .8) + .05 * fine)[..., None], thing); film = (1 - .8 * worn(x, y)) * ease(-.6, .5, z(7, 7) + .8 * z(22, 22) + .5 * z(2, 2)) * (1 - .6 * dark) * (r > .13); c = mix(c, dust, film * .88 * (1 - .75 * ease(.05, .035, col[..., 0]) * thing)); char = (col[..., 0] < .035) * thing   # powder drifted over the flakes
gap = np.clip(made['AO'][..., 0], 0, 1); c = mix(c, np.array((.060, .058, .056)), ease(.72, .28, gap) * .85); c = mix(c, np.array((.020, .019, .019)) * (1 + .4 * z(2, 2))[..., None].clip(.4, 2), ease(.20, .12, r + .02 * z(20, 20)) * .85)
rank = np.argsort(np.argsort((z(.8, .8) + .5 * z(3, 3) + .4 * z(12, 12)).ravel())).reshape(N, N) / N ** 2; whole = np.maximum(ease(.4, .6, thing), ease(-.06, .06, bed ** .7 * 1.25 - .03 - rank)) * (r < OUT - .004); c = mix(c, np.array((.040, .038, .036)) * (1 + .35 * fine)[..., None].clip(.3, 2), .75 * ease(.36, .46, r + .018 * z(14, 14)) * ease(.60, .48, r + .02 * z(9, 9)) * ease(-.9, .7, z(4, 4) + z(18, 18)))   # soot swept and smoked against the stones
c = c * (1.03, .985, .90)   # blue to red .8, as measured on photographs of fire rings (.78 to .91): neutral, it was a carpet of blue flakes under the evening sky
print('CLEAR', f'{(whole > .5).mean():.2f}', 'GREY', c[r < .4].mean(0).round(3), flush=True)
save('ash_d.png', np.concatenate([srgb(c), whole[..., None]], -1)); half = lambda a: (a[::2, ::2] + a[1::2, ::2] + a[::2, 1::2] + a[1::2, 1::2]) / 4
grain = half(over(made['NORMAL'], bumps((.22 * fine + .30 * z(2.6, 2.6)) * (1 - thing) + .07 * z(1.2, 1.2) + .30 * char * z(.8, 2.5), (mm, mm)))) * 2 - 1; grain[..., :2] *= 1.6 * (1 - .55 * half(film))[..., None]; save('ash_n.jpg', grain / np.linalg.norm(grain, axis=-1, keepdims=True) * .5 + .5)   # halved, it had lost a third of its slopes
ao = half(np.clip(made['AO'][..., 0], 0, 1)); save('ash_m.png', mask(ao, half(.05 + .05 * (col[..., 0] < .05) * thing), 1))
export('ash', lods)

if 'look' in args:
    folder = args[args.index('look') + 1]; os.makedirs(folder, exist_ok=True); dress(); sky((.7, 0, .6), 4, ground=(.16, .13, .1)); m = bpy.data.materials['ash']; t = m.node_tree; b = next(n for n in t.nodes if n.type == 'BSDF_PRINCIPLED'); i = next(n for n in t.nodes if n.type == 'TEX_IMAGE' and 'ash_d' in n.image.name); t.links.new(i.outputs[1], b.inputs['Alpha'])
    shoot(f'{folder}/ash-whole.jpg', (0, -1.3, 1.25), (0, 0, 0), 44); shoot(f'{folder}/ash-near.jpg', (.15, -.62, .32), (.12, -.25, .01), 40)
print('ASH DONE')
