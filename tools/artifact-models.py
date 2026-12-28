"""Build map artifacts from their full-colour inventory art (NumPy, Pillow).

Run python tools/artifact-models.py OUTPUT. The map binds the existing icon by id.
All named pickups use closed parts. Generic rarity markers live in pickup-models.py.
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


def sculpt(name):
    with Image.open(ICONS / f"icon_artifact_{name}.png") as image:
        rgba = np.asarray(image.convert("RGBA"), dtype=float) / 255
    model = Model()
    SOLIDS[name](model)
    return model.finish(rgba)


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
    parser.add_argument("--solids", action="store_true", help="Compatibility option. All named artifacts are solid.")
    args = parser.parse_args()
    output = args.folder
    output.mkdir(parents=True, exist_ok=True)
    with (SRC / "Core/data/artifacts.csv").open(encoding="utf-8-sig", newline="") as table:
        for row in csv.DictReader(table):
            name = row["id"]
            write(output, name, sculpt(name))
