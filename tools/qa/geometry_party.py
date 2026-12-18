"""Read-only U09 party geometry check. Run python tools/qa/geometry_party.py [repo]."""
import hashlib
import json
import math
from pathlib import Path
import re
import struct
import sys
import zlib

PARTY = dict(Borin="TANK_C_MOD", Alda="HEALER", Kesh="ROGUE", Sylwen="HUNTER", Ilmar="MAGE")


def require(ok, message):
    if not ok:
        raise ValueError(message)


def fbx(data):
    require(data.startswith(b"Kaydara FBX Binary"), "expected binary FBX")
    header = struct.Struct("<QQQB" if struct.unpack_from("<I", data, 23)[0] >= 7500 else "<IIIB")

    def nodes(start, limit):
        while start + header.size <= limit:
            end, _, size, length = header.unpack_from(data, start)
            if not end:
                break
            name = start + header.size
            props = name + length
            require(props + size <= end <= limit, "bad node extent")
            yield data[name:props], props, props + size, end
            start = end

    for name, _, start, end in nodes(27, len(data)):
        if name != b"Objects":
            continue
        for kind, _, child, stop in nodes(start, end):
            if kind != b"Geometry":
                continue
            arrays = {}
            for key, pos, _, _ in nodes(child, stop):
                if key not in (b"Vertices", b"PolygonVertexIndex"):
                    continue
                count, encoding, length = struct.unpack_from("<III", data, pos + 1)
                raw = data[pos + 13:pos + 13 + length]
                require(encoding in (0, 1), "unknown array encoding")
                if encoding:
                    raw = zlib.decompress(raw)
                fmt = "<ddd" if key == b"Vertices" else "<i"
                require(data[pos:pos+1] == fmt[-1].encode(), "unexpected array type")
                require(len(raw) == count * struct.calcsize(fmt[:2]), "array length")
                arrays[key] = list(struct.iter_unpack(fmt, raw))
            if b"PolygonVertexIndex" in arrays:
                indices = []
                for i, (v,) in enumerate(arrays[b"PolygonVertexIndex"]):
                    require((v < 0) == (i % 3 == 2), "non-triangle")
                    indices.append(~v if v < 0 else v)
                yield arrays[b"Vertices"], indices


def unity_mesh(data):
    def field(name):
        return re.search(rb"\s" + re.escape(name) + rb": (\w+)", data)[1]
    require(field(b"topology") == field(b"baseVertex") == b"0", "unsupported submesh")
    count = int(field(b"m_VertexCount"))
    raw = bytes.fromhex(field(b"_typelessdata").decode())
    channels = re.findall(rb"- stream: 0\s+offset: (\d+)\s+format: (\d+)\s+dimension: (\d+)", data)
    require(all(int(fmt) == 0 for _,fmt,d in channels if int(d)), "expected float stream 0")
    stride = max(int(offset) + 4*int(dim) for offset,_,dim in channels)
    require(count * stride <= len(raw) == int(field(b"m_DataSize")), "vertex buffer")
    require(re.search(rb"m_Channels:\s+- stream: 0\s+offset: 0\s+format: 0\s+dimension: 3", data),
            "expected float3 positions")
    vertices = list(struct.iter_unpack("<fff%dx" % (stride - 12), raw[:count*stride]))
    fmt = {b"0": "<H", b"1": "<I"}[field(b"m_IndexFormat")]
    indices = [v for v, in struct.iter_unpack(fmt, bytes.fromhex(re.search(rb"\n  m_IndexBuffer: ([a-fA-F0-9]+)", data)[1].decode()))]
    require(len(indices) == int(field(b"indexCount")), "index count")
    yield vertices, indices


def topology(vertices, indices):
    """Use raw indices. Split UV/normal seams can appear as boundaries,
    especially on Unity meshes. Counts cannot establish visible holes.
    Degenerate means exactly zero cross product in source space.
    """
    edges = {}
    flat = repeated = 0
    for a, b, c in zip(*[iter(indices)] * 3):
        repeated += a == b or a == c or b == c
        x, y, z = vertices[a]
        i, j, k = vertices[b]
        u, v, w = vertices[c]
        i, j, k = i-x, j-y, k-z
        u, v, w = u-x, v-y, w-z
        flat += j*w == k*v and k*u == i*w and i*v == j*u
        for m, n in ((a,b), (b,c), (c,a)):
            edge = (m,n) if m < n else (n,m)
            edges[edge] = edges.get(edge, 0) + 1
    return dict(vertices=len(vertices), triangles=len(indices)//3,
                repeated_index_triangles=repeated, zero_area_triangles=flat,
                boundary_edges=sum(x == 1 for x in edges.values()),
                nonmanifold_edges=sum(x > 2 for x in edges.values()))


def audit(base, role):
    prefab, = (base / "Prefabs/Characters").rglob(f"PF_U09_HERO_{role}.prefab")
    registry = (base / "Data/Architect/ArchitectPrefabs.asset").read_text(encoding="utf8")
    guid = re.search(r"guid: (\w+)", Path(str(prefab)+".meta").read_text())[1]
    require(re.search(r"key: Characters/Heroes/" + prefab.stem + r"\s+prefab: .*guid: " + guid, registry),
            "ArchitectPrefabs mismatch: " + role)
    refs = re.findall(r"m_Mesh: .*?guid: (\w+)", prefab.read_text(encoding="utf8"))
    folder = base / "Art/Characters/Heroes" / ("HERO-" + role.replace("_", "-"))
    mesh, = [p for p in folder.iterdir() if p.suffix in (".asset", ".fbx")
             and refs and f"guid: {refs[0]}" in Path(str(p)+".meta").read_text()]
    data = mesh.read_bytes()
    parts = []
    for vertices, indices in (fbx if mesh.suffix == ".fbx" else unity_mesh)(data):
        require(vertices and all(math.isfinite(x) for v in vertices for x in v), "positions")
        require(indices and len(indices) % 3 == 0 and min(indices) >= 0
                and max(indices) < len(vertices), "indices")
        parts.append(dict(mesh_index=len(parts), **topology(vertices, indices)))
    require(parts and len(parts) == len(refs) and len(set(refs)) == 1, "mesh references")
    totals = {key: sum(part[key] for part in parts) for key in parts[0] if key != "mesh_index"}
    return dict(source=mesh.name, sha256=hashlib.sha256(data).hexdigest(), meshes=len(parts),
                **totals, separation="REVIEW" if len(parts)>1 else "SINGLE_MESH",
                index_space="FBX control points" if mesh.suffix == ".fbx" else "Unity vertices",
                geometry=parts)


def actor_sources(root):
    path = root / ".local/charaudit/bosses/actors.txt"
    if not path.exists():
        return "fallback CP046 CHARACTER_SOURCE_AUDIT"
    log = path.read_text(encoding="utf-8-sig")
    for boss in ("bone_lord", "death_king"):
        observed = re.findall(r"^" + boss + r": Hero .*? <- (\w+) id=(\w+)", log, re.M)
        expected = [("PF_U09_HERO_"+role, name) for name, role in PARTY.items()]
        require(sorted(observed) == sorted(expected), "party differs from probe: " + boss)
    return "historical U09BossActors Play Mode, bone_lord + death_king"


if __name__ == "__main__":
    root = Path(sys.argv[1]) if len(sys.argv)>1 else Path(__file__).resolve().parents[2]
    base = root / "Unity/DUNGEON SOVEREIGN/Assets/DungeonSovereign"
    provenance = actor_sources(root)
    results = {name: dict(actor_source=provenance, **audit(base, role)) for name, role in PARTY.items()}
    print(json.dumps(results, indent=2))
    sys.exit(int(any(row["repeated_index_triangles"] for row in results.values())))
