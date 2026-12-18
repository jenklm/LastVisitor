"""
v0.5 cast — stylized "dark storybook" look (reference: hand-painted 3D, slightly large head, big tired eyes,
porcelain skin with rosy cheeks/nose and dark under-eye shadows, layered real garments, chunky leather shoes).

Built on the MakeHuman CC0 base (mhcore). Differences from mh_chars (v0.4):
  * proportions: head x1.15, eyes enlarged, slimmer limbs/neck
  * clothes are separate smoothed shells (no anatomy shows through) — jacket/coat/uniform with extruded hems,
    shirt with stand collar, vest, trousers with hem, apron sheet with frill; covered skin is deleted
  * shoes are real geometry (sole + upper), feet removed
  * hair is built from sculpted, tapered locks (plus a dark under-shell) instead of a helmet cap
  * painterly textures for skin, every garment and the hair locks
usage: python3 mh_style.py [ids...]
"""
import json, math, os, sys, random
import numpy as np
from PIL import Image

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE); sys.path.insert(0, os.path.dirname(HERE))
from mhcore import Base, build_body, OUR, J, MH, morph, target as mh_target
from paint import raster_maps, dilate, vnoise3, sstep, gauss2
from meshlib import Model
import mh_chars as V4
from mh_chars import (tri_list, vertex_normals, adjacency, landmarks, fore_t, Builder, fit_proxy, skin_uv_sample,
                      hair_coverage, _resolve)

ROOT = os.path.abspath(os.path.join(HERE, "..", ".."))
OUT = os.path.join(ROOT, "Build", "mh5")
os.makedirs(OUT + "/json", exist_ok=True); os.makedirs(OUT + "/tex", exist_ok=True)
C = lambda *v: np.array(v, np.float32)

# ------------------------------------------------------------------ cast
CAST = {
    "manager": dict(gender=1.0, age=38, muscle=0.4, weight=0.3, H=1.80, race={"asian": 0.9, "caucasian": 0.1},
                    targets={"head/head-oval": 0.6, "chin/chin-prominent-incr": 0.2, "nose/nose-scale-horiz-decr": 0.25,
                             "nose/nose-point-width-decr": 0.4, "l-cheek-bones-incr": 0.25, "r-cheek-bones-incr": 0.25,
                             "eyebrows/eyebrows-angle-down": 0.2, "mouth/mouth-scale-horiz-decr": 0.25, "neck/neck-scale-horiz-decr": 0.4},
                    skin=C(0.86, 0.74, 0.66), hair=C(0.07, 0.06, 0.06), hair_tip=C(0.16, 0.13, 0.12), iris=C(0.30, 0.20, 0.12),
                    style="sidepart", blush=0.5, shadow=0.55,
                    garments=dict(upper=dict(color=C(0.11, 0.13, 0.22), hem=0.17, flare=0.025, v=0.07, lapel=True, buttons=2,
                                             badge=C(0.78, 0.62, 0.28), pocket_sq=C(0.58, 0.10, 0.12)),
                                  vest=dict(color=C(0.07, 0.08, 0.13), buttons=4),
                                  shirt=dict(color=C(0.90, 0.88, 0.84), tie=C(0.48, 0.08, 0.10), collar=0.024),
                                  trousers=dict(color=C(0.11, 0.13, 0.22)),
                                  gloves=C(0.94, 0.93, 0.90), shoes=("Shoe_Black", "Rubber"))),
    "guest": dict(gender=1.0, age=35, muscle=0.4, weight=0.45, H=1.76, race={"asian": 0.9, "caucasian": 0.1},
                  targets={"head/head-square": 0.35, "chin/chin-width-incr": 0.2, "eyes/l-eye-bag-incr": 0.6, "eyes/r-eye-bag-incr": 0.6,
                           "mouth/mouth-angles-down": 0.35, "eyebrows/eyebrows-trans-down": 0.25, "nose/nose-scale-horiz-decr": 0.1,
                           "neck/neck-scale-horiz-decr": 0.25},
                  skin=C(0.82, 0.69, 0.58), hair=C(0.20, 0.13, 0.08), hair_tip=C(0.36, 0.25, 0.15), iris=C(0.30, 0.20, 0.11),
                  style="messy", blush=0.35, shadow=0.85, stubble=True,
                  garments=dict(upper=dict(color=C(0.42, 0.28, 0.17), hem=0.13, flare=0.03, open=True, corduroy=True),
                                shirt=dict(color=C(0.55, 0.56, 0.58), collar=0.02, untucked=0.07, open_collar=True),
                                trousers=dict(color=C(0.22, 0.30, 0.44), jeans=True),
                                watch=True, shoes=("Shoe_Sneaker", "Rubber_White"))),
    "cleaner": dict(gender=0.0, age=51, muscle=0.35, weight=0.62, H=1.58, race={"asian": 1.0},
                    targets={"head/head-round": 0.45, "head/head-age-incr": 0.7, "l-cheek-volume-incr": 0.35, "r-cheek-volume-incr": 0.35,
                             "eyebrows/eyebrows-angle-up": 0.6, "mouth/mouth-scale-horiz-decr": 0.2, "nose/nose-scale-horiz-decr": 0.1},
                    skin=C(0.86, 0.73, 0.64), hair=C(0.30, 0.28, 0.27), hair_tip=C(0.62, 0.60, 0.58), iris=C(0.24, 0.16, 0.10),
                    style="bun", blush=0.7, shadow=0.6, wrinkles=0.5,
                    garments=dict(upper=dict(color=C(0.36, 0.44, 0.50), hem=0.0, plaid=True, collar_white=True),
                                  skirt=dict(color=C(0.33, 0.40, 0.46), to=-0.06, flare=0.07, plaid=True),
                                  apron=dict(color=C(0.90, 0.88, 0.82)),
                                  scarf=C(0.58, 0.18, 0.16), legs=C(0.22, 0.20, 0.21),
                                  gloves=C(0.88, 0.68, 0.14), glove_len=0.42, shoes=("Shoe_Black", "Rubber"))),
    "stranger": dict(gender=0.7, age=29, muscle=0.3, weight=0.12, H=1.88, race={"asian": 0.85, "caucasian": 0.15},
                     targets={"head/head-oval": 0.7, "l-cheek-volume-decr": 0.5, "r-cheek-volume-decr": 0.5, "nose/nose-scale-horiz-decr": 0.3,
                              "mouth/mouth-scale-horiz-decr": 0.25, "neck/neck-scale-horiz-decr": 0.5},
                     skin=C(0.90, 0.88, 0.86), hair=C(0.03, 0.03, 0.035), hair_tip=C(0.10, 0.10, 0.12), iris=C(0.55, 0.58, 0.62),
                     style="veil", blush=0.15, shadow=0.9, pale=True,
                     garments=dict(upper=dict(color=C(0.06, 0.06, 0.07), hem=0.66, flare=0.09, coat=True, collar_up=0.06, buttons=6),
                                   trousers=dict(color=C(0.09, 0.09, 0.10)),
                                   shoes=("Leather_Black", "Rubber"))),
    "victim": dict(gender=1.0, age=42, muscle=0.5, weight=0.55, H=1.77, race={"asian": 0.95, "caucasian": 0.05},
                   targets={"head/head-rectangular": 0.45, "chin/chin-width-incr": 0.35, "forehead/forehead-scale-vert-incr": 0.3,
                            "eyebrows/eyebrows-trans-down": 0.2, "nose/nose-scale-horiz-decr": 0.05},
                   skin=C(0.84, 0.71, 0.61), hair=C(0.06, 0.05, 0.05), hair_tip=C(0.15, 0.13, 0.12), iris=C(0.22, 0.15, 0.10),
                   style="receding", blush=0.4, shadow=0.5, glasses=True, thick_brows=True,
                   garments=dict(upper=dict(color=C(0.38, 0.39, 0.41), hem=0.16, flare=0.025, v=0.075, lapel=True, buttons=2, pinstripe=True),
                                 shirt=dict(color=C(0.90, 0.90, 0.88), tie=C(0.10, 0.12, 0.26), collar=0.024, tie_clip=True),
                                 trousers=dict(color=C(0.38, 0.39, 0.41)),
                                 watch=True, shoes=("Shoe_Brown", "Rubber"))),
}


# ------------------------------------------------------------------ geometry helpers
def boundary_edges(tris):
    cnt = {}
    for t in tris:
        v = [c[0] for c in t]
        for a, b in ((v[0], v[1]), (v[1], v[2]), (v[2], v[0])):
            k = (min(a, b), max(a, b))
            cnt[k] = cnt.get(k, 0) + 1
    # keep the orientation of the single face
    out = []
    for t in tris:
        v = [c[0] for c in t]
        for a, b in ((v[0], v[1]), (v[1], v[2]), (v[2], v[0])):
            if cnt[(min(a, b), max(a, b))] == 1:
                out.append((a, b))
    return out


def taubin(P, nb, idx, it=20, lam=0.5, mu=-0.53):
    P = P.copy()
    idx = list(idx)
    sel = set(idx)
    nbs = {i: [j for j in nb[i] if j in sel] for i in idx}
    for k in range(it * 2):
        f = lam if k % 2 == 0 else mu
        Q = P.copy()
        for i in idx:
            n_ = nbs[i]
            if n_:
                Q[i] = P[i] + f * (P[n_].mean(axis=0) - P[i])
        P = Q
    return P


class Garment:
    """A shell made from a subset of body faces (body vertex indexing) plus extra extruded vertices."""
    def __init__(self, name, U, W, VT, tris):
        self.name = name
        self.P = U.copy(); self.W = W.copy(); self.UV = VT.copy()
        self.tris = list(tris)          # (vi, ti)

    def add_vertex(self, p, w, uv):
        self.P = np.vstack([self.P, p[None]]); self.W = np.vstack([self.W, w[None]]); self.UV = np.vstack([self.UV, np.array(uv)[None]])
        return len(self.P) - 1, len(self.UV) - 1

    def verts(self):
        return sorted({c[0] for t in self.tris for c in t})

    def extrude(self, pred, length, flare, rings=6, ellipse=None, weights=None, up=False, out_tilt=0.0):
        """Extrude boundary edges whose two vertices satisfy pred(vertex_index, position)."""
        be = [(a, b) for a, b in boundary_edges(self.tris) if pred(a, self.P[a]) and pred(b, self.P[b])]
        if not be: return
        uvmap = {}
        for t in self.tris:
            for vi, ti in t: uvmap.setdefault(vi, ti)
        verts = sorted({a for e in be for a in e})
        # connected components -> own centre (two trouser legs, ...)
        par = {v: v for v in verts}
        def find(v):
            while par[v] != v: par[v] = par[par[v]]; v = par[v]
            return v
        for a, b in be: par[find(a)] = find(b)
        comp = {}
        for v in verts: comp.setdefault(find(v), []).append(v)
        cen = {}
        for r_, vs in comp.items():
            c = self.P[vs].mean(axis=0)
            for v in vs: cen[v] = c
        ring = {v: [(v, uvmap[v])] for v in verts}
        for r in range(1, rings + 1):
            t = r / rings
            for v in verts:
                p0 = self.P[v]
                d = p0 - cen[v]; d[1] = 0
                dn = d / max(np.linalg.norm(d), 1e-6)
                p = p0 + np.array([0, (length if up else -length) * t, 0]) + dn * (flare * t ** 1.3 + out_tilt * t)
                if ellipse is not None and not up:   # relax toward a clean ellipse (no butt / crotch shapes)
                    ax, az, cz = ellipse
                    gx = 1 + flare * 4 * t
                    ex = p[0] / (ax * gx); ez = (p[2] - cz) / (az * gx)
                    r_ = math.sqrt(ex * ex + ez * ez)
                    k = min(1.0, t * 2.2)
                    if r_ > 1e-6:
                        q = np.array([p[0] / r_, p[1], cz + (p[2] - cz) / r_])
                        p = p + (q - p) * k * (0.9 if r_ < 1 else 0.5)
                w = weights(p, self.W[v], t) if weights else self.W[v]
                ring[v].append(self.add_vertex(p, w, self.UV[uvmap[v]] + np.array([0, -0.003 * t])))
        for a, b in be:
            for r in range(rings):
                a0, b0, a1, b1 = ring[a][r], ring[b][r], ring[a][r + 1], ring[b][r + 1]
                self.tris.append((b0, a0, a1))
                self.tris.append((b0, a1, b1))

    def finalize_uv(self):
        # extruded vertices use their own UV slot = vertex index (we stored UV rows at vertex index)
        pass


def remove_faces(tris, pred_face):
    return [t for t in tris if not pred_face(t)]


# ------------------------------------------------------------------ stylize proportions
def stylize(U, W, rig, spec):
    hs = spec.get("head_scale", 1.15)
    piv = rig["neck"].copy()
    wh = W[:, J["Head"]] + W[:, J["Eyes"]]
    k = 1 + (hs - 1) * sstep(0.25, 0.95, wh)
    U = piv + (U - piv) * k[:, None]
    for side in ("L", "R"):
        rig["eye" + side] = piv + (rig["eye" + side] - piv) * hs
    rig["eyesAbs"] = (rig["eyeL"] + rig["eyeR"]) / 2
    es = spec.get("eye_scale", 1.18)
    for side in ("L", "R"):
        c = rig["eye" + side]
        d = np.linalg.norm(U - c, axis=1)
        f = 1 + (es - 1) * (1 - sstep(0.012, 0.034, d)) * (U[:, 2] > c[2] - 0.02)
        U = c + (U - c) * f[:, None]
    spec["_hs"] = hs; spec["_es"] = es; spec["_piv"] = piv
    return U, rig


# ------------------------------------------------------------------ painting
def painterly(P, N, base, seed, amt=1.0):
    """Hand-painted value variation: broad strokes + light from above + darker undersides."""
    strokes = 0.06 * vnoise3(P * C(1, 0.6, 1), 40, seed) + 0.04 * vnoise3(P, 130, seed + 1) + 0.025 * vnoise3(P * C(0.4, 1, 0.4), 700, seed + 2)
    light = 0.10 * np.clip(N[..., 1], -1, 1) + 0.04 * np.clip(N[..., 2], 0, 1)
    under = -0.12 * np.clip(-N[..., 1], 0, 1)
    v = 1 + amt * (strokes + light + under)
    return base[None, None] * v[..., None]


def skin_paint(P, N, Wm, mask, L, rig, spec):
    x, y, z = P[..., 0], P[..., 1], P[..., 2]
    sk = painterly(P, N, spec["skin"], 3, 0.6)
    u = x; v = y - L["eyeY"]
    frontF = (z > L["eyeZ"] - 0.07).astype(np.float32)
    rosy = C(0.85, 0.42, 0.40)
    blush = spec["blush"]
    red = np.zeros_like(x)
    for sx in (-1, 1):
        red += 1.0 * gauss2(u, v, sx * 0.045, -0.032, 0.024, 0.018) * frontF
    red += 0.9 * gauss2(u, y, 0, L["noseY"], 0.011, 0.012) * frontF
    red += 0.6 * ((np.abs(x) > L["headHalfW"] - 0.03) & (np.abs(v) < 0.04))
    # knuckles / knees / elbows a little rosy (storybook skin)
    for s in ("L", "R"):
        red += 0.6 * np.exp(-np.sum((P - rig["knee" + s]) ** 2, axis=-1) / 0.03 ** 2)
        red += 0.4 * np.exp(-np.sum((P - rig["wrist" + s]) ** 2, axis=-1) / 0.05 ** 2) * (np.abs(fore_t(P, s, rig) - 1.05) < 0.1)
    a = np.clip(red * blush * 0.35, 0, 0.5)[..., None]
    sk = sk * (1 - a) + rosy[None, None] * a
    if spec.get("pale"):
        sk = sk * 0.9 + C(0.70, 0.74, 0.80)[None, None] * 0.1
    # dark, tired under-eye shadows (signature of the reference style)
    sh = np.zeros_like(x)
    for sx in (-1, 1):
        sh += gauss2(u, v, sx * L["eyeX"], -spec["_eyeR"] - 0.004, 0.015, 0.0045)
        sh += 0.35 * gauss2(u, v, sx * (L["eyeX"] + 0.012), 0.002, 0.008, 0.01)
    shc = C(0.45, 0.30, 0.36)
    a = np.clip(sh * spec["shadow"] * 0.3, 0, 0.4)[..., None] * frontF[..., None]
    sk = sk * (1 - a) + shc[None, None] * a
    # lid crease + eyeliner on the lid margins (points right at the eyeball rim)
    for s in ("L", "R"):
        c = rig["eye" + s]
        d = np.linalg.norm(P - c, axis=-1)
        R = spec["_eyeR"]
        rim = np.exp(-((d - R - 0.0012) / 0.0016) ** 2) * (z > c[2] - 0.004)
        upper = (y > c[1] - 0.002).astype(np.float32)
        a = np.clip(rim * (0.5 + 0.45 * upper), 0, 0.92)[..., None]
        sk = sk * (1 - a) + C(0.12, 0.07, 0.07)[None, None] * a
        crease = np.exp(-((d - R - 0.006) / 0.0022) ** 2) * (y > c[1] + 0.004) * (z > c[2] - 0.01)
        sk = sk * (1 - 0.18 * crease[..., None])
    # lips: small, soft red
    mw = 0.019
    lu = u / mw; lm = y - L["mouthY"]
    ld = lu ** 2 + (lm / np.where(lm > 0, 0.0062, 0.0078)) ** 2
    lips = (1 - sstep(0.5, 1.0, ld)) * frontF * (z > L["lipZ"] - 0.02)
    lipc = C(0.74, 0.36, 0.36) if spec["gender"] < 0.5 else C(0.68, 0.40, 0.38)
    a = (lips * 0.75)[..., None]
    sk = sk * (1 - a) + lipc[None, None] * a
    ml = np.exp(-(lm / 0.0011) ** 2) * (1 - sstep(0.6, 1.0, np.abs(lu))) * frontF
    sk = sk * (1 - 0.55 * ml[..., None])
    # wrinkles
    if spec.get("wrinkles"):
        w = spec["wrinkles"]
        fh = (v > 0.035) & (v < 0.075)
        sk = sk * (1 - (0.05 * w * (np.sin(v * 850) > 0.86) * fh * frontF)[..., None])
        for sx in (-1, 1):
            dd = np.abs((u - sx * 0.022) - sx * (L["noseY"] - y) * 0.45)
            nl = np.exp(-(dd / 0.0022) ** 2) * (y < L["noseY"]) * (y > L["mouthY"] - 0.012) * frontF
            sk = sk * (1 - 0.12 * w * nl[..., None])
    if spec.get("stubble"):
        jaw = sstep(L["mouthY"] + 0.02, L["mouthY"] - 0.004, y) * sstep(L["chinY"] - 0.07, L["chinY"] - 0.035, y)
        lipup = gauss2(u, y, 0, (L["noseY"] + L["mouthY"]) / 2, 0.02, 0.006)
        st = np.clip(np.maximum(jaw, lipup), 0, 1) * (z > L["headZc"] - 0.02) * (1 - lips)
        dots = np.clip(0.5 + 1.5 * vnoise3(P, 7000, 7), 0, 1)
        st = st * (0.5 + 0.5 * dots) * 0.5
        sk = sk * (1 - 0.3 * st[..., None])
    # eyebrows: soft painted strokes
    br = np.zeros_like(x)
    for sx in (-1, 1):
        au = np.abs(u)
        tt = np.clip((au - 0.010) / 0.048, 0, 1)
        tilt = {"cleaner": 0.007, "guest": -0.003, "manager": -0.001}.get(spec["key"], 0.0)
        yb = 0.025 + 0.006 * np.sin(np.pi * tt) + tilt * (1 - tt) - 0.003 * tt
        thk = (0.0062 if spec.get("thick_brows") else 0.0045) * (1 - 0.55 * tt)
        dv = np.abs(v - yb) / thk
        b = (np.sign(u) == sx) * (1 - sstep(0.5, 1.0, dv)) * sstep(0.008, 0.018, au) * (1 - sstep(0.048, 0.06, au)) * frontF
        br = np.maximum(br, b)
    strands = np.clip(0.55 + 0.9 * vnoise3(P * C(0.25, 1.0, 1.0), 9000, 11), 0, 1)
    a = (br * (0.5 + 0.4 * strands))[..., None]
    sk = sk * (1 - a) + (spec["hair"] * 0.9)[None, None] * a
    # scalp under the hair locks
    cov = hair_coverage(P, Wm, L, spec)
    sk = sk * (1 - 0.9 * cov[..., None]) + (spec["hair"] * 0.7)[None, None] * 0.9 * cov[..., None]
    # gloves / stockings painted on the remaining skin
    g = spec["garments"]
    seg = np.argmax(Wm, axis=-1)
    if g.get("gloves") is not None:
        t = np.where(x < 0, fore_t(P, "L", rig), fore_t(P, "R", rig))
        isFA = (seg == J["ForeArmL"]) | (seg == J["ForeArmR"])
        gl = isFA & (t > 1.0 - g.get("glove_len", 0.0) - 0.02)
        gc = painterly(P, N, g["gloves"], 17, 0.8)
        sk = np.where(gl[..., None], gc, sk)
    if g.get("legs") is not None:
        isLeg = (seg >= J["ThighL"])
        lc = painterly(P, N, g["legs"], 19, 0.6)
        sk = np.where(isLeg[..., None], lc * (1 + 0.05 * np.sin(y * 900)[..., None] * 0.2), sk)
    return dilate(np.clip(sk * 255, 0, 255), mask, 16)


def cloth_paint(name, P, N, Wm, mask, L, rig, spec, S=1024):
    g = spec["garments"]
    x, y, z = P[..., 0], P[..., 1], P[..., 2]
    front = (N[..., 2] > 0.15) & (z > L["headZc"] - 0.4)
    if name == "shirt":
        o = g["shirt"]
        col = painterly(P, N, o["color"], 31, 0.7)
        col = col * (1 + 0.025 * np.sin(x * 1400)[..., None])        # fine stripe
        if o.get("tie") is not None:
            tl = L["collarY"] + 0.005; te = L["hipY"] + 0.075
            tw = 0.010 + 0.014 * np.clip((tl - y) / (tl - te), 0, 1)
            tie = (np.abs(x) < tw) & (y < tl) & (y > te) & front
            tc = painterly(P, N, o["tie"], 33, 0.8) * (1 + 0.06 * np.sin((x + y) * 1100))[..., None]
            col = np.where(tie[..., None], tc, col)
            knot = (np.abs(x) < 0.014) & (y < tl) & (y > tl - 0.024) & front
            col = np.where(knot[..., None], tc * 0.85, col)
            edge = tie & (np.abs(np.abs(x) - tw) < 0.0015)
            col = np.where(edge[..., None], col * 0.7, col)
            if o.get("tie_clip"):
                cl = (np.abs(x) < 0.02) & (np.abs(y - (L["chestY"] - 0.03)) < 0.0022) & front
                col = np.where(cl[..., None], C(0.78, 0.64, 0.30)[None, None], col)
        # buttons down the placket
        for i in range(7):
            by = L["collarY"] - 0.03 - i * 0.07
            b = (x ** 2 + (y - by) ** 2 < 0.0035 ** 2) & front
            col = np.where(b[..., None], col * 0.75, col)
    elif name == "vest":
        o = g["vest"]
        col = painterly(P, N, o["color"], 35, 0.8)
        for i in range(o.get("buttons", 4)):
            by = L["chestY"] - 0.035 - i * 0.04
            b = (x ** 2 + (y - by) ** 2 < 0.0045 ** 2) & front
            col = np.where(b[..., None], C(0.62, 0.50, 0.24)[None, None], col)
    elif name == "upper":
        o = g["upper"]
        col = painterly(P, N, o["color"], 37, 0.9)
        if o.get("corduroy"):
            col = col * (1 + 0.10 * np.sin(x * 2100 + 2 * np.sin(y * 40)))[..., None]
        if o.get("pinstripe"):
            col = col * (1 + 0.06 * (np.sin(x * 520) > 0.97))[..., None]
        if o.get("plaid"):
            pl = 0.5 * (np.sin(x * 260) > 0.6) + 0.5 * (np.sin(y * 260) > 0.6)
            col = col * (1 - 0.12 * pl)[..., None] + C(0.9, 0.9, 0.9)[None, None] * (0.04 * ((np.sin(x * 260) > 0.92) | (np.sin(y * 260) > 0.92)))[..., None]
        # seams (shoulders, sides) and stitch lines
        side = np.abs(np.abs(z - L["headZc"]) - 0.0) < 0.0  # placeholder
        seam = (np.abs(x) > 0.05) & (np.abs(N[..., 0]) > 0.85) & (np.abs(N[..., 2]) < 0.3)
        col = np.where(seam[..., None], col * 0.82, col)
        if o.get("lapel"):
            vb = L["chestY"] - o.get("v", 0.06); col_y = L["collarY"]
            vw = 0.085 * np.clip((y - vb) / (col_y - vb), 0, 1)
            lap = (np.abs(x) >= vw) & (np.abs(x) < vw + 0.024) & (y > vb - 0.01) & (y < col_y + 0.02) & front
            col = np.where(lap[..., None], col * 0.82, col)
            ed = (np.abs(np.abs(x) - vw - 0.024) < 0.0012) & (y > vb - 0.01) & (y < col_y + 0.02) & front
            col = np.where(ed[..., None], col * 0.65, col)
        nb = o.get("buttons", 0)
        for i in range(nb):
            if o.get("coat"):
                by = L["chestY"] - 0.0 - i * 0.075
                for bx in (-0.045, 0.045):
                    b = ((x - bx) ** 2 + (y - by) ** 2 < 0.0055 ** 2) & front
                    col = np.where(b[..., None], C(0.02, 0.02, 0.02)[None, None], col)
            else:
                by = L["chestY"] - o.get("v", 0.06) - 0.025 - i * 0.07
                b = (x ** 2 + (y - by) ** 2 < 0.0055 ** 2) & front
                col = np.where(b[..., None], C(0.03, 0.03, 0.03)[None, None], col)
        for sx in (-1, 1):      # pocket flaps
            pk = (np.abs(x - sx * 0.105) < 0.045) & (np.abs(y - (L["waistY"] - 0.07)) < 0.0018) & front
            col = np.where(pk[..., None], col * 0.6, col)
        if o.get("pocket_sq") is not None:
            ps = (np.abs(x + 0.1) < 0.02) & (y > L["chestY"]) & (y < L["chestY"] + 0.014) & front
            col = np.where(ps[..., None], C(*o["pocket_sq"])[None, None], col)
        if o.get("badge") is not None:
            bd = (np.abs(x - 0.1) < 0.028) & (np.abs(y - (L["chestY"] + 0.008)) < 0.008) & front
            col = np.where(bd[..., None], o["badge"][None, None] * (1 + 0.1 * np.sin(x * 900))[..., None], col)
        if o.get("collar_white"):
            cw = (y > L["collarY"] - 0.03) & (np.abs(x) < 0.075) & front
            col = np.where(cw[..., None], painterly(P, N, C(0.92, 0.9, 0.86), 39, 0.5), col)
        if g.get("apron") is not None:      # apron straps over the shoulders
            for sx in (-1, 1):
                st = (np.abs(x - sx * 0.085) < 0.012) & (y > L["chestY"] - 0.01) & (np.argmax(Wm, -1) == J["Torso"])
                col = np.where(st[..., None], painterly(P, N, g["apron"]["color"], 41, 0.5), col)
        if g.get("watch"):
            wt = (x < 0) & (np.abs(fore_t(P, "L", rig) - 0.95) < 0.02)
            col = np.where(wt[..., None], C(0.14, 0.12, 0.10)[None, None], col)
    elif name == "trousers":
        o = g["trousers"]
        col = painterly(P, N, o["color"], 43, 0.8)
        if o.get("jeans"):
            col = col * (1 + 0.05 * vnoise3(P * C(1, 0.15, 1), 3000, 44))[..., None]
            fade = np.exp(-((y - (L["kneeY"] + 0.12)) / 0.12) ** 2) * front
            col = col * (1 + 0.18 * fade)[..., None]
        else:
            for sx in (-1, 1):
                cr = (np.abs(x - sx * 0.1) < 0.0022) & front & (y < L["hipY"] - 0.08)
                col = np.where(cr[..., None], col * 0.8, col)
        belt = (y > L["hipY"] + 0.04) & (y < L["hipY"] + 0.07)
        col = np.where(belt[..., None], C(0.10, 0.07, 0.05)[None, None], col)
        bk = belt & front & (np.abs(x) < 0.015)
        col = np.where(bk[..., None], C(0.7, 0.6, 0.35)[None, None], col)
    else:
        col = np.ones(P.shape) * 0.5
    img = dilate(np.clip(col * 255, 0, 255), mask, 14)
    return Image.fromarray(img.astype(np.uint8)).resize((S, S), Image.LANCZOS)


# ------------------------------------------------------------------ hair locks
def lock_texture(spec, path):
    W_, H_ = 128, 512
    u = np.linspace(0, 1, W_)[None, :].repeat(H_, 0); v = np.linspace(0, 1, H_)[:, None].repeat(W_, 1)
    rng = np.random.default_rng(7)
    st = np.zeros((H_, W_))
    for k in range(7):
        f = rng.uniform(6, 30); ph = rng.uniform(0, 6.28)
        st += np.sin(u * f * 6.28 + ph + 0.8 * np.sin(v * 5 + k)) / (k + 1)
    root, tip = spec["hair"], spec["hair_tip"]
    col = root[None, None] * (1 - v[..., None] ** 1.3) + tip[None, None] * (v[..., None] ** 1.3)
    col = col * (1 + 0.22 * st[..., None] / 2.6)
    edge = np.exp(-((u - 0.5) / 0.42) ** 8)                          # darker edges = sculpted clump look
    col = col * (0.62 + 0.38 * edge[..., None])
    hl = np.exp(-((u - 0.38) / 0.08) ** 2) * np.exp(-((v - 0.35) / 0.2) ** 2) * 0.35
    col = col + hl[..., None] * (tip[None, None] * 0.8 + 0.06)
    Image.fromarray((np.clip(col, 0, 1) * 255).astype(np.uint8)).save(path)


def head_ellipsoid(U, body_idx, L):
    P = U[body_idx]
    hp = P[(P[:, 1] > L["eyeY"] - 0.01)]
    cx = 0.0
    cy = L["eyeY"] + 0.015
    cz = L["headZc"]
    rx = np.abs(hp[:, 0]).max()
    ry = L["headTop"] - cy
    rz = (hp[:, 2].max() - hp[:, 2].min()) / 2
    return np.array([cx, cy, cz]), np.array([rx, ry, rz])


def lock_mesh(roots, dirs, lengths, widths, C0, Rr, gravity, curl, rng, segs=9, sides=6, stick=0.65, below=None):
    """Sweep tapered, flattened tubes over the head ellipsoid. Returns pts, uvs, tris (local indexing)."""
    pts, uvs, tris = [], [], []
    gl = gravity if hasattr(gravity, '__len__') else [gravity] * len(roots)
    for p0, d0, Lh, w0, gravity in zip(roots, dirs, lengths, widths, gl):
        path = [p0]; p = p0.copy(); d = d0 / np.linalg.norm(d0)
        step = Lh / segs
        cphase = rng.uniform(0, 6.28)
        for s in range(segs):
            t = (s + 1) / segs
            d = d + np.array([0, -gravity * t, 0]) + curl * np.array([math.cos(cphase + t * 4), 0, math.sin(cphase + t * 4)]) * 0.3
            d /= np.linalg.norm(d)
            p = p + d * step
            # stay on / just outside the skull while above the jaw line
            q = (p - C0) / Rr; r = np.linalg.norm(q)
            if below is None or p[1] > below:
                p = C0 + q / r * Rr * (1.035 + 0.025 * t)          # comb the lock along the skull
                n = q / r
                d = d - n * np.dot(d, n) * stick
                d /= np.linalg.norm(d)
            elif r < 1.04:
                p = C0 + q / r * Rr * 1.04
            path.append(p.copy())
        path = np.array(path)
        base = len(pts)
        for i, c in enumerate(path):
            t = i / segs
            tg = path[min(i + 1, segs)] - path[max(i - 1, 0)]; tg /= max(np.linalg.norm(tg), 1e-6)
            n = (c - C0); n -= tg * np.dot(n, tg); n /= max(np.linalg.norm(n), 1e-6)
            b = np.cross(tg, n)
            w = w0 * (1 - 0.82 * t ** 1.25) + 0.0006
            h = w * 0.34
            for k in range(sides):
                a = 2 * math.pi * k / sides
                off = b * math.cos(a) * w + n * math.sin(a) * h
                pts.append(c + off); uvs.append((k / sides, t))
        for i in range(segs):
            for k in range(sides):
                a = base + i * sides + k; b_ = base + i * sides + (k + 1) % sides
                c_ = a + sides; d_ = b_ + sides
                tris.append((a, c_, b_)); tris.append((b_, c_, d_))
    return np.array(pts), np.array(uvs), tris


def build_hair(U, VN, W, body_idx, L, spec, rng):
    st = spec["style"]
    C0, Rr = head_ellipsoid(U, body_idx, L)
    cov = hair_coverage(U[None], W[None], L, spec)[0]
    cand = [i for i in body_idx if cov[i] > 0.85]
    # poisson-ish root sampling
    rng_py = random.Random(13)
    rng_py.shuffle(cand)
    roots = []
    mind = {"sidepart": 0.016, "messy": 0.018, "bun": 0.02, "veil": 0.016, "receding": 0.017}[st]
    for i in cand:
        p = U[i]
        if all(np.sum((p - q) ** 2) > mind * mind for q in roots[-400:]):
            roots.append(p.copy())
    roots = np.array(roots)
    dirs, lens, wids, gravs = [], [], [], []
    part_x = -0.03
    bun_c = np.array([0, L["eyeY"] + 0.05, L["headZc"] - Rr[2] * 1.05])
    for p in roots:
        q = (p - C0) / Rr; n = q / np.linalg.norm(q)
        if st == "sidepart":
            side = 1 if p[0] > part_x else -1
            d = np.array([side * 0.8, -0.15, -0.55]) if p[2] > C0[2] - 0.03 else np.array([side * 0.3, -0.7, -0.6])
            if p[1] > C0[1] + Rr[1] * 0.75 and p[2] > C0[2]: d = np.array([side * 0.9, 0.1, -0.2])
            Lh = rng.uniform(0.08, 0.12); w = rng.uniform(0.015, 0.021)
        elif st == "messy":
            d = n * 0.5 + np.array([rng.uniform(-0.6, 0.6), -0.4, rng.uniform(-0.6, 0.3)])
            if p[2] > C0[2] + Rr[2] * 0.4: d = np.array([rng.uniform(-0.5, 0.5), -0.7, 0.35])   # fringe falls on the forehead
            Lh = rng.uniform(0.05, 0.09); w = rng.uniform(0.015, 0.02)
        elif st == "bun":
            d = bun_c - p; d[1] += 0.01
            Lh = min(np.linalg.norm(bun_c - p) * 1.05, 0.16); w = rng.uniform(0.012, 0.016)
        elif st == "veil":
            if p[2] > C0[2] + Rr[2] * 0.3 and 0.0 < p[0] < 0.05:     # fringe sweeping over the right eye
                d = np.array([0.3, -0.9, 0.25]); Lh = rng.uniform(0.09, 0.13)
            elif p[2] > C0[2] + Rr[2] * 0.3:                         # rest of the front: swept to the side and back
                d = np.array([np.sign(p[0] + 1e-3) * 0.9, -0.1, -0.5]); Lh = rng.uniform(0.07, 0.1); gravs.append(0.15)
            else:
                d = np.array([np.sign(p[0]) * 0.25, -0.95, -0.15]); Lh = rng.uniform(0.20, 0.30)
            w = rng.uniform(0.011, 0.015)
        else:   # receding: short, combed back
            d = np.array([np.sign(p[0]) * 0.25, -0.2, -0.95]); Lh = rng.uniform(0.04, 0.065); w = rng.uniform(0.013, 0.018)
        d = d - n * np.dot(d, n) * 0.7
        dirs.append(d); lens.append(Lh); wids.append(w)
        if len(gravs) < len(dirs): gravs.append(None)
    grav0 = {"sidepart": 0.25, "messy": 0.5, "bun": 0.05, "veil": 0.9, "receding": 0.2}[st]
    grav = [grav0 if gv is None else gv for gv in gravs]
    curl = {"messy": 0.9, "sidepart": 0.15}.get(st, 0.1)
    below = L["chinY"] + 0.02 if st == "veil" else None
    P, UV, T = lock_mesh(roots + (roots - C0) * 0.01, dirs, lens, wids, C0, Rr, grav, curl, rng, below=below)
    return P, UV, T, C0, Rr, bun_c


# ------------------------------------------------------------------ main
def build_char(B, key):
    spec = dict(CAST[key]); spec["key"] = key
    spec["targets"] = {_resolve(k): v for k, v in spec["targets"].items()}
    spec["targets"]["expression/units/asian/mouth-compression"] = 0.45
    spec["outfit"] = {}    # mh_chars helpers expect this
    U, W, rig, s = build_body(B, spec)
    U, rig = stylize(U, W, rig, spec)
    body_tris = tri_list(B, "body")
    n = len(U)
    nb = adjacency(body_tris, n)
    body_idx = B.group_verts("body")
    VN = vertex_normals(U, body_tris)
    L = landmarks(B, U, rig)
    g = spec["garments"]
    rng = np.random.default_rng(abs(hash(key)) % 1000)

    # ---- eyes (needed for the eyeliner radius)
    Vmh = morph(B, spec)
    floor = Vmh[B.group_verts("body"), 1].min()
    EP, EVT, EF = fit_proxy(os.path.join(MH, "eyes/high-poly/high-poly.mhclo"), Vmh)
    EP = (EP - np.array([0, floor, 0])) * s; EP[:, 0] *= -1
    EP = spec["_piv"] + (EP - spec["_piv"]) * spec["_hs"]
    for side in ("L", "R"):
        c = rig["eye" + side]
        sel = (np.sign(EP[:, 0]) == np.sign(c[0]))
        EP[sel] = c + (EP[sel] - c) * spec["_es"]
    spec["_eyeR"] = float(np.median(np.linalg.norm(EP[np.sign(EP[:, 0]) == np.sign(rig["eyeL"][0])] - rig["eyeL"], axis=1))) * 0.98

    # ---- maps on the rest pose (shared UV layout for skin + garments)
    S = 2048
    tv = np.array([[c[0] for c in t] for t in body_tris]); tt = np.array([[c[1] for c in t] for t in body_tris])
    P, Nm, Wm, mask = raster_maps(B.VT[tt], U[tv], VN[tv], W[tv], S)

    # ---- vertex classification
    x, y, z = U[:, 0], U[:, 1], U[:, 2]
    seg = np.argmax(W, axis=1)
    isHead = (seg == J["Head"]) | (seg == J["Eyes"])
    isTorso = seg == J["Torso"]
    isUA = (seg == J["UpperArmL"]) | (seg == J["UpperArmR"])
    isFA = (seg == J["ForeArmL"]) | (seg == J["ForeArmR"])
    isLeg = seg >= J["ThighL"]
    tfa = np.where(x < 0, fore_t(U, "L", rig), fore_t(U, "R", rig))
    collar = L["collarY"]
    front = VN[:, 2] > 0.2
    inbody = np.zeros(n, bool); inbody[body_idx] = True

    def face_all(t, m): return all(m[c[0]] for c in t)
    def face_any(t, m): return any(m[c[0]] for c in t)

    garments = []          # (Garment, material, hides_mask)
    hidden = np.zeros(n, bool)

    def make(name, vmask, offset, smooth_it, hide=True, cut=None):
        tris = [t for t in body_tris if face_all(t, vmask)]
        if cut is not None: tris = [t for t in tris if not face_all(t, cut)]
        Gm = Garment(name, U, W, B.VT, tris)
        vs = Gm.verts()
        Gm.P = taubin(Gm.P, nb, vs, smooth_it)
        GN = vertex_normals(Gm.P, tris)
        Gm.P[vs] += GN[vs] * offset
        if hide:
            # interior verts only (keep a 1-ring at the garment border so no gaps open)
            be = boundary_edges(tris)
            border = {a for e in be for a in e}
            ring = set(border)
            for b_ in border: ring.update(nb[b_])
            for v in vs:
                if v not in ring: hidden[v] = True
        return Gm

    # ---- shirt (+ stand collar)
    if "shirt" in g:
        o = g["shirt"]
        m = inbody & (isTorso | isUA | (isFA & (tfa < 0.975))) & (y < collar + 0.012) & (y > L["hipY"] - o.get("untucked", 0.0) - 0.01)
        sh = make("shirt", m, 0.004, 10)
        sh.extrude(lambda v, p: p[1] > collar - 0.01 and abs(p[0]) < 0.12, o.get("collar", 0.022), 0.004, rings=3, up=True, out_tilt=0.004)
        garments.append((sh, f"T:NPC_{key}_Shirt"))
    if "vest" in g:
        m = inbody & isTorso & (y < L["shY"] - 0.02) & (y > L["hipY"] + 0.02)
        vb = L["chestY"] - g["upper"].get("v", 0.06)
        vw = lambda yy: 0.05 * np.clip((yy - (vb - 0.05)) / (collar - vb + 0.05), 0, 1)
        cut = front & (np.abs(x) < vw(y)) & (y > vb - 0.05)
        ve = make("vest", m, 0.008, 12, cut=cut)
        garments.append((ve, f"T:NPC_{key}_Vest"))

    # ---- trousers
    if "trousers" in g:
        m = inbody & (isLeg | (isTorso & (y < L["hipY"] + 0.07))) & (y > L["ankleY"] + 0.01)
        tr = make("trousers", m, 0.008, 30)
        # straight legs: push out to tubes
        for sdx in ("L", "R"):
            sel = [v for v in tr.verts() if seg[v] == J["Thigh" + sdx]]
            tr.P = V4._tube(tr.P, np.array(sel, int), rig["hip" + sdx], rig["knee" + sdx], 0.08, 0.062, 0.9) if sel else tr.P
            sel = [v for v in tr.verts() if seg[v] == J["Shin" + sdx]]
            tr.P = V4._tube(tr.P, np.array(sel, int), rig["knee" + sdx], rig["ankle" + sdx] + np.array([0, 0.03, 0]), 0.06, 0.056, 1.0) if sel else tr.P
        tr.extrude(lambda v, p: p[1] < L["ankleY"] + 0.06, 0.03, 0.008, rings=2)
        garments.append((tr, f"T:NPC_{key}_Trousers"))

    # ---- upper (jacket / coat / uniform)
    o = g["upper"]
    top = collar + (0.0 if not o.get("coat") else 0.01)
    m = inbody & (isTorso | isUA | (isFA & (tfa < 0.955))) & (y < top) & (y > L["hipY"] - 0.01)
    cut = None
    if o.get("open"):
        cut = front & (np.abs(x) < 0.07) & isTorso
    elif o.get("lapel"):
        vb = L["chestY"] - o.get("v", 0.06)
        vw = 0.08 * np.clip((y - vb) / (collar - vb), 0, 1)
        cut = front & (np.abs(x) < vw) & (y > vb) & isTorso
    up = make("upper", m, 0.014 if not o.get("coat") else 0.019, 18, cut=cut)
    # boxy, no waist
    band = [v for v in up.verts() if abs(U[v, 1] - L["chestY"]) < 0.02 and isTorso[v]]
    bx = np.abs(up.P[band, 0]).max() * 0.93; zf, zb = np.percentile(up.P[band, 2], 98), np.percentile(up.P[band, 2], 2)
    cz = (zf + zb) / 2; az = (zf - zb) / 2
    for v in up.verts():
        if isTorso[v] and U[v, 1] < L["chestY"]:
            k = np.clip((L["chestY"] - U[v, 1]) / 0.12, 0, 1)
            ex = up.P[v, 0] / bx; ez = (up.P[v, 2] - cz) / az
            r = math.sqrt(ex * ex + ez * ez)
            if r < 1:
                sc = 1 + (1 / max(r, 1e-3) - 1) * k * 0.8
                up.P[v, 0] *= sc; up.P[v, 2] = cz + (up.P[v, 2] - cz) * sc
    # sleeves: straight tubes
    for sdx in ("L", "R"):
        sel = np.array([v for v in up.verts() if seg[v] == J["UpperArm" + sdx]], int)
        if len(sel): up.P = V4._tube(up.P, sel, rig["shoulder" + sdx] + (rig["elbow" + sdx] - rig["shoulder" + sdx]) * 0.2, rig["elbow" + sdx], 0.056, 0.05, 0.9)
        sel = np.array([v for v in up.verts() if seg[v] == J["ForeArm" + sdx]], int)
        if len(sel): up.P = V4._tube(up.P, sel, rig["elbow" + sdx], rig["wrist" + sdx], 0.048, 0.045, 0.9)
    hem = o.get("hem", 0.0)

    def hem_w(p, w0, t):
        w = np.zeros(len(OUR))
        k = sstep(L["hipY"] - 0.25, L["hipY"] + 0.02, p[1])
        side = sstep(-0.03, 0.03, p[0])
        w[J["Torso"]] = k + (1 - k) * 0.4
        w[J["ThighL"]] = (1 - k) * 0.6 * (1 - side); w[J["ThighR"]] = (1 - k) * 0.6 * side
        return w
    if hem > 0:
        up.extrude(lambda v, p: v < n and isTorso[v] and p[1] < L["hipY"] + 0.03, hem, o.get("flare", 0.03), rings=max(3, int(hem / 0.05)),
                   ellipse=(bx * 1.02, az * 1.05, cz), weights=hem_w)
    if o.get("collar_up"):
        up.extrude(lambda v, p: p[1] > top - 0.015 and abs(p[0]) < 0.12, o["collar_up"], 0.012, rings=4, up=True, out_tilt=0.006)
    garments.append((up, f"T:NPC_{key}_Upper"))

    # ---- skirt (cleaner) from the uniform hem
    if "skirt" in g:
        so = g["skirt"]
        cutY = L["kneeY"] + so["to"]
        up.extrude(lambda v, p: v < n and isTorso[v] and p[1] < L["hipY"] + 0.03, L["hipY"] - cutY, so["flare"], rings=8,
                   ellipse=(bx * 1.05, az * 1.1, cz), weights=hem_w)
        hidden[(y > cutY + 0.04) & (y < L["hipY"] + 0.02) & inbody & (isLeg | isTorso)] = True

    # ---- body (visible skin only)
    if "trousers" in g or "skirt" in g:
        pass
    hidden[inbody & (y < L["ankleY"] + 0.012)] = True        # feet -> shoes
    body_keep = [t for t in body_tris if not face_all(t, hidden)]
    # ---- textures
    skin = skin_paint(P, Nm, Wm, mask, L, rig, spec)
    Image.fromarray(skin.astype(np.uint8)).save(f"{OUT}/tex/NPC_{key}_Body.png")
    for Gm, mat in garments:
        img = cloth_paint(Gm.name, P, Nm, Wm, mask, L, rig, spec)
        img.save(f"{OUT}/tex/{mat[2:]}.png")

    bld = Builder()
    VN2 = vertex_normals(U, body_tris)
    bld.add(f"T:NPC_{key}_Body", U, VN2, B.VT, W, body_keep, track=True)
    blink = np.zeros_like(U)
    for side in ("left", "right"):
        i_, d_ = mh_target(f"expression/units/asian/eye-{side}-closure")
        blink[i_] += d_
    blink = blink * s * spec["_hs"] * spec["_es"]; blink[:, 0] *= -1
    bld.add_shape("blink", blink)
    for Gm, mat in garments:
        GN = vertex_normals(Gm.P, Gm.tris)
        # garment UVs: body faces keep the body UV (ti), extruded verts index their own UV row (= vertex index)
        bld.add(mat, Gm.P, GN, Gm.UV, Gm.W, Gm.tris)

    # ---- apron sheet (cleaner)
    if "apron" in g:
        add_apron(bld, up, L, spec, key, g)

    # ---- shoes
    add_shoes(bld, U, body_idx, L, rig, g["shoes"], spec)

    # ---- hair: dark under-shell + sculpted locks
    Hs, hsel = V4.hair_shell(B, U, VN, W, body_tris, L, dict(spec, style=spec["style"]))
    whead = np.zeros_like(W); whead[:, J["Head"]] = 1
    if hsel:
        bld.add(f"T:NPC_{key}_Hair", Hs, vertex_normals(Hs, hsel), B.VT, whead, hsel)
    hair_img = V4.paint_hair(P, Nm, Wm, mask, L, spec, S)
    hair_img.save(f"{OUT}/tex/NPC_{key}_Hair.png")
    HP, HUV, HT, C0, Rr, bun_c = build_hair(U, VN, W, body_idx, L, spec, rng)
    lock_texture(spec, f"{OUT}/tex/NPC_{key}_Locks.png")
    hw = np.zeros((len(HP), len(OUR)))
    for i, p in enumerate(HP):
        k = sstep(L["shY"] + 0.02, L["chinY"], p[1]) if spec["style"] == "veil" else 1.0
        hw[i, J["Head"]] = k; hw[i, J["Torso"]] = 1 - k
    ht = [((a, a), (b, b), (c, c)) for a, b, c in HT]
    bld.add(f"T:NPC_{key}_Locks", HP, vertex_normals(HP, ht), HUV, hw, ht)
    if spec["style"] == "bun":
        bm = Model("bun", smooth=60)
        bm.sphere("BUN", tuple(bun_c), (0.042, 0.038, 0.034), 16, 10)
        bm.sphere("Cloth_Net", tuple(bun_c), (0.045, 0.041, 0.037), 14, 9)
        bld.add_model(bm, "Head", {"BUN": f"T:NPC_{key}_Hair"})

    # ---- eyes + lid backing
    etris = []
    for f in EF:
        for k in range(1, len(f) - 1): etris.append((f[0], f[k + 1], f[k]))
    eye_alpha = np.asarray(Image.open(os.path.join(MH, "eyes/materials/brown_eye.png")).convert("RGBA"))[..., 3]
    keepE = [t for t in etris if eye_alpha[int((1 - np.mean([EVT[c[1]][1] for c in t])) * 1023) % 1024, int(np.mean([EVT[c[1]][0] for c in t]) * 1023) % 1024] > 100]
    weye = np.zeros((len(EP), len(OUR))); weye[:, J["Eyes"]] = 1
    bld.add(f"T:NPC_{key}_Eye", EP, vertex_normals(EP, keepE), EVT, weye, keepE)
    eye = np.asarray(Image.open(os.path.join(MH, "eyes/materials/brown_eye.png")).convert("RGB")).astype(np.float32) / 255
    lum = eye.mean(axis=2, keepdims=True)
    irism = (np.abs(eye[..., 0] - eye[..., 2]) > 0.06)[..., None]
    tint = np.where(irism, lum * spec["iris"][None, None] * 3.0, eye * np.array([0.9, 0.88, 0.86]))
    Image.fromarray((np.clip(tint, 0, 1) * 255).astype(np.uint8)).save(f"{OUT}/tex/NPC_{key}_Eye.png")

    # ---- glasses
    if spec.get("glasses"):
        gm = Model("glasses", smooth=0)
        ez = L["eyeZ"] + 0.03; ey = L["eyeY"] + 0.002; ex = L["eyeX"]
        for sx in (-1, 1):
            cx = sx * ex
            for (bx_, by, bw, bh) in ((0, 0.016, 0.05, 0.003), (0, -0.016, 0.05, 0.003), (0.025, 0, 0.003, 0.035), (-0.025, 0, 0.003, 0.035)):
                gm.box("Metal_Dark", (cx + sx * bx_, ey + by, ez), (bw, bh, 0.003))
            gm.box("Metal_Dark", (sx * (ex + 0.027), ey + 0.013, ez - 0.055), (0.003, 0.003, 0.11))
        gm.box("Metal_Dark", (0, ey + 0.01, ez), (0.02, 0.003, 0.003))
        bld.add_model(gm, "Head")

    nv, nt = bld.save(f"npc_{key}_skin", f"{OUT}/json/npc_{key}_skin.json")
    r = {"id": key, "height": spec["H"], "skinned": True,
         "neck": rig["neck"].tolist(), "eyes": (rig["eyesAbs"] - rig["neck"]).tolist(),
         "shoulderL": rig["shoulderL"].tolist(), "shoulderR": rig["shoulderR"].tolist(),
         "elbow": (rig["elbowR"] - rig["shoulderR"]).tolist(),
         "elbowL": (rig["elbowL"] - rig["shoulderL"]).tolist(), "elbowR": (rig["elbowR"] - rig["shoulderR"]).tolist(),
         "hipL": rig["hipL"].tolist(), "hipR": rig["hipR"].tolist(), "knee": (rig["kneeR"] - rig["hipR"]).tolist(),
         "kneeL": (rig["kneeL"] - rig["hipL"]).tolist(), "kneeR": (rig["kneeR"] - rig["hipR"]).tolist()}
    print(f"{key}: verts {nv} tris {nt}")
    return r


def add_apron(bld, up, L, spec, key, g):
    Pp = up.P[sorted({c[0] for t in up.tris for c in t})]
    Pf = Pp[Pp[:, 2] > np.median(Pp[:, 2])]
    rows, cols = 22, 11
    ytop = L["chestY"] + 0.03
    ybot = Pf[:, 1].min() + 0.04
    pts, uvs, wts = [], [], []
    for j in range(rows):
        t = j / (rows - 1)
        yy = ytop + (ybot - ytop) * t
        half = 0.11 + 0.07 * sstep(0.25, 0.6, t)
        for i in range(cols):
            u = i / (cols - 1)
            xx = -half + 2 * half * u
            near = Pf[(np.abs(Pf[:, 1] - yy) < 0.02) & (np.abs(Pf[:, 0] - xx) < 0.025)]
            near = Pf[(np.abs(Pf[:, 1] - yy) < 0.035) & (np.abs(Pf[:, 0] - xx) < 0.05)]
            zz = (near[:, 2].max() if len(near) else Pf[:, 2].max()) + 0.014
            if t > 0.93: zz += 0.006 * math.sin(u * 40)          # frill
            pts.append((xx, yy, zz)); uvs.append((u, 1 - t))
            w = np.zeros(len(OUR)); k = sstep(L["hipY"] - 0.25, L["hipY"], yy)
            w[J["Torso"]] = k + (1 - k) * 0.5; w[J["ThighL"]] = (1 - k) * 0.25; w[J["ThighR"]] = (1 - k) * 0.25
            wts.append(w)
    P = np.array(pts); UV = np.array(uvs); Wt = np.array(wts)
    tris = []
    for j in range(rows - 1):
        for i in range(cols - 1):
            a, b, c, d = j * cols + i, j * cols + i + 1, (j + 1) * cols + i, (j + 1) * cols + i + 1
            tris.append(((a, a), (b, b), (c, c))); tris.append(((b, b), (d, d), (c, c)))
    fix = []
    for t in tris:
        p = P[[t[0][0], t[1][0], t[2][0]]]
        nrm = np.cross(p[1] - p[0], p[2] - p[0])
        fix.append(t if nrm[2] > 0 else (t[0], t[2], t[1]))
    N = vertex_normals(P, fix)
    mat = f"T:NPC_{key}_Apron"
    bld.add(mat, P, N, UV, Wt, fix)
    bld.add(mat, P - N * 0.002, -N, UV, Wt, [(t[0], t[2], t[1]) for t in fix])
    # texture
    Wt_, Ht_ = 256, 512
    uu = np.linspace(0, 1, Wt_)[None, :].repeat(Ht_, 0); vv = np.linspace(1, 0, Ht_)[:, None].repeat(Wt_, 1)
    base = g["apron"]["color"]
    col = base[None, None] * (1 + 0.05 * np.sin(uu * 60 + 3 * np.sin(vv * 7))[..., None] * 0.6 - 0.06 * (1 - vv[..., None]) ** 2)
    pocket = (np.abs(uu - 0.5) < 0.2) & (vv > 0.42) & (vv < 0.55)
    col = np.where(pocket[..., None], col * 0.93, col)
    edge = (np.abs(uu - 0.5) > 0.47) | ((vv > 0.42) & (vv < 0.425) & (np.abs(uu - 0.5) < 0.2)) | (vv < 0.07)
    col = np.where(edge[..., None], col * 0.82, col)
    stitch = (np.abs(np.abs(uu - 0.5) - 0.45) < 0.004) & ((vv * 80) % 1 < 0.5)
    col = np.where(stitch[..., None], col * 0.75, col)
    Image.fromarray((np.clip(col, 0, 1) * 255).astype(np.uint8)).save(f"{OUT}/tex/NPC_{key}_Apron.png")


def add_shoes(bld, U, body_idx, L, rig, mats, spec):
    upper_m, sole_m = mats
    P = U[body_idx]
    for sdx, sx in (("L", -1), ("R", 1)):
        f = P[(P[:, 1] < L["ankleY"] + 0.04) & (np.sign(P[:, 0]) == sx)]
        if not len(f): continue
        cx = float(np.median(f[:, 0])); z0, z1 = f[:, 2].min() - 0.012, f[:, 2].max() + 0.022
        hw = float(np.percentile(np.abs(f[:, 0] - cx), 96)) + 0.012
        ank = L["ankleY"] + 0.035
        m = Model("shoe", smooth=48)
        sole = []
        for k in range(14):
            t = k / 13
            zz = z0 + (z1 - z0) * t
            w = hw * (0.82 + 0.25 * math.sin(math.pi * min(1, t * 1.15)) ** 0.6) * (1 - 0.55 * max(0, (t - 0.82) / 0.18) ** 2)
            for s_ in (-1, 1):
                sole.append((cx + s_ * w, 0.0, zz)); sole.append((cx + s_ * w, 0.016, zz))
        m.hull(sole, sole_m)
        # upper: heel cup + vamp + rounded toe box
        up = []
        for k in range(12):
            t = k / 11
            zz = z0 + 0.004 + (z1 - z0 - 0.008) * t
            h = ank if t < 0.45 else ank - (ank - 0.052) * ((t - 0.45) / 0.55) ** 0.7
            if t > 0.88: h -= 0.02 * ((t - 0.88) / 0.12) ** 2
            w = hw * 0.97 * (0.85 + 0.22 * math.sin(math.pi * min(1, t * 1.15)) ** 0.6) * (1 - 0.5 * max(0, (t - 0.8) / 0.2) ** 2)
            for a in np.linspace(0, math.pi, 7):
                up.append((cx + math.cos(a) * w, 0.014 + math.sin(a) * (h - 0.014), zz))
        # split in two convex pieces so the instep can dip
        half = len(up) // 2
        m.hull(up[:half + 7], upper_m); m.hull(up[half - 7:], upper_m)
        bld.add_model(m, "Shin" + sdx)


if __name__ == "__main__":
    B = Base()
    keys = sys.argv[1:] or list(CAST)
    rp = f"{OUT}/_rig_mh.json"
    rigs = json.load(open(rp))["rigs"] if os.path.exists(rp) else []
    rigs = [r for r in rigs if r["id"] not in keys]
    for k in keys:
        rigs.append(build_char(B, k))
    json.dump({"rigs": rigs}, open(rp, "w"), indent=1)
