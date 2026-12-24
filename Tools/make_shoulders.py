"""Blender: the upper part of the climber's jacket, from the zip's end to both upper arms, as one cloth over a chest whose arms come up.
Tools/blender.sh --factory-startup -b -P Tools/make_shoulders.py -- sim|make|look     work files in ~/Library/Caches/WildCampingWork/shoulders

The frame of make_trousers.py's trunk: hips 0, up z, front -y, right -x. Before, a sleeve ended in a ball and a capsule led from it to the trunk: two balloons at the lower edge of the view.
From photographs of jackets with an arm raised: chest and sleeve are one cloth, no ball; the armhole is a seam that curves from the shoulder to the armpit; folds run fanwise out of the armpit, up to the collar and down to the elbow;
the sleeve is widest at the armpit; over a raised arm the cloth lies taut and hangs below."""
import bpy, bmesh, sys, os, math, time, numpy as np
from mathutils import Vector, Matrix
from mathutils.kdtree import KDTree
args = sys.argv[sys.argv.index('--') + 1:]; WORK = os.path.expanduser('~/Library/Caches/WildCampingWork/shoulders'); os.makedirs(WORK, exist_ok=True)
HERE = os.path.dirname(os.path.abspath(__file__)); OUT = os.path.join(HERE, '../Assets/Art/Climb'); T0 = time.time()
unit = lambda v: np.asarray(v, float) / np.linalg.norm(v)
SEAT = np.array((-.190, -.010, .495))   # the right shoulder: in the middle of where the climber's go on the north wall (up .44 to .56, from 7 cm behind the hips to 21 before them)
HANGS, RAISED = unit((-.80, -.30, -.50)), unit((-.22, -.90, -.30))   # the upper arm before and after; RAISED, the middle of how they lie there, is the one the model is saved with (StandInLegs.Raised)
LOW, REACH = .310, .125                         # where it begins on the trunk; how far the simulated sleeve goes down the arm
SEAM, ROUND = .002, .0635                       # the armhole of the game's model: there it lies round the end of the arm's own sleeve, whose first ring is 5.5 to 6.1 cm from its middle. Further down that sleeve sags to one side, and the two cut through each other raggedly
INWARD = unit(np.array((1, 0, 0)) - RAISED[0] * RAISED); TILT = .034
def ring(r):
    """Where the armhole lies along the arm and how wide it is, for points off the arm's axis by r: slanted as a tailor cuts it, further down the arm towards the chest, or the cloth of the chest is crumpled up behind it."""
    a = np.clip(r @ INWARD / (np.linalg.norm(r, axis=-1) + 1e-9), 0, 1) ** 1.5; return SEAM + TILT * a, ROUND - .003 * a
MIRROR = np.array((-1, 1, 1))
TRUNK = [(.24, .189, .1345, .087), (.28, .190, .135, .095), (.33, .189, .133, .102), (.38, .186, .130, .110), (.42, .180, .122, .105), (.46, .150, .100, .100), (.49, .105, .075, .100)]
def ramp(x, a, b): t = np.clip((x - a) / (b - a), 0, 1); return t * t * (3 - 2 * t)
def fresh():
    for o in list(bpy.data.objects): bpy.data.objects.remove(o)
    sc = bpy.context.scene; sc.frame_set(1); sc.unit_settings.scale_length = 1; return sc
def paint(name, col, rough): m = bpy.data.materials.new(name); m.use_nodes = True; p = next(n for n in m.node_tree.nodes if n.type == 'BSDF_PRINCIPLED'); p.inputs['Base Color'].default_value = (*col, 1); p.inputs['Roughness'].default_value = rough; return m
def mesh(name, v, f, m=None):
    k = bpy.data.meshes.new(name); k.from_pydata([tuple(map(float, x)) for x in v], [], [tuple(map(int, p)) for p in f]); k.polygons.foreach_set('use_smooth', [True] * len(k.polygons)); o = bpy.data.objects.new(name, k); bpy.context.scene.collection.objects.link(o)
    if m: k.materials.append(m)
    return o
def loft(rings):
    n = len(rings[0]); v = np.concatenate(rings + [rings[0].mean(0, keepdims=True), rings[-1].mean(0, keepdims=True)]); k = len(rings) * n
    return v, [(r * n + s, r * n + (s + 1) % n, (r + 1) * n + (s + 1) % n, (r + 1) * n + s) for r in range(len(rings) - 1) for s in range(n)] + [(k, (s + 1) % n, s) for s in range(n)] + [(k + 1, (len(rings) - 1) * n + s, (len(rings) - 1) * n + (s + 1) % n) for s in range(n)]
def capsule(a, b, ra, rb, n=32):
    a, b = np.asarray(a, float), np.asarray(b, float); y = unit(b - a); x = unit(np.cross(y, (0, 0, 1) if abs(y[2]) < .9 else (1, 0, 0))); z = np.cross(y, x); t = np.arange(n) / n * 2 * math.pi; ring = lambda c, r: c + r * (np.cos(t)[:, None] * x + np.sin(t)[:, None] * z)
    e = np.linspace(-math.pi / 2, 0, 7)[1:]; return loft([ring(a + y * ra * math.sin(k), ra * math.cos(k)) for k in e] + [ring(b - y * rb * math.sin(k), rb * math.cos(k)) for k in e[::-1]])
def chest(more):
    a = np.arange(64) / 64 * 2 * math.pi; return loft([np.stack([np.cos(a) * (w + more), np.sin(a) * (d + more) + b, np.full(64, z)], -1) for z, w, d, b in TRUNK])
def get(o): e = o.evaluated_get(bpy.context.evaluated_depsgraph_get()).to_mesh(); q = np.empty(len(e.vertices) * 3, np.float32); e.vertices.foreach_get('co', q); f = [tuple(p.vertices) for p in e.polygons]; return q.reshape(-1, 3).astype(float), f
def shot(name, mid, way, size, sun=(-.5, -.5, 1)):
    sc = bpy.context.scene; c = bpy.data.objects.new('c', bpy.data.cameras.new('c')); sc.collection.objects.link(c); way = Vector(way).normalized(); c.location = Vector(mid) + way * 2; c.rotation_euler = way.to_track_quat('Z', 'Y').to_euler(); c.data.type = 'ORTHO'; c.data.ortho_scale = size; sc.camera = c
    l = bpy.data.objects.new('l', bpy.data.lights.new('l', 'SUN')); l.data.energy = 3.5; l.data.angle = .1; l.rotation_euler = Vector(sun).to_track_quat('Z', 'Y').to_euler(); sc.collection.objects.link(l)
    w = sc.world or bpy.data.worlds.new('w'); sc.world = w; w.use_nodes = True; next(n for n in w.node_tree.nodes if n.type == 'BACKGROUND').inputs[0].default_value = (.35, .38, .42, 1)
    sc.render.engine = 'CYCLES'; sc.cycles.samples = 24; sc.render.resolution_x, sc.render.resolution_y = 900, 700; sc.render.filepath = f'{WORK}/{name}.png'; bpy.ops.render.render(write_still=True); bpy.data.objects.remove(c); bpy.data.objects.remove(l)

def sim():
    sc = fresh(); skin, cloth = paint('skin', (.5, .36, .28), .5), paint('cloth', (.105, .118, .078), .85); rng = np.random.default_rng(5); parts = []
    # the cloth: chest, slope of the shoulders and both sleeves grown together, with the arms hanging
    parts.append(chest(.014))
    for m in (np.ones(3), MIRROR):
        s = SEAT * m; parts += [capsule((0, .115, .478), s + (0, 0, .004), .074, .064), capsule(s * (.45, 1, 1) + np.array((0, .085, -.09)), s + np.array((0, .02, -.015)), .092, .076), capsule(s, s + HANGS * m * (REACH + .09), .078, .066)]
    v = np.concatenate([p[0] for p in parts]); at = np.cumsum([0] + [len(p[0]) for p in parts]); o = mesh('jacket', v, [tuple(i + k for i in q) for p, k in zip(parts, at) for q in p[1]], cloth)
    m = o.modifiers.new('r', 'REMESH'); m.mode = 'VOXEL'; m.voxel_size = float(os.environ.get('VOXEL', '.0085')); m = o.modifiers.new('s', 'SMOOTH'); m.iterations = 14; m.factor = .5
    v, f = get(o); bpy.data.objects.remove(o); f = np.array(f)
    side = np.where(v[:, 0] < 0, 1, -1); seat = np.stack([SEAT if x > 0 else SEAT * MIRROR for x in (1, -1)])[(side < 0).astype(int)]; way = np.stack([HANGS, HANGS * MIRROR])[(side < 0).astype(int)]; t = ((v - seat) * way).sum(1); aside = np.linalg.norm(v - seat - t[:, None] * way, axis=1); arm = (t > .02) & (aside < .11) & (off(v) > 1.12)
    keep = (v[:, 2] > LOW) | arm; keep &= ~(arm & (t > REACH + .012) & (np.abs(v[:, 0]) > .258)); keep &= ~((np.hypot(v[:, 0], v[:, 1] - .115) < .062) & (v[:, 2] > .50)); q = keep[f].all(1); f = f[q]
    used = np.unique(f); new = np.full(len(v), -1); new[used] = np.arange(len(used)); v, f, t, arm, side = v[used], new[f], t[used], arm[used], side[used]
    # cut straight: the points of the edge go to the line of the cut
    rim = np.zeros(len(v), bool); pairs = np.sort(np.concatenate([np.stack([f[:, k], f[:, (k + 1) % 4]], 1) for k in range(4)]), 1); u, many = np.unique(pairs, axis=0, return_counts=True); rim[u[many == 1]] = True
    ways = np.where(side[:, None] > 0, HANGS, HANGS * MIRROR); m = rim & arm & (np.abs(v[:, 0]) > .24); v[m] += ((REACH + .010 - t[m])[:, None] * ways[m]); m = rim & ~arm & (v[:, 2] < LOW + .02); v[m, 2] = LOW; m = rim & (v[:, 2] > .47) & ~arm; r_ = v[m] - (0, .115, 0); v[m, :2] = (r_[:, :2] / np.linalg.norm(r_[:, :2], axis=1, keepdims=True)) * .066 + (0, .115)
    for _ in range(6):   # and along it evenly
        e = u[many == 1]; q = np.zeros_like(v); n_ = np.zeros(len(v)); np.add.at(q, e[:, 0], v[e[:, 1]]); np.add.at(q, e[:, 1], v[e[:, 0]]); np.add.at(n_, e.ravel(), 1); m = n_ > 0; v[m] = .5 * v[m] + .5 * q[m] / n_[m, None]
    # where the cloth is held: its open edges and two rows beside them
    b = bmesh.new(); [b.verts.new(x) for x in v]; b.verts.ensure_lookup_table(); b.verts.index_update(); [b.faces.new([b.verts[i] for i in p]) for p in f]; edge = np.zeros(len(v), bool)
    for e in b.edges:
        if len(e.link_faces) == 1: edge[[x.index for x in e.verts]] = True
    near = edge.copy()
    for _ in range(2): near[np.unique(f[near[f].any(1)])] = True
    b.free(); print('CLOTH', len(v), 'points', int(edge.sum()), 'on an edge', v.min(0).round(3), v.max(0).round(3), flush=True)
    v0 = v.copy(); v = v + unit_all(v - np.array((0, .1, .42))) * (rng.normal(size=len(v)) * .0004)[:, None]
    a = bpy.data.objects.new('a', bpy.data.armatures.new('a')); sc.collection.objects.link(a); bpy.context.view_layer.objects.active = a; bpy.ops.object.mode_set(mode='EDIT')
    e = a.data.edit_bones.new('chest'); e.head, e.tail = (0, .1, .3), (0, .1, .45)
    for n, m in (('upper_R', np.ones(3)), ('upper_L', MIRROR)): e = a.data.edit_bones.new(n); e.head, e.tail = SEAT * m, (SEAT + HANGS * .3) * m
    bpy.ops.object.mode_set(mode='POSE'); LAST = 75
    for n, m in (('upper_R', np.ones(3)), ('upper_L', MIRROR)):
        b = a.pose.bones[n]; b.rotation_mode = 'QUATERNION'; rest = a.data.bones[n].matrix_local.to_3x3(); turn = Vector(HANGS * m).rotation_difference(Vector(RAISED * m))
        for fr in range(1, LAST + 1): x = min(1, max(0, (fr - 6) / (LAST - 20))); g = turn.copy(); g = type(g)().slerp(g, x) if x < 1 else g; b.rotation_quaternion = (rest.inverted() @ g.to_matrix() @ rest).to_quaternion(); b.keyframe_insert('rotation_quaternion', frame=fr)
    bpy.ops.object.mode_set(mode='OBJECT')
    def rig(o, W):
        for n, w in W.items(): g = o.vertex_groups.new(name=n); [g.add([int(i)], float(w[i]), 'REPLACE') for i in np.flatnonzero(w > 0)]
        o.modifiers.new('rig', 'ARMATURE').object = a
    def solid(o): o.modifiers.new('c', 'COLLISION'); o.collision.thickness_outer = .002; o.collision.cloth_friction = 4
    solid(mesh('chest', *chest(-.002), skin))
    for n, m in (('upper_R', np.ones(3)), ('upper_L', MIRROR)):
        s = SEAT * m; solid(mesh('girdle', *capsule((0, .115, .478), s, .060, .048), skin)); solid(mesh('side', *capsule(s * (.45, 1, 1) + np.array((0, .085, -.09)), s + np.array((0, .02, -.013)), .076, .056), skin))
        k = mesh('arm', *capsule(s, s + HANGS * m * .30, .053, .047), skin); rig(k, {n: np.ones(len(k.data.vertices))}); solid(k)
    o = mesh('jacket', v, f, cloth); w = ramp(t, -.03, .06) * ramp(np.abs(v0[:, 0]), .13, .2) * ramp(off(v0), 1.05, 1.25); W = {'upper_R': w * (side > 0), 'upper_L': w * (side < 0), 'chest': 1 - w}; rig(o, W); g = o.vertex_groups.new(name='pin'); g.add([int(i) for i in np.flatnonzero(near)], 1, 'REPLACE')
    # the trunk's cloth comes up with the arms: what is over lies in folds between armpit and chest
    o.shape_key_add(name='Basis'); s = o.shape_key_add(name='up'); q = v.copy(); q[:, 2] += np.where(near & (v0[:, 2] < LOW + .02) & ~arm, .022, 0); s.data.foreach_set('co', q.astype(np.float32).ravel())
    for fr, x in ((1, 0), (LAST - 14, 1)): s.value = x; s.keyframe_insert('value', frame=fr)
    m = o.modifiers.new('cloth', 'CLOTH'); s = m.settings; s.quality = 9; s.mass = .28; s.air_damping = 2; s.tension_stiffness = s.compression_stiffness = 40; s.shear_stiffness = 14; s.bending_stiffness = float(os.environ.get('STIFF', '45')); s.bending_damping = .6; s.vertex_group_mass = 'pin'; s.effector_weights.gravity = 1
    x = m.collision_settings; x.collision_quality = 4; x.distance_min = .002; x.use_self_collision = True; x.self_distance_min = .002; m.point_cache.frame_start, m.point_cache.frame_end = 1, LAST + 20
    for fr in range(1, LAST + 21): sc.frame_set(fr)
    q, _ = get(o); print('SIM', round(time.time() - T0), 's', 'nan' if np.isnan(q).any() else '', q.min(0).round(3), q.max(0).round(3), flush=True)
    np.savez(f'{WORK}/sim.npz', v0=v0, v=q, f=f, edge=edge, arm=arm)
    for n, way in (('front', (.25, -1, .35)), ('eye', (0, -.25, 1)), ('side', (-1, -.4, .4))): shot(f'sim-{n}', (0, .02, .46), way, .62)
def off(p): c = np.array(TRUNK); w, d, b = (np.interp(p[:, 2], c[:, 0], c[:, k]) for k in (1, 2, 3)); return np.hypot(p[:, 0] / (w + .014), (p[:, 1] - b) / (d + .014))   # 1 on the chest, more off it: the side under the armpit stays with the chest
unit_all = lambda a: a / np.linalg.norm(a, axis=-1, keepdims=True)
if 'sim' in args: sim()

def make():
    d = np.load(f'{WORK}/sim.npz'); v, v0, f = d['v'].copy(), d['v0'], d['f']; side = np.where(v0[:, 0] < 0, 1, -1); flip = np.where(side[:, None] > 0, 1., MIRROR); many = int(os.environ.get('MANY', '2880'))
    # its ends go under: the lower one into the trunk, the sleeves' into the arms' own sleeves, so no edge stands out
    # cut in the pose it was sewn in, where the sleeve hangs clear of the chest; its ring then goes to the armhole, what lies behind it follows
    p = v * flip; s0 = v0 * flip - SEAT; t0 = s0 @ HANGS; CUT = .055; on = (t0 > 0) & (np.linalg.norm(s0 - t0[:, None] * HANGS, axis=1) < .12) & (np.abs(v0[:, 0]) > .172) & (off(v0) > 1.08)
    f = f[~(on & (t0 > CUT))[f].any(1)]; pairs = np.sort(np.concatenate([np.stack([f[:, k], f[:, (k + 1) % 4]], 1) for k in range(4)]), 1); u, many_ = np.unique(pairs, axis=0, return_counts=True); rim = np.zeros(len(v), bool); rim[u[many_ == 1]] = True; rim &= on & (t0 > CUT - .03)
    t = (p - SEAT) @ RAISED; far = p - SEAT - t[:, None] * RAISED; wide_ = np.linalg.norm(far, axis=1); near = np.where(on, ramp(t0, .005, CUT - .004), 0); near[rim] = 1
    to, wide2 = ring(far); p += (SEAT + (to - np.where(rim, 0, np.maximum(CUT - t0, .004)) * .5)[:, None] * RAISED + far * (wide2 / wide_)[:, None] - p) * near[:, None]
    # ironed towards the ring, or the cloth pushed back there lies in torn-looking flaps
    e = np.unique(np.sort(np.concatenate([np.stack([f[:, k], f[:, (k + 1) % 4]], 1) for k in range(4)]), 1), axis=0); count = np.maximum(np.bincount(e.ravel(), minlength=len(p)), 1)[:, None]; soft = (np.where(rim, 0, near) ** .5)[:, None]
    for _ in range(40):
        mid = np.zeros_like(p); np.add.at(mid, e[:, 0], p[e[:, 1]]); np.add.at(mid, e[:, 1], p[e[:, 0]]); p += (mid / count - p) * soft * .6
    t = (p - SEAT) @ RAISED
    low = (1 - ramp(v0[:, 2], LOW + .004, LOW + .034)) * (~on); axis = np.stack([np.zeros(len(p)), np.full(len(p), .105), p[:, 2]], -1); p += (axis - p) * (low * .13)[:, None]; v = p * flip
    a_ = np.arctan2(far @ unit(np.cross(RAISED, (0, 0, 1))), far @ unit(np.array((0, 0, 1)) - RAISED[2] * RAISED)); hem = np.stack([np.where(on, t - ring(p - SEAT - t[:, None] * RAISED)[0] + SEAM, -.5), a_ * ROUND, np.zeros(len(v))], -1)   # how far from the armhole, and round it
    used = np.unique(f); new = np.full(len(v), -1); new[used] = np.arange(len(used)); f = new[f]; v, v0, flip, hem, rim, on, t = v[used], v0[used], flip[used], hem[used], rim[used], on[used], t[used]
    sc = fresh(); fine = mesh('fine', v, f); m = fine.modifiers.new('s', 'SMOOTH'); m.iterations = 2; m.factor = .5; m = fine.modifiers.new('u', 'SUBSURF'); m.levels = m.render_levels = 1; a_ = fine.data.attributes.new('p0', 'FLOAT_VECTOR', 'POINT'); a_.data.foreach_set('vector', (v0 + .5).astype(np.float32).ravel()); a_ = fine.data.attributes.new('hem', 'FLOAT_VECTOR', 'POINT'); a_.data.foreach_set('vector', (hem + .5).astype(np.float32).ravel())
    o = mesh('Yoke', v, f); m = o.modifiers.new('s', 'SMOOTH'); m.iterations = 4; m.factor = .5; m = o.modifiers.new('d', 'DECIMATE'); m.ratio = many / (2 * len(f)); m.use_collapse_triangulate = True; lv, lf = get(o); bpy.data.objects.remove(o); lf = np.array(lf)
    # the armhole's edge turned in, or one looks past it at the sleeve's end
    e = np.concatenate([np.stack([lf[:, k], lf[:, (k + 1) % 3]], 1) for k in range(3)]); have = {(int(a), int(b)) for a, b in e}; m_ = np.where(lv[:, :1] < 0, 1., MIRROR); q = lv * m_ - SEAT; k_ = q @ RAISED; r_ = q - k_[:, None] * RAISED; last = {}; more, turned = [], []
    # thinning and smoothing drew the edge in, and it cut through the sleeve in ragged slivers: back on to its ring
    wide_ = np.linalg.norm(r_, axis=1); edge = np.zeros(len(lv), bool); edge[[i for a, b in have if (b, a) not in have for i in (a, b)]] = True; edge &= (k_ > -.022) & (k_ < .06) & (wide_ < .09); to, wide2 = ring(r_); close = ~edge & (wide_ < wide2 + .002) & (wide_ > .045) & (k_ > to - .004) & (k_ < to + .015)
    k_ = np.where(edge, to, np.where(close, to - .004, k_)); r_ = np.where(edge[:, None], r_ / wide_[:, None] * wide2[:, None], r_); lv = np.where((edge | close)[:, None], (SEAT + k_[:, None] * RAISED + r_) * m_, lv); print('RING', edge.sum(), 'points on it,', close.sum(), 'pushed back')
    def inner(i):
        if i not in last: last[i] = len(lv) + len(more); more.append((SEAT + RAISED * (k_[i] - .010) + r_[i] / np.linalg.norm(r_[i]) * .061) * m_[i])
        return last[i]
    for a, b in have:
        if (b, a) not in have and edge[a] and edge[b]: turned += [(b, a, inner(a)), (b, inner(a), inner(b))]
    print('LIP', len(turned), 'triangles'); lv = np.concatenate([lv, np.array(more)]); lf = np.concatenate([lf, np.array(turned)])
    tree = KDTree(len(v)); [tree.insert(x, i) for i, x in enumerate(v)]; tree.balance(); l0 = np.array([np.mean([v0[i] for _, i, _ in tree.find_n(x, 4)], 0) for x in lv])
    # pieces as a tailor cuts them: front and back, met over the shoulder and down the side
    piece = lambda c: np.where(c[..., 1] < .115 - .14 * ramp(np.abs(c[..., 0]), .13, .21), 0, 1)
    P = piece(l0[lf].mean(1)); o = mesh('Yoke', lv, lf, paint('cloth', (.105, .118, .078), .85)); bpy.context.view_layer.objects.active = o; o.select_set(True)
    # single triangles left in the wrong piece join their neighbours
    b = bmesh.new(); b.from_mesh(o.data); b.faces.ensure_lookup_table()
    for _ in range(4):
        for q in b.faces:
            n = [P[e.link_faces[0].index if e.link_faces[1] is q else e.link_faces[1].index] for e in q.edges if len(e.link_faces) == 2]
            if n and n.count(P[q.index]) <= 1: P[q.index] = max(set(n), key=n.count)
    for e in b.edges: e.seam = bool(len(e.link_faces) == 2 and P[e.link_faces[0].index] != P[e.link_faces[1].index])
    b.to_mesh(o.data); b.free(); o.data.uv_layers.new(name='UVMap'); bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT'); bpy.ops.uv.unwrap(method='ANGLE_BASED', margin=.004); bpy.ops.uv.select_all(action='SELECT'); bpy.ops.uv.average_islands_scale(); bpy.ops.object.mode_set(mode='OBJECT')
    L = o.data.uv_layers[0].data; uv = np.empty(len(L) * 2, np.float32); L.foreach_get('uv', uv); uv = uv.reshape(-1, 3, 2); uv[P == 1] *= .45; L.foreach_set('uv', uv.ravel())   # nobody sees the back
    bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT'); bpy.ops.uv.select_all(action='SELECT'); bpy.ops.uv.pack_islands(rotate=True, margin=.006); bpy.ops.object.mode_set(mode='OBJECT'); L = o.data.uv_layers[0].data; q = np.empty(uv.size, np.float32); L.foreach_get('uv', q); uv = q.reshape(-1, 3, 2)
    A3 = np.linalg.norm(np.cross(lv[lf[:, 1]] - lv[lf[:, 0]], lv[lf[:, 2]] - lv[lf[:, 0]]), axis=1); cross = lambda a, b: a[:, 0] * b[:, 1] - a[:, 1] * b[:, 0]; A2 = np.abs(cross(uv[:, 1] - uv[:, 0], uv[:, 2] - uv[:, 0])) + 1e-12
    S = 2048; wide = {k: math.sqrt(A3[P == k].sum() / A2[P == k].sum()) / S for k in range(2)}; print('LOW', len(lf), 'triangles, px/cm', {k: round(.01 / x) for k, x in wide.items()}, 'filled', round(float(A2.sum() / 2), 2), flush=True)
    # ---- bakes from the fine cloth
    sc.render.engine = 'CYCLES'; sc.cycles.samples = 1
    def bake(kind, make=None, samples=1, **k):
        i = bpy.data.images.new('b', S, S, alpha=False, float_buffer=True); i.colorspace_settings.name = 'Non-Color'; i.generated_color = (-9, -9, -9, 1); mat = o.data.materials[0]; N = mat.node_tree.nodes; n = N.new('ShaderNodeTexImage'); n.image = i; N.active = n; fm = bpy.data.materials.new('f'); fm.use_nodes = True; fine.data.materials.clear(); fine.data.materials.append(fm)
        if make: T = fm.node_tree; e = T.nodes.new('ShaderNodeEmission'); T.links.new(make(T), e.inputs[0]); T.links.new(e.outputs[0], next(x for x in T.nodes if x.type == 'OUTPUT_MATERIAL').inputs[0])
        sc.cycles.samples = samples; bpy.ops.object.select_all(action='DESELECT'); fine.select_set(True); o.select_set(True); bpy.context.view_layer.objects.active = o
        bpy.ops.object.bake(type=kind, use_selected_to_active=True, cage_extrusion=.006, max_ray_distance=.014, margin=12, use_clear=False, **k); x = np.empty(S * S * 4, np.float32); i.pixels.foreach_get(x); N.remove(n); bpy.data.images.remove(i); return x.reshape(S, S, 4)[..., :3]
    def at(name): return lambda T: (n := T.nodes.new('ShaderNodeAttribute'), setattr(n, 'attribute_name', name), n.outputs['Vector'])[2]
    p0 = bake('EMIT', at('p0')); hem = bake('EMIT', at('hem')) - .5; there = p0[..., 2] > .6; p0 = np.where(there[..., None], p0 - .5, 0); n = bake('NORMAL', normal_space='TANGENT') * 2 - 1; n[~there] = (0, 0, 1); sc.world = sc.world or bpy.data.worlds.new('w'); sc.world.light_settings.distance = .07; shade = bake('AO', samples=64)[..., 0]; shade = np.where(there, shade, .35); print('BAKED', round(time.time() - T0), 's', there.mean().round(2), flush=True)
    K = piece(p0); mpp = np.vectorize(wide.get)(K).astype(np.float32); rng = np.random.default_rng(8)
    # ---- what is sewn: the armhole, the strip over the zip and the zip, worked out in metres on the cloth as it was cut
    h = np.zeros((S, S), np.float32); wear = h.copy(); x, y, z = (p0[..., i] for i in range(3)); hole = np.where(there, hem[..., 0], -9) - SEAM; round_ = hem[..., 1]
    def stitches(across, along, every=.0042): nonlocal h, wear; d = np.abs(across); t = along % every / every; thread = np.exp(-(d / .0004) ** 2) * ramp(t, .08, .2) * (1 - ramp(t, .72, .84)); h += -.0006 * np.exp(-(d / .0013) ** 2) + .0006 * thread; wear += .5 * thread
    wave = lambda a, k, s: sum(np.sin(a * k * q + s * q * 7) / q for q in (1, 1.7, 2.9))
    h += .0010 * (1 - ramp(-hole, .0105, .0112)); stitches(hole + .0030, round_); stitches(hole + .0088, round_); h += .0008 * np.exp(-((hole + .012) / .010) ** 2) * wave(round_, 520, 1) * .5; wear += .35 * np.exp(-(hole / .0009) ** 2)
    front = (y < .115) & (np.abs(x) < .03); h += .0011 * front * (1 - ramp(np.abs(x), .0150, .0156)); stitches(np.where(front, np.abs(x) - .0125, 9), z); teeth = front * (1 - ramp(np.abs(x), .0042, .0048)); h += teeth * (.0016 + .0007 * np.sin(z * 2 * math.pi / .0022) * np.sign(x + 1e-9)); h += .0006 * front * np.exp(-((np.abs(x) - .02) / .009) ** 2) * wave(z, 430, 2) * .5
    # creases worn in at the armpit and over the front of the shoulder
    def noise(k, stretch): g = np.random.default_rng(k); w = g.normal(size=(5, 3)) * stretch; s = g.uniform(0, 6.3, 5); return sum(np.sin(p0 @ w[i] + s[i] + 1.3 * np.sin(p0 @ w[(i + 1) % 5] * .7)) for i in range(5)) / 2.2
    near = np.exp(-(hole / .05) ** 2) * (1 - ramp(z, .44, .50)) + .12
    for k, s, amp in ((3, np.array((60, 60, 130)), .0007), (4, np.array((150, 150, 260)), .0003)): r = np.exp(-np.abs(noise(k, s)) * 5); h += amp * r * near; wear += .25 * np.clip(r - .75, 0, 1) * 4 * near
    ok = there.copy()
    for s in ((0, 1), (0, -1), (1, 1), (1, -1)): ok &= np.roll(there & True, s[1], s[0]) & (np.roll(K, s[1], s[0]) == K)
    gx = np.where(ok, (np.roll(h, -1, 1) - np.roll(h, 1, 1)) / (2 * mpp), 0); gy = np.where(ok, (np.roll(h, -1, 0) - np.roll(h, 1, 0)) / (2 * mpp), 0)
    HANDS = os.path.join(HERE, '../Assets/Art/Hands/')
    def tile(p): i = bpy.data.images.load(os.path.abspath(HANDS + p)); i.colorspace_settings.name = 'Non-Color'; w, k = i.size; a = np.empty(w * k * 4, np.float32); i.pixels.foreach_get(a); a = a.reshape(k, w, 4)[..., :3]; r, c = np.mgrid[:S, :S]; return a[(r * mpp / .30 * k).astype(int) % k, (c * mpp / .30 * w).astype(int) % w]
    nn = tile('cloth_n.jpg') * 2 - 1; flat = 1 - teeth[..., None]; e = np.stack([n[..., 0] / np.maximum(n[..., 2], .2) - gx, n[..., 1] / np.maximum(n[..., 2], .2) - gy], -1) + nn[..., :2] * 2 * flat; e = np.concatenate([e, np.ones((S, S, 1))], -1); e /= np.linalg.norm(e, axis=-1, keepdims=True)
    def save(name, a, by, png=False):
        a = np.clip(a, 0, 1).reshape(S // by, by, S // by, by, -1).mean((1, 3)); i = bpy.data.images.new(name, S // by, S // by, alpha=png); i.colorspace_settings.name = 'Non-Color'; q = np.ones((S // by, S // by, 4), np.float32); q[..., :a.shape[2]] = a; i.pixels.foreach_set(q.ravel()); i.file_format = 'PNG' if png else 'JPEG'; i.save(filepath=f"{OUT}/{name}.{'png' if png else 'jpg'}", quality=94)
    save('shoulders_n', e * .5 + .5, 1); weave = tile('cloth_d.jpg').mean(-1); weave = 1 + (weave / weave.mean() - 1) * 1.8; dirt = 1 - .08 * ramp(noise(9, np.full(3, 25.)), .1, 1.2)
    c = np.array((.105, .118, .078), np.float32) * (weave * dirt * (1 + .45 * np.clip(wear, 0, 1.3)))[..., None]; c = c * (1 - teeth[..., None]) + np.array((.02, .02, .022)) * teeth[..., None]; c = np.clip(c, 1e-6, 1); c = np.where(c <= .0031308, c * 12.92, 1.055 * c ** (1 / 2.4) - .055); save('shoulders_d', c, 2)
    save('shoulders_m', np.stack([np.zeros((S, S)), np.clip(shade * 1.1, 0, 1), np.zeros((S, S)), .20 + .1 * np.clip(wear, 0, 1) + .2 * teeth], -1), 2, True)
    # ---- the game's model: three bones, and it is saved with both arms up
    t = ((lv * np.where(l0[:, :1] < 0, 1., MIRROR) - SEAT) @ RAISED); w = np.where(np.linalg.norm(lv * np.where(l0[:, :1] < 0, 1., MIRROR) - SEAT - t[:, None] * RAISED, axis=1) < .13, ramp(t, -.125, -.004), 0) * np.maximum(ramp(off(l0), 1.0, 1.15), ramp(l0[:, 2], .42, .46))
    b = bmesh.new(); b.from_mesh(o.data); near = [[e.other_vert(q).index for e in q.link_edges] for q in b.verts]; b.free()
    for _ in range(4): w = np.array([.5 * w[i] + .5 * np.mean(w[k]) for i, k in enumerate(near)])
    W = {'chest': 1 - w, 'upper_R': w * (l0[:, 0] < 0), 'upper_L': w * (l0[:, 0] >= 0)}
    o.data.vertices.foreach_set('co', (lv * 100).astype(np.float32).ravel()); o.data.update(); bpy.data.objects.remove(fine); a = bpy.data.objects.new('shoulders', bpy.data.armatures.new('shoulders')); sc.collection.objects.link(a); bpy.ops.object.select_all(action='DESELECT'); bpy.context.view_layer.objects.active = a; bpy.ops.object.mode_set(mode='EDIT')
    e = a.data.edit_bones.new('chest'); e.head, e.tail = (0, 10, 30), (0, 10, 45)
    for k, m in (('upper_R', np.ones(3)), ('upper_L', MIRROR)): e = a.data.edit_bones.new(k); e.head, e.tail = SEAT * m * 100, (SEAT + RAISED * .3) * m * 100; e.parent = a.data.edit_bones['chest']
    bpy.ops.object.mode_set(mode='OBJECT')
    for k, x in W.items(): g = o.vertex_groups.new(name=k); [g.add([int(i)], float(x[i]), 'REPLACE') for i in np.flatnonzero(x > .001)]
    o.parent = a; o.modifiers.new('rig', 'ARMATURE').object = a; sc.unit_settings.scale_length = .01; a.select_set(True); o.select_set(True)
    bpy.ops.export_scene.fbx(filepath=f'{OUT}/shoulders.fbx', use_selection=True, object_types={'MESH', 'ARMATURE'}, apply_scale_options='FBX_SCALE_UNITS', mesh_smooth_type='OFF', add_leaf_bones=False, bake_anim=False, use_mesh_modifiers=False); print('MADE', round(time.time() - T0), 's', flush=True)
if 'make' in args: make()

def look():
    sc = fresh(); bpy.ops.import_scene.fbx(filepath=f'{OUT}/shoulders.fbx'); o = next(o for o in bpy.data.objects if o.type == 'MESH'); m = o.data.materials[0]; m.use_nodes = True; N, L = m.node_tree.nodes, m.node_tree.links; p = next(x for x in N if x.type == 'BSDF_PRINCIPLED')
    def tex(file, colour): t = N.new('ShaderNodeTexImage'); t.image = bpy.data.images.load(os.path.abspath(f'{OUT}/{file}')); t.image.colorspace_settings.name = 'sRGB' if colour else 'Non-Color'; return t
    nm = N.new('ShaderNodeNormalMap'); L.new(tex('shoulders_n.jpg', False).outputs[0], nm.inputs['Color']); L.new(nm.outputs[0], p.inputs['Normal']); L.new(tex('shoulders_d.jpg', True).outputs[0], p.inputs['Base Color']); p.inputs['Roughness'].default_value = .85
    a = o.parent
    for k in ('rest', 'low', 'high'):
        for n in ('upper_R', 'upper_L'):
            b = a.pose.bones[n]; b.rotation_mode = 'QUATERNION'; s = np.ones(3) if n == 'upper_R' else MIRROR; to = {'rest': RAISED, 'low': unit((-.45, -.55, -.70)), 'high': unit((-.25, -.70, .67))}[k] * s; rest = (a.matrix_world.to_3x3().normalized() @ a.data.bones[n].matrix_local.to_3x3()).normalized(); b.rotation_quaternion = (rest.inverted() @ Vector(RAISED * s).rotation_difference(Vector(to)).to_matrix() @ rest).to_quaternion()
        bpy.context.view_layer.update()
        for n, way in (('front', (.3, -1, .45)), ('eye', (0, -.25, 1))): shot(f'look-{k}-{n}', (0, .02, .44), way, .62)
if 'look' in args: look()
