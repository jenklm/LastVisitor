import sys, numpy as np
sys.path.insert(0, '..')
from raster import render
from mhcore import Base
def view(B, U, out, groups=("body",), cams=((0, 1.0, 4.4), (3.2, 1.1, 2.6), (0, 1.62, 0.9)), targets=((0, 0.92, 0), (0, 0.92, 0), (0, 1.62, 0)), fovs=(28, 28, 18), colors=None):
    T = []; N = []
    vn = np.zeros_like(U)
    tris = []
    for g in groups:
        for fi in B.groups[g]:
            cs = [v for v, _ in B.faces[fi][1]]
            for k in range(1, len(cs) - 1):
                tris.append((cs[0], cs[k + 1], cs[k]))   # flip winding (x mirrored)
    tris = np.array(tris)
    fn = np.cross(U[tris[:, 1]] - U[tris[:, 0]], U[tris[:, 2]] - U[tris[:, 0]])
    for k in range(3): np.add.at(vn, tris[:, k], fn)
    vn /= np.maximum(np.linalg.norm(vn, axis=1, keepdims=True), 1e-9)
    T = U[tris]; N = vn[tris]; M = ["Skin_Light"] * len(tris)
    from PIL import Image
    ims = [render(T, N, M, (360, 560), cam=c, target=t, fov=f) for c, t, f in zip(cams, targets, fovs)]
    W = Image.new("RGB", (360 * len(ims), 560))
    for i, im in enumerate(ims): W.paste(im, (i * 360, 0))
    W.save(out)
