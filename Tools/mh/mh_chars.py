"""
Realistic cast for 《마지막 방문자》 built from the MakeHuman CC0 base mesh.
Outputs (per character) into Build/mh/:
  json/npc_<id>_skin.json   skinned mesh (shared verts, smooth normals, UVs, 4 bone weights)
  tex/NPC_<id>_Body.png     skin + painted clothes (2048)
  tex/NPC_<id>_Hair.png     hair strands (1024, same UV layout)
  tex/NPC_<id>_Eye.png      iris texture
  _rig_mh.json              joint positions for the Unity bone hierarchy
usage: python3 mh_chars.py [ids...]
"""
import json, math, os, sys
import numpy as np
from PIL import Image

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE); sys.path.insert(0, os.path.dirname(HERE))
from mhcore import Base, build_body, OUR, J, MH
from paint import raster_maps, dilate, vnoise3, sstep, gauss2
from meshlib import Model

ROOT = os.path.abspath(os.path.join(HERE, "..", ".."))
OUT = os.path.join(ROOT, "Build", "mh")
os.makedirs(OUT + "/json", exist_ok=True); os.makedirs(OUT + "/tex", exist_ok=True)

C = lambda *v: np.array(v, np.float32)

CAST = {
    # 한서진 38 · 지배인: 마르고 꼿꼿, 갸름한 얼굴, 단정한 가르마, 네이비 쓰리피스, 흰 장갑
    "manager": dict(gender=1.0, age=38, muscle=0.5, weight=0.38, H=1.80, race={"asian": 0.92, "caucasian": 0.08},
                    targets={"head/head-oval": 0.6, "head/head-age-incr": 0.5, "head/head-fat-decr": 0.35, "head/head-scale-horiz-decr": 0.15, "chin/chin-prominent-incr": 0.25, "nose/nose-scale-vert-incr": 0.2,
                             "nose/nose-point-width-decr": 0.3, "l-cheek-bones-incr": 0.3, "r-cheek-bones-incr": 0.3,
                             "eyebrows/eyebrows-angle-down": 0.25, "mouth/mouth-scale-horiz-decr": 0.15, "neck/neck-scale-horiz-decr": 0.2},
                    skin=C(0.80, 0.64, 0.53), hair=C(0.055, 0.045, 0.04), iris=C(0.22, 0.14, 0.09), style="sidepart",
                    outfit=dict(jacket=C(0.10, 0.12, 0.20), shirt=C(0.90, 0.89, 0.86), tie=C(0.45, 0.07, 0.08), vest=C(0.07, 0.08, 0.14),
                                trousers=C(0.10, 0.12, 0.20), shoes=C(0.04, 0.04, 0.045), gloves=C(0.93, 0.92, 0.89),
                                badge=True, pocket_sq=C(0.55, 0.09, 0.09), vV=0.07)),
    # 윤태오 35 · 장기 투숙객: 구부정, 각진 턱, 수염 자국, 눈 밑 그늘, 열린 코듀로이 재킷
    "guest": dict(gender=1.0, age=35, muscle=0.45, weight=0.6, H=1.76, race={"asian": 0.9, "caucasian": 0.1},
                  targets={"head/head-square": 0.45, "chin/chin-width-incr": 0.3, "nose/nose-scale-horiz-incr": 0.25,
                           "eyes/l-eye-bag-incr": 0.6, "eyes/r-eye-bag-incr": 0.6, "mouth/mouth-angles-down": 0.3,
                           "eyebrows/eyebrows-trans-down": 0.3},
                  skin=C(0.74, 0.58, 0.46), hair=C(0.13, 0.085, 0.055), iris=C(0.25, 0.16, 0.09), style="messy",
                  stubble=True, bags=True,
                  outfit=dict(jacket=C(0.38, 0.25, 0.15), shirt=C(0.52, 0.53, 0.55), trousers=C(0.20, 0.28, 0.42),
                              shoes=C(0.2, 0.2, 0.22), sole=C(0.88, 0.88, 0.86), open=True, corduroy=True, watch=True, untucked=True)),
    # 박미정 51 · 청소 직원: 작고 둥근 체형, 둥근 얼굴, 걱정스러운 눈썹, 회색 섞인 쪽머리, 앞치마, 노란 고무장갑
    "cleaner": dict(gender=0.0, age=51, muscle=0.4, weight=0.72, H=1.58, race={"asian": 1.0},
                    targets={"head/head-round": 0.5, "head/head-age-incr": 0.9, "l-cheek-volume-incr": 0.4, "r-cheek-volume-incr": 0.4,
                             "mouth/mouth-angles-down": 0.2, "eyebrows/eyebrows-angle-up": 0.6, "nose/nose-scale-horiz-incr": 0.15},
                    skin=C(0.80, 0.65, 0.55), hair=C(0.30, 0.28, 0.27), iris=C(0.2, 0.13, 0.08), style="bun", wrinkles=0.6,
                    outfit=dict(jacket=C(0.40, 0.47, 0.52), shirt=C(0.40, 0.47, 0.52), trousers=C(0.40, 0.47, 0.52),
                                shoes=C(0.05, 0.05, 0.05), gloves=C(0.86, 0.66, 0.12), glove_len=0.42, apron=C(0.86, 0.85, 0.80),
                                scarf=C(0.52, 0.16, 0.14), legs=C(0.42, 0.36, 0.33), skirt="Cloth_Uniform", skirt_to=-0.08, badge=True,
                                uniform=True)),
    # 이현 29(?) · 정체불명: 지나치게 크고 마름, 창백, 퀭한 볼, 목까지 채운 긴 코트, 한쪽 눈을 가린 긴 머리
    "stranger": dict(gender=0.72, age=29, muscle=0.35, weight=0.18, H=1.88, race={"asian": 0.85, "caucasian": 0.15},
                     targets={"head/head-oval": 0.7, "l-cheek-volume-decr": 0.6, "r-cheek-volume-decr": 0.6,
                              "chin/chin-prominent-incr": 0.2, "eyes/l-eye-scale-incr": 0.15, "eyes/r-eye-scale-incr": 0.15,
                              "nose/nose-scale-horiz-decr": 0.2},
                     skin=C(0.86, 0.82, 0.78), hair=C(0.02, 0.02, 0.025), iris=C(0.42, 0.44, 0.46), style="veil", pale=True,
                     outfit=dict(jacket=C(0.06, 0.06, 0.07), shirt=C(0.06, 0.06, 0.07), trousers=C(0.10, 0.10, 0.11),
                                 shoes=C(0.03, 0.03, 0.03), coat=True, collar=True, skirt="Cloth_Coat", skirt_to=-0.27)),
    # 강도윤 42 · 피해자: 다부진 체격, 넓은 턱, 두꺼운 눈썹, 넓은 이마, 안경, 회색 정장
    "victim": dict(gender=1.0, age=42, muscle=0.62, weight=0.64, H=1.77, race={"asian": 0.95, "caucasian": 0.05},
                   targets={"head/head-rectangular": 0.5, "chin/chin-width-incr": 0.45, "nose/nose-scale-horiz-incr": 0.3,
                            "forehead/forehead-scale-vert-incr": 0.35, "eyebrows/eyebrows-trans-down": 0.2, "neck/neck-scale-horiz-incr": 0.3},
                   skin=C(0.78, 0.62, 0.50), hair=C(0.04, 0.035, 0.03), iris=C(0.18, 0.12, 0.08), style="receding", glasses=True, thick_brows=True,
                   outfit=dict(jacket=C(0.36, 0.37, 0.39), shirt=C(0.88, 0.88, 0.86), tie=C(0.09, 0.11, 0.24),
                               trousers=C(0.36, 0.37, 0.39), shoes=C(0.25, 0.14, 0.07), tie_clip=True, watch=True, vV=0.075)),
}

# target names given without folder resolve to targets/cheek/...
def _resolve(t):
    if "/" in t: return t
    for d in ("cheek", "eyes", "nose", "mouth", "chin", "head"):
        if os.path.exists(os.path.join(MH, "targets", d, t + ".target")): return d + "/" + t
    raise FileNotFoundError(t)


# ------------------------------------------------------------------ helpers
def tri_list(B, group, flip=True):
    tris = []
    for fi in B.groups[group]:
        cs = B.faces[fi][1]
        for k in range(1, len(cs) - 1):
            tris.append((cs[0], cs[k + 1], cs[k]) if flip else (cs[0], cs[k], cs[k + 1]))
    return tris   # list of 3 (vi, ti)


def vertex_normals(U, tris):
    t = np.array([[a[0], b[0], c[0]] for a, b, c in tris])
    fn = np.cross(U[t[:, 1]] - U[t[:, 0]], U[t[:, 2]] - U[t[:, 0]])
    vn = np.zeros_like(U)
    for k in range(3): np.add.at(vn, t[:, k], fn)
    return vn / np.maximum(np.linalg.norm(vn, axis=1, keepdims=True), 1e-12)


def adjacency(tris, n):
    nb = [set() for _ in range(n)]
    for a, b, c in tris:
        a, b, c = a[0], b[0], c[0]
        nb[a].update((b, c)); nb[b].update((a, c)); nb[c].update((a, b))
    return nb


def laplace_scalar(x, nb, idx, it=3):
    x = x.copy()
    for _ in range(it):
        y = x.copy()
        for i in idx:
            if nb[i]: y[i] = 0.5 * x[i] + 0.5 * np.mean([x[j] for j in nb[i]])
        x = y
    return x


def laplace_pos(U, nb, idx, it=6, k=0.6):
    U = U.copy()
    for _ in range(it):
        V = U.copy()
        for i in idx:
            if nb[i]: V[i] = U[i] * (1 - k) + np.mean(U[list(nb[i])], axis=0) * k
        U = V
    return U


# ------------------------------------------------------------------ landmarks
def landmarks(B, U, rig):
    L = {}
    body = B.group_verts("body")
    P = U[body]
    L["eyeY"] = float(rig["eyeL"][1]); L["eyeZ"] = float(rig["eyeL"][2]); L["eyeX"] = float(abs(rig["eyeL"][0]))
    # mid-face profile
    mid = P[(np.abs(P[:, 0]) < 0.003) & (P[:, 1] > L["eyeY"] - 0.12) & (P[:, 1] < L["eyeY"] + 0.03) & (P[:, 2] > L["eyeZ"] - 0.03)]
    mid = mid[np.argsort(mid[:, 1])]
    nose = mid[np.argmax(mid[:, 2])]
    L["noseY"], L["noseZ"] = float(nose[1]), float(nose[2])
    # outer profile (max z per 1.5 mm bin) -> upper-lip peak, then the valley under it = mouth line
    ys = np.arange(nose[1] - 0.07, nose[1] - 0.008, 0.0015)
    prof = []
    for yb in ys:
        sel = mid[np.abs(mid[:, 1] - yb) < 0.0012]
        prof.append(sel[:, 2].max() if len(sel) else np.nan)
    prof = np.array(prof)
    ok = ~np.isnan(prof)
    ys, prof = ys[ok], prof[ok]
    win = (ys < nose[1] - 0.018) & (ys > nose[1] - 0.045)
    pk = ys[win][np.argmax(prof[win])] if win.any() else nose[1] - 0.03
    win2 = (ys < pk - 0.002) & (ys > pk - 0.02)
    my = float(ys[win2][np.argmin(prof[win2])]) if win2.any() else float(pk - 0.008)
    L["mouthY"] = my
    L["lipZ"] = float(prof[win].max()) if win.any() else float(nose[2] - 0.02)
    chin = mid[(mid[:, 1] < my - 0.015)]
    L["chinY"] = float(chin[:, 1].min()) if len(chin) else my - 0.05
    L["neckY"] = float(rig["neck"][1]); L["collarY"] = float(B.joint(U, "neck01____head")[1]) + 0.012
    L["shY"] = float(rig["shoulderL"][1]); L["hipY"] = float(rig["hipL"][1]); L["kneeY"] = float(rig["kneeL"][1]); L["ankleY"] = float(rig["ankleL"][1])
    L["chestY"] = L["shY"] - 0.11; L["waistY"] = L["hipY"] + 0.13
    L["headTop"] = float(P[:, 1].max())
    hp = P[P[:, 1] > L["eyeY"] - 0.02]
    L["headZc"] = float((hp[:, 2].max() + hp[:, 2].min()) / 2)
    L["headHalfW"] = float(np.abs(hp[:, 0]).max())
    L["zFront"] = float(np.percentile(P[(P[:, 1] > L["chestY"] - 0.05) & (P[:, 1] < L["chestY"] + 0.05), 2], 97))
    return L


def seg_of(Wm):
    return np.argmax(Wm, axis=-1)


def fore_t(P, side, rig):
    el, wr = rig["elbow" + side], rig["wrist" + side]
    ax = wr - el; ln = np.linalg.norm(ax)
    return ((P - el) @ (ax / ln)) / ln


# ------------------------------------------------------------------ outfit + skin painter (vectorized)
def classify(P, N, Wm, L, rig, spec):
    """Return dict of float masks (0..1) per region, plus 'thick' (m)."""
    o = spec["outfit"]
    seg = seg_of(Wm)
    x, y, z = P[..., 0], P[..., 1], P[..., 2]
    front = sstep(-0.05, 0.25, N[..., 2]) * (z > L["headZc"] - 0.5)
    isHead = (seg == J["Head"]) | (seg == J["Eyes"])
    isTorso = seg == J["Torso"]
    isUA = (seg == J["UpperArmL"]) | (seg == J["UpperArmR"])
    isFA = (seg == J["ForeArmL"]) | (seg == J["ForeArmR"])
    isLeg = (seg == J["ThighL"]) | (seg == J["ThighR"]) | (seg == J["ShinL"]) | (seg == J["ShinR"])
    tL = fore_t(P, "L", rig); tR = fore_t(P, "R", rig)
    t = np.where(x < 0, tL, tR)
    hand = isFA & (t > 0.985)
    M = {}
    collar = L["collarY"] + (0.035 if o.get("collar") else 0.0)
    skin_top = (y > collar) | isHead
    hem = L["hipY"] - (0.14 if not o.get("coat") else 0.0)
    if o.get("uniform"): hem = L["hipY"] - 0.04
    upper = (~skin_top) & (isTorso | isUA | (isFA & (t < 0.985))) & (y > hem - 0.02)
    if o.get("open"):
        upper = upper & ~((np.abs(x) < 0.072) & (front > 0.5) & isTorso & (y < collar - 0.01))
    M["jacket"] = upper.astype(np.float32)
    # V opening
    vb = L["chestY"] - o.get("vV", 0.06)
    if o.get("open"):
        vw = np.full_like(y, 0.07)
        inV = (np.abs(x) < vw) & (y > L["hipY"] + 0.065) & (y < collar) & (front > 0.5) & isTorso
    elif o.get("coat") or o.get("uniform"):
        vw = 0.025 * sstep(collar - 0.07, collar, y)
        inV = (np.abs(x) < vw) & (y < collar) & (y > collar - 0.07) & (front > 0.5) & isTorso
    else:
        vw = 0.085 * np.clip((y - vb) / (collar - vb), 0, 1)
        inV = (np.abs(x) < vw) & (y > vb) & (y < collar) & (front > 0.5) & isTorso
    M["inV"] = inV.astype(np.float32)
    M["lapel"] = ((np.abs(x) >= vw) & (np.abs(x) < vw + 0.02) & (y > vb - 0.01) & (y < collar) & (front > 0.5) & isTorso & (not o.get("open"))).astype(np.float32) if not (o.get("coat") or o.get("uniform")) else np.zeros_like(y)
    # cuffs (shirt peeking out)
    M["cuff"] = (isFA & (t > 0.94) & (t < 0.985) & (not o.get("coat")) & (not o.get("uniform"))).astype(np.float32)
    M["hand"] = hand.astype(np.float32)
    if o.get("gloves") is not None:
        gl = o.get("glove_len", 0.0)
        M["glove"] = (isFA & (t > 1.0 - gl - 0.015)).astype(np.float32)
    else:
        M["glove"] = np.zeros_like(y)
    legs = (isLeg | (isTorso & (y < L["hipY"] + 0.04))) & ~((M["jacket"] > 0) & (y > L["hipY"] - 0.14))
    M["trousers"] = (legs & (y > L["ankleY"] + 0.035)).astype(np.float32)
    M["shoe"] = ((isLeg | (y < 0.12)) & (y <= L["ankleY"] + 0.035)).astype(np.float32)
    M["sole"] = (M["shoe"] > 0) & (y < (0.028 if o.get("sole") is not None else 0.016))
    M["belt"] = ((y > L["hipY"] + 0.035) & (y < L["hipY"] + 0.065) & (isTorso) & (not o.get("coat")) & (not o.get("uniform"))).astype(np.float32)
    # thickness (m)
    th = np.zeros_like(y)
    th = np.where(M["jacket"] > 0, 0.012 if o.get("coat") else 0.008, th)
    th = np.where(M["inV"] > 0, 0.003, th)
    th = np.where(M["trousers"] > 0, 0.006, th)
    th = np.where(M["shoe"] > 0, 0.010, th)
    th = np.where(M["glove"] > 0, 0.0025, th)
    if o.get("scarf") is not None:
        sc = (y > L["collarY"] - 0.03) & (y < L["neckY"] + 0.0) & ~isHead
        M["scarf"] = sc.astype(np.float32); th = np.where(sc, 0.013, th)
    if o.get("collar"):
        cl = (y > L["collarY"] - 0.02) & (y < collar + 0.005) & ~isHead
        th = np.where(cl, 0.016, th)
    if o.get("skirt"):   # tuck the legs/hips away under the skirt so they never poke through
        cut = L["kneeY"] + o["skirt_to"]
        under = (y > cut + 0.01) & (y < L["hipY"] + 0.03) & (isLeg | (isTorso & (y < L["hipY"] + 0.03)))
        th = np.where(under, -0.02, th)
    M["thick"] = th
    M["front"] = front
    return M


def paint_body(P, N, Wm, mask, L, rig, spec, S):
    o = spec["outfit"]
    M = classify(P, N, Wm, L, rig, spec)
    x, y, z = P[..., 0], P[..., 1], P[..., 2]
    fine = vnoise3(P, 900, 1) * 0.5 + vnoise3(P, 2600, 2) * 0.5
    mott = vnoise3(P, 160, 3)
    col = np.zeros(P.shape, np.float32)

    # ---------------- skin
    sk = spec["skin"][None, None, :] * (1 + 0.035 * mott[..., None] + 0.015 * fine[..., None])
    u = x; v = y - L["eyeY"]
    frontF = (z > L["eyeZ"] - 0.06)
    red = np.zeros_like(x)
    for sx in (-1, 1):
        red += 0.8 * gauss2(u, v, sx * 0.042, -0.03, 0.022, 0.02) * frontF   # cheeks
    red += 0.6 * gauss2(u, y, 0, L["noseY"], 0.012, 0.012) * frontF
    ears = (np.abs(x) > L["headHalfW"] - 0.025) & (np.abs(v) < 0.04)
    red += 0.5 * ears
    redc = C(0.75, 0.35, 0.32)[None, None, :]
    sk = sk * (1 - 0.12 * red[..., None]) + redc * 0.12 * red[..., None]
    if spec.get("pale"): sk = sk * 0.92 + C(0.62, 0.66, 0.72)[None, None] * 0.08
    # eye area (orbits slightly darker / lid crease)
    orb = np.zeros_like(x)
    for sx in (-1, 1):
        orb += gauss2(u, v, sx * L["eyeX"], 0.0, 0.02, 0.012)
        orb += 0.6 * gauss2(u, v, sx * L["eyeX"], 0.009, 0.016, 0.003)     # crease
    if spec.get("bags"):
        for sx in (-1, 1): orb += 1.2 * gauss2(u, v, sx * L["eyeX"], -0.013, 0.014, 0.005)
    sk = sk * (1 - 0.12 * np.clip(orb, 0, 1.4)[..., None] * frontF[..., None])
    # wrinkles
    if spec.get("wrinkles"):
        w = spec["wrinkles"]
        fh = (v > 0.03) & (v < 0.07) & frontF
        sk = sk * (1 - (0.05 * w * (np.sin(v * 900) > 0.85) * fh)[..., None])
        for sx in (-1, 1):   # nasolabial folds
            d = np.abs((u - sx * 0.022) - sx * (L["noseY"] - y) * 0.45)
            nl = (d < 0.0025) & (y < L["noseY"]) & (y > L["mouthY"] - 0.01) & frontF
            sk = sk * (1 - (0.09 * w * nl)[..., None])
    # stubble
    if spec.get("stubble"):
        jaw = sstep(L["mouthY"] + 0.02, L["mouthY"] - 0.005, y) * sstep(L["chinY"] - 0.07, L["chinY"] - 0.035, y)
        lipup = gauss2(u, y, 0, (L["noseY"] + L["mouthY"]) / 2 - 0.001, 0.02, 0.006)
        sides = sstep(0.035, 0.06, np.abs(x)) * sstep(L["mouthY"] + 0.045, L["mouthY"] + 0.015, y) * sstep(L["chinY"] - 0.05, L["chinY"] - 0.02, y)
        st = np.clip(np.maximum(np.maximum(jaw, lipup), sides), 0, 1) * (z > L["headZc"] - 0.02)
        st = st * (1 - np.exp(-((y - L["mouthY"]) / 0.006) ** 2) * (np.abs(u) < 0.025))
        dots = np.clip(0.5 + 1.5 * vnoise3(P, 7000, 7), 0, 1)
        st = st * (0.55 + 0.45 * dots) * 0.55
        sk = sk * (1 - 0.32 * st[..., None]) + (st * 0.06)[..., None] * spec["hair"][None, None]
    # lips
    mw = 0.0215 if spec["gender"] > 0.5 else 0.02
    lu = u / mw
    lipm = (y - L["mouthY"])
    ld = lu ** 2 + (lipm / np.where(lipm > 0, 0.0068, 0.0085)) ** 2
    lips = (1 - sstep(0.6, 1.0, ld)) * (z > L["lipZ"] - 0.02) * frontF
    lipc = C(0.62, 0.36, 0.34) if spec["gender"] > 0.5 else C(0.66, 0.33, 0.33)
    la = (lips * 0.5)[..., None]
    sk = sk * (1 - la) + lipc[None, None] * la
    mline = np.exp(-(lipm / 0.0011) ** 2) * (1 - sstep(0.7, 1.0, np.abs(lu))) * frontF
    sk = sk * (1 - 0.35 * mline[..., None])

    # eyebrows
    hb = spec["hair"] * 0.9
    brow = np.zeros_like(x)
    for sx in (-1, 1):
        au = np.abs(u)
        tt = np.clip((au - 0.010) / 0.046, 0, 1)
        tilt = {"worried": 0.006, "angry": -0.005}.get(spec.get("brow"), 0.0)
        if spec["key"] == "cleaner": tilt = 0.006
        if spec["key"] == "guest": tilt = -0.003
        yb = 0.021 + 0.005 * np.sin(np.pi * tt) + tilt * (1 - tt) - 0.002 * tt
        thk = (0.0075 if spec.get("thick_brows") else 0.0055) * (1 - 0.5 * tt)
        side = (np.sign(u) == sx)
        dv = np.abs(v - yb) / thk
        b = side * (au > 0.008) * (au < 0.058) * (1 - sstep(0.55, 1.0, dv)) * frontF
        brow = np.maximum(brow, b * sstep(0.008, 0.018, au) * (1 - sstep(0.045, 0.058, au)))
    strands = np.clip(0.5 + 0.9 * vnoise3(P * C(0.25, 1.0, 1.0), 9000, 11), 0, 1)
    ba = (brow * (0.45 + 0.45 * strands))[..., None]
    sk = sk * (1 - ba) + hb[None, None] * ba
    # scalp under the hair (painted hair colour so the shell edge blends)
    cov = hair_coverage(P, Wm, L, spec)
    sk = sk * (1 - 0.85 * cov[..., None]) + (spec["hair"] * 0.8)[None, None] * 0.85 * cov[..., None]
    col = sk

    # ---------------- clothes
    def put(m, c, tex=None):
        nonlocal col
        cc = c[None, None, :] * (1 + (tex if tex is not None else 0.06 * fine)[..., None])
        col = np.where((m > 0)[..., None], cc, col)
    weave = 0.04 * vnoise3(P, 4000, 5) + 0.03 * fine
    if o.get("corduroy"): weave = 0.12 * np.sin(x * 2200 + 2 * np.sin(y * 40)) + 0.03 * fine
    put(M["jacket"], o["jacket"], weave)
    if o.get("untucked"):
        put(((M["inV"] > 0) | ((np.abs(x) < 0.08) & (M["front"] > 0.5) & (y > L["hipY"] + 0.07) & (y < L["waistY"]))).astype(np.float32) * (M["jacket"] > -1), o["shirt"], 0.05 * fine)
    else:
        put(M["inV"], o["shirt"], 0.03 * fine)
    if o.get("vest") is not None:
        vestm = (M["inV"] > 0) & (y < L["chestY"] - 0.005) & (np.abs(x) > 0.0)
        put(vestm.astype(np.float32), o["vest"], weave)
        for i in range(3):
            put(((x ** 2 + (y - (L["chestY"] - 0.03 - i * 0.04)) ** 2 < 0.0045 ** 2) & vestm).astype(np.float32), C(0.6, 0.48, 0.22))
    if o.get("tie") is not None:
        tl = L["collarY"] - 0.005; te = L["hipY"] + 0.07
        tw = 0.011 + 0.014 * np.clip((tl - y) / (tl - te), 0, 1)
        tie = (np.abs(x) < tw) & (y < tl) & (y > te) & (M["front"] > 0.5) & (M["inV"] + M["jacket"] > 0)
        tie = tie & ((M["inV"] > 0) | (o.get("vest") is None))
        tie = tie & ((M["inV"] > 0) | (y > L["chestY"] - o.get("vV", 0.06)))
        put(tie.astype(np.float32), o["tie"], 0.05 * np.sin((x + y) * 900))
        knot = (np.abs(x) < 0.016) & (y < tl) & (y > tl - 0.022) & (M["front"] > 0.5)
        put(knot.astype(np.float32), o["tie"] * 0.85)
        if o.get("tie_clip"):
            put(((np.abs(x) < 0.02) & (np.abs(y - (L["chestY"] - 0.03)) < 0.002) & (M["front"] > 0.5)).astype(np.float32), C(0.75, 0.62, 0.3))
    put(M["lapel"], o["jacket"] * 0.78, weave)
    # buttons / pockets
    if not o.get("open"):
        by0 = L["chestY"] - o.get("vV", 0.06) - 0.02
        for i in range(5 if o.get("coat") or o.get("uniform") else 2):
            by = by0 - i * (0.075 if o.get("coat") else 0.07)
            put(((x ** 2 + (y - by) ** 2 < 0.006 ** 2) & (M["front"] > 0.5) & (M["jacket"] > 0)).astype(np.float32), C(0.03, 0.03, 0.03))
    for sx in (-1, 1):
        pk = (np.abs(x - sx * 0.105) < 0.05) & (np.abs(y - (L["waistY"] - 0.06)) < 0.0025) & (M["front"] > 0.5) & (M["jacket"] > 0)
        put(pk.astype(np.float32), o["jacket"] * 0.6)
    if o.get("pocket_sq") is not None:
        ps = (np.abs(x + 0.1) < 0.022) & (y > L["chestY"] + 0.0) & (y < L["chestY"] + 0.014) & (M["front"] > 0.5) & (M["jacket"] > 0)
        put(ps.astype(np.float32), o["pocket_sq"])
    if o.get("badge"):
        bx = 0.1 if spec["key"] == "manager" else -0.09
        bd = (np.abs(x - bx) < 0.03) & (np.abs(y - (L["chestY"] + 0.01)) < 0.008) & (M["front"] > 0.5) & (M["jacket"] > 0)
        put(bd.astype(np.float32), C(0.78, 0.64, 0.3), 0.02 * fine)
    put(M["cuff"], o["shirt"])
    put(M["glove"], o["gloves"] if o.get("gloves") is not None else spec["skin"], 0.03 * fine)
    if o.get("watch"):
        wt = (x < 0) & (np.abs(fore_t(P, "L", rig) - 0.93) < 0.025) & ((seg_of(Wm) == J["ForeArmL"]))
        put(wt.astype(np.float32), C(0.15, 0.13, 0.12))
        face = wt & (N[..., 0] < -0.5)
        put(face.astype(np.float32), C(0.75, 0.74, 0.72))
    trous = o["trousers"]
    if o.get("legs") is not None:   # stockings under a skirt
        trous = o["legs"]
    put(M["trousers"], trous, weave if o.get("legs") is None else 0.02 * fine)
    if o.get("legs") is None:   # trouser crease
        for sx in (-1, 1):
            cr = (np.abs(x - sx * 0.1) < 0.002) & (M["front"] > 0.5) & (M["trousers"] > 0) & (y < L["hipY"] - 0.1)
            put(cr.astype(np.float32), trous * 0.8)
    put(M["belt"] * (1 - M["jacket"] * (0 if o.get("open") else 1)), C(0.08, 0.06, 0.05))
    put(M["shoe"], o["shoes"], 0.04 * fine)
    put(M["sole"].astype(np.float32), o.get("sole", C(0.03, 0.03, 0.03)))
    if o.get("scarf") is not None:
        put(M["scarf"], o["scarf"], 0.04 * np.sin((x - y) * 700) + 0.04 * fine)
    if o.get("apron") is not None:
        ap = (M["front"] > 0.6) & (y < L["chestY"] + 0.02) & (y > L["hipY"] - 0.2) & (np.abs(x) < 0.15) & (seg_of(Wm) == J["Torso"])
        put(ap.astype(np.float32), o["apron"], 0.03 * fine)
        for sx in (-1, 1):
            st = (np.abs(x - sx * 0.09) < 0.013) & (y > L["chestY"]) & (y < L["collarY"] + 0.01) & (seg_of(Wm) == J["Torso"])
            put(st.astype(np.float32), o["apron"])
    # gentle AO-ish darkening on downward-facing cloth folds
    ao = 1 - 0.18 * np.clip(-N[..., 1], 0, 1) * ((M["jacket"] + M["trousers"]) > 0)
    col = col * ao[..., None]
    img = dilate(np.clip(col * 255, 0, 255), mask, 16)
    return Image.fromarray(img.astype(np.uint8)), M


def paint_skirt(P, N, mask, L, spec):
    o = spec["outfit"]
    x, y, z = P[..., 0], P[..., 1], P[..., 2]
    fine = vnoise3(P, 900, 41) * 0.5 + vnoise3(P, 2600, 42) * 0.5
    base = o["jacket"] if o.get("coat") else o["trousers"]
    col = base[None, None] * (1 + 0.05 * fine[..., None] + 0.04 * vnoise3(P, 4000, 43)[..., None])
    col = col * (1 - 0.12 * np.clip(np.sin(np.arctan2(x, z) * 9) * 0.5 + 0.5, 0, 1) ** 4)[..., None]   # soft folds
    if o.get("apron") is not None:
        ap = (np.abs(x) < 0.17) & (z > np.median(z[mask]) if mask.any() else z > 0)
        col = np.where(ap[..., None], o["apron"][None, None] * (1 + 0.04 * fine[..., None]), col)
        hemm = ap & (np.abs(np.abs(x) - 0.17) < 0.004)
        col = np.where(hemm[..., None], col * 0.8, col)
    if o.get("coat"):
        seam = (np.abs(x - 0.01) < 0.0025) & (z > 0)
        col = np.where(seam[..., None], col * 0.55, col)
    img = dilate(np.clip(col * 255, 0, 255), mask, 8)
    return Image.fromarray(img.astype(np.uint8))


def hair_coverage(P, Wm, L, spec, soft=0.006):
    st = spec["style"]
    seg = seg_of(Wm)
    isHead = (seg == J["Head"]) | (seg == J["Eyes"]) | (seg == J["Torso"])
    x, y, z = P[..., 0], P[..., 1], P[..., 2]
    v = y - L["eyeY"]
    th = np.abs(np.arctan2(x, z - L["headZc"]))          # 0 = front, pi = back
    prof = {
        "sidepart": [(0, 0.068), (0.55, 0.06), (1.25, 0.042), (1.75, 0.012), (2.4, -0.05), (3.15, -0.075)],
        "messy":    [(0, 0.05), (0.55, 0.045), (1.25, 0.022), (1.75, -0.01), (2.4, -0.06), (3.15, -0.085)],
        "bun":      [(0, 0.06), (0.55, 0.05), (1.25, 0.03), (1.75, 0.005), (2.4, -0.045), (3.15, -0.07)],
        "veil":     [(0, 0.055), (0.55, 0.045), (1.25, 0.02), (1.75, -0.02), (2.4, -0.08), (3.15, -0.1)],
        "receding": [(0, 0.085), (0.45, 0.095), (0.7, 0.075), (1.25, 0.035), (1.75, 0.0), (2.4, -0.05), (3.15, -0.075)],
    }[st]
    a = np.array([p[0] for p in prof]); b = np.array([p[1] for p in prof])
    lim = np.interp(th, a, b) + 0.0012 * np.sin(th * 37 + 1.3) + 0.0007 * np.sin(th * 83)
    ear = (np.abs(x) > L["headHalfW"] - 0.03) & (v > -0.045) & (v < 0.02) & (th > 0.9) & (th < 2.2)
    cov = sstep(lim - 0.003, lim + soft, v) * isHead * (~ear) * (y > L["collarY"] - 0.0)
    return cov.astype(np.float32)


def paint_hair(P, N, Wm, mask, L, spec, S):
    base = spec["hair"]
    x, y, z = P[..., 0], P[..., 1], P[..., 2]
    hy = L["eyeY"] + 0.03
    az = np.arctan2(x, y - hy)                         # around the front-back axis -> strands run front to back
    st1 = 0.6 * np.sin(az * 260 + 3 * vnoise3(P, 60, 24)) + 0.4 * vnoise3(P * C(1.0, 1.0, 0.15), 3000, 21)
    st2 = np.sin(az * 610 + 5 * vnoise3(P, 90, 25)) * 0.5 + 0.5 * vnoise3(P * C(1, 1, 0.1), 8000, 22)
    if spec["style"] in ("veil",):
        st1 = 0.6 * np.sin(x * 900 + 3 * vnoise3(P, 60, 24)) + 0.4 * vnoise3(P * C(1, 0.1, 1), 3000, 21)
    sheen = 0.18 * np.clip(N[..., 1], 0, 1)
    col = base[None, None] * (1 + 0.35 * st1[..., None] + 0.2 * st2[..., None] + sheen[..., None])
    if spec["key"] == "cleaner":   # gray streaks
        col = base[None, None] * (1 + 0.15 * st1[..., None] + 0.1 * st2[..., None] + sheen[..., None])
        gray = (np.sin(np.arctan2(x, y - hy) * 120 + 4 * vnoise3(P, 40, 26)) > 0.55)
        col = np.where(gray[..., None], C(0.62, 0.6, 0.58)[None, None] * (1 + 0.2 * st2[..., None]), col)
    img = dilate(np.clip(col * 255, 0, 255), mask, 12)
    return Image.fromarray(img.astype(np.uint8)).resize((1024, 1024), Image.LANCZOS)


# ------------------------------------------------------------------ hair geometry
def hair_shell(B, U, VN, Wm_v, tris, L, spec):
    """Duplicate covered scalp faces, offset outward with a tapered thickness profile."""
    cov = hair_coverage(U[None], Wm_v[None], L, spec)[0]
    st = spec["style"]
    x, y, z = U[:, 0], U[:, 1], U[:, 2]
    v = y - L["eyeY"]
    th = np.abs(np.arctan2(x, z - L["headZc"]))
    top = sstep(L["eyeY"], L["headTop"], y)
    t15 = top ** 1.6
    thick = {"sidepart": 0.003 + 0.013 * t15, "messy": 0.006 + 0.016 * t15, "bun": 0.003 + 0.004 * t15,
             "veil": 0.005 + 0.008 * t15, "receding": 0.002 + 0.005 * t15}[st]
    if st == "messy":
        thick = thick + 0.006 * vnoise3(U, 70, 31) + 0.004 * vnoise3(U, 160, 32)
    if st in ("sidepart", "messy"):   # lifted front (hair combed up/back), not a cap
        front_lift = np.exp(-(th / 0.75) ** 2) * sstep(L["eyeY"] + 0.05, L["eyeY"] + 0.1, y)
        thick = thick + (0.012 if st == "sidepart" else 0.01) * front_lift
    if st == "sidepart":   # volume on the right-front, parting at x=-0.03
        thick = thick + 0.006 * np.exp(-((x - 0.02) / 0.04) ** 2) * sstep(-0.5, 0.6, np.cos(th)) * top
        thick = thick - 0.004 * np.exp(-((x + 0.03) / 0.004) ** 2) * top
    cov_w = hair_coverage(U[None], Wm_v[None], L, spec, soft=0.022)[0]
    edge = sstep(0.0, 1.0, cov_w)
    off = -0.0025 + (np.maximum(thick, 0.002) + 0.0035) * edge ** 0.7
    sel = [t for t in tris if any(cov_w[c[0]] > 0.02 for c in t)]
    H = U + VN * off[:, None]
    return H, sel


# ------------------------------------------------------------------ eyes (MakeHuman high-poly proxy fitted to the morphed mesh)
def fit_proxy(path_mhclo, Vmh):
    lines = open(path_mhclo).read().split("\n")
    sc = {}
    refs = []
    in_v = False
    obj = None
    for l in lines:
        p = l.split()
        if not p or p[0].startswith("#"): continue
        if p[0] == "obj_file": obj = p[1]
        if p[0] in ("x_scale", "y_scale", "z_scale"):
            a, b, d = int(p[1]), int(p[2]), float(p[3])
            ax = "xyz".index(p[0][0])
            sc[ax] = abs(Vmh[a, ax] - Vmh[b, ax]) / d
        if p[0] == "verts": in_v = True; continue
        if in_v:
            if len(p) == 9:
                refs.append(([int(p[0]), int(p[1]), int(p[2])], [float(p[3]), float(p[4]), float(p[5])], [float(p[6]), float(p[7]), float(p[8])]))
            elif len(p) == 1 and p[0].isdigit():
                refs.append(([int(p[0])], [1.0], [0, 0, 0]))
            else:
                in_v = False
    P = []
    for idx, w, off in refs:
        q = sum(Vmh[i] * wi for i, wi in zip(idx, w))
        q = q + np.array([off[0] * sc.get(0, 1), off[1] * sc.get(1, 1), off[2] * sc.get(2, 1)])
        P.append(q)
    # obj
    V, VT, F = [], [], []
    for l in open(os.path.join(os.path.dirname(path_mhclo), obj)):
        if l.startswith("vt "): VT.append([float(a) for a in l.split()[1:3]])
        elif l.startswith("f "):
            cs = [tuple(int(a) - 1 for a in t.split("/")[:2]) for t in l.split()[1:]]
            F.append(cs)
    return np.array(P), np.array(VT), F


# ------------------------------------------------------------------ export
class Builder:
    def __init__(self):
        self.pos, self.nor, self.uv, self.bw, self.src = [], [], [], [], []
        self.subs = {}
        self.shapes = []

    def add(self, mat, P, Nn, UV, Wt, tris, track=False):
        """tris: list of 3 (vi, ti). Shares vertices on (vi, ti)."""
        key = {}
        out = self.subs.setdefault(mat, [])
        for t in tris:
            ids = []
            for vi, ti in t:
                k = (vi, ti)
                if k not in key:
                    key[k] = len(self.pos)
                    self.pos.append(P[vi]); self.nor.append(Nn[vi]); self.uv.append(UV[ti] if ti >= 0 else (0, 0)); self.bw.append(Wt[vi])
                    self.src.append(vi if track else -1)
                ids.append(key[k])
            out.extend(ids)

    def add_model(self, mdl, bone, mat_map=None):
        v, n, uv, g = mdl.build()
        base = len(self.pos)
        w = np.zeros(len(OUR)); w[J[bone]] = 1
        for i in range(len(v)):
            self.pos.append(v[i]); self.nor.append(n[i]); self.uv.append((0.02, 0.98)); self.bw.append(w); self.src.append(-1)
        for m, idx in g.items():
            self.subs.setdefault(mat_map.get(m, m) if mat_map else m, []).extend([base + i for i in idx])

    def add_shape(self, name, delta):
        """delta: per base-vertex (n x 3) in Unity units; applied to tracked (body) vertices."""
        idx, d = [], []
        for o, vi in enumerate(self.src):
            if vi >= 0 and np.abs(delta[vi]).max() > 1e-6:
                idx.append(o); d.extend(round(float(a), 5) for a in delta[vi])
        self.shapes.append({"name": name, "i": idx, "d": d})

    def save(self, name, path):
        P = np.array(self.pos); N = np.array(self.nor); UV = np.array(self.uv); W = np.array(self.bw)
        bi = np.argsort(-W, axis=1)[:, :4]
        bw = np.take_along_axis(W, bi, 1)
        s = bw.sum(1, keepdims=True); s[s < 1e-9] = 1
        bw = bw / s
        bi = np.where(bw > 0, bi, 0)
        d = {"name": name, "skinned": True, "bones": OUR,
             "v": [round(float(a), 5) for a in P.flatten()],
             "n": [round(float(a), 4) for a in N.flatten()],
             "uv": [round(float(a), 5) for a in UV.flatten()],
             "bi": [int(a) for a in bi.flatten()],
             "bw": [round(float(a), 4) for a in bw.flatten()],
             "sub": [{"mat": m, "tri": idx} for m, idx in self.subs.items()],
             "shapes": self.shapes}
        json.dump(d, open(path, "w"), separators=(",", ":"))
        return len(P), sum(len(i) for i in self.subs.values()) // 3


def shoe_envelope(U, feet, L, rig, spec):
    """Push foot vertices out onto a rounded shoe volume (hides toes, gives a toe box and heel)."""
    U = U.copy()
    feet = np.array(feet)
    sneaker = spec["outfit"].get("sole") is not None
    for s, sx in (("L", -1), ("R", 1)):
        f = feet[(np.sign(U[feet, 0]) == sx)]
        if not len(f): continue
        P = U[f]
        cx = np.median(P[:, 0]); z0, z1 = P[:, 2].min() - 0.012, P[:, 2].max() + 0.018
        hw = np.percentile(np.abs(P[:, 0] - cx), 95) * 1.12 + 0.004
        top = L["ankleY"] + 0.035
        zt = (P[:, 2] - z0) / (z1 - z0)                            # 0 heel .. 1 toe
        h = np.where(zt < 0.55, top, top - (top - 0.05) * np.clip((zt - 0.55) / 0.45, 0, 1) ** 0.8)
        h = np.minimum(h, top)
        w = hw * np.where(zt > 0.85, np.sqrt(np.clip(1 - ((zt - 0.85) / 0.17) ** 2, 0.05, 1)), 1)
        w = w * np.where(zt < 0.1, np.sqrt(np.clip(zt / 0.1, 0.25, 1)), 1)
        yc = h / 2
        dx = (P[:, 0] - cx) / np.maximum(w, 1e-3); dy = (P[:, 1] - yc) / np.maximum(h / 2, 1e-3)
        n = (np.abs(dx) ** 2.6 + np.abs(dy) ** 2.6) ** (1 / 2.6)
        below = P[:, 1] < top
        k = np.where(below & (n < 1), 1 / np.maximum(n, 0.2), 1)
        P[:, 0] = cx + (P[:, 0] - cx) * np.where(below, np.maximum(k, 1), 1)
        P[:, 1] = np.where(below, yc + (P[:, 1] - yc) * np.maximum(k, 1), P[:, 1])
        P[:, 1] = np.maximum(P[:, 1], 0.0)
        # toe tip rounding: extend toes slightly forward
        P[:, 2] = np.where(below & (zt > 0.9), P[:, 2] + 0.008 * (zt - 0.9) / 0.1, P[:, 2])
        U[f] = P
    return U


def _tube(P, sel, a, b, r0, r1, k=1.0):
    """Push points of 'sel' outward to at least radius r(t) around segment a->b."""
    ax = b - a; ln = np.linalg.norm(ax); ax = ax / ln
    d = P[sel] - a
    t = np.clip(d @ ax / ln, 0, 1)
    radial = d - np.outer(d @ ax, ax)
    r = np.linalg.norm(radial, axis=1)
    rmin = r0 + (r1 - r0) * t
    push = np.maximum(0, rmin - r) * k
    P[sel] += radial / np.maximum(r, 1e-6)[:, None] * push[:, None]
    return P


def cloth_hang(U2, U, W, L, rig, spec, Mv, body_idx):
    o = spec["outfit"]
    seg = np.argmax(W, axis=1)
    P = U2.copy()
    idx = np.array(body_idx)
    y = U[:, 1]
    tr = Mv["trousers"][0] > 0
    jk = Mv["jacket"][0] > 0
    sx_ = {"L": -1, "R": 1}
    for s in ("L", "R"):
        hip, knee, ank = rig["hip" + s], rig["knee" + s], rig["ankle" + s] + np.array([0, 0.03, 0])
        if o.get("legs") is None:
            th = idx[(seg[idx] == J["Thigh" + s]) & tr[idx]]
            P = _tube(P, th, hip, knee, 0.085, 0.064, 0.9)
            sh = idx[(seg[idx] == J["Shin" + s]) & tr[idx]]
            P = _tube(P, sh, knee, ank, 0.062, 0.058, 1.0)
        sh_, el, wr = rig["shoulder" + s], rig["elbow" + s], rig["wrist" + s]
        ua = idx[(seg[idx] == J["UpperArm" + s]) & jk[idx]]
        P = _tube(P, ua, sh_ + (el - sh_) * 0.15, el, 0.058, 0.05, 0.9)
        fa = idx[(seg[idx] == J["ForeArm" + s]) & jk[idx]]
        P = _tube(P, fa, el, wr, 0.047, 0.043, 0.9)
    # boxy jacket / coat torso: no waist taper below the chest
    tor = idx[(seg[idx] == J["Torso"]) & jk[idx] & (y[idx] < L["chestY"]) & (y[idx] > L["hipY"] - 0.2)]
    band = idx[(seg[idx] == J["Torso"]) & (np.abs(y[idx] - L["chestY"]) < 0.02)]
    if len(band) and len(tor):
        bx = np.abs(U[band, 0]).max() * 0.9
        zf, zb = np.percentile(U[band, 2], 98), np.percentile(U[band, 2], 2)
        cz = (zf + zb) / 2; az = (zf - zb) / 2 * 1.0
        q = P[tor]
        k = np.clip((L["chestY"] - U[tor, 1]) / 0.12, 0, 1)            # blend in below the chest
        flare = 1 + 0.06 * np.clip((L["hipY"] - U[tor, 1]) / 0.12, 0, 1) * (1.6 if o.get("coat") else 1)
        ex = q[:, 0] / (bx * flare); ez = (q[:, 2] - cz) / (az * flare)
        r = np.sqrt(ex ** 2 + ez ** 2)
        scale = np.where(r < 1, 1 + (1 / np.maximum(r, 1e-3) - 1) * k * 0.85, 1)
        q[:, 0] *= scale; q[:, 2] = cz + (q[:, 2] - cz) * scale
        P[tor] = q
    return P


def build_char(B, key, S=2048):
    spec = dict(CAST[key]); spec["key"] = key
    spec["targets"] = {_resolve(k): v for k, v in spec["targets"].items()}
    spec["targets"]["expression/units/asian/mouth-compression"] = spec.get("mouth_close", 0.45)
    U, W, rig, s = build_body(B, spec)
    body_tris = tri_list(B, "body")
    n = len(U)
    nb = adjacency(body_tris, n)
    body_idx = B.group_verts("body")
    VN = vertex_normals(U, body_tris)
    L = landmarks(B, U, rig)

    # ---- texture maps on the rest pose
    tv = np.array([[c[0] for c in t] for t in body_tris]); tt = np.array([[c[1] for c in t] for t in body_tris])
    UVs = B.VT
    P, Nm, Wm, mask = raster_maps(UVs[tt], U[tv], VN[tv], W[tv], S)
    body_img, _ = paint_body(P, Nm, Wm, mask, L, rig, spec, S)
    hair_img = paint_hair(P, Nm, Wm, mask, L, spec, S)

    # ---- clothes volume: per-vertex thickness, smoothed; shoes smoothed into a shoe-like shape
    Mv = classify(U[None], VN[None], W[None], L, rig, spec)
    thick = laplace_scalar(Mv["thick"][0], nb, body_idx, 4)
    feet = [i for i in body_idx if U[i, 1] < L["ankleY"] + 0.05]
    U2 = laplace_pos(U, nb, feet, 12, 0.6)
    U2 = shoe_envelope(U2, feet, L, rig, spec)
    U2 = U2 + VN * thick[:, None]
    U2 = cloth_hang(U2, U, W, L, rig, spec, Mv, body_idx)
    # flatten soles
    U2[:, 1] = np.where(np.isin(np.arange(n), feet) & (U2[:, 1] < 0.004), 0.004, U2[:, 1])
    VN2 = vertex_normals(U2, body_tris)

    bld = Builder()
    bld.add(f"T:NPC_{key}_Body", U2, VN2, UVs, W, body_tris, track=True)
    # blink blend shape (MakeHuman expression units: eyelid closure)
    from mhcore import target as _tg
    blink = np.zeros_like(U)
    for side in ("left", "right"):
        i_, d_ = _tg(f"expression/units/asian/eye-{side}-closure")
        blink[i_] += d_
    blink = blink * s; blink[:, 0] *= -1
    bld.add_shape("blink", blink)

    # ---- hair
    Wv = W.copy()
    H, hsel = hair_shell(B, U, VN, W, body_tris, L, spec)
    whead = np.zeros_like(W); whead[:, J["Head"]] = 1
    if hsel:
        HN = vertex_normals(H, hsel)
        bld.add(f"T:NPC_{key}_Hair", H, HN, UVs, whead, hsel)
    if spec["style"] == "veil":
        add_curtain(bld, U, body_idx, L, spec, key)

    # ---- skirt / coat skirt (MakeHuman skirt helper)
    o = spec["outfit"]
    if o.get("skirt"):
        st = tri_list(B, "helper-skirt")
        cut = L["kneeY"] + o["skirt_to"]
        keep = [t for t in st if min(U[a, 1] for a, _ in t) > cut]
        sv = B.group_verts("helper-skirt")
        SU = U.copy()
        SN = vertex_normals(U, st)
        SU[sv] += SN[sv] * (0.02 if o.get("coat") else 0.016)
        ws = np.zeros_like(W)
        for i in sv:
            k = sstep(L["hipY"] - 0.22, L["hipY"] + 0.02, U[i, 1])
            side = sstep(-0.03, 0.03, U[i, 0])
            ws[i, J["Torso"]] = k + (1 - k) * 0.35
            ws[i, J["ThighL"]] = (1 - k) * 0.65 * (1 - side)
            ws[i, J["ThighR"]] = (1 - k) * 0.65 * side
        # cylindrical UVs for the skirt + painted texture
        SUV = np.zeros((len(U), 2))
        ang = np.arctan2(SU[:, 0], -SU[:, 2])   # front = pi -> u 0.5, seam at the back
        SUV[:, 0] = (ang / (2 * np.pi)) % 1.0 * 0.98 + 0.01
        SUV[:, 1] = np.clip((SU[:, 1] - (cut - 0.02)) / (L["hipY"] + 0.15 - cut), 0, 1) * 0.98 + 0.01
        nU = len(U)
        SUV2 = np.vstack([SUV, SUV + np.array([1.0, 0.0])])
        ktris, rtris = [], []
        for t in keep:
            us = [SUV[a, 0] for a, _ in t]
            if max(us) - min(us) > 0.5:      # wraps around the back seam: use shifted UV copies
                ktris.append(tuple((a, a + nU if SUV[a, 0] < 0.5 else a) for a, _ in t))
            else:
                ktris.append(tuple((a, a) for a, _ in t)); rtris.append(t)
        SN2 = vertex_normals(SU, keep)
        tv_ = np.array([[a for a, _ in t] for t in rtris])
        Ps, Ns, Ws, ms = raster_maps(SUV[tv_], SU[tv_], SN2[tv_], ws[tv_], 512)
        sk_img = paint_skirt(Ps, Ns, ms, L, spec)
        sk_img.save(f"{OUT}/tex/NPC_{key}_Skirt.png")
        bld.add(f"T:NPC_{key}_Skirt", SU, SN2, SUV2, ws, ktris)

    # ---- eyes
    Vmh = B.V.copy()
    from mhcore import morph
    Vmh = morph(B, spec)
    floor = Vmh[B.group_verts("body"), 1].min()
    EP, EVT, EF = fit_proxy(os.path.join(MH, "eyes/high-poly/high-poly.mhclo"), Vmh)
    EP = (EP - np.array([0, floor, 0])) * s; EP[:, 0] *= -1
    etris = []
    for f in EF:
        for k in range(1, len(f) - 1):
            etris.append((f[0], f[k + 1], f[k]))
    weye = np.zeros((len(EP), len(OUR))); weye[:, J["Eyes"]] = 1
    eye_alpha = np.asarray(Image.open(os.path.join(MH, "eyes/materials/brown_eye.png")).convert("RGBA"))[..., 3]
    keepE = []
    for t in etris:   # drop the transparent cornea shell (opaque material in Unity)
        uvc = np.mean([EVT[c[1]] for c in t], axis=0)
        a = eye_alpha[int((1 - uvc[1]) * 1023) % 1024, int(uvc[0] * 1023) % 1024]
        if a > 100: keepE.append(t)
    bld.add(f"T:NPC_{key}_Eye", EP, vertex_normals(EP, keepE), EVT, weye, keepE)
    # lid backing (shows when the eyes squash during a blink)
    lids = Model("lids", smooth=60)
    for side in ("L", "R"):
        c = rig["eye" + side]
        lids.sphere("LID", tuple(c + np.array([0, 0, -0.0035])), (0.0125, 0.0125, 0.0115), 14, 10)
    lid_uv = skin_uv_sample(B, U, L)
    v_, n_, uv_, g_ = lids.build()
    base = len(bld.pos)
    wl = np.zeros(len(OUR)); wl[J["Head"]] = 1
    for i in range(len(v_)):
        bld.pos.append(v_[i]); bld.nor.append(n_[i]); bld.uv.append(lid_uv); bld.bw.append(wl); bld.src.append(-1)
    bld.subs.setdefault(f"T:NPC_{key}_Body", []).extend([base + i for i in g_["LID"]])

    # ---- accessories
    if spec.get("glasses"):
        g = Model("glasses", smooth=0)
        ez = L["eyeZ"] + 0.026; ey = L["eyeY"] + 0.002
        for sx in (-1, 1):
            cx = sx * L["eyeX"]
            for (bx, by, bw, bh) in ((0, 0.014, 0.046, 0.003), (0, -0.014, 0.046, 0.003), (0.0225, 0, 0.003, 0.031), (-0.0225, 0, 0.003, 0.031)):
                g.box("Metal_Dark", (cx + sx * bx, ey + by, ez), (bw, bh, 0.003))
            g.box("Metal_Dark", (sx * (L["eyeX"] + 0.025), ey + 0.012, ez - 0.05), (0.003, 0.003, 0.1))
        g.box("Metal_Dark", (0, ey + 0.008, ez), (0.02, 0.003, 0.003))
        bld.add_model(g, "Head")
    if spec["style"] == "bun":
        b = Model("bun", smooth=60)
        bc = (0, L["eyeY"] + 0.05, L["headZc"] - 0.105)
        b.sphere("HAIR", bc, (0.045, 0.04, 0.035), 16, 10)
        b.sphere("Cloth_Net", bc, (0.048, 0.043, 0.038), 14, 9)
        v_, n_, uv_, g_ = b.build()
        base = len(bld.pos)
        hair_uv = hair_uv_sample(B, U, L)
        for i in range(len(v_)):
            bld.pos.append(v_[i]); bld.nor.append(n_[i]); bld.uv.append(hair_uv); bld.bw.append(wl); bld.src.append(-1)
        bld.subs.setdefault(f"T:NPC_{key}_Hair", []).extend([base + i for i in g_["HAIR"]])
        bld.subs.setdefault("Cloth_Net", []).extend([base + i for i in g_["Cloth_Net"]])
    # ---- textures + eye tint
    body_img.save(f"{OUT}/tex/NPC_{key}_Body.png")
    hair_img.save(f"{OUT}/tex/NPC_{key}_Hair.png")
    eye = np.asarray(Image.open(os.path.join(MH, "eyes/materials/brown_eye.png")).convert("RGB")).astype(np.float32) / 255
    lum = eye.mean(axis=2, keepdims=True)
    iris_mask = (np.abs(eye[..., 0] - eye[..., 2]) > 0.06)[..., None]
    tint = np.where(iris_mask, lum * spec["iris"][None, None] * 3.2, eye * np.array([0.92, 0.9, 0.88]))
    Image.fromarray((np.clip(tint, 0, 1) * 255).astype(np.uint8)).save(f"{OUT}/tex/NPC_{key}_Eye.png")

    nv, nt = bld.save(f"npc_{key}_skin", f"{OUT}/json/npc_{key}_skin.json")
    r = {"id": key, "height": spec["H"], "skinned": True,
         "neck": rig["neck"].tolist(),
         "eyes": (rig["eyesAbs"] - rig["neck"]).tolist(),
         "shoulderL": rig["shoulderL"].tolist(), "shoulderR": rig["shoulderR"].tolist(),
         "elbow": (rig["elbowR"] - rig["shoulderR"]).tolist(),
         "elbowL": (rig["elbowL"] - rig["shoulderL"]).tolist(), "elbowR": (rig["elbowR"] - rig["shoulderR"]).tolist(),
         "hipL": rig["hipL"].tolist(), "hipR": rig["hipR"].tolist(),
         "knee": (rig["kneeR"] - rig["hipR"]).tolist(),
         "kneeL": (rig["kneeL"] - rig["hipL"]).tolist(), "kneeR": (rig["kneeR"] - rig["hipR"]).tolist()}
    print(f"{key}: verts {nv} tris {nt}")
    return r, L


def face_surface_z(P, x, y, zc):
    sel = P[(np.abs(P[:, 0] - x) < 0.006) & (np.abs(P[:, 1] - y) < 0.006) & (P[:, 2] > zc)]
    return float(sel[:, 2].max()) if len(sel) else None


def add_curtain(bld, U, body_idx, L, spec, key):
    """Long straight hair: a double-sided sheet hugging the skull and falling to the shoulders, open at the face,
    plus a fringe over the right eye. Own UVs + strand texture."""
    P = U[body_idx]
    ytop = L["headTop"] - 0.005
    ybot = L["shY"] + 0.035
    zc = L["headZc"]
    def rad(y):
        band = P[np.abs(P[:, 1] - y) < 0.006]
        band = band[np.abs(band[:, 0]) < 0.12]
        if y < L["chinY"] or len(band) < 5:
            return None
        return np.abs(band[:, 0]).max(), band[:, 2].max() - zc, zc - band[:, 2].min()
    rows = 40; cols = 48
    ys = np.linspace(ytop, ybot, rows)
    last = None
    grid = np.zeros((rows, cols, 3)); uv = np.zeros((rows, cols, 2))
    a0, a1 = math.radians(48), math.radians(312)        # open front (0 = +Z)
    for j, y in enumerate(ys):
        r = rad(y)
        if r is None: r = last
        last = r
        rx, rzf, rzb = r
        hang = sstep(L["eyeY"] - 0.02, ybot, y)            # below the ears the hair hangs straight and a bit wider
        for i in range(cols):
            a = a0 + (a1 - a0) * i / (cols - 1)
            sx, cz = math.sin(a), math.cos(a)
            ex = (rx + 0.008) * (1 + 0.12 * hang)
            ez = ((rzf if cz > 0 else rzb) + 0.008) * (1 + 0.1 * hang)
            if y > L["eyeY"] + 0.02 or True:
                pass
            grid[j, i] = (sx * ex, y, zc + cz * ez)
            uv[j, i] = (i / (cols - 1), 1 - j / (rows - 1))
    # cap the crown: start at the very top as a point fan
    Pc = grid.reshape(-1, 3); UVc = uv.reshape(-1, 2)
    tris = []
    for j in range(rows - 1):
        for i in range(cols - 1):
            a, b, c, d = j * cols + i, j * cols + i + 1, (j + 1) * cols + i, (j + 1) * cols + i + 1
            tris.append(((a, a), (c, c), (b, b))); tris.append(((b, b), (c, c), (d, d)))
    # orientation: outward
    ok = []
    for t in tris:
        p = Pc[[t[0][0], t[1][0], t[2][0]]]
        nrm = np.cross(p[1] - p[0], p[2] - p[0]); cen = p.mean(0) - np.array([0, p.mean(0)[1], zc])
        ok.append(t if np.dot(nrm, cen) > 0 else (t[0], t[2], t[1]))
    Nc = vertex_normals(Pc, ok)
    W = np.zeros((len(Pc), len(OUR)))
    for k, p in enumerate(Pc):
        h = sstep(L["shY"] + 0.03, L["chinY"], p[1])
        W[k, J["Head"]] = h; W[k, J["Torso"]] = 1 - h
    mat = f"T:NPC_{key}_Curtain"
    bld.add(mat, Pc, Nc, UVc, W, ok)
    back = [(t[0], t[2], t[1]) for t in ok]
    Pb = Pc - Nc * 0.003
    bld.add(mat, Pb, -Nc, UVc, W, back)
    # fringe over the right eye: a curved strip from the parting down to the cheekbone
    fr = np.zeros((14, 8, 3)); fuv = np.zeros((14, 8, 2))
    for j in range(14):
        t = j / 13
        y = L["eyeY"] + 0.075 - t * 0.105
        for i in range(8):
            w = i / 7
            wid = 0.044 * (1 - 0.65 * t ** 1.5)
            x = 0.008 + t * 0.016 + w * wid
            zs = face_surface_z(P, x, y, zc)
            z = (zs if zs is not None else L["eyeZ"]) + 0.012 + 0.004 * math.sin(t * math.pi)
            fr[j, i] = (x, y, z)
            fuv[j, i] = (w * 0.2 + 0.4, 1 - t)
    Pf = fr.reshape(-1, 3); UVf = fuv.reshape(-1, 2)
    ft = []
    for j in range(13):
        for i in range(7):
            a, b, c, d = j * 8 + i, j * 8 + i + 1, (j + 1) * 8 + i, (j + 1) * 8 + i + 1
            for tt in (((a, a), (c, c), (b, b)), ((b, b), (c, c), (d, d))):
                p = Pf[[tt[0][0], tt[1][0], tt[2][0]]]
                nrm = np.cross(p[1] - p[0], p[2] - p[0])
                ft.append(tt if nrm[2] > 0 else (tt[0], tt[2], tt[1]))
    Nf = vertex_normals(Pf, ft)
    Wf = np.zeros((len(Pf), len(OUR))); Wf[:, J["Head"]] = 1
    bld.add(mat, Pf, Nf, UVf, Wf, ft)
    bld.add(mat, Pf - Nf * 0.002, -Nf, UVf, Wf, [(t[0], t[2], t[1]) for t in ft])
    # strand texture
    Wt, Ht = 256, 512
    xx = np.linspace(0, 1, Wt)[None, :].repeat(Ht, 0); yy = np.linspace(0, 1, Ht)[:, None].repeat(Wt, 1)
    rng = np.random.default_rng(3)
    st = np.zeros((Ht, Wt))
    for k in range(6):
        f = rng.uniform(40, 220); ph = rng.uniform(0, 6.28)
        st += np.sin(xx * f * 6.28 + ph + 0.6 * np.sin(yy * 9 + k)) / (k + 1)
    base = spec["hair"]
    img = base[None, None] * (1 + 0.45 * st[..., None] / 2.5) + 0.05 * (1 - yy[..., None]) * 0.4
    Image.fromarray((np.clip(img, 0, 1) * 255).astype(np.uint8)).save(f"{OUT}/tex/NPC_{key}_Curtain.png")


def skin_uv_sample(B, U, L):
    """UV of a forehead/cheek skin texel (used for the eyelid backing)."""
    best, bd = (0.5, 0.5), 1e9
    target = np.array([0.03, L["eyeY"] - 0.03, L["eyeZ"] + 0.0])
    for fi in B.groups["body"]:
        for vi, ti in B.faces[fi][1]:
            d = np.sum((U[vi] - target) ** 2)
            if d < bd: bd, best = d, tuple(B.VT[ti])
    return best


def hair_uv_sample(B, U, L):
    best, bd = (0.5, 0.5), 1e9
    target = np.array([0.0, L["headTop"], L["headZc"]])
    for fi in B.groups["body"]:
        for vi, ti in B.faces[fi][1]:
            d = np.sum((U[vi] - target) ** 2)
            if d < bd: bd, best = d, tuple(B.VT[ti])
    return best


if __name__ == "__main__":
    B = Base()
    keys = sys.argv[1:] or list(CAST)
    rp = f"{OUT}/_rig_mh.json"
    rigs = json.load(open(rp))["rigs"] if os.path.exists(rp) else []
    rigs = [r for r in rigs if r["id"] not in keys]
    for k in keys:
        r, L = build_char(B, k)
        rigs.append(r)
    json.dump({"rigs": rigs}, open(rp, "w"), indent=1)
