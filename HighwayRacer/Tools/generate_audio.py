"""
Generates every sound effect and both music tracks for Highway Racer procedurally (100 % original,
no samples, no third-party audio). Run: python generate_audio.py <output_folder>
Requires numpy, scipy, soundfile.
"""
import os, sys
import numpy as np
from scipy import signal
import soundfile as sf

OUT = sys.argv[1] if len(sys.argv) > 1 else "Audio"
os.makedirs(OUT, exist_ok=True)
SR = 44100
rng = np.random.default_rng(1234)

def t_axis(dur): return np.arange(int(SR * dur)) / SR
def noise(n): return rng.uniform(-1, 1, n)
def bp(x, lo, hi, order=2): b, a = signal.butter(order, [lo / (SR / 2), hi / (SR / 2)], 'band'); return signal.lfilter(b, a, x)
def lp(x, f, order=2): b, a = signal.butter(order, f / (SR / 2), 'low'); return signal.lfilter(b, a, x)
def hp(x, f, order=2): b, a = signal.butter(order, f / (SR / 2), 'high'); return signal.lfilter(b, a, x)
def env_exp(n, decay): return np.exp(-np.arange(n) / SR / decay)
def fade(x, fin=0.005, fout=0.02):
    x = x.copy(); a = int(SR * fin); b = int(SR * fout)
    if a > 0: x[:a] *= np.linspace(0, 1, a)
    if b > 0: x[-b:] *= np.linspace(1, 0, b)
    return x
def norm(x, peak=0.89):
    m = np.max(np.abs(x)) or 1.0
    return x / m * peak
def soft(x, drive=1.0): return np.tanh(x * drive) / np.tanh(drive)
def loopify(x, xfade=0.15):
    """Crossfades the tail into the head so the clip loops without a click."""
    n = int(SR * xfade)
    head, body, tail = x[:n], x[n:-n] if n else x, x[-n:]
    w = np.linspace(0, 1, n)
    mixed = tail * (1 - w) + head * w
    return np.concatenate([body, mixed])
def save(name, x, sr=SR):
    path = os.path.join(OUT, name)
    x = x.astype(np.float32)
    if path.endswith('.wav'):
        sf.write(path, x, sr, subtype='PCM_16')
    else:
        # libsndfile's Vorbis encoder can crash on one huge write, so stream it in blocks
        ch = 1 if x.ndim == 1 else x.shape[1]
        with sf.SoundFile(path, 'w', sr, ch, format='OGG', subtype='VORBIS') as f:
            for i in range(0, len(x), 8192):
                f.write(x[i:i + 8192])
    print("wrote", path, f"{len(x)/sr:.2f}s")

# ---------------------------------------------------------------- loops
def engine_loop():
    dur = 1.0; t = t_axis(dur + 0.15); f0 = 60.0
    x = np.zeros_like(t)
    amps = [1.0, 0.7, 0.55, 0.42, 0.3, 0.25, 0.18, 0.14, 0.1, 0.08, 0.06, 0.05]
    for k, a in enumerate(amps, 1):
        x += a * np.sin(2 * np.pi * k * f0 * t + rng.uniform(0, 6.28))
    firing = 0.65 + 0.35 * np.sin(2 * np.pi * f0 * 2 * t) ** 2
    x *= firing
    x += 0.35 * lp(noise(len(t)), 400) * firing
    x = soft(lp(x, 2200) * 0.5, 2.0)
    return norm(loopify(x, 0.15), 0.8)

def drift_loop():
    dur = 1.5; t = t_axis(dur + 0.2)
    vib = 1 + 0.03 * np.sin(2 * np.pi * 6 * t)
    phase = np.cumsum(950 * vib) / SR * 2 * np.pi
    tone = np.sin(phase) * 0.5 + 0.25 * np.sin(2 * phase) + 0.15 * np.sin(3.01 * phase)
    n = bp(noise(len(t)), 1400, 4200, 2) * 1.2
    am = 0.75 + 0.25 * lp(noise(len(t)), 15) * 4
    x = (tone * 0.6 + n) * am
    return norm(loopify(x, 0.2), 0.75)

def nitro_loop():
    t = t_axis(2.2)
    x = bp(noise(len(t)), 1800, 7000) * 0.9 + lp(noise(len(t)), 180) * 1.5
    x += 0.15 * np.sin(2 * np.pi * 55 * t)
    x *= 0.85 + 0.15 * np.sin(2 * np.pi * 9 * t)
    return norm(loopify(x, 0.2), 0.75)

def wind_loop():
    t = t_axis(3.3)
    x = lp(noise(len(t)), 900, 2) * (0.6 + 0.4 * np.sin(2 * np.pi * 0.66 * t) ** 2)
    x += bp(noise(len(t)), 2000, 5000) * 0.08
    return norm(loopify(x, 0.3), 0.7)

def siren_loop():
    T = 2.4; t = t_axis(T)
    f = 1000 + 380 * np.sin(2 * np.pi * t / T - np.pi / 2)
    phase = 2 * np.pi * np.cumsum(f) / SR
    x = np.sin(phase) + 0.35 * np.sin(3 * phase) + 0.18 * np.sin(5 * phase)
    x = soft(x * 0.8, 1.5)
    x = lp(x, 5000)
    # make the end meet the start exactly
    x[-200:] *= np.linspace(1, 0.98, 200)
    return norm(x, 0.7)

# ---------------------------------------------------------------- one-shots
def crash(seed, dur=1.1):
    r = np.random.default_rng(seed); n = int(SR * dur); t = np.arange(n) / SR
    thump = np.sin(2 * np.pi * (70 * np.exp(-t * 6) + 40) * t) * env_exp(n, 0.18) * 1.4
    crunch = bp(r.uniform(-1, 1, n), 300, 4000) * env_exp(n, 0.12) * 1.6
    metal = sum(np.sin(2 * np.pi * f * t + r.uniform(0, 6)) * env_exp(n, d) * a
                for f, d, a in [(r.uniform(400, 600), 0.35, 0.3), (r.uniform(1100, 1400), 0.25, 0.25),
                                (r.uniform(1900, 2300), 0.2, 0.2), (r.uniform(3100, 3500), 0.15, 0.15)])
    debris = np.zeros(n)
    for _ in range(14):
        p = int(r.uniform(0.05, 0.7) * SR); L = int(0.03 * SR)
        if p + L < n: debris[p:p + L] += hp(r.uniform(-1, 1, L), 3000) * np.exp(-np.arange(L) / (0.006 * SR)) * r.uniform(0.2, 0.5)
    x = soft(thump + crunch + metal + debris, 1.8)
    return norm(fade(x, 0.001, 0.1), 0.95)

def scrape():
    n = int(SR * 0.45); t = np.arange(n) / SR
    x = bp(noise(n), 2500, 7000) * (0.6 + 0.4 * (noise(n) > 0.6))
    x += 0.2 * np.sin(2 * np.pi * 2900 * t)
    return norm(fade(x * env_exp(n, 0.25), 0.005, 0.1), 0.7)

def brake():
    n = int(SR * 0.55); t = np.arange(n) / SR
    f = 1250 - 200 * t
    x = np.sin(2 * np.pi * np.cumsum(f) / SR) * 0.4 + bp(noise(n), 1500, 4000) * 0.8
    return norm(fade(x * (1 - t / 0.55) ** 1.5, 0.01, 0.05), 0.6)

def accelerate():
    n = int(SR * 0.7); t = np.arange(n) / SR
    f0 = 55 + 60 * (t / 0.7) ** 0.7
    ph = 2 * np.pi * np.cumsum(f0) / SR
    x = sum(a * np.sin(k * ph) for k, a in enumerate([1, .7, .5, .35, .25, .18, .12], 1))
    x = soft(lp(x, 1800) * 0.6, 2)
    whistle = np.sin(2 * np.pi * np.cumsum(2000 + 2500 * t / 0.7) / SR) * 0.08 * (t / 0.7)
    x = (x + whistle) * np.minimum(1, t / 0.05) * (1 - t / 0.7) ** 0.5
    return norm(fade(x), 0.75)

def tone(freq, dur, shape='sine', decay=0.2, harm=(1.0,)):
    n = int(SR * dur); t = np.arange(n) / SR
    if shape == 'square': w = signal.square(2 * np.pi * freq * t) * 0.5
    elif shape == 'saw': w = signal.sawtooth(2 * np.pi * freq * t) * 0.5
    else: w = sum(a * np.sin(2 * np.pi * freq * (i + 1) * t) for i, a in enumerate(harm))
    return w * env_exp(n, decay)

def place(buf, x, at):
    i = int(at * SR); j = min(len(buf), i + len(x)); buf[i:j] += x[:j - i]; return buf

def pickup_money():
    b = np.zeros(int(SR * 0.6))
    place(b, tone(1318.5, 0.5, harm=(1, .3, .1), decay=0.12), 0)
    place(b, tone(1975.5, 0.5, harm=(1, .3, .1), decay=0.18), 0.07)
    return norm(fade(b), 0.7)

def pickup_health():
    b = np.zeros(int(SR * 0.8))
    for i, f in enumerate([523.25, 659.25, 783.99, 1046.5]):
        place(b, lp(tone(f, 0.4, 'square', 0.12), 3500), i * 0.07)
    return norm(fade(b), 0.7)

def pickup_nitro():
    n = int(SR * 0.7); t = np.arange(n) / SR
    sweep = np.sin(2 * np.pi * np.cumsum(400 + 1800 * (t / 0.7) ** 2) / SR) * 0.4
    whoosh = bp(noise(n), 800, 6000) * np.sin(np.pi * t / 0.7) * 0.8
    return norm(fade((sweep + whoosh) * np.minimum(1, (0.7 - t) / 0.2)), 0.75)

def mult_up():
    b = np.zeros(int(SR * 0.35))
    place(b, lp(tone(880, 0.15, 'square', 0.05), 4000), 0)
    place(b, lp(tone(1318.5, 0.25, 'square', 0.08), 4000), 0.06)
    return norm(fade(b), 0.6)

def mult_down():
    b = np.zeros(int(SR * 0.35))
    place(b, lp(tone(660, 0.15, 'square', 0.05), 3000), 0)
    place(b, lp(tone(440, 0.25, 'square', 0.08), 3000), 0.07)
    return norm(fade(b), 0.45)

def spin_fx():
    n = int(SR * 0.9); t = np.arange(n) / SR
    whoosh = bp(noise(n), 500, 5000) * np.sin(np.pi * np.minimum(1, t / 0.5)) ** 2 * 0.7
    b = whoosh.copy()
    for i, f in enumerate([1046.5, 1318.5, 1568.0, 2093.0]):
        place(b, tone(f, 0.4, harm=(1, .4), decay=0.15) * 0.4, 0.35 + i * 0.05)
    return norm(fade(b), 0.75)

def wanted_fx():
    b = np.zeros(int(SR * 0.9))
    for i in range(3):
        n = int(SR * 0.2); t = np.arange(n) / SR
        f = 900 + 500 * t / 0.2
        x = signal.square(2 * np.pi * np.cumsum(f) / SR) * 0.35 * np.minimum(1, (0.2 - t) / 0.03)
        place(b, lp(x, 4000), i * 0.25)
    return norm(fade(b), 0.6)

def game_over_fx():
    b = np.zeros(int(SR * 2.2))
    for i, f in enumerate([440, 392, 329.6, 220]):
        x = lp(tone(f, 0.9, 'saw', 0.35) + tone(f * 1.005, 0.9, 'saw', 0.35), 1600)
        place(b, x, i * 0.28)
    return norm(fade(b, 0.005, 0.3), 0.7)

def ui_click():
    n = int(SR * 0.06)
    x = hp(noise(n), 2000) * env_exp(n, 0.008) + np.sin(2 * np.pi * 1800 * np.arange(n) / SR) * env_exp(n, 0.01) * 0.5
    return norm(x, 0.5)

def nitro_start():
    n = int(SR * 0.6); t = np.arange(n) / SR
    thump = np.sin(2 * np.pi * (90 * np.exp(-t * 8) + 35) * t) * env_exp(n, 0.15)
    burst = bp(noise(n), 1000, 8000) * env_exp(n, 0.2) * 0.8
    return norm(fade(thump + burst, 0.001, 0.1), 0.8)

# ---------------------------------------------------------------- music helpers
def note_freq(n): return 440.0 * 2 ** ((n - 69) / 12)  # MIDI note number

def kick(dur=0.4):
    n = int(SR * dur); t = np.arange(n) / SR
    f = 45 + 110 * np.exp(-t * 35)
    x = np.sin(2 * np.pi * np.cumsum(f) / SR) * env_exp(n, 0.16)
    x += hp(noise(n), 3000) * env_exp(n, 0.004) * 0.3
    return soft(x * 1.3, 1.5)

def snare(dur=0.3):
    n = int(SR * dur); t = np.arange(n) / SR
    body = np.sin(2 * np.pi * 185 * t) * env_exp(n, 0.06) * 0.6
    sn = bp(noise(n), 1200, 9000) * env_exp(n, 0.11)
    return body + sn

def clap(dur=0.35):
    n = int(SR * dur); x = np.zeros(n)
    for off in (0, 0.011, 0.022):
        i = int(off * SR); m = n - i
        x[i:] += bp(noise(m), 900, 6000) * env_exp(m, 0.09 if off == 0.022 else 0.01)
    return x * 0.8

def hat(dur=0.06, open_=False):
    n = int(SR * (0.3 if open_ else dur))
    return hp(noise(n), 7000) * env_exp(n, 0.12 if open_ else 0.015) * 0.5

def cowbell(freq, dur=0.25):
    n = int(SR * dur); t = np.arange(n) / SR
    x = signal.square(2 * np.pi * freq * t) * 0.5 + signal.square(2 * np.pi * freq * 1.48 * t) * 0.35
    return bp(x, 500, 3500) * env_exp(n, 0.09)

def synth(freq, dur, kind='saw', cutoff=2000, attack=0.005, release=0.08, detune=0.0):
    n = int(SR * (dur + release)); t = np.arange(n) / SR
    def osc(f):
        if kind == 'saw': return signal.sawtooth(2 * np.pi * f * t)
        if kind == 'square': return signal.square(2 * np.pi * f * t)
        return np.sin(2 * np.pi * f * t)
    x = osc(freq)
    if detune: x = (x + osc(freq * (1 + detune)) + osc(freq * (1 - detune))) / 2.2
    e = np.ones(n)
    a = max(1, int(attack * SR)); e[:a] = np.linspace(0, 1, a)
    r0 = int(dur * SR); e[r0:] = np.linspace(1, 0, n - r0)
    return lp(x * e, cutoff)

def reverb(x, wet=0.25, length=1.6, seed=7):
    r = np.random.default_rng(seed); n = int(SR * length)
    ir = r.uniform(-1, 1, n) * np.exp(-np.arange(n) / SR / (length / 5))
    ir = lp(ir, 5000); ir /= np.sqrt(np.sum(ir ** 2))
    wetsig = signal.fftconvolve(x, ir)[:len(x)]
    return x * (1 - wet) + wetsig * wet

def delay(x, time, fb=0.35, mix=0.3):
    d = int(time * SR); y = x.copy()
    for k in range(1, 5):
        if d * k >= len(x): break
        y[d * k:] += x[:-d * k] * (fb ** k) * mix / fb
    return y

def sidechain(n, beat_times, depth=0.6, rel=0.18):
    g = np.ones(n)
    for bt in beat_times:
        i = int(bt * SR); L = min(n - i, int(rel * SR))
        if L > 0: g[i:i + L] = np.minimum(g[i:i + L], 1 - depth * (1 - np.arange(L) / L) ** 2)
    return g

# ---------------------------------------------------------------- track 1: synthwave
def synthwave():
    bpm = 118; beat = 60 / bpm; bar = beat * 4; bars = 32
    n = int(SR * bar * bars) + SR
    drums = np.zeros(n); bass = np.zeros(n); pad = np.zeros(n); arp = np.zeros(n); lead = np.zeros(n)
    prog = [(57, [57, 60, 64]), (53, [53, 57, 60]), (60, [60, 64, 67]), (55, [55, 59, 62])]  # Am F C G
    K, S, H = kick(), snare(), hat()
    kicks = []
    for b in range(bars):
        t0 = b * bar
        section = 'intro' if b < 4 else 'A' if b < 12 else 'B' if b < 20 else 'break' if b < 24 else 'A2'
        root, chord = prog[b % 4]
        for q in range(4):
            if section != 'break' or q == 0:
                place(drums, K, t0 + q * beat); kicks.append(t0 + q * beat)
            if q in (1, 3) and section != 'intro': place(drums, S * 0.8, t0 + q * beat)
        for e in range(8):
            if section != 'break': place(drums, H * (0.9 if e % 2 else 0.5), t0 + e * beat / 2)
        # bass: driving 8ths with octave jumps
        for e in range(8):
            f = note_freq(root - 24 + (12 if e % 4 == 3 else 0))
            place(bass, synth(f, beat / 2 * 0.85, 'saw', 700, release=0.03) * 0.6, t0 + e * beat / 2)
        # pad
        if section != 'intro':
            for nn in chord:
                place(pad, synth(note_freq(nn), bar * 0.98, 'saw', 1400, attack=0.25, release=0.3, detune=0.006) * 0.16, t0)
        # arp 16ths
        if section in ('A', 'B', 'A2', 'break'):
            seq = chord + [chord[0] + 12]
            for s in range(16):
                f = note_freq(seq[s % 4] + 12)
                place(arp, synth(f, beat / 4 * 0.6, 'square', 2600, release=0.02) * 0.12, t0 + s * beat / 4)
        # lead melody in B and A2
        if section in ('B', 'A2'):
            mel = {57: [69, 72, 76, 74], 53: [72, 69, 65, 69], 60: [67, 72, 76, 79], 55: [74, 71, 67, 71]}[root]
            for q, m in enumerate(mel):
                place(lead, synth(note_freq(m), beat * 0.9, 'saw', 3000, attack=0.01, release=0.15, detune=0.004) * 0.17, t0 + q * beat)
    sc = sidechain(n, kicks, 0.55)
    arp = delay(arp, beat * 0.75, 0.4, 0.5)
    lead = delay(lead, beat * 0.5, 0.35, 0.35)
    musicL = drums * 0.9 + bass * sc + reverb(pad * sc, 0.35) + reverb(arp, 0.25) * 0.9 + reverb(lead, 0.3)
    musicR = drums * 0.9 + bass * sc + reverb(pad * sc, 0.35, seed=9) + reverb(np.roll(arp, int(0.012 * SR)), 0.25, seed=11) * 0.9 + reverb(lead, 0.3, seed=13)
    L = int(SR * bar * bars)
    st = np.stack([musicL[:L], musicR[:L]], axis=1)
    st = soft(st / np.max(np.abs(st)) * 1.3, 1.2)
    st[-int(0.02 * SR):] *= np.linspace(1, 0, int(0.02 * SR))[:, None]
    return st * 0.78

# ---------------------------------------------------------------- track 2: phonk
def phonk():
    bpm = 140; beat = 60 / bpm; bar = beat * 4; bars = 32
    n = int(SR * bar * bars) + SR
    drums = np.zeros(n); bass = np.zeros(n); bell = np.zeros(n); pad = np.zeros(n)
    riff = [  # (16th step, midi)
        (0, 76), (3, 76), (6, 74), (8, 72), (10, 71), (12, 72), (14, 74)]
    riff2 = [(0, 76), (3, 77), (6, 76), (8, 74), (10, 72), (12, 71), (14, 69)]
    roots = [45, 45, 41, 43]  # A A F G
    K, C, H, HO = kick(0.5), clap(), hat(), hat(open_=True)
    kicks = []
    for b in range(bars):
        t0 = b * bar
        section = 'intro' if b < 4 else 'drop' if b < 16 else 'break' if b < 20 else 'drop2'
        root = roots[b % 4]
        # drums
        kpat = [0, 6, 10] if section != 'break' else [0]
        for s in kpat:
            place(drums, K * 1.1, t0 + s * beat / 4); kicks.append(t0 + s * beat / 4)
        if section != 'intro':
            for q in (1, 3): place(drums, C, t0 + q * beat)
        for s in range(16):
            if section == 'break' and s % 4: continue
            place(drums, H * (0.7 if s % 2 else 0.4), t0 + s * beat / 4)
        if b % 2 == 1 and section in ('drop', 'drop2'):  # triplet hat roll
            for k in range(6): place(drums, H * 0.5, t0 + 3 * beat + k * beat / 6)
        place(drums, HO * 0.4, t0 + 2.5 * beat)
        # 808 bass (sine with glide + saturation)
        if section != 'intro':
            for s, L in [(0, 6), (6, 4), (10, 6)]:
                dur = L * beat / 4
                m = int(SR * dur); t = np.arange(m) / SR
                f = note_freq(root - 12) * (1 + 0.5 * np.exp(-t * 40))
                x = np.sin(2 * np.pi * np.cumsum(f) / SR) * np.minimum(1, (dur - t) / 0.03)
                place(bass, soft(x * 2.2, 2) * 0.55, t0 + s * beat / 4)
        # cowbell riff
        pat = riff if (b // 2) % 2 == 0 else riff2
        if section != 'break' or b % 2 == 0:
            for s, m in pat:
                place(bell, cowbell(note_freq(m) / 2) * 0.35, t0 + s * beat / 4)
        # dark pad in break
        if section == 'break':
            for nn in (root + 12, root + 15, root + 19):
                place(pad, synth(note_freq(nn), bar, 'saw', 900, attack=0.4, release=0.4, detune=0.008) * 0.18, t0)
    sc = sidechain(n, kicks, 0.5)
    bell = reverb(delay(bell, beat * 0.75, 0.3, 0.3), 0.2)
    mixL = drums + bass + bell * 0.9 * sc + reverb(pad, 0.4)
    mixR = drums + bass + np.roll(bell, int(0.008 * SR)) * 0.9 * sc + reverb(pad, 0.4, seed=5)
    L = int(SR * bar * bars)
    st = np.stack([mixL[:L], mixR[:L]], axis=1)
    st = soft(st / np.max(np.abs(st)) * 1.4, 1.3)
    st[-int(0.02 * SR):] *= np.linspace(1, 0, int(0.02 * SR))[:, None]
    return st * 0.78

if __name__ == "__main__":
    save("engine_loop.wav", engine_loop())
    save("drift_loop.wav", drift_loop())
    save("nitro_loop.wav", nitro_loop())
    save("wind_loop.wav", wind_loop())
    save("siren_loop.wav", siren_loop())
    for i in range(3): save(f"crash_{i + 1}.wav", crash(100 + i))
    save("scrape.wav", scrape())
    save("brake.wav", brake())
    save("accelerate.wav", accelerate())
    save("pickup_money.wav", pickup_money())
    save("pickup_health.wav", pickup_health())
    save("pickup_nitro.wav", pickup_nitro())
    save("multiplier_up.wav", mult_up())
    save("multiplier_down.wav", mult_down())
    save("spin.wav", spin_fx())
    save("wanted.wav", wanted_fx())
    save("game_over.wav", game_over_fx())
    save("ui_click.wav", ui_click())
    save("nitro_start.wav", nitro_start())
    save("music_neon_drive.ogg", synthwave())
    save("music_night_phonk.ogg", phonk())
