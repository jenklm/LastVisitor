"""Procedural sound design for Hotel Lumen. python3 audio.py <out_dir>"""
import os, sys, math
import numpy as np
from scipy import signal
from scipy.io import wavfile

SR = 44100
OUT = sys.argv[1] if len(sys.argv) > 1 else "audio"
os.makedirs(OUT, exist_ok=True)
rng = np.random.default_rng(42)


def t(sec):
    return np.arange(int(sec * SR)) / SR


def lp(x, f, o=2):
    b, a = signal.butter(o, f / (SR / 2), 'low'); return signal.lfilter(b, a, x)


def hp(x, f, o=2):
    b, a = signal.butter(o, f / (SR / 2), 'high'); return signal.lfilter(b, a, x)


def bp(x, f0, f1, o=2):
    b, a = signal.butter(o, [f0 / (SR / 2), f1 / (SR / 2)], 'band'); return signal.lfilter(b, a, x)


def env(n, a=0.005, d=0.3):
    tt = np.arange(n) / SR
    return np.minimum(1, tt / max(a, 1e-4)) * np.exp(-tt / d)


def norm(x, peak=0.8):
    m = np.max(np.abs(x)) + 1e-9
    return x / m * peak


def reverb(x, size=0.35, mix=0.3, decay=1.2):
    n = int(SR * decay)
    ir = rng.standard_normal(n) * np.exp(-np.arange(n) / (SR * decay * size))
    ir = lp(ir, 4000)
    dry = np.concatenate([x, np.zeros(n)])
    wet = signal.fftconvolve(x, ir)[:len(dry)]
    if len(wet) < len(dry):
        wet = np.concatenate([wet, np.zeros(len(dry) - len(wet))])
    return dry * (1 - mix) + norm(wet, np.max(np.abs(x)) + 1e-9) * mix


def loopify(x, fade=1.0):
    """Crossfade tail into head so the clip loops seamlessly."""
    n = int(fade * SR)
    head, body, tail = x[:n], x[n:-n], x[-n:]
    w = np.linspace(0, 1, n)
    return np.concatenate([tail * (1 - w) + head * w, body])


def save(name, x, peak=0.8):
    x = norm(np.asarray(x, float), peak)
    wavfile.write(os.path.join(OUT, name + ".wav"), SR, (x * 32767).astype(np.int16))


# ---------------------------------------------------------------- ambience
def rain():
    n = int(14 * SR)
    w = rng.standard_normal(n)
    body = lp(hp(w, 300), 6000) * 0.5 + lp(w, 900) * 0.6
    mod = 0.85 + 0.15 * lp(rng.standard_normal(n), 0.6, 1) * 30
    x = body * mod
    for _ in range(400):  # drips on the window
        p = rng.integers(0, n - 4000)
        dn = 1500
        f = rng.uniform(1800, 4500)
        x[p:p + dn] += np.sin(2 * np.pi * f * t(dn / SR)) * env(dn, 0.0005, 0.006) * rng.uniform(0.2, 0.7)
    save("amb_rain_loop", loopify(x), 0.6)


def roomtone():
    n = int(12 * SR); tt = t(12)
    hum = 0.25 * np.sin(2 * np.pi * 60 * tt) + 0.1 * np.sin(2 * np.pi * 120 * tt) + 0.05 * np.sin(2 * np.pi * 180 * tt)
    air = lp(rng.standard_normal(n), 400) * 0.6
    save("amb_roomtone_loop", loopify(hum + air), 0.4)


def drone():
    n = int(16 * SR); tt = t(16)
    x = np.zeros(n)
    for f, a in ((55, 1.0), (55.7, 0.8), (82.4, 0.5), (110.9, 0.3), (164.0, 0.15)):
        x += a * np.sin(2 * np.pi * f * tt + 3 * np.sin(2 * np.pi * 0.07 * tt))
    x *= 0.7 + 0.3 * np.sin(2 * np.pi * 0.11 * tt)
    x += lp(rng.standard_normal(n), 200) * 2
    save("amb_drone_loop", loopify(lp(x, 900)), 0.5)


# ---------------------------------------------------------------- sfx
def footsteps():
    for i in range(4):
        dur = 0.25; n = int(dur * SR)
        w = rng.standard_normal(n)
        x = lp(w, rng.uniform(500, 800)) * env(n, 0.002, 0.04) + lp(w, 2500) * env(n, 0.001, 0.012) * 0.3
        save(f"sfx_footstep_{i+1}", x, 0.5)


def door_open():
    dur = 1.4; n = int(dur * SR); tt = t(dur)
    f = 300 + 250 * np.sin(np.pi * tt / dur) + 40 * np.sin(2 * np.pi * 13 * tt)
    ph = 2 * np.pi * np.cumsum(f) / SR
    creak = signal.sawtooth(ph) * (0.5 + 0.5 * (rng.random(n) > 0.6)) * np.sin(np.pi * tt / dur) ** 0.6
    creak = bp(creak, 250, 2500)
    latch = np.zeros(n); m = int(0.08 * SR)
    latch[:m] = lp(rng.standard_normal(m), 3000) * env(m, 0.001, 0.015)
    save("sfx_door_open", reverb(creak * 0.6 + latch, 0.2, 0.25, 0.6), 0.6)


def door_close():
    dur = 0.6; n = int(dur * SR); tt = t(dur)
    thump = lp(rng.standard_normal(n), 300) * env(n, 0.002, 0.08) + np.sin(2 * np.pi * 70 * tt) * env(n, 0.002, 0.1)
    click = np.zeros(n); m = 2000; click[1200:1200 + m] = hp(rng.standard_normal(m), 2000) * env(m, 0.0005, 0.01)
    save("sfx_door_close", reverb(thump + click * 0.5, 0.2, 0.25, 0.6), 0.7)


def door_locked():
    dur = 0.6; n = int(dur * SR)
    x = np.zeros(n)
    for k in range(3):
        p = int((0.05 + k * 0.12) * SR); m = 3000
        x[p:p + m] += bp(rng.standard_normal(m), 800, 4000) * env(m, 0.0005, 0.02)
    save("sfx_door_locked", x, 0.5)


def knock():
    dur = 2.0; n = int(dur * SR); x = np.zeros(n)
    for k, tt0 in enumerate((0.1, 0.45, 0.8)):
        p = int(tt0 * SR); m = int(0.25 * SR)
        hit = lp(rng.standard_normal(m), 600) * env(m, 0.001, 0.03) + np.sin(2 * np.pi * 150 * t(0.25)) * env(m, 0.001, 0.05)
        x[p:p + m] += hit * (1.0 - k * 0.1)
    save("sfx_knock", reverb(x, 0.35, 0.35, 1.0), 0.8)


def thud():
    dur = 2.5; n = int(dur * SR); tt = t(dur)
    x = np.sin(2 * np.pi * (60 * np.exp(-tt * 3) + 35) * tt) * env(n, 0.003, 0.25)
    x += lp(rng.standard_normal(n), 250) * env(n, 0.002, 0.12) * 1.5
    save("sfx_thud", reverb(lp(x, 400), 0.5, 0.4, 1.5), 0.9)


def scream():
    """Distant shriek through walls: glottal source + vowel formants, low-passed."""
    dur = 2.2; n = int(dur * SR); tt = t(dur)
    f0 = 520 + 260 * np.minimum(1, tt / 0.25) - 120 * np.maximum(0, tt - 1.2) + 18 * np.sin(2 * np.pi * 6 * tt)
    ph = 2 * np.pi * np.cumsum(f0) / SR
    src = sum(np.sin(k * ph) / k ** 1.1 for k in range(1, 18))
    src += rng.standard_normal(n) * 0.25
    y = np.zeros(n)
    for fc, bw, g in ((1000, 160, 1.0), (1500, 200, 0.8), (2900, 300, 0.4), (3800, 400, 0.2)):
        y += bp(src, fc - bw, fc + bw) * g
    e = np.minimum(1, tt / 0.08) * np.where(tt < 1.4, 1.0, np.exp(-(tt - 1.4) / 0.25))
    save("sfx_scream", reverb(lp(y * e, 3000), 0.45, 0.45, 1.5), 0.85)


def desk_bell():
    dur = 2.5; n = int(dur * SR); tt = t(dur)
    x = sum(a * np.sin(2 * np.pi * f * tt) * np.exp(-tt / d) for f, a, d in ((2093, 1, 0.9), (5230, 0.5, 0.4), (8100, 0.25, 0.2), (2101, 0.6, 1.1)))
    x[:200] += rng.standard_normal(200) * 0.4
    save("sfx_bell", x, 0.5)


def elevator_ding():
    dur = 2.2; n = int(dur * SR); tt = t(dur); x = np.zeros(n)
    for st, f in ((0.0, 880), (0.35, 698.5)):
        p = int(st * SR); m = n - p
        tm = t(m / SR)
        x[p:] += (np.sin(2 * np.pi * f * tm) + 0.3 * np.sin(2 * np.pi * f * 2.76 * tm)) * np.exp(-tm / 0.7) * np.minimum(1, tm / 0.003)
    save("sfx_elevator_ding", reverb(x, 0.3, 0.25, 0.8), 0.5)


def elevator_move():
    dur = 3.0; n = int(dur * SR); tt = t(dur)
    x = lp(rng.standard_normal(n), 180) * 3 + 0.3 * np.sin(2 * np.pi * 48 * tt)
    x *= np.sin(np.pi * tt / dur) ** 0.5
    save("sfx_elevator_move", x, 0.5)


def pickup():
    dur = 1.2; n = int(dur * SR); x = np.zeros(n)
    for st, f in ((0.0, 659.3), (0.12, 987.8)):
        p = int(st * SR); m = n - p; tm = t(m / SR)
        x[p:] += np.sin(2 * np.pi * f * tm) * np.exp(-tm / 0.35) * np.minimum(1, tm / 0.01)
    save("sfx_evidence", reverb(x, 0.4, 0.35, 1.0), 0.45)


def page():
    dur = 0.5; n = int(dur * SR)
    x = bp(rng.standard_normal(n), 1500, 7000) * (rng.random(n) > 0.3) * np.sin(np.pi * t(dur) / dur) ** 2
    save("sfx_page", x, 0.35)


def ui_click():
    n = int(0.06 * SR)
    x = np.sin(2 * np.pi * 1800 * t(0.06)) * env(n, 0.0005, 0.008)
    save("sfx_ui_click", x, 0.3)


def phone_ring():
    dur = 2.6; n = int(dur * SR); tt = t(dur)
    gate = ((tt % 0.05) < 0.025) * (tt < 1.0) + ((tt % 0.05) < 0.025) * (tt > 1.4) * (tt < 2.4)
    x = (np.sin(2 * np.pi * 1300 * tt) + 0.6 * np.sin(2 * np.pi * 1700 * tt)) * gate
    save("sfx_phone_ring", reverb(lp(x, 5000), 0.3, 0.2, 0.6), 0.45)


def flicker():
    dur = 1.0; n = int(dur * SR); tt = t(dur)
    buzz = signal.square(2 * np.pi * 120 * tt) * 0.3 + bp(rng.standard_normal(n), 2000, 6000) * 0.4
    gate = (lp(rng.random(n), 30, 1) > 0.5).astype(float)
    save("sfx_flicker", buzz * (0.3 + gate), 0.35)


def whisper():
    dur = 3.0; n = int(dur * SR); tt = t(dur)
    w = bp(rng.standard_normal(n), 1500, 6000)
    syl = np.clip(np.sin(2 * np.pi * 3.3 * tt + 2 * np.sin(2 * np.pi * 0.7 * tt)), 0, 1) ** 2
    x = w * syl * np.sin(np.pi * tt / dur)
    save("sfx_whisper", reverb(x, 0.5, 0.5, 1.5), 0.4)


def voices_muffled():
    """Two men arguing behind a door (W2)."""
    dur = 6.0; n = int(dur * SR); tt = t(dur); y = np.zeros(n)
    for spk, (f0, rate, ph) in enumerate(((115, 4.2, 0.0), (95, 3.6, 1.7))):
        turn = (np.sin(2 * np.pi * 0.35 * tt + ph) > 0).astype(float)
        f = f0 * (1 + 0.15 * np.sin(2 * np.pi * 1.3 * tt + spk) + 0.25 * turn * np.sin(2 * np.pi * 0.5 * tt))
        p = 2 * np.pi * np.cumsum(f) / SR
        src = sum(np.sin(k * p) / k for k in range(1, 12))
        syl = np.clip(np.sin(2 * np.pi * rate * tt + 3 * np.sin(2 * np.pi * 0.9 * tt + spk)), 0, 1)
        v = bp(src, 200, 1200) * syl * turn
        y += v
    save("sfx_voices_muffled", lp(y, 700), 0.6)


def stinger():
    dur = 3.0; n = int(dur * SR); tt = t(dur)
    x = np.zeros(n)
    for f in (220, 233.1, 311.1, 466.2):
        fr = f * (1 + 0.06 * tt)
        x += signal.sawtooth(2 * np.pi * np.cumsum(fr) / SR) * 0.25
    x = (lp(x, 1200) * (1 - tt / dur) + lp(x, 4000) * (tt / dur)) * np.minimum(1, tt / 1.6) * np.exp(-np.maximum(0, tt - 2.2) * 6)
    x[:int(0.05 * SR)] += lp(rng.standard_normal(int(0.05 * SR)), 2000) * 0.5
    save("sfx_stinger", reverb(x, 0.4, 0.4, 1.5), 0.6)


def lights_off():
    dur = 1.5; n = int(dur * SR); tt = t(dur)
    clunk = lp(rng.standard_normal(n), 500) * env(n, 0.001, 0.05) + np.sin(2 * np.pi * 90 * tt) * env(n, 0.001, 0.12)
    save("sfx_lights_off", reverb(clunk, 0.5, 0.4, 1.4), 0.7)


def heartbeat():
    dur = 1.0; n = int(dur * SR); tt = t(dur); x = np.zeros(n)
    for st, a in ((0.0, 1.0), (0.22, 0.7)):
        p = int(st * SR); m = int(0.25 * SR)
        x[p:p + m] += np.sin(2 * np.pi * 55 * t(0.25)) * env(m, 0.004, 0.06) * a
    save("sfx_heartbeat", lp(x, 200), 0.8)


def piano_theme():
    """Sparse melancholic theme for the title screen (A minor)."""
    notes = [(0, 'A3', 2), (2, 'E4', 2), (4, 'C4', 2), (6, 'B3', 2), (8, 'A3', 2), (10, 'G#3', 3), (13, 'E3', 3),
             (16, 'A3', 2), (18, 'F4', 2), (20, 'E4', 2), (22, 'C4', 2), (24, 'B3', 4), (28, 'A3', 4)]
    semis = {'C': -9, 'C#': -8, 'D': -7, 'D#': -6, 'E': -5, 'F': -4, 'F#': -3, 'G': -2, 'G#': -1, 'A': 0, 'A#': 1, 'B': 2}
    def hz(nm):
        oc = int(nm[-1]); k = nm[:-1]
        return 440 * 2 ** ((semis[k] + (oc - 4) * 12) / 12)
    beat = 0.75
    dur = 33 * beat; n = int(dur * SR); x = np.zeros(n)
    for st, nm, ln in notes:
        f = hz(nm); p = int(st * beat * SR); m = min(n - p, int((ln * beat + 2) * SR)); tm = t(m / SR)
        tone = sum(np.sin(2 * np.pi * f * k * tm) * (0.6 ** (k - 1)) * np.exp(-tm * (0.9 + k * 0.4)) for k in range(1, 6))
        x[p:p + m] += tone * np.minimum(1, tm / 0.004)
        # drone fifth below
    x += 0.1 * np.sin(2 * np.pi * 55 * t(dur)) * (0.5 + 0.5 * np.sin(2 * np.pi * t(dur) / dur))
    save("music_title_loop", loopify(reverb(x, 0.6, 0.45, 2.5)[:n], 1.5), 0.5)


def thunder():
    """Distant rolling thunder: crack + low rumble with slow amplitude wobble."""
    for k in range(2):
        dur = 5.5; n = int(dur * SR); tm = t(dur)
        x = rng.standard_normal(n)
        rumble = lp(x, 120 + k * 40, 3) * (np.exp(-tm / (1.6 + k * 0.6)) * (0.6 + 0.4 * np.sin(2 * np.pi * tm * (0.9 + k * 0.3)) ** 2))
        crack = hp(x, 900) * env(n, 0.002, 0.08 + k * 0.05) * (0.5 if k == 0 else 0.15)
        att = np.minimum(1, tm / (0.04 + k * 0.25))
        save(f"sfx_thunder_{k+1}", reverb((rumble * 3 + crack) * att, 0.7, 0.45, 2.5), 0.85)


def clock_tick():
    n = int(1.0 * SR); x = np.zeros(n)
    for i, p in enumerate((0, 0.5)):
        m = int(0.03 * SR); q = int(p * SR)
        x[q:q + m] += bp(rng.standard_normal(m), 2000 + i * 600, 6000) * env(m, 0.0005, 0.006)
    save("sfx_clock_tick", x, 0.3)


def tv_murmur():
    """Muffled television behind a door (loop)."""
    dur = 8; n = int(dur * SR); tm = t(dur)
    syll = (np.sin(2 * np.pi * tm * 3.1) > 0.2) * (np.sin(2 * np.pi * tm * 0.37) > -0.5)
    y = lp(rng.standard_normal(n), 900) * lp(syll.astype(float), 30) + 0.25 * lp(rng.standard_normal(n), 3000)
    y += 0.15 * np.sin(2 * np.pi * 15750 / 64 * tm)
    save("sfx_tv_loop", loopify(lp(y, 600), 0.8), 0.4)


if __name__ == "__main__":
    for fn in (rain, roomtone, drone, footsteps, door_open, door_close, door_locked, knock, thud, scream, desk_bell,
               elevator_ding, elevator_move, pickup, page, ui_click, phone_ring, flicker, whisper, voices_muffled,
               stinger, lights_off, heartbeat, piano_theme, thunder, clock_tick, tv_murmur):
        fn()
        print("ok", fn.__name__)
