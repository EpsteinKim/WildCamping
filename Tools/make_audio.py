"""Makes Assets/Audio from the recordings in Sources/audio (see its manifest.md) and a few CC0 pieces of music.

/Applications/Blender.app/Contents/MacOS/Blender -b --factory-startup --python Tools/make_audio.py [-- name ...]

Blender only for numpy and its audio reader. Every file is trimmed, filtered, matched in loudness by type and measured; the
table at the end is the check. Names after -- limit the run to those groups (beds, wildlife, voices, walking, fishing, camp, paper, music, rain, stream, boat, spring, tackle, rises, edges_of_water, weather, stone, kinds).
"""
import os, subprocess, sys, urllib.request, wave
import aud
import numpy as np

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
MAIN = subprocess.run(["git", "worktree", "list", "--porcelain"], cwd=ROOT, capture_output=True, text=True).stdout.split("\n")[0][9:]
SRC = os.path.join(MAIN, "Sources/audio/")
CC0 = os.path.join(ROOT, "Sources/music_cc0/")  # downloaded once, not in git
OUT = os.path.join(ROOT, "Assets/Audio/")
ONLY = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
SR = 48000
rng = np.random.default_rng(5)
db = lambda g: 20 * np.log10(np.maximum(g, 1e-9))
gain = lambda d: 10 ** (d / 20)


# --- reading and writing

def load(path, start=0, end=None, mono=True):
    """Seconds start..end at 48 kHz, as (samples,) or (samples, 2)."""
    s = aud.Sound.file(path)
    rate = int(s.specs[0])
    x = s.data().astype("f8")[int(start * rate):None if end is None else int(end * rate)]
    # Two spaced microphones summed would comb; one of them is as good.
    x = x[:, :1] if mono else x if x.shape[1] == 2 else np.repeat(x, 2, 1)
    if rate != SR:
        n = round(len(x) * SR / rate)
        X = np.fft.rfft(x, axis=0)
        Y = np.zeros((n // 2 + 1, x.shape[1]), complex)
        k = min(len(X), len(Y))
        Y[:k] = X[:k]
        x = np.fft.irfft(Y, n, axis=0) * (n / len(x))
    return x[:, 0] if mono else x


table = []

def save(name, x, level, loop=False, music=False):
    """level: wanted loudness. Peaks are held under -1 dBFS by turning down, never by clipping."""
    x = x * gain(level - loudness(x))
    x = x * min(1, gain(-1) / np.abs(x).max())
    path = OUT + name + (".ogg" if music else ".wav")
    os.makedirs(os.path.dirname(path), exist_ok=True)
    if music:
        aud.Sound.buffer(x.astype("f4"), SR).write(path, aud.RATE_48000, aud.CHANNELS_STEREO, aud.FORMAT_FLOAT32, aud.CONTAINER_OGG, aud.CODEC_VORBIS, 224000)
    else:
        noise = (rng.random(x.shape) - rng.random(x.shape)) / 32768
        with wave.open(path, "wb") as f:
            f.setnchannels(1 if x.ndim == 1 else x.shape[1]); f.setsampwidth(2); f.setframerate(SR)
            f.writeframes((np.clip(x + noise, -1, 1) * 32767).round().astype("<i2").tobytes())
    edge = x if x.ndim == 1 else x[:, 0]
    seam = abs(edge[0] - edge[-1]) / (np.percentile(np.abs(np.diff(edge)), 99) + 1e-9)
    join = db(rms(edge[:SR // 10])) - db(rms(edge[-SR // 10:]))
    table.append((name, len(x) / SR, loudness(x), db(np.abs(x).max()), os.path.getsize(path) / 1e6, f"seam {seam:.2f} of p99 step, {join:+.1f} dB" if loop else f"ends {db(np.abs(edge[:20]).max()):.0f}/{db(np.abs(edge[-20:]).max()):.0f} dB"))


# --- tools

def rms(x): return np.sqrt((x ** 2).mean())

def shape(x, curve):
    """Zero-phase filter: curve(frequencies) gives the gain."""
    pad = min(len(x), SR // 2)
    y = np.concatenate([x, np.zeros((pad,) + x.shape[1:])])
    g = curve(np.maximum(np.fft.rfftfreq(len(y), 1 / SR), 1e-3))
    return np.fft.irfft(np.fft.rfft(y, axis=0) * (g if x.ndim == 1 else g[:, None]), len(y), axis=0)[:len(x)]

def band(x, low=0, high=0, steep=4):
    return shape(x, lambda f: (1 / np.sqrt(1 + (low / f) ** (2 * steep)) if low else 1) * (1 / np.sqrt(1 + (f / high) ** (2 * steep)) if high else 1))

def tilt(x, at, below, above):
    """Shelves: `below` dB under the frequency, `above` dB over it."""
    return shape(x, lambda f: gain(below + (above - below) / (1 + (at / f) ** 2)))

def loudness(x):
    """Integrated LUFS (BS.1770) for long sounds; for short ones the loudest tenth of a second with the same weighting."""
    y = shape(x, lambda f: (1 + 0.585 / (1 + (1500 / f) ** 4)) / np.sqrt(1 + (38 / f) ** 4))
    y = y[:, None] if y.ndim == 1 else y
    power = (y ** 2).sum(1) * (2 if x.ndim == 1 else 1)  # a mono file plays from both sides
    def blocks(size, hop): c = np.concatenate([[0], np.cumsum(power)]); i = np.arange(0, max(1, len(power) - size + 1), hop); return (c[np.minimum(i + size, len(power))] - c[i]) / size
    if len(x) < 3 * SR: return -0.691 + 10 * np.log10(blocks(SR // 10, SR // 100).max() + 1e-12)
    b = blocks(int(0.4 * SR), SR // 10)
    b = b[b > 1e-7]
    return -0.691 + 10 * np.log10(b[b > b.mean() * 0.1].mean())

def envelope(x, seconds):
    n = max(1, int(seconds * SR))
    c = np.cumsum(np.concatenate([np.zeros(n), x ** 2 if x.ndim == 1 else (x ** 2).mean(1), np.zeros(n)]))
    return np.sqrt(np.maximum(c[n:] - c[:-n], 0)[n // 2:n // 2 + len(x)] / n)

def flatten(x, amount, seconds=2.5):
    """Takes out the recording's own slow swells: in the game the gusts do that."""
    e = envelope(x, seconds) + 1e-6
    g = (np.median(e) / e) ** amount
    return x * (g if x.ndim == 1 else g[:, None])

def tame(x, over=11):
    """Single knocks far above the rest would force the whole bed down; they are turned down on their own."""
    e = envelope(x, 0.006)
    e = np.maximum.reduce([np.roll(e, k * 96) for k in range(-4, 5)])
    g = np.minimum(1, rms(x) * gain(over - 3) / (e + 1e-9))
    g = np.convolve(g, np.ones(480) / 480, "same")
    return x * g

def looped(x, fade=4):
    """The end fades into the beginning; the two are unrelated noise, so equal power."""
    n = int(fade * SR)
    t = np.linspace(0, np.pi / 2, n)
    t = t if x.ndim == 1 else t[:, None]
    y = x[:-n].copy()
    y[:n] = x[:n] * np.sin(t) + x[-n:] * np.cos(t)
    return y

def edges(x, rise=0.003, fall=0.05):
    x = x.copy()
    a, b = max(2, int(rise * SR)), max(2, int(fall * SR))
    up, down = np.sin(np.linspace(0, np.pi / 2, a)) ** 2, np.cos(np.linspace(0, np.pi / 2, b)) ** 2
    x[:a] *= up if x.ndim == 1 else up[:, None]
    x[-b:] *= down if x.ndim == 1 else down[:, None]
    return x

def denoise(x, floor=0.12, strength=2.0, quiet=20):
    """Takes the steady background out: what a frequency holds in its quietest frames is turned down wherever it stands alone."""
    N, H = 2048, 512
    w = np.hanning(N + 1)[:-1]
    x_ = np.concatenate([np.zeros(N), x, np.zeros(2 * N)])
    at = np.arange(0, len(x_) - N, H)
    S = np.fft.rfft(np.stack([x_[i:i + N] for i in at]) * w, axis=1)
    P = np.abs(S) ** 2
    still = np.percentile(P[(P.sum(1) > 1e-9)], quiet, axis=0) * 1.6
    g = np.sqrt(np.clip(1 - strength * still / (P + 1e-12), floor ** 2, 1))
    k = np.ones(3) / 3
    g = np.apply_along_axis(np.convolve, 0, g, k, "same")
    y = np.zeros(len(x_))
    for i, f in zip(at, np.fft.irfft(S * g, N, axis=1) * w): y[i:i + N] += f
    return y[N:N + len(x)] / 1.5

def events(x, low, high, above, join, least, most):
    """Spans that stand `above` dB over the background in a band, loudest first against it. Gaps under `join` s do not split."""
    e = envelope(band(x, low, high), 0.03)[::480]
    still = np.percentile(e, 25)
    on = np.flatnonzero(e > still * gain(above))
    if not len(on): return []
    cut = np.flatnonzero(np.diff(on) > join * 100)
    spans = zip(on[np.concatenate([[0], cut + 1])], on[np.concatenate([cut, [len(on) - 1]])])
    found = [(e[a:b + 1].max() / still, a / 100, b / 100) for a, b in spans if least <= (b - a) / 100 <= most]
    return sorted(found, reverse=True)

def calls(name, path, count, low, high, level, above=14, join=0.7, least=0.4, most=7, start=0, end=None, order=0):
    raw = load(path, start, end)
    found = sorted(events(raw, low, high, above, join, least, most)[:count], key=lambda f: f[1])
    clean = denoise(band(raw, low * 0.7, high * 1.6))
    for i, (snr, a, b) in enumerate(found):
        print(f"  {name}_{i + order}: {start + a:.1f}..{start + b:.1f} s, {db(snr):.0f} dB over the background, tone {tonal(clean[int(a * SR):int(b * SR)]):.0f} dB")
        save(f"{name}_{i + order}", edges(clean[max(0, int((a - 0.12) * SR)):int((b + 0.35) * SR)], 0.06, 0.3), level)

def tonal(x):
    """How far single frequencies stick out, in dB: high for voices and birds, low for stones and leaves."""
    P = np.abs(np.fft.rfft(x * np.hanning(len(x)), 1 << 17)) ** 2
    lo, hi = int(250 * (1 << 17) / SR), int(6000 * (1 << 17) / SR)
    wide = np.convolve(P, np.ones(1601) / 1601, "same")[lo:hi]
    fine = np.convolve(P, np.ones(81) / 81, "same")[lo:hi]
    return 10 * np.log10((fine / wide).max())

def steps(name, path, count, low, level, start=0, end=None, gap=0.6):
    """Cuts a walk into single steps and keeps the cleanest of the typical ones."""
    raw = load(path, start, end)
    x = denoise(band(raw, low), 0.1)
    e = envelope(x, 0.025)[::240]  # 5 ms apart
    still, n = np.percentile(e, 15), int(gap * 200)
    peaks = [i for i in range(n, len(e) - n) if e[i] == e[i - n:i + n + 1].max() and e[i] > still * gain(12)]
    found = []
    for k, p in enumerate(peaks):
        a = p
        while a > p - 50 and e[a] > max(e[p] * 0.06, still * 1.5): a -= 1
        stop = min(p + 140, (peaks[k + 1] - 14) if k + 1 < len(peaks) else len(e) - 1)
        b = p + 20
        while b < stop and e[b] > max(e[p] * 0.05, still * 1.5): b += 1
        one = raw[a * 240:b * 240]
        if (b - a) < 60 or np.abs(one).max() > 0.97 or tonal(one) > 14: continue  # whole, not clipped, nobody talking over it
        before, after = e[max(0, a - 4):a + 1].mean(), e[b - 4:b + 1].mean()
        found.append((db(e[p]), -(before + after) / e[p], a, b))
    middle = np.median([f[0] for f in found])
    best = sorted([f for f in found if abs(f[0] - middle) < 7], key=lambda f: -f[1])[:count]
    print(f"  {name}: {len(peaks)} steps heard, {len(found)} whole, {len(best)} kept")
    assert len(best) == count, name
    made = [edges(x[a * 240:b * 240], 0.004, 0.1) for _, _, a, b in sorted(best, key=lambda f: f[2])]
    for i, s in enumerate(made): save(f"{name}_{i}", s, level)
    return made


# --- made from nothing

def silence(seconds): return np.zeros(int(seconds * SR))

def put(into, sound, at, level=1.0, wrap=False):
    i = int(at * SR)
    if wrap: into[(i + np.arange(len(sound))) % len(into)] += sound * level
    else: n = min(len(sound), len(into) - i); into[i:i + n] += sound[:n] * level
    return into

def noise(seconds, low, high, steep=3):
    """Noise that meets itself at the ends, so it also loops."""
    n = int(seconds * SR)
    f = np.maximum(np.fft.rfftfreq(n, 1 / SR), 1e-3)
    g = 1 / np.sqrt(1 + (low / f) ** (2 * steep)) / np.sqrt(1 + (f / high) ** (2 * steep))
    x = np.fft.irfft(np.fft.rfft(rng.standard_normal(n)) * g, n)
    return x / rms(x)

def ring(freqs, decays, amps, seconds):
    """A struck body: a few damped resonances."""
    t = np.arange(int(seconds * SR)) / SR
    return sum(a * np.sin(2 * np.pi * f * t + rng.random() * 0.6) * np.exp(-t / d) for f, d, a in zip(freqs, decays, amps))

def wood(size=1.0, seconds=0.5, bright=1.0):
    f = np.array([1, 2.3, 3.9, 6.1, 9.2]) * 150 / size * rng.uniform(0.94, 1.06, 5)
    x = ring(f, np.array([0.06, 0.045, 0.03, 0.018, 0.01]) * size ** 0.5, np.array([1, 0.8, 0.5, 0.35 * bright, 0.25 * bright]), seconds)
    hit = noise(seconds, 200, 4500) * np.exp(-np.arange(int(seconds * SR)) / SR / 0.006) * 0.35 * bright
    return edges(x + hit, 0.0006, 0.05)

def pop(hard):
    """One snap of burning wood: a crack a few thousandths of a second long in a small resonant splinter."""
    f = rng.uniform(900, 3800)
    x = ring([f, f * 1.7, f * 2.9], [0.0035, 0.0025, 0.0012], [1, 0.7, 0.6], 0.12)
    x += noise(0.12, 600, 14000) * np.exp(-np.arange(int(0.12 * SR)) / SR / rng.uniform(0.001, 0.004)) * 0.6
    if hard: x += ring([rng.uniform(170, 320)], [0.02], [0.8], 0.12)
    return edges(x, 0.0002, 0.04)

def bubble(f, rise, decay, seconds=0.25):
    """A drop in water: the trapped bubble rings and its pitch climbs as it nears the surface."""
    t = np.arange(int(seconds * SR)) / SR
    return edges(np.sin(2 * np.pi * np.cumsum(f * (1 + rise * t / decay)) / SR) * np.exp(-t / decay), 0.001, 0.03)

def sweep(points, width, seconds):
    """Noise whose pitch and strength follow (time 0..1, Hz, strength) points: air and cloth."""
    n, H = int(seconds * SR), 256
    out, w = np.zeros(n + 2048), np.hanning(1024)
    at, hz, amp = zip(*points)
    f = np.maximum(np.fft.rfftfreq(1024, 1 / SR), 1)
    for i in range(0, n - 256, H):
        u = i / n
        g = np.exp(-(np.log2(f / np.interp(u, at, hz)) / width) ** 2)
        out[i:i + 1024] += np.fft.irfft(np.fft.rfft(rng.standard_normal(1024)) * g) * w * np.interp(u, at, amp)
    return edges(out[:n], 0.01, 0.04)

def creak(seconds, start, stop, body):
    """Stick and slip: a run of tiny jerks, each ringing the wood."""
    x, t = silence(seconds + 0.2), 0.0
    while t < seconds:
        u = t / seconds
        put(x, ring(np.array(body) * rng.uniform(0.98, 1.02), [0.012, 0.008, 0.005], [1, 0.6, 0.4], 0.08), t, np.sin(np.pi * u) * rng.uniform(0.6, 1))
        t += 1 / np.interp(u, [0, 1], [start, stop]) * rng.uniform(0.85, 1.15)
    return edges(x, 0.005, 0.05)

def crunch(seconds, count, low, high):
    x = silence(seconds + 0.1)
    for _ in range(count): put(x, noise(0.03, low, high) * np.exp(-np.arange(int(0.03 * SR)) / SR / rng.uniform(0.0015, 0.006)), rng.beta(1.6, 2.4) * seconds, rng.random() ** 2 + 0.1)
    return edges(x, 0.002, 0.05)

def clicks(count, seconds, sharp, body, pairs):
    """A pawl running over a gear, as a loop: pitch in the game is the speed of the line."""
    x = silence(seconds)
    for i in range(count):
        for lag, share in ((0, 1), (0.006, 0.45)) if pairs else ((0, 1),):
            tick = ring(np.array(body) * rng.uniform(0.985, 1.015), np.array([0.004, 0.0025, 0.0015]) * sharp, [1, 0.8, 0.7], 0.04)
            put(x, edges(tick, 0.0002, 0.01), (i + rng.uniform(-0.04, 0.04)) * seconds / count + lag, share * rng.uniform(0.75, 1), wrap=True)
    return x


# --- the set. One function for each group of files.

def beds():
    a = SRC + "ambience/"
    pine = load(a + "conifer_pine-forest-wind.mp3", 72, 166)
    save("Ambience/trees_soft", looped(flatten(band(pine, 170), 0.8)), -23, loop=True)
    bora = load(a + "conifer_pine-forest-bora-strong.mp3", 196, 284)
    save("Ambience/trees_strong", looped(flatten(band(bora, 130), 0.8)), -23, loop=True)
    open_ = load(a + "wind_light-gem-lake.mp3", 28, 94, mono=False)
    save("Ambience/wind_open", looped(flatten(band(open_, 140), 0.7)), -23, loop=True)
    top = load(a + "wind_summit-canigou.wav", 36, 110, mono=False)
    # Below 90 Hz is the air hitting the microphone, not the mountain.
    save("Ambience/wind_high", looped(flatten(tilt(band(top, 90), 500, 0, 9), 0.5)), -23, loop=True)
    calm = load(a + "lake_waves-tauragnas.wav", 14, 112)
    save("Ambience/lake_calm", looped(flatten(tame(band(calm, 130)), 0.35, 8)), -23, loop=True)
    waves = load(a + "lake_small-waves-butgenbach.wav", 14, 86)
    save("Ambience/lake_waves", looped(flatten(tame(band(waves, 110)), 0.35, 8)), -23, loop=True)
    save("Ambience/crickets", looped(band(load(a + "night_crickets-krakow.wav", 5, 69), 1500), 3), -26, loop=True)

def wildlife():
    a = SRC + "ambience/"
    calls("Ambience/bird", a + "dawn_big-meadows.mp3", 9, 1800, 7500, -20, above=16, start=120, end=780)
    calls("Ambience/bird", a + "dawn_finch-lake-morning.mp3", 6, 1800, 7500, -20, above=16, start=60, end=960, order=9)
    calls("Ambience/owl", a + "night_tawny-owl-colombier.wav", 6, 500, 1800, -20, above=18, join=1.5)
    calls("Ambience/loon", SRC + "oneshot/loon_call.mp3", 5, 550, 2200, -20, above=14, join=0.8, least=1)
    # One downstroke of a wing: a soft push of air with the feathers ticking in it. The game pitches it by the bird.
    for i in range(4):
        long = rng.uniform(0.13, 0.2)
        n = int(long * SR)
        push = noise(long, 220, 1700, 2) * np.sin(np.linspace(0, np.pi, n)) ** 1.5
        save(f"Ambience/wing_{i}", edges(push + 0.12 * noise(long, 3000, 7500) * np.linspace(1, 0.2, n), 0.003, 0.04), -27)

VOICES = {"crow": "aporee_15133_17657/1210270082.mp3", "raptor": "aporee_68716_81478/25041318061825lessstormpigsbuzzardcriesatendjayrainedit.mp3"}

def voices():
    """Crows and the buzzard, as they sound from some way off: without the rasp at the top and without a hard beginning."""
    def get(name):
        path = os.path.join(ROOT, "Sources/voices", VOICES[name].split("/")[0] + ".mp3")  # downloaded once, not in git
        if not os.path.exists(path):
            os.makedirs(os.path.dirname(path), exist_ok=True)
            subprocess.run(["curl", "-sfL", "-o", path + ".part", "https://archive.org/download/" + VOICES[name]], check=True)
            os.rename(path + ".part", path)
        return path
    # Between 130 and 150 s something flicks in the water beside the microphone.
    calls("Ambience/crow", get("crow"), 2, 950, 2300, -24, above=12, join=0.75, least=0.5, most=5, start=60, end=130)
    calls("Ambience/crow", get("crow"), 4, 950, 2300, -24, above=12, join=0.75, least=0.5, most=5, start=150, order=2)
    calls("Ambience/raptor", get("raptor"), 7, 1900, 3000, -25, above=9, join=0.35, least=0.35, most=2.5, start=12, end=62)

def walking():
    o = SRC + "oneshot/"
    leaves = steps("Steps/forest", o + "walk_leaves-carrara.wav", 12, 120, -22, 12, 176)
    gravel = steps("Steps/pebble", o + "walk_rock-pebbles-tromso.wav", 12, 250, -21, 12, 230)
    steps("Steps/snow", o + "walk_snow-woods-hameln.wav", 12, 120, -22, 0, 150)
    # The grass walk in Sources is only 3 dB over its own background, so single steps with a little rustle stand in for it.
    turf = [load(o + f"steps/grass-sand_fantozzi-{n}.flac") for n in ("L1", "R1", "L2", "R2", "L3", "R3")]
    for i in range(10):
        t, l = turf[i % 6], band(leaves[(i * 7) % 12], 700)
        x = put(put(silence(0.6), tilt(t / np.abs(t).max(), 1500, 0, -4), 0), l / np.abs(l).max(), 0.01 * (i % 3), 0.22)
        save(f"Steps/grass_{i}", edges(band(x, 70), 0.001, 0.12), -22)
    rock = [load(o + f"steps/rock_fantozzi-{n}.flac") for n in ("L1", "R1", "L2", "R2", "L3", "R3")]
    for i, r in enumerate(rock): save(f"Steps/rock_{i}", edges(band(r, 70), 0.001, 0.06), -22)
    for i in range(8):
        # Steep rock: the same hard sole, with loose grit running away under it.
        r, g = rock[(i * 5 + 2) % 6], band(gravel[(i * 5) % 12], 900)
        x = put(put(silence(0.75), tilt(r / np.abs(r).max(), 900, -3, 2), 0), g / np.abs(g).max(), 0.03 + 0.02 * (i % 3), 0.4)
        save(f"Steps/cliff_{i}", edges(x, 0.001, 0.15), -22)
    feet = [load(o + f"steps/water_yofrankie-{s}.flac") for s in "lr"]
    for i, n in enumerate((2, 3, 6, 8, 12, 13, 14, 15)):
        w = load(o + f"splash/splash_{n:02}.ogg")
        x = put(put(silence(0.85), feet[i % 2] / np.abs(feet[i % 2]).max(), 0, 0.8), w / np.abs(w).max(), 0.02 * (i % 4), 0.45)
        save(f"Steps/water_{i}", edges(band(x, 90), 0.002, 0.15), -20)

def fishing():
    o = SRC + "oneshot/splash/splash_"
    for i in range(3):
        x = sweep([(0, 500, 0), (0.14, 1500 + 250 * i, 1), (0.26, 900, 0.25), (0.4, 2600, 0.1), (1, 3600, 0)], 0.8, 1.1)
        save(f"Fishing/cast_{i}", x, -22)
    for i, n in enumerate((9, 10, 6)): save(f"Fishing/plop_{i}", edges(band(load(o + f"{n:02}.ogg"), 150), 0.001, 0.08), -23)
    for i in range(4):
        x = put(put(silence(0.4), bubble(rng.uniform(650, 1000), 0.25, 0.028), 0), bubble(rng.uniform(1100, 1700), 0.3, 0.014), rng.uniform(0.03, 0.08), 0.5)
        save(f"Fishing/nibble_{i}", edges(put(x, noise(0.1, 1500, 7000) * np.exp(-np.arange(int(0.1 * SR)) / SR / 0.012), 0, 0.05), 0.001, 0.1), -22)
    for i, n in enumerate((13, 8)):
        w = band(load(o + f"{n:02}.ogg"), 120, 3000)
        x = put(silence(0.9), w / np.abs(w).max(), 0.03, 0.8)
        for k in range(6): put(x, bubble(rng.uniform(220, 520), 0.5, 0.04), 0.02 + 0.06 * k + rng.uniform(0, 0.03), 0.5 * 0.8 ** k)
        save(f"Fishing/take_{i}", edges(x, 0.002, 0.2), -20)
    for i, n in enumerate((1, 7, 5)): save(f"Fishing/thrash_{i}", edges(band(load(o + f"{n:02}.ogg"), 90), 0.001, 0.2), -19)
    for i, n in enumerate((4, 11)):
        x = put(silence(2.4), load(o + f"{n:02}.ogg"), 0)
        t = 0.5
        while t < 1.9:  # the tail beats on the way up
            slap = load(o + f"{int(rng.choice([9, 10, 14, 15])):02}.ogg")
            put(x, band(slap, 200) / np.abs(slap).max() * 0.35, t, 1.2 - t / 2)
            t += rng.uniform(0.09, 0.24)
        save(f"Fishing/land_{i}", edges(x, 0.002, 0.3), -19)
    # Five seconds, so that no one click comes round often enough to be known again.
    body = noise(5, 300, 2200) * 0.012 * (1 + 0.5 * np.sin(2 * np.pi * 2 * np.arange(5 * SR) / SR))
    save("Fishing/reel", clicks(80, 5, 1, (2100, 3900, 6300), True) * 0.35 + body, -24, loop=True)
    save("Fishing/drag", clicks(200, 5, 1.5, (1700, 3300, 5200), False) * 0.35 + noise(5, 900, 6000) * 0.02, -22, loop=True)
    # A loaded line sings in the wind and the blank groans; both loop because the noise is circular.
    t = np.arange(6 * SR) / SR
    sing = sum(a * noise(6, f * 0.985, f * 1.015, 8) for f, a in ((740, 1), (1115, 0.55), (1490, 0.3))) * (0.7 + 0.3 * np.sin(2 * np.pi * t / 3))
    x = sing * 0.1 + noise(6, 120, 420) * 0.05
    for k in range(7): put(x, creak(rng.uniform(0.25, 0.5), 38, 70, (310, 690, 1250)), 0.85 * k + rng.uniform(0, 0.3), 0.3, wrap=True)
    save("Fishing/strain", x, -22, loop=True)
    n = np.arange(int(0.5 * SR)) / SR
    for i, k in enumerate((1, 0.88, 1.12)):
        x = put(silence(0.9), ring([1900 * k, 3100 * k, 5300], [0.004, 0.003, 0.002], [1, 0.8, 0.8], 0.1), 0, 1.2)
        put(x, np.sin(2 * np.pi * np.cumsum(620 * k * np.exp(-n * 5)) / SR) * np.exp(-n / 0.07), 0.003, 0.5)
        put(x, sweep([(0, 3500, 0.6), (0.3, 1800, 1), (1, 900, 0)], 0.7, 0.4), 0.03, 0.25)
        save(f"Fishing/snap_{i}", edges(x, 0.0003, 0.2), -18)
    x = put(silence(0.6), np.sin(2 * np.pi * np.cumsum(300 * np.exp(-n * 4)) / SR) * np.exp(-n / 0.06), 0, 0.5)
    save("Fishing/slack", edges(put(x, sweep([(0, 1500, 1), (1, 700, 0)], 0.7, 0.3), 0, 0.3), 0.001, 0.1), -26)

def camp():
    fire = load(SRC + "ambience/fire_crackle-klodzko.wav", 5, 79)
    save("Camp/fire", looped(flatten(tame(tilt(band(fire, 100), 700, -9, 2), 9), 0.4)), -22, loop=True)
    for i in range(10): save(f"Camp/pop_{i}", pop(i % 3 == 0), -24)
    x = put(silence(2.6), sweep([(0, 4200, 0.2), (0.3, 5200, 1), (0.7, 3800, 0.6), (1, 3000, 0)], 0.6, 0.35), 0, 0.5)
    put(x, sweep([(0, 260, 0), (0.2, 420, 1), (0.5, 320, 0.5), (1, 260, 0)], 0.9, 2), 0.3, 1)
    for _ in range(22): put(x, pop(False), 0.5 + 1.9 * rng.random(), 0.5 * rng.random() ** 2)
    save("Camp/ignite", edges(x, 0.01, 0.5), -22)
    for i in range(3):
        x = put(put(silence(0.9), wood(1.3, bright=0.7), 0), wood(0.95), rng.uniform(0.09, 0.15), 0.45)
        put(x, wood(1.1, bright=0.5), rng.uniform(0.24, 0.3), 0.2)
        for _ in range(9): put(x, pop(False), 0.05 + 0.6 * rng.random(), 0.25 * rng.random())
        save(f"Camp/log_{i}", edges(x, 0.0006, 0.2), -20)
        x = put(silence(0.7), sweep([(0, 1400, 0), (0.4, 2000, 1), (1, 1200, 0)], 0.9, 0.25), 0, 0.3)
        save(f"Camp/pick_{i}", edges(put(put(x, wood(0.8), 0.12, 0.8), wood(0.7), rng.uniform(0.2, 0.28), 0.4), 0.002, 0.1), -23)
        save(f"Camp/turn_{i}", creak(0.32, 45, 80 + 10 * i, (420, 930, 1700)), -29)
        x = put(silence(0.9), crunch(0.28, 60, 900, 9000), 0)
        put(put(x, crunch(0.2, 34, 700, 6000), 0.36, 0.5), crunch(0.16, 22, 500, 4500), 0.62, 0.3)
        save(f"Camp/bite_{i}", tilt(x, 1200, 4, -3), -25)
    for i in range(2):
        x = put(silence(1), sweep([(0, 900, 0), (0.25, 1700, 1), (0.5, 1000, 0.4), (0.7, 1500, 0.6), (1, 800, 0)], 1.1, 0.8), 0, 0.6)
        save(f"Camp/sit_{i}", edges(put(x, creak(0.3, 30, 48, (260, 560, 1100)), 0.4, 0.3), 0.01, 0.15), -27)
    x = sweep([(0, 5000, 0.2), (0.05, 5200, 1), (0.3, 4200, 0.5), (1, 3000, 0)], 1, 3.2)
    for _ in range(14): put(x, pop(False), 2.4 * rng.random() ** 2, 0.2 * rng.random())
    save("Camp/out", edges(x, 0.02, 0.8), -26)
    pan = load(SRC + "oneshot/cook_bacon-frying.mp3", 5, 47)
    save("Camp/sizzle", looped(band(pan, 350), 3), -24, loop=True)

MUSIC = {
    "dawn_meadow-thoughts": "https://opengameart.org/sites/default/files/Meadow%20Thoughts.ogg",
    "dusk_morning-sky-piano": "https://opengameart.org/sites/default/files/morning_2d.1_piano.flac",
    "dusk_snowfall": "https://opengameart.org/sites/default/files/Snowfall_0.ogg",
    "fire_contemplation": "https://opengameart.org/sites/default/files/Contemplation.mp3",
    "view_beautiful-forest": "https://opengameart.org/sites/default/files/beautiful_forest_16bit_44.1khz_1.wav",
    "view_derriere-les-nuages": "https://archive.org/download/Monplaisir-Rose/Monplaisir_-_01_-_Derrire_les_nuages.mp3",
    # Chosen unheard, by measure against the pieces above: soft attacks, warm spectrum, a narrow loudness range, no clipping, own fade-out.
    "dawn_first-light-particles": "https://opengameart.org/sites/default/files/first_light_particles_0.wav",
    "dawn_daisy": "https://opengameart.org/sites/default/files/daisy.wav",
}

def music():
    os.makedirs(CC0, exist_ok=True)
    for name, url in MUSIC.items():
        path = CC0 + name + os.path.splitext(url)[1]
        if not os.path.exists(path):
            urllib.request.urlretrieve(url, path + ".part")
            os.rename(path + ".part", path)
        x = load(path, mono=False)
        heard = np.flatnonzero(envelope(x, 0.05) > gain(-60))
        save("Music/" + name, edges(band(x[heard[0]:heard[-1]], 25), 2, 8 if name != "dusk_snowfall" else 3), -20, music=True)
    # A one-minute loop, so three rounds make a piece; the rounds join sample to sample as its author made them.
    x = load(SRC + "music/fire_a-small-fire-will-do.wav", mono=False)
    save("Music/fire_a-small-fire", edges(np.concatenate([x, x, x]), 4, 14), -20, music=True)


RAIN = {
    "leaves": "aporee_66409_76780/rainonleaves01291340.wav", "wood": "aporee_47589_54069/rainintheforest.wav", "tent": "aporee_69445_80843/francepyreneesmorningrainontent.wav", "hut": "aporee_53179_60766/Sun7thSept1039LingyHutBothy.wav",
    "lane": "aporee_61325_70532/omisaug61240raininoldtown.wav", "lake": "aporee_49057_55889/Dropsoverlake1.wav", "thunder": "aporee_50040_57225/ukkonen.mp3", "thunder_wood": "aporee_64314_74209/kuktiskiaiwood2.wav",
}

def drops(seconds, count, make, wrap=True):
    x = silence(seconds)
    for _ in range(count): put(x, make(), rng.random() * seconds, rng.random() ** 2.5 + 0.05, wrap=wrap)
    return x

def fetched(folder, item):
    """Downloaded from archive.org once, not in git."""
    path = os.path.join(ROOT, "Sources", folder, item.split("/")[0] + os.path.splitext(item)[1])
    if not os.path.exists(path):
        os.makedirs(os.path.dirname(path), exist_ok=True)
        subprocess.run(["curl", "-sfL", "-o", path + ".part", "https://archive.org/download/" + item], check=True)
        os.rename(path + ".part", path)
    return path

def paper():
    """A stiff leaf lifted and let down: many small crackles along a soft sweep of air."""
    for i in range(4):
        long = rng.uniform(0.34, 0.5)
        x = crunch(long, 130, 1400, 9000) * 0.5
        y = sweep([(0, 1800, 0.2), (0.35, 3600, 1), (0.7, 2600, 0.5), (1, 1500, 0.05)], 0.9, long)
        x = x / rms(x); y = y / rms(y); n = min(len(x), len(y))
        save(f"Camp/page_{i}", edges(x[:n] * 0.5 + y[:n], 0.02, 0.12), -27)

def rain():
    def get(name): return fetched("rain", RAIN[name])
    def bed(name, x, level=-23): save("Rain/" + name, looped(flatten(tame(x, 12), 0.8)), level, loop=True)
    bed("leaves", band(load(get("leaves"), 4, 74), 220))
    bed("open", band(load(get("wood"), 122, 196), 260))
    bed("tarp", band(load(get("tent"), 14, 84), 170))
    bed("roof", band(load(get("hut"), 60, 130), 130))
    bed("stone", tilt(band(load(get("lane"), 128, 174), 450), 2500, -4, 2))
    # A lake has little noise of its own in rain: each drop rings a bubble.
    lake = band(load(get("lake"), 20, 74), 300)
    lake = looped(lake / rms(lake))
    n = len(lake) / SR
    rings = drops(n, int(n * 260), lambda: bubble(rng.uniform(900, 3600), 0.12, rng.uniform(0.004, 0.014), 0.06))
    hiss = noise(n, 2500, 9000)
    save("Rain/water", lake * 0.45 + rings / rms(rings) + hiss[:len(lake)] * 0.32, -23, loop=True)
    # Late drops from the branches on litter and fern, far enough apart to be heard one by one.
    def tap():
        x = noise(0.05, rng.uniform(300, 900), rng.uniform(2500, 7000)) * np.exp(-np.arange(int(0.05 * SR)) / SR / rng.uniform(0.002, 0.007))
        return edges(x + ring([rng.uniform(240, 700)], [0.012], [1.2], 0.05), 0.0004, 0.015)
    save("Rain/drip", drops(40, 520, tap), -26, loop=True)
    for i, (name, a, b) in enumerate((("thunder", 8, 26), ("thunder", 208, 224), ("thunder", 388, 408), ("thunder", 538, 556), ("thunder_wood", 98, 116))):
        # Only what is left of it after some ten kilometres of air.
        save(f"Rain/thunder_{i}", edges(band(load(get(name), a, b, mono=False), 32, 170, 2), 1.5, 6), -27)

def stream():
    def bed(name, item, start, end, work): save("Stream/" + name, looped(flatten(tame(work(load(fetched("stream", item), start, end)), 12), 0.8)), -23, loop=True)
    bed("roar", "aporee_70170_81768/wodospadsiklavica11041630.wav", 40, 110, lambda x: band(x, 45))
    # What is left of it across the lake: the air keeps the high tones.
    bed("rumble", "aporee_66287_76643/017CoireOdhair58022000.wav", 64, 134, lambda x: band(x, 90, 750, 1.5))
    bed("cave", "aporee_56764_64931/swindalewaterfallcave.wav", 16, 80, lambda x: tilt(band(x, 50), 700, 3, -4))
    bed("trickle", "aporee_69234_80476/12pitoesdasjunias1108250946.mp3", 16, 72, lambda x: band(x, 180))
    bed("rush", "aporee_65128_75222/HighStream1.wav", 95, 160, lambda x: band(x, 120))


def spring():
    def bed(name, item, start, end, work): save("Spring/" + name, looped(flatten(tame(work(load(fetched("spring", item), start, end)), 12), 0.8)), -23, loop=True)
    bed("bubble", "aporee_59512_68326/ZombieSpringSource.wav", 4, 64, lambda x: tilt(band(x, 140, 5200, 2), 900, 2, -5))
    bed("spill", "aporee_65239_75338/0011200oldSitkaSpruceCapePerpetuabubblingstreamravenfaintvoicesedit.mp3", 24, 86, lambda x: band(x, 220))
    # The same spring as ears just over the water have it: what comes up through the body of it.
    bed("under", "aporee_59512_68326/ZombieSpringSource.wav", 60, 102, lambda x: band(x, 70, 480, 1.5))


BOAT = {"helsinki": "aporee_16396_19003/MilosZahradkaandErnoRaitanenBoatTriptoVartiosaari.mp3", "phewa": "aporee_22939_26641/RowingonPhewalake.mp3",
    "meare": "aporee_66988_77511/RowingMeareTHorpnessMarch2025.mp3", "wharf": "aporee_40403_46142/Midnightatthecanoewharf.ogg"}

def boat():
    """A rowing boat, from people rowing wooden boats: blades, oarlocks, the water along the hull, and planks against a landing."""
    def get(name):
        path = os.path.join(ROOT, "Sources/boat", BOAT[name].split("/")[0] + os.path.splitext(BOAT[name])[1])  # downloaded once, not in git
        if not os.path.exists(path):
            os.makedirs(os.path.dirname(path), exist_ok=True)
            subprocess.run(["curl", "-sfL", "-o", path + ".part", "https://archive.org/download/" + BOAT[name]], check=True)
            os.rename(path + ".part", path)
        return path
    def takes(name, path, count, low, high, floor, level, above, join, least, most, start, end, rise, fall, after):
        raw = load(path, start, end)
        found = sorted(events(raw, low, high, above, join, least, most)[:count], key=lambda f: f[1])
        clean = denoise(band(raw, floor))
        for i, (snr, a, b) in enumerate(found):
            print(f"  {name}_{i}: {start + a:.2f}..{start + b:.2f} s, {db(snr):.0f} dB over the background")
            save(f"Boat/{name}_{i}", edges(clean[max(0, int((a - 0.03) * SR)):int((b + after) * SR)], rise, fall), level)
    # The motor of another boat hums below 250 Hz.
    takes("dip", get("helsinki"), 7, 900, 7000, 320, -23, 14, 0.12, 0.2, 0.9, 0.5, 24, 0.02, 0.2, 0.12)
    takes("lift", get("helsinki"), 5, 900, 7000, 320, -25, 8, 0.12, 0.12, 0.9, 24, 35.5, 0.03, 0.2, 0.15)
    takes("lock", get("phewa"), 7, 130, 900, 110, -24, 10, 0.1, 0.03, 0.6, 0, 112, 0.002, 0.1, 0.12)
    takes("knock", get("wharf"), 6, 150, 1500, 90, -21, 14, 0.06, 0.03, 0.35, 60, 400, 0.002, 0.12, 0.15)
    takes("drip", get("meare"), 8, 900, 5000, 600, -27, 13, 0.02, 0.02, 0.1, 8, 22, 0.002, 0.05, 0.04)
    along = load(get("meare"), 16, 92)
    save("Boat/hull", looped(flatten(flatten(tame(band(along, 220), 7), 0.9, 0.5), 0.8, 4)), -24, loop=True)


def pitched(x, by):
    """Played faster, as a smaller thing of the same shape sounds."""
    return np.interp(np.arange(0, len(x) - 1, by), np.arange(len(x)), x)

def fade(seconds, decay): return np.exp(-np.arange(int(seconds * SR)) / SR / decay)

def splash(n): return load(SRC + f"oneshot/splash/splash_{n:02}.ogg")

def unit(x): return x / np.abs(x).max()

def tackle():
    """Fly line, lure and bait: what the hands feel through the rod, heard as if it came up the blank."""
    # Line in the air. The game plays it as fast and as loud as the quickest of it flies, so the rhythm is the caster's own.
    save("Fishing/line_air", noise(9, 900, 3400, 1.2) + 0.35 * noise(9, 2100, 2900, 3), -24, loop=True)
    for i in range(3): save(f"Fishing/stroke_{i}", sweep([(0, 260, 0), (0.3, 900 + 120 * i, 1), (0.5, 650, 0.3), (1, 380, 0)], 0.75, 0.55), -24)
    for i in range(2):
        x = put(silence(0.35), ring([92, 188, 405, 760], [0.05, 0.035, 0.02, 0.01], [0.5, 1, 0.8, 0.35], 0.3), 0)
        save(f"Fishing/tug_{i}", edges(put(x, noise(0.05, 2200, 6000) * fade(0.05, 0.006), 0.004, 0.08), 0.002, 0.1), -23)
    for i in range(4):
        long = rng.uniform(0.36, 0.46)
        x = sweep([(0, 2400, 0), (0.2, 4300, 1), (0.75, 3500, 0.75), (1, 2200, 0)], 0.6, long) * (1 + 0.35 * noise(long, 18, 45))
        for k in range(3): put(x, ring([3300, 5600], [0.002, 0.0015], [1, 0.6], 0.02), rng.uniform(0.06, long - 0.08), np.abs(x).max() * 0.5)
        save(f"Fishing/strip_{i}", x, -28)
    for i in range(3):
        long = rng.uniform(0.26, 0.36)
        x = put(silence(0.8), noise(long, 1300, 8000) * np.linspace(0.15, 1, int(long * SR)) ** 2 * 0.25, 0)
        for _ in range(7): put(x, bubble(rng.uniform(1300, 3400), 0.06, rng.uniform(0.004, 0.01), 0.06), long + 0.35 * rng.random() ** 1.5, 0.5 * rng.random())
        save(f"Fishing/pickup_{i}", edges(x, 0.01, 0.1), -26)
    for i in range(3): save(f"Fishing/flydown_{i}", edges(put(noise(0.12, 2500, 9000) * fade(0.12, 0.004) * 0.3, bubble(rng.uniform(1900, 2700), 0.06, 0.006, 0.08), 0.004, 0.5), 0.001, 0.05), -30)
    save("Fishing/flyreel", clicks(60, 5, 2.4, (940, 2150, 3900), False) * 0.4, -24, loop=True)
    save("Fishing/flyrun", clicks(210, 5, 1.8, (1040, 2350, 4200), False) * 0.4 + noise(5, 500, 2500) * 0.012, -22, loop=True)
    for i, n in enumerate((15, 12, 14)):
        x = put(silence(0.6), unit(band(splash(n), 500)), 0, 0.8)
        save(f"Fishing/spoon_{i}", edges(put(put(x, bubble(rng.uniform(1050, 1450), 0.08, 0.02), 0.012, 0.35), ring([5300, 8100], [0.004, 0.003], [1, 0.6], 0.04), 0, 0.12), 0.0008, 0.1), -21)
    for i, n in enumerate((10, 9, 3)):
        x = put(silence(0.7), unit(pitched(band(splash(n), 150), 0.8)), 0, 0.8)
        save(f"Fishing/minnow_{i}", edges(put(put(x, bubble(rng.uniform(360, 500), 0.08, 0.04), 0.015, 0.4), wood(0.45, 0.2), 0, 0.2), 0.0008, 0.12), -21)
    x = silence(4)
    for k in range(35):
        beat = put(ring([118, 236, 395, 790], [0.03, 0.02, 0.012, 0.006], [0.5, 1, 0.8, 0.3], 0.1), noise(0.03, 2000, 5000) * fade(0.03, 0.004), 0.004, 0.04)
        put(x, edges(beat, 0.003, 0.02), k / 8.75 + rng.uniform(-0.006, 0.006), rng.uniform(0.6, 1), wrap=True)
    save("Fishing/throb", x, -26, loop=True)
    def knock(k=1): return ring(np.array([168, 342, 705, 1240]) * k, [0.032, 0.022, 0.01, 0.006], [1, 0.8, 0.45, 0.25], 0.25)
    for i in range(4):
        x = put(put(silence(0.45), knock(), 0), knock(1.1), rng.uniform(0.06, 0.12), rng.uniform(0.4, 0.8))
        save(f"Fishing/knock_{i}", edges(x, 0.0015, 0.1), -22)
    for i in range(2):
        x = put(silence(0.8), ring([84, 171, 338], [0.07, 0.04, 0.015], [1, 0.8, 0.4], 0.4), 0)
        save(f"Fishing/snag_{i}", edges(put(x, creak(0.4, 26, 52, (240, 530, 990)), 0.06, 0.3), 0.003, 0.15), -23)
    for i in range(3):
        x = put(sweep([(0, 400, 0), (0.3, 1100, 1), (1, 500, 0)], 0.7, 0.3), knock(0.8), 0.12, 0.5 * 0.05)
        save(f"Fishing/shake_{i}", x, -26)
    for i in range(2):
        # The blank springs back and swings out.
        long = 0.7
        x = noise(long, 160, 700) * fade(long, 0.13) * (0.55 + 0.45 * np.cos(2 * np.pi * 12.5 * np.arange(int(long * SR)) / SR))
        save(f"Fishing/free_{i}", edges(put(x, sweep([(0, 700, 0), (0.25, 2300, 1), (1, 900, 0)], 0.7, 0.25), 0, 1.5), 0.002, 0.1), -23)
    leaf = fetched("water", WATER["leaf"])
    for i, at in enumerate((58.0, 36.5)):
        x = put(silence(1), edges(unit(band(load(leaf, at, at + 0.55), 500)), 0.02, 0.3), 0, 0.8)
        for _ in range(9): put(x, bubble(rng.uniform(500, 1500), 0.08, rng.uniform(0.008, 0.02), 0.1), 0.2 + 0.5 * rng.random(), 0.35 * rng.random())
        save(f"Fishing/tear_{i}", edges(x, 0.01, 0.15), -24)
    for i in range(3):
        x = silence(0.5)
        for k in range(3): put(x, sweep([(0, 600, 0), (0.4, 1250, 1), (1, 700, 0)], 0.8, 0.09), 0.02 + 0.14 * k + rng.uniform(0, 0.03), 1); put(x, noise(0.04, 1500, 5000) * fade(0.04, 0.003), 0.08 + 0.14 * k, 0.06)
        save(f"Fishing/bait_{i}", edges(x, 0.01, 0.08), -31)
    # Real gear being handled on a river bank; above the hum of the road and an ambulance.
    gear = load(SRC + "oneshot/fishing_rod-casting-river.mp3", 130, 150)
    gear = denoise(band(gear, 1400))
    for i, (a, b) in enumerate(((144.36, 144.6), (144.98, 145.4), (138.78, 139.1), (142.3, 142.6))): save(f"Fishing/gear_{i}", edges(gear[int((a - 130) * SR):int((b - 130) * SR)], 0.003, 0.08), -24)
    # Close to breaking a line whistles, thin and unsteady.
    t = np.arange(6 * SR) / SR
    sing = sum(a * noise(6, f * 0.994, f * 1.006, 8) for f, a in ((1180, 1), (1775, 0.6), (2370, 0.35)))
    save("Fishing/hum", sing * (0.65 + 0.35 * np.sin(2 * np.pi * 7 * t + 1.5 * np.sin(2 * np.pi * t / 2))), -14, loop=True)  # over drag, waves and wind: Tools/sound/singing.py
    # A fish hanging from the line twists: two to four quick wet flaps, and the drops it throws fall in below.
    for i in range(3):
        x, t = silence(0.9), 0.0
        for k in range(int(rng.integers(2, 5))):
            s = splash(int(rng.choice([9, 10, 14, 15])))
            a = int(rng.uniform(0, 0.05) * SR)
            put(x, edges(unit(band(s[a:a + int(0.05 * SR)], 700, 6000)), 0.002, 0.03), t, 0.5 * 0.8 ** k)
            t += rng.uniform(0.07, 0.12)
        for _ in range(5): put(x, bubble(rng.uniform(1800, 3600), 0.05, rng.uniform(0.004, 0.008), 0.05), t + 0.15 + 0.35 * rng.random(), 0.25 * rng.random())
        save(f"Fishing/wriggle_{i}", edges(x, 0.002, 0.1), -27)

WATER = {"leaf": "aporee_16540_19196/nendre.mp3", "reeds": "aporee_14890_17361/reedsinthewind.mp3", "stones": "aporee_30928_35561/Stonesplashing.mp3",
    "glide": "aporee_65196_75293/20240906petitRuisseauLinkebeekDPA4060binauralZoomF3.wav"}

def rises():
    """How a fish shows itself, from a nose that takes a fly to the slap of the great one, and what it does on the line, at the bank and out of the hand.
    Real rises (small fish jumping at night, aporee_32939_37843, looked at and not used) are a smear of noise some 15 ms long with hardly a tone in it, and a real bubble keeps its pitch."""
    def bubbles(x, count, low, high, decay, start, spread, level):
        for _ in range(count): put(x, bubble(rng.uniform(low, high), rng.uniform(0.03, 0.14), decay * rng.uniform(0.6, 1.4)), start + spread * rng.random() ** 1.5, level * rng.uniform(0.3, 1))
        return x
    for i in range(4):
        x = put(silence(0.4), noise(0.035, 900, 3200) * np.linspace(0, 1, int(0.035 * SR)) ** 2, 0, 0.2)
        put(x, bubble(rng.uniform(900, 1350), 0.12, 0.016), 0.033, 0.8)
        save(f"Rise/sip_{i}", edges(bubbles(x, 2, 1300, 2000, 0.009, 0.07, 0.12, 0.3), 0.004, 0.08), -25)
        x = put(silence(0.3), noise(0.06, 1500, 6500, 2) * fade(0.06, 0.009), 0, 0.4)
        save(f"Rise/pop_{i}", edges(put(put(x, bubble(rng.uniform(1700, 2600), 0.06, 0.012), 0.004, 0.35), bubble(rng.uniform(2300, 3300), 0.06, 0.006), rng.uniform(0.07, 0.13), 0.2), 0.0008, 0.05), -26)
        save(f"Rise/dimple_{i}", edges(bubbles(silence(0.2), 2, 2300, 3900, 0.005, 0, 0.1, 0.8), 0.001, 0.04), -30)
    for i in range(3):
        long = rng.uniform(0.8, 1.1)
        swell = np.sin(np.linspace(0, np.pi, int(long * SR))) ** 2
        x = put(silence(1.5), noise(long, 130, 620, 2) * swell, 0, 0.16)
        save(f"Rise/swirl_{i}", edges(bubbles(x, 9, 170, 420, 0.05, 0.1, 0.7, 0.22), 0.04, 0.3), -25)
        x = put(silence(1.4), unit(band(splash((2, 11, 13)[i]), 180, 3200)), 0.12, 0.55)
        put(x, noise(0.6, 150, 800, 2) * np.sin(np.linspace(0, np.pi, int(0.6 * SR))) ** 2, 0, 0.1)
        save(f"Rise/roll_{i}", edges(bubbles(x, 8, 260, 800, 0.03, 0.15, 0.6, 0.2), 0.06, 0.25), -23)
        x = put(silence(1.5), unit(band(splash((7, 5, 8)[i]), 130)), 0, 0.8)
        save(f"Rise/burst_{i}", edges(bubbles(x, 12, 350, 1200, 0.025, 0.04, 0.6, 0.2), 0.001, 0.25), -20)
        # A stone as long as a forearm thrown flat into a pond is the nearest there is to a broad tail.
        a = (36.28, 32.14, 40.64)[i]
        stone = denoise(band(load(fetched("water", WATER["stones"]), a - 1, a + 2.2), 170))[int(0.98 * SR):]
        x = put(silence(2.4), unit(pitched(stone, 0.72)), 0, 0.9)
        put(x, noise(0.3, 55, 260) * fade(0.3, 0.055), 0.002, 0.3)
        put(x, unit(band(splash(1), 900)), 0.28, 0.16)
        save(f"Rise/slap_{i}", edges(bubbles(x, 12, 150, 500, 0.05, 0.05, 0.9, 0.2), 0.0008, 0.5), -18)
        x = put(silence(0.9), noise(0.35, 160, 1100, 2) * fade(0.35, 0.07) * np.minimum(1, np.arange(int(0.35 * SR)) / SR / 0.012), 0, 0.3)
        save(f"Rise/bolt_{i}", edges(bubbles(x, 8, 400, 1300, 0.018, 0.05, 0.4, 0.18), 0.002, 0.15), -23)
        x = silence(1)
        for _ in range(16): put(x, put(noise(0.05, 1600, 6500, 2) * fade(0.05, 0.007) * 0.35, bubble(rng.uniform(1700, 3000), 0.06, 0.009, 0.05), 0, 0.4), 0.55 * rng.beta(1.3, 2.2), rng.uniform(0.2, 1))
        save(f"Rise/patter_{i}", edges(x, 0.001, 0.1), -24)
        x = put(silence(1.1), sweep([(0, 350, 0), (0.3, 800, 1), (1, 420, 0)], 0.9, 0.6), 0, 1.5)
        save(f"Rise/dip_{i}", edges(bubbles(x, 7, 500, 1300, 0.02, 0.15, 0.6, 0.1), 0.03, 0.2), -27)

def edges_of_water():
    """Reeds and the quiet stretches of the brook."""
    def bed(name, x, knocks=12): save("Water/" + name, looped(flatten(tame(x, knocks), 0.8)), -23, loop=True)
    bed("reeds", band(load(fetched("water", WATER["reeds"]), 72, 147), 1500))
    # A lorry and a plane lie under 450 Hz.
    bed("glide", tilt(band(load(fetched("water", WATER["glide"]), 6, 104), 520), 1900, 2, -6), 7)
    raw = load(fetched("water", WATER["leaf"]))
    clean = denoise(band(raw, 900))
    for i, (a, b) in enumerate(((21.66, 22.4), (58.85, 59.1), (70.9, 71.66), (37.55, 38.1), (36.58, 37.09), (48.56, 49.29), (53.84, 54.19), (57.75, 58.64))):
        save(f"Water/reed_{i}", edges(clean[int((a - 0.05) * SR):int((b + 0.25) * SR)], 0.04, 0.4), -23)

def weather():
    """Wind over a far ridge, trunks that lean on one another, and the first and the last drops of rain."""
    top = load(SRC + "ambience/wind_summit-canigou.wav", 36, 110)
    save("Ambience/ridge", looped(flatten(band(top, 110, 700, 1.5), 0.6)), -23, loop=True)
    trunks = load(SRC + "ambience/conifer_trunks-touching.mp3", 50, 60)
    trunks = denoise(band(trunks, 160, 3500))
    for i, (a, b) in enumerate(((4.6, 5.1), (6.4, 6.85))): save(f"Ambience/trunk_{i}", edges(trunks[int(a * SR):int(b * SR)], 0.01, 0.15), -24)
    for i in range(2, 5): save(f"Ambience/trunk_{i}", band(creak(rng.uniform(0.6, 1.1), 17, rng.uniform(26, 36), (185, 430, 880)), 0, 2200), -24)
    for i in range(8):
        x = put(silence(0.16), noise(0.09, rng.uniform(250, 500), rng.uniform(2200, 5200)) * fade(0.09, rng.uniform(0.004, 0.009)), 0, 0.5)
        save(f"Rain/drop_{i}", edges(put(x, ring([rng.uniform(190, 420)], [0.01], [1], 0.08), 0, 0.35), 0.0005, 0.04), -24)

def stone():
    """Cooking on hot stone, in three voices that the game mixes: water boiling off, fat spitting, and drops dancing."""
    fat = load(SRC + "oneshot/cook_potatoes-wood-stove.wav", 38, 62)
    save("Camp/fry_fat", looped(tame(band(fat, 900), 14), 3), -24, loop=True)
    pan = load(SRC + "oneshot/cook_bacon-frying.mp3", 5, 35)
    pan = looped(band(pan, 350), 3)
    n = len(pan) / SR
    pan = tilt(pan / rms(pan), 2200, 5, -8) * (1 + 0.3 * noise(n, 22, 60))
    for _ in range(int(n * 26)): put(pan, bubble(rng.uniform(420, 1300), 0.15, rng.uniform(0.006, 0.016), 0.08), rng.random() * n, 1.6 * rng.random() ** 2, wrap=True)
    save("Camp/fry_wet", pan, -24, loop=True)
    x = silence(12)
    for _ in range(150):
        long = rng.uniform(0.04, 0.28)
        # A drop skates on its own steam: hiss that jumps in strength as it touches down.
        hiss = noise(long, rng.uniform(2200, 4200), rng.uniform(7000, 11000)) * np.abs(np.sin(np.pi * np.arange(int(long * SR)) / SR * rng.uniform(16, 42))) * np.linspace(1, 0, int(long * SR))
        put(x, edges(hiss, 0.002, 0.02), rng.random() * 12, rng.random() ** 2 + 0.05, wrap=True)
    save("Camp/dance", x, -25, loop=True)
    for i in range(3):
        x = put(silence(0.5), noise(0.12, 160, 1900, 2) * fade(0.12, 0.018), 0, 0.5)
        save(f"Camp/lay_{i}", edges(put(x, ring([rng.uniform(130, 170), 320], [0.03, 0.015], [1, 0.5], 0.15), 0, 0.9), 0.001, 0.1), -24)
        save(f"Camp/peel_{i}", crunch(rng.uniform(0.22, 0.32), 46, 1400, 8000), -28)


def kinds():
    """Water by kind of fish, a big fish kicking in the arms, the deer's alarm, moths at the lamp and the camera."""
    # Carp and crucian: a broad, low wallow with gulps of air under it; and the suck of a mouth at the surface.
    for i in range(3):
        x = put(silence(1.1), unit(pitched(band(splash(int(rng.choice([1, 5, 7]))), 70, 1400), 0.7)), 0, 0.55)
        for k in range(7): put(x, bubble(rng.uniform(140, 330), 0.15, rng.uniform(0.03, 0.06), 0.3), 0.05 + 0.5 * rng.random(), 0.5 * rng.uniform(0.4, 1))
        save(f"Rise/wallow_{i}", edges(x, 0.01, 0.25), -22)
    for i in range(4):
        x = put(silence(0.45), sweep([(0, 300, 0), (0.6, 700, 1), (1, 450, 0)], 0.6, 0.12) * 0.5, 0)
        put(x, bubble(rng.uniform(240, 420), 0.3, 0.035), 0.1, 0.9)
        save(f"Rise/slurp_{i}", edges(put(x, bubble(rng.uniform(500, 800), 0.2, 0.015), 0.16 + 0.05 * rng.random(), 0.35), 0.004, 0.08), -25)
    # The mandarin fish strikes: short, hard and bright, the water torn rather than pushed.
    for i, n in enumerate((14, 15, 12)):
        x = put(silence(0.5), unit(band(splash(n), 700)), 0, 0.8)
        save(f"Rise/strike_{i}", edges(put(x, noise(0.02, 2000, 12000) * fade(0.02, 0.003), 0, 0.6), 0.0005, 0.12), -22)
    # A big fish kicks in the arms: its body against the jacket, a wet knock and the cloth giving.
    for i in range(3):
        x = put(silence(0.8), sweep([(0, 600, 0), (0.25, 1600, 1), (1, 900, 0)], 0.8, 0.5) * 0.35, 0.02)
        put(x, ring([rng.uniform(70, 95), 160, 300], [0.06, 0.035, 0.015], [1, 0.6, 0.3], 0.3), 0, 0.9)
        put(x, noise(0.05, 300, 3000) * fade(0.05, 0.008) * 0.25, 0, 1)
        save(f"Fishing/armkick_{i}", edges(x, 0.003, 0.15), -25)
    # A roe deer's bark: a hoarse, falling shout, once or twice.
    for i in range(3):
        x = silence(1.4)
        for k in range(1 + i % 2):
            long = rng.uniform(0.22, 0.3)
            t = np.arange(int(long * SR)) / SR
            f0 = np.interp(t, [0, long * 0.3, long], [rng.uniform(330, 390), 300, 210])
            pulses = sum(np.sin(2 * np.pi * np.cumsum(f0 * h) / SR) / h for h in range(1, 14))
            voice = pulses * (1 + 0.6 * noise(long, 50, 300)) + 1.6 * noise(long, 500, 3000)
            voice = band(voice, 450, 2600) * np.sin(np.pi * t / long) ** 0.6
            put(x, voice, 0.02 + k * rng.uniform(0.6, 0.8))
        save(f"Ambience/deer_{i}", edges(x, 0.01, 0.1), -21)
    # A moth taps the lamp glass and flutters off.
    for i in range(4):
        x = put(silence(0.35), ring([rng.uniform(3200, 4200), 6900], [0.003, 0.0015], [1, 0.5], 0.03), 0, 0.5)
        long = rng.uniform(0.15, 0.25)
        flutter = noise(long, 1800, 6000) * (0.5 + 0.5 * np.sin(2 * np.pi * rng.uniform(35, 50) * np.arange(int(long * SR)) / SR)) * fade(long, long / 2)
        save(f"Ambience/moth_{i}", edges(put(x, flutter * 0.15, 0.01), 0.0005, 0.05), -32)
    # A small film camera: a two-part shutter, the advance lever ratcheting, the focus ring, the strap.
    for i in range(3):
        x = put(silence(0.3), ring([rng.uniform(2300, 2700), 4100, 6800], [0.004, 0.003, 0.002], [1, 0.7, 0.5], 0.05), 0)
        put(x, ring([rng.uniform(1700, 2000), 3300, 5600], [0.005, 0.003, 0.002], [0.8, 0.6, 0.4], 0.05), rng.uniform(0.03, 0.05))
        save(f"Frame/shutter_{i}", edges(put(x, noise(0.04, 600, 4000) * fade(0.04, 0.01) * 0.2, 0.005, 1), 0.0003, 0.05), -27)
    save("Frame/advance", edges(put(clicks(9, 0.32, 0.8, (2600, 4300, 6900), True)[:int(0.32 * SR)] * 0.4, sweep([(0, 900, 0), (0.5, 1500, 1), (1, 900, 0)], 0.7, 0.32) * 0.05, 0), 0.003, 0.05), -30)
    for i in range(2): save(f"Frame/focus_{i}", edges(clicks(3, 0.12, 0.6, (3100, 5200, 8300), False)[:int(0.12 * SR)], 0.002, 0.03), -34)
    for i, (a, b) in enumerate(((500, 1700), (700, 2200))): save(f"Frame/strap_{i}", sweep([(0, a, 0), (0.4, b, 1), (1, a, 0)], 0.8, 0.35), -31)
    # The hook comes out of the jaw: a small wet give and the tick of the barb.
    for i in range(3):
        x = put(silence(0.25), noise(0.04, 800, 4000) * fade(0.04, 0.01) * 0.3, 0)
        save(f"Fishing/unhook_{i}", edges(put(x, ring([rng.uniform(4200, 5600), 8300], [0.003, 0.0015], [1, 0.4], 0.03), rng.uniform(0.02, 0.04), 0.6), 0.001, 0.05),-27)
    # A karabiner snaps into the eye of a piton.
    for i in range(3):
        x = put(silence(0.35), ring([rng.uniform(2900, 3500), 5100, 7700], [0.012, 0.008, 0.004], [1, 0.6, 0.4], 0.3), 0)
        save(f"Climb/clip_{i}", edges(put(x, ring([rng.uniform(1900, 2300), 4400], [0.02, 0.01], [0.7, 0.4], 0.3), rng.uniform(0.05, 0.08), 0.6), 0.0005, 0.08), -27)
    # A piton torn out: the crack gives, the steel rings, grit runs after it.
    for i in range(2):
        x = put(silence(1.2), noise(0.06, 300, 5000) * fade(0.06, 0.012), 0, 0.8)
        put(x, ring([rng.uniform(1500, 1900), 3700, 6100], [0.25, 0.12, 0.05], [1, 0.5, 0.3], 0.9), 0.01, 0.5)
        save(f"Climb/rip_{i}", edges(put(x, crunch(0.6, 25, 1500, 7000), 0.08, 0.35), 0.0005, 0.2), -21)
    # The rope takes a fall: it comes taut with a groan through the karabiner and thrums.
    for i in range(2):
        t = np.arange(int(0.9 * SR)) / SR
        thrum = np.sin(2 * np.pi * rng.uniform(85, 110) * t) * np.exp(-t / 0.25) * (1 + 0.3 * np.sin(2 * np.pi * 7 * t))
        x = put(silence(1.1), sweep([(0, 300, 0), (0.15, 900, 1), (1, 400, 0)], 0.8, 0.4) * 0.4, 0)
        put(x, creak(0.3, 40, 70, (260, 610, 1100)), 0.02, 0.5)
        save(f"Climb/rope_{i}", edges(put(x, thrum, 0.03, 0.8), 0.003, 0.2), -22)
    # The body against rock: cloth and a dull knock.
    for i in range(3):
        x = put(silence(0.45), noise(0.08, 200, 2500) * fade(0.08, 0.02) * 0.5, 0)
        save(f"Climb/bump_{i}", edges(put(put(x, ring([rng.uniform(90, 130), 240], [0.03, 0.015], [1, 0.4], 0.2), 0, 0.8), sweep([(0, 700, 0), (0.3, 1800, 1), (1, 900, 0)], 0.8, 0.25) * 0.3, 0.01), 0.002, 0.08), -24)
    # A lure that sinks its hook into sunken wood: a dull hollow tock and the timber groaning as the line comes tight.
    for i in range(2):
        x = put(silence(0.8), wood(rng.uniform(1.4, 1.8), 0.5, 0.5), 0)
        save(f"Fishing/snagwood_{i}", edges(put(x, creak(0.35, 30, 55, (190, 420, 800)), 0.07, 0.25), 0.002, 0.15), -24)
    # A wavelet on a pebble beach: the run up and the backwash drawing the small stones after it.
    for i in range(4):
        long = rng.uniform(0.9, 1.3)
        x = noise(long, 300, 2500) * np.sin(np.pi * np.linspace(0, 1, int(long * SR))) ** 2 * 0.25
        x = put(silence(long + 0.3), x, 0)
        put(x, crunch(long * 0.6, 90, 2500, 9000), long * 0.35, 0.7)
        save(f"Water/pebbles_{i}", edges(x, 0.05, 0.2), -27)
    # A wavelet into a hollow of rock: a hollow clop and the gulp of the air it shuts in.
    for i in range(4):
        x = put(silence(0.6), noise(0.08, 300, 2200) * fade(0.08, 0.02) * 0.6, 0)
        put(x, bubble(rng.uniform(140, 260), 0.25, 0.05, 0.35), 0.01, 1)
        save(f"Water/slap_{i}", edges(put(x, bubble(rng.uniform(380, 600), 0.2, 0.02), rng.uniform(0.06, 0.12), 0.4), 0.003, 0.12), -26)
    # A boot on a lying trunk: the dull knock of a log full of wood and the bark giving under the sole.
    for i in range(6):
        x = put(silence(0.4), wood(rng.uniform(2.2, 3), 0.35, 0.35), 0, 0.8)
        save(f"Steps/log_{i}", edges(put(x, crunch(rng.uniform(0.08, 0.14), 14, 900, 5000), 0.005, 0.35), 0.002, 0.06), -23)
    # The lantern burning: a thin, even hiss with the flame's slow flutter in it. Loops: the noise is circular.
    noise(8, 2500, 9000, 2), noise(8, 300, 900), rng.random(8 * SR), rng.random(8 * SR)  # the first lantern's draws and its dither, so that what follows comes out as before; the lantern is made at the end
    # A catfish sucks in the bottom bait: a low gulp, felt in the rod more than heard.
    for i in range(3):
        x = put(silence(0.6), bubble(rng.uniform(70, 110), 0.4, 0.09, 0.5), 0)
        save(f"Fishing/suck_{i}", edges(put(x, noise(0.15, 120, 700) * fade(0.15, 0.05) * 0.3, 0, 1), 0.01, 0.15), -26)
    # A swallow's twitter in passing: a quick run of thin, sweeping chirps.
    for i in range(5):
        x, t = silence(0.9), 0.0
        for k in range(int(rng.integers(4, 9))):
            long = rng.uniform(0.018, 0.045)
            n = np.arange(int(long * SR)) / SR
            f0, f1 = rng.uniform(3200, 4600), rng.uniform(4800, 7000)
            if rng.random() < 0.5: f0, f1 = f1, f0
            chirp = np.sin(2 * np.pi * np.cumsum(np.linspace(f0, f1, len(n))) / SR) * np.sin(np.pi * n / long) ** 2
            put(x, chirp + 0.08 * noise(long, 3000, 8000) * np.sin(np.pi * n / long), t, rng.uniform(0.5, 1))
            t += long + rng.uniform(0.02, 0.07)
        save(f"Ambience/swallow_{i}", edges(x, 0.002, 0.05), -30)
    # The stone anchor: a heavy plunge with the air it drags down, the rope rasping out over the rail, the bottom knocking up the rope,
    # and the rope hauled in hand over hand.
    for i in range(2):
        x = put(silence(1.4), unit(pitched(band(splash(int(rng.choice([1, 5, 7]))), 60, 2500), 0.62)), 0, 0.7)
        put(x, bubble(rng.uniform(70, 100), 0.5, 0.12, 0.6), 0.02, 0.9)
        for k in range(6): put(x, bubble(rng.uniform(250, 600), 0.3, rng.uniform(0.02, 0.05), 0.2), 0.15 + 0.6 * rng.random(), 0.3 * rng.random())
        save(f"Boat/plunge_{i}", edges(x, 0.003, 0.3), -20)
    for i in range(2):
        long = rng.uniform(1.4, 2.2)
        x = creak(long, 60, 35, (330, 760, 1400)) * 0.5
        save(f"Boat/rope_out_{i}", edges(put(x, sweep([(0, 900, 0.2), (0.2, 1600, 1), (1, 900, 0)], 0.9, long) * 0.5, 0), 0.02, 0.3), -27)
    for i in range(2):
        x = put(silence(0.5), ring([rng.uniform(55, 75), 140, 260], [0.08, 0.04, 0.02], [1, 0.5, 0.25], 0.4), 0)
        save(f"Boat/anchor_bottom_{i}", edges(x, 0.004, 0.15), -27)
    for i in range(2):
        x, t = silence(3.2), 0.0
        while t < 2.8:
            put(x, sweep([(0, 700, 0), (0.3, 1500, 1), (1, 800, 0)], 0.8, 0.35) * 0.5, t)
            put(x, creak(0.25, 45, 60, (300, 700, 1300)), t + 0.05, 0.35)
            t += rng.uniform(0.55, 0.8)
        save(f"Boat/rope_in_{i}", edges(x, 0.02, 0.2), -27)
    # Fly line shooting: the coating hisses off the fingers and the line slaps through the rod rings. Loops; the game pitches it by line speed.
    x = clicks(150, 3, 0.7, (2400, 4100, 6600), False) * 0.25 + noise(3, 1500, 7000, 2) * 0.06 * (1 + 0.3 * np.sin(2 * np.pi * 11 * np.arange(3 * SR) / SR))
    save("Fishing/shoot", x, -27, loop=True)
    # A mend: the belly of the line peels off the water with a short tear and is laid down again upstream with a soft flat slap.
    for i in range(3):
        long = rng.uniform(0.18, 0.26)
        x = put(silence(0.8), noise(long, 1300, 7000) * np.linspace(0.2, 1, int(long * SR)) ** 2 * 0.2, 0)
        for _ in range(4): put(x, bubble(rng.uniform(1500, 3200), 0.06, rng.uniform(0.004, 0.008), 0.05), long * rng.random(), 0.3 * rng.random())
        slap = rng.uniform(0.3, 0.4)
        put(x, noise(0.07, 400, 3500) * fade(0.07, 0.015) * 0.5, long + slap)
        save(f"Fishing/mend_{i}", edges(x, 0.01, 0.1), -29)
    # A taut line dragged through the water: a thin zip of the water parting on it. Loops; pitched by speed in the game.
    save("Fishing/cut", noise(3, 2500, 9000, 3) * (1 + 0.4 * noise(3, 8, 30)) + 0.3 * noise(3, 900, 2200, 3), -30, loop=True)
    # A fish's back just under the surface pushing a wake: a soft continual rip and gurgle.
    x = noise(4, 250, 2200, 2) * (0.7 + 0.5 * noise(4, 2, 9))
    for k in range(40): put(x, bubble(rng.uniform(300, 900), 0.2, rng.uniform(0.01, 0.03), 0.12), rng.random() * 4, 0.3 * rng.random(), wrap=True)
    save("Fishing/wake", x, -28, loop=True)
    # A small brass bite bell on a ledger rod's tip: a light ting, and the jangle of it shaken as a fish runs off.
    def ting(k=1.0, seconds=0.7):
        f = np.array([2870, 4630, 6910, 9120]) * k * rng.uniform(0.98, 1.02, 4)
        return ring(f, [0.35, 0.22, 0.12, 0.07], [1, 0.6, 0.35, 0.2], seconds) * fade(seconds, 0.4)
    for i in range(4): save(f"Fishing/bell_{i}", edges(ting(rng.uniform(0.97, 1.03)), 0.0005, 0.1), -30)
    x = silence(3)
    for k in range(40): put(x, ting(rng.uniform(0.96, 1.04), 0.4), rng.random() * 3, rng.uniform(0.2, 1), wrap=True)
    save("Fishing/jangle", x, -29, loop=True)
    # An eel on the line: a heavy, slow head-shake coming up the rod, dull and low.
    for i in range(3):
        x = put(silence(0.7), ring([rng.uniform(55, 70), 118, 240], [0.09, 0.05, 0.02], [1, 0.45, 0.2], 0.6), 0)
        save(f"Fishing/thump_{i}", edges(put(x, ring([rng.uniform(60, 75)], [0.07], [0.6], 0.5), rng.uniform(0.12, 0.2)), 0.008, 0.15), -25)
    # An eel in the hand: slime and a long body sliding through the fingers, wet and squelching.
    for i in range(3):
        long = rng.uniform(0.5, 0.8)
        n = int(long * SR)
        x = noise(long, 180, 1600, 2) * np.sin(np.pi * np.arange(n) / n) * (0.6 + 0.4 * np.sin(2 * np.pi * rng.uniform(6, 9) * np.arange(n) / SR))
        x = put(silence(long + 0.2), x * 0.4, 0)
        for _ in range(6): put(x, bubble(rng.uniform(250, 700), 0.15, rng.uniform(0.01, 0.025), 0.1), long * rng.random(), 0.25 * rng.random())
        save(f"Fishing/slither_{i}", edges(x, 0.02, 0.1), -30)
    # Fly tying: thread running off the bobbin round a hook shank, a soft whirring rasp at the bobbin's turn rate. Loops.
    t = np.arange(3 * SR) / SR
    save("Camp/thread", noise(3, 1500, 6000, 2) * (0.5 + 0.5 * np.sin(2 * np.pi * 4 / 3 * t) ** 2) * 0.5 + 0.15 * noise(3, 400, 1200), -36, loop=True)  # 4 turns in the loop, near the bobbin's 1.43 a second

    # The lantern: 40 s and an unsteady flutter, so one sitting by it all evening never hears it come round.
    flutter = 0.8 + 0.15 * noise(40, 0.2, 1.2, 2) / 3
    save("Camp/lantern", noise(40, 2500, 9000, 2) * flutter + 0.3 * noise(40, 300, 900) * flutter, -36, loop=True)
    # The small sounds of waiting: line flicked against the blank by a gust, the rod creaking in its forked rest, one click of the reel's pawl.
    for i in range(3):
        x = put(silence(0.3), ring([rng.uniform(3600, 4800), 7400], [0.004, 0.002], [1, 0.4], 0.05), 0, 0.6)
        save(f"Fishing/linetick_{i}", edges(put(x, noise(0.08, 2500, 8000) * fade(0.08, 0.02) * 0.15, 0.005), 0.0005, 0.05), -34)
    for i in range(3): save(f"Fishing/restcreak_{i}", edges(creak(rng.uniform(0.2, 0.35), rng.uniform(25, 40), rng.uniform(45, 70), (380, 860, 1500)), 0.01, 0.08), -33)
    for i in range(3): save(f"Fishing/pawl_{i}", edges(put(silence(0.2), ring(np.array([2100, 3900, 6300]) * rng.uniform(0.97, 1.03), [0.004, 0.0025, 0.0015], [1, 0.8, 0.7], 0.04), 0), 0.0002, 0.03), -34)

    # Stones rolled against each other under fast water: a dull click with the water's weight on it, and a small knock of the second stone.
    for i in range(4):
        x = put(silence(0.35), ring([rng.uniform(650, 1100), rng.uniform(1700, 2300), 3400], [0.006, 0.004, 0.002], [1, 0.6, 0.3], 0.1), 0)
        put(x, ring([rng.uniform(550, 900), 1800], [0.005, 0.003], [0.6, 0.3], 0.1), rng.uniform(0.04, 0.09), 0.6)
        save(f"Stream/clack_{i}", edges(band(x, 150, 2600), 0.001, 0.06), -30)

    # A common raven (NPS, Grand Teton, public domain) for the ravens over the tarn: its single croaks.
    nps = os.path.join(ROOT, "Sources/nps/")  # downloaded once, not in git
    os.makedirs(nps, exist_ok=True)
    raven = nps + "raven.mp3"
    if not os.path.exists(raven):
        urllib.request.urlretrieve("https://www.nps.gov/nps-audiovideo/legacy/mp3/nri/avElement/nri-CommonRavenGRTE.mp3", raven + ".part")
        os.rename(raven + ".part", raven)
    calls("Ambience/raven", raven, 5, 300, 3500, -22, above=12, join=0.35, least=0.15, most=2.5)

    # A bee going past on a warm day (NPS, Yosemite, public domain): its buzzes, each one pass.
    bee = nps + "bee.mp3"
    if not os.path.exists(bee):
        urllib.request.urlretrieve("https://www.nps.gov/nps-audiovideo/legacy/mp3/nri/avElement/nri-BeeYOSE.mp3", bee + ".part")
        os.rename(bee + ".part", bee)
    save("Ambience/bee_0", edges(denoise(band(load(bee), 120, 6000)), 0.15, 0.4), -27)  # one pass of 2.8 s; the game varies its pitch

    # A woodpecker drumming on a dead branch far off in the wood: a burst of knocks that speeds up a little and fades, the wood ringing hollow.
    for i in range(3):
        count, rate = int(rng.integers(14, 24)), rng.uniform(16, 22)
        x, t = silence(2.2), 0.0
        branch = rng.uniform(0.6, 0.9)
        for k in range(count):
            put(x, wood(branch, 0.12, 0.4), t, (1 - 0.5 * k / count) * rng.uniform(0.85, 1))
            t += 1 / (rate * (1 + 0.15 * k / count))
        save(f"Ambience/drum_{i}", edges(band(x, 250, 3000), 0.002, 0.3), -26)

    # A small songbird near by: a thin contact call (one or two "tsip"), and the hard scolding run it gives as it is put up.
    def tsip(f0, f1, long):
        n = np.arange(int(long * SR)) / SR
        return np.sin(2 * np.pi * np.cumsum(np.linspace(f0, f1, len(n))) / SR) * np.sin(np.pi * n / long) ** 1.5
    for i in range(6):
        x = put(silence(0.4), tsip(rng.uniform(6500, 8000), rng.uniform(4800, 5800), rng.uniform(0.04, 0.07)), 0.01)
        if i % 2: put(x, tsip(rng.uniform(6500, 8000), rng.uniform(4800, 5800), rng.uniform(0.04, 0.07)), rng.uniform(0.12, 0.2), 0.8)
        save(f"Ambience/chip_{i}", edges(x, 0.002, 0.05), -30)
    for i in range(3):
        x, t = silence(0.9), 0.0
        for k in range(int(rng.integers(4, 7))):
            put(x, tsip(rng.uniform(4200, 5200), rng.uniform(2600, 3400), 0.035) + 0.2 * noise(0.035, 3000, 9000) * np.hanning(int(0.035 * SR)), t, rng.uniform(0.7, 1))
            t += rng.uniform(0.07, 0.1)
        save(f"Ambience/alarm_{i}", edges(x, 0.002, 0.08), -27)

    # Grasshoppers in sunny grass: a few singers, each a phrase of rasping pulses (the leg drawn over the wing) a second or three long, with rests.
    x = silence(40)
    for who in range(5):
        rate, centre = rng.uniform(22, 40), rng.uniform(5500, 8500)
        t = rng.uniform(0, 6)
        while t < 40:
            long = rng.uniform(0.8, 3)
            for k in range(int(long * rate)):
                pulse = noise(0.012, centre * 0.8, centre * 1.25, 3) * np.hanning(int(0.012 * SR))
                put(x, pulse, t + k / rate, (0.3 + 0.7 * np.sin(np.pi * k / (long * rate))) * (0.5 + 0.5 * who / 5), wrap=True)
            t += long + rng.uniform(2, 9)
    save("Ambience/grasshoppers", x, -34, loop=True)

    # A big raindrop on still water: a tiny smack and the bright plink of the bubble it traps.
    for i in range(6):
        x = put(silence(0.25), noise(0.01, 1500, 8000) * fade(0.01, 0.002) * 0.4, 0)
        save(f"Rain/plink_{i}", edges(put(x, bubble(rng.uniform(1300, 2600), 0.3, rng.uniform(0.006, 0.012), 0.15), 0.004, 0.8), 0.0005, 0.04), -27)

    # Four more of each wavelet, made the same way: they come every few seconds at the waterline and under a boat at rest.
    for i in range(4, 8):
        long = rng.uniform(0.9, 1.3)
        x = noise(long, 300, 2500) * np.sin(np.pi * np.linspace(0, 1, int(long * SR))) ** 2 * 0.25
        x = put(silence(long + 0.3), x, 0)
        put(x, crunch(long * 0.6, 90, 2500, 9000), long * 0.35, 0.7)
        save(f"Water/pebbles_{i}", edges(x, 0.05, 0.2), -27)
    for i in range(4, 8):
        x = put(silence(0.6), noise(0.08, 300, 2200) * fade(0.08, 0.02) * 0.6, 0)
        put(x, bubble(rng.uniform(140, 260), 0.25, 0.05, 0.35), 0.01, 1)
        save(f"Water/slap_{i}", edges(put(x, bubble(rng.uniform(380, 600), 0.2, 0.02), rng.uniform(0.06, 0.12), 0.4), 0.003, 0.12), -26)

    # A ptarmigan croaking on the stony slopes round the tarn at dawn and dusk (NPS, Denali, public domain).
    ptarmigan = nps + "ptarmigan.mp3"
    if not os.path.exists(ptarmigan):
        urllib.request.urlretrieve("https://www.nps.gov/nps-audiovideo/legacy/mp3/nri/avElement/nri-PtarmaginDENA.mp3", ptarmigan + ".part")
        os.rename(ptarmigan + ".part", ptarmigan)
    for i, (a, b) in enumerate(((0.5, 1.6), (1.8, 5.2))):  # a short croak, and the long rattling call
        save(f"Ambience/ptarmigan_{i}", edges(denoise(band(load(ptarmigan, a, b), 250, 4000)), 0.05, 0.3), -24)

    # The landing net: the hoop slipping into the water low and soft; water pouring out through the mesh as it comes up; the pole set down on stones.
    for i in range(3):
        long = rng.uniform(0.45, 0.65)
        x = put(silence(long + 0.3), sweep([(0, 250, 0), (0.3, 700, 1), (1, 350, 0)], 0.8, long) * 0.6, 0)
        for _ in range(5): put(x, bubble(rng.uniform(250, 600), 0.2, rng.uniform(0.02, 0.04), 0.15), long * (0.3 + 0.6 * rng.random()), 0.25 * rng.random())
        save(f"Fishing/netin_{i}", edges(x, 0.03, 0.12), -29)
    for i in range(3):
        long = rng.uniform(1.0, 1.4)
        n = int(long * SR)
        x = noise(long, 500, 5000, 2) * np.linspace(1, 0.1, n) ** 1.5 * 0.5
        x = put(silence(long + 0.4), x, 0)
        for _ in range(40): put(x, bubble(rng.uniform(700, 2400), 0.2, rng.uniform(0.004, 0.012), 0.06), long * rng.random() ** 1.6, 0.3 * rng.random())
        save(f"Fishing/netpour_{i}", edges(x, 0.01, 0.2), -25)
    for i in range(3):
        x = put(silence(0.3), ring([rng.uniform(1600, 2200), 3700, 5900], [0.006, 0.004, 0.002], [1, 0.5, 0.3], 0.08), 0, 0.5)
        save(f"Fishing/netpole_{i}", edges(put(x, ring([rng.uniform(140, 200)], [0.015], [1], 0.1), 0, 0.5), 0.0005, 0.06), -31)


def bail():
    """The spinning reel's bail snapping shut as the handle is first turned: the spring's flick of the wire over, then its knock on the stop
    a fiftieth of a second later, bright steel. A group of its own, so that the others are not made anew."""
    for i in range(3):
        x = put(silence(0.18), ring(np.array([3300, 5200, 7900]) * rng.uniform(0.96, 1.04), [0.006, 0.004, 0.002], [0.7, 0.5, 0.35], 0.06), 0)
        put(x, noise(0.004, 3000, 12000) * 0.6, 0)
        late = rng.uniform(0.016, 0.026)
        put(x, ring(np.array([2200, 4400, 6800]) * rng.uniform(0.96, 1.04), [0.009, 0.005, 0.003], [1, 0.6, 0.4], 0.08), late)
        put(x, noise(0.003, 2000, 10000) * 0.8, late)
        save(f"Fishing/bail_{i}", edges(x, 0.0002, 0.04), -30)


for group in (beds, wildlife, voices, walking, fishing, camp, paper, music, rain, stream, boat, spring, tackle, rises, edges_of_water, weather, stone, kinds, bail):
    if not ONLY or group.__name__ in ONLY:
        print(group.__name__)
        rng = np.random.default_rng(5)  # the same files whether one group is made or all
        group()
print(f"\n{'file':34} {'s':>6} {'LUFS':>6} {'peak':>6} {'MB':>6}")
for n, s, l, p, m, j in table: print(f"{n:34} {s:6.2f} {l:6.1f} {p:6.1f} {m:6.2f}  {j}")
print(f"AUDIO MADE {len(table)} files, {sum(t[4] for t in table):.0f} MB")
