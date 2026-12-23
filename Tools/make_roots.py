"""Blender: the roots of a pine that lie bare across a trodden path (Places/roots.fbx) and their picture, from Poly Haven's scan pine_roots (CC0).
Tools/blender.sh --factory-startup -b -P Tools/make_roots.py -- <folder with pine_roots/pine_roots.gltf and textures/> Assets/Art/Places [picture.jpg]
The scan is roots in a plate of soil. The soil is levelled and taken away, and the roots' lower rim is drawn down into the ground, so that PlacesBuilder.Roots can lay them on any path: a flat one is made here, height 0 is the path."""
import bpy, bmesh, sys, os, math
import numpy as np
from mathutils import Matrix, Vector, kdtree

args = sys.argv[sys.argv.index('--') + 1:]; src, out = (os.path.abspath(p) for p in args[:2])
for o in list(bpy.data.objects): bpy.data.objects.remove(o)
scene = bpy.context.scene
bpy.ops.import_scene.gltf(filepath=f'{src}/pine_roots/pine_roots.gltf')
plate = min((o for o in bpy.data.objects if o.type == 'MESH'), key=lambda o: o.name)  # the other plate falls into short bits
for o in list(bpy.data.objects):
    if o is not plate: bpy.data.objects.remove(o)
SIDE, WIDER = 1024, 1.35  # a metre of root is a third longer than the scan's: it spans a path
plate.data.transform(plate.matrix_world); plate.parent = None; plate.matrix_world = Matrix(); me = plate.data
n = len(me.vertices); co = np.empty(n * 3); me.vertices.foreach_get('co', co); co = co.reshape(-1, 3); co[:, :2] -= (co[:, :2].max(0) + co[:, :2].min(0)) / 2
# The soil under each point: the scan without its ridges narrower than a hand (lowest, then highest, over a disc), so that a slope of the plate stays a slope.
CELL = .01; key = np.floor(co[:, :2] / CELL).astype(int); base = key.min(0) - 8; size = key.max(0) - base + 9; low = np.full(size, np.nan)
order = np.argsort(-co[:, 2]); q = (key - base)[order]; low[q[:, 0], q[:, 1]] = co[order, 2]  # the lowest is written last
def near(a, r, f): return f(np.stack([np.roll(a, (i, j), (0, 1)) for i in range(-r, r + 1) for j in range(-r, r + 1) if i * i + j * j <= r * r + 1]), 0)
with np.errstate(all='ignore'):
    import warnings; warnings.simplefilter('ignore')
    soil = near(near(near(low, 1, np.nanmean), 5, np.nanmin), 5, np.nanmax); soil = near(soil, 3, np.nanmean)
q = key - base; high = co[:, 2] - soil[q[:, 0], q[:, 1]]; co[:, 2] = high
me.vertices.foreach_set('co', (co * WIDER).ravel())
b = bmesh.new(); b.from_mesh(me); b.verts.ensure_lookup_table(); b.normal_update()
LEAST = .013
bmesh.ops.delete(b, geom=[f for f in b.faces if max(high[v.index] for v in f.verts) < LEAST or f.normal.z < .1], context='FACES')  # nor is their underside seen
# Crumbs of soil go too: whatever hangs together over less than a hand's length.
seen = set(); small = []
for v in b.verts:
    if v in seen: continue
    part, todo = [], [v]; seen.add(v)
    while todo:
        u = todo.pop(); part.append(u)
        for e in u.link_edges:
            w = e.other_vert(u)
            if w not in seen: seen.add(w); todo.append(w)
    p = np.array([u.co[:] for u in part]); span = np.ptp(p, 0)
    if math.hypot(span[0], span[1]) < .24 or p[:, 2].max() < .017 * WIDER: small += part
bmesh.ops.delete(b, geom=small, context='VERTS')
# Some arch a hand above the soil, and their sides would stand on the path like boards. So the outline, the bark and its small shape are the scan's, and the round of the back is drawn anew: half a root, as wide as it is there.
rims = [v for v in b.verts if v.is_boundary]
for _ in range(12):
    to = {v: sum(((e.other_vert(v).co - v.co) for e in v.link_edges if e.is_boundary), Vector()) / 4 for v in rims}
    for v, step in to.items(): v.co.x += step.x; v.co.y += step.y
def plane(points): t = kdtree.KDTree(len(points)); [t.insert((x, y, 0), i) for i, (x, y) in enumerate(points)]; t.balance(); return t
edge = plane([v.co[:2] for v in rims]); every = plane([v.co[:2] for v in b.verts]); was = np.array([v.co.z for v in b.verts])
inside = np.array([edge.find((v.co.x, v.co.y, 0))[2] for v in b.verts]); rounds = []
for i, v in enumerate(b.verts):
    round_ = [j for _, j, _ in every.find_range((v.co.x, v.co.y, 0), .035)]; w = max(inside[round_].max(), .008); d = min(inside[i], w)
    rounds.append(-.012 if v.is_boundary else min(.034, math.sqrt(2 * w * d - d * d) * 1.1) + .3 * float(np.clip(was[i] - was[round_].mean(), -.012, .012)))
for v, z in zip(b.verts, rounds): v.co.z = z
bmesh.ops.smooth_vert(b, verts=[v for v in b.verts if not v.is_boundary], factor=.5, use_axis_x=False, use_axis_y=False, use_axis_z=True)
b.to_mesh(me); b.free()
me.materials.clear(); scene.collection.objects.link(plate) if plate.name not in scene.collection.objects else None
bpy.context.view_layer.objects.active = plate; bpy.ops.object.select_all(action='DESELECT'); plate.select_set(True)
bpy.ops.mesh.customdata_custom_splitnormals_clear(); bpy.ops.object.shade_smooth()

# Most of the scan's picture is soil: what is left gets a picture of its own.
scene.render.engine = 'CYCLES'; scene.cycles.device = 'CPU'; scene.cycles.samples = 8; scene.render.bake.margin = 8
skin = bpy.data.materials.new('roots'); me.materials.append(skin); me.polygons.foreach_set('material_index', [0] * len(me.polygons)); skin.use_nodes = True; t = skin.node_tree; t.nodes.clear()
old = me.uv_layers.active.name; me.uv_layers.new(name='roots'); me.uv_layers.active = me.uv_layers['roots']
p = np.array([v.co[:2] for v in me.vertices]); least, span = p.min(0) - .01, np.ptp(p, 0) + .02  # from above, as one sees them; the left half over the right one
for f in me.polygons:
    right = f.center.x > least[0] + span[0] / 2
    for l in f.loop_indices: x, y = (p[me.loops[l].vertex_index] - least) / span; me.uv_layers['roots'].data[l].uv = (min(1, max(0, x * 2 - right)), (y + right) / 2)
new = lambda kind: t.nodes.new('ShaderNode' + kind)
uv, pic, bumps, turn, body, end, goal = new('UVMap'), new('TexImage'), new('TexImage'), new('NormalMap'), new('BsdfDiffuse'), new('OutputMaterial'), new('TexImage')
uv.uv_map = turn.uv_map = old
for node, kind in (pic, 'diff'), (bumps, 'nor_gl'): node.image = bpy.data.images.load(f'{src}/pine_roots/textures/pine_roots_a_{kind}_2k.jpg'); t.links.new(uv.outputs[0], node.inputs[0])
bumps.image.colorspace_settings.name = 'Non-Color'
for a, b_ in ((pic.outputs[0], body.inputs['Color']), (bumps.outputs[0], turn.inputs['Color']), (turn.outputs[0], body.inputs['Normal']), (body.outputs[0], end.inputs[0])): t.links.new(a, b_)
t.nodes.active = goal
def bake(name, kind, work, **how):
    i = bpy.data.images.new(name, SIDE, SIDE); goal.image = i
    if kind == 'NORMAL': i.colorspace_settings.name = 'Non-Color'
    bpy.ops.object.bake(type=kind, **how); a = np.empty(SIDE * SIDE * 4, np.float32); i.pixels.foreach_get(a); i.pixels.foreach_set(np.clip(work(a.reshape(SIDE, SIDE, 4)), 0, 1).astype(np.float32).ravel()); i.file_format = 'JPEG'; i.filepath_raw = f'{out}/{name}'; i.save(quality=92)
def worn(a):  # greener and darker in the scan than under needles, where shoes rub them
    grey = a[..., :3].mean(2, keepdims=True); a[..., :3] = (grey + (a[..., :3] - grey) * .7) * np.array([1.4, 1.29, 1.18]); return a
bake('roots_d.jpg', 'DIFFUSE', worn, pass_filter={'COLOR'}); bake('roots_n.jpg', 'NORMAL', lambda a: a)
me.uv_layers.remove(me.uv_layers[old])

lods = []
for level, faces in enumerate((2400, 800)):
    c = bpy.data.objects.new(f'roots_LOD{level}', me.copy()); scene.collection.objects.link(c)
    d = c.modifiers.new('d', 'DECIMATE'); d.ratio = min(1, faces / max(1, sum(len(p.vertices) - 2 for p in me.polygons)))
    bpy.context.view_layer.objects.active = c; bpy.ops.object.modifier_apply(modifier='d')
    b = bmesh.new(); b.from_mesh(c.data); bmesh.ops.dissolve_degenerate(b, edges=b.edges, dist=.0008); bmesh.ops.triangulate(b, faces=b.faces); bmesh.ops.delete(b, geom=[v for v in b.verts if not v.link_faces], context='VERTS'); b.to_mesh(c.data); b.free()
    bpy.ops.object.select_all(action='DESELECT'); c.select_set(True); bpy.ops.object.shade_smooth_by_angle(angle=1.1)
    lods.append(c)
bpy.data.objects.remove(plate)
bpy.ops.object.select_all(action='DESELECT')
for o in lods: o.select_set(True)
print('ROOTS', [sum(len(p.vertices) - 2 for p in o.data.polygons) for o in lods], [round(x, 2) for x in lods[0].dimensions])
bpy.ops.export_scene.fbx(filepath=f'{out}/roots.fbx', use_selection=True, object_types={'MESH'}, bake_space_transform=True, apply_scale_options='FBX_SCALE_UNITS', mesh_smooth_type='OFF', add_leaf_bones=False)

if len(args) > 2:
    goal.image = bpy.data.images['roots_d.jpg']; t.links.new(goal.outputs[0], body.inputs['Color']); t.links.remove(body.inputs['Normal'].links[0])
    for l, o in enumerate(lods): o.location = (l * 2.6, 0, 0)
    bpy.ops.mesh.primitive_plane_add(size=30); g = bpy.data.materials.new('g'); g.use_nodes = True; next(n for n in g.node_tree.nodes if n.type == 'BSDF_PRINCIPLED').inputs['Base Color'].default_value = (.06, .045, .035, 1); bpy.context.object.data.materials.append(g)
    sun = bpy.data.objects.new('s', bpy.data.lights.new('s', 'SUN')); sun.data.energy = 4; sun.rotation_euler = (.8, .3, 0); scene.collection.objects.link(sun)
    w = bpy.data.worlds.new('w'); scene.world = w; w.use_nodes = True; next(n for n in w.node_tree.nodes if n.type == 'BACKGROUND').inputs[0].default_value = (.7, .8, 1, 1)
    cam = bpy.data.objects.new('c', bpy.data.cameras.new('c')); scene.collection.objects.link(cam); scene.camera = cam; cam.data.type = 'ORTHO'; cam.data.ortho_scale = 7.8; cam.location = (2.6, -4.8, 5); cam.rotation_euler = (math.radians(38), 0, 0)
    scene.cycles.samples = 24; scene.render.resolution_x, scene.render.resolution_y = 1800, 800; scene.render.image_settings.file_format = 'JPEG'; scene.render.filepath = os.path.abspath(args[2]); bpy.ops.render.render(write_still=True)
print('ROOTS DONE')
