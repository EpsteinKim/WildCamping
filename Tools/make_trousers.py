"""Blender: the climber's trousers, a leg at a time, as cloth over a leg that bends.
Tools/blender.sh --factory-startup -b -P Tools/make_trousers.py -- sim|pictures|export|trunk|look     work files in ~/Library/Caches/WildCampingWork/trousers

The right leg hangs along -z: hip 0, knee -0.45, ankle -0.89 (the lengths of ClimbSim's legs), front -y, outside -x. Round the thigh 62 cm, the knee 46, the hem 40.
From photographs of climbers in cloth trousers: tight and flat over the kneecap; folds run fanwise out of the hollow of the knee and die before the kneecap; loose under the knee and over the calf; the hem rides up at the back and rests on the shoe; felled seams with two rows of stitches; dust on knee and shin."""
import bpy, sys, os, math, time, numpy as np
from mathutils import Vector, Matrix
args = sys.argv[sys.argv.index('--') + 1:]; WORK = os.path.expanduser('~/Library/Caches/WildCampingWork/trousers'); os.makedirs(WORK, exist_ok=True)
HERE = os.path.dirname(os.path.abspath(__file__)); OUT = os.path.join(HERE, '../Assets/Art/Climb')
KNEE, ANKLE = .45, .89; TOP, HEM = .075, .915
SIDES, RINGS = 72, 150   # at 128 x 272 the same cloth crept up the calf in a hundred little wrinkles, a woollen sock
BENDS = (0, 45, 90, 118); T0 = time.time()
def ramp(x, a, b): t = np.clip((x - a) / (b - a), 0, 1); return t * t * (3 - 2 * t)
def turn(a): c, s = math.cos(a), math.sin(a); return np.array(((1, 0, 0), (0, c, -s), (0, s, c)))   # about x: plus takes the foot backwards
def wrap(a, b): return [(r * b + s, (r + 1) * b + s, (r + 1) * b + (s + 1) % b, r * b + (s + 1) % b) for r in range(a - 1) for s in range(b)]
def mesh(name, v, f, m=None):
    k = bpy.data.meshes.new(name); k.from_pydata([tuple(map(float, x)) for x in v], [], [tuple(map(int, p)) for p in f]); k.polygons.foreach_set('use_smooth', [True] * len(k.polygons)); o = bpy.data.objects.new(name, k); bpy.context.scene.collection.objects.link(o)
    if m: k.materials.append(m)
    return o
def paint(name, col, rough): m = bpy.data.materials.new(name); m.use_nodes = True; p = m.node_tree.nodes['Principled BSDF']; p.inputs['Base Color'].default_value = (*col, 1); p.inputs['Roughness'].default_value = rough; return m
def fresh():
    for o in list(bpy.data.objects): bpy.data.objects.remove(o)
    sc = bpy.context.scene; sc.unit_settings.scale_length = 1; sc.render.engine = 'CYCLES'; sc.cycles.samples = 24; sc.cycles.use_denoising = True; sc.render.resolution_x, sc.render.resolution_y = 560, 700
    w = bpy.data.worlds.new('w'); sc.world = w; w.use_nodes = True; w.node_tree.nodes['Background'].inputs[0].default_value = (.35, .37, .4, 1)
    s = bpy.data.objects.new('sun', bpy.data.lights.new('sun', 'SUN')); s.data.energy = 3; s.data.angle = .05; sc.collection.objects.link(s)
    c = bpy.data.objects.new('cam', bpy.data.cameras.new('cam')); sc.collection.objects.link(c); sc.camera = c; c.data.clip_start = .01; c.data.type = 'ORTHO'; return sc
def shot(name, mid, way, size, sun=None):
    sc = bpy.context.scene; c = sc.camera; way = Vector(way).normalized(); c.data.ortho_scale = size; c.location = Vector(mid) + way * 2; c.rotation_euler = way.to_track_quat('Z', 'Y').to_euler()
    side = way.cross((0, 0, 1)).normalized(); sun = sun or way * .5 - side * .8 + Vector((0, 0, .7))
    bpy.data.objects['sun'].rotation_euler = Vector(sun).to_track_quat('Z', 'Y').to_euler(); sc.render.filepath = f'{WORK}/{name}.png'; bpy.ops.render.render(write_still=True)

# half width, half depth and how far the middle lies in front, by the way down from the hip. Hollower behind the knee than a real leg: flesh gives way there, and between two hard bodies the cloth was caught and the knee came through it.
THIGH = [(.0, .080, .088, .004), (.10, .078, .086, .010), (.20, .072, .079, .012), (.28, .064, .068, .012), (.35, .056, .050, .020), (.41, .054, .040, .020), (.45, .052, .040, .012), (.48, .040, .030, .008), (.495, .015, .013, .004)]
SHIN = [(.405, .015, .013, .008), (.42, .036, .026, .010), (.45, .048, .034, .012), (.49, .050, .036, .012), (.55, .052, .044, .000), (.62, .053, .056, -.016), (.68, .046, .048, -.010), (.76, .037, .039, -.003), (.84, .032, .036, .0), (.89, .035, .044, .002), (.93, .036, .050, .01), (.955, .03, .045, .012)]
def limb(name, cut, m):
    c = np.array(cut); d = np.linspace(c[0, 0], c[-1, 0], 60); a = np.arange(48) / 48 * 2 * math.pi; w, h, f = (np.interp(d, c[:, 0], c[:, i]) for i in (1, 2, 3))
    v = [(math.cos(t) * w[i], math.sin(t) * h[i] - f[i], -d[i]) for i in range(60) for t in a]; o = mesh(name, v, wrap(60, 48) + [tuple(range(48)), tuple(range(59 * 48, 60 * 48))[::-1]], m); return o

def sim():
    sc = fresh(); cloth, skin = paint('cloth', (.13, .115, .09), .85), paint('skin', (.5, .36, .28), .5); rng = np.random.default_rng(6)
    down = np.linspace(TOP, HEM + .035, RINGS); a = np.arange(SIDES) / SIDES * 2 * math.pi   # three and a half centimetres longer than the leg: it lies on the shoe
    r = np.interp(down, (.07, .2, .33, .45, .6, .8, .95), (.099, .092, .080, .074, .071, .066, .064)); front = np.interp(down, (.0, .1, .2, .3, .45, .61, .8, .95), (.004, .010, .012, .010, .004, -.008, -.002, .004))
    v = np.array([(math.cos(t) * r[i] * .98, math.sin(t) * r[i] * 1.02 - front[i], -down[i]) for i in range(RINGS) for t in a])
    # long slanting swells for the folds to start from
    k = rng.normal(size=(22, 7)); k[0] = 0; yy, xx = np.meshgrid(np.linspace(0, 21, RINGS), np.arange(SIDES) * 7 / SIDES, indexing='ij'); xx = (xx + yy * .3) % 7; i, j = np.minimum(yy.astype(int), 20), xx.astype(int) % 7; e = lambda t: t * t * (3 - 2 * t); p, q = e(yy - i), e(xx % 1)
    n = (k[i, j] * (1 - p) + k[i + 1, j] * p) * (1 - q) + (k[i, (j + 1) % 7] * (1 - p) + k[i + 1, (j + 1) % 7] * p) * q; out = v * np.array((1, 1, 0)); v += out / np.linalg.norm(out, axis=1, keepdims=True) * n.reshape(-1, 1) * .0025
    f = wrap(RINGS, SIDES)
    arm = bpy.data.objects.new('a', bpy.data.armatures.new('a')); sc.collection.objects.link(arm); bpy.context.view_layer.objects.active = arm; bpy.ops.object.mode_set(mode='EDIT')
    for name, h, t in (('thigh', 0, KNEE), ('shin', KNEE, ANKLE)): b = arm.data.edit_bones.new(name); b.head, b.tail = (0, 0, -h), (0, 0, -t)
    arm.data.edit_bones['shin'].parent = arm.data.edit_bones['thigh']; bpy.ops.object.mode_set(mode='POSE')
    STILL = 40; rate = 1.6; frame = lambda deg: STILL + round(deg * rate); last = frame(BENDS[-1]) + 12
    for name, share in (('thigh', -.72), ('shin', 1)):   # the thigh comes up as the knee bends, as on a wall
        b = arm.pose.bones[name]; b.rotation_mode = 'AXIS_ANGLE'; ax = np.array(arm.data.bones[name].matrix_local.to_3x3()).T @ np.array((1, 0, 0))
        for deg in (0, BENDS[-1]): b.rotation_axis_angle = (math.radians(deg) * share, *ax); b.keyframe_insert('rotation_axis_angle', frame=frame(deg))
        for c in (arm.animation_data.action.layers[0].strips[0].channelbags[0].fcurves if hasattr(arm.animation_data.action, 'layers') and len(arm.animation_data.action.layers) else arm.animation_data.action.fcurves):
            for key in c.keyframe_points: key.interpolation = 'LINEAR'
    bpy.ops.object.mode_set(mode='OBJECT')
    def rig(o, W):
        for name, w in W.items(): g = o.vertex_groups.new(name=name); [g.add([int(i)], float(w[i]), 'REPLACE') for i in np.flatnonzero(w > 0)]
        o.modifiers.new('rig', 'ARMATURE').object = arm
    def solid(o): m = o.modifiers.new('c', 'COLLISION'); o.collision.thickness_outer = .004; o.collision.cloth_friction = 1.5
    for name, cut in (('thigh', THIGH), ('shin', SHIN)): o = limb(name, cut, skin); rig(o, {name: np.ones(len(o.data.vertices))}); solid(o)
    # the kneecap turns half as far as the shin; the shoe's tongue and toes hold the hem up
    bpy.ops.mesh.primitive_uv_sphere_add(segments=24, ring_count=14); cap = bpy.context.object; cap.scale = (.030, .017, .032); cap.location = (0, -.047, -.447); bpy.ops.object.transform_apply(); cap.data.materials.append(skin); rig(cap, {'thigh': np.full(len(cap.data.vertices), .5), 'shin': np.full(len(cap.data.vertices), .5)}); solid(cap)
    bpy.ops.mesh.primitive_uv_sphere_add(segments=24, ring_count=14); foot = bpy.context.object; foot.scale = (.046, .125, .040); foot.location = (0, -.055, -.945); foot.rotation_euler = (math.radians(14), 0, 0); bpy.ops.object.transform_apply(); foot.data.materials.append(skin); rig(foot, {'shin': np.ones(len(foot.data.vertices))}); solid(foot)
    o = mesh('trousers', v, f, cloth); d = -v[:, 2]; t = ramp(d, KNEE - .06, KNEE + .06); rig(o, {'thigh': 1 - t, 'shin': t}); g = o.vertex_groups.new(name='pin'); g.add(list(range(SIDES * 3)), 1, 'REPLACE')
    # the trousers give at the seat: their upper end comes down the thigh by as much as the bent knee asks for
    o.shape_key_add(name='Basis'); give = o.shape_key_add(name='give'); w = v.copy(); w[:SIDES * 3, 2] -= .035; give.data.foreach_set('co', w.astype(np.float32).ravel())
    for deg, x in ((0, 0), (40, 0), (BENDS[-1], 1)): give.value = x; give.keyframe_insert('value', frame=frame(deg))
    cl = o.modifiers.new('cloth', 'CLOTH'); s = cl.settings; s.quality = 9; s.mass = .28; s.air_damping = 2; s.tension_stiffness = s.compression_stiffness = 40; s.shear_stiffness = 14; s.bending_stiffness = float(os.environ.get('STIFF', '30')); s.bending_damping = .6; s.vertex_group_mass = 'pin'; s.effector_weights.gravity = 1
    cc = cl.collision_settings; cc.collision_quality = 4; cc.distance_min = .002; cc.use_self_collision = True; cc.self_distance_min = .0018; cl.point_cache.frame_start, cl.point_cache.frame_end = 1, last
    got = {}; at = {frame(b) + (0 if b else -1): b for b in BENDS}
    for fr in range(1, last + 1):
        sc.frame_set(fr)
        if fr not in at: continue
        b = at[fr]; ev = o.evaluated_get(bpy.context.evaluated_depsgraph_get()); q = np.empty(len(v) * 3, np.float32); ev.to_mesh().vertices.foreach_get('co', q); q = q.reshape(-1, 3).astype(float); lift, A = math.radians(-.72 * b), math.radians(b)
        got[b] = q @ turn(lift)   # the thigh hanging again
        print('SIM', b, round(time.time() - T0), 's', got[b].min(0).round(3), got[b].max(0).round(3), 'nan' if np.isnan(q).any() else '', flush=True)
        mid = (0, float(q[:, 1].mean()), float(q[:, 2].mean()))
        for n_, way in (('front', (.35, -1, .45)), ('side', (-1, -.15, .1)), ('eye', (.1, -.25, 1))): shot(f'sim-{b}-{n_}', mid, way, 1.0 if b < 60 else .8)
    np.savez(f'{WORK}/sim.npz', sides=SIDES, rings=RINGS, down=down, weight=t, **{f'b{b}': x for b, x in got.items()})
if 'sim' in args: sim()

# ---- the game's leg: which rings and sides of the simulated 150 x 72 it keeps, closest over the knee
ROUND_ = 48; PICK = list(range(0, 44, 5)) + [round(x) for x in np.linspace(45, 81, 30)] + list(range(85, 145, 6)) + [146, 148, 149]   # what the game keeps of the simulated cloth: points round, and rings; the eye is never nearer than half a metre
def thin(a): n = a.shape[1]; s = np.arange(ROUND_) * n / ROUND_; i = s.astype(int); p = (s - i).reshape((1, -1) + (1,) * (a.ndim - 2)); return a[:, i] * (1 - p) + a[:, (i + 1) % n] * p
def load():
    d = np.load(f'{WORK}/sim.npz'); n, r = int(d['sides']), int(d['rings']); t = d['weight'][:, None, None]; K = np.array((0, 0, -KNEE)); q = {b: d[f'b{b}'].reshape(r, n, 3) for b in BENDS}
    # beside and behind the bent knee the simulated cloth stands up in tabs and sharp pockets, which tear when shapes are mixed: rounded there
    soft = np.exp(-((d['down'] - KNEE) / .055) ** 2)[:, None, None]
    for b in BENDS[1:]:
        for _ in range(14): x = q[b]; m = (np.roll(x, 1, 1) + np.roll(x, -1, 1) + np.concatenate([x[:1], x[:-1]]) + np.concatenate([x[1:], x[-1:]])) / 4; q[b] = x + (m - x) * soft * .7
    base = q[0]; shapes = {}; w = d['weight'].reshape(r, n)[..., None, None]
    for b in BENDS[1:]:   # back through the blend of the two bones, as the game bends it
        M = (1 - w) * np.eye(3) + w * turn(math.radians(b)); shapes[b] = np.linalg.solve(M, (q[b] - K)[..., None])[..., 0] + K - base
    return n, r, d['down'], d['weight'].reshape(r, n), q, base, shapes

def export():
    n, r, down, w, q, base, shapes = load(); fresh(); N = ROUND_
    rows = thin(base[PICK]); mid = rows.mean(1, keepdims=True); flat = np.array((1, 1, 0))
    # above, the seat rounds off; below, the doubled hem turns up inside
    seat = [rows[0] + (mid[0] - rows[0]) * flat * s + np.array((0, 0, z)) for z, s in ((.145, .86), (.132, .5), (.105, .2), (.06, .03), (.03, .0))]
    lining = [rows[-1] + (mid[-1] - rows[-1]) * flat * s + np.array((0, 0, z)) for s, z in ((.03, .0006), (.06, .02), (.10, .05))]
    V = np.concatenate([np.stack(seat), rows, np.stack(lining)]); many = len(V); W = np.concatenate([np.zeros((5, N)), thin(w[PICK]), np.ones((3, N))])
    along = 1 - np.concatenate([[.10, .08, .06, .04, .02], np.array(PICK) / (r - 1), [.998, .98, .95]])
    f, U = [], []
    for i in range(many - 1):
        for j in range(N): f.append((i * N + j, (i + 1) * N + j, (i + 1) * N + (j + 1) % N, i * N + (j + 1) % N)); U += [(j / N, along[i]), (j / N, along[i + 1]), ((j + 1) / N, along[i + 1]), ((j + 1) / N, along[i])]
    f.append(tuple(range(N))); U += [(.5 + x / .46, .9 + y / 1.03) for x, y, _ in V[0]]
    for side, name in ((1, 'leg_R'), (-1, 'leg_L')):
        for o in list(bpy.data.objects): bpy.data.objects.remove(o)
        m = np.array((side, 1, 1)) * 100.   # in centimetres, or Unity's normals of the shapes go wrong (ART.md, hands)
        g = [p[::-1] for p in f] if side < 0 else f; uv, at = [], 0
        for p in f: u = U[at:at + len(p)]; at += len(p); uv += u[::-1] if side < 0 else u
        o = mesh('trousers', V.reshape(-1, 3) * m, g, paint('trousers', (.13, .115, .09), .85)); o.data.uv_layers.new(name='UVMap').data.foreach_set('uv', np.array(uv, np.float32).ravel())
        o.shape_key_add(name='Basis')
        for b, d in shapes.items():
            x = thin(d[PICK]); x = np.concatenate([np.repeat(x[:1], 5, 0) * np.array((0, .2, .4, .7, .9))[:, None, None], x, np.repeat(x[-1:], 3, 0)]); s = o.shape_key_add(name=f'bend_{b}'); s.data.foreach_set('co', ((V + x).reshape(-1, 3) * m).astype(np.float32).ravel()); s.value = 0
        a = bpy.data.objects.new('leg', bpy.data.armatures.new('leg')); bpy.context.scene.collection.objects.link(a); bpy.context.view_layer.objects.active = a; bpy.ops.object.mode_set(mode='EDIT')
        for bone, h, t in (('thigh', 0, KNEE), ('shin', KNEE, ANKLE)): e = a.data.edit_bones.new(bone); e.head, e.tail = (0, 0, -h * 100), (0, 0, -t * 100)
        a.data.edit_bones['shin'].parent = a.data.edit_bones['thigh']; bpy.ops.object.mode_set(mode='OBJECT')
        for bone, x in (('thigh', 1 - W.ravel()), ('shin', W.ravel())): vg = o.vertex_groups.new(name=bone); [vg.add([int(i)], float(x[i]), 'REPLACE') for i in np.flatnonzero(x > 0)]
        o.parent = a; o.modifiers.new('rig', 'ARMATURE').object = a; bpy.context.scene.unit_settings.scale_length = .01
        bpy.ops.object.select_all(action='DESELECT'); o.select_set(True); a.select_set(True); bpy.context.view_layer.objects.active = a
        bpy.ops.export_scene.fbx(filepath=f'{OUT}/{name}.fbx', use_selection=True, object_types={'MESH', 'ARMATURE'}, apply_scale_options='FBX_SCALE_UNITS', mesh_smooth_type='OFF', add_leaf_bones=False, bake_anim=False, use_mesh_modifiers=False)
        print('LEG', name, sum(len(p.vertices) - 2 for p in o.data.polygons), 'triangles', 'farthest a shape goes', {b: round(float(np.linalg.norm(d, axis=-1).max()) * 100, 1) for b, d in shapes.items()}, 'cm')

def pictures():
    n, r, down, w, q, base, shapes = load(); W, H = 2048, 4096; ROUND, LONG = .46, float(down[-1] - down[0]); rng = np.random.default_rng(12); HANDS = os.path.join(HERE, '../Assets/Art/Hands/')
    def read(p): i = bpy.data.images.load(os.path.abspath(p)); i.colorspace_settings.name = 'Non-Color'; i.scale(W // 2, W // 2); a = np.empty(W * W, np.float32); i.pixels.foreach_get(a); return np.tile(a.reshape(W // 2, W // 2, 4)[..., :3], (4, 2, 1))   # 23 cm
    def save(name, a, by=2):
        a = np.clip(a, 0, 1).reshape(H // by, by, W // by, by, -1).mean((1, 3)); i = bpy.data.images.new(name, W // by, H // by, alpha=a.shape[2] == 4); i.colorspace_settings.name = 'Non-Color'; p = np.ones((H // by, W // by, 4), np.float32); p[..., :a.shape[2]] = a; i.pixels.foreach_set(p.ravel())
        jpg = a.shape[2] == 3; i.file_format = 'JPEG' if jpg else 'PNG'; i.save(filepath=f"{OUT}/{name}.{'jpg' if jpg else 'png'}", quality=94)
    def noise(nu, nv, slant=0):   # smooth, closed round the leg
        k = rng.normal(size=(nv + 2, nu)); y = np.linspace(0, nv, H)[:, None]; x = (np.arange(W)[None] * nu / W + slant * y) % nu; i, j = np.broadcast_to(y.astype(int), (H, W)), x.astype(int) % nu; e = lambda t: t * t * (3 - 2 * t); p, z = e(y - y.astype(int)), e(x % 1); g = lambda a, b: k[i + a, (j + b) % nu]
        return (g(0, 0) * (1 - p) + g(1, 0) * p) * (1 - z) + (g(0, 1) * (1 - p) + g(1, 1) * p) * z
    u = (np.arange(W)[None] + .5) / W * ROUND; v = (H - np.arange(H)[:, None] - .5) / H * LONG   # metres round from the inside of the leg, and down from the top; the hem is the picture's first row
    h, wear, sewn, rubbed = (np.zeros((H, W), np.float32) for _ in range(4))
    def stitches(across, along, at, only=1., every=.0040):
        nonlocal h, sewn; d = np.abs(across - at); d = np.minimum(d, ROUND - d) if across is u else d; t = along % every / every; thread = np.exp(-(d / .00034) ** 2) * ramp(t, .08, .2) * (1 - ramp(t, .72, .84)) * only; h += -.0006 * np.exp(-(d / .0012) ** 2) * only + .0006 * thread; sewn = np.maximum(sewn, thread)
    end = LONG; h += .0009 * ramp(v, end - .0245, end - .0235); stitches(v, u, end - .0215); stitches(v, u, end - .0035)
    for at in (.0, .5 * ROUND):   # felled seams: outside and inside of the leg
        d = u - at; d = (d + ROUND / 2) % ROUND - ROUND / 2; h += .0009 * (ramp(d, -.0052, -.0044) - ramp(d, .0044, .0052)); rubbed += np.exp(-((np.abs(d) - .0044) / .0011) ** 2); stitches(u, v, (at - .0032) % ROUND); stitches(u, v, at + .0032)
        h += .0007 * np.exp(-(d / .009) ** 2) * noise(9, 95, .02) * np.clip(noise(4, 22) + .3, 0, 1)   # the seam draws the cloth into little puckers
    # a second layer over the knee, from the outer seam to the inner one, sewn on above and below
    up, low = KNEE - .105 - TOP, KNEE + .150 - TOP; front = ((u > .505 * ROUND) & (u < .995 * ROUND)).astype(np.float32); bow = .012 * np.cos((u / ROUND - .75) * 4 * math.pi)
    h += .0014 * front * ramp(v, up - bow - .0006, up - bow + .0002) * (1 - ramp(v, low + bow - .0002, low + bow + .0006))
    for at, s in ((up, -1), (low, 1)): stitches(v - s * bow, u, at - s * .0025, front); stitches(v - s * bow, u, at - s * .0085, front)
    # creases worn in: at the hollow of the knee, at the hip and over the shoe
    hollow = np.exp(-((v + TOP - KNEE) / .07) ** 2) * (1 - .75 * np.exp(-((u / ROUND - .75) / .13) ** 2)); near = hollow + .15 * np.exp(-((v - .03) / .06) ** 2) + .6 * np.exp(-((v - LONG + .06) / .05) ** 2) + .15
    for nu, nv, s, amp in ((6, 34, .06, .0017), (13, 80, -.05, .0007), (30, 160, .03, .00020)): x = noise(nu, nv, s) + .4 * noise(nu * 2, nv * 2, s); ridge = np.exp(-np.abs(x) * 4); h += amp * ridge * near; wear += .25 * np.clip(ridge - .75, 0, 1) * 4 * near
    # the folds that the game's few rings leave out, from the leg bent by 90 degrees
    fine = q[90]; ring = np.arange(r); few = thin(fine[PICK]); few = np.stack([[np.interp(np.arange(n), np.arange(ROUND_ + 1) * n / ROUND_, np.append(row[:, k], row[0, k])) for k in range(3)] for row in few]); few = np.stack([[np.interp(ring, PICK, few[:, k, s]) for s in range(n)] for k in range(3)]).transpose(2, 1, 0)
    def soft(a, s, t):
        def g(s): m = int(3 * s) + 1; k = np.exp(-.5 * (np.arange(-m, m + 1) / s) ** 2); return m, k / k.sum()
        (m, k), (o, l) = g(s), g(t); a = sum(k[i + m] * np.roll(a, i, 1) for i in range(-m, m + 1)); b = np.pad(a, ((o, o), (0, 0)), 'edge'); return sum(l[i] * b[i:i + a.shape[0]] for i in range(2 * o + 1))
    out = np.cross(np.roll(few, -1, 1) - np.roll(few, 1, 1), np.gradient(few, axis=0)); out /= np.linalg.norm(out, axis=-1, keepdims=True) + 1e-9; axis = few.mean(1, keepdims=True); out *= np.sign(((few - axis) * out).sum(-1).mean()); lost = ((fine - few) * out).sum(-1)
    yi = np.clip(v[:, 0] / LONG * (r - 1), 0, r - 1.001); xi = u[0] / ROUND * n; i, j = yi.astype(int), xi.astype(int) % n; p, z = (yi - i)[:, None], (xi % 1)[None]; J = (j + 1) % n
    over = lambda a: (a[i][:, j] * (1 - p) + a[i + 1][:, j] * p) * (1 - z) + (a[i][:, J] * (1 - p) + a[i + 1][:, J] * p) * z
    print('LOST mm', round(1000 * float(np.abs(lost).max()), 1), round(1000 * float(np.abs(lost).mean()), 2)); h = h + soft(np.clip(over(lost) * 1.5, -.005, .005).astype(np.float32), .8 * W / n, .8 * H / r)
    # how deep each place lies in its fold
    deep = over(((np.stack([soft(fine[..., k], 6, 6) for k in range(3)], -1) - fine) * out).sum(-1))
    # ripstop: every 6 mm a thicker thread both ways. A plain weave is finer than a pixel from 1 m, and the leg read as skin
    grid = lambda x, many: np.exp(-(((x * many) % 1 - .5) * 6 / .55) ** 2); rip = np.maximum(grid(u / ROUND, 78), grid(v / LONG, round(LONG / .0059))).astype(np.float32); rip *= np.clip(.55 + .35 * noise(30, 45) + .3 * noise(7, 12), 0, 1); h += .00007 * rip   # the threads show here and there: drawn evenly all over they were a printed grid
    gy = -np.gradient(h, LONG / H, axis=0); gx = (np.roll(h, -1, 1) - np.roll(h, 1, 1)) / (2 * ROUND / W); nn = read(HANDS + 'cloth_n.jpg') * 2 - 1
    N = np.stack([nn[..., 0] * 2 - gx, nn[..., 1] * 2 + gy, np.ones((H, W), np.float32)], -1); N /= np.linalg.norm(N, axis=-1, keepdims=True); save('trousers_n', N * .5 + .5)
    weave = read(HANDS + 'cloth_d.jpg').mean(-1); weave = 1 + (weave / weave.mean() - 1) * 2.4
    shade = 1 - .6 * ramp(deep, .0008, .007); wear = np.clip(wear + .3 * ramp(-deep, .001, .006), 0, 1.4)
    # chalk and rock dust where a climber kneels and leans: over the kneecap, down the shin, on the hem
    kneel = np.exp(-((v + TOP - KNEE - .02) / .055) ** 2 - ((u / ROUND - .75) / .15) ** 2) + .45 * np.exp(-((v + TOP - .66) / .12) ** 2 - ((u / ROUND - .75) / .12) ** 2) + .35 * np.exp(-((LONG - v) / .03) ** 2)
    dust = np.clip(kneel * np.clip(.55 + .5 * noise(9, 20) + .35 * noise(28, 60) + .25 * noise(90, 190), 0, 1.3) * (1 - .6 * ramp(deep, .000, .004)), 0, 1) * .8
    slub = 1 + .03 * noise(260, 40) + .04 * noise(10, 560)   # threads of uneven thickness, down and across
    pale = np.clip(.85 * kneel * (.75 + .3 * noise(9, 20) + .2 * noise(40, 90)) * (.95 + .15 * rip) + .45 * rubbed + .35 * wear, 0, 1)   # the dye goes first where the cloth is rubbed: knee, edges of seams, ridges
    col = np.array((.038, .042, .046), np.float32) * (weave * slub * (1 + .14 * rip) * (1 - .15 * ramp(noise(5, 11), .2, 1.4)))[..., None]
    for much, to in ((.85 * pale, (.182, .192, .200)), (.35 * dust, (.26, .25, .235)), (.8 * sewn, (.20, .205, .21))): col += (np.array(to, np.float32) * weave[..., None] - col) * much[..., None]
    save('trousers_d', np.where(col <= .0031308, col * 12.92, 1.055 * np.clip(col, 1e-6, 1) ** (1 / 2.4) - .055)); save('trousers_m', np.stack([np.zeros((H, W)), shade, np.zeros((H, W)), .22 - .10 * dust + .05 * np.clip(wear, 0, 1)], -1), 4)
    print('PICTURES colour', float(col.mean()), 'height mm', h.min() * 1000, h.max() * 1000, 'deep mm', deep.min() * 1000, deep.max() * 1000)
if 'pictures' in args: pictures()
if 'export' in args: export()

# ---- the jacket over the hips, gathered under the belt of the climbing harness. Whoever looks down at their feet sees its front at the lower edge of the view, and the thighs come out from under it instead of ending in two balls.
# Height over the hips, half width, half depth, how far the middle lies behind the hips: hips to the wall, shoulders away from it.
TRUNK = [(-.10, .180, .130, .045), (.0, .176, .126, .043), (.03, .160, .112, .040), (.072, .160, .112, .045), (.11, .180, .128, .060), (.18, .188, .134, .075), (.28, .190, .135, .095), (.38, .186, .130, .110), (.44, .165, .105, .115)]
def trunk():
    sc = fresh(); c = np.array(TRUNK); S, R = 128, 64; a = np.arange(S) / S * 2 * math.pi; rng = np.random.default_rng(3)
    def ring(z, more): w, d, b = (np.interp(z, c[:, 0], c[:, i]) for i in (1, 2, 3)); return np.stack([np.cos(a) * (w + more), np.sin(a) * (d + more) + b, np.full(S, z)], -1)
    body = mesh('body', np.concatenate([ring(z, -.004) for z in np.linspace(.44, -.10, 40)]), wrap(40, S), paint('skin', (.5, .36, .28), .5)); body.modifiers.new('c', 'COLLISION'); body.collision.thickness_outer = .002; body.collision.cloth_friction = 6
    BELT = (.030, .072); z0 = np.linspace(.44, -.095, R); held = (z0 > BELT[0]) & (z0 < BELT[1]); loose = np.where(held, .001, .012) * (1 - ramp(z0, .40, .44)) + .002
    v = np.stack([ring(z, m) for z, m in zip(z0, loose)]); k = rng.normal(size=(9, 11)); yy, xx = np.meshgrid(np.linspace(0, 7.99, R), np.arange(S) * 11 / S, indexing='ij'); i, j = yy.astype(int), xx.astype(int) % 11; e = lambda t: t * t * (3 - 2 * t); p, q = e(yy - i), e(xx % 1)
    n = (k[i, j] * (1 - p) + k[i + 1, j] * p) * (1 - q) + (k[i, (j + 1) % 11] * (1 - p) + k[i + 1, (j + 1) % 11] * p) * q; v += (v - v.mean(1, keepdims=True)) * np.array((1, 1, 0)) * (n * np.where(held, 0, .02)[:, None])[..., None]
    o = mesh('jacket', v.reshape(-1, 3), wrap(R, S), paint('cloth', (.09, .1, .065), .85)); g = o.vertex_groups.new(name='pin'); g.add([int(r * S + s) for r in np.flatnonzero(held | (np.arange(R) < 2)) for s in range(S)], 1, 'REPLACE')
    # the arms at work pull the jacket up and let it fall again, the breath out of the belt: what is over sinks onto the belt
    o.shape_key_add(name='Basis'); s = o.shape_key_add(name='sink'); w = v.copy(); w[z0 > BELT[1], :, 2] -= .045 * ramp(z0[z0 > BELT[1]], .07, .16)[:, None]; w[:, :, 0] += np.where(z0 > BELT[1], .008 * ramp(z0, .1, .44), 0)[:, None]; s.data.foreach_set('co', w.astype(np.float32).ravel())
    for fr, x in ((1, 0), (60, 1)): s.value = x; s.keyframe_insert('value', frame=fr)
    m = o.modifiers.new('cloth', 'CLOTH'); s = m.settings; s.quality = 9; s.mass = .28; s.air_damping = 2; s.tension_stiffness = s.compression_stiffness = 40; s.shear_stiffness = 14; s.bending_stiffness = 14; s.bending_damping = .6; s.vertex_group_mass = 'pin'
    x = m.collision_settings; x.collision_quality = 4; x.distance_min = .002; x.use_self_collision = True; x.self_distance_min = .002; m.point_cache.frame_start, m.point_cache.frame_end = 1, 90
    for fr in range(1, 91): sc.frame_set(fr)
    q = np.empty(S * R * 3, np.float32); o.evaluated_get(bpy.context.evaluated_depsgraph_get()).to_mesh().vertices.foreach_get('co', q); q = q.reshape(R, S, 3).astype(float)
    for _ in range(5): q += (.5 * (np.roll(q, 1, 1) + np.roll(q, -1, 1)) + .5 * (np.concatenate([q[:1], q[:-1]]) + np.concatenate([q[1:], q[-1:]])) - 2 * q) * .3   # every second line is kept: folds sharper than that tear
    # drawn together under the belt the cloth stands in upright folds, a hand's breadth long, no two alike; over them it hangs smooth
    k = rng.normal(size=(6, 15)); yy, xx = np.meshgrid(np.linspace(0, 4.99, R), (np.arange(S) + .5) * 15 / S, indexing='ij'); i, j = yy.astype(int), xx.astype(int) % 15; p, u = e(yy - i), e(xx % 1); fold = (k[i, j] * (1 - p) + k[i + 1, j] * p) * (1 - u) + (k[i, (j + 1) % 15] * (1 - p) + k[i + 1, (j + 1) % 15] * p) * u
    way = q - q.mean(1, keepdims=True); way[..., 2] = 0; way /= np.linalg.norm(way, axis=-1, keepdims=True); near = np.where(z0 > BELT[1], ramp(z0, BELT[1], BELT[1] + .012) * (1 - ramp(z0, .13, .28)), np.where(z0 < BELT[0], 1 - ramp(z0, .0, BELT[0]), 0)); q += way * (.009 * np.cos(np.clip(abs(fold), 0, 1) * math.pi) * near[:, None] * (1 - .7 * ramp(-z0, .055, .09))[:, None])[..., None]
    # a cord in the hem draws it in a little: left to itself it stood out like a skirt, with a point in the middle where a fold met the edge
    low = ramp(-z0, .045, .09)[:, None, None]; even = q.copy()
    for _ in range(40): even = (np.roll(even, 1, 1) + 2 * even + np.roll(even, -1, 1)) / 4
    q = q * (1 - low) + even * low; q += (q.mean(1, keepdims=True) - q) * np.array((1, 1, 0)) * .07 * low
    print('TRUNK', round(time.time() - T0), 's', q.min((0, 1)).round(3), q.max((0, 1)).round(3), flush=True)
    top = [q[0] + (q[0].mean(0) - q[0]) * np.array((1, 1, 0)) * s + np.array((0, 0, z)) for z, s in ((.037, .8), (.026, .5), (.012, .2))]; hem = [q[-1] + (q[-1].mean(0) - q[-1]) * np.array((1, 1, 0)) * s + np.array((0, 0, z)) for s, z in ((.02, .0005), (.03, .025))]
    rows = list(range(0, R, 2)) + [R - 1]; V = np.concatenate([np.stack(top), q[rows], np.stack(hem)])[:, ::2]; M, N = len(V), S // 2; z = z0[rows]; along = np.concatenate([[.57] * 3, np.where(z > .05, .40 + (z - .05) * .43, z + .095), [.001, .02]]) / .585   # the sleeve's own pictures: once round is 30 cm, its hem at v 0; not the deep folds of its elbow, between 15 and 38 cm
    f = wrap(M, N); U = [x for i in range(M - 1) for j in range(N) for x in ((j / N * 4, along[i]), (j / N * 4, along[i + 1]), ((j + 1) / N * 4, along[i + 1]), ((j + 1) / N * 4, along[i]))]
    U = [(V[i, j % N, 0] / .3, .84 + (V[i, j % N, 1] - .1) / .585) for i, j in ((i, j) for i in range(3) for j0 in range(N) for i, j in ((i, j0), (i + 1, j0), (i + 1, j0 + 1), (i, j0 + 1)))] + U[3 * N * 4:] + [(V[0, j, 0] / .3, .84 + (V[0, j, 1] - .1) / .585) for j in range(N)]; f.append(tuple(range(N)))   # laid flat on top
    # what is sewn on in front: a strip over the zip, the zip, two pockets with flaps and studs. m: metres to the side of the middle, z: height, up: how far it stands off the cloth
    G = q[rows][:, ::2]; cen = G.mean(1); sew = {'jacket': ([], [], []), 'zip': ([], [], [])}
    def on(m, h, up):
        i = np.interp(-h, -z, np.arange(len(z))); a = min(int(i), len(z) - 2); ring_ = G[a] + (G[a + 1] - G[a]) * (i - a); c_ = cen[a] + (cen[a + 1] - cen[a]) * (i - a); g = np.roll(ring_, -(N * 3 // 4 - N // 4), 0)[:N // 2 + 1]; d = np.concatenate([[0], np.cumsum(np.linalg.norm(np.diff(g, axis=0), axis=1))]); d -= d[N // 4]
        x = np.array([np.interp(m, d, g[:, k]) for k in range(3)]); o_ = (x - c_) * np.array((1, 1, 0)); return x + o_ / np.linalg.norm(o_) * up
    def patch(kind, ms, hs, up, bow=0., corner=0.):   # a grid with its rim turned down to the cloth, its two lower corners rounded
        P_, F_, U_ = sew[kind]; ms, hs = (np.array([x[0] - .0015 * np.sign(x[-1] - x[0]), *x, x[-1] + .0015 * np.sign(x[-1] - x[0])]) for x in (ms, hs)); a, b = len(hs), len(ms); s = len(P_); mid_ = ms.mean(); half = np.ptp(ms) / 2
        for i, h in enumerate(hs):
            for j, m in enumerate(ms): rim = i in (0, a - 1) or j in (0, b - 1); sag = bow * (1 - ((m - mid_) / half) ** 2) * (i >= a - 2); dx, dy = abs(m - mid_) - half + corner, hs[-1] + corner - h; t = max(dx, dy) / math.hypot(dx, dy) if dx > 0 and dy > 0 else 1; P_.append(on(mid_ + np.sign(m - mid_) * (half - corner + dx * t) if t < 1 else m, hs[-1] + corner - dy * t - sag if t < 1 else h - sag, -.005 if rim else up))
        uv_ = lambda i, j: (3 + ms[j] / .3, (.40 + (hs[i] - .05) * .43) / .585) if kind == 'jacket' else (hs[i] / .16, .957 + .03 * j / b)
        for i in range(a - 1):
            for j in range(b - 1): c4 = ((i, j), (i + 1, j), (i + 1, j + 1), (i, j + 1)); F_.append([s + x * b + y for x, y in c4]); U_ += [uv_(*x) for x in c4]
    down_ = [x for x in z if .082 < x < .41]; patch('jacket', (-.015, 0, .015), down_, .0025); patch('zip', (-.0035, .0035), down_, .0046); patch('zip', (-.005, .005), (.372, .360), .009); patch('zip', (-.003, .003), (.360, .335), .0065)
    for side in (-1, 1):
        ms = side * .092 + np.array((-.058, -.053, -.046, -.036, -.013, .013, .036, .046, .053, .058)); patch('jacket', ms, (.262, .235, .212, .190, .172, .162, .155, .150), .0022, corner=.022); patch('jacket', ms * 1. + (ms - side * .092) * .05, (.275, .258, .244, .236, .231, .228), .0042, .008, .016); patch('zip', side * .092 + np.array((-.0055, .0055)), (.2325, .2215), .0062)
    P_, F_, U_ = sew['jacket']; f += [tuple(i + M * N for i in p) for p in F_]; U += U_
    # the belt: webbing 42 mm wide, 5 mm thick, round the gathered cloth
    mid = q[held].mean(0)[::2]; c0 = mid.mean(0); b = lambda out, z: (mid - c0) * np.array((1, 1, 0)) * (1 + out / .14) + np.array((c0[0], c0[1], z)); B = np.stack([b(-.004, BELT[0] - .0005), b(.0035, BELT[0]), b(.006, BELT[0] + .002), b(.006, BELT[1] - .002), b(.0035, BELT[1]), b(-.004, BELT[1] + .0005)][::-1])
    fresh(); j_ = mesh('jacket', np.concatenate([V.reshape(-1, 3), P_]) * 100, f, paint('jacket', (.09, .1, .065), .85)); j_.data.uv_layers.new(name='UVMap').data.foreach_set('uv', np.array(U, np.float32).ravel())
    b_ = mesh('belt', B.reshape(-1, 3) * 100, wrap(6, N), paint('belt', (.03, .03, .035), .6)); b_.data.uv_layers.new(name='UVMap').data.foreach_set('uv', np.array([x for i in range(5) for j in range(N) for x in ((j / N * 23, i / 5), (j / N * 23, (i + 1) / 5), ((j + 1) / N * 23, (i + 1) / 5), ((j + 1) / N * 23, i / 5))], np.float32).ravel())
    z_ = mesh('zip', np.array(sew['zip'][0]) * 100, sew['zip'][1], paint('zip', (.02, .02, .022), .5)); z_.data.uv_layers.new(name='UVMap').data.foreach_set('uv', np.array(sew['zip'][2], np.float32).ravel())
    print('TRUNK triangles', *[sum(len(p.vertices) - 2 for p in x.data.polygons) for x in (j_, b_, z_)]); bpy.context.scene.unit_settings.scale_length = .01
    bpy.ops.object.select_all(action='DESELECT'); j_.select_set(True); b_.select_set(True); z_.select_set(True); bpy.context.view_layer.objects.active = j_; bpy.ops.export_scene.fbx(filepath=f'{OUT}/trunk.fbx', use_selection=True, object_types={'MESH'}, bake_space_transform=True, apply_scale_options='FBX_SCALE_UNITS', mesh_smooth_type='OFF')
    for o in (j_, b_, z_): o.scale = (.01,) * 3
    for n, mid_, way, size in (('front', (0, 0, .17), (.4, -1, .3), .8), ('side', (0, 0, .17), (-1, -.1, .2), .8), ('eye', (0, 0, .2), (0, -.25, 1), .6)): shot(f'trunk-{n}', mid_, way, size)
if 'trunk' in args: trunk()

def look():
    """The exported leg with its pictures, bent as the game bends it, on a sheet for the eye beside photographs."""
    names = []
    for deg in (30, 65, 90, 112):
        sc = fresh(); sc.render.resolution_x, sc.render.resolution_y = 700, 800; bpy.ops.import_scene.fbx(filepath=f'{OUT}/leg_R.fbx'); o = next(o for o in bpy.data.objects if o.type == 'MESH'); a = o.parent
        m = o.data.materials[0]; m.use_nodes = True; N, L = m.node_tree.nodes, m.node_tree.links; p = next(x for x in N if x.type == 'BSDF_PRINCIPLED')
        def tex(file, colour): t = N.new('ShaderNodeTexImage'); t.image = bpy.data.images.load(os.path.abspath(f'{OUT}/{file}')); t.image.colorspace_settings.name = 'sRGB' if colour else 'Non-Color'; return t
        nm = N.new('ShaderNodeNormalMap'); L.new(tex('trousers_n.jpg', False).outputs[0], nm.inputs['Color']); L.new(nm.outputs[0], p.inputs['Normal']); p.inputs['Roughness'].default_value = .8; mix = N.new('ShaderNodeMix'); mix.data_type = 'RGBA'; mix.blend_type = 'MULTIPLY'; mix.inputs[0].default_value = 1
        sep = N.new('ShaderNodeSeparateColor'); L.new(tex('trousers_m.png', False).outputs[0], sep.inputs[0]); L.new(tex('trousers_d.jpg', True).outputs[0], mix.inputs[6]); L.new(sep.outputs[1], mix.inputs[7]); L.new(mix.outputs[2], p.inputs['Base Color'])
        for b, k in zip(BENDS[1:], range(1, 4)): lo, hi = BENDS[k - 1], BENDS[k + 1] if k < 3 else 999; o.data.shape_keys.key_blocks[f'bend_{b}'].value = max(0, (deg - lo) / (b - lo) if deg < b else 1 - (deg - b) / (hi - b))
        for bone, share in (('thigh', -.72), ('shin', 1)): b = a.pose.bones[bone]; b.rotation_mode = 'AXIS_ANGLE'; ax = np.array(a.data.bones[bone].matrix_local.to_3x3()).T @ np.array((a.matrix_world.inverted().to_3x3() @ Vector((1, 0, 0))).normalized()); b.rotation_axis_angle = (math.radians(deg) * share, *ax)
        bpy.context.view_layer.update(); lift = math.radians(.72 * deg); knee = Vector((0, -math.sin(lift) * KNEE, -math.cos(lift) * KNEE))
        for n, way, size in (('front', (.45, -1, .5), .8), ('side', (-1, -.2, .25), .8), ('eye', (.15, .55, 1), .5)): shot(f'look-{deg}-{n}', knee, way, size); names.append(f'{WORK}/look-{deg}-{n}.png')
    print('LOOK', *names)
if 'look' in args: look()
