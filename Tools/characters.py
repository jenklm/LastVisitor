"""
Characters v2 — 《마지막 방문자》 EP.01 cast.
Each character is split at real joints so Unity can pose/animate without a rig:
  torso (pivot ground) · head (pivot neck) · eyes (pivot eye line, child of head — for blinking)
  upperArmL/R (pivot shoulder) · foreArmL/R (pivot elbow, child of upper arm)
  thighL/R (pivot hip) · shinL/R (pivot knee, child of thigh)
Coordinates: Unity space, meters, model faces +Z.
"""
import math
import numpy as np
from meshlib import Model
from head_v3 import build_head, eye_pivot


def ring(y, rx, rz, cz=0.0, cx=0.0, seg=12):
    return [(cx + math.cos(2 * math.pi * i / seg) * rx, y, cz + math.sin(2 * math.pi * i / seg) * rz) for i in range(seg)]


def cap(m, mat, center, radii, y_front, y_back, seg=18, rings=12):
    """Hair shell: the part of an ellipsoid above a plane tilted from y_back (nape) to y_front (hairline)."""
    cx, cy, cz = center
    rx, ry, rz = radii
    pts = []
    for j in range(rings + 1):
        phi = math.pi * j / rings
        for i in range(seg):
            th = 2 * math.pi * i / seg
            x, y, z = rx * math.sin(phi) * math.cos(th), ry * math.cos(phi), rz * math.sin(phi) * math.sin(th)
            lim = y_back + (y_front - y_back) * (z + rz) / (2 * rz)
            if cy + y >= lim:
                pts.append((cx + x, cy + y, cz + z))
    m.hull(pts, mat)


def loft(m, mat, rings):
    """Convex hull between consecutive rings (each pair = one convex piece)."""
    for a, b in zip(rings[:-1], rings[1:]):
        m.hull(a + b, mat)


# ------------------------------------------------------------------ cast
CAST = {
    # 한서진 — 지배인. 꼿꼿하고 마른 체형, 쓰리피스 수트, 흰 장갑, 금색 명찰, 빗어 넘긴 가르마
    "manager": dict(H=1.80, sw=0.205, hw=0.155, waist=0.13, depth=0.115, hs=0.98, arm=0.043, leg=0.062, fem=False,
                    skin="Skin_Light", hair="Hair_Black", hairstyle="sidepart", brows="flat",
                    top="Cloth_Navy", vest="Cloth_Vest", shirt="Cloth_Shirt", tie="Cloth_Tie", bottom="Cloth_Navy",
                    shoe="Shoe_Black", hand="Glove_White", jacket=True, badge=True, pocket="Cloth_Red", watch=False,
                    glasses=False, stubble=False, coat=0, apron=False),
    # 윤태오 — 장기 투숙객. 구부정, 헝클어진 머리, 수염 자국, 열린 코듀로이 재킷, 빠져나온 셔츠, 운동화
    "guest": dict(H=1.76, sw=0.215, hw=0.165, waist=0.15, depth=0.13, hs=1.0, arm=0.048, leg=0.068, fem=False,
                  skin="Skin_Mid", hair="Hair_Brown", hairstyle="messy", brows="angry",
                  top="Cloth_Brown", vest=None, shirt="Cloth_Gray", tie=None, bottom="Cloth_Jeans",
                  shoe="Shoe_Sneaker", hand=None, jacket=True, open_jacket=True, untucked=True, badge=False, pocket=None,
                  watch=True, glasses=False, stubble=True, coat=0, apron=False),
    # 박미정 — 청소 직원. 작고 둥근 체형, 회색 섞인 쪽머리+머리망, 앞치마, 노란 고무장갑, 걸레
    "cleaner": dict(H=1.58, sw=0.19, hw=0.18, waist=0.165, depth=0.13, hs=1.03, arm=0.046, leg=0.066, fem=True,
                    skin="Skin_Light", hair="Hair_Gray", hairstyle="bun", brows="worried",
                    top="Cloth_Uniform", vest=None, shirt="Cloth_Uniform", tie=None, bottom="Cloth_Uniform",
                    shoe="Shoe_Black", hand="Glove_Yellow", jacket=False, badge=True, pocket=None, watch=False,
                    glasses=False, stubble=False, coat=0, apron=True, scarf="Cloth_Scarf"),
    # 이현 — 정체불명. 지나치게 크고 마름, 목까지 채운 긴 코트, 창백한 피부, 한쪽 눈을 가린 머리
    "stranger": dict(H=1.88, sw=0.19, hw=0.14, waist=0.12, depth=0.105, hs=0.96, arm=0.04, leg=0.058, fem=False,
                     skin="Skin_Pale", hair="Hair_Black", hairstyle="veil", brows="none",
                     top="Cloth_Coat", vest=None, shirt="Cloth_Charcoal", tie=None, bottom="Cloth_Charcoal",
                     shoe="Shoe_Black", hand=None, jacket=False, badge=False, pocket=None, watch=False,
                     glasses=False, stubble=False, coat=0.62, apron=False, collar=True, long_arms=1.08),
    # 강도윤 — 피해자. 다부진 체격, 회색 정장, 안경, 넓은 이마(M자), 넥타이핀
    "victim": dict(H=1.77, sw=0.225, hw=0.175, waist=0.17, depth=0.14, hs=1.02, arm=0.05, leg=0.07, fem=False,
                   skin="Skin_Light", hair="Hair_Black", hairstyle="receding", brows="thick",
                   top="Cloth_Gray", vest=None, shirt="Cloth_Shirt", tie="Cloth_NavyTie", bottom="Cloth_Gray",
                   shoe="Shoe_Brown", hand=None, jacket=True, badge=False, pocket=None, watch=True,
                   glasses=True, stubble=False, coat=0, apron=False),
}


def dims(c):
    H = c["H"]
    la = c.get("long_arms", 1.0)
    d = dict(
        hipY=0.515 * H, waistY=0.6 * H, chestY=0.73 * H, shY=0.815 * H, neckY=0.852 * H,
        thigh=0.245 * H, shin=0.27 * H, upper=0.175 * H * la, fore=0.15 * H * la, hand=0.085 * H,
    )
    return d


def build(key):
    c = CAST[key]
    d = dims(c)
    H, sw, hw, wa, dp = c["H"], c["sw"], c["hw"], c["waist"], c["depth"]
    P = {}

    # ============================================================ TORSO
    t = Model(f"npc_{key}_torso", smooth=38)
    top, shirt, bottom = c["top"], c["shirt"], c["bottom"]
    # pelvis (trousers/skirt top)
    loft(t, bottom, [ring(d["hipY"] - 0.07, hw, dp * 0.95), ring(d["hipY"] + 0.06, hw * 0.98, dp)])
    if c["fem"]:
        # A-line skirt down to the knee
        loft(t, bottom, [ring(d["hipY"] + 0.02, hw * 1.02, dp * 1.02, seg=14), ring(d["hipY"] - d["thigh"] * 0.9, hw * 1.32, dp * 1.25, seg=14)])
    # waist → chest (jacket / uniform / coat)
    body_mat = top
    loft(t, body_mat, [ring(d["hipY"] + 0.05, hw * 1.01, dp * 1.02), ring(d["waistY"], wa, dp * 0.98)])
    loft(t, body_mat, [ring(d["waistY"], wa, dp * 0.98), ring(d["chestY"], sw * 0.93, dp * 1.12, cz=0.01), ring(d["shY"] + 0.005, sw * 0.8, dp * 0.9)])
    # shoulders (rounded)
    for sx in (-1, 1):
        t.sphere(top, (sx * (sw - 0.02), d["shY"] - 0.035, 0), (0.06, 0.045, dp * 0.82), 14, 9)
    # neck
    t.cyl(c["skin"], (0, d["shY"] - 0.04, -0.005), 0.048 * c["hs"], d["neckY"] - d["shY"] + 0.06, 0.045 * c["hs"], seg=10)
    zf = dp * 1.12 + 0.01   # chest front surface (approx)

    # shirt V and collar
    if c.get("collar"):   # stranger: high buttoned coat collar
        t.cyl(top, (0, d["shY"] - 0.03, -0.005), 0.075, 0.12, 0.068, seg=12)
    else:
        v = [(-0.06, d["shY"] - 0.0), (0.06, d["shY"] - 0.0), (0, d["chestY"] - 0.09)]
        t.prism(shirt, v, zf - 0.035, zf - 0.005)
        for sx in (-1, 1):   # collar points
            t.hull([(sx * 0.055, d["shY"] + 0.01, zf - 0.06), (sx * 0.02, d["shY"] - 0.03, zf - 0.01),
                    (sx * 0.065, d["shY"] - 0.05, zf - 0.02), (sx * 0.06, d["shY"] + 0.02, zf - 0.08)], shirt)
    if c.get("tie"):
        t.prism(c["tie"], [(-0.022, d["shY"] - 0.035), (0.022, d["shY"] - 0.035), (0.03, d["chestY"] - 0.17), (0, d["chestY"] - 0.2), (-0.03, d["chestY"] - 0.17)], zf - 0.012, zf + 0.004)
        t.box(c["tie"], (0, d["shY"] - 0.035, zf - 0.008), (0.045, 0.035, 0.02), 0.006)
        if key == "victim":
            t.box("Metal_Brass", (0, d["chestY"] - 0.1, zf + 0.006), (0.05, 0.008, 0.006))
    if c.get("vest"):
        t.prism(c["vest"], [(-0.07, d["chestY"] - 0.03), (0.07, d["chestY"] - 0.03), (0.09, d["waistY"] - 0.03), (-0.09, d["waistY"] - 0.03)], zf - 0.03, zf - 0.008)
        for i in range(3):
            t.sphere("Metal_Brass", (0, d["waistY"] + 0.01 + i * 0.045, zf - 0.004), 0.008, 6, 4)
    if c.get("jacket"):
        op = c.get("open_jacket", False)
        gap = 0.08 if op else 0.025
        for sx in (-1, 1):   # lapels
            t.hull([(sx * 0.055, d["shY"] - 0.01, zf - 0.02), (sx * (gap + 0.005), d["chestY"] - 0.12, zf + 0.004),
                    (sx * (gap + 0.06), d["chestY"] - 0.06, zf + 0.0), (sx * 0.12, d["shY"] - 0.04, zf - 0.03),
                    (sx * 0.07, d["chestY"] - 0.04, zf - 0.01)], top if key != "manager" else "Cloth_Vest")
        if op:   # open front shows the shirt
            t.prism(shirt, [(-0.07, d["chestY"] - 0.08), (0.07, d["chestY"] - 0.08), (0.075, d["hipY"] + 0.02), (-0.075, d["hipY"] + 0.02)], zf - 0.035, zf - 0.012)
        else:
            for i in range(2):
                t.sphere("Plastic_Black", (0.01, d["waistY"] - 0.01 + i * 0.07, zf - 0.006), 0.009, 6, 4)
        # pockets
        for sx in (-1, 1):
            t.box(top, (sx * 0.1, d["waistY"] - 0.04, zf - 0.03), (0.09, 0.012, 0.02))
        if c.get("pocket"):
            t.hull([(-0.135, d["chestY"] - 0.035, zf - 0.03), (-0.095, d["chestY"] - 0.035, zf - 0.03),
                    (-0.11, d["chestY"] - 0.005, zf - 0.035), (-0.125, d["chestY"] + 0.0, zf - 0.035), (-0.115, d["chestY"] - 0.03, zf - 0.015)], c["pocket"])
    if c.get("untucked"):
        loft(t, shirt, [ring(d["hipY"] + 0.0, hw * 0.9, dp * 0.92), ring(d["hipY"] - 0.06, hw * 0.93, dp * 0.95)])
    if c.get("badge"):
        bx = 0.11 if key == "manager" else -0.1
        t.box("Metal_Brass", (bx, d["chestY"] - 0.02, zf - 0.012), (0.065, 0.02, 0.008), 0.003)
    if not c["fem"] and not c.get("coat"):
        t.box("Leather_Black", (0, d["hipY"] + 0.035, 0), (hw * 2.05, 0.03, dp * 2.05), 0.01)   # belt line
        t.box("Metal_Brass", (0, d["hipY"] + 0.035, dp + 0.01), (0.035, 0.022, 0.01))
    if c.get("coat"):
        L = c["coat"]
        loft(t, top, [ring(d["hipY"] + 0.06, hw * 1.12, dp * 1.12, seg=14), ring(d["hipY"] - L, hw * 1.5, dp * 1.45, seg=14)])
        for i in range(5):
            t.sphere("Plastic_Black", (0.0, d["chestY"] - 0.02 - i * 0.09, zf - 0.004 + (0.0 if i < 2 else 0.01)), 0.009, 6, 4)
        t.box(top, (0, d["waistY"] - 0.02, 0), (wa * 2.15, 0.04, dp * 2.2), 0.012)   # belt
    if c.get("apron"):
        t.prism("Cloth_Apron", [(-0.13, d["chestY"] - 0.02), (0.13, d["chestY"] - 0.02), (0.15, d["waistY"] - 0.0), (-0.15, d["waistY"])], zf - 0.03, zf - 0.012)
        yt, yb = d["waistY"] - 0.03, d["hipY"] - d["thigh"] * 0.85
        zt, zb = dp * 1.0 + 0.012, dp * 1.25 + 0.016          # follows the A-line skirt
        t.hull([(-0.17, yt, zt), (0.17, yt, zt), (-0.17, yt, zt + 0.01), (0.17, yt, zt + 0.01),
                (-0.22, yb, zb), (0.22, yb, zb), (-0.22, yb, zb + 0.01), (0.22, yb, zb + 0.01)], "Cloth_Apron")
        zp = zt + (zb - zt) * 0.35
        t.box("Cloth_Apron", (0.08, d["hipY"] - 0.08, zp + 0.012), (0.12, 0.09, 0.008))        # front pocket
        t.box("Towel", (0.12, d["hipY"] - 0.13, zp + 0.02), (0.06, 0.16, 0.016), 0.006)          # cloth hanging from pocket
        for sx in (-1, 1):
            t.box("Cloth_Apron", (sx * 0.1, d["shY"] - 0.06, 0.0), (0.025, 0.01, dp * 2.1))    # straps
    if c.get("scarf"):
        t.cyl(c["scarf"], (0, d["shY"] - 0.035, -0.005), 0.07, 0.05, 0.06, seg=12)
    P["torso"] = t

    # ============================================================ HEAD + EYES (v3 smooth surface, see head_v3.py)
    skin = c["skin"]
    h, e, _ = build_head(key, c, c["hs"])
    P["head"] = h
    P["eyes"] = e

    # ============================================================ ARMS
    sleeve = top
    for side, sx in (("L", -1), ("R", 1)):
        u = Model(f"npc_{key}_upperArm{side}", smooth=38)
        a = c["arm"]
        u.sphere(sleeve, (sx * -0.004, -0.02, 0), (a * 1.22, a * 1.4, a * 1.28), 14, 9)   # rounded shoulder cap
        loft(u, sleeve, [ring(-0.03, a * 1.2, a * 1.26, seg=14), ring(-d["upper"] * 0.55, a * 1.05, a * 1.1, seg=14), ring(-d["upper"], a * 0.92, a * 0.98, seg=14)])
        P["upperArm" + side] = u

        f = Model(f"npc_{key}_foreArm{side}", smooth=38)
        loft(f, sleeve, [ring(0.01, a * 0.95, a * 1.0, seg=10), ring(-d["fore"] * 0.92, a * 0.78, a * 0.82, seg=10)])
        if key not in ("stranger",):
            loft(f, shirt if c.get("jacket") else sleeve, [ring(-d["fore"] * 0.86, a * 0.72, a * 0.76, seg=8), ring(-d["fore"] * 1.0, a * 0.7, a * 0.74, seg=8)])  # cuff
        handmat = c["hand"] or skin
        hy = -d["fore"] - 0.005
        f.box(handmat, (0, hy - 0.04, 0.004), (0.028, 0.08, 0.072), 0.012)                       # palm
        f.box(handmat, (0, hy - 0.095, 0.006), (0.024, 0.045, 0.066), 0.01)                      # fingers
        f.hull([(sx * -0.004, hy - 0.02, 0.035), (sx * 0.012, hy - 0.035, 0.05), (sx * 0.006, hy - 0.07, 0.055), (sx * -0.006, hy - 0.06, 0.04)], handmat)  # thumb
        if c.get("watch") and side == "L":
            f.cyl("Metal_Chrome", (0, -d["fore"] * 0.9, 0), a * 0.82, 0.018, seg=10)
            f.box("Plastic_Black", (sx * a * 0.8, -d["fore"] * 0.9 + 0.009, 0), (0.006, 0.022, 0.022))
        if c.get("hand") == "Glove_Yellow":
            loft(f, "Glove_Yellow", [ring(-d["fore"] * 0.7, a * 0.86, a * 0.9, seg=8), ring(-d["fore"] * 0.98, a * 0.78, a * 0.82, seg=8)])
        P["foreArm" + side] = f

    # ============================================================ LEGS
    for side, sx in (("L", -1), ("R", 1)):
        g = Model(f"npc_{key}_thigh{side}", smooth=38)
        l = c["leg"]
        legmat = "Stocking" if c["fem"] else bottom
        coat_hides = False
        loft(g, legmat, [ring(0.02, l * 1.25, l * 1.3, seg=10), ring(-d["thigh"], l * 0.92, l * 0.98, seg=10)])
        P["thigh" + side] = g

        s = Model(f"npc_{key}_shin{side}", smooth=38)
        loft(s, legmat, [ring(0.01, l * 0.95, l * 1.0, seg=10), ring(-d["shin"] * 0.55, l * 0.86, l * 0.92, cz=-0.005, seg=10), ring(-d["shin"] + 0.07, l * 0.68, l * 0.72, seg=10)])
        if not c["fem"]:   # trouser hem
            loft(s, bottom, [ring(-d["shin"] + 0.095, l * 0.82, l * 0.86, seg=10), ring(-d["shin"] + 0.06, l * 0.86, l * 0.9, seg=10)])
        shoe = c["shoe"]
        fy = -d["shin"]
        if shoe == "Shoe_Sneaker":
            s.box("Shoe_Sneaker", (0, fy + 0.04, 0.035), (0.1, 0.07, 0.26), 0.03)
            s.box("Rubber_White", (0, fy + 0.012, 0.035), (0.106, 0.024, 0.27), 0.008)
        else:
            s.box(shoe, (0, fy + 0.035, 0.04), (0.095, 0.06, 0.25), 0.025)
            s.box("Rubber", (0, fy + 0.008, 0.04), (0.1, 0.016, 0.255), 0.004)
            if c["fem"]:
                s.box(shoe, (0, fy + 0.02, -0.06), (0.05, 0.04, 0.05), 0.01)
        P["shin" + side] = s
    return P


def rig(key):
    c = CAST[key]
    d = dims(c)
    hs = c["hs"]
    sw, hw = c["sw"], c["hw"]
    R = 0.108 * hs
    return {
        "id": key, "height": c["H"],
        "neck": [0, round(d["neckY"], 4), 0],
        "eyes": eye_pivot(key, hs),
        "shoulderL": [round(-(sw + 0.02), 4), round(d["shY"] - 0.04, 4), 0],
        "shoulderR": [round(sw + 0.02, 4), round(d["shY"] - 0.04, 4), 0],
        "elbow": [0, round(-d["upper"], 4), 0],
        "hipL": [round(-hw * 0.52, 4), round(d["hipY"], 4), 0],
        "hipR": [round(hw * 0.52, 4), round(d["hipY"], 4), 0],
        "knee": [0, round(-d["thigh"], 4), 0],
    }


EXTRA_PALETTE = {
    "Eye_White":   (0.86, 0.84, 0.80, 0.0, 0.7, 0),
    "Eye_Pale":    (0.55, 0.58, 0.60, 0.0, 0.9, 0),
    "Skin_Stubble": (0.56, 0.45, 0.39, 0.0, 0.15, 0),
    "Skin_Shadow": (0.70, 0.53, 0.45, 0.0, 0.2, 0),
    "Lip":         (0.55, 0.30, 0.30, 0.0, 0.4, 0),
    "Lip_Male":    (0.58, 0.40, 0.36, 0.0, 0.3, 0),
    "Glove_White": (0.90, 0.89, 0.86, 0.0, 0.2, 0),
    "Glove_Yellow": (0.85, 0.66, 0.12, 0.0, 0.55, 0),
    "Cloth_Vest":  (0.04, 0.05, 0.10, 0.0, 0.3, 0),
    "Cloth_Red":   (0.55, 0.08, 0.08, 0.0, 0.4, 0),
    "Cloth_NavyTie": (0.08, 0.1, 0.22, 0.0, 0.45, 0),
    "Cloth_Scarf": (0.36, 0.28, 0.40, 0.0, 0.2, 0),
    "Cloth_Net":   (0.30, 0.30, 0.30, 0.0, 0.1, 0),
    "Hair_White":  (0.72, 0.70, 0.68, 0.0, 0.35, 0),
    "Shoe_Sneaker": (0.30, 0.32, 0.30, 0.0, 0.3, 0),
    "Rubber_White": (0.86, 0.85, 0.82, 0.0, 0.3, 0),
}
