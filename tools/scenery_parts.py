"""Local parts for single-surface adventure scenery, joined before Godot import."""
from math import cos, sin, tau
from pathlib import Path
import runpy

import numpy as np

glb = runpy.run_path(str(Path(__file__).with_name("model-textures.py")))
models = Path(__file__).resolve().parents[1] / "src/Godot/EternalWars.Godot.Assets/models/nature"
up = np.array([0., 1., 0.])


def unit(v):
    return v / np.linalg.norm(v)


class Part:
    """A local mesh. Instances are joined before import, with one material and one origin."""
    def __init__(self):
        self.vertices, self.faces = [], []

    def add(self, other, offset, scale=1, turn=0):
        c, s = cos(turn), sin(turn)
        rotate = np.array([[c, 0, s], [0, 1, 0], [-s, 0, c]])
        self.faces.extend(np.array(other.faces) + len(self.vertices))
        for p, n, uv, color in other.vertices:
            self.vertices.append((offset + rotate @ p * scale, rotate @ n, uv, color))

    def band(self, a, b, directions, color, tex_scale=1):
        # Double-sided ribbons leave clear air between strands. Alternate the weft over and under.
        for j, (p, q, n) in enumerate(zip(a, b, directions)):
            i = len(self.vertices)
            u = tex_scale*j/(len(a)-1)
            self.vertices.extend([(p, n, (u, 0), color*.72), (q, n, (u, .06), color)])
            if j:
                self.faces.extend([(i-2, i-1, i), (i, i-1, i+1)])

    def stem(self, a, b, r, color, sides=6, tip=None, cap=False):
        a, b = np.array(a), np.array(b)
        axis = unit(b-a)
        x = unit(np.cross(axis, up if abs(axis[1]) < .97 else [0, 0, 1]))
        z = np.cross(x, axis)
        normals = [cos(t)*x+sin(t)*z for t in np.linspace(0, tau, sides+1)]
        lower = [a+r*n for n in normals]
        upper = [b+(r if tip is None else tip)*n for n in normals]
        self.band(lower, upper, normals, color)
        if cap:
            for j, point in enumerate(upper[:-1]):
                i = len(self.vertices)
                self.vertices.append((point, axis, (cos(j*tau/sides), sin(j*tau/sides)), color*1.35))
                if j >= 2:
                    self.faces.append((i-j, i, i-1))

    def hoop(self, centre, radius, thickness, color, segments=20, sides=3):
        directions = [np.array([cos(t), 0, sin(t)]) for t in np.linspace(0, tau, segments+1)]
        for j in range(sides):
            a, b = (j-.25)*tau/sides, (j+.75)*tau/sides
            def arc(angle):
                return [centre + d*(radius+thickness*cos(angle)) + up*thickness*sin(angle) for d in directions]
            normals = [cos((a+b)/2)*d+sin((a+b)/2)*up for d in directions]
            # Profile runs across the strip. Its winding faces away from the tube's axis.
            self.band(arc(a), arc(b), normals, color*(.8+.28*sin((a+b)/2)), 1.15)


def weather_wood(part, splash=0):
    """Bake shelter and runoff into a timber assembly without changing its material."""
    from landscape_finish import sky_access
    points, normals, uv, colors = map(np.array, zip(*part.vertices))
    x, y, z = points.T
    high = np.clip(y*3, 0, 1)
    sky = sky_access(points, part.faces)
    stain = np.sin(9*x+12*z+.7*np.sin(y*4))*.069+.043*np.cos(23*x-14*y+8*z)
    value = (colors @ [.213, .715, .072])[:, None]
    colors = .69*colors+.31*value
    colors *= (.82+.16*high+stain)[:, None]*(.62+.38*sky[:, None])
    if splash:
        # A ragged high-water mark with a thin fringe of moss above the dark band.
        wet = np.clip((splash*(1+stain)-y)*6/splash+.5, 0, 1)
        colors *= 1-wet[:, None]*[.56, .42, .29]
        colors += (wet*(1-wet))[:, None]*[.064, .097, .019]
    part.vertices = list(zip(points, normals, uv, colors))


def export(part, folder, name, cap, generator, reference=None):
    # Reuse the owner's maps and the original local fit. No new texture paths.
    path = models / f"{name}.glb"
    doc, _ = glb["read_glb"](path.read_bytes())
    primitive = doc["meshes"][0]["primitives"][0]
    original = doc["accessors"][primitive["attributes"]["POSITION"]]
    fitted = generator in ("Eternal Wars rural equipment", "Eternal Wars fishing equipment")
    if fitted:
        from weathered_props import FIT, finish
        # A previous fit can differ by one float ULP. Never feed this back into a new build.
        original = {key: list(map(float, FIT[name][key].split())) for key in ('min','max')}
    write_part(part, folder, name, cap, generator, doc, original, reference)
    if fitted:
        output = folder / path.name
        output.write_bytes(finish(name, output.read_bytes(), alternate=reference is not None))


def write_part(part, folder, name, cap, generator, doc, original=None, reference=None):
    """Write one batchable mesh. New parts are authored at their actual fitted size."""
    points, normals, uv, colors = [np.array(a) for a in zip(*part.vertices)]
    indices = np.array(part.faces)
    if len(indices) > cap or len(points) > 65535:
        raise ValueError(f"{name} exceeds authoring budget")
    if original is not None:
        lo, hi = np.array(original["min"]), np.array(original["max"])
        # Cargo changes must not stretch the wheels or shift the chassis pivot.
        fit = points if reference is None else np.array([v[0] for v in reference.vertices])
        scale = (hi-lo)/(fit.max(0)-fit.min(0))
        points = lo+(points-fit.min(0))*scale
        normals /= scale
    normals /= np.linalg.norm(normals, axis=1, keepdims=True)
    doc["accessors"], doc["bufferViews"] = [], []
    binary = bytearray()

    def add(data, kind, component=5126):
        binary.extend(bytes(-len(binary)%4))
        index = len(doc["accessors"])
        blob = np.asarray(data, dtype="<f4" if component == 5126 else "<u2").tobytes()
        doc["bufferViews"].append(dict(buffer=0, byteOffset=len(binary), byteLength=len(blob)))
        doc["accessors"].append(dict(bufferView=index, componentType=component, type=kind, count=len(data)))
        binary.extend(blob)
        return index

    attrs = dict(POSITION=add(points, "VEC3"), NORMAL=add(normals, "VEC3"), TEXCOORD_0=add(uv, "VEC2"),
                 COLOR_0=add(np.clip(colors, 0, 1), "VEC3"))
    if original is None or reference is not None:
        lo, hi = points.min(0).astype("<f4"), points.max(0).astype("<f4")
    doc["accessors"][0].update(min=lo.tolist(), max=hi.tolist())
    doc["meshes"] = [dict(primitives=[dict(attributes=attrs, indices=add(indices.flatten(), "SCALAR", 5123), material=0)])]
    doc["nodes"] = [dict(mesh=0, name=name)]
    doc["scenes"] = [dict(nodes=[0])]
    doc["scene"] = 0
    doc["asset"] = dict(version="2.0", generator=generator)
    doc["buffers"] = [dict(byteLength=len(binary))]
    (folder/(name+".glb")).write_bytes(glb["write_glb"](doc, bytes(binary)))
    print(name, len(indices), "triangles")
