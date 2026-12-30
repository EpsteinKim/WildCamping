"""Blender: what each kind of our fish leaves on a cloth when it is inked with charcoal and pressed (PrintLine.cs), all on one sheet of 2 x 6 places, the snout to the left.
Tools/blender.sh --factory-startup -b -P Tools/make_fishprint.py -- Assets/Art/Fish [folder to keep the renders in]
After photographs of gyotaku: only what touched the cloth is there. Scales print one by one with the seams between them left white, more ink lies on the back and less towards the belly, whose turn is missed; fins are combs of rays with
a white gap at their root; ink lies thick round the gill plate; patches are missed altogether; the eye is left blank and painted in after."""
import bpy, sys, os, math, tempfile
import numpy as np
args = sys.argv[sys.argv.index('--') + 1:]; art = os.path.abspath(args[0]); keep = os.path.abspath(args[1]) if len(args) > 1 else tempfile.mkdtemp(); os.makedirs(keep, exist_ok=True)
KINDS = ['trout', 'minnow', 'char', 'catfish', 'crucian', 'carp', 'smelt', 'mandarin', 'masu', 'lenok', 'taimen', 'eel']  # PrintLine.Kinds has the same order
W, H, X = 1024, 341, 2   # of a place, and how much finer it is worked
w, h = W * X, H * X
scene = bpy.context.scene; r = scene.render; r.engine = 'CYCLES'; scene.cycles.samples = 24; scene.cycles.use_denoising = False; r.film_transparent = True
(r.resolution_x, r.resolution_y) = (w, h); r.resolution_percentage = 100; r.image_settings.file_format = 'OPEN_EXR'; r.image_settings.color_mode = 'RGBA'; r.image_settings.color_depth = '32'; scene.view_settings.view_transform = 'Raw'; r.dither_intensity = 0

def blur(a, s):
    fy, fx = np.fft.fftfreq(a.shape[0])[:, None], np.fft.rfftfreq(a.shape[1])[None]; return np.fft.irfft2(np.fft.rfft2(a) * np.exp(-2 * (math.pi * s) ** 2 * (fx * fx + fy * fy)), a.shape)
def soft(rng, s): n = blur(rng.normal(0, 1, (h, w)), s); return n / n.std()
def ramp(x, a, b): t = np.clip((x - a) / (b - a), 0, 1); return t * t * (3 - 2 * t)

def look(name):
    """What the camera beside it sees: (normal, bumps and all), (its own normal's x, fin, eye), colour."""
    for o in list(bpy.data.objects): bpy.data.objects.remove(o)
    bpy.ops.import_scene.fbx(filepath=f'{art}/{name}.fbx'); parts = [o for o in bpy.data.objects if o.type == 'MESH']; fish = max(parts, key=lambda o: len(o.data.vertices))
    for o in parts: o.hide_render = o != fish
    if name == 'eel':  # laid on the cloth it winds
        for v in fish.data.vertices: u = v.co.y; v.co.z = v.co.z + .055 * math.sin(u * 2 * math.pi * 1.25) * min(1, u * 3)
    box = np.array([fish.matrix_world @ v.co for v in fish.data.vertices]); low, high = box.min(0), box.max(0); long = max((high[1] - low[1]) * 1.03, (high[2] - low[2]) * 1.04 * W / H)
    cam = bpy.data.objects.new('cam', bpy.data.cameras.new('cam')); scene.collection.objects.link(cam); scene.camera = cam; cam.data.type = 'ORTHO'; cam.data.ortho_scale = long
    cam.location = (high[0] + 2, (low[1] + high[1]) / 2, (low[2] + high[2]) / 2); cam.rotation_euler = (math.pi / 2, 0, math.pi / 2); out = []
    for pas in (0, 1, 2):
        for k, slot in enumerate(fish.material_slots):
            m = bpy.data.materials.new('p'); m.use_nodes = True; t = m.node_tree; t.nodes.clear(); N, L = t.nodes.new, t.links.new; e, o = N('ShaderNodeEmission'), N('ShaderNodeOutputMaterial'); L(e.outputs[0], o.inputs[0]); slot.material = m
            if pas == 2: i = N('ShaderNodeTexImage'); i.image = bpy.data.images.load(f'{art}/{name}_d.jpg', check_existing=True); L(i.outputs[0], e.inputs[0])
            elif pas == 0:
                i = N('ShaderNodeTexImage'); i.image = bpy.data.images.load(f'{art}/{name}_n.jpg', check_existing=True); i.image.colorspace_settings.name = 'Non-Color'; b = N('ShaderNodeNormalMap'); L(i.outputs[0], b.inputs['Color']); L(b.outputs[0], e.inputs[0])
            else:
                g, s, c, uv, q = N('ShaderNodeNewGeometry'), N('ShaderNodeSeparateXYZ'), N('ShaderNodeCombineXYZ'), N('ShaderNodeUVMap'), N('ShaderNodeSeparateXYZ'); L(g.outputs['Normal'], s.inputs[0]); L(uv.outputs[0], q.inputs[0]); c.inputs[1].default_value = k
                a, b, d = [N('ShaderNodeMath') for _ in range(3)]; a.operation, b.operation, d.operation = 'GREATER_THAN', 'LESS_THAN', 'MULTIPLY'; a.inputs[1].default_value = .938; b.inputs[1].default_value = .135  # the eyes' own places in the picture
                L(q.outputs[0], a.inputs[0]); L(q.outputs[1], b.inputs[0]); L(a.outputs[0], d.inputs[0]); L(b.outputs[0], d.inputs[1]); L(d.outputs[0], c.inputs[2]); L(s.outputs[0], c.inputs[0]); L(c.outputs[0], e.inputs[0])
        r.filepath = f'{keep}/{name}{pas}.exr'; bpy.ops.render.render(write_still=True); i = bpy.data.images.load(r.filepath); i.colorspace_settings.name = 'Non-Color'; a = np.empty(w * h * 4, np.float32); i.pixels.foreach_get(a); bpy.data.images.remove(i); out.append(a.reshape(h, w, 4)[::-1])
    return out, long

def pressed(name, seed):
    (n, g, c), long = look(name); rng = np.random.default_rng(seed); mask = g[..., 3]; inside = mask > .5; fin = g[..., 1] * inside; eye = g[..., 2] * inside
    # The heights the bumps belong to, from their slopes; only what is finer than two centimetres or so counts, for the cloth follows the rest.
    nx = np.maximum(n[..., 0], .35); sx, sz = np.where(inside, -n[..., 1] / nx, 0), np.where(inside, n[..., 2] / nx, 0); sx, sz = np.clip(sx, -1.5, 1.5), np.clip(sz, -1.5, 1.5)
    fy, fx = np.fft.fftfreq(h)[:, None], np.fft.rfftfreq(w)[None]; f2 = fx * fx + fy * fy; f2[0, 0] = 1
    slope = (np.fft.rfft2(sx) * fx + np.fft.rfft2(sz) * fy) / (2j * math.pi * f2); fine = lambda f, a: np.fft.irfft2(f * (1 - np.exp(-f2 * (2 * math.pi * a) ** 2 / 2)), (h, w))
    even = lambda a, a_, s_: np.clip(a / (np.sqrt(blur(a * a * a_, s_) / np.maximum(blur(a_ * 1., s_), .02)) + 1e-4), -2.5, 2.5)
    grey = c[..., :3].mean(-1); grey = np.where(inside, grey, blur(grey * inside, 5) / np.maximum(blur(inside * 1., 5), .02)); web = fin > .5
    # Scales and rays first, then the larger bones of the head and the furrows; between the rays the web is paler or darker than they, and that shows them where the bumps are weak.
    high = .95 * even(blur(fine(slope, 5), .8), inside, 20) + .6 * even(fine(slope, 18), inside, 30); rays = even(blur(grey, 1) - blur(grey, 5), web, 18); high = np.where(web, .7 * high + .9 * rays, high)
    y = np.mgrid[0:h, 0:w][0]; top = np.where(inside.any(0), inside.argmax(0), 0); end = np.where(inside.any(0), h - inside[::-1].argmax(0), 1); down = (y - top) / np.maximum(end - top, 1)   # 0 at the back, 1 at the belly
    turned = blur(np.where(inside, g[..., 0], 0), 3) / np.maximum(blur(inside * 1., 3), .05); body = (1 - fin) * ramp(turned + .10 * soft(rng, 22), .30, .72)
    root = fin * (1 - ramp(blur((1 - fin) * inside, 7), .02, .30)); touch = np.maximum(body, root)
    wet = .42 - 1.0 * down * (1 - fin) + .42 * soft(rng, 60) + .25 * soft(rng, 17) - .35 * fin   # how much ink there was
    grip = np.clip(.75 + .45 * soft(rng, 40), .15, 1.3)   # scales printed sharply here, run together or hardly touched there
    ink = 1 / (1 + np.exp(-(high * 1.5 * grip + wet) * 2.6)) * np.maximum(touch, .55 * inside * ramp(soft(rng, 9), .2, 1.1))   # the cloth dips into some of the seams along gills and fins
    ink *= np.clip(1.02 - .62 * ((down - .38) / .62) ** 2 * (1 - fin) + .16 * soft(rng, 28) + .10 * soft(rng, 5) - .12 * fin, .25, 1)   # dry and grey towards the edges, black along the ridge of the flank
    missed = ramp(soft(rng, 34) + .35 * soft(rng, 6), 1.35, 1.9); ink *= 1 - .9 * missed
    weave = .5 + .25 * (np.sin(np.arange(w) * 2 * math.pi / 5.0)[None] + np.sin(np.arange(h) * 2 * math.pi / 5.0)[:, None]); ink *= np.clip(.56 + .5 * weave + .34 * blur(rng.normal(0, 1, (h, w)), .8) * 2.5 + .45 * (ink - .5), 0, 1)
    # A little is squeezed out past the edge.
    ink = np.maximum(ink, .55 * ramp(blur(inside * 1., 2.2), .1, .4) * (1 - inside) * ramp(soft(rng, 12), .7, 1.5))
    if (eye > .5).any():
        ey, ex = np.nonzero(eye > .5); cy, cx = ey.mean(), ex.mean(); rad = math.sqrt(len(ey) / math.pi); yy, xx = np.mgrid[0:h, 0:w]; d = np.hypot((yy - cy), (xx - cx)) * (1 + .05 * soft(rng, 14)); rad = max(rad, 9.)
        ink *= ramp(d, rad * 1.02, rad * 1.3); brush = np.maximum(ramp(d, rad * .60, rad * .48), ramp(-np.abs(d - rad * .98), -rad * .16, -rad * .06) * np.clip(.8 + .3 * soft(rng, 10), 0, 1)); glint = np.hypot(yy - cy + rad * .2, xx - cx + rad * .16) < rad * .14
        ink = np.maximum(ink, brush * .97 * ~glint)
    print('PRINT', name, 'long', round(long, 4), 'eye', round(rad / X, 1) if (eye > .5).any() else None, 'ink', round(float(ink[inside].mean()), 3), flush=True)
    return np.clip(ink, 0, 1).reshape(H, X, W, X).mean((1, 3)), long

sheet, longs = np.zeros((2048, 2048), np.float32), []
for k, name in enumerate(KINDS):
    a, long = pressed(name, 7 + k); longs.append(long); sheet[k // 2 * H:k // 2 * H + H, k % 2 * W:k % 2 * W + W] = a
print('LONG', ', '.join(f'{v:.3f}f' for v in longs))
# Black, the ink in its alpha, thick, for light comes through the cloth: the game lays it on the cloth (PrintLine.cs) without any settings of the import.
p = np.zeros((2048, 2048, 4), np.float32); p[..., 3] = 1 - (1 - sheet[::-1]) ** 1.5; i = bpy.data.images.new('prints', 2048, 2048, alpha=True); i.alpha_mode = 'STRAIGHT'; i.pixels.foreach_set(p.ravel()); i.file_format = 'PNG'; i.filepath_raw = f'{art}/../Camp/Resources/fishprints.png'; i.save()
