"""One sheet of pictures for the trader's cargo: crate, basket and jug (Poly Haven, CC0) a quarter each, in the last the tally board's paper, a board, brass and iron.
python Tools/make_trader_pictures.py <folder with Poly Haven sources> Assets/Art   (pillow, numpy)   writes Places/trader_d.jpg, trader_n.jpg, trader_m.png
Unity's rows count from below: quarter (0, 0) is below left."""
import sys, numpy as np
from PIL import Image, ImageDraw, ImageFont
src, art = sys.argv[1:3]; N = 1024; P = art + '/Places/'
def pic(path, size=(N, N)): return np.asarray(Image.open(path).convert('RGB').resize(size, Image.LANCZOS)).astype(float) / 255
def plain(a, x0, x1, y0=738, y1=868, up=138, soft=8):
    """The crate's carved letters planed off: the same boards from a hand higher laid over them, soft at the edge."""
    r = lambda v, lo, hi: np.clip(np.minimum(v - lo, hi - v) / soft, 0, 1); w = (r(np.arange(y0, y1), y0, y1 - 1)[:, None] * r(np.arange(x0, x1), x0, x1 - 1)[None])[..., None]
    a[y0:y1, x0:x1] = a[y0:y1, x0:x1] * (1 - w) + a[y0 - up:y1 - up, x0:x1] * w
d, n, m = np.zeros((2 * N, 2 * N, 3)), np.zeros((2 * N, 2 * N, 3)), np.zeros((2 * N, 2 * N, 4))
n[:] = (.5, .5, 1); m[..., 1] = 1
for a, (x, y) in {'wooden_crate_02': (0, 0), 'wicker_basket_02': (1, 0), 'jug_01': (0, 1)}.items():
    at = np.s_[(1 - y) * N:(2 - y) * N, x * N:(x + 1) * N]; t = f'{src}/{a}/textures/{a}_'
    arm = pic(t + 'arm_1k.jpg'); dif, nor = pic(t + 'diff_1k.jpg'), pic(t + 'nor_gl_1k.jpg')
    if a == 'wooden_crate_02':
        for p in (dif, nor, arm): plain(p, 14, 152); plain(p, 244, 380)
    if a == 'jug_01': dif = np.clip(dif.mean((0, 1)) * .9 + (dif.min(2, keepdims=True) * 0), 0, 1) * np.array([.62, .56, .46]) * (.93 + .1 * np.random.default_rng(1).random((N, N, 1))) # stoneware, no flowers
    d[at] = dif; n[at] = nor; m[at] = np.stack([arm[..., 2], arm[..., 0], arm[..., 0] * 0, 1 - arm[..., 1]], 2)
# The last quarter, above right: paper on the left 640 x 1024, then board, brass, iron.
sheet = Image.open(P + 'page_7_d.jpg').convert('RGB').resize((640, 1024), Image.LANCZOS); ink = ImageDraw.Draw(sheet)
def write(x, y, text, size, tone=(38, 34, 32)):
    ink.text((x, y), text, font=ImageFont.truetype(P + 'NanumPen.ttf', size), fill=tone, stroke_width=1, stroke_fill=tone)
write(52, 40, '적고 가져가시오', 104); write(60, 170, '기슭을 한 바퀴 돌고 옵니다', 56, (70, 60, 54))
for i, (what, marks) in enumerate((('물고기', 13), ('말린 생선', 4), ('깎은 루어', 2), ('깃털, 털', 6))):
    y = 300 + i * 118; write(60, y, what, 66)
    for k in range(marks):  # strokes in fives, the fifth across the four
        g, j = divmod(k, 5); x = 300 + g * 112 + j * 19; r = np.random.default_rng(i * 40 + k).uniform(-4, 4, 4)
        ink.line((x + r[0], y + 8 + r[1], x + r[2], y + 62 + r[3]) if j < 4 else (300 + g * 112 - 12, y + 50 + r[1], 300 + g * 112 + 72, y + 18 + r[3]), fill=(52, 44, 42), width=6)
write(60, 800, '아침 여덟 시부터 세 시까지', 58, (70, 60, 54))
q = np.s_[0:N, N:N + 640]; d[q] = np.asarray(sheet) / 255. * .82; m[q] = (0, 1, 0, .12)
q = np.s_[0:N, N + 640:N + 896]; d[q] = pic(P + 'planks_warm_d.jpg')[:, 172:428] * .8; n[q] = pic(P + 'planks_warm_n.jpg')[:, 172:428]; m[q] = (0, 1, 0, .3)
r = np.random.default_rng(5); grain = np.asarray(Image.fromarray((r.random((64, 16)) * 255).astype(np.uint8)).resize((128, 1024), Image.BICUBIC)) / 255.
q = np.s_[0:N, N + 896:]; k = grain[..., None]
half = np.arange(N)[:, None, None] < N // 2
d[q] = np.where(half, np.array([.60, .43, .20]) * (.75 + .3 * k), np.array([.23, .2, .18]) * (.8 + .4 * k)); m[q] = np.concatenate([np.ones((N, 128, 2)), np.zeros((N, 128, 1)), np.where(half, .72 - .3 * k, .45 - .2 * k)], 2)
save = lambda a, name: Image.fromarray((np.clip(a, 0, 1) * 255 + .5).astype(np.uint8)).save(P + name, **({'quality': 92} if name.endswith('jpg') else {}))
save(d, 'trader_d.jpg'); save(n, 'trader_n.jpg'); save(m, 'trader_m.png'); print('TRADER PICTURES', d.shape)
