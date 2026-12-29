"""Necropolis and Dungeon halls and creature quarters. +Z approach, Y up.

At 1440p the rear plots span ~115–170 px, the front plots ~175–280 px.
Target 11–13k triangles for the Weaver and Mistress, cap 14k at 128–155 px.
Target 16–19k for the other dwellings, cap 20k at 160–365 px.
The low relief plots keep the existing picking limits, including the
1.4 m cemetery, 2.4 m dragon and 3 m beast's mouth. The upgraded halls
span about 340 × 498 and 240 × 573 px, target 16–19k, cap 20k.
"""
from math import cos, sin, tau

from site_architecture import drum, dungeon, lancet, necropolis, shadow, taper
from site_art import finish, m, pick, rand
import town_dungeon as cave
import town_necropolis as grave
import town_ashen_detail as detail


IVORY = "bfaf91"
CYAN = "65c6d0"
PURPLE = "a260e3"
IRON = "554a49"


def _masonry(x, z, width, depth, y, height, palette):
    """Broken bond at the corners, capstones above the last course."""
    m.box(x, y, z, width-.15, height, depth-.15, palette[0])
    rows = max(2, round(height/.46))
    for row in range(rows):
        pitch = height/rows
        for side in (-1, 1):
            for across in (True, False):
                length = width if across else depth
                inset = .02 if row % 2 == across else .18
                u = -length/2+inset
                while u < length/2-inset-.01:
                    v = min(length/2-inset, u+rand(.67, 1.18))
                    if v+.31 > length/2-inset:
                        v = length/2-inset
                    p = (u+v)/2
                    l = v-u-.017
                    dx = p if across else side*(width/2-.093)
                    dz = side*(depth/2-.093) if across else p
                    m.box(x+dx, y+pitch*row, z+dz, l if across else .184,
                          pitch-.016, .184 if across else l, pick(palette))
                    u = v
    m.box(x, y+height-.096, z, width+.12, .144, depth+.12, palette[-1])


def _arch(x, z, base, span, top, style):
    """A pair of recessed leaves, carved jambs and pointed voussoirs."""
    for i in range(-4, 5):
        u = span*i/9
        m.box(x+u, base, z+.04, span*.107, top-base+span*.57-.97*abs(u), .118,
              pick(("322b31", "221f25", "2c272b")))
    for s in (-1, 1):
        for y in (.22, .78):
            m.box(x+s*span*.254, base+y*(top-base), z+.11, span*.45, .083, .068, IRON)
        for a, tint, w in ((.53, style.foot, .14), (.65, style.trim, .103)):
            u = s*span*a
            drum(x+u, z+.094, base, top-base, w, tint, 7)
            for y in (base, top-.13):
                drum(x+u, z+.094, y, .14, w*1.39, tint, 7)
            prev = (x+u, top, z+.094)
            for k, h in ((.87, .33), (.53, .69), (0, 1)):
                p = (x+k*u, top+h*span*a*1.3, z+.094)
                m.beam(prev, p, w*1.82, tint)
                prev = p


def _gable(x, z, width, depth, y, rise, style):
    """Individually lapped slate courses with a broad storm bargeboard."""
    for s in (-1, 1):
        front = z+s*depth*.5
        m.face([(x-width/2, y, front), (x+width/2, y, front), (x, y+rise, front)][::s],
               style.wall)
        for sign in (-1, 1):
            m.beam((x+sign*width*.53, y-.09, front), (x, y+rise+.12, front),
                   .126, style.trim, 1.94)

        def slope(v, t, lift):
            return x+s*(.527*width*t+lift), y+rise*(1-t)+lift, z+v

        n = max(4, round(depth/.42))
        rows = max(4, round(rise/.27))
        for j in range(rows):
            a, b = j/rows, (j+1)/rows
            for i in range(n):
                lo, hi = depth*(i/n-.5), depth*((i+1)/n-.5)
                h = rand(.031, .087)
                p, q = slope(lo, b, h), slope(hi, b, h)
                m.face([slope(lo, a, 0), slope(hi, a, 0), q, p][::s], style.roof, rand(.71, 1.39))
                m.face([p, q, slope(hi, b, 0), slope(lo, b, 0)][::s], style.foot)
        m.box(x+s*width*.512, y-.139, z, .14, .16, depth, style.foot)
    m.box(x, y+rise-.02, z, .22, .16, depth+.17, style.trim)


def _fire(x, z, y, light):
    with finish("Alloy"):
        m.strip((x, y, z), (x, y+.48, z), IRON,
                [(0, .22), (.16, .19), (.32, .105), (.89, .29), (1, .3)], 8)
        for i in range(7):
            a = i*tau/7
            m.rod((x, y+.19, z), (x+.31*sin(a), y+.63, z+.31*cos(a)), .031, IRON, 4)
    with finish("Flame"):
        for j in (-1, 0, 1):
            u = x+j*.108
            m.strip((u, y+.47, z), (u+.11, y+1.18-.24*abs(j), z), light,
                    [(0, .086), (.28, .15), (1, .005)], 6)


def _stair(z, width, palette, count=5):
    for j in range(count):
        m.box(0, 0, z+.12+j*.208, width+.064*j, (count-j)*.139, .219, pick(palette))
    for s in (-1, 1):
        u = s*(.5*width+.16)
        m.beam((u, .139*count+.32, z), (u, .32, z+count*.208), .29, palette[-1])
        for j in range(count):
            m.box(u, 0, z+.12+j*.208, .26, (count-j)*.139+.17, .219, pick(palette))


def _pier(x, z, base, h, r, style):
    m.strip((x, base, z), (x, base+h, z), style.wall,
            [(0, r*1.31), (.09, r*1.24), (.14, r), (.86, r*.85),
             (.92, r*1.28), (1, r*1.43)], 8)
    for y in (.1, .88):
        drum(x, z, base+h*y, .094, r*1.3, style.trim, 8)
    for i in range(6):
        a = i*tau/6
        m.rod((x+r*sin(a), base+h*.142, z+r*cos(a)),
              (x+r*.86*sin(a), base+h*.86, z+r*.86*cos(a)), r*.119, style.trim, 4)


def _chapel(style, w, d, h, rise):
    front = .81
    z = front-d*.5
    palette = cave.SLATE if style == dungeon else grave.ASHLAR
    _masonry(0, z, w, d, 0, h, palette)
    _gable(0, z, w+.16, d+.32, h, rise, style)
    _stair(front, 1.46, palette)
    _arch(0, front, .66, 1.13, min(2.26, h-.65), style)
    for s in (-1, 1):
        _pier(s*(w/2-.25), front+.07, .01, h, .21, style)
        for i in (-1, 0, 1):
            v = z+i*d*.29
            lancet(s*.5*w, h*.29, v, .54, h*.57, style.light, s*tau/4)
            m.box(s*w/2, h*.26, v, .25, .11, .69, style.trim)


def _graves(up):
    """An open grave beside the processional lane, enclosed in iron after promotion."""
    for row in range(3):
        for col in (-2, -1, 1, 2):
            x, z = col*1.23, row*1.72-1.94
            if row == 2 and col == -1:
                m.box(x, 0, z, .86, .034, 1.3, "191719")
                for j in range(9):
                    m.rubble(x-.43, 0, z-.51+j*.13, .157, rand(.17, .41), grave.BASALT[0])
            else:
                m.box(x, 0, z+.27, .927, .16, 1.34, pick(grave.ASHLAR), .032)
                m.box(x, .12, z+.27, .76, .11, 1.18, grave.CAPS[0])
            h = rand(.72, 1.23)
            m.strip((x, 0, z-.42), (x+rand(-.14, .14), h, z-.42), pick(grave.CAPS),
                    [(0, .44), (.7, .35), (.81, .39), (1, .13)], 6, aspect=.37)
            for j in range(3):
                m.box(x, h*(.39+j*.106), z-.28, .317-.049*j, .031, .04, shadow)
    for s in (-1, 1):
        for j in range(9):
            m.rubble(s*3.13, 0, -2.37+.573*j, .29, rand(.33, .71), pick(grave.BASALT))
        x = s*1.05
        m.box(x, 0, 2.64, .48, .82, .48, necropolis.foot)
        _fire(x, 2.64, .21, CYAN)
        if up:
            for u, z, a, b in ((x, 2.64, 3.28*s, 2.64), (3.28*s, 2.64, 3.28*s, -2.72),
                               (3.28*s, -2.72, 0, -2.72)):
                for y in (.38, .81):
                    m.beam((u, y, z), (a, y, b), .064, IRON)
                n = round((abs(u-a)+abs(z-b))/.239)
                for j in range(n):
                    p, q = u+(a-u)*j/n, z+(b-z)*j/n
                    m.strip((p, 0, q), (p, rand(1.09, 1.37), q), IRON,
                            [(0, .039), (.73, .034), (.8, .092), (1, .004)], 4)


def _vault(creature, up):
    if creature == "ghoul":
        # A low lintel half buried in the barrow. Broken turf hangs over
        # the outer stones, leaving the central vault exposed.
        _masonry(0, -.78, 3.55, 3.18, 0, 2.31, grave.ASHLAR)
        _arch(0, .81, .39, 1.17, 1.63, necropolis)
        _stair(.81, 1.53, grave.ASHLAR, 3)
        for i in range(-3, 4):
            for j in range(5):
                h = 3.51-.085*i*i-.064*(j-2)**2
                m.rubble(i*.524, 1.27, -2.01+j*.59, .64, h-1.27, pick(grave.BASALT))
        for i in range(7):
            m.box((i-3)*.51, 2.14, .87, .49, .34+.17*sin(i*.53), .51, pick(grave.CAPS))
        for s in (-1, 1):
            for j in range(8):
                m.stone(s*2.08, 0, -2.27+j*.51, .67, rand(.95, 2.54), pick(grave.BASALT))
            if up:
                _pier(s*1.29, 1.61, 0, 2.39, .26, necropolis)
                _fire(s*1.29, 1.61, 2.38, CYAN)
                m.beam((s*1.29, 2.29, 1.61), (s*1.29, 2.61, .84), .275, necropolis.trim)
        return
    if creature == "vampire":
        _chapel(necropolis, 6.29, 3.24, 6.56, 4.52)
        for i in range(-2, 3):
            lancet(i*.59, 3.72, .82, .46, 4.31-.59*abs(i), "619dab")
        for s in (-1, 1):
            x = s*4.29
            _masonry(x, -.53, 2.59, 2.82, 0, 4.95, grave.ASHLAR)
            _gable(x, -.53, 2.86, 3.32, 4.95, 2.68, necropolis)
            for i in (-1, 1):
                lancet(x+i*.44, 1.16, .89, .69, 3.44, "49768a")
                # The gable returns are visible looking down either aisle.
                z = -.53+i*.64
                lancet(x+1.3*s, 1.36, z, .72, 2.78, "395865", s*tau/4)
                m.box(x+1.33*s, 1.19, z, .38, .21, .94, grave.CAPS[1])
                m.beam((x+1.66*s, .12, z), (x+1.33*s, 1.2, z), .27, grave.ASHLAR[2])
            # A single chimney and steep dormer break the roof line.
            if s == -1:
                _masonry(x+.28, -1.14, .78, .91, 6.35, 2.95, grave.ASHLAR)
            else:
                _masonry(x, .92, 1.09, .76, 4.93, 1.77, grave.ASHLAR)
                _gable(x, .92, 1.24, .93, 6.7, .97, necropolis)
                lancet(x, 5.19, 1.31, .56, 1.42, "60949f")
            if up:
                _pier(x, 1.63, 0, 7.61, .53, necropolis)
                m.strip((x, 7.54, 1.63), (x, 12.77, 1.63), necropolis.roof,
                        [(0, 1.05), (.31, .54), (1, .015)], 8)
                for j in range(3):
                    m.box(x, 6.81+j*.28, 1.63, 1.41, .147, 1.36, pick(grave.CAPS))
                _fire(s*1.83, 1.76, 0, CYAN)
        return
    # A mortuary workshop grows handling gear above its pitched roof.
    _chapel(necropolis, 3.41, 2.84, 3.31, 1.16)
    m.box(-.94, 3.16, -.92, .81, 1.44, .78, necropolis.foot)
    for j in range(3):
        m.box(-.94, 4.28+j*.21, -.92, .94, .17, .92, pick(grave.ASHLAR))
    for j in (-1, 0, 1):
        m.beam((j*1.14, 2.91, .81), (j*1.14, 2.49, 1.81), .153, m.bark)
    for j in range(10):
        u = (j-4.5)*.274
        m.beam((u, 3.02, .81), (u, 2.59, 1.78), .265, pick(("463738", "574741")), .49)
    for s in (-1, 1):
        x = s*1.88
        for j in range(3):
            y = .37+j*.72
            m.box(x, y, -.21, .71, .14, 2.18, m.bark)
            m.strip((x, y+.13, -.18), (x, y+.49, -.18), "645651",
                    [(0, .31), (.83, .4), (1, .37)], 6, aspect=2.21)
        if up:
            _pier(x, -.27, 0, 5.57, .307, necropolis)
            _fire(x, -.27, 5.57, CYAN)
            for j in range(8):
                def rope(t):
                    return x*t, 5.41-1.08*(1-t*t), -.27
                m.rod(rope(j/8), rope((j+1)/8), .056, IRON, 5)


def _belfry(up):
    """Open-sided bell frame on a square stair tower, with a steep tiled hood."""
    for i in range(4):
        m.box(0, .137*i, 0, 3.9-i*.29, .146, 3.9-i*.29, pick(grave.CAPS))
    roof = 5.34 if up else 4.24
    floor = roof-1.89
    _masonry(0, 0, 2.97, 2.87, .53, floor-.53, grave.ASHLAR)
    _arch(0, 1.44, .47, 1.12, floor-.73, necropolis)
    for s in (-1, 1):
        lancet(1.49*s, .83, 0, .57, floor-.91, "538194", s*tau/4)
        for t in (-1, 1):
            x, z = 1.49*s, 1.43*t
            _pier(x, z, floor-.11, 2.06, .23, necropolis)
            m.beam((x*1.28, 0, z*1.28), (x, floor, z), .392, pick(grave.CAPS))
            m.beam((x, floor+.82, z), (x*.36, roof, z), .16, grave.BASALT[0])
            if up:
                taper((x, roof, z), (x, roof+1.63, z), .34, .024, necropolis.roof)
                _fire(x*1.22, z*1.22, .71, CYAN)
    m.box(0, floor-.19, 0, 3.87, .27, 3.83, necropolis.trim)
    m.box(0, roof-.11, 0, 3.91, .19, 3.91, grave.BASALT[0])
    m.strip((0, floor+.31, 0), (0, roof, 0), "716556",
            [(0, .91), (.12, .91), (.21, .74), (.74, .53), (.82, .61), (1, .18)], 12)
    drum(0, 0, floor+.14, .34, .17, IRON)
    _gable(0, 0, 3.92, 4.08, roof, 2.29 if up else 1.71, necropolis)
    for i in (-1, 0, 1):
        lancet(.54*i, roof+.14, 2.048, .36, 1.41-.56*abs(i), "446d76")


def _sanctum(creature, up):
    """Lich colonnade or eight-legged bone pavilion."""
    lich = creature == "lich"
    r = 2.84 if lich else 1.92
    h = 3.79 if lich else 3.41
    for i in range(4):
        drum(0, 0, .138*i, .148, r+.38-.1*i, pick(grave.ASHLAR), 12)
    drum(0, 0, .51, h-.41, .65*r, necropolis.foot, 8)
    _arch(0, .65*r, .54, 1.03, 2.31, necropolis)
    for i in range(8):
        a = (i+.5)*tau/8
        u, v = sin(a), cos(a)
        _pier(r*u, r*v, .53, h-.47, .24, necropolis)
        lancet(.603*r*u, .92, .603*r*v, .47, h-.91, CYAN, a)
    drum(0, 0, h, .37, r+.32, necropolis.wall, 12)
    for i in range(24):
        a = i*tau/24
        x, z = r*sin(a), r*cos(a)
        m.box(x, h-.21, z, .24, .45, .23, pick(grave.CAPS))
        if 1 < i < 23:
            m.strip((x, .47, z), (x, 1.65, z), IRON,
                    [(0, .076), (.77, .05), (.83, .123), (1, .011)], 5)
        if 1 < i < 22:
            for y in (.78, 1.22):
                b = (i+1)*tau/24
                m.beam((x, y, z), (r*sin(b), y, r*cos(b)), .073, IRON)
    if lich:
        m.strip((0, h+.37, 0), (0, 5.72, 0), necropolis.roof,
                [(0, 3.03), (.58, 2.42), (.87, 1.63), (1, .77)], 12)
        if up:
            for s in (-1, 1):
                for j in (-1, 1):
                    x, z = s*2.51, j*2.51
                    _pier(x, z, 0, 5.25, .35, necropolis)
                    _fire(x, z, 5.25, CYAN)
    else:
        for i in range(8):
            a = (i+.5)*tau/8
            u, v = sin(a), cos(a)
            last = (u*2.68, 0, v*2.68)
            for r0, y in ((2.31, 2.13), (2.59, 4.57), (1.43, 5.14), (.35, 4.84)):
                p = u*r0, y, r0*v
                taper(last, p, .21, .14, IVORY if up else "635c59")
                last = p
            if up:
                taper((u*2.59, 4.57, v*2.59), (u*1.14, 7.14, v*1.14), .33, .014, IVORY)
                _fire(1.19*u, 1.19*v, 4.42, CYAN)


def _dragon(up):
    """Collapsed ribcage. With the ghost, light travels between the vertebrae."""
    def spine(t):
        return 1.32-.34*t-2.37*t*t, .51+1.14*sin(t*tau*.5), -5.17+10.06*t

    for i in range(19):
        t = i/19
        x, y, z = spine(t)
        m.strip((x, y, z), spine(t+.052), IVORY,
                [(0, .29), (.26, .21), (.79, .21), (1, .29)], 7, rough=.096)
        taper((x, y, z), (x+.12, y+.56, z-.26), .172, .009, IVORY)
        for s in (-1, 1):
            if 3 < i < 15:
                last = (x, y, z)
                for j in range(1, 7):
                    a = j*.294
                    p = x+s*(1.15+.52*sin(5*t))*sin(a), .23+(y-.02)*cos(a), z+.38*sin(a)
                    taper(last, p, .17-.018*j, .152-.018*j, IVORY, 6)
                    last = p
            if up and i % 2:
                with finish("Glow"):
                    taper((x+s*.21, y, z), (x+s*.66, y+.61, z+.21), .14, .014, CYAN)
    x, y, z = spine(1)
    m.strip((x, y, z), (x-1.29, .43, z+2.19), IVORY,
            [(0, .38), (.24, .93), (.71, .47), (1, .58)], 9, rough=.04)
    for s in (-1, 1):
        u = x-.25+s*.69
        m.rod((u, .91, z+.47), (u-.17, 1.12, z+.82), .253, shadow, 7)
        p = u+s*.54, 1.63, z-.11
        taper((u, .77, z+.37), p, .34, .207, IVORY)
        taper(p, (u+s*.79, 2.16, z-1.22), .209, .007, IVORY)
        for i in range(6):
            v = x-.7-.12*i+s*.44
            taper((v, .58, z+1.05+.19*i), (v, .06, z+1.19+.19*i), .108, .018, IVORY)
        for j in range(7):
            m.rubble(.35+s*2.42, 0, -3+j*1.17, .39, rand(.26, .61), pick(grave.ASHLAR))
        if up:
            for j in range(3):
                _fire(.35+s*2.42, -3+j*2.34, .38, CYAN)


def _cavalry(up):
    style = necropolis
    _chapel(style, 3.65, 3.21, 3.26, 1.57)
    # Twin, iron-shod braces prop up the slate eaves above the hitching rails.
    for s in (-1, 1):
        x = 2.23*s
        for j in range(5):
            z = -2.17+j*1.06
            m.strip((x, 0, z), (x, 1.99, z), IRON,
                    [(0, .14), (.78, .09), (.85, .17), (1, .014)], 5)
        for y in (.37, .98, 1.45):
            m.beam((x, y, -2.17), (x, y, 2.19), .113, IRON)
        for z in (-1.91, .21):
            m.beam((x, .38, z), (s*1.83, 3.28, z), .179, style.foot)
            for h in (.3, 1.51):
                m.box(x-s*.134*(h-.38), h, z, .29, .15, .29, IRON)
            m.beam((s*1.83, 3.23, z), (x, 2.71, z), .154, style.trim)
        # A scalloped horse shield and paired lances on each side of the door.
        m.strip((s*1.34, 1.13, 1.21), (s*1.34, 2.58, 1.21), style.trim,
                [(0, .022), (.61, .4), (1, .38)], 7, aspect=.38)
        for j in (-1, 1):
            taper((s*1.34, .38, 1.13), (s*1.34+j*.69, 3.31, 1.13), .086, .022, IRON)
        if up:
            _pier(x, -1.61, 0, 5.21, .27, style)
            _fire(x, -1.61, 5.21, style.light)
            for y in (3.63, 4.49):
                m.beam((x, y, -1.61), (s*.19, 4.62, -1.61), .19, style.trim)


def _raiders(up):
    """Split stalls carved into the cavern. Veins follow the tilted roof plates."""
    _masonry(0, -1.78, 3.89, .75, .02, 2.83, cave.SLATE)
    for i in range(-2, 3):
        h = (2.91, 3.67, 4.94, 4.18, 3.25)[i+2]
        x = i*.89
        m.strip((x, .06, -1.32), (x+.18, h, -1.33), pick(cave.SLATE),
                [(0, .77), (.53, .63), (.69, .58), (1, .036)], 7, .39, .041, 1.62)
        m.beam((x, 2.76, -1.89), (x+.09, 2.39, .64), .21, dungeon.foot, 4.29)
        cave._shard(x, -.78, 2.55, .28, h*.46, i*.67, .34, i%2 == 1)
    for i in (-1, 0, 1):
        x = i*1.91
        _pier(x, .46, .06, 2.56, .26, dungeon)
        cave._needle(x, .46, 2.59, 1.56, .31)
        if up:
            cave._needle(x, -1.43, 2.91, 3.31-.97*abs(i), .55)
            for h in (2.68, 3.09):
                m.beam((x, h, -1.43), (x, h-.28, .52), .143, cave.SILVER)
        for j in range(4):
            m.box(x, 0, -1.13+.45*j, .17, 1.31, .431, pick(cave.SLATE))
    for s in (-1, 1):
        _arch(.96*s, -.89, .01, 1.1, 1.56, dungeon)
        for j in range(5):
            taper((s*(1.85-.15*j), 2.39, .55), (s*(1.74-.15*j), 1.7+.14*j, .56),
                  .132, .011, IVORY)
        for j in range(4):
            z = .39+j*.52
            m.box(s*1.86, 0, z, .21, 1.13, .179, dungeon.trim)
            if j < 3:
                m.rod((s*1.86, .98, z), (s*1.86, .98, z+.52), .076, IRON, 6)
        if up:
            _fire(s*.94, .42, 2.65, PURPLE)


def _den(beast, up):
    """Riven cavern with a torchlit throat, or a colony of mushroom caves."""
    for i in range(-4, 5):
        x = i*.77
        h = 2.85-.059*i*i if beast else 4.33-.124*i*i
        m.strip((x, 0, -.9), (x+.17, h, -.9), pick(cave.SLATE),
                [(0, .87), (.63, .78), (.84, .62), (1, .17)], 7, i, .059, 2.31)
    if beast:
        m.strip((0, .79, -.58), (0, .79, 1.53), "161421",
                [(0, .89), (1, 1.08)], 12, aspect=1.79)
        m.strip((0, 2.08, .31), (0, 1.93, 2.05), dungeon.foot,
                [(0, .67), (.69, .53), (1, .41)], 10, aspect=3.56)
        for i in range(-5, 6):
            x = i*.29
            taper((x, 1.92, 1.93), (x, 1.16-.028*i*i, 1.85), .157, .012, IVORY)
        for s in (-1, 1):
            for j in range(7):
                p = (s*(1.84+.24*j), 1.42-.13*j, 1.47-.43*j)
                q = (s*(1.44+.24*j), 2.76-.12*j, 1.16-.46*j)
                m.strip(p, q, pick(cave.SLATE), [(0, .42), (.61, .49), (1, .08)], 7)
                for k in range(3):
                    m.stone(s*rand(2.31, 3.64), 0, rand(1.11, 3.84), .29, rand(.21, .71),
                            pick(cave.SLATE))
            _fire(s*.95, 1.67, .06, "ff9147")
            for j in range(8):
                m.rubble(s*(2.08+.12*j), 0, 1.15-.61*j, .66, rand(1.09, 2.36), pick(cave.SLATE))
            for j in range(7):
                taper((s*(2.11-.13*j), 0, 2.14+.29*j),
                      (s*(1.71-.13*j), 1.13-.074*j, 2.07+.29*j), .192, .02, IVORY)
            if up:
                # The scorpion's hooked barb hangs above each side of the path.
                prev = (s*2.99, .21, 1.21)
                for j in range(10):
                    a = j*.241
                    p = s*(3.46-.49*sin(a)), .39+2.17*sin(a), 2.91-1.6*cos(a)
                    taper(prev, p, .309, .231, "77616a", 7)
                    prev = p
                taper(prev, (s*2.71, .86, 4.37), .39, .027, IVORY)
    else:
        for x in (-1.71, 0, 1.71):
            _arch(x, .92, .05, 1.04, 1.46, dungeon)
            _fire(x, 1.18, .05, "ff964f")
        for j in range(22):
            a = tau*j/22
            x, z = 2.41*cos(a), 1.77*sin(a)
            if z > 0 and abs(x) < 1:
                continue
            h = rand(.73, 1.54)+(2.41 if up and z < 0 else 0)
            m.strip((x, 0, z), (x*1.12, h, z), "8d8890",
                    [(0, .24), (.72, .12), (1, .18)], 6)
            with finish("Glow"):
                m.strip((x*1.12, h, z), (x*1.12, h+.37, z), pick(("57668e", "6e468c")),
                        [(0, .26), (.19, .54), (.86, .28), (1, .055)], 8)
        if up:
            for x in (-1.91, 1.91):
                cave._spire(x, -.84, .71, 1.16, 5.21, 6.72, 1)


def _temple(up):
    _chapel(dungeon, 4.23, 2.64, 3.34, 1.39)
    for s in (-1, 1):
        for j in range(3):
            _pier(s*(1.05+j*.84), 1.63, 0, 3.29, .241, dungeon)
        m.box(s*1.92, 3.25, 1.14, 2.21, .22, 1.67, dungeon.trim)
        last = (s*2.88, 3.48, 1.82)
        for i in range(1, 14):
            a = i/13
            p = s*(2.88-2.31*a), 3.57+a+.19*cos(a*13), 1.81+.17*sin(a*13)
            taper(last, p, .139, .144, "aa9e89", 7)
            last = p
        if up:
            m.strip(last, (s*.43, 5.39, 1.77), IVORY,
                    [(0, .159), (.53, .42), (1, .19)], 7)
            _fire(2.62*s, -.97, 0, "ffb163")
            cave._needle(s*2.71, 1.61, 3.46, 1.83, .349)


def _labyrinth(up):
    m.box(0, 0, 0, 5.69, .21, 5.22, dungeon.foot)
    for x, z, u, v in ((-3, 3, -1, 3), (3, 3, 1, 3), (-3, -3, 3, -3),
                       (-3, -3, -3, 3), (3, -3, 3, 3), (-2, -2, -2, 2),
                       (-2, 2, 1, 2), (-2, -1, 1, -1), (-1, -2, 2, -2),
                       (2, -2, 2, 1), (-1, 1, 2, 1), (-1, 0, -1, 1)):
        n = abs(x-u)+abs(z-v)
        for j in range(n):
            a, b = .87*(x+(u-x)*(j+.5)/n), .8*(z+(v-z)*(j+.5)/n)
            h = 1.91-.17*b
            for k in range(4):
                m.box(a, k*h/4, b, .34 if x == u else .864, .244*h,
                      .31 if z == v else .794, pick(cave.SLATE))
            m.box(a, h, b, .43 if x == u else .87, .119,
                  .39 if z == v else .8, dungeon.trim)
    for s in (-1, 1):
        x = s*1.07
        _pier(x, 2.41, 0, 2.87, .33, dungeon)
        for u in (-1, 1):
            p = (x+u*.44, 3.23, 2.44)
            taper((x, 2.83, 2.41), p, .212, .136, IVORY)
            taper(p, (x+u*.59, 3.97, 2.41), .138, .017, IVORY)
        if up:
            cave._spire(2.34*s, -2.13, .52, .11, 3.98, 5.39, 1)
            _fire(x, 2.4, 2.86, "ff9852")


def _watch(creature, up):
    scout = creature == "scout"
    eye = creature == "spectator"
    high = 4.31 if scout else 5.31
    for j in range(4):
        drum(0, 0, .141*j, .16, 2.25-.125*j, pick(cave.SLATE), 10)
    if eye:
        # A watchful lens borne in an open cradle, with two pairs of
        # hooked prongs. Leave the round silhouette clear of the spires.
        m.strip((0, .54, 0), (0, high-1.11, 0), dungeon.foot,
                [(0, 1.83), (.18, 1.51), (.72, .87), (.98, 1.15), (1, 1.13)], 12)
        for i in range(10):
            a = tau*i/10
            taper((1.69*sin(a), .62, 1.69*cos(a)),
                  (.98*sin(a), high-1.22, .98*cos(a)), .181, .11, dungeon.wall)
        m.strip((0, high-.45, -1.56), (0, high-.45, 1.28), dungeon.roof,
                [(0, .36), (.18, 1.14), (.51, 1.54), (.78, 1.31), (1, 1.08)], 12)
        for s in (-1, 1):
            for t in (-1, 1):
                m.beam((1.07*s, 3.31, .56*t), (1.63*s, high-.32, .76*t), .31, cave.BLACK)
                taper((1.63*s, high-.32, .76*t), (1.36*s, high+1.84, .43*t), .227, .027, dungeon.trim)
    else:
        cave._spire(0, 0, 1.34, .54, high, high+1.97, 1)
    _arch(0, 1.32, .59, 1.03, 1.84, dungeon)
    for s in (-1, 1):
        _pier(s*1.57, .81, .39, high-.49, .24, dungeon)
        if eye:
            cave._needle(1.6*s, .81, high-.21, 2.72, .34)
        if up:
            if scout:
                # The landing becomes a covered lookout. One tall post
                # watches the switchback, the other anchors the gangway.
                peak = high+3.01 if s > 0 else high+1.41
                _pier(s*1.8, -.51, .08, peak-1.03, .41, dungeon)
                cave._needle(s*1.8, -.51, peak-1.01, 1.02, .38)
                m.beam((s*1.8, high-1.21, -.51), (s*1.11, high, 1.57), .24, dungeon.trim)
            elif eye:
                cave._spire(s*1.57, -1.1, .61, .08, high+.56, high+3.01, 1)
            else:
                cave._shard(s*1.34, -.38, .11, .96, high+2.9, s*tau/4, .82, True)
            _fire(s*1.56, .81, high, "ff914a")
    if scout:
        drum(0, 0, high-.14, .21, 2.27, dungeon.trim, 12)
        for i in range(12):
            a, b = i*tau/12, (i+1)*tau/12
            p = 2*sin(a), high+.81, 2*cos(a)
            taper((p[0], high, p[2]), p, .11, .073, IRON)
            m.rod(p, (2*sin(b), high+.81, 2*cos(b)), .062, dungeon.trim, 5)
        if up:
            m.strip((0, high+1.14, 0), (0, high+2.54, 0), dungeon.roof,
                    [(0, 2.31), (.18, 1.66), (.79, .69), (1, .09)], 12)
            for i in range(6):
                a = i*tau/6
                drum(1.92*sin(a), 1.92*cos(a), high, 1.26, .091, dungeon.trim, 6)
    elif eye:
        for r, v in ((1.12, 1.41), (.94, 1.59), (.74, 1.71)):
            m.rod((0, high-.45, v-.42), (0, high-.45, v), r, dungeon.trim, 12)
        with finish("Glow"):
            m.rod((0, high-.45, 1.71), (0, high-.45, 1.81), .67, PURPLE, 12)
        m.strip((0, high-1.02, 1.79), (0, high+.12, 1.79), shadow,
                [(0, .011), (.5, .21), (1, .011)], 6)
    else:
        for i in range(7):
            a = (i+1)*tau/8
            cave._shard(1.83*sin(a), 1.83*cos(a), .35, .39, 4.25+(i % 3), a, .51, True)


def _rift(up):
    """A lightless fissure cradled by two serrated stone hands."""
    for i in range(6):
        drum(0, 0, .156*i, .17, 2.71-.18*i, pick(cave.SLATE), 12)
    m.strip((0, .84, 0), (0, 6.32, 0), "0b0913",
            [(0, 1.01), (.48, 1.52), (.83, 1.13), (1, .173)], 10, aspect=.32)
    for s in (-1, 1):
        for j in range(5):
            z = -1.47+.71*j
            h = 7.24-.81*j+(1.45 if up else 0)
            p, q = (s*2.18, .39, z), (s*2.37, h*.61, z)
            end = (s*(.53+.31*j), h, z-.29)
            m.strip(p, q, pick(cave.SLATE), [(0, .59), (.73, .45), (1, .54)], 6)
            taper(q, end, .54, .017, dungeon.foot)
            with finish("Glow"):
                taper((s*1.71, .64, z), (s*1.89, h*.61, z), .079, .044, PURPLE)
        if up:
            cave._spire(s*1.17, -1.49, .81, .24, 6.79, 9.16, 2)
        _fire(s*1.16, 1.24, .81, PURPLE)
        for i in range(6):
            a = (.5+i)*tau/12
            u, v = s*sin(a), cos(a)
            cave._shard(1.69*u, 1.69*v, .71, .31, 1.35+i*.41, a*s, .63, True)
            prev = (u*2.37, 3.96, v*1.93)
            for j in range(7):
                p = (u*(2.37-.27*j), 3.96-.42*j, 1.93*v+.11*sin(j*1.9))
                if j:
                    taper(prev, p, .109, .073, dungeon.wall, 5)
                prev = p


def _hall(town, level):
    if town == "necropolis":
        grave.hall(level)
        grave._tower(-6.78, .44, 2.63, 10.02)
        if level >= 3:
            grave._tower(5.96, -.47, 2.34, 13.42)
            for s in (-1, 1):
                _pier(s*2.99, 5.31, 0, 6.41, .43, necropolis)
                _fire(s*2.99, 5.31, 6.41, CYAN)
        if level == 4:
            _masonry(0, 2.02, 3.23, 2.34, 10.85, 3.61, grave.ASHLAR)
            _gable(0, 2.02, 3.41, 2.51, 14.46, 3.61, necropolis)
            for j in (-1, 0, 1):
                lancet(j*.697, 11.83, 3.2, .54, 2.44, CYAN)
            for s in (-1, 1):
                _fire(s*3.86, 3.24, 13.82 if s > 0 else 13.02, CYAN)
                for j in (-1, 1):
                    _pier(s*1.72, 2.03+1.23*j, 10.77, 4.62, .26, necropolis)
                    taper((s*1.72, 15.26, 2.03+1.23*j), (s*1.72, 16.91, 2.03+1.23*j),
                          .33, .012, necropolis.roof)
    else:
        cave.hall(level)
        for s in (-1, 1):
            cave._spire(s*1.34, 2.27, .73, 11.59, 14.14, 17.56, 1)
            if level >= 3:
                cave._spire(s*3.16, 0, .77, 11.44, 16.65, 20.86, 2)
                _fire(s*2.21, 2.74, 11.73, PURPLE)
            if level == 4:
                cave._spire(s*1.54, -2.61, .71, 11.51, 18.54, 22.09, 2)
                _pier(s*1.93, 3.21, 0, 10.69, .24, dungeon)
                cave._needle(s*1.93, 3.21, 10.69, 3.57, .39)
        if level == 4:
            cave._shard(0, 2.76, 11.86, .76, 6.47, 0, .06, True)


def _verge(town, creature, up):
    """Split paving, bedrock and offerings either side of the entrance."""
    necro = town == "necropolis"
    palette = grave.ASHLAR if necro else cave.SLATE
    front = {"vampire": 1.97, "ghoul": 2.11, "medusa": 1.8, "bone-dragon": 3.77,
             "skeleton": 1.81, "manticore": 3.72, "lich": 3.24, "troglodyte": 1.84}.get(creature, 2.19)
    for s in (-1, 1):
        if creature not in ("bone-dragon", "skeleton", "manticore"):
            for j in range(3):
                m.box(s*.431, 0, front+j*.206, .84, .095-.018*j, .203, pick(palette), .018)
        for j in range(14):
            u = s*rand(1.37, 2.28)
            z = front-rand(.07, .96)
            m.rubble(u, .02, z, rand(.106, .27), rand(.084, .39), pick(palette))
            if j % 3:
                m.stone(u, .08, z, .129, rand(.22, .58), pick(palette))
        if creature in ("ghoul", "vampire", "medusa", "manticore", "bone-dragon", "skeleton"):
            continue
        x = s*1.69
        _masonry(x, front, .61, .62, 0, 1.02, palette)
        if necro:
            _fire(x, front, 1.06, CYAN)
        else:
            cave._needle(x, front, 1.04, 1.69, .38)
            with finish("Glow"):
                drum(x, front, 1.14, .086, .39, PURPLE, 8)
        if up:
            _pier(s*2.17, front-.54, 0, 1.68, .18, necropolis if necro else dungeon)
            m.beam((x, .98, front), (s*2.17, 1.52, front-.54), .14, palette[-1])


def draw(town, plot, level):
    if plot == "town-hall":
        _hall(town, level)
        detail.hall(town, level)
        return
    creature = plot.removeprefix("dwelling-"+town+".")
    up = level == 2
    if creature == "skeleton":
        _graves(up)
    elif creature in ("ghoul", "vampire", "zombie"):
        _vault(creature, up)
    elif creature == "wight":
        _belfry(up)
    elif creature in ("lich", "death-weaver"):
        _sanctum(creature, up)
    elif creature == "bone-dragon":
        _dragon(up)
    elif creature == "dark-knight":
        _cavalry(up)
    elif creature == "dark-raider":
        _raiders(up)
    elif creature in ("manticore", "troglodyte"):
        _den(creature == "manticore", up)
    elif creature == "medusa":
        _temple(up)
    elif creature == "minotaur":
        _labyrinth(up)
    elif creature in ("spectator", "shadow-mistress", "scout"):
        _watch(creature, up)
    elif creature == "shadow-horror":
        _rift(up)
    else:
        raise ValueError(f"Unknown plot {town}/{plot}")
    _verge(town, creature, up)
    detail.quarter(town, creature, up)
