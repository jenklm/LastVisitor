"""UV-space painting: rasterize the mesh into position/normal/weight maps, then paint with vectorized functions."""
import math
import numpy as np
from PIL import Image, ImageFilter


def raster_maps(tris_uv, tris_p, tris_n, tris_w, S):
    """tris_uv: T x 3 x 2 (0..1), tris_p/n: T x 3 x 3, tris_w: T x 3 x K. Returns maps + mask."""
    K = tris_w.shape[2]
    P = np.zeros((S, S, 3), np.float32); N = np.zeros((S, S, 3), np.float32); Wm = np.zeros((S, S, K), np.float32)
    mask = np.zeros((S, S), bool)
    for t in range(len(tris_uv)):
        uv = tris_uv[t]
        xs = uv[:, 0] * S - 0.5; ys = (1 - uv[:, 1]) * S - 0.5
        x0, x1 = max(0, int(math.floor(xs.min()))), min(S - 1, int(math.ceil(xs.max())))
        y0, y1 = max(0, int(math.floor(ys.min()))), min(S - 1, int(math.ceil(ys.max())))
        if x1 < x0 or y1 < y0: continue
        den = (ys[1] - ys[2]) * (xs[0] - xs[2]) + (xs[2] - xs[1]) * (ys[0] - ys[2])
        if abs(den) < 1e-12: continue
        gx, gy = np.meshgrid(np.arange(x0, x1 + 1), np.arange(y0, y1 + 1))
        w0 = ((ys[1] - ys[2]) * (gx - xs[2]) + (xs[2] - xs[1]) * (gy - ys[2])) / den
        w1 = ((ys[2] - ys[0]) * (gx - xs[2]) + (xs[0] - xs[2]) * (gy - ys[2])) / den
        w2 = 1 - w0 - w1
        m = (w0 >= -0.02) & (w1 >= -0.02) & (w2 >= -0.02)
        if not m.any(): continue
        b = np.stack([w0[m], w1[m], w2[m]], 1)
        yy, xx = gy[m], gx[m]
        P[yy, xx] = b @ tris_p[t]
        N[yy, xx] = b @ tris_n[t]
        Wm[yy, xx] = b @ tris_w[t]
        mask[yy, xx] = True
    n = np.linalg.norm(N, axis=2, keepdims=True); N = N / np.maximum(n, 1e-9)
    return P, N, Wm, mask


def dilate(img, mask, it=12):
    """Grow painted pixels into empty texels so UV seams don't bleed background."""
    a = img.astype(np.float32); m = mask.astype(np.float32)
    for _ in range(it):
        acc = np.zeros_like(a); cnt = np.zeros_like(m)
        for dy, dx in ((0, 1), (0, -1), (1, 0), (-1, 0)):
            acc += np.roll(np.roll(a * m[..., None], dy, 0), dx, 1)
            cnt += np.roll(np.roll(m, dy, 0), dx, 1)
        grow = (m == 0) & (cnt > 0)
        a[grow] = acc[grow] / cnt[grow][:, None]
        m = np.maximum(m, grow.astype(np.float32))
    return a


def noise2(S, scale, seed):
    rng = np.random.default_rng(seed)
    n = rng.random((S // scale + 2, S // scale + 2)).astype(np.float32)
    im = Image.fromarray((n * 255).astype(np.uint8)).resize((S, S), Image.BICUBIC)
    return np.asarray(im, np.float32) / 255.0


def vnoise3(P, freq, seed=0):
    """Cheap 3D value-noise-ish field from sines (smooth, deterministic)."""
    r = np.random.default_rng(seed)
    out = np.zeros(P.shape[:-1], np.float32)
    for k in range(4):
        d = r.normal(size=3); d /= np.linalg.norm(d)
        ph = r.uniform(0, 6.28)
        f = freq * (1.7 ** k)
        out += np.sin((P @ d) * f + ph) / (1.6 ** k)
    return out / 2.0


def sstep(a, b, x):
    t = np.clip((x - a) / (b - a), 0, 1)
    return t * t * (3 - 2 * t)


def gauss2(u, v, cu, cv, su, sv):
    return np.exp(-((u - cu) / su) ** 2 - ((v - cv) / sv) ** 2)
