"""Blender: the rotten stump of a spruce, for the wood's floor, from a scan (Poly Haven tree_stump_01, CC0): broken rim, moss on its head, splinters and crumbs down to the litter.
Tools/blender.sh --factory-startup -b -P Tools/make_stump.py -- <folder with tree_stump_01> <Assets/Art> <out>
The scan is bleached and stands in gravel and chips. Its wood is dyed as rotten spruce, light and dark kept; what lies low or level gets the needles of the ground (Ground/forest_d.jpg), so that it grows out of the floor. Colours are lit as the floor's (Wind.hlsl, _Thickness 0.85)."""
import bpy, bmesh, os, sys
import numpy as np
src, art, out = (os.path.abspath(a) for a in sys.argv[sys.argv.index('--') + 1:][:3])
SIZE, GROUND = 1024, .08  # the litter's level in the scan, metres
for o in list(bpy.data.objects): bpy.data.objects.remove(o)
with bpy.data.libraries.load(src + '/tree_stump_01/tree_stump_01.blend') as (a, b): b.objects = ['tree_stump_01']
scan = b.objects[0]; bpy.context.scene.collection.objects.link(scan); bpy.context.view_layer.update()
me = scan.data; me.transform(scan.matrix_world); scan.matrix_world.identity(); scan.modifiers.clear()
p = np.empty(len(me.vertices) * 3, np.float32); me.vertices.foreach_get('co', p); p = p.reshape(-1, 3); top = p[p[:, 2] > .2, :2].mean(0)
p -= (*top, GROUND); me.vertices.foreach_set('co', p.ravel()); me.update()
uv = me.uv_layers.active.data; at = np.empty(len(uv) * 2, np.float32); uv.foreach_get('uv', at); assert at.min() > -.01 and at.max() < 1.01

def bake(what):  # place or normal of every point of the picture
    m = bpy.data.materials.new(what); m.use_nodes = True; t = m.node_tree; t.nodes.clear()
    e, g, o, i = (t.nodes.new(n) for n in ('ShaderNodeEmission', 'ShaderNodeNewGeometry', 'ShaderNodeOutputMaterial', 'ShaderNodeTexImage'))
    i.image = bpy.data.images.new(what, SIZE, SIZE, float_buffer=True); i.image.colorspace_settings.name = 'Non-Color'; i.image.generated_color = (0, 0, -9, 1)
    t.links.new(g.outputs[what], e.inputs[0]); t.links.new(e.outputs[0], o.inputs[0]); t.nodes.active = i; me.materials.clear(); me.materials.append(m)
    bpy.context.view_layer.objects.active = scan; scan.select_set(True); bpy.ops.object.bake(type='EMIT', margin=12); return pixels(i.image)
def pixels(i): a = np.empty(i.size[0] * i.size[1] * 4, np.float32); i.pixels.foreach_get(a); return a.reshape(i.size[1], i.size[0], 4)[..., :3]
def load(path, raw=False):
    i = bpy.data.images.load(path)
    if raw: i.colorspace_settings.name = 'Non-Color'
    a = pixels(i); return a if raw or i.is_float else np.where(a < .04045, a / 12.92, ((a + .055) / 1.055) ** 2.4)
def half(a): return a.reshape(SIZE, a.shape[0] // SIZE, SIZE, -1, 3).mean((1, 3))
def save(a, name):
    i = bpy.data.images.new(name, SIZE, SIZE); i.colorspace_settings.name = 'Non-Color'; q = np.ones((SIZE, SIZE, 4), np.float32); q[..., :3] = a; i.pixels.foreach_set(q.ravel())
    s = bpy.context.scene.render.image_settings; s.file_format = 'JPEG'; s.quality = 92; i.filepath_raw = f'{out}/{name}.jpg'; i.file_format = 'JPEG'; i.save(quality=92)
step = lambda lo, hi, x: (lambda t: t * t * (3 - 2 * t))(np.clip((x - lo) / (hi - lo), 0, 1))
grey = lambda c: c @ np.array((.2126, .7152, .0722), np.float32)

s = bpy.context.scene; s.render.engine = 'CYCLES'; s.cycles.device = 'CPU'; s.cycles.samples = 1
place, lean = bake('Position'), bake('Normal'); up = lean[..., 2]; tex = src + '/tree_stump_01/textures/tree_stump_01_'
old = half(load(tex + 'diff_2k.jpg')); l = grey(old); used = place[..., 2] > -5; r = np.hypot(place[..., 0], place[..., 1])
soft = l.copy()
for n in range(2, 8): soft = (soft + np.roll(soft, 2 ** n, 0) + np.roll(soft, -2 ** n, 0) + np.roll(soft, 2 ** n, 1) + np.roll(soft, -2 ** n, 1)) / 5
own = np.clip(l / np.maximum(soft, .01), .25, 2.6)[..., None]  # its own grain, without the scan's pale and dark sides
moss = step(.5, .3, old[..., 2] / np.maximum(old[..., 1], 1e-4)) * step(-.1, .4, up)
f = load(art + '/Ground/forest_d.jpg'); n = f.shape[0]; side = np.abs(lean).argmax(-1); at2 = [np.where(side == 0, place[..., 1], place[..., 0]), np.where(side == 2, place[..., 1], place[..., 2])]  # laid from above alone, it was drawn out to streaks on the steep
ix, iy = ((x / 1.6 * n).astype(np.int64) % n for x in at2); litter = f[iy, ix]; litter = litter * (.7 + .3 * np.minimum(grey(litter)[..., None] / .04, 2))
wood = own ** 1.6 * np.array((.0105, .0077, .0051)); wood = wood * (.8 + .5 * step(.05, .35, place[..., 2]))[..., None]
cushion = own ** 1.3 * np.array((.014, .021, .0035)); needles = litter * np.array((.24, .175, .125))
c = wood * (1 - moss[..., None]) + cushion * moss[..., None]
lies = np.clip(np.maximum(step(.13, .02, place[..., 2] - .10 * (own[..., 0] - 1) - .05 * step(.6, .95, up)), .85 * step(.72, .95, up) * step(1.25, .8, own[..., 0]) * (1 - .8 * moss)), 0, 1)[..., None]
c = c * (1 - lies) + needles * lies
print('STUMP lum wood %.4f moss %.4f needles %.4f, moss on %.2f, needles on %.2f' % (*(grey(x[used]).mean() for x in (wood, cushion, needles)), moss[used].mean(), lies[used].mean()))
c = np.clip(c, 0, 1); save(np.where(c < .0031308, c * 12.92, 1.055 * c ** (1 / 2.4) - .055), 'stump_d'); b = half(load(tex + 'nor_gl_2k.exr', True)); save(b, 'stump_n')

me.materials.clear(); me.materials.append(bpy.data.materials.new('stump')); at = at.reshape(-1, 2); at[:, 0] -= 1; uv.foreach_set('uv', at.ravel())  # a picture to the left: by that Wind.hlsl tells it from floor_d.png, whose browns it dyes and whose corner it takes for bark
made = []
for level, want in enumerate((1900, 650, 150)):
    m = me.copy(); m.name = f'stump_0_LOD{level}'; o = bpy.data.objects.new(m.name, m); s.collection.objects.link(o); b = bmesh.new(); b.from_mesh(m)
    bmesh.ops.delete(b, geom=[v for v in b.verts if v.co.z < -.17], context='VERTS'); bmesh.ops.triangulate(b, faces=b.faces[:]); b.to_mesh(m); b.free()
    g = o.vertex_groups.new(name='head'); [g.add([v.index], min(.6, max(0, v.co.z / .3)), 'REPLACE') for v in m.vertices]  # the litter needs fewer
    bpy.context.view_layer.objects.active = o
    while len(m.polygons) > 1.03 * want:  # the head resists: one pass leaves too many
        d = o.modifiers.new('d', 'DECIMATE'); d.ratio = max(.5, want / len(m.polygons)); d.vertex_group = 'head'; d.invert_vertex_group = True; d.vertex_group_factor = 1; bpy.ops.object.modifier_apply(modifier='d')
    # A skirt, or on a slope the heap would hang in the air on the lower side.
    b = bmesh.new(); b.from_mesh(m); rim = [e for e in b.edges if e.is_boundary and max(v.co.z for v in e.verts) < .02]; low = [v for v in bmesh.ops.extrude_edge_only(b, edges=rim)['geom'] if isinstance(v, bmesh.types.BMVert)]
    for v in low: v.co.x *= 1.35; v.co.y *= 1.35; v.co.z -= .2
    b.normal_update(); b.to_mesh(m); b.free()
    m.polygons.foreach_set('use_smooth', [True] * len(m.polygons)); o.vertex_groups.clear(); made.append(o); print('STUMP', level, len(m.polygons), [round(x, 2) for x in o.dimensions]); assert .5 * want < len(m.polygons) < 1.3 * want
bpy.ops.object.select_all(action='DESELECT'); [o.select_set(True) for o in made]
bpy.ops.export_scene.fbx(filepath=f'{out}/stump_0.fbx', use_selection=True, object_types={'MESH'}, bake_space_transform=True, apply_scale_options='FBX_SCALE_UNITS', mesh_smooth_type='OFF', add_leaf_bones=False); print('STUMP DONE')
