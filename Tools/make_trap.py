# A woven willow fish trap (통발) for the brook, from photographs of a Russian morda, an English eel basket and a Welsh eel trap
# (~/Library/Caches/WildCampingWork/fish/photos/trap): a bottle of long rods, 6 mm at the mouth and thinner to the tail, 1 to 2 cm apart at the belly
# and gathered at the tail into a tied bundle whose butts stick out; thin withy rings every 12 cm or so; a thick bound hoop at the mouth and an inner
# funnel of shorter rods to a 6 cm throat, their tips ragged. 55 cm long, 26 cm across the mouth (a small one, for minnows). Pivot at the mouth's foot.
# Blender background: Tools/blender.sh --factory-startup -b -P Tools/make_trap.py -- <out.fbx>
import bpy, bmesh, math, random, sys
from mathutils import Vector

out = sys.argv[sys.argv.index('--') + 1]
bpy.ops.wm.read_factory_settings(use_empty=True)
random.seed(7)

L, R0 = 0.62, 0.11         # length (z, mouth at 0, tail at L), mouth radius
def radius(z):             # a bottle: full past the mouth, belly at a third, gathered at the tail
    t = z / L
    return R0 * (0.92 + 0.25 * math.sin(math.pi * min(1, t / 0.75))) * (1 - 0.88 * max(0, (t - 0.55) / 0.45) ** 1.6)

def tube(bm, path, r0, r1, sides, uv_v):
    """A rod along `path` (points), radius r0 to r1, `sides` round; u along its length, v round it (offset uv_v)."""
    rings = []
    n = len(path)
    for i, p in enumerate(path):
        a = (path[min(i + 1, n - 1)] - path[max(i - 1, 0)]).normalized()
        side = a.cross(Vector((0, 0, 1)) if abs(a.z) < 0.9 else Vector((1, 0, 0))).normalized()
        up = a.cross(side)
        r = r0 + (r1 - r0) * i / (n - 1)
        rings.append([bm.verts.new(p + (side * math.cos(2 * math.pi * k / sides) + up * math.sin(2 * math.pi * k / sides)) * r) for k in range(sides)])
    uv = bm.loops.layers.uv.verify()
    length = 0
    for i in range(n - 1):
        seg = (path[i + 1] - path[i]).length
        for k in range(sides):
            f = bm.faces.new((rings[i][k], rings[i][(k + 1) % sides], rings[i + 1][(k + 1) % sides], rings[i + 1][k]))
            for loop, (du, dv) in zip(f.loops, ((0, 0), (0, 1), (1, 1), (1, 0))):
                loop[uv].uv = ((length + du * seg) * 2.0, uv_v + (k + dv) / sides * 0.06)
        length += seg

def build(name, rods, sides, steps, rings_n):
    bm = bmesh.new()
    # The long rods, a little uneven and bent, twisting slightly round the bottle; their butts out past the tail's tie.
    for j in range(rods):
        a0, wob = 2 * math.pi * j / rods + random.uniform(-0.04, 0.04), random.uniform(0.6, 1.4)
        path = []
        for i in range(steps + 1):
            z = (L + 0.05) * i / steps
            a = a0 + 0.12 * z / L + 0.015 * math.sin(z * 17 * wob + j)
            r = (radius(min(z, L)) if z <= L else radius(L) * 0.6) * (1 + 0.025 * math.sin(z * 23 + j * 1.7))
            path.append(Vector((math.cos(a) * r, math.sin(a) * r, z)))
        tube(bm, path, 0.0032 * random.uniform(0.85, 1.1), 0.0017, sides, j * 0.07)
    # Withy rings binding them, every 12 cm; the mouth hoop thick and bound.
    for k in range(rings_n):
        z = 0.012 + (L - 0.08) * k / (rings_n - 1)
        n = max(10, int(steps * 2.2))
        path = [Vector((math.cos(2 * math.pi * i / n) * (radius(z) + 0.004), math.sin(2 * math.pi * i / n) * (radius(z) + 0.004), z + 0.002 * math.sin(i * 1.3))) for i in range(n + 1)]
        th = 0.007 if k == 0 else 0.0024
        tube(bm, path, th, th, sides, 0.5 + k * 0.05)
    # The funnel inside the mouth, shorter rods to a 6 cm throat, their tips ragged.
    for j in range(rods // 2):
        a = 2 * math.pi * j / (rods // 2)
        tip = 0.17 + random.uniform(-0.015, 0.015)
        path = [Vector((math.cos(a) * radius(0) * (1 - 0.77 * t) ** 1, math.sin(a) * radius(0) * (1 - 0.77 * t), tip * t)) for t in [i / max(3, steps // 3) for i in range(max(3, steps // 3) + 1)]]
        tube(bm, path, 0.0024, 0.0014, sides, 0.8 + j * 0.03)
    # The tie round the gathered tail.
    n = 12
    path = [Vector((math.cos(2 * math.pi * i / n) * (radius(L) + 0.006), math.sin(2 * math.pi * i / n) * (radius(L) + 0.006), L - 0.01 + 0.004 * i / n)) for i in range(n + 1)]
    tube(bm, path, 0.003, 0.003, sides, 0.95)
    me = bpy.data.meshes.new(name)
    bm.to_mesh(me); bm.free()
    for p in me.polygons: p.use_smooth = True
    ob = bpy.data.objects.new(name, me)
    bpy.context.collection.objects.link(ob)
    # Lying on its side, mouth downstream: z along the ground (Unity forward), the mouth's foot at the origin.
    ob.rotation_euler = (math.radians(90), 0, 0) # length along Blender -y, which is Unity forward
    ob.location = (0, 0, 0)
    return ob, len(me.polygons) * 2

mat = bpy.data.materials.new("trap_willow")
objs = []
for name, rods, sides, steps, rings in (("trap_LOD0", 58, 3, 12, 5), ("trap_LOD1", 40, 3, 7, 4), ("trap_LOD2", 24, 3, 4, 3)): # 1 to 2 cm apart at the belly, as in the photographs (22 left gaps of 4 cm)
    ob, tris = build(name, rods, sides, steps, rings)
    ob.data.materials.append(mat)
    objs.append(ob)
    print("TRAP", name, "triangles about", tris)
for ob in objs: ob.select_set(True)
bpy.ops.object.transform_apply(location=False, rotation=True, scale=True)
# The pivot at the mouth's foot: raise so the lowest point of the mouth hoop sits at 0.
low = min((ob.matrix_world @ v.co).z for v in objs[0].data.vertices)
for ob in objs: ob.location.z -= low
bpy.ops.export_scene.fbx(filepath=out, use_selection=True, apply_scale_options='FBX_SCALE_ALL', axis_forward='-Z', axis_up='Y', mesh_smooth_type='FACE', bake_anim=False, add_leaf_bones=False)
print("TRAP WRITTEN", out)
