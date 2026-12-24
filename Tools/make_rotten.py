"""Blender: the rotten piece of wood that worms lie under. It broke, nobody sawed it: the crumbled end of Poly Haven's dead_tree_trunk (CC0), twice, turned against itself.
Someone has torn it open for what lives in it: on the side that PlacesBuilder turns to the camp the pale heartwood shows, in long splinters. All dark, it was not seen on dark earth from ten metres.
Tools/blender.sh --factory-startup -b -P Tools/make_rotten.py -- Assets/Art/Cover [look <folder>]"""
import sys, os, math
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), 'camp'))
import kit
from kit import *
args = sys.argv[sys.argv.index('--') + 1:]
kit.out = os.path.abspath(args[0]); clean()
HALF = .2   # metres of the trunk's end that are used
bpy.ops.import_scene.fbx(filepath=f'{kit.out}/dead_tree_trunk.fbx')
o = next(o for o in bpy.data.objects if o.name.endswith('LOD0')); w = o.matrix_world.copy(); o.parent = None; o.matrix_world = Matrix(); move(o, w)
for x in list(bpy.data.objects):
    if x is not o: bpy.data.objects.remove(x)
only(o); bpy.ops.mesh.customdata_custom_splitnormals_clear()
o.data.materials.clear(); o.data.materials.append(material('dead_tree_trunk'))
far = max(v.co.x for v in o.data.vertices); b = bmesh.new(); b.from_mesh(o.data)
bmesh.ops.bisect_plane(b, geom=b.verts[:] + b.edges[:] + b.faces[:], plane_co=(far - HALF, 0, 0), plane_no=(1, 0, 0), clear_inner=True)
rim = [v.co for v in b.verts if abs(v.co.x - far + HALF) < 1e-5]; y, z = ((min(c[i] for c in rim) + max(c[i] for c in rim)) / 2 for i in (1, 2))
bmesh.ops.translate(b, verts=b.verts[:], vec=(HALF - far, -y, -z)); b.to_mesh(o.data); b.free()
apply(o, 'MIRROR', merge_threshold=.0008)
# No two ends alike: one is thinner and turned, and the piece is a little bent.
for v in o.data.vertices:
    t = v.co.x / HALF; a, s = .5 * t, 1 - .12 * t; v.co = (v.co.x * (1 + .12 * t), (v.co.y * math.cos(a) - v.co.z * math.sin(a)) * s + .012 * t * t, (v.co.y * math.sin(a) + v.co.z * math.cos(a)) * s)
move(o, Matrix.Rotation(math.pi / 2, 4, 'Z')); o.data.shade_smooth()
AXIS = math.cos(.6), math.sin(.6)
b = bmesh.new(); b.from_mesh(o.data)   # finer where it is torn, or the edge of the wound is a row of teeth
for _ in range(2): bmesh.ops.subdivide_edges(b, edges=[e for e in b.edges if e.calc_length() > .006 and all(-v.co.x * AXIS[0] + v.co.z * AXIS[1] > .02 for v in e.verts)], cuts=1, use_grid_fill=True)
bmesh.ops.triangulate(b, faces=b.faces[:]); b.to_mesh(o.data); b.free()
me = o.data; co = np.array([v.co[:] for v in me.vertices]); wide = np.ptp(co[:, 0]) / 2; mid = (co.max(0) + co.min(0)) / 2; print('WIDE', wide, 'LONG', np.ptp(co[:, 1]))
face = np.array([-math.cos(.6), 0, math.sin(.6)]); across = np.array([math.sin(.6), 0, math.cos(.6)])   # 34 degrees up; Blender's -x is Unity's +x
rel = co - mid; a, t = rel[:, 1], rel @ across
deep = np.array([.40 * wide + .16 * wide * perlin.noise(Vector((x * 6, y / wide * 4, 1))) + .16 * wide * perlin.noise(Vector((x * 9, y / wide * 11, 5))) + .07 * wide * perlin.noise(Vector((x * 16, y / wide * 26, 7))) + 2.2 * wide * max(0, abs(x) / np.ptp(co[:, 1]) * 2 - .5 - .5 * perlin.noise(Vector((3 + (x > 0) * 9, y / wide * 9, 9)))) for x, y in zip(a, t)])
over = rel @ face - deep; torn = over > 0; co[torn] -= face * over[torn, None]; me.vertices.foreach_set('co', co.ravel())
me.materials.append(material('split')); layer = me.uv_layers.active.data
for p in me.polygons:
    if all(torn[i] for i in p.vertices):
        p.material_index = 1
        for l in p.loop_indices: i = me.loops[l].vertex_index; layer[l].uv = (t[i] / .22 + .3, a[i] / .22)
me.update(); print('TORN', sum(p.material_index for p in me.polygons), 'of', len(me.polygons))
b = bmesh.new(); b.from_mesh(o.data); print('OPEN EDGES', sum(len(e.link_faces) == 1 for e in b.edges)); b.free()
made = distances('rotten', o, (5000, 900, 180))
if 'look' in args:
    m = material('dead_tree_trunk'); m.use_nodes = True; nt = m.node_tree; p = next(n for n in nt.nodes if n.type == 'BSDF_PRINCIPLED'); p.inputs['Roughness'].default_value = .85
    t = nt.nodes.new('ShaderNodeTexImage'); t.image = bpy.data.images.load(f'{kit.out}/dead_tree_trunk_d.jpg'); nt.links.new(t.outputs[0], p.inputs['Base Color'])
    u = nt.nodes.new('ShaderNodeTexImage'); u.image = bpy.data.images.load(f'{kit.out}/dead_tree_trunk_n.jpg'); u.image.colorspace_settings.name = 'Non-Color'; k = nt.nodes.new('ShaderNodeNormalMap'); nt.links.new(u.outputs[0], k.inputs['Color']); nt.links.new(k.outputs[0], p.inputs['Normal'])
    q = material('split'); q.use_nodes = True; t = q.node_tree.nodes.new('ShaderNodeTexImage'); t.image = bpy.data.images.load(f'{kit.out}/../Camp/split_d.jpg'); f = next(n for n in q.node_tree.nodes if n.type == 'BSDF_PRINCIPLED'); q.node_tree.links.new(t.outputs[0], f.inputs['Base Color']); f.inputs['Roughness'].default_value = .85
    w = scene.world or bpy.data.worlds.new('w'); scene.world = w; w.use_nodes = True; g = next(n for n in w.node_tree.nodes if n.type == 'BACKGROUND'); g.inputs[0].default_value = (.7, .8, 1, 1); g.inputs[1].default_value = 1.2
    s = bpy.data.objects.new('sun', bpy.data.lights.new('sun', 'SUN')); s.data.energy = 4; s.rotation_euler = (.7, .3, .5); scene.collection.objects.link(s)
    c = bpy.data.objects.new('cam', bpy.data.cameras.new('cam')); scene.collection.objects.link(c); scene.camera = c; c.data.lens = 50; c.data.clip_start = .01
    scene.render.engine = 'CYCLES'; scene.cycles.samples = 24; scene.render.resolution_x, scene.render.resolution_y = 640, 480; scene.view_settings.view_transform = 'Standard'
    for i, at in enumerate(((.35, .75, .4), (.35, -.75, .4), (.85, 0, .3), (-.85, .1, .3), (0, .1, .95), (.1, .1, -.95))):
        c.location = at; c.rotation_euler = (-c.location).to_track_quat('-Z', 'Y').to_euler(); scene.render.filepath = f'{args[args.index("look") + 1]}/r{i}.png'; bpy.ops.render.render(write_still=True)
