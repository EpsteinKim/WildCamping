"""Blender: turns Poly Haven's fir_tree_01 into game trees with 3 mesh LODs and a billboard LOD.
blender --factory-startup -b fir.blend -P Tools/make_trees.py -- Assets/Art/Trees
Nearest LOD is the artist's LOD2. Further ones keep fewer twig cards, each enlarged to hold the silhouette.
Run Tools/make_fir_cards.py afterwards: it paints the cards again, with the shade inside the crown."""
import bpy, sys, math, os
import numpy as np
from mathutils import Vector

out = os.path.abspath(sys.argv[sys.argv.index('--') + 1])
scene = bpy.context.scene

def islands(n, edges):
    label = np.arange(n)
    while True:
        low = np.minimum(label[edges[:, 0]], label[edges[:, 1]])
        new = label.copy()
        np.minimum.at(new, edges[:, 0], low); np.minimum.at(new, edges[:, 1], low)
        new = new[new]
        if (new == label).all(): return label
        label = new

def only(obj):
    bpy.ops.object.select_all(action='DESELECT')
    obj.hide_set(False); obj.hide_viewport = False; obj.hide_select = False
    obj.select_set(True); bpy.context.view_layer.objects.active = obj

def copy(obj, name):
    c = obj.copy(); c.data = obj.data.copy(); c.name = name; c.data.name = name
    if not c.data.uv_layers:  # the source keeps its UVs in a plain attribute, which FBX export ignores
        old = c.data.attributes['UVMap']; wide = 3 if old.data_type == 'FLOAT_VECTOR' else 2
        assert old.domain == 'CORNER', old.domain
        uv = np.empty(len(old.data) * wide, np.float32); old.data.foreach_get('vector', uv)
        c.data.attributes.remove(old)
        c.data.uv_layers.new(name='UVMap').data.foreach_set('uv', uv.reshape(-1, wide)[:, :2].ravel())
    scene.collection.objects.link(c); c.hide_render = False
    return c

def thin(obj, keep, bark_ratio, seed):
    """Keep a share of twig islands, enlarge them, and decimate the wood."""
    only(obj)
    names = [m.name if m else '' for m in obj.data.materials]
    wood_slots = [i for i, n in enumerate(names) if 'twig' not in n]
    bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='DESELECT')
    for i in wood_slots:
        obj.active_material_index = i; bpy.ops.object.material_slot_select()
    bpy.ops.mesh.separate(type='SELECTED'); bpy.ops.object.mode_set(mode='OBJECT')
    wood = [o for o in bpy.context.selected_objects if o != obj][0]
    m = obj.data; n = len(m.vertices)
    e = np.empty(len(m.edges) * 2, np.int64); m.edges.foreach_get('vertices', e)
    lab = islands(n, e.reshape(-1, 2))
    co = np.empty(n * 3); m.vertices.foreach_get('co', co); co = co.reshape(-1, 3)
    ids, inv = np.unique(lab, return_inverse=True)
    kept = np.random.default_rng(seed).random(len(ids)) < keep
    mid = np.stack([np.bincount(inv, co[:, k]) for k in range(3)], 1) / np.bincount(inv)[:, None]
    grow = min(2.6, keep ** -0.5)
    co = mid[inv] + (co - mid[inv]) * grow
    m.vertices.foreach_set('co', co.ravel())
    m.vertices.foreach_set('select', ~kept[inv])
    bpy.ops.object.select_all(action='DESELECT'); obj.select_set(True); bpy.context.view_layer.objects.active = obj
    bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_mode(type='VERT')
    bpy.ops.object.mode_set(mode='OBJECT'); m.vertices.foreach_set('select', ~kept[inv])
    bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.delete(type='VERT'); bpy.ops.object.mode_set(mode='OBJECT')
    d = wood.modifiers.new('d', 'DECIMATE'); d.ratio = bark_ratio
    only(wood); bpy.ops.object.modifier_apply(modifier='d')
    obj.select_set(True); bpy.context.view_layer.objects.active = obj; bpy.ops.object.join()

def emission(mat):
    """Show a material's raw colour, keeping the cut-out."""
    t = mat.node_tree; b = next((n for n in t.nodes if n.type == 'BSDF_PRINCIPLED'), None)
    em = t.nodes.new('ShaderNodeEmission'); outn = next(n for n in t.nodes if n.type == 'OUTPUT_MATERIAL' and n.is_active_output)
    if b and b.inputs['Base Color'].links: t.links.new(b.inputs['Base Color'].links[0].from_socket, em.inputs[0])
    shader = em.outputs[0]
    if b and b.inputs['Alpha'].links:
        mix = t.nodes.new('ShaderNodeMixShader'); clear = t.nodes.new('ShaderNodeBsdfTransparent')
        t.links.new(b.inputs['Alpha'].links[0].from_socket, mix.inputs[0]); t.links.new(clear.outputs[0], mix.inputs[1]); t.links.new(shader, mix.inputs[2])
        shader = mix.outputs[0]
    t.links.new(shader, outn.inputs['Surface'])

near = sorted((o for o in bpy.data.objects if o.name.endswith('_LOD2') and 'twig' not in o.name), key=lambda o: o.name)
print('TREES', [o.name for o in near])
for m in bpy.data.materials:
    if m.node_tree and 'fir' in m.name:
        print('MAT', m.name, [(n.image.name) for n in m.node_tree.nodes if n.type == 'TEX_IMAGE' and n.image])
made = []
for k, src in enumerate(near):
    name = 'fir_' + 'abcdef'[k]
    lods = [copy(src, f'{name}_LOD{i}') for i in range(3)]
    for o in lods:
        o.location = (0, 0, 0); only(o); bpy.ops.object.transform_apply(location=False, rotation=True, scale=True)
    thin(lods[1], .34, .5, k); thin(lods[2], .10, .25, k + 9)
    print('FACES', name, [sum(len(p.vertices) - 2 for p in o.data.polygons) for o in lods])
    for o in lods:
        wood = {v for p in o.data.polygons if 'twig' not in o.data.materials[p.material_index].name for v in p.vertices}
        ring = np.array([o.data.vertices[v].co[:] for v in wood]); ring = ring[(ring[:, 2] > 1) & (ring[:, 2] < 3)]
        print('TRUNK', o.name, len(ring), np.percentile(np.hypot(*(ring[:, :2] - np.median(ring[:, :2], 0)).T), [50, 90]).round(2) if len(ring) else '')
    made.append((name, lods))

scene.render.engine = 'CYCLES'; scene.cycles.samples = 16; scene.cycles.transparent_max_bounces = 64
scene.render.film_transparent = True; scene.view_settings.view_transform = 'Standard'
scene.render.image_settings.file_format = 'PNG'; scene.render.image_settings.color_mode = 'RGBA'
scene.render.resolution_x = 512; scene.render.resolution_y = 1024; scene.render.resolution_percentage = 100
cam = bpy.data.objects.new('cam', bpy.data.cameras.new('cam')); scene.collection.objects.link(cam); scene.camera = cam
cam.data.type = 'ORTHO'; cam.data.clip_end = 200
for o in bpy.data.objects:
    if o.type == 'MESH': o.hide_render = True
for m in bpy.data.materials:
    if m.node_tree and 'fir' in m.name: emission(m)
for name, lods in made:
    h = max(v[2] for v in lods[0].bound_box)
    cam.data.ortho_scale = h * 1.02; cam.location = (0, -60, h * .51); cam.rotation_euler = (math.pi / 2, 0, 0)
    lods[0].hide_render = False
    scene.render.filepath = f'{out}/{name}_card.png'; bpy.ops.render.render(write_still=True)
    lods[0].hide_render = True

# Colour and cut-out in one image; bark as it is.
def pixels(path):
    i = bpy.data.images.load(path); a = np.empty(len(i.pixels), np.float32); i.pixels.foreach_get(a); return i, a.reshape(-1, 4)
tex = bpy.path.abspath('//textures/fir_tree_01_')
i, colour = pixels(tex + 'twig_diff_2k.png'); _, cut = pixels(tex + 'twig_alpha_2k.png')
if i.is_float: colour = np.where(colour <= .0031308, colour * 12.92, 1.055 * np.maximum(colour, 1e-9) ** (1 / 2.4) - .055)  # 16-bit files load as linear
colour[:, 3] = cut[:, 0]
j = bpy.data.images.new('twig', *i.size, alpha=True); j.pixels.foreach_set(colour.ravel())
j.file_format = 'PNG'; j.filepath_raw = out + '/twig_d.png'; j.save()
for part, to in (('twig_nor_gl', 'twig_n'), ('bark_diff', 'bark_d'), ('bark_nor_gl', 'bark_n')):
    i = bpy.data.images.load(tex + part + '_2k.png'); i.colorspace_settings.name = 'sRGB'
    scene.render.image_settings.file_format = 'JPEG'; scene.render.image_settings.color_mode = 'RGB'; scene.render.image_settings.quality = 92
    scene.view_settings.view_transform = 'Standard'; i.save_render(f'{out}/{to}.jpg', scene=scene)

for name, lods in made:
    h = max(v[2] for v in lods[0].bound_box) * 1.02; w = h / 2
    vs, fs, uv = [], [], []
    for a in (0, math.pi / 3, 2 * math.pi / 3):
        dx, dy = math.cos(a) * w / 2, math.sin(a) * w / 2; b = len(vs)
        vs += [(-dx, -dy, 0), (dx, dy, 0), (dx, dy, h), (-dx, -dy, h)]; fs.append((b, b + 1, b + 2, b + 3)); uv += [(0, 0), (1, 0), (1, 1), (0, 1)]
    me = bpy.data.meshes.new(f'{name}_LOD3'); me.from_pydata(vs, [], fs)
    l = me.uv_layers.new(name='UVMap'); l.data.foreach_set('uv', np.array(uv, np.float32).ravel())
    me.materials.append(bpy.data.materials.new(f'{name}_card')); me.update()
    me.normals_split_custom_set_from_vertices([Vector((x * .5, y * .5, 1.5)).normalized() for x, y, z in vs])
    card = bpy.data.objects.new(f'{name}_LOD3', me); scene.collection.objects.link(card)
    bpy.ops.object.select_all(action='DESELECT')
    for o in lods + [card]: o.hide_render = False; o.select_set(True)
    bpy.ops.export_scene.fbx(filepath=f'{out}/{name}.fbx', use_selection=True, object_types={'MESH'}, bake_space_transform=True, apply_scale_options='FBX_SCALE_UNITS', mesh_smooth_type='OFF', add_leaf_bones=False)
assert all(o.data.uv_layers for _, lods in made for o in lods)
print('TREES DONE')
