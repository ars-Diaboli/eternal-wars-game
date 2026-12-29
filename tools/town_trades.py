"""Town-screen trades. Marker origin at grade, entrances on +Z.

2560×1440 hero shot, planned width × height × depth in metres and approximate pixels
    Tavern       7.4 × 7 × 5.9     296 × 300   Brotherhood adds a gallery
    Marketplace  7.5 × 5 × 5.6     344 × 229   silo rises at the back
    Blacksmith   6 × 7 × 5         197 × 252   taller flues at Inferno
    Caravan      6.3 × 4.8 × 5.5   243 × 236   leave room for growth-1
Haven's market includes the existing ~17 × 11 × 13 harbour envelope.
Fitted equivalent sides 176–526 px. Aim for 16–19k triangles each, hard cap 20k.
"""
from math import cos, sin, tau

from site_architecture import (STYLES, academy, bone, canopy, drum, dungeon, haven, horn,
                               inferno, lancet, lantern, necropolis, shadow, stronghold,
                               shell, swamp, sylvan, taper, turret)
from site_art import finish, m, pick, rand
from site_groves import limb, spray, yew
from site_town_stronghold import stronghold_hide
from town_dungeon import _needle
from town_haven import pennant, portal
from town_trade_inns import FACADES
from town_trade_roofs import cover
import town_trade_detail as detail


_cloth = {haven: "a44b32", academy: "344a85", dungeon: "523c70", inferno: "812c24",
          necropolis: "49474d", sylvan: "406254", stronghold: "974127", swamp: "675639"}


def _column(style, x, z, h):
    if style in (stronghold, sylvan, swamp, haven):
        taper((x, 0, z), (x, h, z), .151, .099, m.post, 7)
        for u in (-1, 1):
            m.beam((x, h-.78, z), (x+u*.44, h, z), .117, m.timber)
        for y in (.22, h-.27):
            drum(x, z, y, .122, .172, m.iron if style == haven else m.oak, 7)
        if style == sylvan:
            for s in (-1, 1):
                taper((x, h*.49, z), (x+.41*s, .03, z+.19), .132, .053, m.bark)
                taper((x, h*.55, z), (x+s*.78, h, z), .13, .047, m.post)
    else:
        m.strip((x, 0, z), (x, h, z), style.wall,
                [(0, .246), (.19, .225), (.26, .154), (.84, .135), (.95, .242), (1, .242)], 8)
        for y in (.16, h-.19):
            m.box(x, y, z, .492, .115, .492, style.trim)


def _floor(style, x, z, w, d):
    """Piles under plank walks, bonded paving under the stone buildings."""
    boards = style in (swamp, sylvan, stronghold)
    if boards:
        for s in (-1, 1):
            for i in range(6):
                drum(x+w*(i/6-.42), z+s*(d/2-.21), 0, .29, .138, m.post, 6)
            m.box(x, .12, z+s*(d/2-.21), w, .13, .19, m.bark)
    else:
        m.box(x, 0, z, w-.16, .264, d-.15, style.foot)
    rows = round(d/.49)
    for j in range(rows):
        count = 2 if boards else round(w/.82)
        for i in range(count):
            m.box(x+w*((i+.5)/count-.5), .21, z+d*((j+.5)/rows-.5),
                  w/count-.02, rand(.078, .094), d/rows-.019,
                  pick((m.post, m.timber)) if boards else pick((style.wall, style.foot)))


def _shutters(style, x, y, z):
    lancet(x, y, z, .82, 1.36, style.light)
    for dx in (-.12, .12):
        m.box(x+dx, y+.1, z+.029, .042, 1.01, .06, m.iron)
    for h in (.06, .55):
        m.box(x, y+h, z+.046, .93, .081, .173, style.foot)
    for s in (-1, 1):
        m.beam((x+s*.454, y+1, z), (x, y+1.41, z), .108, style.trim)
        m.box(x+s*.43, y, z, .106, 1, .15, style.foot)


def _chimney(style, x, z, h, r):
    drum(x, z, 0, h, r*.98, style.foot, 10)
    for j in range(9):
        drum(x, z, h*(.46+.06*j), h*.06-.023, r*(1.12-.016*j), style.wall, 10)
    for y in (h-.77, h-.25):
        drum(x, z, y, .17, r*1.22, m.iron, 10)
    drum(x, z, h, .023, r*.77, shadow, 10)


def _sign(style, x, y, z):
    """A tankard on a pair of chains, readable from the road."""
    m.beam((x-.86, y, z), (x+.67, y, z), .131, m.char)
    for s in (-1, 1):
        drum(x+s*.32, z, y-.47, .47, .037, m.iron, 5)
    m.box(x, y-1.42, z, 1.2, 1.05, .109, _cloth[style])
    for h in (y-1.42, y-.42):
        m.box(x, h, z, 1.27, .084, .167, m.timber)
    m.box(x-.08, y-1.25, z+.091, .47, .638, .068, bone)
    m.box(x+.26, y-1.136, z+.089, .257, .372, .054, m.brass)
    m.box(x, y-.789, z+.133, .737, .114, .044, style.trim)


def _side_bay(style, side, x, z, depth, h):
    """Expose the grain, half-timbering or stone tracery where the lane bends past an inn."""
    bays = {haven: 4, academy: 3, sylvan: 4, dungeon: 5, swamp: 3, necropolis: 3, inferno: 5}[style]
    span = depth/bays
    base = 1.071 if style == swamp else .283
    for i in range(bays+1):
        v = z-span*i
        m.box(x, base, v, .186, h-base, .146, m.post if style == haven else style.foot)
        if i == bays:
            continue
        mid = v-span/2
        if style in (inferno, dungeon, necropolis):
            lancet(x, .719, mid, span*.577, h-1.42, style.light, side*tau/4)
        else:
            lancet(x, base+.47, mid, span*.654, 1.41, style.light, side*tau/4)
            m.box(x, base+.382, mid, .181, .128, span*.777, style.trim)
            if h > 4:
                lancet(x, 3.28, mid, span*.588, h-3.52, style.light, side*tau/4)
        if style == haven:
            m.beam((x, .38, v), (x, .94, v-span), .135, m.bark)
        if style == necropolis and i%2 == 0:
            m.beam((x, h-.33, v), (x+.61*side, 1.44, v), .197, style.wall)
            m.box(x+side*.61, .195, v, .36, 1.37, .44, style.wall)


def _veranda(x, front, w, raised):
    """Haven's second storey opens onto a shield gallery."""
    edge = 2.46
    m.box(x, 2.74, (front+edge)/2, w+.36, .194, edge-front+.46, m.post)
    for u in (-w*.465, -1.05, 1.05, w*.465):
        _column(haven, x+u, edge-.22, 2.86)
        m.beam((x+u, 2.14, edge-.22), (x+u, 2.78, front), .135, m.timber)
    for s in (-1, 1):
        _shutters(haven, x+w*.32*s, .87, front)
        lantern(x+.99*s, 1.73, front+.225, .166, haven.light)
        m.box(x+.99*s, 1.68, front+.191, .27, .091, .26, m.iron)
        for j in range(2):
            m.barrel(x+s*(1.49+.59*j), front+.52, .274, .294)
    portal(x, front+.057, 1.29, (haven.wall, haven.trim))
    _sign(haven, x+w*.5+.325, 2.88, edge)
    if raised:
        for i in range(-2, 3):
            _shutters(haven, x+i*w*.179, 3.18, front)
        for i in range(17):
            m.box(x+(i-8)*w/16, 2.91, edge, .097, .94, .102, m.post)
        m.box(x, 3.78, edge, w+.19, .133, .172, haven.trim)
        for t in (-.385, -.128, .128, .385):
            u = x+t*w
            m.rod((u, 3.38, edge), (u, 3.38, edge+.12), .517, haven.trim, 12)
            m.rod((u, 3.38, edge+.12), (u, 3.38, edge+.17), .446, _cloth[haven], 12)
            m.rod((u, 3.38, edge+.17), (u, 3.38, edge+.254), .165, m.brass, 8)
    else:
        for i in range(17):
            u = x+w*(i/16-.5)
            m.beam((u, 3.492, front-.063), (u, 2.967, edge+.2), .098, haven.foot)
            if i < 16:
                v = u+w/16
                m.face([(u, 3.492, front-.063), (u, 2.967, edge+.2),
                        (v, 2.967, edge+.2), (v, 3.492, front-.063)], haven.roof, rand(.87, 1.13))


def _tavern(style, brotherhood):
    # Shift the common room to leave space for the stair tower, casks or projecting bay.
    x, w, d, front, eave, rise = {
        haven: (-.15, 6.04, 3.57, 1.22, 3.18, 2.39),
        academy: (.16, 5.94, 3.44, 1.09, 3.42, 1.44),
        dungeon: (-.37, 5.31, 3.95, 1.47, 3.54, 2.11),
        inferno: (.08, 6.53, 3.19, .84, 3.59, 2.28),
        necropolis: (.29, 5.21, 3.84, 1.45, 3.82, 2.56),
        sylvan: (-.33, 6.19, 3.14, .87, 3.03, 1.99),
        stronghold: (-.23, 5.52, 3.66, 1.12, 2.92, 1.634),
        swamp: (-.21, 5.68, 3.27, .946, 3.54, 2.635),
    }[style]
    z = front-d/2
    h = eave+(1.79 if brotherhood else 0)
    _floor(style, 0, 0, 7.42, 5.8)
    if style == stronghold:
        m.strip((x, .26, z), (x, h, z), "ad8861", [(0, w*.515), (1, w*.461)], 16, aspect=d/w)
        for y in (.63, h-.17):
            m.strip((x, y, z), (x, y+.12, z), m.bark, [(0, w*.518), (1, w*.518)], 16, aspect=d/w)
    else:
        floor = 1.02 if style == swamp else .232
        m.box(x, floor, z, w, h-floor, d, style.wall)
        for s in (-1, 1):
            _side_bay(style, s, x+s*w/2, front, d, h)
        m.box(x, floor, z, w+.157, .205, d+.152, style.foot)
        m.box(x, 2.77, z, w+.216, .153, d+.198, style.foot)
        if style == swamp:
            for i in range(7):
                drum(x+w*(i/7-.43), front-.12, .22, .89, .149, m.post, 6)
    if style == haven:
        _veranda(x, front, w, brotherhood)
        if brotherhood:
            pennant(x-1.42, h-.15, 2.42, 1.55, _cloth[style])
            drum(x-1.42, 2.42, 3.69, h-3.73, .072, m.post, 6)
    else:
        FACADES[style](style, x, front, h, brotherhood)
    cover(style, "inn", x, z, w+.62, d+.766, h, rise)
    if style == dungeon:
        _needle(2.825, -.693, .25, h+2.641, 1.05)
    elif style == necropolis:
        turret(style, -2.626, .134, .819, h+1.329, 1.789)
    elif style == academy:
        turret(style, 2.451, .719, .857, h+.816, 1.279)
    elif style == haven:
        _chimney(style, 1.941, -.831, h+3.09, .391)
    elif style == inferno:
        for s in (-1, 1):
            for i in range(4):
                m.box(3.43*s+x, .31+i*.572, z, .242, .443, 1.52, style.trim)
    detail.inn(style, x, front, w, d, h, brotherhood)


def _silo(style, x, z, r, h):
    """The upgrade rises over the unloading bay, where the wagon can reach it."""
    if style in (academy, dungeon, inferno, necropolis):
        w = 2.12*r
        if style == academy:
            turret(style, x, z, r, h, 1.43)
        else:
            m.box(x, .12, z, w, h-.12, w, style.wall)
            for s in (-1, 1):
                for t in (-1, 1):
                    m.box(x+s*w/2, .17, z+t*w/2, .228, h, .261, style.foot)
                for i in range(3):
                    lancet(x+s*w/2, .97+i*1.41, z, .671, 1.24, style.light, s*tau/4)
            if style == inferno:
                canopy(style, x, z, h, r*1.33, 1.52)
            elif style == dungeon:
                _needle(x, z, h-.05, 2.238, 1.03)
            else:
                canopy(style, x, z, h, r*1.33, 1.81)
        for side in (-1, 1):
            m.beam((x+side*.54, h*.18, z+w*.519), (x+side*.909, h*.41, z+w*.519), .153, m.iron)
        m.box(x, .339, z+w*.52, 1.129, h*.364, .122, shadow)
        for i in range(6):
            m.box(x+(i-2.5)*.177, .35, z+w*.52+.078, .161, h*.356, .066, m.post)
        for f in (.1, .47, .86):
            m.box(x, h*f, z, w+.383, .174, w+.383, style.trim)
        for t in (-1, 0, 1):
            m.box(x+.461*t, h*.49, z+1.092*r, .106, h*.386, .124, style.foot)
        return
    drum(x, z, 0, h, .97*r, style.foot, 12)
    for i in range(12):
        a = i*tau/12
        u, v = x+r*sin(a), z+r*cos(a)
        drum(u, v, .3, h-.38, r*.207, m.timber if i%2 else m.post, 6)
        if i%2 == 0:
            lancet(x+1.21*r*sin(a), h-1.31, z+1.21*r*cos(a), .28, .86, style.light, a)
    for y in (.32, 1.29, h-1.44, h-.31):
        drum(x, z, y, .16, 1.25*r, m.iron, 12)
    canopy(style, x, z, h, 1.42*r, 1.83*r)
    for side in (-1, 1):
        m.box(x+side*.315, .34, z+1.28*r, .077, h-.41, .1, m.oak)
    for i in range(1, int(h/.43)):
        m.box(x, i*.43, z+1.293*r, .68, .067, .099, m.timber)
    if style == sylvan:
        for i in range(3):
            a = i*tau/3
            limb([(x+1.51*cos(a), 0, z+1.43*sin(a), .22),
                  (x+cos(a+.28), h*.65, z+sin(a+.28), .17),
                  (x+.63*cos(a), h+1.412, z+.63*sin(a), .037)], m.bark)
    if style == swamp:
        shell(x, h-.52, z+1.16*r, .54)


def _wares(style, x, z, side):
    """Merchants trade the produce of their own district."""
    board = style.foot if style in (dungeon, necropolis, inferno) else m.plank
    if style in (academy, dungeon, necropolis):
        m.box(x, .26, z, 2.273, .812, .701, style.wall)
        for i in (-1, 0, 1):
            m.box(x+.704*i, .374, z+.36, .542, .581, .084, style.foot)
    else:
        m.box(x, .3, z, 2.33, .77, .73, m.char)
        for i in range(11):
            m.box(x+(i-5)*.199, .3, z+.38, .184, .72, .071, board if style == inferno else pick((m.post, m.timber)))
    m.box(x, 1.04, z, 2.41, .086, .91, board)
    if style == dungeon:
        for i in range(10):
            u = x+((i%5)-2)*.38
            v = z+(.4-i//5)*.381
            h = rand(.361, 1.116)
            m.strip((u, 1.129, v), (u+side*.121, 1.129+h, v), pick(("9862af", "633e78", "417d85")),
                    [(0, .154), (.691, .197), (1, .013)], 6)
    elif style == inferno:
        for tier in range(3):
            for i in range(6-tier):
                m.box(x+(i-2.5+tier*.5)*.337, 1.127+.18*tier, z, .317, .166, .639, m.iron if side>0 else "9c6048")
        for u in (-.591, .591):
            m.box(x+u, .326, z+.478, .142, 1.369, .077, m.iron)
    elif style == academy:
        for i in range(3):
            u = x+(i-1)*.719
            for j in range(3+i):
                m.box(u, 1.125+j*.131, z, .572, .124, .509, pick((bone, "754233", "433964")))
                m.box(u, 1.154+j*.131, z+.023, .531, .063, .512, "e8d9af")
            drum(u, z, 1.515+i*.131, .194, .151, m.brass, 8)
    elif style == necropolis:
        for i in range(4):
            u = x+(i-1.5)*.547
            h = rand(.635, .994)
            m.strip((u, 1.114, z), (u, 1.114+h, z), style.trim if i%2 else m.iron,
                    [(0, .182), (.118, .135), (.661, .252), (.85, .143), (1, .194)], 8)
            drum(u, z, 1.106+h, .049, .231, style.foot, 8)
    elif style == stronghold:
        for i in (-1, 0, 1):
            u = x+i*.669
            m.rod((u, 1.321, z-.368), (u, 1.321, z+.412), .263, pick((m.oak, m.wood, bone)), 9)
            stronghold_hide(u, 1.166, z+.482, .578, rand(.511, .857), pick(("8d5d34", "79422f", "b39065")))
    elif style == swamp:
        for i in (-1, 1):
            shell(x+.471*i, 1.534, z+.106, .379)
    elif style == sylvan:
        for i in (-1, 0, 1):
            u = x+i*.726
            drum(u, z, 1.125, .253, .313, m.post, 8)
            for a in range(4):
                spray((u, 1.357, z), a*tau/4, .332, rand(.257, .751), yew)
    else:
        for j, tint in enumerate((style.trim, "b15735", "999344")):
            u = x+(j-1)*.706
            m.box(u, 1.124, z, .63, .108, .676, m.post)
            for i in range(6):
                m.stone(u+(i%3-1)*.19, 1.2, z+(i//3-.5)*.21, .128, rand(.19, .32), tint, n=5)


def _stall(style, x, z, dye, side):
    # A stone cloister, a timbered market or a canopy taut between pitched poles.
    h = {haven: 2.58, academy: 3.35, necropolis: 2.873, inferno: 2.751, dungeon: 3.47,
         sylvan: 2.734+.31*side, stronghold: 2.41, swamp: 2.49-.163*side}[style]
    beam = style.trim if style in (academy, dungeon, necropolis) else m.post
    for s in (-1, 1):
        _column(style, x+1.19*s, z+.91, h)
        m.box(x+1.19*s, .21, z-.97, .119, h+.615, .15, m.post)
    _wares(style, x, z+.48, side)
    m.box(x, h-.13, z+.98, 2.653, .148, .212, beam)
    for s in (-1, 1):
        m.beam((x+1.197*s, h-.797, z+.91), (x+1.197*s, h+.3, z-.14), .125, beam)
    detail.stall(style, x, z, h, side)
    if style in (academy, dungeon, necropolis):
        edge = z+.997
        if style == academy:
            m.arch(x, h-1.169, edge, 1.136, 9, (style.wall, style.trim), .199)
            m.box(x, h, z, 2.82, .17, 2.417, style.wall)
            m.box(x, h+.16, z, 2.863, .08, 2.46, "e3edf8")
        else:
            for s in (-1, 1):
                m.beam((x+s*1.14, h-.731, edge), (x, h+.44, edge), .156, style.trim)
                u = x+s*1.19
                if style == dungeon:
                    _needle(u, edge, h-.04, 1.561-.41*s*side, .261)
                else:
                    taper((u, h, edge), (u, h+1.18, edge), .236, .015, style.roof, 4)
                p = (x, h+.471, edge)
                q = (x+s*1.41, h, edge)
                m.face([p, q, (q[0], h+.623, z-1.12), (x, h+1.094, z-1.12)][::s], style.roof)
        lantern(x, h-.597, edge+.063, .199, style.light)
        drum(x, edge+.063, h-.239, .265, .034, m.iron, 5)
        return
    if style == swamp:
        canopy(style, x, z+.062, h, 1.481, 1.316+.286*side)
        shell(x, h-.059, z+1.166, .429)
        return

    def cloth(i, t):
        u = (i-4)/4
        bow = .81-.81*t-.207*sin(t*tau/2)
        if style == sylvan:
            bow+=.52*u*u-.153+.156*side*u
        if style == stronghold:
            bow+=.69*(1-abs(u))
        return x+1.44*u, h+bow, z-1.13+2.44*t
    for i in range(8):
        tint = bone if style == haven and i%2 else dye
        if style == stronghold:
            tint = pick(("98683f", "b88255", "bc8651"))
        for j in range(5):
            a, b = j/5, (j+1)/5
            p, q = cloth(i, b), cloth(i+1, b)
            panel = [cloth(i, a), p, q, cloth(i+1, a)]
            m.face(panel, tint, rand(.82, 1.12))
            m.face(panel[::-1], tint, .67)
            if i%4 == 0 and style != haven:
                m.beam(panel[0], p, .064, m.char)
        if style in (haven, inferno):
            m.face([p, (p[0], p[1]-.21, p[2]), (p[0]+.18, p[1]-.43, p[2]+.05),
                    (q[0], q[1]-.21, q[2]), q], tint, .9)
    if style == inferno:
        for s in (-1, 1):
            horn(x+s*1.19, h-.12, z+.91, s, .83, style.trim)


def _harbour():
    """An L-shaped quay with a crane and a shallow skiff in Haven's lake."""
    for i in range(34):
        x = .97-.36*i
        depth = 6.43 if i < 10 else 4.12
        m.box(x, .41, 5.94-depth/2, .347, .17, depth, pick((m.plank, m.timber, m.post)))
    for j in range(7):
        for z in (2.16, 5.67):
            drum(.76-1.89*j, z, 0, .85, .164, m.post, 7)
    m.box(-7.12, .53, 3.08, .39, 3.96, .39, m.post)
    m.beam((-6.15, 3.48, 3.08), (-11.24, 4.89, 3.08), .24, m.timber)
    m.beam((-7.12, 1.05, 3.08), (-9.53, 4.34, 3.08), .21, m.post)
    m.wheel(-7.14, 1.48, 3.39, .635)
    m.rod((-7.15, 1.65, 3.28), (-11.13, 4.8, 3.28), .041, m.char, 5)
    drum(-11.13, 3.28, 1.43, 3.43, .04, m.char, 5)
    for i in range(4):
        m.barrel(-5.3+.64*i, 4.66, .293, .58)
    for j in range(4):
        y = .04+.164*j
        r = 1.53+.22*j
        m.strip((-10, y, 7), (-10, y+.165, 7), pick((m.timber, m.post)),
                [(0, r), (1, r+.192)], 12, aspect=.354)
    drum(-10, 7, .61, 3.62, .073, m.bark)
    m.beam((-11.58, 3.94, 7), (-8.42, 3.94, 7), .089, m.timber)
    for i in range(9):
        def sail(u, v):
            return -10+u*(1.46-.38*v), 3.91-2.51*v-.18*(1-u*u), 7.08+.432*(1-u*u)
        a, b = 2*i/9-1, 2*(i+1)/9-1
        m.face([sail(a, 0), sail(a, 1), sail(b, 1), sail(b, 0)], bone if i%4 else "904633")


def _market(style, upgraded):
    quay = style == haven
    x, z = (1, -3) if quay else (.72, -.79)
    _floor(style, x-.87, z+.77, 7.3, 5.37)
    h, rise, width, silo = {
        haven: (3.35, 1.51, 4.62, 7.88), academy: (4.11, 1.769, 4.72, 6.572),
        dungeon: (4.21, 1.985, 4.075, 6.277), inferno: (3.72, 2.28, 4.477, 5.693),
        necropolis: (3.79, 1.867, 4.413, 6.751), sylvan: (3.58, 1.846, 4.62, 5.312),
        stronghold: (3.03, 1.921, 4.537, 4.793), swamp: (3.511, 2.224, 4.37, 5.08),
    }[style]
    if style == stronghold:
        m.strip((x, .26, z-.47), (x, h, z-.47), "987154", [(0, 2.344), (1, 2.229)], 14, aspect=.514)
    else:
        m.box(x, .26, z-.47, width, h-.189, 2.31, style.wall)
        for i in range(5):
            lancet(x+(i-2)*.178*width, h-1.681, z+.695, .576, 1.42, style.light)
        for side in (-1, 1):
            for dz in (-1.146, -.47, .206):
                lancet(x+side*width/2, h-1.91, z+dz, .47, 1.493, style.light, side*tau/4)
            _column(style, x+side*width/2, z+.74, h)
    cover(style, "market", x, z-.47, width+.59, 2.84, h, rise)
    for s in (-1, 1):
        _stall(style, x+s*1.521, z+1.97, _cloth[style] if s<0 else style.roof, s)
    if quay:
        _harbour()
    if upgraded:
        if quay:
            _silo(style, -3.51, -3.52, 1.255, silo)
        else:
            _silo(style, -2.52, -1.32, .907, silo)
    else:
        for i in range(3):
            m.barrel(x-3.39, z-.99+i*.94, .444, .293)
    detail.cornice(style, x, z-.47, width, 2.31, h)


def _smith(style):
    _floor(style, .08, 0, 5.86, 5.12)
    if style == stronghold:
        # The furnace mouth opens directly under a sandstone overhang.
        for s in (-1, 1):
            for j in range(3):
                m.stone(s*(1.766+.11*j), .183, .091-j*.87, rand(.94, 1.173),
                        rand(3.256, 4.413), pick(("876354", "634837", "aa7e5d")), n=8)
        m.stone(0, 2.38, -.508, 2.336, 1.908, "996c51", n=9)
        for i in range(4):
            m.stone((i-1.5)*.695, 3.54, -1.19, .783, rand(.604, 1.923), "795245", n=6)
        for s in (-1, 1):
            drum(1.12*s, -1.226, 3.616, 1.534, .374, "b79267", 10)
            drum(1.12*s, -1.226, 5.109, .141, .472, "bc9e70", 10)
            for x in (1.52, 1.87):
                taper((x*s, .24, .927), (x*s, 3.309, .671), .154, .123, m.bark, 7)
            for y in (.63, 2.836):
                m.strip((1.704*s, y, .83), (1.704*s, y+.18, .83), m.oak, [(0, .36), (1, .36)], 7, aspect=.57)
            m.beam((1.62*s, 2.314, .818), (.641*s, 3.351, .739), .196, m.post)
            for j in range(7):
                m.rubble(s*2.15+rand(-.246, .272), .23, 1.09+j*.154, rand(.119, .288), rand(.232, .442), "996f51")
        m.beam((-2.33, 3.216, .791), (2.185, 3.139, .881), .331, m.post)
    else:
        height, rise = {haven: (3.182, 1.647), academy: (3.51, 2.33), sylvan: (3.207, 1.413),
                       swamp: (3.315, 1.857), dungeon: (3.909, 1.763),
                       inferno: (3.731, 1.44), necropolis: (3.305, 1.569)}[style]
        m.box(0, .24, -1.31, 5.27, height-.22, 1.63, style.wall)
        cover(style, "forge", 0, -.77, 5.73, 3.38, height, rise)
        for s in (-1, 1):
            _column(style, s*2.42, .76, height)
            for i in range(6):
                for j in range(3):
                    m.box(s*2.589, .28+.412*i, -1.857+.586*j, rand(.19, .32), .391, .56,
                          pick((style.wall, style.foot, style.wall)))
            m.beam((s*2.39, .46, -1.67), (s*2.39, height-.116, .72), .162, m.char)
            m.box(s*1.22, .29, .01, .138, 2.49, 1.65, m.iron)
            _shutters(style, s*1.81, 1.23, -.491)
            if style == inferno:
                m.box(s*2.634, .263, -1.412, .231, 3.431, 1.38, m.iron)
                for j in range(7):
                    m.box(s*2.755, .648+.336*j, -1.411, .076, .209, 1.172, style.foot)
                for dz in (-1.88, -1.042):
                    m.box(s*2.813, .392, dz, .114, 2.842, .134, style.trim)
        if style == academy:
            m.rod((0, 4.453, .892), (0, 4.453, 1.016), .617, m.brass, 14)
            m.rod((0, 4.453, 1.016), (0, 4.453, 1.042), .473, style.foot, 14)
            for i in range(-2, 3):
                w = .449*(1-.105*i*i)
                m.box(0, 4.408+i*.161, 1.048, w*2, .087, .063, style.trim)
    # Bellied hood and an open hearth over a brick arch. Cast-iron lintels
    # sit clear of the hot stones. Inferno's foundry vents through three stacks.
    m.box(0, .29, .21, 2.34, 2.78, 1.51, style.foot)
    m.box(0, .46, .971, 1.71, 1.04, .066, shadow)
    m.rod((0, 1.47, .898), (0, 1.47, 1), .846, shadow, 14)
    m.arch(0, 1.43, 1.063, .917, 11, (style.wall, style.trim), .285)
    for s in (-1, 1):
        for j in range(4):
            m.box(s*.946, .261+.283*j, 1.037, .329, .26, .341, style.wall)
    if style == dungeon:
        for s in (-1, 1):
            _needle(1.037*s, .981, 1.205, 2.52, .341)
            m.beam((1.037*s, 2.295, 1.107), (0, 3.669, 1.107), .237, style.trim)
    elif style == necropolis:
        for s in (-1, 1):
            m.beam((1.108*s, 1.859, 1.104), (0, 3.176, 1.104), .267, style.trim)
        m.box(0, 2.91, .533, .173, .987, .274, style.trim)
    elif style == academy:
        m.strip((0, 2.574, .054), (0, 3.786, .054), m.brass,
                [(0, 1.469), (.12, 1.398), (.795, .721), (1, .739)], 12, aspect=.771)
        drum(0, .054, 2.593, .126, 1.479, style.foot, 12)
    elif style == swamp:
        shell(0, 2.766, 1.222, .564)
        for s in (-1, 1):
            horn(.691*s, 2.249, 1.101, s, 1.293, bone)
    else:
        for j in range(4):
            m.box(0, 2.52+.252*j, .249, 2.61-.21*j, .24, 1.915-.17*j, style.foot)
        if style == inferno:
            for s in (-1, 1):
                m.box(1.11*s, .333, 1.156, .231, 2.463, .42, m.iron)
                horn(1.11*s, 2.783, 1.146, s, 1.033, style.trim)
                for j in range(5):
                    m.rod((1.11*s, .601+j*.467, 1.35), (1.11*s, .601+j*.467, 1.429), .075, style.trim, 6)
    m.box(0, .24, 1.09, 2.52, .31, .76, style.foot)
    fire = style.light if style == necropolis else "ff8027"
    with finish("Flame"):
        for i in range(13):
            x = (i-6)*.11
            taper((x, .55, 1.11), (x+.082, rand(1.09, 1.88)-abs(x)*.53, 1.051),
                  .132, .012, fire if i%2 else "ffcf75" if style != necropolis else "d3fcf8", 5)
    for i in range(12):
        m.stone((i-5.5)*.136, .503, 1.299, .139, rand(.143, .249), m.coal, n=5)
    stacks = {
        haven: ((.81, -.72, 7.23, .639), ),
        academy: ((1.912, -1.23, 7.638, .54), (1.059, -1.34, 6.859, .366)),
        sylvan: ((-.691, -.934, 5.97, .41), ),
        necropolis: ((-2.116, -1.288, 7.641, .616), ),
        dungeon: ((1.931, -.791, 6.632, .486), (-1.945, -.782, 6.592, .463)),
        swamp: ((-1.851, -.963, 6.336, .45), ),
        inferno: ((-1.68, -.78, 9.07, .549), (0, -.78, 10.51, .549), (1.68, -.78, 9.07, .549)),
        stronghold: (),
    }
    for u, v, h, r in stacks[style]:
        _chimney(style, u, v, h, r)
        if style in (dungeon, necropolis):
            for s in (-1, 1):
                _needle(u+s*r, v, h-.437, 1.23, .23)
        if style == academy:
            drum(u, v, h-.639, .123, r*1.348, m.brass, 10)
    # Iron anvil, tapered horn, stock tongs and hoop-bound quench tub.
    drum(1.24, 1.96, .29, .643, .48, m.post)
    m.box(1.24, .93, 1.96, .76, .12, .478, m.iron)
    m.box(1.24, 1.04, 1.96, .52, .347, .36, m.iron)
    m.box(1.24, 1.35, 1.96, .936, .215, .498, m.iron)
    taper((.79, 1.45, 1.96), (.25, 1.51, 1.96), .15, .043, m.iron)
    for s in (-1, 1):
        m.rod((1.2+s*.19, 1.58, 2.08), (1.59-s*.18, 1.61, 1.84), .027, m.char)
    m.barrel(-1.85, 1.804, .49, .29)
    drum(-1.85, 1.804, 1.52, .015, .386, "333a43")
    # A rack of newly forged blades drying beside the quench tub.
    for z in (-.28, .95):
        m.box(-2.66, .29, z, .101, 1.293, .132, m.post)
    m.box(-2.66, 1.46, .32, .186, .092, 1.52, m.timber)
    for i in range(5):
        z = -.16+i*.249
        h = rand(1.48, 1.79)
        taper((-2.79, .29, z), (-2.67, h, z), .023, .109, "96a1ae", 4)
        m.box(-2.67, h, z, .516, .074, .089, m.iron)
        drum(-2.67, z, h, .34, .051, m.bark, 5)
        drum(-2.67, z, h+.34, .093, .079, m.brass, 6)
    detail.forge(style, stacks[style])


def _depot(style):
    h, rise = {
        haven: (3.16, 1.176), academy: (3.523, 1.397), dungeon: (3.601, 1.769),
        inferno: (3.436, 1.947), necropolis: (3.743, 1.59), sylvan: (3.049, 1.621),
        stronghold: (2.986, 1.828), swamp: (3.189, 2.116),
    }[style]
    for x in (-2.32, 0, 2.32):
        for z in (-2.02, -.176):
            _column(style, x, z, h)
    m.box(0, h-.23, -.13, 5.21, .24, .32, m.post)
    cover(style, "depot", 0, -1.073, 5.47, 2.82, h, rise)
    for j in range(7):
        m.box(0, .41+j*.32, -2.021, 4.63, .28, .145, pick((m.post, m.timber)))
    for i in range(5):
        m.barrel((i-2)*.822, -1.17, .392, .296)
    for s in (-1, 1):
        m.beam((s*2.32, .42, -2.02), (s*2.32, h-.21, -.176), .164, m.post)
        lantern(s*2.36, h-.704, .197, .159, style.light)
        m.box(s*2.36, h-.781, .148, .31, .087, .472, m.iron)
    if style in (haven, academy, necropolis):
        pennant(-2.31, h-.08, -1.077, 1.35, _cloth[style])


def _cargo(style):
    """The wagons have the same track but carry the district's own goods."""
    if style == inferno:
        for s in (-1, 1):
            m.box(-.4, 1.614, 1.261+s*.772, 4.038, .169, .176, m.iron)
        for i in range(14):
            m.stone(-1.926+i%7*.512, 1.513, .971+i//7*.642, .351,
                    rand(.387, .847), pick((m.coal, m.shale, m.char)), n=6)
        for j in range(4):
            m.box(-1.917+j, 1.07, 2.086, .16, .771, .079, m.iron)
        return
    if style == dungeon:
        for i in range(7):
            x = -1.783+.45*i
            h = rand(.673, 1.548)
            m.strip((x, 1.51, 1.26), (x+.19*sin(i), 1.51+h, 1.27), "775293",
                    [(0, .179), (.677, .238), (1, .011)], 6)
        for s in (-1, 1):
            m.beam((-.4+s*1.531, 1.526, .573), (-.4+s*1.531, 1.526, 1.952), .147, m.iron)
        return
    if style == swamp:
        for i in range(5):
            m.strip((-.42, 1.513+i*.122, 1.26), (-.42, 1.641+i*.122, 1.26), pick((m.plank, m.timber)),
                    [(0, 1.494+i*.15), (1, 1.628+i*.15)], 12, aspect=.368)
        for j in (-1, 0, 1):
            shell(-.411+j, 2.115, 1.392, .437)
        return
    if style == stronghold:
        for i in range(4):
            m.barrel(-1.611+i*.823, 1.298, .403, 1.534)
        for s in (-1, 1):
            horn(-.451+1.57*s, 1.585, 2.084, s, 1.239, bone)
        return
    if style == sylvan:
        for i in range(4):
            x = -1.836+i*.94
            m.box(x, 1.541, 1.256, .834, .671, 1.172, m.timber)
            for side in (-1, 1):
                spray((x, 2.213, 1.27), side*tau/4, .571, .422, yew, 8)
            m.beam((x-.377, 1.55, 1.845), (x+.377, 2.15, 1.845), .089, m.bark)
        return
    if style == necropolis:
        m.box(-.398, 1.547, 1.248, 3.45, .846, 1.342, style.foot)
        for i in range(5):
            x = -1.763+.693*i
            lancet(x, 1.748, 1.919, .437, .582, style.light)
            m.box(x-.328, 1.583, 1.923, .092, .849, .126, m.iron)
        m.box(-.398, 2.392, 1.248, 3.693, .133, 1.581, style.trim)
        for s in (-1, 1):
            taper((-.398+s*1.628, 2.493, 1.248), (-.398+s*1.628, 3.22, 1.248), .164, .013, m.iron)
        return
    if style == academy:
        for s in (-1, 1):
            x = -.417+s*.88
            drum(x, 1.284, 1.543, .676, .624, style.trim, 10)
            drum(x, 1.284, 2.196, .11, .662, m.brass, 10)
            canopy(style, x, 1.284, 2.26, .681, .749)
        return
    _tilt()


def _caravan(style):
    _floor(style, -.04, 0, 6.12, 5.31)
    _depot(style)
    for x in (-1.71, .91):
        m.rod((x, .915, .17), (x, .915, 2.37), .106, m.post)
        for z in (.307, 2.23):
            m.wheel_rim(x, .915, z, .597, 0, .392, 9)
    m.box(-.4, .976, 1.261, 3.94, .19, 1.697, m.bark)
    plank = {inferno: m.iron, dungeon: style.foot, necropolis: m.char,
             academy: style.trim, swamp: m.post}.get(style, m.plank)
    for side in (-1, 1):
        for i in range(3):
            m.box(-.4, 1.16+i*.185, 1.26+side*.749, 3.84, .172, .107, plank)
        for x in (-2.21, -.4, 1.42):
            m.box(x, 1.102, 1.26+side*.818, .119, .636, .074, m.iron)
        m.beam((1.22, 1.034, 1.26+side*.51), (2.93, .41, 1.26+side*.54), .127, m.timber)

    _cargo(style)
    detail.wagon(style)


def _tilt():
    def hoop(i, j):
        angle = j*tau/20
        return -.4+(i-4)*.478, 1.66+1.375*sin(angle), 1.26+.861*cos(angle)
    for i in range(9):
        for j in range(10):
            a, b = hoop(i, j), hoop(i, j+1)
            if i%2 == 0:
                m.rod(a, b, .053, m.timber, 4)
            if i < 8:
                panel = [a, hoop(i+1, j), hoop(i+1, j+1), b]
                tint = _cloth[haven] if i in (0, 7) else bone
                m.face(panel, tint, rand(.83, 1.12))
                m.face(panel[::-1], tint, .58)



def draw(town, plot, level):
    style = STYLES[town]
    if plot == "marketplace":
        _market(style, level == 2)
    elif plot == "tavern":
        _tavern(style, level == 2)
    elif plot == "blacksmith":
        _smith(style)
    elif plot == "caravan":
        _caravan(style)
    else:
        raise ValueError(plot)
