"""Blender: the canvas shelter of the camp: cloth hung by simulation over a rope between two pairs of crossed poles, with its seams, hems, eyelets, knots and stakes.
Tools/blender.sh --factory-startup -b -P Tools/make_tent.py -- Assets/Art/Camp [pictures] [models] [look <folder>]
The cloth is 3.2 m over the ridge (across the picture) and 2.5 m along it. Three widths are sewn together; the seams end at the stakes."""
import sys, os, math
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), 'camp'))
import kit
from kit import *
args = sys.argv[sys.argv.index('--') + 1:]; kit.out = os.path.abspath(args[0]); clean()
HALF, HIGH, SIDE, FOOT, SAG = 1.25, 1.28, 1.02, .05, .03
ACROSS, ALONG = 2 * math.hypot(SIDE, HIGH - FOOT), 2 * HALF
SEAMS = (-HALF / 3, HALF / 3)

# ---------------------------------------------------------------- pictures
def canvas():
    N = 2048; rng = np.random.default_rng(21); m = lambda *r: noise(rng, (N, N), *r); j, i = (np.mgrid[0:N, 0:N] + .5) / N; x, y = (i - .5) * ACROSS, (j - .5) * ALONG; MM = (ACROSS * 1000 / N, ALONG * 1000 / N); down = np.abs(x) / (ACROSS / 2)   # 0 at the ridge, 1 at the hem
    h = np.zeros((N, N)); thick = np.zeros((N, N)); stitch = np.zeros((N, N)); near = np.zeros((N, N)); wob = .0012 * m(8, 60)
    def seam(d, along, wide, layers=1):
        """A strip of doubled cloth `wide` from its middle, sewn twice."""
        nonlocal h, thick, stitch, near
        inside = ease(wide + .0012, wide - .0012, np.abs(d)); h += .9 * layers * inside; thick = np.maximum(thick, inside); near = np.maximum(near, np.exp(-np.maximum(np.abs(d) - wide, 0) / .012))
        for s in (-1, 1):
            line = np.exp(-((d - s * (wide - .0035)) / .0013) ** 2); dash = ease(.12, .3, np.abs((along / .0062) % 1 - .5) * 2 - .0); stitch = np.maximum(stitch, line * (1 - ease(.62, .8, np.abs((along / .0062) % 1 - .5) * 2))); h -= .55 * line
    for s in SEAMS: seam(y - s + wob, x, .0085)
    hem = np.minimum(ACROSS / 2 - np.abs(x), 9); seam(hem - .018, y, .018); end = HALF - np.abs(y); seam(end - .014, x, .014); seam(x, y, .045)
    ring = np.zeros((N, N)); hole = np.zeros((N, N)); rust = np.zeros((N, N))
    for e in (-1, 1):
        for s in (-HALF + .02, *SEAMS, HALF - .02):
            ex, ey = e * (ACROSS / 2 - .02), s; d = np.hypot(x - ex, y - ey); edge = np.abs(s) > 1
            # A patch behind every eyelet: a triangle in the corners, a square with its corners off at the seams.
            p = (np.abs(x - ex) + np.abs(y - ey) * (1 if edge else 1.3)) - (.17 if edge else .10); on = ease(.0012, -.0012, p); h += .8 * on; thick = np.maximum(thick, on)
            for w in (.005, .011): line = np.exp(-((p + w) / .0013) ** 2); stitch = np.maximum(stitch, line * (np.abs((((x - ex) - (y - ey)) / .0088) % 1 - .5) * 2 < .66)); h -= .5 * line
            ring = np.maximum(ring, ease(.0150, .0135, d)); hole = np.maximum(hole, ease(.0062, .0052, d)); h += 1.6 * np.exp(-((d - .010) / .0035) ** 2); rust = np.maximum(rust, np.exp(-np.maximum(d - .013, 0) / .016))
    # It was folded away every autumn: straight creases a hand's breadth apart, soft crumples between them, puckers along every seam.
    fold = np.zeros((N, N))
    for at in np.arange(-1.4, 1.41, .4): fold += np.exp(-np.abs(x - at - .004 * m(70, 5)) / .005) * rng.uniform(.4, 1) * rng.choice((-1, 1)) * np.clip(.6 + .4 * m(60, 60), 0, 1.4)
    for at in np.arange(-1.0, 1.01, .5): fold += np.exp(-np.abs(y - at - .004 * m(5, 70)) / .005) * rng.uniform(.4, 1) * rng.choice((-1, 1)) * np.clip(.6 + .4 * m(60, 60), 0, 1.4)
    crumple = sum(w * np.abs(m(r, r)) for r, w in ((46, 2.6), (21, 1.2), (10, .4))); pucker = near * m(16, 5) * .9
    # What holds the cloth pulls it into folds: broad and low, high side beside low side, fanning out from every eyelet and from the ends of the ridge, wider and higher the farther off until they die away.
    pull = np.zeros((N, N)); wander = .10 * m(60, 60) + .03 * m(18, 18)
    def fan(ex, ey, turn, reach, steep, seed):
        """Folds from a point; `turn` is the way into the cloth. Their height grows with the distance, so that they are as steep near the point as far from it."""
        g = np.random.default_rng(seed); d = np.hypot(x - ex, y - ey); a = (np.arctan2(y - ey, x - ex) - turn + math.pi) % TAU - math.pi; b = a + wander * ease(.05, .4, d); wave_ = np.interp(b, np.linspace(-1.9, 1.9, 256), blur(g.standard_normal(256), 9)); wave_ = wave_ / wave_.std()
        far = reach * (.55 + .45 * np.cos(a)) * np.clip(1 + .35 * np.interp(b, np.linspace(-1.9, 1.9, 64), blur(g.standard_normal(64), 3) * 2.5), .3, 2); return wave_ * steep * d * 1000 * np.exp(-(d / np.maximum(far, .02)) ** 1.3) * ease(.012, .05, d) * ease(1.85, 1.35, np.abs(a))
    for e in (-1, 1):
        for k, s in enumerate((-HALF + .02, *SEAMS, HALF - .02)): pull += fan(e * (ACROSS / 2 - .02), s, (0 if e < 0 else math.pi) + e * .7 * np.sign(s) * (abs(s) > 1), .36 if abs(s) < 1 else .55, .036, 50 + k + 10 * (e > 0))
    for q in (-1, 1):
        for e in (-1, 1): pull += fan(0, q * (HALF - .01), -q * math.pi / 2, .62, .017, 80 + q) * ((x * e) > 0)
    slack = 1.7 * m(130, 26) * ease(.1, .5, down) * ease(1.05, .7, down) + 1.1 * m(60, 60)   # and between them it hangs in long shallow waves from the ridge down
    height = h + 1.5 * pull + slack + .8 * fold - .8 * crumple + pucker + .1 * m(1, 1)
    # Olive drab, bleached along the ridge and on the sunny side, dark and stained at the foot.
    base = linear(np.array((86, 81, 63)) / 255); pale = linear(np.array((121, 114, 92)) / 255); sun = np.clip(.62 - .55 * down + .18 * (x > 0) + .12 * m(150, 150) + .05 * m(30, 30), 0, 1); c = mix(np.broadcast_to(base, (N, N, 3)), pale, sun)
    c = c * (1 + .03 * m(.6, 24) + .03 * m(24, .6) + .055 * m(.7, .7) + .02 * m(2, 2))[..., None]; c = mix(c, pale * 1.12, np.clip(np.abs(fold) * .16, 0, .4))   # yarns lighter and darker than their neighbours: salt and pepper three steps off
    # Rain runs down it and leaves tide marks; mud splashes up from the ground; mildew where it stayed damp.
    runs = noise(rng, (N, N), 5, 170); c = mix(c, c * .8, np.clip(runs * .28 - .3, 0, .5) * ease(.3, .8, down)); tide = m(75, 75) + .12 * m(9, 9); c = mix(c, c * np.array((.72, .64, .5)), (np.exp(-((tide - .9) / .16) ** 2) * .08 * np.clip(.5 + .5 * m(30, 30), 0, 1) + ease(.9, 1.3, tide) * .12))
    low = ease(.80, 1.02, down + .035 * m(26, 26) + .02 * m(7, 7)); mud = linear(np.array((92, 78, 58)) / 255); c = mix(c, mud, low * .62); spots = ease(2.1, 3.0, m(1.1, 1.1) + .5 * m(12, 12) + 1.2 * ease(.72, 1, down)); c = mix(c, mud * .8, spots * .5 * ease(.62, .8, down)); mould = ease(2.1, 2.7, m(1.5, 1.5)) * ease(.4, 1.4, m(60, 60) + .5 * down); c = mix(c, np.array((.02, .022, .016)), mould * .55)
    c = mix(c, c * .62, np.clip(near * .32 * (1 - thick * .5), 0, 1)); c = mix(c, linear(np.array((168, 156, 122)) / 255), stitch * .35); c = mix(c, np.array((.16, .055, .018)), (rust * .5 * (1 - ring) * np.clip(.7 + .4 * m(6, 6), 0, 1)))
    brass = np.array((.42, .27, .10)) * (1 + .25 * m(3, 3))[..., None]; c = mix(c, brass, ring); c = mix(c, np.array((.004, .004, .003)), hole)
    save('tarp_d.jpg', srgb(c)); save('tarp_n.jpg', bumps(height, MM)); k = mask(np.clip(1 - .35 * near * (1 - thick) - .5 * hole, 0, 1), np.clip(.16 - .05 * low + .02 * m(20, 20), .05, .3) * (1 - ring) + .5 * ring); k[..., 0] = ring * .9 * (1 - hole); k[..., 2] = 1 - ring; save('tarp_m.png', k)
    save('tarp_t.png', np.clip(.5 + .5 * thick + .25 * low + ring, 0, 1)[::2, ::2])   # how much light the cloth keeps back
def weave():
    """Plain canvas seen close, 64 threads to the picture (48 mm), in the way HDRP wants a detail map: R grey, G normal up, B smoothness, A normal across."""
    N = 1024; n = 32; rng = np.random.default_rng(3); j, i = (np.mgrid[0:N, 0:N] + .5) / N; u, v = i * n * 2, j * n * 2; tu, tv = 1 + .16 * np.interp(np.floor(u), np.arange(64), rng.standard_normal(64)), 1 + .16 * np.interp(np.floor(v), np.arange(64), rng.standard_normal(64)); over_ = (np.floor(u) + np.floor(v)) % 2
    a, b = np.abs(np.sin(math.pi * u)) ** .6 * tu, np.abs(np.sin(math.pi * v)) ** .6 * tv; fib = noise(rng, (N, N), 9, .8) * (1 - over_) + noise(rng, (N, N), .8, 9) * over_
    h = np.where(over_ > 0, a * (.45 + .55 * b), b * (.45 + .55 * a)) + .06 * fib; nn = bumps(h * .30, (48 / N,) * 2); g = .5 + .20 * (h - h.mean()) / h.std() * .5 + .03 * fib + .035 * noise(rng, (N, N), 1, 160) + .035 * noise(rng, (N, N), 160, 1)
    k = np.stack([g, nn[..., 1], .5 + 0 * g, nn[..., 0]], -1); save('weave.png', k)
def rope():
    """Three strands laid to the right, one turn to the picture, with loose hairs."""
    W, L = 256, 512; rng = np.random.default_rng(4); j, i = (np.mgrid[0:L, 0:W] + .5); a, z = i / W, j / L; q = (a + z) * 3; p = q % 1; r = np.sqrt(np.clip(1 - (2 * p - 1) ** 2, 0, 1)); f = noise(rng, (L, W), 1.2, 1.2); yarn = .5 + .5 * np.sin(TAU * (p * 5 - z * 9)); h = 1.5 * r + .16 * yarn * r + .06 * f
    c = mix(np.broadcast_to(np.array((.335, .25, .145)), (L, W, 3)), np.array((.10, .068, .036)), np.clip(1 - r * 1.05, 0, 1) * .85) * (.86 + .22 * yarn + .09 * f)[..., None]; c = mix(c, c.mean(-1, keepdims=True) * np.array((1.1, .98, .8)), .35)
    save('cord_d.jpg', srgb(c)); save('cord_n.jpg', bumps(h, (22 / W, 24 / L))); save('cord_m.png', mask(np.clip(.35 + .75 * r, 0, 1), np.full((L, W), .12)))
if 'pictures' in args: canvas(); weave(); rope(); print('TENT PICTURES', flush=True)

# ---------------------------------------------------------------- the cloth
NX, NY = 156, 120
def ridge(y): return HIGH - SAG * (1 - (y / HALF) ** 2)
def hung():
    rng = np.random.default_rng(6); V, F, U = [], [], []
    for j in range(NY + 1):
        for i in range(NX + 1):
            s, t = i / NX * 2 - 1, j / NY * 2 - 1; a = abs(s); y = t * HALF; bump = .010 * perlin.noise(Vector((s * 5, t * 6, 1))) * min(1, 6 * a * (1 - a) + .3); out_ = Vector((HIGH - FOOT, 0, SIDE)).normalized()
            p = Vector((s * SIDE, y, ridge(y) * (1 - a) + FOOT * a)) + Vector((math.copysign(out_.x, s), 0, out_.z)) * bump * (a > 0); V.append(p)
            if i < NX and j < NY: F.append((j * (NX + 1) + i, j * (NX + 1) + i + 1, (j + 1) * (NX + 1) + i + 1, (j + 1) * (NX + 1) + i)); U += [(q / NX, r / NY) for q, r in ((i, j), (i + 1, j), (i + 1, j + 1), (i, j + 1))]
    o = mesh('cloth', V, F, U, ['tarp'], sharp=180)
    pins = [j * (NX + 1) + NX // 2 for j in range(NY + 1)] + [j * (NX + 1) + i for i in (0, 1, NX - 1, NX) for q in (0, NY // 3, 2 * NY // 3, NY) for j in (max(0, q - 1), q, min(NY, q + 1))]
    g = o.vertex_groups.new(name='pin'); g.add(pins, 1, 'REPLACE'); bpy.ops.mesh.primitive_plane_add(size=8); floor = bpy.context.object; floor.modifiers.new('c', 'COLLISION'); floor.collision.thickness_outer = .004
    # The cloth is cut a little larger than the rope and the stakes hold it: it falls in soft folds and sags between the stakes.
    m = o.modifiers.new('cloth', 'CLOTH'); s = m.settings; s.quality = 10; s.mass = .6; s.tension_stiffness = s.compression_stiffness = 45; s.shear_stiffness = 18; s.bending_stiffness = .5; s.vertex_group_mass = 'pin'; s.air_damping = 3; s.shrink_min = -.032; m.collision_settings.distance_min = .004; m.point_cache.frame_end = 120
    for i in range(1, 121): scene.frame_set(i)
    e = o.evaluated_get(bpy.context.evaluated_depsgraph_get()); b = bpy.data.meshes.new_from_object(e); w = bpy.data.objects.new('cloth', b); scene.collection.objects.link(w); bpy.data.objects.remove(o); bpy.data.objects.remove(floor); scene.frame_set(1); b.polygons.foreach_set('use_smooth', [True] * len(b.polygons)); return w

def cord(points, r=.0035, sides=7, steps=4): return tube(curve(points, steps) if steps else points, r, sides, 'cord', None, r * 7.5, 1)
def turns(centre, axis, a, b, n, pitch, r=.0035, start=0, per=9):
    """Rope wound `n` times round an axis; a and b: the half widths of what it goes round."""
    axis = Vector(axis).normalized(); u = axis.orthogonal().normalized() if not isinstance(a, tuple) else (Vector(a[1]) - axis * Vector(a[1]).dot(axis)).normalized(); wa = a[0] if isinstance(a, tuple) else a; v = axis.cross(u); c = Vector(centre)
    return tube([c + u * math.cos(q) * wa + v * math.sin(q) * b + axis * (q / TAU - n / 2) * pitch for q in np.linspace(start, start + TAU * n, int(per * n) + 1)], r, 7, 'cord', None, r * 7.5)
def stake(at, away, seed):
    """Cut from a stem: a point below, a notch for the rope, bruised on top. Leans away from the pull."""
    at, away = Vector(at), Vector(away).normalized(); lean = (Vector((0, 0, 1)) + away * .42).normalized(); top, foot = at + lean * .085, at - lean * .22; rng = np.random.default_rng(seed); line = [top.lerp(foot, t) for t in (0, .015, .05, .12, .17, .185, .215, .25, .5, .8, 1)]; r = [.0105, .0135, .014, .014, .0135, .009, .0092, .0135, .013, .009, .0015]
    o = tube(line, r, 9, 'pole', 'split', .5, .4, .12, seed, start=rng.random()); return o, at + lean * .028
def tied(a, b, seed):
    """From an eyelet or a pole to a stake: a loop round the stake and back up to a sliding hitch on the standing part."""
    a, b = Vector(a), Vector(b); d = b - a; long = d.length; n = d.normalized(); s = n.cross(Vector((0, 0, 1))).normalized(); parts = []; hang = .012 * long; line = [a + d * t - Vector((0, 0, hang * 4 * t * (1 - t))) for t in np.linspace(0, 1, 9)]
    if long < .4: parts.append(cord([a + s * .004, a + d * .5 + s * .010, b + s * .013, b + n * .015, b - s * .013, a + d * .5 - s * .010, a - s * .004], .0028, 6, 3)); return parts
    h = a + d * (1 - .34 / long * 1.0) - Vector((0, 0, hang * .6)); parts.append(cord([*line[:-2], h, b + s * .014 - n * .03, b + n * .016 + s * .003, b - s * .014 - n * .03, h - s * .009], .0035)); parts.append(turns(h, n, .0072, .0072, 4.5, .0072)); parts.append(cord([h - s * .008 + n * .015, h - s * .02 - n * .01 - Vector((0, 0, .012)), h - s * .018 - n * .03 - Vector((0, 0, .05))], .0033)); return parts

if 'models' in args:
    cloth = hung(); P = np.array([v.co[:] for v in cloth.data.vertices]).reshape(NY + 1, NX + 1, 3); q = P[:, :NX // 2 + 1]; flat = lambda A: float(np.abs(A - (A[:, :1] + (A[:, -1:] - A[:, :1]) * np.linspace(0, 1, A.shape[1])[None, :, None])).max()); print('SAG', round(flat(q), 3), 'hem', (P[:, 0, 0].max() - P[:, 0, 0].min()).round(3), flush=True); print('CLOTH', P.min((0, 1)).round(3), P.max((0, 1)).round(3), flush=True); hard, thin = [], []
    # The rope sewn into the hem makes the edge as thick as it looks; it shows the hem's own cloth.
    for i, u in ((0, .0008), (NX, .9992)): o = tube(P[::2, i], .0045, 6, 'tarp'); l = o.data.uv_layers[0].data; [setattr(q, 'uv', (u + (q.uv[0] - .5) * .001, q.uv[1] * .3 / ALONG)) for q in l]; hard.append(o)
    for j, v in ((0, .001), (NY, .999)): o = tube(P[j, ::2], .003, 5, 'tarp'); l = o.data.uv_layers[0].data; [setattr(q, 'uv', (q.uv[1] * .3 / ACROSS, v + (q.uv[0] - .5) * .001)) for q in l]; hard.append(o)
    n = 0
    for e in (-1, 1):
        y = e * (HALF + .05); up = []
        for s in (-1, 1):
            a, b = Vector((s * (SIDE + .10), y + e * .02 + s * .0, -.2)), Vector((-s * .075, y + s * .022, HIGH + .13)); hard += branch([a.lerp(b, t) for t in np.linspace(0, 1, 6)], .024, .0155, 30 + n, 14, 8); up.append((b - a).normalized()); n += 1
        x = Vector((0, y, HIGH + .003)); thin.append(turns(x, (0, 0, 1), (.036, (1, 0, 0)), .043, 6, .0074, .0036, .4)); thin.append(turns(x + Vector((0, 0, .002)), (1, 0, 0), (.026, (0, 0, 1)), .012, 3, .0074, .0034, 1.2)); thin.append(cord([x + Vector((.03, e * .035, -.01)), x + Vector((.045, e * .05, -.05)), x + Vector((.04, e * .052, -.12))]))
        for s in (-1, 1): at, notch = stake((s * 1.3, e * (HALF + .92), 0), (s, e, 0), n * 3); thin.append(at); thin += tied(x + Vector((s * .02, e * .03, .02)), notch, n); n += 1
    thin.append(cord([(0, q * (HALF + .05), HIGH + .004 - SAG * (1 - min(1, abs(q)) ** 2) - .003) for q in np.linspace(-1, 1, 9)], .0045, 7))
    for s, i in ((-1, 0), (1, NX)):
        for q, j in ((-1, 0), (-1 / 3, NY // 3), (1 / 3, 2 * NY // 3), (1, NY)): at, notch = stake((s * (SIDE + .15), q * (HALF + .03), .0), (s, q * .4, 0), 60 + n); thin.append(at); thin += tied(Vector(P[j, i]) + Vector((-s * .016, 0, .012)), notch, n); n += 1
    hard, thin = join('hard', hard), join('thin', thin); lods = []
    # The last one is what one bumps into and what rain falls on: without ropes and stakes, over which nobody should be caught.
    for soft, stiff, fine in ((5600, 2700, 3700), (2400, 1100, 1500), (420, 420, 0)): lods.append(join('tarp', [thinned(cloth, 'c', soft), thinned(hard, 'h', stiff)] + ([thinned(thin, 't', fine)] if fine else []))); lods[-1].data.set_sharp_from_angle(angle=math.radians(70))
    for o in (cloth, hard, thin): bpy.data.objects.remove(o)
    export('tarp', lods)

if 'look' in args:
    clean(); [bpy.data.meshes.remove(m) for m in list(bpy.data.meshes)]; folder = args[args.index('look') + 1]; sky((.8, 0, .9), 4.2); bpy.ops.import_scene.fbx(filepath=f'{kit.out}/tarp.fbx')
    for o in bpy.data.objects:
        if '_LOD' in o.name: o.hide_render = not o.name.endswith('LOD0')
    dress(); shoot(folder + '/tent.jpg', (2.4, -3.4, 1.65), (0, 0, .55), 50); shoot(folder + '/tent-side.jpg', (3.1, .9, 1.65), (.3, 0, .55), 50); shoot(folder + '/tent-corner.jpg', (1.7, -1.9, .8), (.95, -1.25, .15), 42); shoot(folder + '/tent-cross.jpg', (.45, -2.0, 1.6), (0, -1.28, 1.2), 34)
print('TENT DONE')
