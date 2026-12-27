"""Fit four single-cell earth banks using the woodland and rock obstacle parts."""
import argparse
from math import cos, sin, tau
from pathlib import Path

import numpy as np

from obstacle_parts import Patch, UP, paint, radial


class Bank(Patch):
    """Keep the soil continuous under the loose chips, including inside the burrow."""

    def relief(self, origin, profile, surface, sides=28):
        phase = self.u(0, tau)
        edge = np.array(origin)
        for j, (radius, rise) in enumerate(profile):
            ring = []
            for i in range(sides):
                a = tau*(i+self.u(-.15, .15))/sides
                furrow = .64*sin(6*a+phase+radius)+.36*cos(11*a-2*radius)
                shape = 1+.067*sin(3*a+phase)+.048*cos(5*a)+.038*furrow
                r = radius*shape*self.u(.976, 1.024)
                v = edge*(1-radius)+radial(a)*(.34*r)
                y, colour = surface(a, radius, rise, furrow)
                ring.append(self.point(v+UP*y, colour*self.u(.91, 1.09)))
            if j:
                self.strip('soil', ring+[ring[0]], prev+[prev[0]])
            else:
                y, colour = surface(0, 0, rise, 0)
                centre = self.point(edge+UP*y, colour)
                for i in range(sides):
                    self.tri('soil', ring[i-1], centre, ring[i])
            prev = ring
        # All subsequent parts start on the actual triangles, even across a ledge.
        points = np.array(self.points)[:, :3]
        a, b, c = points[self.faces['soil']].transpose(1, 0, 2)
        self.triangles = a, b-a, c-a

    def ground(self, x, z):
        a, b, c = self.triangles
        dx, dz = x-a[:, 0], z-a[:, 2]
        area = b[:, 0]*c[:, 2]-c[:, 0]*b[:, 2]
        u, v = (dx*c[:, 2]-dz*c[:, 0])/area, (dz*b[:, 0]-dx*b[:, 2])/area
        hit = (u >= -1e-8) & (v >= -1e-8) & (u+v <= 1.00000001)
        return (a[:, 1]+u*b[:, 1]+v*c[:, 1])[hit].max(initial=0)

    def flake(self, x, z, width, depth, h, angle, colour, key='rock', n=6):
        """A cleaved plate with a bevel and a dark bed joint following the slope."""
        axis, side = radial(angle), radial(angle+tau/4)
        tilt = self.u(-.21, .21)
        grain = [tau*i/n+self.u(-.19, .19) for i in range(n)]
        rim = [(axis*width*cos(a)+side*depth*sin(a))*self.u(.8, 1.1) for a in grain]
        centre = self.ground(x, z)
        for layer, (scale, tone) in enumerate(((1, .52), (.96, .91), (.77, 1.14))):
            ring = []
            for q in rim:
                px, _, pz = np.array([x, 0, z])+q*scale
                low = self.ground(px, pz)
                face = .57*low+.43*centre+tilt*(q@axis)+h
                y = max(0, low-.41*h) if not layer else max(.002, face-(2-layer)*.33*h)
                ring.append(self.point((px, y, pz), colour*tone*self.u(.89, 1.05)))
            if layer:
                self.strip(key, prev+[prev[0]], ring+[ring[0]])
            prev = ring
        for i in range(2, n):
            self.tri(key, ring[0], ring[i], ring[i-1])

    def gravel(self, x, z, reach, count, colour):
        for i in range(count):
            dx, _, dz = radial(2.4*i)*self.u(.24, 1)*reach
            size = self.u(.016, .043)
            self.flake(x+dx, z+dz, size, size*.64, size*.72, self.u(0, tau),
                       colour*self.u(.64, 1.19), n=5)

    def rushes(self, x, z, height):
        for i in range(7):
            a = i*2.4
            h = height*self.u(.65, 1.16)
            foot = np.array([x, self.ground(x, z)-.008, z])
            side = radial(a+tau/4)*h*.089
            bend = radial(a)*self.u(.24, .93)
            top = foot+(UP+bend)*h
            mid = foot+(UP*.73+bend*.32)*h
            col = paint('cfc569')*self.u(.75, 1.21)
            row = [self.point(p, col*t) for p, t in
                   ((foot-side, .61), (foot+side, .61), (mid-side, .95), (mid+side, .95), (top, 1.2))]
            self.strip('soil', row[2:4], row[:2])
            self.tri('soil', row[2], row[3], row[4])


def rootball(p):
    """An uprooted turf mat. Roots radiate from a torn socket and curl back into the peat."""
    origin = np.array([-.067, 0, -.048])

    def turf(a, r, h, f):
        lift = 1+min(1, r*2.7)*(.12*sin(2*a+r)+.13*f-.26*sin(a))
        moss = np.clip(.46+.52*cos(3*a+1.9*r)+.49*f, 0, 1)
        return h*lift, paint('845f47')*(1-moss)+paint('798437')*moss

    p.relief(origin, [(.09, .304), (.21, .31), (.33, .274), (.44, .236), (.52, .185),
                      (.65, .14), (.73, .087), (.83, .067), (.92, .033), (1, 0)], turf)
    heart = origin+UP*.306
    p.tube([heart-UP*.082, heart, heart+[-.027, .087, -.039]], [.113, .089, .063],
           paint('886347'), 10, split=.064, hollow=True)
    for i in range(6):
        a = i*tau/6+.16
        path = [heart]
        for j in range(1, 8):
            r = j/8
            x, _, z = origin*(1-r)+radial(a+.31*sin(8*r+i))*.32*r
            path.append(np.array([x, p.ground(x, z)+(.016 if j < 7 else -.006), z]))
        # Round tight bends so the root's thick inner edge does not fold back on itself.
        path[1:-1] = [(a+b+c)/3 for a, b, c in zip(path, path[1:], path[2:])]
        p.tube(path, [.046, .044, .036, .029, .022, .017, .011, .005],
               paint('ae8156')*p.u(.75, 1.19), 5)
        if i % 2:
            branch = [path[3]]
            for j in range(4, 7):
                x, _, z = path[j]+radial(a+1.29)*.026*(j-3)
                branch.append([x, p.ground(x, z)+.007, z])
            p.tube(branch, [.022, .015, .009, .004], paint('917050'), 4)
    p.gravel(.123, .134, .093, 5, paint('aaa28c'))
    p.rushes(-.18, .148, .104)
    p.rushes(.192, -.145, .084)


def warren(p):
    """The flared burrow mouth opens downhill into a fan of freshly excavated loam."""
    def turf(a, r, h, f):
        downhill = sin(a+.28)
        soil = paint('ad805c')*(.88+.12*f)
        moss = np.clip(1.7*r-.31-.81*downhill+.51*f, 0, 1)
        colour = soil*(1-moss)+paint('808548')*moss
        light = np.interp(r, [0, .14, .2, .28, .36], [.16, .26, .56, 1.16, 1])
        return h*(1-.37*downhill+.109*f), colour*light

    p.relief((.042, 0, .05), [(.09, .055), (.145, .111), (.19, .187), (.226, .215),
                              (.283, .229), (.36, .218), (.44, .209), (.54, .201),
                              (.62, .17), (.73, .137), (.8, .092), (.91, .048), (1, 0)], turf, 23)
    p.gravel(-.051, .19, .109, 7, paint('b28766'))
    p.gravel(.175, -.077, .105, 5, paint('938c74'))
    for x, z in ((-.18, .12), (.183, .134), (-.215, -.105), (-.17, -.157), (.096, -.16)):
        p.rushes(x, z, p.u(.087, .122))


def slump(p):
    """Two crescent scarps in a clay bank. Dark seams divide the iron-stained beds."""
    def clay(a, r, h, f):
        cut = .5+.5*sin(a+.33)
        bed = np.interp(r, [.31, .36, .43, .49, .62, .67, .72, .76],
                        [1.01, 1.21, .57, .93, 1.11, 1.23, .6, .84])
        y = (h*cut+.37*(1-r**1.7)*(1-cut))*(1+r*(.16*f+.19*cos(3*a)))
        return y, paint('af7656')*bed*(.89+.14*f)

    p.relief((-.075, 0, -.102), [(.11, .348), (.22, .346), (.31, .339), (.36, .342),
                                 (.43, .231), (.49, .224), (.58, .204), (.62, .176),
                                 (.67, .179), (.72, .103), (.81, .083), (.91, .048), (1, 0)], clay, 23)
    for x, z, size in ((-.138, .154, .054), (.173, .04, .061), (.154, .14, .092),
                       (-.142, -.081, .043), (.035, .252, .033)):
        p.flake(x, z, size, size*.58, size*.41, p.u(-.37, .43), paint('b6987c'), 'bedded', 8)
    p.gravel(.096, .157, .092, 7, paint('d0a478'))
    p.gravel(-.183, .077, .097, 6, paint('985c45'))


def scree(p):
    """A fractured spine of shale and the pale undersides of flakes shed down its flank."""
    def hill(a, r, h, f):
        return h*(1+min(1, r*2.6)*(.16*f-.17*sin(a+.8))), paint('916c58')*(.91+.22*f)

    p.relief((-.073, 0, -.043), [(.1, .306), (.21, .277), (.31, .264), (.43, .212),
                                 (.52, .153), (.65, .126), (.73, .097), (.8, .061),
                                 (.91, .036), (1, 0)], hill)
    for i, span in enumerate((.094, .145, .073, .16, .117, .144, .077, .062)):
        x, z = -.16+.037*i+p.u(-.034, .033), -.166+.041*i
        p.flake(x, z, span, span*.46, p.u(.037, .106), p.u(-1.06, -.49),
                paint('878285')*p.u(.73, 1.31), 'bedded', 8)
    p.gravel(.172, .075, .124, 11, paint('a4978a'))
    p.gravel(-.116, .208, .102, 9, paint('978576'))


def assemble(folder: Path):
    folder.mkdir(exist_ok=True, parents=True)
    for recipe, height, family in ((rootball, .45, 'blight'), (warren, .32, 'woodland'),
                                   (slump, .39, 'outcrop'), (scree, .46, 'outcrop')):
        name = 'wild_mound_'+recipe.__name__
        # A broader apron on the two low banks keeps their sloping faces visible from above.
        width = .72 if recipe in (slump, warren) else .69
        p = Bank(dict(model=name, family=family, width=width, height=height, depth=width-.02,
                      bottom=0, planning=2000, intake=1500))
        recipe(p)
        if p.count() > p.limit:
            raise ValueError(f'{name} exceeds authoring budget')
        print(name, p.save(folder, 1.18*.847458), 'triangles')


if __name__ == '__main__':
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('folder', type=Path)
    assemble(parser.parse_args().folder)
