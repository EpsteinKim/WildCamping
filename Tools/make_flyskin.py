"""Blender: the one picture of all flies (fly_d.png, 512 x 512, rows from the bottom), cut out of the same sheet of real duck feathers as make_feather.py.
Tools/blender.sh --factory-startup -b -P Tools/make_flyskin.py -- <picture> Assets/Art/Tackle
0..256 x 0..384: the barred tip of a side feather, the dry fly's wing. 256..448 x 0..384: the end of a white covert, the moth's wing. In both the root is below.
0..256 x 400..496: barbs for the hackle, nearly white, so that the dressing's colour tints them. 256..448 x 400..496: the larva's skin, u from belly over the back to belly, v from tail to head.
464..512 x 0..384: deer hair, v from root to tip, every column another hair. 464..512 x 400..496: plain white, for bodies."""
import sys, os, math
import numpy as np
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), 'camp'))
import kit
from kit import ease, blur, picture, save, noise
args = sys.argv[sys.argv.index('--') + 1:]; kit.out = os.path.abspath(args[1]); rng = np.random.default_rng(11)
raw = picture(os.path.abspath(args[0]))[::-1, :, :3].astype(float)

def lay(w, h, root, tip, half):
    """The part of the sheet about the line root to tip (pixels, x and y from the top left), stood up in a tile; and where on the sheet each texel lies."""
    y, x = np.mgrid[0:h, 0:w]; v, u = (y + .5) / h, (x + .5) / w * 2 - 1; r, t = np.array(root, float), np.array(tip, float); way = t - r; side = np.array((-way[1], way[0])) / np.linalg.norm(way) * half
    X, Y = r[0] + way[0] * v + side[0] * u, r[1] + way[1] * v + side[1] * u; i, j = X.astype(int), Y.astype(int); a, b = (X - i)[..., None], (Y - j)[..., None]
    return (raw[j, i] * (1 - a) + raw[j, i + 1] * a) * (1 - b) + (raw[j + 1, i] * (1 - a) + raw[j + 1, i + 1] * a) * b, X, Y, u, v
def inside(X, Y, outline):
    hit = np.zeros(X.shape, bool)
    for (x0, y0), (x1, y1) in zip(outline, outline[1:] + outline[:1]):
        if y0 != y1: hit ^= ((Y > y0) != (Y > y1)) & (X < (x1 - x0) * (Y - y0) / (y1 - y0) + x0)
    return hit.astype(float)
def spread(c, alpha):
    """Under the cut the colour runs on, or the small pictures draw a pale seam round it."""
    w = blur(alpha, 9, 9) + 1e-5; far = np.stack([blur(c[..., n] * alpha, 9, 9) / w for n in range(3)], -1); mean = (c * alpha[..., None]).sum((0, 1)) / alpha.sum()
    return np.where((alpha < .35)[..., None], np.where((w > .03)[..., None], far, mean), c).clip(0, 1)

full = np.ones((512, 512, 4))
# --- the barred feather; read off the sheet three times as large, from (480, 680)
p, X, Y, u, v = lay(256, 384, (480 + 790 / 3, 680 + 372 / 3), (480 + 150 / 3, 680 + 185 / 3), 64)
edge = [(480 + a / 3, 680 + b / 3) for a, b in ((135, 180), (190, 90), (260, 62), (480, 58), (600, 120), (760, 250), (840, 300), (840, 440), (760, 480), (700, 478), (480, 486), (330, 478), (240, 440), (150, 320))]
paper = np.array([np.percentile(raw[690:900, 480:1000, k], 95) for k in range(3)]); dark = (paper - p).max(-1); solid = blur(ease(.05, .16, dark), 3, 3)
alpha = inside(X, Y, edge) * np.maximum(ease(.10, .2, dark), ease(.22, .42, solid))
c = np.clip(p / paper, 0, 1).mean(-1, keepdims=True) * np.array((1, .975, .93)); c = np.clip((c - .12) / .80, .03, 1)
full[:384, :256] = np.concatenate([spread(c, alpha), alpha[..., None]], -1)
bars = c.mean(-1)
# --- the white covert, from (0, 150): its photograph is blown out, so the barbs themselves are drawn in, as they lie, forward and out from the stem
p, X, Y, u, v = lay(192, 384, (510 / 3, 150 + 690 / 3), (572 / 3, 150 + 1174 / 3), 46)
edge = [(a / 3, 150 + b / 3) for a, b in ((398, 680), (408, 800), (434, 930), (474, 1050), (524, 1140), (575, 1170), (620, 1138), (648, 1020), (655, 900), (637, 790), (606, 680))]
barb = (v * 384 - 150 * np.abs(u) ** 1.35 + 5 * noise(rng, (384, 192), 34)); n = noise(rng, (1024,), 1.3); lines = np.interp(barb * 1.0 + 300, np.arange(1024), n); wide = np.interp(barb + 300, np.arange(1024), noise(rng, (1024,), 7))
alpha = ease(.42, .58, blur(inside(X, Y, edge), 9, 9))
for at, deep in ((40, .55), (118, .42), (171, .62), (236, .5)):  # a few places where the barbs have come apart
    s = -1 if at % 2 else 1; gap = np.abs(barb - at) < 2.6 * ease(deep, 1, np.abs(u)) + .1; alpha = np.where(gap & (u * s > deep), 0, alpha)
lum = np.clip(p / paper, 0, 1).mean(-1); stem = np.exp(-(u / .02) ** 2)
c = np.clip((.90 + .020 * lines + .016 * wide - .5 * np.clip(.86 - lum, 0, 1) - .10 * stem * (1 - .7 * v)), 0, 1)[..., None] * np.array((1, .985, .945))
full[:384, 256:448] = np.concatenate([spread(c, alpha), alpha[..., None]], -1)
# --- barbs for the hackle: the bars of the same feather, faint
part = bars[150:246]; full[400:496, :256, :3] = np.clip(.86 + .55 * (blur(part, .6, .6) - part.mean()), .45, 1)[..., None]
# --- the larva: dark over the back, broken by pale seams between the rings, paler and flecked down the sides
y, x = np.mgrid[0:96, 0:192]; a = np.abs((x + .5) / 96 - 1); v = (y + .5) / 96; f = noise(rng, (96, 192), 1.8); g = noise(rng, (96, 192), 5)
back = 1 - ease(.30, .62, a + .05 * g); ring = np.abs(np.sin(math.pi * 9.5 * v ** .92)); seam = 1 - ease(.12, .4, ring)
tone = 1 - back * (.62 - .34 * seam + .05 * f); tone -= ease(1.2, 2.4, f) * .22 * ease(.75, .5, a)
full[400:496, 256:448, :3] = np.clip(tone, .16, 1)[..., None] * (1 - back[..., None] * np.array((0, .06, .16)))
# --- deer hair: no two of one shade, pale, a darker band before the tip
y, x = np.mgrid[0:384, 0:48]; v = (y + .5) / 384; tone = .84 + .13 * noise(rng, (48,), .5)[x[0]][None].clip(-1.6, 1.2) - .16 * np.exp(-((v - .86) / .07) ** 2)
full[:384, 464:, :3] = np.clip(tone, .4, 1)[..., None] * np.array((1, .98, .94))
for x0, x1 in ((0, 256), (256, 448)): full[380:388, x0:x1, 3] = 0; full[:384, [x0, x0 + 1, x1 - 1], 3] = 0   # nothing of the neighbours at the edges
save('fly_d.png', full); print('FLYSKIN DONE')
