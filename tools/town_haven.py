"""Haven town screen. Marker space, +Z approach. At 1440p the keep fits
10 × 18 × 7.4 (~240 × 430 px), the guild 5 × 19.5 × 5 (~130 × 510 px).
Target 10,000 triangles, ceiling 20,000 each. See key_haven-1.jpg.
"""
from math import cos, sin, tau

from site_architecture import drum, haven, lancet, orbit, shadow, sunburst, taper
from site_art import finish, m


stone = ("b0a99b", "c6bcaa", "c1bba8", "a49d90")
slate = ("414c59", "4d5663", "56606f", "475060")


def portal(x, z, width, masonry, floor=0):
    """Recessed, iron-bound doors between cut stone jambs."""
    r = width*.5
    y = floor+width*1.28
    for j in range(3):
        m.box(x, floor+.12*j, z+.12, width*1.54-.1*j, .12, .94-.22*j, m.pick(masonry))
    m.box(x, floor+.35, z, width, y-.35-floor, .19, shadow)
    m.rod((x, y, z), (x, y, z+.09), r, shadow, 16)
    for i in range(10):
        dx = (i-4.5)*.09*width
        h = y-floor-.39+((r*.92)**2-dx**2)**.5
        m.box(x+dx, floor+.36, z+.099, width*.086, h, .04, m.pick((m.bark, m.post)))
    for s in (-1, 1):
        for j in range(6):
            m.box(x+s*r*1.12, floor+(y-floor)*j/6, z+.055, r*.30, (y-floor)/6-.014, .31, m.pick(masonry))
        for v in (.35, .75):
            m.box(x+s*r*.55, floor+.28+v*(y-floor), z+.125, r*.67, .1, .05, m.iron)
        latch = floor+(y-floor)*.60
        m.rod((x+s*.2*r, latch, z+.11), (x+s*.2*r, latch, z+.20), .07, m.brass)
    m.arch(x, y, z+.055, r*1.12, 11, masonry, r*.31)


def pennant(x, y, z, length, fabric):
    drum(x, z, y-.14, 1.65, .041, m.iron, 6)
    taper((x, y+1.43, z), (x, y+1.69, z), .079, .012, m.brass)

    def point(t, u):
        return (x+length*t, y+1.38-.61*u-.31*t+.09*sin(t*tau),
                z+.19*sin(t*tau*.89)+.055*t*u)

    for i in range(9):
        a, b = i/9, (i+1)/9
        for u, v, tint in ((0, .39, fabric), (.39, .59, m.brass), (.59, 1, fabric)):
            if i > 5 and tint == m.brass:
                continue
            cloth = [point(a, u), point(a, v), point(b, v), point(b, u)]
            m.face(cloth, tint)
            m.face(cloth[::-1], tint, .68)


def standard(x, y, z, w, drop):
    m.beam((x-.59*w, y, z), (x+.59*w, y, z), .091, m.iron)
    for side in (-1, 1):
        p = x+w*.5*side
        m.face([(x, y, z), (x, y-drop+w*.4, z+.13),
                (p, y-drop, z), (p, y, z)][::side], "f9f2df")
        m.beam((p, y, z), (p, y-drop, z), .047, "ad7c38")
    with finish("Alloy"):
        m.rod((x, y-drop*.37, z+.10), (x, y-drop*.37, z+.17), .235*w, m.brass, 16)
        sunburst(x, y-drop*.37, z+.14, .22*w, .45*w, .058*w, .009)


def lookout(x, z, r, h, rise):
    """A battered drum with a corbelled watch gallery over narrow arrow slits."""
    m.strip((x, 0, z), (x, h, z), haven.wall,
            [(0, 1.12*r), (.23, r), (.79, r), (.85, 1.15*r), (1, 1.15*r)], 12)
    drum(x, z, h*.847, .155, 1.21*r, haven.trim, 12)
    for j in range(12):
        a = (j+.5)*tau/12
        u, v = sin(a), cos(a)
        m.box(x+u*r, .765*h, z+v*r, .21, h*.074, .22, m.pick(stone))
        lancet(x+u*r*1.113, .877*h, z+v*r*1.113, .23*r, .09*h, "523e32", a)
        if j%2 == 0:
            for f in (.30, .58):
                lancet(x+u*r*.967, f*h, z+v*r*.967, .18*r, .11*h, "805840", a)
    for i in range(7):
        a, b = i/7, (i+1)/7
        taper((x, h+rise*a, z), (x, h+rise*b, z), r*1.30*(1-a)**1.17,
              max(.04, r*1.19*(1-b)**1.17), m.pick(slate), 12)
    taper((x, h+rise-.09, z), (x, h+rise+.34, z), .078, .019, m.brass)


def _hoarding(y):
    """A covered timber walk projects from the west wall between the stair turrets."""
    m.box(-2.984, y, -.21, 1.08, .17, 3.79, m.bark)
    m.box(-3.393, y+.14, -.21, .134, .72, 3.68, m.post)
    for j in range(6):
        z = -1.99+j*.717
        m.beam((-2.58, y-1.11, z), (-3.421, y, z), .21, m.post)
        m.box(-3.4, y, z, .181, 1.59, .154, m.timber)
        m.beam((-2.58, y+2.01, z), (-3.6, y+1.548, z), .142, m.bark)
        if j != 5:
            m.beam((-3.409, y+.89, z), (-3.409, y+.89, z+.717), .136, m.timber)
            m.beam((-3.425, y+.12, z), (-3.425, y+.86, z+.717), .127, m.timber)
    for j in range(4):
        x, h = -2.551-j*.274, y+2.174-j*.121
        for i in range(6):
            z = -2.148+i*.651
            m.face([(x, h, z), (x, h, z+.652), (x-.297, h-.092, z+.652),
                    (x-.297, h-.092, z)][::-1], m.pick(slate))


def hall(level=1):
    # The stone solar gains another storey before the high towers are crowned.
    parapet = (7.21, 8.82, 10.83, 10.83)[level-1]
    m.box(0, 0, -.41, 5.28, parapet+1.79, 5.38, "b6ae9f")
    for y, h, w, tint in ((0, .53, 5.72, haven.foot), (3.72, .18, 5.5, haven.trim),
                          (parapet, .23, 5.85, haven.trim), (parapet+.23, 1.51, 5.74, haven.wall),
                          (parapet+1.74, .17, 5.97, haven.foot)):
        m.box(0, y, -.41, w, h, w+.10, tint)
    courses = round(parapet/.542)
    for s in (-1, 1):
        for t in (-1, 1):
            for j in range(courses):
                m.box(2.49*s, j*parapet/courses, -.41+2.55*t, .46, parapet/courses-.017, .45, m.pick(stone))
        for j in range(9):
            k = (j-4)*.635
            m.box(k, parapet-.57, -.41+2.706*s, .31, .62, .43, m.pick(stone))
            m.box(2.66*s, parapet-.57, -.41+k, .43, .62, .31, m.pick(stone))
            lancet(k, parapet+.48, -.41+2.928*s, .315, .99, "553723", tau/4*(1-s))
            lancet(2.88*s, parapet+.48, -.41+k, .315, .99, "553723", tau/4*s)
        for y in (4.38, 7.64):
            if y+2.26 > parapet:
                continue
            for t in (-1, 1):
                lancet(s*1.81+t*.23, y, 2.282, .35, 1.75, "b3743e")
                lancet(2.64*s, y, -.41+t*.92, .48, 1.86, "80523a", s*tau/4)
    portal(0, 2.31, 1.76, stone)
    standard(0, parapet-.24, 2.67, 2.12, parapet-4.54)
    for j in range(9):
        x = (j-4)*.50
        for y in (.63, 1.17, 1.71, 2.25, 2.79, 3.33, 6.44, 9.79):
            if y < parapet-.61 and (y > 4 or abs(x) > 1.31):
                m.box(x, y, 2.28, .484, .33, .072, m.pick(stone))
    eaves = parapet+1.90
    for i in range(10):
        a, b = i/10, (i+1)/10
        m.strip((0, eaves+a*3.48, -.41), (0, eaves+b*3.48, -.41), m.pick(slate),
                [(0, 4.51-4.21*a), (1, 4.36-4.21*b)], 4, tau/8)
    pennant(0, eaves+3.46, -.41, 2.54, "fff4da")
    lookout(4.05, -.68, 1.60, (6.28, 9.38, 10.25, 12.81)[level-1], 3.78)
    lookout(-2.51, -2.37, .88, (8.64, 8.64, 12.95, 12.95)[level-1], 2.32)
    lookout(3.30, 2.25, 1.06, 6.35 if level < 3 else 8.64, 2.28)
    _hoarding(parapet-2.95)


def guild():
    # Narrow shaft, open belfry and brass celestial cage.
    m.strip((0, 0, 0), (0, 11.65, 0), haven.wall,
            [(0, 1.97), (.23, 1.95), (.55, 1.61), (1, 1.61)], 12)
    for y, r, h in ((0, 2.24, .33), (3.33, 1.99, .22), (6.45, 1.78, .29),
                    (11.55, 1.83, .28), (14.44, 1.97, .21), (14.65, 2.24, .27)):
        drum(0, 0, y, h, r, m.pick(stone), 12)
    portal(0, 1.91, 1.33, stone)
    for s in (-1, 1):
        m.beam((1.13*s, 0, 1.69), (1.13*s, 3.34, 1.60), .35, haven.foot)
        taper((1.13*s, 3.34, 1.60), (1.13*s, 4.12, 1.17), .26, .12, m.pick(slate))
        lancet(.29*s, 4.08, 1.79, .41, 1.64, "925831")
        m.beam((.64*s, 3.64, 1.79), (.64*s, 5.89, 1.74), .16, haven.trim)
        m.beam((.64*s, 5.89, 1.74), (0, 6.39, 1.76), .16, m.pick(slate))
    for s in (-1, 1):
        lookout(1.63*s, .14, .61, 5.53, 1.57)
    standard(0, 11.51, 1.74, 1.33, 4.15)
    for i in range(12):
        a = tau*i/12
        x, z = sin(a), cos(a)
        if i not in (0, 11):
            b = a+tau/24
            lancet(1.56*sin(b), 8.03, 1.56*cos(b), .39, 1.68, "713d28", b)
        m.strip((1.53*x, 11.81, 1.53*z), (1.53*x, 14.51, 1.53*z), m.pick(stone),
                [(0, .22), (.11, .13), (.74, .13), (.94, .36), (1, .39)], 8)
        m.beam((1.51*x, 13.77, 1.51*z), (2.03*x, 14.74, 2.03*z), .17, haven.foot)
        m.box(2.01*x, 14.9, 2.01*z, .23, .86, .23, haven.wall)
        taper((2.01*x, 15.74, 2.01*z), (2.01*x, 16.09, 2.01*z), .148, .023, m.brass)
        m.beam((2.01*x, 15.56, 2.01*z), (2.01*sin(a+tau/12), 15.56, 2.01*cos(a+tau/12)),
               .115, haven.trim)
    with finish("Alloy"):
        drum(0, 0, 14.91, 1.01, .17, m.brass)
        for angle in (.04, 1.32, 2.39):
            orbit(0, 17.33, 0, 1.73, angle, "a77b40", .074)
    with finish("Glow"):
        m.strip((0, 16.35, 0), (0, 18.31, 0), "388eff",
                [(0, .16), (.14, .68), (.35, .94), (.51, 1), (.68, .93), (.87, .67), (1, .16)], 12)
        taper((0, 19.06, 0), (0, 19.48, 0), .104, .019, "90e5ff")


BUILDINGS = {"town-hall": hall, "mage-guild": guild}
