# A camp smoker (훈제대): a tipi of three green poles lashed at the top, a crossbar inside from which up to three small fish hang by the tail,
# the camp's cloth wrapped round it with a flap open towards the fire, over a low ring of stones with embers and green alder.
# From photographs (kept in ~/Library/Caches/WildCampingWork/fish/photos/smoker, out of the repo): a tipi of poles with a tarp at a Dene fish
# camp on the Mackenzie (CC BY-SA 3.0), smoked mackerel on a grid over embers (CC BY-SA 4.0), hot-smoked salmon (CC BY 3.0), and a film of a
# smoker of green aspen with a leafy cover (e3QAnPzMEkg, 655 to 747 s). What makes it real:
# - green poles, crooked, thicker at the foot, their tops crossing and standing out a hand's breadth or more past the lashing;
# - many turns of cord round the crossing, and short lashings where the crossbar meets two poles;
# - the cloth sagging between the poles, its hem uneven, a gap at the ground for air, the top open for the smoke;
# - a low fire: a ring of stones, a bed of embers, a few green sticks laid over them;
# - the fish hang at waist height, well above the embers, inside the cloth.
# 1.75 m poles, 1.1 m across at the foot, the crossing at 1.45 m. Metres, Z up, pivot on the ground at the middle, the flap towards -Y.
# Blender background: Tools/blender.sh --factory-startup -b -P Tools/make_smoker.py -- <out.fbx> [<folder for grey renders>]
import bpy, bmesh, math, random, sys
from mathutils import Vector

args = sys.argv[sys.argv.index('--') + 1:]
out = args[0]
look = args[1] if len(args) > 1 else None
bpy.ops.wm.read_factory_settings(use_empty=True)

FOOT, CROSS, PAST = 0.55, 1.45, 0.36
BAR = 0.95                     # the crossbar the fish hang from
OPEN = math.radians(70)        # the flap's width, towards -Y
WOOD, CLOTH = 0, 1             # material slots

def frame(a):
    ref = Vector((0, 0, 1)) if abs(a.z) < 0.9 else Vector((1, 0, 0))
    side = a.cross(ref).normalized()
    return side, a.cross(side)

def tube(bm, uv, path, radii, sides, v0, slot=WOOD, u_scale=0.5):
    n, rings = len(path), []
    for i, p in enumerate(path):
        a = (path[min(i + 1, n - 1)] - path[max(i - 1, 0)]).normalized()
        side, up = frame(a)
        rings.append([bm.verts.new(p + (side * math.cos(2 * math.pi * k / sides) + up * math.sin(2 * math.pi * k / sides)) * radii[i]) for k in range(sides)])
    length = 0.0
    for i in range(n - 1):
        seg = (path[i + 1] - path[i]).length
        for k in range(sides):
            f = bm.faces.new((rings[i][k], rings[i][(k + 1) % sides], rings[i + 1][(k + 1) % sides], rings[i + 1][k]))
            f.material_index = slot
            for loop, (du, dv) in zip(f.loops, ((0, 0), (0, 1), (1, 1), (1, 0))):
                loop[uv].uv = ((length + du * seg) * u_scale, v0 + (k + dv) / sides * 0.12)
        length += seg
    for ring_, flip in ((rings[0], True), (rings[-1], False)):          # the cut ends
        f = bm.faces.new(list(reversed(ring_)) if flip else ring_)
        f.material_index = slot
        for loop in f.loops: loop[uv].uv = (0.9, v0)

def foot(i):
    a = math.radians(90 + 120 * i + 15)                              # none in the flap's middle
    return Vector((math.cos(a) * FOOT, math.sin(a) * FOOT, 0))

def top(i):
    return Vector((0.03 * math.cos(2.1 * i + 1), 0.03 * math.sin(2.1 * i + 1), CROSS))

def pole_path(i, steps):
    random.seed(11 + i)
    b, t = foot(i), top(i)
    a = (t - b).normalized()
    side, up = frame(a)
    full = (t - b).length + PAST
    pts = []
    for s in range(steps + 1):
        u = s / steps
        p = b + a * full * u
        bend = 0.035 * math.sin(math.pi * u) + 0.01 * math.sin(7 * u + i)   # crooked green wood
        pts.append(p + side * bend + up * 0.012 * math.sin(4 * u + 2 * i))
    return pts

def pole_at(i, z, steps=40):
    pts = pole_path(i, steps)
    for p, q in zip(pts, pts[1:]):
        if p.z <= z <= q.z: return p.lerp(q, (z - p.z) / max(1e-6, q.z - p.z))
    return pts[-1]

def radius_at(z):
    # How far the cloth stands from the middle at a height: on the poles' line, a finger outside them.
    return max(0.02, FOOT * (1 - z / CROSS)) + 0.03

def build(name, detail):
    random.seed(5)
    bm = bmesh.new(); uv = bm.loops.layers.uv.verify()
    sides, steps = (8, 14) if detail == 0 else (5, 7) if detail == 1 else (3, 3)
    # Poles.
    for i in range(3):
        path = pole_path(i, steps)
        tube(bm, uv, path, [0.02 - 0.009 * s / steps for s in range(steps + 1)], sides, 0.1 + 0.25 * i)
    if detail < 2:
        # Lashing round the crossing: turns over and under, a figure of many loops.
        turns = 9 if detail == 0 else 4
        n = turns * 12
        path = [Vector((0.042 * math.cos(2 * math.pi * k / 12 + 0.6 * math.sin(k * 0.7)), 0.042 * math.sin(2 * math.pi * k / 12 + 0.6 * math.sin(k * 0.7)), CROSS - 0.03 + 0.06 * k / n)) for k in range(n)]
        tube(bm, uv, path, [0.003] * n, 4 if detail == 0 else 3, 0.85, u_scale=2)
        # The crossbar between pole 0 and pole 1, inside, and its two short lashings.
        a, b = pole_at(0, BAR), pole_at(1, BAR)
        bar = [a.lerp(b, -0.08 + 1.16 * s / 8) + Vector((0, 0, -0.008 * math.sin(math.pi * s / 8))) for s in range(9)]
        tube(bm, uv, bar, [0.011] * 9, 6 if detail == 0 else 4, 0.72)
        for end in (a, b):
            k = 24 if detail == 0 else 10
            loop = [end + Vector((0.028 * math.cos(2 * math.pi * j / 8), 0.028 * math.sin(2 * math.pi * j / 8), -0.02 + 0.04 * j / k)) for j in range(k)]
            tube(bm, uv, loop, [0.0025] * k, 3, 0.86, u_scale=2)
    # The cloth: wrapped from one side of the flap round to the other, sagging between the poles; a gap at the ground, the top open.
    around, up_n = (36, 9) if detail == 0 else (16, 4) if detail == 1 else (8, 2)
    a0, a1 = -math.pi / 2 + OPEN / 2, -math.pi / 2 + 2 * math.pi - OPEN / 2
    polar = [math.atan2(foot(i).y, foot(i).x) for i in range(3)]
    def sag(a):
        d = min(abs((a - p + math.pi) % (2 * math.pi) - math.pi) for p in polar)
        return 1 - 0.16 * math.sin(min(1, d / (math.pi / 3)) * math.pi / 2) ** 2
    rows = []
    for r in range(up_n + 1):
        row = []
        for c in range(around + 1):
            a = a0 + (a1 - a0) * c / around
            hem = 0.2 + 0.035 * math.sin(a * 5 + 1) + 0.015 * math.sin(a * 13)
            rim = 1.12 + 0.04 * math.sin(a * 3)
            z = hem + (rim - hem) * r / up_n
            rad = radius_at(z) * sag(a) * (1 + 0.012 * math.sin(a * 23 + z * 17))
            if c in (0, around): rad *= 0.97                                  # the edges of the flap hang in a little
            row.append(Vector((math.cos(a) * rad, math.sin(a) * rad, z)))
        rows.append(row)
    for inside in (False, True):
        vs = [[bm.verts.new(p * (0.985 if inside else 1)) for p in row] for row in rows]
        for r in range(up_n):
            for c in range(around):
                q = (vs[r][c], vs[r][c + 1], vs[r + 1][c + 1], vs[r + 1][c])
                f = bm.faces.new(tuple(reversed(q)) if inside else q)
                f.material_index = CLOTH
                for loop, (dc, dr) in zip(f.loops if not inside else reversed(list(f.loops)), ((0, 0), (1, 0), (1, 1), (0, 1))):
                    loop[uv].uv = ((c + dc) / around * 2.2, (r + dr) / up_n * 0.6)
        if detail == 2: break
    # The fire: a ring of stones, a bed of embers, green sticks over it.
    stones = 8 if detail == 0 else 6 if detail == 1 else 0
    for s in range(stones):
        a = 2 * math.pi * s / stones + 0.2
        ring_r = 0.25 + random.uniform(-0.02, 0.02)
        c = Vector((math.cos(a) * ring_r, math.sin(a) * ring_r, 0.025))
        st = bmesh.ops.create_icosphere(bm, subdivisions=1 if detail == 0 else 0, radius=1)['verts']
        sx, sy, sz = random.uniform(0.07, 0.095), random.uniform(0.05, 0.065), random.uniform(0.04, 0.06)
        for v in st:
            v.co = Vector((v.co.x * sx, v.co.y * sy, v.co.z * sz))
            v.co.rotate(__import__('mathutils').Euler((random.uniform(-0.2, 0.2), random.uniform(-0.2, 0.2), a + math.pi / 2 + random.uniform(-0.3, 0.3)))) # the long side along the ring, each tilted
            v.co += c
        for f in {f for v in st for f in v.link_faces}:
            f.material_index = WOOD
            for loop in f.loops: loop[uv].uv = (0.92, 0.95)                # on the picture's grey stone-like patch
    if detail < 2:
        ember = [bm.verts.new(Vector((math.cos(2 * math.pi * k / 12) * 0.17, math.sin(2 * math.pi * k / 12) * 0.17, 0.02 + 0.01 * math.sin(k * 2.7)))) for k in range(12)]
        mid = bm.verts.new(Vector((0, 0, 0.04)))
        for k in range(12):
            f = bm.faces.new((ember[k], ember[(k + 1) % 12], mid))
            f.material_index = WOOD
            for loop in f.loops: loop[uv].uv = (0.95, 0.05)                # the soot-black end of the picture
        for s in range(4 if detail == 0 else 2):
            a = 0.7 * s + 0.3
            p0 = Vector((math.cos(a) * 0.2, math.sin(a) * 0.2, 0.05))
            p1 = Vector((math.cos(a + 2.6) * 0.18, math.sin(a + 2.6) * 0.18, 0.06))
            tube(bm, uv, [p0.lerp(p1, u / 4) + Vector((0, 0, 0.015 * math.sin(math.pi * u / 4))) for u in range(5)], [0.008] * 5, 5 if detail == 0 else 3, 0.55)
    me = bpy.data.meshes.new(name)
    bm.normal_update(); bm.to_mesh(me); bm.free()
    ob = bpy.data.objects.new(name, me)
    bpy.context.collection.objects.link(ob)
    for m in ("pole", "tarp"):
        mat = bpy.data.materials.get(m) or bpy.data.materials.new(m)
        ob.data.materials.append(mat)
    tris = sum(len(p.vertices) - 2 for p in me.polygons)
    print("SMOKER", name, "triangles", tris)
    return ob

objs = [build("smoker_LOD0", 0), build("smoker_LOD1", 1), build("smoker_LOD2", 2)]
# Marks for the game (Drying in its smoke mode): the crossbar's ends, where the fish hang between; the flap, which faces the fire; the embers, where the smoke rises.
marks = []
for tag, at in (("bar_a", pole_at(0, BAR)), ("bar_b", pole_at(1, BAR)), ("front", Vector((0, -0.9, 0.5))), ("embers", Vector((0, 0, 0.06)))):
    e = bpy.data.objects.new(tag, None); e.location = at; bpy.context.collection.objects.link(e); marks.append(e)
for o in objs + marks: o.select_set(True)
bpy.ops.export_scene.fbx(filepath=out, use_selection=True, apply_unit_scale=True, axis_forward='-Z', axis_up='Y', mesh_smooth_type='FACE', add_leaf_bones=False)
print("SMOKER WRITTEN", out)

if look:
    import os
    os.makedirs(look, exist_ok=True)
    for o in objs[1:]: o.hide_render = True
    grey = bpy.data.materials.new("grey"); grey.use_nodes = True
    bsdf = next(n for n in grey.node_tree.nodes if n.type == "BSDF_PRINCIPLED")
    bsdf.inputs["Base Color"].default_value = (0.45, 0.45, 0.45, 1); bsdf.inputs["Roughness"].default_value = 0.8
    for i in range(len(objs[0].data.materials)): objs[0].data.materials[i] = grey
    ground = bpy.data.objects.new("ground", bpy.data.meshes.new("ground"))
    gb = bmesh.new(); bmesh.ops.create_grid(gb, x_segments=1, y_segments=1, size=4); gb.to_mesh(ground.data); gb.free()
    bpy.context.collection.objects.link(ground)
    sun = bpy.data.objects.new("sun", bpy.data.lights.new("sun", 'SUN')); sun.data.energy = 3
    sun.rotation_euler = (math.radians(50), 0, math.radians(30)); bpy.context.collection.objects.link(sun)
    scene = bpy.context.scene
    try: scene.render.engine = 'BLENDER_EEVEE_NEXT'
    except TypeError: scene.render.engine = 'BLENDER_EEVEE'
    scene.world = bpy.data.worlds.new("w"); scene.world.use_nodes = True
    scene.world.node_tree.nodes["Background"].inputs[0].default_value = (0.75, 0.78, 0.8, 1)
    scene.render.resolution_x, scene.render.resolution_y = 900, 900
    cam = bpy.data.objects.new("cam", bpy.data.cameras.new("cam")); bpy.context.collection.objects.link(cam); scene.camera = cam
    cam.data.lens = 35
    def shoot(tag, at, aim):
        cam.location = Vector(at)
        cam.rotation_euler = (Vector(aim) - cam.location).to_track_quat('-Z', 'Y').to_euler()
        scene.render.filepath = os.path.join(look, tag + ".png"); bpy.ops.render.render(write_still=True)
    shoot("front", (0, -3.4, 1.0), (0, 0, 0.8))
    shoot("side", (3.4, 0, 1.0), (0, 0, 0.8))
    shoot("three", (2.2, -2.6, 1.6), (0, 0, 0.75))
    shoot("eye", (0.4, -2.3, 1.65), (0, 0, 0.6))
    shoot("close", (0.25, -1.0, 1.0), (0, 0, 0.6))
    print("SMOKER LOOKED", look)
