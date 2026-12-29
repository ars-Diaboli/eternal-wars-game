"""Dungeon town at 1440p. Citadel ~220 × 580 px, Mana Spring ~175 × 450 px.

Target 10k triangles per opening view model, hard limit 20k per plot.
Leave clearance over the tallest pinnacle under the cavern ceiling.
"""
from math import cos, sin, tau

from site_architecture import drum, dungeon, lancet, shadow, taper
from site_art import finish, m


SLATE = ("484653", "565360", "504f60", "4f4b60", "5a5866")
SILVER = "b0a7a5"
BLACK = "282733"


def _needle(x, z, y, h, r):
    """Flared slate waist with a tarnished silver ferrule."""
    m.strip((x, y, z), (x, y+h, z), BLACK,
            [(0, r), (.27, .61*r), (.31, .69*r), (.73, .24*r), (1, .013)], 6)
    with finish("Alloy"):
        drum(x, z, y+.285*h, .06, .71*r, SILVER, 6)


def _spire(x, z, radius, base, roof, tip, levels):
    # Eight flat bays, with long tracery between the points of the crown.
    h = roof-base
    m.strip((x, base, z), (x, roof, z), m.pick(SLATE),
            [(0, radius*1.08), (.14, radius), (.918, radius), (1, radius*1.11)], 8, tau/16)
    drum(x, z, roof-.08, .15, radius*1.15, dungeon.trim, 8)
    for level in range(levels):
        y = base+level*h/levels
        drum(x, z, y, .21, radius*1.13, dungeon.foot, 8)
        for i in range(-2, 3):
            a = i*tau/8
            u, v = sin(a)*radius, cos(a)*radius
            lancet(x+u*.927, y+h*.168/levels, z+v*.927, .51*radius, h*.723/levels,
                   m.pick(("a776d7", "70568c", "8551ae", "392d54")), a)
    _needle(x, z, roof, tip-roof, radius*1.06)
    for i in range(8):
        a = (i+.5)*tau/8
        u, v = x+radius*sin(a), z+radius*cos(a)
        m.strip((u, base, v), (u, roof, v), dungeon.foot,
                [(0, .173*radius), (.76, .115*radius), (.95, .15*radius), (1, .195*radius)], 5)
        if i % 2 == 0 or levels > 1:
            _needle(u, v, roof, (tip-roof)*(.47+.18*(i % 2)), radius*.193)
        m.rod((u, roof-.57, v), (u, roof-.42, v), .163*radius, SILVER, 5)


def _porch():
    """Tall nested pointed arches, lit from within, between two torches."""
    for j in range(5):
        m.box(0, 0, 3.74-j*.215, 3.49, .177*(j+1), .25, m.pick(SLATE))
    for x in range(-5, 6):
        u = x*.206
        m.box(u, .87, 2.657, .192, 7.43-1.47*abs(u)-.91*u*u, .16, shadow)
        if abs(x) < 4:
            with finish("Glow"):
                m.box(u, .91, 2.765, .055, 4.12-abs(u)*3.2, .08, "c470ef")
    for side in (-1, 1):
        for r, z, width, colour in ((1.14, 2.83, .21, dungeon.trim), (1.4, 2.87, .32, BLACK),
                                    (1.59, 2.98, .094, SILVER)):
            u = side*r
            drum(u, z, .77, 4.4, width*.6, colour, 6)
            for y in (.8, 4.93):
                drum(u, z, y, .29, width*.95, colour, 6)
            prev = (u, 5.17, z)
            for a, b in ((.93, .26), (.71, .48), (.29, .75), (0, 1)):
                p = (a*u, 5.17+2.92*r*b, z)
                m.beam(prev, p, width, colour, 1.53)
                prev = p
        x = side*2.21
        with finish("Alloy"):
            m.strip((x, 0, 3.22), (x, 3.42, 3.22), "847986",
                    [(0, .38), (.24, .26), (.29, .33), (.87, .17), (1, .46)], 8)
        with finish("Flame"):
            for i in range(3):
                u = x+.18*(i-1)
                m.strip((u, 3.42, 3.22), (u+.16, 4.78-.63*abs(i-1), 3.22), "ff9549",
                        [(0, .14), (.24, .21), (1, .008)], 5)
        for u in (-1, 1):
            m.beam((x, 6.12, 2.78), (x+.334*u, 7.13, 2.78), .082, SILVER)
            m.beam((x, 7.85, 2.78), (x+.334*u, 7.13, 2.78), .082, SILVER)
        m.box(x, 5.05, 2.69, .94, 4.26, .101, "483565")


def hall(level=1):
    """Five crowns over a stair cut into the crag."""
    m.box(0, 0, -.16, 6.29, 11.84, 5.61, dungeon.wall)
    for y in (.037, 4.88, 9.39, 11.54):
        m.box(0, y, -.16, 6.47, .24, 5.71, m.pick(SLATE))
    for j in range(-4, 5):
        x = .537*j
        lancet(x, 9.66, 2.65, .36, 1.76, "9e71bf" if j % 3 == 0 else "64467b")
        _needle(x, 2.57, 11.76, 1.63-.23*(j % 2), .16)
    for side in (-1, 1):
        for j in range(-1, 2):
            m.box(3.14*side, 0, j*1.29+.55, .46, 12.25, .48, m.pick(SLATE))
            _needle(3.14*side, j*1.29+.55, 12.25, 2.12, .31)
            for y in (1, 6):
                lancet(3.15*side, y, j*1.29-.07, .59, 3.32, "8052a1", side*tau/4)
        rear = (12.57, 13.6, 14.19, 15.32)[level-1]+.36*side
        _spire(3*side, -2.35, .89, 0, rear, rear+1.23*level+.26*side, 2)
        _spire(3*side, 2.32, .88, 0, 12.97-.47*side, 15.25+.52*level-.64*side, 2)
        # Stepped flying buttresses spring out from both cliffs of the nave.
        for z in (-.79, 1.26):
            x = side*3.79
            m.strip((x, 0, z), (x, 6.31, z), BLACK,
                    [(0, .41), (.15, .31), (.89, .196), (1, .31)], 6)
            _needle(x, z, 6.31, 1.96, .29)
            for y in (4.11, 6.24):
                m.beam((x, y, z), (3.17*side, y+2.42, z), .22, dungeon.trim)
        if level > 1:
            for y in (10.61, 11.69):
                m.beam((3*side, y, -2.35), (1.28*side, y+3.13, -.52), .23, dungeon.trim)
    if level == 1:
        # A low, ribbed octagonal lantern before the central spire rises.
        m.strip((0, 11.72, -.55), (0, 14.21, -.55), dungeon.roof,
                [(0, 2.07), (.29, 1.54), (.88, .61), (1, .31)], 8, tau/16)
        for i in range(8):
            a = (i+.5)*tau/8
            m.beam((2.07*sin(a), 11.81, 2.07*cos(a)-.55), (0, 14.56, -.55), .19, BLACK)
    else:
        _spire(0, -.55, 1.96, 11.73, 12.96+1.2*level, 16.03+1.58*level, 1)
    _porch()


def _shard(x, z, y, radius, height, angle, lean, luminous):
    """Fracture planes run up to an off-centre tip with alternating inner and outer faces."""
    def facet(i, t, size):
        a = angle+i*tau/6
        return (x+lean*t*sin(angle)+size*radius*sin(a), y+height*t,
                z+lean*t*cos(angle)+size*radius*cos(a))
    base = [facet(i, 0, .73) for i in range(6)]
    belly = [facet(i, .34+.087*(i % 2), 1) for i in range(6)]
    shoulder = [facet(i, .822-.12*(i % 2), .67) for i in range(6)]
    peak = facet(2, 1, .121)
    m.face(base[::-1], dungeon.foot)
    for i in range(6):
        j = i-1
        low = m.pick(("492865", "633684", "391f51")) if luminous else m.pick(SLATE)
        high = m.pick(("9560e6", "7644cc", "6e3cae")) if luminous else "4a365a"
        m.face([base[j], base[i], belly[i]], low)
        m.face([base[j], belly[i], belly[j]], high)
        m.face([belly[j], belly[i], shoulder[j]], high)
        m.face([belly[i], shoulder[i], shoulder[j]], low)
        if luminous:
            with finish("Crystal"):
                m.face([shoulder[j], shoulder[i], peak], high, .56 if i % 2 else 1.1)
                if i % 2:
                    taper(belly[i], shoulder[i], .028*radius, .012*radius, "c285ff", 4)
                    taper(shoulder[i], peak, .026*radius, .002, "e0b3ff", 4)
        else:
            m.face([shoulder[j], shoulder[i], peak], "624b71")


def spring():
    """Black stone opens around an exposed vein of amethyst. No water in this cave."""
    m.strip((0, 0, 0), (0, 2.71, 0), dungeon.foot,
            [(0, 3.04), (.35, 2.45), (.59, 1.82), (1, 1.46)], 12, rough=.046)
    _shard(0, 0, 1.71, 1.38, 15.14, -.17, .097, True)
    for i in range(9):
        a = i*tau/9
        u, v = sin(a), cos(a)
        _shard(.76*u, .76*v, 1.51, .67, 8.92+1.85*(i % 3), a, .51, True)
        _shard(.98*u, .98*v, .71, .75, 6.48+1.37*(i % 3), a+.09, .96, False)
        _shard(1.37*u, 1.37*v, .36, .51, m.rand(2.84, 5.77), a, 1.26, True)
        # A splinter of pale crystal emerges from each split in the black sheath.
        with finish("Crystal"):
            m.strip((1.77*u, 5.67, 1.77*v), (1.51*u, 10.83+.47*(i % 2), 1.51*v),
                    "bb79ff", [(0, .147), (.51, .37), (1, .013)], 5, a)
    for i in range(26):
        a = i*tau/26
        u, v = sin(a), cos(a)
        m.rubble(2.55*u, 0, 2.55*v, .48, m.rand(.69, 1.29), m.pick(SLATE))
        _shard(2.16*u, 2.16*v, .38, m.rand(.28, .52), m.rand(1.06, 3.26), a, .83, i % 3 != 0)
        with finish("Crystal"):
            taper((2.83*u, .27, 2.83*v), (2.12*u, 1.46, 2.12*v), .061, .041, "ac78ee", 5)
    # An inclined vein breaks the radial profile, with pale flecks caught
    # along the fracture rather than a second luminous band around the base.
    for i in range(9):
        x, z = 1.07+.19*i, -1.46+.33*i
        _shard(x, z, .31, .49-.027*i, 1.46+4.67*sin(.348*i), 1.8, .83, i%3 == 1)


BUILDINGS = {"town-hall": hall, "mana-spring": spring}
