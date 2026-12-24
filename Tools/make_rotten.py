"""Blender: the rotten piece of wood that worms lie under. It broke, nobody sawed it: the crumbled end of Poly Haven's dead_tree_trunk (CC0), twice, turned against itself.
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
b = bmesh.new(); b.from_mesh(o.data); print('OPEN EDGES', sum(len(e.link_faces) == 1 for e in b.edges)); b.free()
made = distances('rotten', o, (4000, 700, 160))
if 'look' in args:
    m = material('dead_tree_trunk'); m.use_nodes = True; nt = m.node_tree; p = next(n for n in nt.nodes if n.type == 'BSDF_PRINCIPLED'); p.inputs['Roughness'].default_value = .85
    t = nt.nodes.new('ShaderNodeTexImage'); t.image = bpy.data.images.load(f'{kit.out}/dead_tree_trunk_d.jpg'); nt.links.new(t.outputs[0], p.inputs['Base Color'])
    u = nt.nodes.new('ShaderNodeTexImage'); u.image = bpy.data.images.load(f'{kit.out}/dead_tree_trunk_n.jpg'); u.image.colorspace_settings.name = 'Non-Color'; k = nt.nodes.new('ShaderNodeNormalMap'); nt.links.new(u.outputs[0], k.inputs['Color']); nt.links.new(k.outputs[0], p.inputs['Normal'])
    w = scene.world or bpy.data.worlds.new('w'); scene.world = w; w.use_nodes = True; g = next(n for n in w.node_tree.nodes if n.type == 'BACKGROUND'); g.inputs[0].default_value = (.7, .8, 1, 1); g.inputs[1].default_value = 1.2
    s = bpy.data.objects.new('sun', bpy.data.lights.new('sun', 'SUN')); s.data.energy = 4; s.rotation_euler = (.7, .3, .5); scene.collection.objects.link(s)
    c = bpy.data.objects.new('cam', bpy.data.cameras.new('cam')); scene.collection.objects.link(c); scene.camera = c; c.data.lens = 50; c.data.clip_start = .01
    scene.render.engine = 'CYCLES'; scene.cycles.samples = 24; scene.render.resolution_x, scene.render.resolution_y = 640, 480; scene.view_settings.view_transform = 'Standard'
    for i, at in enumerate(((.35, .75, .4), (.35, -.75, .4), (.85, 0, .3), (-.85, .1, .3), (0, .1, .95), (.1, .1, -.95))):
        c.location = at; c.rotation_euler = (-c.location).to_track_quat('-Z', 'Y').to_euler(); scene.render.filepath = f'{args[args.index("look") + 1]}/r{i}.png'; bpy.ops.render.render(write_still=True)
