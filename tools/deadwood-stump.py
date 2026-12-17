"""Generate a staging-only broken stump for the deadwood slot test. Output must be outside src."""
import argparse
import math
from pathlib import Path
import runpy
import struct

from material_library import Catalog

FINISH = Catalog().bindings["deadtree_split_ash"][0]["slot"]

parser = argparse.ArgumentParser(description=__doc__)
parser.add_argument("out", type=Path)
out = parser.parse_args().out.resolve()
if Path(__file__).resolve().parents[1].joinpath("src") in out.parents or out.exists():
    parser.error("Choose a new staging file outside src")

data = bytearray()
views, accessors = [], []


def add(values, code, kind, component):
    start = len(data)
    for v in values:
        data.extend(struct.pack("<" + code, *v))
    views.append(dict(buffer=0, byteOffset=start, byteLength=len(data) - start))
    accessors.append(dict(bufferView=len(views)-1, componentType=component, type=kind, count=len(values),
                          min=list(map(min, zip(*values))), max=list(map(max, zip(*values)))))
    return len(accessors)-1


# Flared roots, taper, jagged rim and recessed pale heartwood. Duplicate the wrap seam.
n = 32
positions, normals, colors, uv, indices = [], [], [], [], []
for ring, (height, radius) in enumerate([(0, 1.6), (.42, 1.22), (1.3, .92), (2.5, .82),
                                         (2.5, .82), (2.16, .55), (2.0, .12)]):
    for j in range(n+1):
        a = 2*math.pi*(j % n)/n
        x, z = math.cos(a), math.sin(a)
        r = radius*(1 + .07*math.sin(3*a) + max(0, .42-.2*ring)*math.cos(7*a))
        y = height + (.36*math.sin(5*a) + .19*math.cos(11*a) if ring in (3, 4) else 0)
        positions.append((r*x+.06*y, y, r*z))
        if ring < 4:
            normals.append((x, 0, z))
            colors.append((.48+.12*ring, .38+.1*ring, .3+.07*ring, 1))
            uv.append((j/n, y*.44))
        else:
            normals.append((0, 1, 0))
            colors.append((1, .84, .55, 1))
            uv.append((.5+.45*r*x, .5+.45*r*z))
        if ring not in (0, 4) and j:
            k = len(positions)-1
            indices.extend([k-n-2, k-1, k, k-n-2, k, k-n-1])
for j in range(1, n-1):
    base = 6*(n+1)
    indices.extend([base, base+j+1, base+j])
attributes = dict(POSITION=add(positions, "3f", "VEC3", 5126), NORMAL=add(normals, "3f", "VEC3", 5126),
                  COLOR_0=add(colors, "4f", "VEC4", 5126), TEXCOORD_0=add(uv, "2f", "VEC2", 5126))
index = add([(i,) for i in indices], "H", "SCALAR", 5123)
doc = dict(asset={"version": "2.0"}, scene=0, scenes=[dict(nodes=[0])], nodes=[dict(mesh=0, name="Stump")],
           meshes=[dict(primitives=[dict(attributes=attributes, indices=index, material=0)])],
           materials=[dict(name="ew_" + FINISH)], buffers=[dict(byteLength=len(data))],
           accessors=accessors, bufferViews=views)
write = runpy.run_path(str(Path(__file__).with_name("model-textures.py")))["write_glb"]
out.parent.mkdir(exist_ok=True, parents=True)
out.write_bytes(write(doc, bytes(data)))
print(out, len(indices)//3, "triangles")
