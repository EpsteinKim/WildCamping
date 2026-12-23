"""Blender: grass and fern patches, rocks and dead wood with LODs, from Poly Haven sources.
blender --factory-startup -b -P Tools/make_cover.py -- <folder with the .blend sources> Assets/Art/Cover"""
import bpy, sys, os, math
import numpy as np
from mathutils import Matrix

src, out = (os.path.abspath(p) for p in sys.argv[sys.argv.index('--') + 1:][:2])
scene = bpy.context.scene
for o in list(bpy.data.objects): bpy.data.objects.remove(o)

def load(asset, pick):
    with bpy.data.libraries.load(f'{src}/{asset}/{asset}.blend') as (a, b): b.objects = [n for n in a.objects if pick(n)]
    for o in b.objects: o.parent = None; o.modifiers.clear()
    return sorted(b.objects, key=lambda o: o.name)

def pixels(path):
    i = bpy.data.images.load(path); a = np.empty(len(i.pixels), np.float32); i.pixels.foreach_get(a)
    return i, a.reshape(-1, 4)

def save(path, size, data, fmt):
    j = bpy.data.images.new('out', *size, alpha=True); j.pixels.foreach_set(np.clip(data, 0, 1).astype(np.float32).ravel())
    j.file_format = fmt; j.filepath_raw = path; j.save(quality=92) if fmt == 'JPEG' else j.save()

def textures(asset, cut):
    t = f'{src}/{asset}/textures/{asset}_'
    i, c = pixels(t + 'diff_2k.jpg')
    if cut: c[:, 3] = pixels(t + 'alpha_2k.png')[1][:, 0]
    save(f'{out}/{asset}_d.' + ('png' if cut else 'jpg'), i.size, c, 'PNG' if cut else 'JPEG')
    i, n = pixels(t + 'nor_gl_2k.exr'); n[:, 3] = 1
    save(f'{out}/{asset}_n.jpg', i.size, n, 'JPEG')

def join(name, parts):
    """parts: (object, matrix) -> one new mesh object"""
    made = []
    for o, m in parts:
        c = bpy.data.objects.new(name, o.data.copy()); c.data.transform(m); scene.collection.objects.link(c); made.append(c)
    bpy.ops.object.select_all(action='DESELECT')
    for c in made: c.select_set(True)
    bpy.context.view_layer.objects.active = made[0]
    if len(made) > 1: bpy.ops.object.join()
    made[0].name = made[0].data.name = name
    return made[0]

def decimated(obj, name, faces):
    c = join(name, [(obj, Matrix())]); d = c.modifiers.new('d', 'DECIMATE'); d.ratio = min(1, faces / len(c.data.polygons))
    bpy.ops.object.modifier_apply(modifier='d'); return c

def export(name, lods):
    bpy.ops.object.select_all(action='DESELECT')
    for o in lods: o.select_set(True)
    print('COVER', name, [sum(len(p.vertices) - 2 for p in o.data.polygons) for o in lods], [round(x, 2) for x in lods[0].dimensions])
    bpy.ops.export_scene.fbx(filepath=f'{out}/{name}.fbx', use_selection=True, object_types={'MESH'}, bake_space_transform=True, apply_scale_options='FBX_SCALE_UNITS', mesh_smooth_type='OFF', add_leaf_bones=False)

grass = load('grass_medium_01', lambda n: 'geonodes' in n and 'LOD2' in n)
tall = load('grass_medium_02', lambda n: n[-2:] in ('_c', '_e'))
centred = {}
for o in grass + tall:
    b = np.array([v[:] for v in o.bound_box]); centred[o] = Matrix.Translation((-b[:, 0].mean(), -b[:, 1].mean(), -b[:, 2].min() - .01))
for k in range(3):
    rng = np.random.default_rng(k); spots = []
    while len(spots) < 22:  # tufts spread over 1.3 m, none on top of another
        p = rng.uniform(-.65, .65, 2)
        if all(np.hypot(*(p - q)) > .17 for q in spots): spots.append(p)
    lods = []
    for level, (count, grow) in enumerate(((22, 1), (10, 1.35), (4, 2))):
        parts = []
        for i, p in enumerate(spots[:count]):
            o = tall[i % 2] if i % 11 == 5 and level < 2 else grass[int(rng.integers(len(grass)))]
            s = rng.uniform(1.1, 1.7) * grow
            parts.append((o, Matrix.Translation((*p, 0)) @ Matrix.Rotation(rng.uniform(0, 6.28), 4, 'Z') @ Matrix.Diagonal((s, s, s / grow ** .6, 1)) @ centred[o]))
        g = join(f'grass_{k}_LOD{level}', parts); lods.append(g)
    export(f'grass_{k}', lods)
textures('grass_medium_01', True); textures('grass_medium_02', True)

for k, o in enumerate(load('fern_02', lambda n: n[-2:] in ('_b', '_c'))):
    b = np.array([v[:] for v in o.bound_box]); m = Matrix.Translation((-b[:, 0].mean(), -b[:, 1].mean(), -b[:, 2].min() - .02))
    full = join(f'fern_{k}_LOD0', [(o, m)])
    export(f'fern_{k}', [full, decimated(full, f'fern_{k}_LOD1', 420), decimated(full, f'fern_{k}_LOD2', 160)])
textures('fern_02', True)  # then run Tools/make_far_ferns.py on the folder: LOD1 and LOD2 above are too dear for what is seen

k = 0
for asset, pick, sink in (('rock_moss_set_01', lambda n: 'rock' in n, .22), ('rock_moss_set_02', lambda n: 'rock' in n, .2),
                          ('dead_tree_trunk', lambda n: 'trunk' in n, .18), ('tree_stump_01', lambda n: 'stump' in n, .08)):
    for o in load(asset, pick):
        if o.type != 'MESH': continue
        name = f'rock_{k}' if 'rock' in asset else asset; k += 'rock' in asset
        b = np.array([v[:] for v in o.bound_box]); low, high = b[:, 2].min(), b[:, 2].max()
        m = Matrix.Translation((-b[:, 0].mean(), -b[:, 1].mean(), -low - sink * (high - low)))
        full = decimated(join(name + '_src', [(o, m)]), name + '_LOD0', 9000)
        export(name, [full, decimated(full, name + '_LOD1', 2200), decimated(full, name + '_LOD2', 450)])
    textures(asset, False)
print('COVER DONE')
