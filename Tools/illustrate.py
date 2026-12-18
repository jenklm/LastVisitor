#!/usr/bin/env python3
"""
마지막 방문자 — 인물 일러스트 마감 (graphic-novel pass)

Input : ArtSource/renders/portrait_<id>.png  (2048x2560, RGBA, transparent background)
        ArtSource/renders/ill_<id>.png       (1680x3360, RGBA)
        — written by Unity: 마지막 방문자 > R. 인물 일러스트 원본 렌더 (2×)
Output: Assets/_Project/Resources/UI/portrait_<id>.png (1024x1280, opaque, painted backdrop)
        Assets/_Project/Resources/UI/ill_<id>.png      (840x1680, RGBA)

Look: the render keeps its anatomy and faces; on top of it
  1. edge-preserving flattening (painted planes) with the fine detail of eyes / mouth blended back
  2. thin ink contours (XDoG) + a heavier silhouette line
  3. noir archive grade: cool shadows, warm lights, muted colour, soft highlight roll-off
  4. light cross-hatching only in the deepest shadows, paper grain, vignette
  5. portraits sit on a painted, brushed backdrop tinted per episode (hotel / diner / cinema)

Usage: python3 Tools/illustrate.py [project_root] [--only id,id]
"""
import os, sys, glob
import numpy as np
import cv2

ROOT = sys.argv[1] if len(sys.argv) > 1 and not sys.argv[1].startswith("--") else os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
RAW = os.path.join(ROOT, "ArtSource", "renders")
OUT = os.path.join(ROOT, "Assets", "_Project", "Resources", "UI")
if "--out" in sys.argv:
    OUT = sys.argv[sys.argv.index("--out") + 1]
ONLY = None
if "--only" in sys.argv:
    ONLY = set(sys.argv[sys.argv.index("--only") + 1].split(","))

# backdrop tints per episode (BGR, 0..1): hotel = green-umber wallpaper, diner = red neon dusk, cinema = velvet blue
TINTS = {"hotel": ((0.10, 0.13, 0.12), (0.30, 0.38, 0.36)),
         "ep02":  ((0.09, 0.09, 0.16), (0.26, 0.30, 0.46)),
         "ep03":  ((0.16, 0.09, 0.08), (0.42, 0.28, 0.24))}


def episode_of(cid):
    return "ep02" if cid.startswith("ep02_") or cid in ("owner", "parttime", "trucker") else "ep03" if cid.startswith("ep03_") else "hotel"


def rng(seed):
    return np.random.default_rng(abs(hash(seed)) % (2 ** 32))


def fbm(h, w, seed, scales=((0.5, 1.0), (0.15, 0.5), (0.04, 0.25))):
    r = rng(seed); acc = np.zeros((h, w), np.float32)
    for s, a in scales:
        sh, sw = max(2, int(h * s / 8)), max(2, int(w * s / 8))
        n = r.normal(0, 1, (sh, sw)).astype(np.float32)
        acc += cv2.resize(n, (w, h), interpolation=cv2.INTER_CUBIC) * a
    return acc / max(1e-6, np.abs(acc).max())


def backdrop(h, w, cid):
    """Painted studio backdrop: radial light behind the head, brush strokes, the episode's colour."""
    lo, hi = (np.array(c, np.float32) for c in TINTS[episode_of(cid)])
    yy, xx = np.mgrid[0:h, 0:w].astype(np.float32)
    cx, cy = w * 0.42, h * 0.33
    r = np.sqrt(((xx - cx) / w) ** 2 + ((yy - cy) / h) ** 2)
    light = np.clip(1.0 - r * 1.55, 0, 1) ** 1.6
    n = fbm(h, w, cid + "bg")
    # directional brush strokes: smear noise along a diagonal
    strokes = cv2.GaussianBlur(rng(cid + "st").normal(0, 1, (h // 4, w // 4)).astype(np.float32), (0, 0), 1.0)
    k = np.zeros((25, 25), np.float32); cv2.line(k, (0, 24), (24, 0), 1.0, 2); k /= k.sum()
    strokes = cv2.resize(cv2.filter2D(strokes, -1, k), (w, h), interpolation=cv2.INTER_CUBIC)
    t = np.clip(light * 0.9 + n * 0.12 + strokes * 0.10, 0, 1)[..., None]
    return lo * (1 - t) + hi * t


def xdog(gray, s1=0.9, s2=1.6, eps=-0.004, phi=120.0):
    g1 = cv2.GaussianBlur(gray, (0, 0), s1); g2 = cv2.GaussianBlur(gray, (0, 0), s2)
    d = g1 - 0.985 * g2
    ink = np.where(d < eps, np.clip(1 + np.tanh((d - eps) * phi), 0.0, 1.0), 1.0).astype(np.float32)
    return cv2.GaussianBlur(ink, (0, 0), 0.5)


def grade(p, gray, cold=0.0):
    hsv = cv2.cvtColor(p, cv2.COLOR_BGR2HSV); hsv[..., 1] *= 0.72; p = cv2.cvtColor(hsv, cv2.COLOR_HSV2BGR)
    l = gray[..., None]
    shadow = np.array([0.22, 0.15, 0.11], np.float32); light = np.array([0.80, 0.90, 1.00], np.float32)
    if cold > 0: light = light * (1 - cold) + np.array([0.95, 0.92, 0.88], np.float32) * cold
    tint = shadow * (1 - l) + light * l
    p = p * (0.7 + 0.3 * tint / np.maximum(tint.max(), 1e-3))
    # exposure down a stop-ish, then filmic roll-off: no blown faces
    p = p * 0.62
    p = p / (p + 0.42) * 1.42
    p = np.clip(p, 0, 1)
    return p * p * (3 - 2 * p) * 0.4 + p * 0.6


def stylize(rgb, alpha, seed, cold=0.0, hatch=0.22):
    h, w = rgb.shape[:2]
    f = rgb.astype(np.float32) / 255.0
    u8 = rgb
    p = cv2.edgePreservingFilter(u8, flags=cv2.RECURS_FILTER, sigma_s=30, sigma_r=0.2)
    p = cv2.edgePreservingFilter(p, flags=cv2.RECURS_FILTER, sigma_s=10, sigma_r=0.10).astype(np.float32) / 255.0
    detail = f - cv2.GaussianBlur(f, (0, 0), 2.0)
    p = np.clip(p + detail * 0.35, 0, 1)
    gray = cv2.cvtColor(p, cv2.COLOR_BGR2GRAY)
    # contours from a smoothed luminance so knit / weave textures don't turn into scribble
    smooth = cv2.bilateralFilter(gray, 9, 0.08, 6)
    ink = xdog(smooth, 1.8, 3.2, eps=-0.007, phi=90.0)          # scaled for 2× renders
    p = grade(p, gray, cold)
    yy, xx = np.mgrid[0:h, 0:w]
    hat = (((xx + yy) % 11) < 2.0).astype(np.float32)
    deep = np.clip((0.2 - gray) / 0.2, 0, 1)
    p = p * (1 - hatch * hat * deep)[..., None]
    p = p * (0.12 + 0.88 * ink[..., None])
    if alpha is not None:                                        # silhouette line
        a = alpha.astype(np.float32) / 255.0
        edge = cv2.dilate((a > 0.5).astype(np.uint8), np.ones((7, 7), np.uint8)) - (a > 0.5).astype(np.uint8)
        edge = cv2.GaussianBlur(edge.astype(np.float32), (0, 0), 1.2)
        p = p * (1 - np.clip(edge * 1.4, 0, 0.85))[..., None]
    r = rng(seed)
    grain = cv2.GaussianBlur(r.normal(0, 1, (h, w)).astype(np.float32), (0, 0), 0.9) * 0.022
    return np.clip(p + grain[..., None], 0, 1)


def vignette(p, amt=0.5):
    h, w = p.shape[:2]
    yy, xx = np.mgrid[0:h, 0:w].astype(np.float32)
    r = np.sqrt(((yy - h / 2) / h) ** 2 + ((xx - w / 2) / w) ** 2)
    return p * (1 - np.clip(r - 0.3, 0, 1) * amt)[..., None]


def do_portrait(path, cid):
    im = cv2.imread(path, cv2.IMREAD_UNCHANGED)
    rgb, a = im[..., :3], im[..., 3] if im.shape[2] == 4 else np.full(im.shape[:2], 255, np.uint8)
    h, w = rgb.shape[:2]
    bg = backdrop(h, w, cid)
    af = (a.astype(np.float32) / 255.0)[..., None]
    comp = (rgb.astype(np.float32) / 255.0) * af + bg * (1 - af)
    cold = 0.6 if "stranger" in cid else 0.0
    out = stylize((comp * 255).astype(np.uint8), a, cid, cold)
    out = vignette(out, 0.55)
    out = cv2.resize((out * 255).astype(np.uint8), (w // 2, h // 2), interpolation=cv2.INTER_AREA)
    cv2.imwrite(os.path.join(OUT, f"portrait_{cid}.png"), out)


def do_ill(path, cid):
    im = cv2.imread(path, cv2.IMREAD_UNCHANGED)
    if im.shape[2] != 4: return
    rgb, a = im[..., :3], im[..., 3]
    h, w = rgb.shape[:2]
    # fill the transparent area with the edge colour so the filters don't drag black into the silhouette
    filled = cv2.inpaint(rgb, (a < 8).astype(np.uint8), 3, cv2.INPAINT_TELEA) if (a < 8).mean() < 0.95 else rgb
    out = stylize(filled, a, cid + "ill", 0.6 if "stranger" in cid else 0.0, hatch=0.18)
    # alpha: slightly grown so the outline sits inside the image
    a2 = cv2.dilate(a, np.ones((5, 5), np.uint8))
    out = np.dstack([(out * 255).astype(np.uint8), a2])
    out = cv2.resize(out, (w // 2, h // 2), interpolation=cv2.INTER_AREA)
    cv2.imwrite(os.path.join(OUT, f"ill_{cid}.png"), out)


def main():
    if not os.path.isdir(RAW):
        sys.exit(f"no raw renders in {RAW} — run 'R. 인물 일러스트 원본 렌더' in Unity first")
    n = 0
    for p in sorted(glob.glob(os.path.join(RAW, "portrait_*.png"))):
        cid = os.path.basename(p)[len("portrait_"):-4]
        if "player_arms" in cid or (ONLY and cid not in ONLY): continue
        do_portrait(p, cid); n += 1; print("portrait", cid)
    for p in sorted(glob.glob(os.path.join(RAW, "ill_*.png"))):
        cid = os.path.basename(p)[len("ill_"):-4]
        if "player_arms" in cid or (ONLY and cid not in ONLY): continue
        do_ill(p, cid); n += 1; print("ill", cid)
    print(f"{n} images → {OUT}")


if __name__ == "__main__":
    main()
