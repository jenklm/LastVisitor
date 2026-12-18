import json, os, sys, numpy as np
from PIL import Image
from raster import load_json, render
from pose_preview import POSES, euler, J
def assemble(key, pose):
    rig = {r["id"]: r for r in json.load(open(os.path.join(J, "_rig.json")))["rigs"]}[key]
    p = POSES.get(pose, {}); g = lambda k: euler(*p.get(k, (0, 0, 0))); V = lambda a: np.array(a, float)
    T, N, M = [], [], []
    def add(part, t, R):
        a, b, m = load_json(os.path.join(J, f"npc_{key}_{part}.json"), R, t)
        T.append(a); N.append(b); M.extend(m)
    Rb = g("torso"); add("torso", np.zeros(3), Rb)
    Rh = Rb @ g("head"); add("head", Rb @ V(rig["neck"]), Rh)
    add("eyes", Rb @ V(rig["neck"]) + Rh @ V(rig["eyes"]), Rh)
    for s in ("L", "R"):
        Ru = Rb @ g("ua" + s); Tu = Rb @ V(rig["shoulder" + s]); add("upperArm" + s, Tu, Ru)
        Rf = Ru @ g("fa" + s); add("foreArm" + s, Tu + Ru @ V(rig["elbow"]), Rf)
        Rt = g("th" + s); Tt = V(rig["hip" + s]); add("thigh" + s, Tt, Rt)
        add("shin" + s, Tt + Rt @ V(rig["knee"]), Rt @ g("sh" + s))
    return np.concatenate(T), np.concatenate(N), M
if __name__ == "__main__":
  combos = [("manager", "HandsClasped"), ("guest", "HandsInPockets"), ("cleaner", "Nervous"), ("stranger", "Idle"), ("victim", "Idle")]
  out = sys.argv[1]
  S = Image.new("RGB", (5 * 300, 2 * 560))
  for i, (k, p) in enumerate(combos):
      T, N, M = assemble(k, p)
      S.paste(render(T, N, M, (300, 560), cam=(0, 1.0, 4.2), target=(0, 0.92, 0), fov=28), (i * 300, 0))
      S.paste(render(T, N, M, (300, 560), cam=(2.6, 1.2, 3.0), target=(0, 0.92, 0), fov=28), (i * 300, 560))
  S.save(out); print(out)
