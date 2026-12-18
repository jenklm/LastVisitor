import json, sys, os, numpy as np
from PIL import Image
sys.path.insert(0, os.path.join(os.path.dirname(__file__), '..'))
from raster import render
OUT = os.environ.get('MHOUT', os.path.join(os.path.dirname(__file__), '..', '..', 'Build', 'mh'))
def load(key):
    d = json.load(open(f'{OUT}/json/npc_{key}_skin.json'))
    v = np.array(d['v']).reshape(-1, 3); n = np.array(d['n']).reshape(-1, 3); uv = np.array(d['uv']).reshape(-1, 2)
    T, N, UV, M = [], [], [], []
    for s in d['sub']:
        idx = np.array(s['tri']).reshape(-1, 3)
        T.append(v[idx]); N.append(n[idx]); UV.append(uv[idx]); M += [s['mat']] * len(idx)
    texs = {}
    for m in set(M):
        if m.startswith('T:'): texs[m] = np.asarray(Image.open(f'{OUT}/tex/{m[2:]}.png').convert('RGB'))
    return np.concatenate(T), np.concatenate(N), np.concatenate(UV), M, texs
if __name__ == '__main__':
    keys = sys.argv[2:]; out = sys.argv[1]
    rows = []
    for k in keys:
        T, N, UV, M, tx = load(k)
        rig = {r['id']: r for r in json.load(open(f'{OUT}/_rig_mh.json'))['rigs']}[k]
        ey = rig['neck'][1] + rig['eyes'][1]
        ims = [render(T, N, M, (340, 560), cam=(0, 1.0, 4.6), target=(0, 0.9, 0), fov=27, uvs=UV, texs=tx),
               render(T, N, M, (340, 560), cam=(2.8, 1.2, 3.3), target=(0, 0.9, 0), fov=27, uvs=UV, texs=tx),
               render(T, N, M, (440, 560), cam=(0.0, ey + 0.0, 0.75), target=(0, ey - 0.03, 0), fov=21, uvs=UV, texs=tx),
               render(T, N, M, (440, 560), cam=(0.45, ey + 0.02, 0.55), target=(0, ey - 0.03, 0), fov=24, uvs=UV, texs=tx)]
        W = Image.new('RGB', (sum(i.size[0] for i in ims), 560)); x = 0
        for im in ims: W.paste(im, (x, 0)); x += im.size[0]
        rows.append(W)
    S = Image.new('RGB', (rows[0].size[0], 560 * len(rows)))
    for i, r in enumerate(rows): S.paste(r, (0, i * 560))
    S.save(out); print(out)
