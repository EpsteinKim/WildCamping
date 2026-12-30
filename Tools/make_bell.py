"""The small brass bell at the stem of the trader's boat, two strokes of its clapper: python3 Tools/make_bell.py  (writes Assets/Audio/Boat/bell_0.wav and bell_1.wav)
Partials of a cast bell (hum, prime, tierce, quint, nominal and three above) for a mouth of some 12 cm; the high ones die first. Made here, nothing sampled."""
import math, random, struct, wave
RATE = 48000
for take, (loud, seed) in enumerate(((1.0, 3), (0.8, 8))):
    rnd = random.Random(seed); n = int(RATE * 3.2)
    parts = [(620, .35, 2.6), (1240, .5, 1.9), (1484, .6, 1.5), (1860, .3, 1.1), (2480, 1, .95), (3720, .55, .5), (4990, .35, .28), (6640, .22, .14)]
    parts = [(f * (1 + rnd.uniform(-.002, .002)), a * loud * rnd.uniform(.85, 1.1), d, rnd.uniform(0, 6.28), rnd.uniform(.6, 2.2)) for f, a, d in parts]
    x = []
    for i in range(n):
        t = i / RATE
        # Each partial is a pair a hertz or two apart: no casting is quite round, and the bell sings.
        x.append(sum(a * math.exp(-t / d) * (.7 * math.sin(6.28318 * f * t + p) + .3 * math.sin(6.28318 * (f + b) * t)) for f, a, d, p, b in parts) * min(1, t / .0008) * min(1, (n - i) / 4000) + rnd.gauss(0, .5) * loud * math.exp(-t / .004))
    most = max(map(abs, x))
    with wave.open(f'Assets/Audio/Boat/bell_{take}.wav', 'wb') as w:
        w.setnchannels(1); w.setsampwidth(2); w.setframerate(RATE); w.writeframes(b''.join(struct.pack('<h', int(v / most * .8 * loud * 32000)) for v in x))
print('BELL MADE')
