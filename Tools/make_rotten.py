"""Blender: the rotten piece of wood that worms lie under. It broke, nobody sawed it: the crumbled end of Poly Haven's dead_tree_trunk (CC0), twice, turned against itself.
Someone has torn it open for what lives in it: on the side that PlacesBuilder turns to the camp the pale heartwood shows, in long splinters, red-brown where the rot has dried it into cubes, and moss grows on its back. All dark, it was not seen on dark earth from ten metres.
Also what came off it: Places/sliver_0..2, a plate of bark (sliver_3) and the crumbs. Their picture: Tools/make_rotten_pictures.py.
Tools/blender.sh --factory-startup -b -P Tools/make_rotten.py -- Assets/Art/Cover [look <folder>]"""
import sys, os, math
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), 'camp'))
import kit
from kit import *
args = sys.argv[sys.argv.index('--') + 1:]
kit.out = os.path.abspath(args[0]); clean()
HALF = .2   # metres of the trunk's end that are used
bpy.ops.import_scene.fbx(filepath=f'{kit.out}/dead_tree_trunk.fbx')
o = next(o for o in bpy.data.objects if o.name.endswith('LOD0')); w = o.matrix_world.copy(); o.parent = None; o.matrix_world = Matrix(); move(o, w)
for x in list(bpy.data.objects):
    if x is not o: bpy.data.objects.remove(x)
only(o); bpy.ops.mesh.customdata_custom_splitnormals_clear()
o.data.materials.clear(); o.data.materials.append(material('dead_tree_trunk'))
far = max(v.co.x for v in o.data.vertices); b = bmesh.new(); b.from_mesh(o.data)
bmesh.ops.bisect_plane(b, geom=b.verts[:] + b.edges[:] + b.faces[:], plane_co=(far - HALF, 0, 0), plane_no=(1, 0, 0), clear_inner=True)
rim = [v.co for v in b.verts if abs(v.co.x - far + HALF) < 1e-5]; y, z = ((min(c[i] for c in rim) + max(c[i] for c in rim)) / 2 for i in (1, 2))
bmesh.ops.translate(b, verts=b.verts[:], vec=(HALF - far, -y, -z)); b.to_mesh(o.data); b.free()
apply(o, 'MIRROR', merge_threshold=.0008)
# No two ends alike: one is thinner and turned, and the piece is a little bent.
for v in o.data.vertices:
    t = v.co.x / HALF; a, s = .5 * t, 1 - .12 * t; v.co = (v.co.x * (1 + .12 * t), (v.co.y * math.cos(a) - v.co.z * math.sin(a)) * s + .012 * t * t, (v.co.y * math.sin(a) + v.co.z * math.cos(a)) * s)
move(o, Matrix.Rotation(math.pi / 2, 4, 'Z')); o.data.shade_smooth()
AXIS = math.cos(.6), math.sin(.6)
b = bmesh.new(); b.from_mesh(o.data)   # finer where it is torn, or the edge of the wound is a row of teeth
for _ in range(2): bmesh.ops.subdivide_edges(b, edges=[e for e in b.edges if e.calc_length() > .006 and all(-v.co.x * AXIS[0] + v.co.z * AXIS[1] > .02 for v in e.verts)], cuts=1, use_grid_fill=True)
bmesh.ops.triangulate(b, faces=b.faces[:]); b.to_mesh(o.data); b.free()
me = o.data; co = np.array([v.co[:] for v in me.vertices]); wide = np.ptp(co[:, 0]) / 2; mid = (co.max(0) + co.min(0)) / 2; print('WIDE', wide, 'LONG', np.ptp(co[:, 1]))
face = np.array([-math.cos(.6), 0, math.sin(.6)]); across = np.array([math.sin(.6), 0, math.cos(.6)])   # 34 degrees up; Blender's -x is Unity's +x
rel = co - mid; a, t = rel[:, 1], rel @ across
deep = np.array([.40 * wide + .16 * wide * perlin.noise(Vector((x * 6, y / wide * 4, 1))) + .16 * wide * perlin.noise(Vector((x * 9, y / wide * 11, 5))) + .07 * wide * perlin.noise(Vector((x * 16, y / wide * 26, 7))) + 2.2 * wide * max(0, abs(x) / np.ptp(co[:, 1]) * 2 - .5 - .5 * perlin.noise(Vector((3 + (x > 0) * 9, y / wide * 9, 9)))) for x, y in zip(a, t)])
over = rel @ face - deep; torn = over > 0; whole = co.copy(); bark = [[tuple(me.uv_layers.active.data[l].uv) for l in p.loop_indices] for p in me.polygons]; co[torn] -= face * over[torn, None]; me.vertices.foreach_set('co', co.ravel())
me.materials.append(material('split')); layer = me.uv_layers.active.data
heart = lambda i: (.25 + max(-.24, min(.24, t[i] / .4)), a[i] / .4)   # left half of the picture, 40 cm square
for p in me.polygons:
    if all(torn[i] for i in p.vertices):
        p.material_index = 1
        for l in p.loop_indices: layer[l].uv = heart(me.loops[l].vertex_index)
# Moss on its back, in cushions a few millimetres high, with ragged edges.
ups = np.array([v.normal[2] for v in me.vertices]); grown = ups + np.array([.55 * perlin.noise(Vector(v * 17)) + .3 * perlin.noise(Vector(v * 45)) for v in whole]) - .62
green = (grown > 0) & ~torn; mossy = [p.index for p in me.polygons if p.material_index == 0 and all(green[i] for i in p.vertices)]
co[green] += (0, 0, 1) * (np.minimum(grown[green] * .03, .007) * (1 + .5 * np.array([perlin.noise(Vector(v * 90)) for v in whole[green]])))[:, None]; me.vertices.foreach_set('co', co.ravel())
for f in mossy:
    me.polygons[f].material_index = 1
    for l in me.polygons[f].loop_indices: i = me.loops[l].vertex_index; layer[l].uv = (.75 + max(-.24, min(.24, rel[i, 0] / .4)), a[i] / .4)
me.update(); print('TORN', sum(p.material_index for p in me.polygons), 'of', len(me.polygons))
b = bmesh.new(); b.from_mesh(o.data); print('OPEN EDGES', sum(len(e.link_faces) == 1 for e in b.edges)); b.free()
def sliver(k, lo, hi, span, long, thick, co=co):
    """What was torn off there: bark on its back, on its face the same torn wood. A strip of it, whose ends run out along the grain."""
    edge = lambda y, s: .05 * wide * perlin.noise(Vector((y * 30, s * 7 + k, 3))) + .12 * wide * perlin.noise(Vector((y * 9, s * 5 + k, 8)))
    end = np.array([.72 + .3 * perlin.noise(Vector((u / wide * 9, k * 3.3, 1))) for u in t]) * np.abs(a).max()   # every fibre broke at its own length
    ok = torn & (t > lo * wide + np.array([edge(y, 1) for y in a])) & (t < hi * wide + np.array([edge(y, 2) for y in a])) & (np.abs(a) < end)
    faces = [p for p in me.polygons if all(ok[i] for i in p.vertices)]; seen = {}
    for p in faces:
        for e in p.edge_keys: seen[e] = seen.get(e, 0) + 1
    rim = {i for e, n in seen.items() if n == 1 for i in e}
    middle = (co[ok] + whole[ok]).mean(0) / 2; turn = np.stack([across, (0, 1, 0), -face])   # it lies on its bark
    def at(x): v = turn @ (x - middle); return v[0] * span, v[1] * long, v[2] * thick
    v, index, polygons, uv, mats = [], {}, [], [], []
    def vertex(i, back):
        key = i, back and i not in rim
        if key not in index: index[key] = len(v); v.append(at(whole[i] if key[1] else co[i]))
        return index[key]
    for p in faces:
        polygons.append([vertex(i, True) for i in p.vertices]); uv.append(bark[p.index]); mats.append(0)
        polygons.append([vertex(i, False) for i in p.vertices][::-1]); uv.append([heart(i) for i in p.vertices][::-1]); mats.append(1)
    m = bpy.data.meshes.new('sliver'); m.from_pydata(v, [], polygons); layer = m.uv_layers.new(name='UVMap').data
    for p, own, mat in zip(m.polygons, uv, mats):
        p.material_index = mat; p.use_smooth = True
        for l, q in zip(p.loop_indices, own): layer[l].uv = q
    m.materials.append(material('dead_tree_trunk')); m.materials.append(material('split')); m.validate()
    b = bmesh.new(); b.from_mesh(m); left = set(b.verts)
    while left:   # crumbs that hang on nothing
        part, grow = set(), [left.pop()]
        while grow: x = grow.pop(); part.add(x); new = {e.other_vert(x) for e in x.link_edges} & left; left -= new; grow += new
        if len(part) < 60: bmesh.ops.delete(b, geom=list(part), context='VERTS')
    b.to_mesh(m); b.free()
    s = bpy.data.objects.new('sliver', m); scene.collection.objects.link(s); print('SLIVER', k, len(m.polygons), 'faces', np.ptp(np.array(v), 0).round(3)); return s
def tidy(o):
    b = bmesh.new(); b.from_mesh(o.data); bmesh.ops.dissolve_degenerate(b, dist=.0005, edges=b.edges[:]); bmesh.ops.triangulate(b, faces=b.faces[:]); bmesh.ops.recalc_face_normals(b, faces=b.faces[:])
    bmesh.ops.delete(b, geom=[v for v in b.verts if not v.link_faces], context='VERTS'); b.to_mesh(o.data); b.free(); o.data.set_sharp_from_angle(angle=math.radians(35)); return o
slivers = [sliver(k, *how) for k, how in enumerate(((-.75, -.1, 1, 1.1, 1.1), (-.2, .5, .8, .95, .9), (.25, .85, .9, .75, 1)))] + [sliver(3, -.7, .75, 1.1, 1.15, 1.7, whole - face * .006)]   # the last is bark alone
# What the rot has left of the rest: cubes, most of them close by, the largest first.
rng = np.random.default_rng(8); v, f, uv = [], [], []; pic = bpy.data.images.load(f'{kit.out}/rotten_heart_d.jpg'); pic = np.array(pic.pixels[:]).reshape(1024, 1024, 4)[20:-60, 20:450]
red = np.argwhere(pic[..., 0] > 1.4 * pic[..., 2]) + 20   # most crumbs are of the red wood
dark = red[np.argsort(pic[red[:, 0] - 20, red[:, 1] - 20, 0], kind='stable')][:len(red) // 4]; red = rng.permutation(red)
for big in np.sort(rng.gamma(4, .0021, 420))[::-1]:
    c = np.array(np.meshgrid(*[(-1, 1)] * 3, indexing='ij')).reshape(3, -1).T * big * rng.uniform((.5, .7, .4), (.9, 2.4, .8)) * .5 * rng.uniform(.7, 1.25, (8, 3)); q = Matrix.Rotation(rng.uniform(0, 6.3), 3, 'Z') @ Matrix.Rotation(rng.normal(0, .35), 3, 'X') @ Matrix.Rotation(rng.normal(0, .35), 3, 'Y')
    c = c @ np.array(q).T + (*(rng.standard_normal(2) * (.09, .15)), big * .3); u0 = red[rng.integers(len(red))][::-1] / 1024 if rng.random() < .7 else rng.uniform((.03, 0), (.42, 1)); n = len(v); v += c.tolist()
    for side in ((0, 1, 3, 2), (4, 6, 7, 5), (0, 4, 5, 1), (2, 3, 7, 6), (0, 2, 6, 4), (1, 5, 7, 3)): f.append([n + i for i in side]); uv += [(u0 + np.array(s) * big / .4).tolist() for s in ((0, 0), (1, 0), (1, 1), (0, 1))]
def dust(cell):
    """The mulch they lie in, a low ragged heap that sinks into the ground at its rim: on the bare white shingle they were charcoal on a cloth. Every cell shows a crumb of its own."""
    own = np.random.default_rng(3); nx, ny = int(.62 / cell), int(.96 / cell); high = np.empty((ny + 1, nx + 1)); at = np.empty((ny + 1, nx + 1, 3))
    for j in range(ny + 1):
        for i in range(nx + 1):
            x, y = (i / nx - .5) * .62 + own.normal(0, cell * .2), (j / ny - .5) * .96 + own.normal(0, cell * .2); r = math.hypot(x / .19, y / .31)
            z = .05 * (1 - r) + .042 * perlin.noise(Vector((x * 9, y * 9, 2))) + .014 * perlin.noise(Vector((x * 31, y * 31, 4))); high[j, i] = z = max(-.03, min(z, .03)); at[j, i] = x, y, z + (own.normal(0, .0035) if z > 0 else 0)
    v = at.reshape(-1, 3).tolist(); f, uv = [], []
    for j in range(ny):
        for i in range(nx):
            if high[j:j + 2, i:i + 2].max() < -.012: continue
            n = j * (nx + 1) + i; u0 = (dark if own.random() < .55 else red)[own.integers(len(dark))][::-1] / 1024; f.append((n, n + 1, n + nx + 2, n + nx + 1)); uv += [(u0 + np.array(s) * min(cell, .03) / .4).tolist() for s in ((0, 0), (1, 0), (1, 1), (0, 1))]
    return v, f, uv
def crumbs(n, cell):
    dv, df, duv = dust(cell); k = 8 * n
    m = bpy.data.meshes.new('crumbs'); m.from_pydata(v[:k] + dv, [], f[:6 * n] + [[k + i for i in q] for q in df]); m.uv_layers.new(name='UVMap').data.foreach_set('uv', np.array(uv[:24 * n] + duv).ravel()); m.materials.append(material('split'))
    o = bpy.data.objects.new('crumbs', m); scene.collection.objects.link(o); return tidy(o)
made = distances('rotten', o, (5000, 900, 180))
folder = kit.out; kit.out = os.path.abspath(folder + '/../Places'); splinters = [export(f'sliver_{k}', [tidy(thinned(s, f'sliver_{k}', n)) for n in (1400, 460, 160)]) for k, s in enumerate(slivers)] + [export('crumbs', [crumbs(*n) for n in ((420, .016), (130, .03), (30, .07))])]; [bpy.data.objects.remove(s) for s in slivers]; kit.out = folder
if 'look' in args:
    for k, x in enumerate(splinters): x.location = (-.32, -.36 + .24 * k, -.1) if k < 4 else (-.3, 0, -.12)
    m = material('dead_tree_trunk'); m.use_nodes = True; nt = m.node_tree; p = next(n for n in nt.nodes if n.type == 'BSDF_PRINCIPLED'); p.inputs['Roughness'].default_value = .85
    t = nt.nodes.new('ShaderNodeTexImage'); t.image = bpy.data.images.load(f'{kit.out}/dead_tree_trunk_d.jpg'); nt.links.new(t.outputs[0], p.inputs['Base Color'])
    u = nt.nodes.new('ShaderNodeTexImage'); u.image = bpy.data.images.load(f'{kit.out}/dead_tree_trunk_n.jpg'); u.image.colorspace_settings.name = 'Non-Color'; k = nt.nodes.new('ShaderNodeNormalMap'); nt.links.new(u.outputs[0], k.inputs['Color']); nt.links.new(k.outputs[0], p.inputs['Normal'])
    q = material('split'); q.use_nodes = True; t = q.node_tree.nodes.new('ShaderNodeTexImage'); t.image = bpy.data.images.load(f'{kit.out}/rotten_heart_d.jpg'); f = next(n for n in q.node_tree.nodes if n.type == 'BSDF_PRINCIPLED'); q.node_tree.links.new(t.outputs[0], f.inputs['Base Color']); f.inputs['Roughness'].default_value = .85
    w = scene.world or bpy.data.worlds.new('w'); scene.world = w; w.use_nodes = True; g = next(n for n in w.node_tree.nodes if n.type == 'BACKGROUND'); g.inputs[0].default_value = (.7, .8, 1, 1); g.inputs[1].default_value = 1.2
    s = bpy.data.objects.new('sun', bpy.data.lights.new('sun', 'SUN')); s.data.energy = 4; s.rotation_euler = (.7, .3, .5); scene.collection.objects.link(s)
    c = bpy.data.objects.new('cam', bpy.data.cameras.new('cam')); scene.collection.objects.link(c); scene.camera = c; c.data.lens = 50; c.data.clip_start = .01
    scene.render.engine = 'CYCLES'; scene.cycles.samples = 24; scene.render.resolution_x, scene.render.resolution_y = 640, 480; scene.view_settings.view_transform = 'Standard'
    for i, at in enumerate(((.35, .75, .4), (.35, -.75, .4), (.85, 0, .3), (-.85, .1, .3), (0, .1, .95), (.1, .1, -.95))):
        c.location = at; c.rotation_euler = (-c.location).to_track_quat('-Z', 'Y').to_euler(); scene.render.filepath = f'{args[args.index("look") + 1]}/r{i}.png'; bpy.ops.render.render(write_still=True)
