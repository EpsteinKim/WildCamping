"""Blender: the rock at the fall, nine pieces of two scanned faces (rock_face_01 and _02, Poly Haven, CC0) as large as houses give the form; one skin laid over them is broken along joints into blocks (see "One skin"); and the fallen blocks at their foot.
Tools/blender.sh --factory-startup -b -P Tools/make_fall_wall.py -- <cliff.fbx as make_cliff.py wrote it> <rock.npy> Assets/Art/Climb/fall_wall.fbx [folder for grey pictures]
rock.npy: the points of StreamBuilder's own wall as built (200 columns, 110 rows: right of the fall, out from the wall, over the pool). It stays behind all this and closes the gaps.
How to get both again: Tools/handoff/brook-water.md, section 18.
Here x is the right of one who looks at the fall, y goes into the wall, z up from the pool; in Unity the model looks along Brook.Face. Vertex colour green: 0 in corners, 1 on edges.
As in photographs of falls: a dark hollow behind the water, a great shoulder on either side that overhangs its foot, broad ledges on top of them, the upper wall set back, blocks as big as a man below."""
import bpy, bmesh, math, os, sys
import numpy as np
from mathutils import Matrix, Vector, kdtree
from mathutils.bvhtree import BVHTree
src, built, out, *pictures = sys.argv[sys.argv.index('--') + 1:]
SCENE = bpy.context.scene
def R(a, ax): return Matrix.Rotation(math.radians(a), 4, ax)
def smooth(a, b, x): t = np.clip((x - a) / (b - a), 0, 1); return t * t * (3 - 2 * t)
def points(m): c = np.empty(len(m.vertices) * 3); m.vertices.foreach_get('co', c); return c.reshape(-1, 3)
def put(m, c): m.vertices.foreach_set('co', np.asarray(c, np.float32).ravel()); m.update()

bpy.ops.wm.read_factory_settings(use_empty=True); bpy.ops.import_scene.fbx(filepath=os.path.abspath(src)); SCENE = bpy.context.scene
cliff = next(o for o in SCENE.objects if o.name == 'cliff_LOD0'); cliff.data.transform(cliff.matrix_world); cliff.matrix_world.identity()
for o in list(SCENE.objects):
    if o != cliff: bpy.data.objects.remove(o)
bm = bmesh.new(); bm.from_mesh(cliff.data); bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-5); bm.to_mesh(cliff.data); bm.free()
bpy.context.view_layer.objects.active = cliff; cliff.select_set(True); bpy.ops.mesh.separate(type='LOOSE')
scans = {} # upright again, about their middle, the small holes shut and the rim drawn into the hill
for o in SCENE.objects:
    c = points(o.data); n = len(o.data.polygons)
    if not 10000 < n < 35000 or np.ptp(c[:, 2]) < 4: continue
    name = 'broad' if n < 25000 else 'bedded' # rock_face_01, _02
    if name == 'bedded': o.data.transform(Matrix.Translation((-.3, -.1, .35)))
    bm = bmesh.new(); bm.from_mesh(o.data)
    left = {e for e in bm.edges if e.is_boundary}; loops = []
    while left:
        todo = [left.pop()]; loop = list(todo)
        while todo:
            for v in todo.pop().verts:
                for f in v.link_edges:
                    if f in left: left.discard(f); todo.append(f); loop.append(f)
        loops.append(loop)
    loops.sort(key=len)
    for loop in loops[:-1]: bmesh.ops.holes_fill(bm, edges=loop, sides=0)
    rim = [v.co.copy() for v in {v for e in loops[-1] for v in e.verts}]; tree = kdtree.KDTree(len(rim))
    for i, p in enumerate(rim): tree.insert(p, i)
    tree.balance()
    mid = (c.min(0) + c.max(0)) / 2
    for v in bm.verts:
        k = 1 - min(1, tree.find(v.co)[2] / .5); v.co.y += 2.1 * k * k * (3 - 2 * k)
    bmesh.ops.triangulate(bm, faces=bm.faces); bm.to_mesh(o.data); bm.free()
    o.data.transform(Matrix.Translation(-Vector(mid))); scans[name] = o.data; print('SCAN', name, n, np.ptp(c, 0).round(1), 'holes', len(loops) - 1)
for o in list(SCENE.objects): bpy.data.objects.remove(o)

q = np.load(built).reshape(200, 110, 3); wall = np.stack([-q[..., 0], -q[..., 1], q[..., 2]], -1).reshape(-1, 3)
across = -q[::-1, :, 0].mean(1); tops = q[::-1, :, 2].max(1)
brow = np.array([c[c[:, 2] > c[:, 2].max() - 1.2][:, 1].max() for c in q[::-1]]) # how far out the ground on top reaches
def crumbs(bm):
    """What hangs together in fewer than 120 triangles would float in the air."""
    left = set(bm.faces)
    while left:
        todo = [left.pop()]; part = list(todo)
        while todo:
            for e in todo.pop().edges:
                for f in e.link_faces:
                    if f in left: left.discard(f); todo.append(f); part.append(f)
        if len(part) < 120: bmesh.ops.delete(bm, geom=part, context='FACES')
def unfold(m, rounds=40):
    """Where the sheet doubles back on itself it stands out as a blade: such places are evened out until none is left."""
    bm = bmesh.new(); bm.from_mesh(m)
    for _ in range(rounds):
        bm.normal_update(); sharp = {v for e in bm.edges if len(e.link_faces) == 2 and e.link_faces[0].normal.dot(e.link_faces[1].normal) < -.1 for v in e.verts}
        if not sharp: break
        near = {e.other_vert(v) for v in sharp for e in v.link_edges} | sharp; to = {v: sum((e.other_vert(v).co for e in v.link_edges), Vector()) / len(v.link_edges) for v in near if not v.is_boundary}
        for v, p in to.items(): v.co = v.co.lerp(p, .7)
    bm.to_mesh(m); bm.free(); return len(sharp)
def ledge(x): return .55 + 2 * (1 - smooth(5, 17, np.abs(x))) # Brook.Ledge
# As StreamBuilder.Face sets it back.
low = ledge(wall[:, 0]); high = np.interp(wall[:, 0], across, tops); wall[:, 1] += 2.6 * smooth(low + 2.4, low + 4, wall[:, 2]) * smooth(high - 1, high - 4, wall[:, 2])
wallfaces = [f for i in range(199) for j in range(109) for f in ((i * 110 + j, i * 110 + j + 1, i * 110 + 111 + j), (i * 110 + j, i * 110 + 111 + j, i * 110 + 110 + j))]
WAY = np.array([(17, 11), (14, 5.8), (11, 3.6), (8, .6), (4, -1), (0, -1.2)]) # the way up to the ledge, right and out, the same on both sides

def way(c):
    """How far points are from the middle of the way."""
    p = np.stack([np.abs(c[:, 0]), -c[:, 1]], 1); near = np.full(len(p), 1e9)
    for a, b in zip(WAY, WAY[1:]): t = np.clip(((p - a) @ (b - a)) / ((b - a) @ (b - a)), 0, 1); near = np.minimum(near, np.linalg.norm(p - a - t[:, None] * (b - a), axis=1))
    return near
def piece(name, scan, x, ahead, z, size, yaw=0, tilt=0, roll=0, mirror=False):
    """Middle at x, its lower edge at z, its foremost tenth `ahead` of the wall's curve. Tilt leans its top out, roll turns it in its own plane."""
    m = scans[scan].copy()
    if mirror: m.transform(Matrix.Scale(-1, 4, (1, 0, 0))); m.flip_normals()
    m.transform(R(yaw, 'Z') @ R(tilt, 'X') @ R(roll, 'Y') @ Matrix.Scale(size, 4)); c = points(m)
    c += (x, 0, z - c[:, 2].min()); c[:, 1] += np.percentile(-c[:, 1] - c[:, 0]**2 / 42, 90) - ahead
    was = c.copy()
    # It bends back to the edge of the ground on top.
    top = np.interp(c[:, 0], across, tops); k = smooth(top - 3.5, top - .3, c[:, 2]); edge = np.interp(c[:, 0], across, brow)
    c[:, 1] += k * (np.maximum(c[:, 1], .9 - edge) - c[:, 1]); above = c[:, 2] > top - .25; c[:, 2] = np.minimum(c[:, 2], top - .25)
    # Clear of the falling water, and of the head of whoever walks behind it.
    mid = np.abs(c[:, 0]) < 3.6; c[mid, 1] = np.maximum(c[mid, 1], -1.5 - .3 * np.abs(c[mid, 0]))
    roof = ledge(c[:, 0]) + 2.5; under = (c[:, 2] < roof) & (z > 0); c[under, 2] = roof[under] + .15 * (c[under, 2] - roof[under])
    near = way(c) # the ends stand on the ground beside it
    # What was pressed flat or pushed in lies in folds: evened out with what is round it.
    e = np.empty(len(m.edges) * 2, int); m.edges.foreach_get('vertices', e); a, b = e.reshape(-1, 2).T; moved = np.clip(np.linalg.norm(c - was, axis=1) / .5, 0, 1)
    for i in range(14):
        s, w, k = np.zeros_like(c), np.zeros(len(c)), moved.copy()
        for f, t in ((a, b), (b, a)): np.add.at(s, f, c[t]); np.add.at(w, f, 1); np.maximum.at(k, f, moved[t] * .8)
        if i < 4: moved = k
        c += (s / np.maximum(w, 1)[:, None] - c) * (.6 * moved)[:, None]
    gone = above | (near < 1.6) & (c[:, 2] < roof - .5)
    put(m, c); bm = bmesh.new(); bm.from_mesh(m); bm.verts.ensure_lookup_table(); bmesh.ops.delete(bm, geom=[f for f in bm.faces if all(gone[v.index] for v in f.verts)], context='FACES'); bm.to_mesh(m); bm.free()
    o = bpy.data.objects.new(name, m); SCENE.collection.objects.link(o); print('PIECE', name, len(m.polygons), 'folds', unfold(m), c.min(0).round(1), c.max(0).round(1)); return o
P = lambda *a, **k: piece(*a, **k)
pieces = [
    P('recess', 'bedded', 0, -1.2, 3.6, 3.7, tilt=2),
    P('left shoulder', 'broad', -14, 3.6, 3.6, 3.0, yaw=30, roll=-5),
    P('right shoulder', 'bedded', 14.5, 3.4, 3.4, 4.4, yaw=-32, tilt=6, roll=7, mirror=True),
    P('brow', 'bedded', .5, 1.2, 17.5, 4.1, tilt=5, mirror=True),
    P('left above', 'bedded', -14.5, 1.6, 16.5, 4.3, yaw=32, roll=5),
    P('right above', 'broad', 11.5, 1.9, 13, 3.0, yaw=-26, roll=-16, mirror=True),
    P('left end', 'broad', -29, 3.0, -2, 3.9, yaw=52, roll=4, mirror=True),
    P('right end', 'broad', 25.5, 2.6, -2, 3.7, yaw=-48, roll=-6),
    P('left top', 'bedded', -30, 1.2, 13, 4.2, yaw=52, roll=8),
]


# One skin over the nine great pieces and what gapes between them. They give the form; enlarged three to four times their own cracks were as wide as an arm and their edges as round as pillows. So the form is broken
# along joints into blocks with flat faces, four metres and then one to two and a half, and each great block shows its own piece of the same scans at 1.5 to 2 times their size, some mirrored, so that the seams fall on joints. All have one bedding.
# A sheet of heights over the front: it has no holes, and its rims run back into the hill.
def blur(a, s):
    r = int(s * 3) + 1; k = np.exp(-.5 * (np.arange(-r, r + 1) / s) ** 2); k /= k.sum()
    for ax in (0, 1): a = np.apply_along_axis(lambda v: np.convolve(np.pad(v, r, 'edge'), k, 'valid'), ax, a)
    return a
# The scans' own relief.
tiles = []
for name, m in scans.items():
    if name not in ('broad', 'bedded'): continue
    c = points(m); t = np.empty(len(m.polygons) * 3, int); m.polygons.foreach_get('vertices', t); tree = BVHTree.FromPolygons(c.tolist(), t.reshape(-1, 3).tolist()); lo, hi = np.percentile(c, 6, 0), np.percentile(c, 94, 0)
    g = .05; ax, az = np.arange(lo[0], hi[0], g), np.arange(lo[2], hi[2], g); q = np.full((len(ax), len(az)), np.nan)
    for i, x in enumerate(ax):
        for j, z in enumerate(az):
            hit = tree.ray_cast(Vector((x, -60, z)), Vector((0, 1, 0)), 120)[0]
            if hit: q[i, j] = hit.y
    q = np.where(np.isnan(q), np.nanmedian(q), q); tiles.append((q, g)); print('RELIEF', name, q.shape, tiles[-1][0].std().round(3))
# The columns stand evenly along the wall, not along x: where it turns away at the right everything was drawn out into strands.
STEP = .1; coarse = np.arange(-38, 38.01, .5)
allv, allf, n = [wall], [np.array(wallfaces)], len(wall)
for o in pieces: c = points(o.data); t = np.empty(len(o.data.polygons) * 3, int); o.data.polygons.foreach_get('vertices', t); allv.append(c); allf.append(t.reshape(-1, 3) + n); n += len(c)
full = BVHTree.FromPolygons(np.concatenate(allv).tolist(), np.concatenate(allf).tolist()); bare = BVHTree.FromPolygons(wall.tolist(), np.array(wallfaces).tolist())
def straight(tree, x, z):
    hit = tree.ray_cast(Vector((x, -60, z)), Vector((0, 1, 0)), 120)[0]; return hit.y if hit else np.nan
line = np.array([np.nanmedian([straight(full, x, z) for z in (6, 9, 12, 15)] + [40]) if np.isfinite(straight(full, x, 9)) else np.nan for x in coarse]); ok = np.isfinite(line); line = np.interp(coarse, coarse[ok], line[ok])
k = np.exp(-.5 * (np.arange(-15, 16) / 5) ** 2); line = np.convolve(np.pad(line, 15, 'edge'), k / k.sum(), 'valid'); run = np.concatenate([[0], np.cumsum(np.hypot(np.diff(coarse), np.diff(line)))])
along = np.arange(0, run[-1], STEP); xs = np.interp(along, run, coarse); rows = 380
midline = np.interp(xs, coarse, line); tx, ty = np.gradient(xs), np.gradient(midline); tl = np.hypot(tx, ty); inx, iny = (np.convolve(np.pad(q / tl, 90, 'edge'), np.exp(-.5 * (np.arange(-90, 91) / 30) ** 2), 'valid') for q in (-ty, tx)); tl = np.hypot(inx, iny); inx, iny = inx / tl, iny / tl # into the hill, square to the wall: heights are measured along it. Smooth, or the columns cross each other and fold into a comb
def cast(tree, i, z):
    hit = tree.ray_cast(Vector((xs[i] - 9 * inx[i], midline[i] - 9 * iny[i], z)), Vector((inx[i], iny[i], 0)), 60)[3]; return hit - 9 if hit is not None else np.nan
def inward(y): return (y - midline[:, None]) * iny[:, None]
floor = ledge(xs) - .5; foot = floor + (np.minimum(floor, -2.6) - floor) * smooth(19, 24, np.abs(xs)); roof = ledge(xs) + 2.45
head = np.interp(xs, across, tops) - .25; rim = np.interp(xs, across, brow)
Z = foot[:, None] + (head - foot)[:, None] * np.linspace(0, 1, rows)[None]; at = np.repeat(xs[:, None], rows, 1); X = np.repeat(along[:, None], rows, 1); X -= np.interp(0, xs, along)
form, plain = np.empty_like(X), np.empty_like(X)
for i in range(len(xs)):
    for j in range(rows): form[i, j], plain[i, j] = cast(full, i, Z[i, j]), cast(bare, i, Z[i, j])
for a in (form, plain): # what no ray met takes the last value in its column
    for i in range(len(xs)):
        ok = np.isfinite(a[i]); a[i] = np.interp(Z[i], Z[i][ok], a[i][ok]) if ok.any() else np.nan
    ok = np.isfinite(a[:, 0]); a[~ok] = a[np.flatnonzero(ok)[np.abs(np.flatnonzero(~ok)[:, None] - np.flatnonzero(ok)[None]).argmin(1)]] if (~ok).any() else a[~ok]
print('FORM', X.shape, np.nanmin(form).round(1), np.nanmax(form).round(1), 'wall long', along[-1].round(1))
clear = inward(-1.5 - .3 * np.abs(at) - 1.6 * np.maximum(np.abs(at) - 3, 0)) # nothing before this: the water falls there
dice=np.random.default_rng(12)
def cells(size, tall, dip, warp):
    a=np.radians(dip); wx=blur(dice.normal(size=X.shape),12); wz=blur(dice.normal(size=X.shape),12); wx*=warp*size/wx.std(); wz*=warp*size/wz.std()
    u=((X+wx)*np.cos(a)+(Z+wz)*np.sin(a))/size; w=(-(X+wx)*np.sin(a)+(Z+wz)*np.cos(a))/(size*tall)
    iw=np.floor(w).astype(int); best=np.full(X.shape,1e9); own=np.zeros(X.shape,int); T=dice.uniform(.1,.9,(256,256,2)); lean=dice.uniform(0,1,256)
    for dw in (-1,0,1):
        cw=iw+dw; us=u+lean[cw%256]; iu=np.floor(us).astype(int)       # courses, each shifted: joints do not run through
        for du in (-1,0,1):
            cu=iu+du; s=T[cu%256,cw%256]; dx,dz=cu+s[...,0]-us,cw+s[...,1]-w
            e=np.maximum(abs(dx),abs(dz))+.25*np.hypot(dx,dz); n=e<best; best=np.where(n,e,best); own=np.where(n,(cu%256)*256+cw%256,own)
    _,own=np.unique(own,return_inverse=True); return own.reshape(X.shape)
def facets(H, own, keep, tilt, push, planes):
    """Every block is cut by a few planes: the foremost point lies where they meet, so edges are sharp outwards and joints sharp inwards."""
    b=own.ravel(); m=own.max()+1; c=np.bincount(b,minlength=m); mean=lambda v: np.bincount(b,v.ravel(),m)/c
    dx,dz,dy=X-mean(X)[own],Z-mean(Z)[own],H-mean(H)[own]; xx,zz,xz,xy,zy=mean(dx*dx)+.02,mean(dz*dz)+.02,mean(dx*dz),mean(dx*dy),mean(dz*dy); det=xx*zz-xz*xz
    gx=np.clip((xy*zz-zy*xz)/det,-1.6,1.6); gz=np.clip((zy*xx-xy*xz)/det,-2,2); top=np.full(X.shape,-1e9)
    for p in range(planes):
        ax=gx+dice.normal(0,tilt,m); az=gz+dice.normal(0,tilt,m); off=dice.uniform(0,.12,m)*np.sqrt(xx+zz)*(p>0)
        top=np.maximum(top,ax[own]*dx+az[own]*dz-off[own])          # y grows into the hill
    new=mean(H)[own]+dice.normal(0,push,m)[own]+top-mean(top)[own]; k=keep*dice.uniform(.7,1,m)[own]
    return H+(new-H)*k
def relief(own, wide, amp):
    """Each block shows its own piece of a scan at 1.5 to 2 times its size, so that seams fall on joints."""
    m=own.max()+1; out=np.zeros(X.shape); b=own.ravel(); c=np.bincount(b,minlength=m); mx,mz=np.bincount(b,X.ravel(),m)/c,np.bincount(b,Z.ravel(),m)/c
    which=dice.random(m)<.6; size=dice.uniform(1.5,2,m)*g; flip=np.where(dice.random(m)<.5,-1,1)
    for t in (0,1):
        h=tiles[t][0]-blur(tiles[t][0],wide/g/1.75); n0,n1=h.shape; ci,cj=dice.uniform(.3,.7,m)*n0,dice.uniform(.3,.7,m)*n1
        i=(X-mx[own])*flip[own]/size[own]+ci[own]; j=(Z-mz[own])/size[own]+cj[own]
        tri=lambda v,n: np.abs((v-1)%(2*(n-3))-(n-3))+1                  # mirrored at the rim: no gap
        i,j=tri(i,n0),tri(j,n1); k,l=i.astype(int),j.astype(int); s,r=i-k,j-l
        y=((h[k,l]*(1-s)+h[k+1,l]*s)*(1-r)+(h[k,l+1]*(1-s)+h[k+1,l+1]*s)*r)*size[own]/g; out=np.where(which[own]==(t==1),y,out)
    return np.clip(out,-.6,.6)*amp

form = np.minimum(form, 5); H = np.minimum(np.minimum(blur(form, 2), blur(form, 30) + .7), plain - .5) # no pit deep enough to look like a hole, and room before the wall behind
H = np.maximum(H, clear + .4)
A = cells(4.4, 1.35, 8, .13); m = A.max() + 1; H = facets(H, A, .85, .26, .42, 3)
# Equal blocks everywhere were a heap of stones: a third of the great ones stay whole, some part into a few, some are shattered.
kind = dice.random(m)[A]; B, D = cells(2.5, 1.2, 8, .1), cells(1.35, .9, 8, .1)
some, many = facets(H, B, .9, .2, .16, 3), facets(H, D, .85, .24, .12, 2); H = np.where(kind < .34, facets(H, B, .25, .1, .03, 1), np.where(kind < .72, some, many)) + relief(A, .5, .22)
H = np.minimum(H, blur(H, 22) + .8) # nor any block sunk so far that it is a hole
end = smooth(29, 33, np.abs(at)); H = H + end * (np.minimum(blur(H, 14), blur(plain, 14) - .3) - H) # rays graze the wall where it turns away: row by row they gave a comb of slivers
H = H + (1 - end) * np.minimum(0, plain - .06 - H) # the wall behind never comes through
# Back to the ground on top; clear of the falling water; and under the overhang no nearer to whoever walks behind the fall than the wall that was there.
k = smooth((head - 3.3)[:, None], head[:, None], Z); H = H + k * (np.maximum(H, inward((.9 - rim)[:, None])) - H)
H = H + 2 * smooth(33, 37.5, np.abs(at)) # its ends run into the wall behind
H = np.maximum(H, clear); under = (Z < roof[:, None]) & (np.abs(at) < 19); H = np.where(under, np.clip(H, plain - .04, plain - .02), H)
# What no triangle holds goes into a picture laid on the skin, 4 cm a point: its normals (red right, green up, blue out from the wall) and in alpha the tone, dark in the joints and no two blocks alike.
# The edges wander by a hand's breadth and are chipped, and a crack runs along most joints: between two flat triangles the edge was drawn with a ruler.
WIDE, HIGH = 2048, 1024; n0, n1 = X.shape
I, J = np.meshgrid((np.arange(WIDE) + .5) / WIDE * (n0 - 1), (np.arange(HIGH) + .5) / HIGH * (n1 - 1), indexing='ij')
def noise(s): q = blur(dice.normal(size=I.shape), s); return q / q.std()
I2, J2 = np.clip(I + .45 * noise(2.5) + .8 * noise(9), 0, n0 - 1.001), np.clip(J + .45 * noise(2.5) + .8 * noise(9), 0, n1 - 1.001)
def fine(a, i, j): k, l = i.astype(int), j.astype(int); s, t = i - k, j - l; return (a[k, l] * (1 - s) + a[k + 1, l] * s) * (1 - t) + (a[k, l + 1] * (1 - s) + a[k + 1, l + 1] * s) * t
def pick(a): return a[np.rint(I2).astype(int), np.rint(J2).astype(int)]
small = np.where(kind < .34, 0, np.where(kind < .72, 1 + B, 1 + B.max() + 1 + D)); block_ = pick(A * (small.max() + 1) + small)
joint = np.zeros(I.shape); joint[1:] = np.maximum(joint[1:], block_[1:] != block_[:-1]); joint[:, 1:] = np.maximum(joint[:, 1:], block_[:, 1:] != block_[:, :-1]); joint = np.clip(blur(joint, 1) * 2.2, 0, 1) * smooth(-.6, .5, noise(14))
h = fine(H, I2, J2); h = np.maximum(h, blur(h, 3) - .012 - .03 * np.clip(noise(5), 0, 2)) + .07 * joint + .003 * noise(1.3)
tone = np.clip(.64 - 2.4 * (h - blur(h, 4.6)) - .3 * (h - blur(h, 28)) - .3 * joint + pick(dice.normal(0, .08, m)[A] + np.where(kind < .72, dice.normal(0, .09, B.max() + 1)[B], dice.normal(0, .1, D.max() + 1)[D])), 0, 1)
flat = lambda a: np.interp(I[:, 0], np.arange(n0), a)[:, None]
px, py, pz = flat(xs) + flat(inx) * h, flat(midline) + flat(iny) * h, fine(Z, np.clip(I, 0, n0 - 1.001), np.clip(J, 0, n1 - 1.001))
du, dv = (np.stack([np.gradient(q, axis=ax) for q in (px, py, pz)], -1) for ax in (0, 1)); nn = np.cross(du, dv); nn /= np.linalg.norm(nn, axis=-1, keepdims=True); assert np.median(nn[..., 1]) < 0
back = np.stack([flat(inx), flat(iny), flat(inx) * 0], -1); lost = (nn * back).sum(-1) > 0; nn = np.where(lost[..., None], -back, nn); print('LOST NORMALS', lost.mean().round(3)) # where the wall runs along the ray
picture = bpy.data.images.new('fall_wall_n', WIDE, HIGH, alpha=True); picture.colorspace_settings.name = 'Non-Color'; picture.alpha_mode = 'CHANNEL_PACKED'
picture.pixels.foreach_set(np.stack([nn[..., 0] * .5 + .5, nn[..., 2] * .5 + .5, -nn[..., 1] * .5 + .5, tone], -1).transpose(1, 0, 2).astype(np.float32).ravel()); picture.file_format = 'PNG'; picture.filepath_raw = os.path.abspath(out)[:-4] + '_n.png'; picture.save(); print('PICTURE', picture.filepath_raw)
P3 = np.stack([at + inx[:, None] * H, midline[:, None] + iny[:, None] * H, Z], -1); fold = (np.diff(P3[..., 0], axis=0) * iny[1:, None] - np.diff(P3[..., 1], axis=0) * inx[1:, None]) < 0; print('FOLDED', [(round(float(xs[i]), 1), int(fold[i].sum())) for i in np.flatnonzero(fold.sum(1) > 20)][:40]); low1, low2 = P3[:, :1].copy(), P3[:, :1].copy(); low1[..., 1] += 1.2; low1[..., 2] += .1; low2[..., 1] += 4; low2[..., 2] += .5; up1 = P3[:, -1:].copy(); up1[..., 1] += 2.5; up1[..., 2] -= .4
P3 = np.concatenate([low2, low1, P3, up1], 1); a, b = P3.shape[:2]; idx = np.arange(a * b).reshape(a, b)
quads = np.stack([idx[:-1, :-1], idx[1:, :-1], idx[1:, 1:], idx[:-1, 1:]], -1).reshape(-1, 4); m = bpy.data.meshes.new('skin'); m.from_pydata(P3.reshape(-1, 3).tolist(), [], quads.tolist()); m.update()
bm = bmesh.new(); bm.from_mesh(m); bmesh.ops.triangulate(bm, faces=bm.faces); bm.to_mesh(m); bm.free()
for o in pieces: bpy.data.objects.remove(o)
skin = bpy.data.objects.new('skin', m); SCENE.collection.objects.link(skin); pieces = [skin]; print('SKIN', len(m.polygons), 'faces out', m.polygons[len(m.polygons) // 2].normal[:])
v = np.zeros((len(m.loops), 2), np.float32); e = np.empty(len(m.loops), int); m.loops.foreach_get('vertex_index', e); v[:, 0] = (e // b) / (a - 1); v[:, 1] = np.clip((e % b - 2) / (rows - 1), 0, 1); m.uv_layers.new(name='UVMap').data.foreach_set('uv', v.ravel())

# Blocks: kind of rock, right, out, height of its top, size, turn. Along the rim of the ledge their tops lie level with it; three stand where the water comes down and part it.
rng = np.random.default_rng(4); blocks = []
def block(kind, x, o, top, size, yaw, flat=1.0, lean=6):
    if kind not in scans:
        old = set(SCENE.objects); bpy.ops.import_scene.fbx(filepath=os.path.abspath(f'Assets/Art/Cover/rock_{kind}.fbx'))
        for a in set(SCENE.objects) - old:
            if a.type == 'MESH' and a.name.split('.')[0].endswith('LOD1'): a.data.transform(a.matrix_world); scans[kind] = a.data
        for a in set(SCENE.objects) - old: bpy.data.objects.remove(a)
    m = scans[kind].copy(); m.materials.clear(); m.transform(R(yaw, 'Z') @ R(rng.uniform(-lean, lean), 'X') @ R(rng.uniform(-lean, lean), 'Y') @ Matrix.Diagonal((size, size, size * flat, 1)))
    c = points(m); c += (x, -o, top - np.percentile(c[:, 2], 97)); put(m, c); b = bpy.data.objects.new('block', m); SCENE.collection.objects.link(b); blocks.append(b)
for side in (-1, 1):
    x = 2.6 + (side > 0) * .5
    while x < 15:
        size = rng.uniform(1.0, 1.7); kind = int(rng.choice([2, 6, 9, 12])); a = 1 - float(smooth(8, 13.5, x))
        block(kind, side * x, x * x / 42 + 2.4 - 1.5 * a + rng.uniform(-.25, .35), float(ledge(x)) + rng.uniform(-.05, .12), size, rng.uniform(-25, 25) - side * x * 2.4 + 180 * rng.integers(2), 1.25, 4)
        if rng.random() < .8: block(int(rng.choice([1, 4, 10, 12])), side * (x + rng.uniform(-.6, .6)), x * x / 42 + 4.0 - 1.5 * a + rng.uniform(0, .8), rng.uniform(.25, 1.0), rng.uniform(.6, 1.35), rng.uniform(0, 360), 1.1, 14)
        x += size * 1.7
for kind, x, o, top, size, yaw in ((12, -1.5, 4.9, .75, 1.15, 20), (2, 1.1, 5.4, .4, 1.0, 100), (10, 2.6, 4.3, 1.1, 1.2, 200)): block(kind, x, o, top, size, yaw, 1.3)
# On the shoulders, and where the ends of the wall meet the ground, clear of the way.
for kind, x, o, top, size, yaw in ((1, -20.5, 14.5, 2.6, 1.5, 30), (12, 21, 15.5, 2.2, 1.6, 200), (6, 21.5, 13.2, 3.0, 1.2, 60), (4, -24.5, 19.5, 2.6, 1.3, 80), (6, 25.5, 21, 2.0, 1.4, 10)): block(kind, x, o, top, size, yaw, 1.2)

leaning = len(blocks)
# Along the foot of the wall, behind the way, blocks lean half out of it, none further than one can pass.
for side in (-1, 1):
    x = 9.5
    while x < 25:
        size = rng.uniform(.7, 1.5); low = float(ledge(x)); near = wall[(np.abs(wall[:, 0] - side * x) < .9) & (wall[:, 2] > low + .5) & (wall[:, 2] < low + 2)]
        if len(near):
            block(int(rng.choice([0, 2, 6, 9, 12])), side * x, 0, low + rng.uniform(.5, 2.3), size, rng.uniform(0, 360), 1.3, 12); b = blocks[-1].data; c = points(b)
            c[:, 1] += near[:, 1].min() - rng.uniform(.25, .65) - np.percentile(c[:, 1], 3)
            body = c[(c[:, 2] > low + .25) & (c[:, 2] < low + 2.4)]
            while len(body) and way(body).min() < .95: c[:, 1] += .1; body[:, 1] += .1
            put(b, c)
        x += size * rng.uniform(1.1, 2.2)

# What nobody sees goes: tried from the ground before the fall, from the ledge and from the air.
V, F, own = [wall], [np.array(wallfaces)], []; n = len(wall)
for o in pieces + blocks:
    c = points(o.data); t = np.empty(len(o.data.polygons) * 3, int); o.data.polygons.foreach_get('vertices', t); own.append((o, sum(map(len, F)), len(t) // 3)); V.append(c); F.append(t.reshape(-1, 3) + n); n += len(c)
V = np.concatenate(V); F = np.concatenate(F); tree = BVHTree.FromPolygons(V.tolist(), F.tolist())
eyes = [(x, -o, z) for x, o, z in [(-22, 18, 2.5), (-9, 26, 2.2), (0, 32, 2), (6, 30, 2.5), (14, 24, 2.5), (22, 18, 3), (-14, 7, 2.6), (14, 7, 2.6), (-8, 1, 4.1), (8, 1, 4.1), (-3, -1, 4.2), (3, -1, 4.2), (-9, -1.6, 3.9), (9, -1.6, 3.9), (0, 60, 30), (-40, 50, 25), (40, 50, 25), (0, 90, 8)]]
for o, first, many in own:
    if o == skin: continue
    mids = V[F[first:first + many]].mean(1); seen = np.zeros(many, bool)
    for e in eyes:
        e = Vector(e)
        for i in np.flatnonzero(~seen):
            to = Vector(mids[i]) - e; far = to.length; hit = tree.ray_cast(e, to / far, far + .1)
            if hit[2] is not None and (hit[2] == first + i or hit[3] > far - .12): seen[i] = True
    if any(o == b for b in blocks[leaning:]) and seen.mean() < .66: blocks.remove(o); bpy.data.objects.remove(o); print('SUNK', many); continue # only its tips came through the skin, like shards stuck on the wall
    t = F[first:first + many] - F[first:first + many].min()
    for _ in range(5): v = np.zeros(t.max() + 1, bool); v[t[seen].ravel()] = True; seen |= v[t].any(1)
    bm = bmesh.new(); bm.from_mesh(o.data); bm.faces.ensure_lookup_table(); bmesh.ops.delete(bm, geom=[bm.faces[i] for i in np.flatnonzero(~seen)], context='FACES'); crumbs(bm); bm.to_mesh(o.data); bm.free(); print('SEEN', o.name, many, int(seen.sum()))

def join(objects, name):
    bpy.ops.object.select_all(action='DESELECT')
    for o in objects: o.select_set(True)
    bpy.context.view_layer.objects.active = objects[0]
    if len(objects) > 1: bpy.ops.object.join()
    o = bpy.context.view_layer.objects.active; o.name = o.data.name = name; o.data.materials.clear(); return o
def less(o, name, many):
    c = bpy.data.objects.new(name, o.data.copy()); SCENE.collection.objects.link(c); bpy.context.view_layer.objects.active = c; d = c.modifiers.new('d', 'DECIMATE'); d.ratio = min(1, many / len(o.data.polygons)); bpy.ops.object.modifier_apply(modifier='d'); return c
def marks(o):
    me = o.data; n = len(me.vertices); co = points(me); no = np.empty(n * 3); me.vertices.foreach_get('normal', no); no = no.reshape(-1, 3); e = np.empty(len(me.edges) * 2, int); me.edges.foreach_get('vertices', e); a, b = e.reshape(-1, 2).T
    def mean(x):
        s = x.copy(); c = np.ones(n); np.add.at(s, a, x[b]); np.add.at(s, b, x[a]); np.add.at(c, a, 1); np.add.at(c, b, 1); return s / (c[:, None] if x.ndim > 1 else c)
    m = co
    for _ in range(5): m = mean(m)
    k = mean(((co - m) * no).sum(1)); k /= np.std(k) * 4; c = np.ones((n, 4), np.float32); c[:, 0] = 0; c[:, 1] = np.clip(.6 + k, 0, 1); c[:, 2:] = 0
    for old in list(me.color_attributes): me.color_attributes.remove(old)
    me.color_attributes.new('Col', 'FLOAT_COLOR', 'POINT').data.foreach_set('color', c.ravel())
rock, heap = join(pieces, 'rock'), join(blocks, 'heap'); done = []
while heap.data.uv_layers: heap.data.uv_layers.remove(heap.data.uv_layers[0])
heap.data.uv_layers.new(name='UVMap').data.foreach_set('uv', np.full(len(heap.data.loops) * 2, -1, np.float32)) # the picture is not theirs
for level, (a, b) in enumerate(((43000, 14000), (21500, 7000), (10500, 3000))):
    r, h = less(rock, 'a', a), less(heap, 'b', b); print('FOLDS', level, unfold(h.data)); marks(h); marks(r)
    e = h.modifiers.new('e', 'EDGE_SPLIT'); e.split_angle = math.radians(45); bpy.context.view_layer.objects.active = h; bpy.ops.object.modifier_apply(modifier='e')
    o = join([r, h], f'fall_wall_LOD{level}'); print('VERTICES', level, len(o.data.vertices))
    for p in o.data.polygons: p.use_smooth = True
    done.append(o)
for o in (rock, heap): bpy.data.objects.remove(o)
print('FALL WALL', [len(o.data.polygons) for o in done])
bpy.ops.object.select_all(action='DESELECT')
for o in done: o.select_set(True)
bpy.ops.export_scene.fbx(filepath=os.path.abspath(out), use_selection=True, object_types={'MESH'}, bake_space_transform=True, apply_scale_options='FBX_SCALE_UNITS', mesh_smooth_type='OFF', add_leaf_bones=False, colors_type='LINEAR')

if pictures:
    for o in done[1:]: o.hide_render = True
    def mesh(name, v, f): m = bpy.data.meshes.new(name); m.from_pydata(v, [], f); o = bpy.data.objects.new(name, m); SCENE.collection.objects.link(o); return o
    def dye(o, c, glow=0):
        m = bpy.data.materials.new('m'); m.use_nodes = True; b = next(n for n in m.node_tree.nodes if n.type == 'BSDF_PRINCIPLED'); b.inputs['Base Color'].default_value = (*c, 1); b.inputs['Emission Strength'].default_value = glow; o.data.materials.append(m)
    def skinned(o): # with its picture, as the shader lays it on
        t = o.data.materials[0].node_tree; N = lambda kind, **k: (lambda n: [setattr(n, a, v) for a, v in k.items()] and n or n)(t.nodes.new(kind)); L = t.links.new; b = next(n for n in t.nodes if n.type == 'BSDF_PRINCIPLED')
        uv, img, geo, flag, mix = N('ShaderNodeUVMap'), N('ShaderNodeTexImage', image=picture), N('ShaderNodeNewGeometry'), N('ShaderNodeSeparateXYZ'), N('ShaderNodeMix', data_type='VECTOR'); L(uv.outputs[0], img.inputs[0]); L(uv.outputs[0], flag.inputs[0])
        c, y, j = N('ShaderNodeSeparateColor'), N('ShaderNodeCombineXYZ'), N('ShaderNodeVectorMath', operation='MULTIPLY_ADD'); L(img.outputs[0], c.inputs[0]); L(c.outputs[0], y.inputs[0]); L(c.outputs[2], y.inputs[1]); L(c.outputs[1], y.inputs[2])
        L(y.outputs[0], j.inputs[0]); j.inputs[1].default_value = (2, -2, 2); j.inputs[2].default_value = (-1, 1, -1); g = N('ShaderNodeMath', operation='GREATER_THAN'); g.inputs[1].default_value = -.5; L(flag.outputs[0], g.inputs[0])
        v = [i for i in mix.inputs if i.type == 'VECTOR' and i.name in 'AB']; L(g.outputs[0], mix.inputs[0]); L(geo.outputs['Normal'], v[0]); L(j.outputs[0], v[1]); L(next(q for q in mix.outputs if q.type == 'VECTOR'), b.inputs['Normal'])
    zs = np.linspace(0, 34, 20); water = mesh('water', [(s, -(1.85 + .9 * math.sqrt((34 - z) / 4.6)), z) for z in zs for s in (-1.7, 1.7)], [(2 * i, 2 * i + 1, 2 * i + 3, 2 * i + 2) for i in range(19)])
    dye(mesh('back', wall.tolist(), wallfaces), (.3, .3, .3)); dye(mesh('pool', [(-60, -60, 0), (60, -60, 0), (60, 20, 0), (-60, 20, 0)], [(0, 1, 2, 3)]), (.1, .13, .13)); dye(done[0], (.35, .35, .35)); skinned(done[0]); dye(water, (1, 1, 1), .5)
    s = bpy.data.objects.new('sun', bpy.data.lights.new('sun', 'SUN')); s.data.energy = 2.6; s.data.angle = .02; s.rotation_euler = [math.radians(a) for a in (48, 0, 35)]; SCENE.collection.objects.link(s)
    w = bpy.data.worlds.new('w'); SCENE.world = w; w.use_nodes = True; b = next(n for n in w.node_tree.nodes if n.type == 'BACKGROUND'); b.inputs[0].default_value = (.6, .75, 1, 1); b.inputs[1].default_value = .55
    SCENE.render.engine = 'CYCLES'; SCENE.cycles.samples = 12; SCENE.cycles.use_denoising = True; SCENE.cycles.max_bounces = 2; SCENE.render.resolution_x, SCENE.render.resolution_y = 960, 540; SCENE.view_settings.view_transform = 'Standard'; SCENE.render.image_settings.file_format = 'JPEG'
    cam = bpy.data.objects.new('cam', bpy.data.cameras.new('cam')); SCENE.collection.objects.link(cam); cam.data.sensor_fit = 'VERTICAL'; SCENE.camera = cam
    for name, eye, to, fov in (('game', (-3.03, -29, .8), (-1.885, -19.67, 4.22), 62), ('pool', (-6, -30, 2.5), (0, 0, 11), 75), ('stand', (9, -26, 2.2), (-1, 0, 9), 75), ('ledge', (-12, -11, 3.4), (-3, -2, 3.5), 75), ('behind', (-9, -.8, 3.9), (4, .5, 5.2), 75), ('far', (-25, -75, 9), (0, 0, 14), 35), ('up', (7, .3, 4.0), (-3, -1, 8), 75)):
        cam.location = eye; cam.rotation_euler = (Vector(to) - Vector(eye)).to_track_quat('-Z', 'Y').to_euler(); cam.data.angle = math.radians(fov); SCENE.render.filepath = f'{pictures[0]}/g_{name}.jpg'; bpy.ops.render.render(write_still=True)
