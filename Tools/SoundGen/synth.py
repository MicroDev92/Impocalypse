"""Impocalypse sound effects, synthesised from scratch.

    python synth.py            writes every effect into Assets/Resources/Sfx/
    python synth.py pick build only those two

Pure Python, no dependencies. Every effect is built from a few layers:

  - a TRANSIENT: a very short burst of filtered noise or a high click that gives
    the attack its "crisp" edge;
  - a BODY: a pitched tone with a fast pitch drop or rise, which is what makes a
    sound feel like an object rather than a beep;
  - sometimes a TAIL: a ring or a puff that decays quickly.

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
MIN_SECONDS = 0.2   # every file is at least this long; see finish()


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
    # Pad with silence to a minimum length. Web builds re-encode every clip to AAC,
    # whose encoder adds ~2112 samples (~48 ms) of priming; a clip shorter than that
    # encodes to a file with no real audio frames, which iOS Safari refuses to decode
    # ("EncodingError: Decoding failed") - and that error stops the whole game. The
    # 30 ms hover crashed the first card tap on an iPhone (2026-11-22). Trailing
    # silence changes nothing audible.
    minimum = n(MIN_SECONDS)
    if len(layer) < minimum:
        layer = layer + [0.0] * (minimum - len(layer))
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


# ---------------------------------------------------------------- recipes
# Each returns a list of samples. Comments say what the sound is FOR.

def click():         # any UI button: tight and tiny
    return mix(biquad(noise(0.012, decay=0.006, seed=3), "hp", 3000),
               gain(tone(0.05, 1400, 900, "sine", glide=0.02, decay=0.03), 0.6))


def hover():         # card under the pointer: barely there
    return gain(tone(0.03, 2400, 2600, "sine", glide=0.01, decay=0.015), 0.5)


def pick():          # card picked: a bright two-step "bip-bip" upwards
    a = tone(0.07, 880, 990, "square", glide=0.02, decay=0.05)
    b = tone(0.12, 1320, 1480, "square", glide=0.02, decay=0.09)
    edge = biquad(noise(0.01, decay=0.004, seed=5), "hp", 4000)
    return biquad(mix(edge, a, offset(b, 0.055)), "lp", 6000)


def unpick():        # card released: the same, downwards and softer
    a = tone(0.07, 1320, 1250, "square", glide=0.02, decay=0.05)
    b = tone(0.10, 880, 820, "square", glide=0.02, decay=0.08)
    return gain(biquad(mix(a, offset(b, 0.05)), "lp", 4500), 0.8)


def deny():          # refused (quota full): a short rubbery "bonk"
    body = tone(0.16, 220, 150, "tri", glide=0.08, decay=0.12)
    buzz = gain(tone(0.12, 110, 90, "saw", glide=0.08, decay=0.07), 0.25)
    return biquad(mix(body, buzz), "lp", 2500)


def imp_land():      # an imp lands on its tile: soft "pomf" with a tiny boing
    thump = tone(0.16, 160, 55, "sine", glide=0.09, decay=0.12)
    puff = gain(biquad(noise(0.12, decay=0.07, seed=7), "lp", 900), 0.5)
    boing = gain(tone(0.14, 520, 380, "sine", glide=0.03, decay=0.1), 0.18)
    return mix(thump, puff, offset(boing, 0.01))


def build():         # a building placed: chunky thunk plus a wooden clack
    punch = tone(0.18, 120, 50, "sine", glide=0.07, decay=0.12)
    crunch = gain(biquad(noise(0.08, decay=0.04, seed=11), "bp", 1400, q=1.2), 1.1)
    knock = gain(bell(0.12, 620, 0.05, partials=((1.0, 1.0), (2.1, 0.4))), 0.4)
    pebble = gain(biquad(noise(0.03, decay=0.012, seed=12), "hp", 3500), 0.35)
    return mix(punch, crunch, offset(knock, 0.01), offset(pebble, 0.14))


def timer_tick():    # last seconds of a timer: dry clock tick
    return mix(gain(biquad(noise(0.02, decay=0.006, seed=13), "bp", 2200, q=3), 1.6),
               gain(tone(0.04, 1800, 1700, "sine", decay=0.015), 0.4))


def timer_last():    # the final second: lower and more urgent
    return mix(gain(biquad(noise(0.03, decay=0.01, seed=14), "bp", 1300, q=2.5), 1.4),
               tone(0.12, 660, 640, "square", decay=0.08), offset(gain(tone(0.1, 660, 640, "square", decay=0.07), 0.6), 0.12))


def score_tick():    # a point counting up (played with rising pitch by the game)
    return mix(tone(0.05, 1600, 2100, "square", glide=0.015, decay=0.03),
               gain(biquad(noise(0.006, decay=0.003, seed=15), "hp", 5000), 0.5))


def domain():        # a domain lit during the scoring reveal: a clean bell
    return mix(bell(0.6, 988, 0.35), gain(biquad(noise(0.008, decay=0.004, seed=16), "hp", 5000), 0.4))


def total():         # a player's round total: rising four-note chime
    notes = [784, 988, 1175, 1568]
    layers = [offset(bell(0.5, f, 0.28 if i < 3 else 0.45), i * 0.07) for i, f in enumerate(notes)]
    return mix(*layers)


def phase():         # a new phase begins: a whoosh into a bright chord stab
    sweep = []
    length = n(0.32)
    base = noise(0.32, attack=0.25, decay=0.08, curve=6, seed=17)
    # band-pass sweep: filter in chunks with a rising centre
    chunk = n(0.02)
    for s in range(0, length, chunk):
        f = 400 + 3000 * (s / length) ** 1.5
        sweep += biquad(base[s:s + chunk], "bp", f, q=1.5)
    stab = mix(*(tone(0.35, f, shape="saw", decay=0.25) for f in (392, 494, 587)))
    return mix(gain(sweep, 0.8), offset(gain(biquad(stab, "lp", 3000), 0.5), 0.24))


def focus():         # the board dims around a selection: a soft low "whmm"
    return mix(gain(tone(0.18, 300, 180, "sine", glide=0.12, decay=0.14), 0.7),
               gain(biquad(noise(0.16, attack=0.03, decay=0.1, seed=18), "lp", 700), 0.5))


def unfocus():       # the board comes back: the same, rising and lighter
    return gain(mix(tone(0.14, 180, 300, "sine", glide=0.1, decay=0.1),
                    gain(biquad(noise(0.12, attack=0.02, decay=0.08, seed=19), "lp", 900), 0.4)), 0.7)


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
