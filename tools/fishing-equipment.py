"""Build the shore equipment in staging. See docs/papers/asset-reuse-production.md."""
import argparse
from math import cos, sin, tau
from pathlib import Path
import runpy

import numpy as np

glb = runpy.run_path(str(Path(__file__).with_name("model-textures.py")))
models = Path(__file__).resolve().parents[1] / "src/Godot/EternalWars.Godot.Assets/models/nature"
wicker = np.array([.42, .214, .078])
twig = np.array([.203, .094, .033])
rope = np.array([.70, .52, .31])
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


def basket(swamp):
    """Reusable lobster shell or round-shouldered willow trap with an open, recessed funnel."""
    part = Part()
    segments = 20
    height = .85 if swamp else 1.28
    def radius(f):
        return .54-.31*f+.16*sin(f*2.88) if swamp else .71-.208*f
    def radial(t):
        return np.array([cos(t), 0, sin(t)])
    for i in range(segments):
        angle = tau*i/segments
        def rail(delta):
            return [radial(angle+delta)*(radius(f)+.006)+up*height*f for f in (0, .34, .68, 1)]
        part.band(rail(.038), rail(-.038), [radial(angle)]*4, twig*.84, .6)
    rows = 13 if swamp else 10
    for j in range(1, rows+1):
        f = j/(rows+1)
        slope = (radius(f-.025)-radius(f+.025))/.05/height
        ring = [radial(i*tau/segments) for i in range(segments+1)]
        def edge(v):
            return [d*(radius(f+v/height)+.014*(-1)**(j+i))+up*(height*f+v) for i,d in enumerate(ring)]
        part.band(edge(-.022), edge(.022), [unit(d+up*slope) for d in ring], wicker*(.58+.04*(j%4)+.50*f), 1.28)
    part.hoop(up*.035, radius(0), .043, twig*.56)
    part.hoop(up*height, radius(1), .048, twig*.64, sides=4)
    for j in range(1, 5):
        part.hoop(up*(height-.029*j), radius(1)*(1-.13*j), .024, wicker*(1.32-.22*j), 14)
    for i in range(10):
        d = radial(tau*i/10)
        part.stem(d*radius(1)+up*height, d*radius(1)*.44+up*(height-.154), .013, twig, 3)
    part.hoop(up*(height-.165), radius(1)*.44, .025, twig, 12)
    return part


def rushes():
    p = Part()
    for i in range(10):
        a = i*tau/10
        d = np.array([cos(a), 0, sin(a)])
        spread = np.cross(d, up)*.053
        blade = [up*.02, up*.53+d*.14, up*(.41+.22*sin(3*a))+d*(.43+.08*cos(4*a))]
        p.band([blade[0]-spread*.24, blade[1]-spread, blade[2]],
               [blade[0]+spread*.24, blade[1]+spread, blade[2]+spread*.01], [up]*3,
               np.array([.16, .205, .037])*(.73+sin(a)*.35))
    for i in range(3):
        tip = np.array([.19*cos(2*i), .91-.11*i, .19*sin(2*i)])
        p.stem(tip*.38, tip, .009, np.array([.12, .17, .03]), 4)
        p.stem(tip, tip+up*.145, .036, twig, 6, .024, True)
    return p


def creels(swamp):
    group = Part()
    shell = basket(swamp)
    if swamp:
        group.add(shell, (-.28, 0, .151))
        group.add(shell, (.39, 0, -.226), .76, .27)
        group.add(rushes(), (-.67, 0, -.46))
        group.stem((.856, 0, .268), (.91, .94, .277), .079, twig, 9, .063, True)
        tether = [np.array([-.235+1.15*t, .835+.06*t-.865*t*(1-t), .339]) for t in np.linspace(0, 1, 9)]
        for a,b in zip(tether, tether[1:]):
            group.stem(a, b, .021, rope, 4)
    else:
        group.add(shell, (-.54, 0, .055))
        group.add(shell, (.652, 0, -.264), .816, .18)
        for i in range(5):
            group.hoop((.56, .046+i*.061, .546), .232-.003*i, .032, rope*(.58+.085*i), 14)
        group.stem((.84, .096, .294), (1.24, .117, .237), .096, wicker*.63, 8, .119, True)
    return group


def drift_log(seed):
    """Battered timber with unequal broken ends and a short snapped limb."""
    p = Part()
    rng = np.random.default_rng(seed)
    bark = np.array([.313, .229, .147])*(.72+.2*seed)
    rays = [np.array([0, cos(t), sin(t)]) for t in np.arange(14)*tau/14]
    rings = []
    for j in range(10):
        x = -.5+j/9
        ring = []
        for i, d in enumerate(rays):
            cut = rng.uniform(-.045, .04) if j in (0, 9) else 0
            centre = np.array([x+cut, .141+.082*(.25-x*x), .016*sin(7*x)])
            r = (.122-.035*x)*rng.uniform(.91, 1.09)
            ring.append(centre+r*d)
        rings.append(ring)
    for i, d in enumerate(rays):
        left = [ring[i] for ring in rings]
        right = [ring[(i+1)%len(rays)] for ring in rings]
        p.band(left, right, [d]*len(left), bark*rng.uniform(.68, 1.17), .85)
        for sign, k in [(-1, 0), (1, -1)]:
            if (i+seed)%5 == 1 and (seed+sign)%3:
                p.stem(left[k], left[k]+np.array([sign*rng.uniform(.018, .095), .018, -.009]),
                       .041, bark*1.41, 5, .009)
    for sign, k in [(-1, 0), (1, -1)]:
        centre = np.mean(rings[k], axis=0)
        for i, q in enumerate(rings[k]):
            start = len(p.vertices)
            for v in [centre, q, rings[k][i-1]]:
                p.vertices.append((v, np.array([sign, 0, 0]), v[1:]*3, bark*1.39))
            p.faces.append((start, start+1, start+2) if sign < 0 else (start, start+2, start+1))
    p.stem((.174, .23, .046), (.23, .43, .154), .049, bark, 7, .027, True)
    return p


def driftwood():
    group = Part()
    for i, (origin, angle, scale) in enumerate([
            ((.05, 0, .35), -.13, 1.12), ((.12, .035, -.35), .46, 1.01),
            ((-.19, .24, .04), -.52, .97), ((-.04, .35, .05), -1.32, .63),
            ((-.10, .51, .09), .16, .86)]):
        p = drift_log(i%3)
        p.vertices = [(point*[3.63, 1.6, 1.6], unit(n/[3.63, 1.6, 1.6]), uv, c)
                      for point, n, uv, c in p.vertices]
        group.add(p, origin, scale, angle)
    group.add(rushes(), (-1.59, 0, -.38), .81)
    group.add(rushes(), (1.55, 0, .45), .52)
    rng = np.random.default_rng(42)
    for i in range(22):
        x, z = rng.uniform(-1.91, 1.91), rng.uniform(-1, 1)
        size = rng.uniform(.089, .303)
        group.stem((x, 0, z), (x+.016, size, z), size*1.1, np.array([.15, .16, .17]), 7, size*.64, True)
    return group


def export(part, folder, name, cap):
    # Reuse the owner's maps and the original local fit. No new texture paths.
    path = models / f"obstacle_{name}.glb"
    doc, _ = glb["read_glb"](path.read_bytes())
    primitive = doc["meshes"][0]["primitives"][0]
    original = doc["accessors"][primitive["attributes"]["POSITION"]]
    points, normals, uv, colors = [np.array(a) for a in zip(*part.vertices)]
    indices = np.array(part.faces)
    if len(indices) > cap or len(points) > 65535:
        raise ValueError(f"{name} exceeds authoring budget")
    lo, hi = np.array(original["min"]), np.array(original["max"])
    scale = (hi-lo)/(points.max(0)-points.min(0))
    points = lo+(points-points.min(0))*scale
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
    doc["accessors"][0].update(min=lo.tolist(), max=hi.tolist())
    doc["meshes"] = [dict(primitives=[dict(attributes=attrs, indices=add(indices.flatten(), "SCALAR", 5123), material=0)])]
    doc["nodes"] = [dict(mesh=0, name=path.stem)]
    doc["scenes"] = [dict(nodes=[0])]
    doc["scene"] = 0
    doc["asset"] = dict(version="2.0", generator="Eternal Wars fishing equipment")
    doc["buffers"] = [dict(byteLength=len(binary))]
    (folder/path.name).write_bytes(glb["write_glb"](doc, bytes(binary)))
    print(name, len(indices), "triangles")


def assemble(folder):
    if folder.resolve() == models.resolve():
        raise ValueError("Stage equipment outside the source library before rebuilding the LOD pairs")
    folder.mkdir(exist_ok=True, parents=True)
    export(creels(False), folder, "lobster_creels", 3000)
    export(creels(True), folder, "willow_creels", 3000)
    export(driftwood(), folder, "log_jam", 6000)


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("folder", type=Path)
    assemble(parser.parse_args().folder)
