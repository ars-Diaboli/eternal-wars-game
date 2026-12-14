"""Generate the original Eternal Wars ground scatter in a staging folder.

Python 3.10+ and NumPy. Run python tools/ground-scatter.py .shots/quality48.
Local coordinates are metres, Y up. One material per model, no texture variants.
The first 24 are drop-in replacements. The other six use the accompanying CSV.
"""
import argparse
import json
from math import cos, sin, tau
from pathlib import Path
import random
import struct
import numpy as np


# Length and relief in mm. Profile controls erosion, thickness and edge wear.
PIECES = {
    "beach_driftwood": (260, 39, "wood", "9c8163 c6ad87 77604a"),
    "beach_shells": (206, 22, "shell", "ebc8a9 f4e7cf d59a77"),
    "beach_shingle": (216, 31, "round", "907d6c 686c6c b3a487"),
    "bones": (232, 50, "bone", "dccfb3 f7e9ca c5ab80"),
    "cursed-lands_ash": (226, 30, "ember", "655f65 533e43 352f36"),
    "dirt_clods": (236, 59, "earth", "805237 603d29 976744"),
    "dirt_molehill": (220, 75, "hill", "70422c 845136 532f20"),
    "highlands_slab": (280, 54, "plate", "857e69 79766c a09882"),
    "ice_hoarfrost": (184, 42, "frost", "b3d5db f7ffff 91b5ca"),
    "ice_shards": (242, 124, "spire", "609db8 a2d5df 85bdcc"),
    "ice_snow-dust": (248, 20, "drift", "bed7e1 e9f6fc d7e9f1"),
    "lava_cinders": (208, 42, "ember", "322d2c 4f4443 62423a"),
    "lava_obsidian": (232, 48, "glass", "362f3e 22212c 3c3a49"),
    "lava_slag": (216, 57, "scoria", "5e4034 413330 402829"),
    "pebbles": (222, 45, "round", "aca89c 8c877f c2bbae"),
    "rocky-ground_grit": (200, 25, "shale", "9c8b7b 70665f 68625c"),
    "rough_gravel": (222, 20, "shale", "947a60 ae9674 725c51"),
    "rough_stones": (230, 95, "block", "846e57 b6a080 6b6259"),
    "sand_shells": (188, 32, "shell", "f7e3bb d6ad83 e5bc8d"),
    "shallow-water_stone": (250, 133, "round", "63604f 666357 77786b"),
    "snow_crust": (218, 39, "plate", "c4d6e0 f2f7fb e2eef6"),
    "subterranean_silt": (184, 26, "flow", "69777a 465154 768888"),
    "wasteland_charred": (174, 149, "stump", "2e2722 504338 413c38"),
    "wasteland_salt": (224, 25, "frost", "eee0c7 d1c2ac f4ead3"),
    "field_flint": (241, 53, "glass", "69655f 857769 a89a85"),
    "moss_cobbles": (258, 64, "moss", "888774 726f5e 928776"),
    "chalk_chips": (190, 32, "shale", "e0cba9 d5c6ad b8a789"),
    "anthracite": (223, 65, "glass", "292832 373942 24242a"),
    "pit_spoil": (267, 41, "shale", "493c33 322e2f 645347"),
    "split_coal": (248, 79, "block", "25242b 31333b 434248"),
}

GROUNDS = {
    "field_flint": "grass; dirt; highlands",
    "moss_cobbles": "grass; forest-floor; swamp",
    "chalk_chips": "grass; rough; highlands",
    "anthracite": "coal-mine; subterranean",
    "pit_spoil": "coal-mine; wasteland",
    "split_coal": "coal-mine; lava; subterranean",
}


def rgb(code):
    return (np.frombuffer(bytes.fromhex(code), dtype=np.uint8) / 255.0) ** 2.2


def unit(v):
    return v / np.maximum(1e-14, np.linalg.norm(v, axis=-1, keepdims=True))


class Scatter:
    def __init__(self, name):
        self.name = name
        self.length, self.height, self.style, palette = PIECES[name]
        self.palette = [rgb(c) for c in palette.split()]
        self.rng = random.Random(name)
        self.u = self.rng.uniform
        self.points, self.colours, self.faces = [], [], []

    def ring(self, samples, last=None):
        ring = []
        for pos, col in samples:
            ring.append(len(self.points))
            self.points.append(pos)
            self.colours.append(col)
        if last:
            for i, v in enumerate(last):
                self.faces.extend([(last[i-1], ring[i-1], v), (v, ring[i-1], ring[i])])
        return ring

    def lid(self, ring):
        for i in range(2, len(ring)):
            self.faces.append((ring[0], ring[i], ring[i-1]))

    def rock(self, x, z, w, d, h, style, small=False):
        # Cut each stone from a distorted radial outline, then bevel the upper lip.
        rnd = self.u
        colour = self.rng.choice(self.palette) * rnd(.76, 1.15)
        soft = style in ("round", "moss", "drift", "hill", "flow", "earth")
        crystal = style in ("frost", "spire")
        n = 5 if small else (10 if soft else self.rng.randint(6, 8))
        profile = [(0, .8), (.62, 1), (.96, .55)]
        if not small:
            if soft:
                profile = [(0, .77), (.29, 1), (.63, .93), (.87, .65), (1, .34)]
            elif crystal:
                profile = [(0, .96), (.8, 1), (1, .21 if style == "spire" else .62)]
            else:
                profile = [(0, .89), (.62, 1), (.91, .92), (1, .68)]
        yaw = rnd(-.65, .65) if style in ("plate", "shale", "block") else rnd(0, tau)
        lean = rnd(-.27, .27) if crystal else rnd(-.18, .18)
        slope = rnd(-.17, .17)
        outline = []
        for i in range(n):
            angle = tau * (i + rnd(-.16, .16)) / n
            radius = rnd(.87, 1.14) if not crystal else 1
            if style == "block":
                radius /= max(abs(cos(angle)), abs(sin(angle)))
            outline.append((cos(angle)*radius, sin(angle)*radius))
        ring = None
        for y, r in profile:
            samples = []
            for a, b in outline:
                radius = r * (1 if crystal else rnd(.94, 1.06))
                px, pz = a*w*radius, b*d*radius
                pos = (x + px*cos(yaw) - pz*sin(yaw) + y*h*lean,
                       y*h*(1 + slope*a + rnd(-.07, .07)),
                       z + pz*cos(yaw) + px*sin(yaw))
                c = colour * (.29 + .83*y) * rnd(.82, 1.18)
                if style == "moss" and y > .6 and a + b > rnd(-1, .7):
                    c = rgb("77813f") * rnd(.47, 1.18)
                if crystal and y == 1:
                    c = .35*c + .65*rgb("fcf6dc" if "salt" in self.name else "efffff")
                if style == "ember" and y < .9 and rnd(0, 1) < .24:
                    c = rgb("ff651a") * rnd(.3, 1)
                if style == "scoria" and y > .6 and rnd(0, 1) < .3:
                    c *= .3
                samples.append((pos, c))
            ring = self.ring(samples, ring)
            if not y:
                self.lid(ring[::-1])
        self.lid(ring)

    def shell(self, x, z, size, angle):
        # Fluted scallop, with darker growth lines and a pale toothed margin.
        base = self.rng.choice(self.palette)
        prev = None
        for r in (.08, .3, .56, .73, .78, .93, 1):
            arc = []
            for i in range(23):
                a = (i - 11) * .096
                u, v = size*r*cos(a), size*r*sin(a)
                y = size * (.035 + (.28-.11*a*a)*sin(3.13*r) + .05*(i%2)*r)
                c = base * (.68 + .27*(i%2)) * (1.45 if r == 1 else .74 if r == .73 else 1.)
                arc.append(len(self.points))
                self.points.append((x + u*cos(angle) - v*sin(angle), y, z + u*sin(angle) + v*cos(angle)))
                self.colours.append(c)
            if prev:
                for i in range(1, len(arc)):
                    self.faces.extend([(prev[i-1], prev[i], arc[i]), (prev[i-1], arc[i], arc[i-1])])
            prev = arc

    def branch(self, start, end, radius, bone=False):
        axis = np.subtract(end, start)
        side = unit(np.cross(axis, [0, 0, 1]))
        normal = unit(np.cross(side, axis))
        n = 10
        grain = [self.rng.choice(self.palette) for _ in range(n)]
        ring = None
        radii = [.55, 1, .92, .48, .46, .5, .82, 1, .52] if bone else [.83, 1, .79, .88, .7, .74, .55]
        for j, width in enumerate(radii):
            t = j/(len(radii)-1)
            center = start + t*axis + sin(t*3.14)*radius*side*.5
            samples = []
            for i, c in enumerate(grain):
                a = tau*i/n + .19*t
                pos = center + radius*width*self.u(.89, 1.11)*(side*cos(a) + normal*sin(a))
                if not bone and t == 1:
                    pos += axis*self.u(-.12, .09)
                pos[1] = max(.001 * i, pos[1])
                samples.append((pos, c*self.u(.82, 1.17)))
            ring = self.ring(samples, ring)
            if not t:
                self.lid(ring[::-1])
        self.lid(ring)

    def compose(self):
        style, rnd = self.style, self.u
        if style == "shell":
            self.shell(-.68, -.3, .86, .34)
            self.shell(.72, .08, .57, 2.1)
            self.shell(-.25, .6, .39, 3.55)
        elif style == "wood":
            self.branch((-.94,.13,.25), (.82,.12,-.25), .134)
            self.branch((-.35,.13,.11), (-.03,.22,-.48), .073)
            self.branch((.24,.14,-.12), (.65,.15,.25), .062)
            self.branch((.45,.12,-.05), (.75,.21,-.5), .045)
        elif style == "bone":
            for i in range(3):
                self.branch((-.7+i*.22,.12,-.48+i*.34), (.54+i*.12,.12,-.13+i*.33), .115, True)
            self.branch((-.69,.11,.44), (.05,.39,-.42), .105, True)
        elif style == "stump":
            self.branch((0,.09,0), (.1,1.58,-.12), .28)
            for i in range(5):
                a = tau*i/5
                self.branch((0,.45,0), (.88*cos(a),.04,.88*sin(a)), .12)
            self.branch((0,.88,0), (-.44,1.3,0), .13)
        else:
            count = {"frost":23, "spire":10, "shale":13, "ember":12, "hill":1, "plate":4, "drift":5}.get(style, 6)
            for i in range(count):
                a = 2.4*i
                r = (i/count)**.52
                size = (1.12/count**.45)*(1-r*.57)
                x, z = cos(a)*r, sin(a)*r*.74
                if self.name == "split_coal":
                    z -= .38*x
                    x *= 1.28
                if self.name == "lava_obsidian":
                    z *= .45
                    size *= .82
                if style in ("drift", "flow"):
                    size *= 1.4
                    z *= .61
                if style == "hill":
                    size = .83
                h = .83 * size * rnd(.65, 1.2)
                if style in ("spire", "frost"):
                    h = (1-r*.6)*rnd(.65, 1.3)
                    size *= .55 if style == "spire" else .45
                if style == "drift":
                    x *= 1.65
                    z *= .62
                if style == "shale":
                    x += .35 * sin(z*4)
                    z *= .63
                if style == "moss":
                    z += .35 * cos(4*x)
                if style == "hill":
                    for j in range(12):
                        az = j*tau/12
                        self.rock(.75*cos(az), .73*sin(az), rnd(.11,.33), rnd(.1,.24), rnd(.12,.4), style, True)
                if style == "flow":
                    x = .9*sin(2.4*i)
                    z = .3*x + .17*i - .38
                    size *= .68
                self.rock(x, z, size, size*rnd(.49, .88), h, style)
        for i in range(11):
            a = rnd(0, tau)
            r = rnd(.68, 1.08)
            size = rnd(.04, .127)
            self.rock(cos(a)*r, sin(a)*r*.71, size, size*.67, size*.48, style, True)

    def save(self, path):
        p = np.array(self.points)
        p -= (p.min(axis=0) + p.max(axis=0)) / 2
        p[:, 1] -= p[:, 1].min()
        p *= self.length / 1000 / np.ptp(p[:, (0, 2)], axis=0).max()
        p[:, 1] *= self.height / 1000 / p[:, 1].max()
        idx = np.array(self.faces, dtype="<u2")
        a, b, c = p[idx].transpose((1, 0, 2))
        normal = np.cross(b-a, c-a)
        assert np.all(np.linalg.norm(normal, axis=-1) > 1e-12)
        smooth = np.zeros_like(p)
        for corner in idx.T:
            np.add.at(smooth, corner, unit(normal))
        # Mix the bevels' smooth normals with flat faces to keep glints on fractured edges.
        mix = .77 if self.style in ("round", "moss", "earth", "flow", "drift", "hill") else .23
        normals = unit(unit(smooth)[idx]*mix + unit(normal)[:, None, :]*(1-mix))
        vertices = p[idx].reshape(-1, 3).astype("<f4")
        colors = np.clip(np.array(self.colours)[idx].reshape(-1, 3)*255, 0, 255).round().astype("u1")
        colors = np.column_stack((colors, np.full(len(colors), 255, dtype="u1")))
        rough = {"glass":.28, "spire":.25, "frost":.47, "flow":.34, "shell":.46}.get(self.style, .82)
        material = dict(name="Ground scatter", doubleSided=self.style == "shell",
                        pbrMetallicRoughness={"roughnessFactor":rough, "metallicFactor":0})
        views, accessors, data = [], [], bytearray()
        for array, code, kind in [(vertices, 5126, "VEC3"), (normals.astype("<f4"), 5126, "VEC3"),
                                  (colors, 5121, "VEC4")]:
            accessors.append(dict(bufferView=len(views), componentType=code, count=len(vertices), type=kind))
            views.append(dict(buffer=0, byteOffset=len(data), byteLength=array.nbytes, target=34962))
            data.extend(array.tobytes())
        accessors[0].update(min=vertices.min(axis=0).tolist(), max=vertices.max(axis=0).tolist())
        accessors[2]["normalized"] = True
        primitive = dict(attributes={"POSITION":0, "NORMAL":1, "COLOR_0":2}, material=0)
        scene = dict(asset=dict(version="2.0", generator="Eternal Wars ground scatter"),
                     scene=0, scenes=[dict(nodes=[0])], nodes=[dict(name=path.stem, mesh=0)],
                     meshes=[dict(primitives=[primitive])], materials=[material], accessors=accessors,
                     bufferViews=views, buffers=[dict(byteLength=len(data))])
        doc = json.dumps(scene, separators=(",", ":")).encode()
        doc += b" " * (-len(doc) % 4)
        blob = struct.pack("<I4s", len(doc), b"JSON") + doc + struct.pack("<I4s", len(data), b"BIN\0") + data
        assert 200 <= len(idx) <= 2000, (self.name, len(idx))
        path.write_bytes(struct.pack("<4sII", b"glTF", 2, 12+len(blob)) + blob)
        print(path.name, len(idx), "triangles")


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("stage", type=Path)
    folder = parser.parse_args().stage
    folder.mkdir(exist_ok=True, parents=True)
    for name in PIECES:
        model = Scatter(name)
        model.compose()
        model.save(folder / f"clutter_{name}.glb")
    rows = [f"clutter_{name},clutter,,pebbles,{grounds},,10,,," for name, grounds in GROUNDS.items()]
    (folder/"rows.csv").write_text("\n".join(rows)+"\n", encoding="utf-8")


if __name__ == "__main__":
    main()
