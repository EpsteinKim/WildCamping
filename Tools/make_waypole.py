"""Blender: the poles wedged into the cairns on the way to the tarn (Places/waypole_0..3.fbx), each with a band of old reflecting tape near its top and a rag of faded red cloth under it. One material, the camp's weathered pole (Camp/pole_d, pole_n).
Vertex colour: r how bright the wood is, g 1 on the band, 0.3 on the rag, b how far under the top in units of 2 m, for its painted rings (Wet.hlsl). The ground is at z 0; 0.4 m stand in it.
Tools/blender.sh --factory-startup -b -P Tools/make_waypole.py -- Assets/Art/Places [look <folder>]"""
import sys, os, math
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), 'camp'))
import kit
from kit import *
args = sys.argv[sys.argv.index('--') + 1:]
kit.out = os.path.abspath(args[0]); clean()
SIDES = 14
def toned(o, tone, band, high):
    c = np.zeros((len(o.data.vertices), 4), np.float32); c[:] = (tone, band, 0, 1); c[:, 2] = [(high - v.co.z) / 2 for v in o.data.vertices]; o.data.color_attributes.new('Col', 'FLOAT_COLOR', 'POINT').data.foreach_set('color', c.ravel()); return o
def ring(rows, uv):
    """A strip round the pole through some of its own rings, a little outside them; it closes on itself."""
    V = [p for r in rows for p in r]; F, U = [], []
    for i in range(len(rows) - 1):
        for k in range(SIDES):
            j = (k + 1) % SIDES; F.append((i * SIDES + k, (i + 1) * SIDES + k, (i + 1) * SIDES + j, i * SIDES + j)); U += [(uv + a / SIDES * .4, uv + b * .03) for a, b in ((k, i), (k, i + 1), (k + 1, i + 1), (k + 1, i))]
    return mesh('band', V, F, U, ['pole'])
def rag(n, high, at, across, down):
    """Tied by one side, it hangs away along x in folds, its far edge torn. Both faces, for the material shows one."""
    own = np.random.default_rng(90 + n); torn = own.uniform(.93, 1.03, 15); beat = own.uniform(0, TAU, 2); V, F, U = [], [], []
    for j in range(down + 1):
        for i in range(across + 1):
            u, w = i / across, j / down; far = u * float(np.interp(w * 14, range(15), torn)); tied = 1 - .75 * math.exp(-far * 7)   # drawn together by the knot
            V.append((at[0] + .025 + .46 * far, at[1] + tied * (.055 * math.sin(far * 9 + beat[0] + w * 1.5) + .02 * math.sin(far * 17 + beat[1] - w * 4)), at[2] - .1 - (w - .3) * .42 * tied - .3 * far ** 1.6))
    k = len(V); V += [(x, y + .0015, z) for x, y, z in V]
    for j in range(down):
        for i in range(across):
            q = [j * (across + 1) + i, j * (across + 1) + i + 1, (j + 1) * (across + 1) + i + 1, (j + 1) * (across + 1) + i]; t = [(a / across * .3, b / down * .3) for a, b in ((i, j), (i + 1, j), (i + 1, j + 1), (i, j + 1))]
            F += [q[::-1], [k + a for a in q]]; U += t[::-1] + t
    return mesh('rag', V, F, U, ['pole'])
for n, (high, thick, bow, tone) in enumerate(((2.2, .033, .04, .95), (2.08, .036, -.025, .85), (2.3, .031, .055, 1.05), (2.14, .034, -.05, .9))):
    rng = np.random.default_rng(60 + n)
    line = [(bow * math.sin((z + .4) / (high + .4) * math.pi) + rng.normal(0, .003), rng.normal(0, .004), z) for z in np.linspace(-.4, high, 9)]
    pole = branch(line, thick, thick * .8, 60 + n, SIDES, 0, end=None, tile=.75)[0]
    v = np.array([p.co[:] for p in pole.data.vertices]); rows = v.reshape(-1, SIDES, 3)
    a = np.arange(SIDES) / SIDES * TAU
    # The stumps of its twigs, each on one side: kit's go all round, and so many of them made bamboo of it.
    axis = rows.mean(1, keepdims=True); out = rows - axis
    for _ in range(9): z, way = rng.uniform(.1, high - .3), rng.uniform(0, TAU); rows += out * (rng.uniform(.25, .5) * np.exp(-((axis[..., 2:] - z) / (thick * .7)) ** 2) * np.clip(np.cos(a - way), 0, 1)[None, :, None] ** 3)
    # It broke or was hacked off: the top is no plane.
    cut = rng.uniform(0, TAU, 2)
    for r, share in ((-1, 1), (-2, .5)): rows[r, :, 2] += share * (.016 * np.sin(a + cut[0]) + .008 * np.sin(3 * a + cut[1]))
    pole.data.vertices.foreach_set('co', rows.ravel()); pole.data.update()
    at = high - .15; i = np.argmin(abs(rows[:, :, 2].mean(1) - at)); wide = np.linalg.norm(rows - rows.mean(1, keepdims=True), axis=-1).mean(1); i = min(range(i - 5, i + 2), key=lambda q: np.ptp(wide[q:q + 7])); mid = rows[i:i + 7].mean(1, keepdims=True); band = (rows[i:i + 7] - mid) * (1 + .0018 / thick) + mid
    band[:, :, 2] += .004 * np.sin(a + cut[1]); band = np.concatenate([(rows[i:i + 1] - mid[:1]) + mid[:1], band, (rows[i + 6:i + 7] - mid[-1:]) + mid[-1:]])   # wound on not quite level, between two knots; its edges lie on the wood
    print('BAND', n, round(float(np.ptp(band[:, :, 2].mean(1))) * 100, 1), 'cm', flush=True)
    lods = []
    knot = rows[np.argmin(abs(rows[:, :, 2].mean(1) - high + .2))].mean(0)
    for count, some, across, down in ((900, range(9), 14, 9), (260, (0, 1, 7, 8), 7, 4), (70, (1, 7), 3, 2)):
        lods.append(join('p', [toned(thinned(pole, 'p', count), tone, 0, high), toned(ring([band[k].tolist() for k in some], .3), 1, 1, high), toned(rag(n, high, knot, across, down), 1, .3, high)]))
    bpy.data.objects.remove(pole); export(f'waypole_{n}', lods, colors_type='LINEAR')
if 'look' in args:
    m = material('pole'); m.use_nodes = True; nt = m.node_tree; p = next(x for x in nt.nodes if x.type == 'BSDF_PRINCIPLED'); p.inputs['Roughness'].default_value = .85
    t = nt.nodes.new('ShaderNodeTexImage'); t.image = bpy.data.images.load(f'{kit.out}/../Camp/pole_d.jpg') if os.path.exists(f'{kit.out}/../Camp/pole_d.jpg') else bpy.data.images.load(f'{kit.out}/pole_d.jpg')
    c = nt.nodes.new('ShaderNodeVertexColor'); c.layer_name = 'Col'; s = nt.nodes.new('ShaderNodeSeparateColor'); x = nt.nodes.new('ShaderNodeMix'); x.data_type = 'RGBA'; x.inputs[7].default_value = (.42, .36, .24, 1)
    nt.links.new(c.outputs[0], s.inputs[0]); nt.links.new(s.outputs[1], x.inputs[0]); nt.links.new(t.outputs[0], x.inputs[6]); nt.links.new(x.outputs[2], p.inputs['Base Color'])
    w = bpy.data.worlds.new('w'); scene.world = w; w.use_nodes = True; g = next(q for q in w.node_tree.nodes if q.type == 'BACKGROUND'); g.inputs[0].default_value = (.7, .8, 1, 1); g.inputs[1].default_value = 1
    sun = bpy.data.objects.new('sun', bpy.data.lights.new('sun', 'SUN')); sun.data.energy = 3; sun.rotation_euler = (.9, .2, .6); scene.collection.objects.link(sun)
    for i, o in enumerate(shown): o.location.x = i * .32
    cam = bpy.data.objects.new('cam', bpy.data.cameras.new('cam')); scene.collection.objects.link(cam); scene.camera = cam; cam.data.lens = 50; scene.render.engine = 'CYCLES'; scene.cycles.samples = 24; scene.render.resolution_x, scene.render.resolution_y = 900, 900; scene.view_settings.view_transform = 'Standard'
    for i, (at, to) in enumerate((((.6, -3.9, 1.3), (.6, 0, 1)), ((.4, -1.4, 2), (.6, 0, 1.8)))):
        cam.location = at; cam.rotation_euler = (Vector(to) - Vector(at)).to_track_quat('-Z', 'Y').to_euler(); scene.render.filepath = f'{args[args.index("look") + 1]}/w{i}.png'; bpy.ops.render.render(write_still=True)
