"""Blender: skinned animals with LODs, textures and wing/gait poses from CC0 and CC BY scans and rigs (see CREDITS.md).
blender --factory-startup -b -P Tools/make_wildlife.py -- <folder with deer.glb, crow.glb, ...> Assets/Art/Wildlife [name ...]
Every animal ends up in metres, facing -Y (Unity +Z). Poses are turns away from the rest pose in the animal's own axes."""
import bpy, bmesh, sys, os, math, json
import numpy as np
from mathutils import Matrix, Vector, Quaternion

args = sys.argv[sys.argv.index('--') + 1:]
src, out = (os.path.abspath(p) for p in args[:2])
X, Y, Z = Vector((1, 0, 0)), Vector((0, 1, 0)), Vector((0, 0, 1))
Rx, Ry, Rz = (lambda d, a=a: Matrix.Rotation(math.radians(d), 3, a) for a in 'XYZ')

# --- pictures
def pixels(image):
    a = np.empty(len(image.pixels), np.float32); image.pixels.foreach_get(a)
    return a.reshape(image.size[1], image.size[0], 4)

def save(name, data):
    h, w = data.shape[:2]; jpg = name.endswith('jpg')
    if data.shape[2] == 3: data = np.dstack([data, np.ones((h, w))])
    j = bpy.data.images.new('out', w, h, alpha=True); j.pixels.foreach_set(np.clip(data, 0, 1).astype(np.float32).ravel())
    j.file_format = 'JPEG' if jpg else 'PNG'; j.filepath_raw = f'{out}/{name}'; j.save(quality=93) if jpg else j.save()

def enlarge(a, k):
    for axis in (0, 1):
        n = a.shape[axis]; at = (np.arange(n * k) + .5) / k - .5; i = np.floor(at).astype(int); f = at - i
        f = f.reshape([-1 if d == axis else 1 for d in range(a.ndim)])
        a = np.take(a, np.clip(i, 0, n - 1), axis) * (1 - f) + np.take(a, np.clip(i + 1, 0, n - 1), axis) * f
    return a

def grey(c): return c[..., :3] @ np.array([.3, .59, .11])[:, None]

# --- a skin: points, faces, uvs per corner, weights per bone, joints (head, tail, parent)
class Skin:
    def __init__(s, ob=None):
        s.joints = {}; s.poses = []
        if ob is None: return
        m = ob.data; M = ob.matrix_world
        s.p = np.array([M @ v.co for v in m.vertices]); s.f = [tuple(p.vertices) for p in m.polygons]
        uv = m.uv_layers[0].data if m.uv_layers else None
        s.uv = [tuple(tuple(uv[i].uv) for i in p.loop_indices) if uv else ((0, 0),) * len(p.vertices) for p in m.polygons]
        names = [g.name for g in ob.vertex_groups]; s.w = {n: np.zeros(len(s.p)) for n in names}
        for v in m.vertices:
            for g in v.groups: s.w[names[g.group]][v.index] = g.weight

    def keep(s, faces):
        s.f = [f for f, k in zip(s.f, faces) if k]; s.uv = [u for u, k in zip(s.uv, faces) if k]
        used = np.unique(np.array([i for f in s.f for i in f], int)); new = np.full(len(s.p), -1); new[used] = np.arange(len(used))
        s.p = s.p[used]; s.w = {n: w[used] for n, w in s.w.items()}; s.f = [tuple(int(new[i]) for i in f) for f in s.f]

    def cut(s, bad):
        """Drop every face that touches a point in the mask."""
        s.keep([not any(bad[i] for i in f) for f in s.f])

    def turn(s, M, at=(0, 0, 0), to=(0, 0, 0)):
        """p -> M (p - at) + to, joints and poses included."""
        M3 = np.array(M); at, to = np.array(at), np.array(to)
        s.p = (s.p - at) @ M3.T + to
        s.joints = {n: (Vector(M3 @ (np.array(h) - at) + to), Vector(M3 @ (np.array(t) - at) + to), q) for n, (h, t, q) in s.joints.items()}
        R = Matrix(M).to_quaternion()
        size = Matrix(M).to_scale()[0]
        s.poses = [(n, {b: R @ q @ R.inverted() for b, q in d.items()}, R @ Vector(l) * size) for n, d, l in s.poses]
        return s

    def add(s, o, offset=(0, 0)):
        n, m = len(s.p), len(o.p)
        for k in set(s.w) | set(o.w): s.w[k] = np.concatenate([s.w.get(k, np.zeros(n)), o.w.get(k, np.zeros(m))])
        s.p = np.concatenate([s.p, o.p]); s.f += [tuple(i + n for i in f) for f in o.f]; s.uv += o.uv; s.joints.update(o.joints)
        return s

    def near(s, segments, power=4, soft=0):
        """Weights from the distance to each joint's line; `segments` limits which joints compete."""
        d = []
        for n in segments:
            a, b = (np.array(v) for v in s.joints[n][:2]); ab = b - a
            t = np.clip((s.p - a) @ ab / max(ab @ ab, 1e-12), 0, 1)
            d.append(np.linalg.norm(s.p - a - t[:, None] * ab, axis=1) + soft)
        d = 1 / np.maximum(np.array(d), 1e-6) ** power; d /= d.sum(0)
        return dict(zip(segments, d))

    def smooth(s, times):
        e = np.array([(f[i], f[i - 1]) for f in s.f for i in range(len(f))]); e = np.concatenate([e, e[:, ::-1]])
        n = np.bincount(e[:, 0], minlength=len(s.p)).clip(1)
        for _ in range(times):
            for k in s.w: s.w[k] = s.w[k] * .4 + .6 * np.bincount(e[:, 0], s.w[k][e[:, 1]], len(s.p)) / n

    def eyes(s, y, z, r):
        """A glossy ball in each eye socket. Uvs past 1.5 mark it for the second material."""
        near = s.p[np.hypot(s.p[:, 1] - y, s.p[:, 2] - z) < r * 1.5, 0]
        for g in (1, -1):
            wide = np.sort(near * g)[-4:].mean() - r * .45
            n = len(s.p); ring = [(a, b) for a in range(1, 6) for b in range(10)]
            ball = [(0, 0, 1), (0, 0, -1)] + [(math.sin(a * math.pi / 6) * math.cos(b * math.tau / 10), math.sin(a * math.pi / 6) * math.sin(b * math.tau / 10), math.cos(a * math.pi / 6)) for a, b in ring]
            f = [(0, 2 + b, 2 + (b + 1) % 10) for b in range(10)] + [(1, 42 + (b + 1) % 10, 42 + b) for b in range(10)] + [(2 + a * 10 + b, 12 + a * 10 + b, 12 + a * 10 + (b + 1) % 10, 2 + a * 10 + (b + 1) % 10) for a in range(4) for b in range(10)]
            s.p = np.vstack([s.p, np.array(ball) * r + (g * wide, y, z)]); s.f += [tuple(i + n for i in q) for q in f]; s.uv += [((2, 2),) * len(q) for q in f]
            s.w = {k: np.concatenate([w, np.full(len(ball), float(k == 'head'))]) for k, w in s.w.items()}

    def order(s):
        done = []
        while len(done) < len(s.joints): done += [n for n, j in s.joints.items() if n not in done and (j[2] is None or j[2] in done)]
        return done

    def bend(s, turns, moves={}):
        """Pose the skin by turns about each joint's head, then make that the new rest pose."""
        total = sum(s.w.values()).clip(1e-9); frames = {}
        for n in s.order():
            h, t, q = s.joints[n]; up = frames.get(q, Matrix.Identity(4))
            own = Matrix.Translation(Vector(moves.get(n, (0, 0, 0)))) @ Matrix.Translation(h) @ Matrix(turns.get(n, Matrix.Identity(3))).to_4x4() @ Matrix.Translation(-Vector(h))
            frames[n] = up @ own
        p4 = np.c_[s.p, np.ones(len(s.p))]
        s.p = sum((w / total)[:, None] * (p4 @ np.array(frames[n]).T)[:, :3] for n, w in s.w.items() if n in frames)
        s.joints = {n: (frames[n] @ Vector(h), frames[n] @ Vector(t), q) for n, (h, t, q) in s.joints.items()}

    def lowest(s, turns):
        """Height of the lowest point in a recorded pose whose joints without a parent stay put."""
        total = sum(s.w.values()).clip(1e-9); at = {}; z = 0
        for n in s.order():
            h, _, q = s.joints[n]; at[n] = Vector(h) if q is None else at[q] + turns[q] @ (Vector(h) - Vector(s.joints[q][0]))
            z = z + s.w[n] / total * ((s.p - np.array(h)) @ np.array(turns[n].to_matrix()).T[:, 2] + at[n].z)
        return z.min()

    def mesh(s, name):
        m = bpy.data.meshes.new(name); m.from_pydata(s.p.tolist(), [], s.f); layer = m.uv_layers.new(name='UVMap')
        layer.data.foreach_set('uv', np.array([c for u in s.uv for c in u], np.float32).ravel())
        ob = bpy.data.objects.new(name, m); bpy.context.scene.collection.objects.link(ob)
        W = np.array([s.w[n] for n in s.joints]) if s.joints else np.zeros((0, len(s.p)))
        if len(W):
            top = np.sort(W, 0)[-4] if len(W) > 4 else 0; W = np.where(W >= np.maximum(top, .01), W, 0); W /= W.sum(0).clip(1e-9)
            for n, w in zip(s.joints, W):
                g = ob.vertex_groups.new(name=n)
                for i in np.nonzero(w)[0]: g.add([int(i)], float(w[i]), 'REPLACE')
        m.polygons.foreach_set('use_smooth', [True] * len(m.polygons)); m.update(calc_edges=True)
        return ob

def fresh():
    bpy.ops.wm.read_factory_settings(use_empty=True)

def source(name):
    """Imports a source; returns its meshes joined into one, its armature, and its pictures by the socket they feed."""
    before = set(bpy.data.objects); bpy.ops.import_scene.gltf(filepath=f'{src}/{name}.glb'); new = [o for o in bpy.data.objects if o not in before]
    return [o for o in new if o.type == 'MESH' and not o.name.startswith('Ico')], next((o for o in new if o.type == 'ARMATURE'), None)

def picture(ob, what='Base Color'):
    for mat in ob.data.materials:
        for n in mat.node_tree.nodes:
            if n.type != 'TEX_IMAGE': continue
            for l in (l for x in n.outputs for l in x.links):
                if l.to_socket.name == what or what == 'normal' and l.to_node.type == 'NORMAL_MAP': return pixels(n.image)
    if what == 'Base Color': return pixels(next(n.image for m in ob.data.materials for n in m.node_tree.nodes if n.type == 'TEX_IMAGE'))  # unlit scans

def weld(obs, count=None, gap=1e-5):
    """One object without seams between the pieces, thinned to `count` triangles."""
    sc = bpy.context.view_layer
    for o in obs: M = o.matrix_world.copy(); o.parent = None; o.matrix_world = M
    bpy.ops.object.select_all(action='DESELECT'); [o.select_set(True) for o in obs]; sc.objects.active = obs[0]
    if len(obs) > 1: bpy.ops.object.join()
    o = obs[0]; bpy.ops.object.transform_apply(); o.modifiers.clear()
    b = bmesh.new(); b.from_mesh(o.data); bmesh.ops.remove_doubles(b, verts=b.verts, dist=gap * max(o.dimensions)); b.to_mesh(o.data); b.free()
    return thin(o, count) if count else o

def thin(o, count):
    tris = sum(len(p.vertices) - 2 for p in o.data.polygons)
    if tris > count:
        m = o.modifiers.new('d', 'DECIMATE'); m.ratio = count / tris; bpy.context.view_layer.objects.active = o; bpy.ops.object.modifier_apply(modifier='d')
    return o

def largest(skin):
    up = np.arange(len(skin.p))
    def root(i):
        while up[i] != i: up[i] = up[up[i]]; i = up[i]
        return i
    for f in skin.f:
        for i in f[1:]: up[root(f[0])] = root(i)
    r = np.array([root(i) for i in range(len(up))]); best = np.bincount(r).argmax()
    skin.cut(r != best); return skin

def plug(skin, look=None):
    """Closes holes left by cuts with a fan in one colour of the rim."""
    edges = {}
    for k, f in enumerate(skin.f):
        for i in range(len(f)): edges[f[i], f[(i + 1) % len(f)]] = skin.uv[k][i]
    rim = {a: (b, uv) for (a, b), uv in edges.items() if (b, a) not in edges}
    while rim:
        a = next(iter(rim)); loop = []
        while a in rim: b, uv = rim.pop(a); loop.append((a, uv)); a = b
        if len(loop) < 3: continue
        c = len(skin.p); skin.p = np.vstack([skin.p, skin.p[[a for a, _ in loop]].mean(0)]); skin.w = {n: np.append(w, w[[a for a, _ in loop]].mean()) for n, w in skin.w.items()}
        one = loop[len(loop) // 2][1]
        if look is not None:  # the rim colour nearest to the middle of them all
            tone = [grey(look)[int(v * look.shape[0]) % look.shape[0], int(u * look.shape[1]) % look.shape[1]] for _, (u, v) in loop]; one = loop[int(np.argsort(tone)[len(tone) // 3])][1]
       
        for (a, _), (b, _) in zip(loop, loop[1:] + loop[:1]): skin.f.append((b, a, c)); skin.uv.append((one,) * 3)

def rigged(name, keep, M, posed=Matrix.Identity(3), clips={}, root=None):
    """A source with its own rig: M turns and scales its rest pose to ours, `keep` maps its bone names to ours."""
    obs, arm = source(name); arm.animation_data.action = arm.animation_data.action or bpy.data.actions[0]
    A = arm.matrix_world.copy(); bones = arm.data.bones; N = Matrix(M).to_quaternion().to_matrix(); size = Matrix(M).to_scale()[0]
    short = {b.name: keep(b.name) for b in bones}
    def kept(b):
        while b and not short[b.name]: b = b.parent
        return b
    rest = {b.name: A @ b.head_local for b in bones}; turned = {b.name: (A @ b.matrix_local).to_quaternion() for b in bones}
    poses = []
    for label, frame in clips.items():
        bpy.context.scene.frame_set(int(frame), subframe=frame - int(frame)); now = arm.evaluated_get(bpy.context.evaluated_depsgraph_get())
        d = {short[b.name]: (Matrix(posed).to_quaternion() @ (A @ now.pose.bones[b.name].matrix).to_quaternion()) @ (N.to_quaternion() @ turned[b.name]).inverted() for b in bones if short[b.name]}
        poses.append((label, d, Matrix(posed) @ (A @ now.pose.bones[root].head) * size if root else Vector()))
    if poses: first = poses[0][2].copy(); poses = [(n, d, l - first) for n, d, l in poses]
    ob = obs[0]; look = picture(ob)
    for o in obs: o.modifiers.clear()
    world = [o.matrix_world.copy() for o in obs]
    for o, w in zip(obs, world): o.parent = None; o.matrix_world = w
    s = Skin(weld(obs)); w = {}
    for n, v in s.w.items():
        b = kept(bones[n]) if n in bones else None; k = short[b.name] if b else next(v for v in short.values() if v)
        w[k] = w.get(k, 0) + v
    s.w = w
    for b in bones:
        if not short[b.name]: continue
        q = kept(b.parent); kids = [rest[c.name] for c in b.children if not c.name.split('_')[-2:][0].startswith('end') and rest[c.name].length > 1e-3 and (rest[c.name] - rest[b.name]).length > 1e-3]
        h = rest[b.name]; s.joints[short[b.name]] = (h, kids[0] if kids else h + (h - rest[q.name] if q else Z) * .5, short[q.name] if q else None)
        s.w.setdefault(short[b.name], np.zeros(len(s.p)))
    s.poses = []; s.turn(M); s.poses = poses
    return s, look

# --- fur: hair strokes drawn over the colour and normal map, each lying along the coat's own direction
def noise(p, seed):
    i = np.floor(p).astype(np.int64); f = p - i; f = f * f * (3 - 2 * f); r = 0
    for c in range(8):
        o = np.array([c & 1, c >> 1 & 1, c >> 2 & 1]); q = i + o
        h = (q[..., 0] * 374761393 + q[..., 1] * 668265263 + q[..., 2] * 2147483647 + seed * 1274126177) & 0xffffffff
        h = ((h ^ (h >> 13)) * 1274126177) & 0xffffffff; h = ((h ^ (h >> 16)) & 0xffff) / 65535
        r = r + h * np.prod(np.where(o, f, 1 - f), -1)
    return r

def fur(skin, colour, flow, size, length, width, contrast=.32, bare=None, normal=None):
    n = size; P = np.zeros((n, n, 3), np.float32); hit = np.zeros((n, n), bool)
    for f, uv in zip(skin.f, skin.uv):
        for k in range(1, len(f) - 1):
            t = np.array([uv[0], uv[k], uv[k + 1]]) * n - .5; q = skin.p[[f[0], f[k], f[k + 1]]]
            lo = np.maximum(np.floor(t.min(0)).astype(int) - 1, 0); hi = np.minimum(np.ceil(t.max(0)).astype(int) + 2, n)
            if (hi <= lo).any(): continue
            x, y = np.meshgrid(np.arange(lo[0], hi[0]), np.arange(lo[1], hi[1])); a, b, c = t
            D = (b[0] - a[0]) * (c[1] - a[1]) - (c[0] - a[0]) * (b[1] - a[1])
            if abs(D) < 1e-9: continue
            u = ((x - a[0]) * (c[1] - a[1]) - (c[0] - a[0]) * (y - a[1])) / D; v = ((b[0] - a[0]) * (y - a[1]) - (x - a[0]) * (b[1] - a[1])) / D
            m = (u > -.15) & (v > -.15) & (u + v < 1.15) & ~(hit[y, x] & ((u < 0) | (v < 0) | (u + v > 1)))
            P[y[m], x[m]] = (q[0] + u[..., None] * (q[1] - q[0]) + v[..., None] * (q[2] - q[0]))[m]; hit[y[m], x[m]] = True
    h = np.zeros((n, n)); P = P.astype(float)
    for d, share in flow(P):  # fields of one direction each, blended
        d = np.array(Vector(d).normalized()); a = np.array(Vector(d).orthogonal().normalized()); b = np.cross(d, a)
        wob = noise(P / (length * 2.5), 5)[..., None] * width * 5
        q = np.stack([P @ a, P @ b, P @ d], -1) + wob * np.array([1, .6, 0])
        s = noise(q / np.array([width, width, length]), 1) * .6 + noise(q / np.array([width * .5, width * .5, length * .6]), 2) * .4
        clump = noise(q / np.array([width * 5, width * 5, length * 2.5]), 3)
        h += (s * .75 + clump * .25) * share
    if bare is not None: h = h * (1 - bare(P)) + .5 * bare(P)
    c = colour * (1 + (h[..., None] - .5) * 2 * contrast)
    dy, dx = np.gradient(h * hit); k = 2.2; N = np.stack([-dx * k, -dy * k, np.ones_like(h)], -1)
    if normal is not None: N[..., :2] += (normal[..., :2] * 2 - 1)
    N /= np.linalg.norm(N, axis=-1, keepdims=True)
    return c, N * .5 + .5

# --- writing
def unity(q): return [q.x, -q.z, q.y, q.w]  # axis (-x, z, -y) with the angle reversed

def export(name, skin, counts):
    """`counts`: triangles per LOD."""
    bpy.ops.object.select_all(action='DESELECT')
    arm = bpy.data.armatures.new(name); rig = bpy.data.objects.new(name + '_rig', arm); bpy.context.scene.collection.objects.link(rig)
    bpy.context.view_layer.objects.active = rig; bpy.ops.object.mode_set(mode='EDIT')
    for n in skin.order():
        h, t, q = skin.joints[n]; b = arm.edit_bones.new(n); b.head = h; b.tail = t if (Vector(t) - Vector(h)).length > 1e-4 else Vector(h) + Z * .01
        if q: b.parent = arm.edit_bones[q]
    bpy.ops.object.mode_set(mode='OBJECT'); obs = [rig]; mats = [bpy.data.materials.new(n) for n in ([name, 'eye'] if any(u[0][0] > 1.5 for u in skin.uv) else [name])]
    for k, count in enumerate(counts):
        o = skin.mesh(f'{name}_LOD{k}'); [o.data.materials.append(m) for m in mats]; o.data.polygons.foreach_set('material_index', [int(u[0][0] > 1.5) for u in skin.uv]); thin(o, count); o.parent = rig; o.modifiers.new('Armature', 'ARMATURE').object = rig; obs.append(o)
    for o in obs: o.select_set(True)
    bpy.ops.export_scene.fbx(filepath=f'{out}/{name}.fbx', use_selection=True, object_types={'MESH', 'ARMATURE'}, apply_scale_options='FBX_SCALE_UNITS', mesh_smooth_type='OFF', add_leaf_bones=False, bake_anim=False)
    names = skin.order()
    json.dump({'bones': names, 'poses': [{'name': n, 'turn': [round(x, 5) for b in names for x in unity(d.get(b, Quaternion()))], 'move': [-l[0], l[2], -l[1]]} for n, d, l in skin.poses]}, open(f'{out}/{name}.json', 'w'))
    print('MADE', name, 'joints', len(names), 'tris', [sum(len(p.vertices) - 2 for p in o.data.polygons) for o in obs[1:]], 'size', np.round(np.ptp(skin.p, 0), 3), 'poses', [p[0] for p in skin.poses])

def aim(a, b, na=None, nb=None):
    """Turn that takes direction a to b, and normal na to nb as far as it can."""
    def frame(d, n): d = Vector(d).normalized(); s = d.cross(Vector(n)).normalized(); return Matrix((d, s, s.cross(d))).transposed()
    return frame(b, nb or Z) @ frame(a, na or Z).transposed()

# --- animals
WING = ('shoulder', 'elbow', 'wrist', 'finger')

def crow_rig(posed=True):
    part = {'CROW__': 'root', 'CROW_ Pelvis': 'pelvis', 'CROW_ Spine': 'spine', 'CROW_ Neck': 'neck', 'CROW_ Head': 'head'}
    for s, side in (('L', 'Left'), ('R', 'Right')):
        part.update({f'CROW_ {s} UpperArm': 'shoulder' + s, f'CROW_ {s} Forearm': 'elbow' + s, f'CROW_ {s} Hand': 'wrist' + s, f'CROW_ {s} Thigh': 'thigh' + s, f'CROW_ {s} Calf': 'shin' + s, f'CROW_ {s} HorseLink': 'ankle' + s, f'CROW_ {s} Foot': 'foot' + s})
        part.update({f'Wing{side}{k}': f'feather{k}{s}' for k in 'ABCDEFGH'}); part.update({f'CrowTail{side}Feather{k}': f'tail{k}{s}' for k in 'ABCDE'})
    part['CrowTailRightFeatherE'] = 'tailER'
    def keep(n):
        n = n.rsplit('_', 1)[0]
        return None if n.endswith('_end') else part.get(n)
    clips = {**{f'flap{k}': 194 + k * 2 for k in range(8)}, 'glide': 222}
    return rigged('crow', keep, Rx(90) * .0073, clips=clips, root=next(b for b in ('CROW_ Pelvis_02',)))

def crow():
    s, look = crow_rig(); s.turn(Matrix.Identity(3), (0, s.p[:, 1].mean(), s.p[:, 2].min()))
    c = look.copy(); c[..., :3] *= 1.15; save('crow_d.png', c); export('crow', s, (2208, 700))

def wings(s, shoulders, span, pitch, at, chord=1):
    """Only the wings of a rigged bird, grown at `at` on another body. `span`: half of it, metres."""
    names = [n for n in s.joints if n[:-1] in WING or n.startswith('feather')]; own = sum(s.w[n] for n in names) / sum(s.w.values()).clip(1e-9)
    s.cut(own < .35)
    s.w = {n: s.w[n] for n in names}; half = np.abs(s.p[:, 0]).max(); k = span / half
    top = {n: s.joints[n] for n in names}; s.joints = {n: (h, t, q if q in names else 'root') for n, (h, t, q) in top.items()}
    s.poses = [(n, {b: q for b, q in d.items() if b in names}, Vector()) for n, d, l in s.poses]
    a = s.joints[shoulders + 'L'][0]; a = Vector((0, a.y, a.z))
    s.p = (s.p - np.array(a)) * np.array([1, chord, 1]) + np.array(a)
    return s.turn(Rx(pitch) * k, a, at)

def atlas(a, b):
    """Two pictures side by side; returns it and the functions that move each skin's uvs."""
    n = max(a.shape[0], b.shape[0]); both = np.zeros((n, n * 2, 4))
    both[:, :n] = enlarge(a, n // a.shape[0]) if a.shape[0] < n else a; both[:, n:] = enlarge(b, n // b.shape[0]) if b.shape[0] < n else b
    def move(s, k): s.uv = [tuple(((x % 1 if x != 1 else 1) * .5 + k * .5, y) for x, y in u) for u in s.uv]
    return both, move

def loon():
    obs, _ = source('loon'); look = picture(obs[0]); g = grey(look); look[..., :3] = g * np.array([.98, 1, 1.02]) * np.clip(g * 2.2, .35, 1.15)
    s = Skin(weld(obs, 9000)); s.turn(Rz(45)); s.cut((s.p[:, 2] < -.036) | (s.p[:, 2] < -.02) & (s.p[:, 1] > .04) & (s.p[:, 1] < .15)); largest(s); s.turn(Rz(0), (.012, 0, 0))
    s.joints = {'root': (Vector((0, .03, .03)), Vector((0, .15, .03)), None), 'neck': (Vector((0, -.075, .085)), Vector((0, -.095, .14)), 'root'), 'head': (Vector((0, -.12, .14)), Vector((0, -.27, .02)), 'neck'), 'tail': (Vector((0, .15, .05)), Vector((0, .25, 0)), 'root')}
    y, z = s.p[:, 1], s.p[:, 2]; step = lambda a, b, v: np.clip((v - a) / (b - a), 0, 1) ** 2 * (3 - 2 * np.clip((v - a) / (b - a), 0, 1))
    up = step(.085, .125, z - (y + .06) * .3) * step(-.03, -.06, y); out_ = step(-.105, -.15, y)
    s.w = {'head': up.clip(0, 1) * out_, 'neck': np.maximum(up, out_) * (1 - up * out_), 'tail': step(.14, .2, y)}; s.w['head'] = np.where(y < -.15, 1, s.w['head']); s.w['neck'] = np.where(y < -.15, 0, s.w['neck'])
    s.w['root'] = (1 - s.w['head'] - s.w['neck'] - s.w['tail']).clip(0); s.smooth(4); plug(s)
    s.bend({'neck': Rx(8), 'head': Rx(-44)}); s.turn(Matrix.Identity(3) * 1.38)
    w, dark = crow_rig(); wings(w, 'shoulder', .62, 0, (0, -.05, .085), .72)
    both, move = atlas(look, dark); move(s, 0); move(w, 1); s.add(w); s.poses = w.poses; save('loon_d.png', both); export('loon', s, (9000, 2200))

def songbird():
    obs, _ = source('bunting'); look = picture(obs[0]); s = Skin(weld(obs, 60000)); y, z = s.p[:, 1], s.p[:, 2]
    s.cut((z < .2) & (y < 4.95)); largest(s); s.turn(Rz(-14) * .07, (.3, 4.7, .2)); J = lambda x, y, z: Rz(-14) @ (Vector((x, y, z)) - Vector((.3, 4.7, .2))) * .07
    s.joints = {'root': (J(.33, 4.7, .6), J(.33, 4.4, 1), None), 'neck': (J(.33, 4.38, 1.08), J(.3, 4.28, 1.3), 'root'), 'head': (J(.28, 4.28, 1.3), J(-.05, 4.02, 1.45), 'neck'), 'tail': (J(.24, 5.2, .35), J(.08, 5.75, -.4), 'root')}
    z = s.p[:, 2] - .4 * (s.p[:, 1] + .02); base = J(.33, 4.38, 1.0).z; t = np.clip((z - base + .003) / .022, 0, 1); t = t * t * (3 - 2 * t)
    s.w = {'head': np.clip(t * 2 - 1, 0, 1), 'neck': 1 - np.abs(t * 2 - 1)}; b = s.joints['tail'][0]; tail = np.clip((s.p[:, 1] - b.y) / .012, 0, 1); s.w['tail'] = tail; s.w['root'] = (1 - s.w['head'] - s.w['neck'] - tail).clip(0); s.smooth(6); plug(s)
    s.bend({'neck': Rz(32), 'head': Rz(41)})
    w, dark = finch_rig(); dark[..., :3] = grey(dark) * np.array([1.15, 1, .8]) * .85 + .03; wings(w, 'shoulder', .125, -40, (0, J(.33, 4.42, 1).y, J(.33, 4.42, 1).z))
    both, move = atlas(look, dark); move(s, 0); move(w, 1)
    # Legs: a shin and four toes each, coloured from the beak.
    leg = Skin(); leg.p = np.zeros((0, 3)); leg.f = []; leg.uv = []; leg.w = {'legL': np.zeros(0), 'legR': np.zeros(0)}; spot = (.997, .994)
    both[-16:, -16:] = (.5, .36, .26, 1)
    def tube(a, b, r0, r1, bone):
        a, b = Vector(a), Vector(b); d = (b - a).normalized(); u = d.orthogonal().normalized(); v = d.cross(u); n = len(leg.p)
        ring = [tuple(c + (u * math.cos(k * 1.2566) + v * math.sin(k * 1.2566)) * r) for c, r in ((a, r0), (b, r1)) for k in range(5)]
        leg.p = np.vstack([leg.p, ring]); leg.f += [(n + k, n + (k + 1) % 5, n + 5 + (k + 1) % 5, n + 5 + k) for k in range(5)]; leg.uv += [(spot,) * 4] * 5
        for q in leg.w: leg.w[q] = np.concatenate([leg.w[q], np.full(10, float(q == bone))])
    for side, q in ((1, 'legL'), (-1, 'legR')):
        hip, foot = Vector((side * .009, .003, .006)), Vector((side * .011, -.007, -.0155)); tube(hip, foot, .0012, .0009, q)
        for a, l in ((-28, .011), (0, .014), (28, .011), (180, .010)): tube(foot, foot + Vector((math.sin(math.radians(a)) * side, -math.cos(math.radians(a)), -.08)) * l, .0009, .0005, q)
        leg.joints[q] = (hip, foot, 'root')
    s.add(w); s.add(leg); s.poses = w.poses; s.turn(Matrix.Identity(3), (0, 0, -.0165)); s.eyes(-.0411, .1048, .0033); save('songbird_d.png', both); export('songbird', s, (7000, 1500))

def finch_rig():
    part = {'Root_M': 'pelvis', 'Chest_M': 'spine'}
    for q in 'LR': part.update({f'bd_Shoulder_{q}': 'shoulder' + q, f'Elbow_{q}': 'elbow' + q, f'Wrist_{q}': 'wrist' + q, f'IndexFinger1_{q}': 'finger' + q})
    s, look = rigged('finch', lambda n: part.get(n.rsplit('_', 1)[0]), Matrix.Identity(3) * .0103, clips={f'flap{k}': k * 2.3 for k in range(8)}, root='Root_M_02')
    s.poses.append(('glide', {b: s.poses[2][1][b].slerp(s.poses[6][1][b], .35) for b in s.joints}, Vector()))
    return s, look

def raptor():
    obs, _ = source('buzzard'); look = picture(obs[0]); s = Skin(weld(obs, 40000, 2e-5)); s.turn(Rz(-4), (.085, 0, .3))
    x, y, z = s.p.T
    s.cut((z < -.13) | (z < -.06) & (y < -.02) & (np.abs(x) < .13) | (z < -.09) & (y < .12)); largest(s); plug(s, look)
    s.keep([min(s.p[i, 0] for i in f) < 0 for f in s.f]); s.p[:, 0] = np.minimum(s.p[:, 0], 0); x, y, z = s.p.T
    def on(px, py): d = np.hypot(x - px, y - py); near = d < .035; return Vector((px, py, z[near].mean() if near.any() else 0))
    A, B, C, D = on(-.07, .03), on(-.19, .1), on(-.34, -.06), on(-.46, .44)
    s.joints = {'root': (Vector((0, .05, .05)), Vector((0, -.1, .08)), None), 'head': (Vector((0, -.17, .1)), Vector((0, -.27, .1)), 'root'), 'tail': (Vector((0, .27, 0)), Vector((0, .57, -.05)), 'root'), 'shoulderR': (A, B, 'root'), 'elbowR': (B, C, 'shoulderR'), 'wristR': (C, D, 'elbowR')}
    w = s.near(['shoulderR', 'elbowR', 'wristR'], 3)
    inner = np.clip((-x - .06) / .07, 0, 1); inner = np.where(y > .3, np.where(x > -.27, 0, 1), inner)
    s.w = {n: v * inner for n, v in w.items()}; s.w['tail'] = (1 - inner) * np.clip((y - .22) / .1, 0, 1); s.w['head'] = (1 - inner) * np.clip((-.12 - y) / .06, 0, 1); s.w['root'] = (1 - inner - s.w['tail'] - s.w['head']).clip(0); s.smooth(8)
    n = lambda a, b: (b - a).normalized()
    def face(bone):  # the wing's own plane at this joint
        q = s.p[s.w[bone] > .6]; q = q - q.mean(0); v = Vector(np.linalg.svd(q, full_matrices=False)[2][2]); return v if v.z > 0 else -v
    t1, t2, t3 = aim(n(A, B), (-.95, .2, .06), face('shoulderR')), aim(n(B, C), (-.93, -.36, .05), face('elbowR')), aim(n(C, D), (-.93, .36, .1), face('wristR'))
    s.bend({'shoulderR': t1, 'elbowR': t1.transposed() @ t2, 'wristR': t2.transposed() @ t3})
    m = Skin(); m.p = s.p * np.array([-1, 1, 1]); m.f = [f[::-1] for f in s.f]; m.uv = [u[::-1] for u in s.uv]; m.w = {k.replace('R', 'L') if k[-1] == 'R' else k: v for k, v in s.w.items()}
    m.joints = {k[:-1] + 'L': (Vector((-h.x, h.y, h.z)), Vector((-t.x, t.y, t.z)), q[:-1] + 'L' if q[-1] == 'R' else q) for k, (h, t, q) in s.joints.items() if k[-1] == 'R'}
    s.add(m); k = .68 / np.abs(s.p[:, 0]).max(); s.turn(Matrix.Identity(3) * k)
    def pose(label, a, b, c, sweep=0):
        d = {}
        for q, g in (('L', 1), ('R', -1)): d['shoulder' + q] = (Ry(-a * g) @ Rz(sweep * g)).to_quaternion(); d['elbow' + q] = Ry(-b * g).to_quaternion(); d['wrist' + q] = (Ry(-c * g) @ Rz(sweep * 2 * g)).to_quaternion()
        s.poses.append((label, d, Vector()))
    for i in range(8):
        a = math.cos(i / 8 * math.tau) * 34 + 6; b = math.cos((i / 8 - .06) * math.tau) * 38 + 6; c = math.cos((i / 8 - .14) * math.tau) * 46 + 6; pose(f'flap{i}', a, b, c, max(0, math.sin(i / 8 * math.tau)) * 7)
    pose('glide', 7, 7, 12); save('raptor_d.jpg', look[..., :3] * np.array([.95, .85, .74])); export('raptor', s, (9000, 1800))

def hare():
    part = {'Root_M': 'pelvis', 'Tail0_M': 'tail', 'Spine1_M': 'spine1', 'Spine2_M': 'spine2', 'Chest_M': 'chest', 'Neck_M': 'neck', 'Head_M': 'head', 'Nose_M': 'nose'}
    for q in 'LR': part.update({f'backHip_{q}': 'hip' + q, f'backKnee_{q}': 'knee' + q, f'backAnkle_{q}': 'hock' + q, f'backToes_{q}': 'paw' + q, f'frontHip_{q}': 'arm' + q, f'frontKnee_{q}': 'elbow' + q, f'frontAnkle_{q}': 'hand' + q, f'Ear_{q}': 'ear' + q, f'Ear1_{q}': 'earmid' + q})
    s, look = rigged('rabbit', lambda n: part.get(n.rsplit('_', 1)[0]), Matrix.Identity(3) * .0195, clips={f'run{k}': k * 1.04 for k in range(10)}, root='Root_M_02')
    s.turn(Matrix.Identity(3), (0, s.p[:, 1].mean(), s.p[:, 2].min()))
    c = enlarge(look[..., :3], 2048 // look.shape[0]); g = grey(c); c = (g * .62 + c * .38) * np.array([.8, .77, .7])
    back = lambda P: [((0, 1, -.25), np.ones(P.shape[:2]))]
    c, n = fur(s, c, back, 2048, .012, .0011, .38); save('hare_d.jpg', c); save('hare_n.jpg', n); s.poses = [(n, d, Vector((0, 0, -s.lowest(d)))) for n, d, _ in s.poses]; print('FEET', [round(p[2].z, 3) for p in s.poses]); s.eyes(-.148, .355, .0085); export('hare', s, (2578, 800))

def deer():
    obs, _ = source('deer'); look, bumps = picture(obs[0]), picture(obs[0], 'normal'); s = Skin(weld(obs))
    V = lambda x, y, z: Vector((x, y, z))
    s.joints = {'pelvis': (V(0, .42, .78), V(0, .28, .79), None), 'spine1': (V(0, .28, .79), V(0, .12, .78), 'pelvis'), 'spine2': (V(0, .12, .78), V(0, -.05, .76), 'spine1'), 'chest': (V(0, -.05, .76), V(0, -.2, .74), 'spine2'),
        'neck1': (V(0, -.2, .75), V(0, -.285, .82), 'chest'), 'neck2': (V(0, -.285, .82), V(0, -.35, .9), 'neck1'), 'neck3': (V(0, -.35, .9), V(0, -.4, .97), 'neck2'), 'head': (V(0, -.4, .97), V(0, -.64, .9), 'neck3'), 'jaw': (V(0, -.46, .925), V(0, -.62, .865), 'head'), 'tail': (V(0, .575, .81), V(0, .64, .73), 'pelvis')}
    for q, g in (('L', 1), ('R', -1)):
        s.joints.update({'ear' + q: (V(g * .06, -.385, 1.0), V(g * .16, -.36, 1.05), 'head'), 'scapula' + q: (V(g * .07, -.09, .8), V(g * .1, -.2, .6), 'chest'), 'humerus' + q: (V(g * .1, -.2, .6), V(g * .1, -.09, .51), 'scapula' + q), 'radius' + q: (V(g * .1, -.09, .51), V(g * .1, -.125, .3), 'humerus' + q), 'cannon' + q: (V(g * .1, -.125, .3), V(g * .105, -.12, .07), 'radius' + q), 'hoof' + q: (V(g * .105, -.12, .07), V(g * .11, -.17, .005), 'cannon' + q),
            'femur' + q: (V(g * .07, .45, .74), V(g * .115, .39, .56), 'pelvis'), 'tibia' + q: (V(g * .115, .39, .56), V(g * .105, .595, .37), 'femur' + q), 'hock' + q: (V(g * .105, .595, .37), V(g * .11, .61, .07), 'tibia' + q), 'toe' + q: (V(g * .11, .61, .07), V(g * .115, .56, .005), 'hock' + q)})
    x, y, z = s.p.T; band = lambda v, a, b: np.clip((v - a) / (b - a), 0, 1)
    # The trunk shares by position along the spine; legs take over below the belly line.
    along = [('head', -.40), ('neck3', -.375), ('neck2', -.315), ('neck1', -.24), ('chest', -.1), ('spine2', .04), ('spine1', .2), ('pelvis', .36)]
    axis = np.where(y < -.2, y - (z - .75) * .55 + .0, y); knots = [-.5, -.405, -.335, -.25, -.1, .04, .2, .36]
    s.w = {n: np.zeros(len(s.p)) for n in s.joints}
    for k, (n, _) in enumerate(along):
        pts = np.zeros(len(knots)); pts[k] = 1; s.w[n] = np.interp(axis, knots, pts)
    def take(names, amount):
        for n in s.w: s.w[n] = s.w[n] * (1 - amount)
        for n, v in s.near(names, 5).items(): s.w[n] += v * amount
    for q, g in (('L', 1), ('R', -1)):
        side = band(x * g, .005, .05)
        front = band(y, .12, .02) * band(y, -.3, -.22) * band(z, .66, .5) * side; take(['humerus' + q, 'radius' + q, 'cannon' + q, 'hoof' + q], front)
        sh = band(y, .06, -.02) * band(y, -.27, -.2) * band(z, .5, .58) * band(z, .84, .72) * band(x * g, .05, .1) * .65; s.w = {n: v * (1 - sh) for n, v in s.w.items()}; s.w['scapula' + q] += sh
        hind = band(y, .28, .4) * band(z, .76, .58) * side; take(['femur' + q, 'tibia' + q, 'hock' + q, 'toe' + q], hind)
        ear = band(x * g, .06, .085) * (z > .95) * (z < 1.065) * (y > -.45); s.w = {n: v * (1 - ear) for n, v in s.w.items()}; s.w['ear' + q] += ear
    t = band(y, .585, .61) * band(z, .68, .72); s.w = {n: v * (1 - t) for n, v in s.w.items()}; s.w['tail'] += t
    s.smooth(5); head = (z > 1.0) & (np.abs(x) < .06) | (z > 1.062) | (y < -.5); s.w = {n: np.where(head, float(n == 'head'), v) for n, v in s.w.items()}
    jaw = band(.89 - z, 0, .012) * band(y, -.47, -.53); s.w = {n: v * (1 - jaw) for n, v in s.w.items()}; s.w['jaw'] += jaw
    # A slightly longer neck than the sculpt: grazing has to reach the ground.
    s.bend({}, {'neck2': V(0, -.018, .022), 'neck3': V(0, -.018, .022), 'head': V(0, -.01, .012)})
    def flow(P):
        leg = np.clip((.6 - P[..., 2]) / .12, 0, 1); neck = np.clip((-.2 - P[..., 1]) / .1, 0, 1) * (1 - leg); yield (0, .25, -1), leg; yield (0, .75, -.75), neck; yield (0, 1, -.3), 1 - leg - neck
    def bare(P):
        nose = np.clip((-.63 - P[..., 1]) / .02, 0, 1); horn = np.clip((P[..., 2] - 1.1) / .02, 0, 1); hoof = np.clip((.035 - P[..., 2]) / .01, 0, 1)
        eye = np.exp(-((np.abs(P[..., 0]) - .05) ** 2 + (P[..., 1] + .54) ** 2 + (P[..., 2] - 1.03) ** 2) / .00035) * 0; return np.clip(nose + horn + hoof + eye, 0, 1)
    c = enlarge(look[..., :3], 2); b = enlarge(bumps[..., :3], 2) if bumps is not None else None
    g = grey(c); c = c * .72 + g * np.array([1.06, 1, .9]) * .28
    c, n = fur(s, c, flow, 2048, .022, .0022, .3, bare, b); save('deer_d.jpg', c); save('deer_n.jpg', n); horned = len(s.p); s.eyes(-.534, 1.031, .0165); export('deer', s, (13232, 4200, 1100))
    # The hind: no antlers.
    s.keep([f[0] < horned for f in s.f])
    for g in (1, -1):
        horn = ((s.p[:, 2] > 1.125) | (s.p[:, 2] > 1.112) & (s.p[:, 1] < -.44)) & (s.p[:, 0] * g > 0); foot = s.p[horn & (s.p[:, 2] < 1.13)].mean(0); s.p[horn] = (foot[0] * .8, foot[1], 1.104)
    s.keep([len({tuple(np.round(s.p[i], 5)) for i in f}) > 2 for f in s.f]); s.eyes(-.534, 1.031, .0165); export('hind', s, (12000, 3800, 1000))

def minnow():
    obs, _ = source('minnow'); obs = [o for o in obs if len(o.data.polygons) > 20]; look = picture(obs[0]); s = Skin(weld(obs, 3000)); largest(s)
    s.turn(Rz(90)); mid = (s.p.max(0) + s.p.min(0)) / 2; L = np.ptp(s.p[:, 1]); s.turn(Matrix.Identity(3) * (.085 / L), (np.median(s.p[:, 0]), mid[1], np.median(s.p[:, 2])))
    ys = np.linspace(-.0425, .0425, 12); line = np.interp(s.p[:, 1], ys, [np.median(s.p[np.abs(s.p[:, 1] - a) < .006, 0]) for a in ys]); s.p[:, 0] -= line; s.p[:, 0] *= 1.2  # the specimen has sunk in
    at = [-.018, -.002, .012, .025]; names = ['root', 'mid', 'rear', 'fin']
    for k, n in enumerate(names): s.joints[n] = (Vector((0, at[k], 0)), Vector((0, at[k] + .012, 0)), names[k - 1] if k else None)
    for k, n in enumerate(names): e = np.zeros(4); e[k] = 1; s.w[n] = np.interp(s.p[:, 1], [-.02, .003, .016, .03], e)
    save('minnow_d.jpg', np.clip(look[..., :3], 0, 1) ** .5 * .45 + np.array([.62, .68, .66]) * .6)  # a silver fish: the scan's brown is lost over the stones; export('minnow', s, (1600, 260))

def damselfly():
    obs, _ = source('damselfly'); wing = [o for o in obs if 'Material2' in o.data.materials[0].name]; rest = [o for o in obs if o not in wing]
    skin_, veins = picture(rest[0]), picture(wing[0], 'Color'); alpha = None
    for n in wing[0].data.materials[0].node_tree.nodes:
        if n.type == 'TEX_IMAGE' and any(l.to_socket.name in ('A', 'Value') for x in n.outputs for l in x.links): alpha = pixels(n.image)
    s = Skin(weld(rest, 9000)); parts = [Skin(weld([o])) for o in wing]; [p.turn(Rz(180)) for p in [s] + parts]; parts.sort(key=lambda p: p.p[:, 1].mean())
    k = .058 / np.ptp(s.p[:, 1]); mid = np.array([0, s.p[:, 1].min() + .25 * np.ptp(s.p[:, 1]), np.median(s.p[:, 2])])
    s.joints = {'root': (Vector((0, 0, 0)), Vector((0, .1, 0)), None)}; s.w = {'root': np.ones(len(s.p))}; s.turn(Matrix.Identity(3) * k, mid)
    tail = s.joints['tail'] = (Vector((0, .008, 0)), Vector((0, .04, 0)), 'root'); t = np.clip((s.p[:, 1] - .006) / .01, 0, 1); s.w = {'root': 1 - t, 'tail': t}
    pic = alpha if alpha is not None else veins; print('WING PIC', pic.shape, pic[..., :3].mean(), pic[..., 3].mean(), 'veins', veins is not None)
    both, move = atlas(skin_, np.dstack([np.clip(grey(veins) * .5 + .4, 0, 1) * np.array([.9, .95, 1]), pic[..., 3]])); both[:, :both.shape[1] // 2, 3] = 1
    n = both.shape[0]; both[int(n * .7):int(n * .76), n + int(n * .08):n + int(n * .19), 3] = 0  # loose hairs of the head share the wing picture
    move(s, 0)
    for i, p in enumerate(parts):
        p.w = {}; p.turn(Matrix.Identity(3) * k, mid); move(p, 1)
        for q, g in (('L', 1), ('R', -1)):
            mask = p.p[:, 0] * g > 0; n = f'wing{i}{q}'; p.w[n] = mask.astype(float); near = p.p[mask]; h = near[np.argsort(near[:, 1])[:4]].mean(0); far = near[near[:, 1].argmax()]
            p.joints[n] = (Vector(h), Vector(far), 'root')
        s.add(p)
    save('damselfly_d.png', both); export('damselfly', s, (9500, 900))

def moth():
    n = 512; v, u = np.mgrid[0:n, 0:n] / n; rng = np.random.default_rng(3)
    P = np.dstack([u * 9, v * 9, np.zeros_like(u)]); grain = noise(P * 6, 1) * .5 + noise(P * 2, 2) * .5; r = np.hypot(u, v - .2) + .05 * noise(P * .7, 4)
    bands = .5 + .5 * np.sin(r * 34 + 3 * noise(P * .5, 7)); tone = .34 + .22 * grain + .14 * bands - .16 * np.exp(-((r - .62) / .03) ** 2) - .2 * np.exp(-((u - .42) ** 2 + (v - .42) ** 2) / .0016)
    tone = np.where(r > .9, tone * .7, tone); save('moth_d.jpg', np.dstack([tone * 1.05, tone * .88, tone * .66]))
    s = Skin(); s.p = np.zeros((0, 3)); s.f = []; s.uv = []; s.w = {k: np.zeros(0) for k in ('root', 'wingL', 'wingR')}
    s.joints = {'root': (Vector((0, 0, 0)), Vector((0, .01, 0)), None), 'wingL': (Vector((.0015, -.002, .0015)), Vector((.016, 0, .002)), 'root'), 'wingR': (Vector((-.0015, -.002, .0015)), Vector((-.016, 0, .002)), 'root')}
    def patch(points, uvs, faces, bone): b = len(s.p); s.p = np.vstack([s.p, points]); s.f += [tuple(i + b for i in f) for f in faces]; s.uv += [tuple(uvs[i] for i in f) for f in faces]; s.w.update({k: np.concatenate([w, np.full(len(points), float(k == bone))]) for k, w in s.w.items()})
    def hermite(t, v):
        k = min(int(t), len(v) - 2); f = t - k; m = [v[1] - v[0]] + [(v[i + 1] - v[i - 1]) / 2 for i in range(1, len(v) - 1)] + [v[-1] - v[-2]]
        return v[k] * (1 + 2 * f) * (1 - f) ** 2 + m[k] * f * (1 - f) ** 2 + v[k + 1] * f * f * (3 - 2 * f) + m[k + 1] * f * f * (f - 1)
    for g, bone in ((1, 'wingL'), (-1, 'wingR')):
        for lead, trail, z0, uv0 in (([(0, -.002), (.008, -.0065), (.0165, -.0075), (.0175, -.005)], [(0, .001), (.008, .003), (.015, .003), (.0175, -.003)], .0016, 0), ([(0, .0), (.006, .0), (.011, .001), (.0125, .004)], [(0, .004), (.005, .0095), (.0095, .0105), (.0125, .006)], .0011, .0)):
            pts, uvs = [], []
            for i in range(9):
                a, b = (np.array([hermite(i / 8 * 3, [q[c] for q in side]) for c in (0, 1)]) for side in (lead, trail))
                for t in (0, .5, 1): q = a * (1 - t) + b * t; pts.append((q[0] * g, q[1], z0 + .0012 * math.sin(i / 8 * 3))); uvs.append((i / 8 * .95 + .02, t * .9 + .05))
            f = [(i * 3 + j, i * 3 + j + 1, i * 3 + j + 4, i * 3 + j + 3) for i in range(8) for j in range(2)]; patch(pts, uvs, f if g < 0 else [q[::-1] for q in f], bone)
    rings = [(-.0085, .0007), (-.007, .0018), (-.004, .0026), (0, .0025), (.004, .0021), (.009, .0012), (.011, .0003)]; pts = [(r * math.cos(k * math.tau / 8), y, r * .9 * math.sin(k * math.tau / 8)) for y, r in rings for k in range(8)]
    patch(pts, [(.1 + .1 * k / 8, .2 + .1 * i) for i in range(len(rings)) for k in range(8)], [(i * 8 + k, i * 8 + (k + 1) % 8, i * 8 + 8 + (k + 1) % 8, i * 8 + 8 + k) for i in range(len(rings) - 1) for k in range(8)], 'root')
    export('moth', s, (400,))

os.makedirs(out, exist_ok=True)
for f in (crow, loon, songbird, raptor, hare, deer, minnow, damselfly, moth):
    if len(args) == 2 or f.__name__ in args[2:]: fresh(); f()
