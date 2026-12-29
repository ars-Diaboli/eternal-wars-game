"""Town-screen reliefs, processional lights and balconies, +Z to the street.

At 1440p the existing wards are 463–550 equivalent pixels, the founding
halls 282–337, shrines 163–242 and monuments 189–443. Keep within their 48,000 triangles
and original silhouette bounds. Use the same metalwork at successive gates.
"""
from math import cos, sin, tau

from site_architecture import (STYLES, academy, bone, dungeon, haven,
                               inferno, necropolis, stronghold, swamp, sylvan, taper)
from site_art import finish, m, pick


# Enamel, rim, number of points, vertical stretch. Each is cast in relief,
# with a dark return and two planes meeting at a raised vein on each leaf.
_SEALS = {
    haven: ("555368", "efc869", 12, 1),
    academy: ("224779", "dbac59", 8, 1.15),
    necropolis: ("282935", "9ea5ae", 6, 1.31),
    dungeon: ("422554", "b3a5cc", 4, 1.55),
    inferno: ("611f19", "cf7343", 7, 1.17),
    stronghold: ("96341f", bone, 5, 1.18),
    sylvan: ("22433d", "c6ad6b", 5, 1.38),
    swamp: ("234e49", "dbc574", 9, 1.09),
}


def _seal(style, x, y, z, r):
    ink, edge, n, stretch = _SEALS[style]
    with finish("Alloy"):
        m.strip((x, y, z-.12*r), (x, y, z+.12*r), edge,
                [(0, .63*r), (.62, .68*r), (1, .61*r)], 10)
        m.rod((x, y, z+.09*r), (x, y, z+.14*r), .56*r, ink, 10)
        for i in range(n):
            angle = i*tau/n
            reach = 1 if i%2 == 0 else .76
            if style == sylvan:
                reach = .75+.36*cos(angle)
            if style == swamp:
                reach = .81+.22*sin(angle*3)
            if style == inferno:
                reach = .81+.33*cos(angle)

            def point(u, v, d):
                return (x+r*(u*cos(angle)+v*sin(angle)),
                        y+r*stretch*(v*cos(angle)-u*sin(angle)), z+d*r)

            left, right = point(-.84/n, .36, .141), point(.84/n, .36, .141)
            tip, root = point(0, reach, .094), point(0, .12, .204)
            keel = point(0, .43, .30)
            m.face([root, right, keel], edge)
            m.face([root, keel, left], edge, .67)
            m.face([left, keel, tip], edge, .72)
            m.face([keel, right, tip], edge, 1.26)
            m.face([left, tip, right], ink)
    with finish("Glow"):
        m.rod((x, y, z+.13*r), (x, y, z+.28*r), .17*r, style.light, 7)


def _flambeau(style, x, z, base, scale):
    """Octagonal cut stone, a dark pierced basket and a faceted lantern."""
    def stem(a, b, profile, colour):
        m.strip((x, base+a*scale, z), (x, base+b*scale, z), colour,
                [(t, r*scale) for t, r in profile], 8)

    ink, edge, _, _ = _SEALS[style]
    stem(0, 1.6, [(0, .31), (.13, .31), (.24, .20), (.87, .146), (1, .27)], style.foot)
    with finish("Alloy"):
        stem(1.54, 1.88, [(0, .24), (.62, .38), (1, .374)], edge)
        stem(2.42, 3.04, [(0, .39), (.15, .41), (.69, .108), (1, .025)], ink)
        for i in range(6):
            a = i*tau/6
            u, v = x+.31*scale*sin(a), z+.31*scale*cos(a)
            m.rod((u, base+1.82*scale, v), (u, base+2.49*scale, v), .047*scale, edge, 5)
    with finish("Glow"):
        stem(1.85, 2.45, [(0, .22), (.4, .294), (1, .236)], style.light)


def _gate(style, level):
    x = .37 if style == sylvan else 2
    # The first ward has a timber canopy, then a stone parapet takes its place.
    # A cantilever anchored through the lintel carries the enamelled crest.
    if level == 1 and style != haven:
        y, z = 4.77, 7.96
    elif style == haven:
        y, z = ((3.91, 7.43), (4.72, 7.68), (7.68, 8.36))[level-1]
    elif style == stronghold:
        y, z = 4.48, 7.91
    elif style == sylvan:
        y, z = 4.28, 7.89
    elif style == swamp:
        y, z = 5.38, 7.95
    elif style == dungeon:
        y, z = 5.96, 7.62
    else:
        y, z = 4.47, 7.72
    m.beam((x, y, 6.93), (x, y, z), .256, style.foot)
    if style == haven and level == 3:
        # The space under the final slate pediment is open.
        m.box(x, 6.98, 7.71, .31, 1.19, .41, style.trim)
    _seal(style, x, y, z, .77 if level == 3 else .65)


def _guardroom(style, level):
    """Projecting defence over each guardroom, held up on diagonal braces."""
    x = .37 if style == sylvan else 2
    wood = style in (stronghold, sylvan, swamp)
    eave = 4.05 if wood or level == 1 else 5.97 if style == haven else 5.01
    _, rim, _, _ = _SEALS[style]
    for side in (-1, 1):
        cx = x+side*2.39
        with finish("Timber" if wood else "Weathered"):
            for j in (-1, 1):
                u = cx+j*.63
                m.beam((u, eave-1.11, 7.19), (u, eave-.07, 7.91), .17, style.foot)
                m.box(u, eave-.18, 7.43, .24, .23, 1.27, style.wall)
            for i in range(7):
                m.box(cx+(i-3)*.26, eave, 7.49, .249, .18, 1.21, pick((style.wall, style.trim)))
            if wood:
                for j in (-1, 1):
                    m.beam((cx, eave+1.12, 7.41), (cx+j*1.08, eave+.39, 7.41), .22, style.roof, 5.94)
                    m.beam((cx, eave+1.08, 8.05), (cx+j*1.13, eave+.31, 8.05), .139, rim)
            else:
                for j in (-1, 0, 1):
                    m.box(cx+j*.692, eave+.17, 7.84, .419, .552, .421, style.wall)
                    m.box(cx+j*.692, eave+.71, 7.84, .476, .126, .478, style.trim)
        if level == 1:
            for j in (-1, 1):
                u = cx+.56*j
                m.strip((u, 0, 7.64), (u, eave, 7.64), style.wall,
                        [(0, .233), (.19, .19), (.22, .14), (.85, .109), (.94, .18), (1, .197)], 7)
            _flambeau(style, cx, 7.71, 0, .91)
        else:
            _seal(style, cx, eave-2.45, 7.63, .49)
            m.beam((cx, eave-2.45, 7.22), (cx, eave-2.45, 7.63), .18, m.iron)


def _ceremonial_hall(style):
    """Furled brass shutters and pendant lights on the lower arcade."""
    if style == swamp:
        # Five lower archways. Only the two outer pairs admit a screen.
        for x in (-3.32, -1.66, 1.66, 3.32):
            for side in (-1, 1):
                u = x+.54*side
                m.box(u, .3, 2.38, .112, 2.37, .49, swamp.trim)
                for j in range(8):
                    m.beam((u, .33+.254*j, 2.17), (u-.31*side, .61+.254*j, 2.57), .091, m.oak)
            _seal(style, x, 2.59, 2.96, .37)
            m.box(x, 2.48, 2.65, .127, .64, .62, swamp.foot)
            m.box(x, .05, 2.49, 1.27, .33, .92, swamp.foot)
            _flambeau(style, x, 2.57, .33, .59)
    if style == stronghold:
        # Raised viewing porches flank the council stair. A rack of bossed
        # war shields hangs over the split logs, clear of the upper shutters.
        for side in (-1, 1):
            cx = side*3.23
            for j in range(10):
                m.box(cx+.29*(j-4.5), 1.49, 4.68, .279, .178, 1.38, pick((m.oak, m.timber)))
            for j in (-1, 1):
                u = cx+1.31*j
                m.rod((u, 0, 5.18), (u, 2.86, 5.18), .157, m.post)
                m.beam((u, .44, 4.02), (u, 1.53, 5.16), .24, m.bark)
                _flambeau(style, u, 5.18, 2.81, .59)
            for y in (1.84, 2.55):
                m.beam((cx-1.31, y, 5.22), (cx+1.31, y, 5.22), .18, m.post)
            for j in (-1, 0, 1):
                u = cx+.91*j
                m.rod((u, 2.29, 5.12), (u, 2.29, 5.47), .44, pick(("ab482e", m.oak)), 12)
                _seal(style, u, 2.29, 5.5, .47)


def _hall(style):
    # Avoid the existing pennants, engraved doors and the belfry skull.
    x, y, z, radius = {
        haven: (0, 3.61, 2.93, .69),
        academy: (0, 4.85, 3.71, .8),
        necropolis: (0, 5.88, 4.38, .96),
        inferno: (0, 8.61, 3.96, 1.12),
        dungeon: (0, 8.53, 3.41, 1.07),
        stronghold: (0, 5.58, 4.94, .97),
        sylvan: (-1.63, 5.29, 3.43, .81),
        swamp: (0, 3.96, 3.35, .89),
    }[style]
    m.beam((x, y, z-1.32), (x, y, z), .33, style.foot)
    _seal(style, x, y, z, radius)
    for s in (-1, 1):
        m.beam((x, y, z-.09), (x+s*1.51*radius, y-.55*radius, z-.29), .124, _SEALS[style][1])
        taper((x+s*1.51*radius, y-.55*radius, z-.29),
              (x+s*1.51*radius, y-1.29*radius, z-.29), .147, .017, _SEALS[style][1])
    if style in (stronghold, swamp):
        _ceremonial_hall(style)


def _shrine(style):
    # The high relic remains visible through the gaps between the votive
    # lights. The two front positions flank the approach to the altar.
    count = {sylvan: 8, swamp: 8, haven: 8, inferno: 4, necropolis: 4}.get(style, 2)
    for i in range(count):
        a = (i+.5)*tau/count if count > 2 else (-.68, .68)[i]
        if style == haven:
            a = i*tau/8
        x, z = 2.021*sin(a), 2.021*cos(a)
        scale = .94+.23*cos(2*a) if style == haven else .58+.25*abs(sin(a))
        if style == necropolis:
            x, z = 1.48*sin(a), 1.89*cos(a)
        _flambeau(style, x, z, .48 if style == stronghold else 0, scale)
    if style == haven:
        # A second, filigreed corona stitched to the golden disc, with the
        # crossing ribs set forward of its face to cast a scalloped shadow.
        for i in range(24):
            a, b = i*tau/24, (i+1)*tau/24

            def point(t, r, depth):
                return r*sin(t), 8.44+r*cos(t), depth

            u, v = point(a, 2.04, .056), point(b, 2.04, .056)
            top = point((a+b)*.5, 1.62, .27)
            for p in (u, v):
                m.beam(p, top, .083, "dbab51")
            with finish("Glow"):
                m.rod(top, point((a+b)*.5, 1.62, .381), .069, "fee091", 6)


def _at(a, radius, height):
    return radius*sin(a), height, radius*cos(a)


def _observatory():
    # Astronomer's catwalk under the armillary. Broad diagonal ribs carry
    # the rail out beyond the carved stone and leave the lancets open.
    for i in range(16):
        a, b = i*tau/16, (i+1)*tau/16
        if i%2 == 0:
            _flambeau(academy, 3.017*sin(a), 3.017*cos(a), 7.33, .53)
        m.beam(_at(a, 2.64, 3.96), _at(a, 3.57, 6.43), .174, academy.foot)
        with finish("Alloy"):
            for h in (6.28, 6.71):
                m.rod(_at(a, 3.57, h), _at(b, 3.57, h), .095, academy.trim, 6)
            m.rod(_at(a, 3.57, 6.23), _at(a, 3.57, 6.79), .172, m.brass)
            for j in range(4):
                t = a+(b-a)*j/4
                u = a+(b-a)*(j+1)/4
                m.beam(_at(t, 3.54, 6.29), _at(u, 3.54, 6.69), .103, m.brass)
                m.beam(_at(t, 3.54, 6.69), _at(u, 3.54, 6.29), .078, academy.trim)
                m.beam(_at(t, 3.55, 6.66), _at(t, 3.18, 6.66), .11, m.iron, 2.72)
    _seal(academy, 0, 5.38, 2.93, .77)
    m.box(0, 5.19, 2.73, .37, .42, .61, academy.foot)


def _spring():
    # Claw settings brace the central crystal, with a different height for
    # each opposing pair, following the fractures rising out of the rock.
    for i in range(8):
        a, b = (i+.5)*tau/8, (i+1.5)*tau/8
        h = (6.49, 8.21, 10.77, 7.69)[i%4]
        outer = _at(a, 2.93, 3.63)
        tip = _at(a, 1.94, h)
        with finish("Alloy"):
            m.strip(_at(a, 2.59, .04), outer, dungeon.foot,
                    [(0, .36), (.22, .39), (.84, .19), (1, .32)], 7)
            m.strip(outer, tip, dungeon.trim, [(0, .32), (.75, .23), (1, .026)], 7)
            for y in (3.04, 3.48):
                m.rod(_at(a, 2.95, y), _at(b, 2.95, y), .098, m.iron, 6)
            for side in (-1, 1):
                elbow = _at(a+.237*side, 2.81, 4.74)
                m.rod(outer, elbow, .134, m.iron, 6)
                taper(elbow, tip, .148, .023, dungeon.trim)
            for j in range(4):
                t = a+(b-a)*(j+.5)/4
                m.strip(_at(t, 2.784, 2.83), _at(t, 2.784, 3.71), dungeon.trim,
                        [(0, .061), (.51, .227), (1, .028)], 6)
        with finish("Glow"):
            m.strip(_at(a, 3.014, 3.11), _at(a, 3.014, 4.07),
                    "d994ff", [(0, .039), (.57, .197), (1, .034)], 6)


def _altar():
    # Ember channels between the vents and the upper crown. Each horn
    # comes from the lower terrace and curls back towards the furnace.
    for i in range(1, 12):
        a = i*tau/12
        elbow = _at(a, 4.41, 5.77)
        knee = _at(a, 5.16, 2.63)
        tip = _at(a, 2.73, 7.08+1.47*abs(sin(a)))
        for start, end, size in ((_at(a, 5.29, .17), knee, .391),
                                 (knee, elbow, .318), (elbow, tip, .263)):
            m.strip(start, end, inferno.foot,
                    [(0, size), (.62, size*.79), (1, .028 if end == tip else size*.92)], 7)
            with finish("Glow"):
                dx, dz = .81*size*sin(a), .81*size*cos(a)
                m.rod((start[0]+dx, start[1], start[2]+dz),
                      (end[0]+dx*.58, end[1], end[2]+dz*.58), .057, "d54d18", 5)
        for x, y, z in (knee, elbow):
            with finish("Alloy"):
                m.strip((x, y-.21, z), (x, y+.21, z), "ae6945",
                        [(0, .372), (.5, .427), (1, .369)], 8)


def _grove():
    # A growing gallery around the trunk, under the paired pennants.
    for i in range(16):
        a, b = i*tau/16, (i+1)*tau/16
        p = _at(a, 3.75, 4.66)
        m.beam(_at(a, 1.31, 2.23), p, .26, m.bark)
        m.beam(_at(a, 1.62, 4.78), _at(a, 3.77, 4.78), .23, m.post)
        for j in range(4):
            r = 2.41+j*.379
            m.beam(_at(a, r, 4.92), _at(b, r, 4.92), .147, pick((m.oak, m.timber)), 2.65)
        m.rod(p, _at(a, 3.75, 6.07), .139, m.post, 6)
        m.rod(_at(a, 3.75, 5.94), _at(b, 3.75, 5.94), .13, m.bark, 6)
        for t in (a, b):
            m.beam(_at(t, 3.75, 5.88), _at((a+b)*.5, 3.7, 5.12), .124, sylvan.trim)
        if i%4 == 0:
            _flambeau(sylvan, p[0], p[2], 5.98, .62)


def _ring():
    # Warrior trophies follow the palisade, stopping before the approach.
    # The first ranks of seats behind them are still open to the arena.
    for i in range(-10, 11):
        if abs(i) < 3:
            continue
        a = i*tau/48
        x, y, z = _at(a, 5.27, .79)
        z -= .25
        m.rod((x, y, z-.29), (x, y, z+.073), .451, m.post, 10)
        _seal(stronghold, x, y, z+.08, .441)
        for side in (-1, 1):
            u, v = x+.41*side, z-.41
            m.rod((x-.32*side, .12, z-.47), (u, 2.07, v), .07, m.oak, 6)
            with finish("Alloy"):
                m.strip((u, 2.01, v), (u+.23*side, 2.67, v), bone,
                        [(0, .061), (.39, .142), (1, .014)], 5)
    for j in range(14, 24, 2):
        a, b = j*tau/48, (j+2)*tau/48
        x, _, z = _at(a, 5.15, 0)
        _flambeau(stronghold, x, z-.25, .143, .99)
        for h in (1.87, 2.32):
            m.beam(_at(a, 5.22, h), _at(b, 5.22, h), .165, m.post)


# Profile heights and radii at successive changes of slope. The last ring
# carries a finial, or leaves the throat of a furnace open.
_CROWNS = {
    haven: ((0,1), (.11,.82), (.64,.38), (1,.039)),
    academy: ((0,1), (.11,.84), (.35,.94), (.58,.79), (.74,.52), (1,.06)),
    necropolis: ((0,1), (.17,.79), (.76,.77), (.84,.86), (1,.86)),
    dungeon: ((0,1), (.14,.68), (.51,.34), (1,.031)),
    stronghold: ((0,1), (.17,.78), (.84,.36), (1,.12)),
    sylvan: ((0,1), (.17,.59), (.58,.35), (.76,.263), (1,.026)),
    swamp: ((0,1), (.36,.76), (.76,.31), (1,.086)),
    inferno: ((0,1), (.23,.61), (.77,.55), (.93,.83), (1,.91)),
}


def _turret(style, x, z, bottom, deck, roof, cap, radius, sides=8):
    """Splayed lower pier, open lantern and standing seams over shaped tiles."""
    _, rim, _, _ = _SEALS[style]
    timber = style in (stronghold, sylvan, swamp)
    metal = style in (inferno, academy, dungeon)
    pitch = tau/sides

    def point(a, r, h):
        return x+r*radius*sin(a), h, z+r*radius*cos(a)

    def tier(low, high, profile, tint):
        m.strip((x, low, z), (x, high, z), tint,
                [(v, r*radius) for v, r in profile], sides*2)

    tier(bottom, deck, ((0,.903),(.14,.844),(.18,.689),(.76,.617),(.91,.853),(1,.872)), style.wall)
    tier(deck, roof, ((0,.62), (1,.593)), "2c2321" if timber else "262435")
    tier(deck-.19, deck+.12, ((0,.819),(.23,.924),(.63,.93),(1,.79)), style.trim)
    tier(roof-.13, roof+.02, ((0,.78),(.48,.89),(1,.961)), style.foot)

    for i in range(sides):
        a, b = pitch*i, pitch*(i+1)
        mid = a+pitch*.5
        foot = bottom+.21*(deck-bottom)
        head = deck-.21*(deck-bottom)
        m.strip(point(a,.894,bottom), point(a,.741,deck), style.foot,
                [(0,.179),(.23,.125),(.78,.093),(.93,.169),(1,.176)], 6)
        for t in (.26, .69):
            y = bottom+t*(deck-bottom)
            m.rod(point(a,.894-.153*t,y), point(a,.894-.153*t,y+.117),
                  .157, m.brass if timber else style.trim, 6)
        m.beam(point(a,.78,head), point(a,.931,deck), .176, style.foot)
        if timber:
            for t, u in ((a,b), (b,a)):
                m.beam(point(t,.846,foot), point(u,.811,head), .112, m.timber)
        else:
            m.beam(point(mid,.684,foot), point(mid,.636,head), .113, "302932")
            for t in (a, b):
                m.beam(point(t,.807,head), point(mid,.797,head+.31), .112, style.trim)

        # The projecting hood casts a dark rim over each lit recess.
        m.strip(point(a,.763,deck), point(a,.764,roof), m.post if timber else style.wall,
                [(0,.121),(.13,.129),(.19,.084),(.81,.076),(.89,.128),(1,.136)], 7)
        for y in (deck+.14, roof-.23):
            m.rod(point(a,.761,y), point(a,.761,y+.143), .147, rim, 6)
        sill, spring = deck+.24, deck+.64*(roof-deck)
        peak = roof-.24
        with finish("Glow"):
            m.face([point(t,.683,h) for t,h in (
                (a+.24*pitch,sill), (b-.24*pitch,sill),
                (b-.24*pitch,spring), (mid,peak), (a+.24*pitch,spring))], style.light)
        for t in (a, b):
            m.rod(point(t,.776,spring), point(mid,.787,peak), .079, style.trim, 6)
            m.beam(point(t,.771,deck+.17), point(mid,.79,spring-.19), .071, style.foot)
        m.beam(point(a,.764,sill), point(b,.764,sill), .092, style.trim)
        m.beam(point(mid,.709,sill), point(mid,.709,peak), .062, style.foot)
        if style in (necropolis, inferno) and i%2 == 0:
            taper(point(a,.74,cap-.28), point(a,.89,cap+.52), .186, .018, style.trim, 6)

    profile = _CROWNS[style]
    with finish("Alloy" if metal else "Timber" if timber else "Weathered"):
        for (lo,r), (hi,s) in zip(profile,profile[1:]):
            low, high = roof+lo*(cap-roof), roof+hi*(cap-roof)
            steps = max(1, round((high-low)/.427))
            for j in range(steps):
                y = low+j*(high-low)/steps
                u, v = r+(s-r)*j/steps, r+(s-r)*(j+1)/steps
                tier(y, y+(high-low)/steps, ((0,u+.037),(.12,u+.021),(1,v)), style.roof)
            for i in range(sides):
                a = pitch*i
                m.rod(point(a,r+.026,low), point(a,s+.022,high), .057,
                      rim if metal else style.foot, 5)
    if style == inferno:
        with finish("Glow"):
            tier(cap,cap+.041,((0,.628),(1,.628)),style.light)
    elif style != necropolis:
        with finish("Alloy"):
            tier(cap-.14,cap+.39,((0,.089),(.43,.149),(.66,.121),(1,.014)),rim)


def _gatehouse(style, level):
    # Both turrets stand on the masonry of the guardrooms. The highest
    # pair frame the middle pediment without obscuring it.
    centre = .37 if style == sylvan else 2
    for side in (-1, 1):
        wood = style in (stronghold, sylvan, swamp)
        start = 3.14 if wood else 4.12 if style == haven else 3.74
        deck = start+.89+.66*level
        if style in (sylvan, dungeon, inferno):
            deck += .54 if side == 1 else -.063
        top = deck+1.67+.12*level
        rise = {dungeon:3.74, sylvan:2.41, stronghold:1.04, swamp:1.63,
                haven:2.69, academy:1.69, inferno:1.91, necropolis:1.31}[style]
        _turret(style, centre+side*2.39, 6.94, start, deck, top, top+rise,
                .97+.044*level, 8)
    # The crest is supported by a lintel between the corner posts.
    for y in (3.77, 4.07):
        m.beam((centre-2.37,y,7.14), (centre+2.37,y,7.14), .33, style.foot)
    m.box(centre,3.8,7.11,.36,1.04,.43,style.wall)


def _hoarding(style, level):
    # Projecting wall walks, alternating open and covered firing bays.
    # The first ward leaves a break opposite the great corner tower.
    wood = style in (stronghold, sylvan, swamp)
    floor = 3.26 if wood else 4.81 if style == haven else 3.86
    for s in (-1, 1):
        x = s*(10 if style == haven else 10.3)
        count = level+3
        for i in range(count):
            z = (i-.5*(count-1))*1.54
            roof = floor+1.76
            with finish("Timber" if wood else "Weathered"):
                for j in range(5):
                    m.box(x+.499*s, floor, z+.303*(j-2), 1.33, .164, .293,
                          pick((m.post,m.timber)) if wood else style.wall)
                for t in (-1,1):
                    end = z+.67*t
                    m.beam((x+.38*s,floor-1.3,end),(x+1.06*s,floor,end), .177, style.foot)
                    m.strip((x+1.063*s,floor,end),(x+1.063*s,roof,end),style.wall,
                            [(0,.117),(.21,.105),(.76,.082),(.89,.126),(1,.143)],6)
                    m.beam((x+1.063*s,floor+.29,end),(x+1.063*s,floor+.82,z),.107,style.trim)
                    m.beam((x+1.063*s,roof-.55,end),(x+1.063*s,roof,z),.127,style.wall)
                m.box(x+1.042*s, floor+.17, z, .184,.47,1.36,style.foot)
                m.box(x+1.06*s, floor+.63, z, .25,.18,1.46,style.trim)
                for j in (-1, 0, 1):
                    m.box(x+1.18*s,floor+.22,z+j*.39,.117,.37,.229,style.wall)
                for t in (-1,1):
                    m.beam((x+.46*s,roof+.77,z),(x+(.46+.827*t)*s,roof,z),.157,style.roof,9.73)
                    for q in (-.728,.728):
                        m.beam((x+.46*s,roof+.77,z+q),(x+(.46+.827*t)*s,roof,z+q),.152,style.trim)
                m.rod((x+.46*s,roof+.77,z-.775),(x+.46*s,roof+.77,z+.775),.134,style.foot,6)
            if i%2 == 0:
                _flambeau(style,x+1.127*s,z,floor+.785,.342)


def _oriels(style):
    # Corner turrets on the founding hall, kept clear of the main staircase.
    centre, width, z, deck, roof, cap, radius = {
        haven: (0, 2.49, 2.34, 7.01, 9.18, 12.41, 1.11),
        academy: (0, 3.07, 3.08, 8.44, 10.81, 13.11, 1.014),
        necropolis: (0, 2.69, 4.87, 6.17, 8.57, 10.34, 1.14),
        inferno: (0, 4.44, 3.16, 5.94, 8.54, 10.41, 1.24),
        dungeon: (0, 2.97, 2.59, 7.46, 9.33, 13.69, 1.129),
        stronghold: (0, 4.716, 3.81, 4.81, 6.91, 8.33, 1.17),
        sylvan: (-1.63, 3.16, 2.58, 6.09, 8.13, 11.59, 1.066),
        swamp: (0, 3.45, 2.47, 4.03, 6.03, 7.61, 1.088),
    }[style]
    for side in (-1, 1):
        x = centre+side*width
        # Stand the marsh oriels above the arcade, leaving the screens open.
        _turret(style, x, z, 3.73 if style == swamp else 0,
                4.65 if style == swamp else deck, roof, cap, radius, 10)
    if style in (stronghold, swamp):
        # A hide or reed canopy shades the porch. Curved staves push up
        # through overlapping panels and carry the scalloped lower fringe.
        y = 6.14 if style == stronghold else 4.47
        front = 5.61 if style == stronghold else 3.48
        width = 3.91 if style == stronghold else 3.09
        for i in range(-8,9):
            u = width*i/8
            h = y+.76*(1-(i/8)**2)
            m.beam((u,h,front-1.67), (u,h-.66,front), .097, m.bark)
            if i == 8:
                continue
            a, b = u+.012, u+width/8-.012
            slope = .76*(2*i+1)/64
            tint = pick((style.roof,style.wall,"906245"))
            for j in range(3):
                def point(v, t, offset):
                    return v,h-.22*t-offset-.061*(j%2),front-1.67+t*.557
                p = [point(a,j,0),point(a,j+1,0),point(b,j+1,slope),point(b,j,slope)]
                m.face(p,tint)
                m.face(p[::-1],style.foot)
                m.rod(p[1],p[2],.062,m.post,5)
            with finish("Alloy"):
                x = (a+b)/2
                end = h-1.08-.14*(i%2)
                m.strip((x,h-.64,front),(x,end,front),_SEALS[style][1],
                        [(0,.061),(.44,.114),(.64,.093),(1,.024)],6)
                m.rod((x,end+.27,front),(x,end+.27,front+.129),.092,style.foot,6)
        for s in (-1,1):
            x = width*s
            m.strip((x,0,front), (x,y-.62,front),m.post,
                    [(0,.179),(.23,.144),(.78,.117),(.88,.156),(1,.147)],7)
            _flambeau(style,x,front,y-.67,.54)


def _arcade(style, x, z, radius, bottom, top, count, first, last):
    """Separate bays can wrap around a tower or leave a sanctuary open."""
    _, rim, _, _ = _SEALS[style]
    timber = style in (stronghold, sylvan, swamp)
    sharp = style in (necropolis, dungeon, inferno)
    wide = min(1.09, radius*tau/count)
    pitch = tau/count
    # The stone and iron orders carry a springing arch. Wood is joined
    # with a fork-brace and overlapping lengths of bark.
    def at(a, h, out=0):
        r = radius+out*wide
        return x+r*sin(a), bottom+(top-bottom)*h, z+r*cos(a)

    def column(a, h, end, profile, tint):
        m.strip(at(a,h), at(a,end), tint,
                [(v,r*wide) for v,r in profile], 7)

    for i in range(first,last+1):
        a, b = i*pitch, (i+1)*pitch
        mid = a+.5*pitch
        with finish("Timber" if timber else "Weathered"):
            column(a,0,.81,((0,.176),(.13,.161),(.17,.115),(.71,.093),(.86,.114),
                             (.94,.179),(1,.19)), m.post if timber else style.wall)
            for s in (-1,1):
                m.rod(at(a+s*pitch*.105,.1,.047),at(a+s*pitch*.093,.72,.047),
                      .047*wide, style.foot, 6)
            column(a,.76,1,((0,.167),(.61,.143),(.82,.202),(1,.211)),style.trim)
        if sharp:
            taper(at(a,.96),at(a,1.21,.061),.161*wide,.009,style.foot,6)
        elif timber:
            for t in (a-.1*pitch,a+.1*pitch):
                taper(at(a,.91),at(t,1.08,.109),.091*wide,.024,bone)
        else:
            column(a,.98,1.111,((0,.138),(.51,.17),(1,.03)),style.roof)
        with finish("Alloy"):
            for h in (.09,.68,.89):
                column(a,h,h+.044,((0,.161),(.57,.192),(1,.173)),rim)
            m.rod(at(a,.794,.1),at(a,.794,.232),.136*wide,style.foot,8)
        with finish("Glow"):
            m.rod(at(a,.794,.227),at(a,.794,.256),.082*wide,style.light,7)
        if i == last:
            break
        for t, u in ((a,mid-.252*pitch),(b,mid+.252*pitch)):
            p, q = at(t,.59), at(u,.79 if sharp else .849)
            m.rod(p, q, .079*wide, style.trim,6)
            m.rod(q, at(mid,.94), .096*wide, style.wall,6)
            m.beam(at(t,.14),at(mid,.33),.079*wide,style.foot)
            if timber:
                m.beam(at(t,.29),at(mid,.14),.069*wide,m.timber)
        for h, thickness in ((.13,.098),(.94,.117)):
            m.rod(at(a,h),at(b,h),thickness*wide,style.foot,7)
        m.beam(at(a,.984),at(b,.984),.138*wide,style.wall,2.38)
        with finish("Alloy"):
            column(mid,.727,.958,((0,.024),(.46,.101),(.84,.087),(1,.116)),rim)


def _forecourt(style):
    # Strengthen the existing corner towers, respecting lost walls and the
    # asymmetric footprint. Leave the field of fire of each upper turret clear.
    left, right = {
        haven: ((-10,7,2.27,5.92), (10,7,1.58,6.11)),
        academy: ((-9.83,6.19,2.43,5.24), (10.3,6.87,1.76,4.91)),
        necropolis: ((-9.75,5.91,2.19,6.19), (10.3,5.84,1.81,4.61)),
        dungeon: ((-6.89,6.61,1.31,7.29), (10.3,5.21,1.51,8.32)),
        inferno: ((-10.3,6.48,1.48,8.69), (10.13,6.42,1.66,6.43)),
        stronghold: ((-9.16,6.28,2.31,4.18), (10.3,7,1.397,6.46)),
        sylvan: ((-10.3,6.26,1.86,4.16), (10.31,7,1.381,5.37)),
        swamp: ((-10.3,6.76,1.203,5.36), (10.3,6.41,1.503,8.74)),
    }[style]
    for x,z,r,h in (left,right):
        _arcade(style,x,z,r,0,h,18 if r > 1.7 else 14,-3,3)


def _cloister(style):
    # Light from the reliquary is visible through a horseshoe of columns.
    # The entry faces the road, clear of the throne and its stairs.
    r, base, height, start = {
        haven: (2.31,.153,4.39,3),
        academy: (2.19,.281,3.98,3),
        necropolis: (2.32,.196,3.61,4),
        dungeon: (2.331,.067,3.86,3),
        inferno: (2.43,.471,3.76,3),
        stronghold: (2.19,.412,4.49,3),
        sylvan: (2.22,0,3.12,3),
        swamp: (2.23,0,4.11,3),
    }[style]
    _arcade(style,0,0,r,base,height,16,start,16-start)
    if style == haven:
        # The rays are borne on two open, welded fans. Each blade rises
        # from a second spoke on the foot to the rim of the golden disc.
        with finish("Alloy"):
            for side in (-1,1):
                for j in range(9):
                    a = .24+j*.146
                    p = (.78*side, 2.89, .93)
                    q = ((1.24+.111*j)*side, 4.41+.214*j, .82-.067*j)
                    t = (side*2.04*sin(a),8.44-2.04*cos(a),0)
                    for u,v in ((p,q),(q,t)):
                        m.strip(u,v,pick(("b78a45","e1b959","dfb068")),
                                [(0,.097),(.67,.073),(.84,.095),(1,.056)],6)
                    m.rod(q,(q[0],q[1],q[2]+.16),.122,haven.trim,8)
    elif style == necropolis:
        # Blackened hanging lancets fall from the back of the throne.
        for i in range(4,13):
            a = i*tau/16
            p = _at(a,2.32,3.42)
            q = _at(a,2.31,4.31-.84*cos(a))
            m.strip(p,q,style.foot,[(0,.172),(.67,.116),(.79,.179),(1,.015)],7)
            taper(q,(p[0]*.43,5.1,p[2]*.43),.134,.028,style.trim,6)
            if i < 12:
                # Set each lamp in the opening, seated on the low iron rail.
                b = a+tau/32
                _flambeau(style,2.273*sin(b),2.273*cos(b),.63,.67)


def _monument(style):
    if style == necropolis:
        # Split the upper gallery at the front for the illuminated obelisk.
        _arcade(style,0,0,1.49,5.88,11.31,12,1,11)
        _arcade(style,0,0,1.02,11.23,14.46,8,2,6)
    elif style == stronghold:
        _arcade(style,0,-.25,5.29,.108,2.74,28,6,20)
    elif style == dungeon:
        _arcade(style,0,0,2.67,3.13,6.54,16,1,15)
        for j in range(8):
            a = j*tau/8
            p = _at(a,2.67,6.43)
            tip = _at(a,1.32,10.47+1.86*cos(3*a))
            for s in (-1,1):
                elbow = _at(a+.237*s,2.52,7.33)
                m.strip(p,elbow,style.trim,[(0,.106),(.61,.163),(1,.117)],6)
                m.strip(elbow,tip,style.foot,[(0,.117),(.41,.084),(1,.039)],6)
            with finish("Glow"):
                m.strip(p,_at(a,2.63,7.93),"d192ff",[(0,.089),(.48,.197),(1,.018)],6)
    elif style == inferno:
        _arcade(style,0,0,4.46,2.39,4.84,18,2,16)
    elif style == academy:
        _arcade(style,0,0,3.23,.56,6.23,16,1,15)
    elif style == sylvan:
        _arcade(style,0,0,3.41,4.78,8.56,16,2,14)


def draw(town, plot, level, room):
    style = STYLES[town]
    start = len(m.faces)
    if plot == "fort":
        _gate(style, level)
        if level < 3:
            _guardroom(style, level)
    elif plot == "grail":
        _shrine(style)
    elif plot == "town-hall" and level == 1:
        _hall(style)
    elif plot == "observatory":
        _observatory()
    elif plot == "mana-spring":
        _spring()
    elif plot == "altar-of-brimstone":
        _altar()
    elif plot == "elder-grove":
        _grove()
    elif plot == "proving-ring":
        _ring()
    elif plot == "necromancy-amplifier":
        m.beam((0, 11.27, .81), (0, 11.27, 1.54), .293, m.iron)
        _seal(style, 0, 11.27, 1.55, 1.06)
    if plot == "fort":
        _gatehouse(style, level)
        _hoarding(style, level)
        _forecourt(style)
    elif plot == "town-hall" and level == 1:
        _oriels(style)
    elif plot == "grail":
        _cloister(style)
    else:
        _monument(style)
    if sum(len(face)-2 for face, _, _ in m.faces[start:]) > room:
        raise ValueError(f"{town}/{plot} {level} exceeds remaining {room} triangles")
