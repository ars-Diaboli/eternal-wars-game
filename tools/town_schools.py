"""Town schools and weekly growth plots. Ground pivot, +Z entrance, local metres.

2560 × 1440 at the town camera. Allow schools 4.9 × 8.3 × 4.9 m (~140 × 230 px),
near yards 5.5 × 4.3 × 5.2 m (~180 × 155 px), rear halls 5.8 × 6.2 × 5.8 m
(~135 × 160 px). The layout gives the maze 7.15 × 3.43 × 6.6 m and the three
Inferno vats 6 × .75 × 5.2 m. The Bestiary pools sit in a 5.2 × .46 × 5.2 m
hover volume. Aim for 8k triangles per plot, ceiling 14k.
Low pools and graves use the 72–110 px band conservatively, ceiling 10k.
"""
from math import cos, sin, tau

from site_architecture import (STYLES, academy, bone, canopy, drum, dungeon,
                               haven, horn, inferno, lancet, lantern, lodge,
                               necropolis, orbit, shadow, stronghold, sunburst,
                               swamp, sylvan, taper)
from site_art import finish, m, pick, rand
from site_gothic import creeper
from site_groves import elder, fern, limb, tuft, yew
from town_academy import dome, flag
from town_haven import pennant, portal
from town_inferno import flame


def _column(style, x, z, y, h, r):
    """Clustered bases and flaring capitals support the balcony above."""
    m.strip((x, y, z), (x, y+h, z), style.wall,
            [(0, 1.4*r), (.1, 1.4*r), (.16, r), (.76, .83*r), (.96, 1.44*r), (1, 1.44*r)], 8)
    for t, w in ((.1, 1.48), (.77, 1.09), (.95, 1.55)):
        drum(x, z, y+t*h, .079, r*w, style.trim, 8)


def _steps(style, width, front, n):
    for i in range(n):
        m.box(0, .143*i, front-.185*i, width-i*.085, .15, .41, style.wall)
        m.box(0, .143*i+.102, front+.189-.185*i, width+.035-i*.085, .049, .08, style.trim)


def _ring(style, x, z, y, radius, height, count=14):
    """Bonded wedge-shaped stones around a basin, hearth or plinth."""
    for row in range(2):
        for i in range(count):
            def at(k, r, h):
                angle = (i+k+row*.5)*tau/count
                return (x+radius*r*sin(angle), y+height*(row+h)*.5, z+radius*r*cos(angle))

            tint = pick((style.wall, style.foot, style.wall, style.trim))
            top = [at(k, r, .98) for k, r in ((0, 1), (.978, 1), (.978, .75), (0, .75))]
            m.face(top, tint)
            for j in range(4):
                p, q = top[j-1], top[j]
                m.face([p, (p[0], y+row*height*.5, p[2]), (q[0], y+row*height*.5, q[2]), q], tint, .83)


def _spire(style, x, z, h, r):
    """Thin corner finials keep the colour of the host town's stone."""
    m.box(x, 0, z, r*1.6, h, r*1.6, style.wall)
    for y in (.22, h*.44, h*.78, h-.19):
        m.box(x, y, z, 2*r, .13, 2*r, style.trim)
    lancet(x, h*.56, z+r*.8, 1.1*r, h*.21, style.light)
    taper((x, h, z), (x, h+4*r, z), 1.49*r, .023, style.roof, 8)


def _gable(style, width, depth, eave, rise, rear, timber=False):
    """The nave, lodge and mess hall share a front gable with raking rafters."""
    side, front = width*.5, rear+depth
    c = m.post if timber else style.foot
    m.box(0, 0, (front+rear)*.5, width, eave, depth, style.wall)
    for z, facing in ((front, 1), (rear, -1)):
        m.face([(-side, eave, z), (side, eave, z), (0, eave+rise, z)][::facing], style.wall)
        for s in (-1, 1):
            x = s*side
            m.box(x, .05, z, .24, eave, .22, c)
            m.beam((x, eave-.92, z), (x*.47, eave, z), .137, c)
            m.beam((x*1.16, eave-.11, z+.22*facing), (0, eave+rise+.08, z+.22*facing),
                   .18, style.trim)
        m.box(0, eave-.12, z, width+.29, .19, .23, c)
    for s in (-1, 1):
        for j in range(4):
            z = rear+depth*(.125+j*.25)
            lancet(s*side, eave*.38, z, .52, .48*eave, style.light, s*tau/4)
            if j:
                m.box(side*s, 0, z-depth*.125, .32, eave, .19, c)
        for i in range(9):
            a, b = i/9, (i+1)/9
            for j in range(12):
                def tile(t, u, lift=0):
                    return (s*side*1.14*t, eave+rise*(1-t)+lift, rear-.25+(depth+.50)*u/12)

                p, q = tile(b, j, .076), tile(b, j+1, .076)
                m.face([tile(a, j), p, q, tile(a, j+1)][::-s], style.roof, rand(.78, 1.17))
                m.face([p, tile(b, j), tile(b, j+1), q][::-s], c)
        m.box(s*side*1.12, eave-.1, (front+rear)*.5, .15, .18, depth+.56, c)
    m.rod((0, eave+rise, rear-.31), (0, eave+rise, front+.31), .135, c, 8)
    if timber:
        for j in range(18):
            x = width*((j+.5)/18-.5)
            if abs(x) > .71:
                m.box(x, 0, front, width*.054, eave-.12, .13, pick((m.bark, m.timber, m.wood)))
        for s in (-1, 1):
            for h in (.18, .64, eave-.34):
                m.box(s*(side+.76)*.5, h, front+.07, side-.73, .093, .145, m.post)
                m.box(s*side, h, (front+rear)*.5, .15, .16, depth, m.post)
            for j in range(1, 5):
                x = side*s*j/5
                m.box(x, eave, front+.04, .102, rise*(1-j/5), .13, m.bark)
    else:
        # Quoins at the corners, broken courses below the window sills.
        n = round(eave/.348)
        for s in (-1, 1):
            for j in range(n):
                w = .52 if j%2 else .33
                y = j*eave/n
                for z in (rear, front):
                    m.box(s*(side+.14-w*.5), y, z, w, eave/n-.021, .257,
                          pick((style.wall, style.foot, style.wall)))
                if j < 3 or j == n-2:
                    for k in range(7):
                        m.box(s*side, y, rear+depth*(k+.5)/7, .109, eave/n-.017, depth/7-.02,
                              pick((style.wall, style.foot, style.wall)))
                    for x in (.92, 1.31):
                        m.box(s*x, y, front, .37, eave/n-.018, .101, style.wall)
        for s in (-1, 1):
            m.box(s*side, 0, (front+rear)*.5, .32, .171, depth+.15, style.foot)
    portal(0, front+.08, 1.16, (c, style.wall, c))


def _chapel(style):
    _gable(style, 3.36, 3.45, 3.86, 2.03, -1.97, style == sylvan)
    for s in (-1, 1):
        lancet(1.19*s, 1.06, 1.56, .48, 1.99, "ffbd64")
        for j in range(3):
            _column(style, s*1.91, -1.56+j*1.33, 0, 3.84, .19)
        for y in (1.51, 2.19, 2.69):
            m.box(1.19*s, y, 1.581, .443, .061, .051, style.foot)
        m.box(1.19*s, 1.08, 1.58, .053, 1.81, .049, style.foot)
        if style == sylvan:
            limb([(2.02*s, 0, 1.24, .24), (1.86*s, 2.72, 1.51, .121),
                  (1.47*s, 3.84, 1.64, .077), (.21*s, 5.61, 1.64, .045)], m.wood)
            for j in range(5):
                creeper(s*(1.12+.162*j), 3.75, 1.671, rand(.42, 1.33))
            tuft(1.42*s, .11, 1.821, .654, yew)
    lancet(0, 2.35, 1.49, .774, 1.29, style.light)
    m.box(0, 2.35, 1.561, .079, 1.27, .094, style.foot)
    # Open bell chamber over the nave. The sun and bell travel with the school.
    for x in (-.49, .49):
        for z in (-1.19, -.21):
            _column(style, x, z, 5.23, 1.71, .128)
    drum(0, -.7, 5.73, .14, .87, style.foot)
    with finish("Alloy"):
        m.strip((0, 6, -.7), (0, 6.98, -.7), m.brass,
                [(0, .401), (.16, .29), (.68, .234), (.78, .08), (1, .07)], 12)
        m.rod((0, 4.63, 1.47), (0, 4.63, 1.68), .26, m.brass, 14)
        sunburst(0, 4.63, 1.62, .225, .632, .094, .014)
    canopy(style, 0, -.7, 6.92, 1.05, 1.16)


def _archive(style):
    """Arcane Archive. A circular stack room with a bronze meridian above the skylight."""
    for y, h, r, c in ((0, .59, 2.07, style.foot), (.5, 4.42, 1.50, style.wall),
                       (3.08, .19, 2.02, style.trim), (4.72, .29, 1.87, style.foot)):
        drum(0, -.24, y, h, r, c, 16)
    for j in range(12):
        a = j*tau/12
        x, z = sin(a), cos(a)
        if j:
            _column(style, 1.78*x, 1.78*z-.24, .59, 2.52, .159)
            lancet(1.51*x, 1.14, 1.51*z-.24, .42, 1.63, style.light, a)
        lancet(1.51*x, 3.39, 1.51*z-.24, .49, 1.19, style.light, a)
        m.beam((1.79*x, 3.19, 1.79*z-.24), (1.57*x, 4.97, 1.57*z-.24), .115, style.trim)
    portal(0, 1.27, 1.07, (style.wall, style.trim), .24)
    _steps(style, 2.12, 1.94, 3)
    canopy(academy, 0, -.24, 4.94, 1.96, 1.36)
    for j in range(8):
        a = tau*j/8
        x, z = sin(a), cos(a)
        taper((1.94*x, 5.01, 1.94*z-.24), (1.86*x, 5.46, 1.86*z-.24), .057, .055, m.brass)
        taper((1.86*x, 5.46, 1.86*z-.24), (1.363*x, 5.93, 1.363*z-.24), .055, .048, m.brass)
        taper((1.363*x, 5.93, 1.363*z-.24), (.789*x, 6.21, .789*z-.24), .048, .042, m.brass)
        if style == dungeon:
            horn(x*1.61, 4.99, z*1.61-.24, x, 1.433, m.iron)
    with finish("Alloy"):
        orbit(0, 7.07, -.24, .875, .22, m.brass, .062)
        orbit(0, 7.07, -.24, .784, 1.36, m.brass, .057)
    lantern(0, 6.69, -.24, .39, style.light)


def _library(style):
    """Shadow Library. Split gables and a narrow, recessed study window."""
    _gable(style, 3.54, 3.38, 4.46, 2.78, -2.01)
    for s in (-1, 1):
        _spire(style, s*1.71, 1.32, 5.27, .347)
        _spire(style, s*1.71, -1.77, 6.31, .346)
        for j in range(2):
            lancet(s*(.846+.336*j), 1.08, 1.38, .297, 2.88, style.light)
        for j in range(8):
            m.box(s*1.01, .31*j, 1.395, .141, .285, .14, style.trim)
    for j in range(-2, 3):
        lancet(j*.322, 4.61, 1.379, .291, 1.92-.46*abs(j), style.light)
    m.arch(0, 2.77, 1.48, .69, 13, (style.foot, style.trim), .16)
    for s in (-1, 1):
        for j in range(3):
            y = 2.81+j*.328
            m.box(s*.743, y, 1.416, .094, .061, .218, m.iron)
        m.box(s*.573, 2.139, 1.423, .199, .717, .193, style.foot)
    # A chained manuscript hangs above the entrance.
    for s in (-1, 1):
        m.rod((s*.48, 4.29, 1.522), (s*.48, 3.91, 1.522), .031, m.brass)
        m.beam((0, 3.41, 1.59), (s*.53, 3.54, 1.59), .58, "b69b6b", .183)
        for j in range(4):
            m.beam((s*.076, 3.28+j*.102, 1.66), (s*.451, 3.363+j*.102, 1.66), .039, m.bark)


def _scriptorium(style):
    """Bone Scriptorium. A recessed apse under the ribs of a great beast."""
    _gable(style, 2.91, 3.47, 3.98, 1.24, -2.11)
    for i in range(6):
        z = -1.98+.745*i
        for s in (-1, 1):
            limb([(2.03*s, .08, z, .28), (2.18*s, 1.81, z, .20), (1.93*s, 3.71, z, .179),
                  (1.32*s, 5.13, z, .146), (.21*s, 6.15, z, .033)], bone, 8)
            m.box(s*2.03, 0, z, .61, .49, .56, style.foot)
            m.box(s*2.03, .41, z, .64, .129, .59, style.trim)
    for s in (-1, 1):
        for j in range(3):
            lancet(s*(.822+.213*j), 1.15, 1.38, .186, 2.29, style.light)
        m.rod((0, 3.27, 1.51), (s*.79, 3.12, 1.51), .061, m.brass)
        m.beam((0, 3.3, 1.49), (.65*s, 3.51, 1.49), .21, bone)
        for j in range(4):
            m.box(s*(.81+.169*j), .943, 1.386, .119, 2.75, .108, style.foot)
        m.rod((s*.759, 3.12, 1.51), (s*.759, 2.56, 1.51), .036, m.iron)
        lantern(s*.759, 2.24, 1.51, .192, style.light)
    for j in range(9):
        m.box(0, 5.098, -2.111+j*.442, .331, .382, .388, bone)
    for j in range(-1, 2):
        lancet(.343*j, 4.06, 1.37, .248, .735-.203*abs(j), style.light)


def _brimstone(style):
    """A ritual bowl cradled between two taller basalt horns."""
    drum(0, 0, 0, .62, 2.23, style.foot, 16)
    _ring(style, 0, 0, .55, 2.09, .49)
    drum(0, 0, .61, .41, 1.59, style.wall, 16)
    _steps(style, 1.81, 2.18, 7)
    for j in range(5):
        m.box(0, .14*j, 2.227-.109*j, 1.66-.074*j, .165, .379, style.wall)
    for s in (-1, 1):
        for j in range(3):
            z, h = 1.13-1.42*j, 1.93+j*1.24
            x = s*(1.76-.289*j)
            _column(style, x, z, 0, h, .315)
            horn(x, h, z, -s, 1.38, m.iron)
            horn(x, h, z, s, .86, m.brass)
    m.strip((0, 1, -.34), (0, 2.86, -.34), style.wall,
            [(0, 1.28), (.21, .91), (.64, .79), (.92, 1.48), (1, 1.51)], 16)
    for y, r in ((1.24, 1.11), (2.22, .931), (2.73, 1.56)):
        drum(0, -.34, y, .14, r, m.brass, 16)
    flame(0, 2.84, -.34, .924)
    for j in range(13):
        a = j*tau/13
        m.stone(1.17*sin(a), 2.85, 1.17*cos(a)-.34, .274, .341, m.coal)


def _grove(style):
    elder(0, -.56, 6.67, 1.58, style == haven)
    for i in range(1, 10):
        a = i*tau/10
        x, z = 2.01*sin(a), 2.01*cos(a)
        h = 2.64-.94*cos(a)
        m.strip((x, 0, z), (.92*x, h, .92*z), style.wall,
                [(0, .37), (.71, .273), (1, .169)], 6, rough=.124)
        drum(x*.925, z*.925, h-.24, .11, .26, m.brass)
        lantern(x*.92, h, z*.92, .16, style.light)
        if style == haven:
            tuft(x, .071, z, .53, yew)
    _steps(style, 1.52, 1.66, 3)
    drum(0, .65, 0, .431, .78, style.foot)
    drum(0, .65, .43, .81, .318, style.wall)
    drum(0, .65, 1.24, .107, .63, style.trim)


_SCHOOLS = {"school-haven": _chapel, "school-academy": _archive, "school-sylvan": _grove,
            "school-necropolis": _scriptorium, "school-dungeon": _library, "school-inferno": _brimstone}


def _target(x, y, z, r, face):
    for i, tint in enumerate((m.oak, face, bone, "b74630", m.brass)):
        m.rod((x, y, z+.052*i), (x, y, z+.052*i+.061), r*(1-.204*i), tint, 16)
    for j in range(12):
        a = tau*j/12
        m.rod((x+r*.893*sin(a), y+r*.893*cos(a), z+.048),
              (x+r*.893*sin(a), y+r*.893*cos(a), z+.091), .032, m.iron, 5)


def _drill():
    m.box(0, 0, -.05, 5.18, .102, 4.81, "978067", .011)
    for x, z in ((-1.54, -.73), (0, -1.35), (1.54, -.73)):
        for s in (-1, 1):
            m.beam((x+s*.49, 0, z+.19), (x, 2.44, z), .161, m.timber)
        m.beam((x, 0, z-.91), (x, 2.15, z), .148, m.post)
        _target(x, 1.53, z+.16, .687, "43657d")
    for s in (-1, 1):
        x = s*2.39
        for j in range(5):
            z = -2.13+j*1.08
            top = 2.48 if j == 0 else 1.05
            m.box(x, 0, z, .23, top, .21, m.post)
            for h in (.35, .78):
                if j:
                    m.box(x, h, z-.54, .12, .15, 1.08, m.wood)
                m.box(x, h, z, .249, .075, .245, m.iron)
        pennant(x, 2.46, -2.13, -.97*s, "f3e5c4")
        # A rack of practice spears, points of blunted steel.
        for j in range(6):
            z = .48+.26*j
            h = rand(1.7, 2.28)
            m.rod((1.85*s, .09, z), (2.18*s, h, z), .048, m.oak, 6)
            taper((2.18*s, h, z), (2.24*s, h+.372, z), .119, .018, m.iron)
        m.box(2.07*s, 1.06, 1.12, .126, .177, 1.88, m.bark)
        for z in (.29, 1.95):
            m.box(2.07*s, 0, z, .161, 1.24, .154, m.timber)


def _cloister():
    _gable(haven, 3.46, 2.94, 3.28, 1.66, -2.32)
    for i in range(5):
        x = (i-2)*1.13
        _column(haven, x, 1.94, 0, 1.79, .165)
        if i:
            m.arch(x-.565, 1.71, 1.94, .562, 9, (haven.wall, haven.foot), .207)
        m.beam((x, 2.36, 1.94), (x, 3.28, .58), .171, haven.foot)
    for i in range(14):
        x = (i-6.5)*.381
        for j in range(5):
            y = 3.31-.179*j
            z = .59+.324*j
            m.shingle((x, y, z), (x, y-.172, z+.34), .38, pick(("ab6044", "944932", "905340")))
    m.box(0, 2.21, 1.94, 4.96, .22, .39, haven.wall)
    for s in (-1, 1):
        for j in range(5):
            _column(haven, s*2.26, 1.11-j*.828, 0, 2.38, .146)
        m.box(s*2.26, 2.35, -.097, .59, .21, 4.45, haven.foot)
    m.rod((0, 3.89, .61), (0, 3.89, .83), .24, m.brass, 14)
    sunburst(0, 3.89, .75, .21, .53, .078, .013)


def _moonlight():
    drum(0, 0, 0, .173, 2.31, "52604b", 16)
    _ring(sylvan, 0, 0, .14, 1.02, .38)
    with finish("Glow"):
        drum(0, 0, .17, .24, .799, "67958a", 16)
    for j in range(1, 10):
        a = j*tau/10
        x, z = 2.04*sin(a), 2.04*cos(a)
        h = 1.91 if j == 5 else rand(1.84, 2.11)-.588*cos(a)
        m.strip((x, 0, z), (x*.95, h, z*.95), "888b7b",
                [(0, .39), (.53, .362), (.92, .278), (1, .135)], 7, rough=.098)
        tuft(x, .123, z, .598, yew)
        for row in range(3):
            p = (x*.96, h*.49+row*.239, z*.96+.296)
            for s in (-1, 1):
                m.beam(p, (p[0]+s*.121, p[1]+.131, p[2]), .049, sylvan.trim)
    for s in (-1, 1):
        limb([(s*1.79, 0, -1.13, .32), (s*1.34, 2.71, -1.27, .175),
              (s*.62, 3.74, -1.29, .137), (0, 4.06, -1.29, .061)], m.bark, 8)
    # A hammered crescent hung over the spring.
    for i in range(14):
        def moon(k):
            a = (k/14-.5)*4.53
            return (-.71*cos(a), 3.19+.71*sin(a), -1.29)
        taper(moon(i), moon(i+1), .031+.144*sin(tau*i/28), .031+.144*sin(tau*(i+1)/28),
              "ded9bd", 8)
    m.rod((0, 4.06, -1.29), (0, 3.86, -1.29), .045, m.brass, 6)


def _lodge():
    _gable(sylvan, 4.22, 3.9, 3.17, 2.11, -2.15, True)
    for s in (-1, 1):
        _target(1.43*s, 1.62, 1.81, .487, "405645")
        for z in (-1.9, .18, 1.85):
            limb([(2.63*s, 0, z, .235), (2.25*s, 1.54, z, .217),
                  (2.34*s, 3.22, z, .092)], m.bark)
        # Branching antlers mounted under the eaves.
        for j in range(4):
            x, y = s*.34*j, 3.36+.19*j
            taper((x, y, 2.09), (x+s*.34, y+.19, 2.09), .116-.019*j, .096-.019*j, bone)
            taper((x, y, 2.09), (x+s*.063, y+.61, 2.12), .077, .012, bone)
        m.barrel(1.879*s, 2.179, .308)
    lantern(0, 2.62, 2.01, .196, sylvan.light)


def _workshop():
    """A lean-to with a hand-driven crane and a bronze gear train."""
    m.box(0, 0, -.46, 4.37, .231, 3.31, academy.foot)
    for x in (-1.91, -.24, 1.93):
        for z in (-1.89, .69):
            _column(academy, x, z, 0, 2.84, .213)
        m.beam((x, 2.48, .68), (x, 2.48, -1.93), .21, m.timber)
    for i in range(13):
        x = (i-6)*.375
        for j in range(7):
            z = -2.22+j*.48
            y = 3.52-.096*j
            m.shingle((x, y, z), (x, y-.089, z+.5), .375, academy.roof)
    for x in (-1.91, -.24, 1.93):
        m.beam((x, 3.42, -2.218), (x, 2.75, 1.13), .151, m.timber)
        m.box(x, 2.72, -1.89, .176, .738, .177, m.post)
    for x, y, z, r in ((-1.11, 1.4, .14, .769), (-.36, .86, .51, .41), (.39, 1.07, .19, .62)):
        m.rod((x, y, -1.91), (x, y, z), .118, m.iron)
        m.wheel(x, y, z, r)
        for j in range(15):
            a = tau*j/15
            m.box(x+r*sin(a), y+r*cos(a)-.066, z, .132, .132, .143, m.brass)
    m.box(1.29, 0, 1.34, .27, 3.62, .253, m.timber)
    m.beam((1.29, 3.37, 1.34), (-.36, 4.11, 1.83), .194, m.wood)
    m.beam((1.29, 2.24, 1.34), (.21, 3.89, 1.71), .144, m.oak)
    m.rod((-.31, 4.06, 1.83), (-.31, 1.74, 1.83), .053, m.bark, 6)
    m.wheel(-.31, 3.89, 1.83, .217, n=10, spokes=5)
    m.strip((-.31, 1.25, 1.83), (-.31, 1.83, 1.83), m.iron,
            [(0, .292), (.68, .339), (1, .091)], 8)
    for z in (1.34, 1.95):
        m.barrel(-1.78, z, .316)


def _sculptors():
    """An open marble portico with an unfinished helm still on its pedestal."""
    dome(0, -.58, 3.26, 2.12)
    drum(0, -.58, 3.06, .201, 2.23, academy.wall, 16)
    drum(0, -.58, 0, .438, 2.22, academy.foot, 16)
    for i in range(1, 10):
        a = tau*i/10
        _column(academy, sin(a)*1.85, cos(a)*1.85-.58, .36, 2.78, .23)
    _steps(academy, 2.59, 2.02, 4)
    m.box(0, .413, -.28, 1.34, .67, 1.26, academy.foot)
    m.box(0, 1.04, -.28, 1.61, .167, 1.56, academy.trim)
    m.strip((0, 1.19, -.26), (0, 2.69, -.26), academy.wall,
            [(0, .49), (.46, .74), (.78, .69), (1, .41)], 10)
    m.box(0, 1.87, .429, 1.12, .172, .13, shadow)
    m.box(0, 1.62, .511, .162, .61, .18, academy.trim)
    for s in (-1, 1):
        m.beam((0, 2.06, .51), (s*.604, 2.23, .389), .135, academy.trim)
        horn(s*.56, 1.94, -.186, s, .96, academy.trim)
        for j in range(9):
            m.rubble(s*rand(1.17, 2.26), 0, rand(1.21, 2.18), rand(.182, .358), rand(.2, .54), academy.wall)
    flag(0, 3.28, 1.584, .78, .809)


def _graveyard():
    for i in range(3):
        for j in range(3):
            x, z = (i-1)*1.51, (j-1)*1.49
            m.box(x, .01, z, .91, .086, 1.31, shadow)
            for s in (-1, 1):
                for k in range(5):
                    m.rubble(x+s*.517, 0, z+.263*(k-2), rand(.163, .283), rand(.2, .47), "524844")
            h = rand(.87, 1.37)
            m.box(x, 0, z-.631, .68, h, .21, necropolis.wall, .061)
            m.rod((x, h-.04, z-.739), (x, h-.04, z-.519), .329, necropolis.wall, 12)
            for k in range(3):
                m.box(x, h-.244-.117*k, z-.502, rand(.24, .461), .046, .044, necropolis.foot)
    for s in (-1, 1):
        x = s*2.4
        for j in range(13):
            z = (j-6)*.37
            drum(x, z, 0, 1.12, .049, m.iron, 5)
            taper((x, 1.08, z), (x, 1.38, z), .096, .012, m.iron, 4)
        for y in (.378, .946):
            m.box(x, y, 0, .095, .087, 4.56, m.iron)
        _spire(necropolis, x, -2.17, 1.67, .21)
        lantern(x, 1.06, 2.21, .159, necropolis.light)


def _charnel():
    _ring(necropolis, 0, 0, 0, 2.59, .879, 18)
    drum(0, 0, 0, .411, 2.03, shadow, 16)
    for j in range(39):
        a = j*2.4
        r = rand(.13, 1.51)
        x, z = r*cos(a), r*sin(a)
        y = .482+.254*(1.51-r)
        m.strip((x-.39, y-.061, z-.136), (x+.39, y+.095, z+.21), pick((bone, "978d7b", "b3ad97")),
                [(0, .124), (.18, .079), (.81, .069), (1, .144)], 6)
    for s in (-1, 1):
        _column(necropolis, 2.21*s, 0, .629, 3.02, .345)
        horn(2.21*s, 3.64, 0, -s, 1.54, bone)
        m.wheel(2.42*s, 3.62, 0, .746, axis=1)
        m.beam((2.19*s, 3.34, 0), (1.34*s, 3.64, 0), .201, m.iron)
    m.rod((-2.64, 3.62, 0), (2.64, 3.62, 0), .21, m.bark)
    for j in range(9):
        x = (j-4)*.16
        m.rod((x, 3.62, 0), (x+.109, 3.62, 0), .28, m.timber)
    m.rod((0, 3.61, .233), (0, 1.87, .233), .072, m.timber)
    _ring(necropolis, 0, .233, 1.16, .531, .71, 8)
    m.box(0, 1.78, .233, .98, .107, .094, m.iron)


def _birthing():
    """Three separate vats. Keep the low footprint and overhead light of the layout."""
    for x, z in ((-1.6, 0), (1.6, .6), (0, -1.8)):
        _ring(inferno, x, z, 0, 1.29, .74)
        drum(x, z, 0, .63, 1.02, m.coal, 16)
        with finish("Glow"):
            drum(x, z, .61, .062, .984, "e64011", 16)
            for i in range(10):
                a = i*2.4
                r = rand(.16, .77)
                m.stone(x+r*sin(a), .632, z+r*cos(a), rand(.084, .167), .092, "ff8b27", n=5)
        for i in range(12):
            a, b = i*tau/12, (i+1)*tau/12
            u, v = x+1.22*sin(a), z+1.22*cos(a)
            m.box(u, .051, v, .173, .687, .177, m.iron)
            for y in (.16, .594):
                m.beam((u, y, v), (x+1.22*sin(b), y, z+1.22*cos(b)), .124, m.brass)
    for j in range(5):
        m.box(0, 0, 1.76-.437*j, 1.36, .141, .42, inferno.wall, .024)


def _cages():
    """Iron lantern cages with a stave wheel along the back."""
    m.box(0, 0, 0, 5.29, .51, 4.86, inferno.foot)
    _steps(inferno, 2.21, 2.58, 4)
    for x in (-2.21, 2.21):
        _column(inferno, x, -.41, .5, 4.09, .279)
        horn(x, 4.58, -.41, -x/2.21, 1.39, m.iron)
    m.box(0, 4.42, -.41, 5.21, .29, .41, m.iron)
    for x, bottom in ((-1.46, 1.34), (0, 1.89), (1.46, 1.14)):
        for j in range(8):
            y = bottom+2.01+(4.5-bottom-2.01)*j/8
            m.box(x, y, -.41, .137 if j%2 else .081, (4.5-bottom-2.01)/8, .119, m.iron)
        for i in range(10):
            a = i*tau/10
            u, v = x+.581*sin(a), -.41+.581*cos(a)
            drum(u, v, bottom, 1.54, .045, m.iron, 5)
            taper((u, bottom+1.54, v), (x, bottom+2.11, -.41), .059, .04, m.iron)
        for y in (bottom, bottom+1.48):
            drum(x, -.41, y, .143, .64, inferno.trim, 12)
            drum(x, -.41, y+.091, .086, .68, m.iron, 12)
        lantern(x, bottom+.19, -.41, .346, inferno.light)
        _ring(inferno, x, 1.51, .51, .664, .289, 10)
        flame(x, .685, 1.51, .276)
    m.wheel(-1.45, 1.62, -1.78, 1.06)


def _mushrooms():
    """Cool gills under deep violet caps. Grow higher towards the back."""
    for j in range(16):
        a = tau*j/16
        x, z = 1.93*sin(a), 1.9*cos(a)
        m.stone(x, 0, z, .673, .482, dungeon.foot)
        for k in range(3):
            u, v = x*(.59+.229*k), z*(.59+.229*k)
            h = (.61+.75*(1-cos(a)))*rand(.56, 1.35)
            r = .181+h*.148
            m.strip((u, .16, v), (u+.124, h+.16, v), "9788a6",
                    [(0, .46*r), (.27, .33*r), (.87, .21*r), (1, .41*r)], 7)
            with finish("Glow"):
                taper((u+.124, h+.075, v), (u+.124, h+.17, v), .319*r, r,
                      "57ced1" if (k+j)%5 == 0 else "ac53e6", 9)
            m.strip((u+.124, h+.156, v), (u+.124, h+.866*r+.15, v),
                    pick(("5e426f", "745086", "7654a1")), [(0, r), (.55, .741*r), (1, .159*r)], 9)
    _ring(dungeon, 0, 0, 0, .84, .39, 12)
    lantern(0, .1, 0, .57, dungeon.light)


def _maze():
    """High rear walls stepping down toward the horned entrance."""
    m.box(0, 0, 0, 6.84, .22, 6.54, dungeon.foot)
    rows = (("#######", 2.17), ("#   # #", 1.92), ("# # # #", 1.67), ("# #   #", 1.41),
            ("# ### #", 1.23), ("#     #", 1.07), ("### ###", .91))
    for j, (row, h) in enumerate(rows):
        z = (j-3)*.934
        for i, cell in enumerate(row):
            x = (i-3)*.98
            m.box(x, .217, z, .956, .067, .902, dungeon.roof)
            if cell == " ":
                continue
            for k in range(4):
                m.box(x, .25+k*h*.25, z, .969, h*.236, .921, pick((dungeon.wall, dungeon.foot)))
            m.box(x, .25+h, z, .974, .09, .925, dungeon.trim)
    for s in (-1, 1):
        _spire(dungeon, 3.2*s, -2.76, 2.58, .207)
        _column(dungeon, 1.146*s, 2.75, .21, 2.24, .266)
        horn(1.146*s, 2.42, 2.75, s, .931, bone)
        lantern(1.146*s, 1.62, 3.115, .193, "ffac57")
    m.arch(0, 1.641, 2.75, 1.12, 12, (dungeon.wall, dungeon.trim), .259)
    for j in range(-4, 5):
        x = j*.183
        taper((x, 2.64-.28*abs(j)*.25, 2.75), (x, .21, 2.75), .061, .041, m.iron)


def _warren():
    for x, z, h in ((-.98, -1.06, 3.1), (1.22, -.59, 2.61), (-.36, 1.02, 2.07)):
        lodge(stronghold, x, z, 1.24, h*.64, h*.36)
        m.box(x, .14, z+.88, .872, h*.461, .092, shadow)
        for s in (-1, 1):
            m.rod((x+s*.47, 0, z+.959), (x+s*.351, h*.561, z+.959), .103, m.timber, 6)
            m.beam((x+s*.53, h*.46, z+.91), (x-s*.281, h*.631, z+.91), .086, m.oak)
        for i in range(10):
            a = tau*i/10
            u, v = sin(a), cos(a)
            m.rod((x+1.258*u, h*.639, z+1.258*v), (x+u*1.401, .021, z+v*1.401), .038, m.oak, 5)
            taper((x+u*1.401, 0, z+v*1.401), (x+u*1.39, .393, z+v*1.39), .092, .047, m.bark)
    for j in range(5):
        m.barrel(1.496+.577*(j%2), .91+.519*(j//2), .266)


def _mess():
    _gable(stronghold, 4.21, 3.63, 3.07, 1.44, -2.32, True)
    for s in (-1, 1):
        horn(s*.31, 3.04, 1.71, s, 1.726, bone)
        for j in range(7):
            x, z = s*2.334, .98-j*.475
            taper((x, 0, z), (x*.896, rand(2.94, 3.28), z), .15, .12, m.bark)
        m.table(s*1.56, 2.04, 1.54, .82, .879)
        for j in range(3):
            x = s*(1.12+.429*j)
            drum(x, 2.11, .911, .065, .182, m.oak)
            taper((x, .97, 2.11), (x, 1.15, 2.11), .111, .185, "bc7d59")
            drum(x, 2.11, 1.15, .013, .146, shadow)
        m.barrel(s*2.547, 1.48, .323)
    # Dark smoke vent bound to the ridge.
    taper((0, 4.16, -1.12), (0, 5.46, -1.12), .609, .414, m.iron)
    _ring(stronghold, 0, -1.12, 5.31, .534, .241, 11)


def _spawning():
    """Flooded masonry with translucent eggs and a short plank approach."""
    for x, z, r in ((-.88, -1.15, 1.25), (1.11, -.16, .997), (-1.09, 1.27, .885)):
        _ring(swamp, x, z, 0, r, .225)
        drum(x, z, .01, .162, .777*r, "205754", 16)
        for j in range(8):
            a = j*2.4
            u, v = x+.206*r*j**.5*cos(a), z+.206*r*j**.5*sin(a)
            h = rand(.213, .312)
            with finish("Glow"):
                m.strip((u, .146, v), (u, .146+h, v), pick(("3eafb4", "79dcd3", "50a29f")),
                        [(0, .154), (.31, .174), (.71, .142), (1, .064)], 8)
            tuft(x+.939*r*cos(a), .183, z+.939*r*sin(a), .207, yew, 3)
    for j in range(8):
        m.box(.69, .053, .891+.212*j, 1.241, .103, .202, pick((m.bark, m.post, m.timber)))
    for s in (-1, 1):
        x = .69+s*.711
        for z in (.976, 1.72, 2.39):
            drum(x, z, 0, .45, .087, m.bark, 6)
        m.rod((x, .351, .976), (x, .351, 2.39), .048, m.timber, 5)


def _thicket():
    """The stone arch survives under a lattice of roots and new shoots."""
    for s in (-1, 1):
        x = s*1.281
        for j in range(7):
            m.box(x, j*.412, -.361, .72, .403, .94, pick((swamp.wall, swamp.foot, swamp.trim)), .063)
        for j in range(11):
            a = j*2.4
            y = rand(2.81, 4.19)
            tip = (x*.54+.692*sin(a), y, -.94+1.24*cos(a))
            limb([(x+.99*sin(a), 0, 1.88*cos(a), .193), (x+.41*cos(a), 1, .68*sin(a), .138),
                  (x+.479*sin(a), y*.69, -.374+.721*cos(a), .109), (*tip, .057)], m.bark)
            tuft(*tip, rand(.78, 1.18), fern, 6)
            tuft(x+.96*sin(a), .177, 1.88*cos(a), .773, yew, 4)
        for j in range(6):
            m.stone(s*rand(.934, 1.974), 0, rand(.939, 1.894), .527, .715, "596544")
    m.arch(0, 2.74, -.361, 1.281, 13, (swamp.wall, swamp.foot, swamp.trim), .591)
    m.rod((0, 3.92, -.41), (0, 2.37, -.41), .036, m.bark, 6)
    lantern(0, 1.79, -.41, .321, swamp.light)


_GROWTH = {"haven": (_drill, _cloister), "academy": (_workshop, _sculptors),
           "sylvan": (_moonlight, _lodge), "necropolis": (_graveyard, _charnel),
           "inferno": (_birthing, _cages), "dungeon": (_mushrooms, _maze),
           "stronghold": (_warren, _mess), "swamp-bestiary": (_spawning, _thicket)}


def draw(town, plot, level):
    if level != 1:
        raise ValueError(f"{town}/{plot} has no level {level}")
    if plot in _SCHOOLS:
        _SCHOOLS[plot](STYLES[town])
    else:
        _GROWTH[town][("growth-1", "growth-2").index(plot)]()
