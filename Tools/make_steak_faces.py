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
    lum = f.convert('L').point(lambda v: 255 if v < 170 else 0)
    hole = ImageChops.multiply(hole, lum).filter(ImageFilter.MaxFilter(9))
    for _ in range(90):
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
    if not white:
        # A trout's flesh: paler and pinker than a salmon's.
        g = f.convert('L').convert('RGB')
        f = Image.blend(f, g, 0.25).point(lambda v: min(255, int(v * 1.06 + 6)))
    if white:
        # Carp and crucian: grey-white and a little see-through, the same rings of flakes.
        g = ImageOps.autocontrast(f.convert('L'), cutoff=1)
        f = Image.merge('RGB', [g.point(lambda v, t=t: int(t * (0.78 + 0.22 * v / 255))) for t in (214, 204, 194)])
    return f, (482, 223)  # where its backbone lies in it

def section_hsv(white):
    """Hue and saturation of the photograph's face before it was made grey, to tell its flesh from the board and the skin."""
    a = Image.open(photo).convert('RGB')
    f = a.transform((880, 440), Image.QUAD, data=(325, 330, 300, 445, 525, 575, 468, 338), resample=Image.BICUBIC).crop((18, 22, 862, 418))
    return f.convert('HSV').split()

def picture(kind):
    info = json.load(open(os.path.join(made, f'steak_{kind}.json')))
    white = kind != 'trout'
    face, bone = section(white)
    atlas = Image.new('RGB', (N, N), (120, 110, 100))
    alpha = Image.new('L', (N, N), 10)
    skin = Image.open(os.path.join(fish, f'{kind}_d.jpg')).convert('RGB'); sw, sh = skin.size; sp = skin.load()
    k = info['k']
    rims = []
    for slot, s in enumerate(info['slots']):
        T, W, H = (c / 100 for c in s['size_cm'])
        u0, u1 = 0.25 + 0.5 * slot - H * k / 2, 0.25 + 0.5 * slot + H * k / 2
        v0, v1 = 0.25 - W * k / 2, 0.25 + W * k / 2
        # Our outline: the section's triangles; and filled, without the gut, for the rings.
        mask = Image.new('L', (N, N), 0); d = ImageDraw.Draw(mask)
        for tri in s['cap']: d.polygon([(u * N, (1 - v) * N) for u, v in tri], fill=255)
        mask = mask.filter(ImageFilter.MaxFilter(3))  # no hairline gaps between triangles
        outside = mask.filter(ImageFilter.MaxFilter(25)).filter(ImageFilter.MinFilter(25))  # the slot closed, so the gut counts as inside
        ImageDraw.floodfill(outside, (2, N - 2), 128)
        filled = ImageChops.lighter(outside.point(lambda v: 0 if v == 128 else 255), mask)
        gut = ImageChops.subtract(filled, mask)
        # The photograph's rings laid round our own backbone: each point by its direction from the backbone and its share of the way out to the
        # outline in that direction, in ours and in the photograph's (stretching the photograph across ours ran its rings as parallel waves).
        sx, sy = s['spine'][0] * N, (1 - s['spine'][1]) * N
        fp = face.load(); fw, fh = face.size; (px0, py0) = bone
        # The photograph's cut face fills its frame (set square, cropped): its outline is taken as the frame, a little inside.
        pm = Image.new('L', face.size, 0); ImageDraw.Draw(pm).rectangle((8, 8, face.size[0] - 9, face.size[1] - 9), fill=255); pm = pm.load(); fm = filled.load()
        def reach(load, x, y, c, s_, w_, h_, r=0.0):
            while True:
                r += 1
                X, Y = int(x + c * r), int(y + s_ * r)
                if X < 0 or Y < 0 or X >= w_ or Y >= h_ or not load[X, Y]: return r
        bins = 180; ours = []; theirs = []
        for b in range(bins):
            t = 2 * math.pi * b / bins; c, s_ = math.cos(t), math.sin(t)
            ours.append(reach(fm, sx, sy, c, s_, N, N))
            theirs.append(reach(pm, px0, py0, c, s_, fw, fh, 14.0))  # past its own pale bone
        flesh = Image.new('RGB', (N, N)); fl = flesh.load()
        far = int(max(max(ours), 0.6 * N * k * H)) + 2  # the flaps reach further than the line from the bone to the gut
        for y in range(max(0, int(sy) - far), min(N, int(sy) + far)):
            for x in range(max(0, int(sx) - far), min(N, int(sx) + far)):
                if not fm[x, y]: continue
                dx, dy = x - sx, y - sy; t = math.atan2(dy, dx) % (2 * math.pi); b = t / (2 * math.pi) * bins
                i0 = int(b) % bins; i1 = (i0 + 1) % bins; f_ = b - int(b)
                R = ours[i0] * (1 - f_) + ours[i1] * f_; Rp = theirs[i0] * (1 - f_) + theirs[i1] * f_
                q = math.hypot(dx, dy) / max(1, R) * Rp
                X, Y = min(fw - 1, max(0, int(px0 + math.cos(t) * q))), min(fh - 1, max(0, int(py0 + math.sin(t) * q)))
                fl[x, y] = fp[X, Y]
        flesh = flesh.filter(ImageFilter.SMOOTH)
        # The four dark rays from the backbone: the septum up to the back and down to the gut, and the two to the flanks along the side line,
        # those a little wider and redder (the dark muscle there); the backbone itself a pale round bone, its middle dark.
        mm = k * N / 1000
        rays = Image.new('L', (N, N), 0); dr = ImageDraw.Draw(rays)
        for c, s_, wide in ((1, 0, 1), (-1, 0, 1), (0, 1, 2.2), (0, -1, 2.2)):
            t = math.atan2(s_, c); R = ours[int(t % (2 * math.pi) / (2 * math.pi) * bins) % bins]
            pts = [(sx + c * r + (0.6 * mm * math.sin(r * 0.9) if s_ else 0), sy + s_ * r + (0.6 * mm * math.sin(r * 0.9) if c else 0)) for r in range(0, int(R), 2)]
            dr.line(pts, fill=255, width=max(1, int(wide * mm)))
        rays = rays.filter(ImageFilter.GaussianBlur(0.6 * mm))
        dark = (120, 62, 52) if not white else (120, 108, 100)
        flesh = Image.composite(Image.blend(flesh, Image.new('RGB', (N, N), dark), 0.55), flesh, rays)
        db = ImageDraw.Draw(flesh)
        db.ellipse((sx - 3 * mm, sy - 3 * mm, sx + 3 * mm, sy + 3 * mm), fill=(236, 228, 214))
        db.ellipse((sx - 1.1 * mm, sy - 1.1 * mm, sx + 1.1 * mm, sy + 1.1 * mm), fill=(92, 80, 74))
        # How far in from the edge: eroded a pixel at a time, 12 mm deep.
        depth = Image.new('L', (N, N), 0); m = mask
        steps = max(1, int(12 * mm))
        for i in range(steps):
            depth = ImageChops.add(depth, m.point(lambda v: 255 // steps if v else 0))
            m = m.filter(ImageFilter.MinFilter(3))
        depth = ImageChops.lighter(depth, m)  # deeper than 12 mm: all the way
        # A thin dark rim of skin round the outline and round the gut, a millimetre wide, and a paler fat line just inside it.
        rim = ImageChops.subtract(mask, mask.filter(ImageFilter.MinFilter(max(3, int(2 * mm) | 1))))
        fat = ImageChops.subtract(mask.filter(ImageFilter.MinFilter(max(3, int(2 * mm) | 1))), mask.filter(ImageFilter.MinFilter(max(3, int(4 * mm) | 1))))
        flesh = Image.composite(Image.blend(flesh, Image.new('RGB', (N, N), (235, 225, 210)), 0.35), flesh, fat.point(lambda v: v // 2))
        rims.append((rim, gut, slot))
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
    # The rim of skin, a millimetre, coloured as the wall is at that place round the section (the strip above); round the gut its lining.
    ap = atlas.load()
    for rim, gut, slot in rims:
        rp = rim.load(); gp = gut.filter(ImageFilter.MaxFilter(5)).load()
        uc, vc = (0.25 + 0.5 * slot) * N, 0.75 * N
        for y in range(N // 2, N):
            for x in range(slot * N // 2, (slot + 1) * N // 2):
                if not rp[x, y]: continue
                if gp[x, y]: ap[x, y] = (58, 56, 58); continue
                a = (math.atan2(x - uc, vc - y) + math.pi / 2) / (2 * math.pi) % 1  # as make_steaks.around: height against width
                ap[x, y] = ap[slot * 256 + min(255, int(a * 256)), 128]
    # The gut's lining for its walls (make_steaks.py maps them to this corner).
    ImageDraw.Draw(atlas).rectangle((488, 494, 511, 511), fill=(58, 56, 58))
    top = Image.new('L', (N, N), 0); ImageDraw.Draw(top).rectangle((0, 0, N - 1, N // 2 - 1), fill=255)
    atlas.putalpha(ImageChops.lighter(alpha, top))  # the skin above is opaque
    atlas.save(os.path.join(out, f'steak_{kind}_d.png'))
    print('STEAK FACE', kind, 'written')

for kind in ('trout', 'crucian'):
    picture(kind)
