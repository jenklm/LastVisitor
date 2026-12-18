"""v0.8 extra foley: door handle, flashlight switch, cloth rustle. python3 Tools/audio_v08.py <out_dir>"""
import sys, os
sys.argv = [sys.argv[0], sys.argv[1] if len(sys.argv) > 1 else "audio"]
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import audio as A
import numpy as np
from scipy import signal

SR = A.SR; rng = A.rng


def door_handle():
    dur = 0.45; n = int(dur * SR); x = np.zeros(n)
    # lever press: soft metallic clack + spring return
    m = 2600; x[800:800 + m] += A.bp(rng.standard_normal(m), 1500, 6000) * A.env(m, 0.0005, 0.012)
    tt = A.t(0.12); ring = np.sin(2 * np.pi * 2100 * tt) * A.env(len(tt), 0.001, 0.03) * 0.3
    x[900:900 + len(ring)] += ring
    m2 = 2000; p = int(0.3 * SR); x[p:p + m2] += A.bp(rng.standard_normal(m2), 900, 4000) * A.env(m2, 0.0005, 0.01) * 0.6
    A.save("sfx_door_handle", A.reverb(x, 0.2, 0.2, 0.5), 0.5)


def flashlight_click():
    dur = 0.2; n = int(dur * SR); x = np.zeros(n)
    m = 1400; x[200:200 + m] += A.hp(rng.standard_normal(m), 2500) * A.env(m, 0.0003, 0.006)
    m2 = 900; x[1400:1400 + m2] += A.hp(rng.standard_normal(m2), 1800) * A.env(m2, 0.0003, 0.005) * 0.5
    A.save("sfx_flashlight", x, 0.45)


def cloth():
    dur = 0.5; n = int(dur * SR)
    w = A.bp(rng.standard_normal(n), 1200, 7000)
    e = np.sin(np.pi * np.arange(n) / n) ** 1.5
    A.save("sfx_cloth", w * e, 0.25)


if __name__ == "__main__":
    for fn in (door_handle, flashlight_click, cloth): fn(); print("ok", fn.__name__)
