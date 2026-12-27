"""Build map artifacts from their full-colour inventory art (NumPy, Pillow).

Run python tools/artifact-models.py OUTPUT. The map binds the existing icon by id.
Solid assemblies retain the same paint binding as the relief meshes.
Coordinates in the relief profiles below are fractions of the original icon.
"""
import argparse
import csv
import json
import struct
from pathlib import Path

import numpy as np
from PIL import Image

from artifact_solids import Model, workshops

SOLIDS = workshops()

SRC = Path(__file__).resolve().parents[1] / "src"
ICONS = SRC / "Godot/EternalWars.Godot.Assets/textures/ui/icons/game/colour/artifacts"


def badge(x, y):
    r = np.hypot(x - .46, y - .61)
    rim = np.exp(-((r - .334) / .025)**2)
    return .10 * np.sqrt(np.maximum(0, 1 - (r / .34)**2)) + .065 * rim


def pendant(x, y):
    # Arched reliquary, flanked by the two raised silver lions.
    arch = np.hypot(x - .50, np.maximum(np.maximum(.46 - y, y - .77), 0))
    window = .097 * np.sqrt(np.maximum(0, 1 - (arch / .122)**2))
    lions = np.exp(-((abs(x - .50) - .22) / .079)**2 - ((y - .56) / .205)**2)
    return window + .074 * lions + .036 * np.exp(-((arch - .132) / .016)**2)


def eye(x, y):
    r = np.hypot(x - .52, y - .59)
    lens = .175 * np.sqrt(np.maximum(0, 1 - (r / .245)**2))
    roots = .070 * np.exp(-((r - .285) / .047)**2)
    return lens + roots


PROFILES = {"badge-of-courage": badge, "pendant-of-courage": pendant, "eye-of-the-swamp": eye}


def depth_field(solid, width, slot, name):
    """Round each island separately, including the inner edges of rings and links."""
    distance = np.zeros_like(solid, dtype=float)
    remaining = solid
    while remaining.any():
        distance += remaining
        pad = np.pad(remaining, 1)
        remaining = (pad[1:-1, 1:-1] & pad[:-2, 1:-1] & pad[2:, 1:-1]
                     & pad[1:-1, :-2] & pad[1:-1, 2:])
    # Smooth the stepped distance field before shaping the raised face.
    for _ in range(3):
        p = np.pad(distance, 1)
        distance = (4*distance + p[:-2, 1:-1] + p[2:, 1:-1]
                    + p[1:-1, :-2] + p[1:-1, 2:]) / 8
    d = distance / width
    y, x = np.indices(solid.shape) / width
    if "orb" in name or name in ("seed-of-the-world-tree", "mirror-of-the-lightless"):
        return .18 * np.sqrt(np.clip(d / d.max(), 0, 1))
    rounded = np.sqrt(1 - np.maximum(0, 1 - d/.17)**2)
    if slot == "Cloak":
        return rounded * (.046 + .019 * np.cos(x*36 + y*4))
    if slot in ("Head", "Body", "Shield"):
        return rounded * (.061 + .079 * np.exp(-((x-.5)**2 + (y-.45)**2) * 8))
    if slot in ("Boots", "Ring", "Neck"):
        return .091 * np.sqrt(1 - np.maximum(0, 1 - d/.11)**2)
    if slot == "Weapon":
        return .052 * np.minimum(1, d/.068)
    return .103 * rounded


def outline(solid):
    # Clip each boundary cell to the corners inside the silhouette.
    tris = []
    for j in range(solid.shape[0]-1):
        for i in range(solid.shape[1]-1):
            corners = [(j, i), (j+1, i), (j+1, i+1), (j, i+1)]
            ring = [p for p in corners if solid[p]]
            if len(ring) >= 3:
                tris.append(ring[:3])
            if len(ring) == 4:
                tris.append([ring[0], ring[2], ring[3]])
    coords, indices = np.unique(np.array(tris).reshape(-1, 2), axis=0, return_inverse=True)
    triangles = indices.reshape(-1, 3)
    exterior = {}
    for tri in triangles:
        for a, b in zip(tri, np.roll(tri, -1)):
            if (b, a) in exterior:
                del exterior[b, a]
            else:
                exterior[a, b] = True
    return triangles, coords, np.array(list(exterior))


def sculpt(name, slot):
    profile = PROFILES.get(name)
    with Image.open(ICONS / f"icon_artifact_{name}.png") as image:
        rgba = np.asarray(image.convert("RGBA"), dtype=float) / 255
    if name in SOLIDS:
        model = Model()
        SOLIDS[name](model)
        return model.finish(rgba)
    # Sample the thin links above the reliquary more densely than its solid body.
    width = 100 if profile is pendant else 76
    if profile is None:
        # Spend a similar triangle budget on thin silhouettes and solid ones.
        coverage = np.mean(rgba[:, :, 3] > .35)
        width = min(150, int(np.sqrt(2650 / coverage)))
    rows = (np.r_[np.linspace(0, .28, 51), np.linspace(.28, 1, 48)[1:]]
            if profile is pendant else np.linspace(0, 1, width+1))
    x, y = np.meshgrid(np.linspace(0, 1, width+1), rows)
    iy = np.rint(y * (len(rgba)-1)).astype(int)
    ix = np.rint(x * (rgba.shape[1]-1)).astype(int)
    samples = rgba[iy, ix]
    solid = samples[:, :, 3] > .35
    if profile is None:
        # A fine cord may cross a grid cell without touching its central sample.
        step = max(1, round(180 / width))
        for dy, dx in ((0, step), (0, -step), (step, 0), (-step, 0)):
            solid |= rgba[(iy+dy).clip(0, len(rgba)-1), (ix+dx).clip(0, rgba.shape[1]-1), 3] > .65
        # Fill single diagonals where the two sides would otherwise meet only at a vertex.
        neighbors = np.pad(solid.astype(int), 1)
        solid |= (neighbors[:-2, 1:-1] + neighbors[2:, 1:-1] +
                  neighbors[1:-1, :-2] + neighbors[1:-1, 2:]) >= 3
    elif profile is pendant:
        # Include narrow links passing between sample points.
        for dy, dx in ((0, 2), (0, -2), (1, 0), (-1, 0)):
            solid |= (y < .27) & (rgba[(iy+dy).clip(0, len(rgba)-1),
                                      (ix+dx).clip(0, rgba.shape[1]-1), 3] > .65)
    # A thin link can leave two patches touching at a single point. Give such
    # junctions width before extruding, so their walls don't share an edge.
    triangles, coords, border = outline(solid)
    while profile is None:
        pinches = coords[np.bincount(border.ravel(), minlength=len(coords)) > 2]
        if not len(pinches):
            break
        for j, i in pinches:
            solid[max(j-1, 0):j+2, max(i-1, 0):i+2] = True
        triangles, coords, border = outline(solid)
    uv = np.column_stack((x[tuple(coords.T)], y[tuple(coords.T)]))
    # Soften the grid silhouette without erasing fine chain links.
    count = np.bincount(border.ravel(), minlength=len(uv))
    for _ in range(3):
        neighbors = np.zeros_like(uv)
        a, b = border.T
        np.add.at(neighbors, a, uv[b])
        np.add.at(neighbors, b, uv[a])
        uv[count == 2] = .5 * uv[count == 2] + .25 * neighbors[count == 2]

    x, y = uv.T
    relief = (profile(x, y) if profile else depth_field(solid, width, slot, name)[tuple(coords.T)])
    bevel = np.where(count > 0, .42, 1.0)
    detail = samples[tuple(coords.T)][:, :3].mean(axis=1)
    face = (.034 + relief + .019 * detail) * bevel
    back = -(.033 + .32 * relief) * bevel
    positions = np.vstack([np.column_stack((x-.5, .5-y, z)) for z in (face, back)])
    n = len(uv)
    faces = np.vstack((triangles, triangles[:, ::-1]+n,
                       np.column_stack((b, a, a+n)), np.column_stack((b, a+n, b+n))))
    # Lean back towards the adventure camera. glTF +Y up, +Z towards the player.
    angle = -.76
    c, s = np.cos(angle), np.sin(angle)
    positions = positions @ np.array([[1, 0, 0], [0, c, s], [0, -s, c]])
    # Retain the approved pendants' scale. Bound long, narrow items along their long axis.
    span = np.ptp(x) if profile else max(np.ptp(x), np.ptp(y) * .87)
    positions *= .82 / span
    positions[:, 1] -= positions[:, 1].min()
    normal = np.zeros_like(positions)
    p, q, r = positions[faces].transpose(1, 0, 2)
    area = np.cross(q-p, r-p)
    for column in faces.T:
        np.add.at(normal, column, area)
    normal /= np.linalg.norm(normal, axis=1, keepdims=True)
    return positions, normal, np.vstack((uv, uv)), faces


def write(folder, name, geometry):
    pos, normals, uv, faces = geometry
    data = bytearray()
    views, accessors = [], []
    for values, kind in [(pos, "VEC3"), (normals, "VEC3"), (uv, "VEC2"), (faces.ravel(), "SCALAR")]:
        index = kind == "SCALAR"
        assert np.isfinite(values).all() and (not index or values.max() < 65536)
        blob = values.astype("<u2" if index else "<f4").tobytes()
        info = dict(bufferView=len(views), componentType=5123 if index else 5126, count=len(values), type=kind)
        if values is pos:
            info.update(min=pos.min(axis=0).tolist(), max=pos.max(axis=0).tolist())
        accessors.append(info)
        views.append(dict(buffer=0, byteOffset=len(data), byteLength=len(blob)))
        data.extend(blob)
    primitive = dict(attributes=dict(POSITION=0, NORMAL=1, TEXCOORD_0=2), indices=3, material=0)
    doc = dict(asset=dict(version="2.0"), scene=0, scenes=[dict(nodes=[0])], nodes=[dict(mesh=0, name=name)],
               meshes=[dict(primitives=[primitive])], materials=[dict(name="Artifact_" + name)],
               buffers=[dict(byteLength=len(data))], bufferViews=views, accessors=accessors)
    header = json.dumps(doc, separators=(",", ":")).encode()
    header += b" " * (-len(header) % 4)
    data.extend(bytes(-len(data) % 4))
    glb = struct.pack("<4sIII4s", b"glTF", 2, 28+len(header)+len(data), len(header), b"JSON")
    (folder / f"object_artifact_{name}.glb").write_bytes(
        glb + header + struct.pack("<I4s", len(data), b"BIN\0") + data)
    print(name, len(faces), "triangles", np.ptp(pos, axis=0).round(3))


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("folder", type=Path)
    parser.add_argument("--solids", action="store_true", help="Only rebuild the solid assemblies.")
    args = parser.parse_args()
    output = args.folder
    output.mkdir(parents=True, exist_ok=True)
    with (SRC / "Core/data/artifacts.csv").open(encoding="utf-8-sig", newline="") as table:
        for row in csv.DictReader(table):
            name = row["id"]
            if args.solids and name not in SOLIDS:
                continue
            write(output, name, sculpt(name, row["slot"]))
