"""Blender: a duck's feather for the pouch, the reel and the flies: cut out of a real one's picture and laid on a card that arches as it does.
Tools/blender.sh --factory-startup -b -P Tools/make_feather.py -- <picture> Assets/Art/Tackle [look <folder>]
The picture: "Anas platyrhynchos (AM LB13331-4).jpg", Auckland War Memorial Museum, CC BY 4.0, 1888 by 1200, 38 pixels to the centimetre; the third of its tertial coverts."""
import bpy, sys, os, math
import numpy as np
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), 'camp'))
import kit
from kit import ease, blur, picture, save, bumps, sample

args = sys.argv[sys.argv.index('--') + 1:]; out = kit.out = os.path.abspath(args[1]); kit.clean()
X0, Y0, CW, CH, W, H = 1215, 730, 240, 400, 384, 640       # the part of the picture, from its top left, and the size of ours
whole = picture(os.path.abspath(args[0]))[::-1, :, :3]; raw = whole[Y0:Y0 + CH, X0:X0 + CW].astype(float)
y, x = np.mgrid[0:H, 0:W]; fy, fx = (y + .5) / H * CH - .5, (x + .5) / W * CW - .5
j, i = np.clip(fy.astype(int), 0, CH - 2), np.clip(fx.astype(int), 0, CW - 2); v, u = (fy - j).clip(0, 1)[..., None], (fx - i).clip(0, 1)[..., None]
p = (raw[j, i] * (1 - u) + raw[j, i + 1] * u) * (1 - v) + (raw[j + 1, i] * (1 - u) + raw[j + 1, i + 1] * u) * v
X, Y = fx * 3, fy * 3                                    # places as read off the part three times as large
paper = np.array([np.percentile(raw[..., c], 97) for c in range(3)])
dark = (paper - p).max(-1); alpha = ease(.06, .19, dark)
# Pale down and the hollow light patch are feather all the same: whatever lies between feather left and right, close by, is filled.
near = blur(alpha, 5, 5); alpha = np.maximum(alpha, ease(.62, .8, near) * ease(.02, .05, dark))
left = np.interp(Y, (0, 480, 520, 640, 720, 800, 860, 900, 960, 1000, 1040, 1080, 1100), (60, 60, 85, 110, 140, 150, 160, 185, 200, 215, 245, 268, 285))
right = np.interp(Y, (0, 360, 440, 560, 680, 780, 860, 1000, 1060), (480, 480, 510, 530, 552, 590, 640, 650, 620))   # its neighbours on the sheet
alpha *= (X > left) * (X < right) * (Y > 58) * (Y < 1098)
c = np.clip((p - (1 - alpha[..., None]) * paper) / np.maximum(alpha, .25)[..., None], 0, 1)
# Under the cut the colour runs on, or the small pictures draw a white seam round it.
for k in (2, 5, 12, 30): w = blur(alpha, k, k) + 1e-4; c = np.where((alpha < .3)[..., None], np.stack([blur(c[..., n] * alpha, k, k) / w for n in range(3)], -1) if k == 2 else c, c)
w = blur(alpha, 9, 9) + 1e-5; far = np.stack([blur(c[..., n] * alpha, 9, 9) / w for n in range(3)], -1); mean = (c * alpha[..., None]).sum((0, 1)) / alpha.sum()
c = np.where((alpha < .3)[..., None], np.where((w > .02)[..., None], far, mean), c)
rachis_y = (65, 200, 400, 520, 660, 790, 900, 975, 1060); rachis_x = (284, 281, 285, 300, 335, 400, 470, 520, 575)
stem = np.exp(-((X - np.interp(Y, rachis_y, rachis_x)) / np.interp(Y, (65, 400, 1060), (9, 6, 3))) ** 2) * (Y < 1000)
lum = c.mean(-1); height = .10 * stem + .12 * (lum - blur(lum, 4, 4))
flip = lambda a: a[::-1]
save('feather_d.png', np.concatenate([flip(c), flip(alpha)[..., None]], -1)); save('feather_n.png', bumps(flip(height), (.126, .126)))

# ---------------------------------------------------------------- the card: 7 cm from the end of the quill (-z) to the tip, the two halves of the vane fall away from the stem and the tip bends down
S = .07 / 1043; turn = math.radians(9); nx, nz = 12, 22; V, F, U = [], [], []
ys = np.linspace(52, 1112, nz + 1)
for Yk in ys:
    mid = float(np.interp(Yk, rachis_y, rachis_x)); lo, hi = float(np.interp(Yk, (52, 100, 240, 640, 850, 960, 1112), (262, 165, 90, 90, 135, 180, 260))), float(np.interp(Yk, (52, 100, 240, 420, 640, 860, 1000, 1112), (306, 345, 440, 510, 545, 640, 655, 600)))
    for k in range(nx + 1):
        q = k / nx * 2 - 1; Xk = mid + (q * (mid - lo) if q < 0 else q * (hi - mid)); a, b = (Xk - 284) * S, (Yk - 65) * S - .034; t = (Yk - 65) / 1043
        side = abs(Xk - mid) * S; lift = .0035 + .011 * t * (1 - t) * 1.6 - .0016 * t * t - 9 * side ** 2 * (1 + .6 * t) + .0006 * math.sin(Xk * .021 + Yk * .013) * min(1, side / .006)
        X_, Z_ = a * math.cos(turn) - (b + .034) * math.sin(turn), a * math.sin(turn) + (b + .034) * math.cos(turn) - .034
        V.append((-X_, -Z_, lift)); U.append((Xk / 720, 1 - Yk / 1200))
uv = []
for r in range(nz):
    for k in range(nx): f = (r * (nx + 1) + k, r * (nx + 1) + k + 1, (r + 1) * (nx + 1) + k + 1, (r + 1) * (nx + 1) + k); F.append(f); uv += [U[e] for e in f]
card = kit.mesh('feather', V, F, uv, ['feather'], sharp=180)
if sum(q.normal.z for q in card.data.polygons) < 0: card.data.flip_normals()
kit.export('feather', [card])
if 'look' in args:
    folder = args[args.index('look') + 1]; os.makedirs(folder, exist_ok=True); m = card.data.materials[0]; kit.dress({'feather': ('feather', (1, 1, 1), .2)}); t = m.node_tree; b = next(n for n in t.nodes if n.type == 'BSDF_PRINCIPLED'); d = next(n for n in t.nodes if n.type == 'TEX_IMAGE' and n.image.filepath.endswith('_d.png'))
    g = t.nodes.new('ShaderNodeMath'); g.operation = 'GREATER_THAN'; g.inputs[1].default_value = .4; t.links.new(d.outputs[1], g.inputs[0]); t.links.new(g.outputs[0], b.inputs['Alpha'])
    kit.sky((.7, .5, .4), 4); card.data.transform(kit.Matrix.Translation((0, 0, .02)))
    kit.shoot(f'{folder}/f0.jpg', (0, .001, .15), (0, 0, .02), 34, (1200, 800), 32); kit.shoot(f'{folder}/f1.jpg', (.09, .04, .06), (0, 0, .02), 34, (1200, 800), 32)
print('FEATHER DONE')
