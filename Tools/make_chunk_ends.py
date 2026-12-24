"""The cut ends of the chunks on the hot stone (HotStone, FoodBuilder): the flesh of a real raw rainbow trout fillet (Wikimedia Commons,
Journal.pone.0019032.g001_trout_filet.png, Bjorn S. Dissing, Michael E. Nielsen, Bjarne K. Ersboll, Stina Frosch, CC BY 2.5; see CREDITS.md),
laid into the oval the chunk's UV gives its cut face (centre 0.5, radius 0.455, Tools/make_chunks.py), with a thin ring of skin round it
and the backbone a pale dot a little above the middle. Cooked: the same flesh opaque and pale; a white fish's paler and grey.
Writes chunk_end_raw.jpg, chunk_end_cooked.jpg, chunk_end_white_raw.jpg, chunk_end_white_cooked.jpg, 512 x 512.
python3 Tools/make_chunk_ends.py <fillet1.jpg> Assets/Art/Camp   (PIL needed)"""
import sys, os, math
from PIL import Image, ImageOps, ImageFilter, ImageEnhance
src, out = sys.argv[1], sys.argv[2]
flesh = Image.open(src).convert('RGB').crop((320, 52, 800, 212)).resize((512, 512), Image.LANCZOS).filter(ImageFilter.GaussianBlur(1.5))  # flesh only, right of the marker lines; the JPEG's speckle blurred away
# Light out of the colour: divide by a blur of itself, keep only the fine relief (fibres, fat specks) around the flesh's mean colour.
blur = flesh.filter(ImageFilter.GaussianBlur(40))
px, bl = flesh.load(), blur.load()
mean = [sum(c) / (512 * 512) for c in zip(*flesh.get_flattened_data())]
detail = Image.new('RGB', (512, 512)); dp = detail.load()
for y in range(512):
    for x in range(512):
        dp[x, y] = tuple(int(max(0, min(255, mean[i] * px[x, y][i] / max(1, bl[x, y][i])))) for i in range(3))
def end(base, skin, dot, name):
    im = Image.new('RGB', (512, 512), skin); p = im.load(); d = detail.load()
    for y in range(512):
        for x in range(512):
            u, v = (x + 0.5) / 512 - 0.5, (y + 0.5) / 512 - 0.5
            r = math.hypot(u, v) / 0.455
            # The whole square is flesh: the cut's outline does not fill the UV circle exactly, and the grey left round it showed as a hole.
            c = d[x, y]
            # The flesh's own grain around the chosen colour, the rim darker where the skin is, the spine pale just above the middle.
            # Only its lightness, at half strength: as colour it glittered green and yellow.
            l = (sum(c) / max(1, sum(mean))) - 1
            f = [base[i] * (1 + 0.5 * l) for i in range(3)]
            rim = 0.0  # the skin's own mesh and its bevel make the rim
            bone = max(0.0, 1 - math.hypot(u, v + 0.06) / 0.045)
            # Gutted: the belly's hollow, a dark wet hollow low in the cut (the cut's v runs from the belly, low in the picture, to the back).
            hollow = 0.55 * max(0.0, 1 - math.hypot(u / 0.16, (v - 0.36) / 0.11)) ** 0.6
            f = [f[i] * (1 - 0.6 * hollow) + 30 * hollow * (i == 0) for i in range(3)]
            p[x, y] = tuple(int(max(0, min(255, f[i] * (1 - rim) + skin[i] * rim + (dot[i] - f[i]) * bone))) for i in range(3))
    im.save(os.path.join(out, name), quality=92)
end((214, 112, 78), (70, 78, 74), (232, 222, 205), 'chunk_end_raw.jpg')          # a trout's orange-pink, glassy
end((228, 196, 172), (92, 84, 70), (240, 234, 220), 'chunk_end_cooked.jpg')      # opaque, pale pink-white
end((206, 194, 184), (88, 92, 86), (236, 230, 220), 'chunk_end_white_raw.jpg')   # a white fish: grey and see-through-looking
end((236, 228, 214), (100, 92, 78), (244, 240, 230), 'chunk_end_white_cooked.jpg')
print('CHUNK ENDS written')
