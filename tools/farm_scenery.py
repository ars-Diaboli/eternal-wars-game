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


def blade(p, start, end, width, tint, droop=.15):
    """Fold a leaf along its midrib. Leave open sky between adjacent sprays."""
    axis = end-start
    across = unit(np.cross(axis, up))*width
    middle = start+.46*axis+up*(width*droop)
    for sign in (-1, 1):
        wing = middle+sign*across-up*.32*width
        p.face([start, wing, end, middle], tint*(1+.19*sign))


def fruit_tree(plot, x, z, scale, blossom=False):
    tree = Plot(plot.rng.random())
    rng = tree.rng
    grouped = scale < .9
    fork = vec([-.072, .391, .036])
    tree.stem((0, 0, 0), fork, .104, bark, 9, .063)
    for i in range(7):
        d = radial(tau*i/7)
        tree.stem(fork*.47, d*rng.uniform(.17, .289), .052, dark, 5, .012)
    for i in range(7 if grouped else 9):
        d = radial(i*2.4)
        section = rng.uniform(.38, .56) if i < 6 else .14
        tip = d*section+up*(rng.uniform(.644, .892)+i*.052)
        elbow = fork*.54+tip*.46-up*.091+radial(i)*.068
        tree.stem(fork, elbow, .048, bark, 6, .031)
        tree.stem(elbow, tip, .033, bark, 6, .009)
        for j in range(5 if grouped else 7):
            spur = radial(j*2.4+i)
            origin = tip-(tip-elbow)*rng.uniform(.0, .61)
            end = origin+spur*rng.uniform(.106, .236)+up*rng.uniform(.07, .261)
            tree.stem(origin, end, .014, bark, 4, .005)
            tone = leaf*rng.uniform(.39, 1.05)
            for k in range(8 if grouped or blossom else 10):
                branch = end+(origin-end)*(k%5)*.136
                direction = radial(k*2.4+j)+up*rng.uniform(-.62, .83)
                length = rng.uniform(.093, .179)
                # Elliptical blades with a rounded shoulder and a downturned point.
                width = np.cross(direction, up)*length*.328
                mid = branch+direction*length*.46+up*length*.126
                tint = tone*rng.uniform(.68, 1.53)
                for sign in (-1, 1):
                    a = branch+direction*length*.24+sign*width
                    b = branch+direction*length*.672+sign*width*.81
                    tree.face([branch, a, b, mid], tint*(1+.14*sign))
                    tree.face([mid, b, branch+direction*length-up*length*.134], tint)
            if blossom:
                for k in range(4):
                    pos = end+radial(k*2.4)*.068+up*rng.uniform(-.043, .075)
                    tree.tuft(pos, vec([.052, .037, .049]), vec([.841, .461, .432])*
                              rng.uniform(.54, 1.24), 4, 2, .38)
            elif (j+2*i)%3 == 0:
                pos = end+spur*.091-up*.056
                tree.stem(end, pos, .004, bark, 3)
                tree.tuft(pos, vec([.052, .056, .049]), red*rng.uniform(.61, 1.14), 6, 3)
    if not blossom:
        beam(tree, (.482, 0, .08), (.306, .694, .01), .036, .036, oak)
        for i in range(4):
            tree.tuft(radial(i)*rng.uniform(.24, .51)+up*.036, [.033]*3, red*.52, 5, 2)
    plot.add(tree, vec([x, 0, z]), scale, rng.uniform(-.56, .56))


def orchard(p):
    for x, z, s in ((-.62, -.16, .76), (.54, -.18, .83), (-.03, .37, .57)):
        fruit_tree(p, x, z, s)
    p.fence((-.98, 0, .72), (.81, 0, .72), .21)


def bed(p, x, depth, width, height):
    """Taper a ragged ridge to ground at the ends of the run."""
    last = []
    for i in range(13):
        row = []
        for j in range(-2, 3):
            y = height*min(1, i, 12-i)*(1-(j/2)**2)
            row.append(vec([x+width*(j*.25+p.rng.uniform(-.067, .067)),
                            y*p.rng.uniform(.78, 1.36), depth*((i-6)/12+p.rng.uniform(-.039, .039))]))
        if last:
            for j in range(4):
                p.face([last[j], row[j], row[j+1], last[j+1]], soil*p.rng.uniform(.79, 1.66))
        last = row


def garden(p):
    for z in (-.77, .77):
        p.fence((-.77, 0, z), (.77, 0, z), .225, 7, True)
    for x in (-.77, .77):
        p.fence((x, 0, -.77), (x, 0, .77), .225, 7, True)
    for col, x in enumerate((-.472, 0, .472)):
        bed(p, x, 1.386, .422, .089)
        for i in range(6):
            pos = vec([x+p.rng.uniform(-.053, .053), .061, (i-2.5)*.212])
            if col == 0:
                for j in range(18):
                    d = radial(j*2.4)
                    blade(p, pos, pos+d*(.058+.006*j)+up*(.191-.006*j),
                          .063, leaf*p.rng.uniform(.61, 1.62), .84)
            elif col == 1:
                for j in range(11):
                    d = radial(j*2.4)
                    blade(p, pos, pos+d*.125+up*p.rng.uniform(.113, .419),
                          .024, leaf*p.rng.uniform(.57, 1.38))
            else:
                p.stem(pos, pos+up*.59, .018, bark, 5, .012, True)
                for j in range(15):
                    start = pos+up*(.071+j*.027)
                    end = start+radial(j*2.4)*.166+up*.053
                    blade(p, start, end, .047, leaf*p.rng.uniform(.48, 1.28))
                    if j%4 == 0:
                        p.tuft(end-up*.037, [.036]*3, red*.48, 5, 2)


def sheaf(p, x, z, scale):
    tie = vec([x+.051, .347*scale, z-.036])
    for i in range(39):
        d = radial(i*2.4)
        root = vec([x, 0., z])+d*scale*p.rng.uniform(.092, .202)
        bend = tie+d*.067*scale
        top = bend+(up*p.rng.uniform(.133, .284)+d*.076)*scale
        tint = straw*p.rng.uniform(.28, .74)
        p.stem(root, bend, .018*scale, tint, 4, .011*scale)
        p.stem(bend, top, .011*scale, tint, 3, .017*scale)
    p.hoop(tie, .082*scale, .022*scale, bark, 13)


def wheat(p, cut):
    rng = p.rng
    for i in range(12):
        x = (i-5.5)*.198
        bed(p, x, 1.473, .286, .065)
        for j in range(10):
            z = (j-4.5)*.14
            tall = not cut or j <= (i%4)//3
            # Ripe stems lean together, with lodged grain at the outer edges.
            angle = -.72+.65*sin(i*.8+j*.44)
            h = rng.uniform(.293, .49) if tall else rng.uniform(.07, .112)
            for k in range(7):
                root = vec([x+rng.uniform(-.104, .104), .034, z+rng.uniform(-.089, .089)])
                d = radial(angle+rng.uniform(-.93, .93))
                height = h*rng.uniform(.72, 1.11)
                tip = root+height*(up+d*(.41 if i in (0, 11) else .19))
                side = np.cross(d, up)*.011
                tint = straw*rng.uniform(.76, 1.33)
                p.face([root-side, tip-side*.45, tip+side*.45, root+side], tint*.72)
                if tall:
                    # Heavy ripe heads bend outwards. Two sloping upper faces catch
                    # the low sun from either side of the ridge of kernels.
                    mid = tip+up*.046+d*.059
                    top = tip+up*.018+d*.133
                    for sign in (-1, 1):
                        wing = mid+side*2.37*sign-up*.024
                        ear = [tip, wing, top, mid]
                        p.face(ear if sign > 0 else ear[::-1], tint*1.46)
                    if k%2 == 0:
                        blade(p, (tip+root)*.5, tip-d*.119, .018, tint*.63)
    if cut:
        for i in range(4):
            sheaf(p, -.92+i*.59, .03+(-1)**i*.26, .8)


def sunflowers(p):
    rng = p.rng
    for i in range(12):
        x = (i-5.5)*.129+rng.uniform(-.042, .042)
        z = (-1)**i*.127+rng.uniform(-.049, .049)
        h = rng.uniform(.393, .761)-z*.49
        base = vec([x, 0, z])
        bend = base+up*h*.78+radial(i*2.4)*.053
        head = bend+vec([.038*sin(i), h*.22, .051])
        p.stem(base, bend, .017, leaf*.61, 6, .012)
        p.stem(bend, head, .012, leaf, 5, .009)
        for j in range(9):
            d = radial(i+j*2.4)
            a = base+(bend-base)*(.223+.091*j)
            blade(p, a, a+d*rng.uniform(.114, .216)-up*.047, .057, leaf*rng.uniform(.49, .96), 1.57)
        yaw = rng.uniform(-.83, .91)
        n = unit(vec([sin(yaw), rng.uniform(.14, 1.09), cos(yaw)]))
        u = unit(np.cross(up, n))
        v = np.cross(n, u)
        size = rng.uniform(.68, 1.14)
        for j in range(19):
            angle = j*tau/19
            d = cos(angle)*u+sin(angle)*v
            r = np.cross(n, d)
            a, b = head+.042*d*size, head+.073*d*size
            p.face([a, b-.013*r, head+size*d*rng.uniform(.082, .121)-rng.uniform(.004, .041)*n,
                    b+.013*r], vec([1.23, rng.uniform(.471, .836), .038]))
        turned(p, head, n, [(-.039, .017), (-.015, .068*size), (0, .057*size)], leaf*.64, 10)
        turned(p, head, n, [(-.009, .062*size), (.012, .051*size)], dark*.69, 12, True)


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
    sheaf(p, -.395, -.153, .67)


def sheaves(p):
    for i in (-1, 0, 1):
        sheaf(p, i*.51, (-1)**i*.079, .97-.12*abs(i))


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
    from landscape_finish import Landscape, grass, scree

    folder.mkdir(exist_ok=True, parents=True)
    for kind, (draw, cap) in FARMS.items():
        name = "farm_"+kind
        p = Landscape("roots", name)
        draw(p)
        w, h = {3000: (2, 1), 6000: (2, 2), 10000: (3, 2)}[cap]
        if kind not in ("wheat", "stubble"):
            for i in range(12):
                if len(p.faces)+89 > cap:
                    break
                d = radial(i*2.4)
                root = d*vec([w*.347, 0., h*.293])*p.rng.uniform(.53, 1.03)
                grass(p, root, p.rng.uniform(.073, .186))
                if i%2 == 0:
                    scree(p, root, .118, 5)
        scale = .979*p.footprint_scale(w, h)
        if kind in ("apple_tree", "orchard"):
            # Pull the grass and fence in under the larger crown without changing its fit.
            p.vertices = [(point * [.93, 1., .93] if point[1] < .34 else point, n, uv, color)
                          for point, n, uv, color in p.vertices]
        p.finish(scale)
        export(p, folder, name, cap)


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("folder", type=Path)
    assemble(parser.parse_args().folder)
