"""Mine timbering, wreck fragments and shore machinery for regional_scenery."""
from math import cos, sin, tau

import numpy as np

from cinder_detail import basalt, coal, talus
from farm_scenery import radial, vec
from landscape_finish import bank, grass, scree
from rural_vehicles import beam, dark, iron, oak, rope, turned
from scenery_parts import unit, up
from stone_scenery import block, slate

side = vec([1., 0., 0.])
fore = vec([0., 0., 1.])
pitch = vec([.126, .068, .034])
sand = vec([.516, .381, .223])


def shaft(p):
    """A battered masonry base, braced timber frame and a cowl with open louvres."""
    u = p.rng.uniform
    for i in range(3):
        for j in range(4):
            q = radial(j*tau/4)
            for k in range(3):
                pos = q*(.464-.035*i)+np.cross(q, up)*(k-1)*(.321-.021*i)+up*.151*i
                block(p, *pos, .321-.019*i, .149, .202, slate*u(.61, 1.19), tau/4-j*tau/4)
    for i in range(4):
        front = radial(i*tau/4)
        along = np.cross(front, up)
        foot = (front-along)*.424+up*.429
        tip = (front-along)*.263+up*1.526
        beam(p, foot, tip, .092, .089, oak)
        beam(p, foot, front*.308+along*.291+up*1.006, .069, .068, dark)
        for j in range(6):
            pos = front*(.372-j*.009)+up*(1.027+j*.084)
            beam(p, pos-along*.316, pos+along*.316, .112, .049, oak*u(.69, 1.26))
        for j in range(5):
            corner = front*.418+along*(j-2)*.174+up*1.504
            beam(p, corner, up*1.828+along*(j-2)*.024, .17, .058, pitch*u(.81, 1.59))
        beam(p, front*.418-along*.438+up*1.496, front*.418+along*.438+up*1.496, .084, .077, dark)
    turned(p, up*1.762, up, [(0, .103), (.129, .064), (.184, .013)], iron, 9)
    # Broken service ladder, anchored to the front of the shaft.
    for x in (-.291, -.051):
        beam(p, (x, 0, .716), (x, 1.137, .365), .033, .049, oak)
    for j in (0, 1, 2, 4, 5, 6):
        y = .096+.146*j
        beam(p, (-.327, y, .738-.306*y), (-.02, y, .738-.306*y), .043, .033, dark)
    talus(p, .42, .375, .29, .353, .144, 32, basalt)


def rails(p, x, z, length, direction):
    """Rusting plates and uneven sleepers, widening at a broken joint."""
    right = np.cross(direction, up)
    centre = vec([x, .044, z])
    for t in np.linspace(-.46, .46, 9):
        q = centre+direction*t*length
        beam(p, q-right*.298, q+right*.306+direction*p.rng.uniform(-.031, .051), .077, .069, pitch)
    for s in (-1, 1):
        q = centre+right*.204*s+up*.049
        beam(p, q-direction*length*.5, q+direction*length*.5+right*.023*s, .031, .048, iron)


def gallery(p):
    """Failure starts at a sheared header. Spoil blocks the entire opening."""
    u = p.rng.uniform
    p.colours = vec([coal, slate*.491, basalt])
    for i in range(9):
        x = (i-4)*.249
        p.rock(x, -.379, .297, .341, u(.558, .973), "strata", -.041, i*.25, sides=8)
        if abs(x) > .52:
            p.rock(x, .031, .289, .381, u(.343, .656), "shale", .091, i*.35)
    rails(p, 0., .189, 1.109, fore)
    for i in range(3):
        z = -.353+.31*i
        for sign in (-1, 1):
            x = sign*.511
            top = vec([x-.153*i, 1.126-.151*i*(1+x), z+.093*i])
            beam(p, (x, 0., z), top, .124, .143, oak)
            beam(p, (x, .468, z), top-sign*side*.237, .084, .099, dark)
            for k in range(2):
                q = top-up*(.13+.081*k)
                beam(p, q-.079*fore, q+.089*fore, .156, .038, iron)
        if i == 2:
            beam(p, (-.96, .942, .432), (-.198, .569, .484), .176, .149, pitch)
            beam(p, (-.141, .43, .452), (.431, .669, .434), .152, .134, oak)
        else:
            beam(p, (-.678-.153*i, 1.12-.082*i, z+.093*i), (.681-.153*i, 1.12-.228*i, z+.093*i), .176, .149, pitch)
    for j in range(9):
        x = (j-4)*.148
        end = u(.076, .24) if j in (2, 4, 5) else u(.321, .67)
        beam(p, (x, 1.201, -.56), (x-.324, .771-.31*x+u(-.169, .049), end), .124, .089, oak*u(.66, 1.39))
    for i in range(13):
        x = (i-6)*.099
        p.rock(x, u(-.416, -.211), .156, .184, u(.271, .502), "block", .068, i, sides=6, base=.893)
    for i in range(22):
        p.tuft([u(-.644, .681), u(1.074, 1.234), u(-.453, -.199)],
               [.133, .092, .137], basalt*u(.52, 1.42), 6, 3, .36)
    for j in range(27):
        x = u(-.87, .814)
        p.rock(x, u(-.17, .366), .179, .191, (.951-abs(x)*.63)*u(.52, 1.24),
               "block", .117, u(0, tau), sides=6)
    talus(p, .082, .472, .898, .274, .175, 46, basalt)
    for i in range(7):
        x = u(-.737, .721)
        beam(p, (x, .221, .268), (x+u(-.469, .231), .043, .754), .058, .042, oak*u(.63, 1.52))


def tub(p):
    rails(p, 0., -.012, 1.526, side)
    centre = vec([-.162, .224, .018])
    along = unit(vec([1., -.124, .161]))
    across = unit(np.cross(along, up))
    for x in (-.217, .214):
        hub = centre+along*x
        p.stem(hub-across*.287, hub+across*.287, .031, iron, 7)
        for s in (-1, 1):
            turned(p, hub+s*across*.161, across*s,
                   [(0, .116), (.032, .116), (.035, .095), (.081, .095), (.086, .045)], iron*1.67, 10, True)
    for s in (-1, 1):
        for j in range(4):
            q = centre+up*(.112+j*.081)
            rim = .192+j*.019
            beam(p, q-across*rim+along*s*.332, q+across*rim+along*s*.332, .05, .079, oak)
            beam(p, q-along*.359+across*s*rim, q+along*.359+across*s*rim, .045, .081, pitch*1.79)
        for k in (-1, 1):
            a = centre+along*k*.272
            beam(p, a+up*.072+across*.228*s, a+up*.414+across*.294*s, .052, .017, iron)
    for i in range(26):
        a = i*2.4
        q = centre+along*.224*cos(a)+across*.148*sin(a)+up*p.rng.uniform(.324, .463)
        p.tuft(q, [.098, .069, .081], coal*p.rng.uniform(.53, 1.26), 6, 3, .327)
    talus(p, .387, .074, .305, .181, .116, 22, coal)


def capstan(p, pos, size):
    """A waist of rope under a pierced turning head, with one broken lever."""
    turned(p, pos, up, [(h*size, r*size) for h, r in (
        (0, .194), (.086, .193), (.12, .12), (.314, .105), (.352, .157), (.491, .164), (.52, .121))], oak, 14, True)
    for j in range(9):
        p.hoop(pos+up*(.13+.022*j)*size, (.123-.0014*j)*size, .015*size, rope*.62, 14)
    for j in (.351, .471):
        p.hoop(pos+up*j*size, .161*size, .021*size, iron*1.54, 14)
    q = pos+up*.418*size
    beam(p, q-side*.31*size, q+side*.213*size, .05*size, .061*size, dark)
    beam(p, q-fore*.201*size, q+fore*.33*size, .057*size, .053*size, pitch)


def wreck(p):
    """Ribs narrow into the surviving stern. Strakes stop short at a different frame each."""
    u = p.rng.uniform

    def frame(i, s, j):
        t = i/10
        x = (t-.5)*2.21
        y = j/6
        return vec([x+.065*y, .052+(.86-.222*t)*y**1.49+.074*s*y,
                    s*(.091+(.424+.061*cos(4*t))*sin(y*1.46))-.174*y])

    for s in (-1, 1):
        for i in range(11):
            high = 6 if i < 3 else p.rng.randrange(2, 7)
            for j in range(high):
                beam(p, frame(i, s, j), frame(i, s, j+1), .065, .069, pitch)
        for j in range(1, 7):
            for i in range(10-j if s == -1 else max(2, 9-j-2)):
                a, b = frame(i, s, j), frame(i+1, s, j)
                beam(p, a+fore*.042*s, b+fore*.042*s, .058, .109, oak*u(.46, 1.24))
    for j in range(1, 7):
        beam(p, frame(0, -1, j), frame(0, 1, j), .074, .134, oak*u(.69, 1.47))
    for i in range(6):
        x = -1.104+i*.126
        beam(p, (x, .613, -.586), (x, .74, .308), .113, .056, dark*2.04)
    capstan(p, vec([-.783, .671, -.058]), .743)
    p.stem((-1.207, .036, .01), (1.216, .091, -.06), .087, dark, 9, .044, True)
    p.stem((-.23, .614, -.256), (.933, .126, .577), .081, pitch, 9, .047, True)
    for i in range(4):
        x = (i-1.5)*.568
        bank(p, x, .31, .413, .32, u(.127, .303), sand)
        scree(p, vec([x, .027, .464]), .252, 11)
        grass(p, vec([x+.09, .088, .489]), .24)
    for i in range(13):
        x = u(-.91, .973)
        beam(p, (x, .087, .382), (x+u(-.382, .26), .033, .689), .072, .029, oak*u(.52, 1.37))
    # Remains of rigging hang from the high rail. Kelp and shingle gather against the exposed ribs.
    for i in (0, 1, 2):
        a = frame(i, 1, 6)
        b = frame(i+1, 1, 5)
        path = [a*(1-t)+b*t-up*(.26+i*.074)*sin(t*tau/2) for t in np.linspace(0., 1., 9)]
        for start, end in zip(path, path[1:]):
            p.stem(start, end, .009, rope*.58, 4)
    for i in range(7):
        origin = vec([-.886+.281*i, .082, .437])
        scree(p, origin, .172, 5)
        for j in range(9):
            q = origin+radial(j*2.4)*u(.038, .179)
            d = radial(j*1.78)*.119
            mid = q+d*.37+up*.061
            p.face([q, mid-side*.025, q+d+up*.036, mid+side*.025], vec([.126, .124, .041])*u(.48, 1.36))


def build(p, kind):
    if kind == "capstan":
        capstan(p, up*0, 1.)
        bank(p, -.082, .041, .286, .258, .163, sand)
        scree(p, up*.027, .346, 14)
        grass(p, vec([.144, .047, .156]), .254)
    else:
        {"tower": shaft, "gallery": gallery, "tub": tub, "stern": wreck}[kind](p)
