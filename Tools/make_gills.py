"""Blender: gives the finished fish (Assets/Art/Fish/<name>.fbx, from make_fish.py) a gill cover on each side, bones gill_l and gill_r under the head.
Each bone turns about the fish's up axis at the front of its cover, so the rear edge lifts away from the body. Fish.cs breathes with them.
blender --factory-startup -b -P Tools/make_gills.py -- Assets/Art/Fish [trout minnow char catfish masu lenok mandarin carp crucian smelt taimen]
Runs on the exported fbx, so it can be run again after make_fish.py without the scans."""
import bpy, sys, os
import numpy as np
from mathutils import Vector, bvhtree
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from fish_slits import slit, THROAT, LONG

args = sys.argv[sys.argv.index('--') + 1:]
folder = os.path.abspath(args[0])
# Where the rear edge of the gill cover lies, from the snout, in body lengths (head towards -Y in Blender, one metre long). Read off the painted heads in make_fish.py and the scans.
EDGE = {'trout': .205, 'minnow': .215, 'char': .2, 'catfish': .2, 'masu': .21, 'lenok': .21, 'mandarin': .31, 'carp': .245, 'crucian': .25, 'smelt': .205, 'taimen': .243}

# The edge as it is drawn on the finished head where a bow does not follow it: height and distance from the snout, from below to above.
FLAP = {'mandarin': ((-.074, -.0586, -.047, -.038, -.0225, -.0068, .0045, .018, .035, .055, .070), (.196, .230, .239, .2594, .265, .2775, .293, .308, .312, .303, .290)),
        'char': ((-.027, -.019, -.0045, .0135, .029, .047, .0676), (.160, .183, .1964, .2013, .1975, .185, .1626))}

def ramp(x, a, b): t = np.clip((x - a) / (b - a), 0, 1); return t * t * (3 - 2 * t)

def tuck(o, tree, which, heart):
    """The lining stays under the skin: a point of it outside, or less than 1.5 mm deep, is drawn towards the middle of the head. Below, where the head narrows, its corners stood out like a dark flake."""
    out = 0
    for i in which:
        v = o.data.vertices[int(i)]; q = v.co.copy()
        for step in range(14):
            at, n, _, _ = tree.find_nearest(q)
            if (q - at).dot(n) < -.0015: break
            q = q.lerp(Vector((heart[0], q.y, heart[1])), .1); out += step == 0
        v.co = q
    return out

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

    ys = np.linspace(.08, .32, 25); axis = [np.mean(np.percentile(p[(np.abs(p[:, 1] - c) < .012) & (np.abs(p[:, 0]) > wide * .3), 2], (1, 99))) for c in ys]
    def line(q):
        """The rear edge of the cover: as it is drawn where THROAT says so, else a bow backwards."""
        if name in FLAP: return np.interp(q[2], *FLAP[name])
        if name not in THROAT: return E + .014 * (1 - np.clip((q[2] - mid) / half, -1, 1) ** 2)
        a = np.degrees(np.arctan2(np.abs(q[0]), np.interp(q[1], ys, axis) - q[2])); return np.interp(a, (0, 15, 30, 45, 60, 90), np.interp(THROAT[name], *LONG[name]) if name in LONG else THROAT[name]) - .012 * np.clip((a - 90) / 40, 0, 1.5) ** 2
    bpy.context.view_layer.objects.active = arm; bpy.ops.object.mode_set(mode='EDIT')
    e = arm.data.edit_bones
    for side, n in ((1, 'gill_l'), (-1, 'gill_r')):  # the fish's left is +x
        b = e.new(n); b.head = (side * wide * .8, F, mid); b.tail = (side * wide * .8, E, mid); b.roll = 0; b.parent = e['head']
    bpy.ops.object.mode_set(mode='OBJECT')

    for k, o in enumerate(lods):
        cut = np.zeros(len(o.data.vertices)); deep = cut.copy()
        parted = k < 2 and name != 'catfish'  # a catfish's gill is shut by one soft skin: cut, it had a slit no catfish has
        whole = bvhtree.BVHTree.FromPolygons([v.co.copy() for v in o.data.vertices], [q.vertices[:] for q in o.data.polygons if len(o.data.materials) < 2 or q.material_index == 0])
        if parted:  # the two near models: the cover is parted from the body along its rear edge, the red gills lie under it
            for side in (1, -1):
                def throat(q): t = q.copy(); t[:, 0] *= .72; t[:, 1] = F + .012; return t
                def bulge(way, q, r): t = np.zeros(q.shape); t[:, 0] = -side * (.013 if way > 0 else .005) * np.sin(np.pi * r); return t  # both under the skin, the comb deeper
                old = len(cut); skin = bvhtree.BVHTree.FromPolygons([v.co.copy() for v in o.data.vertices], [q.vertices[:] for q in o.data.polygons]); got = slit(o, lambda q: q[:, 1] - line(q.T), lambda q: (q[:, 0] * side > wide * .3) & (np.abs((q[:, 2] - mid) / half + .08) < .74), (0, 1, 0), throat, bulge, (.938, .28, .06, .10), ((.12, .5), (.3,))[k], crease='NOCREASE' not in os.environ)
                if got is None: cut, deep = (np.r_[q, np.zeros(len(o.data.vertices) - old)] for q in (cut, deep)); continue
                print('TUCKED', name, o.name, tuck(o, skin, np.flatnonzero(got[2] > 0), (0, mid)), 'of', int((got[2] > 0).sum()))
                keep = np.zeros((2, got.shape[1])); keep[:, :old] = cut, deep; keep[:, np.abs(got[1]) > 0] = got[1:, np.abs(got[1]) > 0]; keep[1, got[2] == 1] = 1; cut, deep = keep
        v = coords(o); x, y, z = v.T
        u = (z - mid) / half
        edge = line(v.T)
        g = ramp(y, F, F + .03) * np.where(cut < 0, 1, np.where(cut > 0, 0, 1 - ramp(y, edge - .0005, edge + .0005) if parted else 1 - ramp(y, edge - .004, edge + .005))) * (1 - ramp(np.abs(u + .08), .5, .78)) * ramp(np.abs(x) / wide, .25, .55)
        groups = {gr.index: gr for gr in o.vertex_groups}
        gl, gr_ = o.vertex_groups.new(name='gill_l'), o.vertex_groups.new(name='gill_r')
        skull = o.vertex_groups['head']; [skull.add([int(i)], 1, 'REPLACE') for i in np.flatnonzero(deep > 0) if not len(o.data.vertices[i].groups)]  # the lining is new and hangs on nothing yet
        bare = [q.index for q in o.data.vertices if not len(q.groups)]  # the lining's own points on the lip move as the skin there does
        if bare:
            worn = np.setdiff1d(np.arange(len(v)), bare)
            for i in bare:
                far = np.linalg.norm(v[worn] - v[i], axis=1); k_ = int(far.argmin()); assert far[k_] < 2e-4, (name, i, far[k_])
                for el in list(o.data.vertices[int(worn[k_])].groups): groups[el.group].add([i], el.weight, 'REPLACE')
        for i in np.flatnonzero(g > .002):
            w = float(g[i])
            for el in o.data.vertices[i].groups: groups[el.group].add([int(i)], el.weight * (1 - w), 'REPLACE')
            (gl if x[i] > 0 else gr_).add([int(i)], w, 'REPLACE')
        for q in o.data.vertices:
            full = sum(el.weight for el in q.groups)
            if abs(full - 1) > .001: [groups_[el.group].add([q.index], el.weight / full, 'REPLACE') for groups_ in ({gr.index: gr for gr in o.vertex_groups},) for el in list(q.groups)]
        print('GILL', name, o.name, int((g > .5).sum()), 'of', len(v))
        if parted and 'NOHEM' not in os.environ:  # the cover ends in a soft hem that lies over the body: laid edge to edge the slit gaped at the side like a cut
            for side in (1, -1):
                lip = (cut < 0) & (deep == 0) & (x * side > 0) & (np.abs(y - edge) < .003)
                if lip.sum() < 3: continue
                q = v[lip]; far = ((q[:, None] - q[None]) ** 2).sum(-1); a, b = np.unravel_index(far.argmax(), far.shape)
                ends = np.minimum(np.linalg.norm(v - q[a], axis=1), np.linalg.norm(v - q[b], axis=1)); away = np.sqrt(((v[:, None] - q[None]) ** 2).sum(-1)).min(1); hem = (cut <= 0) & (deep == 0) & (x * side > 0) & (y <= edge + .0004) & (away < .03)
                w = np.where(hem, np.clip(1 - (edge - y) / .022, 0, 1), 0) * ramp(ends, 0, .022) * (1 - ramp(away - (edge - y), .002, .008)); v[:, 1] += w * .0085; v[:, 0] += side * w * .0012  # beyond the ends of the slit the skin goes on: pushed there as well, it folded over, a dark flake on the nape
                for i in np.flatnonzero(w > .05):  # over the body as it bulges behind the head, never in and out of it
                    at = whole.ray_cast(Vector((side * .5, float(v[i, 1]), float(v[i, 2]))), Vector((-side, 0, 0)))[0]
                    if at and abs(at.x) < wide * 1.6: v[i, 0] = side * max(side * v[i, 0], side * at.x + .0014 * w[i])
            o.data.vertices.foreach_set('co', v.astype(np.float32).ravel()); o.data.update()

    bpy.ops.object.select_all(action='DESELECT'); arm.select_set(True)
    for o in lods: o.select_set(True)
    bpy.ops.export_scene.fbx(filepath=f'{folder}/{name}.fbx', use_selection=True, object_types={'MESH', 'ARMATURE'}, apply_scale_options='FBX_SCALE_UNITS', mesh_smooth_type='OFF', add_leaf_bones=False, bake_anim=False, use_armature_deform_only=False)
    print('FISH', name, 'edge', E, 'middle', round(float(mid), 4), 'half', round(float(half), 4), 'wide', round(float(wide), 4))
