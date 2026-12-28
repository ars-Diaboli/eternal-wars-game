"""Layer working defences and ritual metalwork over the eight painted silhouettes.

Fitted at 1440p, the forts span 389–526 equivalent px and Grails 154–206 px.
Aim for 17–19.8k triangles inside 20k, or 12–13.8k for Haven's 14k Grail.
"""
from math import cos, sin, tau

from site_architecture import (academy, bone, drum, dungeon, haven, inferno, lantern,
                               necropolis, orbit, shadow, stronghold, swamp, sylvan, taper)
from site_art import finish, m, pick, rand
from site_groves import limb, spray, yew


def _cage(x, y, z, r, style):
    """Octagonal lamp with a flared foot, sloping cover and wrought finial."""
    with finish("Alloy"):
        m.strip((x, y, z), (x, y+r*1.1, z), style.foot,
                [(0, 1.27*r), (.27, 1.17*r), (.58, .69*r), (1, 1.16*r)])
        lantern(x, y+r, z, r, style.light)
        for i in range(6):
            a = tau*i/6
            drum(x+r*.96*sin(a), z+r*.96*cos(a), y+r, 1.81*r, r*.115, style.trim, 5)
        m.strip((x, y+r*2.7, z), (x, y+r*4.55, z), style.roof,
                [(0, 1.33*r), (.21, 1.32*r), (.61, .38*r), (1, .12*r)])


def _gateway(style, gate):
    for side in (-1, 1):
        x = gate+side*1.74
        # A low stone bollard and projecting lantern light up each landing.
        drum(x, 7.72, 0, .3, .46, style.foot, 8)
        m.strip((x, .26, 7.72), (x, 1.42, 7.72), style.wall,
                [(0, .37), (.33, .28), (.8, .26), (1, .38)])
        _cage(x, 1.41, 7.72, .303, style)
        metal = m.brass if style in (academy, haven) else m.iron
        with finish("Alloy"):
            for y in (.7, 2.42):
                for i in range(5):
                    u = gate+side*(.23+.251*i)
                    m.rod((u, y, 7.19), (u, y, 7.27), .047, metal, 5)
            m.rod((gate+side*.4, 1.71, 7.14), (gate+side*.4, 1.71, 7.33), .115, metal)
            orbit(gate+side*.4, 1.51, 7.32, .195, 0, metal, .038)


def _stone_walk(style, point, length, top):
    # Projecting buttresses cast shadows across the ashlar. The foot of
    # every embrasure has a pair of cantilevers and a separate coping slab.
    count = round(length/1.82)
    step = length/count
    courses = 3 if style == academy else 6
    height = (top-1.6)/courses
    for j in range(courses):
        width = length/(count*2+j%2)
        for k in range(count*2+j%2):
            u = (k+.5)*width
            m.beam(point(u-width*.488, .63+(j+.5)*height, .369),
                   point(u+width*.488, .63+(j+.5)*height, .369),
                   height*.94, style.wall, rand(.23, .36))
    for k in range(count):
        u = (k+.5)*step
        m.beam(point(u, .55, .52), point(u, top-.28, .46), .32, style.foot)
        for side in (-1, 1):
            t = u+side*.23
            m.beam(point(t, top-1.26, .39), point(t, top-.42, .83), .205, style.wall)
        m.beam(point(u-.43, top-.35, .58), point(u+.43, top-.35, .58), .22, style.trim, 3.03)
        if style in (dungeon, inferno):
            taper(point(u, top-.29, .74), point(u, top+.87, .87), .19, .019, style.wall)
            with finish("Glow"):
                m.rod(point(u, 1.21, .684), point(u, top-1, .684), .051, style.light, 5)


def _stockade(point, length):
    count = round(length/1.36)
    for i in range(count):
        a, b = length*i/count, length*(i+1)/count
        with finish("Timber"):
            m.rod(point(a, 0, .44), point(a, 3.12, .43), .16, m.post, 6)
            m.rod(point(a, .34, .58), point(b, 2.82, .58), .102, m.oak, 6)
            for y in (.61, 2.83):
                for j in (-1, 0, 1):
                    m.rod(point(a, y+j*.092, .44), point(a, y+j*.092+.076, .44),
                          .205, "bb9159", 7)
        if i%2 == 0:
            with finish("Alloy"):
                m.rod(point((a+b)*.5, 1.64, .54), point((a+b)*.5, 1.64, .69), .47, m.iron, 10)
                m.rod(point((a+b)*.5, 1.64, .67), point((a+b)*.5, 1.64, .71), .38, "8c3527", 10)
                m.rod(point((a+b)*.5, 1.64, .68), point((a+b)*.5, 1.64, .82), .16, m.brass, 8)


def _colonnade(style, point, length):
    count = round(length/2.95)
    step = length/count
    for i in range(count):
        u = step*i
        # Spring the arch from the two existing supports of this opening.
        for j in range(8):
            def curve(n):
                a = tau*n/16
                return point(u+step*(.5-.47*cos(a)), 1.97+1.23*sin(a), .28)
            m.rod(curve(j), curve(j+1), .135, style.wall, 6)
        for j in range(5):
            p = point(u+(j+.5)*step/5, 3.47, .33)
            spray(p, rand(0, tau), .41, rand(-1.35, -.48), yew)
        if style == sylvan:
            for j in range(6):
                a, b = u+step*j/6, u+step*(j+1)/6
                m.rod(point(a, 3.44, .33), point(a, 4.18, .33), .068, m.post, 5)
                m.rod(point(a, 4.13, .33), point(b, 4.13, .33), .066, m.oak, 5)
                m.beam(point(a, 3.56, .33), point(b, 4.14, .33), .073, style.trim)


def _drums(style, towers):
    for x, z, r, h in towers:
        # Weathered ribs give the broad lower shafts a human scale.
        for i in range(10):
            a = i*tau/10
            u, v = x+r*sin(a), z+r*cos(a)
            m.strip((u, 0, v), (u, h, v), style.wall,
                    [(0, .214), (.22, .163), (.9, .117), (1, .204)], 6)
            for level in (.2, .88):
                drum(u, v, h*level, .187, .226, style.trim, 6)


def _porch(style, gate):
    """A covered sentry post gives way to the citadel's twin guardrooms."""
    for sign in (-1, 1):
        x = gate+1.86*sign
        with finish("Timber"):
            for z in (6.74, 7.26):
                m.beam((x, 3.18, z), (x, 3.98, z), .216, m.post)
                m.beam((x, 3.43, z), (gate+sign*1.21, 4.27, z), .129, m.oak)
                m.beam((gate, 4.91, z), (gate+sign*2.35, 3.82, z), .19, m.post)
            m.beam((x, 3.9, 6.17), (x, 3.9, 8.04), .19, m.timber)
        for i in range(6):
            u = .399*i
            for j in range(6):
                z = 6.19+.343*j
                m.beam((gate+u*sign, 5.03-.464*u, z),
                       (gate+(u+.48)*sign, 4.85-.464*u, z), .116, style.roof, 2.92)


def ward(style, gate, half, level):
    _gateway(style, gate)
    if level == 1 and style != haven:
        _porch(style, gate)
    if style in (academy, haven, necropolis, dungeon, inferno):
        # Light the east and west wall walks at intervals between the towers.
        height = 5.12 if style == haven else 4.12
        spacing = (-2.67, 2.67) if style in (academy, inferno) else (-3.46, 0, 3.46)
        for side in (-1, 1):
            for z in spacing:
                # The copper dome on Academy's eastern wall fills the middle bay.
                if style == academy and side > 0 and z < 0:
                    continue
                x = side*(half+.36)
                drum(x, z, height-.12, .38, .391, style.trim, 8)
                _cage(x, height+.25, z, .268, style)
    if style in (necropolis, dungeon, inferno):
        # Fluted torch stands flank the entire barbican on the dark keeps.
        for side in (-1, 1):
            x = gate+side*3.13
            _standard(style, x, 0, 7.79, 3.34)
    if style in (stronghold, sylvan, swamp):
        for side in (-1, 1):
            for z in (-3.81, 0, 3.81):
                _cage(side*half, 3.17 if style == stronghold else 3.48, z, .268, style)
    for side in (-1, 1):
        start = -half+1.78 if side == -1 else gate+1.81
        end = gate-1.81 if side == -1 else half-1.78
        for flank in (True, False):
            def point(u, y, d):
                if flank:
                    return side*(half+d), y, u-5.3
                return start+u, y, 7+d

            length = 10.6 if flank else end-start
            if style == stronghold:
                _stockade(point, length)
            elif style in (swamp, sylvan):
                _colonnade(style, point, length)
            else:
                _stone_walk(style, point, length, 5.18 if style == haven else 4.18)
    if style == haven:
        _drums(style, [(-10, 7, 2.18, 5.3), (-3.77, 7, 1.87, 7.3),
                       (10, 7, 1.27, 5.5), (10, -7, 1.64, 6.99)])
    if style == inferno:
        for x, z, h in ((7.52, 7, 6.18), (10.13, 6.42, 8.66), (10.3, 3.64, 10.82)):
            for y, r in ((h*.43, 1.26), (h*.76, .93), (h-.13, 1.09)):
                for j in range(10):
                    u, v = r*sin(j*tau/10), r*cos(j*tau/10)
                    m.rod((x+.93*u, y+.1, z+.93*v), (x+1.06*u, y+.1, z+1.06*v), .071, m.brass, 5)


def _standard(style, x, y, z, rise):
    """Carved shaft and eight ribs growing from a stepped socle."""
    m.strip((x, y, z), (x, y+rise, z), style.foot,
            [(0, .35), (.13, .33), (.24, .21), (.83, .178), (.95, .29), (1, .32)], 10)
    for level, radius in ((.09, .38), (.24, .275), (.82, .24), (.94, .337)):
        drum(x, z, y+level*rise, .081, radius, style.trim, 10)
    for j in range(8):
        a = tau*j/8
        m.rod((x+.205*sin(a), y+.24*rise, z+.205*cos(a)),
              (x+.183*sin(a), y+.84*rise, z+.183*cos(a)), .052, style.wall, 6)
    _cage(x, y+rise, z, .247, style)


def _pendant(style, x, y, z, links):
    """A lamp suspended on alternating open links."""
    with finish("Alloy"):
        for i in range(links):
            y -= .21
            for s in (-1, 1):
                u, v = (.089*s, 0) if i%2 else (0, .089*s)
                m.rod((x, y+.21, z), (x+u, y+.065, z+v), .031, style.trim, 4)
                m.rod((x+u, y+.065, z+v), (x, y-.08, z), .031, style.trim, 4)
    _cage(x, y-.84, z, .193, style)


def _dial(style, y, radius, count, z=0):
    """Cast gold settings and gem studs separating the rays or planetary stations."""
    with finish("Alloy"):
        for i in range(count):
            a = tau*i/count
            u, v = radius*sin(a), y+radius*cos(a)
            m.strip((u, v, z-.22), (u, v, z+.22), m.brass,
                    [(0, .11), (.21, .165), (.51, .132), (.8, .165), (1, .11)], 8)
            for s in (-1, 1):
                m.rod((u, v, z+.21*s), (u, v, z+.266*s), .089, style.roof, 8)
                with finish("Glow"):
                    taper((u, v, z+.255*s), (u, v, z+.309*s), .071, .027, style.light)
            for s in (-1, 1):
                b = a+s*tau*.5/count
                m.beam((u, v, z+.116), ((radius-.36)*sin(b), y+(radius-.36)*cos(b), z+.119),
                       .071, style.trim)
        orbit(0, y, z+.115, radius-.36, 0, m.brass, .047)


def _reliquary(style):
    # Fluted supports and hanging lamps follow the astronomical divisions.
    count = 8 if style == haven else 12
    for i in range(count):
        a = (i+.5)*tau/count
        x, z = sin(a), cos(a)
        _standard(style, 1.81*x, .54, 1.81*z, 2.01 if style == haven else 2.78)
        m.beam((1.81*x, 2.41, 1.81*z), (x, 3.86, z), .162, style.trim)
        if style == academy and i%3 == 0:
            m.rod((1.52*x, 3.81, 1.52*z), (2.19*x, 3.81, 2.19*z), .071, m.brass)
            _pendant(style, 2.19*x, 3.81, 2.19*z, 4)
    if style == haven:
        _dial(style, 8.44, 2.04, 24)
    else:
        _dial(style, 7.24, 2.49, 24)


def _shrine(style):
    # The jagged violet beacon has a second tier of pointed tracery.
    # Inferno's chains carry offering lamps beneath the fire basket.
    for i in range(8 if style == dungeon else 14):
        a = tau*(i+.5)/8 if style == dungeon else tau*i/14
        x, z = sin(a), cos(a)
        if style == dungeon:
            for sign in (-1, 1):
                b = a+sign*tau/16
                limb([(1.13*x, 5.08, 1.13*z, .079), (1.36*x, 6.35, 1.36*z, .09),
                      (1.29*sin(b), 7.49, 1.29*cos(b), .058),
                      (1.28*sin(b), 7.86, 1.28*cos(b), .074)], style.trim)
            for y in (4.72, 5.39, 6.73, 7.58):
                drum(1.13*x, 1.13*z, y, .113, .165, style.trim, 8)
            _pendant(style, 1.19*x, 4.65, 1.19*z, 5)
        else:
            _pendant(style, 1.69*x, 5.04, 1.69*z, 7)
            for j in range(4):
                y, r = 3.86+j*.37, .62+j*.33
                m.rod((r*x, y, r*z), ((r+.15)*x, y, (r+.15)*z), .093, m.brass)
    for i in range(11 if style == dungeon else 6):
        a = tau*i/(11 if style == dungeon else 6)
        r = 1.86 if style == dungeon else 2.18
        _standard(style, r*sin(a), .49, r*cos(a), 1.63-.48*cos(a))
    if style == dungeon:
        for side in (-1, 1):
            for j in range(4):
                _pendant(style, side*(.44+j*.354), 10.48-j*.478, 0, 4+j)


def _grove(style):
    # Rope-like aerial roots wrap the shrine. Water plants trail from
    # the cradle in the swamp and gold lanterns hang from Sylvan's forks.
    count = 12 if style == sylvan else 8
    for i in range(count):
        a = tau*i/count
        x, z = sin(a), cos(a)
        y = 7.41 if style == sylvan else 5.12
        radius = 1.44 if style == sylvan else 1.72
        if style == sylvan:
            branch = (radius*x, y, radius*z)
            limb([(0, 8.71, 0, .159), (x, 7.96, z, .133), (*branch, .117)], m.post)
            _pendant(style, *branch, 4+i%4)
        else:
            _standard(style, 1.96*x, .34, 1.96*z, 1.64+.43*(1-z))
            _pendant(style, radius*x, y, radius*z, 4+i%4)
        for k in range(2):
            t = a+.69*k
            nodes = [(2.13*x, .22, 2.13*z, .131)]
            for j in range(8):
                angle = t+j*.31
                r = (1.48-.22*j+.029*j*j) if style == swamp else .67+.033*(j-3)**2
                p = (r*sin(angle), .81+j*.54, r*cos(angle))
                nodes.append((*p, .115-.009*j))
                if j%2 == 0:
                    spray(p, tau*.25-angle, .6, -.56, yew)
            limb(nodes, pick((m.bark, m.post)), 7)
        for j in range(9):
            spray((radius*x, y, radius*z), j*2.39, .74, rand(-1.28, .44), yew)


def _seat(style):
    for side in (-1, 1):
        for j in range(6):
            z = -1.84+j*.722
            if style == necropolis:
                _standard(style, side*2.21, .16, z, 2.48-.32*j)
                x, y = side*2.22, 5.21+.664*j
                _pendant(style, x, y, .06, 2+j//2)
                # Bone sockets with engraved bronze bands on the seat back.
                for u, v, w in ((.927, 0, -1.5), (1.69, .67, -1.19), (2, 1.168, -.76)):
                    m.rod((side*u, y-1.98+v, w), (side*(u+.079), y-1.9+v, w+.04),
                          .192, m.brass, 8)
            else:
                x = 1.77*side
                rise = 3.21-.34*j
                _standard(style, x, .65, z, rise)
                m.rod((x, rise+.48, z), (side*.84, 4.46, 0), .162, m.post, 7)
                m.rod((x, rise+.51, z), (side*2.024, rise+1.31, z), .084, m.iron, 6)
                taper((side*2.024, rise+1.31, z), (side*2.13, rise+2.31, z), .166, .014, bone)
                _pendant(style, side*1.93, rise+1.09, z, 6)
    if style == necropolis:
        _dial(style, 5.18, .78, 8, -1.083)
    else:
        for i in range(14):
            x, z = sin(tau*i/14), cos(tau*i/14)
            for y, r in ((7.18, 1.69), (7.94, 1.55), (8.71, 1.05)):
                m.rod((x*r, y, z*r-.11), (x*(r+.09), y, z*(r+.09)-.11), .086, m.brass)


def monument(style):
    if style in (haven, academy):
        _reliquary(style)
    elif style in (dungeon, inferno):
        _shrine(style)
    elif style in (sylvan, swamp):
        _grove(style)
    else:
        _seat(style)
