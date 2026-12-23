"""Blender: gives the finished fish (Assets/Art/Fish/<name>.fbx, from make_fish.py) a gill cover on each side, bones gill_l and gill_r under the head.
Each bone turns about the fish's up axis at the front of its cover, so the rear edge lifts away from the body. Fish.cs breathes with them.
blender --factory-startup -b -P Tools/make_gills.py -- Assets/Art/Fish [trout minnow char catfish masu lenok mandarin carp crucian smelt taimen]
Runs on the exported fbx, so it can be run again after make_fish.py without the scans."""
import bpy, sys, os
import numpy as np

args = sys.argv[sys.argv.index('--') + 1:]
folder = os.path.abspath(args[0])
# Where the rear edge of the gill cover lies, from the snout, in body lengths (head towards -Y in Blender, one metre long). Read off the painted heads in make_fish.py and the scans.
EDGE = {'trout': .205, 'minnow': .215, 'char': .21, 'catfish': .2, 'masu': .21, 'lenok': .21, 'mandarin': .31, 'carp': .245, 'crucian': .25, 'smelt': .205, 'taimen': .243}

def ramp(x, a, b): t = np.clip((x - a) / (b - a), 0, 1); return t * t * (3 - 2 * t)

def coords(o):
    a = np.empty(len(o.data.vertices) * 3, np.float32); o.data.vertices.foreach_get('co', a); return a.reshape(-1, 3)

for name in args[1:] or EDGE:
    for o in list(bpy.data.objects): bpy.data.objects.remove(o)
    bpy.ops.import_scene.fbx(filepath=f'{folder}/{name}.fbx')
    arm = next(o for o in bpy.data.objects if o.type == 'ARMATURE')
    lods = sorted((o for o in bpy.data.objects if o.type == 'MESH'), key=lambda o: -len(o.data.vertices))
    if 'gill_l' in arm.data.bones: print('GILLS already in', name); continue
    p = coords(lods[0]); E = EDGE[name]; F = E - .08
    # The head's middle and its size around the cover, from the body without its fins.
    near = np.abs(p[:, 1] - (F + E) / 2) < .03
    lo, hi = np.percentile(p[near, 2], (4, 96)); mid, half = (lo + hi) / 2, (hi - lo) / 2; wide = np.percentile(np.abs(p[near, 0]), 97)

    bpy.context.view_layer.objects.active = arm; bpy.ops.object.mode_set(mode='EDIT')
    e = arm.data.edit_bones
    for side, n in ((1, 'gill_l'), (-1, 'gill_r')):  # the fish's left is +x
        b = e.new(n); b.head = (side * wide * .8, F, mid); b.tail = (side * wide * .8, E, mid); b.roll = 0; b.parent = e['head']
    bpy.ops.object.mode_set(mode='OBJECT')

    for o in lods:
        v = coords(o); x, y, z = v.T
        u = (z - mid) / half
        edge = E + .014 * (1 - np.clip(u, -1, 1) ** 2)  # the rear edge bows backwards
        g = ramp(y, F, F + .03) * (1 - ramp(y, edge - .004, edge + .005)) * (1 - ramp(np.abs(u + .08), .5, .78)) * ramp(np.abs(x) / wide, .25, .55)
        groups = {gr.index: gr for gr in o.vertex_groups}
        gl, gr_ = o.vertex_groups.new(name='gill_l'), o.vertex_groups.new(name='gill_r')
        for i in np.flatnonzero(g > .002):
            w = float(g[i])
            for el in o.data.vertices[i].groups: groups[el.group].add([int(i)], el.weight * (1 - w), 'REPLACE')
            (gl if x[i] > 0 else gr_).add([int(i)], w, 'REPLACE')
        print('GILL', name, o.name, int((g > .5).sum()), 'of', len(v))

    bpy.ops.object.select_all(action='DESELECT'); arm.select_set(True)
    for o in lods: o.select_set(True)
    bpy.ops.export_scene.fbx(filepath=f'{folder}/{name}.fbx', use_selection=True, object_types={'MESH', 'ARMATURE'}, apply_scale_options='FBX_SCALE_UNITS', mesh_smooth_type='OFF', add_leaf_bones=False, bake_anim=False, use_armature_deform_only=False)
    print('FISH', name, 'edge', E, 'middle', round(float(mid), 4), 'half', round(float(half), 4), 'wide', round(float(wide), 4))
