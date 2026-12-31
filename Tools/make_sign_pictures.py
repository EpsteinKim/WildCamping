"""The one picture of all trail signs (Places/sign_d.jpg, sign_n.jpg): twelve boards of 68 x 16 cm with their names routed in, then a plain strip for edges, then the post, 32 cm round and 2 m long. 10 px/cm.
Wood: Poly Haven's wood_planks_grey and the camp's pole, both already in the game. Letters: Nanum Gothic Bold (OFL), its corners rounded off as the bit of a router leaves them.
uv run --no-project --with pillow --with numpy --with scipy python Tools/make_sign_pictures.py <NanumGothic-Bold.ttf>"""
import sys
import numpy as np
from PIL import Image, ImageDraw, ImageFont
from scipy import ndimage as nd

ART = 'Assets/Art/'
NAMES = ['개울', '폭포', '잠긴 나무', '산속 온천', '바람 고개', '대피소', '북벽', '거울 못', '야영지', '산정 호수', '연습 절벽', '']   # PlacesBuilder.Names in the same order
W, H, ROW, BOARD, PLAIN = 2048, 1024, 160, 676, 64   # px; row and board as in Tools/make_signs.py
CELL, BIT, DEEP = W // 3, 5.2, 7   # a cell; half the router's bit, and how deep it goes, in px
rng = np.random.default_rng(5)

def load(name): return np.asarray(Image.open(ART + name).convert('RGB'), np.float32) / 255
def linear(c): return np.where(c <= .04045, c / 12.92, ((c + .055) / 1.055) ** 2.4)
def srgb(c): c = np.clip(c, 0, 1); return np.where(c <= .0031308, c * 12.92, 1.055 * c ** (1 / 2.4) - .055)
def small(a, h, w): return np.stack([np.asarray(Image.fromarray(a[..., k]).resize((w, h), Image.LANCZOS)) for k in range(3)], -1)
def turned(n):
    """A normal picture (green up) with its grain laid from upright to level."""
    n = np.rot90(n, -1) * 2 - 1; return np.stack([n[..., 1], -n[..., 0], n[..., 2]], -1)
def slopes(h):
    n = np.stack([-np.gradient(h, axis=1), np.gradient(h, axis=0), np.ones_like(h)], -1); return n / np.linalg.norm(n, axis=-1, keepdims=True)
def soft(a, b, x): t = np.clip((x - a) / (b - a), 0, 1); return t * t * (3 - 2 * t)

grey, grey_n = linear(np.rot90(load('Places/planks_grey_d.jpg'), -1)), turned(load('Places/planks_grey_n.jpg'))   # five planks one above the other, 29 px/cm
pole, pole_n = linear(np.rot90(load('Camp/pole_d.jpg'), -1)), turned(load('Camp/pole_n.jpg'))
colour, normal, height = np.zeros((H, W, 3), np.float32), np.zeros((H, W, 3), np.float32), np.zeros((H, W), np.float32)
normal[..., 2] = 1
PLANK = 2048 / 5

def plank(i, h, w, away=0):
    """A piece of one of the planks without its nails and seams, weathered to silver as a board out in the sun is."""
    y = int((i % 5) * PLANK + 22 + away); x = 200 if i // 5 % 2 == 0 else 60; high = int(PLANK - 44 - away)
    piece = slice(y, y + high), slice(x, min(2048, x + 1780))
    c, n = grey[piece], grey_n[piece]
    if i // 5 % 2: c, n = c[:, ::-1], n[:, ::-1] * (-1, 1, 1)
    c, n = small(c, h, w), small(n.astype(np.float32), h, w)
    c /= nd.gaussian_filter(c, (30, 60, 0)) / c.mean((0, 1)) * .5 + .5 * 1   # half of the broad stains stay
    tone = c.mean(-1, keepdims=True); c = tone + (c - tone) * .6
    c = c / c.mean() * np.array([.315, .29, .25]) * (.88 + .2 * rng.random())
    return c, n

for i, name in enumerate(NAMES):
    r, k = divmod(i, 3); y, x = r * ROW, k * CELL
    c, n = plank(i, ROW, CELL)
    # Sun and rain take the soft wood: its hard rings stand up in lines that run the whole length, pale, with grey dirt between them. Flecks and blotches alone were concrete.
    c = np.minimum(c, nd.gaussian_filter(c, (3, 12, 0)) * 1.35)
    bend = np.cumsum(nd.gaussian_filter1d(rng.standard_normal(CELL), 60)) * .5; bend -= bend.mean(); lines = rng.standard_normal((ROW + 80, CELL)); yy, xx = np.mgrid[0:ROW, 0:CELL]
    ring = sum(k * (g / g.std()) for k, g in ((.65, nd.gaussian_filter(lines, (1.1, 160))), (.35, nd.gaussian_filter(rng.standard_normal(lines.shape), (3.2, 220)))))
    ring = np.clip(nd.map_coordinates(ring, [yy + 40 + bend[None], xx], order=1, mode='nearest'), -1.8, 1.8)
    c = c * (1 + .2 * ring)[..., None]; h = 1.1 * ring.astype(np.float32)
    if name:
        big = 4
        m = Image.new('L', (CELL * big, ROW * big)); d = ImageDraw.Draw(m); f = ImageFont.truetype(sys.argv[1], (126 if len(name) < 4 else 112) * big)   # as large as the board takes: at 104 they were not read from seven metres on a screen 720 px high
        spread = 7 * big; wide = [d.textlength(ch, f) * (.45 if ch == ' ' else 1) for ch in name]; at = (CELL * big - sum(wide) - spread * (len(name) - 1)) / 2
        for ch, w in zip(name, wide):
            d.text((at, ROW * big / 2 + rng.uniform(-2, 2) * big), ch, 255, f, anchor='lm'); at += w + spread
        a = np.asarray(m) > 127; q = 3 * big; yy, xx = np.mgrid[-q:q + 1, -q:q + 1]
        a = nd.binary_opening(a, yy ** 2 + xx ** 2 <= (2.6 * big) ** 2); a = nd.binary_dilation(a, nd.generate_binary_structure(2, 1), 6)   # the bit is round, and 1.4 cm wide: thinner strokes were lost from eight metres
        far = np.asarray(Image.fromarray(nd.distance_transform_edt(a).astype(np.float32) / big).resize((CELL, ROW), Image.BOX))
        cut = soft(0, 2.2, far); h -= DEEP * cut * (1 + .12 * nd.gaussian_filter(rng.standard_normal(h.shape), (1, 14)) * 5)
        # Dirt and damp stay in the groove; its upper edge is worn pale.
        # Rain and sun wash it out again along the grain, here more, there less: in one even black it was printed.
        faded = soft(-.1, 1.5, ring * .45 + nd.gaussian_filter(rng.standard_normal(h.shape), (1.5, 22)) * 9 + nd.gaussian_filter(rng.standard_normal(h.shape), (12, 45)) * 26)
        c = c * (1 - cut[..., None] * (1 - np.array([.06, .05, .042]) - .12 * faded[..., None]))
        c = c * (1 + .16 * (soft(4, 0, nd.distance_transform_edt(far <= .05)) * (far <= .05))[..., None])
    # Cracks from the ends along the grain, two from the blunt one and one from the tip, half a centimetre wide where they begin; darker toward the end and the lower edge, where water stands.
    for side in (0, 0, 1):
        row, long = rng.uniform(.18, .85) * ROW if side == 0 else rng.uniform(.42, .58) * ROW, rng.uniform(110, 240); xs = np.arange(CELL); off = (CELL - BOARD) / 2
        run = (xs - off) if side == 0 else (CELL - off - xs); line = row + np.cumsum(rng.normal(0, .12, CELL)); w = np.clip(3.2 * (1 - run / long), 0, 3.2) * (run < long)
        gap = np.clip(1 - np.abs(np.arange(ROW)[:, None] - line) / np.maximum(w, 1e-3), 0, 1) * (w > 0); c *= 1 - .8 * gap[..., None]; h -= 6 * gap
    v = np.arange(ROW)[:, None] / ROW; c *= ((1 - .22 * soft(.8, .95, v)) * (1 + .35 * np.maximum(soft(.07, .02, v), soft(.93, .98, v))))[..., None]   # hands and weather have rubbed the edges pale
    colour[y:y + ROW, x:x + CELL], normal[y:y + ROW, x:x + CELL], height[y:y + ROW, x:x + CELL] = c, n, h

# The last cell is blank but for the sawn top of the post in its middle, 11 cm across: rings, split from the heart, grey and nearly black toward the rim.
yy, xx = np.mgrid[0:ROW, 0:CELL]; dy, dx = yy - ROW / 2, xx - CELL / 2; a = np.arctan2(dy, dx); far = np.hypot(dx, dy) * (1 + .03 * np.sin(2 * a + 1) + .015 * np.sin(5 * a))
ring = .5 + .5 * np.sin(far * 1.5 + .6 * np.sin(3 * a)); split = np.zeros_like(far)
for way, long in ((.4, 62), (1.9, 34), (2.9, 48), (4.4, 58), (5.5, 30)): split = np.maximum(split, np.clip(1 - np.abs((a % (2 * np.pi) - way) * far + 2 * np.sin(far / 9)) / np.maximum(.2, 2.2 * far / 60), 0, 1) * (far < long) * (far > 6))
disc = soft(66, 63, far); top = np.array([.25, .225, .19]) * (.72 + .34 * ring)[..., None] * (1 - .8 * split)[..., None] * (1 - .3 * soft(35, 60, far))[..., None]
cell = slice(3 * ROW, 4 * ROW), slice(2 * CELL, 3 * CELL); colour[cell] = colour[cell] * (1 - disc[..., None]) + top * disc[..., None]; normal[cell] = normal[cell] * (1 - disc[..., None]) + np.array([0, 0, 1]) * disc[..., None]; height[cell] = height[cell] * (1 - disc) + disc * (.5 * ring - 3 * split)
iron = slice(3 * ROW + 20, 3 * ROW + 80), slice(2 * CELL + 20, 2 * CELL + 80); colour[iron] = np.array([.075, .05, .036]) * (1 + .25 * nd.gaussian_filter(rng.standard_normal((60, 60)), 2) * 4)[..., None]; normal[iron] = (0, 0, 1)   # the bolts' heads
y = 4 * ROW
c, n = plank(3, PLAIN, W); colour[y:y + PLAIN], normal[y:y + PLAIN] = c * 1.1, n   # edges, backs of cracks, ends
y += PLAIN; tall = H - y; unit = 750   # the pole's picture is 75 cm
c, n = small(pole, tall, unit), small(pole_n.astype(np.float32), tall, unit); reps = W // unit + 1
c, n = np.tile(c, (1, reps, 1))[:, :W], np.tile(n, (1, reps, 1))[:, :W]
tone = c.mean(-1, keepdims=True); c = tone + (c - tone) * .8; c = c / c.mean() * np.array([.175, .154, .128])
up = np.arange(W) / W * 2.04 - .48   # metres above the ground, from the foot at the left
c *= (1 - .45 * soft(.22, -.02, up + .06 * nd.gaussian_filter1d(rng.standard_normal(W), 25) * 5))[None, :, None]   # damp and earth at the foot
colour[y:], normal[y:] = c, n

s = slopes(height); n = np.stack([normal[..., 0] + s[..., 0] / s[..., 2], normal[..., 1] + s[..., 1] / s[..., 2], normal[..., 2]], -1); n /= np.linalg.norm(n, axis=-1, keepdims=True)
Image.fromarray((srgb(colour) * 255 + .5).astype(np.uint8)).save(ART + 'Places/sign_d.jpg', quality=92)
Image.fromarray(((n * .5 + .5) * 255 + .5).astype(np.uint8)).save(ART + 'Places/sign_n.jpg', quality=93)
print('SIGN', colour[:4 * ROW].mean((0, 1)).round(3), colour[y:].mean((0, 1)).round(3))
