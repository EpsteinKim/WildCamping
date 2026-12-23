"""Blender: a root that lies half buried across a trodden path (Places/roots.fbx) and its picture, from Poly Haven's scan single_root (CC0).
Tools/blender.sh --factory-startup -b -P Tools/make_roots.py -- <folder with single_root/single_root.gltf and textures/> Assets/Art/Places [picture.jpg]
The scan is a strip of earth out of which one root rises. The earth is levelled (height 0 is the path) and kept only as a collar that dives into the ground around the root, so that PlacesBuilder.Roots can lay it on any path and no end of it is ever seen."""
import bpy, bmesh, sys, os, math
import numpy as np
from mathutils import Matrix

args = sys.argv[sys.argv.index('--') + 1:]; src, out = (os.path.abspath(p) for p in args[:2])
for o in list(bpy.data.objects): bpy.data.objects.remove(o)
scene = bpy.context.scene
bpy.ops.import_scene.gltf(filepath=f'{src}/single_root/single_root.gltf')
plate = next(o for o in bpy.data.objects if o.type == 'MESH')
for o in list(bpy.data.objects):
    if o is not plate: bpy.data.objects.remove(o)
WIDER = 1.45  # the scan's root is 90 cm long: it spans a path
plate.data.transform(plate.matrix_world); plate.parent = None; plate.matrix_world = Matrix(); me = plate.data
b = bmesh.new(); b.from_mesh(me); bmesh.ops.remove_doubles(b, verts=b.verts, dist=1e-5); b.to_mesh(me); b.free()  # the scan is cut along the seams of its picture
n = len(me.vertices); co = np.empty(n * 3); me.vertices.foreach_get('co', co); co = co.reshape(-1, 3)
# The root's middle line, read off the scan from above; its back is what lies highest along it.
line = np.array([(.18, -1.567), (.124, -1.515), (.09, -1.458), (.078, -1.378), (.075, -1.286), (.07, -1.194), (.041, -1.114), (.021, -1.022), (-.002, -.93), (-.025, -.838), (-.054, -.758), (-.082, -.683)])
long = np.append(0, np.cumsum(np.hypot(*np.diff(line, axis=0).T))); s = np.arange(0, long[-1], .01); axis = np.column_stack([np.interp(s, long, line[:, k]) for k in (0, 1)])
gap = np.hypot(co[:, None, 0] - axis[None, :, 0], co[:, None, 1] - axis[None, :, 1]); at = gap.argmin(1); off = gap.min(1)
crest = np.array([co[gap[:, k] < .025, 2].max() for k in range(len(s))]); crest = np.convolve(np.pad(crest, 6, 'edge'), np.ones(13) / 13, 'valid')
step = lambda a, b, t: (lambda u: u * u * (3 - 2 * u))(np.clip((t - a) / (b - a), 0, 1))
end = np.minimum(s, s[-1] - s)[at]  # both ends go down into the earth, and so does what lies further off
fall = crest[at] - co[:, 2] + .035 * step(.03, .075, off); z = .026 - fall - .045 * (1 - step(-.02, .2, end))
body = np.flatnonzero(off < .03); print('ROOT', len(body), 'long', s[-1].round(2), 'seen', s[at[(z > 0) & (off < .02)]].min().round(2), s[at[(z > 0) & (off < .02)]].max().round(2))
# Its picture is unrolled from the back down both sides, for they stand steep.
roll = np.column_stack([co[:, 1], axis[at, 0] - np.sign(co[:, 0] - axis[at, 0]) * (off + np.maximum(0, fall))])
co[:, 2] = z; co[:, :2] -= (co[body, :2].max(0) + co[body, :2].min(0)) / 2; me.vertices.foreach_set('co', (co * WIDER).ravel())
# Boots polish its back pale; low down it has the colour of the path.
back = (step(.010, .025, z) * step(.034, .016, off))[:, None]; tint = np.array([.42, .56, .62]) * (1 - back) + np.array([.84, 1.1, 1.38]) * back
me.color_attributes.new('tint', 'FLOAT_COLOR', 'POINT').data.foreach_set('color', np.column_stack([tint, np.ones(n)]).ravel())
old = me.uv_layers.active.name; me.uv_layers.new(name='roots')
for l in me.loops: me.uv_layers['roots'].data[l.index].uv = roll[l.vertex_index]
b = bmesh.new(); b.from_mesh(me); b.verts.ensure_lookup_table(); b.normal_update()
bmesh.ops.delete(b, geom=[f for f in b.faces if min(off[v.index] for v in f.verts) > .09 or max(z[v.index] for v in f.verts) < -.018], context='FACES'); bmesh.ops.delete(b, geom=[v for v in b.verts if not v.link_faces], context='VERTS')
b.to_mesh(me); b.free(); me.transform(Matrix.Rotation(-math.pi / 2, 4, 'Z'))  # along x, as PlacesBuilder.Roots lays it
bpy.context.view_layer.objects.active = plate; bpy.ops.object.select_all(action='DESELECT'); plate.select_set(True)
bpy.ops.mesh.customdata_custom_splitnormals_clear(); bpy.ops.object.shade_smooth()

# Most of the scan's picture is earth: what is left gets a picture of its own.
WIDE, HIGH = 1024, 512
scene.render.engine = 'CYCLES'; scene.cycles.device = 'CPU'; scene.cycles.samples = 8; scene.render.bake.margin = 8
me.materials.clear(); skin = bpy.data.materials.new('roots'); me.materials.append(skin); me.polygons.foreach_set('material_index', [0] * len(me.polygons)); skin.use_nodes = True; t = skin.node_tree; t.nodes.clear()
me.uv_layers.active = me.uv_layers['roots']
p = np.empty(len(me.loops) * 2); me.uv_layers['roots'].data.foreach_get('uv', p); p = p.reshape(-1, 2); me.uv_layers['roots'].data.foreach_set('uv', ((p - p.min(0) + .01) / (np.ptp(p, 0) + .02)).ravel())
new = lambda kind: t.nodes.new('ShaderNode' + kind)
uv, pic, bumps, turn, body, end, goal, hue, times = new('UVMap'), new('TexImage'), new('TexImage'), new('NormalMap'), new('BsdfDiffuse'), new('OutputMaterial'), new('TexImage'), new('VertexColor'), new('VectorMath')
uv.uv_map = turn.uv_map = old; hue.layer_name = 'tint'; times.operation = 'MULTIPLY'
for node, kind in (pic, 'diff'), (bumps, 'nor_gl'): node.image = bpy.data.images.load(f'{src}/single_root/textures/single_root_{kind}_2k.jpg'); t.links.new(uv.outputs[0], node.inputs[0])
bumps.image.colorspace_settings.name = 'Non-Color'
for a, b_ in ((pic.outputs[0], times.inputs[0]), (hue.outputs[0], times.inputs[1]), (times.outputs[0], body.inputs['Color']), (bumps.outputs[0], turn.inputs['Color']), (turn.outputs[0], body.inputs['Normal']), (body.outputs[0], end.inputs[0])): t.links.new(a, b_)
t.nodes.active = goal
def bake(name, kind, **how):
    i = bpy.data.images.new(name, WIDE, HIGH); goal.image = i
    if kind == 'NORMAL': i.colorspace_settings.name = 'Non-Color'
    bpy.ops.object.bake(type=kind, **how); i.file_format = 'JPEG'; i.filepath_raw = f'{out}/{name}'; i.save(quality=92)
bake('roots_d.jpg', 'DIFFUSE', pass_filter={'COLOR'}); bake('roots_n.jpg', 'NORMAL')
me.uv_layers.remove(me.uv_layers[old]); me.color_attributes.remove(me.color_attributes['tint'])

lods = []
for level, faces in enumerate((2000, 500)):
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
    for l, o in enumerate(lods): o.location = (l * 1.7, 0, 0)
    bpy.ops.mesh.primitive_plane_add(size=30); g = bpy.data.materials.new('g'); g.use_nodes = True; next(n for n in g.node_tree.nodes if n.type == 'BSDF_PRINCIPLED').inputs['Base Color'].default_value = (.06, .045, .035, 1); bpy.context.object.data.materials.append(g)
    sun = bpy.data.objects.new('s', bpy.data.lights.new('s', 'SUN')); sun.data.energy = 4; sun.rotation_euler = (.8, .3, 0); scene.collection.objects.link(sun)
    w = bpy.data.worlds.new('w'); scene.world = w; w.use_nodes = True; next(n for n in w.node_tree.nodes if n.type == 'BACKGROUND').inputs[0].default_value = (.7, .8, 1, 1)
    cam = bpy.data.objects.new('c', bpy.data.cameras.new('c')); scene.collection.objects.link(cam); scene.camera = cam; cam.data.type = 'ORTHO'; cam.data.ortho_scale = 3.4; cam.location = (.85, -4.8, 6.1); cam.rotation_euler = (math.radians(38), 0, 0)
    scene.cycles.samples = 24; scene.render.resolution_x, scene.render.resolution_y = 1800, 800; scene.render.image_settings.file_format = 'JPEG'; scene.render.filepath = os.path.abspath(args[2]); bpy.ops.render.render(write_still=True)
print('ROOTS DONE')
