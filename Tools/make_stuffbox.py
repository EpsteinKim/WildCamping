"""Blender: the open box beside the bench by the fire (StuffBox.cs) and what is kept in it, each a model of its own with the box's origin, so that it is laid in at zero and shown or not.
Tools/blender.sh --factory-startup -b -P Tools/make_stuffbox.py -- Assets/Art/Camp Assets/Art/Boat [look <folder> [grey|wire]]
After photographs of old nailed boxes (Museo Egizio S 15697) and fish crates on a quay: boards butted and nailed, none quite level with the next, the grain along each, edges worn round, darker round the hand holes.
The boards are the camp's `pole`; nails and all that lies in the box share one small sheet, stuff_d and stuff_m, cut together here from the camp's pictures and plain colours. x 36 cm, y 24 cm (the front towards -y), z up, origin under the middle of the floor."""
import sys, os, math
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), 'camp'))
import kit
from kit import *
args = sys.argv[sys.argv.index('--') + 1:]
kit.out, boat = map(os.path.abspath, args[:2]); clean()
tex, kit.out = kit.out, kit.out + '/Resources'   # the game puts the box down while it runs (StuffBox.cs)
W, D, H, T = .36, .24, .16, .012
rng = np.random.default_rng(11)

# ---------------------------------------------------------------- the sheet: slot -> (x, y, wide, high in texels; picture; tint; smoothness where there is no picture)
SIDE = 512
SHEET = {'oar': (0, 0, 256, 256, f'{boat}/oar', (1, 1, 1), 0), 'charcoal': (256, 0, 256, 256, f'{tex}/pole', (.075, .075, .08), 0), 'rind': (0, 256, 192, 192, f'{tex}/log', (2.1, 1.95, 1.8), 0), 'cord': (192, 256, 64, 256, f'{tex}/cord', (1, 1, 1), 0),
         'suede': (384, 320, 64, 64, None, (.20, .135, .07), .12), 'resin': (384, 256, 64, 64, None, (.34, .092, .008), .92), 'resin_dry': (448, 256, 64, 64, None, (.42, .27, .13), .2), 'bottle': (256, 256, 128, 128, None, (.04, .05, .009), .92),
         'iron': (448, 320, 64, 64, None, (.045, .032, .026), .35), 'split': (256, 384, 64, 128, f'{tex}/split', (.72, .72, .73), 0)}
IN = 4; seen = {'cord': ((0, 0), (1, 2)), 'charcoal': ((0, 0), (1, 1))}   # texels left at a place's rim; which part of its picture each slot shows
def lay(lods):
    """All slots but the boards' go onto the sheet."""
    for o in lods:
        names = [m.name.split('.')[0] for m in o.data.materials]; uv = o.data.uv_layers.active.data
        for i, n in enumerate(names):
            faces = [p for p in o.data.polygons if p.material_index == i and n in SHEET]
            if not faces: continue
            if n not in seen or not SHEET[n][4]: a = np.array([uv[l].uv[:] for p in faces for l in p.loop_indices]); seen[n] = (a.min(0), np.maximum(a.max(0), a.min(0) + 1e-4))
            (u0, v0), (u1, v1) = seen[n]; x, y, w, h = SHEET[n][:4]
            for p in faces:
                q = np.array([uv[l].uv[:] for l in p.loop_indices])
                if n == 'cord': q -= np.floor(q.min(0) + 1e-5)   # it repeats along the thread: each stretch begins again
                q = np.clip((q - (u0, v0)) / (u1 - u0, v1 - v0), 0, 1)
                for l, (a, b) in zip(p.loop_indices, q): uv[l].uv = ((x + IN + a * (w - 2 * IN)) / SIDE, (y + IN + b * (h - 2 * IN)) / SIDE)
        kept = [n for n in dict.fromkeys(n if n not in SHEET else 'stuff' for n in names)]; to = [kept.index(n if n not in SHEET else 'stuff') for n in names]; index = [to[p.material_index] for p in o.data.polygons]
        o.data.materials.clear(); [o.data.materials.append(material(n)) for n in kept]; o.data.polygons.foreach_set('material_index', index)
plain = kit.export
def export(name, lods, **how): lay(lods); return plain(name, lods, **how)
kit.export = export
def paint():
    d, m = np.zeros((SIDE, SIDE, 3)), np.zeros((SIDE, SIDE, 4)); m[..., 1] = 1; r = np.random.default_rng(4)
    for n, (x, y, w, h, pic, tint, smooth) in SHEET.items():
        (u0, v0), (u1, v1) = seen[n]; k = 4; j, i = np.mgrid[0:h * k, 0:w * k]; u, v = (((i + .5) / k - IN) / (w - 2 * IN)) * (u1 - u0) + u0, (((j + .5) / k - IN) / (h - 2 * IN)) * (v1 - v0) + v0
        small = lambda a: a.reshape(h, k, w, k, -1).mean((1, 3))
        if pic: c, a = small(sample(linear(picture(pic + '_d.jpg')[..., :3]), u, v)), small(sample(picture(pic + '_m.png'), u, v)); m[y:y + h, x:x + w, 1], m[y:y + h, x:x + w, 3] = a[..., 1], a[..., 3]
        else: c = np.ones((h, w, 3)) * (1 + .10 * noise(r, (h, w), 5, 5) + .04 * noise(r, (h, w), 1, 1))[..., None]; m[y:y + h, x:x + w, 3] = smooth
        c = c * tint
        if n == 'charcoal':   # black and a little glossy where it broke; on the old skin a dull bloom of ash, in patches, thin on the cracks
            skin = np.arange(w)[None, :] >= w / 2; bloom = (.08 + .92 * ease(-.4, 2.2, .7 * noise(r, (h, w), 14, 20) + .7 * noise(r, (h, w), 5, 1.2) + .3 * noise(r, (h, w), 1, .6))) * ease(.05, .5, c.mean(-1) / c.mean() * .6) * skin; c = mix(c, (.105, .102, .097), bloom * .35); m[y:y + h, x:x + w, 3] = np.where(skin, .10, .38) * np.ones((h, w))
        d[y:y + h, x:x + w] = c
    save('stuff_d.jpg', srgb(d), kit.out); save('stuff_m.png', m, kit.out)

def board(long, high, thick, seed, hole=None, cuts=1):
    """Lying along x, its height along z, its outside towards -y; origin in its middle. hole: where along z the hand goes through."""
    b = bmesh.new(); bmesh.ops.create_cube(b, size=1); bmesh.ops.scale(b, vec=(long, thick, high), verts=b.verts); me = bpy.data.meshes.new('board'); b.to_mesh(me); b.free(); o = bpy.data.objects.new('board', me); scene.collection.objects.link(o)
    if hole is not None:
        r, half = .0135, .032; pts = [(half + r * math.cos(a), r * math.sin(a)) for a in np.linspace(-math.pi / 2, math.pi / 2, 5)] + [(-half - r * math.cos(a), -r * math.sin(a)) for a in np.linspace(-math.pi / 2, math.pi / 2, 5)]; n = len(pts)
        V = [(x, y, z + hole) for y in (-.05, .05) for x, z in pts]; F = [tuple(range(n)), tuple(range(2 * n - 1, n - 1, -1))] + [(i, i + n, (i + 1) % n + n, (i + 1) % n) for i in range(n)]
        cut = mesh('cut', V, F, [(0, 0)] * sum(map(len, F)), []); c = bmesh.new(); c.from_mesh(cut.data); bmesh.ops.recalc_face_normals(c, faces=c.faces); c.to_mesh(cut.data); c.free()
        apply(o, 'BOOLEAN', object=cut, operation='DIFFERENCE', solver='EXACT'); bpy.data.objects.remove(cut)
    if cuts: apply(o, 'BEVEL', width=.0018, segments=1, limit_method='ANGLE', angle_limit=math.radians(40), harden_normals=False)
    b = bmesh.new(); b.from_mesh(o.data)
    for x in np.linspace(-long / 2, long / 2, cuts + 2)[1:-1]: bmesh.ops.bisect_plane(b, geom=b.verts[:] + b.edges[:] + b.faces[:], plane_co=(x, 0, 0), plane_no=(1, 0, 0))
    uv = b.loops.layers.uv.active or b.loops.layers.uv.new('UVMap'); u0, v0 = rng.random(2)
    for f in b.faces:
        n = f.normal; ax = max(range(3), key=lambda k: abs(n[k]))
        for l in f.loops:
            x, y, z = l.vert.co
            l[uv].uv = {0: (u0 + z / .18, v0 + y / .18 * .3), 1: (u0 + z / .18 + (.5 if n.y > 0 else 0), v0 + x / .18), 2: (u0 + .3 + y / .18, v0 + x / .18)}[ax]
    for v in b.verts:   # it has dried: bowed, a little twisted, its edges eaten unevenly
        x, y, z = v.co; k = 2 * x / long; q = 2 * z / high
        v.co.y += .0016 * (k * k - .4) * math.sin(seed * 2.1) + .0012 * k * q * math.cos(seed * 3.7) + .0009 * q * q * math.sin(seed)
        v.co.z += (.0011 * perlin.noise((x * 22, seed * 5.1, 1)) + .0007 * perlin.noise((x * 70, seed, 4))) * abs(q)
        v.co.x += .0012 * perlin.noise((z * 60, seed * 3.3, k * 9)) * abs(k)
    b.to_mesh(o.data); b.free(); o.data.materials.clear(); o.data.materials.append(material('pole')); o.data.polygons.foreach_set('material_index', [0] * len(o.data.polygons)); o.data.polygons.foreach_set('use_smooth', [True] * len(o.data.polygons)); o.data.set_sharp_from_angle(angle=math.radians(50)); return o
def put(o, at, turn=0, tip=0): return move(o, Matrix.Translation(at) @ Matrix.Rotation(turn, 4, 'Z') @ Matrix.Rotation(tip, 4, 'X'))
def nail(at, way):
    """A hammered head, flat and a little in the wood."""
    way = Vector(way); V, F, U = [], [], []; a, b = way.orthogonal().normalized(), way.cross(way.orthogonal().normalized()); n = 5; r = .0030
    for rr, h in ((r, -.0004), (r * .8, .0009)): V += [Vector(at) + (a * math.cos(k / n * TAU) + b * math.sin(k / n * TAU)) * rr + way * h for k in range(n)]
    for i in range(1): F += [(i * n + k, i * n + (k + 1) % n, (i + 1) * n + (k + 1) % n, (i + 1) * n + k) for k in range(n)]
    F.append(tuple(n + k for k in range(n))); return mesh('nail', V, F, [((V[i] - Vector(at)).dot(a) * 40, (V[i] - Vector(at)).dot(b) * 40 + (V[i] - Vector(at)).dot(way) * 40) for f in F for i in f], ['iron'])

parts = []; low, top = .0885, .0675; gap = .0022; up = lambda k: T * .85 + (low / 2 if k == 0 else low + gap + top / 2)
for s in (-1, 1):   # the long sides reach over the ends
    turn = 0 if s < 0 else math.pi
    for k, h in enumerate((low, top)):
        if s > 0 and k: h -= .003
        parts.append(put(board(W + rng.uniform(-.002, .002), h, T, 1 + s + k * 3.3), (rng.uniform(-.001, .001), s * (D - T) / 2, up(k) - T * .85 + h / 2 - (low, top)[k] / 2), turn, 0))
        for e in (-1, 1):
            for z in ((-.024, .026) if k == 0 else (-.013, .017)): parts.append(nail((e * (W / 2 - T / 2 + rng.uniform(-.0015, .0015)), s * (D / 2 + .0002), up(k) - T * .85 + z + rng.uniform(-.003, .003)), (0, s, 0)))
for s in (-1, 1):
    turn = math.pi / 2 if s > 0 else -math.pi / 2
    for k, h in enumerate((low, top)): parts.append(put(board(D - 2 * T - .0008, h - .001, T, 9 + s + k * 2.7, hole=.004 if k else None), (s * ((W - T) / 2 - .0012), 0, up(k) - T * .85), turn))
    for e in (-1, 1): parts.append(move(board(H - .03, .018, .014, 20 + s * 3 + e, cuts=0), Matrix.Translation((s * (W / 2 - T - .0100), e * (D / 2 - T - .0074), (H - .03) / 2 + .011)) @ Matrix.Rotation(math.pi / 2, 4, 'Y')))
y = -(D - 2 * T) / 2
for k, h in enumerate((.074, .066, .0735)): parts.append(put(board(W - 2 * T - .001, h, .010, 30 + k * 1.9), (0, y + h / 2, .0055), 0, math.pi / 2)); y += h + .0012
box = distances('stuffbox', join('stuffbox', parts), (900, 420, 190))
FLOOR = .0112

# ---------------------------------------------------------------- what lies in it: along the back, for the front board hides ten centimetres of the floor from one who stands there; the hide stands in the corner
def loops(centre, many, a, b, thick, seed, high):
    """One thread wound many times round thumb and little finger: an oval that pinches in the middle."""
    r = np.random.default_rng(seed); pts = []
    for i in range(many):
        da, db, lift, off = r.uniform(-.007, .005), r.uniform(-.013, .003), r.uniform(0, high), r.uniform(-.002, .002)
        for t in np.linspace(0, TAU, 14, endpoint=False): pinch = 1 - .42 * math.exp(-(math.cos(t) / .3) ** 2); pts.append((centre[0] + (a + da) * math.cos(t), centre[1] + (b + db) * math.sin(t) * pinch + off, centre[2] + thick + (lift + .003 * math.sin(t * 2 + i)) * (1 - .35 * abs(math.cos(t)))))
    return pts
def thread(points, r, sides=5): return tube(points, r, sides, 'cord', None, r * 7.5, 1, caps=True)
at = (-.044, .040, FLOOR); wrap = []
for i in range(4 * 6 + 1): a = i / 6 * TAU; wrap.append((at[0] - .0085 + i / 24 * .017, at[1] + .0125 * math.cos(a), at[2] + .0095 + .0098 * math.sin(a)))
wrap += [(at[0] + .013, at[1] + .017, at[2] + .006), (at[0] + .022, at[1] + .027, at[2] + .0018), (at[0] + .040, at[1] + .031, at[2] + .0015)]
# Wound anew for the far one: thinned, a thread this fine turned inside out.
export('stuff_cord', [join('hank', [thread(loops(at, many, .038, .020, .0021, 5, .013)[::step], .0021, 3), thread(wrap[::step], .0019, 3)]) for many, step in ((5, 1), (3, 2))])

def bark(at, turn):
    """A thick piece of pine bark, its ridged outside up, and the resin that ran out over it."""
    n, m = 9, 8; V, F, U = [], [], []
    for side in (0, 1):
        for j in range(m + 1):
            for i in range(n + 1):
                u, v = i / n * 2 - 1, j / m * 2 - 1; edge = 1 - .16 * perlin.noise((u * 1.3, v * 1.1, 5)); x, y_ = u * math.sqrt(1 - v * v / 3.4) * .037 * edge, v * math.sqrt(1 - u * u / 5) * .025 * edge
                V.append((x, y_, (.0105 + (.0022 if j % 2 else -.0022) * (1 if 0 < j < m else 0) + .0030 * perlin.noise((x * 45, y_ * 70, 3)) if side else 0) - 6 * y_ * y_))
        base = side * (n + 1) * (m + 1)
        for j in range(m):
            for i in range(n):
                q = [base + j * (n + 1) + i, base + j * (n + 1) + i + 1, base + (j + 1) * (n + 1) + i + 1, base + (j + 1) * (n + 1) + i]; F.append(q if side else q[::-1]); U += [(.12 + V[c][1] * 4.2, .55 + V[c][0] * 4.2) for c in F[-1]]
    s = (n + 1) * (m + 1); rim = [i for i in range(n + 1)] + [j * (n + 1) + n for j in range(1, m + 1)] + [m * (n + 1) + i for i in range(n - 1, -1, -1)] + [j * (n + 1) for j in range(m - 1, 0, -1)]
    for a, b in zip(rim, rim[1:] + rim[:1]): F.append((a, b, b + s, a + s)); U += [(.12 + V[c][1] * 4.2 + (.05 if c >= s else 0), .55 + V[c][0] * 4.2) for c in F[-1]]
    piece = mesh('bark', V, F, U, ['rind', 'suede'], [int(i < m * n) for i in range(len(F))], sharp=50)
    lumps = []
    # One run along the bark that ends in a drop, a tear beside it, and a crust where it came out.
    for group, mat, spots in ((0, 'resin', [(-.021, .006, .0118, .0036), (-.015, .0045, .0122, .0040), (-.009, .0055, .0122, .0034), (-.003, .003, .0122, .0046), (.004, .0015, .0122, .0058), (.012, -.003, .0118, .0078), (.019, .002, .0115, .0062), (.010, .008, .0112, .0050), (.024, -.006, .0100, .0044), (.003, -.006, .0118, .0036)]),
                              (1, 'resin', [(-.009, -.0125, .0105, .0040), (-.004, -.0150, .0092, .0032)]), (2, 'resin_dry', [(-.0265, .007, .0105, .0044), (-.022, .0115, .0098, .0034)])):
        balls = bpy.data.metaballs.new(f'resin{group}x'); balls.resolution = .0034; balls.threshold = .35; o = bpy.data.objects.new(f'resin{group}x', balls); scene.collection.objects.link(o)
        for x, y_, z, s_ in spots: e = balls.elements.new(); e.co = (x, y_, z); e.radius = s_ * 1.75
        bpy.context.view_layer.update(); me = bpy.data.meshes.new_from_object(o.evaluated_get(bpy.context.evaluated_depsgraph_get())); bpy.data.objects.remove(o); lump = bpy.data.objects.new('lump', me); scene.collection.objects.link(lump); me.materials.clear(); me.materials.append(material(mat))
        dull = mat == 'resin_dry'
        for v in me.vertices: v.co += v.normal * ((.0022 if dull else .0007) * perlin.noise(v.co * 330) + .0014 * perlin.noise(v.co * 130))
        me.uv_layers.new(name='UVMap'); uv = me.uv_layers[0].data
        for l in me.loops: c = me.vertices[l.vertex_index].co; uv[l.index].uv = (c.x * 10 + c.z * 3, c.y * 10 + c.z * 5)
        me.polygons.foreach_set('use_smooth', [True] * len(me.polygons)); me.set_sharp_from_angle(angle=math.radians(24 if dull else 50)); lumps.append(lump)
    o = join('resin', [piece] + lumps); low_ = min(v.co.z for v in o.data.vertices); return move(o, Matrix.Translation(at) @ Matrix.Rotation(turn, 4, 'Z') @ Matrix.Translation((0, 0, -low_)))
distances('stuff_resin', bark((.096, .008, FLOOR), .35), (300, 150))

def char(long, r, seed, first, wide):
    """A piece of a burnt stick: a slice of its round from angle `first`, `wide` across, burst along the grain in flat faces, its ends snapped off aslant. The old round skin is bloomed with ash (right half of its place on the sheet), the breaks are black (left half)."""
    g = np.random.default_rng(seed); arc = np.linspace(first, first + wide, 4); ring = [(r * g.uniform(.90, 1.08) * math.cos(a), r * g.uniform(.90, 1.08) * math.sin(a)) for a in arc]
    if wide < 5: a = first + wide / 2 + g.uniform(-.3, .3); ring.append((-r * g.uniform(.02, .22) * math.cos(a), -r * g.uniform(.02, .22) * math.sin(a)))
    m = len(ring); at = [-.5, g.uniform(-.2, -.05), g.uniform(.12, .28), .5]; V, F, U = [], [], []
    for i, x in enumerate(at):
        lean = g.uniform(-.5, .5, 2) if i in (0, 3) else (0, 0); slim = g.uniform(.86, 1.0) if i in (1, 2) else g.uniform(.72, .95)
        for y_, z in ring: V.append((x * long + lean[0] * y_ + lean[1] * z, y_ * slim + g.uniform(-.05, .05) * r, z * slim + g.uniform(-.05, .05) * r))
    for i in range(3):
        for k in range(m): j = (k + 1) % m; old = k < 3; v = .54 if old else .04; F.append((i * m + k, (i + 1) * m + k, (i + 1) * m + j, i * m + j)); U += [(v + b * .42 / 3 + (k % 3) * .14, .04 + (at[a] + .5) * .9) for a, b in ((i, 0), (i + 1, 0), (i + 1, 1), (i, 1))]
    for i, turn in ((0, 1), (3, -1)): f = [i * m + k for k in range(m)][::turn]; F.append(tuple(f)); U += [(.25 + V[c][1] * 12, .5 + V[c][2] * 14) for c in f]
    o = mesh('char', V, F, U, ['charcoal'], sharp=20); b = bmesh.new(); b.from_mesh(o.data); bmesh.ops.recalc_face_normals(b, faces=b.faces); bmesh.ops.triangulate(b, faces=b.faces); b.to_mesh(o.data); b.free(); return o
lie = []
for long, r_, seed, first, wide, spot, turn, roll_ in ((.050, .0175, 1, 0, 2.5, (.038, .072), .5, .2), (.043, .0190, 2, .4, 1.9, (.076, .060), 2.0, .5), (.036, .0160, 3, .1, 2.8, (.036, .030), 2.75, -.2), (.024, .0140, 4, .8, 1.5, (.062, .032), 1.1, .3), (.017, .0110, 5, .2, 2.2, (.056, .049), .1, .6), (.013, .0090, 6, .5, 1.8, (.088, .036), 2.3, .1)):
    o = move(char(long, r_, seed, first, wide), Matrix.Rotation(turn, 4, 'Z') @ Matrix.Rotation(roll_, 4, 'X')); z = min(v.co.z for v in o.data.vertices); lie.append(move(o, Matrix.Translation((*spot, FLOOR - z))))
distances('stuff_coal', join('stuff_coal', lie), (236, 106))

def lathe(line, mat, sides=10):
    V = [(r * math.cos(k / sides * TAU), r * math.sin(k / sides * TAU), z) for r, z in line for k in range(sides)]; F, U = [], []
    for i in range(len(line) - 1):
        for k in range(sides): j = (k + 1) % sides; F.append((i * sides + k, i * sides + j, (i + 1) * sides + j, (i + 1) * sides + k)); U += [(k / sides * .2, i / 20), ((k + 1) / sides * .2, i / 20), ((k + 1) / sides * .2, (i + 1) / 20), (k / sides * .2, (i + 1) / 20)]
    F += [tuple(range(sides))[::-1], tuple((len(line) - 1) * sides + k for k in range(sides))]; U += [(.1 + V[i][0] * 2, .1 + V[i][1] * 2) for f in F[-2:] for i in f]; return mesh('lathe', V, F, U, [mat], sharp=44)
R = .0195; line = [(R * .86, 0), (R * .97, .0008), (R, .0030)] + [(R * (1 + .012 * math.sin(k)), .003 + .046 * k / 5) for k in range(1, 6)] + [(R * math.cos(a) * .55 + R * .45, .049 + .010 * math.sin(a)) for a in np.linspace(.25, 1.35, 6)] + [(.0088, .0622), (.0082, .066), (.0081, .0735), (.0098, .0745), (.0106, .0765), (.0100, .0790), (.0084, .0800)]
bottle = lathe(line, 'bottle'); cork = lathe([(.0070, .076), (.0074, .0805), (.0076, .0880), (.0068, .0900)], 'split', 7); v = cork.data.vertices
for p in v: p.co.x += .0004 * perlin.noise(p.co * 300); p.co.z += .0012 * p.co.x / .0076
ring = [thread([(math.cos(a) * .0098, math.sin(a) * .0098, .0655 + .0021 * a / TAU) for a in np.linspace(0, 2 * TAU, 13)], .0014, 3)]
oil = join('oil', [bottle, cork] + ring); move(oil, Matrix.Translation((.127, .060, FLOOR)) @ Matrix.Rotation(1.1, 4, 'Z')); distances('stuff_oil', oil, (260, 124))

def roll(at, turn, lean, long=.092, turns=33, many=5, ties=15):
    """Dried hide with the grain side out, rolled loosely, pressed flat and drawn in hard by its thong: the turns stand further off each other the further out, and the last end hangs free."""
    t, last = .0024, 2.72 * TAU; path = [(.0050 + .0062 * a / TAU + .0011 * (a / TAU) ** 2 + .0007 * math.sin(a * 1.3) + .0045 * max(0, (a - last) / TAU + .16) ** 1.5 / .064, a) for a in np.linspace(0, last, turns)]; P = np.array([(r * math.cos(a), r * math.sin(a)) for r, a in path]); way = np.gradient(P, axis=0); way /= np.linalg.norm(way, axis=1)[:, None]; side = np.stack([way[:, 1], -way[:, 0]], 1); run = np.concatenate([[0], np.cumsum(np.linalg.norm(np.diff(P, axis=0), axis=1))])
    V, F, U = [], [], []; n = len(P)
    waist = lambda x: 1 - .24 * math.exp(-(x / .013) ** 2)
    for face in (.5, -.5):
        for k in range(many):
            for i in range(n): x = -long / 2 + long * k / (many - 1); x += (.0050 * math.sin(run[i] * 17) + .0032 * math.sin(run[i] * 47 + 1) + .0016 * math.sin(run[i] * 131) + .009 * run[i] / run[-1]) * (2 * k / (many - 1) - 1); soft = 1 + (.10 * perlin.noise((x * 38, path[i][1] * .8, 3)) + .06 * perlin.noise((x * 110, path[i][1] * 2.2, 8))) * run[i] / run[-1]; q = (P[i] + side[i] * t * face) * waist(x) * soft; V.append((x, q[0] * 1.30, q[1] * .68 - .10 * x * x / .07))
    def tan(i, k, edge=0): u = run[i] / .077 % 2; u = u if u < 1 else 2 - u; w = k / (many - 1) * long / .022 % 2; w = w if w < 1 else 2 - w; return ((.40 + .52 * u) * 296 / 512, (.034 + (.001 + edge if edge else .020 * w) + .645) / 1.024)
    for f in (0, 1):
        b_ = f * many * n
        for k in range(many - 1):
            for i in range(n - 1): q = [(i, k), (i + 1, k), (i + 1, k + 1), (i, k + 1)]; q = q if f else q[::-1]; F.append(tuple(b_ + b * n + a for a, b in q)); U += [tan(a, b) for a, b in q]
    s = many * n
    for k in (0, many - 1):
        for i in range(n - 1): q = [(i, 0), (i + 1, 0), (i + 1, 1), (i, 1)]; q = q if k == 0 else q[::-1]; F.append(tuple(k * n + a + b * s for a, b in q)); U += [tan(a, 0, .0012 * b + .0001) for a, b in q]
    for i in (0, n - 1):
        for k in range(many - 1): q = [(k, 0), (k + 1, 0), (k + 1, 1), (k, 1)]; q = q if i else q[::-1]; F.append(tuple(a * n + i + b * s for a, b in q)); U += [(u + .01 * a, v) for a, b in q for u, v in [tan(i, a, .0012 * b + .0001)]]
    flesh = (many - 1) * (n - 1); o = mesh('hide', V, F, U, ['oar', 'suede'], [int(i >= flesh) for i in range(len(F))], sharp=60); b = bmesh.new(); b.from_mesh(o.data); bmesh.ops.recalc_face_normals(b, faces=b.faces); b.to_mesh(o.data); b.free()
    def out_(a): return float(np.interp(a % TAU, *zip(*sorted((p[1] % TAU, p[0]) for p in path if last - TAU < p[1]))))
    tie = [( .0028 * (a / TAU - 1.5) + .0006 * math.sin(a * 2), *(np.array((math.cos(a), math.sin(a))) * (out_(a) * waist(0) + t / 2 + .0024))) for a in np.linspace(0, 2 * TAU, ties)]
    tie = [(x, y_ * 1.30, z * .68) for x, y_, z in tie]; e = np.array(tie[-1]); tie += [tuple(e + d) for d in ((.004, .004, .0015), (.010, .009, -.003), (.017, .0125, -.011), (.021, .013, -.0175))]
    o = move(join('hide', [o, thread(tie, .0018, 3)]), Matrix.Rotation(-lean, 4, 'Y')); z = min(v.co.z for v in o.data.vertices); return move(o, Matrix.Translation(at) @ Matrix.Rotation(turn, 4, 'Z') @ Matrix.Translation((0, 0, -z)))
# Rolled anew for the far one: thinned, the hide's two sides got into each other.
export('stuff_leather', [thinned(roll((-.098, .060, FLOOR), -1.35, math.radians(97), **k), 'stuff_leather', n) for n, k in ((430, {}), (215, dict(turns=14, many=3, ties=6)))])

for o in [o for o in scene.objects if o.type == "MESH" and o.name.startswith("hide")]: bpy.data.objects.remove(o)
paint()
if 'look' in args:
    folder = args[args.index('look') + 1]; os.makedirs(folder, exist_ok=True); mode = args[args.index('look') + 2] if len(args) > args.index('look') + 2 else ''
    for e in ('d.jpg', 'n.jpg', 'm.png'):
        import shutil; os.makedirs(folder + '/tex', exist_ok=True); shutil.copy(f'{tex}/pole_{e}', folder + '/tex')
        if e != 'n.jpg': shutil.copy(f'{kit.out}/stuff_{e}', folder + '/tex')
    dress({'pole': ('pole', (.82, .82, .83), 1)}, folder + '/tex')
    if mode:
        for m in bpy.data.materials if mode in ('grey', 'wire') else ():
            if m.use_nodes and m.name != 'floor': b = next((n for n in m.node_tree.nodes if n.type == 'BSDF_PRINCIPLED'), None); [m.node_tree.links.remove(l) for s in ('Base Color', 'Normal', 'Roughness', 'Metallic') for l in list(b.inputs[s].links)]; b.inputs['Base Color'].default_value = (.4, .4, .4, 1); b.inputs['Roughness'].default_value = .8
    if mode == 'wire':
        for o in kit.shown: w = copy(o); w.data.materials.clear(); m = material('line'); m.use_nodes = True; m['dressed'] = True; next(n for n in m.node_tree.nodes if n.type == 'BSDF_PRINCIPLED').inputs['Base Color'].default_value = (0, 0, 0, 1); w.data.materials.append(m); apply(w, 'WIREFRAME', thickness=.0004, use_replace=True)
    lights = {'': dict(), 'grey': dict(), 'wire': dict(), 'cloud': dict(sun=(.3, 0, 0), power=.4), 'dusk': dict(sun=(1.45, 0, 1.2), power=1.2), 'fire': dict(power=0)}[mode]
    sky(**lights)
    if mode == 'fire':   # low flames a metre and a half off, the last light of the sky
        next(n for n in scene.world.node_tree.nodes if n.type == 'BACKGROUND').inputs[1].default_value = .03
        l = bpy.data.lights.new('fire', 'POINT'); l.energy = 60; l.color = (1, .42, .12); l.shadow_soft_size = .15; o = bpy.data.objects.new('fire', l); o.location = (-.9, -1.1, .45); scene.collection.objects.link(o)
    size = (900, 640)
    shoot(f'{folder}/{mode}eye.jpg', (.25, -1.0, 1.35), (0, 0, .06), 22, size)
    shoot(f'{folder}/{mode}near.jpg', (.05, -.30, .55), (0, -.01, .03), 42, size)
    if mode != 'wire': shoot(f'{folder}/{mode}front.jpg', (0, -.75, .20), (0, 0, .08), 30, size); shoot(f'{folder}/{mode}side.jpg', (.70, -.28, .24), (0, 0, .08), 30, size)
