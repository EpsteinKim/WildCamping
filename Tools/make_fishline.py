"""Blender: the line the fish prints hang on (PrintLine.cs): two stakes and a cord, and five sheets of cotton, each held by two split twigs.
Tools/blender.sh --factory-startup -b -P Tools/make_fishline.py -- Assets/Art/Camp/Resources [look <folder> <picture of the five sheets>]
A sheet is modelled 1 m tall and .3524 wide, hung from its origin; the game makes it as large as its fish asks. The picture lies on all five side by side. The printed side is towards -y (+z in Unity). Metres, z up."""
import sys, os, math
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), 'camp'))
import kit
from kit import *
args = sys.argv[sys.argv.index('--') + 1:]; kit.out = os.path.abspath(args[0]); clean()
HALF, HIGH, SAG, WIDE = 1.4, 1.76, .10, 512 / 1453   # PrintLine.Half, High, Sag, Wide
def cord_at(x): return HIGH - SAG * (1 - (x / HALF) ** 2)

def stake(s, near):
    """A pole as it was cut, its top sticking out over the knot, leaning away from the pull."""
    n = 12 if near else 4; P = [(s * (HALF + .10 * (1 - t) * -1 + .005 * math.sin(t * 7 + s)), .012 * math.sin(t * 5 + s * 2), -.12 + t * 2.02) for t in np.linspace(0, 1, n)]
    return tube(P, [.021 - .006 * t for t in np.linspace(0, 1, n)], 10 if near else 5, 'pole', 'pole', rough=.10 if near else 0, seed=3 + s)
def line(near):
    parts = [stake(-1, near), stake(1, near), tube([(x, 0, cord_at(x)) for x in np.linspace(-HALF, HALF, 15 if near else 7)], .0022, 5 if near else 3, 'cord', None, .02, 1)]
    if near:
        for s in (-1, 1): parts.append(tube([(s * HALF + .0185 * math.cos(a), .0185 * math.sin(a), HIGH - .008 + .0045 * a / TAU) for a in np.linspace(0, 3.5 * TAU, 36)], .0024, 4, 'cord', None, .02, 1))
    return join('line', parts)

def twig(x, z, turn, near):
    """A finger of split willow over the cloth and the cord: two halves, the slit between them."""
    if not near: return []
    return [tube([(x + turn * q, d - .001, z + q) for q in (-.040, -.012, .014, .030)], [.0032, .0042, .0046, .0040], 5, 'split', 'split', rough=.12, seed=x * 40 + d * 900) for d in (-.0065, .0065)]
def sheet(k, near):
    nx, ny = (12, 20) if near else (4, 6); rng = np.random.default_rng(5 + k); a, b, c = rng.uniform(0, TAU, 3); V, F, U = [], [], []; pin = .40
    for j in range(ny + 1):
        t = j / ny
        for i in range(nx + 1):
            s = i / nx * 2 - 1; sag = .026 * max(0, 1 - (s / (2 * pin)) ** 2) * math.exp(-t * 9); deep = min(1, t * 3)
            y = deep * (.020 * math.sin(s * 3.1 + a + t * 1.1) + .013 * math.sin(s * 6.5 + b - t * 2) + .012 * math.exp(-((abs(s) - 2 * pin) / .16) ** 2) * math.exp(-t * 2.2)) + .022 * t * t * math.sin(c + s) + .010 * math.exp(-((abs(s) - 1) / .12) ** 2) * t * math.sin(b * 3 + t * 5)
            V.append((s * WIDE / 2 * (1 - .012 * t * math.sin(a)), y, .012 - t - sag - .012 * t * math.sin(s * 2 + b) - .005 * t * math.sin(s * 5 + c)))
            if i < nx and j < ny: q = ((j, i), (j + 1, i), (j + 1, i + 1), (j, i + 1)); F.append([r * (nx + 1) + w for r, w in q]); U += [((k + .006 + .988 * w / nx) / 5, 1 - r / ny) for r, w in q]
    cloth = mesh('sheet', V, F, U, ['fishcloth'], sharp=180)
    return join(f'sheet{k}', [cloth] + twig(-pin * WIDE, 0, .10 + .05 * math.sin(a), near) + twig(pin * WIDE, 0, -.12 * math.sin(b), near))

made = {}
for name, make in [('line', line)] + [(f'sheet{k}', lambda near, k=k: sheet(k, near)) for k in range(5)]:
    for far, near in (('near', True), ('far', False)): o = make(near); o.name = o.data.name = f'{name}_{far}'; made[o.name] = o
print('FISHLINE', {n: tris(o) for n, o in made.items()}, [m.name for m in bpy.data.materials], flush=True)
only(*made.values()); bpy.ops.export_scene.fbx(filepath=f'{kit.out}/fishline.fbx', use_selection=True, object_types={'MESH'}, bake_space_transform=True, apply_scale_options='FBX_SCALE_UNITS', mesh_smooth_type='OFF', add_leaf_bones=False)

if 'look' in args:
    folder, five = args[args.index('look') + 1:][:2]; tall = [float(v) for v in args[args.index('look') + 3].split(',')]; art = kit.out + '/..'
    for n, o in made.items(): o.hide_render = n.endswith('far')
    dress({'pole': ('pole', (.82, .82, .83), 1), 'split': ('split', (.72, .72, .73), 1), 'fishcloth': ('', (1, 1, 1), .1)}, art)
    m = material('fishcloth'); t = m.node_tree; b = next(n for n in t.nodes if n.type == 'BSDF_PRINCIPLED'); i = t.nodes.new('ShaderNodeTexImage'); i.image = bpy.data.images.load(five); t.links.new(i.outputs[0], b.inputs['Base Color'])
    l, o_ = t.nodes.new('ShaderNodeBsdfTranslucent'), t.nodes.new('ShaderNodeMixShader'); t.links.new(i.outputs[0], l.inputs[0]); o_.inputs[0].default_value = .3; t.links.new(b.outputs[0], o_.inputs[1]); t.links.new(l.outputs[0], o_.inputs[2]); t.links.new(o_.outputs[0], next(n for n in t.nodes if n.type == 'OUTPUT_MATERIAL').inputs[0])
    gap = min(.10, (2 * HALF - .14 - sum(tall) * WIDE) / 4); x = -(sum(tall) * WIDE + 4 * gap) / 2
    for k, h in enumerate(tall): w = h * WIDE; o = made[f'sheet{k}_near']; o.scale = (h, h, h); o.location = (x + w / 2, 0, cord_at(x + w / 2)); x += w + gap
    sky(); size = (1200, 800)
    shoot(f'{folder}/front.jpg', (0, -3.2, 1.6), (0, 0, 1.15), 40, size); shoot(f'{folder}/side.jpg', (2.6, -1.9, 1.6), (0, 0, 1.15), 40, size); shoot(f'{folder}/near.jpg', (-.55, -.85, 1.6), (-.62, 0, 1.3), 45, size); shoot(f'{folder}/back.jpg', (-1.5, 2.6, 1.6), (0, 0, 1.15), 40, size)
