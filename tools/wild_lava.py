"""Build five freely rotating, single-cell obstacles for the margins of a lava field."""
import argparse
from math import cos, sin, tau
from pathlib import Path

import numpy as np

from cinder_detail import basalt, coal, crust, finish, join, lid, limb, oxide, talus
from farm_scenery import radial, vec
from rock_weathering import weather
from scenery_parts import up
from stone_scenery import export
from terrain_formations import Formation


ash = vec([.48, .416, .342])
heartwood = vec([.32, .173, .077])


def snag(p):
    """Split the upper bole through the heart and peel both halves away from the scar."""
    u = p.rng.uniform
    for side in (-1, 1):
        half = [(tau*(i/18-.25), u(.81, 1.18), u(-.22, .18)) for i in range(10)]
        half += [(tau/4, .38, -.23), (tau/4, -.29, .04)]
        # A D-shaped cross section with a jagged torn face along the cut.
        last = []
        grain = [heartwood*1.1]+[coal*u(.56, 1.68) for _ in range(9)]+[heartwood*.69, coal]
        for h, radius, gap in ((0, .28, -.02), (.26, .21, -.02), (.69, .14, -.01),
                               (1., .134, .01), (1.32, .115, .04), (1.5, .091, .105), (1.75, .071, .166)):
            ring = []
            for a, distance, tear in half:
                # The shorter side has sheared off at the first branch.
                y = h*(1-.18*(side < 0))+max(0., h-1.42)*3*tear
                x = .063*sin(y*3)+side*(gap+radius*distance*cos(a))
                z = radius*distance*sin(a)-.092*y+gap*side
                ring.append(vec([x, y, z]))
            if side < 0:
                ring.reverse()
            if last:
                join(p, last, ring, .58+.31*h, grain if side > 0 else grain[:1]+grain[:0:-1])
            last = ring
        lid(p, ring, heartwood)
    for i in range(7):
        axis = radial(i*2.39)
        end = axis*u(.47, .77)
        limb(p, [axis*.1+up*u(.34, .74), axis*.23+up*.22, end*.78+up*.089, end],
             [.093, .109, .061, .016], coal, 6)
    for i, (h, angle, reach) in enumerate(((.61, .44, .68), (.87, 2.67, .72), (1.13, -1.37, .463),
                                           (1.27, .73, .364), (.43, 4.1, .52))):
        axis = radial(angle)
        origin = vec([.063*sin(h*3), h, -.092*h])
        elbow = origin+axis*reach*.47+up*u(.053, .28)
        bend = elbow+radial(angle+.54)*reach*.21+up*.083
        tip = bend+radial(angle-.51)*reach*.34+up*u(-.04, .173)
        limb(p, [origin, elbow, bend, tip, tip+up*u(.051, .19)+radial(angle-.78)*.11],
             [.093, .074, .059, .037, .017], coal*1.29, 6)
        limb(p, [elbow, elbow+up*.18, elbow+up*.235+radial(angle+1.04)*u(.066, .247)],
             [.048, .029, .008], coal)
    timber = len(p.vertices)
    talus(p, .028, .05, .72, .66, .262, 16)
    return slice(0, timber)


def roots(p):
    """A fallen trunk still pins one edge of a torn, tilted root plate to the ground."""
    u = p.rng.uniform
    p.colours = np.array([coal, oxide*.48, basalt])
    for x, z, w, h in ((-.23, -.04, .41, .94), (.19, -.04, .34, .65), (.41, -.17, .237, .4)):
        p.rock(x, z, w, .31, h, "ridge", -.085, -.84, sides=7)
    start = len(p.vertices)
    limb(p, [vec(q) for q in ((0, .526, -.119), (.029, .321, .184), (.174, .191, .461),
                                (.23, .153, .72))], [.31, .224, .194, .129], coal, 11)
    for i in range(9):
        a = i*.411+u(-.14, .14)
        axis = vec([cos(a), sin(a), -.364*sin(a)])
        across = vec([-sin(a), cos(a), .15])
        rise = u(.51, .93)
        weld = vec([-.062, .233, .26])
        knuckle = weld+axis*rise*.62+across*u(-.13, .09)+vec([0., .076, -.119])
        end = weld+axis*rise+vec([0., .013, u(-.55, -.13)])
        hook = end+across*u(-.142, .24)+axis*.087
        limb(p, [weld, knuckle, end, hook, hook+vec([.064*cos(a), .087, u(-.25, .085)])],
             [.136, .097, .064, .034, .012], coal*u(.64, 1.52), 7)
        fork = knuckle+across*u(-.261, .239)+vec([0., .019, -.157])
        limb(p, [knuckle, fork, fork+axis*.206+across*.098], [.06, .041, .013], coal)
    timber = slice(start, len(p.vertices))
    talus(p, -.11, .13, .711, .579, .211, 14)
    return timber


def drift(p):
    """Pale, wind-cut ash with a steep lee face and two harder, dark erosion ribs."""
    u = p.rng.uniform
    for i, (z, width, height, colour) in enumerate(((-.285, .389, .419, ash),
                                                     (.035, .436, .673, ash*.71),
                                                     (.429, .293, .258, basalt))):
        last = []
        for j in range(11):
            t = (5-j)/5
            x = t*(.777-.053*i)
            span = (1-.894*t*t)**.68
            h = height*span*(.94+.28*sin(5*t+i)+u(-.064, .073))
            line = z+.089*sin(3*t-.713+i)+.065*t
            ring = []
            for r, lift in ((-1., 0), (-.81, .251), (-.49, .469), (-.14, .864),
                            (.14, 1.), (.29, .83), (.32, .62), (.72, .31), (1., 0)):
                ring.append(vec([x+.068*lift, h*lift, line+width*span*r*u(.83, 1.18)]))
            if last:
                join(p, last, ring, colour, [.31, .57, .78, .97, 1.05, .86, .24, .65, .49])
            else:
                lid(p, ring[::-1], basalt)
            last = ring
        lid(p, ring, basalt)
    for x, z in ((-.571, .172), (.225, -.392)):
        for j in range(4):
            crust(p, x+.087*j, z-.062*j, .184, .15, u(.21, .487),
                  basalt*u(.57, 1.17), -.852, -.31)
    talus(p, -.127, .384, .567, .291, .228, 10)


def blister(p):
    """Pressure tore the cooling skin into tilted plates. Residual heat in the cracks."""
    u = p.rng.uniform
    # The dark plug beneath the torn crust is only exposed through the rent.
    crust(p, -.068, .034, .523, .469, .338, oxide*1.67, .385, .18, sides=13)
    plug = slice(0, len(p.vertices))
    fractures = [0., 1.18, 1.79, 2.64, 3.75, 4.27, 5.38, tau]
    for i, start in enumerate(fractures[:-1]):
        # A low dropped wedge opposite a plate left standing on edge.
        lift = (.483, .314, .61, .937, 1.03, .756, .716)[i]
        offset = (.24, .12, .32, .42, .24, .12, .25)[i]
        last = []
        for j in range(6):
            a = start+(.966-j*.185)*(fractures[i+1]-start)
            h = lift*(1+.125*cos(5*a)+u(-.085, .096))
            reach = .757+.072*sin(3*a)
            profile = [(reach, 0), (reach*.97, .276), (.61, .53), (.469, .706),
                       (offset, 1.), (offset-.049, .854), (.341, .446), (.37, 0)]
            ring = [radial(a+.225*sin(6*r))*r*u(.928, 1.062)+up*y*h for r, y in profile]
            if last:
                join(p, last, ring, 1., [coal, basalt*.54, basalt, basalt*.87,
                                         basalt*1.29, ash*.61, oxide*.96, coal])
            else:
                lid(p, ring[::-1], oxide*.61)
            last = ring
        lid(p, ring, oxide*.84)
    for x, z in ((.42, .48), (-.539, -.387)):
        talus(p, x, z, .284, .306, .215, 10)
    return plug


def skylight(p):
    """A diagonal roof collapse leaves two undercut walls and a dark, oblong hollow."""
    u = p.rng.uniform
    joints = []
    for i in range(33):
        a = i*tau/33
        reach = .746+u(-.083, .097)
        y = .4+.194*cos(a+.348)+.113*sin(3*a)+u(-.054, .069)
        joints.append((a, reach, y, u(.82, 1.18)))
    last = []
    for radius, lift, colour in ((1.19, 0., basalt*.6), (1.1, .48, basalt),
                                 (.96, .91, basalt*.71), (.76, 1., basalt*1.38),
                                 (.57, .939, ash*.43), (.61, .741, oxide*.74),
                                 (.73, .549, coal*.54), (.52, .113, coal*.28)):
        ring = []
        for a, reach, y, ragged in joints:
            x = cos(a)*reach*radius*ragged
            z = sin(a)*reach*radius*(.458+.37*radius)
            ring.append(vec([x, lift*y, z+.366*x+.071*cos(4*x)]))
        if last:
            join(p, last, ring, colour)
        last = ring
    floor = len(p.vertices)
    lid(p, ring, coal*.16)
    hollow = slice(floor, len(p.vertices))
    for sign in (-1, 1):
        for j in range(7):
            x = (j-3)*.116
            crust(p, x, .526*sign+.334*x, .222, .111, u(.182, .463),
                  basalt*u(.48, 1.53), .26, .51)
        talus(p, -.28*sign, .542*sign, .48, .212, .231, 10)
    return hollow


def fit(p, height):
    """Keep the contact plane, fit all yaws and recompute each facet after deformation."""
    points, _, uv, tint = map(np.array, zip(*p.vertices))
    centre = (points.max(0)+points.min(0))*.5
    centre[1] = 0
    points -= centre
    scale = .444*.982/np.hypot(points[:, 0], points[:, 2]).max()
    vertical = height/(.847458*points[:, 1].max())
    points *= [scale, vertical, scale]
    points[:, 1] = np.maximum(0., points[:, 1])
    # Formation.facet emits three separate vertices per triangle.
    a, b, c = points.reshape(-1, 3, 3).transpose(1, 0, 2)
    normal = np.cross(b-a, c-a)
    normal /= np.linalg.norm(normal, axis=1, keepdims=True)
    p.vertices = list(zip(points, np.repeat(normal, 3, axis=0), uv, tint))


def assemble(folder: Path):
    folder.mkdir(exist_ok=True, parents=True)
    for make, height in ((snag, .91), (drift, .32), (roots, .58), (blister, .44), (skylight, .38)):
        name = "wild_lava_"+make.__name__
        p = Formation("caldera", False)
        p.rng.seed(name)
        patch = make(p)
        fit(p, height)
        weather(p, volcanic=True)
        fit(p, height)
        # Ash collects on the exposed rock. Keep the colour of the burned wood,
        # hot plug and shadowed tube floor distinct at the travel camera.
        if patch is not None:
            wash = {snag: [1., .78, .68], roots: [.75, .53, .42],
                    blister: [1.73, .36, .12], skylight: [.21, .22, .26]}[make]
            for _, _, _, tint in p.vertices[patch]:
                tint *= wash
        finish(p, make.__name__)
        export(p, folder, name, 1500, "basalt_pipes")


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("folder", type=Path)
    assemble(parser.parse_args().folder)
