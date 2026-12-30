# A woven willow fish trap (통발) for the brook, from photographs of a Russian morda (CC0), an English eel basket (PD) and a Welsh eel trap
# (CC BY 2.0), kept in ~/Library/Caches/WildCampingWork/fish/photos/trap, and a film of one set in a stream (uUMmAZvf4a0, kept there as film/):
# - long rods lying nearly side by side, the gaps narrower than a rod: a skin of rods with dark slits, not a cage; 6 to 8 mm, uneven in
#   thickness, line and colour (u of the picture);
# - five bands of paired withies bound round them, standing out;
# - a thick plaited rim at the mouth; inside it a funnel of the same rods to a throat of 6 cm, dark within;
# - the tail long, drawn in over the last third and tied with cord, the rod ends sticking out unevenly past the tie.
# 70 cm long, 24 cm across. Lying on its side, mouth at the origin's foot, length along Unity forward. LOD2 closes the gaps (a shell).
# Blender background: Tools/blender.sh --factory-startup -b -P Tools/make_trap.py -- <out.fbx>
import bpy, bmesh, math, random, sys
from mathutils import Vector

out = sys.argv[sys.argv.index('--') + 1]
bpy.ops.wm.read_factory_settings(use_empty=True)

L, R0 = 0.70, 0.12
def radius(z):
    t = max(0.0, min(1.0, z / L))
    full = R0 * (0.94 + 0.08 * math.sin(math.pi * min(1, t / 0.6)))
    drawn = max(0, (t - 0.62) / 0.38)                  # drawn in over the last third
    return full * (1 - 0.86 * (drawn ** 1.3))

def tube(bm, uv, path, r0, r1, sides, u0, v0):
    rings, n = [], len(path)
    for i, p in enumerate(path):
        a = (path[min(i + 1, n - 1)] - path[max(i - 1, 0)]).normalized()
        ref = Vector((0, 0, 1)) if abs(a.z) < 0.9 else Vector((1, 0, 0))
        side = a.cross(ref).normalized(); up = a.cross(side)
        r = r0 + (r1 - r0) * i / max(1, n - 1)
        rings.append([bm.verts.new(p + (side * math.cos(2 * math.pi * k / sides + 0.4) + up * math.sin(2 * math.pi * k / sides + 0.4)) * r) for k in range(sides)])
    length = 0.0
    for i in range(n - 1):
        seg = (path[i + 1] - path[i]).length
        for k in range(sides):
            f = bm.faces.new((rings[i][k], rings[i][(k + 1) % sides], rings[i + 1][(k + 1) % sides], rings[i + 1][k]))
            for loop, (du, dv) in zip(f.loops, ((0, 0), (0, 1), (1, 1), (1, 0))):
                loop[uv].uv = (0.05 + 0.5 * u0 + (length + du * seg) * 0.6, 0.05 + v0 + (k + dv) / sides * 0.07) # on the even bark of the stick's picture (its lower half): no burnt or cut end
        length += seg

def ring(z, r, n, wob=0.0, phase=0.0):
    return [Vector((math.cos(2 * math.pi * i / n) * (r + wob * math.sin(5 * 2 * math.pi * i / n + phase)), math.sin(2 * math.pi * i / n) * (r + wob * math.sin(5 * 2 * math.pi * i / n + phase)), z)) for i in range(n + 1)]

def build(name, rods, steps, bands, paired, rim_strands, funnel, seed, wide=1.0):
    random.seed(seed)
    bm = bmesh.new(); uv = bm.loops.layers.uv.verify()
    for j in range(rods):
        a0 = 2 * math.pi * (j + random.uniform(-0.2, 0.2)) / rods
        th = 0.0034 * random.uniform(0.85, 1.15)
        past = random.uniform(0.015, 0.06)            # the end past the tie
        wob, ph = random.uniform(0.5, 1.5), random.uniform(0, 6.3)
        path = []
        for i in range(steps + 1):
            z = (L + past) * i / steps
            a = a0 + 0.06 * z / L + 0.006 * math.sin(z * 11 * wob + ph)
            r = (radius(z) if z <= L else radius(L) * (1 - 0.4 * (z - L) / past)) + 0.0025 * math.sin(z * 9 + ph)
            path.append(Vector((math.cos(a) * r, math.sin(a) * r, z)))
        tube(bm, uv, path, th * wide, th * 0.6 * wide, 3, random.uniform(0, 0.8), (j % 7) * 0.045) # varied by rod, not along it
    for k in range(bands):
        z = 0.06 + (L * 0.86 - 0.06) * k / max(1, bands - 1)
        for p in range(paired):
            zz = z + (p - 0.5) * 0.008 * (paired - 1)
            tube(bm, uv, ring(zz, radius(zz) + 0.0034 * wide + 0.0012, 40, 0.0006, k + p), 0.0026, 0.0026, 3, 0.3 * k, 0.30) # pressed in on the rods all round
    for s in range(rim_strands):                      # the plaited rim: strands twisting round each other about the hoop
        n = 72
        path = []
        for i in range(n + 1):
            a = 2 * math.pi * i / n; tw = 3 * 2 * math.pi * i / n * 6 + s * 2 * math.pi / max(1, rim_strands)
            r = radius(0) + 0.006 + 0.0045 * math.cos(tw); z = 0.006 + 0.0045 * math.sin(tw)
            path.append(Vector((math.cos(a) * r, math.sin(a) * r, z)))
        tube(bm, uv, path, 0.0042, 0.0042, 3, 0.2 * s, 0.33)
    for j in range(funnel):                           # the funnel inside, of the same rods
        a = 2 * math.pi * j / funnel
        path = []
        for i in range(6):
            t = i / 5
            r = radius(0) * (1 - 0.75 * t); z = 0.22 * t * (1 + random.uniform(-0.05, 0.05) * t)
            path.append(Vector((math.cos(a) * r, math.sin(a) * r, z)))
        tube(bm, uv, path, 0.003 * wide, 0.0018 * wide, 3, 0.1 * j, 0.2)
    # The cord round the tail, three turns.
    path = [Vector((math.cos(6 * math.pi * i / 36) * (radius(L - 0.01) + 0.004), math.sin(6 * math.pi * i / 36) * (radius(L - 0.01) + 0.004), L - 0.02 + 0.012 * i / 36)) for i in range(37)]
    tube(bm, uv, path, 0.0022, 0.0022, 3, 0.0, 0.36)
    lining(bm, uv)
    return finish(bm, name)

def lining(bm, uv):
    # A thin dark lining just inside the rods, body and funnel: between the rods one sees shadow, not the far side. The funnel's throat stays
    # open (6 cm), and so does the mouth. On one dark, even patch of the picture.
    def cone(r_of, z0, z1, n, m, open_end):
        rows = [[bm.verts.new(Vector((math.cos(2 * math.pi * i / n) * r_of(z0 + (z1 - z0) * k / m), math.sin(2 * math.pi * i / n) * r_of(z0 + (z1 - z0) * k / m), z0 + (z1 - z0) * k / m))) for i in range(n)] for k in range(m + 1)]
        for k in range(m):
            for i in range(n):
                f = bm.faces.new((rows[k][i], rows[k][(i + 1) % n], rows[k + 1][(i + 1) % n], rows[k + 1][i]))
                for loop, (du, dv) in zip(f.loops, ((0, 0), (0, 1), (1, 1), (1, 0))): loop[uv].uv = (0.08 + 0.01 * du, 0.74 + 0.01 * dv)
    cone(lambda z: radius(z) - 0.004, 0.012, L - 0.015, 14, 7, False)
    cone(lambda z: radius(0) * (1 - 0.75 * z / 0.22) - 0.004, 0.01, 0.22, 12, 2, True)


def shell(name):
    bm = bmesh.new(); uv = bm.loops.layers.uv.verify()
    n, m = 16, 7
    rows = [[bm.verts.new(Vector((math.cos(2 * math.pi * i / n) * radius(L * k / m), math.sin(2 * math.pi * i / n) * radius(L * k / m), L * k / m))) for i in range(n)] for k in range(m + 1)]
    for k in range(m):
        for i in range(n):
            f = bm.faces.new((rows[k][i], rows[k][(i + 1) % n], rows[k + 1][(i + 1) % n], rows[k + 1][i]))
            for loop, (du, dv) in zip(f.loops, ((0, 0), (0, 1), (1, 1), (1, 0))):
                loop[uv].uv = (0.05 + (k + du) / m * 0.9, 0.05 + ((i % (n // 3) + dv) / (n // 3)) * 0.4) # the even bark, as the rods, three times round
    return finish(bm, name)

def finish(bm, name):
    me = bpy.data.meshes.new(name); bm.to_mesh(me); bm.free()
    for p in me.polygons: p.use_smooth = True
    ob = bpy.data.objects.new(name, me); bpy.context.collection.objects.link(ob)
    ob.rotation_euler = (math.radians(90), 0, 0)      # length along Blender -y: Unity forward
    return ob

mat = bpy.data.materials.new("trap_willow")
objs = [build("trap_LOD0", 74, 10, 5, 2, 3, 30, 7), build("trap_LOD1", 40, 5, 5, 1, 1, 12, 7, 1.7), shell("trap_LOD2")] # LOD1: fewer, wider rods over the same lining
for ob in objs:
    ob.data.materials.append(mat); ob.select_set(True)
    print("TRAP", ob.name, "triangles", sum(len(p.vertices) - 2 for p in ob.data.polygons))
bpy.ops.object.transform_apply(location=False, rotation=True, scale=True)
low = min((objs[0].matrix_world @ v.co).z for v in objs[0].data.vertices)
for ob in objs: ob.location.z -= low
bpy.ops.export_scene.fbx(filepath=out, use_selection=True, apply_scale_options='FBX_SCALE_ALL', axis_forward='-Z', axis_up='Y', mesh_smooth_type='FACE', bake_anim=False, add_leaf_bones=False)
print("TRAP WRITTEN", out)
