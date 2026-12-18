"""Software z-buffer preview renderer for the model JSONs (verification only)."""
import json, math, os, sys
import numpy as np
from PIL import Image, ImageDraw
from palette import PALETTE


def load(path):
    d = json.load(open(path))
    v = np.array(d["v"]).reshape(-1, 3)
    tris = []
    for s in d["sub"]:
        idx = np.array(s["tri"]).reshape(-1, 3)
        for t in idx:
            tris.append((v[t[0]], v[t[1]], v[t[2]], s["mat"]))
    return tris


def render(tris, size=256, yaw=35, pitch=22, bg=(38, 36, 40)):
    if not tris:
        return Image.new("RGB", (size, size), bg)
    P = np.array([[a, b, c] for a, b, c, _ in tris])  # T x 3 x 3
    lo, hi = P.reshape(-1, 3).min(0), P.reshape(-1, 3).max(0)
    ctr = (lo + hi) / 2
    rad = np.linalg.norm(hi - lo) / 2 + 1e-6
    yw, pt = math.radians(yaw), math.radians(pitch)
    # camera looks toward model front (+Z faces camera): camera at +Z side rotated by yaw
    fwd = np.array([-math.sin(yw) * math.cos(pt), -math.sin(pt), -math.cos(yw) * math.cos(pt)])
    right = np.cross([0, 1, 0], fwd); right /= np.linalg.norm(right)
    right = -right
    up = np.cross(fwd, right) * -1
    up = np.cross(right, fwd)
    Q = P - ctr
    X = Q @ right; Y = Q @ up; Z = Q @ fwd
    sc = size * 0.45 / rad
    sx = size / 2 + X * sc
    sy = size / 2 - Y * sc
    zbuf = np.full((size, size), np.inf)
    img = np.zeros((size, size, 3)); img[:] = bg
    light = np.array([0.4, 0.8, 0.5]); light /= np.linalg.norm(light)
    for i, (a, b, c, mat) in enumerate(tris):
        n = np.cross(b - a, c - a); ln = np.linalg.norm(n)
        if ln < 1e-12:
            continue
        n /= ln
        if np.dot(n, fwd) > 0:      # back face (normal points away from camera)
            continue
        col = np.array(PALETTE.get(mat, (1, 0, 1, 0, 0, 0))[:3])
        em = PALETTE.get(mat, (0,) * 6)[5]
        shade = 0.35 + 0.65 * max(0, np.dot(n, light))
        col = np.clip(col * (shade if not em else 1.0) * 255, 0, 255)
        xs, ys, zs = sx[i], sy[i], Z[i]
        x0, x1 = int(max(0, math.floor(xs.min()))), int(min(size - 1, math.ceil(xs.max())))
        y0, y1 = int(max(0, math.floor(ys.min()))), int(min(size - 1, math.ceil(ys.max())))
        if x1 < x0 or y1 < y0:
            continue
        gx, gy = np.meshgrid(np.arange(x0, x1 + 1) + 0.5, np.arange(y0, y1 + 1) + 0.5)
        d = (ys[1] - ys[2]) * (xs[0] - xs[2]) + (xs[2] - xs[1]) * (ys[0] - ys[2])
        if abs(d) < 1e-9:
            continue
        w0 = ((ys[1] - ys[2]) * (gx - xs[2]) + (xs[2] - xs[1]) * (gy - ys[2])) / d
        w1 = ((ys[2] - ys[0]) * (gx - xs[2]) + (xs[0] - xs[2]) * (gy - ys[2])) / d
        w2 = 1 - w0 - w1
        m = (w0 >= -1e-4) & (w1 >= -1e-4) & (w2 >= -1e-4)
        z = w0 * zs[0] + w1 * zs[1] + w2 * zs[2]
        sub = zbuf[y0:y1 + 1, x0:x1 + 1]
        m &= z < sub
        sub[m] = z[m]
        img[y0:y1 + 1, x0:x1 + 1][m] = col
    return Image.fromarray(img.astype(np.uint8))


def assemble_char(jdir, key, pose=0.0):
    rig = {r["id"]: r for r in json.load(open(os.path.join(jdir, "_rig.json")))["rigs"]}[key]
    V = lambda a: np.array(a, float)
    def Rx(deg):
        r = math.radians(deg); return np.array([[1, 0, 0], [0, math.cos(r), -math.sin(r)], [0, math.sin(r), math.cos(r)]])
    tris = []
    def add(part, T, Rm):
        for a, b, c, m in load(os.path.join(jdir, f"npc_{key}_{part}.json")):
            tris.append((Rm @ a + T, Rm @ b + T, Rm @ c + T, m))
    I = np.eye(3)
    add("torso", np.zeros(3), I)
    add("head", V(rig["neck"]), I)
    add("eyes", V(rig["neck"]) + V(rig["eyes"]), I)
    for side, sg in (("L", 1), ("R", -1)):
        Ru = Rx(pose * sg); Tu = V(rig["shoulder" + side])
        add("upperArm" + side, Tu, Ru)
        Rf = Ru @ Rx(-abs(pose) * 0.8); Tf = Tu + Ru @ V(rig["elbow"])
        add("foreArm" + side, Tf, Rf)
        Rt = Rx(-pose * sg); Tt = V(rig["hip" + side])
        add("thigh" + side, Tt, Rt)
        Rs = Rt @ Rx(abs(pose) * 0.9); Ts = Tt + Rt @ V(rig["knee"])
        add("shin" + side, Ts, Rs)
    return tris


if __name__ == "__main__":
    jdir, out = sys.argv[1], sys.argv[2]
    names = sorted(f[:-5] for f in os.listdir(jdir) if f.endswith(".json") and not f.startswith("npc_") and not f.startswith("_"))
    cell = 220
    cols = 7
    rows = math.ceil(len(names) / cols)
    sheet = Image.new("RGB", (cols * cell, rows * cell), (20, 20, 22))
    dr = ImageDraw.Draw(sheet)
    for i, n in enumerate(names):
        im = render(load(os.path.join(jdir, n + ".json")), cell)
        sheet.paste(im, ((i % cols) * cell, (i // cols) * cell))
        dr.text(((i % cols) * cell + 4, (i // cols) * cell + 4), n, fill=(230, 230, 230))
    sheet.save(os.path.join(out, "preview_props.png"))
    keys = ["manager", "guest", "cleaner", "stranger", "victim"]
    sheet2 = Image.new("RGB", (len(keys) * 300, 2 * 380), (20, 20, 22))
    dr = ImageDraw.Draw(sheet2)
    for i, k in enumerate(keys):
        for j, (yaw, pose) in enumerate(((15, 0), (140, 22))):
            im = render(assemble_char(jdir, k, pose), 380, yaw=yaw, pitch=8)
            sheet2.paste(im.crop((40, 0, 340, 380)), (i * 300, j * 380))
        dr.text((i * 300 + 6, 6), k, fill=(230, 230, 230))
    sheet2.save(os.path.join(out, "preview_npcs.png"))
    print("ok")
