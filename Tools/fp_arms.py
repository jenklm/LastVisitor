"""First-person arms: build Art/Characters/player from a Rocketbox avatar whose body texture gets an alpha mask
that keeps only the arms + hands (by skin weights), so the same skinned mesh renders as 'just the arms' under the camera.
python3 Tools/fp_arms.py <avatar_dir>
"""
import glob, os, sys
import numpy as np
from PIL import Image, ImageDraw, ImageFilter

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import fbxread

ARM_BONES = ("L UpperArm", "L Forearm", "L Hand", "L Finger", "R UpperArm", "R Forearm", "R Hand", "R Finger")


def main(src, dst, cid="player"):
    fbx = glob.glob(src + "/Export/*.fbx")
    fbx = [f for f in fbx if not f.endswith("_facial.fbx")] or fbx       # non-facial is enough for arms
    fbx = fbx[0]
    ver, nodes = fbxread.read(fbx)
    objs = fbxread.find(nodes, "Objects")[0]
    byid = {n[1][0]: n for n in objs[2] if n[1] and isinstance(n[1][0], int)}
    conns = fbxread.find(nodes, "Connections")[0]
    # geometry (highest poly mesh)
    geos = [n for n in objs[2] if n[0] == "Geometry" and n[1][2] == "Mesh"]
    g = max(geos, key=lambda n: len(fbxread.child(n, "Vertices")[1][0]))
    V = np.array(fbxread.child(g, "Vertices")[1][0]).reshape(-1, 3)
    PI = np.array(fbxread.child(g, "PolygonVertexIndex")[1][0])
    luv = fbxread.child(g, "LayerElementUV")
    UV = np.array(fbxread.child(luv, "UV")[1][0]).reshape(-1, 2)
    UVI = np.array(fbxread.child(luv, "UVIndex")[1][0])
    lm = fbxread.child(g, "LayerElementMaterial")
    MI = np.array(fbxread.child(lm, "Materials")[1][0])
    # cluster → bone name, via connections (bone Model --OO--> Cluster)
    parent_of = {}
    for c in conns[2]:
        p = c[1]
        if len(p) >= 3 and isinstance(p[1], int) and isinstance(p[2], int): parent_of.setdefault(p[2], []).append(p[1])
    arm_w = np.zeros(len(V))
    nclusters = 0
    for n in objs[2]:
        if n[0] != "Deformer" or n[1][2] != "Cluster": continue
        idx = fbxread.child(n, "Indexes"); wts = fbxread.child(n, "Weights")
        if idx is None or wts is None: continue
        bones = [byid[b] for b in parent_of.get(n[1][0], []) if b in byid and byid[b][0] == "Model"]
        if not bones: continue
        bname = bones[0][1][1].split("\x00")[0]
        nclusters += 1
        if any(bname.endswith(a) or (a in bname) for a in ARM_BONES):
            arm_w[np.array(idx[1][0])] += np.array(wts[1][0])
    print("clusters", nclusters, "arm-weighted verts", int((arm_w > 0.5).sum()), "/", len(V))
    # material order for this mesh
    model_ids = [p[2] for c in conns[2] for p in [c[1]] if len(p) >= 3 and p[1] == g[1][0]]
    mat_order = []
    for c in conns[2]:
        p = c[1]
        if len(p) >= 3 and p[2] in model_ids and p[1] in byid and byid[p[1]][0] == "Material":
            mat_order.append(byid[p[1]][1][1].split("\x00")[0])
    # triangles
    mask = Image.new("L", (2048, 2048), 0); d = ImageDraw.Draw(mask)
    poly = []; pi = 0; kept = 0; total = 0
    for k, idx in enumerate(PI):
        v = idx if idx >= 0 else (~idx)
        poly.append((v, UVI[k]))
        if idx < 0:
            m = mat_order[MI[pi]] if MI.size > 1 else mat_order[0]
            if "body" in m.lower():
                total += 1
                w = np.mean([arm_w[p[0]] for p in poly])
                if w > 0.55:
                    kept += 1
                    pts = [(UV[p[1]][0] * 2048, (1 - UV[p[1]][1]) * 2048) for p in poly]
                    d.polygon(pts, fill=255)
            poly = []; pi += 1
    print("body polys", total, "arm polys", kept)
    mask = mask.filter(ImageFilter.MaxFilter(5))      # bleed the islands a little (no seams)
    os.makedirs(dst, exist_ok=True)
    tex = glob.glob(src + "/Textures/*_body_color.tga")[0]
    col = Image.open(tex).convert("RGB").resize((2048, 2048), Image.LANCZOS)
    col.putalpha(mask)
    col.save(f"{dst}/{cid}_body_color.png")
    Image.open(glob.glob(src + "/Textures/*_body_normal.tga")[0]).convert("RGB").resize((1024, 1024), Image.LANCZOS).save(f"{dst}/{cid}_body_normal.png")
    import shutil
    shutil.copy(fbx, f"{dst}/npc_{cid}.fbx")
    mask.resize((512, 512)).save("/tmp/claude-0/-home-claude/9fdf5204-b813-5286-91bc-f6ec3d65f780/scratchpad/arm_mask.png")


if __name__ == "__main__":
    src = sys.argv[1]
    main(src, "/home/claude/LastVisitor/Assets/_Project/Art/Characters/player")
