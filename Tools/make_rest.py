"""Blender: what others left behind (Assets/Art/Places): firering.fbx, an old fire ring; windbreak.fbx, a wall of laid stones, open to +x; cairn.fbx, the summit's; and rest_d/_n.jpg, the half burnt sticks.
Tools/blender.sh --factory-startup -b -P Tools/make_rest.py -- Assets/Art [firering] [windbreak] [cairn] [blanket] [look <folder>]
Stones are the scans of Assets/Art/Cover with their own picture (material `stone`, Boulder.hlsl: soot and moss come from the colours of the points on the ring), ash and lumps of char those of the camp fire (make_ash.py, make_coals.py).
As on photographs: stones of a ring nearly touch, no two alike, a quarter in the ground, black only inside; the ash reaches their feet; one or two sticks burnt off at the inner end. A wall is laid flat, each stone where it wobbles least,
large ones below, dark gaps, an uneven top and what fell off at its foot."""
import sys, os, math
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), 'camp'))
import kit
from kit import *
from mathutils.bvhtree import BVHTree
args = sys.argv[sys.argv.index('--') + 1:]; art = os.path.abspath(args[0]); kit.out = art + '/Places'; clean()
want = [a for a in args[1:] if a in ('firering', 'windbreak', 'cairn', 'blanket')] or ['firering', 'windbreak', 'cairn']

def load(path):
    had = set(bpy.data.objects); bpy.ops.import_scene.fbx(filepath=f'{art}/{path}.fbx'); new = [o for o in bpy.data.objects if o not in had]; own = sorted((o for o in new if o.type == 'MESH'), key=lambda o: o.name)
    for o in own: w = o.matrix_world.copy(); o.parent = None; o.data.transform(w); o.matrix_world = Matrix()
    for o in new:
        if o.type != 'MESH': bpy.data.objects.remove(o)
    return own

def scan(i):
    """One across every way, its longest side along x."""
    own = load(f'Cover/rock_{i}'); o = own[0]; b = np.array([v.co[:] for v in o.data.vertices]); low, high = b.min(0), b.max(0); d = high - low; turn = Matrix.Rotation(math.pi / 2, 4, 'Z') if d[1] > d[0] else Matrix(); d = np.array([max(d[:2]), min(d[:2]), d[2]])
    move(o, Matrix.Diagonal((*(1 / d), 1)) @ turn @ Matrix.Translation(-Vector((low + high) / 2))); o.data.materials.clear(); o.data.materials.append(material('stone'))
    for p in own[1:]: bpy.data.objects.remove(p)
    only(o); bpy.ops.mesh.customdata_custom_splitnormals_clear()   # thinned, the scan's own lean the wrong way
    o.hide_render = True; return o, d / d[0]
SCANS = [scan(i) for i in range(6, 13)]
def block(seed):
    """A scan broken along flat joints, as stones for a wall are: hard edges, some of its weathered skin left. Fresh faces lie on the empty corner of its picture; Boulder.hlsl gives them their grain."""
    g = np.random.default_rng(seed); o = thinned(SCANS[seed % 7][0], 'block', 2400); b = bmesh.new(); b.from_mesh(o.data); uv = b.loops.layers.uv[0]
    planes = [(np.eye(3)[k // 2] * (1 - 2 * (k % 2)) + g.normal(0, .10, 3), g.uniform(*((.23, .35) if k < 4 else (.28, .42)))) for k in range(6) if k < 4 or g.random() < .85]   # the sides always: a boulder's rim is thin as a blade + [(g.normal(0, 1, 3) * (1, 1, .6), g.uniform(.40, .50)) for _ in range(2)]
    for n, d in planes:
        n = n / np.linalg.norm(n); cut = bmesh.ops.bisect_plane(b, geom=b.verts[:] + b.edges[:] + b.faces[:], plane_co=n * d, plane_no=n, clear_outer=True)['geom_cut']; had = set(b.faces)
        bmesh.ops.holes_fill(b, edges=[e for e in cut if isinstance(e, bmesh.types.BMEdge)], sides=0); u = Vector(n).orthogonal().normalized(); v = Vector(n).cross(u)
        for f in b.faces:
            if f in had: continue
            f.smooth = True
            for l in f.loops: l[uv].uv = (.67 + l.vert.co.dot(u) * .4, .165 + l.vert.co.dot(v) * .2)
    bmesh.ops.triangulate(b, faces=b.faces[:]); todo, bits = set(b.verts), []
    while todo:   # crumbs cut loose go
        own = {todo.pop()}; edge = list(own)
        while edge:
            for e in edge.pop().link_edges:
                for q in e.verts:
                    if q not in own: own.add(q); edge.append(q)
        todo -= own; bits.append(own)
    bmesh.ops.delete(b, geom=[v for own in sorted(bits, key=len)[:-1] for v in own], context='VERTS'); bmesh.ops.recalc_face_normals(b, faces=b.faces[:]); b.to_mesh(o.data); b.free(); p = np.array([v.co[:] for v in o.data.vertices]); low, high = p.min(0), p.max(0); d = high - low
    move(o, Matrix.Diagonal((*(1 / d), 1)) @ Matrix.Translation(-Vector((low + high) / 2))); o.hide_render = True; return o, d / d[0]
BLOCKS = [block(k) for k in range(16)]
def light(faces, of=None): return [thinned(o, 'stone', faces) for o, _ in of or SCANS]
def painted(o, pale, moss, wet):
    """Told to Boulder.hlsl: red how pale, no green, blue how wet (it keeps the pale lichen off), alpha moss."""
    m = o.data; a = m.color_attributes.new('Col', 'FLOAT_COLOR', 'POINT'); n = np.array([v.normal[:] for v in m.vertices]); p = np.array([v.co[:] for v in m.vertices]); wide, spot = (np.array([perlin.noise(Vector(q * k + 9)) for q in p]) for k in (2.6, 17))
    a.data.foreach_set('color', np.stack([pale * (1 + .3 * wide + .25 * spot), 0 * wide, 0 * wide + wet, moss * ease(-.2, .6, n[:, 2]) * ease(-.12, .16, wide + .4 * spot)], 1).clip(0, 1).astype(np.float32).ravel())
def smooth(o, angle): o.data.polygons.foreach_set('use_smooth', [True] * len(o.data.polygons)); o.data.set_sharp_from_angle(angle=angle)

def firering():
    rng = np.random.default_rng(11); N = 1024; pic = lambda n: picture(f'{art}/Camp/{n}')
    # ---- the sticks' picture: two of them, a quarter each, burnt at the foot; the right half is char for the lumps
    y, x = (np.mgrid[0:N, 0:N] + .5) / N; wood, char = linear(pic('pole_d.jpg')[..., :3]), pic('char.png'); soft = lambda *r: noise(rng, (N, N), *r); stick = x < .5; u = (x * 4) % 1; cm = y * 60
    checks = np.where(stick, sample(char[..., 0], u * .6, y * 3), sample(char[..., 0], x * 2.4, y * 2.4)) ** .7; tone = np.where(stick, sample(char[..., 1], u * .6, y * 3), sample(char[..., 1], x * 2.4, y * 2.4))
    grey = sample(wood, u * .5 + .3 * (x > .25), y * 1.2); grey = grey * .55 + grey.mean(-1, keepdims=True) * .45   # years of rain took the brown out
    edge = np.where(x < .25, 17, 26) + 3.2 * np.sin(u * TAU + 1) + 1.6 * soft(22, 10) + .7 * soft(5, 5); burnt = np.where(stick, ease(1.2, -.6, cm - edge), 1); scorch = np.where(stick, ease(7, 0, cm - edge), 1)
    black = np.array((.0165, .0155, .0150)) * (1 + .45 * (tone - .5) + .22 * soft(1, 3))[..., None].clip(.3, 2); dust = ease(.55, .95, tone + .10 * soft(14, 14)) * (1 - checks) * np.where(stick, ease(16, 2, cm) * .5, .20)
    c = mix(mix(grey, grey * (.30, .24, .20), scorch), mix(black, (.17, .163, .153), dust), burnt); height = np.where(burnt > .5, -1.3 * checks + .12 * tone, 0) + .06 * soft(1, 4)
    save('rest_d.jpg', srgb(c)); save('rest_n.jpg', bumps(height, (.5, .6)))

    def soot(o, pale):
        """Told to Boulder.hlsl: red how pale, no green, blue how wet, alpha moss."""
        m = o.data; a = m.color_attributes.new('Col', 'FLOAT_COLOR', 'POINT'); n = np.array([v.normal[:] for v in m.vertices]); p = np.array([v.co[:] for v in m.vertices]); way = np.array((0, 0, .15)) - p; away = np.hypot(p[:, 0], p[:, 1]); way /= np.linalg.norm(way, axis=1)[:, None]
        spot = np.array([perlin.noise(Vector(q * 23)) for q in p]); wide = np.array([perlin.noise(Vector(q * 5 + 9)) for q in p]); licked = ease(0, 1, (n * way).sum(1) * 1.4 + .45 + .7 * spot) * ease(.80, .46, away); up = ease(.3, .9, n[:, 2])
        a.data.foreach_set('color', np.stack([pale * (1 + .4 * wide + .2 * spot) * (1 - licked) + .05 * licked, 0 * away, .05 + .08 * licked, .32 * up * (1 - licked) * ease(-.1, .3, wide)], 1).clip(0, 1).astype(np.float32).repeat(1, 0).ravel())
    # ---- the stones: round until the circle is closed, one kicked out, a gap where the wood was pushed in
    laid = []; R = .52; a = .5; end = a + TAU - .30
    while a < end - .12:
        l = rng.choice((.15, .18, .21, .25, .31), p=(.12, .20, .25, .25, .18)) * rng.uniform(.93, 1.07); w = l * rng.uniform(.62, .85); h = min(l * rng.uniform(.55, .85), .185); l = min(l, (end - a) * R + .03); half = l / 2 / .54
        k = len(laid); r = R + rng.normal(0, .014) + (.10 if k == 4 else 0); laid.append((int(rng.integers(7)), (l, w, h), a + half, r, a + half + math.pi / 2 + rng.normal(0, .22) + (.7 if k == 4 else 0), rng.normal(0, .10, 2), h * rng.uniform(.20, .30), rng.uniform(.34, .72))); a += 2 * half + rng.uniform(-.01, .03)
    def stones(faces, angle):
        some = light(faces); parts = []
        for k, size, a, r, yaw, tilt, sink, pale in laid:
            o = copy(some[k], 'stone'); o.hide_render = False; move(o, Matrix.Translation((math.cos(a) * r, math.sin(a) * r, size[2] / 2 - sink)) @ Matrix.Rotation(yaw, 4, 'Z') @ Matrix.Rotation(tilt[0], 4, 'X') @ Matrix.Rotation(tilt[1], 4, 'Y') @ Matrix.Diagonal((*size, 1))); smooth(o, angle); soot(o, pale); parts.append(o)
        for o in some: bpy.data.objects.remove(o)
        return parts
    ash = load('Camp/ash'); floor = lambda p, q: hearth_floor(np.array([p]), np.array([q])).item()

    # ---- lumps of char: those of the camp fire, each by itself, set down anew
    coals = load('Camp/coals'); heap = coals[0]; b = bmesh.new(); b.from_mesh(heap.data); b.verts.ensure_lookup_table(); bmesh.ops.remove_doubles(b, verts=b.verts, dist=1e-5); seen, single = set(), []
    for v in list(b.verts):
        if v in seen: continue
        todo, own = [v], {v}
        while todo:
            for e in todo.pop().link_edges:
                for q in e.verts:
                    if q not in own: own.add(q); todo.append(q)
        seen |= own; P = np.array([q.co[:] for q in own]); place = {q: i for i, q in enumerate(own)}; F = [[place[q] for q in f.verts] for f in {f for q in own for f in q.link_faces}]; size = np.ptp(P, 0).max()
        if .016 < size < .075 and len(F) > 12: single.append((P, F, size))
    b.free(); single.sort(key=lambda s: -s[2]); lumps = []
    for k in range(64):
        P, F, size = single[int(rng.random() ** 1.5 * len(single))]; a = rng.uniform(0, TAU); r = .30 * rng.random() ** .7 if k % 6 else rng.uniform(.3, .43); mid = P.mean(0); rise = P[:, 2].min() - floor(mid[0], mid[1]); t = rng.uniform(0, TAU); Q = (P - mid) @ np.array(((math.cos(t), math.sin(t), 0), (-math.sin(t), math.cos(t), 0), (0, 0, 1)))
        at = np.array((math.cos(a) * r - .04, math.sin(a) * r, 0)); Q = Q + at; Q[:, 2] += floor(at[0], at[1]) - Q[:, 2].min() - size * rng.uniform(.10, .28); lumps.append((Q, F, size, rng.random(2)))
    def lump(Q, F, size, luck):
        U = []; low = Q.min(0)
        for f in F:
            A, B, C = Q[f[0]], Q[f[1]], Q[f[2]]; n = np.abs(np.cross(B - A, C - A)); i, j = ((1, 2), (0, 2), (0, 1))[int(n.argmax())]; U += [(.51 + luck[0] * .28 + (Q[q][i] - low[i]) * 2, .02 + luck[1] * .8 + (Q[q][j] - low[j]) * 2) for q in f]
        return mesh('lump', Q, F, U, ['rest'], sharp=40)

    # ---- what did not burn: a thick one leaning on the ring, one across it, a thin one, a stub
    sticks = [((.05, .03, .058), (.3, -.2, .098), (.60, -.34, .128), .029, 0), ((.17, .15, .058), (0, .02, .074), (-.27, -.05, .050), .019, .25), ((.10, .29, .040), (-.05, .31, .046), (-.21, .26, .050), .012, .25), ((-.21, -.24, .046), (-.13, -.235, .050), (-.03, -.22, .050), .019, 0)]
    p, q, r, thick, column = sticks[0]; ring = stones(130, .6); trees = [BVHTree.FromPolygons([v.co for v in o.data.vertices], [f.vertices[:] for f in o.data.polygons]) for o in ring]; p, r = np.array(p), np.array(r); lift = r[2]
    for s in np.linspace(.4, 1, 25):
        at = p + (r - p) * s; tops = [h.z for h in (t.ray_cast(Vector((at[0], at[1], 1)), Vector((0, 0, -1)))[0] for t in trees) if h]; lift = max([lift] + [p[2] + (z + thick * .8 - p[2]) / s for z in tops])
    r[2] = lift; sticks[0] = (p, p + (r - p) * .52 + (.012, .02, 0), r, thick, column)
    for o in ring: bpy.data.objects.remove(o)
    def bar(p, q, r, R, column, sides, rings):
        path = curve([p, q, r], rings); n = len(path); far = np.concatenate([[0], np.cumsum(np.linalg.norm(np.diff(path, axis=0), axis=1))]); radii = R * (.78 + .22 * ease(0, .10, far)) * (1 + .05 * np.sin(far * 37 + R * 900)) * ease(-.012, .012, far) * (1 - .45 * ease(far[-1] - .02, far[-1] + .004, far))
        path = path + np.array([[perlin.noise(Vector((f * 9 + R * 700, k * 5, 1))) * R * .5 for k in range(3)] for f in far]); o = tube(path, radii, sides, 'rest', tile=.6, rough=.16, seed=R * 500)
        for l in o.data.uv_layers[0].data: l.uv = (column + .004 + l.uv[0] * .242, min(l.uv[1], .995))
        return o
    lods = []
    for level, (faces, angle, few, sides, rings) in enumerate(((480, .9, 0, 12, 9), (130, .6, .022, 7, 4), (26, .4, 1, 4, 1))):
        bed = copy(ash[level], 'ash'); bed.data.materials.clear(); bed.data.materials.append(material('ash')); parts = stones(faces, angle) + [bed] + [lump(*l) for l in lumps if l[2] > few] + [bar(*s, sides, rings) for s in sticks]
        for o in parts:
            for u in list(o.data.uv_layers)[1:]: o.data.uv_layers.remove(u)
            o.data.uv_layers[0].name = 'UVMap'
            if 'Col' not in o.data.color_attributes: o.data.color_attributes.new('Col', 'FLOAT_COLOR', 'POINT').data.foreach_set('color', np.ones(len(o.data.vertices) * 4, np.float32))
        lods.append(join('firering', parts)); print('PARTS', level, len(laid), 'stones', len(parts), flush=True)
    for o in ash + coals: bpy.data.objects.remove(o)
    export('firering', lods, colors_type='LINEAR')

# ---------------------------------------------------------------- laid stones
CELL = .02
class Ground:
    """How high it stands everywhere, seen from above. deep: the share of a stone's underside that may lie in those below."""
    def __init__(s, reach, deep): s.deep = deep; s.n = int(2 * reach / CELL); s.reach = reach; s.top = np.zeros((s.n, s.n)); s.put = []; s.rng = np.random.default_rng(5); s.kinds = BLOCKS + SCANS; s.rough = light(150, s.kinds)
    def cell(s, x): return int(round((x + s.reach) / CELL))
    def under(s, k, size, turn, up=True):
        """Heights of its underside (or of its top) on the cells round its middle."""
        m = s.rough[k].data; t = turn @ Matrix.Diagonal((*size, 1)); tree = BVHTree.FromPolygons([t @ v.co for v in m.vertices], [p.vertices[:] for p in m.polygons]); h = int(max(size) * .62 / CELL) + 1; a = np.full((2 * h + 1, 2 * h + 1), np.nan)
        for i in range(2 * h + 1):
            for j in range(2 * h + 1):
                hit = tree.ray_cast(Vector(((i - h) * CELL, (j - h) * CELL, -2 if up else 2)), Vector((0, 0, 1 if up else -1)))[0]
                if hit: a[i, j] = hit.z
        return a, h
    def lay(s, x, y, size, yaw, slack=.25, sink=0):
        """Where it lies steadiest near here: smallest gaps below it, borne under its middle."""
        best = None; k = int(s.rng.integers(len(BLOCKS) if s.rng.random() < .8 else len(s.rough)))
        for w in (yaw + s.rng.normal(0, slack), yaw + math.pi + s.rng.normal(0, slack)):
            for a in (-.16, 0, .16):
                for b in (-.13, 0, .13):
                    turn = Matrix.Rotation(a, 4, 'X') @ Matrix.Rotation(b, 4, 'Y') @ Matrix.Rotation(w, 4, 'Z'); u, h = s.under(k, size, turn); on = ~np.isnan(u); grid = np.stack(np.nonzero(on), 1) - h
                    for dx in (-2, 0, 2):
                        for dy in (-2, 0, 2):
                            i, j = s.cell(x) + dx, s.cell(y) + dy; top = s.top[i - h:i + h + 1, j - h:j + h + 1]; gap = (u - top)[on]; fall = np.quantile(gap, s.deep); gap = np.abs(gap - fall); near = gap < .015
                            cost = np.minimum(gap, .08).mean() + .35 * np.hypot(*(grid[near].mean(0) * CELL)) + .03 * (abs(a) + abs(b))
                            if best is None or cost < best[0]: best = (cost, turn, dx, dy, fall)
        _, turn, dx, dy, fall = best; i, j = s.cell(x) + dx, s.cell(y) + dy; z = -fall - sink; t, h = s.under(k, size, turn, False); spot = s.top[i - h:i + h + 1, j - h:j + h + 1]; np.copyto(spot, np.fmax(spot, t + z))
        s.put.append((k, size, Matrix.Translation((i * CELL - s.reach, j * CELL - s.reach, z)) @ turn))
    def export(s, name, faces, tone, moss, wet, core=None):
        """faces: of a large stone from near, from the middle, and of all together from afar."""
        lods = []
        for level, (n, angle) in enumerate(zip(faces, (.62, .5, .45))):
            m = 30 if level == 2 else n; small, big = light(m // 2, s.kinds), light(m, s.kinds); parts = []; g = np.random.default_rng(8); tones = g.choice((.24, .32, .42, .55), len(s.put), p=(.2, .35, .3, .15)) * g.uniform(.9, 1.1, len(s.put)) * tone
            if name == 'cairn': tones[-1] = .75   # a pale one on top, as on the heaps beside the paths
            for (k, size, at), pale in zip(s.put, tones):
                if level == 2 and size[0] < .22: continue   # lost from sight there
                o = copy((big if size[0] > .24 else small)[k], 'stone'); o.hide_render = False; move(o, at @ Matrix.Diagonal((*size, 1))); smooth(o, angle); painted(o, pale, moss, wet); o.data.uv_layers[0].name = 'UVMap'; parts.append(o)
            for o in small + big: bpy.data.objects.remove(o)
            if core: parts.append(copy(core, 'stone')); parts[-1].hide_render = False; painted(parts[-1], .12, 0, wet)
            lods.append(join(name, parts))
            if level == 2: apply(lods[-1], 'DECIMATE', ratio=min(1, n / tris(lods[-1]))); b = bmesh.new(); b.from_mesh(lods[-1].data); bmesh.ops.delete(b, geom=[v for v in b.verts if not v.link_faces], context='VERTS'); bmesh.ops.recalc_face_normals(b, faces=b.faces[:]); b.to_mesh(lods[-1].data); b.free(); smooth(lods[-1], angle)
        print('STONES', name, len(s.put), flush=True); export(name, lods, colors_type='LINEAR')

def windbreak():
    g = Ground(3.1, .15); rng = g.rng; OPEN = .78
    def goal(a):
        """How high the wall was meant there; both ends have come down."""
        return (.86 + .10 * math.sin(a * 2.3 + 1) + .06 * math.sin(a * 7)) * float(ease(OPEN - .05, OPEN + .55, a)) * float(ease(TAU - OPEN + .05, TAU - OPEN - .75, a))
    def level(a, r): i, j = g.cell(math.cos(a) * r), g.cell(math.sin(a) * r); return g.top[i - 4:i + 5, j - 4:j + 5].mean()
    def course(count, sizes, rows, sink=0):
        for _ in range(count):
            # Where most is still missing, joints first.
            tries = [(goal(a) - level(a, r) + rng.normal(0, .025), a, r) for a in rng.uniform(OPEN, TAU - OPEN, 26) for r in rows]; miss, a, r = max(tries)
            if miss < .04: break
            l = rng.uniform(*sizes[0]); w = min(l * .95, rng.uniform(*sizes[1])); h = max(l * .28, min(rng.uniform(*sizes[2]), miss + .06)); through = rng.random() < .16; g.lay(math.cos(a) * r, math.sin(a) * r, (l, w, h), a + (0 if through else math.pi / 2), sink=sink)
    def chinks(): course(26, ((.10, .21), (.08, .16), (.04, .09)), (1.74, 1.86, 2.02, 2.14))   # small ones wedged into the lowest places before the next course
    course(9, ((.70, .95), (.42, .54), (.28, .38)), (1.94,), .05); course(22, ((.40, .66), (.30, .44), (.18, .28)), (1.80, 2.06), .04); chinks(); course(52, ((.26, .60), (.22, .38), (.11, .22)), (1.80, 1.94, 2.08)); chinks(); course(60, ((.22, .46), (.18, .32), (.07, .16)), (1.82, 1.94, 2.04)); course(28, ((.09, .22), (.08, .16), (.03, .07)), (1.76, 1.9, 2.0, 2.12))
    # What fell off, more of it at the ends and to leeward outside.
    for k in range(26):
        a = rng.choice((OPEN, TAU - OPEN)) + rng.normal(0, .22) if k % 2 else rng.uniform(OPEN, TAU - OPEN); r = 1.95 + rng.normal(0, .3) if k % 2 else 2.35 + abs(rng.normal(0, .16)); l = rng.uniform(.12, .40); g.lay(math.cos(a) * r, math.sin(a) * r, (l, l * rng.uniform(.6, .85), l * rng.uniform(.35, .55)), rng.uniform(0, 6), 1, l * .10)
    # Rubble fills the middle of such a wall: no daylight through the gaps.
    n = 26; v = [(math.cos(a) * r, math.sin(a) * r, z) for a in np.linspace(OPEN + .22, TAU - OPEN - .22, n) for r, z in ((1.84, -.1), (1.86, max(.05, goal(a) - .20)), (2.02, max(.05, goal(a) - .20)), (2.04, -.1))]; f = [(4 * k + i, 4 * k + i + 1, 4 * k + i + 5, 4 * k + i + 4) for k in range(n - 1) for i in range(3)] + [(0, 3, 2, 1), (4 * n - 4, 4 * n - 3, 4 * n - 2, 4 * n - 1)]
    core = mesh('core', v, f, [(v[i][0] * .3 + .5, v[i][2] * .3 + .2) for q in f for i in q], ['stone']); core.hide_render = True; g.export('windbreak', (160, 42, 1200), .55, 1, .15, core)

def cairn():
    """Only what is seen is laid: in the middle an empty core rises with the courses and bears them."""
    g = Ground(2.7, .08); rng = g.rng; mid = (np.arange(g.n) + .5) * CELL - g.reach; far = np.hypot(*np.meshgrid(mid, mid)); z = -.45; g.top[:] = z   # the summit falls away on every side
    wide = lambda z: 1.46 * max(0, 1 - max(0, z) / 2.1) ** .75 + .06 + .4 * max(0, -z)   # a heap as high as a man, twice as broad; its foot spreads where the ground falls
    def level(x, y): i, j = g.cell(x), g.cell(y); return g.top[i - 4:i + 5, j - 4:j + 5].mean()
    while z < 1.85:
        R = wide(z); big = 1 - .30 * max(0, z); g.top[far < R - .34] = np.maximum(g.top, z)[far < R - .34]
        for _ in range(110):
            l = rng.uniform(*((.14, .27), (.27 * big, .55 * big), (.55 * big, big))[rng.choice(3, p=(.36, .44, .20))]); w, h = min(l, rng.uniform(.6, .95) * l, .5), l * rng.uniform(.32, .62); r = max(0, R - w * .5 + rng.normal(0, .035 if z > .1 else .09))
            now, a = min((level(math.cos(a) * r, math.sin(a) * r), a) for a in rng.uniform(0, TAU, 30))
            if now > z + .03: break
            through = rng.random() < .33; g.lay(math.cos(a) * r, math.sin(a) * r, (l, w, max(l * .28, min(h, z + .32 - now))), a + (0 if through else math.pi / 2))
        z += .13
    g.lay(0, 0, (.36, .27, .30), 1, sink=.05)
    # No daylight through the gaps.
    ring = lambda z: [(math.cos(k * TAU / 10) * (wide(z) - .30), math.sin(k * TAU / 10) * (wide(z) - .30), z) for k in range(10)]; v = ring(-.4) + ring(.9) + ring(1.6); f = [q for i in (0, 10) for k in range(10) for q in ((i + k, i + (k + 1) % 10, i + 10 + (k + 1) % 10), (i + k, i + 10 + (k + 1) % 10, i + 10 + k))]
    core = mesh('core', v, f, [(v[i][0] * .3 + .5, v[i][2] * .3 + .2) for q in f for i in q], ['stone']); core.hide_render = True; g.export('cairn', (180, 46, 2200), .8, .15, 0, core)

def blanket():
    """The folded wool blanket on the bunk of the hut: one cloth laid to and fro, folds at the front, edges never quite on each other. Replaces the faces of that name in hut.fbx."""
    rng = np.random.default_rng(5); N = 512; v, u = np.mgrid[0:N, 0:N] / N   # a metre of cloth: undyed wool with a dark band between two thin ones
    fuzz = noise(rng, (N, N), 1.2) * .5 + noise(rng, (N, N), 6) * .5; edge = u + .0012 * noise(rng, (N, N), 1.5); band = lambda a, b: ease(a - .002, a + .002, edge) * (1 - ease(b - .002, b + .002, edge))
    c = mix(np.broadcast_to(np.array([.165, .155, .122]), (N, N, 3)), (.045, .05, .055), np.clip(band(.52, .60) + band(.625, .635) + band(.485, .495), 0, 1)); save('blanket_d.jpg', srgb(c * (1 + .13 * fuzz)[..., None]), kit.out)
    layers, step, half = 6, .021, .235; path = []
    for k in range(layers):
        way = 1 if k % 2 else -1; ends = [half + rng.uniform(-.012, .012) for _ in range(2)]
        for s in np.linspace(-1, 1, 9)[1:-1]: path.append((way * s * ends[0 if s < 0 else 1], k * step))
        if k < layers - 1:
            for a in np.linspace(-1.2, 1.2, 4): path.append((way * (half + .008 + math.cos(a) * step * .5 + rng.uniform(-.003, .003)), (k + .5 + math.sin(a) * .5) * step))
    path = np.array(path); long = np.r_[0, np.cumsum(np.hypot(*np.diff(path, axis=0).T))]; n, m = len(path), 13; P, UV = [], []
    for i, (x, z) in enumerate(path):
        for j in range(m):
            y = (j / (m - 1) - .5) * .42; lift = z / step; sag = -.010 * (abs(x) / half) ** 3 * (lift / layers) - .008 * abs(y / .21) ** 3 * (lift / layers)   # settled, and rounder towards the top
            ripple = .0022 * math.sin(x * 21 + lift * 1.7) * math.sin(y * 17 + lift * 2.3) * min(1, lift); slip = .006 * math.sin(lift * 2.1 + 1) + .004 * math.sin(x * 9 + lift)
            P.append((x + .004 * math.sin(y * 13 + lift * 1.3), y + slip, z + sag + ripple)); UV.append((long[i], y))
    f = [(i * m + j, i * m + j + 1, i * m + m + j + 1, i * m + m + j) for i in range(n - 1) for j in range(m - 1)]
    o = mesh('new', P, f, [UV[i] for q in f for i in q], ['blanket'], sharp=180); s = o.modifiers.new('s', 'SOLIDIFY'); s.thickness = .0135; s.offset = 0; only(o); bpy.ops.object.modifier_apply(modifier='s'); bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT'); bpy.ops.mesh.normals_make_consistent(); bpy.ops.object.mode_set(mode='OBJECT')
    move(o, Matrix.Translation((-1.35, 1.06, .608)) @ Matrix.Rotation(math.pi / 2 + .06, 4, 'Z'))
    own = {o.name.split('.')[0]: o for o in load('Places/hut')}; things = own['hut_things']; slot = next(i for i, m in enumerate(things.data.materials) if m.name.split('.')[0] == 'blanket'); before = tris(things)
    b = bmesh.new(); b.from_mesh(things.data); bmesh.ops.delete(b, geom=[q for q in b.faces if q.material_index == slot], context='FACES'); b.to_mesh(things.data); b.free(); spare = o.data.materials[0]; o.data.materials[0] = things.data.materials[slot]; bpy.data.materials.remove(spare); things.data.materials[slot].name = 'blanket'; o.data.uv_layers[0].name = things.data.uv_layers[0].name
    print('BLANKET old', before - tris(things), 'new', tris(o), 'materials', [m.name for m in things.data.materials]); only(things, o); bpy.context.view_layer.objects.active = things; bpy.ops.object.join()
    only(*own.values()); bpy.ops.export_scene.fbx(filepath=f'{kit.out}/hut.fbx', use_selection=True, object_types={'MESH'}, bake_space_transform=True, apply_scale_options='FBX_SCALE_UNITS', mesh_smooth_type='OFF', add_leaf_bones=False)
    if 'look' in args: kit.shown.append(things)

for n in want: globals()[n](); print('MADE', n, flush=True)

if 'look' in args:
    folder = args[args.index('look') + 1]; os.makedirs(folder, exist_ok=True)
    for o in SCANS: o[0].hide_render = True
    m = material('stone'); dress({'stone': (None, (.2, .19, .175), .1), 'ash': (None, (.16, .155, .148), .05), 'rest': ('rest', (1, 1, 1), .15)}); sky((.7, 0, .6), 4, ground=(.13, .10, .07))
    for o in kit.shown:
        for p in kit.shown: p.hide_render = p is not o
        if o.name.startswith('firering'): shoot(f'{folder}/firering.jpg', (.9, -1.15, 1.45), (0, 0, 0), 50); shoot(f'{folder}/firering-near.jpg', (.3, -.75, .45), (0, 0, .03), 45)
        else: shoot(f'{folder}/{o.name}.jpg'.replace('_LOD0', ''), (3.6, -3.4, 1.65), (0, 0, .5 if o.name.startswith('w') else .9), 58); shoot(f'{folder}/{o.name}-near.jpg'.replace('_LOD0', ''), (-2.6, -2.6, 1.3), (-1, -1, .4), 50)
print('REST DONE')
