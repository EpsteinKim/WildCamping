"""Blender: the two stones of the meadow for further than some ten paces, 64 triangles each, from LOD2 (450) of rock_7.fbx and rock_10.fbx.
Tools/blender.sh --factory-startup -b -P Tools/make_far_stones.py -- Assets/Art/Cover [a picture of both, near and as small as in the game]"""
import bpy, sys, os
args = sys.argv[sys.argv.index('--') + 1:]; out = os.path.abspath(args[0]); FACES = 64
for o in list(bpy.data.objects): bpy.data.objects.remove(o)
far, full = [], []
for k in (7, 10):
    old = set(bpy.data.objects); bpy.ops.import_scene.fbx(filepath=f'{out}/rock_{k}.fbx')
    new = [o for o in bpy.data.objects if o not in old]; source = next(o for o in new if o.name.endswith('LOD2'))
    for o in new:
        if o != source: bpy.data.objects.remove(o)
    source.data.transform(source.matrix_world); source.matrix_world.identity(); full.append(source)
    o = source.copy(); o.data = source.data.copy(); o.name = o.data.name = f'rock_{k}_LOD3'; bpy.context.scene.collection.objects.link(o); far.append(o)
    bpy.context.view_layer.objects.active = o
    m = o.modifiers.new('fewer', 'DECIMATE'); m.ratio = FACES / len(source.data.polygons); m.use_collapse_triangulate = True; bpy.ops.object.modifier_apply(modifier=m.name)
    m = o.modifiers.new('round', 'DATA_TRANSFER'); m.object = source; m.use_loop_data = True; m.data_types_loops = {'CUSTOM_NORMAL'}; m.loop_mapping = 'POLYINTERP_NEAREST'; bpy.ops.object.modifier_apply(modifier=m.name)
    print('STONE', k, len(source.data.polygons), len(o.data.polygons), [round(d, 3) for d in source.dimensions], [round(d, 3) for d in o.dimensions])
    assert len(o.data.polygons) <= FACES + 4 and all(abs(a - b) < .12 * a for a, b in zip(source.dimensions, o.dimensions)), 'the far stone is not the near one'
bpy.ops.object.select_all(action='DESELECT'); [o.select_set(True) for o in far]
bpy.ops.export_scene.fbx(filepath=f'{out}/rocks_far.fbx', use_selection=True, object_types={'MESH'}, bake_space_transform=True, apply_scale_options='FBX_SCALE_UNITS', mesh_smooth_type='OFF', add_leaf_bones=False)
if len(args) > 1:
    import mathutils
    for o in full + far:
        k = 7 if '7' in o.name else 10; skin = bpy.data.materials.new('see'); skin.use_nodes = True; nodes = skin.node_tree
        picture = nodes.nodes.new('ShaderNodeTexImage'); picture.image = bpy.data.images.load(f'{out}/rock_moss_set_0{1 if k < 7 else 2}_d.jpg', check_existing=True)
        nodes.links.new(picture.outputs[0], next(n for n in nodes.nodes if n.type == 'BSDF_PRINCIPLED').inputs['Base Color']); o.data.materials.clear(); o.data.materials.append(skin)
        o.location = ((0 if k == 7 else 1) * 1.6 * max(full[0].dimensions), 0, (0 if o in far else 1) * 1.1 * max(full[0].dimensions))
    s = bpy.context.scene; s.render.engine = 'CYCLES'; s.cycles.samples = 16; s.render.resolution_x, s.render.resolution_y = 1000, 800
    lamp = bpy.data.objects.new('sun', bpy.data.lights.new('sun', 'SUN')); lamp.data.energy = 4; lamp.rotation_euler = (.8, .3, .4); s.collection.objects.link(lamp)
    s.world = bpy.data.worlds.new('w'); s.world.use_nodes = True
    cam = bpy.data.objects.new('cam', bpy.data.cameras.new('cam')); s.collection.objects.link(cam); s.camera = cam; size = max(full[0].dimensions); cam.data.type = 'ORTHO'; cam.data.ortho_scale = 3.4 * size
    cam.location = (.8 * size, -9 * size, .9 * size + 1.5 * size); cam.rotation_euler = (1.41, 0, 0); s.render.filepath = os.path.abspath(args[1]); bpy.ops.render.render(write_still=True)
print('STONES DONE')
