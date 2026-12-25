"""Blender: the trail signs (Places/signpost.fbx, signboard_long.fbx, signboard_short.fbx). A round post of 11 cm, 1.42 m above the ground, and boards of 15.6 x 4.2 cm whose end is cut to an arrow, held by two bolts.
Every name is a cell of one picture (Tools/make_sign_pictures.py): the boards carry the uv of the first cell, PlacesBuilder moves it. A board lies about the post's axis; PlacesBuilder pushes it out to the side it is read from. Both its faces can be read.
Tools/blender.sh --factory-startup -b -P Tools/make_signs.py -- Assets/Art/Places [look <folder>]"""
import sys, os, math
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), 'camp'))
import kit
from kit import *
args = sys.argv[sys.argv.index('--') + 1:]
kit.out = os.path.abspath(args[0]); clean()
W, H, ROW, CELL, PLAIN = 2048, 1024, 160, 2048 // 3, 64   # px, as in make_sign_pictures.py; 10 of them to a centimetre
THICK, TALL, BEVEL, TAIL = .042, .156, .009, .08   # metres; the post's axis is TAIL from the blunt end
def at(x, y): return x / W, 1 - y / H
def plain(p, under): return at(300 + p[0] * 1000 + under * 700, 4 * ROW + 32 + p[1] * 1000)
def bump(*p): return perlin.noise(Vector(p))

def board(long, cols, rows, seed, bolts):
    tip, end = long - TAIL, -TAIL
    xs = sorted({end, end + .003, end + .009, tip - .09, tip - .06, tip - .03, tip - .009, tip, *np.linspace(end + .009, tip - .09, cols)}) if cols > 2 else [end, tip - .09, tip]
    V, F, U = [], [], []
    ring = [(-THICK / 2, t) for t in np.linspace(-1, 1, rows + 1)] + [(-THICK / 2 + BEVEL, 2), (THICK / 2 - BEVEL, 2)] + [(THICK / 2, t) for t in np.linspace(1, -1, rows + 1)] + [(THICK / 2 - BEVEL, -2), (-THICK / 2 + BEVEL, -2)]
    m = len(ring); middle = (tip + end) / 2; made = []
    for i, x in enumerate(xs):
        h = TALL / 2 * min(1, .16 + .84 * (tip - x) / .09)
        if cols > 2: h -= max(0, .010 - (x - end)) ** 2 * 70   # the corners of the blunt end are worn round
        row = []
        for y, t in ring:
            edge = abs(t) >= 1; z = math.copysign(h if abs(t) == 2 else h - BEVEL, t) if edge else t * (h - BEVEL)
            wear = (.0035 * max(0, bump(x * 14, t, seed)) + .0012 * bump(x * 60, t, seed)) if edge else 0
            z -= math.copysign(wear, t); cup = .0035 * (t * .5) ** 2 + .004 * bump(x * 2.5, seed, 3) + .0008 * bump(x * 30, t * 3, seed)
            row.append((x + (.004 * bump(t * 2, y * 30, seed) if i in (0, len(xs) - 1) else 0), y + cup, z))
        made.append(row); V += row
    uv = lambda p, front: at(CELL / 2 + (p[0] - middle) * 1000 * (1 if front else -1), ROW / 2 - p[2] * 1000)
    for i in range(len(xs) - 1):
        for k in range(m):
            j = (k + 1) % m; F.append((i * m + k, i * m + j, (i + 1) * m + j, (i + 1) * m + k)[::-1]); q = [V[n] for n in F[-1]]
            if k < rows: U += [uv(p, True) for p in q]
            elif rows + 3 <= k < 2 * rows + 3: U += [uv(p, False) for p in q]
            else: U += [plain(p, k > rows + 2) for p in q]
    for i, turn in ((0, 1), (len(xs) - 1, -1)): F.append([i * m + k for k in range(m)][::turn]); U += [at(1500 + V[n][1] * 1000, 4 * ROW + 32 + V[n][2] * 160) for n in F[-1]]
    parts = [mesh('board', V, F, U, ['sign'], sharp=30)]
    # Heads of carriage bolts, rusted: a low dome 2.4 cm wide; their rust lies in the blank cell.
    for z in (-.043, .043) if bolts else ():
        for side in (-1, 1):
            v = [(0, side * (THICK / 2 + .0055), z)]; f, u = [], []; n = bolts
            for r, up in ((.007, .0045), (.0115, .001), (.012, -.006)): v += [(r * math.cos(a), side * (THICK / 2 + up), z + r * math.sin(a)) for a in np.arange(n) / n * TAU]
            for k in range(n): f.append((0, 1 + k, 1 + (k + 1) % n)); f += [(1 + r * n + k, 1 + (r + 1) * n + k, 1 + (r + 1) * n + (k + 1) % n, 1 + r * n + (k + 1) % n) for r in (0, 1)]
            f = [q[::-1] if side > 0 else q for q in f]; u = [at(2 * CELL + 50 + v[i][0] * 1000, 3 * ROW + 50 + (v[i][2] - z) * 1000) for q in f for i in q]
            parts.append(mesh('bolt', v, f, u, ['sign']))
    return join('b', parts)

def post(sides, zs):
    V, F, U = [], [], []
    for z, r in zs:
        for k in range(sides):
            a = k / sides * TAU; q = r * (1 + .05 * bump(math.cos(a) * 1.2, math.sin(a) * 1.2, z * 1.5) + .025 * bump(math.cos(a) * 4, math.sin(a) * 4, z * 3)); V.append((q * math.cos(a) + .012 * math.sin(z * 1.7 + 1), q * math.sin(a) + .008 * math.sin(z * 2.3), z))
    for i in range(len(zs) - 1):
        for k in range(sides):
            j = (k + 1) % sides; F.append((i * sides + k, i * sides + j, (i + 1) * sides + j, (i + 1) * sides + k)); U += [at((zs[n][0] + .48) * 1000, 4 * ROW + PLAIN + 2 + 316 * s / sides) for n, s in ((i, k), (i, k + 1), (i + 1, k + 1), (i + 1, k))]
    top = (len(zs) - 1) * sides; mid = np.mean(V[top:], 0); F.append([top + k for k in range(sides)]); U += [at(2.5 * CELL + (V[n][0] - mid[0]) * 1150, 3.5 * ROW + (V[n][1] - mid[1]) * 1150) for n in F[-1]]
    return mesh('post', V, F, U, ['sign'], sharp=40)

full = [(z, .056 - .003 * z) for z in np.linspace(-.45, 1.36, 13)] + [(1.408, .0515), (1.42, .043)]
export('signpost', [post(22, full), post(11, full[::4] + full[-2:]), post(6, [full[0], (1.42, .05)])])
for name, long, seed in (('signboard_long', .676, 4), ('signboard_short', .47, 9)): export(name, [board(long, 16 if long > .5 else 11, 6, seed, 10), board(long, 4, 2, seed, 5), board(long, 2, 1, seed, 0)])

if 'look' in args:
    folder = args[args.index('look') + 1]
    m = material('sign'); m.use_nodes = True; nt = m.node_tree; p = next(n for n in nt.nodes if n.type == 'BSDF_PRINCIPLED'); p.inputs['Roughness'].default_value = .85
    t, u, k = nt.nodes.new('ShaderNodeTexImage'), nt.nodes.new('ShaderNodeTexImage'), nt.nodes.new('ShaderNodeNormalMap'); t.image = bpy.data.images.load(f'{kit.out}/sign_d.jpg'); u.image = bpy.data.images.load(f'{kit.out}/sign_n.jpg'); u.image.colorspace_settings.name = 'Non-Color'
    nt.links.new(t.outputs[0], p.inputs['Base Color']); nt.links.new(u.outputs[0], k.inputs['Color']); nt.links.new(k.outputs[0], p.inputs['Normal'])
    grey = 'grey' in args
    if grey: nt.links.clear(); p.inputs['Base Color'].default_value = (.4, .4, .4, 1); nt.links.new(p.outputs[0], next(n for n in nt.nodes if n.type == 'OUTPUT_MATERIAL').inputs['Surface'])
    P, L, S = shown
    def lay(o, cell, z, yaw, tilt):
        o = copy(o); o.hide_render = False
        for q in o.data.uv_layers[0].data:
            if q.uv.x < CELL / W and q.uv.y > 1 - ROW / H: q.uv.x += cell % 3 * CELL / W; q.uv.y -= cell // 3 * ROW / H
        move(o, Matrix.Translation((0, 0, z)) @ Matrix.Rotation(yaw, 4, 'Z') @ Matrix.Translation((0, -.07, 0)) @ Matrix.Rotation(tilt, 4, 'Y')); return o
    lay(S, 0, 1.27, 0, .05); lay(L, 3, 1.09, math.pi + .5, -.03); L.hide_render = S.hide_render = True
    sky(); 
    for i, (eye, to, lens) in enumerate((((.3, -2.2, 1.6), (.05, 0, .85), 48), ((-1.2, 1.6, 1.65), (0, 0, 1.1), 40), ((.35, -.75, 1.62), (.12, 0, 1.2), 45), ((.8, -6, 1.65), (0, 0, 1), 30))): shoot(f'{folder}/s{i}{"g" if grey else ""}.jpg', eye, to, lens, (900, 900), 32)
