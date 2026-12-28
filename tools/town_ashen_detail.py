"""Fittings for the Ashen Court, in the local coordinates of town_ashen_quarters."""
from math import cos, sin, tau

from site_architecture import drum, dungeon, necropolis, shadow, taper
from site_art import finish, m, pick, rand

PEWTER = "746969"
BRONZE = "a47551"
BONE = "c9b799"
GLASS = "8454b3"


def _post(x, z, y, h, r, style):
    """Bundled stone shafts, two separate mouldings and a faceted cap."""
    m.strip((x, y, z), (x, y+h, z), style.foot,
            [(0, 1.24*r), (.09, 1.24*r), (.14, .82*r), (.78, .7*r),
             (.84, 1.17*r), (.91, r), (1, .32*r)], 8)
    for i in range(6):
        a = i*tau/6
        dx, dz = sin(a)*r, cos(a)*r
        taper((x+.81*dx, y+.12*h, z+.81*dz),
              (x+.72*dx, y+.81*h, z+.72*dz), .23*r, .17*r, style.wall)
    for t in (.1, .8):
        drum(x, z, y+h*t, h*.055, 1.09*r, style.trim, 8)


def _lamp(x, z, y, size, necro):
    """Caged lamp with turned foot and curled corners."""
    def pt(t, a=0, r=0):
        return x+r*size*sin(a), y+size*t, z+r*size*cos(a)

    with finish("Alloy"):
        m.strip(pt(0), pt(.44), PEWTER, [(0, .23*size), (.26, .21*size),
                (.36, .12*size), (.76, .14*size), (1, .31*size)], 8)
        m.strip(pt(.79), pt(1.09), PEWTER, [(0, .29*size), (.19, .32*size),
                (.74, .11*size), (1, .038*size)], 8)
        for i in range(6):
            a = i*tau/6
            m.rod(pt(.42, a, .27), pt(.82, a, .27), .038*size, BRONZE, 5)
            taper(pt(.8, a, .27), pt(1.04, a, .36), .058*size, .009*size, PEWTER, 5)
    with finish("Glow"):
        drum(x, z, y+.43*size, .37*size, .203*size, "6297a1" if necro else "ff943c", 8)


def _tracery(x, z, y, r, style):
    """Carved rose with six pointed lights around its central boss."""
    def pt(a, d, offset):
        return x+r*d*sin(a), y+r*d*cos(a), z+r*offset

    m.rod(pt(0, 0, -.18), pt(0, 0, .02), r, shadow, 16)
    for i in range(16):
        m.rod(pt(tau*i/16, 1, .035), pt(tau*(i+1)/16, 1, .035), .107*r, style.trim, 6)
    for i in range(6):
        a = i*tau/6
        b = a+tau/12
        m.rod(pt(a, .16, .076), pt(a, .94, .076), .062*r, style.wall, 6)
        for s in (-1, 1):
            m.rod(pt(b, .88, .096), pt(b+s*.39, .58, .096), .065*r, style.trim, 5)
        with finish("Glow"):
            m.strip(pt(b, .29, .039), pt(b, .77, .039), GLASS if style == dungeon else "518493",
                    [(0, .026*r), (.58, .166*r), (1, .019*r)], 6, aspect=.18)
    m.rod(pt(0, 0, 0), pt(0, 0, .21), .21*r, PEWTER, 10)


def _rail(x, z, u, v, y, h, count, colour):
    """A wrought balustrade with leaf points and lozenges between the pickets."""
    def pt(i, t):
        return x+(u-x)*i/count, y+h*t, z+(v-z)*i/count

    with finish("Alloy"):
        for t in (.13, .68):
            m.rod(pt(0, t), pt(count, t), .057*h, colour, 6)
        for i in range(count+1):
            m.strip(pt(i, 0), pt(i, 1), colour, [(0, .049*h), (.63, .035*h),
                    (.71, .072*h), (.78, .04*h), (.86, .094*h), (1, .006*h)], 5)
            if i < count:
                for s in (i, i+1):
                    for t in (.15, .67):
                        m.beam(pt(s, .41), pt(i+.5, t), .042*h, colour)


def _wall(x, z, depth, h, style, bays):
    """Sunken retaining wall with rusticated blocks and iron rail."""
    m.box(x, 0, z, .29, h, depth, style.foot)
    for row in range(4):
        for i in range(bays):
            m.box(x, h*row/4, z+depth*((i+.5)/bays-.5), rand(.32, .39), h*.242,
                  depth/bays-.021, pick((style.wall, style.foot, style.wall)))
    m.box(x, h, z, .46, .116, depth+.07, style.trim)
    _rail(x, z-depth/2, x, z+depth/2, h+.085, .76, bays*2, PEWTER)


def _ring(r, y, h, style, n):
    """Faceted brick frieze with a row of carved corbels."""
    for i in range(n):
        a, b = tau*i/n, tau*(i+1)/n
        x, z = r*sin(a), r*cos(a)
        u, v = r*sin(b), r*cos(b)
        for j in range(3):
            y0 = y+h*(j+.5)/3
            m.beam((x, y0, z), (u, y0, v), h*.394 if j != 1 else h*.3,
                   style.wall if j == 1 else style.trim)
        m.strip((x, y-.47*h, z), (x, y+.62*h, z), style.foot,
                [(0, .114*h), (.41, .32*h), (1, .39*h)], 6)


def _ribs(r, y, height, style, n):
    for i in range(n):
        a = tau*i/n
        def point(d, t):
            return r*sin(a)*d, y+t*height, r*cos(a)*d
        for d, e, t, u in ((1, .8, 0, .58), (.8, .54, .58, .87), (.54, .25, .87, 1)):
            m.rod(point(d, t), point(e, u), .084, style.trim, 6)
        taper(point(1, -.02), point(1.04, .36), .138, .008, style.foot)


def hall(town, level):
    if town == "necropolis":
        for s in (-1, 1):
            x = -3.83 if s < 0 else 4.02
            _tracery(x, 4.72, 10.74, .76, necropolis)
            for dx in (-1.24, 1.24):
                _post(x+dx, 4.74, 0, 11.6, .25, necropolis)
            if level < 4:
                _rail(x-1.22, 4.83, x+1.22, 4.83, 8.67, .93, 7, PEWTER)
                for dx in (-1.18, 1.18):
                    _lamp(x+dx, 4.9, 8.6, 1.11, True)
    else:
        for s in (-1, 1):
            _tracery(3*s, 3.21, 10.85, .62, dungeon)
            if level < 4:
                _post(2.46*s, 3.04, 0, 12.12, .23, dungeon)
                _rail(1.47*s, 2.98, 3.02*s, 2.98, 9.55, .91, 6, BRONZE)
                _lamp(2.49*s, 3.16, 12.09, 1.24, False)
    if level == 2:
        for s in (-1, 1):
            _rail(2.57*s, 3.91 if town == "necropolis" else 2.78,
                  0, 3.91 if town == "necropolis" else 2.78, 10.94 if town == "necropolis" else 11.74,
                  1.09, 9, PEWTER)


def _sepulchres(up):
    for col in (-2, -1, 1, 2):
        for row in range(3):
            x, z = col*1.23, row*1.72-1.94
            if (row, col) == (2, -1):
                continue
            for s in (-1, 1):
                m.box(x+.32*s, .22, z+.31, .092, .058, 1.07, necropolis.trim)
                for t in ((1,) if up and col < 0 else (-1, 1)):
                    _post(x+.32*s, z+.25+t*.49, .19, .36, .079, necropolis)
            m.box(x, .23, z+.23, .144, .078, .81, PEWTER)
            m.box(x, .23, z+.1, .51, .082, .13, PEWTER)
    for i in range(11):
        for s in (-1, 1):
            m.box(s*.327, 0, -2.37+i*.49, .638, rand(.073, .116), .469,
                  pick((necropolis.foot, necropolis.wall)), .022)


def _barrow(creature, up):
    necro = creature in ("ghoul", "bone-dragon")
    style = necropolis if necro else dungeon
    # The beast dens have strata of broken rock between crystal or bone outcrops.
    dragon = creature == "bone-dragon"
    x, z, d, n = {"bone-dragon": (2.24, -.82, 7.98, 7), "ghoul": (2.21, -.32, 3.89, 8),
                  "manticore": (3.4, -.02, 4.91, 8), "troglodyte": (3.34, -.74, 3.64, 7)}[creature]
    for s in (-1, 1):
        centre = s*x+(.35 if dragon else 0)
        _wall(centre, z, d, .41 if dragon else .64, style, n)
        for j in range(n+1):
            v = z+d*(j/n-.5)
            h = (.44 if dragon else 1.03)+rand(.36, 1.11)
            u = centre-.21*s
            m.stone(u, 0, v, .51, h, style.foot, .91)
            for k in range(3 if creature == "troglodyte" or dragon else 4):
                a = tau*k/4
                dx, dz = .43*sin(a), .43*cos(a)
                m.strip((u+dx*.42, 0, v+dz*.42), (u+dx, rand(.67, 1.18)*h, v+dz),
                        pick((style.wall, style.trim, style.foot)),
                        [(0, .193), (.41, .215), (.87, .126), (1, .041)], 6, rough=.059)
            if not j % 3:
                _post(centre, v, 0, 1.16, .24, style)
                _lamp(centre, v, 1.14, .79, necro)


def quarter(town, name, up):
    if name == "skeleton":
        _sepulchres(up)
        return
    if name in ("ghoul", "bone-dragon", "troglodyte", "manticore"):
        _barrow(name, up)
        return
    if name in ("lich", "death-weaver"):
        lich = name == "lich"
        r, h = (2.84, 3.79) if lich else (1.92, 3.41)
        _ring(r+.24, h, .33, necropolis, 24)
        if not up:
            _ring(r+.31, .12, .29, necropolis, 24)
        if lich:
            _ribs(3.03, h+.37, 1.56, necropolis, 24)
            _ring(2.43, 4.9, .18, necropolis, 24)
            for i in range(8):
                a = tau*i/8
                _lamp(r*sin(a), r*cos(a), 4.11, .96, True)
        elif not up:
            for i in range(4):
                a = tau*i/4
                _lamp(r*sin(a), r*cos(a), 3.74, .82, True)
        return
    if name in ("scout", "spectator", "shadow-mistress", "shadow-horror"):
        _ring(2.21 if name != "shadow-horror" else 2.64, .1, .35, dungeon, 24)
        for s in (-1, 1):
            for j in range(4):
                a, b = s*(j+.5)*tau/10, s*(j+1.5)*tau/10
                _rail(2*sin(a), 2*cos(a), 2*sin(b), 2*cos(b), .48, .79, 4, BRONZE)
            if name == "spectator":
                for j in range(6):
                    a = s*(j+.5)*tau/12
                    x, y = 1.22*sin(a), 4.86+1.22*cos(a)
                    m.rod((x, y, .21), (x, y, 1.35), .138, BRONZE, 8)
                    _lamp(1.89*sin(a), 1.89*cos(a), .49, .71, False)
            if name == "scout":
                _ring_balcony(s)
        if name == "shadow-horror":
            _ring(2.21, .53, .26, dungeon, 18)
        if not up or name == "shadow-horror":
            _ring(2.07 if name != "shadow-horror" else 1.84, .39 if name != "shadow-horror" else .76,
                  .16, dungeon, 18)
        if name == "shadow-horror":
            for s in (-1, 1):
                for i in range(4):
                    _post(s*2.39, .7*i-1.42, 0, 2.4-.31*i, .215, dungeon)
        return
    style = necropolis if town == "necropolis" else dungeon
    if name == "vampire":
        _tracery(0, 1, 8.99, 1.01, style)
        for s in (-1, 1):
            _post(2.09*s, .95, 0, 6.42, .24, style)
            _tracery(4.29*s, 1.15, 5.83, .67, style)
            _lamp(2.09*s, .95, 6.42, .96, True)
        return
    if name == "minotaur":
        for s in (-1, 1):
            _rail(s*2.6, -2.4, s*2.6, 2.4, 1.66, .82, 10, PEWTER)
            _rail(s*2.6, -2.4, 0, -2.4, 2.42, .89, 8, PEWTER)
            for j in range(6):
                z = -2.4+.96*j
                _post(s*2.63, z, 0, 2.61-.17*z, .23, style)
                if not up or j > 1:
                    _lamp(s*2.63, z, 2.61-.17*z, .74, False)
        return
    w, z, length, h = {
        "wight": (1.98, 0, 3.84, 2.41 if not up else 3.54),
        "zombie": (2.19, -.22, 3.39, 2.51),
        "dark-knight": (2.26, 0, 4.41, 2.81),
        "medusa": (2.82, -.21, 3.67, 3.34),
        "dark-raider": (2.22, -.43, 3.93, 2.26),
    }[name]
    for s in (-1, 1):
        _wall(w*s, z, length, .49, style, 7)
        for i in range(5):
            v = z+length*(i/4-.5)
            _post(w*s, v, 0, h, .192, style)
            _lamp(w*s, v, h, .78, town == "necropolis")
            if i < 4:
                m.beam((w*s, h-.14, v), (w*s, h-.14, v+length/4), .21, style.trim)
    if name == "wight":
        _tracery(0, 2.09, h+2.55, .58, style)
        for s in (-1, 1):
            _rail(1.82*s, -1.81, 1.82*s, 1.81, h-.04, .91, 4, PEWTER)


def _ring_balcony(s):
    for j in range(6):
        a, b = s*j*tau/12, s*(j+1)*tau/12
        x, z = 2*sin(a), 2*cos(a)
        _rail(x, z, 2*sin(b), 2*cos(b), 4.34, .61, 3, PEWTER)
        m.beam((x*.58, 3.19, z*.58), (x, 4.24, z), .17, dungeon.trim)
