"""Blender: the fish whittled by the fire that stands on the bench (Workbench): woodfish.fbx and woodfish_d.jpg, _n.jpg, _m.png.
Tools/blender.sh --factory-startup -b -P Tools/make_woodfish.py -- Assets/Art/Fish/masu.fbx Assets/Art/Camp/Resources [look <folder>] [grey]
From our own masu (a CC0 scan, CREDITS.md), as thick as wood must be: its fins are cut out by their picture and made 3 mm strong, all is one piece, smoothed, and then cut flat stroke by stroke.
After photographs of carved fish decoys (Smithsonian American Art Museum, 1999.67). What makes them look real: a stout body with hardly a neck before the tail; fins as thick little boards with square edges;
the gill one deep curved cut, the eye a drilled hole; long flat strokes that run with the grain and meet in low ridges; grain along the body, closed in ovals on the flanks, dark where the oil went into the ends.
Blender's axes: z up, the nose at -y; 16 cm long, standing on its fins and belly at z = 0."""
import sys, os
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), 'camp'))
import kit
from kit import *
args = sys.argv[sys.argv.index('--') + 1:]; source = os.path.abspath(args[0]); kit.out = os.path.abspath(args[1]); grey = 'grey' in args
LONG, N, COUNT = .16, 1024, (1900, 700)
clean(); bpy.ops.import_scene.fbx(filepath=source)
o = next(q for q in bpy.data.objects if q.name.endswith('LOD0')); m = o.data; uv = np.array([tuple(q.uv) for q in m.uv_layers[0].data]); at = np.array([tuple(o.matrix_world @ v.co) for v in m.vertices]) * LONG
fins = [k for k, q in enumerate(m.materials) if 'fin' in q.name]; alpha = picture(source[:-4] + '_f.png')[..., 3]
def part(name, pick):
    F = [p for p in m.polygons if (p.material_index in fins) == pick]; return mesh(name, at, [p.vertices[:] for p in F], [uv[i] for p in F for i in p.loop_indices], ['x'])
def remesh(q, size): q.data.remesh_voxel_size = size; q.data.remesh_voxel_adaptivity = 0; only(q); bpy.ops.object.voxel_remesh(); return q
def loose(q):
    b = bmesh.new(); b.from_mesh(q.data); bmesh.ops.delete(b, geom=[v for v in b.verts if not v.link_faces], context='VERTS'); bmesh.ops.remove_doubles(b, verts=b.verts, dist=1e-6); b.to_mesh(q.data); b.free(); return q
body = loose(part('body', False)); b = bmesh.new(); b.from_mesh(body.data); bmesh.ops.holes_fill(b, edges=[e for e in b.edges if len(e.link_faces) == 1], sides=0); b.to_mesh(body.data); b.free()
# the fins: what their picture shows of them, as boards
fin = part('fins', True); b = bmesh.new(); b.from_mesh(fin.data); lay = b.loops.layers.uv.active
while (long_ := [e for e in b.edges if e.calc_length() > .0011]) and len(b.faces) < 200000: bmesh.ops.subdivide_edges(b, edges=long_, cuts=1); bmesh.ops.triangulate(b, faces=[f for f in b.faces if len(f.verts) > 3])
gone = [f for f in b.faces if sample(alpha, *np.mean([l[lay].uv[:] for l in f.loops], 0)) < .5]; bmesh.ops.delete(b, geom=gone, context='FACES'); bmesh.ops.remove_doubles(b, verts=b.verts, dist=1e-6)
P = np.array([v.co[:] for v in b.verts if v.link_faces]); print('FINS', len(b.faces), P.min(0), P.max(0), flush=True); b.to_mesh(fin.data); b.free()
# a board: each point of the fin a small ball, all of them one body in the voxels
apply(fin, 'SOLIDIFY', thickness=.0026, offset=0, use_even_offset=False)
fish = remesh(join('fish', [remesh(body, .0006), remesh(fin, .0006)]), .00045)
apply(fish, 'SMOOTH', factor=.5, iterations=22)

# ---------------------------------------------------------------- the knife
M = fish.data; V = np.array([v.co[:] for v in M.vertices]); rng = np.random.default_rng(8)
def normals(): M.vertices.foreach_set('co', V.ravel()); M.update(); return np.array([v.normal[:] for v in M.vertices])
n = normals()
from mathutils.kdtree import KDTree
tree = KDTree(len(P)); [tree.insert(q, i) for i, q in enumerate(P)]; tree.balance(); free = np.array([tree.find(q)[2] for q in V]) > .0024   # the fins are pared by themselves, thin and even
V0 = V.copy()   # each stroke is measured from the wood as it was, or one on another dug pits
off = np.zeros(len(V))
for k in range(420):   # long flat strokes with the grain: what stands over the plane of the blade goes
    at_, long_, wide, deep = V0[rng.integers(len(V))], rng.uniform(.011, .021), rng.uniform(.0035, .0055), rng.uniform(.0002, .0005)
    d = V - at_; near = free & (np.abs(d[:, 1]) < long_) & (np.hypot(d[:, 0], d[:, 2]) < .011); w = n[near & (np.linalg.norm(d, axis=1) < .0045)]
    if not len(w): continue
    way = w.mean(0)
    if np.linalg.norm(way) < .8: continue   # an edge of a fin
    way /= np.linalg.norm(way); side = np.cross(way, (0, 1, 0))
    if np.linalg.norm(side) < .3: continue
    side /= np.linalg.norm(side); q = (d[:, 1] / long_) ** 2 + (d @ side / wide) ** 2; on = near & (n @ way > .55) & (q < 1); take = np.minimum(np.maximum(0, d[on] @ way + deep), .0006 - off[on]) * ease(1, .7, q[on]); off[on] += take; V[on] -= take[:, None] * way
def groove(far, width, deep, where): V[:] = V - n * (deep * np.clip(1 - far / width, 0, 1) * where)[:, None]
n = normals(); y, z = V[:, 1], V[:, 2]; flank = ease(.35, .6, np.abs(n[:, 0]))
a = np.arctan2(z - .0012, y - .0165); groove(np.abs(np.hypot(y - .0165, z - .0012) - .0162), .0011, .0013, ease(1.25, 1.0, np.abs(a)) * flank)   # the gill
groove(np.maximum(0, np.hypot(y - .0112, z - .0040) - .0008), .0008, .0019, flank)   # the eye, drilled with the point
groove(np.abs(z - .0008 + .22 * y), .0009, .0011, ease(.0145, .012, y))   # the mouth
for q in np.linspace(-.62, .62, 7): groove(np.abs((z - .0005) - math.tan(q) * (y - .127)), .0007, .00045, ease(.139, .143, y) * flank)   # rays scored into the tail
normals(); high = fish
low = thinned(high, 'low', COUNT[0] - 420); z0 = V[:, 2].min()

# a peg under the belly and a slice of a branch, bark on
R, H, PEG = .023, .015, (.0005, .058); deck = -.030 - H
def disc():
    K = 26; rim = R * (1 + .035 * np.sin(np.arange(K) / K * TAU * 2 + 1) + .012 * np.sin(np.arange(K) / K * TAU * 5)); P, F = [], []
    for h, k in ((0, .985), (.0008, 1), (H - .0009, 1), (H, .965)): P += [(PEG[0] + rim[i] * k * math.cos(i / K * TAU) * 1.0, PEG[1] + rim[i] * k * math.sin(i / K * TAU) * 1.0, deck + h + (.0012 * math.cos(i / K * TAU) if h > .01 else 0)) for i in range(K)]
    for j in range(3): F += [(j * K + i, j * K + (i + 1) % K, (j + 1) * K + (i + 1) % K, (j + 1) * K + i) for i in range(K)]
    F += [tuple(range(K - 1, -1, -1)), tuple(range(3 * K, 4 * K))]; return mesh('disc', P, F, [(0, 0)] * sum(map(len, F)), ['x'], sharp=40)
peg = tube([(PEG[0], PEG[1], deck + H - .003), (PEG[0] + .0006, PEG[1] + .0004, -.021), (PEG[0], PEG[1], -.008)], [.0030, .0028, .0026], 9, 'x', caps=False)
base = join('base', [disc(), peg])
hi2 = copy(base, 'hi2'); apply(hi2, 'BEVEL', width=.0006, segments=2, limit_method='ANGLE')
one = join('high', [copy(high), hi2]); high.hide_render = True
low = join('low', [low, copy(base)]); base.hide_render = True
b = bmesh.new(); b.from_mesh(low.data); bmesh.ops.triangulate(b, faces=b.faces); bmesh.ops.dissolve_degenerate(b, dist=1e-5, edges=b.edges); bmesh.ops.triangulate(b, faces=b.faces); b.to_mesh(low.data); b.free()
for q in (one, low): q.data.materials.clear(); q.data.materials.append(material('woodfish'))
for q in low.data.polygons: q.use_smooth = True; q.material_index = 0
low.data.set_sharp_from_angle(angle=math.radians(180))
while len(low.data.uv_layers) > 1: low.data.uv_layers.remove(low.data.uv_layers[-1])
only(low); bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT'); bpy.ops.uv.smart_project(angle_limit=math.radians(62), island_margin=.006); bpy.ops.object.mode_set(mode='OBJECT')
print('LOW', tris(low), 'HIGH', tris(one), flush=True)
if not grey:
    made = bake(low, one, 'woodfish', N, .0022)
    def also(kind, space='OBJECT'):
        i = bpy.data.images.new(kind + '_', N, N, float_buffer=True); i.colorspace_settings.name = 'Non-Color'; m = material('bake_also'); m.use_nodes = True; node = m.node_tree.nodes.new('ShaderNodeTexImage'); node.image = i; m.node_tree.nodes.active = node
        was = low.data.materials[0]; low.data.materials[0] = m; only(low, one); low.select_set(True); bpy.context.view_layer.objects.active = low
        bpy.ops.object.bake(type=kind, use_selected_to_active=True, cage_extrusion=.0022, max_ray_distance=.0055, margin=12, normal_space=space); a = np.empty(N * N * 4, np.float32); i.pixels.foreach_get(a); low.data.materials[0] = was; return a.reshape(N, N, 4)[..., :3].astype(float)
    for q in (high, base, body, fin):
        try: q.hide_render = True
        except ReferenceError: pass
    scene.cycles.samples = 1; P = also('POSITION'); W = also('NORMAL') * 2 - 1; X, Y, Z = P[..., 0], P[..., 1], P[..., 2]
    rng = np.random.default_rng(21); G = lambda *r: noise(rng, (512, 512), *r); warp, streak, fine = G(60, 60), G(3, 60), G(1.2, 26)
    # solid wood: rings about a pith under the belly, drawn along the fish; where the flank leaves a ring it closes in an oval
    A = np.arctan2(X + .012, Z + .034); far = np.hypot(X + .012, Z + .034) + .0011 * sample(warp, A * .5, Y / .22) + .00025 * sample(streak, Y / .16, A * 1.2); ring = np.mod(far / .0016 + .5 * np.sin(far * 700), 1); late = ease(.35, .93, ring) * ease(1, .95, ring)
    thread = sample(fine, Y / .07, (X * .6 + Z) / .03) ; shade = 1 - .19 * late + .055 * thread + .05 * sample(streak, Y / .13, (Z - X) / .05)
    ends = ease(.45, .9, np.abs(W[..., 1])); wood = np.array((.43, .255, .112)) * shade[..., None]; wood = mix(wood, wood * (.62, .55, .45), ends * .75)   # the oil goes deep where the threads are cut across
    ao = made['AO'][..., 0]; wood = mix(wood, wood * (.45, .38, .32), ease(.75, .35, ao) * .8)   # and stays in the cuts
    # the slice: rings from its own middle, and the bark of our branch (branch_d.jpg)
    foot = Z < -.0275 ; dx, dy = X - PEG[0], Y - PEG[1]; r = np.hypot(dx, dy); an = np.arctan2(dy, dx); q = r * (1 + .05 * np.sin(2 * an + 1)) + .0004 * sample(warp, an / TAU, r / .03); ring = np.mod(q / (.0017 + .00025 * np.sin(q * 900)), 1); check = ease(.00032, .00012, np.abs(r * np.sin(an - 2.2 - 3 * r))) * (np.cos(an - 2.2) > 0) * ease(.0205, .017, r)
    cut = np.array((.36, .235, .125)) * (1 - .20 * ease(.4, .95, ring) * ease(1, .95, ring) + .05 * sample(fine, X / .02, Y / .02) - .25 * ease(.004, 0, q) - .7 * check)[..., None]; bark = linear(sample(picture(kit.out + '/branch_d.jpg' if os.path.exists(kit.out + '/branch_d.jpg') else os.path.join(os.path.dirname(source), "../Camp/branch_d.jpg"))[..., :3], an / TAU, Z / .14)) * .8; bark = mix(bark, (.085, .060, .042), .55 + 0 * Z)
    skin = ease(R - .0022, R - .0013, r + .0003 * sample(warp, an / TAU * 3, Z / .02)); rim = np.maximum(skin, ease(.7, .3, np.abs(W[..., 2]))) * (r > R * .7); wood = np.where(foot[..., None], mix(cut, bark, rim), wood)
    wood = np.where((r < .0045)[..., None] & (Z < -.018)[..., None] & ~(foot & (np.abs(W[..., 2]) > .7))[..., None], np.array((.33, .21, .11)) * (1 + .08 * sample(fine, Z / .03, an / 3))[..., None], wood)
    rough = noise(rng, (N, N), 3, 3); smooth = np.clip(.50 + .05 * rough + .05 * thread - .10 * late - .12 * ends, .15, .6); smooth = np.where(foot, .2 + .03 * rough, smooth)
    relief = bumps(np.where(foot, 0, .004 * thread - .002 * late), (.3, .3)); wood = np.where((np.abs(P).sum(-1) < 1e-9)[..., None], np.array((.38, .24, .125)), wood)
    save('woodfish_d.jpg', srgb(wood)); save('woodfish_n.jpg', over(made['NORMAL'], relief)); save('woodfish_m.png', mask(np.clip(ao, 0, 1), smooth))
    # as Unity gets it: the foot at z = 0, the middle of the slice at the origin
    move(low, Matrix.Translation((-PEG[0], -PEG[1], -deck))); far_ = thinned(low, 'far', COUNT[1]); export('woodfish', [low, far_]); print('TEXELS', N, 'albedo', wood.mean((0, 1)).round(3), flush=True)
if 'look' in args:
    look = args[args.index('look') + 1]; os.makedirs(look, exist_ok=True); sky()
    show = one if grey else low
    for q in list(bpy.data.objects):
        if q.type in ('MESH', 'ARMATURE') and q is not show and q.name != 'Plane': q.hide_render = True
    show.hide_render = False
    if grey: show.data.materials.clear(); show.location = (-PEG[0], -PEG[1], -deck)
    else: dress(folder=kit.out)
    c = (0, .02, .045); sz = (900, 520); shoot(look + '/g0.jpg', (.33, .02, .09), c, 32, sz); shoot(look + '/g1.jpg', (.22, -.22, .16), c, 32, sz); shoot(look + '/g2.jpg', (.10, -.10, .09), (0, -.035, .05), 32, sz); shoot(look + '/g3.jpg', (.25, .1, .42), c, 26, sz)
