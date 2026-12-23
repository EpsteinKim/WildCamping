"""Blender: the cut face of a trout steak for the stew (steak.fbx from make_camplife.py; its caps map the UV circle round the middle onto the oval).
The flesh of a fish lies in four bundles round the backbone, two over it and two under it, each a nest of cone-shaped flakes that are cut across as rings
round its own middle; thin white lines part them, a dark red strip runs at each side along the middle line, and the skin is a thin rim. steak_white_d.jpg is the same cut of a white-fleshed fish; Pot.Tint puts it on for those.
blender --factory-startup -b -P Tools/make_steak.py -- Assets/Art/Camp"""
import bpy, sys, os
import numpy as np

out = os.path.abspath(sys.argv[sys.argv.index('--') + 1:][0])
N = 512
y, x = np.mgrid[0:N, 0:N] / N * 2 - 1  # x across the fish (narrow), y from belly (-1) to back (+1)
r = np.hypot(x, y)
rng = np.random.default_rng(3)
def smooth_noise(scale, seed):
    g = np.random.default_rng(seed).random((scale + 2, scale + 2))
    u = (x + 1) / 2 * scale; v = (y + 1) / 2 * scale
    i, j = u.astype(int), v.astype(int); fu, fv = u - i, v - j
    fu, fv = fu * fu * (3 - 2 * fu), fv * fv * (3 - 2 * fv)
    return (g[j, i] * (1 - fu) + g[j, i + 1] * fu) * (1 - fv) + (g[j + 1, i] * (1 - fu) + g[j + 1, i + 1] * fu) * fv
wob = smooth_noise(6, 1) - 0.5
spine = 0.12  # the backbone sits a little over the middle
side = np.sign(x + 1e-6)
edge = 0.93 + 0.018 * (smooth_noise(14, 4) - 0.5)  # the rim, cut by hand: not a true oval
rim = np.clip((edge - r) / edge, 0, 1)  # 1 at the middle, 0 at the skin
# Four bundles of flesh round the backbone, two over it and two under it. In each the partings between the flakes (myosepta) run as fine,
# uneven W-shaped lines: nested round the bundle's own middle near it, following the skin further out, bent where two bundles meet.
cx = np.where(y > spine, 0.36, 0.34) * side
cy = np.where(y > spine, 0.52, -0.28)
own = np.hypot((x - cx) / 0.62, (y - cy) / 0.78)
u = 0.55 * own + 0.45 * (1 - rim) + 0.04 * (smooth_noise(9, 5) - 0.5) + 0.02 * (smooth_noise(30, 6) - 0.5)
phase = u * (9 + 2 * (smooth_noise(5, 7) - 0.5))
partings = np.clip((np.abs(np.sin(phase * np.pi)) - 0.93) / 0.07, 0, 1) ** 1.5 * (0.45 + 0.55 * smooth_noise(22, 8))
flakes = 0.95 + 0.08 * np.cos(phase * np.pi * 2) * (0.6 + 0.4 * smooth_noise(12, 11))  # each flake shaded across, as a cut cone is
# The belly's hollow at the bottom middle, with the thin flaps standing open round it.
hollow = (y < -0.74) & (np.abs(x) < 0.06 + 0.2 * np.clip((-0.74 - y) / 0.22, 0, 1) ** 1.5)
flap = np.clip((-0.25 - y) / 0.5, 0, 1)  # the flaps are thin: paler, the light shows through
def paint(name, flesh, red, cooked=False):
    meat = np.dstack([np.full(x.shape, c, np.float32) for c in flesh])
    meat *= ((0.93 + 0.1 * (smooth_noise(40, 2) - 0.5)) * flakes)[..., None]
    meat = meat * (1 - 0.25 * flap[..., None]) + np.array([0.96, 0.9, 0.86]) * 0.25 * flap[..., None]
    white = np.array([0.96, 0.9, 0.85])
    meat = meat * (1 - 0.5 * partings[..., None]) + white * 0.5 * partings[..., None]
    # The partings between the bundles: one up and down through the backbone, one across at its height, uneven.
    across = np.exp(-((y - spine - 0.03 * (smooth_noise(8, 9) - 0.5)) / 0.022) ** 2) * (np.abs(x) > 0.09)
    down = np.exp(-((x - 0.02 * (smooth_noise(8, 10) - 0.5)) / 0.02) ** 2) * (y > spine)
    for part in (across, down):
        meat = meat * (1 - 0.6 * part[..., None]) + white * 0.6 * part[..., None]
    # Dark red muscle along the middle line at each side, under the skin.
    dark = np.exp(-((y - spine) / 0.1) ** 2) * np.clip((np.abs(x) - 0.55) / 0.25, 0, 1)
    meat = meat * (1 - 0.7 * dark[..., None]) + np.array(red) * 0.7 * dark[..., None]
    # The backbone: a small pale disc with its ring, the cord over it.
    bone = np.hypot(x / 0.8, y - spine)
    meat = np.where((bone < 0.065)[..., None], np.array([0.9, 0.87, 0.78]) * (0.85 + 0.15 * np.cos(bone * 90))[..., None], meat)
    cord = np.hypot(x, y - spine - 0.1) < 0.022
    meat[cord] = (0.6, 0.45, 0.4)
    if cooked:
        # Cooked: opaque, pale and matt; the flakes part at the rim and show as small pale gaps.
        grey = meat.mean(axis=2, keepdims=True)
        meat = meat * 0.35 + grey * 0.25 + np.array([0.52, 0.47, 0.42]) * 0.5
        gaps = np.clip((partings - 0.3) * 3, 0, 1) * np.clip(1 - rim * 4, 0, 1)
        meat = meat * (1 - 0.5 * gaps[..., None]) + np.array([0.98, 0.95, 0.9]) * 0.5 * gaps[..., None]
    else:
        # The wet rim of a raw cut is darker.
        wet = np.clip(1 - rim * 9, 0, 1)
        meat *= (1 - 0.18 * wet)[..., None]
    meat[hollow] = (0.2, 0.11, 0.1)
    # The skin, dark over the back and silver under the belly.
    skin = np.clip((r - edge + 0.035) / 0.02, 0, 1)[..., None]
    meat = meat * (1 - skin) + np.where(y[..., None] > -0.05, np.array([0.38, 0.39, 0.37]), np.array([0.74, 0.74, 0.72])) * skin  # silver-grey over the back, not black
    img = np.dstack([np.clip(meat, 0, 1), np.ones(x.shape)]).astype(np.float32)
    j = bpy.data.images.new(name, N, N, alpha=True); j.pixels.foreach_set(img.ravel())
    j.file_format = 'JPEG'; j.filepath_raw = f'{out}/{name}'; j.save(quality=92)
    print('STEAK', f'{out}/{name}')

paint('steak_d.jpg', (0.9, 0.55, 0.42), (0.45, 0.2, 0.16))
paint('steak_white_d.jpg', (0.92, 0.89, 0.83), (0.62, 0.46, 0.40))
paint('steak_cooked_d.jpg', (0.9, 0.55, 0.42), (0.45, 0.2, 0.16), True)
paint('steak_white_cooked_d.jpg', (0.92, 0.89, 0.83), (0.62, 0.46, 0.40), True)

# The steak's shape, cut across a trout: an egg-shaped ring, broad at the belly, open below where two thin belly flaps stand round the hollow of
# the belly, 2.2 cm thick, its rim rounded by the skin. Three of them (steak, steak_b, steak_c), each with a LOD at half. The caps map the UV circle
# onto the oval of the cut as the face pictures above are drawn; the side maps onto the rim of that circle. Replaces make_camplife.py's disc.
import math, bmesh
from mathutils import noise, Vector
RX, RY, H = 0.019, 0.030, 0.011  # half width, half height, half thickness (m)

def outline(seed, gap, deep):
    """The cut's outline, counter-clockwise: the outer skin from one belly flap round the back to the other, then up into the hollow and back."""
    pts = []
    n = 44
    for k in range(n + 1):
        t = -math.pi / 2 + gap + (math.tau - 2 * gap) * k / n
        egg = 1 + 0.12 * -math.sin(t)  # broader at the belly
        wob = 1 + 0.05 * noise.noise((math.cos(t) * 1.4, math.sin(t) * 1.4, seed))
        pts.append((RX * math.cos(t) * egg * wob, RY * math.sin(t) * wob))
    # The hollow: from the end of one flap up to near the spine and down to the other, its walls the flaps' thin inner side.
    top = -RY * (1 - deep)
    left, right = pts[-1], pts[0]
    for k in range(1, 8):
        f = k / 8
        x = right[0] * (1 - f) + left[0] * f
        y = right[1] + (top - right[1]) * math.sin(f * math.pi) ** 0.7
        pts.append((x * (0.55 + 0.45 * abs(f - 0.5) * 2), y))
    return pts

def steak(name, seed, gap, deep):
    pts = outline(seed, gap, deep)
    m = len(pts)
    layers = [(-H, 0.0035), (-0.75 * H, 0.0012), (-0.3 * H, 0), (0.3 * H, 0), (0.75 * H, 0.0012), (H, 0.0035)]
    bm = bmesh.new()
    uv = bm.loops.layers.uv.new('UVMap')
    rings = []
    for z, inset in layers:
        ring = []
        for k in range(m):
            a, b, c = Vector(pts[k - 1]), Vector(pts[k]), Vector(pts[(k + 1) % m])
            d = (c - a).normalized(); inward = Vector((-d.y, d.x))
            p = b + inward * inset
            ring.append(bm.verts.new((p.x, z, p.y)))
        rings.append(ring)
    for j in range(len(rings) - 1):
        for k in range(m):
            f = bm.faces.new((rings[j][k], rings[j][(k + 1) % m], rings[j + 1][(k + 1) % m], rings[j + 1][k]))
            for loop, q in zip(f.loops, (k, k + 1, k + 1, k)):
                a = math.atan2(pts[q % m][1] / RY, pts[q % m][0] / RX)
                loop[uv].uv = (0.5 + 0.49 * math.cos(a), 0.5 + 0.49 * math.sin(a))
    caps = [bm.faces.new(list(reversed(rings[0]))), bm.faces.new(rings[-1])]
    bmesh.ops.triangulate(bm, faces=caps, quad_method='BEAUTY', ngon_method='BEAUTY')
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    for f in bm.faces:
        if abs(f.normal.y) > 0.9:
            for loop in f.loops:
                co = loop.vert.co
                loop[uv].uv = (0.5 + 0.455 * co.x / (RX * 1.12), 0.5 + 0.455 * co.z / RY)
    for e in bm.edges: e.smooth = e.calc_face_angle(0) < 0.9
    me = bpy.data.meshes.new(name + '_LOD0'); bm.to_mesh(me); bm.free()
    me.materials.append(bpy.data.materials.get('steak') or bpy.data.materials.new('steak'))
    me.polygons.foreach_set('use_smooth', [True] * len(me.polygons)); me.update()
    o = bpy.data.objects.new(name + '_LOD0', me); bpy.context.scene.collection.objects.link(o)
    lo = o.copy(); lo.data = o.data.copy(); lo.name = lo.data.name = name + '_LOD1'; bpy.context.scene.collection.objects.link(lo)
    d = lo.modifiers.new('d', 'DECIMATE'); d.ratio = 0.5
    bpy.context.view_layer.objects.active = lo; bpy.ops.object.select_all(action='DESELECT'); lo.select_set(True); bpy.ops.object.modifier_apply(modifier='d')
    bpy.ops.object.select_all(action='DESELECT'); o.select_set(True); lo.select_set(True)
    bpy.ops.export_scene.fbx(filepath=f'{out}/{name}.fbx', use_selection=True, object_types={'MESH'}, bake_space_transform=True, apply_scale_options='FBX_SCALE_UNITS', mesh_smooth_type='OFF', add_leaf_bones=False)
    print('STEAK', f'{out}/{name}.fbx', [sum(len(p.vertices) - 2 for p in x.data.polygons) for x in (o, lo)], 'triangles')
    for x in (o, lo): bpy.data.objects.remove(x)

for o in list(bpy.data.objects): bpy.data.objects.remove(o)
steak('steak', 0.4, 0.42, 0.42)
steak('steak_b', 2.1, 0.36, 0.5)
steak('steak_c', 3.7, 0.48, 0.36)
