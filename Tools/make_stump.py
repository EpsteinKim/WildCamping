"""Blender: the rotten stump of a spruce, for the wood's floor: the ridged foot of a trunk (make_wood.py, spread) broken off below the knee, its rim crumbled, the hollow full of moss and needles.
Tools/blender.sh --factory-startup -b -P Tools/make_stump.py -- Assets/Art/Cover
It wears what is there: spruce_bark of the trees, and the ring of needles and moss of floor_d.png (make_floor.py, TILES), 2 m of floor to the picture."""
import bpy, math, os, sys
import numpy as np
out = os.path.abspath(sys.argv[sys.argv.index('--') + 1])
for o in list(bpy.data.objects): bpy.data.objects.remove(o)
TILE = 5  # metres of bark to a picture, on the trunks 1.5 (make_wood.py): drawn out upright its scales are the fibres of rotten wood; 20 pictures lower, by which Wind.hlsl knows dead wood: brown and without lichen, as the broken stubs are
rng = np.random.default_rng(5); n = 6; ridges = [((i + rng.uniform(-.3, .3)) / n * math.tau, rng.uniform(.45, 1), rng.uniform(.20, .32)) for i in range(n)]; wave = [(k, rng.uniform(0, 6.3), rng.uniform(.5, 1) / k ** .6) for k in (1, 2, 3, 5, 8, 13, 19)]
rough = lambda a, own=0.: sum(w * math.sin(k * a + p + own * k) for k, p, w in wave)
ridge = lambda a: max(w * math.exp(-(((a - c + math.pi) % math.tau - math.pi) / wide) ** 2) for c, w, wide in ridges)
rim = lambda a: .40 + .045 * rough(a) + .05 * max(0, math.sin(2 * a + 1)) ** 3  # splinters stand higher where it broke last
def wide(a, z):
    f = max(0, 1 - z / .42); return .205 * (1 + .025 * rough(a, 1) + .22 * min(f, 1.3) ** 2 + .75 * ridge(a) * min(f, 1.35) ** 1.8 - .06 * ridge(a + .5) * (1 - min(1, f)))
def stump(sides, rows, rings):
    v, uv, f, mat = [], [], [], []
    for i in range(rows + 1):
        for k in range(sides + 1):
            a = k % sides / sides * math.tau; z = rim(a) - (rim(a) + .16) * (i / rows) ** .85; r = wide(a, z); v.append((math.cos(a) * r, math.sin(a) * r, z)); uv.append((k / sides, z / TILE - 20))
    row = sides + 1; f += [(i * row + k, (i + 1) * row + k, (i + 1) * row + k + 1, i * row + k + 1) for i in range(rows) for k in range(sides)]; mat += [0] * len(f); b = len(v)
    # From the rim inwards: a finger of rotten wood, then a bowl a hand deep.
    ways = ((1, 0), (.80, -.055), (.45, -.10), (0, -.075)) if rings == 3 else ((1, 0), (.7, -.07), (0, -.08))
    for q, down in ways:
        for k in range(sides + 1):
            a = k % sides / sides * math.tau; r = wide(a, rim(a)) * q; z = (rim(a) if q == 1 else .40 + (rim(a) - .40) * q * .6) + down + (.012 * rough(a * 1 + q * 9) if 0 < q < 1 else 0); x, y = math.cos(a) * r, math.sin(a) * r
            v.append((x, y, z)); uv.append(((1.17 + x * .7) / 2, (1.83 + y * .7) / 2))
    top = [(b + i * row + k + 1, b + (i + 1) * row + k + 1, b + (i + 1) * row + k, b + i * row + k) for i in range(len(ways) - 1) for k in range(sides)]; f += top; mat += [1] * len(top)
    return v, uv, f, mat
mats = [bpy.data.materials.new(x) for x in ('spruce_bark', 'floor')]; made = []
for level, how in enumerate(((44, 8, 3), (20, 4, 2), (9, 2, 2))):
    v, uv, f, mat = stump(*how); m = bpy.data.meshes.new(f'stump_0_LOD{level}'); m.from_pydata(v, [], f); at = np.empty(len(m.loops), np.int32); m.loops.foreach_get('vertex_index', at); m.uv_layers.new(name='UVMap').data.foreach_set('uv', np.array(uv, np.float32)[at].ravel()); [m.materials.append(x) for x in mats]
    m.polygons.foreach_set('material_index', mat); m.polygons.foreach_set('use_smooth', [True] * len(f)); o = bpy.data.objects.new(m.name, m); bpy.context.scene.collection.objects.link(o)
    # Smooth over the seam where the picture meets itself, and sharp at the rim.
    p = np.array(v); normal = np.zeros_like(p); faces = np.array(f); g = np.cross(p[faces[:, 2]] - p[faces[:, 0]], p[faces[:, 3]] - p[faces[:, 1]]); assert (g[np.array(mat) == 1][:, 2] > 0).mean() > .9 and (np.einsum('ij,ij->i', g, p[faces].mean(1) * (1, 1, 0))[np.array(mat) == 0] > 0).mean() > .95, 'faces look inwards'
    keys = {}; [keys.setdefault((*np.round(x, 5), i >= (how[1] + 1) * (how[0] + 1)), []).append(i) for i, x in enumerate(p)]; [np.add.at(normal, faces[:, c], g) for c in range(4)]
    for same in keys.values(): normal[same] = normal[same].sum(0)
    normal /= np.linalg.norm(normal, axis=1, keepdims=True) + 1e-9; m.normals_split_custom_set_from_vertices([tuple(x) for x in normal]); made.append(o); print('STUMP', level, sum(len(q) - 2 for q in f), [round(d, 2) for d in o.dimensions])
bpy.ops.object.select_all(action='DESELECT'); [o.select_set(True) for o in made]
bpy.ops.export_scene.fbx(filepath=f'{out}/stump_0.fbx', use_selection=True, object_types={'MESH'}, bake_space_transform=True, apply_scale_options='FBX_SCALE_UNITS', mesh_smooth_type='OFF', add_leaf_bones=False); print('STUMP DONE')
