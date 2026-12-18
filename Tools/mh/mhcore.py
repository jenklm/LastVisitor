"""
MakeHuman (CC0 base mesh + targets) loader for 《마지막 방문자》 characters.
Source data: github.com/makehumancommunity/makehuman  makehuman/data  (assets CC0 1.0, see LICENSE.ASSETS.md)
Pipeline: base mesh -> macro targets (gender/age/muscle/weight/race) -> face/body targets
          -> scale to height (meters) -> Unity coords (flip X) -> arms reposed from A-pose to hanging.
"""
import json, math, os
import numpy as np

MH = os.environ.get("MH_DATA", "/home/claude/ext/mh/makehuman/data")
CACHE = os.path.join(os.path.dirname(__file__), "_cache")
os.makedirs(CACHE, exist_ok=True)


# ------------------------------------------------------------------ base mesh
class Base:
    def __init__(self):
        V, VT, faces = [], [], []
        g = None
        for l in open(os.path.join(MH, "3dobjs/base.obj")):
            if l.startswith("v "):
                V.append([float(x) for x in l.split()[1:4]])
            elif l.startswith("vt "):
                VT.append([float(x) for x in l.split()[1:3]])
            elif l.startswith("g "):
                g = l.split()[1]
            elif l.startswith("f "):
                cs = []
                for t in l.split()[1:]:
                    p = t.split("/")
                    cs.append((int(p[0]) - 1, int(p[1]) - 1 if len(p) > 1 and p[1] else -1))
                faces.append((g, cs))
        self.V = np.array(V)
        self.VT = np.array(VT)
        self.faces = faces
        self.groups = {}
        for i, (gname, cs) in enumerate(faces):
            self.groups.setdefault(gname, []).append(i)
        sk = json.load(open(os.path.join(MH, "rigs/default.mhskel")))
        self.joints = sk["joints"]
        self.bones = sk["bones"]
        self.weights = json.load(open(os.path.join(MH, "rigs/default_weights.mhw")))["weights"]

    def group_verts(self, g):
        s = set()
        for fi in self.groups.get(g, []):
            for v, _ in self.faces[fi][1]:
                s.add(v)
        return np.array(sorted(s))

    def joint(self, V, name):
        return V[self.joints[name]].mean(axis=0)


_targets = {}


def target(rel):
    """rel like 'nose/nose-hump-incr' -> (idx, delta)."""
    if rel in _targets:
        return _targets[rel]
    cp = os.path.join(CACHE, rel.replace("/", "__") + ".npz")
    if os.path.exists(cp):
        z = np.load(cp)
        r = (z["i"], z["d"])
    else:
        path = os.path.join(MH, "targets", rel + ".target")
        idx, d = [], []
        for l in open(path):
            if not l.strip() or l.startswith("#"):
                continue
            p = l.split()
            idx.append(int(p[0])); d.append([float(p[1]), float(p[2]), float(p[3])])
        r = (np.array(idx, int), np.array(d, float).reshape(-1, 3))
        np.savez(cp, i=r[0], d=r[1])
    _targets[rel] = r
    return r


def _tri(v, keys, pts):
    """Piecewise-linear weights of v over break points pts -> dict key: w."""
    out = {k: 0.0 for k in keys}
    if v <= pts[0]:
        out[keys[0]] = 1.0; return out
    for i in range(len(pts) - 1):
        if pts[i] <= v <= pts[i + 1]:
            t = (v - pts[i]) / (pts[i + 1] - pts[i])
            out[keys[i]] = 1 - t; out[keys[i + 1]] = t
            return out
    out[keys[-1]] = 1.0
    return out


def age_value(years):
    if years < 11: return (years - 1) / 10 * 0.1875
    if years < 25: return 0.1875 + (years - 11) / 14 * (0.5 - 0.1875)
    return 0.5 + (years - 25) / 65 * 0.5


def macro_targets(gender, years, muscle, weight, race):
    a = age_value(years)
    G = {"female": 1 - gender, "male": gender}
    A = _tri(a, ["baby", "child", "young", "old"], [0.0, 0.1875, 0.5, 1.0])
    M = _tri(muscle, ["minmuscle", "averagemuscle", "maxmuscle"], [0, 0.5, 1])
    W = _tri(weight, ["minweight", "averageweight", "maxweight"], [0, 0.5, 1])
    out = {}
    for g, gw in G.items():
        for ag, aw in A.items():
            if gw * aw < 1e-4: continue
            for r, rw in race.items():
                if rw > 0: out[f"macrodetails/{r}-{g}-{ag}"] = out.get(f"macrodetails/{r}-{g}-{ag}", 0) + gw * aw * rw
            for m, mw in M.items():
                for w, ww in W.items():
                    k = gw * aw * mw * ww
                    if k > 1e-4:
                        out[f"macrodetails/universal-{g}-{ag}-{m}-{w}"] = k
    return out


def morph(base, spec):
    V = base.V.copy()
    tl = macro_targets(spec["gender"], spec["age"], spec.get("muscle", 0.5), spec.get("weight", 0.5), spec.get("race", {"asian": 1.0}))
    tl.update(spec.get("targets", {}))
    for rel, w in tl.items():
        if abs(w) < 1e-4: continue
        i, d = target(rel)
        V[i] += d * w
    return V


# ------------------------------------------------------------------ our joint mapping
OUR = ["Body", "Torso", "Head", "Eyes", "UpperArmL", "ForeArmL", "UpperArmR", "ForeArmR", "ThighL", "ShinL", "ThighR", "ShinR"]
J = {n: i for i, n in enumerate(OUR)}


def map_bone(b):
    s = "L" if b.endswith(".L") else ("R" if b.endswith(".R") else "")
    n = b.split(".")[0]
    if n in ("upperarm01", "upperarm02"): return [("UpperArm" + s, 1.0)]
    if n in ("lowerarm01", "lowerarm02", "wrist") or n.startswith("finger") or n.startswith("metacarpal"): return [("ForeArm" + s, 1.0)]
    if n in ("upperleg01", "upperleg02"): return [("Thigh" + s, 1.0)]
    if n in ("lowerleg01", "lowerleg02", "foot") or n.startswith("toe"): return [("Shin" + s, 1.0)]
    if n == "shoulder01": return [("Torso", 0.55), ("UpperArm" + s, 0.45)]
    if n == "neck02": return [("Torso", 0.45), ("Head", 0.55)]
    if n == "neck03": return [("Head", 1.0)]
    if n in ("root", "spine01", "spine02", "spine03", "spine04", "spine05", "pelvis", "breast", "clavicle", "neck01"): return [("Torso", 1.0)]
    return [("Head", 1.0)]   # head, jaw, face muscles, eyes, tongue ...


def skin_weights(base, nverts):
    W = np.zeros((nverts, len(OUR)))
    for b, lst in base.weights.items():
        tgt = map_bone(b)
        for vi, w in lst:
            if vi < nverts:
                for name, k in tgt:
                    W[vi, J[name]] += w * k
    return W


# ------------------------------------------------------------------ build a posed, scaled character (Unity coords)
def build_body(base, spec):
    V = morph(base, spec)
    ground = base.joint(V, "ground____head")[1] if "ground____head" in base.joints else V[:, 1].min()
    body_idx = base.group_verts("body")
    top = V[body_idx, 1].max()
    s = spec["H"] / (top - V[body_idx, 1].min())
    floor = V[body_idx, 1].min()
    U = (V - np.array([0, floor, 0])) * s
    U[:, 0] *= -1                                  # MakeHuman is right-handed -> Unity left-handed
    W = skin_weights(base, len(V))

    def jp(name): return base.joint(U, name)

    # ---- repose arms: A-pose -> hanging (rotate each arm chain about the shoulder)
    for side, sx in (("L", -1), ("R", 1)):
        sh = jp(f"upperarm01.{side}____head")
        wr = jp(f"wrist.{side}____head")
        d = wr - sh
        cur = math.atan2(d[0], -d[1])               # angle from straight down, in the frontal plane
        want = sx * math.radians(spec.get("arm_out", 5))
        ang = want - cur
        c, sn = math.cos(ang), math.sin(ang)
        R = np.array([[c, -sn, 0], [sn, c, 0], [0, 0, 1]])
        w = W[:, J["UpperArm" + side]] + W[:, J["ForeArm" + side]]
        P = (U - sh) @ R.T + sh
        U = U + (P - U) * w[:, None]
        spec.setdefault("_armR", {})[side] = (sh, R)
    raw = lambda n: (base.joint(V, n) - np.array([0, floor, 0])) * s * np.array([-1, 1, 1])
    xf = {"L": [], "R": []}          # list of (pivot, R, which) applied to arm joints in order
    for side in ("L", "R"):
        sh, R = spec["_armR"][side]
        xf[side].append((sh, R, "arm"))

    def armj(n, side, upto=None):
        p = raw(n)
        fore = not n.startswith("upperarm") and not n.startswith("lowerarm01")
        for i, (pv, R, which) in enumerate(xf[side]):
            if upto is not None and i >= upto: break
            if which == "arm" or (which == "fore" and fore) or (which == "twist" and fore):
                p = (p - pv) @ R.T + pv
        return p

    def rot(axis, ang):
        axis = axis / np.linalg.norm(axis)
        K = np.array([[0, -axis[2], axis[1]], [axis[2], 0, -axis[0]], [-axis[1], axis[0], 0]])
        return np.eye(3) + math.sin(ang) * K + (1 - math.cos(ang)) * K @ K

    for side, sx in (("L", -1), ("R", 1)):
        el = armj(f"lowerarm01.{side}____head", side)
        wr = armj(f"wrist.{side}____head", side)
        d = wr - el
        pitch = math.atan2(d[2], -d[1])                      # forward lean of the forearm
        R = rot(np.array([1.0, 0, 0]), pitch - math.radians(spec.get("elbow_bend", 8)))
        R = R.T if True else R
        # check direction: we want the forearm to end up mostly downward
        test = (wr - el) @ R.T
        if abs(math.atan2(test[2], -test[1])) > abs(pitch):
            R = R.T
        wf = W[:, J["ForeArm" + side]]
        P = (U - el) @ R.T + el
        U = U + (P - U) * wf[:, None]
        xf[side].append((el, R, "fore"))
        # twist hand so the palm faces the thigh (thumb forward)
        el = armj(f"lowerarm01.{side}____head", side)
        wr = armj(f"wrist.{side}____head", side)
        f2 = armj(f"finger2-1.{side}____head", side)
        f5 = armj(f"finger5-1.{side}____head", side)
        ax = (wr - el) / np.linalg.norm(wr - el)
        across = f5 - f2; across -= ax * np.dot(across, ax)
        want = np.array([0, 0, -1.0]); want -= ax * np.dot(want, ax)
        a1 = math.atan2(np.dot(np.cross(across, want), ax), np.dot(across, want))
        Rt = rot(ax, a1)
        ramp = np.clip(((U - el) @ ax) / np.linalg.norm(wr - el), 0, 1) ** 1.2
        wt = wf * ramp
        P = (U - el) @ Rt.T + el
        U = U + (P - U) * wt[:, None]
        xf[side].append((el, Rt, "twist"))

    rig = {}
    rig["neck"] = raw("neck02____head")
    eL, eR = raw("eye.L____head"), raw("eye.R____head")
    rig["eyesAbs"] = (eL + eR) / 2
    for side in ("L", "R"):
        rig["shoulder" + side] = raw(f"upperarm01.{side}____head")
        rig["elbow" + side] = armj(f"lowerarm01.{side}____head", side)
        rig["wrist" + side] = armj(f"wrist.{side}____head", side)
        rig["hip" + side] = raw(f"upperleg01.{side}____head")
        rig["knee" + side] = raw(f"lowerleg01.{side}____head")
        rig["ankle" + side] = raw(f"foot.{side}____head")
    rig["eyeL"], rig["eyeR"] = eL, eR
    return U, W, rig, s
