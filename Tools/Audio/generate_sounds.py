"""
Castle Crash - generator pentru efectele sonore si muzica (SCRUM-25).

Toate sunetele sunt sintetizate (zgomot filtrat, sinusoide, Karplus-Strong pentru
lauta), deci nu exista probleme de licenta. Rulati din radacina proiectului:

    python Tools/Audio/generate_sounds.py

Fisierele .wav sunt suprascrise in Assets/Audio/SFX si Assets/Audio/Music;
fisierele .meta raman neatinse, deci referintele din Unity se pastreaza.
Necesita numpy si scipy.
"""

import os
import wave

import numpy as np
import scipy.signal as sg

SR = 44100
ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
SFX_DIR = os.path.join(ROOT, "Assets", "Audio", "SFX")
MUSIC_DIR = os.path.join(ROOT, "Assets", "Audio", "Music")

rng = np.random.default_rng(8)


# ------------------------------------------------------------------ utilitare

def n_samples(d):
    return int(round(d * SR))


def tvec(d):
    return np.arange(n_samples(d)) / SR


def noise(d):
    return rng.uniform(-1.0, 1.0, n_samples(d))


def _filt(x, btype, freq, order=2):
    nyq = SR / 2
    if isinstance(freq, (list, tuple)):
        wn = [min(f / nyq, 0.99) for f in freq]
    else:
        wn = min(freq / nyq, 0.99)
    sos = sg.butter(order, wn, btype, output="sos")
    return sg.sosfilt(sos, x)


def lp(x, f, order=2):
    return _filt(x, "low", f, order)


def hp(x, f, order=2):
    return _filt(x, "high", f, order)


def bp(x, lo, hi, order=2):
    return _filt(x, "band", [lo, hi], order)


def env(d, decay, attack=0.002):
    t = tvec(d)
    return np.exp(-t / decay) * np.clip(t / max(attack, 1e-5), 0.0, 1.0)


def sine_sweep(f0, f1, d, curve=3.0):
    """Sinusoida cu frecventa care scade exponential de la f0 la f1."""
    t = tvec(d)
    f = f1 + (f0 - f1) * np.exp(-t * curve / max(d, 1e-5))
    return np.sin(2 * np.pi * np.cumsum(f) / SR)


def modes(freqs, decays, amps, d):
    """Suma de moduri (sinusoide care se sting) - lemn, sticla, metal."""
    t = tvec(d)
    out = np.zeros_like(t)
    for f, dec, a in zip(freqs, decays, amps):
        out += a * np.sin(2 * np.pi * f * t + rng.uniform(0, 2 * np.pi)) * np.exp(-t / dec)
    return out


def place(dst, src, start_s):
    i = n_samples(start_s)
    if i >= len(dst):
        return dst
    j = min(len(dst), i + len(src))
    dst[i:j] += src[: j - i]
    return dst


def fade(x, fin=0.002, fout=0.02):
    a, b = n_samples(fin), n_samples(fout)
    if a > 0:
        x[:a] *= np.linspace(0, 1, a)
    if b > 0:
        x[-b:] *= np.linspace(1, 0, b)
    return x


def normalize(x, peak=0.9):
    m = np.max(np.abs(x))
    return x if m < 1e-9 else x * (peak / m)


def save(folder, name, x, peak=0.9):
    os.makedirs(folder, exist_ok=True)
    x = normalize(fade(np.asarray(x, dtype=np.float64)), peak)
    data = (np.clip(x, -1, 1) * 32767).astype("<i2").tobytes()
    path = os.path.join(folder, name + ".wav")
    with wave.open(path, "wb") as w:
        w.setnchannels(1)
        w.setsampwidth(2)
        w.setframerate(SR)
        w.writeframes(data)
    print(f"  {os.path.relpath(path, ROOT)}  ({len(x) / SR:.2f}s)")


# ------------------------------------------------------------------ efecte

def launch():
    d = 0.55
    out = np.zeros(n_samples(d))
    # "thunk" de lemn cand bratul loveste opritorul
    place(out, 0.8 * sine_sweep(140, 55, 0.16) * env(0.16, 0.05), 0.0)
    place(out, 0.25 * bp(noise(0.03), 600, 2500) * env(0.03, 0.008), 0.0)
    # "whoosh": zgomot care trece din grave in acute si inapoi
    w = noise(0.5)
    low, high = bp(w, 250, 900), bp(w, 1100, 3200)
    t = tvec(0.5)
    shape = np.sin(np.pi * np.clip(t / 0.5, 0, 1)) ** 1.5
    mix = np.sin(np.pi * np.clip(t / 0.5, 0, 1))
    whoosh = (low * (1 - mix) + high * mix) * shape
    place(out, 0.9 * whoosh, 0.03)
    return out


def impact_wood(pitch):
    d = 0.3
    body = modes([180 * pitch, 410 * pitch, 770 * pitch, 1240 * pitch],
                 [0.07, 0.05, 0.035, 0.02], [1.0, 0.6, 0.35, 0.2], d)
    tick = bp(noise(d), 900, 3500) * env(d, 0.008)
    return body + 0.5 * tick


def impact_stone(pitch):
    d = 0.4
    thud = sine_sweep(95 * pitch, 48 * pitch, d, 4) * env(d, 0.09)
    rumble = lp(noise(d), 700) * env(d, 0.07)
    clack = bp(noise(d), 1600, 4500) * env(d, 0.012)
    return 1.0 * thud + 0.8 * rumble + 0.45 * clack


def impact_glass(pitch):
    d = 0.7
    ring = modes([2150 * pitch, 3380 * pitch, 5230 * pitch, 6900 * pitch],
                 [0.32, 0.22, 0.14, 0.08], [1.0, 0.7, 0.45, 0.25], d)
    tick = hp(noise(d), 4000) * env(d, 0.004)
    return ring * env(d, 10, attack=0.001) + 0.4 * tick


def impact_metal():
    d = 0.9
    ring = modes([523, 1347, 2214, 3170, 4410], [0.6, 0.45, 0.3, 0.2, 0.12],
                 [1.0, 0.7, 0.5, 0.35, 0.2], d)
    tick = bp(noise(d), 2000, 7000) * env(d, 0.006)
    thud = sine_sweep(160, 80, d, 6) * env(d, 0.05)
    return ring + 0.5 * tick + 0.5 * thud


def enemy_hit():
    """Lovitura "cartoon" pentru soldati: un bonk cu ton care scade."""
    d = 0.3
    bonk = sine_sweep(420, 140, d, 5) * env(d, 0.09, attack=0.003)
    thump = lp(noise(d), 500) * env(d, 0.03)
    return bonk + 0.5 * thump


def enemy_defeat():
    """Soldat / cavaler invins: bonk, un fluierat care coboara si un "puf"."""
    d = 0.9
    out = np.zeros(n_samples(d))
    place(out, enemy_hit(), 0.0)
    t = tvec(0.6)
    f = 1100 * np.exp(-t * 2.2) + 180
    f *= 1 + 0.03 * np.sin(2 * np.pi * 9 * t)
    whistle = np.sin(2 * np.pi * np.cumsum(f) / SR) * env(0.6, 0.35, attack=0.02)
    place(out, 0.45 * whistle, 0.08)
    place(out, 0.4 * bp(noise(0.4), 400, 2500) * env(0.4, 0.12, attack=0.03), 0.05)
    return out


def break_wood():
    d = 0.75
    out = np.zeros(n_samples(d))
    place(out, 0.9 * sine_sweep(120, 50, 0.25, 4) * env(0.25, 0.08), 0.0)
    # trosnituri rapide (aschii)
    for i in range(9):
        start = 0.005 + rng.uniform(0, 0.28) * (i / 9) ** 0.7
        crack = impact_wood(rng.uniform(1.3, 2.2))[: n_samples(0.12)] * env(0.12, 0.03)
        place(out, rng.uniform(0.35, 0.8) * crack, start)
    splinter = bp(noise(d), 1500, 6000) * env(d, 0.15)
    return out + 0.35 * splinter


def break_stone():
    d = 1.0
    out = np.zeros(n_samples(d))
    place(out, impact_stone(0.8), 0.0)
    # bucati care se rostogolesc / se farama
    for i in range(22):
        start = rng.uniform(0.02, 0.75) * (i / 22) ** 0.6
        grain = bp(noise(0.06), 300, rng.uniform(1200, 3000)) * env(0.06, 0.015)
        place(out, rng.uniform(0.2, 0.6) * (1 - start) * grain, start)
    dust = lp(noise(d), 900) * env(d, 0.25)
    return out + 0.4 * dust


def break_glass():
    d = 1.2
    out = np.zeros(n_samples(d))
    crash = hp(noise(0.25), 2500) * env(0.25, 0.06)
    place(out, 1.0 * crash, 0.0)
    place(out, 0.6 * impact_glass(0.9)[: n_samples(0.5)], 0.0)
    # cioburi care cad
    for i in range(30):
        start = rng.uniform(0.01, 0.9) * (i / 30) ** 0.5
        f = rng.uniform(2500, 7500)
        dur = rng.uniform(0.05, 0.18)
        tink = modes([f, f * 1.47], [dur * 0.5, dur * 0.3], [1.0, 0.5], dur)
        place(out, rng.uniform(0.15, 0.5) * (1 - 0.7 * start / 0.9) * tink, start)
    return out


def explosion():
    d = 2.0
    t = tvec(d)
    raw = noise(d)
    # zgomot cu filtrul care se inchide (2.5 kHz -> 150 Hz)
    chunks, out = 40, np.zeros_like(raw)
    seg = len(raw) // chunks
    for i in range(chunks):
        cutoff = 150 + 2400 * np.exp(-i / 7)
        a, b = i * seg, len(raw) if i == chunks - 1 else (i + 1) * seg
        lo = max(0, a - 512)
        out[a:b] = lp(raw[lo:b], cutoff, 2)[a - lo:]
    body = out * env(d, 0.45, attack=0.004)
    sub = sine_sweep(70, 28, d, 3) * env(d, 0.6, attack=0.003)
    crackle = np.zeros_like(t)
    for _ in range(60):
        place(crackle, rng.uniform(0.1, 0.4) * bp(noise(0.01), 1500, 6000) * env(0.01, 0.002),
              rng.uniform(0.05, 1.3))
    mix = 1.2 * body + 1.0 * sub + 0.3 * crackle * np.exp(-t / 0.7)
    return np.tanh(1.6 * mix)


# ------------------------------------------------------------------ instrumente muzicale

def midi_hz(m):
    return 440.0 * 2 ** ((m - 69) / 12)


def pluck(m, d, decay=0.996, bright=0.6):
    """Lauta (Karplus-Strong)."""
    f = midi_hz(m)
    period = max(2, int(round(SR / f)))
    excite = np.zeros(n_samples(d))
    burst = rng.uniform(-1, 1, period)
    burst = lp(burst, 1500 + 5000 * bright, 1)
    excite[:period] = burst
    a = np.zeros(period + 2)
    a[0] = 1.0
    a[period] = -0.5 * decay
    a[period + 1] = -0.5 * decay
    y = sg.lfilter([1.0], a, excite)
    return y * env(d, 10, attack=0.001)


def pulse(m, d, duty=0.25, decay=0.18, attack=0.004):
    t = tvec(d)
    phase = (midi_hz(m) * t) % 1.0
    wave_ = np.where(phase < duty, 1.0, -1.0)
    return lp(wave_, 3500) * env(d, decay, attack)


def square(m, d, decay=0.5, attack=0.004, vibrato=0.0):
    t = tvec(d)
    f = midi_hz(m) * (1 + vibrato * np.sin(2 * np.pi * 5.5 * t) * np.clip(t / 0.3, 0, 1))
    phase = np.cumsum(f) / SR % 1.0
    wave_ = np.where(phase < 0.5, 1.0, -1.0)
    return lp(wave_, 4000) * env(d, decay, attack)


def triangle(m, d, decay=0.4, attack=0.005):
    t = tvec(d)
    phase = (midi_hz(m) * t) % 1.0
    wave_ = 4 * np.abs(phase - 0.5) - 1
    return wave_ * env(d, decay, attack)


def kick(d=0.25):
    return sine_sweep(110, 45, d, 6) * env(d, 0.08)


def hat(d=0.05):
    return hp(noise(d), 6000) * env(d, 0.012)


# ------------------------------------------------------------------ jingle-uri

def victory():
    d = 2.4
    out = np.zeros(n_samples(d))
    seq = [(69, 0.0, 0.14), (74, 0.14, 0.14), (78, 0.28, 0.14), (81, 0.42, 0.42)]
    for m, s, l in seq:
        place(out, 0.5 * square(m, l + 0.1, decay=0.25), s)
        place(out, 0.35 * pluck(m - 12, l + 0.3), s)
    # acordul final (re major)
    for m in (74, 78, 81, 86):
        place(out, 0.28 * square(m, 1.5, decay=0.7, vibrato=0.004), 0.9)
    place(out, 0.5 * triangle(50, 1.5, decay=0.8), 0.9)
    place(out, 0.6 * kick(), 0.9)
    return out


def defeat():
    d = 2.8
    out = np.zeros(n_samples(d))
    seq = [(69, 0.0, 0.38), (68, 0.4, 0.38), (67, 0.8, 0.38)]
    for m, s, l in seq:
        place(out, 0.45 * square(m, l, decay=0.3, attack=0.02), s)
        place(out, 0.4 * triangle(m - 24, l, decay=0.4), s)
    place(out, 0.45 * square(66, 1.6, decay=0.9, attack=0.03, vibrato=0.012), 1.2)
    place(out, 0.4 * triangle(42, 1.6, decay=0.9), 1.2)
    return lp(out, 2500)


# ------------------------------------------------------------------ muzica de fundal

BPM = 112
BEAT = 60.0 / BPM
BAR = 4 * BEAT

# Re minor (cu La major ca dominanta): Dm | C | Bb | A
CHORDS = {
    "Dm": (50, [62, 65, 69]),
    "C": (48, [60, 64, 67]),
    "Bb": (46, [58, 62, 65]),
    "A": (45, [57, 61, 64]),
}
PROGRESSION = ["Dm", "C", "Bb", "A"] * 4

# melodia: (nota midi sau None pentru pauza, durata in batai), cate 4 batai pe masura
PHRASE_A = [
    [(69, 1), (74, 1), (77, 1), (76, 0.5), (74, 0.5)],
    [(76, 1.5), (72, 0.5), (67, 1), (72, 1)],
    [(74, 1), (77, 0.5), (76, 0.5), (74, 1), (70, 1)],
    [(73, 1.5), (76, 0.5), (69, 2)],
]
PHRASE_B = [
    [(77, 0.5), (79, 0.5), (81, 1), (79, 0.5), (77, 0.5), (76, 0.5), (74, 0.5)],
    [(76, 1), (79, 1), (84, 1), (79, 1)],
    [(77, 0.5), (76, 0.5), (74, 1), (77, 1), (74, 0.5), (70, 0.5)],
    [(76, 1), (73, 1), (69, 1), (None, 1)],
]
PHRASE_LOW = [[(m - 12 if m else None, l) for m, l in bar] for bar in PHRASE_A]
PHRASE_END = [
    [(74, 0.5), (76, 0.5), (77, 0.5), (79, 0.5), (81, 1), (86, 1)],
    [(84, 1), (82, 0.5), (81, 0.5), (79, 1), (76, 1)],
    [(77, 1), (74, 1), (70, 1), (74, 1)],
    [(73, 1), (76, 1), (69, 2)],
]
MELODY = PHRASE_A + PHRASE_B + PHRASE_LOW + PHRASE_END


def music_loop():
    total = BAR * len(PROGRESSION)
    n = n_samples(total)
    tail = n_samples(2.0)  # coada notelor de la final se muta la inceput (loop fara cusatura)
    out = np.zeros(n + tail)

    for bar, name in enumerate(PROGRESSION):
        t0 = bar * BAR
        root, chord = CHORDS[name]

        # bas: radacina pe 1 si 3, octava pe "si"-ul lui 4
        place(out, 0.32 * triangle(root, BEAT * 1.6, decay=0.5), t0)
        place(out, 0.28 * triangle(root, BEAT * 1.6, decay=0.5), t0 + 2 * BEAT)
        place(out, 0.18 * triangle(root + 12, BEAT * 0.5, decay=0.15), t0 + 3.5 * BEAT)

        # arpegiu in optimi
        pattern = [0, 1, 2, 1, 0, 1, 2, 1]
        for i, k in enumerate(pattern):
            m = chord[k] + (12 if (bar // 4) % 2 == 1 and i % 4 == 2 else 0)
            place(out, 0.075 * pulse(m, BEAT * 0.6, decay=0.12), t0 + i * BEAT / 2)

        # percutie: toba pe 1 si 3, "tamburina" pe contratimp
        place(out, 0.3 * kick(), t0)
        place(out, 0.22 * kick(), t0 + 2 * BEAT)
        for i in range(4):
            place(out, 0.05 * hat(), t0 + (i + 0.5) * BEAT)
        if bar % 4 == 3:
            place(out, 0.08 * hat(0.12), t0 + 3.75 * BEAT)

        # melodia (lauta)
        s = t0
        for m, beats in MELODY[bar]:
            if m is not None:
                place(out, 0.36 * pluck(m, beats * BEAT + 0.6), s)
            s += beats * BEAT

    out[:tail] += out[n:n + tail]
    return out[:n]


# ------------------------------------------------------------------ main

def main():
    print("SFX:")
    save(SFX_DIR, "Launch", launch())
    save(SFX_DIR, "Impact_Wood_1", impact_wood(1.0))
    save(SFX_DIR, "Impact_Wood_2", impact_wood(1.18))
    save(SFX_DIR, "Impact_Stone_1", impact_stone(1.0))
    save(SFX_DIR, "Impact_Stone_2", impact_stone(1.15))
    save(SFX_DIR, "Impact_Glass_1", impact_glass(1.0))
    save(SFX_DIR, "Impact_Glass_2", impact_glass(1.12))
    save(SFX_DIR, "Impact_Metal", impact_metal())
    save(SFX_DIR, "Enemy_Hit", enemy_hit())
    save(SFX_DIR, "Enemy_Defeat", enemy_defeat())
    save(SFX_DIR, "Break_Wood", break_wood())
    save(SFX_DIR, "Break_Stone", break_stone())
    save(SFX_DIR, "Break_Glass", break_glass())
    save(SFX_DIR, "Explosion", explosion())
    save(SFX_DIR, "Victory", victory())
    save(SFX_DIR, "Defeat", defeat())
    print("Muzica:")
    save(MUSIC_DIR, "Music_Siege", music_loop(), peak=0.7)


if __name__ == "__main__":
    main()
