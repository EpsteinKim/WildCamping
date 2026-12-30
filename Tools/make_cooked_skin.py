"""Blender: the cooked skin of our fishes, from a scan of real grilled trout ("Grilled trouts" by mrak, Sketchfab e3fbea5e62ef415a919b6ddeb8eb6535,
CC BY 4.0, via Objaverse): its texture seen from straight above (where the left trout lies on its flank), laid onto our trout's UV layout (the twelve
fishes share it) by place: for each texel of ours, how far along the fish (tail to snout) and how high (belly to back) it lies, and the scan's
pixel at the same place on its fish. A soft blur takes the scan's own spots out (Heat.hlsl multiplies in each fish's own); its browning, char,
fins, tail and white eye stay. One picture of 1024 for stick, stone and pot.
blender --factory-startup -b -P Tools/make_cooked_skin.py -- <scan top render png> <Assets/Art/Fish/trout.fbx> <out png>"""
import bpy, sys, os, math
import numpy as np
args = sys.argv[sys.argv.index('--') + 1:]
top, fbx, out = args[0], args[1], args[2]
N = 1024

# The left trout in the 2048 top render (Tools: scan_look): snout tip, tail end, the side its back is on, its full height with fins (pixels).
SNOUT, TAIL, HEIGHT = np.array([985.0, 468.0]), np.array([452.0, 1292.0]), 235.0
axis = (SNOUT - TAIL) / np.linalg.norm(SNOUT - TAIL)
back = np.array([-axis[1], axis[0]])
if back[0] < 0: back = -back  # its back is on the right in the picture

img = bpy.data.images.load(top)
w, h = img.size
scan = np.array(img.pixels[:], dtype=np.float32).reshape(h, w, 4)[::-1, :, :3]  # rows from the top

# Fish or plate: the plate is white and pale blue, the fish brown and dark.
mx, mn = scan.max(axis=2), scan.min(axis=2)
plate = ((mx > 0.72) & ((mx - mn) / np.maximum(mx, 1e-3) < 0.16)) | (scan[..., 2] > scan[..., 0] + 0.04)  # white or pale blue china
fish = ~plate

# Our trout's UV, and where on the fish each texel lies.
for o in list(bpy.data.objects): bpy.data.objects.remove(o)
bpy.ops.import_scene.fbx(filepath=fbx)
o = bpy.data.objects['trout_LOD0']
for m in list(o.modifiers): o.modifiers.remove(m)
if o.data.shape_keys: o.shape_key_clear()
me = o.data.copy(); me.transform(o.matrix_world)
co = np.array([v.co[:] for v in me.vertices])
lo, hi = co.min(axis=0), co.max(axis=0)
ys = co[:, 1]; full = hi[1] - lo[1]
near = lambda f: np.abs(co[np.abs(ys - (lo[1] + f * full)) < 0.03 * full, 0]).max()
head_low = near(0.12) > near(0.88)
uvl = me.uv_layers.active.data
along = np.zeros((N, N), np.float32); high = np.zeros((N, N), np.float32); got = np.zeros((N, N), bool)
me.calc_loop_triangles()
for t in me.loop_triangles:
    uv = np.array([uvl[li].uv[:] for li in t.loops]) * N
    p = co[list(t.vertices)]
    x0, y0 = np.floor(uv.min(axis=0)).astype(int); x1, y1 = np.ceil(uv.max(axis=0)).astype(int)
    x0, y0 = max(x0, 0), max(y0, 0); x1, y1 = min(x1, N - 1), min(y1, N - 1)
    if x1 < x0 or y1 < y0: continue
    gx, gy = np.meshgrid(np.arange(x0, x1 + 1) + 0.5, np.arange(y0, y1 + 1) + 0.5)
    (ax, ay), (bx, by), (cx, cy) = uv
    d = (by - cy) * (ax - cx) + (cx - bx) * (ay - cy)
    if abs(d) < 1e-9: continue
    l0 = ((by - cy) * (gx - cx) + (cx - bx) * (gy - cy)) / d
    l1 = ((cy - ay) * (gx - cx) + (ax - cx) * (gy - cy)) / d
    l2 = 1 - l0 - l1
    inside = (l0 >= -0.02) & (l1 >= -0.02) & (l2 >= -0.02)
    pos = l0[..., None] * p[0] + l1[..., None] * p[1] + l2[..., None] * p[2]
    a = (pos[..., 1] - lo[1]) / full
    a = 1 - a if head_low else a  # 0 at the tail, 1 at the snout
    hh = (pos[..., 2] - lo[2]) / (hi[2] - lo[2])  # 0 at the belly, 1 at the back
    sl = (slice(y0, y1 + 1), slice(x0, x1 + 1))
    along[sl] = np.where(inside, a, along[sl]); high[sl] = np.where(inside, hh, high[sl]); got[sl] |= inside

# The scan's pixel at the same place on its fish; where that is plate, the nearest fish towards its middle line.
cooked = np.zeros((N, N, 3), np.float32)
ty, tx = np.nonzero(got)
a, hh = along[ty, tx], high[ty, tx]
# Its own outline across the axis at each place along it (the belly side is narrower than the back's): from the axis outwards until the
# plate, a few pixels of gap allowed. Ours is spread between those two edges.
B = 256
def edge(a_, sign):
    c = TAIL + (SNOUT - TAIL) * a_
    out_, miss = 0, 0
    for r in range(1, 400):
        x, y = (c + back * sign * r).astype(int)
        if not (0 <= x < w and 0 <= y < h) or not fish[y, x]:
            miss += 1
            if miss > 6: break
        else: out_, miss = r, 0
    return out_
belly = np.array([edge(b / (B - 1), -1) for b in range(B)], np.float32); spine = np.array([edge(b / (B - 1), 1) for b in range(B)], np.float32)
ib = np.clip((a * (B - 1)).astype(int), 0, B - 1)
off = -belly[ib] + hh * (belly[ib] + spine[ib])
pt = TAIL[None, :] + (SNOUT - TAIL)[None, :] * a[:, None] + back[None, :] * off[:, None]
px = np.clip(pt[:, 0].astype(int), 0, w - 1); py = np.clip(pt[:, 1].astype(int), 0, h - 1)
best = scan[py, px]
cooked[ty, tx] = best

# Its own spots out: a blur of about 3 mm on the fish (the layer's texels are some 3 a millimetre on a 35 cm trout), within the islands.
def box(a, r, ax):
    c = np.cumsum(np.pad(a, [(r + 1, r) if i == ax else (0, 0) for i in range(a.ndim)]), axis=ax)
    hi_ = np.take(c, np.arange(2 * r + 1, c.shape[ax]), axis=ax); lo_ = np.take(c, np.arange(0, c.shape[ax] - 2 * r - 1), axis=ax)
    return hi_ - lo_
def blur(img, mask, r):
    m = mask.astype(np.float32)
    num = img * m[..., None]
    for ax in (0, 1):
        num = box(num, r, ax); m = box(m, r, ax)
    return num / np.maximum(m[..., None], 1e-3)
# The plate where it shows in the fish (pale, grey, sharp-edged islands on the flank, named by three judges): found by colour and filled
# from the skin round it, a ring at a time; the picture before and after is written beside the result.
mxc, mnc = cooked.max(axis=2), cooked.min(axis=2)
satc = (mxc - mnc) / np.maximum(mxc, 1e-3)
local = blur(cooked, got, 12).mean(axis=2)
plateIn = got & (((cooked.mean(axis=2) > local * 1.18) & (satc < 0.3)) | ((mxc > 0.7) & (satc < 0.2)) | (cooked[..., 2] > cooked[..., 0] + 0.02))
plateIn = blur(plateIn[..., None].astype(np.float32), np.ones_like(plateIn), 2)[..., 0] > 0.05  # a little round them
print('PLATE', int(plateIn.sum()), 'texels of plate in the fish')
before = cooked.copy()
fill = got & ~plateIn
for _ in range(40):
    if not (got & ~fill).any(): break
    grown = blur(cooked, fill, 3)
    newly = got & ~fill & (blur(fill[..., None].astype(np.float32), np.ones_like(fill), 3)[..., 0] > 0.02)
    cooked = np.where(newly[..., None], grown, cooked); fill |= newly
# No islands at all, pale or dark, at the scale of centimetres: the scan's own blotches (its plate, its pale belly carried to the flank, its grill
# bars) were what three judges named. Its light and dark at that scale taken out against a wide blur of itself, about one even colour, so that
# only its grain stays (skin, spots, blisters, fine char); where the browning and the char lie is Heat.hlsl's, by the form and the doneness.
wide = blur(cooked, got, 36)
mean = (cooked * got[..., None]).sum(axis=(0, 1)) / max(got.sum(), 1)
yy, xx = np.mgrid[0:N, 0:N]
eyes = ((xx / N - 0.968) ** 2 + (yy / N - 0.040) ** 2 < 0.035 ** 2) | ((xx / N - 0.968) ** 2 + (yy / N - 0.110) ** 2 < 0.035 ** 2)
flat = np.clip(cooked / np.maximum(wide, 1e-3), 0.55, 1.6) * mean[None, None, :]
cooked = np.where(eyes[..., None], cooked, flat)
# Small dark specks (a few texels, the scan's char crumbs and grill dust) read as an even speckle over a done fish on the stone: each texel held
# to no darker than 0.8 of the skin round it within a few texels, so only the grain and the larger shading stay.
near = blur(cooked, got, 3)
lumC, lumN = cooked.mean(axis=2), near.mean(axis=2)
lift = np.where(eyes, 1.0, np.maximum(1.0, lumN * 0.8 / np.maximum(lumC, 1e-3)))
cooked = cooked * lift[..., None]
print('SPECKS', int((lift > 1.02).sum()), 'texels lifted')
print('FLAT', mean.round(3), 'the even colour')
for name, img_ in (('before', before), ('after', cooked)):
    o_ = bpy.data.images.new(name, N, N, alpha=True)
    o_.pixels = np.concatenate([img_, np.ones((N, N, 1), np.float32)], axis=2).ravel()
    o_.filepath_raw = out.replace('.png', f'_{name}.png'); o_.file_format = 'PNG'; o_.save()
soft = blur(cooked, got, 4)
# Run on past the islands' edges, so mip levels do not bleed the background in.
filled = got.copy(); res = np.where(got[..., None], soft, 0)
for _ in range(12):
    grown = blur(res, filled, 1); newly = ~filled & (blur(filled[..., None].astype(np.float32), np.ones_like(filled), 1)[..., 0] > 0.01)
    res = np.where(newly[..., None], grown, res); filled |= newly
img_out = bpy.data.images.new('cooked', N, N, alpha=True)
rgba = np.concatenate([res, np.ones((N, N, 1), np.float32)], axis=2)  # rows by v, from the bottom, as Blender's are
img_out.pixels = rgba.ravel()
img_out.filepath_raw = out; img_out.file_format = 'PNG'; img_out.save()
print('COOKED SKIN', out, int(got.sum()), 'texels on the fish')
