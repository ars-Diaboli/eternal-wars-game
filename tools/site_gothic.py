"""Masonry, traceries and sunken burial grounds shared by the haunted banks."""
from math import cos, sin, tau

from site_art import finish, m, pick, rand
from site_architecture import lancet, shadow
from site_prison import forging


ashlar = ("a49d8e", "b6ac98", "958e84", "a49a85", "87827b")
iron = ("453f3d", "554d49", "615851", "363337")


def precinct():
    # Keep the cobbles low throughout the rider's approach. Subsidence leaves
    # exposed shoulders and irregular mossy edges on both sides.
    for i in range(7):
        joint = rand(-.105, .105)
        for s in (-1, 1):
            w = rand(.288, .356)-s*joint
            m.box(joint+s*w*.5, 0, -.092+.152*i, w, .073-.007*i, .147, pick(ashlar), .04)
    with finish("Earth"):
        for s in (-1, 1):
            m.strip((s*.979, 0, .34), (s*.979, .072, .34), "705e49",
                    [(0, .447), (1, .412)], 12, rough=.057, aspect=1.27)
            for i in range(22):
                a = tau*i/22
                x, z = s*(.97+.397*cos(a)), .351+.492*sin(a)
                m.rubble(x, 0, z, rand(.073, .119), rand(.073, .158), pick(m.moss))


def pointed_gate(radius, spring, z, glow):
    """Recessed grille below two orders of voussoirs and an outer hood mould."""
    m.box(0, .015, z, 2*radius, spring, .043, shadow)
    for s in (-1, 1):
        def point(t, r, depth):
            return s*r*(2*cos(t*tau/6)-1), spring+1.57*r*sin(t*tau/6), z+depth
        for j in range(7):
            a, b = j/7, (j+1)/7
            m.face([(0, spring, z+.019), point(a, radius, .019), point(b, radius, .019)][::s], shadow)
            for r, size, offset in ((radius, .079, .053), (radius+.084, .104, .082)):
                m.beam(point(a, r, offset), point(b, r, offset), size, pick(ashlar), 1.53)
        for j in range(5):
            m.box(s*(radius+.073), spring*j/5, z+.042, .165, spring/5, .164, pick(ashlar), .029)
        m.strip((s*radius, .027, z+.114), (s*radius, spring, z+.114), ashlar[1],
                [(0, .064), (.17, .067), (.22, .042), (.82, .042), (.91, .068), (1, .069)], 7)
        with finish("Alloy"):
            forging([point(i/9, radius+.14, .121) for i in range(10)], (0, 0, 1), .019, pick(iron))
            for i in range(4):
                x = s*radius*(i+.48)/4
                top = spring+1.57*radius*(1-((1+abs(x)/radius)/2)**2)**.5
                m.box(x, .027, z+.042, .024, top-.032, .027, pick(iron))
    for y in (.142, spring*.78):
        m.box(0, y, z+.057, 2*radius, .031, .031, m.iron)
    lancet(0, spring*.41, z+.016, radius, .42, glow)
    m.strip((0, spring+1.2*radius, z+.112), (0, spring+1.4*radius+.171, z+.112),
            ashlar[1], [(0, .042), (.74, .093), (1, .073)], 5)


def creeper(x, y, z, length):
    """Clinging ivy on lee sides of the old masonry."""
    with finish("Earth"):
        for i in range(10):
            x += rand(-.029, .029)
            for s in (-1, 1):
                w = rand(.044, .108)*(1-i*.051)
                h = y-i*length/10
                a = (x, h, z)
                b = (x+s*w, h-.063, z+.037)
                c = (x+s*w*.56, h-.017, z+.053)
                d = (x+s*w*.27, h-.084, z+.031)
                m.face([a, d, b, c][::s], pick(("52603b", "5d7041", "79884b")))


def gable(y, rise, width, tint, glass):
    """Transverse gable and a spoke window, set over the pointed door."""
    m.box(0, y-.224, -.349, width, .224, .407, tint)
    m.face([(-width/2, y, -.145), (width/2, y, -.145), (0, y+rise, -.145)], tint)
    for s in (-1, 1):
        x = s*width*.5
        m.face([(x, y, -.145), (0, y+rise, -.145),
                (0, y+rise, -.56), (x, y, -.56)][::s], "414350")
        for i in range(7):
            t = i/7
            m.beam((x*t, y+rise*(1-t), -.141), (x*(t+1/7), y+rise*(1-t-1/7), -.141),
                   .069, pick(ashlar), 1.49)
    h = y+rise*.214
    for z, r, c in ((-.139, .154, shadow), (-.112, .117, glass)):
        with finish("Weathered" if c == shadow else "Glow"):
            m.rod((0, h, z-.026), (0, h, z+.013), r, c, 14)
    for j in range(10):
        a = j*tau/10
        m.rod((0, h, -.094), (.134*cos(a), h+.134*sin(a), -.094), .015, ashlar[2], 4)
    m.rod((0, h, -.123), (0, h, -.075), .046, m.brass)
    m.box(0, y+rise, -.151, .034, .195, .037, m.iron)
    m.box(0, y+rise+.112, -.151, .149, .029, .036, m.iron)


def grille(s, height):
    with finish("Alloy"):
        for i in range(9):
            x = s*(.604+i*.095)
            top = height+.128*(1-i/8)**2
            m.strip((x, .036, .822), (x, top, .822), pick(iron),
                    [(0, .021), (.75, .018), (.828, .044), (1, .005)], 4)
            if i:
                forging([(x-s*.095*t, top*(.55+.149*sin(t*tau/2)), .822)
                         for t in (0, .23, .5, .77, 1)], (0, 0, 1), .009, pick(iron), 4)
        for y in (.104, height*.635):
            m.box(.984*s, y, .822, .811, .032, .029, pick(iron))


def burial(x, z, cross):
    tilt = rand(-.075, .075)
    h = rand(.243, .435)
    m.box(x, .038, z, .268, .085, .322, pick(ashlar), .052)
    m.box(x, .112, z, .185, .031, .247, pick(ashlar), .033)
    if cross:
        m.beam((x, .106, z-.141), (x+tilt, h+.187, z-.141), .071, pick(ashlar))
        m.beam((x+tilt-.101, h+.039+tilt*.23, z-.141),
               (x+tilt+.101, h+.039-tilt*.23, z-.141), .067, pick(ashlar))
    else:
        m.strip((x, .109, z-.137), (x+tilt, h+.136, z-.137), pick(ashlar),
                [(0, .136), (.76, .13), (.92, .091), (1, .051)], 4, tau/8, .048, .447)
        for i in range(3):
            m.box(x+tilt*(.33+.13*i), .108+h*(.33+.134*i), z-.094,
                  rand(.076, .135), .013, .021, "5b564b")
    with finish("Earth"):
        for i in range(4):
            m.rubble(x+rand(-.123, .123), .067, z+rand(-.102, .127), .067, .099, pick(m.moss))
