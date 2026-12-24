"""Leaves and bark of alder for Tools/make_sprays.py leafy and the trees' stems, cut out of photographs of real ones. Needs numpy and PIL.
python3 Tools/make_alder_sources.py <folder with incana.jpg glutinosa.jpg grey.jpg trunk.jpg> <folder of the scans, gets AlderLeaves/> Assets/Art/Trees
Wikimedia Commons: Alnus incana 010701 (public domain), Ольха чёрная листья (CC0), 20130711Grauerle Marlach5 (CC0), Common alder trunk with leaves (CC0)."""
import os, sys
import numpy as np
from PIL import Image, ImageDraw
src, scans, out = sys.argv[1:4]; N = 2048; rng = np.random.default_rng(4)
line = lambda a: np.where(a < .04045, a / 12.92, ((a + .055) / 1.055) ** 2.4)
curve = lambda a: np.where(a < .0031308, a * 12.92, 1.055 * np.clip(a, 0, None) ** (1 / 2.4) - .055)
def soft(a, w):
    k = int(3 * w) + 1; g = np.exp(-(np.arange(-k, k + 1) / w) ** 2 / 2); g /= g.sum()
    for axis in (0, 1): a = np.apply_along_axis(lambda r: np.convolve(np.pad(r, k, 'edge'), g, 'valid'), axis, a)
    return a
grey = np.array([.21, .72, .07])

# foot, tip, and the rim by hand once round, in pixels of the photograph; the mean colour it gets, linear: two upper sides and a dull, pale one, as the under sides are
LEAVES = (
    ('incana', 2.307, (0, 0), (178, 283), (838, 333), ((178, 283), (210, 215), (250, 165), (310, 125), (380, 98), (440, 82), (500, 80), (560, 88), (620, 95), (680, 122), (730, 165), (775, 215), (805, 262), (838, 333), (820, 360), (780, 398), (730, 430), (670, 465), (610, 495), (540, 518), (480, 515), (420, 505), (350, 495), (290, 475), (230, 445), (185, 405), (160, 360), (160, 315)), (.056, .118, .034)),
    ('glutinosa', 3.014, (-837, 0), (1230, 270), (978, 60), ((1230, 270), (1237, 230), (1232, 180), (1215, 125), (1180, 75), (1130, 45), (1080, 30), (1030, 35), (990, 52), (967, 85), (967, 120), (980, 160), (1010, 200), (1050, 235), (1100, 262), (1160, 275)), (.070, .135, .036)),
    ('grey', 2.364, (359.6, -502), (262, 735), (335, 1240), ((262, 735), (330, 745), (420, 785), (500, 825), (560, 880), (595, 950), (610, 1025), (600, 1090), (560, 1150), (500, 1195), (420, 1195), (370, 1235), (335, 1240), (290, 1235), (215, 1190), (150, 1135), (100, 1060), (60, 1010), (40, 930), (50, 850), (90, 790), (150, 735)), (.098, .148, .070)),
)
W, H = 640, 660  # of a leaf in the sheet, 3 by 2 with their mirror pictures
sheet = {'Color': np.zeros((N, N, 3)), 'Opacity': np.zeros((N, N)), 'NormalGL': np.tile([.5, .5, 1.], (N, N, 1))}
for k, (name, scale, (dx, dy), foot, tip, rim, tone) in enumerate(LEAVES):
    photo = np.asarray(Image.open(f'{src}/{name}.jpg').convert('RGB')) / 255.; at = lambda p: np.array([(p[0] + dx) * scale, (p[1] + dy) * scale])
    f, t = at(foot), at(tip); up = (t - f) / np.linalg.norm(t - f); side = np.array([-up[1], up[0]]); long = np.linalg.norm(t - f); px = long / (H - 24)
    r = np.array([at(p) for p in rim]) - f; flat = np.stack([r @ side / px + W / 2, H - 12 - r @ up / px], -1)
    wide = np.ptp(flat[:, 0]); squeeze = min(1, (W - 24) / wide); mid = (flat[:, 0].min() + flat[:, 0].max()) / 2
    y, x = np.mgrid[0:H, 0:W].astype(float); a, b = ((x - W / 2) / squeeze + mid - W / 2) * px, (H - 12 - y) * px; p = f + a[..., None] * side + b[..., None] * up
    q = [np.clip(p[..., i], 0, photo.shape[1 - i] - 2) for i in (0, 1)]; x0, y0 = (v.astype(int) for v in q); u, v = q[0] - x0, q[1] - y0; u, v = u[..., None], v[..., None]
    c = line((photo[y0, x0] * (1 - u) + photo[y0, x0 + 1] * u) * (1 - v) + (photo[y0 + 1, x0] * (1 - u) + photo[y0 + 1, x0 + 1] * u) * v)
    edge = np.stack([(flat[:, 0] - mid) * squeeze + W / 2, flat[:, 1]], -1); s = np.linspace(0, len(edge), 900, endpoint=False); i = s.astype(int); ring = edge[i] + (np.roll(edge, -1, 0)[i] - edge[i]) * (s - i)[:, None]
    away = ring - ring.mean(0); away /= np.linalg.norm(away, axis=1)[:, None]; ring = ring + away * (np.linspace(0, 44, 900) % 1 * 13 - 4)[:, None]  # teeth
    big = Image.new('L', (W * 2, H * 2)); ImageDraw.Draw(big).polygon([tuple(q * 2) for q in ring], fill=255); hole = np.asarray(big.resize((W, H), Image.LANCZOS)) / 255.
    if name == 'grey':  # a red petal lies on it
        red = soft(((c[..., 0] > c[..., 1] * 1.25) & (hole > .5)).astype(float), 5) > .05; c[red] = np.roll(c, (-70, -40), (0, 1))[red]
    lum = c @ grey; inner = hole > .5; fill = np.where(inner, lum, lum[inner].mean()); veins = fill / soft(fill, 26); broad = soft(fill, 26) / fill[inner].mean()
    tint = c / lum[..., None]; tint = tint / tint[inner].mean(0); tint = np.stack([soft(np.where(inner, tint[..., i], 1), 9) for i in range(3)], -1)
    n = np.clip(1 + (veins - 1) * 1.25, .45, 1.7) * np.clip(broad, .5, 2) ** .25; c = np.array(tone) * tint ** .5 * (n / n[inner].mean())[..., None]
    c = np.where(inner[..., None], c, np.array(tone)); high = soft(veins, 1.2) * 5; gy, gx = np.gradient(high); m = np.dstack([-gx, gy, np.ones_like(gx)]); m /= np.linalg.norm(m, axis=-1, keepdims=True)
    for flip in (0, 1):
        X, Y = 20 + k * 672, 20 + flip * 700; turn = (lambda z: z[:, ::-1]) if flip else (lambda z: z); mm = turn(m).copy(); mm[..., 0] *= -1 if flip else 1
        sheet['Color'][Y:Y + H, X:X + W] = curve(turn(c)); sheet['Opacity'][Y:Y + H, X:X + W] = turn(hole); sheet['NormalGL'][Y:Y + H, X:X + W] = mm * .5 + .5
        box = np.flatnonzero(turn(hole).max(0) > .5); print('LEAF', name, (X + int(box[0]), Y + 8, X + int(box[-1]), Y + H - 12))
os.makedirs(f'{scans}/AlderLeaves', exist_ok=True)
for name, a in sheet.items(): Image.fromarray((np.clip(a, 0, 1) * 255 + .5).astype(np.uint8)).save(f'{scans}/AlderLeaves/AlderLeaves_{name}.jpg', quality=95, subsampling=0)

# ---- bark: the smooth part of a young stem, evened out and laid over itself until it repeats; the picture goes round a stem of some 40 cm once. Forest.Skin halves it: what is seen is .2 of the light, as on real young alder
photo = line(np.asarray(Image.open(f'{src}/trunk.jpg').convert('RGB').crop((2700, 40, 4560, 1480)).resize((496, 384), Image.LANCZOS)) / 255.); lum = photo @ grey
even = photo / np.maximum(np.stack([soft(photo[..., i], 45) for i in range(3)], -1), 1e-3); M = 1024; total, weight = np.zeros((M, M, 3)), np.full((M, M, 1), 1e-6)
h, w = lum.shape; yy, xx = np.mgrid[0:h, 0:w]; feather = np.clip(np.minimum.reduce([yy, xx, h - 1 - yy, w - 1 - xx]) / 24, 0, 1)[..., None]
for row in range(5):
    for col in range(4):
        part = even[:, ::-1] if rng.random() < .5 else even; y, x = (int(row * M / 5 + rng.integers(-30, 30)) + np.arange(h)) % M, (int(col * M / 4 + (row % 2) * 120 + rng.integers(-50, 50)) + np.arange(w)) % M
        keep = np.ix_(y, x); total[keep] = total[keep] * (1 - feather) + part * feather; weight[keep] = np.maximum(weight[keep], feather)
cloud = np.fft.irfft2(np.fft.rfft2(rng.normal(0, 1, (M, M))) * np.exp(-((np.fft.fftfreq(M)[:, None] * 150) ** 2 + (np.fft.rfftfreq(M)[None] * 60) ** 2)), (M, M)); cloud /= cloud.std()
c = np.array([.37, .345, .3]) * np.clip(total / total.mean((0, 1)), .2, 3) ** .65 * (1 + .13 * cloud)[..., None]
Image.fromarray((np.clip(curve(c), 0, 1) * 255 + .5).astype(np.uint8)).save(f'{out}/alder_bark_d.jpg', quality=92)
high = np.tile(total @ grey, (3, 3))[M - 64:2 * M + 64, M - 64:2 * M + 64]; high = soft(high, 1.1) * 2.2; gy, gx = np.gradient(high); m = np.dstack([-gx, gy, np.ones_like(gx)])[64:-64, 64:-64]; m /= np.linalg.norm(m, axis=-1, keepdims=True)
Image.fromarray(((m * .5 + .5) * 255 + .5).astype(np.uint8)).save(f'{out}/alder_bark_n.jpg', quality=92); print('BARK', c.mean((0, 1)).round(3))
