"""Render a Rocketbox FBX (bind pose) with the cloud rasterizer, to check casting. python3 rb_preview.py <avatar_dir> out.png"""
import os, sys, glob
import numpy as np
from PIL import Image
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import fbxread
from raster import render


def load_fbx_mesh(path):
    ver, nodes = fbxread.read(path)
    objs = fbxread.find(nodes, "Objects")[0]
    g = [n for n in objs[2] if n[0] == "Geometry" and n[1][2] == "Mesh"][0]
    V = np.array(fbxread.child(g, "Vertices")[1][0]).reshape(-1, 3)
    PI = np.array(fbxread.child(g, "PolygonVertexIndex")[1][0])
    luv = fbxread.child(g, "LayerElementUV")
    UV = np.array(fbxread.child(luv, "UV")[1][0]).reshape(-1, 2)
    UVI = np.array(fbxread.child(luv, "UVIndex")[1][0])
    lm = fbxread.child(g, "LayerElementMaterial")
    MI = np.array(fbxread.child(lm, "Materials")[1][0])
    mats = [n[1][1].split("\x00")[0] for n in objs[2] if n[0] == "Material"]
    # geometry -> material connection order
    byid = {n[1][0]: n for n in objs[2] if n[1] and isinstance(n[1][0], int)}
    conns = fbxread.find(nodes, "Connections")[0]
    model_id = [n[1][0] for n in objs[2] if n[0] == "Model" and n[1][2] == "Mesh"][0]
    mat_order = []
    for c in conns[2]:
        p = c[1]
        if len(p) >= 3 and p[2] == model_id and p[1] in byid and byid[p[1]][0] == "Material":
            mat_order.append(byid[p[1]][1][1].split("\x00")[0])
    tris, tuv, tmat = [], [], []
    poly = []
    pi = 0
    for k, idx in enumerate(PI):
        v = idx if idx >= 0 else (~idx)
        poly.append((v, UVI[k]))
        if idx < 0:
            m = mat_order[MI[pi]] if MI.size > 1 else mat_order[0]
            for j in range(1, len(poly) - 1):
                a, b, c = poly[0], poly[j], poly[j + 1]
                tris.append((a[0], b[0], c[0])); tuv.append((a[1], b[1], c[1])); tmat.append(m)
            poly = []; pi += 1
    T = np.array(tris); TU = np.array(tuv)
    return V, UV, T, TU, tmat


def unity_coords(V):
    # Rocketbox (3ds Max): Z up, Y forward?, cm. Unity: Y up, Z forward, m.
    P = V / 100.0
    return np.stack([P[:, 0], P[:, 2], -P[:, 1]], 1)


if __name__ == "__main__":
    d = sys.argv[1]; out = sys.argv[2]
    fbx = glob.glob(d + "/Export/*_facial.fbx")[0]
    V, UV, T, TU, tmat = load_fbx_mesh(fbx)
    P = unity_coords(V)
    print("bounds", P.min(0), P.max(0))
    texs = {}
    for f in glob.glob(d + "/Textures/*_color*.tga"):
        name = os.path.basename(f)
        key = name.split("_")[0] + "_" + name.split("_")[1]   # m008_body
        im = Image.open(f).convert("RGBA").resize((1024, 1024))
        texs[key] = np.asarray(im) if "opacity" in name else np.asarray(im)[..., :3]
    mats = ["T:" + m for m in tmat]
    texmap = {"T:" + k: v for k, v in texs.items()}
    # mirror X? Max is right-handed; Unity importer flips. We just render as-is.
    tris = P[T]; uvs = UV[TU]
    fn = np.cross(tris[:, 1] - tris[:, 0], tris[:, 2] - tris[:, 0])
    # vertex normals
    vn = np.zeros_like(P)
    for k in range(3): np.add.at(vn, T[:, k], fn)
    vn /= np.maximum(np.linalg.norm(vn, axis=1, keepdims=True), 1e-9)
    N = vn[T]
    H = P[:, 1].max()
    import raster
    ims = []
    for flip in (True,):
        raster.CULL_FLIP = flip
        a = render(tris, N, mats, (420, 840), cam=(0.0, H * 0.55, 3.6), target=(0, H * 0.5, 0), fov=32, uvs=uvs, texs=texmap)
        b = render(tris, N, mats, (420, 500), cam=(0.25, H * 0.92, 0.75), target=(0, H * 0.9, 0), fov=22, uvs=uvs, texs=texmap)
        ims += [a, b]
    W = Image.new("RGB", (420 * len(ims), 840))
    for i, im in enumerate(ims): W.paste(im, (i * 420, 0))
    W.save(out); print(out)
