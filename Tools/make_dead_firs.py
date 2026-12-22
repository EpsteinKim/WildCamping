"""Blender: the three dead firs that stand drowned or lie in the water, and their bark.
blender --factory-startup -b -P Tools/make_dead_firs.py -- Assets/Art [picture to look at]
The trunks are those of Assets/Art/Trees. The branches are grown here, each from inside what bears it, and once for every level of detail:
picking branches out of the finished fir at random, or thinning the mesh, left twigs hanging in the air."""
import bpy, bmesh, sys, os, math, random
import numpy as np
from mathutils import Matrix, Vector

args = sys.argv[sys.argv.index('--') + 1:]
art = os.path.abspath(args[0]); out = art + '/Places'
scene = bpy.context.scene
for o in list(bpy.data.objects): bpy.data.objects.remove(o)

# ---------------------------------------------------------------- bark that has stood dead for years: grey, bleached, with crusts of lichen
i = bpy.data.images.load(f'{art}/Trees/bark_d.jpg'); w, h = i.size
a = np.array(i.pixels[:], np.float32).reshape(h, w, 4); g = a[..., :3].mean(-1, keepdims=True)
a[..., :3] = (g * .85 + a[..., :3] * .15) * np.array([1.0, .97, .92]) * 2.1 + .1
def cloud(n, seed):
    """Smooth, repeating."""
    k = np.random.default_rng(seed).random((n, n)); y, x = np.meshgrid(np.arange(h) * n / h, np.arange(w) * n / w, indexing='ij')
    r, c = y.astype(int), x.astype(int); f, e = y - r, x - c; f, e = f * f * (3 - 2 * f), e * e * (3 - 2 * e)
    at = lambda u, v: k[(r + u) % n, (c + v) % n]
    return (at(0, 0) * (1 - e) + at(0, 1) * e) * (1 - f) + (at(1, 0) * (1 - e) + at(1, 1) * e) * f
crust = np.clip((cloud(7, 1) * .45 + cloud(23, 2) * .35 + cloud(71, 3) * .2 + (g[..., 0] - g.mean()) * .5 - .57) / .05, 0, 1)[..., None]
a[..., :3] = a[..., :3] * (1 - crust * .75) + np.array([.60, .66, .50]) * (.7 + .6 * cloud(150, 4)[..., None]) * crust * .75
j = bpy.data.images.new('out', w, h); j.pixels.foreach_set(np.clip(a, 0, 1).ravel()); j.file_format = 'JPEG'; j.filepath_raw = f'{out}/deadwood_d.jpg'; j.save(quality=92)

# ---------------------------------------------------------------- branches; z is up
RINGS, SIDES = (8, 5, 3), (6, 4, 3)

def tube(b, uv, path, thick, thin, sides, root):
    """Its own thickness goes into the second UV: Assets/Shaders/Twigs.hlsl keeps it a pixel wide far away. `root`: how thick the branch or twig is where it begins, by which the whole of it is left out farther off. The third UV: where that is, x and z as Unity has them, for it to grow from."""
    around = []; run = 0; wide, base = b.loops.layers.uv['thick'], b.loops.layers.uv['root']; radius = lambda n: thick + (thin - thick) * n / (len(path) - 1)
    for n, p in enumerate(path):
        d = (path[min(n + 1, len(path) - 1)] - path[max(n - 1, 0)]).normalized(); u = d.cross(Vector((.31, .17, .93))).normalized(); v = d.cross(u)
        r = radius(n)
        around.append([b.verts.new(p + (u * math.cos(t) + v * math.sin(t)) * r) for t in (math.tau * s / sides for s in range(sides))])
    for n in range(len(path) - 1):
        long = (path[n + 1] - path[n]).length
        for s in range(sides):
            f = b.faces.new((around[n][s], around[n][(s + 1) % sides], around[n + 1][(s + 1) % sides], around[n + 1][s])); f.smooth = True
            for loop, at in zip(f.loops, ((s, run), (s + 1, run), (s + 1, run + long), (s, run + long))): loop[uv].uv = (at[0] / sides * .25, at[1] * .5)
            for loop, m in zip(f.loops, (n, n, n + 1, n + 1)): loop[wide].uv = (radius(m), root); loop[base].uv = (-path[0].x, -path[0].y)
        run += long
    f = b.faces.new(around[-1]); f.smooth = True
    for loop in f.loops: loop[wide].uv = (thin, root); loop[base].uv = (-path[0].x, -path[0].y)

def along(path, t):
    """A point on the line as it is drawn, not on the curve behind it."""
    n = min(int(t * (len(path) - 1)), len(path) - 2); return path[n].lerp(path[n + 1], t * (len(path) - 1) - n)

def branch(b, uv, level, luck, start, turn, long, whole):
    """Falls away from the trunk and lifts again at its tip, twigs to either side; `whole` is how much of it has not snapped off."""
    out_, side = Vector((math.cos(turn), math.sin(turn), 0)), Vector((-math.sin(turn), math.cos(turn), 0))
    sag, sway, thick = luck.uniform(.25, .5), luck.uniform(-.12, .12), .012 + long * .0095
    way = lambda t: start + out_ * long * t + side * long * sway * math.sin(t * 3) + Vector((0, 0, long * sag * (t * t * .9 - t * .95)))
    path = [way(whole * n / (RINGS[level] - 1)) for n in range(RINGS[level])]
    tube(b, uv, path, thick, thick * max(.22, 1 - whole * .85), SIDES[level], thick)
    count = int(long * whole * 9)
    for n in range(count):
        t = luck.uniform(.0, .06) + .16 + .8 * n / max(1, count); hand = 1 if n % 2 else -1
        reach = luck.uniform(.25, .5) * long * (1.05 - t * whole) * luck.choice((1, 1, .8, .35)); drop, lean = luck.uniform(-.45, .05), luck.uniform(.5, .9)
        finer = [(luck.uniform(.25, .9), luck.choice((-1, 1)), luck.uniform(.25, .5), luck.uniform(-.6, .2)) for _ in range(3)]
        if t > .98 or reach < .05 or level == 2 and (reach < .3 or n % 3): continue
        root = along(path, t); aim = (out_ * lean + side * hand + Vector((0, 0, drop))).normalized()
        twig = [root + aim * reach * s + (out_ * .16 + Vector((0, 0, .07))) * reach * s * s for s in ((0, .5, 1) if level == 0 else (0, 1))]
        tube(b, uv, twig, thick * .42, .0028, 3, thick * .42)
        if level == 0 and reach > .16:
            for u, other, share, fall in finer: tip = along(twig, u); tube(b, uv, [tip, tip + (aim * .8 + out_.lerp(side, .5) * other + Vector((0, 0, fall))).normalized() * reach * share], .0036, .0018, 3, .0036)

def trunk(kind, k, top):
    had = set(bpy.data.objects); bpy.ops.import_scene.fbx(filepath=f'{art}/Trees/fir_{kind}.fbx'); new = sorted((o for o in bpy.data.objects if o not in had and o.type == 'MESH'), key=lambda o: o.name)
    o = new[0]; m = o.data; m.transform(o.matrix_world); b = bmesh.new(); b.from_mesh(m)
    wood = {n for n, x in enumerate(m.materials) if 'trunk' in x.name}; assert wood
    bmesh.ops.delete(b, geom=[f for f in b.faces if f.material_index not in wood], context='FACES')
    bmesh.ops.delete(b, geom=[v for v in b.verts if not v.link_faces or v.co.z > top + .12 * math.sin(v.co.x * 31) + .08 * math.sin(v.co.y * 47)], context='VERTS')
    left = set(b.verts)  # what the cut left standing alone
    while left:
        todo = [left.pop()]; part = list(todo)
        while todo:
            for e in todo.pop().link_edges:
                for v in e.verts:
                    if v in left: left.remove(v); todo.append(v); part.append(v)
        if min(v.co.z for v in part) > top - 1: bmesh.ops.delete(b, geom=part, context='VERTS')
    for v in b.verts: v.co.x += .25 * math.sin(v.co.z * .35 + k * 2)
    for f in b.faces: f.material_index = 0
    m = bpy.data.meshes.new('trunk'); b.to_mesh(m); b.free()
    for x in new: bpy.data.objects.remove(x)
    return m

shown = []
for k, (kind, top) in enumerate((('a', 11.9), ('b', 14), ('c', 9))):
    bark = trunk(kind, k, top); co = np.array([v.co for v in bark.vertices]); high = co[:, 2].max(); levels = []
    def middle(z): near = co[np.abs(co[:, 2] - z) < .35]; return Vector((*((near[:, :2].min(0) + near[:, :2].max(0)) / 2), z))
    for level in range(3):
        o = bpy.data.objects.new(f'dead_fir_{k}_LOD{level}', bark.copy()); o.data.name = o.name; scene.collection.objects.link(o)
        if len(bark.polygons) > (5000, 1800, 500)[level]:
            d = o.modifiers.new('d', 'DECIMATE'); d.ratio = (5000, 1800, 500)[level] / len(bark.polygons); bpy.context.view_layer.objects.active = o; bpy.ops.object.modifier_apply(modifier='d')
        own = bmesh.new(); uv = own.loops.layers.uv.new(o.data.uv_layers[0].name); assert len(o.data.uv_layers) == 1; [own.loops.layers.uv.new(x) for x in ('thick', 'root')]; [o.data.uv_layers.new(name=x, do_init=False).data.foreach_set('uv', [0.0] * 2 * len(o.data.loops)) for x in ('thick', 'root')]; uv = own.loops.layers.uv[0]; luck = random.Random(40 + k); z, turn = 1.1, 0
        while z < high - .35:
            for n in range(luck.choice((3, 4, 4, 5))):
                turn += math.tau / 4.2 + luck.uniform(-.35, .35); at = z + luck.uniform(-.1, .1); share = at / (high + 1.5)
                long = 2.05 * (1 - share) ** .7 * luck.uniform(.7, 1.1) + .15; whole = luck.choice((1, 1, .9, .7, .45, .2)); fate, own_luck = luck.random(), random.Random(luck.random())
                if fate > (.45 if share < .25 else .72) or level == 2 and long * whole < .35: continue
                branch(own, uv, level, own_luck, middle(at), turn, long, whole)
            z += luck.uniform(.3, .48)
        bmesh.ops.recalc_face_normals(own, faces=own.faces[:]); m = bpy.data.meshes.new('branches'); own.to_mesh(m); own.free()
        p = bpy.data.objects.new('branches', m); scene.collection.objects.link(p)
        bpy.ops.object.select_all(action='DESELECT'); p.select_set(True); o.select_set(True); bpy.context.view_layer.objects.active = o; bpy.ops.object.join()
        o.data.materials.clear(); o.data.materials.append(bpy.data.materials.get('deadwood') or bpy.data.materials.new('deadwood')); levels.append(o)
    bpy.ops.object.select_all(action='DESELECT')
    for o in levels: o.select_set(True)
    print('FIRS', k, 'trunk', len(bark.polygons), [sum(len(p.vertices) - 2 for p in o.data.polygons) for o in levels], [round(x, 2) for x in levels[0].dimensions])
    bpy.ops.export_scene.fbx(filepath=f'{out}/dead_fir_{k}.fbx', use_selection=True, object_types={'MESH'}, bake_space_transform=True, apply_scale_options='FBX_SCALE_UNITS', mesh_smooth_type='OFF', add_leaf_bones=False)
    shown.append(levels)

if len(args) > 1:
    m = bpy.data.materials['deadwood']; m.use_nodes = True; t = m.node_tree.nodes.new('ShaderNodeTexImage'); t.image = bpy.data.images.load(f'{out}/deadwood_d.jpg')
    m.node_tree.links.new(t.outputs['Color'], next(x for x in m.node_tree.nodes if x.type == 'BSDF_PRINCIPLED').inputs['Base Color'])
    for k, d in enumerate(shown):
        for level, o in enumerate(d): o.location = (k * 13 + level * 4.2, 0, 0)
    s = bpy.data.objects.new('sun', bpy.data.lights.new('sun', 'SUN')); s.data.energy = 4; s.rotation_euler = (.9, .3, .4); scene.collection.objects.link(s)
    cam = bpy.data.objects.new('cam', bpy.data.cameras.new('cam')); scene.collection.objects.link(cam); scene.camera = cam; cam.data.type = 'ORTHO'; cam.data.ortho_scale = 40; cam.location = (17, -40, 7); cam.rotation_euler = (math.pi / 2, 0, 0)
    scene.world = scene.world or bpy.data.worlds.new('w'); scene.world.use_nodes = True; next(x for x in scene.world.node_tree.nodes if x.type == 'BACKGROUND').inputs[0].default_value = (.5, .6, .7, 1)
    scene.render.engine = 'CYCLES'; scene.cycles.samples = 16; scene.render.resolution_x, scene.render.resolution_y = 1900, 750; scene.render.filepath = os.path.abspath(args[1]); scene.render.image_settings.file_format = 'JPEG'; bpy.ops.render.render(write_still=True)
