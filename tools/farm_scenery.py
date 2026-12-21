"""Assemble the farmyard and village scenery in staging. Y up, unit tile, +Z front."""
import argparse
from math import cos, sin, tau
from pathlib import Path
from random import Random

import numpy as np

from rural_vehicles import beam, dark, iron, oak, rope, turned
from scenery_parts import Part, glb, models, unit, up, write_part

vec = np.array
leaf = vec([.105, .256, .029])
straw = vec([.93, .57, .13])
bark = vec([.16, .075, .027])
soil = vec([.106, .052, .023])
red = vec([.82, .041, .009])


def radial(a):
    return vec([cos(a), 0., sin(a)])


class Plot(Part):
    """Primitives shared by planting beds, work yards and roofs."""
    def __init__(self, seed):
        super().__init__()
        self.rng = Random(seed)

    def box(self, x, y, z, w, h, d, colour):
        beam(self, (x-w/2, y+h/2, z), (x+w/2, y+h/2, z), d, h, colour)

    def face(self, points, colour):
        p = np.asarray(points)
        normal = unit(np.cross(p[1]-p[0], p[2]-p[0]))
        i = len(self.vertices)
        for v, uv in zip(p, [(0, 0), (.46, 0), (.46, .42), (0, .42)], strict=False):
            self.vertices.append((v, normal, uv, colour))
        self.faces.append((i, i+1, i+2))
        if len(p) == 4:
            self.faces.append((i, i+2, i+3))

    def tuft(self, centre, radii, colour, sides=6, rings=3, ragged=.1):
        """Rounded mass with shaded undersides and uneven rings."""
        start = len(self.vertices)
        phase = self.rng.random()*tau
        for j in range(rings+1):
            t = j*tau/(2*rings)
            for k in range(sides if 0 < j < rings else 1):
                n = radial(phase+(k+.24*j)*tau/sides)*sin(t)-up*cos(t)
                r = self.rng.uniform(1-ragged, 1+ragged)
                tint = colour*(.74+.28*n[1])*r
                self.vertices.append((centre+n*radii*r, unit(n/radii), (.24+.21*n[0], .24+.21*n[2]), tint))
        for k in range(sides):
            a, b = start+1+k, start+1+(k+1)%sides
            self.faces.append((start, a, b))
            for _ in range(rings-2):
                self.faces.extend([(a, a+sides, b), (b, a+sides, b+sides)])
                a, b = a+sides, b+sides
            self.faces.append((a, len(self.vertices)-1, b))

    def fence(self, a, b, h=.25, count=5, weave=False):
        a, b = vec(a), vec(b)
        along = (b-a)/count
        across = unit(np.cross(up, along))
        for i in range(count+1):
            foot = a+i*along
            self.stem(foot, foot+up*(h+self.rng.uniform(.01, .058)), .023, bark, 5, cap=True)
        for j in range(5 if weave else 2):
            u = a + up*h*((j+1)/5 if weave else .42+.5*j)
            for i in range(count if weave else 1):
                if weave:
                    delta = across*(.021*(-1)**(j+i))
                    self.stem(u+i*along+delta, u+(i+1)*along-delta, .022, oak*(.9+.15*j), 3)
                else:
                    beam(self, u, u+b-a, .035, .043, oak)


def fruit_tree(plot, x, z, scale, blossom=False):
    tree = Plot(plot.rng.random())
    rng = tree.rng
    fork = vec([-.06, .48, .016])
    tree.stem((0, 0, 0), fork, .104, bark, 8, .065)
    for i in range(5):
        d = radial(tau*i/5)
        tree.stem((0, .16, 0), d*.23+up*.02, .07, bark, 5, .012)
    grouped = scale < .9
    for i in range(8 if grouped else 9):
        d = radial(i*2.4)
        height = rng.uniform(.73, .86)+i*.064
        tip = d*(.435 if i < 6 else .19)+up*height
        elbow = fork*.54+tip*.46-up*.071
        tree.stem(fork, elbow, .05, bark, 6, .036)
        tree.stem(elbow, tip, .038, bark, 5, .018)
        crown = vec([.65, .235, .299]) if blossom else leaf
        tree.tuft(tip, [.33, .29, .32], crown*rng.uniform(.63, 1.18), 8, 4, .24)
        for j in range(6):
            angle = tau*j/6
            spray = tip+radial(angle)*.245+up*rng.uniform(-.13, .22)
            tint = vec([1., .49, .56])*rng.uniform(.61, 1.31) if blossom else leaf*rng.uniform(.7, 1.42)
            tree.tuft(spray, [.171, .132, .179], tint, 5 if grouped else 6, 3, .31)
            if blossom:
                for k in range(2):
                    tree.tuft(spray+radial(k*2.1)*.111+up*.095, [.071, .052, .071],
                              vec([1., .735, .75]), 5, 2, .22)
            if not blossom and j % 3:
                pos = tip+radial(angle)*.339+up*rng.uniform(-.115, .085)
                tree.tuft(pos, [.055, .061, .055], red*rng.uniform(.74, 1.34), 5, 2 if grouped else 3)
    if not blossom:
        beam(tree, (.48, 0, .08), (.36, .76, .01), .036, .036, oak)
        for i in range(6):
            tree.tuft(radial(i)*rng.uniform(.3, .62)+up*.069, [.045]*3, red, 5, 2)
    plot.add(tree, vec([x, 0, z]), scale, rng.uniform(-.56, .56))


def orchard(p):
    for x, z, s in ((-.62, -.16, .76), (.54, -.18, .83), (-.03, .37, .57)):
        fruit_tree(p, x, z, s)
    p.fence((-.98, 0, .72), (.81, 0, .72), .21)


def garden(p):
    for z in (-.77, .77):
        p.fence((-.77, 0, z), (.77, 0, z), .225, 7, True)
    for x in (-.77, .77):
        p.fence((x, 0, -.77), (x, 0, .77), .225, 7, True)
    for col, x in enumerate((-.49, 0, .49)):
        p.box(x, 0, 0, .375, .107, 1.39, soil)
        for s in (-1, 1):
            p.box(x+s*.19, 0, 0, .023, .128, 1.4, oak)
        for i in range(6):
            z = (i-2.5)*.229
            if col == 0:
                p.tuft((x, .205, z), [.134, .111, .123], vec([.33, .59, .08]), 6, 3)
                for k in range(6):
                    d = radial(k*tau/6)
                    p.tuft((x+d[0]*.1, .17, z+d[2]*.1), [.075, .076, .075], leaf, 5, 2)
            elif col == 1:
                for s in (-1, 1):
                    p.stem((x+s*.165, 0, z), (x-s*.025, .742, z), .012, oak, 5)
                    for j in range(4):
                        p.tuft((x+s*(.11-j*.03), .2+j*.125, z), [.082, .1, .086],
                               leaf*p.rng.uniform(.55, 1.25), 5, 2)
            else:
                for s in (-1, 1):
                    p.tuft((x+s*.084, .226, z), [.105, .135, .12], leaf*.7, 6, 3)
                    for j in range(2):
                        p.tuft((x+s*.134, .255+j*.043, z-.045+.09*j), [.037]*3, red, 5, 2)
    beam(p, (0, .697, -.7), (0, .697, .7), .035, .035, bark)
    turned(p, (0, .656, 0), up, [(0, .059), (.041, .064), (.084, .054)], rope, 24, True)


def stook(p, x, z, scale):
    for j in range(9):
        d = radial(tau*j/9)
        a = vec([x, 0, z])+d*.223*scale
        b = vec([x, .475*scale, z])+d*.07*scale
        tint = straw*p.rng.uniform(.63, 1.03)
        p.stem(a, b, .077*scale, tint, 6, .027*scale)
        p.stem(b, b+(.15*up+.047*d)*scale, .037*scale, tint, 6, .052*scale, True)
    tied = vec([x, .422*scale, z])
    turned(p, tied, up, [(0, .127*scale), (.047*scale, .127*scale)], dark, 20)
    p.tuft(tied+up*.149*scale, vec([.093, .115, .093])*scale, straw, 8, 4)


def wheat(p, cut):
    rng = p.rng
    p.box(0, 0, 0, 2.45, .076, 1.45, soil*1.52)
    for i in range(12):
        x = (i-5.5)*.198
        p.box(x, .065, 0, .184, .032, 1.4, bark)
        for j in range(9):
            z = (j-4)*.154
            tall = not cut or j <= (i%4)//3
            h = rng.uniform(.33, .46) if tall else rng.uniform(.098, .137)
            tint = straw*rng.uniform(.75, 1.13)
            p.tuft((x, h*.49, z), [.129, h*.56, .109], tint*.74, 5, 3, .17)
            for k in range(5 if tall else 3):
                a = vec([x+rng.uniform(-.085, .085), .088, z+rng.uniform(-.067, .067)])
                b = a+vec([rng.uniform(-.035, .069), h+rng.uniform(-.054, .081), .015])
                for d in (vec([.016, 0, 0]), vec([0, 0, .014])):
                    p.face([a-d, b-.27*d, b+.27*d, a+d], tint)
                if tall:
                    ear = vec([.028, .05, .02])
                    for d in (vec([.016, 0, 0]), vec([0, 0, .016])):
                        p.face([b-up*.055, b-d, b+ear, b+d], tint*1.29)
    if cut:
        for i in range(4):
            stook(p, -.92+i*.59, .03+(-1)**i*.26, .8)


def sunflowers(p):
    rng = p.rng
    for i in range(11):
        x, z = (i-5)*.143, (-1)**i*.155
        h = rng.uniform(.61, .8)-z*.49
        base = vec([x, 0, z])
        head = vec([x+.028, h, z+.04])
        p.stem(base, head, .017, leaf, 6, .012)
        for j in range(6):
            d = radial(i+j*2.4)
            r = np.cross(d, up)
            a = base+(head-base)*(.25+.091*j)
            b = a+.098*d+up*.045
            p.face([a, b+.056*r, a+d*.18-up*.015, b-.056*r], leaf*(.6+j*.11))
        yaw = rng.uniform(-.53, .53)
        n = unit(vec([sin(yaw), .76, cos(yaw)]))
        u = unit(np.cross(up, n))
        v = np.cross(n, u)
        for j in range(14):
            angle = j*tau/14
            d = cos(angle)*u+sin(angle)*v
            r = np.cross(n, d)
            a, b = head+.045*d, head+.081*d
            p.face([a, b-.023*r, head+d*rng.uniform(.113, .134)-.013*n, b+.023*r],
                   vec([1., rng.uniform(.505, .85), .014]))
        turned(p, head, n, [(-.019, .064), (.016, .061)], vec([.126, .052, .009]), 12, True)


def plough(p):
    beam(p, (-.79, .182, 0), (.395, .26, 0), .094, .117, oak)
    for s in (-1, 1):
        beam(p, (.21, .078, 0), (.709, .58, .204*s), .065, .065, bark)
        beam(p, (.664, .536, .19*s), (.836, .595, .244*s), .052, .052, oak)
        beam(p, (-.69, .08, .257*s), (-.69, .198, 0), .077, .081, dark)
        p.face([(-.046, .01, 0), (.375, .04, s*.24), (.44, .298, s*.168), (.003, .129, 0)], iron*2)
    beam(p, (.54, .41, -.15), (.54, .41, .15), .052, .052, oak)
    for x in (-.64, -.476, .215, .312):
        p.box(x, .123+(x+.79)*.066, 0, .042, .14, .114, iron)
    p.stem((-.235, .26, 0), (-.135, 0, 0), .036, iron, 7, .014)
    p.stem((-.7, .118, -.36), (-.7, .118, .36), .041, oak, 8, cap=True)
    for z in (-.31, .31):
        hub = vec([-.7, .133, z])
        axis = vec([0., 0., 1.])
        turned(p, hub, axis, [(-.035, .122), (-.03, .132), (.03, .132), (.035, .122)], dark, 24, True)
        turned(p, hub, axis, [(-.04, .053), (.04, .053)], iron, 12, True)


def harrow(p):
    for j in range(4):
        z = (j-1.5)*.208
        p.box(0, .104, z, 1.44, .089, .073, oak)
        for i in range(7):
            x = (i-3)*.214
            p.stem((x, .156, z), (x-.025, .34, z), .029, iron, 5, .008, True)
    for x in (-.544, 0, .544):
        p.box(x, .005, 0, .081, .112, .745, dark)
    for s in (-1, 1):
        beam(p, (-.58, .19, s*.31), (.58, .19, -s*.31), .037, .025, bark)
        p.stem((.69, .165, s*.31), (.85, .082, 0), .02, rope)


def tools(p):
    for x in (-.62, .62):
        for z in (-.29, .29):
            beam(p, (x, 0, z), (x, .562, 0), .071, .06, dark)
    p.box(0, .5, 0, 1.52, .083, .07, oak)
    for i in range(6):
        x = (i-2.5)*.21
        p.stem((x, .039, .196), (x+.062, .686, .02), .022, oak, 6)
        for k in range(-1, 2):
            p.stem((x+.05, .612, .04), (x+.066*k+.068, .725, 0), .014, bark, 5)
            p.stem((x+.066*k+.068, .725, 0), (x+.066*k+.058, .845, -.073), .014, dark, 5, .004)
    stook(p, -.395, -.153, .67)


def sheaves(p):
    for i in (-1, 0, 1):
        stook(p, i*.51, (-1)**i*.079, .97-.12*abs(i))


FARMS = {
    "apple_tree": (lambda p: fruit_tree(p, 0, 0, .95), 6000),
    "cherry_tree": (lambda p: fruit_tree(p, 0, 0, .95, True), 6000),
    "orchard": (orchard, 10000),
    "kitchen_garden": (garden, 6000),
    "wheat": (lambda p: wheat(p, False), 10000),
    "stubble": (lambda p: wheat(p, True), 10000),
    "sunflowers": (sunflowers, 3000),
    "plough": (plough, 3000),
    "harrow": (harrow, 3000),
    "hay_tools": (tools, 3000),
    "stooks": (sheaves, 3000),
}


def export(p, folder, name, cap):
    # The grain atlas is neutral. Tint locally and share the existing full/light textures.
    doc, _ = glb["read_glb"]((models/"rural_timber_wagon.glb").read_bytes())
    doc["materials"][0]["name"] = "Fieldwork"
    write_part(p, folder, name, cap, "Eternal Wars cultivated scenery", doc)


def assemble(folder):
    folder.mkdir(exist_ok=True, parents=True)
    for kind, (draw, cap) in FARMS.items():
        name = "farm_"+kind
        p = Plot(name)
        draw(p)
        export(p, folder, name, cap)


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("folder", type=Path)
    assemble(parser.parse_args().folder)
