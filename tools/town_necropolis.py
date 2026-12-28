"""Town camera, 1440p. Keep ~340 × 450 px, Amplifier ~128 × 610 px.

Allow 10k triangles each at the opening view, 20k maximum per plot.
The keep fits between the fort's walls. The Amplifier owns the skyline.
"""
from math import cos, sin, tau

from site_architecture import drum, lancet, necropolis, shadow, taper
from site_art import finish, m


ASHLAR = ("606069", "5a5960", "727077", "66666b", "696869")
CAPS = ("767477", "848184", "87817c", "787779")
BASALT = ("42444a", "53555a", "515156", "47474c")


def _weather(x, z, w, top, stone):
    """Broken runs of exposed ashlar where the lime wash has flaked off."""
    for angle in (0, -tau/4, tau/4):
        u, v = sin(angle), cos(angle)

        def wall(s, y, d):
            return x+v*s+u*(w*.5+d), y, z-u*s+v*(w*.5+d)

        for row in range(13):
            low = top-1.07-.43*(row+1)
            for j in range(4):
                a = w*((j+.44*(row % 2))/4-.5)
                b = min(a+w*.235, w*.5-.02)
                if a < .29 and b > -.29 or m.rand(0, 1) < .29:
                    continue
                y = low+m.rand(.01, .06)
                d = m.rand(.016, .047)
                m.face([wall(a, y, d), wall(b, y, d), wall(b, low+.411, 0), wall(a, low+.397, 0)],
                       stone, m.rand(.71, 1.21))
                m.face([wall(a, y, 0), wall(b, y, 0), wall(b, y, d), wall(a, y, d)], stone, .52)


def _battlements(x, z, width, top):
    """Square machicolations set out on projecting corbels."""
    for y, overhang, h, pigment in ((top-1, .2, .22, necropolis.foot),
                                   (top-.8, .51, .55, m.pick(ASHLAR)),
                                   (top-.25, .6, .25, m.pick(CAPS))):
        m.box(x, y, z, width+overhang, h, width+overhang, pigment)
    m.box(x, top, z, width-.37, .015, width-.37, shadow)
    count = round(width/1.05)
    pitch = (width+.08)/count
    for s in (-1, 1):
        for i in range(count):
            u, v = s*(width+.08)/2, s*pitch*(i-count/2)
            for dx, dz in ((u, v), (-v, u)):
                a, b = x+dx, z+dz
                m.box(a, top, b, .56, m.rand(.67, .85), .56, m.pick(ASHLAR), .037)
                m.box(a, top-1.6, b, .44, .85, .44, m.pick(ASHLAR))


def _tower(x, z, w, top):
    stone = m.pick(ASHLAR)
    m.box(x, 0, z, w, top-.91, w, stone)
    _weather(x, z, w, top, stone)
    for h in (.06, 3.78, top-4.34):
        m.box(x, h, z, w+.24, .24, w+.24, m.pick(CAPS))
    for s in (-1, 1):
        for t in (-1, 1):
            # Alternating quoins break up the arrises without tiling the entire wall.
            for j in range(8):
                length = .69 if j % 2 else .45
                m.box(x+s*(w/2-.16), j*.57, z+t*(w/2-.16),
                      length, .56, 1.14-length, m.pick(ASHLAR))
    for side in (-1, 0, 1, 2):
        angle = side*tau/4
        u, v = sin(angle), cos(angle)
        for y in (top-3.85, top-7.66):
            lancet(x+u*w/2, y, z+v*w/2, .47, 1.85,
                   "457180" if y > top-4 and side == 0 else "111116", angle)
            m.box(x+u*w/2, y-.1, z+v*w/2, .18+.5*abs(v), .12, .18+.5*abs(u), m.pick(CAPS))
            for s in (-1, 1):
                a, b = x+u*w/2+s*v*.29, z+v*w/2-s*u*.29
                m.box(a, y, b, .12, 1.39, .12, m.pick(CAPS))
                m.beam((a, y+1.39, b), (x+u*w/2, y+1.95, z+v*w/2), .12, stone)
    _battlements(x, z, w, top)


def _banner(x):
    m.rod((x-.93, 10.1, 4.27), (x+.93, 10.1, 4.27), .066, m.iron, 6)

    def fold(i, drop):
        t = i/10
        return (x+1.49*(t-.5)-.27*drop**2,
                10.1-drop*(5.17+1.56*abs(t-.46)+.21*cos(11*i)),
                4.3+.12*cos(t*16+drop)+.26*drop)
    for i in range(10):
        for row in range(4):
            a, b = row/4, (row+1)/4
            panel = [fold(i, a), fold(i, b), fold(i+1, b), fold(i+1, a)]
            m.face(panel, "aca5a0", .99-.41*a)
            m.face(panel[::-1], "84807f")


def _gate():
    for j in range(10):
        m.box(0, 0, 7.52-j*.355, 4.1, .18*(j+1), .36, m.pick(CAPS))
    for s in (-1, 1):
        x = 2.26*s
        m.beam((x, .67, 7.69), (x, 2.55, 4), .45, m.pick(CAPS))
        for j in range(5):
            m.box(x, 0, 7.31-j*.7, .52, .72+j*.36, .694, m.pick(ASHLAR))
        m.box(x, 0, 3.86, .81, 10.51, .69, m.pick(ASHLAR))
        m.box(x, 9.88, 3.86, 1.13, .52, .92, m.pick(CAPS))
        _banner(x)
        for r, width in ((1.59, .38), (1.39, .16)):
            m.box(r*s, 1.79, 4, width, 3.65, .49, m.pick(CAPS))
            prev = (r*s, 5.44, 4)
            for u, v in ((.93, .32), (.71, .61), (.39, .82), (0, 1)):
                p = (r*s*u, 5.44+v*r*1.35, 4)
                m.beam(prev, p, width, m.pick(CAPS), .49/width)
                prev = p
    with finish("Timber"):
        for j in range(-5, 6):
            m.box(.24*j, 1.77, 3.96, .233, 5.48-.163*abs(j)-.037*j*j, .13,
                  m.pick(("352e2e", "443b39", "352f31")))
    with finish("Alloy"):
        for y in (2.32, 4.27, 5.26):
            m.box(0, y, 4.04, 2.55, .141, .077, "685b58")
    # One worn death's head on the gatehouse, below the battlement.
    m.strip((0, 7.72, 4.06), (0, 9.62, 4.06), "aba296",
            [(0, .35), (.33, .47), (.46, .83), (.78, .76), (1, .43)], 9, aspect=.68)
    for x in (-.34, .34):
        m.rod((x, 8.76, 4.26), (x, 8.73, 4.61), .235, shadow, 7)
    taper((0, 8.21, 4.35), (0, 8.58, 4.58), .16, .025, shadow, 4)
    for j in range(-2, 3):
        m.box(j*.116, 7.72, 4.32, .097, .33, .19, m.pick(CAPS))


def hall(level=1):
    """Overlapping inner wards behind the gatehouse, stepping up to the east."""
    m.box(0, 0, .4, 10.15, 10.8, 7.03, necropolis.wall)
    for y in (3.18, 9.73, 10.72):
        m.box(0, y, .4, 10.48, .29, 7.24, m.pick(ASHLAR))
    for i in range(-3, 4):
        m.box(.99*i, 11, 3.75, .59, m.rand(.63, .77), .53, m.pick(CAPS))
        m.box(.99*i, 9.3, 3.88, .37, .62, .39, m.pick(ASHLAR))
    for x in (-3.83, 4.02):
        _tower(x, 3.21, 2.95, 12.98 if x < 0 else 13.79)
    # Build up the western ward first. Only the Capitol has the high square donjon.
    _tower(-3.01, -1.72, 4.37, 11.31 if level == 1 else 15.03)
    _tower(1.95, -1.28, 5.39, (11.8, 13.41, 16.3, 18)[level-1])
    # Corbelled galleries project from the tall south towers, casting a dark
    # broken band around the flanks below the machicolations.
    for s, x, y in ((-1, -5.305, 8.44), (1, 5.495, 9.25)):
        m.box(x+s*.21, y, 3.21, .71, .22, 2.67, m.pick(CAPS))
        for i in range(-2, 3):
            z = 3.21+.53*i
            m.beam((x, y-.72, z), (x+s*.49, y, z), .201, m.pick(ASHLAR))
            m.box(x+s*.46, y+.19, z, .181, .76, .2, m.pick(ASHLAR))
        m.box(x+s*.46, y+.95, 3.21, .241, .14, 2.51, m.pick(CAPS))
        for z in (2.68, 3.74):
            lancet(x, y+.22, z, .4, 1.89, "15212b", s*tau/4)
    _gate()


def amplifier():
    """A narrow seam of light between successively taller blades of basalt."""
    for j in range(5):
        drum(0, -.17, j*.28, .29, 2.31-.16*j, m.pick(ASHLAR), 12)
    for j in range(6):
        m.box(0, 0, 2.36-j*.192, 1.55, .231*(j+1), .214, m.pick(CAPS))
    m.strip((0, 1.34, 0), (0, 21.76, 0), "202430",
            [(0, 1.52), (.28, 1.16), (.65, .77), (1, .32)], 8, tau/16)
    for i in range(8):
        a = (i+.5)*tau/8

        def at(r, y):
            return r*sin(a), y, r*cos(a)

        for k, (radius, top, width) in enumerate(((1.19, 21.91, .49), (1.49, 16.4, .44),
                                                  (1.76, 10.44, .41), (2.02, 6.09, .27))):
            # The outer teeth are separated from the shaft above their buttresses.
            top -= (i % 2)*(.61+1.03*k)
            end = radius*(.225+.19*k)
            base = .41 if k > 1 else 1.36
            m.strip(at(radius, base), at(end, top), m.pick(BASALT),
                    [(0, width), (.23, .86*width), (.78, .56*width),
                     (.82, .64*width), (.91, .46*width), (1, .014)], 5, a)
            for t in (.27, .61, .8):
                r = radius+(end-radius)*t
                h = base+(top-base)*t
                x, _, z = at(r, h)
                drum(x, z, h, .16, width*(1.13-.5*t), m.pick(ASHLAR), 6)
            m.beam(at(radius+.85*width, base+.16), at(end+.47*width, top-.91),
                   .102 if not k else .077, necropolis.wall)
        a -= tau/16
        with finish("Glow"):
            for start, end in ((1.5, 5.61), (6.14, 8.47), (12.74, 15.21), (18.92, 20.48)):
                m.beam(at(1.49-.053*start, start), at(1.49-.053*end, end),
                       .107 if start < 7 else .064, "5bb3cb")
    with finish("Glow"):
        m.strip((0, 20.77, 0), (0, 22.97, 0), necropolis.light,
                [(0, .27), (.36, .44), (.54, .33), (1, .007)], 7)
    # Split iron collars pin the teeth to the obelisk where they converge.
    for y, r in ((5.83, 1.73), (11.18, 1.24)):
        with finish("Alloy"):
            drum(0, 0, y, .21, r, "49484c", 12)
            for j in range(8):
                a = j*tau/8
                x, z = (r-.052)*sin(a), (r-.052)*cos(a)
                m.box(x, y-.13, z, .293, .49, .293, "817873")


BUILDINGS = {"town-hall": hall, "necromancy-amplifier": amplifier}
