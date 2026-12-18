"""EP.02 「마지막 주문」 — Lumen Diner props. Writes JSON straight into Assets/_Project/Art/ModelData (+ OBJ to ArtSource/obj)
and appends the new palette entries to _palette.json. Run: python3 Tools/models_ep02.py
Convention as models.py: pivot = bottom centre, front = +Z.
"""
import json, math, os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from meshlib import Model
from palette import PALETTE

ROOT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..")
JDIR = os.path.join(ROOT, "Assets", "_Project", "Art", "ModelData")
ODIR = os.path.join(ROOT, "ArtSource", "obj")

EXTRA = {
    "Vinyl_Red":     (0.48, 0.08, 0.08, 0.0, 0.55, 0),
    "Vinyl_Cream":   (0.80, 0.74, 0.60, 0.0, 0.45, 0),
    "Formica":       (0.82, 0.80, 0.72, 0.0, 0.50, 0),
    "Steel":         (0.62, 0.64, 0.66, 1.0, 0.70, 0),
    "Steel_Dark":    (0.30, 0.31, 0.33, 0.9, 0.50, 0),
    "Neon_Red":      (1.00, 0.20, 0.25, 0.0, 0.90, 4.0),
    "Neon_Blue":     (0.30, 0.70, 1.00, 0.0, 0.90, 3.5),
    "Neon_Off":      (0.35, 0.12, 0.14, 0.0, 0.60, 0),
    "Snow":          (0.92, 0.93, 0.96, 0.0, 0.20, 0),
    "Tile_Diner":    (0.86, 0.86, 0.82, 0.0, 0.60, 0),
    "Truck_White":   (0.80, 0.80, 0.78, 0.2, 0.55, 0),
    "Truck_Blue":    (0.12, 0.22, 0.40, 0.2, 0.55, 0),
    "Tyre":          (0.06, 0.06, 0.06, 0.0, 0.25, 0),
    "Frost":         (0.80, 0.86, 0.90, 0.0, 0.30, 0),
    "Soup":          (0.55, 0.25, 0.10, 0.0, 0.80, 0),
    "Emergency":     (0.30, 1.00, 0.45, 0.0, 0.90, 2.5),
}

M = {}


def reg(fn):
    M[fn.__name__] = fn
    return fn


# ============================================================ hall
@reg
def booth_seat():
    """Diner booth bench. Sits facing +Z. 1.3 wide."""
    m = Model("booth_seat")
    m.box("Wood_Dark", (0, 0.2, -0.05), (1.3, 0.4, 0.6), 0.01)
    m.box("Vinyl_Red", (0, 0.45, 0.0), (1.3, 0.12, 0.62), 0.03)
    m.box("Wood_Dark", (0, 0.6, -0.33), (1.3, 1.2, 0.06))
    m.box("Vinyl_Red", (0, 0.85, -0.27), (1.3, 0.7, 0.1), 0.03)
    for i in range(3):
        m.box("Vinyl_Red", (-0.43 + i * 0.43, 0.85, -0.215), (0.4, 0.62, 0.02), 0.01)
    return m


@reg
def diner_table():
    """Booth table, formica top with chrome edge, pedestal base."""
    m = Model("diner_table")
    m.box("Formica", (0, 0.74, 0), (1.2, 0.04, 0.7), 0.005)
    m.box("Steel", (0, 0.72, 0), (1.22, 0.02, 0.72))
    m.cyl("Steel_Dark", (0, 0, 0), 0.22, 0.03, seg=14)
    m.cyl("Steel_Dark", (0, 0.03, 0), 0.05, 0.69, seg=10)
    return m


@reg
def napkin_holder():
    m = Model("napkin_holder")
    m.box("Steel", (0, 0.07, 0), (0.14, 0.14, 0.02))
    m.box("Steel", (0, 0.07, 0.06), (0.14, 0.14, 0.02))
    m.box("Paper", (0, 0.06, 0.03), (0.12, 0.12, 0.04))
    m.box("Steel", (0, 0.01, 0.03), (0.14, 0.02, 0.08))
    return m


@reg
def soup_bowl():
    m = Model("soup_bowl")
    m.cyl("Ceramic_White", (0, 0, 0), 0.06, 0.01, seg=14)
    m.cyl("Ceramic_White", (0, 0.01, 0), 0.07, 0.07, 0.11, seg=14)
    m.cyl("Soup", (0, 0.065, 0), 0.1, 0.01, seg=14)
    return m


@reg
def menu_card():
    m = Model("menu_card")
    m.box("Paper", (0, 0.12, 0), (0.16, 0.24, 0.004), rot=(-12, 0, 0))
    m.box("Steel", (0, 0.015, 0.02), (0.1, 0.03, 0.05))
    return m


@reg
def diner_counter():
    """Long counter with stools in front (+Z = customer side). 4.2 wide."""
    m = Model("diner_counter")
    W = 4.2
    m.box("Wood_Mid", (0, 0.5, 0.1), (W, 1.0, 0.5), 0.01)
    m.box("Formica", (0, 1.03, 0.1), (W + 0.1, 0.06, 0.66), 0.01)
    m.box("Steel", (0, 1.0, 0.44), (W + 0.1, 0.04, 0.03))
    m.box("Steel", (0, 0.2, 0.36), (W, 0.03, 0.03))        # foot rail
    m.box("Wood_Dark", (0, 0.76, -0.25), (W, 0.04, 0.5))     # back work top
    for i in range(6):
        x = -W / 2 + 0.35 + i * (W - 0.7) / 5
        m.box("Vinyl_Cream", (x, 0.5, 0.36), (0.5, 0.7, 0.01), 0.01)
    return m


@reg
def bar_stool():
    m = Model("bar_stool")
    m.cyl("Steel_Dark", (0, 0, 0), 0.2, 0.02, seg=14)
    m.cyl("Steel", (0, 0.02, 0), 0.03, 0.62, seg=10)
    m.cyl("Steel", (0, 0.3, 0), 0.17, 0.015, seg=14)   # foot ring
    m.cyl("Vinyl_Red", (0, 0.64, 0), 0.18, 0.08, seg=16)
    m.cyl("Steel", (0, 0.63, 0), 0.19, 0.012, seg=16)
    return m


@reg
def pos_terminal():
    """Touch POS + cash drawer on the counter."""
    m = Model("pos_terminal")
    m.box("Plastic_Black", (0, 0.06, 0), (0.44, 0.12, 0.42), 0.01)   # drawer
    m.box("Steel", (0, 0.13, 0.19), (0.4, 0.02, 0.02))
    m.cyl("Plastic_Black", (0, 0.12, -0.08), 0.04, 0.05, seg=8)
    m.box("Plastic_Black", (0, 0.3, -0.06), (0.32, 0.24, 0.03), 0.01, rot=(-15, 0, 0))
    m.box("Screen", (0, 0.3, -0.045), (0.28, 0.2, 0.004), rot=(-15, 0, 0))
    return m


@reg
def receipt_printer():
    m = Model("receipt_printer")
    m.box("Plastic_Cream", (0, 0.07, 0), (0.16, 0.14, 0.2), 0.01)
    m.cyl("Paper", (0, 0.14, -0.02), 0.035, 0.02, seg=12)
    m.box("Paper", (0, 0.15, 0.06), (0.08, 0.004, 0.1), rot=(20, 0, 0))
    m.box("Paper", (0, 0.1, 0.13), (0.08, 0.12, 0.003), rot=(8, 0, 0))
    return m


@reg
def pay_phone():
    """Wall payphone. Back at -Z against wall."""
    m = Model("pay_phone")
    m.box("Steel_Dark", (0, 0.28, 0.08), (0.24, 0.56, 0.16), 0.01)
    m.box("Steel", (0, 0.42, 0.165), (0.18, 0.14, 0.01))
    m.box("Plastic_Black", (-0.1, 0.3, 0.1), (0.05, 0.22, 0.07), 0.01)
    m.box("Plastic_Black", (0, 0.2, 0.17), (0.1, 0.1, 0.01))
    return m


@reg
def jukebox():
    m = Model("jukebox")
    m.box("Wood_Mid", (0, 0.7, 0), (0.8, 1.4, 0.55), 0.03)
    m.box("Glass", (0, 1.15, 0.26), (0.6, 0.4, 0.04), 0.01)
    m.box("Neon_Red", (-0.38, 0.8, 0.27), (0.04, 1.1, 0.03))
    m.box("Neon_Blue", (0.38, 0.8, 0.27), (0.04, 1.1, 0.03))
    m.box("Neon_Red", (0, 1.37, 0.27), (0.72, 0.03, 0.03))
    m.box("Steel", (0, 0.72, 0.28), (0.6, 0.06, 0.02))
    for i in range(6):
        m.box("Plastic_Cream", (-0.25 + i * 0.1, 0.62, 0.28), (0.06, 0.04, 0.02))
    return m


@reg
def neon_sign():
    """Window neon 'OPEN 24H' — glass tubes on a dark backing. Front +Z."""
    m = Model("neon_sign")
    m.box("Plastic_Black", (0, 0.2, 0), (1.3, 0.4, 0.03))
    for i, (x, w) in enumerate(((-0.45, 0.22), (-0.18, 0.22), (0.1, 0.22), (0.38, 0.22))):
        mat = "Neon_Red" if i != 2 else "Neon_Off"      # one dead letter
        m.box(mat, (x, 0.26, 0.03), (w, 0.03, 0.02))
        m.box(mat, (x - w / 2, 0.2, 0.03), (0.03, 0.15, 0.02))
        m.box(mat, (x + w / 2, 0.2, 0.03), (0.03, 0.15, 0.02))
        m.box(mat, (x, 0.13, 0.03), (w, 0.03, 0.02))
    m.box("Neon_Blue", (0, 0.05, 0.03), (1.1, 0.025, 0.02))
    return m


@reg
def tv_set():
    m = Model("tv_set")
    m.box("Plastic_Black", (0, 0.3, 0), (0.7, 0.5, 0.45), 0.02)
    m.box("Screen", (0, 0.32, 0.226), (0.56, 0.4, 0.01))
    m.box("Plastic_Black", (0, 0.02, 0), (0.5, 0.04, 0.4))
    return m


@reg
def coat_hooks():
    m = Model("coat_hooks")
    m.box("Wood_Dark", (0, 0.03, 0), (0.6, 0.06, 0.03))
    for i in range(4):
        m.cyl("Steel", (-0.22 + i * 0.147, 0.03, 0.015), 0.008, 0.06, seg=6, axis='z')
    return m


@reg
def wall_photo_frame():
    """Opening photograph frame (H09). Picture quad is added by the scene builder."""
    m = Model("wall_photo_frame")
    m.box("Wood_Dark", (0, 0, 0), (0.8, 0.6, 0.035), 0.004)
    m.box("Paper_Old", (0, 0, 0.018), (0.72, 0.52, 0.004))
    return m


# ============================================================ kitchen
@reg
def kitchen_range():
    m = Model("kitchen_range")
    m.box("Steel", (0, 0.45, 0), (1.2, 0.9, 0.7), 0.01)
    m.box("Steel_Dark", (0, 0.91, 0), (1.2, 0.02, 0.7))
    for x in (-0.3, 0.3):
        for z in (-0.17, 0.17):
            m.cyl("Metal_Dark", (x, 0.92, z), 0.12, 0.02, seg=12)
    m.box("Steel", (0, 1.5, -0.3), (1.2, 0.5, 0.1))        # hood back
    m.box("Steel_Dark", (0, 1.76, -0.05), (1.3, 0.3, 0.7))  # hood
    for i in range(4):
        m.cyl("Plastic_Black", (-0.45 + i * 0.3, 0.8, 0.36), 0.03, 0.03, seg=8, axis='z')
    return m


@reg
def kitchen_sink():
    m = Model("kitchen_sink")
    m.box("Steel", (0, 0.45, 0), (1.2, 0.9, 0.65), 0.01)
    m.box("Steel_Dark", (0, 0.86, 0), (1.0, 0.1, 0.5))
    m.box("Steel", (0, 0.905, 0), (1.2, 0.01, 0.65))
    m.box("Steel_Dark", (-0.28, 0.85, 0), (0.44, 0.1, 0.44))
    m.box("Steel_Dark", (0.28, 0.85, 0), (0.44, 0.1, 0.44))
    m.cyl("Steel", (0, 0.9, -0.25), 0.02, 0.3, seg=8)
    m.cyl("Steel", (0, 1.2, -0.25), 0.015, 0.2, seg=8, axis='z')
    # stacked bowls in the right basin (H05)
    m.cyl("Ceramic_White", (0.28, 0.82, 0), 0.1, 0.06, 0.12, seg=12)
    m.cyl("Ceramic_White", (0.22, 0.88, 0.05), 0.1, 0.05, 0.12, seg=12, rot=(0, 0, 25))
    return m


@reg
def kitchen_shelf():
    """Wall shelf with jars; medicine bottle on top (H05). Back at -Z."""
    m = Model("kitchen_shelf")
    for y in (1.3, 1.65):
        m.box("Steel", (0, y, 0), (1.2, 0.03, 0.3))
    for i in range(5):
        m.cyl("Glass", (-0.45 + i * 0.22, 1.315, 0), 0.07, 0.18, seg=10)
        m.cyl("Plastic_Black", (-0.45 + i * 0.22, 1.49, 0), 0.07, 0.02, seg=10)
    for i in range(4):
        m.box("Plastic_Cream", (-0.4 + i * 0.26, 1.78, 0), (0.18, 0.22, 0.14), 0.01)
    m.cyl("Plastic_Cream", (0.5, 1.665, 0.02), 0.035, 0.1, seg=10)
    m.cyl("Vinyl_Red", (0.5, 1.765, 0.02), 0.036, 0.02, seg=10)
    return m


@reg
def prep_table():
    m = Model("prep_table")
    m.box("Steel", (0, 0.88, 0), (1.4, 0.04, 0.7))
    for x in (-0.65, 0.65):
        for z in (-0.3, 0.3):
            m.cyl("Steel_Dark", (x, 0, z), 0.02, 0.86, seg=6)
    m.box("Steel", (0, 0.3, 0), (1.3, 0.02, 0.6))
    return m


@reg
def service_hatch():
    """Pass-through window frame between kitchen and hall (in wall plane z=0)."""
    m = Model("service_hatch")
    m.box("Steel", (0, 1.0, 0), (1.6, 0.06, 0.4))
    m.box("Steel", (0, 1.8, 0), (1.6, 0.06, 0.2))
    for x in (-0.8, 0.8):
        m.box("Steel", (x, 1.4, 0), (0.06, 0.86, 0.2))
    m.box("Bulb", (0, 1.72, 0), (1.2, 0.04, 0.06))   # heat lamp
    return m


# ============================================================ back yard
@reg
def freezer_box():
    """Walk-in freezer, door opening at +Z (door leaf separate: freezer_door). 2.4 x 2.4 x 2.2."""
    m = Model("freezer_box")
    W, D, H = 2.4, 2.4, 2.2
    m.box("Steel", (0, H / 2, 0), (W, H, D), 0.02)
    m.box("Steel_Dark", (0, H + 0.08, 0), (W + 0.1, 0.16, D + 0.1))
    # door cut-out shown as dark recess + frame
    m.box("Steel_Dark", (0, 1.05, D / 2 + 0.005), (0.9, 2.0, 0.02))
    m.box("Steel", (0, 2.12, D / 2 + 0.03), (1.1, 0.12, 0.06))
    for x in (-0.52, 0.52):
        m.box("Steel", (x, 1.05, D / 2 + 0.03), (0.08, 2.1, 0.06))
    m.box("Paper", (0.75, 1.5, D / 2 + 0.02), (0.22, 0.3, 0.004))      # temperature log sheet
    m.box("Plastic_Black", (0.75, 1.66, D / 2 + 0.03), (0.26, 0.03, 0.02))
    m.cyl("Steel_Dark", (-0.9, H - 0.1, -D / 2 - 0.2), 0.25, 0.4, seg=10)   # compressor
    return m


@reg
def freezer_door():
    """Insulated door leaf. Pivot at hinge x=0, spans +X 0.85, front +Z."""
    m = Model("freezer_door")
    W, H = 0.85, 1.95
    m.box("Steel", (W / 2, H / 2, 0), (W, H, 0.1), 0.01)
    m.box("Steel_Dark", (W / 2, H / 2, 0.052), (W - 0.1, H - 0.1, 0.005))
    m.box("Steel_Dark", (W - 0.12, 1.0, 0.09), (0.05, 0.3, 0.08), 0.01)   # latch handle
    m.box("Frost", (W / 2, 0.15, 0.056), (W - 0.2, 0.12, 0.004))
    return m


@reg
def box_truck():
    """Refrigerated delivery truck, front = +Z. Length 6.0."""
    m = Model("box_truck")
    m.box("Truck_White", (0, 1.9, -1.2), (2.3, 2.3, 4.0), 0.03)          # cargo box
    m.box("Truck_Blue", (0, 1.1, 1.6), (2.1, 1.3, 1.6), 0.05)            # cab
    m.box("Glass", (0, 1.55, 2.0), (1.8, 0.6, 0.8), 0.03)
    m.box("Truck_Blue", (0, 1.95, 1.3), (2.1, 0.4, 1.1), 0.05)
    m.box("Truck_White", (0, 0.5, 0), (2.0, 0.3, 5.6))                    # chassis
    for z in (1.6, -1.3, -2.3):
        for x in (-1.0, 1.0):
            m.cyl("Tyre", (x, 0.45, z), 0.45, 0.3, seg=14, axis='x', rot=(0, 0, 0))
            m.cyl("Steel", (x + (0.01 if x > 0 else -0.01), 0.45, z), 0.2, 0.32, seg=10, axis='x')
    m.box("Snow", (0, 3.1, -1.2), (2.3, 0.12, 4.0), 0.04)                 # snow on the roof
    m.box("Snow", (0, 2.2, 1.3), (2.1, 0.08, 1.1), 0.03)
    m.box("Bulb", (-0.7, 0.9, 2.41), (0.25, 0.15, 0.03))
    m.box("Bulb", (0.7, 0.9, 2.41), (0.25, 0.15, 0.03))
    return m


@reg
def snow_pile():
    m = Model("snow_pile")
    m.sphere("Snow", (0, 0, 0), (0.9, 0.35, 0.7), seg=12, rings=5)
    m.sphere("Snow", (0.5, 0, 0.3), (0.5, 0.22, 0.45), seg=10, rings=4)
    return m


@reg
def emergency_light():
    m = Model("emergency_light")
    m.box("Plastic_Black", (0, 0.06, 0), (0.3, 0.12, 0.08))
    m.box("Emergency", (0, 0.06, 0.041), (0.26, 0.08, 0.004))
    return m


@reg
def trash_dumpster():
    m = Model("trash_dumpster")
    m.box("Metal_Green", (0, 0.6, 0), (1.4, 1.2, 0.9), 0.02)
    m.box("Metal_Green", (0, 1.25, -0.05), (1.44, 0.1, 1.0), 0.02, rot=(-8, 0, 0))
    for x in (-0.55, 0.55):
        m.cyl("Tyre", (x, 0, 0.3), 0.08, 0.08, seg=8, axis='x')
    m.box("Snow", (0, 1.33, -0.05), (1.4, 0.08, 0.95), 0.03)
    return m


@reg
def restroom_sign():
    m = Model("restroom_sign")
    m.box("Steel", (0, 0.1, 0), (0.36, 0.2, 0.01))
    return m


if __name__ == "__main__":
    total = 0
    for name, fn in M.items():
        n = fn().save(JDIR, ODIR)
        total += n
        print(f"{name:20s} {n:6d} tris")
    # palette: append the new materials
    pp = os.path.join(JDIR, "_palette.json")
    pj = json.load(open(pp))
    have = {m["name"] for m in pj["mats"]}
    for k, (r, g, b, met, sm, em) in EXTRA.items():
        if k not in have:
            pj["mats"].append(dict(name=k, r=r, g=g, b=b, metallic=met, smooth=sm, emission=em))
    json.dump(pj, open(pp, "w"), indent=1)
    print("models:", len(M), "tris:", total, "palette:", len(pj["mats"]))
