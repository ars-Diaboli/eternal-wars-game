"""A buck's scraped bank with cloven prints, a rubbed leader and two unequal saplings."""
from math import cos, sin, tau

import numpy as np

from obstacle_parts import BARK, MOSS, UP, paint, radial


def spray(p, node, direction, length, tint):
    """Alternate leaves on a bent stem. Give each blade a midrib and a lighter upper face."""
    for j in range(5):
        t = .16+.19*j
        stem = node+direction*length*t
        a = np.arctan2(direction[2], direction[0])+(-1)**j*p.u(.62, 1.42)
        axis = radial(a)
        side = radial(a+tau/4)
        reach = length*p.u(.44, .75)
        rise = p.u(-.37, .82)
        end = stem+(axis+UP*rise)*reach
        middle = (stem+end)*.5+UP*reach*.17
        value = tint*p.u(.77, 1.19)
        ring = [stem, middle+side*reach*.32, end, middle-side*reach*.26]
        points = [p.point(pt, value*f) for pt, f in zip(ring, (.64, 1.17, 1.24, .93))]
        top = p.point(middle+UP*reach*.11, value)
        bottom = p.point(middle-UP*reach*.15, value*.67)
        for i in range(4):
            p.tri('soil', points[i-1], points[i], top)
            p.tri('soil', points[i], points[i-1], bottom)


def sapling(p, foot, height, lean, tint, rubbed):
    path = [foot+UP*height*t+lean*t*t+radial(i*2.6)*.024 for i, t in
            enumerate((0, .22, .39, .53, .69, .81, .94))]
    p.tube(path, [.064, .042, .036, .029, .021, .014, .006], BARK, 7)
    if rubbed:
        # A strip of exposed sapwood on the side facing the scraped earth.
        p.tube([path[i]+np.array([.008, 0, z]) for i, z in ((1, .032), (2, .034), (3, .025))],
               [.003, .014, .004], paint('e2b786'), 4, key='birch')
    for j in range(4):
        v = radial(j*1.57+.38)
        p.tube([path[1], foot+v*.083+UP*.088, foot+v*p.u(.14, .22)+UP*.013],
               [.025, .028, .005], BARK, 5)
    for j in range(9 if rubbed else 7):
        base = path[2+j//2]
        angle = j*2.4+(.37 if rubbed else 1.75)
        axis = radial(angle)
        arm = axis*p.u(.09, .187)+UP*height*p.u(.08, .17)
        fork = base+arm*.68
        tip = fork+arm*.46+UP*.043
        p.tube([base, fork, tip], [.017, .011, .004], BARK, 4)
        for pt, yaw in ((fork, angle+.93), (tip, angle-.16)):
            shoot = radial(yaw)+UP*p.u(.21, .91)
            length = p.u(.115, .193)
            p.tube([pt, pt+shoot*length], [.007, .002], BARK, 3)
            spray(p, pt, shoot, length, tint)


def build(p):
    # Keep an open, shallow depression between two ragged raised lips.
    for j, (radius, lift) in enumerate(((1, 0), (.92, .052), (.72, .092), (.53, .064), (.05, .06))):
        ring = []
        for i in range(30):
            a = tau*i/30
            x = .97*radius*cos(a)
            z = .36*radius*sin(a)+.045*sin(x*5)
            colour = paint('a07755') if j >= 3 else MOSS if sin(i*1.8) > .27 else paint('806044')
            ring.append(p.point((x, lift*p.u(.84, 1.16), z), colour*p.u(.74, 1.28)))
        if j:
            p.strip('soil', last+[last[0]], ring+[ring[0]])
        last = ring
    for i in range(1, len(last)-1):
        p.tri('soil', last[0], last[i+1], last[i])
    for j in range(4):
        for sign in (-1, 1):
            centre = np.array([-.38+.238*j, .045, .078*(-1)**j+sign*.029])
            p.rock(centre, (.078, .042, .026), paint('513928'), 'rock', 6, lean=.24)
    sapling(p, np.array([-.61, .016, -.062]), 1.03, np.array([.135, 0, -.024]), paint('aac161'), True)
    sapling(p, np.array([.57, .016, .044]), .72, np.array([-.083, 0, .068]), paint('ccd077'), False)
