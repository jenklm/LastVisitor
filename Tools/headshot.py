import sys, numpy as np
from PIL import Image
from raster import load_json, render
J = sys.argv[1] if len(sys.argv) > 1 else "../Build/models/json"
out = sys.argv[2] if len(sys.argv) > 2 else "../Build/heads_v3.png"
keys = ["manager", "guest", "cleaner", "stranger", "victim"]
import json
rigs = {r["id"]: r for r in json.load(open(f"{J}/_rig.json"))["rigs"]}
row = []
for view in (0, 1):
    ims = []
    for k in keys:
        e = np.array(rigs[k]["eyes"])
        t1, n1, m1 = load_json(f"{J}/npc_{k}_head.json")
        t2, n2, m2 = load_json(f"{J}/npc_{k}_eyes.json", off=e)
        T = np.concatenate([t1, t2]); N = np.concatenate([n1, n2]); M = m1 + m2
        cy = 0.12
        cam = (0, cy + 0.02, 0.55) if view == 0 else (0.42, cy + 0.06, 0.36)
        ims.append(render(T, N, M, (300, 340), cam=cam, target=(0, cy, 0), fov=28))
    row.append(ims)
W = Image.new("RGB", (300 * 5, 340 * 2))
for r, ims in enumerate(row):
    for i, im in enumerate(ims): W.paste(im, (i * 300, r * 340))
W.save(out); print(out)
