"""
Minimal procedural low-poly modeling library for 《마지막 방문자》.
Coordinates are authored directly in Unity space: x=right, y=up, z=forward, meters.
Every part is a convex hull of points (scipy), so normals/winding are always correct.
Unity front face rule: cross(b-a, c-a) points outward (we orient every triangle that way).
Output: JSON (for the Unity ModelBaker) + OBJ (for viewing/editing in Blender etc).
"""
import json, math, os
import numpy as np
from scipy.spatial import ConvexHull


def rot_matrix(rx=0, ry=0, rz=0):
    """Euler degrees, applied Z then X then Y (Unity order)."""
    rx, ry, rz = map(math.radians, (rx, ry, rz))
    cx, sx = math.cos(rx), math.sin(rx)
    cy, sy = math.cos(ry), math.sin(ry)
    cz, sz = math.cos(rz), math.sin(rz)
    X = np.array([[1, 0, 0], [0, cx, -sx], [0, sx, cx]])
    Y = np.array([[cy, 0, sy], [0, 1, 0], [-sy, 0, cy]])
    Z = np.array([[cz, -sz, 0], [sz, cz, 0], [0, 0, 1]])
    return Y @ X @ Z


class Model:
    def __init__(self, name, smooth=0.0):
        self.name = name
        self.smooth = smooth   # default crease angle (deg) for smooth shading; 0 = flat
        self.parts = []  # (points Nx3, triangles Mx3, mat or [mat per tri], crease deg)

    # ---------------------------------------------------------------- core
    def hull(self, pts, mat, pos=(0, 0, 0), rot=(0, 0, 0), smooth=None):
        pts = np.asarray(pts, dtype=float)
        R = rot_matrix(*rot)
        pts = pts @ R.T + np.asarray(pos, dtype=float)
        if len(pts) < 4:   # give flat/degenerate pieces a hair of thickness
            c0 = pts.mean(axis=0)
            pts = np.vstack([pts, c0 + np.array([0.0005, 0.0007, 0.0009])])
        try:
            h = ConvexHull(pts)
        except Exception:
            h = ConvexHull(pts, qhull_options="QJ")
        center = pts[h.vertices].mean(axis=0)
        tris = []
        for s in h.simplices:
            a, b, c = pts[s[0]], pts[s[1]], pts[s[2]]
            n = np.cross(b - a, c - a)
            if np.dot(n, (a + b + c) / 3 - center) < 0:
                s = [s[0], s[2], s[1]]
            tris.append(s)
        self.parts.append((pts, np.array(tris), mat, self.smooth if smooth is None else smooth))
        return self

    def mesh(self, pts, tris, mats, smooth=None):
        """Arbitrary (possibly concave) mesh. tris must already be wound outward. mats: str or list per tri (None = skip)."""
        pts = np.asarray(pts, float); tris = np.asarray(tris, int)
        if not isinstance(mats, str):
            keep = [i for i, m in enumerate(mats) if m is not None]
            tris = tris[keep]; mats = [mats[i] for i in keep]
        self.parts.append((pts, tris, mats, self.smooth if smooth is None else smooth))
        return self

    def latlong(self, fn, seg=32, rings=24, mats="Skin", smooth=None, front_dense=0.0):
        """Closed lat-long surface. fn(dir unit vec, phi, theta) -> point. Winding is taken from the
        undeformed directions, so deformations may be concave (noses, sockets, lips).
        mats: str or fn(centroid_point, centroid_dir) -> mat name / None (skip face)."""
        pts, dirs = [], []
        def add(d, ph, th):
            pts.append(fn(np.array(d), ph, th)); dirs.append(d); return len(pts) - 1
        top = add((0.0, 1.0, 0.0), 0.0, 0.0)
        grid = []
        for j in range(1, rings):
            ph = math.pi * j / rings
            row = []
            for i in range(seg):
                th = 2 * math.pi * i / seg
                if front_dense:   # pack columns around the face (theta = 90 deg = +Z)
                    sgm = (i / seg) * 2 - 1
                    th = math.pi / 2 + math.pi * ((1 - front_dense) * sgm + front_dense * math.copysign(sgm * sgm, sgm))
                row.append(add((math.sin(ph) * math.cos(th), math.cos(ph), math.sin(ph) * math.sin(th)), ph, th))
            grid.append(row)
        bot = add((0.0, -1.0, 0.0), math.pi, 0.0)
        tris = []
        for i in range(seg):
            i2 = (i + 1) % seg
            tris.append((top, grid[0][i], grid[0][i2]))
            for j in range(len(grid) - 1):
                a, b, c, d = grid[j][i], grid[j][i2], grid[j + 1][i], grid[j + 1][i2]
                tris.append((a, c, b)); tris.append((b, c, d))
            tris.append((grid[-1][i], bot, grid[-1][i2]))
        P = np.array(pts); D = np.array(dirs)
        out = []
        for t in tris:
            a, b, c = P[t[0]], P[t[1]], P[t[2]]
            n = np.cross(b - a, c - a)
            if np.dot(n, D[list(t)].sum(0)) < 0: t = (t[0], t[2], t[1])
            out.append(t)
        if callable(mats):
            ml = [mats(P[list(t)].mean(0), D[list(t)].mean(0)) for t in out]
        else:
            ml = mats
        return self.mesh(P, out, ml, smooth)

    # ------------------------------------------------------------ primitives
    def box(self, mat, center, size, bevel=0.0, pos=(0, 0, 0), rot=(0, 0, 0)):
        cx, cy, cz = center
        sx, sy, sz = [s / 2 for s in size]
        pts = []
        b = min(bevel, sx * 0.9, sy * 0.9, sz * 0.9)
        for dx in (-1, 1):
            for dy in (-1, 1):
                for dz in (-1, 1):
                    if b <= 0:
                        pts.append((cx + dx * sx, cy + dy * sy, cz + dz * sz))
                    else:
                        pts.append((cx + dx * (sx - b), cy + dy * sy, cz + dz * (sz - b)))
                        pts.append((cx + dx * sx, cy + dy * (sy - b), cz + dz * (sz - b)))
                        pts.append((cx + dx * (sx - b), cy + dy * (sy - b), cz + dz * sz))
        return self._place(pts, mat, center, pos, rot)

    def _place(self, pts, mat, pivot, pos, rot):
        # rotate around the primitive's own center, then translate by pos
        pts = np.asarray(pts, dtype=float) - np.asarray(pivot)
        R = rot_matrix(*rot)
        pts = pts @ R.T + np.asarray(pivot) + np.asarray(pos)
        return self.hull(pts, mat)

    def cyl(self, mat, base, r1, h, r2=None, seg=12, axis='y', rot=(0, 0, 0), ry0=0.0):
        """Cylinder/frustum. base = center of bottom cap. axis y|x|z."""
        r2 = r1 if r2 is None else r2
        pts = []
        for i in range(seg):
            a = 2 * math.pi * i / seg + ry0
            ca, sa = math.cos(a), math.sin(a)
            for (r, y) in ((r1, 0.0), (r2, h)):
                if r < 1e-5:
                    pts.append((0, y, 0))
                else:
                    pts.append((ca * r, y, sa * r))
        pts = np.array(pts)
        if axis == 'x':
            pts = pts[:, [1, 0, 2]]
        elif axis == 'z':
            pts = pts[:, [0, 2, 1]]
        R = rot_matrix(*rot)
        pts = pts @ R.T + np.asarray(base)
        return self.hull(pts, mat)

    def sphere(self, mat, center, radii, seg=10, rings=6, rot=(0, 0, 0)):
        rx, ry, rz = radii if hasattr(radii, '__len__') else (radii,) * 3
        pts = [(0, ry, 0), (0, -ry, 0)]
        for j in range(1, rings):
            phi = math.pi * j / rings
            for i in range(seg):
                th = 2 * math.pi * i / seg
                pts.append((rx * math.sin(phi) * math.cos(th), ry * math.cos(phi), rz * math.sin(phi) * math.sin(th)))
        pts = np.array(pts) @ rot_matrix(*rot).T + np.asarray(center)
        return self.hull(pts, mat)

    def hemi(self, mat, center, radii, seg=10, rings=4, rot=(0, 0, 0), cut=0.0):
        """Upper half ellipsoid (y>=cut*ry). Good for hair caps."""
        rx, ry, rz = radii
        pts = [(0, ry, 0)]
        for j in range(1, rings + 1):
            phi = (math.pi / 2) * j / rings
            for i in range(seg):
                th = 2 * math.pi * i / seg
                y = ry * math.cos(phi)
                if y < cut * ry:
                    y = cut * ry
                pts.append((rx * math.sin(phi) * math.cos(th), y, rz * math.sin(phi) * math.sin(th)))
        pts = np.array(pts) @ rot_matrix(*rot).T + np.asarray(center)
        return self.hull(pts, mat)

    def prism(self, mat, poly2d, z0, z1, plane='xy'):
        """Extrude convex 2D polygon. plane 'xy' extrudes along z; 'zy' along x."""
        pts = []
        for (u, v) in poly2d:
            for w in (z0, z1):
                if plane == 'xy':
                    pts.append((u, v, w))
                elif plane == 'zy':
                    pts.append((w, v, u))
                else:  # 'xz' extrude along y
                    pts.append((u, w, v))
        return self.hull(pts, mat)

    # --------------------------------------------------------------- export
    def build(self):
        """Flat-shaded arrays grouped by material."""
        verts, norms, uvs = [], [], []
        groups = {}
        for pts, tris, mat, crease in self.parts:
            if len(tris) == 0:
                continue
            A, B, C = pts[tris[:, 0]], pts[tris[:, 1]], pts[tris[:, 2]]
            FN = np.cross(B - A, C - A)
            FL = np.linalg.norm(FN, axis=1)
            UN = FN / np.maximum(FL, 1e-12)[:, None]
            corner = None
            if crease and crease > 0:
                cs = math.cos(math.radians(crease))
                adj = {}
                for f, t in enumerate(tris):
                    for v in t:
                        adj.setdefault(int(v), []).append(f)
                corner = np.zeros((len(tris), 3, 3))
                for f, t in enumerate(tris):
                    for k, v in enumerate(t):
                        fs = adj[int(v)]
                        ok = [g for g in fs if np.dot(UN[g], UN[f]) >= cs]
                        acc = FN[ok].sum(0)
                        ln = np.linalg.norm(acc)
                        corner[f, k] = acc / ln if ln > 1e-12 else UN[f]
            for f, t in enumerate(tris):
                if FL[f] < 1e-12:
                    continue
                m_ = mat if isinstance(mat, str) else mat[f]
                a, b, c = pts[t[0]], pts[t[1]], pts[t[2]]
                n = UN[f]
                ax = int(np.argmax(np.abs(n)))
                base = len(verts)
                for k, p in enumerate((a, b, c)):
                    verts.append(p)
                    norms.append(n if corner is None else corner[f, k])
                    if ax == 0:
                        uvs.append((p[2], p[1]))
                    elif ax == 1:
                        uvs.append((p[0], p[2]))
                    else:
                        uvs.append((p[0], p[1]))
                groups.setdefault(m_, []).extend([base, base + 1, base + 2])
        return np.array(verts), np.array(norms), np.array(uvs), groups

    def bounds(self):
        allp = np.vstack([p for p, _, _, _ in self.parts])
        return allp.min(axis=0), allp.max(axis=0)

    def save(self, out_json_dir, out_obj_dir):
        v, n, uv, g = self.build()
        mats = list(g.keys())
        data = {
            "name": self.name,
            "v": [round(float(x), 5) for x in v.flatten()],
            "n": [round(float(x), 4) for x in n.flatten()],
            "uv": [round(float(x), 4) for x in uv.flatten()],
            "sub": [{"mat": m, "tri": g[m]} for m in mats],
        }
        os.makedirs(out_json_dir, exist_ok=True)
        with open(os.path.join(out_json_dir, self.name + ".json"), "w") as f:
            json.dump(data, f, separators=(",", ":"))
        # OBJ (right-handed for DCC tools: flip x, reverse winding)
        os.makedirs(out_obj_dir, exist_ok=True)
        with open(os.path.join(out_obj_dir, self.name + ".obj"), "w") as f:
            f.write(f"# 마지막 방문자 - {self.name}\nmtllib materials.mtl\no {self.name}\n")
            for p in v:
                f.write(f"v {-p[0]:.5f} {p[1]:.5f} {p[2]:.5f}\n")
            for q in n:
                f.write(f"vn {-q[0]:.4f} {q[1]:.4f} {q[2]:.4f}\n")
            for m in mats:
                f.write(f"usemtl {m}\n")
                idx = g[m]
                for i in range(0, len(idx), 3):
                    a, b, c = idx[i] + 1, idx[i + 1] + 1, idx[i + 2] + 1
                    f.write(f"f {a}//{a} {c}//{c} {b}//{b}\n")
        return len(v) // 3
