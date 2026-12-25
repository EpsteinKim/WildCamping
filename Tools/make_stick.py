"""Blender: the stick a fish is roasted on (stick.fbx, stick_d.jpg, stick_n.jpg, stick_m.png): a crooked young alder shoot, its bark left on up to the fish, peeled and pointed towards the fire.
Tools/blender.sh --factory-startup -b -P Tools/make_stick.py -- Assets/Art/Camp <folder with diff.jpg of Poly Haven's hinoki_planks at 4k> [look <folder>]
The knife leaves a slanting, ragged edge with a sliver or two of bark; the wood under it is half a millimetre thinner, pale, scored by the blade, and browned by the smoke towards the point.
The middle line must stay as it is: Camper.StickAt follows it.
Peeled a hand's breadth before the mouth it had the colour of the head, and the fish wore a swordfish's bill: the bark now ends some 2 cm before the mouth of the usual fish, and what is bare there is toasted."""
import sys, os, math
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), 'camp'))
import kit
from kit import *
args = sys.argv[sys.argv.index('--') + 1:]; kit.out = os.path.abspath(args[0]); src = os.path.abspath(args[1]); clean()
LONG, SIDES, W, PAD = 1.15, 12, 2048, 8; ROW = 256; ALONG, ROUND = 2 * (W - 2 * PAD), ROW - 2 * PAD   # the skin unrolled: two strips of the picture, one for each half of its length
rng = np.random.default_rng(12); n_ = lambda along, round_: noise(rng, (ALONG, ROUND), along, round_)   # softness in texels of 0.28 mm along and 0.2 mm round; repeats round the stick
z = ((np.arange(ALONG) + .5) / ALONG * LONG)[:, None]; a = (np.arange(ROUND) / ROUND * TAU)[None]; z, a = np.broadcast_arrays(z, a)
apart = lambda at: np.abs((a - at + math.pi) % TAU - math.pi)

# ---------------------------------------------------------------- where the bark ends
PEEL = .822; edge = PEEL + .024 * np.cos(a - 1) + .0035 * np.cos(3 * a + 2) + .0016 * np.cos(8 * a) + .0010 * n_(18, 2.5)
for at, wide, far in ((1.35, .13, .050), (2.35, .09, .021), (4.6, .16, -.018), (5.5, .10, .026)): edge = edge + far * np.exp(-(apart(at + .5 * (z - PEEL)) / (wide * np.clip(1.4 - (z - PEEL) / max(far, .03), .25, 1.4))) ** 2)   # slivers, tapering, and a nick
past = z - edge; bark = ease(.0005, -.0005, past); bast = np.exp(-np.clip(past, 0, 1) / .0028) * (past > 0) * np.clip(.75 + .35 * n_(14, 1), 0, 1)

# ---------------------------------------------------------------- bark: smooth, brown, wrinkled along, with pale pores
skin = np.array((.088, .064, .041)) * (1 + .17 * n_(60, 22) + .10 * n_(9, 5) + .07 * n_(2, .8) + .07 * n_(26, 1.1))[..., None]; skin = mix(skin, (.115, .108, .082), .45 * ease(.3, 1.6, n_(90, 30)))   # a grey bloom
pores, scars = np.zeros((ALONG, ROUND)), np.zeros((ALONG, ROUND)); ii, jj = np.arange(ALONG), np.arange(ROUND)
for k in range(430):
    i, j, s = rng.uniform(0, ALONG * .79), rng.uniform(0, ROUND), rng.uniform(.6, 1.3); lo, hi = max(0, int(i) - 9), min(ALONG, int(i) + 10); u = (jj - j + ROUND / 2) % ROUND - ROUND / 2; pores[lo:hi] = np.maximum(pores[lo:hi], np.exp(-((ii[lo:hi] - i) / (2.6 * s))[:, None] ** 2 - (u / (1.7 * s)) ** 2) * rng.uniform(.5, 1))
for i, j in ((560, 30), (1010, 150), (1530, 70), (2060, 200)):   # where a twig was cut off
    u = (jj - j + ROUND / 2) % ROUND - ROUND / 2; q = np.hypot((ii - i)[:, None] / 11, u / 11); scars = np.maximum(scars, ease(1, .7, q)); skin = mix(skin, (.030, .023, .016), .8 * np.exp(-((q - 1.08) / .22) ** 2)); skin = mix(skin, np.array((.17, .125, .075)) * (1 + .1 * n_(2, 2))[..., None], scars * .8)
skin = mix(skin, np.array((.235, .185, .125)), .75 * np.clip(pores, 0, 1)); held = ease(.06, .14, z) * ease(.44, .30, z); skin = mix(skin, (.060, .040, .025), .45 * held * np.clip(.7 + .3 * n_(40, 20), 0, 1))   # darkened and polished by the hand

# ---------------------------------------------------------------- wood: a clear board of the photograph, wrapped so that its two edges meet
p = picture(src + '/diff.jpg'); p = linear(p[..., :3]); size = p.shape[0]; board = p[int(size * (1 - .455)):int(size * (1 - .395))]   # rows count from the bottom
across, along_ = np.linspace(0, 1, ROUND, endpoint=False), z[:, 0] / LONG * .62; fold = np.abs(across * 2 - 1)   # there and back again: no seam
wood = sample(board, np.broadcast_to(along_[:, None], z.shape), np.broadcast_to(.12 + .76 * fold[None], z.shape)); wood = wood / wood.mean((0, 1)); wood = np.array((.50, .355, .165)) * np.clip(wood, .3, 1.5) ** .8 * (1 + .035 * n_(120, 1.2) + .03 * n_(30, 14))[..., None]
cut = np.floor(z / .085 + .6 * np.sin(a * 2 + 1) + .35 * np.sin(a * 5)); turn = (np.sin(cut * 12.9) * 43.7) % 1; flat = np.abs(np.sin((a + turn * TAU) * 3.5)); ridge = np.exp(-(flat / .10) ** 2); chatter = np.exp(-(((z / .085 + .6 * np.sin(a * 2 + 1) + .35 * np.sin(a * 5)) % 1) / .012) ** 2)
wood = wood * (1 - .13 * ridge - .16 * chatter)[..., None]
smoke = .55 * ease(.80, .86, z + .010 * n_(60, 20)) + .45 * ease(.86, 1.0, z + .022 * n_(120, 40) + .010 * n_(20, 8)); wood = mix(wood, np.array((.135, .066, .026)) * (1 + .12 * n_(40, 3))[..., None], .86 * smoke); burnt = ease(1.095, 1.135, z + .008 * n_(14, 9)); wood = mix(wood, np.array((.020, .017, .015)), .92 * burnt)
wood = mix(wood, np.array((.205, .118, .046)) * (1 + .18 * n_(16, .9))[..., None], np.clip(bast, 0, 1) * .9)

skin = mix(skin, (.030, .021, .015), .6 * ease(.66, .84, z + .012 * n_(50, 16)))   # the fire has browned it too
c = mix(wood, skin, bark); c = c * (1 - .45 * np.exp(-(past / .0009) ** 2) * (past > 0))[..., None]
rise = bark * (.42 + .10 * np.clip(pores, 0, 1) + .035 * n_(26, 1.1) + .02 * n_(3, 1.5) - .10 * scars) + (1 - bark) * (.05 * bast * n_(14, .9) + .10 * flat - .05 * chatter + .012 * n_(60, .8)); normal = bumps(np.pad(rise, ((1, 1), (0, 0)), 'edge'), (.21, .283))[1:-1]
smooth = np.clip(bark * (.26 + .16 * held + .03 * n_(5, 3)) + (1 - bark) * (.30 - .06 * bast + .10 * smoke - .22 * burnt), 0, 1); shade = 1 - .4 * np.exp(-(past / .0012) ** 2) * (past > 0)
def strips(q):
    """The unrolled skin as two rows of the picture, with a little more than the whole on every side for the coarser pictures."""
    r = (np.arange(ROW) - PAD) % ROUND; return np.concatenate([np.swapaxes(q[np.clip(s * ALONG // 2 + np.arange(W) - PAD, 0, ALONG - 1)][:, r], 0, 1) for s in (0, 1)])
flatwise = normal.copy(); flatwise[..., 0], flatwise[..., 1] = normal[..., 1], normal[..., 0]   # along is to the right in the picture, round is up
save('stick_d.jpg', srgb(strips(c))); save('stick_n.jpg', strips(flatwise)); save('stick_m.png', mask(strips(shade), strips(smooth), 1)); print('BARK', f'{bark.mean():.2f}', 'ends', edge.min().round(3), edge.max().round(3))

# ---------------------------------------------------------------- the form
path = lambda t: (.012 * math.sin(t * 5) * (1 - t), t * LONG, .01 * math.sin(t * 8 + 1) * (1 - t))
fine = np.linspace(0, 1, 2001); q = np.array([path(t) for t in fine]); far = np.concatenate([[0], np.cumsum(np.linalg.norm(np.diff(q, axis=0), axis=1))]); far /= far[-1]
share = np.array(sorted({*np.linspace(0, .5, 14).round(4), *np.linspace(.5, .985, 19).round(4), .003, 1.})); at = np.interp(share, far, fine); l = at * LONG
r = np.interp(l, (0, PEEL), (.0085, .0061)); r = r + (np.interp(l, (PEEL - .05, PEEL, LONG), (.0058, .0056, .0006)) - r) * ease(PEEL - .027, PEEL + .033, l); r[0] *= .93
o = tube([path(t) for t in at], r, SIDES, 'stick', tile=1); uv = o.data.uv_layers[0].data; full = max(uv[i].uv[1] for f in o.data.polygons if len(f.vertices) == 4 for i in f.loop_indices)
for f in o.data.polygons:
    if len(f.vertices) > 4:   # the cut ends show wood
        for i in f.loop_indices: v = o.data.vertices[o.data.loops[i].vertex_index].co; uv[i].uv = (.62 + v.x * 1.5, .75 + v.z * 6)
        continue
    s = int(np.mean([uv[i].uv[1] for i in f.loop_indices]) / full > .5)
    for i in f.loop_indices: u, v = uv[i].uv; uv[i].uv = ((PAD + (v / full - .5 * s) * ALONG) / W, (s * ROW + PAD + u * ROUND) / (2 * ROW))
export('stick', [o, thinned(o, 'far', 300), thinned(o, 'farther', 100)])
if 'look' in args:
    folder = args[args.index('look') + 1]; os.makedirs(folder, exist_ok=True); dress(); sky((.7, .5, .4), 4); o.data.transform(Matrix.Translation((0, 0, .1)))
    for i, (eye, to, lens) in enumerate((((.45, .55, .55), (0, .55, .1), 24), ((.10, .70, .24), (0, .765, .1), 32), ((-.10, .78, .20), (0, .775, .1), 32), ((.10, .22, .25), (0, .30, .1), 32))): shoot(f'{folder}/{i}.jpg', eye, to, lens, (1100, 620))
print('STICK DONE')
