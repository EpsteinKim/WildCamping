"""Blender: the soot of many fires on the cooking pot, laid into its own picture (pot_d.jpg, pot_m.png); its model stays as it is (make_camplife.py).
Tools/blender.sh --factory-startup -b -P Tools/make_soot.py -- Assets/Art/Camp <folder with diff.jpg, metal.jpg, rough.jpg of Poly Haven's brass_pot_01 at 2k> [look <folder>]
As on photographs of camp pots: the bottom and a hand up the sides dead black and dull, its edge licked up in tongues, over it a thin brown glaze of burnt fat, above that bare metal, and a few runs where the pot boiled over."""
import sys, os, math
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), 'camp'))
import kit
from kit import *
args = sys.argv[sys.argv.index('--') + 1:]; kit.out = os.path.abspath(args[0]); src = os.path.abspath(args[1]); clean()
bpy.ops.import_scene.fbx(filepath=kit.out + '/pot.fbx'); o = next(o for o in bpy.data.objects if o.name.endswith('LOD0')); m = o.data; m.transform(o.matrix_world); m.calc_loop_triangles()
c, metal, rough = linear(picture(src + '/diff.jpg')[..., :3]), picture(src + '/metal.jpg')[..., 0], picture(src + '/rough.jpg')[..., 0]; N = c.shape[0]
# Where on the pot each texel of its outer skin lies: the height, and how far round.
at = np.full((N, N, 3), np.nan, np.float32); v = np.array([q.co[:] for q in m.vertices]); uv = np.array([q.uv[:] for q in m.uv_layers[0].data])
for t in m.loop_triangles:
    p, n = v[list(t.vertices)], t.normal; mid = p.mean(0); far = math.hypot(mid[0], mid[1])
    if m.materials[t.material_index].name.split('.')[0] != 'pot' or not (n.z < -.6 or abs(n.z) <= .6 and n.x * mid[0] + n.y * mid[1] > 0): continue
    q = uv[list(t.loops)] * N - .5; lo, hi = np.floor(q.min(0)).astype(int) - 2, np.ceil(q.max(0)).astype(int) + 3; x, y = np.meshgrid(np.arange(lo[0], hi[0]), np.arange(lo[1], hi[1])); d = (q[1, 1] - q[2, 1]) * (q[0, 0] - q[2, 0]) + (q[2, 0] - q[1, 0]) * (q[0, 1] - q[2, 1])
    if abs(d) < 1e-9: continue
    a = ((q[1, 1] - q[2, 1]) * (x - q[2, 0]) + (q[2, 0] - q[1, 0]) * (y - q[2, 1])) / d; b = ((q[2, 1] - q[0, 1]) * (x - q[2, 0]) + (q[0, 0] - q[2, 0]) * (y - q[2, 1])) / d; w = np.stack([a, b, 1 - a - b], -1); inside = w.min(-1) > -.06
    at[y[inside] % N, x[inside] % N] = (w @ p)[inside]
skin = ~np.isnan(at[..., 0]); x, y, z = np.moveaxis(np.nan_to_num(at), -1, 0); r = np.hypot(x, y); a = np.arctan2(y, x) + math.pi; print('SKIN', round(skin.mean(), 3), z[skin].min(), z[skin].max())
rng = np.random.default_rng(3); G = 1024
def round_(up, wide):
    """Noise on the skin, `up` and `wide` mm coarse: round the sides by height and angle, on the bottom by where it lies."""
    side = noise(rng, (G, G), up / 160 * G, wide / 660 * G); floor = noise(rng, (G, G), wide / 220 * G, wide / 220 * G); return np.where(z > .004, sample(side, a / TAU, z / .16), sample(floor, x / .22, y / .22))
tongue, ragged, crust, grit = round_(60, 17), round_(3.5, 3), round_(7, 9), noise(rng, (N, N), 1.1, 1.1)
edge = .076 + .013 * tongue + .0016 * ragged; under = edge - z   # metres below the soot's edge
soot = np.clip(ease(-.018, .016, under + .0060 * grit + .0035 * ragged) * (.94 + .02 * ragged) + .1 * ease(.004, .03, under), 0, 1) * skin   # closed below, thinning out in grains above
smoked = ease(-.034, 0, under + .006 * crust) * (.62 + .12 * crust) * skin * (1 - soot); glaze = np.clip(smoked, 0, .8)   # the brown breath of smoke and burnt fat over it
# Boiled over: from the rim down, narrow, wandering a little, burnt brown and black further down.
for k, (where, wide, end) in enumerate(((.9, .0035, .03), (1.35, .0022, .07), (2.9, .0045, .0), (4.4, .0028, .05), (4.75, .0018, .08))):
    line = where + .06 * np.interp(z, np.linspace(0, .15, 24), np.cumsum(np.random.default_rng(k).standard_normal(24)) * .12); run = np.exp(-(((a - line) * .105) / (wide * (1 + .25 * ragged))) ** 2) * ease(end, end + .02, z) * ease(.148, .144, z) * skin * (r > .09); glaze = np.maximum(glaze, .85 * run * (1 - soot))
worn = ease(1.5, 2.6, noise(rng, (N, N), 9, 9) + .5 * noise(rng, (N, N), 2, 2)) * soot * .16 * ease(.0, .006, z) * ease(.02, .012, z)   # the lower edge is scraped by stones
soot *= 1 - worn; black = np.array((.0125, .0115, .0105)) * (1 + .22 * grit + .30 * crust)[..., None].clip(.4, 2.0); black = mix(black, np.array((.060, .056, .051)), .45 * ease(1.1, 2.6, crust + .5 * ragged))   # where the crust has flaked
c = mix(mix(c * (1 - .30 * skin[..., None]), np.array((.060, .029, .012)) * (1 + .2 * ragged)[..., None], glaze), black, soot); dull = np.clip(1 - rough, 0, 1)
smooth = dull * (1 - .12 * skin); smooth = smooth * (1 - glaze) + .46 * glaze; smooth = smooth * (1 - soot) + (.10 + .04 * ragged).clip(.03, .25) * soot
save('pot_d.jpg', srgb(c)); k = np.stack([np.clip(metal * (1 - np.maximum(soot, glaze * .9)), 0, 1), np.ones((N, N)), np.ones((N, N)), np.clip(smooth, 0, 1)], -1); save('pot_m.png', k); print('SOOT', round(float((soot > .5)[skin].mean()), 2), 'of the outer skin')
if 'look' in args:
    folder = args[args.index('look') + 1]; os.makedirs(folder, exist_ok=True)
    for p in list(bpy.data.objects):
        if p is not o: bpy.data.objects.remove(p)
    o.parent = None; o.matrix_world = Matrix(); dress({'steel': (None, (.08, .08, .085), .4)}); sky((.8, .2, .5), 3.2)
    shoot(folder + '/pot-side.jpg', (.35, -.42, .24), (0, 0, .07), 32, (1000, 760)); o.data.transform(Matrix.Translation((0, 0, .5))); shoot(folder + '/pot-under.jpg', (.30, -.40, .32), (0, 0, .56), 32, (1000, 760))
print('SOOT DONE')
