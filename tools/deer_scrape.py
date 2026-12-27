"""A buck's scraped bank with cloven prints, a rubbed leader and two unequal saplings."""
from math import sin, tau

import numpy as np

from marsh_plants import blade
from obstacle_parts import BARK, MOSS, PEAT, UP, paint, radial


def spray(p, node, direction, length, tint):
    """Alternate leaves on a bent stem. Give each blade a midrib and a lighter upper face."""
    for j in range(5):
        t = .16+.19*j
        stem = node+direction*length*t
        a = np.arctan2(direction[2], direction[0])+(-1)**j*p.u(.62, 1.42)
        axis = radial(a)
        side = radial(a+tau/4)
        reach = length*p.u(.49, .85)
        rise = p.u(-.37, .82)
        end = stem+(axis+UP*rise)*reach
        middle = (stem+end)*.5+UP*reach*.17
        value = tint*p.u(.77, 1.19)
        ring = [stem, middle+side*reach*.34, end, middle-side*reach*.32]
        points = [p.point(pt, value*f, uv) for pt, f, uv in
                  zip(ring, (.64, 1.17, 1.24, .93), ((.5, 1), (1, .61), (.5, 0), (0, .54)))]
        top = p.point(middle+UP*reach*.12, value*1.22, (.5, .52))
        bottom = p.point(middle-UP*reach*.07, value*.67, (.5, .52))
        for i in range(4):
            p.tri('birch', points[i-1], points[i], top)
            p.tri('birch', points[i], points[i-1], bottom)


def sapling(p, foot, height, lean, tint, rubbed):
    path = [foot+UP*height*t+lean*t*t+radial(i*2.6)*.024 for i, t in
            enumerate((0, .22, .39, .53, .69, .81, .94))]
    p.tube(path, [.064, .042, .036, .029, .021, .014, .006], BARK, 7)
    if rubbed:
        # A strip of exposed sapwood on the side facing the scraped earth.
        for j in (-1, 0, 1):
            p.tube([path[i]+np.array([j*.016, .043*j, z]) for i, z in ((1, .036), (2, .034), (3, .027))],
                   [.003, .014, .004], paint('e2b786')*p.u(.75, 1.16), 4, key='birch')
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


def scrape(p):
    """Make the two clefts of each print depress the bank itself, with a damp upturned lip."""
    centres = [(-.381, .052), (-.143, -.087), (.119, .061), (.362, -.056)]
    # Vary sampling across the trail. Keep the closer edges confined to the actual prints.
    xs = [-.985, -.91, -.81, -.713, -.634, -.558]
    for x, _ in centres:
        xs.extend(x+t for t in (-.109, -.083, -.046, .003, .046, .079, .102))
    xs.extend((.54, .62, .712, .82, .904, .989))
    for j, x in enumerate(xs):
        mid = .034*sin(x*5)
        width = .358*(.89+.083*sin(5*x)+.12*sin(14*x))*(1-.63*abs(x)**5)
        cx, cz = min(centres, key=lambda a: abs(a[0]-x))
        t = (x-cx)/.089
        core = max(0, 1-abs(t)**3)*max(0, 1-abs(x)**3)
        centre = mid+(cz-mid)*core
        reach = min(.109, .74*width-1.22*abs(centre-mid))
        zs = [mid-width, mid-.85*width, mid-.65*width]
        zs.extend(centre+reach*q for q in (-.78, -.55, -.34, -.15, 0, .15, .34, .55, .78))
        zs.extend((mid+.65*width, mid+.85*width, mid+width))
        row = []
        for z in zs:
            edge = max(abs((z-mid)/width), abs(x)**4)
            h = (.053+.011*sin(16*x+z*13)+.048*edge**2+p.u(-.007, .007))
            tint = paint('876446')*p.u(.8, 1.21)
            if edge > .58:
                tint = (MOSS if sin(x*32+z*11) > -.34 else PEAT)*p.u(.7, 1.17)
                h += p.u(.001, .044)
            if edge > .9 or j in (0, len(xs)-1):
                h = 0
            elif abs(t) < 1:
                # The hooves splay slightly at the heel and taper to a rounded point.
                dz = (abs(z-cz)-.034+.009*t)/(.029-.006*t)
                radius = (t*t+dz*dz)**.5
                if radius < 1.27:
                    depth = max(0, 1.16-radius)
                    h += .009-.049*depth
                    tint *= .93-.69*depth
            row.append(p.point((x, max(0, h), z), tint))
        if j:
            p.strip('soil', row, previous)
        previous = row


def build(p):
    scrape(p)
    for j in range(13):
        x = p.u(-.78, .78)
        z = (-1)**j*p.u(.177, .233)+.034*sin(x*5)
        p.rock([x, .024, z], (.107, p.u(.083, .136), .073), MOSS if j%3 else PEAT, 'soil', n=6)
        for k in range(3):
            a = p.u(0, tau)
            base = np.array([x, .101, z])
            blade(p, base, base+radial(a)*.126+UP*p.u(-.046, .076), .023,
                  paint('a57743') if k == 1 else MOSS, broad=True, bow=.039)
    sapling(p, np.array([-.61, .016, -.062]), 1.03, np.array([.135, 0, -.024]), paint('879e50'), True)
    sapling(p, np.array([.57, .016, .044]), .72, np.array([-.083, 0, .068]), paint('aeb159'), False)
