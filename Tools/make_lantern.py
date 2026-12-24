"""Blender: the storm lantern's own picture as old tinned steel (lantern_d.png, lantern_m.png); its relief stays as it is (make_camp.py). The furthest model is thinned anew, part by part.
Tools/blender.sh --factory-startup -b -P Tools/make_lantern.py -- Assets/Art/Camp <folder with lantern_d.png, lantern_m.png as make_camp.py wrote them from Poly Haven's Lantern_01> [look <folder>]
The scan is painted nearly black: at dusk it was lost on any ground, and the player is told to look for it. As on photographs of Feuerhand and Dietz lanterns that were used: dull grey tin, bright where hands and the bail rub it,
brown rust in seams and spots, the hood smoked."""
import sys, os, math
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), 'camp'))
import kit
from kit import *
args = sys.argv[sys.argv.index('--') + 1:]; kit.out = os.path.abspath(args[0]); src = os.path.abspath(args[1]); clean()
bpy.ops.import_scene.fbx(filepath=kit.out + '/lantern.fbx'); o = next(o for o in bpy.data.objects if o.name.endswith('LOD0')); m = o.data; m.transform(o.matrix_world); m.calc_loop_triangles()
whole, mask_ = picture(src + '/lantern_d.png'), picture(src + '/lantern_m.png'); c, metal, dull = linear(whole[..., :3]), mask_[..., 0], mask_[..., 3]; N = c.shape[0]
# How high on the lantern each texel lies.
z = np.full((N, N), np.nan, np.float32); v = np.array([q.co[:] for q in m.vertices]); uv = np.array([q.uv[:] for q in m.uv_layers[0].data])
for t in m.loop_triangles:
    if 'glass' in m.materials[t.material_index].name: continue
    p = v[list(t.vertices)]; q = uv[list(t.loops)] * N - .5; lo, hi = np.floor(q.min(0)).astype(int) - 2, np.ceil(q.max(0)).astype(int) + 3; x, y = np.meshgrid(np.arange(lo[0], hi[0]), np.arange(lo[1], hi[1])); d = (q[1, 1] - q[2, 1]) * (q[0, 0] - q[2, 0]) + (q[2, 0] - q[1, 0]) * (q[0, 1] - q[2, 1])
    if abs(d) < 1e-9: continue
    a = ((q[1, 1] - q[2, 1]) * (x - q[2, 0]) + (q[2, 0] - q[1, 0]) * (y - q[2, 1])) / d; b = ((q[2, 1] - q[0, 1]) * (x - q[2, 0]) + (q[0, 0] - q[2, 0]) * (y - q[2, 1])) / d; w = np.stack([a, b, 1 - a - b], -1); inside = w.min(-1) > -.06; z[y[inside] % N, x[inside] % N] = (w @ p)[inside][:, 2]
used = ~np.isnan(z); high = np.nanmax(z); z = np.nan_to_num(z); print('HIGH', round(float(high), 3), 'used', round(float(used.mean()), 2))
rng = np.random.default_rng(5); n = lambda *r: noise(rng, (N, N), *r); l = c.mean(-1); worn = np.clip(np.log(np.maximum(l, 1e-3) / np.maximum(blur(l, 24, 24), 1e-3)), -1.2, 1.6)   # the scan's own rubbed edges and scratches
wick = ease(.10, .20, l) * (metal < .1)   # stays as it is
bright = np.clip(ease(.25, .9, worn) + ease(1.3, 2.2, n(9, 9) + .5 * n(2, 2)) * .5, 0, 1); rust = np.clip(ease(1.35, 2.1, n(16, 16) + .6 * n(3, 3) - .5 * np.minimum(worn, 0)) + .8 * ease(.022, .004, z) * ease(-.4, .8, n(8, 8)), 0, 1) * (1 - .8 * bright)
smoke = ease(.150, .200, z + .008 * n(20, 20)) * ease(.222, .212, z) * .6   # the hood; the bail stands higher
tin = np.array((.27, .273, .27)) * (1 + .09 * n(30, 30) + .06 * n(5, 5) + .05 * n(1.2, 1.2) + .16 * np.clip(worn, -1, .6))[..., None]
k = mix(tin, np.array((.42, .42, .405)), bright); k = mix(k, np.array((.135, .062, .030)) * (1 + .3 * n(2, 2))[..., None].clip(.4, 1.8), rust * .85); k = mix(k, np.array((.045, .040, .036)), smoke); k = mix(k, c, wick)
steel = bright * (1 - rust) * (1 - smoke) * (1 - wick) > .5; smooth = np.where(steel, .62, .34 + .05 * n(4, 4)) * (1 - .55 * rust) * (1 - .35 * smoke); smooth = np.where(wick > .5, dull, smooth)
save('lantern_d.png', np.concatenate([srgb(k), whole[..., 3:4]], -1)); save('lantern_m.png', np.stack([steel * 1., mask_[..., 1], np.ones((N, N)), np.clip(smooth, .05, .8)], -1)); print('TIN', k[used].mean(0).round(3))
# Thinned as one, the furthest kept 290 triangles in the burner nobody sees and 3 in each side tube, and the bail became a white sail.
lods = [next(p for p in bpy.data.objects if p.name.endswith(f'LOD{i}')) for i in (0, 1)]
for p in lods[1:]: p.data.transform(p.matrix_world)
for p in lods: p.parent = None; p.matrix_world = Matrix()
for p in [p for p in bpy.data.objects if p not in lods]: bpy.data.objects.remove(p)
far = copy(lods[0], 'far'); only(far); bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT'); bpy.ops.mesh.remove_doubles(threshold=1e-5); bpy.ops.mesh.separate(type='LOOSE'); bpy.ops.object.mode_set(mode='OBJECT'); parts = []
for p in list(bpy.context.selected_objects):
    q = np.array([v.co[:] for v in p.data.vertices]); lo, hi = q.min(0), q.max(0); wide = hi - lo; inner = 'glass' not in p.data.materials[p.data.polygons[0].material_index].name and max(abs(lo[0]), hi[0]) < .029 and hi[2] < .08   # burner and collar
    share = 130 if hi[2] > .28 else 26 if inner or max(wide) < .025 else 110 if wide.min() > .036 else 62
    parts.append(thinned(p, 'far', min(share, tris(p)))); bpy.data.objects.remove(p)
far = join('far', parts); bpy.ops.mesh.customdata_custom_splitnormals_clear(); far.data.set_sharp_from_angle(angle=math.radians(50)); lods.append(far); export('lantern', lods); o = lods[0]
if 'look' in args:
    folder = args[args.index('look') + 1]; os.makedirs(folder, exist_ok=True)
    dress(); sky((.8, .2, .5), 3.2); h = float(high)
    shoot(folder + '/lantern-side.jpg', (.55, -.75, h * 1.3), (0, 0, h * .5), 50, (760, 900)); shoot(folder + '/lantern-near.jpg', (.25, -.36, h * 1.0), (0, 0, h * .45), 40, (760, 900)); o.hide_render = True; lods[2].hide_render = False; shoot(folder + '/lantern-far.jpg', (.25, -.36, h * 1.0), (0, 0, h * .45), 40, (760, 900))
print('LANTERN DONE')
