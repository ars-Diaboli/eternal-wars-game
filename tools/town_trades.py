"""Town-screen trades. Marker origin at grade, entrances on +Z.

2560×1440 hero shot, planned width × height × depth in metres and approximate pixels
    Tavern       7.4 × 7 × 5.9     296 × 300   Brotherhood adds a gallery
    Marketplace  7.5 × 5 × 5.6     344 × 229   silo rises at the back
    Blacksmith   6 × 7 × 5         197 × 252   taller flues at Inferno
    Caravan      6.3 × 4.8 × 5.5   243 × 236   leave room for growth-1
Haven's market includes the existing ~17 × 11 × 13 harbour envelope.
Aim for 8–10k triangles each, hard cap 20k in the 160 px and up band.
"""
from math import cos, sin, tau

from site_architecture import (STYLES, academy, bone, canopy, drum, dungeon, haven, horn,
                               inferno, lancet, lantern, necropolis, shadow, stronghold,
                               swamp, sylvan, taper)
from site_art import finish, m, pick, rand
from site_groves import limb, spray, yew
from site_town_stronghold import stronghold_skin
from town_dungeon import _needle
from town_haven import pennant, portal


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


def _roof(style, x, z, w, d, y, rise, thatch=False):
    """Offset courses, raised eaves, a dark soffit and distinct ridge ornaments."""
    if style == stronghold and d > 2.5:
        # A pair of overlapping smoke tents, stretched on crossed spars.
        for s in (-1, 1):
            u = x+w*.223*s
            radius = min(w*.34, d*.62)
            stronghold_skin(u, z, y, radius, rise, style.roof, 16)
            for dx in (-.77, .77):
                m.rod((u+dx, y, z), (u-dx*.28, y+rise+.26, z), .089, m.bark, 6)
        m.box(x, y-.08, z, w*.954, .141, d*.91, m.post)
        return
    bow = .35 if style == sylvan else .17 if style in (swamp, stronghold) else 0
    rows = 7 if d > 3 else 4
    tile = "b48a51" if thatch else style.roof
    if style == stronghold:
        tile = "b78453"
    for s in (-1, 1):
        def pitch(u, t, lift=0):
            curve = bow*(2*u/w)**4
            return x+u, y+rise*(1-t)+curve+lift, z+s*d/2*t

        m.face([pitch(-w/2, 0), pitch(w/2, 0), pitch(w/2, 1), pitch(-w/2, 1)][::s], m.char)
        for j in range(rows):
            a, b = j/rows, (j+1)/rows
            u = -w/2
            while u < w/2-.001:
                v = min(w/2, u+rand(.18, .32) if thatch else u+rand(.36, .55))
                if w/2-v < .1:
                    v = w/2
                lift = rand(.082, .156) if thatch else rand(.046, .078)
                p, q = pitch(u, b, lift), pitch(v, b, lift)
                colour = "deeafa" if style == academy and j < 3 else tile
                m.face([pitch(u, a), p, q, pitch(v, a)][::s], colour, rand(.78, 1.18))
                m.face([p, pitch(u, b, -.044), pitch(v, b, -.044), q][::s], colour, .63)
                u = v
        for j in range(8):
            a, b = (j/8-.5)*w, ((j+1)/8-.5)*w
            m.beam(pitch(a, 1, -.036), pitch(b, 1, -.036), .146, style.foot)
            if s > 0:
                m.beam(pitch(a, 0, .067), pitch(b, 0, .067), .174, style.trim)
        for side in (-1, 1):
            u = side*w/2
            m.beam(pitch(u, 1), pitch(u, 0), .162, style.foot)
        # Close the two gables. The second slope reverses the local Z axis.
        a, b, c = pitch(s*w/2, 0), pitch(s*w/2, -1), pitch(s*w/2, 1)
        m.face([a, c, b], style.foot)
        end = x+s*w/2
        if style in (swamp, stronghold, inferno):
            horn(end, y+rise+bow, z, s, .73, bone if style != inferno else style.trim)
        elif style in (dungeon, necropolis):
            taper((end, y+rise, z), (end, y+rise+1.16, z), .18, .011, style.trim)
        if style in (sylvan, swamp):
            for i in range(16):
                u = w*rand(-.49, .49)
                spray(pitch(u, 1, .07), s*tau/4, rand(.18, .33), -rand(.29, 1.15), yew)
            if style == sylvan:
                # Roots wind up the two posts and reach past the gable.
                u = end-s*.41
                limb([(u, .04, z+.12, .29), (u+s*.29, y*.51, z, .24),
                      (u-.17*s, y, z+.11, .26), (end, y+rise, z, .16),
                      (end+s*.35, y+rise+.94, z, .035)], m.bark)
        elif style == dungeon:
            for i in range(4):
                u = x+.315*w*s
                v = z+d*(i-1.5)*.24
                _needle(u, v, y+.13, rise+.65-.5*abs(i-1.5), .298)
        elif style == necropolis:
            for dz in (-.36, .36):
                u, v = end-.43*s, z+dz*d
                m.box(u, .12, v, .54, y+.59, .54, style.foot)
                m.box(u, y+.41, v, .62, .136, .62, style.trim)
                taper((u, y+.63, v), (u, y+1.92, v), .441, .009, style.roof, 4)
        elif style == haven:
            m.beam((end, y, z), (end, y+rise, z), .135, m.post)
            for t in (-1, 1):
                m.beam((end, y, z), (end, y+rise*.49, z+d*.248*t), .131, m.timber)
    if style == academy:
        drum(x, z, y+rise-.48, .77, .62, style.wall)
        canopy(style, x, z, y+rise+.29, .75, .68)
    elif style == inferno:
        for dx in (-.81, .81):
            canopy(style, x+dx, z, y+rise-.25, .48, .74)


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


def _tavern(style, brotherhood):
    _floor(style, 0, 0, 7.42, 5.8)
    height = 4.92 if brotherhood else 3.13
    m.box(0, .23, -.55, 6.07, height-.23, 3.39, style.wall)
    for s in (-1, 1):
        for i in range(6):
            x = s*(.96+i*.393)
            for y in (.28, .56):
                m.box(x, y, 1.15, .37, .255, .234, pick((style.foot, style.wall)))
        for i in range(4):
            z = -1.92+.84*i
            lancet(s*3.04, 1.02, z, .58, 1.32, style.light, s*tau/4)
        _shutters(style, 1.84*s, 1, 1.147)
        _column(style, 2.98*s, 1.19, height)
        for x in (1.11, 2.82):
            _column(style, x*s, 2.36, 2.86)
        lantern(.99*s, 1.73, 1.41, .166, style.light)
        m.box(.99*s, 1.68, 1.34, .27, .091, .26, m.iron)
        for j in range(2):
            m.barrel(s*(1.58+.59*j), 1.85, .282, .29)
        if style == haven:
            for i in range(5):
                z = i*.83-2.22
                m.box(3.05*s, .29, z, .127, height-.29, .146, m.post)
                if brotherhood and i < 4:
                    m.beam((3.05*s, 2.87, z), (3.05*s, height, z+.83), .153, m.bark)
        if style == swamp:
            stronghold_skin(2.26*s, -.64, height-.15, 1.56, 1.62, style.roof, 12)
    portal(0, 1.174, 1.29, (style.wall, style.trim))
    for y in (.81, 2.81):
        m.box(0, y, -.54, 6.29, .15, 3.61, style.foot)
    m.box(0, 2.78, 1.83, 6.77, .18, 1.58, m.post)
    _sign(style, 3.48, 2.91, 2.37)
    if brotherhood:
        # A long upper common room with four shields for the four guests.
        for i in range(-2, 3):
            _shutters(style, i*1.14, 3.225, 1.148)
        for i in range(19):
            m.box((i-9)*.35, 2.94, 2.53, .097, .94, .102, m.post)
        m.box(0, 3.81, 2.53, 6.61, .102, .172, style.trim)
        for x in (-2.34, -.79, .79, 2.34):
            m.rod((x, 3.38, 2.56), (x, 3.38, 2.68), .517, style.trim, 12)
            m.rod((x, 3.38, 2.68), (x, 3.38, 2.73), .446, _cloth[style], 12)
            m.rod((x, 3.38, 2.73), (x, 3.38, 2.814), .165, m.brass, 8)
        pennant(-1.73, height+1.89, -.54, 1.49, _cloth[style])
    else:
        _roof(style, 0, 1.93, 5.97, 1.64, 2.83, .56, style == haven)
    _roof(style, 0, -.54, 6.79, 4.52, height, 1.97, style == haven)
    _chimney(style, 2.25, -.87, height+2.67, .39)


def _silo(style, x, z, r, h):
    drum(x, z, 0, h, .97*r, style.foot, 14)
    for i in range(14):
        a = i*tau/14
        u, v = x+r*sin(a), z+r*cos(a)
        drum(u, v, .3, h-.38, r*.207, m.timber if i%2 else m.post, 6)
        if i%2 == 0:
            lancet(x+1.21*r*sin(a), h-1.31, z+1.21*r*cos(a), .28, .86, style.light, a)
    for y in (.32, 1.29, h-1.44, h-.31):
        drum(x, z, y, .16, 1.25*r, m.iron, 14)
    canopy(style, x, z, h, 1.42*r, 1.83*r)
    for side in (-1, 1):
        m.box(x+side*.315, .34, z+1.28*r, .077, h-.41, .1, m.oak)
    for i in range(1, int(h/.43)):
        m.box(x, i*.43, z+1.293*r, .68, .067, .099, m.timber)


def _stall(style, x, z, dye):
    for s in (-1, 1):
        _column(style, x+1.19*s, z+.91, 2.58)
        m.box(x+1.19*s, .21, z-.97, .119, 3.15, .15, m.post)
    m.box(x, .3, z+.48, 2.33, .77, .73, m.char)
    for i in range(11):
        m.box(x+(i-5)*.199, .3, z+.86, .184, .72, .071, pick((m.post, m.timber)))
    m.box(x, 1.04, z+.48, 2.41, .086, .91, m.plank)
    for j, tint in enumerate((style.trim, "b15735", "999344")):
        u = x+(j-1)*.706
        m.box(u, 1.124, z+.48, .63, .108, .676, m.post)
        for i in range(9):
            m.stone(u+(i%3-1)*.188, 1.2, z+.48+(i//3-1)*.19, .114, rand(.19, .32), tint, n=5)

    def cloth(i, t):
        return x+(i-4)*.36, 3.39-.79*t-.207*sin(t*tau/2), z-1.13+2.44*t
    for i in range(8):
        tint = bone if i%2 else dye
        for j in range(6):
            a, b = j/6, (j+1)/6
            p, q = cloth(i, b), cloth(i+1, b)
            m.face([cloth(i, a), p, q, cloth(i+1, a)], tint)
            m.face([cloth(i+1, a), q, p, cloth(i, a)], tint, .67)
        m.face([p, (p[0], 2.34, p[2]), (p[0]+.18, 2.23, p[2]+.05),
                (q[0], 2.34, q[2]), q], tint, .9)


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
    m.box(x, .26, z-.47, 4.62, 3.16, 2.31, style.wall)
    for i in range(5):
        lancet(x+(i-2)*.885, 1.72, z+.695, .576, 1.42, style.light)
    for s in (-1, 1):
        _column(style, x+s*2.35, z+.74, 3.32)
    _roof(style, x, z-.47, 5.21, 2.84, 3.35, 1.51)
    for s in (-1, 1):
        _stall(style, x+s*1.551, z+1.97, _cloth[style] if s<0 else style.roof)
    if quay:
        _harbour()
    if upgraded:
        if quay:
            _silo(style, -3.51, -3.52, 1.255, 7.88)
        else:
            _silo(style, -2.52, -1.32, .907, 5.71)
    else:
        for i in range(3):
            m.barrel(x-3.39, z-.99+i*.94, .444, .293)


def _smith(style):
    _floor(style, .08, 0, 5.86, 5.12)
    m.box(0, .24, -1.31, 5.27, 3.01, 1.63, style.wall)
    _roof(style, 0, -.77, 5.73, 3.38, 3.2, 1.67)
    for s in (-1, 1):
        _column(style, s*2.42, .76, 3.22)
        for i in range(7):
            for j in range(3):
                m.box(s*2.589, .28+.412*i, -1.857+.586*j, rand(.19, .32), .391, .56,
                      pick((style.wall, style.foot, style.wall)))
        # Braced gable truss and a blackened iron fireback.
        m.beam((s*2.39, .46, -1.67), (s*2.39, 3.07, .72), .162, m.char)
        m.box(s*1.22, .29, .01, .138, 2.49, 1.65, m.iron)
        _shutters(style, s*1.81, 1.23, -.491)
    # Bellied hood and an open hearth over a brick arch. Cast-iron lintels
    # sit clear of the hot stones. Inferno's foundry vents through three stacks.
    m.box(0, .29, .21, 2.34, 2.78, 1.51, style.foot)
    m.box(0, .46, .971, 1.71, 1.04, .066, shadow)
    m.rod((0, 1.47, .898), (0, 1.47, 1), .846, shadow, 14)
    m.arch(0, 1.43, 1.063, .917, 11, (style.wall, style.trim), .285)
    for s in (-1, 1):
        for j in range(4):
            m.box(s*.946, .261+.283*j, 1.037, .329, .26, .341, style.wall)
    for j in range(4):
        m.box(0, 2.52+.252*j, .249, 2.61-.21*j, .24, 1.915-.17*j, style.foot)
    m.box(0, .24, 1.09, 2.52, .31, .76, style.foot)
    fire = style.light if style == necropolis else "ff8027"
    with finish("Glow"):
        for i in range(13):
            x = (i-6)*.11
            taper((x, .55, 1.11), (x+.082, rand(1.09, 1.88)-abs(x)*.53, 1.051),
                  .132, .012, fire if i%2 else "ffcf75" if style != necropolis else "d3fcf8", 5)
    for i in range(12):
        m.stone((i-5.5)*.136, .503, 1.299, .139, rand(.143, .249), m.coal, n=5)
    if style == inferno:
        for j in (-1, 0, 1):
            _chimney(style, j*1.68, -.78, 10.51-abs(j)*1.44, .549)
    else:
        _chimney(style, .81, -.72, 6 if style == stronghold else 7.32, .639)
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


def _caravan(style):
    """A canvas tilt on iron tyres at an open-sided loading shed."""
    _floor(style, -.04, 0, 6.12, 5.31)
    for x in (-2.32, 0, 2.32):
        for z in (-2.02, -.176):
            _column(style, x, z, 3.16)
    m.box(0, 2.93, -.13, 5.21, .24, .32, m.post)
    _roof(style, 0, -1.073, 5.47, 2.82, 3.18, 1.176)
    for j in range(7):
        m.box(0, .41+j*.32, -2.021, 4.63, .28, .145, pick((m.post, m.timber)))
    for i in range(5):
        m.barrel((i-2)*.822, -1.17, .392, .296)
    for s in (-1, 1):
        lantern(s*2.36, 2.45, .197, .159, style.light)
        m.box(s*2.36, 2.39, .148, .31, .087, .472, m.iron)
    for x in (-1.71, .91):
        m.rod((x, .915, .17), (x, .915, 2.37), .106, m.post)
        for z in (.307, 2.23):
            m.wheel_rim(x, .915, z, .597, 0, .392, 9)
    m.box(-.4, .976, 1.261, 3.94, .19, 1.697, m.bark)
    for side in (-1, 1):
        for i in range(3):
            m.box(-.4, 1.16+i*.185, 1.26+side*.749, 3.84, .172, .107, m.plank)
        m.beam((1.22, 1.034, 1.26+side*.51), (2.93, .41, 1.26+side*.54), .127, m.timber)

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
                tint = _cloth[style] if i in (0, 7) else bone
                m.face(panel, tint, rand(.83, 1.12))
                m.face(panel[::-1], tint, .58)
    pennant(-1.22 if style == stronghold else -2.31, 3.95, -1.077, 1.35, _cloth[style])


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
