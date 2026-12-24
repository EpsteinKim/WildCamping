"""Mountain turf seen from straight above, planted blade by blade at its true size and rendered to a picture that repeats every 2.4 m.
Tools/blender.sh --factory-startup -b -P Tools/make_sward.py -- <folder>   writes colour, normal and height there
python3 Tools/make_sward.py <folder>                                        packs them into Assets/Art/Ground/grass_{d,n,m}.jpg (needs PIL, numpy)
Colours: no light in them; the means are those of the picture before, so that far slopes keep their tone."""
import math, sys, os
import numpy as np

T, N = 2.4, 2048
MEAN = (0.0686, 0.0761, 0.0282)

def noise(rng, cells, x, y, octaves=3):
    """Cloudy, repeats after T, about -1..1."""
    total, amp = 0, 1
    for o in range(octaves):
        c = cells * 2 ** o; g = rng.uniform(-1, 1, (c, c)); u, v = x / T * c, y / T * c
        i, j = np.floor(u).astype(int), np.floor(v).astype(int); f, h = u - i, v - j; f, h = f * f * (3 - 2 * f), h * h * (3 - 2 * h)
        at = lambda a, b: g[(j + b) % c, (i + a) % c]
        total = total + amp * ((at(0, 0) * (1 - f) + at(1, 0) * f) * (1 - h) + (at(0, 1) * (1 - f) + at(1, 1) * f) * h); amp *= 0.55
    return total

def plant():
    rng = np.random.default_rng(4)
    seeds = [np.random.default_rng(s) for s in range(20, 26)]
    state = [s.bit_generator.state for s in seeds]
    def field(k, cells, x, y, o=3): seeds[k].bit_generator.state = state[k]; return noise(seeds[k], cells, x, y, o)
    ground = lambda x, y: 0.012 * field(0, 6, x, y) + 0.004 * field(1, 40, x, y, 2)
    lush = lambda x, y: field(2, 5, x, y)        # green against last year's straw
    thin = lambda x, y: field(3, 17, x, y)       # high: the earth shows, in spots of a hand: larger ones showed the repeat
    mossy = lambda x, y: field(4, 11, x, y)
    verts, faces, cols, n0 = [], [], [], 0

    def blades(x, y, z, way, length, width, first, last, foot, tip, steps=4):
        """Ribbons that bend over from `first` to `last` (radians from upright)."""
        nonlocal n0
        near = 0.16                              # whatever hangs over an edge comes back in at the other
        copies = [(x, y, slice(None))]
        for a in (-1, 0, 1):
            for b in (-1, 0, 1):
                if a or b:
                    k = np.nonzero((x + a * T > -near) & (x + a * T < T + near) & (y + b * T > -near) & (y + b * T < T + near))[0]
                    copies.append((x[k] + a * T, y[k] + b * T, k))
        for cx, cy, k in copies:
            if not len(cx): continue
            L, w, d, A, B, zz, c0, c1 = length[k], width[k], way[k], first[k], last[k], z[k], foot[k], tip[k]
            px, py, pz = cx.copy(), cy.copy(), zz.copy(); m = len(cx); rows = []
            for s in range(steps + 1):
                t = s / steps; half = w * 0.5 * (1 - t ** 2.5) + 0.0001
                rows.append((px - np.sin(d) * half, py + np.cos(d) * half, pz, px + np.sin(d) * half, py - np.cos(d) * half, pz, t))
                ang = A + (B - A) * (t + 0.5 / steps); px = px + np.sin(ang) * np.cos(d) * L / steps; py = py + np.sin(ang) * np.sin(d) * L / steps
                pz = np.maximum(pz + np.cos(ang) * L / steps, ground(px % T, py % T) + 0.001)
            v = np.stack([np.stack(r[:3], 1) if q == 0 else np.stack(r[3:6], 1) for r in rows for q in (0, 1)], 1)
            c = np.stack([c0 + (c1 - c0) * r[6] ** 1.3 for r in rows for _ in (0, 1)], 1)
            base = n0 + np.arange(m)[:, None] * 2 * (steps + 1)
            for s in range(steps): faces.append(base + np.array([2 * s, 2 * s + 1, 2 * s + 3, 2 * s + 2]))
            verts.append(v.reshape(-1, 3)); cols.append(c.reshape(-1, 3)); n0 += m * 2 * (steps + 1)

    def shades(n, *some):
        """Each blade between two of the colours, lighter or darker by a fifth."""
        some = np.array(some); a, b, t = some[rng.integers(len(some), size=n)], some[rng.integers(len(some), size=n)], rng.random((n, 1))
        return (a + (b - a) * t) * rng.uniform(0.8, 1.2, (n, 1))
    def spots(n, keep):
        x, y = rng.uniform(0, T, n), rng.uniform(0, T, n); k = rng.random(n) < keep(x, y); return x[k], y[k]
    ramp = lambda v, a, b: np.clip((v - a) / (b - a), 0, 1)
    U = lambda n, a, b: rng.uniform(a, b, n)

    # The earth, with crumbs.
    q = 600; gx, gy = np.meshgrid(np.linspace(-0.05, T + 0.05, q), np.linspace(-0.05, T + 0.05, q)); gx, gy = gx.ravel(), gy.ravel()
    crumb = field(5, 90, gx % T, gy % T, 2)
    verts.append(np.stack([gx, gy, ground(gx % T, gy % T) + 0.002 * crumb], 1)); cols.append(np.array([0.050, 0.036, 0.023]) * (1 + 0.35 * crumb[:, None]))
    i = (np.arange(q - 1)[:, None] * q + np.arange(q - 1)).ravel(); faces.append(np.stack([i, i + 1, i + q + 1, i + q], 1)); n0 += q * q

    straw = [(0.30, 0.235, 0.125), (0.21, 0.155, 0.080), (0.235, 0.205, 0.15), (0.105, 0.068, 0.038)]
    # Last year's leaves, matted flat over one another.
    x, y = spots(150000, lambda x, y: (0.55 - 0.35 * lush(x, y)) * (1 - 0.85 * ramp(thin(x, y), 0.6, 1.0))); n = len(x)
    c = shades(n, *straw) * 0.8; blades(x, y, ground(x, y) + U(n, 0, 0.008), U(n, 0, 6.283), U(n, 0.03, 0.10), U(n, 0.0012, 0.0028), U(n, 1.2, 1.6), U(n, 1.5, 1.75), c, c * U(n, 0.7, 1.1)[:, None], 3)
    # Cushions of moss where it is damp.
    x, y = spots(420000, lambda x, y: ramp(mossy(x, y) + 0.2 * lush(x, y), 0.45, 0.62)); n = len(x)
    swell = 0.012 * ramp(mossy(x, y), 0.42, 0.9); c = shades(n, (0.050, 0.066, 0.012), (0.085, 0.098, 0.018), (0.060, 0.056, 0.016))
    blades(x, y, ground(x, y) + swell, U(n, 0, 6.283), U(n, 0.005, 0.011), U(n, 0.0012, 0.002), U(n, 0.1, 0.8), U(n, 0.9, 1.6), c * 0.45, c * 1.25, 2)
    # Living turf: shoots in tufts a hand wide, each tuft leaning its own way, with one green of its own.
    tx, ty = spots(5200, lambda x, y: (0.75 + 0.35 * lush(x, y)) * (1 - ramp(thin(x, y), 0.5, 0.85)) * (1 - 0.75 * ramp(mossy(x, y), 0.45, 0.7))); m = len(tx)
    own = shades(m, (0.064, 0.122, 0.016), (0.032, 0.074, 0.013), (0.060, 0.094, 0.036), (0.135, 0.155, 0.026)); lean = U(m, 0, 6.283); tall = U(m, 0.6, 1.25)
    many = rng.integers(16, 52, m); k = np.repeat(np.arange(m), many); n = len(k)
    far = np.abs(rng.normal(0, 0.017, n)); round_ = U(n, 0, 6.283); x, y = (tx[k] + far * np.cos(round_)) % T, (ty[k] + far * np.sin(round_)) % T
    way = np.where(rng.random(n) < 0.6, round_ + rng.normal(0, 0.5, n), lean[k] + rng.normal(0, 0.7, n))
    dead = rng.random(n) < 0.13 - 0.10 * lush(tx, ty)[k]; c = own[k] * U(n, 0.75, 1.25)[:, None]; c[dead] = shades(dead.sum(), *straw[:3])
    tip = c * 1.15; brown = rng.random(n) < 0.25; tip[brown] = shades(brown.sum(), *straw[:2])
    blades(x, y, ground(x, y), way, U(n, 0.03, 0.085) * tall[k], U(n, 0.0014, 0.0034), U(n, 0.05, 0.6), U(n, 1.0, 1.75), c * 0.75, tip, 5)
    # Clover in a few places: three round leaflets on each stalk.
    x, y = spots(9000, lambda x, y: ramp(lush(x, y) - 0.6 * np.abs(mossy(x, y)), 0.25, 0.5) * 0.8); n = len(x); first, size, z = U(n, 0, 6.283), U(n, 0.007, 0.012), ground(x, y) + U(n, 0.02, 0.04); c = shades(n, (0.045, 0.095, 0.022), (0.060, 0.110, 0.030))
    for leaf in range(3): blades(x, y, z, first + leaf * 2.094, size, size * 0.95, U(n, 1.2, 1.5), U(n, 1.4, 1.75), c, c * 1.1, 3)
    # A few stalks of last year on top of all.
    x, y = spots(2600, lambda x, y: 0.55 - 0.3 * lush(x, y)); n = len(x); c = shades(n, *straw[:3]) * 1.15
    blades(x, y, ground(x, y) + U(n, 0.015, 0.035), U(n, 0, 6.283), U(n, 0.08, 0.15), U(n, 0.001, 0.0018), U(n, 1.4, 1.6), U(n, 1.5, 1.7), c, c, 4)
    return np.concatenate(verts), np.concatenate(faces), np.concatenate(cols)

def bake(folder):
    import bpy
    v, f, c = plant(); print("TURF", len(v), "points", len(f), "faces")
    bpy.ops.wm.read_factory_settings(use_empty=True)
    mesh = bpy.data.meshes.new("turf"); mesh.vertices.add(len(v)); mesh.vertices.foreach_set("co", v.astype(np.float32).ravel())
    mesh.loops.add(len(f) * 4); mesh.loops.foreach_set("vertex_index", f.astype(np.int32).ravel())
    mesh.polygons.add(len(f)); mesh.polygons.foreach_set("loop_start", np.arange(0, len(f) * 4, 4, dtype=np.int32))
    mesh.update(calc_edges=True)
    mesh.attributes.new("tone", "FLOAT_VECTOR", "POINT").data.foreach_set("vector", c.astype(np.float32).ravel())
    mesh.polygons.foreach_set("use_smooth", np.ones(len(f), bool))
    scene = bpy.context.scene; turf = bpy.data.objects.new("turf", mesh); scene.collection.objects.link(turf)
    eye = bpy.data.cameras.new("eye"); eye.type = "ORTHO"; eye.ortho_scale = T; eye.clip_end = 5
    look = bpy.data.objects.new("eye", eye); look.location = (T / 2, T / 2, 2); scene.collection.objects.link(look); scene.camera = look
    r = scene.render; r.engine = "CYCLES"; r.resolution_x = r.resolution_y = N; r.resolution_percentage = 100
    scene.cycles.samples = 24; scene.cycles.use_denoising = False; scene.cycles.max_bounces = 0; scene.cycles.use_adaptive_sampling = False
    scene.view_settings.view_transform = "Raw"; scene.view_settings.look = "None"
    r.image_settings.file_format = "PNG"; r.image_settings.color_mode = "RGB"; r.image_settings.color_depth = "16"; r.dither_intensity = 0
    mat = bpy.data.materials.new("measure"); mat.use_nodes = True; t = mat.node_tree; t.nodes.clear(); mesh.materials.append(mat)
    out, glow, geo, tone = (t.nodes.new(k) for k in ("ShaderNodeOutputMaterial", "ShaderNodeEmission", "ShaderNodeNewGeometry", "ShaderNodeAttribute"))
    tone.attribute_name = "tone"; t.links.new(glow.outputs[0], out.inputs[0])
    def shift(source, scale, add):
        a = t.nodes.new("ShaderNodeVectorMath"); a.operation = "MULTIPLY_ADD"; t.links.new(source, a.inputs[0]); a.inputs[1].default_value, a.inputs[2].default_value = scale, add; return a.outputs[0]
    for name, source in (("colour", shift(tone.outputs["Vector"], (2, 2, 2), (0, 0, 0))), ("normal", shift(geo.outputs["Normal"], (0.5, 0.5, 0.5), (0.5, 0.5, 0.5))), ("height", shift(geo.outputs["Position"], (0, 0, 8), (0, 0, 0.2)))):
        t.links.new(source, glow.inputs[0]); r.filepath = os.path.join(folder, name + ".png"); bpy.ops.render.render(write_still=True)
        seen = bpy.data.images.load(r.filepath); seen.colorspace_settings.name = "Non-Color"; a = np.empty(N * N * 4, np.float32); seen.pixels.foreach_get(a)
        np.save(r.filepath[:-4], a.reshape(N, N, 4)[::-1, :, :3].astype(np.float16)) # PIL would leave 8 of the 16 bits

def pack(folder):
    from PIL import Image
    def read(name):
        return np.load(os.path.join(folder, name + ".npy")).astype(np.float64)
    c, n, h = read("colour") / 2, read("normal") * 2 - 1, read("height")[..., 2]
    n[n[..., 2] < 0] *= -1; n[..., 2] = np.maximum(n[..., 2], 0.25); n /= np.linalg.norm(n, axis=2, keepdims=True)
    def soft(a, s):  # a blur that repeats at the edges
        f = np.fft.fftfreq(N) * N; g = np.exp(-2 * (np.pi * s / N) ** 2 * (f[:, None] ** 2 + f[None] ** 2)); return np.fft.ifft2(np.fft.fft2(a) * g).real
    rel = h - soft(h, 60); lo, mid, hi = np.percentile(rel, [4, 50, 97]); high = np.clip(np.interp(rel, [lo, mid, hi], [0.14, 0.5, 0.92]), 0, 1)
    ao = np.clip(1 - 9 * np.maximum(0, soft(h, 7) - h), 0.35, 1)
    c *= np.array(MEAN) / c.mean((0, 1))
    srgb = np.where(c < 0.0031308, c * 12.92, 1.055 * np.maximum(c, 1e-9) ** (1 / 2.4) - 0.055)
    save = lambda a, name: Image.fromarray((np.clip(a, 0, 1) * 255 + 0.5).astype(np.uint8)).save(f"Assets/Art/Ground/grass_{name}.jpg", quality=93, subsampling=0)
    save(srgb, "d"); save(n * 0.5 + 0.5, "n"); save(np.stack([np.full_like(h, SMOOTH), ao, high], 2), "m")
    print("PACKED light", (c @ [0.21, 0.72, 0.07]).mean().round(4), "spread", np.percentile(c @ [0.21, 0.72, 0.07], [5, 50, 95]).round(4), "hollows", np.percentile(ao, [5, 50]).round(2))

SMOOTH = 0.05
if __name__ == "__main__":
    if "--" in sys.argv: bake(os.path.abspath(sys.argv[sys.argv.index("--") + 1]))
    else: pack(os.path.abspath(sys.argv[1]))
