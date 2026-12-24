"""Blender: the climber's lace-up rock shoe, the right one; the left is its mirror (StandInLegs).
Tools/blender.sh --factory-startup -b -P Tools/make_shoe.py -- [look]     writes Assets/Art/Climb/shoe.fbx, shoe_d.jpg, shoe_n.jpg, shoe_m.png; look: pictures in ~/Library/Caches/WildCampingWork/shoes

From photographs of worn lace-up shoes: 27 cm long, bent inwards to a point at the big toe; a thin flat sole with a sharp edge; a rand of black rubber, over the whole toe, a thumb high along the side and up the heel, its rim a clean step;
suede above, cut in teeth along the lacing and sewn in two rows; laces crossed from the toes to the instep, a bow; the collar ends under the ankle, a dark sock comes out of it; rubber grey with dust, chalk on the toe.
Metres; the toe points to -y, up is z, 0 is the heel as StandInLegs has it: 38 mm over the sole."""
import bpy, sys, os, math, numpy as np
from mathutils import Vector
WORK = os.path.expanduser('~/Library/Caches/WildCampingWork/shoes'); OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), '../Assets/Art/Climb'); N = 512; SOLE = .24
# along the foot from the heel: inner and outer edge of the sole, height of the top over the sole, how much the arch lifts, height of the rubber
C = np.array([(-.055, .010, -.010, .048, .004, .040), (-.052, .020, -.019, .058, .002, .046), (-.044, .028, -.026, .064, .0, .046), (-.025, .032, -.031, .066, .0, .036), (.0, .031, -.034, .066, .0, .024), (.03, .028, -.036, .071, .003, .018), (.05, .028, -.037, .078, .006, .016), (.07, .030, -.039, .073, .006, .016), (.10, .038, -.043, .060, .003, .018),
    (.13, .045, -.044, .048, .0, .021), (.155, .046, -.040, .040, .0, .025), (.18, .045, -.033, .034, .0, .030), (.20, .039, -.021, .028, .001, .040), (.210, .032, -.010, .022, .002, .04), (.215, .024, .000, .014, .004, .04)])
def at(l, k): return np.interp(l, C[:, 0], C[:, k])
def ramp(x, a, b): t = np.clip((x - a) / (b - a), 0, 1); return t * t * (3 - 2 * t)
def P(l, s):
    """A place on the shoe: `l` along the foot, `s` once round it, over the sole from the little toe's side and back over the top."""
    l, s = np.broadcast_arrays(np.asarray(l, float), np.asarray(s, float)); i, o, h, b = (at(l, k) for k in (1, 2, 3, 4)); c, w = (i + o) / 2, (i - o) / 2; f = np.clip((s - SOLE) / (1 - SOLE), 0, 1) * math.pi; n = 2 / (2.5 + 2.5 * ramp(-l, -.045, .0)); co, si = np.cos(f), np.maximum(np.sin(f), 0)
    x = np.where(s < SOLE, c + w * (2 * s / SOLE - 1), c + w * np.sign(co) * abs(co) ** n + (.007 * ramp(l, .02, .09) - .3 * np.clip(l - .15, 0, 1) * .3) * si); return np.stack([x, -l, b - .038 + np.where(s < SOLE, 0, h * si ** n)], -1)
def out(l, s): a = P(l + .001, s) - P(l - .001, s); b = P(l, s + .004) - P(l, s - .004); n = np.cross(b, a); return n / (np.linalg.norm(n, axis=-1, keepdims=True) + 1e-12)
def mesh(name, v, f, uv):
    k = bpy.data.meshes.new(name); k.from_pydata([tuple(map(float, x)) for x in v], [], [tuple(map(int, p)) for p in f]); k.polygons.foreach_set('use_smooth', [True] * len(k.polygons)); o = bpy.data.objects.new(name, k); bpy.context.scene.collection.objects.link(o); k.uv_layers.new(name='UVMap').data.foreach_set('uv', np.array([uv[i] for p in f for i in p] if len(uv) == len(v) else uv, np.float32).ravel()); return o
# the opening for the laces: its middle round the shoe and half its width in metres
MID = SOLE + (1 - SOLE) * .5
def gap(l): return np.interp(l, (.045, .07, .15, .158), (.017, .012, .007, .0))
EYES = np.linspace(.148, .058, 7)
def span(l): return np.linalg.norm(P(l, MID + .01) - P(l, MID - .01), axis=-1) / .02   # metres for one round, on top
def lace(l, m): return P(l, MID + m / span(l))
SHARE = .86   # the shoe's part of the picture; above it lace, then sock
def tube(way, r, v0, squash=.42):
    way = np.array(way); d = np.gradient(way, axis=0); d /= np.linalg.norm(d, axis=1)[:, None]; a = np.cross(d, (0, 0, 1)); a /= np.linalg.norm(a, axis=1)[:, None] + 1e-9; b = np.cross(a, d); go = np.concatenate([[0], np.cumsum(np.linalg.norm(np.diff(way, axis=0), axis=1))])
    v = [w + (x * math.cos(t) + y * math.sin(t) * squash) * r for w, x, y in zip(way, a, b) for t in np.arange(4) * math.pi / 2 + .785]; f, uv = [], []
    for i in range(len(way) - 1):
        for j in range(4): f.append((i * 4 + j, i * 4 + (j + 1) % 4, i * 4 + 4 + (j + 1) % 4, i * 4 + 4 + j)); uv += [(go[i] * 8 % 5, v0 + j * .01), (go[i] * 8 % 5, v0 + j * .01 + .01), (go[i + 1] * 8 % 5, v0 + j * .01 + .01), (go[i + 1] * 8 % 5, v0 + j * .01)]
    return v, f, uv
def lumps(p, size, seed):
    """Noise in space, not in the picture: towards the toe the picture narrows, and spots painted in it were drawn out to a black smear."""
    q = p / size + seed * 7.3; i = np.floor(q).astype(np.int64); f = q - i; f = f * f * (3 - 2 * f); r = 0
    for k in range(8):
        d = np.array((k & 1, k >> 1 & 1, k >> 2)); j = i + d; h = np.sin(j @ np.array((127.1, 311.7, 74.7)) + seed) * 43758.5453; r = r + (h - np.floor(h)) * np.prod(np.where(d, f, 1 - f), -1)
    return (r - .5) * 3.5
def pictures():
    y, x = np.mgrid[0:N, 0:N]; s, along = (x + .5) / N, (y + .5) / N; l = C[0, 0] + np.clip(along / SHARE, 0, 1) * (C[-1, 0] - C[0, 0]); p = P(l, s); z = p[..., 2] - at(l, 4) + .038; m = (s - MID) * span(l); rng = np.random.default_rng(4); grain = rng.normal(size=(N, N))
    def soft(a, r): k = np.fft.fft2(a); fx = np.fft.fftfreq(N); return np.fft.ifft2(k * np.exp(-2 * (math.pi * r) ** 2 * (fx[:, None] ** 2 + fx[None] ** 2))).real
    cloud = lumps(p, .022, 1) * .8 + lumps(p, .007, 2) * .6; rubbed = lumps(p, .012, 3) + .8 * lumps(p, .003, 4) + .5 * lumps(p, .0013, 5); fine = soft(grain, 1.2); fine /= fine.std(); up = s > SOLE
    edge = at(l, 5) + .0006 * cloud - z * 1.0; rubber = ~up | (edge > 0) | (l > .188 + .004 * np.cos(m * 60)); step = np.where(up & (l < .186), np.clip(edge / .0012, -9, 9), 9)
    wide = gap(l) + .0012 * (2 * abs((l / .005) % 1 - .5) * 2 - 1); open_ = (abs(m) < wide) & (l > .04) & (l < .158); collar = up & (l < .043) & (z > at(l, 3) - .0025) & (abs((s - MID) / (1 - SOLE)) < .5 - .30 * ramp(l, -.06, -.04) * 0 - .22)
    sew = np.zeros((N, N))
    for off in (.0045, .0070): sew = np.maximum(sew, (abs(-edge - off) < .0005) * ((l / .0032) % 1 < .6) * (l < .17)); sew = np.maximum(sew, (abs(abs(m) - gap(l) - off - .003) < .0005) * ((l / .0032) % 1 < .6) * (l > .04) * (l < .155))
    sew = sew * ~rubber * up * ~open_; hole = np.zeros((N, N))
    for e in EYES: hole = np.maximum(hole, np.clip(1.5 - np.hypot(l - e, abs(m) - gap(e) - .0042) / .0022, 0, 1))
    hole *= up
    def c(*k): return (np.array(k) / 255.) ** 2.2
    col = np.ones((N, N, 3)) * c(118, 101, 84) * (1 + .12 * cloud + .05 * fine)[..., None]
    rim = np.clip(1 - abs(abs(m) - wide) / .003, 0, 1) * up * (l > .04) * (l < .158); col *= (1 - .35 * rim)[..., None]; col[open_] = c(74, 70, 58) * (1 + .1 * cloud[open_])[:, None]; col = col * (1 - .3 * sew[..., None]) + c(196, 180, 150) * .45 * sew[..., None]
    col = col * (1 - .85 * hole[..., None]); col *= (1 - .45 * np.clip(1 + step / 2.5, 0, 1) * ~rubber)[..., None]
    dust = np.clip(.35 + .3 * cloud + .5 * ramp(l, .15, .2) + .25 * np.clip(1 - z / .012, 0, 1), 0, 1); scuff = ramp(rubbed + 1.6 * ramp(l, .165, .215) + 1.1 * np.clip(1 - z / .010, 0, 1), 1.3, 2.6) * up; black = c(30, 30, 31) * (1 - .30 * dust)[..., None] + c(120, 112, 102) * (.30 * dust)[..., None]; black += (c(128, 122, 114) - black) * (.42 * scuff)[..., None]; col[rubber] = black[rubber]; col[collar] = c(36, 38, 42)
    rough = np.where(rubber, .62 + .25 * dust + .1 * scuff, .92); high = np.where(rubber, .0012, 0) - .001 * open_ - .0004 * sew + .00004 * fine * ~rubber + .00009 * cloud - .0006 * hole - .00012 * scuff * rubber
    la = along > SHARE; so = along > .95; col[la] = c(158, 146, 122); braid = np.sin((s * 5 * 24 + along * 100 * 2) * math.pi) * np.sin((s * 5 * 24 - along * 100 * 2) * math.pi); col[la] *= (1 + .35 * braid[la])[:, None]; high[la] = .0003 * braid[la]; col[so] = c(36, 38, 42) * (1 + .15 * np.sin(s[so] * 400))[:, None]; high[so] = .0002 * np.sin(s[so] * 400); rough[la] = .85; rough[so] = .95
    du = np.linalg.norm(P(l, s + .002) - P(l, s - .002), axis=-1) / .004 / N + 2e-5; dv = (C[-1, 0] - C[0, 0]) / SHARE / N; du[la] = 1 / 40 / N * 5; high = soft(high, .6)
    gx, gy = (np.roll(high, -1, 1) - np.roll(high, 1, 1)) / 2 / du, (np.roll(high, -1, 0) - np.roll(high, 1, 0)) / 2 / dv; n = np.stack([-gx, -gy, np.ones_like(gx)], -1); n[..., :2] = np.clip(n[..., :2], -1.2, 1.2); n /= np.linalg.norm(n, axis=-1, keepdims=True)
    shade = np.clip(1 - .35 * rim - .5 * hole - .3 * open_, 0, 1)
    def save(name, a, form, srgb):
        i = bpy.data.images.new(name, N, N, alpha=form == 'PNG'); i.colorspace_settings.name = 'sRGB' if srgb else 'Non-Color'; a = np.clip(a, 0, 1); a = a ** (1 / 2.2) if srgb else a; i.pixels.foreach_set(np.concatenate([a, np.ones((N, N, 1))], -1).astype(np.float32).ravel() if a.shape[-1] == 3 else a.astype(np.float32).ravel()); i.filepath_raw = f'{OUT}/{name}'; i.file_format = form; bpy.context.scene.render.image_settings.quality = 92; i.save()
    save('shoe_d.jpg', col, 'JPEG', True); save('shoe_n.jpg', n * .5 + .5, 'JPEG', False); save('shoe_m.png', np.stack([np.zeros((N, N)), shade, np.zeros((N, N)), 1 - rough], -1), 'PNG', False)
def model():
    L = np.array((-.055, -.052, -.044, -.030, -.012, .010, .030, .048, .066, .088, .110, .132, .152, .170, .185, .198, .207, .212, .215)); S = np.concatenate([(.0, .006, .12, .234), np.linspace(SOLE, 1, 22)[:-1], (.997,)]); S[4] = SOLE + .001; S = np.append(S, 1); K = len(S)
    v = P(L[:, None], S[None]).reshape(-1, 3); uv = [((s), (l - L[0]) / (L[-1] - L[0]) * SHARE) for l in L for s in S]; f = [(i * K + j, i * K + j + 1, i * K + K + j + 1, i * K + K + j) for i in range(len(L) - 1) for j in range(K - 1)]; f += [tuple(range(K - 1))[::-1], tuple(range((len(L) - 1) * K, len(L) * K - 1))]
    ends = lambda p: [(.12 + 2 * v[i][0], .4 + 2 * v[i][2]) for i in p]; V, F, U = list(v), f, [uv[i] for p in f[:-2] for i in p] + ends(f[-2]) + ends(f[-1])
    def add(t):
        nonlocal F, U; a, b, c = t; q = np.array(a); mid = q.mean(0); inside = sum(np.dot(q[p[0]] - mid, np.cross(q[p[1]] - mid, q[p[2]] - mid)) for p in b) < 0
        if inside: k = 0; e = []; [(e.extend(c[k:k + len(p)][::-1]), k := k + len(p)) for p in b]; b, c = [p[::-1] for p in b], e
        F = F + [tuple(i + len(V) for i in p) for p in b]; V.extend(a); U = U + c
    r = .0031   # a flat woven lace 5 mm wide, pale: dark ones on the dark tongue were a broken zigzag
    for i in range(len(EYES) - 1):
        for side in (1, -1):   # from an eyelet to the next one on the other side; one lies over the other in the middle
            q = np.linspace(0, 1, 7); l = EYES[i] + (EYES[i + 1] - EYES[i]) * q; m = side * (1 - 2 * q) * (gap(l) + .0046); lift = np.interp(q, (0, .12, .5, .88, 1), (-.0012, .0022, .0042 if side > 0 else .0020, .0022, -.0012)); add(tube(lace(l, m) + out(l, np.full(7, MID)) * lift[:, None], r, SHARE + .02))
    knot = lace(EYES[-1], 0) + out(EYES[-1], MID) * .005
    for side in (1, -1):   # the bow lies to both sides over the instep, its ends hang towards the toe
        for reach, wide, turns in ((.042, .012, True), (.05, 0, False)):
            q = np.linspace(0, 1, 9 if turns else 5); a = q * 2 * math.pi if turns else q * 0
            m = side * (reach * (1 - np.cos(a)) / 2 if turns else reach * q ** .8); l = EYES[-1] + (.010 + wide * np.sin(a) if turns else .008 + .042 * q); rise = .004 + (.006 * np.sin(q * math.pi) if turns else .002 * (1 - q)); rows = lace(l, m) + out(l, MID + m / span(l)) * np.broadcast_to(rise, m.shape)[:, None]; rows[0] = knot; rows[-1] = knot if turns else rows[-1]; add(tube(rows, r, SHARE + .02))
    add(tube([knot + np.array((x, 0, .001)) for x in (-.005, 0, .005)], .0042, SHARE + .02))
    a = np.arange(13) / 12 * 2 * math.pi; rings = [(.030, .038, -.012, .020), (.028, .036, -.008, .036), (.027, .033, -.010, .055), (.026, .031, -.012, .075), (.012, .014, -.012, .092)]; sv = [(math.cos(t) * w, math.sin(t) * d + c, z) for w, d, c, z in rings for t in a]; sf = [(i * 13 + j, i * 13 + j + 1, i * 13 + 14 + j, i * 13 + 13 + j) for i in range(4) for j in range(12)]; add((sv, sf, [(i % 13 / 12, .955 + i // 13 * .01) for p in sf for i in p]))
    # the loop at the heel
    w = .006; lv = [(x, y, z) for y, z in ((.0555, .006), (.060, .030), (.056, .040), (.050, .026)) for x in (-w, w)]; lf = [(i * 2, i * 2 + 1, i * 2 + 3, i * 2 + 2) for i in range(3)]; add((lv, lf, [(.1 + i % 2 * .05, SHARE + .03 + i // 2 * .01) for p in lf for i in p]))
    o = mesh('shoe', V, F, U); bpy.context.view_layer.objects.active = o; o.select_set(True); return o
for o in list(bpy.data.objects): bpy.data.objects.remove(o)
pictures(); o = model(); print('SHOE', sum(len(p.vertices) - 2 for p in o.data.polygons), 'triangles', len(o.data.vertices), 'points', [round(x, 3) for x in o.dimensions], flush=True)
m = bpy.data.materials.new('shoe'); m.use_nodes = True; o.data.materials.append(m); o.data.transform(__import__('mathutils').Matrix.Scale(100, 4)); bpy.context.scene.unit_settings.scale_length = .01
bpy.ops.export_scene.fbx(filepath=f'{OUT}/shoe.fbx', use_selection=True, object_types={'MESH'}, bake_space_transform=True, apply_scale_options='FBX_SCALE_UNITS', mesh_smooth_type='OFF')
if 'look' in sys.argv:
    o.scale = (.01,) * 3; X, L = m.node_tree.nodes, m.node_tree.links; p = next(x for x in X if x.type == 'BSDF_PRINCIPLED')
    def tex(file, colour): t = X.new('ShaderNodeTexImage'); t.image = bpy.data.images.load(os.path.abspath(f'{OUT}/{file}')); t.image.colorspace_settings.name = 'sRGB' if colour else 'Non-Color'; return t
    grey = 'grey' in sys.argv; n = X.new('ShaderNodeNormalMap'); k = tex('shoe_m.png', False); inv = X.new('ShaderNodeMath'); inv.operation = 'SUBTRACT'; inv.inputs[0].default_value = 1; L.new(k.outputs[1], inv.inputs[1])
    if not grey: L.new(tex('shoe_n.jpg', False).outputs[0], n.inputs['Color']); L.new(n.outputs[0], p.inputs['Normal']); L.new(tex('shoe_d.jpg', True).outputs[0], p.inputs['Base Color']); L.new(inv.outputs[0], p.inputs['Roughness'])
    sc = bpy.context.scene; sc.unit_settings.scale_length = 1; sc.render.engine = 'CYCLES'; sc.cycles.samples = 32; sc.cycles.use_denoising = True; sc.render.resolution_x, sc.render.resolution_y = 700, 520; w = bpy.data.worlds.new('w'); sc.world = w; w.use_nodes = True; next(x for x in w.node_tree.nodes if x.type == 'BACKGROUND').inputs[0].default_value = (.4, .42, .46, 1)
    s = bpy.data.objects.new('sun', bpy.data.lights.new('sun', 'SUN')); s.data.energy = 3; s.rotation_euler = Vector((.5, -.6, 1)).to_track_quat('Z', 'Y').to_euler(); sc.collection.objects.link(s); c = bpy.data.objects.new('cam', bpy.data.cameras.new('cam')); sc.collection.objects.link(c); sc.camera = c; c.data.clip_start = .01
    g = bpy.data.meshes.new('floor'); g.from_pydata([(-1, -1, -.038), (1, -1, -.038), (1, 1, -.038), (-1, 1, -.038)], [], [(0, 1, 2, 3)]); sc.collection.objects.link(bpy.data.objects.new('floor', g))
    for name, eye in (('three', (-.32, -.5, .42)), ('top', (.0, -.12, .75)), ('inner', (.62, -.1, .12)), ('far', (.1, .55, 1.1))): c.location = eye; c.data.lens = 60; c.rotation_euler = (Vector((0, -.08, -.005)) - Vector(eye)).to_track_quat('-Z', 'Y').to_euler(); sc.render.filepath = f'{WORK}/{name}.png'; bpy.ops.render.render(write_still=True)
