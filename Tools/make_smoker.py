"""Blender: the camp smoker (훈연대, Drying in its smoke mode): a tipi of three green poles lashed at the top, a crossbar inside from which up to three
small fish hang by the tail, the camp's cloth hung round it, open towards the fire, over a bed of embers with leafy green alder on it.
Tools/blender.sh --factory-startup -b -P Tools/make_smoker.py -- Assets/Art/Camp/Resources [look <folder>]
From photographs kept out of the repo (~/Library/Caches/WildCampingWork/fish/photos/smoker): a tipi of poles with a tarp at a Dene fish camp on
the Mackenzie (CC BY-SA 3.0), smoked mackerel on a grid over embers (CC BY-SA 4.0), hot-smoked salmon (CC BY 3.0); and a film of a smoker of green
aspen under a leafy cover over a log fire (e3QAnPzMEkg, 655 to 747 s). What makes it real:
- green poles 3 to 5 cm at the foot, crooked and unequal, their tips standing 25 to 40 cm past the lashing, the bark left on;
- many turns of cord round the crossing, short lashings where the crossbar meets two poles;
- the cloth hanging, not standing: pinned where it lies on a pole, sagging between, its hem uneven, a fold where it is drawn over a pole, one corner tied;
- a low fire: embers within the cloth's foot, leafy green twigs laid on them, which is what makes the smoke;
- the fish at waist height, well above the embers, inside the cloth, seen through the opening.
Pictures are the camp's own: `pole` for the bark, `cord`, `tarp`, `coal` for the embers, `bilberry` for the leaves. The stones round the embers are
the fire's own, placed in the game. Origin on the ground in the middle, the opening towards -y."""
import sys, os
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), 'camp'))
import kit
from kit import *
args = sys.argv[sys.argv.index('--') + 1:]
kit.out = os.path.abspath(args[0]); clean()
rng = np.random.default_rng(17)

CROSS, BAR = 1.45, 0.95
OPEN = math.radians(72)
FEET = [(math.radians(90 + 120 * i + 15), 0.55 + 0.04 * (i - 1)) for i in range(3)]   # angle and reach of each pole's foot; none in the opening's middle
PAST = [0.38, 0.27, 0.33]                                                             # the tips past the crossing
THICK = [0.024, 0.019, 0.021]                                                          # radius at the foot

def foot(i): a, r = FEET[i]; return Vector((math.cos(a) * r, math.sin(a) * r, -0.03))
def top(i): return Vector((0.028 * math.cos(2.1 * i + 1), 0.028 * math.sin(2.1 * i + 1), CROSS))

def pole_points(i):
    b, t = foot(i), top(i); a = (t - b).normalized(); end = t + a * PAST[i]
    side = a.cross(Vector((0, 0, 1))).normalized(); up = a.cross(side)
    pts = []
    for u in (0, .18, .4, .62, .8, 1.0):
        p = b.lerp(end, u)
        crook = (0.045 * math.sin(math.pi * u) + 0.012 * math.sin(9 * u + i * 2)) * (1, -0.7, 1.2)[i]
        pts.append(p + side * crook + up * 0.02 * math.sin(3.3 * u + i))
    return pts

def on_pole(i, z):
    p = curve(pole_points(i), 14)
    for a, b in zip(p, p[1:]):
        if a[2] <= z <= b[2]: return Vector(a + (b - a) * (z - a[2]) / max(1e-6, b[2] - a[2]))
    return Vector(p[-1])

def radius_at(z, i_ignored=None):
    return max(0.03, 0.56 * (1 - z / CROSS)) + 0.035

# ------------------------------------------------ the wood and the cord
parts = []
for i in range(3): parts += branch(pole_points(i), THICK[i], THICK[i] * 0.45, 40 + i, 12, 4, mat='pole', end='pole')
turns = 9; n = turns * 14
lash = [(0.045 * math.cos(TAU * k / 14 + 0.7 * math.sin(k * 0.61)), 0.045 * math.sin(TAU * k / 14 + 0.7 * math.sin(k * 0.61)), CROSS - 0.035 + 0.07 * k / n) for k in range(n)]
parts.append(tube(lash, 0.0032, 5, 'cord', tile=.08, caps=False))
a, b = on_pole(1, BAR), on_pole(2, BAR)  # the two poles either side of the opening: the fish hang in sight of whoever walks up
parts += branch([a.lerp(b, -0.07), a.lerp(b, 0.35) + Vector((0, 0, -0.008)), a.lerp(b, 0.7) + Vector((0, 0, -0.006)), a.lerp(b, 1.07)], 0.012, 0.01, 51, 8, 1, mat='pole', end='pole')
for e in (a, b):
    loop = [tuple(e + Vector((0.03 * math.cos(TAU * j / 9), 0.03 * math.sin(TAU * j / 9), -0.022 + 0.044 * j / 27))) for j in range(27)]
    parts.append(tube(loop, 0.0026, 4, 'cord', tile=.08, caps=False))

# ------------------------------------------------ the fire: embers and green alder with its leaves
ember = []
for k in range(14):
    ang = TAU * k / 14; r = 0.265 # a plain round: the ash's picture brings its own ragged rim, all of it lies within
    ember.append((math.cos(ang) * r, math.sin(ang) * r + 0.04, 0.008 + 0.004 * math.sin(k * 1.7)))
v = ember + [(0, 0.04, 0.035)]
f = [(k, (k + 1) % 14, 14) for k in range(14)]
uv = [q for (i0, i1, i2) in f for q in ((0.5 + 0.5 * v[i0][0] / 0.265, 0.5 + 0.5 * (v[i0][1] - 0.04) / 0.265), (0.5 + 0.5 * v[i1][0] / 0.265, 0.5 + 0.5 * (v[i1][1] - 0.04) / 0.265), (0.5, 0.5))]
parts.append(mesh('embers', v, f, uv, ['coal']))
twigs = []
for s in range(4):
    ang = 0.9 * s + 0.4
    p0 = Vector((math.cos(ang) * 0.2, math.sin(ang) * 0.2 + 0.04, 0.04)); p1 = Vector((math.cos(ang + 2.5) * 0.17, math.sin(ang + 2.5) * 0.17 + 0.04, 0.05))
    twigs.append((p0, p1))
    parts += branch([p0, p0.lerp(p1, 0.5) + Vector((0, 0, 0.02)), p1], 0.007, 0.004, 60 + s, 6, 1, mat='pole', end='pole')
# Leafy sprigs of green alder on the embers: three cards of the bilberry's picture (its sprigs at the left), lying across them, a little raised at one end.
SPRIGS = [((0.03, 0.5), (0.42, 0.98)), ((0.01, 0.02), (0.27, 0.45)), ((0.28, 0.33), (0.48, 0.58))]
lv, lf, lu = [], [], []
for k, (ang, (uv0, uv1)) in enumerate(zip((0.5, 2.6, 4.4), SPRIGS)):
    c = Vector((math.cos(ang) * 0.06, math.sin(ang) * 0.06 + 0.04, 0.05))
    along = Vector((math.cos(ang + 1.9), math.sin(ang + 1.9), 0.18)) * 0.13; across = Vector((-math.sin(ang + 1.9), math.cos(ang + 1.9), 0.05)) * 0.09
    base = len(lv); lv += [tuple(c - along - across), tuple(c - along + across), tuple(c + along + across), tuple(c + along - across)]; lf.append((base, base + 1, base + 2, base + 3))
    lu += [(uv0[0], uv0[1]), (uv1[0], uv0[1]), (uv1[0], uv1[1]), (uv0[0], uv1[1])]
parts.append(mesh('leaves', lv, lf, lu, ['bilberry']))

# ------------------------------------------------ the cloth: hung and let fall
around, up_n = 44, 13
a0, a1 = -math.pi / 2 + OPEN / 2, -math.pi / 2 + TAU - OPEN / 2
polar = [FEET[i][0] for i in range(3)]
rows = []
for r in range(up_n + 1):
    row = []
    for c in range(around + 1):
        ang = a0 + (a1 - a0) * c / around
        hem = 0.17 + 0.05 * math.sin(ang * 5 + 1) + 0.02 * math.sin(ang * 13)
        z = hem + (1.13 + 0.04 * math.sin(ang * 3) - hem) * r / up_n
        row.append((math.cos(ang) * radius_at(z), math.sin(ang) * radius_at(z), z))
    rows.append(row)
cv = [p for row in rows for p in row]
W = around + 1
cf = [(r * W + c, r * W + c + 1, (r + 1) * W + c + 1, (r + 1) * W + c) for r in range(up_n) for c in range(around)]
cu = [q for (i0, i1, i2, i3) in cf for q in ((i % W / around * 2.4, i // W / up_n * 0.75) for i in (i0, i1, i2, i3))]
cloth = mesh('cloth', cv, cf, cu, ['tarp', 'soot'])
pin = cloth.vertex_groups.new(name='pin')
def column(ang): return round((((ang - a0) % TAU) / (a1 - a0)) * around)
held = set()
for i in range(3):
    c = column(polar[i])
    for r in range(up_n + 1): held.add(r * W + c)          # where it lies on a pole
for c in range(W): held.add(up_n * W + c)                  # the top, drawn tight round the poles
for r in range(up_n - 3, up_n + 1): held.update((r * W, r * W + around))   # the opening's edges hang from the top only
held.add(2 * W)                                            # one corner tied low to a pole
pin.add(sorted(held), 1.0, 'REPLACE')
m = cloth.modifiers.new('cloth', 'CLOTH')
m.settings.vertex_group_mass = 'pin'; m.settings.quality = 8; m.settings.mass = 0.25; m.settings.tension_stiffness = 12; m.settings.compression_stiffness = 12; m.settings.bending_stiffness = 0.3
m.settings.shrink_min = 0.04                                # a little slack: it sags between the poles and folds over them
m.point_cache.frame_start, m.point_cache.frame_end = 1, 60
scene.frame_start, scene.frame_end = 1, 60
for fr in range(1, 61): scene.frame_set(fr)
only(cloth); bpy.ops.object.modifier_apply(modifier='cloth')
# Smoke-stained at the top edge, where the smoke goes out: the same cloth, darkened in the game (Drying.Smoker).
for p in cloth.data.polygons:
    if min(cloth.data.vertices[k].co.z for k in p.vertices) > 1.04: p.material_index = 1
parts.append(cloth)

whole = join('smoker', parts)
lods = [thinned(whole, 'smoker', n) for n in (8500, 3200, 1400)]
bpy.data.objects.remove(whole)
# Marks for the game: the crossbar's ends, the opening, the embers.
marks = []
for tag, at in (('bar_a', a), ('bar_b', b), ('front', Vector((0, -0.9, 0.5))), ('embers', Vector((0, 0.04, 0.05)))):
    e = bpy.data.objects.new(tag, None); e.location = at; scene.collection.objects.link(e); marks.append(e)
for i, o in enumerate(lods):
    o.name = o.data.name = f'smoker_LOD{i}'
print('SMOKER', [tris(o) for o in lods], [mm.name for mm in lods[0].data.materials], flush=True)
only(*lods, *marks)
bpy.ops.export_scene.fbx(filepath=f'{kit.out}/smoker.fbx', use_selection=True, object_types={'MESH', 'EMPTY'}, bake_space_transform=True, apply_scale_options='FBX_SCALE_UNITS', mesh_smooth_type='OFF', add_leaf_bones=False)
print('SMOKER WRITTEN', f'{kit.out}/smoker.fbx', flush=True)
for o in lods[1:]: o.hide_render = True

if 'look' in args:
    folder = args[args.index('look') + 1]; os.makedirs(folder, exist_ok=True)
    grey = 'grey' in args
    if grey:
        g = material('grey'); g.use_nodes = True; g['dressed'] = True
        next(n for n in g.node_tree.nodes if n.type == 'BSDF_PRINCIPLED').inputs['Base Color'].default_value = (.45, .45, .45, 1)
        for k in range(len(lods[0].data.materials)): lods[0].data.materials[k] = g
    else: dress(folder=os.path.join(os.path.dirname(kit.out), ''))
    sky()
    shoot(f'{folder}/front.jpg', (0.2, -3.4, 1.2), (0, 0, 0.75), 45)
    shoot(f'{folder}/side.jpg', (3.4, 0.3, 1.2), (0, 0, 0.75), 45)
    shoot(f'{folder}/eye.jpg', (0.7, -2.6, 1.65), (0, 0, 0.6), 50)
    shoot(f'{folder}/close.jpg', (0.15, -1.1, 1.05), (0, 0.05, 0.7), 50)
    print('SMOKER LOOKED', folder, flush=True)
