"""Is a model fit for the game? Works on the exported file, as Unity gets it.
python3 Tools/check_asset.py <file.fbx|glb|blend>... [held|near|hand] [tris=10000-30000] [density=20] [tex=<colour picture>] [size=<longest side in m>]
python3 Tools/check_asset.py selftest      a sound model must pass and each broken one must fail for its own fault
held 10k-30k triangles, 20 px/cm; near 2k-10k, 5 px/cm; hand (one arm) 15k-30k, 20 px/cm. Triangle counts outside only warn: they are starting values.
Without tex the density is not checked, and is said to be so. Ends with 1 if anything fails."""
import sys, os
try: import bpy
except ImportError:
    gate = os.path.join(os.path.dirname(os.path.abspath(__file__)), 'blender.sh'); os.execv(gate, [gate, '--factory-startup', '-b', '-P', os.path.abspath(__file__), '--'] + sys.argv[1:])
import bmesh, re, math, tempfile, random
from collections import defaultdict
from mathutils import Vector
from mathutils.bvhtree import BVHTree

KINDS = {'held': ((10000, 30000), 20), 'near': ((2000, 10000), 5), 'hand': ((15000, 30000), 20)}

def load(path):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    end = path.lower().rsplit('.', 1)[-1]
    if end == 'fbx': bpy.ops.import_scene.fbx(filepath=path)
    elif end in ('glb', 'gltf'): bpy.ops.import_scene.gltf(filepath=path)
    elif end == 'blend': bpy.ops.wm.open_mainfile(filepath=path)
    else: raise SystemExit('unknown kind of file: ' + path)
    bpy.context.view_layer.update()
    return [o for o in bpy.context.scene.objects if o.type == 'MESH']

def islands(bm):
    seen = set()
    for f in bm.faces:
        if f in seen: continue
        seen.add(f); todo = [f]; part = []
        while todo:
            g = todo.pop(); part.append(g)
            for e in g.edges:
                for h in e.link_faces:
                    if h not in seen: seen.add(h); todo.append(h)
        yield part

def inside_out(part):
    """A closed part by its volume, an open one by what is seen of it from all around: a card shows both sides alike, a tube or a shell its outside."""
    origin = part[0].verts[0].co
    if all(len(e.link_faces) == 2 for f in part for e in f.edges):
        return sum((f.verts[0].co - origin).dot((f.verts[1].co - origin).cross(f.verts[2].co - origin)) for f in part) < 0
    if len(part) < 50: return False
    index = {}; at = []
    for f in part:
        for v in f.verts:
            if v not in index: index[v] = len(at); at.append(v.co.copy())
    tree = BVHTree.FromPolygons(at, [[index[v] for v in f.verts] for f in part])
    low = Vector(map(min, zip(*at))); high = Vector(map(max, zip(*at))); mid = (low + high) / 2; r = (high - low).length
    dice = random.Random(1); back = hits = 0
    for _ in range(600):
        way = Vector([dice.gauss(0, 1) for _ in range(3)]).normalized()
        aim = Vector([dice.uniform(a, b) for a, b in zip(low, high)])
        _, n, i, _ = tree.ray_cast(aim + way * r * 2, -way)
        if i is not None: hits += 1; back += n.dot(way) < 0
    return hits > 50 and back > .7 * hits

def look(o, density, tex):
    """The faults of one mesh and a line about it."""
    bad = []; me = o.data; world = o.matrix_world
    scale = world.to_scale()
    unit = .01 if abs(scale[0] - .01) < 1e-5 else 1  # Blender opens a file made in centimetres so
    if any(abs(s / unit - 1) > .001 for s in scale) or world.determinant() < 0: bad.append('SCALE is ' + ' '.join(f'{s:.4g}' for s in scale) + (', mirrored' if world.determinant() < 0 else ''))
    bm = bmesh.new(); bm.from_mesh(me); bm.transform(world)
    if world.determinant() < 0: bmesh.ops.reverse_faces(bm, faces=bm.faces)
    loose = sum(not v.link_faces for v in bm.verts)
    if loose: bad.append(f'LOOSE {loose} vertices belong to no face')
    uv = bm.loops.layers.uv.active
    bmesh.ops.triangulate(bm, faces=bm.faces); tris = len(bm.faces)
    # height, not area alone: a needle a millimetre long and nothing wide is as empty as a point
    empty = [f for f in bm.faces if f.calc_area() <= 1e-7 * max(e.calc_length() for e in f.edges)]
    if empty: bad.append(f'EMPTY {len(empty)} faces without area')
    rate = None
    if not uv: bad.append('UV is missing')
    else:
        flat = broken = 0; rates = []; hollow = set(empty)
        for f in bm.faces:
            a, b, c = (l[uv].uv for l in f.loops); s = abs((b - a).cross(c - a)) / 2; area = f.calc_area()
            if not math.isfinite(s): broken += 1
            elif s < 1e-12: flat += f not in hollow
            elif area > 0: rates.append((math.sqrt(s / area) / 100, area)) # pictures per cm
        if broken: bad.append(f'UV of {broken} faces is no number')
        if flat > .005 * tris: bad.append(f'UV of {flat} faces is a point or a line')
        if rates and tex:
            rates.sort(); half = sum(a for _, a in rates) / 2; run = 0
            for r, a in rates:
                run += a
                if run >= half: rate = r * tex; break
            if density and rate < density: bad.append(f'DENSITY {rate:.1f} px/cm, wanted {density}')
    # Seams split vertices in some files: welded copy for the ways faces look
    bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-6)
    twisted = sum(len(e.link_loops) == 2 and e.link_loops[0].vert == e.link_loops[1].vert for e in bm.edges)
    if twisted: bad.append(f'NORMALS turn over at {twisted} edges')
    else:
        turned = sum(inside_out(p) for p in islands(bm))
        if turned: bad.append(f'NORMALS of {turned} parts look inwards')
    bm.free()
    normals = me.corner_normals; against = area = 0 # by area: a sliver or two in a far LOD is not seen
    for p in me.polygons:
        area += p.area
        if p.area > 1e-12 and sum((normals[i].vector for i in p.loop_indices), Vector()).dot(p.normal) < 0: against += p.area
    if against > .005 * area: bad.append(f'NORMALS stored on {against / area:.1%} of the surface point against it (meant for leaves: say so in the report)')
    rig = next((m.object for m in o.modifiers if m.type == 'ARMATURE' and m.object), None)
    skin = ''
    if rig:
        bones = {g.index for g in o.vertex_groups if g.name in rig.data.bones}
        many = none = sums = 0
        for v in me.vertices:
            w = [g.weight for g in v.groups if g.group in bones and g.weight > 1e-5]
            many += len(w) > 4; none += not w; sums += bool(w) and abs(sum(w) - 1) > .01
        if many: bad.append(f'WEIGHTS {many} vertices hang on more than 4 bones')
        if none: bad.append(f'WEIGHTS {none} vertices hang on no bone')
        if sums: bad.append(f'WEIGHTS of {sums} vertices do not add up to 1')
        skin = f', {len(bones)} bones'
    mats = len({s.material.name for s in o.material_slots if s.material})
    return tris, bad, f'{tris:>7} triangles, {mats} materials, ' + ' x '.join(f'{d * 100:.1f}' for d in o.dimensions) + ' cm' + skin + (f', {rate:.1f} px/cm' if rate else '')

def check(path, kind=None, tris=None, density=None, tex=None, size=None):
    print(f'\n== {path}')
    count, thick = KINDS.get(kind, (None, None)); tris = tris or count; density = density or thick
    side = None
    if tex:
        picture = bpy.data.images.load(os.path.abspath(tex)); side = max(picture.size); print(f'   picture {picture.size[0]} x {picture.size[1]}')
        if not side: raise SystemExit('cannot read ' + tex)
    faults = []; notes = []; meshes = load(os.path.abspath(path)); steps = defaultdict(dict)
    if not meshes: faults.append('no mesh in the file')
    for o in sorted(meshes, key=lambda o: o.name):
        n, bad, line = look(o, density, side); print(f'   {o.name:<28}{line}')
        faults += [f'{o.name}: {b}' for b in bad]
        name = re.sub(r'_far$', '_LOD1', o.name); lod = re.search(r'_?LOD(\d)', name, re.I)
        stem, step = (name[:lod.start()] + name[lod.end():], int(lod[1])) if lod else (name, 0)
        steps[step][stem] = n
    whole = {s: sum(p.values()) for s, p in sorted(steps.items())}
    for a, b in zip(list(whole), list(whole)[1:]):
        if whole[b] > whole[a] / 2: faults.append(f'LOD{b} has {whole[b]} triangles, more than half of LOD{a} ({whole[a]})')
    first = next(iter(whole.values()), 0)
    if len(whole) < 2: notes.append('no LODs in this file')
    if tris and not tris[0] <= first <= tris[1]: notes.append(f'{first} triangles, usual for {kind or "this"}: {tris[0]} to {tris[1]}')
    if density and not side: notes.append('density not checked: no tex=')
    if size and meshes:
        corners = [o.matrix_world @ Vector(c) for o in meshes for c in o.bound_box]
        long = max(max(c[i] for c in corners) - min(c[i] for c in corners) for i in range(3))
        if not .9 * size < long < 1.1 * size: faults.append(f'SIZE is {long:.3f} m, wanted {size}')
    for n in notes: print('   note: ' + n)
    for f in faults: print('   FAIL: ' + f)
    print('   ' + ('FAILED' if faults else 'PASSED') + (', LODs ' + ' / '.join(map(str, whole.values())) if len(whole) > 1 else ''))
    return faults

def selftest():
    """A rigged tube with a closed end, its LOD, and the same with one fault each, all through an fbx file."""
    folder = tempfile.mkdtemp()
    def make(name, fault=None):
        bpy.ops.wm.read_factory_settings(use_empty=True); col = bpy.context.collection
        arm = bpy.data.objects.new('rig', bpy.data.armatures.new('rig')); col.objects.link(arm)
        bpy.context.view_layer.objects.active = arm; bpy.ops.object.mode_set(mode='EDIT')
        for i in range(5):
            b = arm.data.edit_bones.new(f'b{i}'); b.head = (0, 0, i * .06); b.tail = (0, 0, i * .06 + .06)
        bpy.ops.object.mode_set(mode='OBJECT')
        for lod, (round_, rings) in enumerate(((32, 40), (16, 20))):
            if fault == 'LOD' and lod: round_, rings = 32, 30
            at = [(.02 * math.cos(a), .02 * math.sin(a), .3 * r / rings) for r in range(rings + 1) for a in [2 * math.pi * k / round_ for k in range(round_)]]
            faces = [(r * round_ + k, r * round_ + (k + 1) % round_, (r + 1) * round_ + (k + 1) % round_, (r + 1) * round_ + k) for r in range(rings) for k in range(round_)]
            uvs = [((k + d) / round_ * .4, (r + e) / rings * .95) for r in range(rings) for k in range(round_) for d, e in ((0, 0), (1, 0), (1, 1), (0, 1))]
            if fault != 'open' and fault != 'open turned':
                for r, turn in ((0, -1), (rings, 1)):
                    ring = [r * round_ + k for k in range(round_)][::turn]; faces.append(tuple(ring))
                    uvs += [(.7 + .1 * at[i][0] / .02, .3 + r / rings * .4 + .1 * at[i][1] / .02) for i in ring]
            if fault in ('turned', 'open turned'):
                n = 0; new = []
                for f in faces: new += uvs[n:n + len(f)][::-1]; n += len(f)
                faces = [f[::-1] for f in faces]; uvs = new
            if fault == 'one face turned': faces[50] = faces[50][::-1]
            if fault == 'point': at[round_ * 5 + 1] = at[round_ * 5 + 2] = at[round_ * 5]
            if fault == 'loose': at.append((.1, .1, .1))
            me = bpy.data.meshes.new(f'tube_LOD{lod}'); me.from_pydata(at, [], faces); o = bpy.data.objects.new(me.name, me); col.objects.link(o)
            for p in me.polygons: p.use_smooth = True
            if fault == 'stored normals': me.normals_split_custom_set([-n.vector for n in me.corner_normals])
            if fault != 'no uv':
                layer = me.uv_layers.new()
                for l, u in zip(layer.data, uvs): l.uv = (.5, .5) if fault == 'flat uv' else u
            for i in range(5): o.vertex_groups.new(name=f'b{i}')
            for i, v in enumerate(at):
                if fault == 'no weight' and i == 7: continue
                x = min(3.999, max(0, v[2] / .06 - .5)); k = int(x)
                for b, w in (((k, 1 - x + k), (k + 1, x - k)) if not (fault == 'five bones' and i == 7) else [(b, .2) for b in range(5)]):
                    o.vertex_groups[b].add([i], w * (.6 if fault == 'sum' else 1), 'REPLACE')
            o.modifiers.new('rig', 'ARMATURE').object = arm; o.parent = arm
            if fault == 'scale': o.scale = (1, 1, 1.3)
        path = f'{folder}/{name}.fbx'
        bpy.ops.export_scene.fbx(filepath=path, add_leaf_bones=False, apply_unit_scale=True, apply_scale_options='FBX_SCALE_ALL', bake_anim=False)
        return path
    picture = bpy.data.images.new('p', 2048, 2048); picture.filepath_raw = f'{folder}/p.png'; picture.file_format = 'PNG'; picture.save()
    cases = {None: '', 'open': '', 'turned': 'inwards', 'open turned': 'inwards', 'one face turned': 'turn over', 'stored normals': 'point against', 'point': 'EMPTY', 'loose': 'LOOSE', 'no uv': 'UV is missing',
             'flat uv': 'a point or a line', 'no weight': 'no bone', 'five bones': 'more than 4', 'sum': 'add up', 'scale': 'SCALE', 'LOD': 'more than half', 'thin picture': 'DENSITY', 'wrong size': 'SIZE'}
    wrong = []
    for fault, word in cases.items():
        found = check(make((fault or 'sound').replace(' ', '_'), fault), tex=f'{folder}/p.png', density=200 if fault == 'thin picture' else 20, size=3 if fault == 'wrong size' else .3)
        if (not word and found) or (word and not any(word in f for f in found)): wrong.append(f'{fault or "sound"}: wanted {word or "no fault"}, found {found}')
    print('\nSELFTEST ' + ('FAILED\n' + '\n'.join(wrong) if wrong else f'PASSED: 2 sound models pass, {len(cases) - 2} broken ones fail'))
    return wrong

args = sys.argv[sys.argv.index('--') + 1:]
opts = dict(a.split('=', 1) for a in args if '=' in a); words = [a for a in args if '=' not in a]
kind = next((w for w in words if w in KINDS), None); files = [w for w in words if w not in KINDS]
if not files or set(opts) - {'tris', 'density', 'tex', 'size'}: print(__doc__); code = 2
elif files == ['selftest']: code = bool(selftest())
else:
    code = 0
    for f in files:
        code |= bool(check(f, kind, tuple(map(int, opts['tris'].split('-'))) if 'tris' in opts else None, float(opts.get('density', 0)) or None, opts.get('tex'), float(opts.get('size', 0)) or None))
sys.stdout.flush(); os._exit(int(code))
