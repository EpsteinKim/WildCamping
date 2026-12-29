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
def fray(alpha, u, v, slits, tip):
    """A bunch of barbs, not a leaf: slits that open towards the tip, and every barb of its own length. `slits`: (across, from how far up, how wide at the tip)."""
    for at, low, wide in slits: alpha = np.where(np.abs(u - at - .05 * (v - low) * np.sign(at)) < wide * np.maximum(0, (v - low) / (1 - low)) ** .8, 0, alpha)
    return np.where(v > tip(u), 0, alpha)
each = noise(rng, (64,), .7)
own = full[:384, :256, 3]; y, x = np.mgrid[0:384, 0:256]; V, U = (y + .5) / 384, (x + .5) / 128 - 1
full[:384, :256, 3] = fray(own, U, V, ((-.62, .55, .05), (-.36, .70, .05), (-.12, .48, .06), (.10, .74, .045), (.33, .58, .06), (.58, .66, .05)), lambda u: .955 - .10 * u ** 2 + .022 * each[((u + 1) * 31).astype(int)])
# --- a slip of white quill: barbs side by side from end to end, the whiteness and the shade between them from the white covert, from (0, 150). Its photograph is blown out, so the barbs themselves are drawn in
p = np.clip(raw[150 + 330:150 + 380, 175:200] / paper, 0, 1).mean((0, 1)); y, x = np.mgrid[0:384, 0:192]; v, u = (y + .5) / 384, (x + .5) / 96 - 1
place = (u * .5 + .5 + .03 * np.sin(v * 3) + .006 * noise(rng, (384, 192), 30)) * 46; k = np.clip(place.astype(int), 0, 63); within = np.abs(place - k - .5) * 2
tone = .90 + .07 * each[k].clip(-1.4, 1.4) - .42 * within ** 3 - .05 * noise(rng, (384, 192), 2) * .4
alpha = fray(np.ones((384, 192)), u, v, ((-.80, .35, .07), (-.62, .66, .07), (-.42, .50, .08), (-.20, .74, .08), (.02, .56, .09), (.20, .70, .07), (.40, .42, .09), (.60, .62, .08), (.80, .34, .07), (-.88, .15, .02), (-.70, .22, .025), (-.50, .12, .02), (-.31, .25, .025), (-.11, .10, .02), (.11, .20, .025), (.31, .14, .02), (.51, .24, .025), (.71, .16, .02)), lambda u: .975 - .20 * ((u + .25) / 1.25) ** 2 + .035 * each[((u + 1) * 23).astype(int) % 64])
alpha = np.where((np.abs(u) > .93 + .02 * noise(rng, (384, 1), 6)), 0, alpha)
c = np.clip(tone, 0, 1)[..., None] * np.clip(p * (1, .995, .97), .9, 1)
full[:384, 256:448] = np.concatenate([spread(c, alpha), alpha[..., None]], -1)
# --- barbs for the hackle: the bars of the same feather, faint
part = bars[150:246]; full[400:496, :256, :3] = np.clip(.86 + .55 * (blur(part, .6, .6) - part.mean()), .45, 1)[..., None]
# --- the larva: dark over the back, broken by pale seams between the rings, paler and flecked down the sides
y, x = np.mgrid[0:96, 0:192]; a = np.abs((x + .5) / 96 - 1); v = (y + .5) / 96; f = noise(rng, (96, 192), 1.8); g = noise(rng, (96, 192), 5)
back = 1 - ease(.30, .62, a + .05 * g); ring = np.abs(np.sin(math.pi * 9.5 * v ** .92)); seam = 1 - ease(.12, .4, ring)
tone = 1 - back * (.56 - .30 * seam + .05 * f); tone -= ease(1.2, 2.4, f) * .22 * ease(.75, .5, a)
full[400:496, 256:448, :3] = np.clip(tone, .16, 1)[..., None] * (1 - back[..., None] * np.array((0, .12, .34)))
# --- deer hair: pale at the butt, tan to ginger further out, darker before the tip; no two of one shade
y, x = np.mgrid[0:384, 0:48]; v = (y + .5) / 384; own = noise(rng, (48,), .5).clip(-1.6, 1.6)[x[0]][None]; warm = (ease(.05, .75, v) * (.62 + .28 * own)).clip(0, 1)[..., None]
full[:384, 464:, :3] = (np.array((.97, .90, .77)) * (1 - warm) + np.array((.80, .60, .38)) * warm) * (1 + .13 * own - .30 * np.exp(-((v - .88) / .08) ** 2))[..., None].clip(0, 1.03)
for x0, x1 in ((0, 256), (256, 448)): full[380:388, x0:x1, 3] = 0; full[:384, [x0, x0 + 1, x1 - 1], 3] = 0   # nothing of the neighbours at the edges
save('fly_d.png', full); print('FLYSKIN DONE')
