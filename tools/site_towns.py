"""Adventure-map towns. One tile per unit, with the approach on +Z.

The two ends of the curtain turn inwards at the gate. The arch and its
keystone stop short of z=2, leaving a clear lane for the visiting rider.
Art references are the owner's docs/content/art/towns/key_<faction>-1.jpg
paintings and their variations in docs/content/faction-art.md (ADR-284).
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
bone, shadow = "e0cba0", "211d26"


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


def turret(style, x, z, r, height, rise):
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
    if style == dungeon:
        for side in (-1, 1):
            u = x+side*r*.762
            taper((u, .33*height, z+.591*r), (u, height+.67*rise, z+.591*r),
                  r*.316, .015, style.trim)
    canopy(style, x, z, height, r*1.34, rise)


def hall(style, x, z, w, d, h, rise, roof=None, base=0):
    """Hipped roof with a stepped drip edge on each course and a capped ridge."""
    tile = roof or style.roof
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
    # Long ridge along the longer axis. The low edge of each course
    # projects over the high edge of the preceding course.
    eave = base+h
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


def gate(style):
    for s in (-1, 1):
        curtain(style, (s*.79, 1.68), (s*1.04, 2.88), .72)
        m.box(s*.68, 0, 1.65, .32, .83, .55, style.wall)
        m.box(s*.68, .68, 1.65, .39, .13, .64, style.trim)
        m.box(s*.68, 0, 1.65, .38, .17, .61, style.foot)
        lantern(s*.68, .83, 1.87, .1, style.light)
    if style in (stronghold, sylvan):
        for s in (-1, 1):
            m.beam((s*.78, .68, 1.65), (0, 1.22, 1.65), .21, m.wood, 1.8)
        m.beam((-.98, .93, 1.65), (.98, .93, 1.65), .14, m.oak)
    else:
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


def wall_ring(style):
    """Keep the entire outer edge, including the roofs, off the free corner tiles."""
    path = [(1.04, 2.89), (1.66, 2.89), (2.89, 1.66), (2.89, -1.66),
            (1.66, -2.89), (-1.66, -2.89), (-2.89, -1.66), (-2.89, 1.66),
            (-1.66, 2.89), (-1.04, 2.89)]
    # A segmented terrace follows the silhouette. No paving crosses a free corner or the entrance.
    rock = {haven:"85816e", academy:"939eaa", necropolis:"66646b", dungeon:"484152",
            inferno:"413538", swamp:"3c594c", sylvan:"545c41", stronghold:"947151"}[style]
    first = len(m.faces)
    for j in range(13):
        z = (j-6)*.43
        width = min(2.91, 4.1-abs(z))
        if j >= 11:
            for s in (-1, 1):
                m.box(s*(width+.568)*.5, 0, z, width-.568, .14, .437, rock)
        else:
            m.box(0, 0, z, width*2, .14, .437, rock)
    # Bury the masonry under the low edge on a slope. The work floor stays at y=0.
    for poly, _, _ in m.faces[first:]:
        for vertex in poly:
            if vertex[1] == 0:
                vertex[1] = -.52
    if style in (sylvan, swamp, stronghold):
        for i in range(48):
            x, z = m.rand(-2.27, 2.27), m.rand(-2.129, 1.65)
            if abs(x) > .53:
                m.stone(x, .12, z, .24, m.rand(.09, .19), rock)
    for a, b in zip(path, path[1:]):
        curtain(style, a, b, .68 if max(a[1], b[1]) > 2 else .86)
    gate(style)
    for x, z in path:
        is_gate = abs(x) < 1.2
        if not is_gate and z > 2:
            continue
        height = 1.01 if is_gate else 1.13-.166*z
        if style == sylvan:
            if z < -1.68 and x > 0:
                lodge(style, x, z, .412, 2.152, .792, watch=True)
            elif is_gate:
                taper((x, 0, z), (x*.68, 1.13, z-.824), .282, .09, m.bark)
                lantern(x*.77, .89, z-.488, .098, style.light)
            continue
        if style == swamp:
            if is_gate:
                drum(x, z, 0, .866, .29, style.wall, 7)
                drum(x, z, .83, .124, .34, style.trim, 7)
                lantern(x, .948, z, .134, style.light)
            continue
        if style == stronghold:
            if not is_gate and abs(x) > 2:
                continue
            lodge(style, x, z, .44, height, .48, watch=True)
        elif style in (dungeon, inferno) and z > 0:
            if is_gate:
                taper((x, 0, z), (x*.86, 1.57, z), .327, .068, style.foot, 5)
                taper((x, .35, z+.186), (x*.883, 1.29, z+.136), .092, .021, style.trim, 5)
            else:
                drum(x, z, .043, .828, .306, style.wall, 6)
                drum(x, z, .817, .136, .38, style.trim, 6)
                lantern(x, .939, z, .131, style.light)
        elif (style == academy and z > 0) or (style == haven and z > 1.6 and not is_gate):
            drum(x, z, .032, .983, .342, style.wall, 8)
            drum(x, z, .934, .139, .394, style.trim, 8)
            for i in range(8):
                drum(x+.326*cos(tau*i/8), z+.326*sin(tau*i/8), 1.063, .173, .074, style.wall, 4)
        else:
            turret(style, x, z, .304 if is_gate else .311, height, .36 if style == academy else .57)
    # Shallow courtyard paving gives the stepped gate a continuous approach
    # without extending into the visiting tile.
    for j in range(10):
        z = 1.845-j*.258
        if style in (stronghold, sylvan, swamp):
            m.box(0, 0, z, m.rand(.86, .98), .174, .251, m.pick((m.oak, m.wood)))
        else:
            for i in range(-1, 2):
                x = .34*i + (.04 if j % 2 else -.04)
                m.box(x, 0, z, .328, m.rand(.152, .18), .249, style.wall)
    # Broken rings of pavers at the junctions of the internal streets.
    for s in (-1, 1):
        for i in range(26):
            x, z = s*m.rand(.566, 2.441), m.rand(-2.324, 1.904)
            m.strip((x, .113, z), (x, .162, z), style.foot,
                    [(0, .185), (1, .146)], 5, m.rand(0, 1), .07, .88)


def citadel(style):
    """Elevated great hall with two flanking towers and a stair to the streets."""
    for x in (-.69, -.317, 1.408, 1.757, 2.066):
        m.stone(x, 0, -.77, .338, .507, style.foot)
    m.box(.71, 0, -1.61, 3.06, .4, 1.81, style.foot)
    m.box(.71, .39, -1.61, 3.19, .104, 1.91, style.trim)
    for i in range(6):
        m.box(.55, 0, .08-i*.12, .94, .102+i*.078, .145, style.wall)
        for s in (-1, 1):
            m.box(.55+s*.484, 0, .08-i*.12, .126, .198+i*.078, .128, style.trim)
    hall(style, .63, -1.64, 1.89, 1.44, 1.13, .65, base=.49)
    turret(style, 1.77, -1.75, .53, 2.32, .64 if style == academy else 1.065)
    turret(style, -.43, -1.9, .34, 1.99, .66)
    turret(style, 1.63, -.93, .26, 1.53, .58)


def haven_town():
    wall_ring(haven)
    citadel(haven)
    # Cathedral nave, belfry and brass sunburst.
    hall(haven, -1.69, -1.26, 1.17, 1.97, 1.11, .65, "a56142")
    m.box(-1.69, 0, -.38, .67, 1.98, .61, haven.trim)
    for h in (1.14, 1.85):
        m.box(-1.69, h, -.38, .78, .09, .7, haven.foot)
    for u in (-.14, .14):
        lancet(-1.69+u, 1.28, -.075, .19, .45, haven.light)
    m.strip((-1.69, 1.95, -.38), (-1.69, 2.687, -.38), "ab673b",
            [(0, .65), (.12, .57), (.18, .61), (1, .055)], 4, tau/8)
    m.rod((-1.69, .88, -.09), (-1.69, .88, .024), .148, m.brass, 12)
    for i in range(8):
        u, v = cos(i*tau/8), sin(i*tau/8)
        taper((-1.69+u*.125, .88+v*.125, .009), (-1.69+u*.25, .88+v*.25, .009), .045, .008, m.brass)
    # Stepped street roofs, chimney pots and the guild's suspended orb.
    for x, z, w, d, h in ((-1.91, .61, 1.11, .68, .68), (-1.47, 1.58, 1.17, .68, .6),
                          (1.43, 1.31, .76, .9, .57), (2.12, 1.26, .5, .76, .71),
                          (.99, .39, .75, .52, .69)):
        hall(haven, x, z, w, d, h, .34, m.pick(("a4533c", "be784e", "c09763")))
        m.box(x+w*.29, h, z, .147, .51, .147, haven.foot)
        m.box(x+w*.29, h+.45, z, .185, .091, .185, haven.trim)
    turret(haven, 2.05, .2, .37, 1.41, .32)
    orbit(2.05, 2.074, .2, .417, .93, m.brass, .049)
    orbit(2.05, 2.074, .2, .372, -.62, m.brass, .031)
    lantern(2.05, 1.875, .2, .194, "3986ff")
    # A prominent square donjon above the round slate turrets.
    m.box(.659, 1.79, -1.462, .963, 1.416, .963, haven.wall)
    for y in (2.206, 2.742, 3.101):
        m.box(.659, y, -1.462, 1.034, .078, 1.034, haven.trim)
    for u in (-1, 0, 1):
        lancet(.659+.282*u, 2.306, -.981, .129, .333, haven.light)
    for j in range(5):
        m.strip((.659, 3.168+.119*j, -1.462), (.659, 3.317+.119*j, -1.462),
                haven.roof, [(0, .839-.149*j), (1, .641-.148*j)], 4, tau/8)
    for s in (-1, 1):
        # Sun device on pale hanging cloth.
        m.box(.659+.323*s, 2.775, -.92, .21, .396, .031, "f9eed1")
        m.rod((.659+.323*s, 2.995, -.913), (.659+.323*s, 2.995, -.89), .082, "e4a032", 8)


def academy_town():
    wall_ring(academy)
    citadel(academy)
    # Bronze orrery. Three tilted and offset great circles overlap from above.
    for radius, tilt in ((.718, .532), (.831, -.85), (.685, 1.42)):
        orbit(1.77, 3.21, -1.75, radius, tilt, "efbb68", .046)
    lantern(1.77, 3.036, -1.75, .184, "84dbff")
    # Cloud temple above its colonnade, and the lower domed pavilion.
    for x, z, y, r in ((-1.68, -1.52, .76, .856), (1.72, .87, .18, .741)):
        m.stone(x, 0, z, r*1.11, y, academy.foot, 1)
        drum(x, z, y*.7, y*.31+.09, r, academy.wall, 12)
        for i in range(10):
            u, v = x+r*.77*cos(i*tau/10), z+r*.77*sin(i*tau/10)
            m.strip((u, y, v), (u, y+.88, v), academy.trim,
                    [(0, .12), (.22, .074), (.88, .073), (1, .124)], 6)
        drum(x, z, y+.87, .104, r, academy.trim, 12)
        if x < 0:
            hall(academy, x, z, 1.618, 1.407, .161, .41, "c1cbd2", y+.953)
        else:
            canopy(academy, x, z, y+.98, r*1.045, r*.83)
        drum(x, z, y+.06, .28, .23, m.brass)
        lantern(x, y+.34, z, .186, academy.light)
    hall(academy, -1.7, .45, 1.63, 1.05, .97, .44)
    for i in range(5):
        m.box(-2.39+i*.34, .06, 1.02, .087, .86, .195, academy.trim)
    turret(academy, -1.73, 1.52, .412, 1.26, .43)
    turret(academy, -.98, -.28, .31, 1.89, .41)


def necropolis_town():
    wall_ring(necropolis)
    citadel(necropolis)
    # Obelisk on a stepped crypt, with a split cyan tip.
    x, z = -1.047, -.441
    for i in range(4):
        m.box(x, .155*i, z, 1.62-i*.23, .169, 1.62-i*.23, necropolis.wall)
    m.strip((x, .59, z), (x, 3.79, z), "32303b",
            [(0, .684), (.13, .514), (.88, .272), (1, .178)], 4, tau/8)
    for s in (-1, 1):
        for v in (-1, 1):
            taper((x+s*.52, .428, z+v*.52), (x+s*.172, 2.26, z+v*.172), .224, .035, "4c4a55", 4)
    for y, w in ((.84, .93), (2.951, .493), (3.621, .35)):
        m.box(x, y, z, w, .087, w, necropolis.trim)
    with finish("Glow"):
        m.strip((x, 3.726, z), (x, 4.147, z), necropolis.light, [(0, .178), (1, .012)], 4, tau/8)
    lancet(x, 1.72, z+.32, .14, .88, necropolis.light)
    hall(necropolis, 1.73, .75, 1.39, 1.18, .99, .9)
    turret(necropolis, 1.22, 1.29, .261, 1.41, .83)
    hall(necropolis, -1.55, -2.05, 1.39, .76, 1.27, .61)
    # Cemetery and a blasted tree between the grave stones.
    for j in range(15):
        u, v = -2.31+(j%5)*.323, .55+(j//5)*.468
        m.box(u, .018, v, .228, .082, .38, necropolis.foot)
        m.box(u, .07, v-.168, .17, m.rand(.19, .35), .089, necropolis.trim, .048)
    for i in range(13):
        a = -2.16+i*.106
        taper((a, 0, 1.83), (a, .496, 1.83), .033, .018, m.iron, 4)
    m.beam((-2.21, .29, 1.83), (-.86, .29, 1.83), .06, m.iron)
    taper((-2, 0, .78), (-2.19, 1.42, .78), .168, .03, shadow)
    for s in (-1, 1):
        elbow = (-2+s*.419, .91, .8)
        taper((-2.09, .5, .78), elbow, .089, .054, shadow)
        taper(elbow, (-1.98+s*.5, 1.319, .831), .056, .014, shadow)
    for s in (-1, 1):
        drum(s*1.43, 2.59, .6, .34, .225, m.iron, 6)
        lantern(s*1.43, .91, 2.59, .18, necropolis.light)


def horn(x, y, z, s, size, colour):
    """Swept tusks and the citadel's inward-hooked blades."""
    path = [(0, 0, .17), (.237, .276, .131), (.34, .643, .083), (.201, 1, .015)]
    for (a, b, r), (c, d, q) in zip(path, path[1:]):
        taper((x+s*a*size, y+b*size, z), (x+s*c*size, y+d*size, z), r*size, q*size, colour)


def inferno_town():
    wall_ring(inferno)
    citadel(inferno)
    for s in (-1, 1):
        horn(1.74+s*.449, 2.35, -1.72, s, 1.117, "ca8844")
        horn(s*1.337, 1.33, 2.92, s, .817, inferno.trim)
    # Slag cone on the left with a stepped mouth, furnace ribs and a yellow crust.
    x, z = -1.179, -.204
    for i in range(6):
        r = 1.27-i*.133
        drum(x, z, i*.318, .34, r, inferno.foot if i % 2 else inferno.wall, 8)
        drum(x, z, i*.318+.244, .058, r+.04, "883e2d" if i < 5 else "dba448", 8)
    with finish("Glow"):
        drum(x, z, 1.93, .05, .514, "ff5e18", 12)
    for i in range(9):
        t = i*tau/9
        u, v = cos(t), sin(t)
        taper((x+1.31*u, 0, z+1.31*v), (x+.55*u, 2.045, z+.55*v), .162, .064, inferno.trim)
        with finish("Glow"):
            taper((x+u*.28, 1.923, z+v*.28), (x+u*.197, m.rand(2.18, 2.996), z+v*.221),
                  .143, .018, m.pick(("ffd56a", "ff9528", "fd4d18")))
    hall(inferno, -1.65, -2.12, 1.41, .84, .89, .48, "834335")
    for i in range(3):
        turret(inferno, -2.13+i*.46, -2.224, .172, 1.44+i*.198, .46)
    for u, v, r in ((1.674, .65, .791), (-1.52, 1.377, .524)):
        drum(u, v, .012, .245, r, inferno.foot, 12)
        with finish("Glow"):
            drum(u, v, .25, .039, r*.747, "bf341b", 12)
        for i in range(7):
            m.stone(u+m.rand(-.36, .36)*r, .251, v+m.rand(-.47, .47)*r, .143, .105, inferno.foot)
        for i in range(9):
            t = i*tau/9
            m.stone(u+r*.87*sin(t), .104, v+r*.87*cos(t), .193, .286, inferno.wall)


def dungeon_town():
    wall_ring(dungeon)
    citadel(dungeon)
    # Faceted Mana Spring, with the smaller shards leaning away from the core.
    x, z = -1.42, -.414
    for i in range(3):
        drum(x, z, .145*i, .16, 1.039-.123*i, dungeon.wall, 8)
    for i in range(7):
        u, v = cos(i*tau/6), sin(i*tau/6)
        if i == 6:
            a, b, r = (x, .4, z), (x, 3.792, z), .383
        else:
            a, b, r = (x+.41*u, .33, z+.41*v), (x+.913*u, m.rand(1.24, 2.123), z+.913*v), .217
        with finish("Glow"):
            m.strip(a, b, "7346aa" if i < 6 else "ae51f2",
                    [(0, r*.586), (.347, r), (.755, .89*r), (1, .022)], 5, i)
    for i in range(4):
        turret(dungeon, -2.21+.494*i, -2.063, .173, 1.527+.353*(i%2), .83)
    hall(dungeon, 1.693, .52, 1.452, 1.05, .97, .489)
    for i in range(6):
        u = 1.006+i*.277
        m.strip((u, 0, 1.13), (u, 1.46, 1.13), dungeon.trim,
                [(0, .12), (.46, .06), (.68, .121), (1, .018)], 6)
    for i in range(11):
        u, v = m.rand(-2.13, -.97), m.rand(.953, 1.66)
        h = m.rand(.189, .42)
        drum(u, v, 0, h, .047, dungeon.trim, 5)
        m.strip((u, h, v), (u, h+.164, v), m.pick(("79c8cc", "9474bf")),
                [(0, .165), (.45, .143), (1, .044)], 7)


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


def stronghold_town():
    wall_ring(stronghold)
    with finish("Timber"):
        lodge(stronghold, .78, -1.383, 1.21, 1.29, .934)
        for u, v, r in ((-1.339, -1.95, .698), (-2.031, -.89, .619),
                        (1.594, .37, .718), (1.543, 1.526, .518)):
            lodge(stronghold._replace(roof=m.pick(("dcad65", "bf8053", "b45b34"))),
                  u, v, r, .79, .71*r)
        # Bound pole frame above the entrance of the great lodge.
        for s in (-1, 1):
            m.rod((.79+s*.73, 0, -.49), (.79+s*.39, 2.88, -.62), .1, m.wood, 6)
            for h in (1.977, 2.49):
                drum(.79+s*(.73-.34*h/2.88), -.598, h, .11, .131, m.oak, 6)
        m.beam((-.15, 2.53, -.61), (1.731, 2.53, -.61), .171, m.bark)
    # Bleached skull with broad sockets and recurved horns.
    m.strip((.79, 1.847, -.25), (.79, 2.79, -.491), bone,
            [(0, .156), (.45, .269), (.701, .42), (.94, .36), (1, .19)], 9)
    for s in (-1, 1):
        horn(.79+s*.295, 2.483, -.446, s, .954, bone)
        m.stone(.79+s*.175, 2.326, -.139, .129, .171, shadow)
        m.stone(.79+s*.069, 1.951, -.103, .052, .178, shadow)
    # Fighting arena and drums with hide stretched over a log shell.
    x, z = -1.536, .734
    drum(x, z, 0, .121, .904, "9e7954", 14)
    for i in range(17):
        t = (i+1)*tau/18
        u, v = cos(t), sin(t)
        taper((x+.827*u, 0, z+.827*v), (x+.95*u, m.rand(.428, .682), z+.95*v), .098, .031, m.wood)
    for i in range(3):
        u = -1.15+.34*i
        drum(u, -.576, 0, .696, .18, m.bark)
        drum(u, -.576, .684, .057, .195, "d1aa79")
        drum(u, -.576, .486, .063, .196, m.iron)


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


def sylvan_town():
    wall_ring(sylvan)
    with finish("Timber"):
        # Elder Grove. Flaring roots support a hollow twisting trunk.
        x, z = -.817, -1.205
        m.strip((x, 0, z), (x-.163, 2.92, z), m.bark,
                [(0, .88), (.27, .557), (.703, .392), (1, .212)], 10, .32, .121)
        for i in range(9):
            u, v = cos(i*tau/9), sin(i*tau/9)
            taper((x, 1.58, z), (x+1.141*u, .127, z+1.149*v), .357, .143, sylvan.wall)
        for h in (.827, 1.365):
            drum(x, z, h, .128, .82, m.oak)
            drum(x, z, h+.128, .062, .863, m.wood)
        for i in range(6):
            t = i*tau/6
            u, v = cos(t), sin(t)
            drum(x+u*.671, z+v*.671, .92, .479, .058, m.oak, 5)
            lantern(x+u*.495, 1.115, z+v*.511, .139, sylvan.light)
        lodge(sylvan, 1.485, -1.651, .898, 1.718, .946)
        lodge(sylvan, 1.943, -.451, .651, 1.299, .771)
        lodge(sylvan, -1.791, .69, .704, 1.073, .754)
        bridge((-.246, .946, -1.165), (1.323, .815, -.991))
        hall(sylvan, 1.618, 1.013, 1.348, 1.286, .925, .613)
    # Old timber juts above the patchy crown on the right, with smaller
    # green-gold sprays on the sheltered branches.
    for i in range(11):
        t = i*tau/11
        u, v = cos(t), sin(t)
        p = (x+.73*u, 2.24+m.rand(-.16, .147), z+.668*v)
        q = (x+1.36*u, m.rand(2.434, 3.09), z+1.215*v)
        taper((x, 1.49, z), p, .258, .147, m.bark)
        taper(p, q, .158, .066, sylvan.wall)
        for s in (-1, 1):
            twig = q[0]+.332*v*s, q[1]+.31, q[2]-.362*u*s
            taper(q, twig, .071, .036, sylvan.wall)
            taper(twig, (twig[0]+.196*u, twig[1]+.239, twig[2]+.16*v), .037, .008, sylvan.trim)
        if u > .22:
            continue
        for j in range(14):
            s = (i+j)*tau/14
            d = m.rand(.02, .44)
            m.stone(q[0]+d*cos(s), q[1]+m.rand(-.13, .204), q[2]+d*sin(s), m.rand(.159, .326),
                    m.rand(.228, .422), m.pick(("34503d", "495f3b", "5a7544", "87944e")), 1, 6)
    for j in range(29):
        m.stone(x+m.rand(-.655, .288), m.rand(2.736, 3.261), z+m.rand(-.556, .355),
                m.rand(.219, .349), .422, m.pick(("455b43", "77854a", "62794a")), 1, 6)
    # A high gallery on the trunk and the pale banners of the Elder Grove.
    for y in (1.741, 2.16):
        drum(x, z, y, .085, .704, m.wood)
    for u in (-1, 1):
        m.box(x+.471*u, 1.413, z+.601, .174, .838, .043, "d8cc99")
        m.rod((x, 1.79, z+.122), (x+u*.688, 2.3, z+.61), .059, m.bark)
    for s in (-1, 1):
        horn(.73*s, .696, 1.666, -s, .716, sylvan.wall)
        for i in range(4):
            m.stone(2.066*s, .071, i*.549-1.423, .426, .734, "445840")


def shell(x, y, z, radius):
    """Pearly growth bands curl in front of the old rampart."""
    m.strip((x, y, z-.246), (x, y, z+.097), bone,
            [(0, .53*radius), (.56, radius), (1, .871*radius)], 11)
    for i in range(16):
        a, b = i*.58, (i+1)*.58
        r, s = radius*(1-.056*i), radius*(1-.056*(i+1))
        m.rod((x+r*cos(a), y+r*sin(a), z+.096), (x+s*cos(b), y+s*sin(b), z+.096),
              .162*radius, "a57c50", 5)


def bestiary_town():
    wall_ring(swamp)
    for a, b in ((-.64, .1), (1.25, 1.118), (-1.55, 1.566)):
        drum(a, b, .139, .04, .781, "315956", 13)
        for j in range(7):
            lantern(a+m.rand(-.544, .54), .165, b+m.rand(-.326, .358), .091, "399e92")
    # Raised lodge on the stump of a colonnade. Carved beasts wind around
    # a worn stone shaft rising out of the half-sunken dome.
    for i in range(5):
        x = .18+.441*i
        taper((x, .038, -.552), (x+.113, 1.244, -.55), .148, .103, swamp.wall)
        drum(x+.097, -.548, 1.18, .111, .175, swamp.trim, 6)
    lodge(swamp, 1.117, -1.404, 1.137, 1.587, .96)
    lodge(swamp, 1.825, .642, .75, .978, .688)
    lodge(swamp, -1.704, 1.017, .719, 1.074, .689)
    bridge((-1.171, .462, .883), (1.187, .424, .68))
    x, z = -1.267, -1.136
    m.strip((x, .028, z), (x, .863, z), "48624f",
            [(0, 1.129), (.45, 1.05), (.77, .814), (1, .458)], 12)
    for i in range(7):
        t = i*tau/7
        u, v = cos(t), sin(t)
        lantern(x+u, .264, z+v, .214, swamp.light)
        m.stone(x+.906*u, .465, z+.906*v, .254, .366, swamp.wall)
    m.strip((x, .693, z), (x, 3.038, z), swamp.foot, [(0, .556), (.42, .297), (1, .383)], 9)
    for i in range(29):
        a, b = i*.562, (i+1)*.562
        m.rod((x+.382*cos(a), .833+.072*i, z+.382*sin(a)),
              (x+.382*cos(b), .905+.072*i, z+.382*sin(b)), .171, "c3a97a", 6)
    drum(x, z, 2.81, .179, .526, swamp.trim)
    m.stone(x, 2.90, z, .574, .479, swamp.wall, .88, 9)
    for s in (-1, 1):
        lantern(x+s*.218, 2.92, z+.412, .095, swamp.light)
        horn(x+s*.303, 2.948, z, s, .495, bone)
        shell(1.618*s, .692, 2.987, .377)
        shell(2.136*s, .558, 2.613, .289)
        for i in range(6):
            m.stone(s*2.507, 0, i*.526-1.335, .314, m.rand(.39, .972), m.pick(("50634b", "7b8749")))


MODELS = {
    "town.haven": haven_town,
    "town.sylvan": sylvan_town,
    "town.academy": academy_town,
    "town.necropolis": necropolis_town,
    "town.inferno": inferno_town,
    "town.dungeon": dungeon_town,
    "town.stronghold": stronghold_town,
    "town.swamp-bestiary": bestiary_town,
}
