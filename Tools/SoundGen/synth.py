"""Impocalypse sound effects, synthesised from scratch.

    python synth.py            writes every effect into Assets/Resources/Sfx/
    python synth.py pick build only those two

Pure Python, no dependencies. Every effect is built from a few layers:

  - GRAINS: thousands of tiny noise specks - sand, paper fibre, rubble, crackle;
  - RESONATORS: a noise strike rung through a few decaying modes - bone, wood,
    stone, iron;
  - SWEEPS: noise through a moving filter - air, fire, a slide.

There are no plain oscillators in the recipes: the first version used them and
sounded like a synth, not like a hell full of parchment and stone.

Rules that keep them pleasant to hear a hundred times in a game:
  - short (most under 200 ms), with a fade at both ends so nothing clicks;
  - mild soft-clipping instead of hard limiting, for warmth;
  - every file normalised to the same peak, so the game sets loudness per effect.

To change a sound: edit its recipe below, re-run, then reimport in Unity (it does
so by itself when the Editor regains focus).
"""
import math
import os
import random
import struct
import sys
import wave

RATE = 44100
OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..", "Assets", "Resources", "Sfx")
TAU = 2 * math.pi


# ---------------------------------------------------------------- building blocks

def n(seconds):
    return max(1, int(seconds * RATE))


def silence(seconds):
    return [0.0] * n(seconds)


def mix(*layers):
    length = max(len(layer) for layer in layers)
    out = [0.0] * length
    for layer in layers:
        for i, v in enumerate(layer):
            out[i] += v
    return out


def offset(layer, seconds):
    return silence(seconds) + layer


def gain(layer, g):
    return [v * g for v in layer]


def env(length, attack, decay, curve=3.0):
    """Fast attack, exponential-ish decay. Times in seconds, length in samples."""
    a, out = n(attack), []
    for i in range(length):
        t = i / RATE
        if i < a:
            out.append(i / a)
        else:
            out.append(math.exp(-curve * (t - attack) / max(decay, 1e-4)))
    return out


def tone(seconds, f0, f1=None, shape="sine", glide=0.06, attack=0.003, decay=None, curve=3.0, phase=0.0):
    """A pitched tone that slides from f0 to f1 over `glide` seconds (exponentially)."""
    f1 = f0 if f1 is None else f1
    length = n(seconds)
    e = env(length, attack, decay if decay is not None else seconds, curve)
    out, ph = [], phase
    for i in range(length):
        t = i / RATE
        k = min(1.0, t / glide) if glide > 0 else 1.0
        f = f0 * (f1 / f0) ** k
        ph += TAU * f / RATE
        if shape == "sine":
            v = math.sin(ph)
        elif shape == "tri":
            v = 2 / math.pi * math.asin(math.sin(ph))
        elif shape == "square":   # band-limited-ish: first three odd harmonics
            v = (math.sin(ph) + math.sin(3 * ph) / 3 + math.sin(5 * ph) / 5) * 0.85
        elif shape == "saw":
            v = sum(math.sin(h * ph) / h for h in range(1, 6)) * 0.6
        else:
            v = math.sin(ph)
        out.append(v * e[i])
    return out


def noise(seconds, attack=0.001, decay=None, curve=4.0, seed=1):
    rng = random.Random(seed)
    length = n(seconds)
    e = env(length, attack, decay if decay is not None else seconds, curve)
    return [rng.uniform(-1, 1) * e[i] for i in range(length)]


def biquad(layer, kind, freq, q=0.707):
    """RBJ cookbook filter: 'lp', 'hp' or 'bp'."""
    w = TAU * freq / RATE
    cw, sw = math.cos(w), math.sin(w)
    alpha = sw / (2 * q)
    if kind == "lp":
        b0, b1, b2 = (1 - cw) / 2, 1 - cw, (1 - cw) / 2
    elif kind == "hp":
        b0, b1, b2 = (1 + cw) / 2, -(1 + cw), (1 + cw) / 2
    else:  # band-pass, constant peak gain
        b0, b1, b2 = alpha, 0.0, -alpha
    a0, a1, a2 = 1 + alpha, -2 * cw, 1 - alpha
    b0, b1, b2, a1, a2 = b0 / a0, b1 / a0, b2 / a0, a1 / a0, a2 / a0
    out, x1, x2, y1, y2 = [], 0.0, 0.0, 0.0, 0.0
    for x in layer:
        y = b0 * x + b1 * x1 + b2 * x2 - a1 * y1 - a2 * y2
        out.append(y)
        x2, x1, y2, y1 = x1, x, y1, y
    return out


def bell(seconds, f, decay, partials=((1.0, 1.0), (2.76, 0.45), (5.40, 0.22), (8.93, 0.1)), seed=0):
    """Inharmonic partials, each decaying faster the higher it is: a struck bell."""
    layers = []
    for ratio, amp in partials:
        layers.append(gain(tone(seconds, f * ratio, attack=0.002, decay=decay / ratio ** 0.5), amp))
    return mix(*layers)


def soft_clip(layer, drive=1.4):
    t = math.tanh(drive)
    return [math.tanh(v * drive) / t for v in layer]


def finish(layer, peak=0.89, fade_in=0.0015, fade_out=0.012):
    layer = soft_clip(layer)
    m = max(1e-9, max(abs(v) for v in layer))
    layer = [v * peak / m for v in layer]
    fi, fo = n(fade_in), n(fade_out)
    for i in range(min(fi, len(layer))):
        layer[i] *= i / fi
    for i in range(min(fo, len(layer))):
        layer[-1 - i] *= i / fo
    return layer


def save(name, layer):
    os.makedirs(OUT, exist_ok=True)
    path = os.path.join(OUT, name + ".wav")
    with wave.open(path, "wb") as w:
        w.setnchannels(1)
        w.setsampwidth(2)
        w.setframerate(RATE)
        w.writeframes(b"".join(struct.pack("<h", int(max(-1, min(1, v)) * 32767)) for v in layer))
    return path, len(layer) / RATE


# ---------------------------------------------------------------- textures
# Version 2 (2026-11-21): "too synth-like". Pitched oscillators are gone from the
# recipes. Everything is built from things that behave like physical sound:
#   grains     - thousands of tiny noise specks: sand, paper fibre, rubble, crackle
#   resonate   - a noise strike rung through a few decaying modes: bone, wood,
#                stone, iron; the modes are what make it sound like an object
#   sweep      - noise through a moving filter: air, fire, a slide


def grains(seconds, rate, band=(2500, 1.0), glen=(0.0006, 0.0025), shape=None, amp=(0.25, 1.0), seed=1):
    """Poisson-scattered noise grains. `rate` is grains per second at full density;
    `shape(t)` (t from 0 to 1) scales the density over time."""
    rng = random.Random(seed)
    length = n(seconds)
    out = [0.0] * length
    t = 0.0
    while t < seconds:
        density = rate * (shape(t / seconds) if shape else 1.0)
        t += rng.expovariate(max(density, 1.0))
        if t >= seconds:
            break
        g = n(rng.uniform(*glen))
        a = rng.uniform(*amp)
        start = n(t)
        for i in range(g):
            if start + i >= length:
                break
            w = 0.5 - 0.5 * math.cos(TAU * i / g)   # hann window
            out[start + i] += rng.uniform(-1, 1) * w * a
    if band:
        out = biquad(out, "bp", band[0], band[1])
    return out


def resonate(seconds, modes, strike=0.004, strike_band=None, seed=2):
    """A struck object: each mode is (freq, decay seconds, amplitude). The modes
    decay exponentially from a random phase, and a short noise strike sits on top."""
    rng = random.Random(seed)
    length = n(seconds)
    out = [0.0] * length
    for freq, decay, amp in modes:
        ph = rng.uniform(0, TAU)
        w = TAU * freq / RATE
        for i in range(length):
            out[i] += math.sin(ph + w * i) * amp * math.exp(-i / RATE / decay)
    if strike > 0:
        s = noise(strike, attack=0.0003, decay=strike * 0.5, seed=seed + 100)
        if strike_band:
            s = biquad(s, "bp", strike_band[0], strike_band[1])
        out = mix(out, gain(s, 0.6))
    # a sub-millisecond attack so the modes do not start with a click
    a = n(0.0008)
    for i in range(min(a, length)):
        out[i] *= i / a
    return out


def sweep(layer, f0, f1, q=0.9, curve=1.0):
    """Band-pass whose centre glides from f0 to f1 while keeping filter state."""
    out, x1, x2, y1, y2 = [], 0.0, 0.0, 0.0, 0.0
    length = len(layer)
    b0 = b1 = b2 = a1 = a2 = 0.0
    for i, x in enumerate(layer):
        if i % 32 == 0:
            k = (i / max(1, length - 1)) ** curve
            f = f0 * (f1 / f0) ** k
            w = TAU * f / RATE
            cw, sw = math.cos(w), math.sin(w)
            alpha = sw / (2 * q)
            a0 = 1 + alpha
            b0, b1, b2 = alpha / a0, 0.0, -alpha / a0
            a1, a2 = -2 * cw / a0, (1 - alpha) / a0
        y = b0 * x + b1 * x1 + b2 * x2 - a1 * y1 - a2 * y2
        out.append(y)
        x2, x1, y2, y1 = x1, x, y1, y
    return out


def thud(seconds, cutoff, decay, seed):
    """Low, soft impact: lowpassed noise, the 'body' of something heavy landing."""
    return biquad(biquad(noise(seconds, attack=0.002, decay=decay, seed=seed), "lp", cutoff), "lp", cutoff)


def bump(t):          # density rising then falling
    return math.sin(math.pi * t) ** 0.8


def fade(t):          # density falling away
    return (1 - t) ** 1.6


# ---------------------------------------------------------------- recipes
# Each returns a list of samples. Comments say what the sound is FOR.

def click():         # any UI button: a dry bone tap
    return resonate(0.06, [(1750, 0.010, 1.0), (2980, 0.007, 0.5), (4600, 0.004, 0.3)],
                    strike=0.003, strike_band=(4000, 1.2), seed=21)


def hover():         # a card under the pointer: parchment sliding over sand
    sand = grains(0.13, 2600, band=(3800, 0.7), glen=(0.0004, 0.0016), shape=bump, amp=(0.15, 1.0), seed=22)
    fibre = grains(0.13, 500, band=(1800, 1.1), glen=(0.001, 0.004), shape=bump, amp=(0.2, 0.7), seed=23)
    hush = gain(biquad(biquad(noise(0.13, attack=0.035, decay=0.07, seed=24), "lp", 5500), "hp", 900), 0.35)
    return mix(sand, gain(fibre, 0.6), hush)


def pick():          # a card picked: the parchment flicks up, snaps, and is laid down
    crinkle = grains(0.05, 1600, band=(2600, 1.0), glen=(0.0008, 0.003), shape=fade, seed=25)
    snap = gain(biquad(noise(0.008, attack=0.0003, decay=0.003, seed=26), "bp", 3200, 1.4), 1.6)
    lay = offset(mix(thud(0.07, 320, 0.025, 27), gain(resonate(0.06, [(210, 0.025, 1.0)], strike=0, seed=28), 0.35)), 0.035)
    return mix(crinkle, snap, gain(lay, 0.8))


def unpick():        # a card released: the parchment slides back
    slide = grains(0.12, 1800, band=(2900, 0.8), glen=(0.0006, 0.002), shape=fade, amp=(0.2, 0.9), seed=29)
    hush = gain(sweep(noise(0.12, attack=0.01, decay=0.08, seed=30), 3500, 1500, q=0.8), 0.6)
    return mix(slide, hush)


def deny():          # refused (quota full): a dull knock on old wood, and grit falling
    knock = resonate(0.13, [(230, 0.05, 1.0), (590, 0.03, 0.55), (1120, 0.016, 0.3)],
                     strike=0.005, strike_band=(900, 1.0), seed=31)
    grit = offset(grains(0.08, 900, band=(1800, 0.9), shape=fade, amp=(0.1, 0.5), seed=32), 0.02)
    return mix(knock, gain(grit, 0.5))


def imp_land():      # an imp lands: a soft dusty thump, then sand settling
    body = thud(0.09, 260, 0.035, 33)
    low = gain(resonate(0.1, [(85, 0.05, 1.0), (140, 0.03, 0.4)], strike=0, seed=34), 0.6)
    sand = offset(grains(0.16, 1400, band=(2600, 0.8), shape=fade, amp=(0.1, 0.7), seed=35), 0.015)
    return mix(body, low, gain(sand, 0.45))


def build():         # a building placed: heavy stone set down, a clack, rubble and a pebble
    weight = mix(thud(0.14, 190, 0.06, 36), gain(resonate(0.15, [(68, 0.08, 1.0), (104, 0.05, 0.5)], strike=0, seed=37), 0.7))
    clack = resonate(0.07, [(880, 0.028, 1.0), (1430, 0.018, 0.6), (2290, 0.01, 0.4)],
                     strike=0.004, strike_band=(1800, 1.0), seed=38)
    rubble = offset(grains(0.3, 1100, band=(2200, 0.7), glen=(0.001, 0.004), shape=fade, amp=(0.1, 0.8), seed=39), 0.02)
    pebble = offset(resonate(0.04, [(3300, 0.008, 1.0), (5100, 0.005, 0.4)], strike=0.002, seed=40), 0.24)
    return mix(weight, gain(clack, 0.7), gain(rubble, 0.5), gain(pebble, 0.25))


def timer_tick():    # last seconds of a timer: an ember popping
    pop = resonate(0.04, [(2300, 0.006, 1.0), (3700, 0.004, 0.4)], strike=0.002, strike_band=(3000, 1.0), seed=41)
    sizzle = grains(0.035, 1500, band=(5000, 0.8), shape=fade, amp=(0.05, 0.4), seed=42)
    return mix(pop, gain(sizzle, 0.4))


def timer_last():    # the final second: a deep double heartbeat
    def beat(seed, g):
        return gain(mix(thud(0.16, 140, 0.05, seed), resonate(0.18, [(55, 0.07, 1.0), (82, 0.045, 0.35)], strike=0, seed=seed + 1)), g)
    return mix(beat(43, 1.0), offset(beat(45, 0.7), 0.2))


def score_tick():    # a point counting up (played with rising pitch by the game): a bone clink
    return resonate(0.06, [(2550, 0.018, 1.0), (4050, 0.011, 0.45), (6100, 0.006, 0.2)],
                    strike=0.002, strike_band=(5000, 1.2), seed=47)


def domain():        # a domain lit during the scoring reveal: a small struck iron bell
    return resonate(0.9, [(660, 0.45, 1.0), (663, 0.45, 0.6), (1612, 0.3, 0.5), (2390, 0.22, 0.35),
                          (3170, 0.16, 0.22), (4300, 0.1, 0.12)], strike=0.006, strike_band=(3500, 0.8), seed=48)


def total():         # a player's round total: a larger, darker bell over a low thud
    bell_ = resonate(1.3, [(330, 0.8, 1.0), (331.6, 0.8, 0.65), (818, 0.55, 0.5), (1292, 0.4, 0.33),
                           (1975, 0.28, 0.2), (2760, 0.18, 0.1)], strike=0.008, strike_band=(2500, 0.8), seed=49)
    return mix(bell_, gain(thud(0.2, 150, 0.08, 50), 0.6))


def phase():         # a new phase begins: a rush of fire with crackles and a low rumble
    rush = sweep(noise(0.7, attack=0.22, decay=0.3, curve=3.5, seed=51), 300, 2600, q=0.7, curve=0.6)
    crackle = grains(0.7, 60, band=None, glen=(0.002, 0.007), shape=bump, amp=(0.4, 1.0), seed=52)
    crackle = biquad(crackle, "hp", 1200)
    rumble = gain(thud(0.7, 110, 0.3, 53), 0.8)
    return mix(gain(rush, 1.2), gain(crackle, 0.5), rumble)


def focus():         # the board dims around a selection: a low breath of air
    return gain(sweep(noise(0.24, attack=0.04, decay=0.12, seed=54), 1300, 320, q=0.8), 1.2)


def unfocus():       # the board comes back: the breath, rising and lighter
    return sweep(noise(0.16, attack=0.02, decay=0.09, seed=55), 380, 1400, q=0.8)


RECIPES = {
    "click": click, "hover": hover, "pick": pick, "unpick": unpick, "deny": deny,
    "imp_land": imp_land, "build": build, "timer_tick": timer_tick, "timer_last": timer_last,
    "score_tick": score_tick, "domain": domain, "total": total, "phase": phase,
    "focus": focus, "unfocus": unfocus,
}


if __name__ == "__main__":
    names = sys.argv[1:] or list(RECIPES)
    for name in names:
        path, seconds = save(name, finish(RECIPES[name]()))
        print(f"{name:11s} {seconds * 1000:5.0f} ms  {os.path.relpath(path)}")
