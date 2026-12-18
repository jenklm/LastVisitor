"""
All 3D models for EP.01 Hotel Lumen. Run: python3 models.py <out_dir>
Convention: pivot = bottom center, model FRONT faces +Z (Unity forward).
Exceptions noted per model (door leaf pivot = hinge, NPC parts pivot = joint).
"""
import math, sys, os, json
from meshlib import Model

M = {}


def reg(fn):
    M[fn.__name__] = fn
    return fn


# ============================================================ FURNITURE
@reg
def bed():
    m = Model("bed")
    W, L = 1.6, 2.1
    m.box("Wood_Dark", (0, 0.22, 0), (W, 0.22, L), 0.02)                 # frame
    for x in (-W / 2 + 0.05, W / 2 - 0.05):
        for z in (-L / 2 + 0.05, L / 2 - 0.05):
            m.box("Wood_Dark", (x, 0.06, z), (0.08, 0.12, 0.08))           # legs
    m.box("Fabric_White", (0, 0.43, 0.02), (W - 0.06, 0.2, L - 0.1), 0.05)  # mattress
    m.box("Fabric_Red", (0, 0.535, 0.45), (W - 0.02, 0.04, 0.95), 0.02)     # blanket
    m.box("Fabric_Red", (0, 0.38, 0.92), (W + 0.0, 0.3, 0.03), 0.01)        # blanket fold front
    for x in (-0.38, 0.38):
        m.box("Fabric_White", (x, 0.58, -0.78), (0.62, 0.12, 0.36), 0.05)  # pillows
    m.box("Wood_Dark", (0, 0.65, -L / 2 + 0.03), (W + 0.06, 1.3, 0.06), 0.015)  # headboard
    m.box("Wood_Mid", (0, 0.85, -L / 2 + 0.065), (W - 0.2, 0.6, 0.02))
    m.box("Wood_Dark", (0, 1.33, -L / 2 + 0.03), (W + 0.12, 0.06, 0.1), 0.01)
    return m


@reg
def nightstand():
    m = Model("nightstand")
    m.box("Wood_Dark", (0, 0.3, 0), (0.5, 0.5, 0.42), 0.01)
    m.box("Wood_Dark", (0, 0.565, 0), (0.54, 0.03, 0.45), 0.008)
    m.box("Wood_Mid", (0, 0.42, 0.212), (0.44, 0.18, 0.01))
    m.box("Wood_Mid", (0, 0.2, 0.212), (0.44, 0.18, 0.01))
    for y in (0.42, 0.2):
        m.sphere("Metal_Brass", (0, y, 0.225), 0.018, 8, 4)
    for x in (-0.22, 0.22):
        for z in (-0.18, 0.18):
            m.cyl("Wood_Dark", (x, 0, z), 0.02, 0.05, 0.025, 6)
    return m


@reg
def desk():
    m = Model("desk")
    m.box("Wood_Mid", (0, 0.73, 0), (1.2, 0.04, 0.6), 0.01)
    for x in (-0.56, 0.56):
        for z in (-0.26, 0.26):
            m.box("Wood_Dark", (x, 0.355, z), (0.05, 0.71, 0.05))
    m.box("Wood_Dark", (0.35, 0.62, 0.0), (0.42, 0.18, 0.55))
    m.box("Wood_Mid", (0.35, 0.62, 0.278), (0.38, 0.14, 0.01))
    m.sphere("Metal_Brass", (0.35, 0.62, 0.29), 0.015, 8, 4)
    m.box("Wood_Dark", (0, 0.12, -0.26), (1.1, 0.04, 0.03))
    return m


@reg
def chair():
    m = Model("chair")
    m.box("Fabric_Red", (0, 0.47, 0), (0.46, 0.08, 0.44), 0.02)
    for x in (-0.2, 0.2):
        for z in (-0.19, 0.19):
            m.box("Wood_Dark", (x, 0.215, z), (0.04, 0.43, 0.04))
    for x in (-0.2, 0.2):
        m.box("Wood_Dark", (x, 0.75, -0.2), (0.04, 0.5, 0.04))
    m.box("Wood_Dark", (0, 0.96, -0.2), (0.46, 0.08, 0.04), 0.01)
    m.box("Wood_Dark", (0, 0.7, -0.2), (0.36, 0.05, 0.03))
    return m


@reg
def wardrobe():
    m = Model("wardrobe")
    m.box("Wood_Dark", (0, 1.0, 0), (1.0, 1.9, 0.58), 0.01)
    m.box("Wood_Dark", (0, 1.98, 0), (1.08, 0.06, 0.64), 0.015)
    m.box("Wood_Dark", (0, 0.04, 0), (1.04, 0.08, 0.6))
    for x in (-0.245, 0.245):
        m.box("Wood_Mid", (x, 1.02, 0.292), (0.46, 1.7, 0.01))
        m.box("Wood_Dark", (x, 1.25, 0.299), (0.36, 0.7, 0.006))
        m.box("Wood_Dark", (x, 0.6, 0.299), (0.36, 0.5, 0.006))
    for x in (-0.04, 0.04):
        m.cyl("Metal_Brass", (x, 1.0, 0.3), 0.01, 0.03, seg=6, axis='z')
    return m


@reg
def sofa():
    m = Model("sofa")
    W = 2.0
    m.box("Fabric_Green", (0, 0.28, 0.02), (W, 0.26, 0.82), 0.04)
    for x in (-0.48, 0.48):
        m.box("Fabric_Green", (x, 0.47, 0.06), (0.92, 0.14, 0.7), 0.05)
    m.box("Fabric_Green", (0, 0.62, -0.33), (W, 0.66, 0.2), 0.06)
    for x in (-W / 2 + 0.08, W / 2 - 0.08):
        m.box("Fabric_Green", (x, 0.5, 0.02), (0.18, 0.4, 0.84), 0.06)
    for x in (-W / 2 + 0.08, W / 2 - 0.08):
        for z in (-0.33, 0.36):
            m.cyl("Wood_Dark", (x, 0, z), 0.03, 0.15, 0.025, 8)
    return m


@reg
def armchair():
    m = Model("armchair")
    m.box("Leather_Brown", (0, 0.27, 0), (0.85, 0.24, 0.8), 0.04)
    m.box("Leather_Brown", (0, 0.45, 0.05), (0.6, 0.12, 0.62), 0.04)
    m.box("Leather_Brown", (0, 0.68, -0.33), (0.85, 0.75, 0.16), 0.06)
    for x in (-0.36, 0.36):
        m.box("Leather_Brown", (x, 0.52, 0.0), (0.14, 0.32, 0.8), 0.05)
    for x in (-0.35, 0.35):
        for z in (-0.32, 0.32):
            m.cyl("Wood_Dark", (x, 0, z), 0.03, 0.15, 0.025, 8)
    return m


@reg
def coffee_table():
    m = Model("coffee_table")
    m.cyl("Wood_Dark", (0, 0.44, 0), 0.45, 0.04, seg=20)
    m.cyl("Wood_Mid", (0, 0.42, 0), 0.43, 0.02, seg=20)
    for i in range(3):
        a = i * 2 * math.pi / 3
        m.box("Wood_Dark", (math.cos(a) * 0.25, 0.21, math.sin(a) * 0.25), (0.04, 0.42, 0.04), rot=(0, -math.degrees(a), 0))
    m.cyl("Wood_Dark", (0, 0.1, 0), 0.27, 0.03, seg=12)
    return m


@reg
def side_table():
    m = Model("side_table")
    m.cyl("Wood_Dark", (0, 0.6, 0), 0.25, 0.03, seg=16)
    m.cyl("Wood_Dark", (0, 0.05, 0), 0.03, 0.55, seg=8)
    m.cyl("Wood_Dark", (0, 0, 0), 0.2, 0.05, 0.15, seg=12)
    return m


@reg
def front_desk():
    """Reception counter. 3.2 wide. Guest side = +Z. Clerk side = -Z."""
    m = Model("front_desk")
    W = 3.2
    m.box("Wood_Dark", (0, 0.55, 0.15), (W, 1.1, 0.22), 0.01)              # front panel
    m.box("Wood_Mid", (0, 1.13, 0.2), (W + 0.08, 0.05, 0.36), 0.01)        # top counter
    m.box("Wood_Dark", (0, 0.76, -0.2), (W, 0.04, 0.55))                   # work surface
    m.box("Wood_Dark", (0, 0.37, -0.25), (W, 0.74, 0.08))                  # inner wall
    for x in (-W / 2 + 0.03, W / 2 - 0.03):
        m.box("Wood_Dark", (x, 0.55, -0.05), (0.06, 1.1, 0.6))             # ends
    for i in range(5):
        x = -W / 2 + 0.32 + i * (W - 0.64) / 4
        m.box("Wood_Mid", (x, 0.55, 0.265), (0.5, 0.75, 0.01))            # panels
        m.box("Metal_Brass", (x, 0.55, 0.27), (0.42, 0.01, 0.005))
    m.box("Metal_Brass", (0, 0.06, 0.265), (W, 0.06, 0.02))
    return m


@reg
def key_rack():
    """Wall cabinet with key cubbies. Back against wall at -Z."""
    m = Model("key_rack")
    W, H = 1.8, 1.1
    m.box("Wood_Dark", (0, H / 2, 0), (W, H, 0.06))
    m.box("Wood_Dark", (0, H + 0.04, 0.03), (W + 0.1, 0.08, 0.14), 0.01)
    m.box("Wood_Dark", (0, -0.02, 0.03), (W + 0.06, 0.05, 0.12))
    cols, rows = 6, 3
    for r in range(rows + 1):
        m.box("Wood_Mid", (0, 0.05 + r * (H - 0.1) / rows, 0.06), (W - 0.06, 0.02, 0.12))
    for c in range(cols + 1):
        m.box("Wood_Mid", (-W / 2 + 0.03 + c * (W - 0.06) / cols, H / 2, 0.06), (0.02, H - 0.1, 0.12))
    # brass hooks + key fobs (some missing; the 203 master hook is empty)
    for r in range(rows):
        for c in range(cols):
            x = -W / 2 + 0.03 + (c + 0.5) * (W - 0.06) / cols
            y = 0.05 + (r + 0.75) * (H - 0.1) / rows
            m.cyl("Metal_Brass", (x, y, 0.03), 0.006, 0.05, seg=5, axis='z')
            if (r, c) not in ((0, 2), (1, 4), (2, 0)):
                m.box("Metal_Brass", (x, y - 0.06, 0.07), (0.035, 0.09, 0.008))
    return m


@reg
def bookshelf():
    m = Model("bookshelf")
    W, H, D = 1.0, 2.0, 0.34
    m.box("Wood_Dark", (0, H / 2, -D / 2 + 0.01), (W, H, 0.02))
    for x in (-W / 2 + 0.015, W / 2 - 0.015):
        m.box("Wood_Dark", (x, H / 2, 0), (0.03, H, D))
    shelves = [0.05, 0.45, 0.85, 1.25, 1.65, 1.98]
    for y in shelves:
        m.box("Wood_Dark", (0, y, 0), (W, 0.03, D))
    cols = ["Book_Red", "Book_Blue", "Book_Green", "Book_Brown", "Paper_Old"]
    import random
    rnd = random.Random(7)
    for si, y in enumerate(shelves[:-1]):
        x = -W / 2 + 0.05
        while x < W / 2 - 0.1:
            w = rnd.uniform(0.025, 0.06)
            h = rnd.uniform(0.22, 0.33)
            if rnd.random() < 0.08:
                x += 0.08
                continue
            tilt = 0 if rnd.random() > 0.1 else 8
            m.box(rnd.choice(cols), (x + w / 2, y + 0.015 + h / 2, 0.0), (w, h, rnd.uniform(0.18, 0.24)), rot=(0, 0, tilt))
            x += w + 0.004
    return m


@reg
def floor_lamp():
    m = Model("floor_lamp")
    m.cyl("Metal_Brass", (0, 0, 0), 0.16, 0.03, 0.14, seg=14)
    m.cyl("Metal_Brass", (0, 0.03, 0), 0.015, 1.45, seg=6)
    m.cyl("LampShade", (0, 1.4, 0), 0.25, 0.3, 0.15, seg=14)
    m.sphere("Bulb", (0, 1.48, 0), 0.04, 6, 4)
    return m


@reg
def table_lamp():
    m = Model("table_lamp")
    m.cyl("Ceramic_Teal", (0, 0, 0), 0.08, 0.02, seg=12)
    m.sphere("Ceramic_Teal", (0, 0.13, 0), (0.09, 0.12, 0.09), 10, 6)
    m.cyl("Metal_Brass", (0, 0.24, 0), 0.01, 0.12, seg=6)
    m.cyl("LampShade", (0, 0.3, 0), 0.16, 0.2, 0.09, seg=14)
    return m


@reg
def wall_sconce():
    """Back plate at z=0 against wall, extends +Z."""
    m = Model("wall_sconce")
    m.box("Metal_Brass", (0, 0, 0.01), (0.1, 0.18, 0.02), 0.005)
    m.box("Metal_Brass", (0, -0.03, 0.07), (0.02, 0.02, 0.12))
    m.cyl("LampShade", (0, -0.02, 0.13), 0.08, 0.14, 0.05, seg=10)
    return m


@reg
def ceiling_lamp():
    """Pivot at ceiling (top). Hangs down -Y."""
    m = Model("ceiling_lamp")
    m.cyl("Metal_Brass", (0, -0.04, 0), 0.08, 0.04, seg=10)
    m.cyl("Metal_Brass", (0, -0.5, 0), 0.008, 0.46, seg=5)
    m.cyl("Metal_Brass", (0, -0.62, 0), 0.06, 0.12, 0.02, seg=10)
    for i in range(5):
        a = i * 2 * math.pi / 5
        x, z = math.cos(a) * 0.3, math.sin(a) * 0.3
        m.box("Metal_Brass", (x / 2, -0.58, z / 2), (0.3, 0.015, 0.015), rot=(0, -math.degrees(a), 0))
        m.cyl("LampShade", (x, -0.6, z), 0.07, 0.12, 0.04, seg=8)
    return m


@reg
def picture_frame():
    """Frame 0.8 x 0.6, back on wall at z=0. Photo quad goes at z=0.021 (added in Unity)."""
    m = Model("picture_frame")
    W, H, t = 0.8, 0.6, 0.05
    m.box("Wood_Dark", (0, 0, 0.005), (W, H, 0.01))
    m.box("Metal_Brass", (0, H / 2 - t / 2, 0.02), (W, t, 0.03))
    m.box("Metal_Brass", (0, -H / 2 + t / 2, 0.02), (W, t, 0.03))
    m.box("Metal_Brass", (-W / 2 + t / 2, 0, 0.02), (t, H, 0.03))
    m.box("Metal_Brass", (W / 2 - t / 2, 0, 0.02), (t, H, 0.03))
    return m


@reg
def ornament():
    """Bronze lighthouse statuette (the weapon). ~0.34m tall."""
    m = Model("ornament")
    m.cyl("Wood_Dark", (0, 0, 0), 0.07, 0.03, 0.065, seg=8)
    m.cyl("Metal_Bronze", (0, 0.03, 0), 0.055, 0.2, 0.034, seg=10)
    for y in (0.08, 0.15):
        m.cyl("Metal_Bronze", (0, y, 0), 0.05 - (y - 0.03) * 0.1, 0.012, seg=10)
    m.cyl("Metal_Bronze", (0, 0.23, 0), 0.045, 0.015, seg=10)
    m.cyl("Glass", (0, 0.245, 0), 0.028, 0.05, seg=8)
    m.cyl("Metal_Bronze", (0, 0.295, 0), 0.04, 0.04, 0.0, seg=10)
    return m


@reg
def ornament_wrapped():
    """Evidence H08: ornament wrapped in a stained towel, lying on its side."""
    m = Model("ornament_wrapped")
    m.box("Towel", (0, 0.05, 0), (0.42, 0.09, 0.22), 0.03, rot=(0, 8, 0))
    m.box("Towel", (0.02, 0.09, 0.01), (0.3, 0.04, 0.2), 0.015, rot=(0, -6, 0))
    m.box("Blood_Dry", (0.08, 0.112, 0.03), (0.09, 0.01, 0.07), 0.003, rot=(0, 20, 0))
    m.cyl("Metal_Bronze", (-0.25, 0.06, 0), 0.04, 0.05, 0.0, seg=10, axis='x', rot=(0, 0, 180))
    m.cyl("Wood_Dark", (0.21, 0.06, 0), 0.065, 0.03, seg=8, axis='x')
    return m


@reg
def telephone():
    m = Model("telephone")
    m.box("Plastic_Black", (0, 0.04, 0), (0.2, 0.08, 0.22), 0.02)
    m.box("Plastic_Black", (0, 0.09, -0.02), (0.16, 0.04, 0.12), 0.015, rot=(-12, 0, 0))
    m.cyl("Plastic_Cream", (0, 0.085, 0.05), 0.055, 0.012, seg=12, axis='y', rot=(-15, 0, 0))
    m.box("Plastic_Black", (0, 0.135, -0.03), (0.23, 0.035, 0.05), 0.012)
    for x in (-0.1, 0.1):
        m.box("Plastic_Black", (x, 0.135, -0.03), (0.055, 0.05, 0.065), 0.012)
    return m


@reg
def desk_bell():
    m = Model("desk_bell")
    m.cyl("Wood_Dark", (0, 0, 0), 0.05, 0.015, seg=10)
    m.hemi("Metal_Chrome", (0, 0.015, 0), (0.042, 0.045, 0.042), 12, 4)
    m.cyl("Metal_Chrome", (0, 0.055, 0), 0.006, 0.02, seg=6)
    return m


@reg
def paper_stack():
    m = Model("paper_stack")
    m.box("Paper", (0, 0.006, 0), (0.21, 0.012, 0.297), rot=(0, 3, 0))
    m.box("Paper", (0.01, 0.0135, 0.005), (0.21, 0.003, 0.297), rot=(0, -4, 0))
    return m


@reg
def document():
    m = Model("document")
    m.box("Paper", (0, 0.0015, 0), (0.21, 0.003, 0.297))
    return m


@reg
def folder_docs():
    m = Model("folder_docs")
    m.box("Paper_Old", (0, 0.01, 0), (0.24, 0.02, 0.32))
    m.box("Paper", (0.005, 0.022, 0), (0.21, 0.006, 0.3))
    m.box("Fabric_Red", (0, 0.024, 0.08), (0.25, 0.004, 0.015))
    return m


@reg
def ledger_book():
    m = Model("ledger_book")
    m.box("Book_Brown", (0, 0.02, 0), (0.24, 0.04, 0.32), 0.004)
    m.box("Paper_Old", (0.006, 0.02, 0), (0.23, 0.032, 0.31))
    return m


@reg
def notebook():
    m = Model("notebook")
    m.box("Book_Blue", (0, 0.008, 0), (0.15, 0.016, 0.21), 0.002)
    m.box("Paper", (0.003, 0.008, 0), (0.144, 0.012, 0.205))
    return m


@reg
def briefcase():
    m = Model("briefcase")
    m.box("Leather_Black", (0, 0.17, 0), (0.44, 0.32, 0.12), 0.02)
    m.box("Metal_Brass", (0, 0.34, 0), (0.12, 0.03, 0.03))
    m.box("Leather_Black", (0, 0.37, 0), (0.12, 0.02, 0.02))
    for x in (-0.13, 0.13):
        m.box("Metal_Brass", (x, 0.3, 0.062), (0.04, 0.025, 0.008))
    return m


@reg
def suitcase():
    m = Model("suitcase")
    m.box("Leather_Brown", (0, 0.33, 0), (0.45, 0.6, 0.22), 0.03)
    m.box("Metal_Dark", (0, 0.66, 0), (0.14, 0.05, 0.03))
    for x in (-0.2, 0.2):
        m.box("Leather_Black", (x, 0.33, 0), (0.03, 0.6, 0.23))
    m.cyl("Rubber", (-0.17, 0.03, 0.08), 0.03, 0.02, seg=8, axis='x')
    m.cyl("Rubber", (0.15, 0.03, 0.08), 0.03, 0.02, seg=8, axis='x')
    return m


@reg
def potted_plant():
    m = Model("potted_plant")
    m.cyl("Ceramic_Teal", (0, 0, 0), 0.15, 0.4, 0.2, seg=12)
    m.cyl("Soil", (0, 0.38, 0), 0.18, 0.02, seg=12)
    import random
    rnd = random.Random(3)
    import numpy as np
    for i in range(12):
        a = i * 2.4
        tilt = math.radians(rnd.uniform(15, 50))
        length = rnd.uniform(0.5, 0.85)
        mat = "Plant_Green" if i % 2 else "Plant_Dark"
        d = np.array([math.cos(a) * math.sin(tilt), math.cos(tilt), math.sin(a) * math.sin(tilt)])
        side = np.array([-math.sin(a), 0, math.cos(a)]) * 0.06
        base = np.array([0, 0.38, 0])
        mid = base + d * length * 0.55
        tip = base + d * length
        th = np.array([0, 0.008, 0])
        pts = [base + side * 0.3, base - side * 0.3, mid + side, mid - side, tip, base + th, mid + side + th, mid - side + th]
        m.hull(pts, mat)
    return m


@reg
def door_leaf():
    """Pivot at hinge (x=0). Leaf spans +X to 0.9. Thickness centered on z=0. Front=+Z."""
    m = Model("door_leaf")
    W, H, T = 0.9, 2.08, 0.05
    m.box("Wood_Dark", (W / 2, H / 2, 0), (W, H, T))
    for z in (T / 2 + 0.005, -T / 2 - 0.005):
        m.box("Wood_Mid", (W / 2, 1.45, z), (0.62, 0.7, 0.01))
        m.box("Wood_Mid", (W / 2, 0.55, z), (0.62, 0.8, 0.01))
    for z in (0.05, -0.05):
        m.sphere("Metal_Brass", (W - 0.08, 1.0, z), 0.03, 8, 5)
    m.cyl("Metal_Brass", (W - 0.08, 1.0, -0.05), 0.012, 0.1, seg=6, axis='z')
    m.box("Metal_Brass", (W - 0.08, 0.92, T / 2 + 0.003), (0.03, 0.08, 0.006))
    return m


@reg
def door_frame():
    """Frame around a 0.9 x 2.1 opening. Opening spans x in [-0.45, 0.45]. Pivot bottom center."""
    m = Model("door_frame")
    for x in (-0.49, 0.49):
        m.box("Wood_Dark", (x, 1.08, 0), (0.08, 2.16, 0.2))
    m.box("Wood_Dark", (0, 2.18, 0), (1.06, 0.1, 0.22), 0.01)
    return m


@reg
def elevator():
    """Elevator front set into wall plane z=0, facing +Z. Opening 1.1 wide."""
    m = Model("elevator")
    m.box("Metal_Brass", (0, 1.15, 0.03), (1.6, 2.3, 0.06), 0.01)
    m.box("Metal_Dark", (-0.275, 1.05, 0.065), (0.54, 2.1, 0.02))
    m.box("Metal_Dark", (0.275, 1.05, 0.065), (0.54, 2.1, 0.02))
    m.box("Metal_Brass", (0, 1.05, 0.08), (0.01, 2.1, 0.01))
    m.box("Metal_Brass", (0, 2.45, 0.06), (0.9, 0.2, 0.05), 0.01)        # floor indicator
    m.box("Glass", (0, 2.45, 0.09), (0.7, 0.12, 0.01))
    m.box("Metal_Brass", (0.95, 1.1, 0.04), (0.1, 0.22, 0.04), 0.01)     # call button
    m.cyl("Bulb", (0.95, 1.1, 0.06), 0.022, 0.012, seg=10, axis='z')
    return m


@reg
def linen_cart():
    m = Model("linen_cart")
    m.box("Metal_Dark", (0, 0.5, 0), (1.0, 0.03, 0.5))
    m.box("Metal_Dark", (0, 0.12, 0), (1.0, 0.03, 0.5))
    for x in (-0.48, 0.48):
        for z in (-0.23, 0.23):
            m.box("Metal_Dark", (x, 0.5, z), (0.025, 0.9, 0.025))
            m.cyl("Rubber", (x, 0.0, z), 0.04, 0.06, seg=8, axis='y')
    m.box("Fabric_Beige", (0.25, 0.75, 0), (0.45, 0.45, 0.46), 0.02)    # laundry bag
    for i, y in enumerate((0.56, 0.62, 0.68)):
        m.box("Towel", (-0.25, y, 0), (0.36, 0.06, 0.3), 0.015)
    m.box("Metal_Dark", (0, 0.95, -0.23), (1.0, 0.025, 0.025))
    return m


@reg
def metal_shelf():
    m = Model("metal_shelf")
    W, H, D = 1.2, 1.9, 0.45
    for x in (-W / 2, W / 2):
        for z in (-D / 2, D / 2):
            m.box("Metal_Dark", (x, H / 2, z), (0.03, H, 0.03))
    for y in (0.1, 0.55, 1.0, 1.45, 1.88):
        m.box("Metal_Dark", (0, y, 0), (W, 0.02, D))
    for y in (0.12, 0.57, 1.02):
        for x in (-0.35, 0.05, 0.4):
            for k in range(3):
                m.box("Towel", (x, y + 0.02 + k * 0.06, 0), (0.32, 0.055, 0.3), 0.015)
    m.box("Ceramic_White", (-0.3, 1.47 + 0.12, 0), (0.25, 0.24, 0.2), 0.01)
    m.box("Paper_Old", (0.25, 1.47 + 0.08, 0), (0.4, 0.16, 0.3), 0.005)
    return m


@reg
def towel_stack():
    m = Model("towel_stack")
    for k in range(3):
        m.box("Towel", (0, 0.03 + k * 0.06, 0), (0.34, 0.055, 0.3), 0.015)
    return m


@reg
def safe():
    m = Model("safe")
    m.box("Metal_Green", (0, 0.32, 0), (0.5, 0.64, 0.5), 0.015)
    m.box("Metal_Green", (0, 0.32, 0.25), (0.42, 0.56, 0.02), 0.005)
    m.cyl("Metal_Chrome", (0.05, 0.4, 0.26), 0.05, 0.025, seg=14, axis='z')
    m.box("Metal_Chrome", (0.1, 0.25, 0.28), (0.12, 0.025, 0.03))
    m.box("Metal_Brass", (-0.15, 0.32, 0.262), (0.02, 0.4, 0.01))
    return m


@reg
def file_cabinet():
    m = Model("file_cabinet")
    m.box("Metal_Green", (0, 0.66, 0), (0.48, 1.32, 0.6), 0.01)
    for i in range(4):
        y = 0.18 + i * 0.31
        m.box("Metal_Green", (0, y, 0.3), (0.44, 0.28, 0.015), 0.004)
        m.box("Metal_Chrome", (0, y + 0.06, 0.315), (0.14, 0.025, 0.02))
        m.box("Paper", (0, y + 0.1, 0.309), (0.08, 0.04, 0.004))
    return m


@reg
def lighter():
    m = Model("lighter")
    m.box("Metal_Chrome", (0, 0.02, 0), (0.038, 0.04, 0.012), 0.003, rot=(0, 0, 0))
    m.box("Metal_Chrome", (0, 0.05, 0), (0.038, 0.02, 0.012), 0.003)
    return m


@reg
def coat_rack():
    m = Model("coat_rack")
    m.cyl("Wood_Dark", (0, 0, 0), 0.22, 0.04, 0.18, seg=10)
    m.cyl("Wood_Dark", (0, 0.04, 0), 0.025, 1.7, 0.02, seg=8)
    for i in range(4):
        a = i * math.pi / 2
        m.box("Wood_Dark", (math.cos(a) * 0.1, 1.62, math.sin(a) * 0.1), (0.2, 0.025, 0.025), rot=(0, -math.degrees(a), 25))
    m.box("Cloth_Beige", (0.12, 1.25, 0), (0.08, 0.6, 0.35), 0.03)        # hanging coat
    m.box("Cloth_Beige", (0.15, 1.5, 0), (0.12, 0.18, 0.38), 0.04)
    return m


@reg
def umbrella_stand():
    m = Model("umbrella_stand")
    m.cyl("Metal_Brass", (0, 0, 0), 0.13, 0.55, seg=12)
    m.cyl("Plastic_Black", (0.04, 0.3, 0.02), 0.012, 0.6, seg=6, rot=(0, 0, 8))
    m.cyl("Fabric_Red", (-0.03, 0.2, -0.03), 0.04, 0.6, 0.015, seg=8, rot=(6, 0, -5))
    return m


@reg
def radiator():
    m = Model("radiator")
    for i in range(10):
        m.box("Metal_Chrome", (-0.45 + i * 0.1, 0.4, 0), (0.07, 0.6, 0.12), 0.02)
    m.cyl("Metal_Chrome", (-0.5, 0.15, 0), 0.02, 1.0, seg=6, axis='x')
    m.cyl("Metal_Chrome", (-0.5, 0.65, 0), 0.02, 1.0, seg=6, axis='x')
    for x in (-0.46, 0.46):
        m.box("Metal_Chrome", (x, 0.05, 0), (0.04, 0.1, 0.1))
    return m


@reg
def window():
    """Window set in wall plane z=0 facing +Z (room side). 1.2 x 1.5. Glass at z=0."""
    m = Model("window")
    W, H = 1.2, 1.5
    m.box("Wood_Dark", (0, H / 2, 0), (W + 0.1, 0.06, 0.18))
    m.box("Wood_Dark", (0, -H / 2, 0.03), (W + 0.2, 0.07, 0.25))
    for x in (-W / 2, W / 2):
        m.box("Wood_Dark", (x, 0, 0), (0.07, H, 0.18))
    m.box("Wood_Dark", (0, 0, 0), (0.05, H, 0.1))
    m.box("Wood_Dark", (0, 0.2, 0), (W, 0.04, 0.1))
    # curtains
    for x in (-W / 2 - 0.12, W / 2 + 0.12):
        for k in range(3):
            m.box("Fabric_Red", (x + (k - 1) * 0.07, 0.05, 0.14 + (k % 2) * 0.03), (0.08, H + 0.4, 0.04), 0.015)
    m.box("Wood_Dark", (0, H / 2 + 0.25, 0.17), (W + 0.7, 0.04, 0.04))
    return m


@reg
def trash_bin():
    m = Model("trash_bin")
    m.cyl("Metal_Dark", (0, 0, 0), 0.13, 0.35, 0.15, seg=12)
    return m


@reg
def cash_register():
    """Front desk terminal / key log printer (H01)."""
    m = Model("cash_register")
    m.box("Plastic_Cream", (0, 0.05, 0), (0.36, 0.1, 0.3), 0.01)
    m.box("Plastic_Cream", (0, 0.2, -0.06), (0.34, 0.22, 0.12), 0.01, rot=(-10, 0, 0))
    m.box("Screen", (0, 0.21, 0.0), (0.26, 0.15, 0.01), rot=(-10, 0, 0))
    m.box("Plastic_Black", (0, 0.105, 0.07), (0.28, 0.012, 0.12))
    m.box("Paper", (0.13, 0.13, -0.02), (0.06, 0.06, 0.02))
    return m


@reg
def coffee_cup():
    m = Model("coffee_cup")
    m.cyl("Ceramic_White", (0, 0, 0), 0.07, 0.01, seg=12)
    m.cyl("Ceramic_White", (0, 0.01, 0), 0.035, 0.07, 0.042, seg=10)
    m.cyl("Soil", (0, 0.07, 0), 0.038, 0.005, seg=10)
    return m


@reg
def newspaper():
    m = Model("newspaper")
    m.box("Paper", (0, 0.006, 0), (0.3, 0.012, 0.42), rot=(0, 12, 0))
    m.box("Paper", (0.02, 0.013, 0.01), (0.29, 0.002, 0.41), rot=(0, 16, 0))
    return m


@reg
def hotel_sign():
    """Wall sign board, back at z=0. Text texture applied in Unity on a quad at z=0.031."""
    m = Model("hotel_sign")
    m.box("Wood_Dark", (0, 0, 0.015), (2.2, 0.5, 0.03), 0.005)
    m.box("Metal_Brass", (0, 0.24, 0.035), (2.2, 0.03, 0.02))
    m.box("Metal_Brass", (0, -0.24, 0.035), (2.2, 0.03, 0.02))
    return m


@reg
def stair_door():
    """Service stairs metal door leaf (pivot hinge, like door_leaf)."""
    m = Model("stair_door")
    W, H, T = 0.9, 2.08, 0.05
    m.box("Metal_Green", (W / 2, H / 2, 0), (W, H, T))
    m.box("Glass", (W / 2, 1.55, 0), (0.25, 0.4, T + 0.01))
    m.box("Metal_Chrome", (W - 0.1, 1.0, 0.05), (0.04, 0.03, 0.08))
    m.box("Metal_Chrome", (W / 2 + 0.05, 1.0, -0.06), (0.6, 0.04, 0.04))
    return m




# ============================================================ v2 detail props
@reg
def wall_clock():
    """Round wall clock, back on wall at z=0, face +Z. Hands are separate models (pivot at center)."""
    m = Model("wall_clock")
    m.cyl("Wood_Dark", (0, 0, 0), 0.24, 0.05, seg=24, axis='z')
    m.cyl("Metal_Brass", (0, 0, 0.05), 0.225, 0.012, seg=24, axis='z')
    m.cyl("Plastic_Cream", (0, 0, 0.062), 0.2, 0.004, seg=24, axis='z')
    for i in range(12):
        a = i * math.pi / 6
        L = 0.035 if i % 3 == 0 else 0.018
        m.box("Plastic_Black", (math.sin(a) * 0.17, math.cos(a) * 0.17, 0.068), (0.008 if i % 3 else 0.012, L, 0.003), rot=(0, 0, -math.degrees(a)))
    m.sphere("Metal_Brass", (0, 0, 0.072), 0.012, 8, 4)
    m.box("Wood_Dark", (0, -0.27, 0.03), (0.06, 0.06, 0.04), 0.01)
    return m


@reg
def clock_hand_hour():
    m = Model("clock_hand_hour")
    m.box("Plastic_Black", (0, 0.05, 0), (0.014, 0.11, 0.003))
    return m


@reg
def clock_hand_min():
    m = Model("clock_hand_min")
    m.box("Plastic_Black", (0, 0.075, 0), (0.009, 0.16, 0.003))
    return m


@reg
def vase_flowers():
    m = Model("vase_flowers")
    m.cyl("Ceramic_White", (0, 0, 0), 0.06, 0.26, 0.04, seg=12)
    m.sphere("Ceramic_White", (0, 0.1, 0), (0.08, 0.1, 0.08), 12, 6)
    import random
    rnd = random.Random(9)
    for i in range(9):
        a = i * 0.7
        tilt = rnd.uniform(5, 28)
        L = rnd.uniform(0.22, 0.38)
        x, z = math.cos(a) * math.sin(math.radians(tilt)) * L, math.sin(a) * math.sin(math.radians(tilt)) * L
        y = 0.25 + math.cos(math.radians(tilt)) * L
        m.hull([(0, 0.24, 0), (0.004, 0.24, 0.004), (x, y, z), (x + 0.004, y, z + 0.004)], "Plant_Dark")
        m.sphere("Fabric_Red" if i % 3 else "Fabric_White", (x, y + 0.02, z), (0.035, 0.03, 0.035), 7, 4)
    return m


@reg
def luggage_cart():
    m = Model("luggage_cart")
    m.box("Fabric_Red", (0, 0.2, 0), (1.0, 0.04, 0.55), 0.01)
    for x in (-0.47, 0.47):
        for z in (-0.24, 0.24):
            m.cyl("Metal_Brass", (x, 0.2, z), 0.015, 1.4, seg=8)
            m.cyl("Rubber", (x, 0.0, z), 0.05, 0.04, seg=10, axis='x')
    m.box("Metal_Brass", (0, 1.6, 0), (1.0, 0.03, 0.03))
    for z in (-0.24, 0.24):
        m.box("Metal_Brass", (0, 1.6, z), (1.0, 0.03, 0.03))
        m.box("Metal_Brass", (0, 1.6, 0), (0.03, 0.03, 0.5))
    m.box("Leather_Brown", (-0.22, 0.42, 0), (0.42, 0.4, 0.3), 0.03)
    m.box("Leather_Black", (0.24, 0.36, 0.02), (0.36, 0.28, 0.22), 0.02)
    return m


@reg
def fire_extinguisher():
    m = Model("fire_extinguisher")
    m.cyl("Fabric_Red", (0, 0, 0), 0.075, 0.48, seg=12)
    m.sphere("Fabric_Red", (0, 0.48, 0), (0.075, 0.05, 0.075), 12, 5)
    m.box("Metal_Dark", (0, 0.56, 0), (0.05, 0.05, 0.04))
    m.box("Metal_Dark", (0.04, 0.58, 0), (0.1, 0.012, 0.025))
    m.cyl("Rubber", (0.03, 0.5, 0.06), 0.012, 0.25, seg=6, rot=(150, 0, 0))
    m.box("Paper", (0, 0.25, 0.076), (0.08, 0.1, 0.002))
    return m


@reg
def service_tray():
    m = Model("service_tray")
    m.box("Metal_Chrome", (0, 0.01, 0), (0.5, 0.02, 0.36), 0.008)
    m.hemi("Metal_Chrome", (-0.08, 0.02, 0), (0.12, 0.1, 0.12), 14, 5)
    m.sphere("Metal_Chrome", (-0.08, 0.125, 0), 0.012, 6, 4)
    m.cyl("Ceramic_White", (0.15, 0.02, 0.06), 0.04, 0.08, 0.05, seg=10)
    m.box("Towel", (0.14, 0.025, -0.1), (0.16, 0.01, 0.08))
    return m


@reg
def mirror():
    m = Model("mirror")
    m.box("Metal_Brass", (0, 0, 0.015), (0.6, 0.9, 0.03), 0.01)
    m.box("Mirror", (0, 0, 0.032), (0.52, 0.82, 0.006))
    return m


@reg
def cab_panel():
    """Elevator control panel, back on wall, faces +Z."""
    m = Model("cab_panel")
    m.box("Metal_Brass", (0, 0, 0.01), (0.22, 0.5, 0.02), 0.005)
    for i, y in enumerate((0.12, 0.0, -0.12)):
        m.cyl("Bulb" if i == 0 else "Plastic_Cream", (0, y, 0.02), 0.025, 0.012, seg=12, axis='z')
    m.box("Plastic_Black", (0, 0.2, 0.022), (0.14, 0.05, 0.004))
    return m


# ============================================================ CHARACTERS
# Each character = parts: torso (pivot ground), head (pivot neck), armL/armR (pivot shoulder),
# legL/legR (pivot hip). The Unity NPCAnimator swings arms/legs and turns the head.
CHAR = {
    # name: dict(sex, skin, hair, hairstyle, top, top2, bottom, shoe, tie, coatlen, glasses, height)
    "manager":  dict(sex="m", skin="Skin_Light", hair="Hair_Black", style="slick", top="Cloth_Navy", inner="Cloth_Shirt",
                     tie="Cloth_Tie", bottom="Cloth_Navy", shoe="Shoe_Black", coat=0.0, glasses=False, h=1.78, bulk=1.0),
    "guest":    dict(sex="m", skin="Skin_Mid", hair="Hair_Brown", style="messy", top="Cloth_Brown", inner="Cloth_Gray",
                     tie=None, bottom="Cloth_Jeans", shoe="Shoe_Brown", coat=0.0, glasses=False, h=1.75, bulk=1.05),
    "cleaner":  dict(sex="f", skin="Skin_Light", hair="Hair_Gray", style="bun", top="Cloth_Uniform", inner="Cloth_Uniform",
                     tie=None, bottom="Cloth_Uniform", shoe="Shoe_Black", coat=0.0, apron=True, glasses=False, h=1.6, bulk=1.05),
    "stranger": dict(sex="m", skin="Skin_Pale", hair="Hair_Black", style="long", top="Cloth_Coat", inner="Cloth_Charcoal",
                     tie=None, bottom="Cloth_Charcoal", shoe="Shoe_Black", coat=0.42, glasses=False, h=1.82, bulk=0.92),
    "victim":   dict(sex="m", skin="Skin_Light", hair="Hair_Black", style="short", top="Cloth_Gray", inner="Cloth_Shirt",
                     tie="Cloth_Navy", bottom="Cloth_Gray", shoe="Shoe_Brown", coat=0.0, glasses=True, h=1.76, bulk=1.1),
}


def char_dims(c):
    s = c["h"] / 1.75
    f = c["sex"] == "f"
    hip_y = 0.9 * s
    sh_y = 1.44 * s
    sh_w = (0.2 if not f else 0.17) * c["bulk"]
    return s, f, hip_y, sh_y, sh_w


def make_char(key):
    c = CHAR[key]
    s, f, hip_y, sh_y, sh_w = char_dims(c)
    b = c["bulk"]
    parts = {}

    # ---------- torso (pivot ground, authored at absolute height)
    t = Model(f"npc_{key}_torso")
    t.box(c["bottom"], (0, hip_y + 0.02, 0), (0.34 * b, 0.16, 0.2 * b), 0.04)                 # pelvis
    t.box(c["top"], (0, (hip_y + sh_y) / 2 + 0.02, 0), (2 * sh_w + 0.06, sh_y - hip_y + 0.04, 0.24 * b), 0.05)  # chest
    t.box(c["top"], (0, sh_y - 0.02, 0), (2 * sh_w + 0.1, 0.08, 0.22 * b), 0.035)             # shoulders
    t.box(c["inner"], (0, sh_y - 0.08, 0.1 * b + 0.012), (0.12, 0.2, 0.02))                    # shirt v
    if c.get("tie"):
        t.box(c["tie"], (0, sh_y - 0.17, 0.1 * b + 0.024), (0.05, 0.34, 0.012))
    t.cyl(c["skin"], (0, sh_y + 0.0, 0), 0.05, 0.1 * s, seg=8)                                 # neck
    t.box(c["inner"], (0, sh_y + 0.02, 0.0), (0.13, 0.05, 0.13), 0.02)                         # collar
    if c["coat"] > 0:   # long coat skirt
        t.box(c["top"], (0, hip_y - c["coat"] / 2 + 0.06, 0), (0.44 * b, c["coat"], 0.27 * b), 0.04)
        t.box(c["top"], (0, sh_y - 0.06, 0.03), (2 * sh_w + 0.14, 0.12, 0.26 * b), 0.04)       # coat collar
    if f:
        t.cyl(c["bottom"], (0, hip_y - 0.38, 0), 0.25 * b, 0.42, 0.19 * b, seg=10)            # skirt
    if c.get("apron"):
        t.box("Cloth_Apron", (0, hip_y - 0.1, 0.13 * b), (0.32, 0.55, 0.02), 0.01)
        t.box("Cloth_Apron", (0, sh_y - 0.18, 0.125 * b), (0.22, 0.24, 0.015), 0.005)
    parts["torso"] = t

    # ---------- head (pivot at neck top)
    h = Model(f"npc_{key}_head")
    hr = 0.115 * s
    h.sphere(c["skin"], (0, 0.13 * s, 0.005), (hr * 0.92, hr * 1.12, hr), 10, 7)
    h.box(c["skin"], (0, 0.1 * s, hr * 0.95), (0.03, 0.05, 0.03), 0.008)                        # nose
    for x in (-0.038, 0.038):
        h.box("Eye_Dark", (x * s, 0.15 * s, hr * 0.9), (0.022, 0.014, 0.02), 0.003)          # eyes
        h.box(c["hair"], (x * s, 0.178 * s, hr * 0.88), (0.04, 0.008, 0.02))                  # brows
        h.box(c["skin"], (x * 2.55 * s, 0.13 * s, 0), (0.025, 0.05, 0.035), 0.008)             # ears
    h.box("Cloth_Tie" if f else c["skin"], (0, 0.065 * s, hr * 0.85), (0.04, 0.008, 0.02))    # mouth
    st = c["style"]
    top_y = 0.13 * s
    if st == "slick":
        h.hemi(c["hair"], (0, top_y + 0.01, -0.005), (hr * 0.98, hr * 1.18, hr * 1.06), 12, 5, cut=0.0)
        h.box(c["hair"], (0, top_y - 0.02, -hr * 0.55), (hr * 1.7, 0.1, 0.07), 0.02)
    elif st == "messy":
        h.hemi(c["hair"], (0, top_y + 0.015, -0.005), (hr * 1.02, hr * 1.22, hr * 1.08), 10, 4, cut=0.0)
        for i in range(6):
            a = i * 1.05
            h.box(c["hair"], (math.cos(a) * 0.05, top_y + hr * 1.12, math.sin(a) * 0.05), (0.05, 0.04, 0.05), 0.0, rot=(20 * math.sin(a), a * 50, 25 * math.cos(a)))
        h.box(c["hair"], (0, top_y - 0.01, -hr * 0.6), (hr * 1.8, 0.12, 0.08), 0.02)
    elif st == "bun":
        h.hemi(c["hair"], (0, top_y + 0.01, -0.005), (hr * 0.99, hr * 1.17, hr * 1.06), 12, 5, cut=0.0)
        h.sphere(c["hair"], (0, top_y + 0.07, -hr * 1.05), 0.055, 8, 5)
        h.box(c["hair"], (0, top_y - 0.02, -hr * 0.55), (hr * 1.75, 0.1, 0.07), 0.02)
    elif st == "long":
        h.hemi(c["hair"], (0, top_y + 0.01, -0.005), (hr * 1.04, hr * 1.2, hr * 1.1), 12, 5, cut=0.0)
        h.box(c["hair"], (0, top_y - 0.06, -hr * 0.55), (hr * 2.0, 0.2, 0.1), 0.03)
        for x in (-hr * 0.95, hr * 0.95):
            h.box(c["hair"], (x, top_y - 0.05, 0.01), (0.03, 0.2, hr * 1.4), 0.01)
        h.box(c["hair"], (0.02, top_y + hr * 0.85, hr * 0.6), (hr * 1.4, 0.04, 0.06), 0.01, rot=(0, 0, -12))  # fringe
    else:  # short
        h.hemi(c["hair"], (0, top_y + 0.012, -0.005), (hr * 0.98, hr * 1.16, hr * 1.05), 12, 4, cut=0.0)
        h.box(c["hair"], (0, top_y - 0.02, -hr * 0.55), (hr * 1.7, 0.09, 0.07), 0.02)
    if c["glasses"]:
        for x in (-0.04, 0.04):
            h.box("Metal_Dark", (x * s, 0.15 * s, hr * 0.98), (0.05, 0.035, 0.006))
        h.box("Metal_Dark", (0, 0.155 * s, hr * 0.99), (0.03, 0.006, 0.006))
    parts["head"] = h

    # ---------- arms (pivot at shoulder, hang down -Y)
    L = 0.6 * s
    for side, sx in (("L", -1), ("R", 1)):
        a = Model(f"npc_{key}_arm{side}")
        a.box(c["top"], (0, -L * 0.28, 0), (0.1 * b, L * 0.56, 0.11 * b), 0.03)
        a.box(c["top"], (0, -L * 0.68, 0.01), (0.085 * b, L * 0.36, 0.095 * b), 0.025)
        a.box(c["inner"], (0, -L * 0.86, 0.012), (0.075, 0.035, 0.085), 0.01)               # cuff
        a.box(c["skin"], (0, -L * 0.95, 0.015), (0.06, 0.11, 0.08), 0.02)                    # hand
        parts["arm" + side] = a

    # ---------- legs (pivot at hip, down to ground)
    for side, sx in (("L", -1), ("R", 1)):
        g = Model(f"npc_{key}_leg{side}")
        if f:
            g.box("Stocking", (0, -hip_y * 0.5, 0), (0.09, hip_y * 0.9, 0.1), 0.03)
        else:
            g.box(c["bottom"], (0, -hip_y * 0.28, 0), (0.14 * b, hip_y * 0.56, 0.15 * b), 0.03)
            g.box(c["bottom"], (0, -hip_y * 0.72, 0), (0.12 * b, hip_y * 0.44, 0.13 * b), 0.025)
        g.box(c["shoe"], (0, -hip_y + 0.04, 0.04), (0.11, 0.08, 0.27), 0.03)
        parts["leg" + side] = g
    return parts


def char_rig_info():
    info = {}
    for key, c in CHAR.items():
        s, f, hip_y, sh_y, sh_w = char_dims(c)
        info[key] = {
            "neck": [0, round(sh_y + 0.08 * s, 4), 0],
            "shoulderL": [round(-sh_w - 0.035, 4), round(sh_y - 0.03, 4), 0],
            "shoulderR": [round(sh_w + 0.035, 4), round(sh_y - 0.03, 4), 0],
            "hipL": [round(-0.09 * c["bulk"], 4), round(hip_y, 4), 0],
            "hipR": [round(0.09 * c["bulk"], 4), round(hip_y, 4), 0],
            "height": c["h"],
        }
    return info


if __name__ == "__main__":
    out = sys.argv[1] if len(sys.argv) > 1 else "out"
    jdir, odir = os.path.join(out, "json"), os.path.join(out, "obj")
    total = 0
    names = []
    for name, fn in M.items():
        n = fn().save(jdir, odir)
        names.append(name)
        total += n
        print(f"{name:20s} {n:6d} tris")
    import characters
    for key in characters.CAST:
        for pname, mdl in characters.build(key).items():
            n = mdl.save(jdir, odir)
            names.append(mdl.name)
            total += n
        print(f"npc_{key:15s} done")
    with open(os.path.join(jdir, "_rig.json"), "w") as f:
        json.dump({"rigs": [characters.rig(k) for k in characters.CAST]}, f, indent=1)
    # materials.mtl for OBJ viewers
    from palette import PALETTE
    with open(os.path.join(odir, "materials.mtl"), "w") as f:
        for k, (r, g, b, met, sm, em) in PALETTE.items():
            f.write(f"newmtl {k}\nKd {r} {g} {b}\nKs {sm*0.5:.2f} {sm*0.5:.2f} {sm*0.5:.2f}\nNs {sm*200:.0f}\n")
            if em:
                f.write(f"Ke {r*em:.2f} {g*em:.2f} {b*em:.2f}\n")
            f.write("\n")
    print("TOTAL tris", total, "models", len(names))
