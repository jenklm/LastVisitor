"""EP.03 「마지막 상영」 — Lumen Cinema props. Writes JSON into Assets/_Project/Art/ModelData (+ OBJ) and appends palette entries.
Run: python3 Tools/models_ep03.py. Convention as models.py: pivot = bottom centre, front = +Z.
"""
import json, math, os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from meshlib import Model

ROOT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..")
JDIR = os.path.join(ROOT, "Assets", "_Project", "Art", "ModelData")
ODIR = os.path.join(ROOT, "ArtSource", "obj")

EXTRA = {
    "Velvet_Red":    (0.42, 0.05, 0.08, 0.0, 0.30, 0),
    "Velvet_Dark":   (0.22, 0.04, 0.06, 0.0, 0.25, 0),
    "Screen_White":  (0.86, 0.86, 0.84, 0.0, 0.20, 0.6),
    "Projector":     (0.28, 0.29, 0.30, 0.8, 0.55, 0),
    "Reel_Steel":    (0.55, 0.56, 0.58, 0.9, 0.60, 0),
    "Film":          (0.08, 0.07, 0.06, 0.0, 0.70, 0),
    "Marquee":       (1.00, 0.80, 0.45, 0.0, 0.90, 3.5),
    "Marquee_Off":   (0.35, 0.28, 0.18, 0.0, 0.50, 0),
    "Exit_Green":    (0.25, 1.00, 0.40, 0.0, 0.90, 2.5),
    "Rope_Gold":     (0.75, 0.58, 0.25, 0.8, 0.70, 0),
    "Poster":        (0.70, 0.66, 0.58, 0.0, 0.30, 0),
    "Whiteboard":    (0.92, 0.93, 0.92, 0.0, 0.75, 0),
}

M = {}


def reg(fn):
    M[fn.__name__] = fn
    return fn


# ============================================================ auditorium
@reg
def cinema_seat():
    """One folding seat with armrests. 0.55 wide; faces +Z (toward the screen)."""
    m = Model("cinema_seat")
    m.box("Metal_Dark", (0, 0.22, -0.05), (0.06, 0.44, 0.08))
    m.box("Velvet_Red", (0, 0.44, 0.02), (0.48, 0.08, 0.46), 0.02)          # cushion
    m.box("Velvet_Red", (0, 0.72, -0.21), (0.48, 0.64, 0.10), 0.02)        # back
    m.box("Velvet_Dark", (0, 1.04, -0.22), (0.50, 0.06, 0.12), 0.01)       # top rail
    for x in (-0.27, 0.27):
        m.box("Wood_Dark", (x, 0.62, -0.04), (0.05, 0.05, 0.46), 0.01)     # armrests
        m.box("Metal_Dark", (x, 0.31, -0.04), (0.04, 0.62, 0.04))
    return m


@reg
def seat_row():
    """Row of 10 seats (5.5 m). Pivot = centre of the row, front +Z."""
    m = Model("seat_row")
    for i in range(10):
        x = -2.475 + i * 0.55
        m.box("Metal_Dark", (x, 0.22, -0.05), (0.06, 0.44, 0.08))
        m.box("Velvet_Red", (x, 0.44, 0.02), (0.48, 0.08, 0.46), 0.02)
        m.box("Velvet_Red", (x, 0.72, -0.21), (0.48, 0.64, 0.10), 0.02)
        m.box("Velvet_Dark", (x, 1.04, -0.22), (0.50, 0.06, 0.12), 0.01)
    for i in range(11):
        x = -2.75 + i * 0.55
        m.box("Wood_Dark", (x, 0.62, -0.04), (0.05, 0.05, 0.46), 0.01)
        m.box("Metal_Dark", (x, 0.31, -0.04), (0.04, 0.62, 0.04))
    return m


@reg
def screen_frame():
    """Screen 8 x 4.5 with black masking. Picture quad is added by the builder. Pivot bottom centre, faces +Z."""
    m = Model("screen_frame")
    m.box("Plastic_Black", (0, 2.45, -0.05), (8.6, 5.1, 0.1))
    m.box("Screen_White", (0, 2.45, 0.01), (8.0, 4.5, 0.02))
    m.box("Velvet_Red", (-4.6, 2.5, 0.15), (0.6, 5.2, 0.25), 0.02)        # side curtains
    m.box("Velvet_Red", (4.6, 2.5, 0.15), (0.6, 5.2, 0.25), 0.02)
    m.box("Velvet_Dark", (0, 5.15, 0.15), (9.8, 0.5, 0.3), 0.02)          # valance
    return m


@reg
def stage_step():
    m = Model("stage_step")
    m.box("Wood_Dark", (0, 0.15, 0), (9.0, 0.3, 1.2), 0.01)
    return m


@reg
def exit_sign():
    m = Model("exit_sign")
    m.box("Plastic_Black", (0, 0.12, 0), (0.5, 0.24, 0.08), 0.01)
    m.box("Exit_Green", (0, 0.12, 0.041), (0.42, 0.16, 0.004))
    return m


@reg
def wall_sconce_cinema():
    m = Model("wall_sconce_cinema")
    m.box("Metal_Brass", (0, 0.1, 0.03), (0.08, 0.2, 0.06))
    m.box("Bulb", (0, 0.3, 0.08), (0.18, 0.22, 0.12), 0.03)
    return m


# ============================================================ lobby
@reg
def box_office():
    """Ticket booth: counter + glass with a speak hole. Customer side +Z. 2.0 wide."""
    m = Model("box_office")
    m.box("Wood_Dark", (0, 0.5, 0), (2.0, 1.0, 0.6), 0.01)
    m.box("Wood_Mid", (0, 1.03, 0), (2.1, 0.06, 0.7), 0.01)
    m.box("Glass", (0, 1.7, -0.1), (1.9, 1.3, 0.03), 0.005)
    m.box("Metal_Brass", (0, 1.08, 0.2), (0.6, 0.02, 0.25))                # ticket tray
    m.box("Wood_Dark", (0, 2.4, -0.1), (2.1, 0.12, 0.2), 0.01)
    m.box("Marquee", (0, 2.3, -0.08), (1.6, 0.04, 0.03))
    return m


@reg
def ticket_machine():
    m = Model("ticket_machine")
    m.box("Plastic_Cream", (0, 0.12, 0), (0.3, 0.24, 0.28), 0.01)
    m.box("Plastic_Black", (0, 0.26, 0.05), (0.22, 0.04, 0.14))
    m.box("Paper", (0, 0.27, 0.14), (0.06, 0.004, 0.06))
    return m


@reg
def schedule_board():
    """Whiteboard on the wall, 1.6 x 1.0. Pivot = centre, faces +Z."""
    m = Model("schedule_board")
    m.box("Metal_Dark", (0, 0, 0), (1.66, 1.06, 0.03))
    m.box("Whiteboard", (0, 0, 0.017), (1.58, 0.98, 0.006))
    m.box("Metal_Dark", (0, -0.56, 0.05), (1.4, 0.03, 0.08))
    return m


@reg
def concession_counter():
    m = Model("concession_counter")
    m.box("Wood_Mid", (0, 0.5, 0), (3.0, 1.0, 0.7), 0.01)
    m.box("Formica", (0, 1.03, 0), (3.1, 0.06, 0.8), 0.01)
    m.box("Glass", (0, 1.35, -0.1), (1.6, 0.5, 0.5), 0.005)                # popcorn case
    m.box("Metal_Dark", (0, 1.9, -0.25), (3.0, 1.4, 0.05))                 # rolled-down shutter above
    for i in range(14):
        m.box("Metal_Dark", (0, 1.25 + i * 0.1, -0.22), (3.0, 0.015, 0.02))
    return m


@reg
def velvet_rope():
    """Two brass posts and a sagging rope. 1.2 wide, pivot centre."""
    m = Model("velvet_rope")
    for x in (-0.6, 0.6):
        m.cyl("Rope_Gold", (x, 0, 0), 0.16, 0.03, seg=12)
        m.cyl("Rope_Gold", (x, 0.03, 0), 0.02, 0.9, seg=8)
        m.sphere("Rope_Gold", (x, 0.96, 0), (0.04, 0.04, 0.04), seg=8, rings=5)
    for i in range(9):
        t = (i + 0.5) / 9; x = -0.6 + 1.2 * t
        y = 0.9 - 0.18 * math.sin(math.pi * t)
        m.box("Velvet_Red", (x, y, 0), (0.14, 0.035, 0.035))
    return m


@reg
def poster_frame():
    """Lit poster case 0.7 x 1.0. Picture quad added by the builder. Faces +Z."""
    m = Model("poster_frame")
    m.box("Metal_Brass", (0, 0, 0), (0.76, 1.06, 0.05), 0.004)
    m.box("Poster", (0, 0, 0.026), (0.66, 0.96, 0.004))
    m.box("Bulb", (0, 0.56, 0.06), (0.6, 0.03, 0.03))
    return m


@reg
def lobby_bench():
    m = Model("lobby_bench")
    m.box("Velvet_Red", (0, 0.42, 0), (1.6, 0.12, 0.5), 0.03)
    m.box("Wood_Dark", (0, 0.2, 0), (1.5, 0.32, 0.4), 0.01)
    m.box("Velvet_Red", (0, 0.7, -0.22), (1.6, 0.45, 0.1), 0.03)
    return m


@reg
def newspaper_rack():
    m = Model("newspaper_rack")
    m.box("Metal_Dark", (0, 0.5, 0), (0.4, 1.0, 0.04))
    for i in range(3):
        m.box("Metal_Dark", (0, 0.3 + i * 0.28, 0.08), (0.4, 0.02, 0.16))
        m.box("Paper", (0, 0.32 + i * 0.28, 0.08), (0.34, 0.01, 0.14))
    return m


@reg
def marquee_sign():
    """Over the entrance (inside): 'LUMEN CINEMA' bulbs. 3.0 wide."""
    m = Model("marquee_sign")
    m.box("Metal_Dark", (0, 0.3, 0), (3.0, 0.6, 0.12), 0.01)
    m.box("Plastic_Cream", (0, 0.3, 0.065), (2.8, 0.44, 0.01))
    for i in range(22):
        on = (i % 4) != 2
        m.sphere("Marquee" if on else "Marquee_Off", (-1.4 + i * 0.133, 0.56, 0.07), (0.03, 0.03, 0.03), seg=6, rings=4)
        m.sphere("Marquee" if on else "Marquee_Off", (-1.4 + i * 0.133, 0.04, 0.07), (0.03, 0.03, 0.03), seg=6, rings=4)
    return m


# ============================================================ projection room
@reg
def projector():
    """35mm projector on its pedestal. Lens toward +Z. Reels on the -X side."""
    m = Model("projector")
    m.box("Projector", (0, 0.45, 0), (0.5, 0.9, 0.5), 0.02)                 # pedestal
    m.box("Projector", (0, 1.2, 0), (0.45, 0.6, 0.7), 0.03)                 # head
    m.cyl("Projector", (0, 1.25, 0.35), 0.1, 0.3, seg=14, axis='z')           # lens barrel
    m.box("Glass", (0, 1.25, 0.66), (0.14, 0.14, 0.02))
    m.cyl("Reel_Steel", (-0.3, 1.75, -0.1), 0.38, 0.05, seg=20, axis='x')     # upper reel
    m.cyl("Reel_Steel", (-0.3, 0.75, -0.1), 0.38, 0.05, seg=20, axis='x')     # lower reel
    m.cyl("Film", (-0.3, 1.75, -0.1), 0.25, 0.04, seg=20, axis='x')
    m.cyl("Film", (-0.3, 0.75, -0.1), 0.12, 0.04, seg=20, axis='x')
    m.box("Film", (-0.3, 1.25, -0.1), (0.03, 1.0, 0.02))                   # film path
    m.box("Bulb", (0, 1.25, 0.68), (0.1, 0.1, 0.01))
    return m


@reg
def reel_can():
    m = Model("reel_can")
    m.cyl("Reel_Steel", (0, 0, 0), 0.2, 0.05, seg=20)
    m.box("Paper", (0, 0.051, 0), (0.14, 0.002, 0.08))
    return m


@reg
def reel_shelf():
    """Steel shelf with stacked cans. 1.2 wide, back against -Z."""
    m = Model("reel_shelf")
    for x in (-0.58, 0.58):
        m.box("Steel_Dark", (x, 0.9, 0), (0.04, 1.8, 0.4))
    for y in (0.3, 0.8, 1.3, 1.78):
        m.box("Steel_Dark", (0, y, 0), (1.2, 0.03, 0.4))
    for y in (0.3, 0.8, 1.3):
        for i in range(4):
            m.cyl("Reel_Steel", (-0.42 + i * 0.28, y + 0.015, 0), 0.13, 0.05, seg=14)
            m.cyl("Reel_Steel", (-0.42 + i * 0.28, y + 0.065, 0), 0.13, 0.05, seg=14)
    return m


@reg
def film_bin():
    m = Model("film_bin")
    m.box("Steel_Dark", (0, 0.35, 0), (0.5, 0.7, 0.5), 0.01)
    m.box("Film", (0, 0.72, 0), (0.42, 0.04, 0.42))
    return m


@reg
def acetate_cabinet():
    """Steel cabinet with a sharp corner (the impact point). 0.9 x 1.4 x 0.5."""
    m = Model("acetate_cabinet")
    m.box("Steel_Dark", (0, 0.7, 0), (0.9, 1.4, 0.5))
    m.box("Steel", (0, 0.7, 0.251), (0.86, 1.36, 0.004))
    m.box("Steel", (-0.2, 0.9, 0.27), (0.03, 0.12, 0.03))
    m.box("Steel", (0.2, 0.9, 0.27), (0.03, 0.12, 0.03))
    return m


@reg
def rewind_bench():
    m = Model("rewind_bench")
    m.box("Wood_Mid", (0, 0.78, 0), (1.6, 0.05, 0.6), 0.005)
    for x in (-0.7, 0.7):
        for z in (-0.25, 0.25):
            m.box("Wood_Dark", (x, 0.38, z), (0.06, 0.76, 0.06))
    m.cyl("Reel_Steel", (-0.4, 0.8, 0), 0.3, 0.03, seg=20, axis='z', rot=(90, 0, 0))
    m.cyl("Reel_Steel", (0.4, 0.8, 0), 0.3, 0.03, seg=20, axis='z', rot=(90, 0, 0))
    return m


@reg
def film_strip():
    """Loose film end on the floor (H01). 0.4 long."""
    m = Model("film_strip")
    m.box("Film", (0, 0.003, 0), (0.035, 0.006, 0.42), rot=(0, 12, 0))
    m.box("Film", (0.1, 0.003, 0.05), (0.035, 0.006, 0.3), rot=(0, -30, 0))
    return m


@reg
def intercom():
    m = Model("intercom")
    m.box("Plastic_Cream", (0, 0.1, 0), (0.14, 0.2, 0.06), 0.005)
    m.box("Plastic_Black", (0, 0.13, 0.031), (0.08, 0.06, 0.004))
    m.box("Plastic_Black", (0, 0.05, 0.031), (0.04, 0.03, 0.01))
    return m


@reg
def ticket_stub():
    m = Model("ticket_stub")
    m.box("Paper", (0, 0.002, 0), (0.12, 0.004, 0.05), rot=(0, 8, 0))
    return m


@reg
def recorder():
    m = Model("recorder")
    m.box("Plastic_Black", (0, 0.015, 0), (0.1, 0.03, 0.06), 0.004)
    m.box("Plastic_Cream", (0, 0.031, 0), (0.06, 0.002, 0.03))
    return m


if __name__ == "__main__":
    total = 0
    for name, fn in M.items():
        n = fn().save(JDIR, ODIR)
        total += n
        print(f"{name:20s} {n:6d} tris")
    pp = os.path.join(JDIR, "_palette.json")
    pj = json.load(open(pp))
    have = {m["name"] for m in pj["mats"]}
    for k, (r, g, b, met, sm, em) in EXTRA.items():
        if k not in have:
            pj["mats"].append(dict(name=k, r=r, g=g, b=b, metallic=met, smooth=sm, emission=em))
    json.dump(pj, open(pp, "w"), indent=1)
    print("models:", len(M), "tris:", total, "palette:", len(pj["mats"]))
