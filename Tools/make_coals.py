"""Blender: the coals of the camp fire: a heap in the middle (coals.fbx) and the flat bed raked out for grilling (coals_raked.fbx, 36 cm). One material, `coal`, one 2k set.
Tools/blender.sh --factory-startup -b -P Tools/make_coals.py -- Assets/Art/Camp [look <folder>]   (after make_firewood.py: its char.png lies on every lump)
coal_m: R metal, G occlusion, B where it glows (deep in the gaps, in the checks, underneath), A smoothness; read by Heat.hlsl where _Burn.w is 1.
As the real thing: a few burnt-off stubs of 8 to 13 cm, blocks of 2 to 6 cm that broke along the grain and few crumbs, corners burnt round, checked across every centimetre, a skin of pale ash except where they rubbed, half sunk in fine ash, red only where they shelter each other."""
import sys, os, math
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), 'camp'))
import kit
from kit import *
args = sys.argv[sys.argv.index('--') + 1:]; kit.out = os.path.abspath(args[0]); clean(); BIG = 10   # Bullet wants things larger than coals

def ground(kind, x, y):
    """The ash they lie in."""
    r = np.hypot(x, y) + .022 * np.sin(3 * np.arctan2(y, x) + 1) + .012 * np.sin(5 * np.arctan2(y, x))
    if kind == 'ash': return .034 * (1 - (np.hypot(x, y) / .5) ** 2) - .03 * (np.hypot(x, y) > .49) + .004 * np.array([perlin.noise(Vector((a * 9, b * 9, 2))) for a, b in zip(np.ravel(x), np.ravel(y))]).reshape(np.shape(x))
    if kind == 'coals': return ground('ash', x, y) + .012 * np.clip(1 - (r / .215) ** 2, -2, 1)   # a drift on the floor of the hearth
    top, wide = .010, .140
    return top * np.clip(1 - (r / wide) ** 2, -4, 1) + .0022 * np.array([perlin.noise(Vector((a * 28, b * 28, 3))) for a, b in zip(np.ravel(x), np.ravel(y))]).reshape(np.shape(x))

class Lump:
    """A block of charred wood, its grain along x, about one across."""
    def __init__(s, seed, stub=False):
        g = s.g = np.random.default_rng(seed); n = np.concatenate([np.repeat(np.eye(3), 2, 0) * np.tile([1, -1], 3)[:, None] + g.normal(0, .17, (6, 3)), g.normal(0, 1, (4, 3))]); s.n = n / np.linalg.norm(n, axis=1)[:, None]
        s.d = np.concatenate([np.repeat([g.uniform(.5, .78), g.uniform(.36, .5), g.uniform(.3, .46)], 2) * g.uniform(.88, 1.12, 6), g.uniform(.42, .7, 4)]); s.cracks = g.uniform(-.45, .45, 3); s.seed = seed; s.stub = stub
        if stub: s.d[:2] = g.uniform(.95, 1.3, 2); s.d[2:6] = g.uniform(.36, .46, 4); s.d[6:] = g.uniform(.5, .8, 4); s.cracks = g.uniform(-1, 1, 5)
    def points(s, q, fine):
        q = q * ((2.6, 1, 1) if s.stub else (1, 1, 1)); q = q / np.linalg.norm(q, axis=1)[:, None]; r = (np.clip(q @ s.n.T, 0, None) / s.d) ** 9; p = q * (r.sum(1) ** (-1 / 9))[:, None]; off = np.array([.05 * perlin.noise(Vector(a * 3 + s.seed)) + (.022 * perlin.noise(Vector(a * 9 + s.seed)) + .009 * perlin.noise(Vector((a[0] * 9, a[1] * 30, a[2] * 30))) if fine else 0) for a in p])
        if fine: off -= sum(.05 * np.exp(-((p[:, 0] - c + .03 * np.sin(p[:, 1] * 9 + k) + .02 * np.sin(p[:, 2] * 14)) / .022) ** 2) for k, c in enumerate(s.cracks))
        if s.stub: t = np.clip(np.abs(p[:, 0]) / 1.1 + .25 * np.array([perlin.noise(Vector(a * 2.5 + s.seed + 9)) for a in p]), 0, 1); p = p * np.stack([1 - .14 * t ** 6, 1 - .5 * t ** 4, 1 - .55 * t ** 4], 1)   # burnt through, not sawn
        return p * (1 + off)[:, None]
    def skin(s, q):
        """Across and along the grain on the face a point lies on, for the picture of charred wood."""
        w = np.abs(q) / (np.abs(q).max(0) * (1.02 if s.stub else 1.2, 1, 1)); end = w[:, 0] > w[:, 1:].max(1); return np.stack([np.where(w[:, 1] > w[:, 2], q[:, 2], q[:, 1]), np.where(end, q[:, 2], q[:, 0])], 1)
def ico(level): bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=level); o = bpy.context.object; v = np.array([q.co[:] for q in o.data.vertices]); f = [tuple(p.vertices) for p in o.data.polygons]; bpy.data.objects.remove(o); return v, f
FINE, ROUGH = ico(5), ico(3); shapes = []
for k in range(16):
    l = Lump(k, k > 11); o = mesh('rough', l.points(ROUGH[0], False), ROUGH[1], [(0, 0)] * (3 * len(ROUGH[1])), ['coal'], sharp=180); low = [thinned(o, 'low', n) for n in ((190, 90) if k > 11 else (72, 26))]; shapes.append((l.points(FINE[0], True), *[(np.array([q.co[:] for q in t.data.vertices]), [tuple(p.vertices) for p in t.data.polygons]) for t in low])); [bpy.data.objects.remove(q) for q in (o, *low)]

def piled(kind, count, wide, seed):
    """Dropped from the hand, so that they lie on each other as they fell."""
    g = np.random.default_rng(seed); scene.gravity = (0, 0, -9.81 * 3); 
    if not scene.rigidbody_world: bpy.ops.rigidbody.world_add()
    scene.rigidbody_world.point_cache.frame_end = 200; scene.rigidbody_world.substeps_per_frame = 20; scene.frame_set(1)
    n = 40; xy = np.stack(np.meshgrid(np.linspace(-.4, .4, n), np.linspace(-.4, .4, n)), -1).reshape(-1, 2); base = mesh('base', np.c_[xy, ground(kind, xy[:, 0], xy[:, 1])] * BIG, [(j * n + i, j * n + i + 1, (j + 1) * n + i + 1, (j + 1) * n + i) for j in range(n - 1) for i in range(n - 1)], [(0, 0)] * (4 * (n - 1) ** 2), ['coal']); only(base); bpy.ops.rigidbody.object_add(type='PASSIVE'); base.rigid_body.collision_shape = 'MESH'; base.rigid_body.friction = 1; bodies = []
    for k in range(count):
        s = int(g.integers(12)); size = g.uniform(.030, .042) if k % 6 == 0 else g.uniform(.006, .011) if k % 5 == 0 else g.uniform(.015, .026); r, a = wide * math.sqrt(g.random()) * (1 if k % 4 else 1.12), g.uniform(0, TAU); 
        if kind == 'coals' and k >= count - 4: s, size, r, a = 12 + k % 4, g.uniform(.043, .052), wide * g.uniform(.62, .85), (k + g.uniform(-.25, .25)) * TAU / 4 + .5   # stubs fallen from the logs, pointing inwards
        elif kind != 'coals': size = min(size, .031)   # what is raked out lies flat
        o = mesh('body', shapes[s][1][0] * size * BIG, shapes[s][1][1], [(0, 0)] * (3 * len(shapes[s][1][1])), ['coal']); o.location = Vector((r * math.cos(a), r * math.sin(a), .06 + .0016 * k)) * BIG; o.rotation_euler = (g.uniform(0, TAU), 0, a + g.uniform(-.4, .4)) if s > 11 else g.uniform(0, TAU, 3); only(o); bpy.ops.rigidbody.object_add(); b = o.rigid_body; b.collision_shape = 'CONVEX_HULL'; b.friction = .95; b.linear_damping = .3; b.angular_damping = .6; b.use_margin = True; b.collision_margin = .004; bodies.append((s, size, k, o))
    for f in range(1, 201): scene.frame_set(f)
    out_ = []
    for s, size, k, o in bodies:
        m = o.matrix_world.copy(); at = m.translation / BIG; m.translation = at - Vector((0, 0, size * (.42 if at.z < ground(kind, at.x, at.y).item() + size * .75 else .16)))   # each settles a little into the ash
        if math.hypot(at.x, at.y) < wide * 1.35 and at.z > -.01: out_.append((s, size, k, m))
    for o in [b[3] for b in bodies] + [base]: bpy.data.objects.remove(o)
    bpy.ops.rigidbody.world_remove(); bpy.data.orphans_purge(); return out_

def built(kind, lie, shift):
    """The light model without what nobody can see, and the fine one, `shift` to the side."""
    V, F, H, HF, home, who, skin = [], [], [], [], [], [], []
    for s, size, k, m in lie:
        R = np.array(m.to_3x3()); T = np.array(m.translation); b = len(V); few = shapes[s][1 if size > .012 else 2]; V += list(few[0] * size @ R.T + T); F += [tuple(i + b for i in f) for f in few[1]]; h = shapes[s][0]; HF.append(np.array(FINE[1]) + sum(map(len, H))); H.append(h * size @ R.T + T); home.append(h * size + np.array((k * .37 % 5, k * .61 % 5, k * .83 % 5))); who.append(np.full(len(h), (k * .6180339) % 1)); skin.append(np.c_[Lump(s, s > 11).skin(h) * size + (k * .37 % 1, k * .61 % 1), np.zeros(len(h))])
    from mathutils.bvhtree import BVHTree
    V = np.array(V); tree = BVHTree.FromPolygons([Vector(v) for v in V], F); g = np.random.default_rng(3); ways = g.normal(0, 1, (90, 3)); ways[:, 2] = np.abs(ways[:, 2]) + .12; ways /= np.linalg.norm(ways, axis=1)[:, None]; keep = []
    for f in F:
        a, b_, c = V[list(f)]; n = np.cross(b_ - a, c - a); n /= np.linalg.norm(n) + 1e-12; mid = (a + b_ + c) / 3; seen = False
        for p in (mid, mid * .5 + a * .5, mid * .5 + b_ * .5, mid * .5 + c * .5):
            if p[2] < ground(kind, p[:1], p[1:2])[0] - .0015: continue
            if any(w @ n > .02 and tree.ray_cast(Vector(p + n * .0004), Vector(w), .6)[0] is None for w in ways): seen = True; break
        if seen: keep.append(f)
    low = mesh(kind, V, keep, [(0, 0)] * (3 * len(keep)), ['coal'], sharp=62); b = bmesh.new(); b.from_mesh(low.data); bmesh.ops.delete(b, geom=[v for v in b.verts if not v.link_faces], context='VERTS'); b.to_mesh(low.data); b.free()
    def bed(rings, spokes, wide):
        v = [(0, 0)] + [(wide * (i / rings) ** .8 * math.cos(a), wide * (i / rings) ** .8 * math.sin(a)) for i in range(1, rings + 1) for a in np.arange(spokes) * TAU / spokes]; v = np.array(v); f = [(0, 1 + k, 1 + (k + 1) % spokes) for k in range(spokes)]; at = lambda i, k: 1 + (i - 1) * spokes + k % spokes; f += [q for i in range(1, rings) for k in range(spokes) for q in ((at(i, k), at(i + 1, k), at(i + 1, k + 1)), (at(i, k), at(i + 1, k + 1), at(i, k + 1)))]; return np.c_[v, ground(kind, v[:, 0], v[:, 1])], f
    wide = .205 if kind == 'coals_raked' else .295; v, f = bed(11, 36, wide); mids = np.array([tuple(m.translation)[:2] for *_, m in lie]); f = [q for q in f if np.hypot(*(mids - v[list(q), :2].mean(0)).T).min() < .026]   # only among the coals, its edge under the ash of the hearth: it showed as torn paper
    used = sorted({i for q in f for i in q}); v, f = v[used], [tuple(used.index(i) for i in q) for q in f]; v[:, 2] -= .006 * ease(.012, .024, np.array([np.hypot(*(mids - q[:2]).T).min() for q in v])); dust = mesh('dust', v, f, [(0, 0)] * (3 * len(f)), ['coal'], sharp=180); low = join(kind, [low, dust]); v, f = bed(90, 300, wide)
    v[:, 2] += [.0016 * perlin.noise(Vector((x * 70, y * 70, 1))) + .0011 * perlin.noise(Vector((x * 190, y * 190, 2))) + .0025 * max(0, perlin.noise(Vector((x * 120, y * 120, 6))) - .35) for x, y, _ in v]; HF.append(np.array(f) + sum(map(len, H))); H.append(v); home.append(v + (9 if kind == 'coals_raked' else 7)); who.append(np.full(len(v), -1.)); skin.append(np.zeros((len(v), 3)))
    H, HF = np.concatenate(H), np.concatenate(HF); m = bpy.data.meshes.new('high'); m.vertices.add(len(H)); m.vertices.foreach_set('co', H.ravel().astype(np.float32)); m.loops.add(len(HF) * 3); m.loops.foreach_set('vertex_index', HF.ravel().astype(np.int32)); m.polygons.add(len(HF)); m.polygons.foreach_set('loop_start', np.arange(len(HF), dtype=np.int32) * 3); m.update(calc_edges=True); m.polygons.foreach_set('use_smooth', [True] * len(HF)); m.attributes.new('home', 'FLOAT_VECTOR', 'POINT').data.foreach_set('vector', np.concatenate(home).ravel().astype(np.float32)); m.attributes.new('skin', 'FLOAT_VECTOR', 'POINT').data.foreach_set('vector', np.concatenate(skin).ravel().astype(np.float32)); m.attributes.new('who', 'FLOAT', 'POINT').data.foreach_set('value', np.concatenate(who).astype(np.float32)); high = bpy.data.objects.new('high', m); scene.collection.objects.link(high)
    for o in (low, high): move(o, Matrix.Translation((shift, 0, 0)))
    print('PILE', kind, len(lie), 'kept', len(keep), 'fine', len(HF), flush=True); return low, high

parts = [built(k, piled(k, n, w, s), x) for k, n, w, s, x in (('coals_raked', 165, .118, 4, 0), ('coals', 185, .165, 7, 1))]
sizes = [len(p[0].data.polygons) for p in parts]; low = join('low', [p[0] for p in parts]); high = join('high', [p[1] for p in parts])
only(low); bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT'); bpy.ops.uv.smart_project(angle_limit=1.25, island_margin=.0012); bpy.ops.object.mode_set(mode='OBJECT')
N = 2048
def told(kind, attribute=None):
    """Something the fine model knows, on the light one's picture."""
    m = material('tell' + (attribute or kind)); m.use_nodes = True; t = m.node_tree; e = t.nodes.new('ShaderNodeEmission'); n = t.nodes.new('ShaderNodeAttribute' if attribute else 'ShaderNodeNewGeometry')
    if attribute: n.attribute_name = attribute
    t.links.new(n.outputs[kind], e.inputs[0]); t.links.new(e.outputs[0], next(x for x in t.nodes if x.type == 'OUTPUT_MATERIAL').inputs[0]); high.data.materials.clear(); high.data.materials.append(m); return bake(low, high, 'coal', N, .003, ('EMIT',), 4)['EMIT']
made = bake(low, high, 'coal', N, .003, ('NORMAL', 'AO'), 40); up = told('Normal')[..., 2]; edge = told('Pointiness')[..., 0]; H = told('Vector', 'home'); skin = told('Vector', 'skin'); at = told('Position'); who = told('Fac', 'who')[..., 0]; bpy.data.objects.remove(high)

# ---------------------------------------------------------------- pictures
rng = np.random.default_rng(6); GRID = [rng.standard_normal((32, 32, 32)) for _ in range(4)]
def cloud(p, size, k=0):
    """Smooth noise in a lump's own space; `size` in metres, one or three."""
    q = p / np.asarray(size) + 50; i = np.floor(q).astype(int); f = q - i; f = f * f * (3 - 2 * f); t = 0
    for c in np.ndindex(2, 2, 2): t = t + GRID[k][tuple((i[..., a] + c[a]) % 32 for a in range(3))] * np.prod([f[..., a] if c[a] else 1 - f[..., a] for a in range(3)], 0)
    return t * 1.7
miss = np.abs(at).sum(-1) < 1e-5   # ash too deep for the fine model: nothing was told there, and nothing glows
ao = np.where(miss, 1, np.clip(made['AO'][..., 0], 0, 1)); lump = ease(-.6, -.4, who) * ~miss; own = np.abs(who); mm = (.75, .75); a, b, c = H[..., 0], H[..., 1], H[..., 2]
side_ = at[..., 0] > .5; mid = np.hypot(at[..., 0] - side_, at[..., 1]) / np.where(side_, .20, .145)
burnt = picture(f'{kit.out}/char.png'); laid = lambda k: sample(burnt[..., k], skin[..., 0] / .16, skin[..., 1] / .36) * lump   # the picture of charred wood on every lump
checks = laid(0); tone = (laid(1) - .45) / .2
fibre = cloud(H, (.012, .0011, .0011), 3); grit = cloud(H, .0014, 1); pits = ease(1.3, 1.9, cloud(H, .0028, 2)) * lump
sharp = np.clip((edge - .5) * 9, -1, 1); film = .36 + .26 * up + .35 * np.clip(-sharp, 0, 1) - .60 * np.clip(sharp, 0, 1) + .12 * cloud(H, .022, 1) + .09 * cloud(H, .0022) + .07 * fibre + .14 * tone + .8 * (own - .5); ash = (.05 + .95 * ease(.05, 1.05, film)) * (.18 + .82 * ease(.30, .95, mid + .15 * cloud(at + 3, .04))) * lump + (1 - lump)   # a thin skin, on the outer and older ones
bone = np.array((.27, .258, .243)); char = np.array((.0135, .0125, .0125)); dust = bone * (.92 + .08 * grit + .10 * cloud(H, .03, 2))[..., None]; from_mid = np.where(a > 8, np.hypot(a - 9, b - 9) / .19, np.hypot(a - 7, b - 7) / .27) + .10 * cloud(H, .035) + .05 * cloud(H, .011, 1); dust = mix(dust, np.where((a > 8)[..., None], bone * .50, bone * .85), ease(.5, .95, from_mid))
col = mix(char * (1 + .2 * fibre + .35 * tone)[..., None].clip(.4, 2.2), bone * (.80 + .10 * grit + .10 * fibre + .22 * (cloud(H, .02) * .5))[..., None].clip(.3, 1.3), ash * (.9 - .35 * pits)); col = mix(col, char * .7, np.clip(checks * .85 + pits * .5, 0, 1)); col = np.where((lump > .5)[..., None], col, dust)
height = (-1.0 * checks + .10 * tone + .10 * fibre * (1 - .6 * ash) - .35 * pits + .05 * grit) * lump + (1 - lump) * (.12 * grit + .10 * cloud(H, .003, 2)); save('coal_d.jpg', srgb(col)); save('coal_n.jpg', over(made['NORMAL'], bumps(height, mm)))
# As in the photographs: a hot lump is red over its whole face and its neighbours light the gaps yellow; towards the rim they are dead and black, with a red underside at most.
shade = .62 * ease(.70, .12, ao) + .38 * ease(1, .3, blur(ao, 3, 3)); heat = ease(1.0, .15, mid + .22 * cloud(at + 3, .045)); live = heat * ease(-.1, .55, own * .8 + heat * .55 - .35)
fire = np.where(lump > .5, live * (.40 + .13 * np.clip(cloud(H, .012, 2), -1, 1) + .08 * np.clip(tone, -1, 1)) * (1 - .75 * ash) * (1 - .25 * ease(.4, 1, up)) + heat * shade * .62 + heat * checks * .22 + .16 * ease(.1, -.7, up) * ease(1.25, .6, mid), heat * .85 * ease(.42, .04, blur(ao, 2, 2)) * ease(.95, .5, mid) * (.6 + .4 * np.clip(.5 + .6 * cloud(H, .02, 1), 0, 1))); fire = np.clip(fire, 0, 1) * ~miss
k = mask(np.clip(ao * (1 - .5 * checks), 0, 1), np.clip(.07 + .22 * (1 - ash) * lump * (.6 + .4 * np.clip(fibre, -1, 1)), .03, .4)); k[..., 2] = fire; save('coal_m.png', k); print('COAL PICTURES', flush=True)

# ---------------------------------------------------------------- into the game
me = low.data; side = {}
for name, x in (('coals_raked', 0), ('coals', 1)):
    o = copy(low, name); b = bmesh.new(); b.from_mesh(o.data); bmesh.ops.delete(b, geom=[v for v in b.verts if (v.co.x > .5) != (x == 1)], context='VERTS'); b.to_mesh(o.data); b.free(); move(o, Matrix.Translation((-x, 0, 0))); n = tris(o); lods = [o] + [thinned(o, name, int(n * q)) for q in (.45, .14)]; export(name, lods)

# The floor of the hearth, a metre wide: pale ash in the middle, soot and scorched earth towards the stones, crumbs of char trodden in.
v = [(0, 0)] + [(i / 14 * .5 * math.cos(k * TAU / 40), i / 14 * .5 * math.sin(k * TAU / 40)) for i in range(1, 15) for k in range(40)]; v = np.array(v); at = lambda i, k: 1 + (i - 1) * 40 + k % 40; f = [(0, at(1, k), at(1, k + 1)) for k in range(40)] + [(at(i, k), at(i + 1, k), at(i + 1, k + 1), at(i, k + 1)) for i in range(1, 14) for k in range(40)]
o = mesh('ash', np.c_[v, ground('ash', v[:, 0], v[:, 1])], f, [tuple(.5 + v[i] * .98) for q in f for i in q], ['ash'], sharp=180); export('ash', [o] + [thinned(o, 'ash', n) for n in (400, 100)])
n = lambda *r: noise(rng, (N, N), *r); y, x = (.5 - (np.mgrid[0:N, 0:N] + .5) / N) / .98; x = -x; r = np.hypot(x, y) + .035 * n(260, 260) + .012 * n(60, 60); pale = ease(.42, .20, r); earth = ease(.37, .47, r)
c = mix(np.array((.030, .027, .025)) * (1 + .25 * n(40, 40) + .2 * n(4, 4))[..., None], np.array((.075, .056, .040)) * (1 + .2 * n(30, 30) + .2 * n(3, 3))[..., None], earth); drift = np.clip(pale * (.84 + .11 * n(120, 80) + .10 * n(14, 10) + .06 * n(4, 4)) + .22 * ease(.6, 1.6, n(50, 40)), 0, 1); c = mix(c, bone * (1.02 + .06 * n(3, 3) + .07 * n(30, 30))[..., None], drift); h = 1.3 * n(50, 42) + .55 * n(17, 14) + .12 * n(5, 5) + .05 * n(1.5, 1.5); c = c * (1 + .10 * n(17, 14))[..., None]
for count, big, share in ((60, 3.4, .025),):
    d, _, own = cells(rng, N, count, count, 1020); d = d * (1 + .22 * n(9, 9) + .12 * n(3, 3)); q = ease(1, .8, d / np.maximum(big * (.5 + own * .5 / share), .01)) * (own < share * (1 + .8 * np.sin(own * 900))); c = mix(c, np.array((.016, .015, .015)) * (1 + .5 * n(3, 3))[..., None].clip(.4, 3), q * (.92 - .5 * ease(.2, 1.2, n(12, 12)) * drift)); h += q * big * .16
save('ash_d.jpg', srgb(np.clip(c, 0, 1))); save('ash_n.jpg', bumps(h, (1020 / N, 1020 / N)))

if 'look' in args:
    clean(); [bpy.data.meshes.remove(m) for m in list(bpy.data.meshes)]; folder = args[args.index('look') + 1]
    for n, x in (('coals_raked', 0), ('coals', .62)):
        was = set(bpy.data.objects); bpy.ops.import_scene.fbx(filepath=f'{kit.out}/{n}.fbx')
        for o in set(bpy.data.objects) - was: o.hide_render = not o.name.endswith('LOD0'); o.location.x += x
    dress(); m = next(o for o in bpy.data.objects if o.name.startswith('coals_raked') and o.type == 'MESH').data.materials[0]; t = m.node_tree; p = next(n for n in t.nodes if n.type == 'BSDF_PRINCIPLED'); i = next(n for n in t.nodes if n.type == 'TEX_IMAGE' and 'coal_m' in n.image.name); s = t.nodes.new('ShaderNodeSeparateColor'); t.links.new(i.outputs[0], s.inputs[0]); r = t.nodes.new('ShaderNodeValToRGB'); e = r.color_ramp.elements; e[0].color = (0, 0, 0, 1); e[1].color = (1, .30, .05, 1); e[1].position = .95; x = e.new(.18); x.color = (.02, .001, 0, 1); x = e.new(.55); x.color = (.8, .07, .004, 1); t.links.new(s.outputs[2], r.inputs[0]); t.links.new(r.outputs[0], p.inputs['Emission Color'])
    sky((.8, 0, .9), 4.2, ground=(.07, .06, .05)); sun = next(o for o in bpy.data.objects if o.type == 'LIGHT'); glow = p.inputs['Emission Strength']
    for name, power, back, hot in (('day', 4.2, .7, 2.2), ('cold', 4.2, .7, 0), ('night', .01, .006, 5)):
        sun.data.energy = power; next(n for n in scene.world.node_tree.nodes if n.type == 'BACKGROUND').inputs[1].default_value = back; glow.default_value = hot
        shoot(f'{folder}/coals-{name}.jpg', (.02, -.62, .55), (.02, 0, .02), 34)
        if name == 'day': shoot(f'{folder}/heap-{name}.jpg', (.62, -.75, .62), (.62, 0, .03), 40)
print('COALS DONE')
