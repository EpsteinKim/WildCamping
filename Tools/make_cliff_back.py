"""Blender: a body for the practice cliff. make_cliff.py leaves six open sheets of scanned rock with their edges in the air: from the side one saw past them and through the gap behind.
Tools/blender.sh --factory-startup -b -P Tools/make_cliff_back.py -- <cliff.fbx as make_cliff.py wrote it> Assets/Art/Climb/cliff.fbx [folder for grey pictures]
Its two flanks, a third scan full of slanting pits, are left out: beside the level beds of the middle they looked like another rock. The middle's own two scans, larger, turned and unlike each other, stand there instead.
The open edges of every sheet that stands are drawn back into the hill (+y) as broken rock. Vertex colours as Rock.hlsl reads them: red how sharp the scan is there, green 0 in corners, 1 on edges; blue 1: the valley's grey stone."""
import bpy, bmesh, sys, os, math
import numpy as np
from mathutils import Vector, Matrix, noise, kdtree
src, out, *pictures = (os.path.abspath(p) for p in sys.argv[sys.argv.index('--') + 1:])
bpy.ops.wm.read_factory_settings(use_empty=True); bpy.ops.import_scene.fbx(filepath=src)
cliff = next(o for o in bpy.context.scene.objects if o.name == 'cliff_LOD0')
for o in list(bpy.context.scene.objects):
    if o != cliff: bpy.data.objects.remove(o)
cliff.data.transform(cliff.matrix_world); cliff.matrix_world.identity()
for m in cliff.data.materials: m.name = m.name.split('.')[0]
side = next(i for i, m in enumerate(cliff.data.materials) if m.name == 'mountainside')

bm = bmesh.new(); bm.from_mesh(cliff.data); bmesh.ops.delete(bm, geom=[f for f in bm.faces if f.material_index == side], context='FACES'); bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-5)
side = next(i for i, m in enumerate(cliff.data.materials) if m.name == 'rock_face_02')
bm.faces.ensure_lookup_table(); left = set(bm.faces); scans = {}
while left: # the middle's two standing sheets
    todo = [left.pop()]; part = list(todo)
    while todo:
        for e in todo.pop().edges:
            for f in e.link_faces:
                if f in left: left.discard(f); todo.append(f); part.append(f)
    high = max(v.co.z for f in part for v in f.verts) - min(v.co.z for f in part for v in f.verts)
    if len(part) > 10000 and high > 4: scans['broad' if len(part) < 25000 else 'bedded'] = part
def flank(scan, x, y, z, size, yaw=0, tilt=0, roll=0, mirror=False, seed=0):
    """A sheet once more: middle at x, its foremost tenth at y, its lower edge at z."""
    verts = list({v for f in scans[scan] for v in f.verts}); mid = sum((v.co for v in verts), Vector()) / len(verts)
    rim = [v.co - mid for v in verts if v.is_boundary]; tree = kdtree.KDTree(len(rim))
    for i, p in enumerate(rim): tree.insert(p, i)
    tree.balance(); turn = Matrix.Rotation(math.radians(yaw), 3, 'Z') @ Matrix.Rotation(math.radians(tilt), 3, 'X') @ Matrix.Rotation(math.radians(roll), 3, 'Y') @ Matrix.Diagonal((-size if mirror else size, size, size)); at = {}
    for v in verts:
        p = v.co - mid; wide = .45 + .9 * max(0, .5 + noise.noise(p * 1.1 + Vector((seed, 0, 0)))); k = 1 - min(1, tree.find(p)[2] / wide) # its cut edge goes back into the hill, here sooner, there later; the upper one turns over and down, or from the top one saw a thin plate from behind
        p.y += 1.1 * k * k * (3 - 2 * k); p.z -= 1.2 * k * k * min(1, max(0, p.z)); p.x -= math.copysign(k * (.1 + 1.1 * max(0, .4 + noise.noise(Vector((seed, p.x, p.z * .9))))), p.x); at[v] = turn @ p
    front = sorted(p.y for p in at.values())[len(at) // 10]; low = min(p.z for p in at.values())
    new = {v: bm.verts.new(p + Vector((x, y - front, z - low))) for v, p in at.items()}; uv = bm.loops.layers.uv[0]
    for f in scans[scan]:
        loops = [(new[l.vert], l[uv].uv.copy()) for l in f.loops]
        if mirror: loops.reverse()
        g = bm.faces.new([v for v, _ in loops]); g.material_index, g.smooth = f.material_index, True
        for l, (_, c) in zip(g.loops, loops): l[uv].uv = c
flank('broad', -5.6, .7, -1.2, 1.6, yaw=14, tilt=-16, roll=-5, mirror=True, seed=3)
flank('bedded', 5, .8, -1.4, 1.7, yaw=-18, tilt=-9, roll=5, seed=11)
flank('bedded', -10.6, 2.2, -1.6, 1.35, yaw=36, tilt=-10, roll=-7, mirror=True, seed=23)
flank('broad', 10.3, 2.7, -1.8, 1.15, yaw=-38, tilt=-20, roll=8, seed=31)
flank('bedded', -5.2, 3.7, 4.3, 1.05, yaw=12, tilt=-8, roll=-3, mirror=True, seed=41)
flank('broad', 5.4, 3.9, 4.6, .85, yaw=-14, tilt=-24, roll=6, seed=53)
left = {e for e in bm.edges if len(e.link_faces) == 1}; loops = []; flat = []
while left:
    todo = [left.pop()]; loop = list(todo)
    while todo:
        for v in todo.pop().verts:
            for f in v.link_edges:
                if f in left: left.discard(f); todo.append(f); loop.append(f)
    size = [max(v.co[i] for e in loop for v in e.verts) - min(v.co[i] for e in loop for v in e.verts) for i in range(3)]
    if size[2] > 3: loops.append(loop) # the ledge and the top lie flat
    elif max(size) > 3: flat.append(loop)
def sink(loop, edge, side, down, back, narrow):
    """Draws a sheet back into the rock along its rim where edge(p), as far as side(x)."""
    every = {v for e in loop for v in e.verts}; rim = [v.co.copy() for v in every if edge(v.co)]; tree = kdtree.KDTree(len(rim)); mid = sum(rim, Vector()) / len(rim)
    for i, p in enumerate(rim): tree.insert(p, i)
    tree.balance(); todo = every; done = set(todo)
    while todo: todo = {e.other_vert(v) for v in todo for e in v.link_edges} - done; done |= todo
    for v in done:
        k = 1 - min(1, tree.find(v.co)[2] / (.7 + .5 * noise.noise(v.co))); k = min(1, max(0, side(v.co.x - mid.x, v.co.x))) * k * k * (3 - 2 * k); v.co.z -= down * k; v.co.y += back * k; v.co.x -= math.copysign(narrow * k, v.co.x - mid.x)
for loop in flat: # their corners stood up like horns: at both sides, clear of the climb
    top = max(v.co.z for e in loop for v in e.verts) > 9; sink(loop, lambda p: True, lambda x, _: (abs(x) - 2.4) / .6, 1.7 if top else .7, 1.9, .6)
    if top: sink(loop, lambda p: p.y < 4.9, lambda _, x: (x - .7) / .4, .5, 0, 0) # and its front edge a thin plate, seen from the top

ROWS, FAR = 12, 11.5
def rough(p, t):
    """Moves a point of the back: beds and blocks as in the scans, nothing where it meets the sheet."""
    n = noise.noise_vector(p * .45) * .7 + noise.noise_vector(p * 1.3) * .3 + noise.noise_vector(p * 3.1) * .12
    step = math.floor(p.z * 1.4 + noise.noise(p * .3) * 1.5) * 12.9898
    n += Vector((.6, 1, 0)) * ((math.sin(step) * 43758.5453) % 1 - .5) * .8 # forward too: beside the climb it was a smooth strip
    return n * min(1, t * 5)
back = bmesh.new()
for loop in loops:
    row = {}; mid = sum((v.co.x for e in loop for v in e.verts)) / (2 * len(loop))
    def at(v, r):
        if (v, r) not in row:
            t = (r / ROWS) ** 1.3; p = v.co.copy()
            if r:
                low = 7.9 if abs(mid) > 3 else 9.6 # what the ground on top of it covers (ClimbBuilder.Dig)
                p = Vector((p.x + (p.x - mid) * (.22 * t if abs(mid) > 3 or p.z > 5 else 1.1 * min(1, t * 5)), # the pillar broadens at once, or one saw the slope behind between it and the flanks
                             p.y + (FAR - p.y) * t, p.z + (min(p.z, low) - p.z) * min(1, t * 1.6)))
                p += rough(p, t)
            row[v, r] = back.verts.new(p)
        return row[v, r]
    for e in loop:
        a, b = e.verts; f = e.link_faces[0]
        i = [v for v in f.verts].index(a)
        if f.verts[(i + 1) % len(f.verts)] == b: a, b = b, a # so that the back goes round the edge the same way the sheet does
        for r in range(ROWS): back.faces.new((at(a, r), at(b, r), at(b, r + 1), at(a, r + 1)))
bmesh.ops.triangulate(back, faces=back.faces)
uv = back.loops.layers.uv.new(cliff.data.uv_layers[0].name)
for f in back.faces:
    f.smooth = True
    for l in f.loops: l[uv].uv = (l.vert.co.y / 5 + l.vert.co.x / 9, l.vert.co.z / 5)
me = bpy.data.meshes.new('back'); back.to_mesh(me); body = bpy.data.objects.new('back', me); bpy.context.collection.objects.link(body)
for m in cliff.data.materials: me.materials.append(m)
bpy.context.view_layer.objects.active = body
d = body.modifiers.new('d', 'DECIMATE'); d.ratio = min(1, 14000 / len(me.polygons)); bpy.ops.object.modifier_apply(modifier='d')
for p in body.data.polygons: p.material_index = side

def colour(o, sharp):
    """Green: how far a vertex stands out from its neighbours, some rings wide."""
    me = o.data; n = len(me.vertices); co = np.empty(n * 3); me.vertices.foreach_get('co', co); co = co.reshape(-1, 3); no = np.empty(n * 3); me.vertices.foreach_get('normal', no); no = no.reshape(-1, 3)
    e = np.empty(len(me.edges) * 2, int); me.edges.foreach_get('vertices', e); a, b = e.reshape(-1, 2).T
    def mean(x):
        s = x.copy(); c = np.ones(n)
        np.add.at(s, a, x[b]); np.add.at(s, b, x[a]); np.add.at(c, a, 1); np.add.at(c, b, 1)
        return s / (c[:, None] if x.ndim > 1 else c)
    m = co
    for _ in range(6): m = mean(m)
    out_ = ((co - m) * no).sum(1); out_ = mean(mean(out_)); out_ /= np.std(out_) * 4
    # Where a rim was drawn back the scan's picture is drawn out with it: there the mountain's own pattern takes over.
    me.calc_loop_triangles(); t = np.empty(len(me.loop_triangles) * 3, int); me.loop_triangles.foreach_get('vertices', t); l = np.empty(len(t), int); me.loop_triangles.foreach_get('loops', l); t, l = t.reshape(-1, 3), l.reshape(-1, 3)
    w = np.empty(len(me.loops) * 2); me.uv_layers[0].data.foreach_get('uv', w); w = w.reshape(-1, 2); E = np.stack((co[t[:, 1]] - co[t[:, 0]], co[t[:, 2]] - co[t[:, 0]]), 2); U = np.stack((w[l[:, 1]] - w[l[:, 0]], w[l[:, 2]] - w[l[:, 0]]), 2)
    good = abs(np.linalg.det(U)) > 1e-12; way = np.full(len(t), 9.); s_ = np.linalg.svd(E[good] @ np.linalg.inv(U[good]), compute_uv=False); way[good] = np.minimum(9, s_[:, 0] / np.maximum(s_[:, 1], 1e-9))
    drawn = np.zeros(n); many = np.zeros(n); np.add.at(drawn, t, way[:, None]); np.add.at(many, t, 1); drawn = mean(drawn / np.maximum(many, 1)); print('DRAWN OUT', o.name, np.percentile(drawn, (10, 50, 75, 90, 97)).round(2))
    sharp = .02 + (sharp - .02) * np.clip((2.6 - drawn) / 1, 0, 1)
    c = np.ones((n, 4), np.float32); c[:, 0] = sharp; c[:, 1] = np.clip(.62 + out_, 0, 1); c[:, 2] = 1; c[:, 3] = 0
    me.color_attributes.new('Col', 'FLOAT_COLOR', 'POINT').data.foreach_set('color', c.ravel())
bm.to_mesh(cliff.data); colour(cliff, .5); colour(body, .02)
bpy.ops.object.select_all(action='DESELECT'); body.select_set(True); cliff.select_set(True); bpy.context.view_layer.objects.active = cliff; bpy.ops.object.join()
cliff.name = cliff.data.name = 'cliff_LOD0'
# What no eye before it or above it reaches goes, with two rings of triangles to spare.
from mathutils.bvhtree import BVHTree
bm = bmesh.new(); bm.from_mesh(cliff.data); bm.faces.ensure_lookup_table(); tree = BVHTree.FromBMesh(bm)
ways = [Vector((math.sin(a) * math.cos(e), -math.cos(a) * math.cos(e), math.sin(e))) for e in (.05, .6, 1.3) for a in (0, -.7, .7, -1.4, 1.4)]
def open_(f): c = f.calc_center_median(); return any(tree.ray_cast(c + d * .03, d, 40)[0] is None for d in ways)
seen = {f for f in bm.faces if open_(f)}
for _ in range(2): seen |= {g for f in seen for v in f.verts for g in v.link_faces}
print('SEEN', len(bm.faces), len(seen)); bmesh.ops.delete(bm, geom=[f for f in bm.faces if f not in seen], context='FACES'); 
left = set(bm.faces)
while left: # scraps that hang in the air
    todo = [left.pop()]; part = list(todo)
    while todo:
        for e in todo.pop().edges:
            for f in e.link_faces:
                if f in left: left.discard(f); todo.append(f); part.append(f)
    if len(part) < 150: bmesh.ops.delete(bm, geom=part, context='FACES')
# Behind the rim it all lies under earth (ClimbBuilder.Dig).
bmesh.ops.delete(bm, geom=[f for f in bm.faces if min(v.co.y for v in f.verts) > 9.8], context='FACES')
bm.to_mesh(cliff.data); bm.free()

def lod(name, ratio):
    c = bpy.data.objects.new(name, cliff.data.copy()); c.data.name = name; bpy.context.collection.objects.link(c); bpy.context.view_layer.objects.active = c
    c.modifiers.new('d', 'DECIMATE').ratio = ratio; bpy.ops.object.modifier_apply(modifier='d'); return c
full = len(cliff.data.polygons); low = [lod('cliff_LOD1', 40000 / full), lod('cliff_LOD2', 10000 / full)]
# The face that is climbed keeps every triangle of the scan: thinned out with the rest its holds moved, and the check (ClimbBuilder.Check: lower DONE, upper DONE) fell off. Nor may its lip be bent.
rest = cliff.vertex_groups.new(name='rest'); rest.add([v.index for v in cliff.data.vertices if not (abs(v.co.x) < 2.5 and v.co.y < 5)], 1, 'REPLACE'); print('CLIMBED', sum(abs(v.co.x) < 2.5 and v.co.y < 5 for v in cliff.data.vertices) * 2)
bpy.context.view_layer.objects.active = cliff; d = cliff.modifiers.new('d', 'DECIMATE'); d.ratio = 90000 / full; d.vertex_group = 'rest'; d.vertex_group_factor = 1000; bpy.ops.object.modifier_apply(modifier='d'); cliff.vertex_groups.clear(); print('KEPT', sum(abs(v.co.x) < 2.5 and v.co.y < 5 for v in cliff.data.vertices) * 2); all_ = [cliff] + low # what is finer the scans' normal maps show
bpy.ops.object.select_all(action='DESELECT')
for o in all_: o.select_set(True)
print('CLIFF', [len(o.data.polygons) for o in all_], [round(x, 2) for x in cliff.dimensions], 'loops', [len(l) for l in loops])
bpy.ops.export_scene.fbx(filepath=out, use_selection=True, object_types={'MESH'}, bake_space_transform=True, apply_scale_options='FBX_SCALE_UNITS', mesh_smooth_type='OFF', add_leaf_bones=False, colors_type='LINEAR')

if pictures:
    for o in all_[1:]: o.hide_render = True
    scene = bpy.context.scene; v = []; f = []
    for i in range(41):
        for j in range(41):
            x, y = i - 20, j * .6 - 12; b = y - 2.5 * min(1, max(0, (abs(x) - 3.5) / 2.5)); ramp = lambda a, c: min(1, max(0, (b - a) / (c - a)))
            v.append((x, y, ramp(2, 4) * 4.1 + ramp(4.2, 7.2) * (6.1 if abs(x) < 4 else 4.4) - .1)) # ClimbBuilder.Dig
            if i and j: a = i * 41 + j; f.append((a, a - 1, a - 42, a - 41))
    m = bpy.data.meshes.new('ground'); m.from_pydata(v, [], f); g = bpy.data.objects.new('ground', m); scene.collection.objects.link(g)
    for o, c in ((g, (.12, .13, .08, 1)), (cliff, (.35, .35, .35, 1))):
        k = bpy.data.materials.new('k'); k.use_nodes = True; next(n for n in k.node_tree.nodes if n.type == 'BSDF_PRINCIPLED').inputs['Base Color'].default_value = c; o.data.materials.clear(); o.data.materials.append(k)
    s = bpy.data.objects.new('sun', bpy.data.lights.new('sun', 'SUN')); s.data.energy = 2.6; s.rotation_euler = [math.radians(a) for a in (48, 0, -35)]; scene.collection.objects.link(s)
    w = bpy.data.worlds.new('w'); scene.world = w; w.use_nodes = True; b = next(n for n in w.node_tree.nodes if n.type == 'BACKGROUND'); b.inputs[0].default_value = (.6, .75, 1, 1); b.inputs[1].default_value = .55
    scene.render.engine = 'CYCLES'; scene.cycles.samples = 12; scene.cycles.use_denoising = True; scene.cycles.max_bounces = 2; scene.render.resolution_x, scene.render.resolution_y = 960, 540; scene.view_settings.view_transform = 'Standard'; scene.render.image_settings.file_format = 'JPEG'
    cam = bpy.data.objects.new('cam', bpy.data.cameras.new('cam')); scene.collection.objects.link(cam); cam.data.sensor_fit = 'VERTICAL'; cam.data.angle = math.radians(65); scene.camera = cam
    for name, eye, to in (('front', (0, -17, 1.65), (0, 0, 5)), ('left', (-11, -11, 1.65), (0, 0, 5)), ('right', (12, -9, 1.65), (2, 0, 5)), ('near', (-6, -6, 1.65), (-3, 0, 4)), ('top', (0, 5.5, 12.4), (0, .5, 7)), ('ledge', (-1, 1.6, 6.9), (1, -1.4, 4.6))):
        cam.location = eye; cam.rotation_euler = (Vector(to) - Vector(eye)).to_track_quat('-Z', 'Y').to_euler(); scene.render.filepath = f'{pictures[0]}/c_{name}.jpg'; bpy.ops.render.render(write_still=True)
