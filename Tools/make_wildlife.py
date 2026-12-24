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

    def eyes(s, y, z, r, iris=False, sunk=.45):
        """A glossy ball in each eye socket. Uvs past 1.5 mark it for the second material; its picture (eye_d.png) holds an iris round a black middle, all that is used without `iris`."""
        near = s.p[np.hypot(s.p[:, 1] - y, s.p[:, 2] - z) < r * 1.5, 0]
        for g in (1, -1):
            wide = np.sort(near * g)[-4:].mean() - r * sunk
            n = len(s.p); ring = [(a, b) for a in range(1, 6) for b in range(10)]
            ball = [(0, 0, 1), (0, 0, -1)] + [(math.sin(a * math.pi / 6) * math.cos(b * math.tau / 10), math.sin(a * math.pi / 6) * math.sin(b * math.tau / 10), math.cos(a * math.pi / 6)) for a, b in ring]
            f = [(0, 2 + b, 2 + (b + 1) % 10) for b in range(10)] + [(1, 42 + (b + 1) % 10, 42 + b) for b in range(10)] + [(2 + a * 10 + b, 12 + a * 10 + b, 12 + a * 10 + (b + 1) % 10, 2 + a * 10 + (b + 1) % 10) for a in range(4) for b in range(10)]
            lid = np.array([1, 1, .74 if iris else 1])   # between its lids an eye is no circle
            if iris: f = [q for q in f if sum(ball[i][0] for i in q) * g > .1 * len(q)]  # only the side that shows
            s.p = np.vstack([s.p, np.array(ball) * r * lid + (g * wide, y, z)]); s.f += [tuple(i + n for i in q) for q in f]; s.uv += [tuple(tuple(2.5 + ball[i][k] * lid[k] * (.5 if iris else .1) for k in (1, 2)) for i in q) for q in f]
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
            tone = [grey(look)[int(v * look.shape[0]) % look.shape[0], int(u * look.shape[1]) % look.shape[1]] for _, (u, v) in loop]; one = loop[int(np.argsort(tone)[len(tone) * 4 // 5])][1]
       
        for (a, _), (b, _) in zip(loop, loop[1:] + loop[:1]): skin.f.append((b, a, c)); skin.uv.append((one, (one[0] + .001, one[1]), (one[0], one[1] + .001)))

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

def spread(skin, n, values):
    """Values of the points laid out over the n x n picture, and where the skin covers it."""
    P = np.zeros((n, n, values.shape[1]), np.float32); hit = np.zeros((n, n), bool)
    for f, uv in zip(skin.f, skin.uv):
        for k in range(1, len(f) - 1):
            t = np.array([uv[0], uv[k], uv[k + 1]]) * n - .5; q = values[[f[0], f[k], f[k + 1]]]
            lo = np.maximum(np.floor(t.min(0)).astype(int) - 1, 0); hi = np.minimum(np.ceil(t.max(0)).astype(int) + 2, n)
            if (hi <= lo).any(): continue
            x, y = np.meshgrid(np.arange(lo[0], hi[0]), np.arange(lo[1], hi[1])); a, b, c = t
            D = (b[0] - a[0]) * (c[1] - a[1]) - (c[0] - a[0]) * (b[1] - a[1])
            if abs(D) < 1e-9: continue
            u = ((x - a[0]) * (c[1] - a[1]) - (c[0] - a[0]) * (y - a[1])) / D; v = ((b[0] - a[0]) * (y - a[1]) - (x - a[0]) * (b[1] - a[1])) / D
            m = (u > -.15) & (v > -.15) & (u + v < 1.15) & ~(hit[y, x] & ((u < 0) | (v < 0) | (u + v > 1)))
            P[y[m], x[m]] = (q[0] + u[..., None] * (q[1] - q[0]) + v[..., None] * (q[2] - q[0]))[m]; hit[y[m], x[m]] = True
    return P.astype(float), hit

def hairs(P, N, lie, width, length, seed, wild=.35):
    """Strokes 0..1 that follow the skin: noise averaged along the coat's direction where it touches it. P, N, lie: k x 3."""
    t = lie - (lie * N).sum(1)[:, None] * N; t /= np.linalg.norm(t, axis=1)[:, None].clip(1e-6); side = np.cross(N, t)
    turn = (noise(P / (length * 1.3), seed + 9) - .5)[:, None] * 2 * wild; t = t * np.cos(turn) + side * np.sin(turn)
    h = sum(noise((P + t * length * k) / width, seed) for k in np.linspace(-.5, .5, 17)) / 17
    return np.clip((h - .5) * 3 + .5, 0, 1)

def bumped(h, hit, k=2.2, normal=None):
    dy, dx = np.gradient(h * hit); N = np.stack([-dx * k, -dy * k, np.ones_like(h)], -1)
    if normal is not None: N[..., :2] += (normal[..., :2] * 2 - 1)
    return N / np.linalg.norm(N, axis=-1, keepdims=True) * .5 + .5

def fur(skin, colour, flow, size, length, width, contrast=.32, bare=None, normal=None):
    n = size; P, hit = spread(skin, n, skin.p); h = np.zeros((n, n))
    for d, share in flow(P):  # fields of one direction each, blended
        d = np.array(Vector(d).normalized()); a = np.array(Vector(d).orthogonal().normalized()); b = np.cross(d, a)
        wob = noise(P / (length * 2.5), 5)[..., None] * width * 5
        q = np.stack([P @ a, P @ b, P @ d], -1) + wob * np.array([1, .6, 0])
        s = noise(q / np.array([width, width, length]), 1) * .6 + noise(q / np.array([width * .5, width * .5, length * .6]), 2) * .4
        clump = noise(q / np.array([width * 5, width * 5, length * 2.5]), 3)
        h += (s * .75 + clump * .25) * share
    if bare is not None: h = h * (1 - bare(P)) + .5 * bare(P)
    return colour * (1 + (h[..., None] - .5) * 2 * contrast), bumped(h, hit, normal=normal)

# --- writing
def unity(q): return [q.x, -q.z, q.y, q.w]  # axis (-x, z, -y) with the angle reversed

def four(o):
    """At most four bones a point, shares that add up to one, no point without a face."""
    b = bmesh.new(); b.from_mesh(o.data); bmesh.ops.delete(b, geom=[v for v in b.verts if not v.link_faces], context='VERTS'); lay = b.verts.layers.deform.verify()
    for v in b.verts:
        top = sorted(v[lay].items(), key=lambda k: -k[1])[:4]; whole = sum(w for _, w in top) or 1; v[lay].clear()
        for k, w in top: v[lay][k] = w / whole
    b.to_mesh(o.data); b.free()

def darkest(picture, hit):
    """The middle of the blackest place of 32 x 32 points in a picture, as a uv."""
    block = np.where(hit.reshape(64, 32, 64, 32).all((1, 3)), picture.mean(2).reshape(64, 32, 64, 32).mean((1, 3)), 9); at = np.unravel_index(block.argmin(), block.shape); print('BLACK', at, block.min()); return (at[1] + .5) / 64, (at[0] + .5) / 64

def coloured(picture, hit, tone):
    """A place in a picture that has about this colour (0 to 255), as a uv."""
    size = len(picture); off = np.where(hit.ravel(), np.abs(picture - np.array(tone) / 255).sum(2).ravel(), 9); k = np.argsort(off)[:200]; y, x = divmod(int(k[100]), size); return (x + .5) / size, (y + .5) / size

def strands(o, joints, count, long, wide, rule, top=9, dark=None, pale=None):
    """Loose hairs over the near mesh, one thin triangle each in the colour of the coat below it, or the outline is as smooth as clay. `rule`: joint -> (share of the length, way the hair lies); `top`: height above which none grows (antlers); `dark`: a black place in the picture, for half of the hairs on the back."""
    s = Skin(o); s.joints = joints; body = np.array([v.normal for v in o.data.vertices]); rng = np.random.default_rng(5); n = len(s.p)
    eye = np.unique([i for f, u in zip(s.f, s.uv) if u[0][0] > 1.5 for i in f]).astype(int); coat = [(f, u) for f, u in zip(s.f, s.uv) if u[0][0] <= 1.5]
    F = np.array([(f[0], f[i], f[i + 1]) for f, _ in coat for i in range(1, len(f) - 1)]); T = np.array([(u[0], u[i], u[i + 1]) for f, u in coat for i in range(1, len(f) - 1)])
    area = np.linalg.norm(np.cross(s.p[F[:, 1]] - s.p[F[:, 0]], s.p[F[:, 2]] - s.p[F[:, 0]]), axis=1); up = body[F].mean(1)[:, 2]; area *= (.25 + np.clip(up + .4, 0, 1)) * (area > 8e-4 * np.linalg.norm(s.p[F] - s.p[np.roll(F, 1, 1)], axis=2).max(1)); k = rng.choice(len(F), count, p=area / area.sum()); a, b = rng.random((2, count)); fold = a + b > 1; a[fold], b[fold] = 1 - a[fold], 1 - b[fold]
    # (no hair on whiskers, which are needles)
    B = np.c_[1 - a - b, a, b]; on = lambda v: np.einsum('ij,ij...->i...', B, v[F[k]]); W = {j: on(w) for j, w in s.w.items()}; whole = sum(W.values()).clip(1e-9); P, N = on(s.p), on(body); N /= np.linalg.norm(N, axis=1)[:, None].clip(1e-9)
    size = sum(w * rule(j)[0] for j, w in W.items()) / whole; lie = sum(w[:, None] * np.array(rule(j)[1], float) for j, w in W.items()); lie -= (lie * N).sum(1)[:, None] * N; lie /= np.linalg.norm(lie, axis=1)[:, None].clip(1e-9)
    clear = np.linalg.norm(P[:, None] - s.p[eye][None], axis=2).min(1) > .012 if len(eye) else np.ones(count, bool); ok = clear & (size > .1) & (P[:, 2] < top); side = np.cross(N, lie); lie += side * rng.normal(0, .3, count)[:, None]
    tilt = rng.uniform(-1.4, 1.4, count)[:, None]; across = side * np.cos(tilt) + N * np.sin(tilt); L = (long * size * rng.uniform(.6, 1.3, count))[:, None]; half = wide / 2 * np.sqrt(size.clip(0))[:, None]; root = P - N * .001
    pts = np.stack([root + across * half, root - across * half, root + lie * L + N * L * rng.uniform(.08, .34, count)[:, None]], 1); ok &= np.linalg.norm(np.cross(pts[:, 1] - pts[:, 0], pts[:, 2] - pts[:, 0]), axis=1) > 6e-4 * L[:, 0]; pts = pts[ok]  # seen from its edge a hair has no face
    edge1, edge2 = s.p[F[k, 1]] - s.p[F[k, 0]], s.p[F[k, 2]] - s.p[F[k, 0]]; G = np.stack([edge1, edge2], 2); uv = np.einsum('ij,ijk->ik', B, T[k]); inv = np.linalg.pinv(G); step = lambda d: np.einsum('ij,ijk->ik', np.einsum('ijk,ik->ij', inv, d), np.stack([T[k, 1] - T[k, 0], T[k, 2] - T[k, 0]], 1)) * .25
    if dark: black = (N[:, 2] > .3) & (rng.random(count) < .5) & (W['head'] < .3 * whole); uv[black] = dark
    if pale: light = (np.abs(N[:, 2]) < .85) & (rng.random(count) < .22) & (W['head'] < .3 * whole) & (size > .6); uv[light] = pale
    U = np.stack([uv + step(across * half), uv - step(across * half), uv + step(lie * L)], 1)[ok]; m = len(pts)
    s.p = np.vstack([s.p, pts.reshape(-1, 3)]); s.w = {j: np.r_[w, np.repeat(W[j][ok], 3)] for j, w in s.w.items()}; s.f += [(n + 3 * i, n + 3 * i + 1, n + 3 * i + 2) for i in range(m)]; s.uv += [tuple(map(tuple, u)) for u in U]
    name = o.name; mats = list(o.data.materials); bpy.data.objects.remove(o); o = s.mesh(name); [o.data.materials.append(q) for q in mats]; o.data.polygons.foreach_set('material_index', [int(u[0][0] > 1.5) for u in s.uv])
    o.data.normals_split_custom_set_from_vertices(np.vstack([body, np.repeat(N[ok], 3, 0)]).tolist()); return o

def export(name, skin, counts, hair=None):
    """`counts`: triangles per LOD, `hair`: strands on the nearest."""
    bpy.ops.object.select_all(action='DESELECT')
    arm = bpy.data.armatures.new(name); rig = bpy.data.objects.new(name + '_rig', arm); bpy.context.scene.collection.objects.link(rig)
    bpy.context.view_layer.objects.active = rig; bpy.ops.object.mode_set(mode='EDIT')
    for n in skin.order():
        h, t, q = skin.joints[n]; b = arm.edit_bones.new(n); b.head = h; b.tail = t if (Vector(t) - Vector(h)).length > 1e-4 else Vector(h) + Z * .01
        if q: b.parent = arm.edit_bones[q]
    bpy.ops.object.mode_set(mode='OBJECT'); obs = [rig]; mats = [bpy.data.materials.new(n) for n in ([name, 'eye'] if any(u[0][0] > 1.5 for u in skin.uv) else [name])]
    for k, count in enumerate(counts):
        o = skin.mesh(f'{name}_LOD{k}'); [o.data.materials.append(m) for m in mats]; o.data.polygons.foreach_set('material_index', [int(u[0][0] > 1.5) for u in skin.uv]); thin(o, count); four(o); o = strands(o, skin.joints, *hair) if hair and not k else o; o.parent = rig; o.modifiers.new('Armature', 'ARMATURE').object = rig; obs.append(o)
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
    # It came with its beak wide open: the lower half swings up about the corner of the mouth.
    ahead, below = -.078 - s.p[:, 1], .1735 - s.p[:, 2]; shut = np.clip((np.degrees(np.arctan2(below, ahead)) - 10) / 15, 0, 1) * np.clip(ahead / .012, 0, 1) * (s.w['head'] > .5) * math.radians(47)
    s.p[:, 1], s.p[:, 2] = -.078 - (ahead * np.cos(shut) + below * np.sin(shut)), .1735 - (below * np.cos(shut) - ahead * np.sin(shut))
    # Its eyes were red.
    c = look.copy(); c[..., :3] *= 1.15; red = np.clip((c[..., 0] / c[..., 2].clip(.02) - 1.25) / .3, 0, 1)[..., None]; c[..., :3] += red * (.03 - c[..., :3]); save('crow_d.png', c); export('crow', s, (2208, 700))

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
    s.w = {'head': np.clip(t * 2 - 1, 0, 1), 'neck': 1 - np.abs(t * 2 - 1)}; b = s.joints['tail'][0]; tail = np.clip((s.p[:, 1] - b.y) / .012, 0, 1); s.w['tail'] = tail; s.w['root'] = (1 - s.w['head'] - s.w['neck'] - tail).clip(0); s.smooth(6); plug(s, look)
    s.bend({'neck': Rz(32), 'head': Rz(41)})
    w, dark = finch_rig(); pale = np.clip((grey(dark)[..., 0] - .05) / .4, 0, 1)
    # The arm had one even colour: rows of small dark feathers with buff rims, as on the body. The quills are dark above, silvery below (the lower part of the picture).
    n = len(pale); Y, X = np.mgrid[:n, :n] / n; row = Y * 40; col = X * 30 + .5 * (np.floor(row) % 2); rim = np.abs(row % 1 - .25 - 2.2 * (col % 1 - .5) ** 2); below = (Y < .3) & (X < .74)
    pale = np.where((pale > .93) & ~below, .22 + .75 * np.exp(-(rim / .13) ** 2), pale ** np.where(below, 1.2, 1.5)); dark[..., :3] = np.where(below[..., None], np.array([74, 66, 58]) / 255 + pale[..., None] * np.array([92, 88, 80]) / 255, np.array([50, 39, 30]) / 255 + pale[..., None] * np.array([112, 92, 66]) / 255)
    wings(w, 'shoulder', .125, -40, (0, J(.33, 4.42, 1).y, J(.33, 4.42, 1).z))
    both, move = atlas(look, dark); move(s, 0); move(w, 1)
    # Legs: a shin and four toes each, coloured from the beak.
    leg = Skin(); leg.p = np.zeros((0, 3)); leg.f = []; leg.uv = []; leg.w = {'legL': np.zeros(0), 'legR': np.zeros(0)}; spot = (.997, .994)
    both[-16:, -16:] = (.5, .36, .26, 1)
    def tube(a, b, r0, r1, bone):
        a, b = Vector(a), Vector(b); d = (b - a).normalized(); u = d.orthogonal().normalized(); v = d.cross(u); n = len(leg.p)
        ring = [tuple(c + (u * math.cos(k * 1.2566) + v * math.sin(k * 1.2566)) * r) for c, r in ((a, r0), (b, r1)) for k in range(5)]
        leg.p = np.vstack([leg.p, ring]); leg.f += [(n + k, n + (k + 1) % 5, n + 5 + (k + 1) % 5, n + 5 + k) for k in range(5)]; leg.uv += [tuple((spot[0] + a, spot[1] + b) for a, b in ((-.001, -.001), (.001, -.001), (.001, .001), (-.001, .001)))] * 5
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
    s.cut((z < -.13) | (z < -.06) & (y < -.02) & (np.abs(x) < .13) | (z < -.09) & (y < .12)); largest(s)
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
    # The stand held the bird by its belly and the wings hung free of the flanks: seen from below it was hollow and notched. The breast is its back turned over, the gap is closed with the wing's own inner feathers.
    F = [list(f) for f in s.f]; at = np.array([s.p[f].mean(0) for f in F]); up = np.array([np.cross(s.p[f[1]] - s.p[f[0]], s.p[f[2]] - s.p[f[0]])[2] for f in F]) > 0; own = np.array([(s.w['root'] + s.w['head'])[f].mean() for f in F])
    def copied(faces, move, bones, turned):
        q = Skin(); q.uv = [s.uv[i][::-1] if turned else s.uv[i] for i in faces]; q.f = [tuple(F[i][::-1] if turned else F[i]) for i in faces]; q.p = move(s.p); q.w = bones(s.w); q.keep([True] * len(faces)); return q
    print('BODY', at[own > .5].min(0).round(3), at[own > .5].max(0).round(3)); back = np.nonzero((own > .5) & up)[0]; rim = np.percentile(at[back, 2], 32)
    breast = copied(back, lambda p: np.c_[p[:, :2], rim - .7 * (p[:, 2] - rim)], lambda w: w, True)
    inner = [copied(np.nonzero((np.abs(at[:, 0] - g * .245) < .065) & (at[:, 1] > .0))[0], lambda p, g=g: p + np.array([-g * .10, .004, -.004]), lambda w, g=g: {n: (w['root'] * 0 + 1.) * (n == ('shoulderL' if g > 0 else 'shoulderR')) for n in w}, False) for g in (1, -1)]
    [s.add(q) for q in (breast, *inner)]
    def pose(label, a, b, c, sweep=0):
        d = {}
        for q, g in (('L', 1), ('R', -1)): d['shoulder' + q] = (Ry(-a * g) @ Rz(sweep * g)).to_quaternion(); d['elbow' + q] = Ry(-b * g).to_quaternion(); d['wrist' + q] = (Ry(-c * g) @ Rz(sweep * 2 * g)).to_quaternion()
        s.poses.append((label, d, Vector()))
    for i in range(8):
        a = math.cos(i / 8 * math.tau) * 34 + 6; b = math.cos((i / 8 - .06) * math.tau) * 38 + 6; c = math.cos((i / 8 - .14) * math.tau) * 46 + 6; pose(f'flap{i}', a, b, c, max(0, math.sin(i / 8 * math.tau)) * 7)
    pose('glide', 7, 7, 12); save('raptor_d.jpg', look[..., :3] * np.array([.95, .85, .74])); export('raptor', s, (9000, 1800))

SITS = {'pelvis': -46, 'spine1': -46, 'spine2': -36, 'chest': -12, 'neck': -10, 'head': 0, 'nose': 0, 'tail': -8}
FEEDS = {'pelvis': -22, 'spine1': -8, 'spine2': 8, 'chest': 20, 'neck': 80, 'head': 74, 'nose': 74, 'tail': -20}   # the rump highest, the back falls to the shoulders, the mouth in the grass
def seat(s, high=.115, lean=SITS, reach=.004, paw=(-.62, -.78)):
    """A hare at rest: rump down on flat hind feet, fore legs straight under the chest. Turns about X, in the plane of y and z."""
    J = {n: np.array(j[0])[1:] for n, j in s.joints.items()}; spin = lambda a, v: np.array([v[0] * math.cos(a) - v[1] * math.sin(a), v[0] * math.sin(a) + v[1] * math.cos(a)])
    at, a = {}, {n: math.radians(v) for n, v in lean.items()}; toes = lambda n: (lambda p: p[np.argmax(np.linalg.norm(p, axis=1))])(s.p[s.w[n] > .8][:, 1:] - J[n]); down = np.array(paw)
    for n in s.order():
        if n[:3] == 'ear': continue
        q = s.joints[n][2]; at[n] = J[n] if q is None else at[q] + spin(a[q], J[n] - J[q])
        if n[:-1] in ('hip', 'arm'):  # two bones reach for the ground, the joint between them points forward (knee) or back (elbow)
            mid, end = ('knee', 'hock') if n[:-1] == 'hip' else ('elbow', 'hand'); mid += n[-1]; end += n[-1]; ground = J['pelvis'][1] - high
            to = np.array([at[n][0] + .006, ground + .020]) if mid[0] == 'k' else np.array([at[n][0] - reach, ground + np.hypot(*toes(end)) * -paw[1]])
            one, two = J[mid] - J[n], J[end] - J[mid]; l, m = np.hypot(*one), np.hypot(*two); way = to - at[n]; d = min(np.hypot(*way), (l + m) * .995); way = way / np.hypot(*way)
            bend = math.acos(np.clip((l * l + d * d - m * m) / (2 * l * d), -1, 1)) * (-1 if mid[0] == 'k' else 1); first = spin(bend, way); k = at[n] + first * l; second = at[n] + way * d - k
            turn = lambda v, w: math.atan2(v[0] * w[1] - v[1] * w[0], v @ w); a[n], a[mid] = turn(one, first), turn(two, second)
            if mid[0] == 'k': a[end] = turn(J['paw' + n[-1]] - J[end], np.array([-1, -.06])); a['paw' + n[-1]] = a[end]
            else: a[end] = turn(toes(end), down); print('SEAT', end, 'over the ground', round(at[n][1] + (way * d)[1] - to[1], 3))
    turns = {n: Quaternion((1, 0, 0), v) for n, v in a.items()}; run = s.poses[4][1]  # the ears stand on the head as they do in the run
    turns.update({n: turns['head'] @ run['head'].inverted() @ run[n] for n in s.joints if n[:3] == 'ear'}); return turns

# A bound at nine metres a second, 1.9 m long: hind feet push at 0, all four in the air and the body long, fore feet one after the other at .55, gathered, hind feet down ahead of where the fore feet stood.
# Toes from their shoulder or hip: moment, metres ahead, metres up, degrees the foot points ahead of straight down.
FORE = (.52, .11, 0, 25), (.64, -.115, 0, -40), (.72, -.15, .06, -85), (.85, -.07, .11, -70), (1, .05, .12, -10), (1.2, .175, .14, 52), (1.38, .19, .11, 55)
HIND = (.86, .20, 0, 55), (1.10, -.255, 0, -40), (1.2, -.29, .08, -68), (1.35, -.25, .16, -70), (1.5, -.10, .15, -20), (1.65, .08, .11, 35), (1.78, .20, .05, 58)
def bound(s, p):
    """One moment of it, p from 0 to 1, and how high the body is then above its rest."""
    J = {n: np.array(j[0])[1:] for n, j in s.joints.items()}; spin = lambda a, v: np.array([v[0] * math.cos(a) - v[1] * math.sin(a), v[0] * math.sin(a) + v[1] * math.cos(a)]); turn = lambda v, w: math.atan2(v[0] * w[1] - v[1] * w[0], v @ w)
    wave = lambda top: math.cos((p - top) * math.tau); round_, pitch = wave(.80), 8 * wave(.58); high = .250 + .016 * wave(.31) - J['pelvis'][1]
    a = {n: math.radians(v) for n, v in {'pelvis': .6 * pitch + 3 - 14 * round_, 'spine1': 3 + pitch - 4 * round_, 'spine2': 3 + pitch + 5 * round_, 'chest': 3 + pitch + 10 * round_, 'neck': 16 + .4 * pitch, 'head': 5, 'nose': 5, 'tail': -10 + 20 * wave(.3)}.items()}; at = {}
    def key(table, late):
        t = [k[0] + late for k in table]; t = [t[-1] - 1] + t + [t[0] + 1]; q = t[0] + (p - t[0]) % 1; return [np.interp(q, t, [k[i] for k in (table[-1], *table, table[0])]) for i in (1, 2, 3)]
    for n in s.order():
        if n[:3] == 'ear': continue
        q = s.joints[n][2]; at[n] = J[n] if q is None else at[q] + spin(a[q], J[n] - J[q])
        if n[:-1] not in ('hip', 'arm'): continue
        hind = n[0] == 'h'; mid, end, toe = [k + n[-1] for k in (('knee', 'hock', 'paw') if hind else ('elbow', 'hand', 'hand'))]; ahead, up, points = key(HIND if hind else FORE, (.03 if hind else .07) * (n[-1] == 'R'))
        tips = s.p[s.w[toe] > .8][:, 1:] - J[end]; tip = tips[np.argmax(np.linalg.norm(tips, axis=1))]; way = np.array((-math.sin(math.radians(points)), -math.cos(math.radians(points)))); a[end] = a[toe] = turn(tip, way)
        to = np.array((at[n][0] - ahead, up - high)) - way * np.hypot(*tip); one, two = J[mid] - J[n], J[end] - J[mid]; l, m = np.hypot(*one), np.hypot(*two); way = to - at[n]; d = min(np.hypot(*way), (l + m) * .995); short = np.hypot(*way) - d; way /= np.hypot(*way)
        first = spin(math.acos(np.clip((l * l + d * d - m * m) / (2 * l * d), -1, 1)) * (-1 if hind else 1), way); a[n], a[mid] = turn(one, first), turn(two, way * d - first * l)
        if up == 0 and short > .01: print('BOUND', p, n, 'too short by', round(short, 3))
    turns = {n: Quaternion((1, 0, 0), v) for n, v in a.items()}; run = s.poses[4][1]
    turns.update({n: turns['head'] @ run['head'].inverted() @ run[n] for n in s.joints if n[:3] == 'ear'}); return turns, Vector((0, 0, high))

def hare():
    """A rigged rabbit drawn out to a hare: long legs, neck and muzzle, big ears close together on the crown, narrow body; coat after photographs of Lepus europaeus."""
    part = {'Root_M': 'pelvis', 'Tail0_M': 'tail', 'Spine1_M': 'spine1', 'Spine2_M': 'spine2', 'Chest_M': 'chest', 'Neck_M': 'neck', 'Head_M': 'head', 'Nose_M': 'nose'}
    for q in 'LR': part.update({f'backHip_{q}': 'hip' + q, f'backKnee_{q}': 'knee' + q, f'backAnkle_{q}': 'hock' + q, f'backToes_{q}': 'paw' + q, f'frontHip_{q}': 'arm' + q, f'frontKnee_{q}': 'elbow' + q, f'frontAnkle_{q}': 'hand' + q, f'Ear_{q}': 'ear' + q, f'Ear1_{q}': 'earmid' + q})
    s, _ = rigged('rabbit', lambda n: part.get(n.rsplit('_', 1)[0]), Matrix.Identity(3) * .0195, clips={f'run{k}': k * 1.04 for k in range(10)}, root='Root_M_02')
    s.turn(Matrix.Identity(3), (0, s.p[:, 1].mean(), s.p[:, 2].min()))
    V = lambda x, y, z: Vector((x, y, z)); ease = lambda a, b, v: (lambda t: t * t * (3 - 2 * t))(np.clip((v - a) / (b - a), 0, 1))
    longer = {'spine1': V(0, -.012, 0), 'spine2': V(0, -.024, .002), 'chest': V(0, -.024, .002), 'neck': V(0, -.008, .008), 'head': V(0, -.016, .014)}   # a hare is long in the back
    for q in 'LR': longer.update({'elbow' + q: V(0, 0, -.026), 'hand' + q: V(0, 0, -.034), 'knee' + q: V(0, -.012, -.014), 'hock' + q: V(0, .016, -.03), 'paw' + q: V(0, -.02, 0)})
    s.bend({}, longer)
    skull = sum(s.w[n] for n in ('head', 'nose', 'earL', 'earR', 'earmidL', 'earmidR')); eye = s.joints['head'][0].y - .062
    def shape(p, w, ears):
        """The same drawing out for points and joints; w: share of the skull, ears: share of the left and right ear."""
        p = p.copy(); fore = np.maximum(0, eye - p[:, 1]); top = np.maximum(0, p[:, 2] - s.joints['head'][0].z - .03) * (1 - ears.sum(1))
        p[:, 0] *= 1 - .13 - .13 * w - .12 * w * ease(0, .04, fore); p[:, 1] -= .30 * fore * w; p[:, 2] -= .35 * top * w + .12 * fore * w
        for k, q in enumerate('LR'):
            root = np.array(s.joints['ear' + q][0]) * (.76, 1, 1); g = 1 if q == 'L' else -1; d = p - root
            d[:, 0] = d[:, 0] * 1.4 + g * .45 * np.abs(d[:, 1] - np.polyval(mid[q], d[:, 2]))  # a blade becomes a scoop
            far = root + (d * (1, 1.3, 1.42)) @ np.array(Rz(-g * 42) @ Ry(-g * 14) @ Rx(-12)).T + (-g * .016, .012, .006); p += ears[:, k:k + 1] * (far - p)
        return p
    mid = {q: np.polyfit(*(lambda d: (d[:, 2], d[:, 1]))((s.p - np.array(s.joints['ear' + q][0]))[s.w['ear' + q] + s.w['earmid' + q] > .9]), 2) for q in 'LR'}
    ear = np.stack([s.w['ear' + q] + s.w['earmid' + q] for q in 'LR'], 1); old = {n: (np.array(h), np.array(t)) for n, (h, t, _) in s.joints.items()}
    drawn = shape(s.p, skull, ear); at = lambda v, n: Vector(shape(v[None], np.array([float(n in ('head', 'nose') or n[:3] == 'ear')]), np.array([[float(n in ('earL', 'earmidL')), float(n in ('earR', 'earmidR'))]]))[0])
    joints = {n: (at(h, n), at(t, n), s.joints[n][2]) for n, (h, t) in old.items()}; s.p, s.joints = drawn, joints
    # A hare's muzzle is blunt: full whisker pads and an upper lip below the nose; the rabbit's drawn out alone ended in a point.
    face = sum(s.w[n] for n in ('head', 'nose')); end = s.p[np.where((face > .9) & (np.abs(s.p[:, 0]) < .004), s.p[:, 1], 9).argmin()]; by = lambda dy, dz, size: face * np.exp(-((s.p[:, 1] - end[1] - dy) ** 2 + (s.p[:, 2] - end[2] - dz) ** 2) / size ** 2)
    corner = np.array([f[:3] for f in s.f]); one, two = s.p[corner[:, 1]] - s.p[corner[:, 0]], s.p[corner[:, 2]] - s.p[corner[:, 0]]; broad = np.linalg.norm(np.cross(one, two), axis=1) > 8e-4 * np.maximum(np.linalg.norm(one, axis=1), np.linalg.norm(two, axis=1))
    face *= np.isin(np.arange(len(s.p)), [i for f, b in zip(s.f, broad) if b for i in f])  # not the whiskers: these needles would turn over
    pad, lip = by(.016, -.006, .016), by(.006, -.012, .012); s.p[:, 0] *= 1 + .38 * pad; s.p[:, 1] -= .007 * lip; s.p[:, 2] -= .003 * lip
    tail = s.w['tail'][:, None] * .3; root = np.array(s.joints['tail'][0]); s.p += tail * (s.p - root)  # a hare's scut is thick with hair
    # The chest's hair comes down over the elbow and thins out towards the wrist: bare, the forelegs were sticks.
    for q in 'LR':
        for upper, lower, a, b in (('arm', 'elbow', .10, .55), ('elbow', 'hand', .75, .12)):
            h, e = (np.array(s.joints[n + q][0]) for n in (upper, lower)); t = np.clip((s.p - h) @ (e - h) / ((e - h) @ (e - h)), 0, 1)[:, None]; s.p += s.w[upper + q][:, None] * (s.p - h - t * (e - h)) * (a + (b - a) * t) * (.6, 1, 1)
    # Feet are broad and furred to the toes, the rabbit's drawn out ended in points; an ear is a leaf, narrow at the root and pointed.
    def swell(names, by):
        w = sum(s.w[n] for n in names); on = w > .8; root = np.array(s.joints[names[0]][0]); far = s.p[on][np.argmax(np.linalg.norm(s.p[on] - root, axis=1))] - root; t = (s.p - root) @ far / (far @ far)
        line = np.stack([np.polyval(np.polyfit(t[on], s.p[on][:, k], 2), t) for k in range(3)], 1); off = s.p - line; off -= np.outer(off @ far / (far @ far), far); s.p += (w * by(np.clip(t, 0, 1)))[:, None] * off
    for q in 'LR':
        swell(['hand' + q], lambda t: .15 + .20 * ease(.2, .8, t)); swell(['hock' + q, 'paw' + q], lambda t: .30 * ease(0, .5, t)); swell(['ear' + q, 'earmid' + q], lambda t: .10 - .30 * ease(.3, 0, t) - .60 * ease(.62, 1, t))
    ob = s.mesh('fine'); m = ob.modifiers.new('fine', 'SUBSURF'); m.levels = 1; m.uv_smooth = 'PRESERVE_BOUNDARIES'; bpy.context.view_layer.objects.active = ob; bpy.ops.object.modifier_apply(modifier='fine')
    fine = Skin(ob); fine.joints, fine.poses = s.joints, s.poses; s = fine
    # The coat: position, normal and the shares of ear, leg, foot and tail over the picture.
    normal = np.array([v.normal for v in ob.data.vertices]); share = lambda *n: sum(s.w[k] for k in n)
    way = sum(np.where((s.p[:, 0] * g > 0)[:, None], (s.p - np.array(s.joints['ear' + q][0])), 0) for q, g in (('L', 1), ('R', -1))); up = np.linalg.norm(way, axis=1)
    ears = share('earL', 'earR', 'earmidL', 'earmidR'); up = up / up[ears > .9].max()
    M, hit = spread(s, 2048, np.c_[s.p, normal, ears, up, share('elbowL', 'elbowR', 'handL', 'handR'), share('hockL', 'hockR', 'pawL', 'pawR') + .25 * share('kneeL', 'kneeR'), share('tail'), share('head', 'nose')])
    v = M[hit]; P, N = v[:, :3], v[:, 3:6] / np.linalg.norm(v[:, 3:6], axis=1)[:, None].clip(1e-6); ears, up, fore, hind, tail, head = v[:, 6:].T; x, y, z = P.T
    lie = np.array([0, 1, -.35]) * (1 - np.maximum(fore, hind))[:, None] + np.array([0, .15, -1]) * np.maximum(fore, hind)[:, None]; lie = lie * (1 - ears)[:, None] + np.array([0, .2, 1]) * ears[:, None]
    hair, tuft, patch = hairs(P, N, lie, .0008, .010, 1), hairs(P, N, lie, .0034, .013, 2, .6), noise(P / .035, 3)
    rgb = lambda *c: np.array(c) / 255; mix = lambda a, b, t: a + (b - a) * (t[:, None] if np.ndim(t) else t); eyes = np.array([.0, eye, 0])
    low = ease(-.25, -.8, N[:, 2] - .25 * (patch - .5)) * (1 - ears); H = np.array(s.joints['head'][0]); snout = ease(.055, .10, H[1] - y) * head
    # Measured on photographs: red 1.4 to 1.6 times blue (linear) and light and dark hair apart by 0.7 of the mean. Sand-coloured and even, it was a toy.
    band = mix(rgb(166, 148, 122), rgb(150, 139, 121), ease(-.1, .7, N[:, 2])); band = mix(band, rgb(152, 145, 132), ease(.0, .12, y) * .8); band = mix(band, rgb(172, 128, 90), ease(.0, -.09, y) * (1 - head) * ease(.75, .1, N[:, 2])); band = mix(band, rgb(150, 126, 98), np.maximum(fore, hind * .7)); band = mix(band, rgb(156, 139, 114), head)
    white = low * (1 - fore) * (1 - .5 * hind) * (1 - head * ease(H[2] - .022, H[2] - .002, z)); dark = mix(rgb(50, 41, 33), rgb(100, 78, 56), np.maximum(fore, hind) * .8)
    c = mix(dark, band * 1.08, ease(.08, .64, hair * .6 + tuft * .4))
    tips = ease(.42, .8, hairs(P, N, lie, .0011, .007, 7, .5) * .7 + (1 - tuft) * .3) * ease(-.35, .55, N[:, 2]) * (1 - ears) * (1 - .6 * np.maximum(fore, hind)) * (1 - .55 * head); c = mix(c, rgb(34, 27, 22), tips * .88)
    c = mix(c, rgb(232, 224, 210) * (.80 + .25 * hair)[:, None], white * .92)
    # Ears: grizzled outside with a black end, dusky inside with a pale rim.
    g = np.where(x > 0, 1., -1.); face = N[:, 0] * g * .74 - N[:, 1] * .67; out = ease(.15, -.15, face); rim = ease(.72, .3, np.abs(face)) * ease(.05, .2, up); inside = mix(rgb(120, 96, 80), rgb(74, 58, 48), ease(.2, .7, up)) * (.85 + .3 * hair)[:, None]; shell = mix(rgb(150, 128, 98), rgb(196, 178, 146), ease(.3, .75, hair)); shell = mix(shell, rgb(24, 20, 18) * (.8 + .5 * hair)[:, None], ease(.74, .88, up + .12 * (hair - .5)))
    c = mix(c, mix(mix(inside, shell, out), rgb(206, 188, 158) * (.8 + .3 * hair)[:, None], rim * .8 * ease(.92, .82, up)), ears)
    scut = mix(rgb(238, 233, 224) * (.82 + .22 * hair)[:, None], rgb(28, 23, 21) * (.8 + .6 * hair)[:, None], ease(-.1, .3, N[:, 2] * .8 + N[:, 1] * .2)); c = mix(c, scut, ease(.3, .8, tail))
    # Face: pale whisker pads, a pale ring round the dark lid, a slate nose.
    c = mix(c, rgb(214, 196, 162) * (.8 + .3 * hair)[:, None], np.exp(-((y - end[1] - .012) ** 2 + (z - end[2] + .010) ** 2) / .015 ** 2) * head * .8)
    far = np.hypot(y - eye, (z - H[2] - .010) * 1.25); c = mix(c, rgb(222, 204, 168) * (.8 + .3 * hair)[:, None], ease(.026, .016, far) * head * .6); c = mix(c, rgb(38, 29, 24), ease(.0150, .0115, far) * head)
    tip = s.p[:, 1][(share('head', 'nose') > .9) & (np.abs(s.p[:, 0]) < .004)].min(); c = mix(c, rgb(92, 72, 64), ease(tip + .007, tip + .003, y) * head * ease(.009, .005, np.abs(x)))
    # Toes: three dark furrows run back from the end of each foot. Without them it was a sausage.
    toes = np.zeros(len(P))
    for q in 'LR':
        for bone, wide in (('hand', .0052), ('paw', .0066)):
            on = s.p[s.w[bone + q] > .8]; root = np.array(s.joints[bone + q][0]); far = on[np.argmax(np.linalg.norm(on - root, axis=1))] - root; long = np.linalg.norm(far); far /= long
            t = (P - root) @ far / long; cross = x - np.interp(t, np.linspace(0, 1, 6), [on[np.abs((on - root) @ far / long - k) < .2, 0].mean() for k in np.linspace(0, 1, 6)]); near = (np.linalg.norm(P - root - np.outer(np.clip(t, 0, 1), far * long), axis=1) < .022) * (N @ far > -.3)
            toes = np.maximum(toes, near * ease(.55, .78, t) * np.maximum(np.exp(-(cross / .0011) ** 2), np.exp(-((np.abs(cross) - wide) / .0011) ** 2)))
    c = c * (1 - .62 * toes)[:, None]
    picture = np.zeros((2048, 2048, 3)) + rgb(150, 124, 92); picture[hit] = c; bump = np.zeros((2048, 2048)); bump[hit] = hair * .7 + tuft * .5 - 1.4 * toes
    black = darkest(picture, hit); cream = coloured(picture, hit, (204, 190, 166))
    save('hare_d.jpg', picture); save('hare_n.jpg', bumped(bump, hit, 1.6))
    s.poses += [('sit', seat(s), Vector()), ('feed', seat(s, .150, FEEDS, -.028, (-.80, -.60)), Vector())]; s.poses = [(n, d, Vector((0, 0, -s.lowest(d) - .034))) for n, d, _ in s.poses]; s.poses += [(f'bound{k}', *bound(s, k / 10)) for k in range(10)]; print('LOWEST', [round(s.lowest(d) + l.z, 3) for _, d, l in s.poses[-10:]]); print('FEET', [round(p[2].z, 3) for p in s.poses])
    v, u = np.mgrid[-1:1:128j, -1:1:128j] / .92; far = np.hypot(u, v); iris = mix(rgb(104, 64, 24), rgb(146, 96, 40), .5 + .5 * np.sin(np.arctan2(v, u).ravel() * 23) * .6).reshape(128, 128, 3); save('eye_d.png', np.where((far > .54)[..., None], iris * ease(.80, .62, far)[..., None], 0) + rgb(4, 3, 3))
    s.eyes(eye, H[2] + .010, .0135, True, .66); down = (0, .15, -1)
    export('hare', s, (5000, 1300), (4200, .021, .0032, lambda j: (0, down) if j[:3] in ('ear', 'nos', 'tai') else (.3, down) if j[:-1] in ('elbow', 'hand', 'hock', 'paw') else (.35, (0, 1, -.35)) if j == 'head' else (.7, down) if j[:-1] == 'arm' else (1.35, (0, .5, -1)) if j[:-1] in ('knee', 'hip') else (1, (0, 1, -.35)), 9, black, cream))

ANTLER = 28, 26, 0  # degrees back, outwards, about itself
def deer():
    """Red deer after photographs of Cervus elaphus: a sculpt with its coat painted anew and a scanned antler, mirrored for the other side."""
    obs, _ = source('deer'); s = Skin(weld(obs))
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
    # At elbow, groin and the root of the neck the skin gives way over a hand's breadth: a running hind showed a torn ledge above her fore leg.
    s.smooth(5); tight = {n: v.copy() for n, v in s.w.items()}; s.smooth(24); soft = np.maximum(band(z, .34, .44) * band(z, .80, .68) * np.maximum(band(y, .14, .04), band(y, .20, .30)), band(y, .02, -.08) * band(y, -.36, -.28)); s.w = {n: tight[n] * (1 - soft) + v * soft for n, v in s.w.items()}
    head = (z > 1.0) & (np.abs(x) < .06) | (z > 1.062) | (y < -.5); s.w = {n: np.where(head, float(n == 'head'), v) for n, v in s.w.items()}
    jaw = band(.89 - z, 0, .012) * band(y, -.47, -.53); s.w = {n: v * (1 - jaw) for n, v in s.w.items()}; s.w['jaw'] += jaw
    # A slightly longer neck than the sculpt: grazing has to reach the ground.
    s.bend({}, {'neck2': V(0, -.018, .022), 'neck3': V(0, -.018, .022), 'head': V(0, -.01, .012)})
    # Off with the sculpt's thin antlers: collapse each to its foot, then drop what became a line.
    for g in (1, -1):
        horn = ((s.p[:, 2] > 1.125) | (s.p[:, 2] > 1.112) & (s.p[:, 1] < -.44)) & (s.p[:, 0] * g > 0); foot = s.p[horn & (s.p[:, 2] < 1.13)].mean(0); crown = s.p[~horn & (np.hypot(s.p[:, 0] - foot[0], s.p[:, 1] - foot[1]) < .022) & (s.p[:, 2] > 1.05), 2]; print('CROWN', len(crown), crown.mean() if len(crown) else 0); s.p[horn] = (foot[0] * .8, foot[1], min(1.104, crown.mean()) - .010 if len(crown) else 1.095)
    s.keep([len({tuple(np.round(s.p[i], 5)) for i in f}) > 2 for f in s.f])
    ease = lambda a, b, v: (lambda t: t * t * (3 - 2 * t))(np.clip((v - a) / (b - a), 0, 1))
    # Ears as long as half the face, a level back, a deeper chest, fuller haunches.
    for q in 'LR':
        root = np.array(s.joints['ear' + q][0]); s.p += s.w['ear' + q][:, None] * ((s.p - root) * (.55, .35, .45)); tail = np.array(s.joints['tail'][0]) if q == 'L' else None
        if q == 'L':  # a short broad wedge of hair, thickest at its root, not a rope
            way = np.array(s.joints['tail'][1]) - tail; way /= np.linalg.norm(way); t = (s.p - tail) @ way; off = s.p - tail - np.outer(t, way); s.p += s.w['tail'][:, None] * (off * (2.6, 1, 1) * (1 + 1.6 * ease(.09, .0, t))[:, None] + np.outer(t, way) * .35)
    x, y, z = s.p.T; hump = np.exp(-((y - .1) / .13) ** 2); s.p[:, 2] += .020 * hump * ease(.70, .82, z) - .030 * np.exp(-((y + .08) / .16) ** 2) * ease(.68, .58, z) * ease(.5, .56, z)
    s.p[:, 0] *= 1 + .12 * ease(.25, .4, y) * ease(.42, .55, z) * ease(.85, .7, z)
    # The sculpt fell in by 2 to 3 cm behind the shoulder and before the haunch: low sun drew two dark bands across the hind, whatever she did.
    s.p[:, 0] *= 1 + ease(.5, .6, z) * ease(.92, .8, z) * (.15 * np.exp(-((y - .045) / .055) ** 2) + .17 * np.exp(-((y - .30) / .06) ** 2) - .09 * ease(.36, .44, y))
    s.p[:, 0] *= 1 + .16 * ease(-.16, -.24, y) * ease(-.44, -.36, y) * ease(.6, .7, z)  # neck
    # Knees, hocks and fetlocks stand out from thin shanks: the sculpt's legs were tubes.
    for q in 'LR':
        for bones, stout in ((('radius', 'cannon', 'hoof'), ((.50, 1), (.38, .96), (.315, 1.20), (.285, 1.16), (.24, .90), (.13, .84), (.075, 1.16), (.045, 1))), (('hock', 'toe'), ((.44, .96), (.385, 1.14), (.33, 1.04), (.27, .90), (.14, .84), (.08, 1.16), (.045, 1)))):
            axis = sorted((tuple(s.joints[b + q][0]) for b in bones), key=lambda v: v[2]); high = [v[2] for v in axis]; w = sum(s.w[b + q] for b in bones); z = s.p[:, 2]
            k = w * (np.interp(z, *zip(*sorted(stout))) - 1)
            for i in (0, 1): s.p[:, i] += k * (s.p[:, i] - np.interp(z, high, [v[i] for v in axis]))
    ob = s.mesh('look'); normal = np.array([v.normal for v in ob.data.vertices]); share = lambda *n: sum(s.w[k] for k in n)
    lower = share(*(k + q for q in 'LR' for k in ('radius', 'cannon', 'hoof', 'tibia', 'hock', 'toe'))); H = s.joints['head'][0]
    M, hit = spread(s, 2048, np.c_[s.p, normal, share('earL', 'earR'), lower, share('tail'), share('head', 'jaw')])
    v = M[hit]; P, N = v[:, :3], v[:, 3:6] / np.linalg.norm(v[:, 3:6], axis=1)[:, None].clip(1e-6); ears, legs, tail, head = v[:, 6:].T; x, y, z = P.T; X = np.abs(x)
    rgb = lambda *c: np.array(c) / 255; mix = lambda a, b, t: a + (b - a) * (t[:, None] if np.ndim(t) else t); neck = ease(-.18, -.3, y) * (1 - head)
    lie = np.array([0, 1, -.3]) * (1 - np.maximum(legs, neck))[:, None] + np.array([0, .1, -1]) * legs[:, None] + np.array([0, .7, -.7]) * neck[:, None]; lie = lie * (1 - ears)[:, None] + np.array([.6, .2, .6]) * np.c_[np.sign(x), x * 0 + 1, x * 0 + 1] * ears[:, None]
    hair, tuft = hairs(P, N, lie, .0017, .020, 1), hairs(P, N, lie, .011, .024, 2, .9); patch = noise(P / .07, 3) * .6 + noise(P / .025, 4) * .4
    # Summer coat as measured on photographs of hinds: red brown, its red 1.6 to 1.8 times its blue (at 2.4 it was a fox), dark along nape and back, neck and legs greyer.
    c = mix(rgb(124, 83, 59), rgb(70, 50, 39), ease(-.2, .8, N[:, 2] + 1.1 * (patch - .5))); c = mix(c, rgb(92, 79, 68), neck * .9); c = mix(c, rgb(56, 48, 42), legs * .95)
    c = mix(c, rgb(44, 33, 28), np.exp(-(X / .045) ** 2) * ease(.1, .5, N[:, 2]) * (1 - head) * .85)
    c = mix(c, rgb(184, 168, 146), ease(-.1, -.7, N[:, 2] + .3 * (patch - .5)) * (1 - legs) * (1 - neck * .3))  # belly
    c = mix(c, rgb(190, 174, 152), ease(.30, .42, y) * ease(-.1, -.6, N[:, 0] * np.sign(x)) * ease(.4, .5, z))  # inside of the thighs
    # The pale mirror under the tail, with its dark edge.
    far = np.hypot(X, (z - .755) * .62) + .10 * ease(.02, -.35, N[:, 1] - .45) + .055 * (patch - .5) + .03 * (hair - .5) + .012; back = ease(.42, .5, y); c = mix(c, rgb(62, 44, 32), back * ease(.125, .095, far) * .5); c = mix(c, rgb(210, 192, 160), back * ease(.096, .070, far) * .9)
    c = mix(c, rgb(158, 128, 100), tail)
    # Head: greyer, darker brow and bridge, pale lips, chin and eye ring; black nose.
    f = rgb(134, 110, 88); face = mix(f, rgb(98, 74, 56), ease(.2, .8, N[:, 2]) * .8); face = mix(face, rgb(156, 138, 116), ease(-.1, -.6, N[:, 2])); d = np.hypot((y + .534) * .8, (z - 1.031) * 1.25); face = mix(face, rgb(170, 146, 116), ease(.038, .022, d) * .7); face = mix(face, rgb(30, 23, 20), ease(.0215, .018, d))
    face = mix(face, rgb(56, 43, 36), ease(.018, .004, np.hypot((y + .566) * .55, z - 1.006 - (y + .566) * .5)) * .5)  # the gland before the eye
    face = mix(face, rgb(178, 160, 136), ease(-.57, -.63, y) * ease(1.0, .95, z) * .8); c = mix(c, face, head * (1 - ears))
    edge = np.exp(-((N[:, 1] + .02) / .3) ** 2); inner = ease(-.05, .5, -N[:, 1]); shell = mix(rgb(118, 92, 70), rgb(74, 56, 44), ease(.14, .2, X)); c = mix(c, mix(mix(shell, rgb(124, 110, 98) * (.7 + .6 * hair)[:, None], inner), rgb(48, 38, 32), edge * .7), ears)
    c = c * (.72 + .34 * hair + .20 * tuft)[:, None] * (1 + .7 * (patch - .5))[:, None]   # a short coat lies close: long strokes brushed felt, too faint ones clay
    nose = ease(-.655, -.668, y) * ease(.93, .945, z); hoof = ease(.072, .058, z); c = mix(c, rgb(14, 12, 12), nose); c = mix(c, rgb(38, 32, 28) * (.8 + .4 * hair)[:, None], hoof)
    picture = np.zeros((2048, 2048, 3)) + rgb(118, 88, 70); picture[hit] = c; bump = np.zeros((2048, 2048)); bump[hit] = (hair * .6 + tuft * .35) * (1 - nose) * (1 - .7 * hoof)
    # A real antler (a scan) for the stag, laid into the largest free square of the picture.
    room = ~hit; room[:6] = room[-6:] = False; room[:, :6] = room[:, -6:] = False; best = np.zeros((2049, 2049), np.int32)
    for i in range(2048):
        row = best[i, :-1]; line = np.zeros(2049, np.int32); r = room[i]
        for j in np.nonzero(r)[0]: line[j + 1] = 1 + min(row[j], best[i, j + 1], line[j])
        best[i + 1] = line
    size = int(best.max()); i, j = np.unravel_index(best.argmax(), best.shape); corner = np.array([j - size, i - size]); print('ROOM for the antler', size, corner)
    obs, _ = source('antler'); o = weld(obs); bpy.context.view_layer.objects.active = o; thin(o, 2100); o.data.materials.clear()
    b = bmesh.new(); b.from_mesh(o.data); bmesh.ops.triangulate(b, faces=b.faces[:]); bmesh.ops.recalc_face_normals(b, faces=b.faces[:]); b.to_mesh(o.data); b.free()
    while o.data.uv_layers: o.data.uv_layers.remove(o.data.uv_layers[0])
    o.data.uv_layers.new(name='UVMap'); bpy.ops.object.select_all(action='DESELECT'); o.select_set(True); bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT'); bpy.ops.uv.smart_project(angle_limit=1.15, island_margin=.012); bpy.ops.object.mode_set(mode='OBJECT')
    from mathutils.bvhtree import BVHTree
    tree = BVHTree.FromObject(o, bpy.context.evaluated_depsgraph_get()); thick = np.array([(lambda r: r[3] if r[3] else 0)(tree.ray_cast(v.co - v.normal * 1e-3, -v.normal)) for v in o.data.vertices])
    h = Skin(o); long = np.ptp(h.p[:, 0]); n = np.array([v.normal for v in o.data.vertices]); burr = h.p[h.p[:, 0] > h.p[:, 0].max() - long * .03].mean(0)
    h.w = {'head': np.ones(len(h.p))}; h.uv = [tuple(((u * (size - 8) + 4 + corner[0]) / 2048, (v * (size - 8) + 4 + corner[1]) / 2048) for u, v in f) for f in h.uv]
    M, on = spread(h, 2048, np.c_[(h.p - burr) / long * .56, n, thick / long * .56]); v = M[on]; Q, N = v[:, :3], v[:, 3:6] / np.linalg.norm(v[:, 3:6], axis=1)[:, None].clip(1e-6); width = v[:, 6]
    groove = hairs(Q, N, Q + 1e-4, .0022, .03, 11, .25); pearl = noise(Q / .004, 12); away = np.linalg.norm(Q, axis=1)
    c = mix(rgb(78, 66, 54), rgb(156, 139, 116), ease(.1, .8, groove * .7 + pearl * .3)); c = mix(c, rgb(178, 165, 144), ease(.12, .5, away) * .55); c = mix(c, rgb(224, 214, 194), ease(.014, .007, width) * ease(.08, .14, away)); c = mix(c, rgb(58, 42, 32), ease(.05, .01, away) * .6)
    picture[on] = c; bump[on] = groove * .8 + pearl * .6 * ease(.3, .05, away); hit |= on
    save('deer_d.jpg', picture); save('deer_n.jpg', bumped(bump, hit, 2.1))
    wet = [all(s.p[i][1] < -.660 and s.p[i][2] > .938 for i in f) for f in s.f]; s.uv = [tuple((2.5 + s.p[i][0] + .3 * s.p[i][1] + .2, 2.5 + s.p[i][2] - .955) for i in f) if n else u for f, u, n in zip(s.f, s.uv, wet)]; print('NOSE', sum(wet))  # black and wet as the eye: in the coat's own dull skin it was a grey button
    s.eyes(-.534, 1.031, .0145, sunk=.62); down = (0, .1, -1); coat = 2200, .026, .0046, lambda j: (0, down) if j[:3] in ('hoo', 'toe', 'jaw') else (.35, down) if j[:-1] in ('radius', 'cannon', 'tibia', 'hock') else (.3, (0, 1, .1)) if j[:3] in ('hea', 'ear') else (.9, (0, .7, -.7)) if j[:4] == 'neck' else (1, (0, 1, -.3)), 1.085, coloured(picture, hit, (80, 58, 45))
    import copy; stag = copy.deepcopy(s)
    export('hind', s, (9000, 3800, 1000), coat)
    y, z = stag.p[:, 1], stag.p[:, 2]; ruff = ease(-.12, -.24, y) * ease(-.45, -.34, y) * ease(.56, .70, z); axis = np.interp(y, [-.40, -.2], [.93, .74]); ruff *= .62 + .55 * ease(-.42, -.27, y); stag.p[:, 0] *= 1 + .42 * ruff; stag.p[:, 2] += .55 * ruff * np.minimum(z - axis, 0)  # a stag's heavy neck
    for q in 'LR': stag.p += .18 * stag.w['ear' + q][:, None] * (np.array(stag.joints['ear' + q][0]) - stag.p)
    body = stag.mesh('stag'); thin(body, 9000); stag2 = Skin(body); stag2.joints = stag.joints; stag2.w = {n: stag2.w.get(n, np.zeros(len(stag2.p))) for n in stag.w}
    up = np.array([[0, 1, 0], [0, 0, -1], [-1, 0, 0]], float)  # the scan's beam runs along -x, its tines point to +z, it bows towards +y: a right antler
    for g in (-1, 1):
        k = copy.deepcopy(h); k.p = ((k.p - burr) / long * .56) @ up.T @ np.array(Rx(-ANTLER[0]) @ Ry(-ANTLER[1]) @ Rz(ANTLER[2])).T
        if g > 0: k.p[:, 0] *= -1; k.f = [f[::-1] for f in k.f]; k.uv = [u[::-1] for u in k.uv]
        k.p += (g * .036, -.468, 1.098); stag2.add(k)
    mane = 3200, .050, .0056, lambda j: (1.7, (0, .35, -1)) if j[:4] == 'neck' else (1.2, (0, .5, -.8)) if j == 'chest' else (coat[3](j)[0] * .52, coat[3](j)[1]), *coat[4:], coloured(picture, hit, (62, 51, 43))   # long rough hair hangs from a stag's neck, dark locks among it
    export('deer', stag2, (11000, 4200, 1200), mane)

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
    rings = [(-.0094, .0001), (-.0090, .0011), (-.0080, .0016), (-.0069, .0014), (-.0058, .0027), (-.0030, .0034), (.0002, .0029), (.0020, .0021), (.0060, .0021), (.0095, .0013), (.0118, .0001)]; pts = [(r * math.cos(k * math.tau / 8), y, r * .9 * math.sin(k * math.tau / 8)) for y, r in rings for k in range(8)]
    patch(pts, [(.41 + .01 * i, .42 + .0002 * k) if i in (1, 2) and k in (0, 4) else (.1 + .1 * k / 8, .2 + .06 * i) for i in range(len(rings)) for k in range(8)], [(i * 8 + 8 + k, i * 8 + 8 + (k + 1) % 8, i * 8 + (k + 1) % 8, i * 8 + k) for i in range(len(rings) - 1) for k in range(8)], 'root')
    # Feelers, and fur that breaks the outline of breast and tail.
    for g in (1, -1):
        patch([(.0006 * g, -.0090, .0010), (.0008 * g, -.0086, .0010), (.0046 * g, -.0137, .0024), (.0047 * g, -.0133, .0024), (.0100 * g, -.0150, .0020)], [(.62, .1), (.64, .1), (.62, .16), (.64, .16), (.63, .22)], [f if g > 0 else f[::-1] for f in ((0, 1, 3, 2), (2, 3, 4))], 'root')
    for i in range(44):
        y = rng.uniform(-.0062, .0015) if i < 30 else rng.uniform(.0085, .0112); r = np.interp(y, *zip(*rings)) * .92; w = rng.uniform(0, math.tau); d = np.array([math.cos(w), 0, .9 * math.sin(w)]); side = np.array([-math.sin(w), 0, math.cos(w)]) * .00045; q = d * r + (0, y, 0)
        patch([q - side, q + side, q + d * .0004 + (0, .0017, 0)], [(.3, .3), (.32, .3), (.36, .2 + .5 * rng.random())], [(0, 2, 1)], 'root')
    export('moth', s, (600,))

os.makedirs(out, exist_ok=True)
for f in (crow, loon, songbird, raptor, hare, deer, damselfly, moth):
    if len(args) == 2 or f.__name__ in args[2:]: fresh(); f()
