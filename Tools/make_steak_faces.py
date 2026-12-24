"""The picture of the stone's fish steaks (Tools/make_steaks.py), one per kind: below v 0.5 the two sections side by side, above it the skin of
their walls. The section is a photograph of a raw salmon steak ("Slicing salmon steaks", Jakub Kapusnak, CC0, rawpixel 448360): its cut face set
square, its light evened out, its gut cavity filled from round it, stretched onto our own section so that its backbone lies on ours, and cut to
our outline with a thin dark rim of skin. Alpha: how far in from the edge, 0 at the rim to 1 at 12 mm (Heat.hlsl cooks a cut piece from the rim
inward by it). A white-fleshed kind takes the same picture grey. The skin is the fish's own picture, taken along the wall.
python3 Tools/make_steak_faces.py <photo> <folder with steak_<kind>.json> <Assets/Art/Fish> <out folder>"""
import json, math, os, sys
from PIL import Image, ImageChops, ImageDraw, ImageFilter, ImageOps

photo, made, fish, out = sys.argv[1:5]
N = 512

def section(white):
    """The photograph's cut face, square: belly at the left, back at the right, one flank above, the other below."""
    a = Image.open(photo).convert('RGB')
    f = a.transform((880, 440), Image.QUAD, data=(325, 330, 300, 445, 525, 575, 468, 338), resample=Image.BICUBIC)
    f = f.crop((18, 22, 862, 418))  # off the board and the skin at its edges
    # The gut cavity (dark and red, left of the middle) filled from the flesh round it, a ring at a time.
    hole = Image.new('L', f.size, 0)
    ImageDraw.Draw(hole).ellipse((130, 120, 420, 290), fill=255)
    lum = f.convert('L').point(lambda v: 255 if v < 150 else 0)
    hole = ImageChops.multiply(hole, lum).filter(ImageFilter.MaxFilter(9))
    for _ in range(40):
        soft = f.filter(ImageFilter.BoxBlur(6))
        f = Image.composite(soft, f, hole)
        hole = hole.filter(ImageFilter.MinFilter(3))
    # The light evened out: against a wide blur of itself, about its own mean.
    wide = f.filter(ImageFilter.GaussianBlur(45))
    mean = [sum(c) / (f.size[0] * f.size[1]) for c in zip(*f.getdata())]
    fp, wp = f.load(), wide.load()
    for y in range(f.size[1]):
        for x in range(f.size[0]):
            c, w = fp[x, y], wp[x, y]
            fp[x, y] = tuple(int(max(0, min(255, mean[i] * c[i] / max(1, w[i])))) for i in range(3))
    if white:
        # Carp and crucian: grey-white and a little see-through, the same rings of flakes.
        g = ImageOps.autocontrast(f.convert('L'), cutoff=1)
        f = Image.merge('RGB', [g.point(lambda v, t=t: int(t * (0.78 + 0.22 * v / 255))) for t in (214, 204, 194)])
    return f, 0.58  # where its backbone lies, from belly to back

def picture(kind):
    info = json.load(open(os.path.join(made, f'steak_{kind}.json')))
    white = kind != 'trout'
    face, bone = section(white)
    atlas = Image.new('RGB', (N, N), (120, 110, 100))
    alpha = Image.new('L', (N, N), 10)
    skin = Image.open(os.path.join(fish, f'{kind}_d.jpg')).convert('RGB'); sw, sh = skin.size; sp = skin.load()
    k = info['k']
    for slot, s in enumerate(info['slots']):
        T, W, H = (c / 100 for c in s['size_cm'])
        u0, u1 = 0.25 + 0.5 * slot - H * k / 2, 0.25 + 0.5 * slot + H * k / 2
        v0, v1 = 0.25 - W * k / 2, 0.25 + W * k / 2
        spine = (s['spine'][0] - u0) / (u1 - u0)
        # Stretched onto our section, the photograph's backbone onto ours: two pieces along the height.
        x0, x1, y0, y1 = int(u0 * N), int(u1 * N), int((1 - v1) * N), int((1 - v0) * N)
        w, h = x1 - x0, y1 - y0
        xs = int(spine * w); fw, fh = face.size
        part = Image.new('RGB', (w, h))
        part.paste(face.crop((0, 0, int(bone * fw), fh)).resize((max(1, xs), h), Image.BICUBIC), (0, 0))
        part.paste(face.crop((int(bone * fw), 0, fw, fh)).resize((max(1, w - xs), h), Image.BICUBIC), (xs, 0))
        # Our outline: the section's triangles.
        mask = Image.new('L', (N, N), 0); d = ImageDraw.Draw(mask)
        for tri in s['cap']: d.polygon([(u * N, (1 - v) * N) for u, v in tri], fill=255)
        mask = mask.filter(ImageFilter.MaxFilter(3))  # no hairline gaps between triangles
        flesh = Image.new('RGB', (N, N)); flesh.paste(part, (x0, y0))
        # How far in from the edge: eroded a pixel at a time, 12 mm deep.
        mm = k * N / 1000
        depth = Image.new('L', (N, N), 0); m = mask
        steps = max(1, int(12 * mm))
        for i in range(steps):
            depth = ImageChops.add(depth, m.point(lambda v: 255 // steps if v else 0))
            m = m.filter(ImageFilter.MinFilter(3))
        depth = ImageChops.lighter(depth, m)  # deeper than 12 mm: all the way
        # A thin dark rim of skin round the outline and round the gut, a millimetre wide, and a paler fat line just inside it.
        rim = ImageChops.subtract(mask, mask.filter(ImageFilter.MinFilter(max(3, int(2 * mm) | 1))))
        fat = ImageChops.subtract(mask.filter(ImageFilter.MinFilter(max(3, int(2 * mm) | 1))), mask.filter(ImageFilter.MinFilter(max(3, int(4 * mm) | 1))))
        skinRim = (70, 72, 70) if not white else (96, 96, 92)
        flesh = Image.composite(Image.blend(flesh, Image.new('RGB', (N, N), (235, 225, 210)), 0.35), flesh, fat.point(lambda v: v // 2))
        flesh = Image.composite(Image.new('RGB', (N, N), skinRim), flesh, rim)
        atlas = Image.composite(flesh, atlas, mask)
        alpha = Image.composite(depth.point(lambda v: 10 + int(v * 245 / 255)), alpha, mask)
        # The wall's skin: at each point of the wall the fish's own picture where that point came from (round the section and across the 3 cm),
        # averaged in cells and drawn smoothly between them (one sample a column drew wood grain).
        A, X = 64, 6
        cell = {}
        for a, x, u, v in s['skin']:
            if not (u or v): continue  # the gut's lining has no picture of its own
            c = cell.setdefault((min(A - 1, int(a * A)), min(X - 1, int(x * X))), [0, 0, 0])
            c[0] += u; c[1] += v; c[2] += 1
        def at(ia, ix):
            for r in range(A):  # the nearest filled cell round the wall
                for da in (r, -r):
                    c = cell.get(((ia + da) % A, ix)) or cell.get(((ia + da) % A, min(X - 1, max(0, ix))))
                    if c: return c[0] / c[2], c[1] / c[2]
            return 0.5, 0.5
        uvs = [[at(ia, ix) for ix in range(X)] for ia in range(A)]
        wall = atlas.load()
        for py in range(256):
            fx = (255 - py + 0.5) / 256 * X - 0.5; ix = max(0, min(X - 2, int(math.floor(fx)))); tx = max(0, min(1, fx - ix))
            for c in range(256):
                fa = (c + 0.5) / 256 * A - 0.5; ia = int(math.floor(fa)) % A; ta = fa - math.floor(fa); ib = (ia + 1) % A
                u = (uvs[ia][ix][0] * (1 - ta) + uvs[ib][ix][0] * ta) * (1 - tx) + (uvs[ia][ix + 1][0] * (1 - ta) + uvs[ib][ix + 1][0] * ta) * tx
                v = (uvs[ia][ix][1] * (1 - ta) + uvs[ib][ix][1] * ta) * (1 - tx) + (uvs[ia][ix + 1][1] * (1 - ta) + uvs[ib][ix + 1][1] * ta) * tx
                wall[slot * 256 + c, py] = sp[min(sw - 1, int(u % 1 * sw)), min(sh - 1, int((1 - v % 1) * sh))]
    top = Image.new('L', (N, N), 0); ImageDraw.Draw(top).rectangle((0, 0, N - 1, N // 2 - 1), fill=255)
    atlas.putalpha(ImageChops.lighter(alpha, top))  # the skin above is opaque
    atlas.save(os.path.join(out, f'steak_{kind}_d.png'))
    print('STEAK FACE', kind, 'written')

for kind in ('trout', 'crucian'):
    picture(kind)
