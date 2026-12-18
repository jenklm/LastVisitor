"""Minimal binary FBX reader (node tree + properties, zlib arrays). python3 fbxread.py file.fbx"""
import struct, sys, zlib
import numpy as np


def read(path):
    data = open(path, "rb").read()
    assert data[:21] == b"Kaydara FBX Binary  \x00", "not a binary FBX"
    version = struct.unpack("<I", data[23:27])[0]
    big = version >= 7500
    pos = 27
    root = []

    def read_prop(p):
        t = data[p:p + 1]; p += 1
        if t in b"YCIFDL":
            fmt = {b"Y": "<h", b"C": "<?", b"I": "<i", b"F": "<f", b"D": "<d", b"L": "<q"}[t]
            v = struct.unpack_from(fmt, data, p)[0]; return v, p + struct.calcsize(fmt)
        if t in b"fdlib":
            n, enc, clen = struct.unpack_from("<III", data, p); p += 12
            raw = data[p:p + clen]; p += clen
            if enc == 1: raw = zlib.decompress(raw)
            dt = {b"f": "<f4", b"d": "<f8", b"l": "<i8", b"i": "<i4", b"b": "<i1"}[t]
            return np.frombuffer(raw, dtype=dt), p
        if t in b"SR":
            n = struct.unpack_from("<I", data, p)[0]; p += 4
            v = data[p:p + n]; p += n
            return (v.decode("utf-8", "replace") if t == b"S" else v), p
        raise ValueError("prop type %r" % t)

    def read_node(p):
        if big:
            end, nprops, plen = struct.unpack_from("<QQQ", data, p); p += 24
        else:
            end, nprops, plen = struct.unpack_from("<III", data, p); p += 12
        nlen = data[p]; p += 1
        if end == 0: return None, p
        name = data[p:p + nlen].decode("utf-8", "replace"); p += nlen
        props = []
        for _ in range(nprops):
            v, p = read_prop(p); props.append(v)
        children = []
        while p < end:
            c, p = read_node(p)
            if c is None: break
        # NOTE: children loop above is simplified; redo properly
        return (name, props, children), end

    # proper recursive parse
    def parse(p, end_limit):
        nodes = []
        while p < end_limit:
            if big:
                end, nprops, plen = struct.unpack_from("<QQQ", data, p); hp = p + 24
            else:
                end, nprops, plen = struct.unpack_from("<III", data, p); hp = p + 12
            if end == 0: return nodes, hp + 1
            nlen = data[hp]; hp += 1
            name = data[hp:hp + nlen].decode("utf-8", "replace"); hp += nlen
            props = []
            for _ in range(nprops):
                v, hp = read_prop(hp); props.append(v)
            children = []
            if hp < end:
                children, _ = parse(hp, end)
            nodes.append((name, props, children))
            p = end
        return nodes, p

    nodes, _ = parse(pos, len(data))
    return version, nodes


def find(nodes, name):
    return [n for n in nodes if n[0] == name]


def child(node, name):
    for c in node[2]:
        if c[0] == name: return c
    return None


if __name__ == "__main__":
    ver, nodes = read(sys.argv[1])
    print("version", ver)
    objs = find(nodes, "Objects")[0]
    kinds = {}
    for n in objs[2]:
        kinds.setdefault(n[0], []).append(n)
    for k, v in kinds.items():
        print(k, len(v))
    for n in kinds.get("Model", []):
        print("  Model", n[1][1], "|", n[1][2])
    for n in kinds.get("Geometry", []):
        v = child(n, "Vertices"); pi = child(n, "PolygonVertexIndex")
        print("  Geometry", n[1][1], n[1][2], "verts", len(v[1][0]) // 3 if v else 0, "polyidx", len(pi[1][0]) if pi else 0)
    for n in kinds.get("Deformer", []):
        print("  Deformer", n[1][1], "|", n[1][2])
    for n in kinds.get("Material", []):
        print("  Material", n[1][1])
    for n in kinds.get("Texture", []):
        fn = child(n, "RelativeFilename")
        print("  Texture", n[1][1], fn[1][0] if fn else "")
