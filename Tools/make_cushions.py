"""Blender: cushions of moss, a hand high at most, that give the painted carpets of the wood's floor (Ground.hlsl) a body. GroundCover lays them inside the carpets and along their ends.
Tools/blender.sh --factory-startup -b -P Tools/make_cushions.py -- Assets/Art/Ground/moss.png Assets/Art/Cover
cushion_d.jpg, cushion_n.jpg (1024 px, 1.2 m): moss.png (moss_01, shoot by shoot) in the colours Ground.hlsl gives it, so that cushion and carpet are one.
Only the domes: Wind.hlsl (_Thickness 0.865) lets their rims fray shoot by shoot and darkens them. Cards of shoots round the rim looked like a paper frill."""
import bpy, math, os, sys
import numpy as np
moss, out = (os.path.abspath(a) for a in sys.argv[sys.argv.index('--') + 1:][:2]); SIZE, WIDE = 1024, 1.2; V = lambda *a: np.array(a, float)
DARK, LIGHT = V(.012, .021, .004), V(.064, .085, .0095)  # Ground.hlsl, `green`
for o in list(bpy.data.objects): bpy.data.objects.remove(o)

i = bpy.data.images.load(moss); i.colorspace_settings.name = 'Non-Color'; assert tuple(i.size) == (SIZE, SIZE); bed = np.empty(SIZE * SIZE * 4, np.float32); i.pixels.foreach_get(bed); bed = bed.reshape(SIZE, SIZE, 4)
t = np.clip((.6 * bed[..., 1] + .24 - .3) / .6, 0, 1); colour = (DARK + (LIGHT - DARK) * bed[..., :1]) * (.15 + 1.2 * t * t * (3 - 2 * t))[..., None]; n = np.dstack([(bed[..., 2:] - .5) * 1.6, np.ones((SIZE, SIZE))]); n /= np.linalg.norm(n, axis=-1, keepdims=True)
def save(name, a): j = bpy.data.images.new(name, SIZE, SIZE); j.pixels.foreach_set(np.dstack([np.clip(a, 0, 1), np.ones((SIZE, SIZE))]).astype(np.float32).ravel()); j.file_format = 'JPEG'; j.filepath_raw = f'{out}/{name}'; j.save(quality=93)
save('cushion_d.jpg', np.where(colour <= .0031308, colour * 12.92, 1.055 * np.maximum(colour, 1e-9) ** (1 / 2.4) - .055)); save('cushion_n.jpg', n * .5 + .5); print('MOSS colour', colour.mean((0, 1)).round(4))

def cushion(level, seed, wide, long, high, at=(0, 0)):
    """One dome, steep at the rim and lumpy above, its rim sunk 3 cm: points, their places in the picture, faces."""
    k = np.random.default_rng(seed); w = [(f, k.uniform(0, 6.3), h) for f, h in ((2, .12), (3, .10), (5, .05))]; lumps = [(k.uniform(-.6, .6, 2), k.uniform(.25, .45), k.uniform(-.25, .45)) for _ in range(6)]
    def spot(a, r):
        x, y = (f(a) * r * (1 + sum(h * math.sin(q * a + p) for q, p, h in w)) for f in (math.cos, math.sin))
        return V(x * wide + at[0], y * long + at[1], high * max(0, 1 - r ** 3) ** .6 * (1 + sum(h * math.exp(-((x - c[0]) ** 2 + (y - c[1]) ** 2) / s ** 2) for c, s, h in lumps)) - .03 * (r > .99))
    around, rings = ((18, (1, .95, .82, .58, .3)), (10, (1, .86, .5)), (6, (1, .62)))[level]; around = max(5, round(around * (wide / .38) ** .5)); p, uv = [], []
    for r in rings + (0,):
        for s in range(around if r else 1):
            q = spot(s * math.tau / around, r); more = min(1.25, sum(np.linalg.norm(spot(s * math.tau / around, r * (j + 1) / 8) - spot(s * math.tau / around, r * j / 8)) for j in range(8)) / max(np.linalg.norm(q[:2] - at), 1e-6)) if r else 1
            p.append(q); uv.append(((q[:2] - at) * more + at) / WIDE + seed * .37)  # the picture goes down the steep rim, not only over it
    last = len(p) - 1; f = [(j * around + s, j * around + (s + 1) % around, (j + 1) * around + (s + 1) % around, (j + 1) * around + s) for j in range(len(rings) - 1) for s in range(around)] + [(last - around + s, last - around + (s + 1) % around, last) for s in range(around)]
    return p, uv, f
skin = bpy.data.materials.new('cushion')
for name, domes in {'cushion_0': [(1, .38, .34, .075)], 'cushion_1': [(2, .40, .24, .055), (3, .17, .15, .06, (.26, .20))], 'cushion_2': [(4, .19, .17, .05, (-.16, -.05)), (5, .15, .16, .055, (.15, .08)), (6, .10, .10, .035, (.02, -.22))]}.items():
    obs = []
    for level in range(3):
        p, uv, f = [], [], []
        for d in domes[:2] if level == 2 else domes: a, b, c = cushion(level, *d); f += [tuple(q + len(p) for q in g) for g in c]; p += a; uv += b
        m = bpy.data.meshes.new(name); m.from_pydata([tuple(q) for q in p], [], f); m.uv_layers.new(name='UVMap').data.foreach_set('uv', np.array([uv[l.vertex_index] for l in m.loops], np.float32).ravel()); m.materials.append(skin); m.polygons.foreach_set('use_smooth', [True] * len(f)); m.update(); assert all(g.normal.z > 0 for g in m.polygons), name
        o = bpy.data.objects.new(f'{name}_LOD{level}', m); bpy.context.scene.collection.objects.link(o); obs.append(o)
    print('PIECE', name, [sum(len(g.vertices) - 2 for g in o.data.polygons) for o in obs], [round(d, 2) for d in obs[0].dimensions]); bpy.ops.object.select_all(action='DESELECT'); [o.select_set(True) for o in obs]
    bpy.ops.export_scene.fbx(filepath=f'{out}/{name}.fbx', use_selection=True, object_types={'MESH'}, bake_space_transform=True, apply_scale_options='FBX_SCALE_UNITS', mesh_smooth_type='OFF', add_leaf_bones=False)
print('CUSHIONS DONE')
