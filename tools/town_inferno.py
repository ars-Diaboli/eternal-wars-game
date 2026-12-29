"""Inferno town shot. +Y up, +Z to the stairs, ground at the plot origin.

2560×1440, citadel 11.77×26×11.20 m (~290×640 px), stepped furnace
11.2×12×11.2 m (~290×365 px). Target 10k triangles each, cap 20k each.
Leave the air above the fire empty for smoke. The curtain belongs to the fort.
"""
from math import asin, cos, sin, tau

from site_architecture import drum, lancet, shadow, taper
from site_art import finish, m


BASALT = ("423c42", "554e50", "484044", "50484a", "3e393e", "423e44")
IRON, BRONZE, EDGE = "302e35", "a06b41", "c88e54"


def flame(x, y, z, size):
    """Twisting tongues rising out of a bed of hot coals."""
    with finish("Flame"):
        for j in range(9):
            angle = j*tau/9
            u, v = cos(angle)*.64, sin(angle)*.64
            h = m.rand(1.2, 2.98)
            for k, colour in enumerate(("f8621d", "ffb236")):
                w = .96+.18*k
                a = (x+u*size*w, y, z+v*size*w)
                b = (x+(u*.65+.27)*size, y+h*size*(1-.63*k), z+v*size*.72)
                m.strip(a, b, colour, [(0, .34*size), (.37, .31*size),
                                       (.66, .16*size), (1, .01*size)], 5, rough=.23)
        m.strip((x, y, z), (x+.18*size, y+size*3.54, z-.12*size), "ff9428",
                [(0, .45*size), (.4, .39*size), (.72, .18*size), (1, .02*size)], 7, rough=.26)


def brazier(x, y, z):
    with finish("Alloy"):
        m.strip((x, y, z), (x, y+.62, z), BRONZE,
                [(0, .21), (.25, .127), (.63, .112), (1, .31)], 8)
        drum(x, z, y+.6, .076, .31, IRON, 8)
    with finish("Flame"):
        m.strip((x, y+.66, z), (x+.04, y+1.23, z), "ff932d",
                [(0, .213), (.31, .178), (1, .02)], 6, rough=.11)


def sickle(x, y, z, h, reach):
    """A continuous curved blade above each buttressed tower, all cutting east."""
    def edge(t, j):
        u = 1-cos(t*1.53)
        v = sin(t*1.53)
        r = 1.48*(1-t**1.4)+.007
        # Turn the section with the blade. Keep the end sharp in profile.
        a = j*tau/8
        return (x+u*reach+r*cos(a)*(1-t), y+v*h-r*cos(a)*t, z+.81*r*sin(a))

    colours = ("302e35", "48444a", "353237", "24232a", "292832", "3d3840", "242229", "413b40")
    for i in range(13):
        a, b = i/13, (i+1)/13
        for j in range(8):
            m.face([edge(a, j), edge(b, j), edge(b, j+1), edge(a, j+1)], colours[j])
        with finish("Alloy"):
            m.beam(edge(a, 3), edge(b, 3), .13*(1-a), BRONZE)
            m.beam(edge(a, 0), edge(b, 0), .091*(1-a), "938177")
            if i in (1, 5):
                for j in range(8):
                    m.rod(edge(a, j), edge(a, j+1), .044, "726151", 4)


def hall(level=1):
    # Three ascending ribs. The differently sized blades lean out over the gallery roof.
    for x, z, h, rise, reach in ((-3.77, -1.72, 15.63, 6.69, 5.15),
                                (-.29, -2.51, 14.89, 5.82, 4.53),
                                (3.29, -2.78, 13.42, 5.22, 2.44)):
        # One vent after another retakes the skyline. Leave the low city
        # with a line of open furnaces before the great sickles are forged.
        h -= (4-level)*(1.23 if x < -1 else .79)
        m.box(x, 0, z, 3.34, h, 3.53, m.pick(BASALT))
        for s in (-1, 1):
            for t in (-1, 1):
                u, v = x+s*1.52, z+t*1.62
                m.box(u, 0, v, .53, h+.61, .54, IRON)
                taper((u, h+.56, v), (u, h+2, v), .319, .012, "4c4140", 5)
        for f in (.76, .93, 1):
            m.box(x, h*f-.25, z, 3.73, .25, 3.91, "716059")
        for k in range(3):
            lancet(x+.74*(k-1), h-3.21, z+1.773, .5, 1.89, "f0682b")
        if level >= (2 if x < -1 else 3 if x < 1 else 4):
            sickle(x, h-.04, z, rise*(.54+.115*level), reach*(.54+.115*level))
        else:
            m.strip((x, h, z), (x, h+1.67, z), IRON,
                    [(0, 1.44), (.47, 1.03), (.91, 1.27), (1, 1.31)], 10)
            drum(x, z, h+1.58, .12, 1.31, BRONZE, 10)
            with finish("Glow"):
                drum(x, z, h+1.7, .019, 1.04, "bc461a", 10)

    m.box(0, 0, .37, 10.77, 9.33, 5.07, "39343a")
    m.box(0, 0, 1.59, 6.04, 12.21, 3.53, "494246")
    for s in (-1, 1):
        # Tower quoins, narrow hot windows, broken corbel bands and pennants.
        for x, h, z in ((5.27*s, 9.23, 2.96), (2.79*s, 12.33, 3.46)):
            m.box(x, 0, z, .863, h+.48, .804, IRON)
            for j in range(8):
                m.box(x, h*j/8, z, .91, h/8-.04, .85, m.pick(BASALT))
            for y in (h*.48, h-.7, h+.32):
                m.box(x, y, z, 1.09, .178, 1.089, "786151")
            taper((x, h+.41, z), (x, h+2.42, z), .51, .013, IRON, 5)
            with finish("Alloy"):
                m.rod((x, h+.52, z), (x, h+.68, z), .481, BRONZE, 6)
            m.rod((x-.59, h-.98, z+.49), (x+.59, h-.98, z+.49), .071, BRONZE, 6)
            for j in range(8):
                def hem(k, f):
                    u = k/8-.5
                    return x+.88*u, h-1-f*(3.46-1.42*abs(u)), z+.54+.08*sin(k*1.68)+f*.21
                m.face([hem(j, 0), hem(j, 1), hem(j+1, 1), hem(j+1, 0)],
                       BRONZE if j in (0, 7) else "812c2e")
        for y in (4.81, 8.82):
            m.box(4.14*s, y, 2.76, 2.26, .21, .94, "6c5650")
            m.box(5.24*s, y, .21, .52, .21, 5.01, "71615a")
        for j in range(5):
            lancet(5.39*s, 5.51, -1.49+.91*j, .578, 2.34, "d85023", s*tau/4)
            m.box(s*5.21, 9.31, -1.68+j, .51, .48, .52, m.pick(BASALT))
            z = -1.945+.91*j
            m.box(s*5.39, .03, z, .392, 4.87, .28, IRON)
            m.box(s*5.41, 4.41, z, .56, .28, .4, "816454")
            lancet(5.39*s, 1.07, z+.455, .49, 2.54, "b73e1c", s*tau/4)
        for y in (.63, 3.97):
            m.box(s*5.55, y, .21, .19, .23, 4.93, BRONZE)
        for j in range(2):
            lancet(s*(3.68+.72*j), 5.41, 2.912, .61, 2.59, "ff6823")
        for j in range(7):
            m.box(s*2.08, .95+j*1.11, 3.63, .554, 1.097, .76, m.pick(BASALT), .021)
        brazier(s*2.03, 2.14, 4.81)
        m.box(s*2.03, 0, 4.81, .78, 2.14, .78, "524747")

    # Pointed double doors behind riveted bronze leaves.
    m.box(0, 8.64, 3.45, 5.78, .304, .54, "68524a")
    m.box(0, 11.87, 3.45, 5.78, .32, .59, "776053")
    for j in range(7):
        lancet((j-3)*.65, 9.23, 3.36, .51, 2.08, "ff6b22")
        m.box((j-3)*.65, 12.16, 3.31, .381, .41, .5, m.pick(BASALT))
    for j in range(9):
        m.box(0, 0, 5.453-.232*j, 3.29, (j+1)*.178, .236, m.pick(BASALT))
    for s in (-1, 1):
        m.face([(0, 1.54, 3.54), (s*1.86, 1.54, 3.54), (s*1.86, 6.05, 3.54),
                (0, 7.92, 3.54)][::s], "503531")
        with finish("Alloy"):
            for u, y in ((0, 7.97), (1.63, 6.29), (1.84, 6.12)):
                m.box(u*s, 1.58, 3.58, .12, y-1.58, .19, BRONZE)
            for k in range(6):
                m.beam((k*.312*s, 7.97-k*.312, 3.62), ((k+1)*.312*s, 7.97-(k+1)*.312, 3.62),
                       .32, m.pick((EDGE, BRONZE)), 1.31)
            for j in range(9):
                m.rod((s*1.63, 1.92+j*.49, 3.63), (s*1.63, 1.92+j*.49, 3.75), .072, EDGE, 6)
            for sign in (-1, 1):
                for k in range(6):
                    def curl(i):
                        return s*(.33+1.01*sin(i*.431)), 4.18+sign*i*.354, 3.67
                    m.beam(curl(k), curl(k+1), .11, EDGE)
            m.rod((s*.44, 4.21, 3.56), (s*.44, 4.21, 3.78), .239, BRONZE)


def altar():
    """Battered masonry, sulphur on the lips, fire visible through the top grate."""
    for layer, r in enumerate((5.52, 4.17, 2.87)):
        base = layer*2.5
        # Keep a notch down the front for the stair. Each ring meets the next
        # exactly, including the points where the masonry meets the stringers.
        def corner(row, index, h):
            radius = r-.117*row
            start = asin(.94/radius)
            a = start+index*(tau-2*start)/16
            return sin(a)*radius, h, cos(a)*radius

        for k in range(5):
            y = base+.5*k
            for j in range(16):
                tint = m.pick(BASALT)
                p, q = corner(k, j, y), corner(k, j+1, y)
                u, v = corner(k+1, j, y+.482), corner(k+1, j+1, y+.482)
                m.face([p, q, v, u], tint)
                m.face([u, v, corner(k+1, j+1, y+.5), corner(k+1, j, y+.5)], IRON)
                if k == 4:
                    m.face([u, v, (0, y+.482, 0)], tint, 1.28)
        # Recessed flues between the sulphur-streaked courses let the
        # furnace glow through without turning whole masonry bands orange.
        for j in (1, 3, 6, 9, 12, 14):
            def vent(i, t, f):
                a, b = corner(i, j, base+i*.5), corner(i, j+1, base+i*.5)
                return ((a[0]+(b[0]-a[0])*t)*f, a[1], (a[2]+(b[2]-a[2])*t)*f)
            m.face([vent(1, .21, 1.018), vent(1, .79, 1.018),
                    vent(3, .79, 1.018), vent(3, .21, 1.018)], shadow)
            with finish("Glow"):
                for u in (.29, .45, .61):
                    m.face([vent(1.13, u, 1.024), vent(1.13, u+.09, 1.024),
                            vent(2.61, u+.09, 1.024), vent(2.61, u, 1.024)], "ac3617")
            m.beam(vent(3, .16, 1.012), vent(3, .84, 1.012), .142, IRON)
        for j in range(10):
            z = r-.02-j*.132
            m.box(0, base, z, 1.74, (j+1)*.25, .161, m.pick(BASALT))
            for s in (-1, 1):
                m.box(1.02*s, base, z-.06, .31, .283+(j+1)*.237, .148, "635151")
        if layer:
            for j in range(53):
                a = m.rand(.58, tau-.58)
                d = r-m.rand(.58, .91)
                m.rubble(sin(a)*d, base+2.39, cos(a)*d, m.rand(.09, .273), m.rand(.11, .33),
                         m.pick(("cc993a", "a67a35", "debb54", "89724c")))
    for s in (-1, 1):
        brazier(1.49*s, 2.46, 4.4)
        brazier(1.41*s, 4.96, 3.11)
    with finish("Alloy"):
        drum(0, 0, 7.46, .22, 1.76, BRONZE, 16)
        drum(0, 0, 7.66, .4, 1.68, IRON, 16)
        for i in range(10):
            a = (i+.5)*tau/10
            taper((1.67*sin(a), 7.45, 1.67*cos(a)), (1.22*sin(a), 9.24, 1.22*cos(a)),
                  .236, .061, "584744", 5)
    with finish("Glow"):
        drum(0, 0, 8.03, .106, 1.48, "e34914", 16)
    flame(0, 8.11, 0, 1.07)


BUILDINGS = {"town-hall": hall, "altar-of-brimstone": altar}
