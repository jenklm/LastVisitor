"""Tiny z-buffer rasterizer with smooth (per-pixel) shading for checking characters.
render(tris, normals, mats, ...) where tris T x 3 x 3, normals T x 3 x 3."""
import json, math
import numpy as np
from PIL import Image
from palette import PALETTE
CULL_FLIP = True


def load_json(path, T=np.eye(3), off=np.zeros(3)):
    d = json.load(open(path))
    v = np.array(d["v"]).reshape(-1, 3) @ T.T + off
    n = np.array(d["n"]).reshape(-1, 3) @ T.T
    tris, nors, mats = [], [], []
    for s in d["sub"]:
        idx = np.array(s["tri"]).reshape(-1, 3)
        tris.append(v[idx]); nors.append(n[idx]); mats += [s["mat"]] * len(idx)
    if not tris:
        return np.zeros((0, 3, 3)), np.zeros((0, 3, 3)), []
    return np.concatenate(tris), np.concatenate(nors), mats


def render(tris, nors, mats, size=(512, 512), cam=(0, 1.6, 2.0), target=(0, 1.6, 0), fov=30, bg=(34, 34, 38), uvs=None, texs=None, alpha=False):
    W, H = size
    cam = np.array(cam, float); target = np.array(target, float)
    fwd = target - cam; fwd /= np.linalg.norm(fwd)
    right = np.cross(np.array([0, 1.0, 0]), fwd); right /= np.linalg.norm(right)   # left-handed (Unity): right = up x fwd
    up = np.cross(fwd, right)
    f = 1 / math.tan(math.radians(fov) / 2)
    rel = tris - cam
    x = rel @ right; y = rel @ up; z = rel @ fwd
    sx = (x / z * f * (H / 2)) + W / 2
    sy = H / 2 - (y / z * f * (H / 2))
    img = np.zeros((H, W, 3)); img[:] = bg
    zb = np.full((H, W), np.inf)
    L1 = np.array([-0.5, 0.8, -0.6]); L1 /= np.linalg.norm(L1)   # key light from camera-left above (in world)
    L1 = -(L1[0] * right + L1[1] * up + L1[2] * fwd) * -1
    L1 = (-0.55 * right + 0.65 * up - 0.55 * fwd); L1 /= np.linalg.norm(L1)
    L2 = (0.7 * right + 0.1 * up - 0.2 * fwd); L2 /= np.linalg.norm(L2)
    for t in range(len(tris)):
        if np.any(z[t] <= 0.01):
            continue
        xs, ys = sx[t], sy[t]
        x0, x1 = int(max(0, math.floor(xs.min()))), int(min(W - 1, math.ceil(xs.max())))
        y0, y1 = int(max(0, math.floor(ys.min()))), int(min(H - 1, math.ceil(ys.max())))
        if x1 < x0 or y1 < y0:
            continue
        den = (ys[1] - ys[2]) * (xs[0] - xs[2]) + (xs[2] - xs[1]) * (ys[0] - ys[2])
        if abs(den) < 1e-9:
            continue
        # back-face cull (Unity: clockwise on screen = front, since y is flipped we test sign)
        if (den > 0) != CULL_FLIP:
            continue
        gx, gy = np.meshgrid(np.arange(x0, x1 + 1) + 0.5, np.arange(y0, y1 + 1) + 0.5)
        w0 = ((ys[1] - ys[2]) * (gx - xs[2]) + (xs[2] - xs[1]) * (gy - ys[2])) / den
        w1 = ((ys[2] - ys[0]) * (gx - xs[2]) + (xs[0] - xs[2]) * (gy - ys[2])) / den
        w2 = 1 - w0 - w1
        inside = (w0 >= -1e-4) & (w1 >= -1e-4) & (w2 >= -1e-4)
        if not inside.any():
            continue
        iz = w0 / z[t][0] + w1 / z[t][1] + w2 / z[t][2]
        depth = 1 / np.maximum(iz, 1e-9)
        sub = zb[y0:y1 + 1, x0:x1 + 1]
        m = inside & (depth < sub)
        if not m.any():
            continue
        n = (w0[..., None] * nors[t][0] + w1[..., None] * nors[t][1] + w2[..., None] * nors[t][2])
        n /= np.maximum(np.linalg.norm(n, axis=-1, keepdims=True), 1e-9)
        if texs is not None and mats[t] in texs:
            tx = texs[mats[t]]
            uvp = w0[..., None] * uvs[t][0] + w1[..., None] * uvs[t][1] + w2[..., None] * uvs[t][2]
            th_, tw_ = tx.shape[:2]
            px = np.clip((uvp[..., 0] % 1) * (tw_ - 1), 0, tw_ - 1).astype(int); py = np.clip((1 - uvp[..., 1] % 1) * (th_ - 1), 0, th_ - 1).astype(int)
            texel = tx[py, px]
            if texel.shape[-1] == 4:
                m = m & (texel[..., 3] > 127)
                if not m.any():
                    continue
            col = (texel[..., :3] / 255.0) ** 2.2
            smooth = 0.3
        else:
            col = np.array(PALETTE.get(mats[t], (1, 0, 1, 0, 0, 0))[:3])
            smooth = PALETTE.get(mats[t], (0, 0, 0, 0, 0.3, 0))[4]
        d1 = np.clip(n @ L1, 0, 1); d2 = np.clip(n @ L2, 0, 1)
        h = (L1 - fwd); h /= np.linalg.norm(h)
        spec = np.clip(n @ h, 0, 1) ** (8 + smooth * 60) * (0.1 + smooth * 0.5)
        shade = 0.22 + 0.85 * d1 + 0.3 * d2
        cb = col if col.ndim == 3 else col[None, None, :]
        c = (cb ** (1 / 2.2)) * shade[..., None] * 255 + spec[..., None] * 255
        sub[m] = depth[m]
        img[y0:y1 + 1, x0:x1 + 1][m] = np.clip(c[m], 0, 255)
    if alpha:
        a = np.isfinite(zb).astype(np.uint8) * 255
        return Image.fromarray(np.dstack([img.astype(np.uint8), a]), 'RGBA')
    return Image.fromarray(img.astype(np.uint8))
