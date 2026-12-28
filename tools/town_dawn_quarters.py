"""Dawn Covenant homes and the three extensions of each original hall.

All dimensions are town metres, +Z towards the approach. At 1440p the
115–159 px dwellings have a 14k ceiling. The 160–326 px courts and
halls allow 20k. Keep the two Capitols within their original
10 × 18 × 7.4 and 9.3 × 18.8 × 9.3 hover volumes.
"""
from math import cos, sin, tau

import town_academy as north
import town_haven as parish
import town_dawn_detail as detail
from site_architecture import academy, drum, haven, lancet, orbit, shadow, sunburst, taper
from site_art import finish, m, pick, rand


clay = ("ad6949", "8f533a", "94503e", "ae7056", "79463a")
gold = "dda846"
azure = "7cd3ff"


def _gable(z, width, length, eave, rise, tiles, rows=7):
    """Ceramic or slate roof with broken bond, ridge capping and exposed rafters."""
    for s in (-1, 1):
        x, edge = s*width*.5, z+s*length*.5
        m.face([(-width*.5, eave-.07, edge), (width*.5, eave-.07, edge),
                (0, eave+rise-.03, edge)][::s], pick(tiles) if tiles == north.granite else "cec4ac")
        for side in (-1, 1):
            edge = z+side*length*.5
            m.beam((0, eave+rise, edge), (x, eave, edge), .105, m.post if side == 1 else m.timber)
        m.beam((x, eave-.038, z-length*.5), (x, eave-.038, z+length*.5), .136, m.bark)
        for i in range(rows):
            u = z-length*.5
            while u < z+length*.5-.005:
                w = min(z+length*.5-u, .19 if i%2 and u == z-length*.5 else rand(.31, .49))
                lo, hi = i/rows, (i+1.04)/rows
                y = eave+rise*(1-hi)+rand(.04, .065)
                end = [(x*hi, y, zz) for zz in (u, u+w)]
                top = [(x*lo, eave+rise*(1-lo), zz) for zz in (u, u+w)]
                tint = pick(tiles)
                m.face([top[0], top[1], end[1], end[0]][::s], tint, rand(.78, 1.24))
                m.face([end[0], end[1], (x*hi, y-.089, u+w), (x*hi, y-.089, u)][::s], tint, .52)
                u += w
    for i in range(10):
        k = z-length*.5+i*length/10
        m.rod((0, eave+rise, k), (0, eave+rise, k+length*.103), .108, pick(tiles), 6)


def _nave(style, width, depth, h, rise, z, tiles, timber=False, rows=7):
    """Gabled aisle. Keep the side windows readable through both camera turns."""
    stones = north.granite if style == academy else parish.stone
    m.box(0, 0, z, width, h, depth, style.wall)
    m.box(0, 0, z, width+.17, .30, depth+.17, style.foot)
    m.box(0, h-.14, z, width+.22, .17, depth+.22, m.post if timber else style.foot)
    bays = max(3, round(depth/1.26))
    for s in (-1, 1):
        x = s*width*.5
        for j in range(bays+1):
            k = z+depth*(j/bays-.5)
            m.box(x, .16, k, .195, h-.18, .19, m.post if timber else style.trim)
            if not timber:
                for y, w in ((.09, .47), (.38, .36), (h*.68, .26), (h-.48, .32)):
                    m.box(x, y, k, w, .29, w, pick(stones))
                m.beam((x*1.07, .50, k), (x, h*.61, k), .25, pick(stones))
            if j < bays:
                mid = k+depth/bays*.5
                if timber:
                    m.beam((x, .35, k), (x, h*.43, k+depth/bays), .105, m.post)
                lancet(x, h*.44, mid, min(.49, depth/bays*.56), h*.42, style.light, s*tau/4)
                m.box(x, h*.43, mid, .18, .115, depth/bays*.74, m.post if timber else pick(stones))
                for i in range(3):
                    m.box(x, .27, k+(i+.5)*depth/(bays*3), .16, .21, depth/(bays*3)-.015, pick(stones))
        if timber:
            for t in (-1, 1):
                m.beam((x, h-.2, z+t*depth*.5), (0, h+rise-.11, z+t*depth*.5), .18, m.bark)
                m.box(0, h-.02, z+t*depth*.5, .15, rise, .15, m.post)
            m.box(x, h*.39, z, .13, .11, depth, m.post)
        else:
            for j in range(7):
                m.box(.99*x, j*h/7, z+depth*.5, .32, h/7-.018, .38, pick(stones))
    _gable(z, width+.49, depth+.48, h, rise, tiles, rows)


def _column(x, z, base, height, r, tint):
    m.strip((x, base, z), (x, base+height, z), tint,
            [(0, r*1.47), (.08, r*1.47), (.13, r), (.82, r*.84), (.93, r*1.34), (1, r*1.34)], 10)
    for f in (.1, .84):
        drum(x, z, base+height*f, .078, r*1.18, north.bronze, 10)


def _sun(x, y, z, r):
    with finish("Alloy"):
        m.rod((x, y, z-.12), (x, y, z+.04), r*.50, gold, 12)
        sunburst(x, y, z, r*.45, r, r*.113, .01, 5)


def _disc(x, y, z, r, paint):
    for i, tint in enumerate(paint):
        d = z+.045*i
        m.rod((x, y, d), (x, y, d+.055), r*(1-i/len(paint)), tint, 16)


def _shield(x, y, z, r):
    _disc(x, y, z, r, (m.iron, "923938", "f7e4ba", m.brass))
    for i in range(8):
        a = i*tau/8
        u, v = x+r*.915*sin(a), y+r*.915*cos(a)
        m.rod((u, v, z+.04), (u, v, z+.079), r*.071, m.brass, 5)


def _lance(x, z, h, direction):
    p = (x+direction, h, z)
    m.rod((x, .04, z), p, .052, m.post, 7)
    with finish("Alloy"):
        m.strip(p, (x+direction*1.14, h+.57, z), "ccd1cf",
                [(0, .065), (.19, .145), (1, .014)], 5, aspect=.38)


def _barracks(up):
    _nave(haven, 2.71, 3.61, 2.94, 1.24, -.35, clay, timber=True)
    parish.portal(0, 1.48, 1.06, parish.stone)
    for s in (-1, 1):
        _shield(s*1.02, 1.74, 1.57, .354)
        m.barrel(1.23*s, 1.97, .257)
        m.beam((-.55*s, 2.84, 1.84), (.54*s, 3.75, 1.84), .101, "c4cbd0")
        m.beam((-.58*s, 3.17, 1.86), (-.18*s, 2.84, 1.86), .085, m.brass)
    _sun(0, 3.28, 1.94, .36)
    if up:
        parish.lookout(-.92, -.97, .77, 4.93, 1.38)
        parish.pennant(-.92, 6.29, -.97, 1.59, haven.trim)
        parish.standard(1.07, 3.13, 1.92, .74, 1.52)


def _pikes(up):
    m.box(0, 0, -.35, 3.06, 3.29, 3.25, haven.foot)
    m.box(0, 3.16, -.35, 3.39, .24, 3.57, haven.trim)
    for s in (-1, 1):
        for j in range(5):
            u = (j-2)*.741
            for x, z in ((s*1.51, u-.35), (u, -.35+s*1.59)):
                m.box(x, 2.72, z, .28, .48, .26, pick(parish.stone))
                m.box(x, 3.40, z, .38, .51, .42, pick(parish.stone))
            if j%2:
                lancet(s*1.61, 1.17, u-.35, .29, 1.22, "72422f", s*tau/4)
            for k in range(6):
                m.box(s*1.52, .03+k*.44, u-.35, .17, .42, .65, pick(parish.stone))
        for j in range(4):
            _lance(s*(.87+.188*j), 1.67, 3.05+j*.32, s*(j-.78)*.134)
        _shield(1.17*s, .92, 1.75, .5)
        m.box(s*1.18, .15, 1.67, .81, .21, .29, m.post)
    parish.portal(0, 1.32, 1.02, parish.stone)
    if up:
        parish.lookout(0, -.53, 1.16, 5.13, 1.69)
        parish.standard(0, 5.14, 1.57, 1.09, 2.24)
        m.beam((0, 4.96, .31), (0, 5.12, 1.61), .128, m.iron)


def _chapel(up):
    _nave(haven, 3.39, 3.84, 3.84, 2.05, -.34, parish.slate)
    parish.portal(0, 1.61, 1.57, parish.stone)
    _disc(0, 4.18, 1.86, .78, (haven.trim, m.iron, "9e3433", gold))
    _sun(0, 4.18, 2.08, .85)
    for s in (-1, 1):
        for z in (-.98, .30):
            x = 2.29*s
            m.box(x, 0, z, .46, .38, .51, haven.foot)
            m.box(x, .38, z, .31, 2.13, .33, haven.wall)
            m.box(x, 2.45, z, .43, .22, .43, parish.stone[1])
            m.beam((x, 2.16, z), (1.68*s, 3.46, z), .287, haven.wall)
            m.beam((x, 2.61, z), (1.68*s, 3.71, z), .157, parish.stone[2])
            taper((x, 2.67, z), (x, 3.62, z), .242, .014, parish.slate[0], 6)
        lancet(1.29*s, 1.34, 1.58, .38, 1.84, haven.light)
        _column(s*1.17, 2.01, 0, .97, .18, haven.wall)
        with finish("Glow"):
            taper((s*1.17, .97, 2.01), (s*1.14, 1.57, 2.01), .177, .016, "ff862d")
        if up:
            parish.lookout(1.43*s, -.31, .61, 5.34, 2.37)
    if up:
        parish.pennant(0, 5.81, .36, 1.83, "b64a32")


def _range(up):
    # The full target row has a deliberately low hover box, only two metres deep.
    for s in (-1, 1):
        m.box(s*3, 0, -.38, .18, 2.29, .18, m.post)
        m.beam((s*2.52, .04, .66), (s*3, 1.57, -.38), .117, m.timber)
        m.barrel(s*2.87, .44, .27)
        for j in range(9):
            a = tau*j/9
            u, v = 2.87*s+.13*sin(a), .44+.13*cos(a)
            top = u+.17*sin(a), rand(1.19, 1.53), v+.17*cos(a)
            m.rod((u, .54, v), top, .024, m.oak, 5)
            taper((top[0], top[1]-.14, top[2]), top, .032, .062, haven.trim, 4)
    m.beam((-3.14, 2.07, -.38), (3.14, 2.07, -.38), .166, m.post)
    for i in (-1, 0, 1):
        x = i*1.65
        for s in (-1, 1):
            m.rod((x+.45*s, 0, .43), (x, 1.71, -.27), .066, m.post, 6)
            m.rod((x+.59*s, 2.11, -.38), (x, 1.27, -.16), .027, m.timber, 5)
        _disc(x, 1.10, -.21, .636, (m.timber, "fff4d8", "466a84", haven.trim, "c34332"))
        for j in range(16):
            u, v = sin(tau*j/16)*.59, cos(tau*j/16)*.59
            m.rod((x+u, 1.10+v, -.22), (x+u, 1.10+v, -.137), .039, m.oak, 5)
        for j in range(4):
            u, v = x+rand(-.16, .16), rand(.91, 1.25)
            m.rod((u, v, -.027), (u+.16, v+.07, .73), .024, m.timber, 5)
            taper((u+.125, v+.063, .62), (u+.16, v+.07, .73), .038, .081, "b74e38", 5)
    if up:
        for s in (-1, 1):
            m.beam((3*s, 2.16, -.91), (3*s, 2.16, .63), .109, m.timber)
            for j in range(19):
                x = (j-9)*.334
                m.shingle((x, 2.54, -.14), (x, 2.21, -.14+.76*s), .332, pick(clay))
        for j in range(22):
            m.box((j-10.5)*.255, .026, -.65, .25, 1.93, .12, pick((m.bark, m.post, m.char)))
    for j in range(19):
        x = (j-9)*.326
        m.box(x, 0, -.26, .317, .079, 1.18, pick((m.bark, m.post, m.char)))
        for z in (-.71, .17):
            drum(x, z, .074, .032, .046, m.iron, 6)
    for s in (-1, 1):
        x = s*2.39
        m.box(x, .05, -.13, .26, 1.94, .106, m.bark)
        for j in range(3):
            drum(x, -.12, .43+j*.57, .091, .166, m.iron, 8)
        for j in range(14):
            a, b = tau*j/14, tau*(j+1)/14
            for h in (.18, .64):
                m.rod((s*2.87+.263*sin(a), h, .44+.263*cos(a)),
                      (s*2.87+.263*sin(b), h, .44+.263*cos(b)), .022, m.iron, 5)


def _abbey(up):
    _nave(haven, 5.76, 10.1, 5.44, 3.15, -.31, clay, rows=11)
    for s in (-1, 1):
        lancet(2.06*s, 1.23, 4.75, .77, 3.01, haven.light)
        if up:
            parish.lookout(2.42*s, -3.49, .94, 7.07, 2.04)
            parish.standard(2.19*s, 5.76, 5.03, .95, 2.87)
    # Gate-tower above the nave front with an actual open bell chamber.
    high = 8.84 if up else 6.34
    m.box(0, 0, 6.28, 2.76, high, 2.61, haven.wall)
    parish.portal(0, 7.59, 1.49, parish.stone)
    _sun(0, 4.28, 7.75, .901)
    for s in (-1, 1):
        for t in (-1, 1):
            x, z = 1.21*s, 6.28+1.15*t
            _column(x, z, high, 2.46, .22, haven.trim)
            for i in range(10):
                m.box(x, i*high/10, z, .46, high/10-.031, .43, pick(parish.stone))
        if up:
            lancet(s*.48, 5.87, 7.59, .47, 2.17, haven.light)
    m.box(0, high-.21, 6.28, 3.11, .26, 3.06, haven.foot)
    m.box(0, high+2.42, 6.28, 3.15, .26, 3.16, haven.trim)
    with finish("Alloy"):
        m.strip((0, high+.56, 6.28), (0, high+2.42, 6.28), "af8142",
                [(0, .79), (.11, .73), (.36, .51), (.73, .44), (.81, .20), (1, .11)], 16)
        drum(0, 6.28, high+.38, .36, .12, m.iron)
    m.strip((0, high+2.68, 6.28), (0, high+4.87, 6.28), pick(clay),
            [(0, 2.35), (.27, 1.5), (1, .17)], 4, tau/8)
    drum(0, 6.28, high+4.76, 1.14, .062, m.brass)
    _sun(0, high+5.45, 6.38, .44)


def _perch(up):
    """Interwoven twig nest, rocky aerie and the keeper's access ladder."""
    for j in range(12):
        a = j*tau/12
        x, z = 1.59*sin(a), 1.59*cos(a)
        m.strip((x, 0, z), (.48*x, rand(2.84, 3.78), .48*z), pick(m.granite),
                [(0, .84), (.57, .64), (1, .41)], 6, rough=.12)
        m.rubble(x, .05, z, .57, rand(.42, 1.61), pick(m.moss))
    for i in range(9):
        x = (i-4)*.422
        m.box(x, 3.63, 0, .41, .18, 3.19-.26*abs(x), pick((m.plank, m.timber)))
    for s in (-1, 1):
        m.beam((s*.43, 0, 2.43), (s*.43, 3.84, 1.61), .14, m.post)
        m.beam((s*1.41, 1.12, .17), (s*1.92, 3.65, 1.25), .16, m.bark)
    for i in range(11):
        m.beam((-.49, i*.34, 2.48-i*.074), (.49, i*.34, 2.48-i*.074), .097, m.plank)
    m.strip((0, 0, 0), (0, 3.68, 0), "716a5b", [(0, 1.71), (.74, 1.39), (1, 1.26)], 9)
    for i in range(27):
        a = (i+1)*tau/28
        r = rand(1.71, 2.04)
        m.stone(r*sin(a), 0, r*cos(a), rand(.22, .45), rand(.43, 1.23), pick(m.granite))
    for j in range(8):
        for i in range(18):
            a = (i+j*.27)*tau/18
            b = a+rand(.4, .75)
            r = rand(1.13, 1.53)+j*.064
            y = 3.87+j*.124
            m.rod((r*sin(a), y, r*cos(a)), (r*sin(b), y+rand(-.16, .28), r*cos(b)),
                  rand(.056, .117), pick((m.bark, m.plank, m.heart, m.timber)), 5)
    for x, z in ((-.62, .08), (.27, .49), (.27, -.56)):
        m.strip((x, 3.81, z), (x+.15, 5.13, z), "efdec1",
                [(0, .19), (.35, .50), (.57, .45), (.87, .28), (1, .09)], 12)
    if up:
        for s in (-1, 1):
            _column(1.52*s, -.97, 3.77, 3.13, .17, haven.wall)
            parish.pennant(1.52*s, 6.86, -.97, .93, "f8edd3")
        m.arch(0, 5.47, -.97, 1.54, 17, parish.stone, .28)
        m.beam((-1.54, 6.93, -.97), (1.54, 6.93, -.97), .177, m.post)
        _sun(0, 6.94, -.73, .94)


def _lists(up):
    _nave(haven, 3.72, 2.14, 2.47, 1.29, -1.11, parish.slate, timber=True)
    for s in (-1, 1):
        x = 1.02*s
        m.box(x, .26, .03, 1.22, 1.83, .14, shadow)
        for i in range(7):
            m.box(x+s*(i-3)*.17, .08, .11, .164, .93, .116, pick((m.post, m.plank)))
        m.beam((x-.59, .87, .16), (x+.59, .27, .16), .129, m.timber)
        for j in range(3):
            m.box(s*2.08, .01, j*1.12, .17, 1.27, .17, m.post)
        for y in (.49, 1.09):
            m.box(s*2.08, y, 1.15, .12, .13, 2.52, m.timber)
        _lance(s*1.96, 2.28, 4.12, -1.14*s)
        _shield(s*1.79, 1.16, 2.39, .58)
        m.barrel(s*1.58, .73, .27)
    parish.standard(0, 3.44, .36, .86, 1.84)
    if up:
        parish.lookout(-1.49, -1.13, .782, 3.89, 1.39)
        parish.pennant(-1.49, 5.26, -1.13, 1.56, haven.trim)
        for s in (-1, 1):
            _column(s*1.84, 2.15, 0, 3.16, .18, haven.wall)
        m.arch(0, 2.99, 2.15, 1.86, 19, parish.stone, .229)
        _sun(0, 4.84, 2.31, .579)


def _wings(y, z, width, colour):
    for s in (-1, 1):
        for j in range(8):
            t = j/7
            m.strip((s*.25, y+t*.51, z), (s*width*(.63+.37*t), y+width*(t*1.4-.43), z-.53),
                    colour, [(0, .12), (.55, .21), (.77, .188), (1, .011)], 6, aspect=.61)
        taper((s*.19, y+.14, z+.13), (s*width*.91, y+width*.73, z-.29), .16, .033, m.brass)


def _palace(up):
    _nave(haven, 3.79, 3.84, 3.97, 1.69, -.27, parish.slate)
    parish.portal(0, 1.66, 1.47, parish.stone)
    for s in (-1, 1):
        parish.lookout(1.57*s, 1.37, .672, 4.34, 1.34)
        _shield(1.56*s, 2.11, 2.08, .489)
    # Sword of office and its jewelled quillons.
    taper((0, 3.54, 2.24), (0, 6.58, 2.24), .33, .009, "dce6e6", 4)
    m.rod((-.83, 3.62, 2.24), (.83, 3.62, 2.24), .109, gold)
    drum(0, 2.24, 2.85, .76, .10, m.post)
    _sun(0, 3.46, 2.36, .39)
    if up:
        _wings(4.14, 2.19, 2.36, "faebc8")
        parish.lookout(0, -1.17, .987, 5.55, 1.86)
        parish.pennant(0, 7.4, -1.17, 1.6, "ffecbf")


def _terrace(radius, stone, trim):
    for j in range(4):
        drum(0, 0, j*.166, .166, radius-j*.127, trim if j == 3 else pick(stone), 16)
    for i in range(24):
        a = i*tau/24
        b = a+tau*.04
        r = radius-.55
        m.face([(0, .679, 0), (r*sin(a), .679, r*cos(a)), (r*sin(b), .679, r*cos(b))], pick(stone))
        m.beam((r*sin(a), .704, r*cos(a)), (r*sin(b), .704, r*cos(b)), .065, m.brass)
        for step in (0, 1, 2):
            k = radius-.127*step
            y = .085+.166*step
            m.beam((k*sin(a), y, k*cos(a)), (k*sin(b), y, k*cos(b)), .14, pick(stone))
        if i%2 == 0:
            m.rod((r*sin(a), .709, r*cos(a)), (r*sin(a), .777, r*cos(a)), .102, gold, 8)


def _dawn(up):
    _terrace(2.66, parish.stone, haven.trim)
    for i in range(1, 8):
        a = tau*i/8
        x, z = 1.99*sin(a), 1.99*cos(a)
        h = 2.94-1.42*cos(a)
        _column(x, z, .65, h, .215, haven.wall)
        taper((x, h+.65, z), (x, h+1.93, z), .314, .02, haven.trim, 8)
    drum(0, 0, .65, 1.22, .45, haven.wall)
    for i in range(5):
        drum(0, 0, 1.51+i*.12, .12, .53+i*.124, pick(parish.stone), 12)
    _wings(3.84, .15, 2.76, haven.trim)
    with finish("Alloy"):
        orbit(0, 4.07, .27, 1.84, 0, gold, .108)
        sunburst(0, 4.07, .27, .87, 2.18, .16, .021)
    with finish("Glow"):
        m.strip((0, 2.72, .29), (0, 5.42, .29), "ffc460",
                [(0, .02), (.45, .78), (.65, .71), (1, .02)], 10)
    if up:
        for s in (-1, 1):
            _column(1.49*s, -1.09, .65, 5.34, .182, haven.wall)
            taper((1.49*s, 5.89, -1.09), (1.49*s, 8.03, -1.09), .341, .028, gold, 8)
        _wings(5.87, -.89, 2.08, "ead39b")
        _sun(0, 6.19, -.74, .83)


def _council(town, level):
    """Haven adds a square gatehouse and raised walk. Academy opens a curved loggia."""
    if town == "academy":
        north.hall(level)
        return
    stones = parish.stone
    parish.hall(level)
    parish.lookout(-2.34, 2.02, .989, 8.17 if level == 2 else 11.61, 2.92)
    parish.lookout(2.41, -2.37, .896, 10.36 if level == 2 else 13.99, 2.84)
    z, width = 3.05, 3.24
    for s in (-1, 1):
        x = .34+2.6*s
        _shield(x, 6.46, z+.23, .486)
        for j in range(10):
            m.box(x, .11+j*.39, z-.28, .53, .37, .411, pick(stones))
    if level < 3:
        return
    for s in (-1, 1):
        x = width*.45*s
        _column(x, z, 0, 4.83, .243, haven.wall)
        m.box(x, 0, z-.41, .34, 4.8, .97, haven.foot)
    m.arch(0, 3.23, z, width*.45, 19, stones, .32)
    for y, h, w, tint in ((4.86, .34, 1.12, haven.foot), (5.20, .14, 1.16, haven.trim),
                          (7.5, .21, 1.12, haven.wall)):
        m.box(0, y, z-.36, width*w, h, 1.57, tint)
    for j in range(6):
        _column((j-2.5)*width*.19, z+.25, 5.32, 2.22, .113, haven.trim)
    for j in range(15):
        m.box((j-7)*width*.069, 5.34, z+.34, .091, .63, .112, pick(stones))
    m.box(0, 5.91, z+.34, width*1.05, .128, .15, haven.wall)
    for j in range(9):
        m.box((j-4)*width*.127, 7.71, z+.22, .287, .48, .25, pick(stones))
    if level < 4:
        return
    for s in (-1, 1):
        for i in range(9):
            u = s*(1.34+.204*i)
            for y in (4.72, 7.77):
                m.box(u, y, z-.34, .196, .253, 1.06, pick(stones))
        for j in range(8):
            m.box(1.74*s, .11+j*.48, z+.22, .47, .45, .29, pick(stones))
        m.beam((s*1.64, 4.52, z-.29), (s*2.88, 7.87, z-.27), .283, haven.trim)
        _column(s*2.69, z-.41, 5, 2.7, .163, haven.trim)
    for s in (-1, 1):
        x = 1.57*s
        m.strip((x, 7.61, z-.17), (x, 12.62, z-.17), haven.wall,
                [(0, .53), (.65, .48), (.77, .59), (1, .59)], 10)
        for j in range(8):
            a = tau*j/8
            lancet(x+.59*sin(a), 11.55, z-.17+.59*cos(a), .22, .76, "7b482b", a)
        for j in range(7):
            taper((x, 12.61+j*.34, z-.17), (x, 12.96+j*.34, z-.17),
                  .738-j*.1, .64-j*.1, pick(parish.slate), 12)
        parish.pennant(x, 14.96, z-.17, 1.82, haven.trim)
        for j in range(12):
            a = tau*j/12
            u, v = x+.49*sin(a), z-.17+.49*cos(a)
            m.box(u, 10.77, v, .103, .593, .104, pick(stones))
            for y in (8.12, 10.21):
                m.box(u, y, v, .142, .18, .144, pick(stones))
        for j in range(9):
            m.box(s*2.04, j*.47, z-.021, .24, .45, .37, pick(stones))
            m.box(s*1.50, j*.47, z-.021, .24, .45, .37, pick(stones))
    parish.standard(0, 7.72, z+.40, 1.32, 2.93)
    _sun(0, 8.83, z+.44, 1.04)
    for s in (-1, 1):
        parish.lookout(s*2.975, -.67, .529, 13.42, 2.51)


def _flue(x, z, h):
    m.box(x, 0, z, .63, h, .67, pick(north.granite))
    for j in range(10):
        y = j*h/10
        for s in (-1, 1):
            m.box(x+s*.18, y, z, .334, h/10-.02, .71, pick(north.granite))
    m.box(x, h-.24, z, .82, .18, .82, north.marble)
    m.box(x, h-.06, z, .88, .11, .88, north.snow)
    m.box(x, h+.05, z, .63, .015, .63, shadow)


def _forge(up):
    # Barrel kiln with iron hoops. Side draught vents reveal the furnace bed.
    m.box(0, 0, -.54, 3.4, 2.1, 3.36, north.granite[0])
    m.rod((0, 2.1, -2.22), (0, 2.1, 1.14), 1.7, north.granite[1], 24)
    for j in range(4):
        z = -2.21+j*1.12
        rail = [(1.74*cos(i*tau/24), 2.1+1.74*sin(i*tau/24), z) for i in range(13)]
        for a, b in zip(rail, rail[1:]):
            m.beam(a, b, .16, m.iron)
        for s in (-1, 1):
            m.beam((s*2, 0, z), (s*1.74, 2.19, z), .317, north.granite[2])
            for y, w in ((0, .51), (.36, .44), (1.82, .36)):
                m.box(s*(2-y*.12), y, z, w, .29, w, m.iron)
            if j < 3:
                m.box(1.71*s, .47, z+.56, .104, 1.25, .806, shadow)
                for k in range(3):
                    with finish("Glow"):
                        m.box(1.77*s, .62, z+.35+k*.21, .03, .89, .115, "ef7b32")
                for y in (.39, 1.66):
                    m.box(1.81*s, y, z+.56, .252, .152, .86, north.granite[1])
    _flue(-1.28, -.93, 4.84)
    m.box(0, .32, 1.15, 2.04, 1.41, .18, shadow)
    m.rod((0, 1.73, 1.16), (0, 1.73, 1.26), 1.02, shadow, 16)
    m.arch(0, 1.73, 1.28, 1.12, 15, north.granite, .25)
    for s in (-1, 1):
        m.box(1.13*s, 0, 1.25, .26, 1.75, .37, pick(north.granite))
        m.barrel(1.51*s, 1.68, .291)
    m.box(0, .21, 1.39, 2.04, .26, .703, north.granite[0])
    with finish("Glow"):
        for i in range(-5, 6):
            h = rand(.91, 1.42)+.57-.17*abs(i)
            m.strip((i*.16, .43, 1.39), (i*.16+.12, h, 1.39), pick(("ffb345", "ff8431")),
                    [(0, .18), (.32, .16), (.56, .088), (1, .011)], 6)
    for i in range(8):
        m.box((i-3.5)*.24, .45, 1.67, .064, .43, .074, m.iron)
    m.box(.31, 0, 2.155, 1.03, .72, .53, m.post)
    with finish("Alloy"):
        m.box(.33, .71, 2.155, .65, .25, .36, m.iron)
        m.box(.31, .96, 2.155, .97, .22, .45, m.iron)
        taper((-.12, 1.04, 2.155), (-.54, 1.13, 2.155), .163, .01, m.iron)
    if up:
        _flue(1.25, -1.12, 5.79)
        m.beam((-.63, 2.87, 1.57), (.78, 4.40, 1.57), .17, m.post)
        m.beam((.19, 4.72, 1.59), (1.13, 3.78, 1.59), .47, m.iron)
        _shield(0, 3.44, 1.66, .36)
        north.flag(-1.25, 4.61, -.49, .72, 1.49)


def _windmill(up):
    _nave(academy, 3.33, 3.76, 2.82, 1.28, -.52, parish.slate, timber=True)
    north.lantern(.74, -.51, 0, 4.66, .961)
    north.flag(-1.27, 2.79, 1.53, .701, 1.61)
    parish.portal(0, 1.39, 1.17, north.granite)
    for s in (-1, 1):
        m.barrel(1.13*s, 1.89, .32)
    for x, y, r in ((-.79, 3.33, .761), (.33, 3.03, .383)):
        with finish("Alloy"):
            m.wheel(x, y, 1.76, r)
            m.rod((x, y, .94), (x, y, 1.94), .13, north.bronze)
            for i in range(12):
                a = tau*i/12
                m.beam((x+r*.94*sin(a), y+r*.94*cos(a), 1.76),
                       (x+r*1.16*sin(a), y+r*1.16*cos(a), 1.76), .133, m.brass)
    if up:
        drum(-.36, -.23, 3.21, 3.22, .121, m.post)
        m.rod((-.36, 6.28, -.23), (-.36, 6.28, 1.39), .15, m.iron)
        for i in range(4):
            a = tau*(i+.48)/4
            u, v = sin(a), cos(a)

            def at(r, b):
                return -.36+r*u+b*v, 6.28+r*v-b*u, 1.22

            m.beam(at(0, 0), at(1.90, 0), .106, m.timber)
            m.beam(at(.51, .41), at(1.90, .41), .067, m.post)
            for j in range(8):
                r = .54+j*.18
                m.beam(at(r, .03), at(r, .50), .119, pick((north.marble, north.snow)), .29)


def _gargoyles(up):
    m.strip((0, 0, 0), (0, 4.14, 0), "778496",
            [(0, 2.16), (.18, 1.84), (.77, 1.84), (.97, 2.12), (1, 2.12)], 8, tau/16)
    for y, h, r in ((.11, .21, 2.17), (3.61, .183, 2.086), (4.11, .21, 2.26)):
        m.strip((0, y, 0), (0, y+h, 0), north.marble, [(0, r), (1, r)], 8, tau/16)
    parish.portal(0, 1.88, 1.35, north.granite)
    for i in range(8):
        a = i*tau/8
        if i:
            lancet(1.71*sin(a), 1.12, 1.71*cos(a), .66, 1.94, azure, a)
        x, z = 1.85*sin(a+tau/16), 1.85*cos(a+tau/16)
        _column(x, z, .08, 3.62, .18, north.marble)
        m.box(x, 4.32, z, .37, .54, .38, north.granite[0])
    for s in (-1, 1):
        x, tint = s*1.18, "313345" if up else "677080"
        m.strip((x, 4.29, .21), (x, 5.32, .35), tint,
                [(0, .43), (.28, .36), (.71, .47), (1, .22)], 8)
        m.stone(x, 5.22, .54, .41, .66, tint)
        m.box(x, 5.24, .83, .453, .224, .45, tint)
        for t in (-1, 1):
            taper((x+.22*t, 5.68, .46), (x+.36*t, 6.13, .32), .114, .012, tint)
            taper((x+.25*t, 5.13, .48), (x+.34*t, 4.27, .99), .177, .116, tint)
            for j in range(4):
                m.rod((x+.35*t+.07*(j-1.5), 4.38, .99), (x+.35*t+.07*(j-1.5), 4.27, 1.19),
                      .043, north.marble, 5)
            with finish("Glow"):
                m.box(x+.15*t, 5.51, .895, .12, .071, .108, azure)
    _wings(5.0, -.49, 2.13, tint)
    if up:
        north.lantern(0, -.89, 4.29, 2.41, .85)
        for s in (-1, 1):
            taper((s*1.27, 4.21, -.91), (s*1.27, 7.41, -.91), .371, .022, "3d4259")


def _construct(x, z, up):
    """Unfinished, left gauntlet missing until the forge can animate its armour."""
    steel = "657487" if up else "9caab4"
    for s in (-1, 1):
        u = x+.614*s
        m.box(u, .52, z+.13, .85, .56, 1.21, steel, .051)
        m.strip((u, .97, z), (x+s*.43, 2.77, z), steel,
                [(0, .388), (.41, .307), (.48, .44), (.59, .44), (.61, .35), (1, .46)], 8)
        _disc(u, 1.89, z+.39, .309, (m.iron, north.bronze))
        m.stone(x+s*1.15, 3.82, z, .72, 1.09, steel)
        for i in range(3):
            m.strip((x+s*1.21, 4.12+i*.19, z), (x+s*1.21, 4.39+i*.19, z),
                    "657182" if not up else "394457", [(0, .731-i*.083), (1, .61-i*.083)], 10)
        for i in range(7):
            a = tau*i/7
            u, v = x+s*1.21+.40*sin(a), 4.41+.34*cos(a)
            m.rod((u, v, z+.47), (u, v, z+.69), .062, north.bronze, 6)
        elbow = x+s*1.63, 3.11, z+.24
        taper((x+s*1.24, 4.33, z), elbow, .47, .30, steel, 8)
        m.stone(elbow[0], 2.83, elbow[2], .421, .61, m.iron)
        if s < 0 and not up:
            continue
        m.strip(elbow, (x+s*1.83, 1.95, z+.59), steel,
                [(0, .33), (.23, .486), (.77, .39), (1, .311)], 8)
        for j in range(4):
            k = x+s*1.83+(j-1.5)*.171
            taper((k, 2.14, z+.61), (k, 1.49, z+.74), .119, .091, m.iron)
    m.strip((x, 2.37, z), (x, 4.66, z), steel,
            [(0, .87), (.19, .78), (.36, .62), (.73, 1.28), (.86, 1.19), (1, .53)], 10, aspect=.61)
    _disc(x, 4.02, z+.69, .54, (m.iron, north.bronze, m.brass))
    for i in range(12):
        a = tau*i/12
        u, v = x+.478*sin(a), 4.02+.478*cos(a)
        m.rod((u, v, z+.718), (u, v, z+.829), .047, gold, 6)
    for j in range(4):
        m.strip((x, 2.64+j*.26, z), (x, 2.86+j*.26, z), "515666",
                [(0, .93), (.63, .93), (1, .77)], 10, aspect=.61)
    with finish("Glow"):
        _disc(x, 4.02, z+.86, .274, (azure,))
    if up:
        m.strip((x, 4.59, z), (x, 5.77, z), m.iron,
                [(0, .37), (.43, .59), (.76, .58), (1, .27)], 8)
        m.box(x, 5.04, z+.526, .88, .29, .14, shadow)
        with finish("Glow"):
            m.box(x, 5.13, z+.612, .66, .115, .043, azure)
        for s in (-1, 1):
            taper((x+s*.41, 5.54, z), (x+s*.61, 6.21, z-.15), .099, .017, gold)


def _golem(up):
    for j in range(2):
        drum(-1.13, 0, j*.265, .265, 2.24-.179*j, pick(north.granite), 12)
    _construct(-1.13, 0, up)
    for s in (-1, 1):
        for k in (1.53, 2.87):
            m.box(k, 0, 1.13*s, .17, 7.14, .17, m.post)
        for j in range(4):
            y = j*1.67
            m.beam((1.53, y, 1.13*s), (2.87, y+1.67, 1.13*s), .119, m.timber)
            m.beam((2.87, y, 1.13*s), (1.53, y+1.67, 1.13*s), .119, m.timber)
    for j in range(4):
        for k in range(5):
            m.box(2.14, (j+1)*1.67, k*.544-1.084, 1.82, .12, .524, pick((m.plank, m.timber)))
        for s in (-1, 1):
            x = 2.20+.67*s
            m.beam((x, j*1.67, -1.13), (x, j*1.67+1.67, 1.13), .13, m.bark)
            m.beam((x, j*1.67, 1.13), (x, j*1.67+1.67, -1.13), .13, m.bark)
            for t in (-1, 1):
                for d in (-.12, .12):
                    drum(x, 1.13*t, (j+1)*1.67+d, .075, .14, m.iron, 6)
    for i in range(8):
        x = -3.76+i*.72
        y = 8.42-i*.16
        m.beam((x, y, 0), (x+.34, y+.39, 0), .106, m.timber)
        m.beam((x+.34, y+.39, 0), (x+.72, y-.16, 0), .106, m.timber)
    m.beam((-3.44, 8.81, 0), (1.66, 7.69, 0), .156, m.post)
    for i in range(16):
        a = i*tau/16
        x, z = -1.13+1.92*sin(a), 1.92*cos(a)
        m.box(x, .41, z, .314, .204, .321, pick(north.granite))
        drum(x, z, .61, .061, .082, m.iron, 6)
    drum(2.12, 0, 6.71, 1.93, .17, m.post)
    m.beam((2.86, 6.96, 0), (-3.82, 8.44, 0), .264, m.post)
    m.beam((2.07, 5.13, 0), (-1.19, 7.79, 0), .185, m.timber)
    m.rod((2.11, 8.62, 0), (-3.82, 8.49, 0), .052, m.iron, 6)
    m.wheel(-3.82, 8.37, 0, .306)
    drum(-3.82, 0, 5.01, 3.34, .044, m.bark)
    m.box(-3.82, 4.72, 0, .555, .426, .55, m.iron)
    for i in range(5):
        m.box(1.24+.32*i, 0, 1.72, .269, rand(.42, 1.11), .351, pick(north.granite))
    if up:
        start = len(m.faces)
        _gable(0, 2.05, 3.25, 6.93, 1.38, parish.slate)
        for i in range(start, len(m.faces)):
            poly, tint, pigment = m.faces[i]
            m.faces[i] = ([(x+2.10, y, z) for x, y, z in poly], tint, pigment)
        north.flag(2.17, 6.99, 1.41, 1.15, 2.77)


def _ice(up):
    _terrace(2.51, north.granite, north.snow)
    for i in range(16):
        a = tau*i/16
        x, z = sin(a), cos(a)
        h = 2.94-1.59*z+.85*(i%2)
        if i not in (0, 1, 15):
            m.strip((x*1.57, .67, z*1.57), (x*2.39, h, z*2.39), pick(("75adc8", "a6d9ea", "b6e4fe")),
                    [(0, .39), (.39, .34), (.74, .24), (1, .011)], 6)
        m.stone(x*1.74, .49, z*1.74, .399, .57, north.snow)
        if i%2:
            _column(1.34*x, 1.34*z, .65, 1.2, .127, north.marble)
    with finish("Glow"):
        m.strip((0, .689, 0), (0, 4.97, 0), azure, [(0, .34), (.61, .74), (1, .02)], 8)
    orbit(0, 3.53, 0, 1.235, 1.18, north.marble, .081)
    if up:
        for s in (-1, 1):
            _column(s*1.83, 0, .67, 4.48, .22, north.marble)
        m.arch(0, 5.12, 0, 1.83, 15, (north.marble, north.snow), .24)
        for i in range(7):
            a = tau*(i+1)/16
            x, y = 1.85*cos(a), 5.12+1.85*sin(a)
            taper((x, y, 0), (x*1.2, y+rand(.61, 1.17), 0), .19, .012, "8dc2df")
            taper((x, y, .05), (x, y-rand(.57, 1.49), .05), .161, .025, "bde9ed")


def _college(up):
    north.lantern(0, -.22, 0, 4.88, 1.85)
    parish.portal(0, 1.68, 1.32, north.granite)
    for s in (-1, 1):
        _column(1.61*s, 1.24, 0, 3.08, .177, north.marble)
        north.flag(1.61*s, 3.02, 1.55, .81, 1.89)
        if up:
            north.lantern(s*1.83, -.74, 0, 5.97, .64)
    m.arch(0, 2.96, 1.33, 1.6, 15, north.granite, .32)
    if up:
        with finish("Alloy"):
            orbit(0, 7.41, -.22, 1.47, 0, gold, .074)
            orbit(0, 7.41, -.22, 1.47, .95, gold, .074)
        with finish("Glow"):
            m.strip((0, 6.64, -.22), (0, 8.39, -.22), azure, [(0, .01), (.48, .55), (1, .01)], 8)


def _lamp(up):
    _terrace(2.72, north.granite, north.marble)
    for i in range(1, 8):
        a = tau*i/8
        x, z = 2.06*sin(a), 2.06*cos(a)
        _column(x, z, .65, 2.48, .189, north.marble)
        if i in (1, 7):
            north.flag(x, 3.11, z+.29, .621, 1.33)
    drum(0, 0, .671, .31, .76, north.marble, 16)
    with finish("Alloy"):
        m.strip((0, .94, 0), (0, 2.21, 0), gold,
                [(0, .43), (.14, .47), (.23, .18), (.45, .57), (.67, .734),
                 (.75, .58), (.89, .19), (1, .099)], 16, aspect=.76)
        m.strip((-.42, 1.63, 0), (-1.39, 2.13, 0), gold,
                [(0, .27), (.48, .16), (.65, .116), (1, .16)])
        orbit(.82, 1.78, 0, .36, 0, gold, .082)
    with finish("Glow"):
        for i in range(11):
            a, b = tau*i/11, tau*(i+1)/11
            taper((-1.39+.29*sin(a), 2.13+i*.11, .15*cos(a)),
                  (-1.39+.29*sin(b), 2.24+i*.11, .15*cos(b)), .15-i*.011, .14-i*.011, azure)
    if up:
        drum(0, 0, 3.08, .19, 2.51, north.marble, 16)
        m.strip((0, 3.27, 0), (0, 4.11, 0), academy.roof,
                [(0, 2.41), (.44, 2.09), (.79, 1.26), (1, .27)], 16)
        for i in range(12):
            a = tau*i/12
            x, z = sin(a), cos(a)
            m.rod((2.41*x, 3.26, 2.41*z), (2.12*x, 3.66, 2.12*z), .052, gold, 5)
            m.rod((2.12*x, 3.66, 2.12*z), (1.24*x, 3.97, 1.24*z), .052, gold, 5)
            m.rod((1.24*x, 3.97, 1.24*z), (0, 4.16, 0), .052, gold, 5)
        drum(0, 0, 4.08, .21, .19, m.brass)
    else:
        for i in range(8):
            a, b = tau*i/8, tau*(i+1)/8
            m.beam((2.06*sin(a), 3.12, 2.06*cos(a)), (2.06*sin(b), 3.12, 2.06*cos(b)), .228, north.marble)


def _serpents(up):
    _nave(academy, 3.01, 3.36, 3.52, 1.19, -.36, north.granite)
    parish.portal(0, 1.36, 1.54, north.granite)
    for s in (-1, 1):
        x = 1.69*s
        _column(x, 1.53, 0, 4.27, .34, north.marble)
        for i in range(32):
            def coil(j):
                a = s*tau*j/10
                return x+.47*sin(a), .16+j*.13, 1.53+.47*cos(a)
            taper(coil(i), coil(i+1), .083+i*.004, .087+i*.004, academy.roof, 8)
        m.strip(coil(32), (x-s*.18, 4.55, 2.35), academy.roof,
                [(0, .19), (.59, .37), (1, .175)], 8)
        for t in (-1, 1):
            taper((x-s*.18+t*.11, 4.46, 2.34), (x-s*.18+t*.11, 4.12, 2.31), .065, .011, north.snow)
        if up:
            north.lantern(x, -.79, 0, 4.93, .74)
    if up:
        north.dome(0, -.28, 4.09, 1.33)
        north.flag(0, 4.53, 1.66, 1.17, 1.53)


def _temple(up):
    # A shallow pediment against the sky, lifted above open colonnades.
    for i in range(4):
        m.box(0, .156*i, 0, 7.18-.26*i, .156, 7.18-.26*i, north.marble)
    for i in range(6):
        for s in (-1, 1):
            x, z = (i-2.5)*1.12, s*2.79
            _column(x, z, .624, 3.24, .195, north.snow)
            if 0 < i < 5:
                _column(z, x, .624, 3.24, .195, north.snow)
    m.box(0, .62, -.67, 3.39, 3.21, 3.39, north.marble)
    parish.portal(0, 1.067, 1.39, north.granite, .624)
    for s in (-1, 1):
        north.flag(s*1.68, 3.83, 3.11, .84, 2.35)
    m.box(0, 3.82, 0, 6.51, .17, 6.51, north.marble)
    if up:
        _gable(0, 6.84, 6.83, 4.14, 1.23, (north.snow, north.marble), rows=6)
        m.box(0, 3.99, 0, 6.73, .19, 6.73, north.snow)
        _sun(0, 4.68, 3.52, .598)
        for s in (-1, 1):
            for j in range(19):
                m.box((j-9)*.345, 3.73, 3.19*s, .135, .23, .22, north.marble)
                m.box(3.19*s, 3.73, (j-9)*.345, .22, .23, .135, north.marble)
    else:
        for i in range(8):
            m.box(0, 3.95, (i-3.5)*.78, 6.32, .31, .25, north.granite[2])


_homes = {
    "footman": _barracks, "pikeman": _pikes, "zealot": _chapel, "archer": _range,
    "monk": _abbey, "griffin": _perch, "lancer": _lists, "paladin": _palace, "radiant-spirit": _dawn,
    "gremlin": _windmill, "dwarf": _forge, "gargoyle": _gargoyles, "iron-golem": _golem,
    "snow-maiden": _ice, "sorcerer": _college, "djinn": _lamp, "naga": _serpents, "colossus": _temple,
}


def _verge(style, radius):
    """Broken paving, a worn verge and patches of moss or drifting snow."""
    rock = north.granite if style == academy else parish.stone
    for j in range(34):
        a = j*tau/34
        x, z = radius*sin(a), radius*cos(a)
        if z > 0 and abs(x) < .68:
            continue
        m.rubble(x, .01, z, rand(.215, .328), rand(.109, .327), pick(rock))
        m.stone(x, .06, z, rand(.128, .289), rand(.136, .357),
                north.snow if style == academy else pick(m.moss), n=5)
        if j%2:
            m.rubble(x*1.118, .01, z*1.118, .135, .12, pick(rock))
    for j in range(5):
        for i in range(3):
            m.box((j-2)*.314, .004, radius-.44+i*.262, .305, rand(.035, .081), .247, pick(rock))


def draw(town, plot, level):
    if plot == "town-hall":
        _council(town, level)
        detail.council(town, level)
    else:
        key = plot.removeprefix(f"dwelling-{town}.")
        if key in ("footman", "pikeman", "zealot", "paladin", "lancer", "gremlin", "dwarf", "gargoyle",
                   "sorcerer", "naga"):
            _verge(academy if town == "academy" else haven,
                   1.784 if key in ("footman", "pikeman") else 2.19)
        _homes[key](level == 2)
        if town == "academy":
            detail.academy_details(key, level == 2)
        else:
            detail.haven_details(key, level == 2)
