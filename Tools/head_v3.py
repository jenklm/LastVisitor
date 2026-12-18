"""
Head v3 — one smooth deformed surface per head (no stacked convex hulls), smooth-shaded.
Face features (sockets, brow ridge, cheekbones, nose, lips, chin) are gaussian displacements,
lips / stubble / eye-bags are material regions on the same surface, so there are no seams or lumps.
"""
import math
import numpy as np
from meshlib import Model

# per-character face shape
FACE = {
    #            width len  jaw   chin  cheek  brow  noseL  noseW  noseP  lips  gaunt
    "manager":  (0.95, 1.04, 0.64, 0.006, 0.003, 0.004, 0.040, 0.0085, 0.017, 0.8, 0.0),
    "guest":    (1.00, 1.00, 0.74, 0.004, 0.002, 0.004, 0.036, 0.0100, 0.015, 1.0, 0.0),
    "cleaner":  (1.03, 0.96, 0.75, 0.002, 0.005, 0.002, 0.031, 0.0090, 0.012, 1.0, 0.0),
    "stranger": (0.92, 1.10, 0.58, 0.007, 0.004, 0.003, 0.042, 0.0080, 0.016, 0.7, 0.006),
    "victim":   (1.04, 1.00, 0.82, 0.005, 0.002, 0.007, 0.037, 0.0115, 0.016, 0.9, 0.0),
}


def sstep(a, b, x):
    t = np.clip((x - a) / (b - a), 0.0, 1.0)
    return t * t * (3 - 2 * t)


def gauss(u, v, cu, cv, su, sv):
    return math.exp(-((u - cu) / su) ** 2 - ((v - cv) / sv) ** 2)


class Head:
    """Analytic head shape shared by the mesh, the eyes, the hair and the accessories."""

    def __init__(self, key, R, cy):
        w, l, jaw, chin, cheek, brow, nL, nW, nP, lips, gaunt = FACE[key]
        self.key = key
        self.R = R
        self.C = np.array([0.0, cy, -0.006])
        self.rad = np.array([R * 0.9 * w, R * 1.07 * l, R * 0.98])
        self.jaw, self.chin, self.cheek, self.brow = jaw, chin, cheek, brow
        self.nL, self.nW, self.nP, self.lips, self.gaunt = nL, nW, nP, lips, gaunt
        self.ex = 0.034 * R / 0.108          # eye half spacing
        self.ey = 0.010                       # eye line (relative to C)
        self.vt = self.ey - nL                # nose tip height
        self.vm = self.vt - 0.021             # mouth line
        self._fz = {}

    # ---- displacement along +Z for a point at (u, v) relative to C (front of the face)
    def dz(self, u, v):
        d = 0.0
        au = abs(u)
        for sx in (-1, 1):
            d -= 0.0075 * gauss(u, v, sx * self.ex, self.ey, 0.017, 0.0115)          # eye socket
            d += self.brow * gauss(u, v, sx * self.ex * 1.05, self.ey + 0.021, 0.026, 0.0075)   # brow ridge
            d += 0.0025 * gauss(u, v, sx * 0.012, self.vt + 0.004, 0.006, 0.006)        # nostril wings
        d += self.cheek * gauss(au, v, 0.047, self.ey - 0.024, 0.02, 0.016)             # cheekbones
        d -= self.gaunt * gauss(au, v, 0.045, self.ey - 0.05, 0.016, 0.014)             # hollow cheeks
        # nose: bridge -> tip, then tucks under
        s = (self.ey + 0.004 - v) / (self.nL + 0.004)
        if -0.2 < s < 1.35:
            prof = self.nP * (0.22 + 0.78 * max(0.0, min(s, 1.0)) ** 1.6)
            prof *= float(sstep(-0.2, 0.15, s)) * (1.0 - float(sstep(1.0, 1.32, s)))
            wid = self.nW * (0.55 + 0.5 * max(0.0, min(s, 1.0)))
            d += prof * math.exp(-(u / wid) ** 2)
        # philtrum + lips
        d += 0.0016 * gauss(u, v, 0, (self.vt + self.vm) / 2, 0.006, 0.006)
        d += 0.0032 * self.lips * gauss(u, v, 0, self.vm + 0.0042, 0.019, 0.0038)
        d += 0.0038 * self.lips * gauss(u, v, 0, self.vm - 0.0045, 0.017, 0.0042)
        d -= 0.0028 * gauss(u, v, 0, self.vm, 0.021, 0.0014)
        d += 0.004 * gauss(u, v, 0, self.vm - 0.022, 0.018, 0.009)                    # chin pad
        return d

    def jaw_k(self, v):
        return float(sstep(-0.004, -self.rad[1] * 0.93, v))

    @staticmethod
    def flat(d):
        """Flatter face plane / fuller cheeks at the front (smooth, no cusp)."""
        out = d.copy()
        if d[2] > 0:
            out[2] = d[2] * (1 + 0.32 * d[0] * d[0]) * (1 - 0.05 * d[2] ** 4)
        return out

    def point(self, d, *_):
        q = self.flat(d) * self.rad
        k = self.jaw_k(q[1])
        q[0] *= 1 - k * (1 - self.jaw)
        if q[2] < 0:
            q[2] *= 1 - 0.32 * k
            if q[1] > 0: q[2] *= 1.05
        else:
            q[2] += self.chin * k * k * d[2] ** 2 * 1.6
            q[2] -= 0.006 * k * (1 - d[2])                     # flatten under-jaw sides
        front = float(sstep(0.15, 0.75, d[2]))
        q[2] += self.dz(q[0], q[1]) * front
        return self.C + q

    def face_z(self, u, v):
        """z of the face surface at (u, v) (u head-local x, v relative to C.y): searched on the actual surface."""
        key = (round(u, 5), round(v, 5))
        if key in self._fz: return self._fz[key]
        best, bd = None, 1e9
        # coarse-to-fine search over front directions
        th0, ph0, span = math.pi / 2, math.pi / 2, math.pi / 2
        for it in range(5):
            for a in np.linspace(-span, span, 13):
                for b in np.linspace(-span, span, 13):
                    th, ph = th0 + a, ph0 + b
                    if not (0 < ph < math.pi): continue
                    dd = np.array([math.sin(ph) * math.cos(th), math.cos(ph), math.sin(ph) * math.sin(th)])
                    if dd[2] < 0: continue
                    p = self.point(dd) - self.C
                    e = (p[0] - u) ** 2 + (p[1] - v) ** 2
                    if e < bd: bd, best, bt, bp = e, p, th, ph
            th0, ph0, span = bt, bp, span / 5
        self._fz[key] = self.C[2] + best[2]
        return self._fz[key]

    def face_z_old(self, u, v):
        k = self.jaw_k(v)
        su = u / (1 - k * (1 - self.jaw))
        r = 1 - (su / self.rad[0]) ** 2 - (v / self.rad[1]) ** 2
        z = self.rad[2] * math.sqrt(max(r, 0.0))
        dzz = z / self.rad[2]
        z += self.chin * k * k * dzz ** 2 * 1.6 - 0.006 * k * (1 - dzz)
        return self.C[2] + z + self.dz(u, v) * float(sstep(0.15, 0.75, dzz))

    def at(self, u, v, out=0.0):
        """World (head-local) point on the face at (u, v), pushed 'out' along +Z."""
        return (u, self.C[1] + v, self.face_z(u, v) + out)

    def eye_center(self, side):
        u, v = side * self.ex, self.ey
        return (u, self.C[1] + v, self.face_z(u, v) - 0.0035)

    # ---- materials on the skin surface
    def skin_mat(self, skin, lip, stubble=False, bags=False):
        def f(p, d):
            q = p - self.C
            u, v = q[0], q[1]
            if bags and d[2] > 0.4:
                for sx in (-1, 1):
                    if gauss(u, v, sx * self.ex, self.ey - 0.014, 0.014, 0.0045) > 0.5:
                        return "Skin_Shadow"
            if stubble and d[2] > -0.35 and v < self.vt - 0.004 and not (abs(u) < 0.012 and v > self.vm + 0.008):
                if v < self.vm + 0.012 or abs(u) > 0.05 or d[2] < 0.5:
                    return "Skin_Stubble"
            return skin
        return f

    def hair_shell(self, m, mat, scale=1.07, front=0.06, back=-0.07, side_drop=0.02, lumps=0.0, temple_m=0.0,
                   lift=0.0, part=None, seg=56, rings=42):
        """Hair cap: an inflated copy of the skull clamped at a hairline (flat underside stays inside the head)."""
        rng = np.random.default_rng(len(mat) + int(lumps * 1000))
        ph = rng.uniform(0, 6.28, 6)

        def fn(d, p_, t_):
            q = self.flat(d) * self.rad
            k = self.jaw_k(q[1])
            q[0] *= 1 - k * (1 - self.jaw)
            if q[2] < 0:
                q[2] *= 1 - 0.32 * k
                if q[1] > 0: q[2] *= 1.05
            lim = back + (front - back) * (d[2] + 1) / 2 - side_drop * d[0] ** 2
            lim += temple_m * math.exp(-((abs(d[0]) - 0.45) / 0.18) ** 2) * float(sstep(0.2, 0.7, d[2]))
            t = float(sstep(lim - 0.012, lim + 0.022, q[1]))
            sc = 1 + (scale - 1) * t - 0.16 * (1 - t)
            if lumps:
                n = (math.sin(d[0] * 9 + ph[0]) * math.sin(d[1] * 7 + ph[1]) + math.sin(d[2] * 11 + ph[2]) * 0.6
                     + 0.5 * math.sin(d[0] * 19 + d[2] * 13 + ph[3]))
                sc *= 1 + lumps * n * t
            q = q * sc
            if lift and q[1] > 0 and q[2] > -0.02:   # volume on top/front (pompadour)
                q[1] += lift * t * float(sstep(0.0, 0.9, d[1])) * float(sstep(-0.3, 0.5, d[2]))
            if part is not None:                       # side parting groove
                q[1] -= 0.0035 * math.exp(-((q[0] - part) / 0.006) ** 2) * float(sstep(0.3, 0.8, d[1])) * float(sstep(-0.2, 0.3, d[2]))
            return self.C + q
        m.latlong(fn, seg, rings, mat, smooth=55)


def eye_pivot(key, hs):
    H = Head(key, 0.108 * hs, 0.115 * hs)
    p = H.eye_center(1)
    return [0.0, round(p[1], 4), round(p[2], 4)]


def build_head(key, c, hs):
    R = 0.108 * hs
    cy = 0.115 * hs
    H = Head(key, R, cy)
    h = Model(f"npc_{key}_head", smooth=60)
    skin = c["skin"]
    lip = "Lip" if c["fem"] or key == "stranger" else "Lip_Male"
    h.latlong(H.point, 84, 60, H.skin_mat(skin, lip, c.get("stubble", False), key == "guest"), smooth=75, front_dense=0.6)

    # lips: two soft ellipsoids resting on the mouth line (cleaner than painting the coarse surface)
    lw = 0.0185 if c["fem"] else 0.02
    for (dv, ry, rz, wmul) in ((0.0036, 0.0034, 0.0042, 1.0), (-0.0042, 0.0040, 0.0048, 0.9)):
        p = H.at(0, H.vm + dv, -0.0029)
        h.sphere(lip, p, (lw * wmul, ry, rz), 16, 8)
    h.sphere("Skin_Shadow", H.at(0, H.vm, -0.0012), (lw * 0.95, 0.0009, 0.004), 12, 4)   # mouth line

    # ears (smooth ellipsoids + inner fold)
    for sx in (-1, 1):
        ex = sx * H.rad[0] * (0.97 if key != "stranger" else 0.95)
        h.sphere(skin, (ex, cy + 0.0, -0.012), (0.011, 0.027, 0.019), 12, 8, rot=(0, sx * 18, 0))
        h.sphere("Skin_Shadow", (ex + sx * 0.004, cy + 0.001, -0.009), (0.005, 0.016, 0.01), 8, 6, rot=(0, sx * 18, 0))

    # brows: thin smooth strips lying on the brow ridge
    bstyle = c["brows"]
    if bstyle != "none":
        for sx in (-1, 1):
            if bstyle == "angry":     inner, outer = -0.004, 0.006
            elif bstyle == "worried": inner, outer = 0.006, -0.004
            elif bstyle == "thick":   inner, outer = 0.0, 0.002
            else:                     inner, outer = 0.0, 0.001
            th = 0.0075 if bstyle == "thick" else 0.0045
            pts = []
            for i, t in enumerate(np.linspace(0, 1, 5)):
                u = sx * (0.013 + t * 0.04)
                v = H.ey + 0.019 + inner + (outer - inner) * t + math.sin(t * math.pi) * 0.003
                tk = th * (1.0 - 0.45 * t)
                for dv in (0, tk):
                    for out in (0.0005, 0.0028):
                        pts.append(H.at(u, v + dv, out))
            # two convex pieces so the arch can bend
            h.hull(pts[:12], c["hair"], smooth=50); h.hull(pts[8:], c["hair"], smooth=50)

    if key == "victim":   # moustache
        pts = []
        for u in np.linspace(-0.026, 0.026, 7):
            v = H.vm + 0.0085 - abs(u) * 0.12
            for dv in (0, 0.0075 - abs(u) * 0.08):
                for out in (0.001, 0.0045):
                    pts.append(H.at(u, v + dv, out))
        h.hull(pts[:16], c["hair"], smooth=50); h.hull(pts[12:], c["hair"], smooth=50)

    # ---- hair
    hair = c["hair"]
    st = c["hairstyle"]
    if st == "sidepart":
        H.hair_shell(h, hair, 1.075, front=0.072, back=-0.06, lift=0.012, part=-0.032, side_drop=0.03)
        for sx in (-1, 1):   # neat sideburns
            h.hull([H.at(sx * H.rad[0] * 0.93, 0.03, -0.035), H.at(sx * H.rad[0] * 0.93, 0.0, -0.035),
                    H.at(sx * H.rad[0] * 0.98, 0.03, -0.05), H.at(sx * H.rad[0] * 0.98, 0.0, -0.05)], hair, smooth=40)
    elif st == "messy":
        H.hair_shell(h, hair, 1.1, front=0.058, back=-0.065, lumps=0.035, side_drop=0.02, lift=0.006)
        import random
        rnd = random.Random(11)
        for i in range(22):   # soft pointed locks
            a = rnd.uniform(0, 2 * math.pi); el = rnd.uniform(0.25, 1.35)
            dvec = np.array([math.cos(a) * math.cos(el), math.sin(el), math.sin(a) * math.cos(el)])
            if dvec[2] > 0.5 and dvec[1] < 0.8:
                continue
            base = H.C + H.flat(dvec) * H.rad * 1.04
            tipd = dvec + np.array([rnd.uniform(-0.3, 0.3), 0.2, rnd.uniform(-0.9, -0.3)])
            tipd /= np.linalg.norm(tipd)
            tip = base + tipd * rnd.uniform(0.014, 0.022)
            ax1 = np.cross(tipd, [0, 0, 1.0]); ax1 /= max(np.linalg.norm(ax1), 1e-6); ax2 = np.cross(tipd, ax1)
            pts = [tuple(base + (math.cos(k * 1.047) * ax1 + math.sin(k * 1.047) * ax2) * 0.017 - tipd * 0.01) for k in range(6)]
            pts.append(tuple(tip))
            h.hull(pts, hair, smooth=70)
        # fringe falling on the forehead
        h.sphere(hair, (-0.012, cy + H.ey + 0.06, H.face_z(-0.012, H.ey + 0.05) - 0.002), (0.045, 0.016, 0.018), 12, 7, rot=(25, 0, 12))
    elif st == "bun":
        H.hair_shell(h, hair, 1.06, front=0.075, back=-0.05, side_drop=0.02)
        bc = (0, cy + 0.05, H.C[2] - H.rad[2] * 1.12)
        h.sphere(hair, bc, (0.05, 0.045, 0.04), 14, 9)
        h.sphere("Cloth_Net", bc, (0.054, 0.049, 0.044), 12, 8)
        h.hull([H.at(-0.03, 0.085, 0.006), H.at(0.03, 0.085, 0.006), H.at(0, 0.1, 0.004), H.at(0, 0.075, 0.009),
                (0, cy + H.rad[1] * 1.04, 0.0)], "Hair_White", smooth=40)   # gray streak
        for sx in (-1, 1):
            h.sphere("Plastic_Black", (sx * 0.035, cy + 0.07, H.C[2] - H.rad[2] * 0.85), (0.012, 0.003, 0.003), 6, 4)  # hair pins
    elif st == "veil":
        H.hair_shell(h, hair, 1.09, front=0.065, back=-0.13, side_drop=0.06)
        # long straight hair hanging at the back and sides (soft slabs)
        h.sphere(hair, (0, cy - 0.06, H.C[2] - H.rad[2] * 0.78), (H.rad[0] * 1.02, 0.1, 0.035), 14, 9)
        for sx in (-1, 1):
            h.sphere(hair, (sx * H.rad[0] * 0.95, cy - 0.045, -0.012), (0.02, 0.1, H.rad[2] * 0.7), 10, 8)
        # fringe sweeping over the right eye
        pts = []
        for t in np.linspace(0, 1, 6):
            u = 0.004 + t * 0.07
            v = 0.085 - t * 0.12
            for w in (-0.012, 0.012):
                for out in (0.003, 0.012):
                    pts.append(H.at(u + w * 0.3, v + w, out + 0.004 * math.sin(t * math.pi)))
        h.hull(pts[:16], hair, smooth=50); h.hull(pts[8:], hair, smooth=50)
    elif st == "receding":
        H.hair_shell(h, hair, 1.07, front=0.1, back=-0.06, temple_m=0.03, side_drop=0.05)
    if c["glasses"]:
        z = max(H.face_z(H.ex, H.ey), H.face_z(0, H.ey + 0.004)) + 0.012
        for sx in (-1, 1):
            cx_ = sx * H.ex
            y0 = cy + H.ey
            for (bx, by, bw, bh) in ((0, 0.015, 0.042, 0.0035), (0, -0.013, 0.042, 0.0035), (0.0205, 0, 0.0035, 0.03), (-0.0205, 0, 0.0035, 0.03)):
                h.box("Metal_Dark", (cx_ + sx * bx, y0 + by, z), (bw, bh, 0.003))
            arm_x = sx * (H.ex + 0.022)
            h.box("Metal_Dark", (arm_x, y0 + 0.014, z - 0.045), (0.003, 0.003, 0.09))
        h.box("Metal_Dark", (0, cy + H.ey + 0.01, z), (0.026, 0.003, 0.003))

    # ---- eyes (pivot = eye line, so blinking scales around it)
    e = Model(f"npc_{key}_eyes", smooth=70)
    ey_c = H.eye_center(1)
    piv = np.array([0, ey_c[1], ey_c[2]])
    for sx in (-1, 1):
        if key == "stranger" and sx == 1:
            continue
        ec = np.array(H.eye_center(sx)) - piv
        e.sphere("Eye_White", tuple(ec), (0.0135, 0.0086, 0.0068), 14, 9)
        iris = "Eye_Pale" if key == "stranger" else "Eye_Dark"
        e.sphere(iris, tuple(ec + np.array([0, 0.0003, 0.0052])), (0.0062, 0.0062, 0.0022), 12, 6)
        e.sphere("Plastic_Black", tuple(ec + np.array([0, 0.0003, 0.0068])), (0.0024, 0.0024, 0.0008), 8, 4)
        # upper lid crease / lash line (part of the eyes so it blinks with them)
        e.sphere("Skin_Shadow" if not c["fem"] else "Plastic_Black", tuple(ec + np.array([0, 0.0068, 0.0028])), (0.0135, 0.0018, 0.0045), 10, 5)
    return h, e, piv
