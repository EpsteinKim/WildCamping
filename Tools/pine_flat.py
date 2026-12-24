"""The bark of the bent pine (Assets/Shaders/Pine.hlsl) reckoned on the unrolled trunk: to look at without Unity, and to check that the plain colour of far trunks is what the plates come to. Change both together.
python3 Tools/pine_flat.py <out.jpg>     needs numpy and PIL"""
import sys, os
import numpy as np
from PIL import Image
art = os.path.join(os.path.dirname(os.path.abspath(__file__)), '../Assets/Art/Trees/spruce_bark_d.jpg')
D = np.asarray(Image.open(art).convert('RGB')) / 255.; LIN = np.where(D < .04045, D / 12.92, ((D + .055) / 1.055) ** 2.4) * np.array([1.12, 1.12, 1.14]) ** 2.2; Y = np.array([.2126, .7152, .0722]); PLATES = 24
frac = lambda x: x - np.floor(x); lerp = lambda a, b, t: a + (b - a) * t
def smoothstep(a, b, x): t = np.clip((x - a) / (b - a), 0, 1); return t * t * (3 - 2 * t)
def plate(x, y): x = x - np.floor(x / PLATES) * PLATES; return [frac(np.sin(x * a + y * b) * 43758.5453) for a, b in ((127.1, 311.7), (269.5, 183.3))]
def way(cx, cy, fx, fy): h = plate(cx, np.full_like(cx, 7.))[0]; q = plate(cx, cy); return 2 * (.5 + .5 * (q[0] - .5) - fx), h + .45 * (q[1] - .5) + .5 - fy

def far(v):
    high = smoothstep(4, 14, v)[..., None]; bark = lerp(np.array([1.5, 1.36, 1.22]), np.array([2.3, 1.42, .95]), high); return lerp(bark, np.array([1.75, 1.15, .8]), .13) * lerp(.95, 1, high), lerp(.19, .09, high[..., 0])

def near(u, v, pixel, scales):
    """`pixel`: plates a pixel; `scales`: brightness of the picture of scales against its mean."""
    px, py = u * PLATES / 3, v * PLATES / 7.5; turn = px * 2 * np.pi / PLATES
    px, py = px + .13 * np.sin(py * 2.9 + 2 * np.sin(turn * 5)) + .07 * np.sin(py * 9.7 + turn * 11), py + .06 * np.sin(turn * 19 + py * 1.7)
    cx, cy = np.floor(px), np.floor(py); fx, fy = px - cx, py - cy; least = np.full_like(px, 99); mx = my = gx = gy = np.zeros_like(px); furrow = np.zeros_like(px); high = smoothstep(4, 14, v); around = [(x, y) for y in range(-2, 2) for x in (-1, 0, 1)]
    for x, y in around: a, b = way(cx + x, cy + y, fx - x, fy - y); d = a * a + b * b; k = d < least; least, mx, my, gx, gy = (np.where(k, n, o) for n, o in ((d, least), (a, mx), (b, my), (cx + x, gx), (cy + y, gy)))
    for x, y in around:
        a, b = way(cx + x, cy + y, fx - x, fy - y); ax, ay = a - mx, b - my; long = np.hypot(ax, ay); ok = long > 1e-2; ax, ay = ax / np.maximum(long, 1e-6), ay / np.maximum(long, 1e-6)
        along = smoothstep(.35, .85, abs(ax)); parted = plate(gx + cx + x, gy + cy + y)[0]; wide = lerp(.09, .22 + .4 * parted, along)
        d = .5 * ((mx + a) * ax + (my + b) * ay) + lerp(.1, .16, along) * (scales - 1); blur = np.maximum(wide, (abs(ax) * 2 + abs(ay) * 3 / 7.5) * pixel * 1.5)
        furrow = np.where(ok, np.maximum(furrow, lerp(.65 * smoothstep(.45, .9, parted), .5 + .5 * parted, along) * np.clip(1 - d / blur, 0, 1) * wide / blur), furrow)
    furrow = furrow * lerp(1, .45, high); own = plate(gx + 31, gy + 31); bark = lerp(np.array([1.5, 1.36, 1.22]), np.array([2.3, 1.42, .95]), high[..., None])
    seen = lerp(bark * lerp(.78, 1.22, own[0])[..., None], np.array([1.75, 1.15, .8]), (.7 * smoothstep(.72, .9, own[1]))[..., None]); return seen * lerp(1, np.array([.33, .25, .2]), smoothstep(.15, .9, furrow)[..., None]), furrow

for v0 in (1., 3., 6., 9., 12., 18.):  # where one gives way to the other, at 0.3 plates a pixel
    u, v = np.meshgrid(np.linspace(0, 3, 600), np.linspace(v0, v0 + 2, 400)); t, f = near(u, v, .3, 1.); T, F = far(v); off = t.mean((0, 1)) / T.mean((0, 1)); print('height', v0, 'near / far colour', off.round(3), 'furrow', f.mean().round(2), F.mean().round(2)); assert abs(off - 1).max() < .05
out = []
for v0 in (2.2, 7.):
    u, v = np.meshgrid(np.linspace(0, 1.6, 800), np.linspace(v0 + 1.6, v0, 800)); s = LIN[((1 - v) % 1 * 1024).astype(int) % 1024, (u % 1 * 1024).astype(int) % 1024]; out.append(np.clip(s * near(u, v, .012, s @ Y / .066)[0] * 3.2, 0, 1) ** (1 / 2.2))
Image.fromarray((np.concatenate(out, 1) * 255).astype(np.uint8)).save(sys.argv[1], quality=92)
