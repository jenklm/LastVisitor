"""Preview NPC poses with the same joint hierarchy and Euler convention as Unity (ZXY, degrees)."""
import json, math, os, sys
import numpy as np
from PIL import Image, ImageDraw
from preview import render, load

J = os.path.join(os.path.dirname(__file__), "..", "Build", "models", "json")


def euler(x, y, z):
    x, y, z = map(math.radians, (x, y, z))
    Rx = np.array([[1, 0, 0], [0, math.cos(x), -math.sin(x)], [0, math.sin(x), math.cos(x)]])
    Ry = np.array([[math.cos(y), 0, math.sin(y)], [0, 1, 0], [-math.sin(y), 0, math.cos(y)]])
    Rz = np.array([[math.cos(z), -math.sin(z), 0], [math.sin(z), math.cos(z), 0], [0, 0, 1]])
    return Ry @ Rx @ Rz


# same table as NPCController.Poses (degrees): uaL, faL, uaR, faR, thL, shL, thR, shR, torso, head
POSES = {
    "Idle":        dict(uaL=(2, 0, 6), faL=(-8, 0, 0), uaR=(2, 0, -6), faR=(-8, 0, 0)),
    "HandsClasped": dict(uaL=(-12, 0, 10), faL=(-62, 52, 0), uaR=(-12, 0, -10), faR=(-62, -52, 0)),
    "ArmsCrossed": dict(uaL=(-22, 0, 14), faL=(-98, 72, 0), uaR=(-26, 0, -14), faR=(-92, -72, 0)),
    "HandsInPockets": dict(uaL=(6, 0, -9), faL=(-22, 0, 0), uaR=(6, 0, 9), faR=(-22, 0, 0)),
    "CoverMouth":  dict(uaL=(-42, 0, 16), faL=(-112, 34, 0), uaR=(-12, 0, -10), faR=(-96, -48, 0), head=(12, 0, 0)),
    "Nervous":     dict(uaL=(-14, 0, 12), faL=(-82, 58, 0), uaR=(-14, 0, -12), faR=(-82, -58, 0), head=(14, 0, 0)),
    "Wipe":        dict(uaL=(2, 0, 6), faL=(-10, 0, 0), uaR=(-48, 0, -8), faR=(-58, 0, 0)),
    "Point":       dict(uaR=(-72, 0, -6), faR=(-8, 0, 0)),
    "CheckWatch":  dict(uaL=(-34, 0, 22), faL=(-100, 62, 0), head=(22, -18, 0)),
    "HairRub":     dict(uaR=(-150, 0, -24), faR=(-70, 0, 0)),
    "Lying":       dict(),
}


def assemble(key, pose, skip=()):
    rig = {r["id"]: r for r in json.load(open(os.path.join(J, "_rig.json")))["rigs"]}[key]
    p = POSES.get(pose, {})
    g = lambda k: euler(*p.get(k, (0, 0, 0)))
    V = lambda a: np.array(a, float)
    tris = []

    def add(part, T, R):
        if any(part.startswith(k) for k in skip):
            return
        for a, b, c, m in load(os.path.join(J, f"npc_{key}_{part}.json")):
            tris.append((R @ a + T, R @ b + T, R @ c + T, m))
    Rb = g("torso")
    add("torso", np.zeros(3), Rb)
    Rh = Rb @ g("head")
    add("head", Rb @ V(rig["neck"]), Rh)
    add("eyes", Rb @ V(rig["neck"]) + Rh @ V(rig["eyes"]), Rh)
    for s in ("L", "R"):
        Ru = Rb @ g("ua" + s); Tu = Rb @ V(rig["shoulder" + s])
        add("upperArm" + s, Tu, Ru)
        Rf = Ru @ g("fa" + s); Tf = Tu + Ru @ V(rig["elbow"])
        add("foreArm" + s, Tf, Rf)
        Rt = g("th" + s); Tt = V(rig["hip" + s])
        add("thigh" + s, Tt, Rt)
        Rs = Rt @ g("sh" + s); Ts = Tt + Rt @ V(rig["knee"])
        add("shin" + s, Ts, Rs)
    return tris


if __name__ == "__main__":
    combos = [("manager", "HandsClasped"), ("manager", "CheckWatch"), ("guest", "ArmsCrossed"), ("guest", "HairRub"),
              ("cleaner", "CoverMouth"), ("cleaner", "Nervous"), ("cleaner", "Wipe"), ("stranger", "Idle"),
              ("victim", "Point"), ("guest", "HandsInPockets")]
    W = 260
    sheet = Image.new("RGB", (5 * W, 2 * 360), (20, 20, 22))
    d = ImageDraw.Draw(sheet)
    for i, (k, p) in enumerate(combos):
        im = render(assemble(k, p), 360, yaw=25, pitch=6)
        sheet.paste(im.crop((50, 0, 310, 360)), ((i % 5) * W, (i // 5) * 360))
        d.text(((i % 5) * W + 4, (i // 5) * 360 + 4), f"{k}/{p}", fill=(230, 230, 0))
    sheet.save(os.path.join(os.path.dirname(__file__), "..", "Build", "poses.png"))
    print("ok")
