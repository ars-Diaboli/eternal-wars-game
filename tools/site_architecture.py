"""Reusable faction building parts. Y is up, +Z faces the approach.

Use the same fabric for the hall, gallery, roof and local ornaments. The
site recipe owns the silhouette, entrances, lights and clear riding lane.
"""
from math import cos, hypot, sin, tau
from typing import NamedTuple

from site_art import finish, m


class Fabric(NamedTuple):
    wall: str
    trim: str
    foot: str
    roof: str
    light: str
    crown: str


haven = Fabric("c8c0b1", "e9dbbd", "8f8778", "526075", "ffd37a", "slate")
academy = Fabric("c4d2da", "f7f2d9", "818a9b", "538580", "8adaff", "dome")
necropolis = Fabric("68676b", "97908a", "4b4951", "42434e", "65e9fa", "steeple")
inferno = Fabric("614947", "9c644a", "40373b", "48333a", "ff7936", "vent")
dungeon = Fabric("504962", "877c91", "373241", "433754", "c286ff", "needle")
stronghold = Fabric("94735a", "e3bc7d", "5a4035", "ab815d", "ffb95d", "hide")
sylvan = Fabric("786451", "d8be91", "53483e", "48645e", "ffce64", "leaf")
swamp = Fabric("969474", "c4c392", "494f40", "997144", "71eae0", "reed")
conflux = Fabric("b5ab8d", "e1d6ae", "807969", "697c64", "d2a4ff", "dome")
utopia = Fabric("817e75", "b6a58b", "514c46", "51545a", "ffc46a", "slate")
bone, shadow = "e0cba0", "211d26"


STYLES = {
    "haven": haven, "sylvan": sylvan, "academy": academy, "necropolis": necropolis,
    "inferno": inferno, "dungeon": dungeon, "stronghold": stronghold, "swamp-bestiary": swamp,
    "conflux": conflux, "dragon-utopia": utopia,
}


def drum(x, z, y, h, r, colour, n=10):
    m.rod((x, y, z), (x, y+h, z), r, colour, n)


def taper(a, b, ra, rb, colour, n=6):
    m.strip(a, b, colour, [(0, ra), (1, rb)], n)


def orbit(x, y, z, radius, tilt, colour, width):
    def point(t):
        return (x+radius*cos(t), y+radius*sin(t)*cos(tilt), z+radius*sin(t)*sin(tilt))
    for i in range(18):
        m.rod(point(i*tau/18), point((i+1)*tau/18), width, colour, 5)


def lantern(x, y, z, r, colour):
    with finish("Glow"):
        m.strip((x, y, z), (x, y+2*r, z), colour, [(0, r*.4), (.48, r), (1, r*.25)])


def lancet(x, y, z, w, h, colour, angle=0):
    """Recess and glass, facing the normal of a flat bay of the tower."""
    for inset, tint in ((0, shadow), (.16, colour)):
        d = .006 + .025*inset
        outline = [(-.5, 0), (.5, 0), (.5, .76), (0, 1), (-.5, .76)]
        pane = [(x+u*w*(1-2*inset)*cos(angle)+d*sin(angle), y+(inset+v*(1-2*inset))*h,
                 z-u*w*(1-2*inset)*sin(angle)+d*cos(angle)) for u, v in outline]
        if inset:
            with finish("Glow"):
                m.face(pane, tint)
        else:
            m.face(pane, tint)


def canopy(style, x, z, y, radius, rise):
    """Overlapping eaves, ribbed domes, folded hides and the flared furnace mouth."""
    kind = style.crown
    if kind == "vent":
        m.strip((x, y, z), (x, y+rise, z), style.roof,
                [(0, radius), (.33, radius*.66), (.85, radius*.62), (1, radius*.8)])
        drum(x, z, y+rise-.09, .1, radius*.84, style.trim, 8)
        drum(x, z, y+rise, .024, radius*.67, shadow, 8)
        with finish("Glow"):
            drum(x, z, y+rise+.02, .014, radius*.247, "dd4622", 8)
        return
    if kind == "steeple":
        # A square bell chamber and pale corner pinnacles. The main keep
        # keeps its pitched slate, leaving the obelisk alone against the sky.
        side = radius*1.52
        m.box(x, y, z, side, rise*.47, side, style.wall)
        m.box(x, y+rise*.44, z, side+.09, .064, side+.09, style.trim)
        m.box(x, y+rise*.44+.058, z, side, .013, side, style.foot)
        lancet(x, y+.027, z+side*.5, radius*.27, .31*rise, "628c95")
        for u in (-1, 0, 1):
            for v in (-1, 0, 1):
                if u or v:
                    m.box(x+u*side*.443, y+.44*rise+.068, z+v*side*.443, .127, .138, .127, style.wall)
        return
    if kind == "dome":
        with finish("Alloy"):
            m.strip((x, y, z), (x, y+rise, z), style.roof,
                    [(0, radius), (.38, .95*radius), (.71, .72*radius), (.93, .38*radius), (1, .14*radius)], 12)
            drum(x, z, y-.02, .065, radius*1.03, m.brass, 12)
            drum(x, z, y+rise-.04, .13, radius*.14, m.brass, 8)
            for i in range(8):
                u, v = cos(i*tau/8), sin(i*tau/8)
                previous = (x+radius*u, y, z+radius*v)
                for a, b in ((.38, .95), (.71, .72), (.93, .38), (1, .14)):
                    end = x+b*u*radius, y+rise*a, z+b*v*radius
                    m.rod(previous, end, .014, "b59560", 4)
                    previous = end
        return
    levels = (6 if radius > .54 else 4) if style in (haven, sylvan) else 3
    curve = 1.53 if kind in ("leaf", "steeple", "needle") else 1.08
    n = 6 if kind == "needle" else 10
    for i in range(levels):
        a, b = i/levels, (i+1)/levels
        lower = radius * (1-a)**curve
        upper = max(.031, radius*.92*(1-b)**curve)
        m.strip((x, y+a*rise, z), (x, y+b*rise, z), style.roof,
                [(0, lower), (.1, lower), (1, upper)], n)
    if kind == "slate":
        for i in range(8):
            u, v = cos(i*tau/8), sin(i*tau/8)
            taper((x+radius*u, y, z+radius*v), (x, y+rise, z), .019, .008, "7a8290", 4)
    if kind in ("hide", "reed"):
        drum(x, z, y+rise-.09, .12, radius*.16, m.bark)
        for i in range(6):
            t = i*tau/6
            m.rod((x+radius*cos(t), y, z+radius*sin(t)), (x, y+rise+.055, z), .025, m.oak, 4)
    else:
        drum(x, z, y+rise-.075, .13, .045, m.brass if style in (haven, sylvan) else style.trim, 6)


def tower(style, x, z, r, height):
    # Battered foot, gallery and an aperture on each visible bay.
    n = 10
    m.strip((x, 0, z), (x, height, z), style.wall,
            [(0, 1.13*r), (.24, r), (.76, r), (.86, r*1.13), (1, r*1.13)], n)
    drum(x, z, 0, .17, r*1.18, style.foot)
    drum(x, z, .84*height, .066, 1.18*r, style.trim)
    if style in (haven, academy):
        for i in range(10):
            a = i*tau/10
            m.box(x+r*1.06*cos(a), .763*height, z+r*1.06*sin(a), .075, .132, .075, style.wall)
    for i in (-1, 0, 1):
        t = i*tau/n
        lancet(x+r*.952*sin(t), height*.45, z+r*.952*cos(t), .35*r, .29*height, style.light, t)


def turret(style, x, z, r, height, rise):
    tower(style, x, z, r, height)
    if style == dungeon:
        for side in (-1, 1):
            u = x+side*r*.762
            taper((u, .33*height, z+.591*r), (u, height+.67*rise, z+.591*r),
                  r*.316, .015, style.trim)
    canopy(style, x, z, height, r*1.34, rise)


def hall_shell(style, x, z, w, d, h, base=0):
    """Buttressed wall, doors and lancets up to the eaves."""
    m.box(x, base, z, w, h, d, style.wall)
    m.box(x, base, z, w+.12, .13, d+.12, style.foot)
    m.box(x, base+h-.1, z, w+.13, .09, d+.13, style.trim)
    m.box(x, base, z+d*.5, w*.19, min(.68, h*.61), .066, shadow)
    for side in (-1, 1):
        m.box(x+side*(w*.5-.035), base, z, .1, h, d+.1, style.foot)
        lancet(x+side*w*.29, base+h*.38, z+d*.5, min(.15, .16*w), h*.39, style.light)
        if w > 1.21:
            m.box(x+side*w*.119, base, z+d*.5, .065, h*.58, .159, style.trim)
            m.beam((x+side*w*.128, base+h*.581, z+d*.5), (x, base+.74*h, z+d*.5), .082, style.trim, 2)


def hip_roof(style, x, z, w, d, eave, rise, roof=None):
    tile = roof or style.roof
    # Long ridge along the longer axis. The low edge of each course
    # projects over the high edge of the preceding course.
    rows = 4 if max(w, d) > 1.25 else 3
    for i in range(rows):
        a, b = i/rows, (i+1)/rows
        def ring(t, extra):
            inset = .41*min(w, d)*t + .091*t - extra
            return [(x+u*(w*.5+.09-inset), eave+rise*t, z+v*(d*.5+.09-inset))
                    for u, v in ((1, 1), (1, -1), (-1, -1), (-1, 1))]
        lower, upper = ring(a, .04), ring(b, 0)
        for j in range(4):
            p, q = lower[j-1], lower[j]
            m.face([p, q, upper[j], upper[j-1]], tile, m.rand(.88, 1.16))
            m.face([p, (p[0], p[1]-.042, p[2]), (q[0], q[1]-.042, q[2]), q], tile, .58)
    m.box(x, eave+rise-.04, z, w-.81*min(w, d), .084, d-.81*min(w, d), tile)
    for u in (-1, 1):
        for v in (-1, 1):
            m.beam((x+u*(w*.5+.108), eave, z+v*(d*.5+.108)),
                   (x+u*(w*.5-.4*min(w,d)), eave+rise+.033, z+v*(d*.5-.4*min(w,d))),
                   .052, style.foot if style in (haven, sylvan) else style.trim)


def hall(style, x, z, w, d, h, rise, roof=None, base=0):
    hall_shell(style, x, z, w, d, h, base)
    hip_roof(style, x, z, w, d, base+h, rise, roof)


def sunburst(x, y, z, inner, outer, root, tip, sides=6):
    """Eight brass rays around Haven's gable medallion."""
    for i in range(8):
        u, v = cos(i*tau/8), sin(i*tau/8)
        taper((x+u*inner, y+v*inner, z), (x+u*outer, y+v*outer, z), root, tip, m.brass, sides)


def curtain(style, start, end, h):
    """Run a length of bonded stonework or stakes between two bastions."""
    x, z = start
    u, v = end[0]-x, end[1]-z
    length = hypot(u, v)
    u, v = u/length, v/length

    def point(dist, y, offset=0):
        return (x+dist*u-offset*v, y, z+dist*v+offset*u)

    def course(a, b, y, height, width, colour):
        # Wound so the top faces up, including on the four diagonals.
        top = [point(i, y+height, j*width/2) for i, j in ((a, 1), (b, 1), (b, -1), (a, -1))]
        tint = m.rand(.82, 1.09)
        m.face(top, colour, tint*1.16)
        for k in range(4):
            p, q = top[k-1], top[k]
            m.face([p, (p[0], y, p[2]), (q[0], y, q[2]), q], colour, tint)

    if style in (sylvan, swamp) and length > 1.3:
        # Broken moss-covered banks, tangled roots and fragments of aqueduct.
        for i in range(round(length/.244)):
            a, _, b = point(.134+.24*i, 0, m.rand(-.084, .084))
            y = m.rand(.27, .67)
            m.stone(a, .018, b, .277, y, m.pick(("615e4c", "636451", style.foot)))
            m.stone(a, y*.7, b, .225, .213, m.pick(("4d653b", "506141", "82814d")))
            if style == swamp and i % 4 == 0:
                drum(a, b, 0, y+.419, .177, style.wall, 7)
                drum(a, b, y+.38, .108, .22, style.trim, 7)
        return
    if style in (stronghold, sylvan):
        count = round(length/.2)
        for i in range(count):
            at = length*(i+.5)/count
            top = h*m.rand(.87, 1.31)
            m.strip(point(at, 0), point(at, top, m.rand(-.06, .06)), m.pick((m.bark, m.wood, style.wall)),
                    [(0, .132), (.8, .119), (1, .025 if style == stronghold else .087)], 5)
        for y in (.22, h*.8):
            m.rod(point(0, y, .085), point(length, y, .085), .073, m.oak, 5)
        return
    if style == necropolis and z > 1.63 and end[1] > 1.63:
        course(0, length, 0, .28, .34, style.foot)
        course(0, length, .63, .055, .061, m.iron)
        for i in range(round(length/.145)):
            a = .064+i*.145
            taper(point(a, .28), point(a, .814), .037, .017, m.iron, 4)
        return
    course(0, length, 0, .15, .39, style.foot)
    for row in range(3):
        a = 0
        while a < length:
            b = a + (.24 if row == 1 and not a else m.rand(.41, .68))
            if b > length-.14:
                b = length
            course(a, b, .15+row*(h-.15)/3, (h-.15)/3, m.rand(.265, .32), style.wall)
            a = b
    course(0, length, h-.06, .11, .38, style.trim)
    count = round(length/.41)
    for i in range(1, count):
        a = i*length/count
        if style in (haven, academy):
            course(a-.119, a+.119, h+.05, .16, .29, style.wall)
        else:
            taper(point(a, h), point(a, h+m.rand(.22, .43)), .136, .02,
                  bone if style == swamp else style.roof, 5)


def horn(x, y, z, s, size, colour):
    """Swept tusks and the citadel's inward-hooked blades."""
    path = [(0, 0, .17), (.237, .276, .131), (.34, .643, .083), (.201, 1, .015)]
    for (a, b, r), (c, d, q) in zip(path, path[1:]):
        taper((x+s*a*size, y+b*size, z), (x+s*c*size, y+d*size, z), r*size, q*size, colour)


def lodge(style, x, z, r, h, rise, watch=False):
    """Pole-built ring hall. The watch platforms stand on crossed timbers."""
    deck = h*(.63 if watch else .47 if style == swamp else .13)
    drum(x, z, deck-.1, .117, r, m.wood, 8)
    for i in range(6):
        a = i*tau/6
        u, v = cos(a)*r, sin(a)*r
        taper((x+u*.82, 0, z+v*.82), (x+u*.64, h, z+v*.64), .088, .061, m.bark)
        if i % 2 == 0:
            m.rod((x+u*.72, 0, z+v*.72), (x-u*.73, deck, z-v*.73), .061, m.wood, 5)
    drum(x, z, deck, h-deck, r*.724, style.wall, 10)
    drum(x, z, h-.109, .11, r*.816, style.trim, 10)
    for s in (-1, 0, 1):
        t = s*tau/10
        lancet(x+sin(t)*r*.69, deck+.02, z+cos(t)*r*.69, .278*r, (h-deck)*.78, style.light, t)
    canopy(style, x, z, h, r*1.028, rise)


def shell(x, y, z, radius):
    """Pearly growth bands curl in front of the old rampart."""
    m.strip((x, y, z-.246), (x, y, z+.097), bone,
            [(0, .53*radius), (.56, radius), (1, .871*radius)], 11)
    for i in range(16):
        a, b = i*.58, (i+1)*.58
        r, s = radius*(1-.056*i), radius*(1-.056*(i+1))
        m.rod((x+r*cos(a), y+r*sin(a), z+.096), (x+s*cos(b), y+s*sin(b), z+.096),
              .162*radius, "a57c50", 5)


def bridge(start, end):
    """Sag across a short span, with a cord on each side and split plank decking."""
    x, y, z = start
    a, b, c = end
    for i in range(11):
        t = i/10
        u, v, w = x+(a-x)*t, y+(b-y)*t-.68*t*(1-t), z+(c-z)*t
        m.box(u, v, w, abs(a-x)*.093, .071, .484, m.pick((m.oak, m.wood)))
        for s in (-1, 1):
            if i % 2 == 0:
                drum(u, w+s*.208, v, .286, .033, m.bark, 4)
            if i:
                m.rod((last[0], last[1]+.245, last[2]+s*.208), (u, v+.245, w+s*.208), .023, m.oak, 4)
        last = u, v, w


def gate(style):
    for s in (-1, 1):
        curtain(style, (s*.79, 1.68), (s*1.04, 2.88), .72)
        m.box(s*.68, 0, 1.65, .32, .83, .55, style.wall)
        m.box(s*.68, .68, 1.65, .39, .13, .64, style.trim)
        m.box(s*.68, 0, 1.65, .38, .17, .61, style.foot)
        lantern(s*.68, .83, 1.87, .1, style.light)
    for k in range(9):
        t = (k+.5)*tau/18
        r = .786 if k == 4 else .7
        m.beam((.595*cos(t-.18), .68+.595*sin(t-.18), 1.65),
               (.595*cos(t+.18), .68+.595*sin(t+.18), 1.65),
               r-.5, style.trim if k % 2 == 0 else style.wall, .56/(r-.5))
    # Separate the crest from the arch behind it with a metal rim.
    m.rod((0, 1.29, 1.917), (0, 1.29, 1.949), .177, m.iron, 8)
    m.rod((0, 1.29, 1.949), (0, 1.29, 1.973), .131, style.trim, 8)
    m.rod((0, 1.29, 1.973), (0, 1.29, 1.993), .072, style.roof, 4)
    # Raised teeth and iron rail behind the front face of the gate.
    m.box(0, .81, 1.67, 1.22, .064, .085, m.iron)
    for k in range(-3, 4):
        taper((k*.146, .72, 1.67), (k*.146, .94, 1.67), .012, .038, m.iron, 4)
