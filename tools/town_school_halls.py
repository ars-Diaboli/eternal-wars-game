"""Architecture of the guest schools in host-town materials.

Ground pivot, +Z entrance. Allow 4.9 × 8.6 × 4.9 m per plot, about 140 × 230 px
at the 2560 × 1440 town camera. With the carved details, allow 14k triangles
for projected sides below 160 px and 20k for the larger plots.
"""
from math import cos, sin, tau

from site_architecture import (academy, bone, canopy, drum, dungeon, haven, hip_roof,
                               horn, inferno, lancet, lantern, necropolis, orbit,
                               shadow, sunburst, sylvan, taper)
from site_art import finish, m, pick, rand
from site_groves import elder, limb, tuft, yew
from town_academy import dome, flag
from town_haven import portal
from town_inferno import flame


def column(style, x, z, y, h, r):
    """Clustered bases and flaring capitals support the balcony above."""
    m.strip((x, y, z), (x, y+h, z), style.wall,
            [(0, 1.4*r), (.1, 1.4*r), (.16, r), (.76, .83*r), (.96, 1.44*r), (1, 1.44*r)], 8)
    for t, w in ((.1, 1.48), (.77, 1.09), (.95, 1.55)):
        drum(x, z, y+t*h, .079, r*w, style.trim, 8)


def steps(style, width, front, n):
    for i in range(n):
        m.box(0, .143*i, front-.185*i, width-i*.085, .15, .41, style.wall)
        m.box(0, .143*i+.102, front+.189-.185*i, width+.035-i*.085, .049, .08, style.trim)


def ring(style, x, z, y, radius, height, count=14):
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


def spire(style, x, z, h, r):
    """Thin corner finials keep the colour of the host town's stone."""
    m.box(x, 0, z, r*1.6, h, r*1.6, style.wall)
    for y in (.22, h*.44, h*.78, h-.19):
        m.box(x, y, z, 2*r, .13, 2*r, style.trim)
    lancet(x, h*.56, z+r*.8, 1.1*r, h*.21, style.light)
    taper((x, h, z), (x, h+4*r, z), 1.49*r, .023, style.roof, 8)


def gable(style, width, depth, eave, rise, rear, timber=False):
    """Overlapping slate or timber courses carried on raking rafters."""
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


def _haven_archive():
    """Arcane Archive. A circular stack room with a bronze meridian above the skylight."""
    style = haven
    for y, h, r, c in ((0, .59, 2.07, style.foot), (.5, 4.42, 1.50, style.wall),
                       (3.08, .19, 2.02, style.trim), (4.72, .29, 1.87, style.foot)):
        drum(0, -.24, y, h, r, c, 16)
    for j in range(12):
        a = j*tau/12
        x, z = sin(a), cos(a)
        if j:
            column(style, 1.78*x, 1.78*z-.24, .59, 2.52, .159)
            lancet(1.51*x, 1.14, 1.51*z-.24, .42, 1.63, style.light, a)
        lancet(1.51*x, 3.39, 1.51*z-.24, .49, 1.19, style.light, a)
        m.beam((1.79*x, 3.19, 1.79*z-.24), (1.57*x, 4.97, 1.57*z-.24), .115, style.trim)
    portal(0, 1.27, 1.07, (style.wall, style.trim), .24)
    steps(style, 2.12, 1.94, 3)
    canopy(academy._replace(roof="986147"), 0, -.24, 4.94, 1.96, 1.36)
    for j in range(8):
        a = tau*j/8
        x, z = sin(a), cos(a)
        taper((1.94*x, 5.01, 1.94*z-.24), (1.86*x, 5.46, 1.86*z-.24), .057, .055, m.brass)
        taper((1.86*x, 5.46, 1.86*z-.24), (1.363*x, 5.93, 1.363*z-.24), .055, .048, m.brass)
        taper((1.363*x, 5.93, 1.363*z-.24), (.789*x, 6.21, .789*z-.24), .048, .042, m.brass)
        a += tau/16
        for y in (.16, 3.13, 4.83):
            m.box(1.86*sin(a), y, 1.86*cos(a)-.24, .231, .224, .231, style.trim)
    with finish("Alloy"):
        orbit(0, 7.07, -.24, .875, .22, m.brass, .062)
        orbit(0, 7.07, -.24, .784, 1.36, m.brass, .057)
    lantern(0, 6.69, -.24, .39, style.light)


def _necropolis_library():
    """Shadow Library. Split gables and a narrow, recessed study window."""
    style = necropolis
    gable(style, 3.54, 3.38, 4.46, 2.78, -2.01)
    for s in (-1, 1):
        spire(style, s*1.71, 1.32, 5.27, .347)
        spire(style, s*1.71, -1.77, 6.31+.62*s, .346)
        for i in range(3):
            z = -1.16+i*.845
            m.box(s*1.923, 0, z, .268, 2.85, .244, style.foot)
            m.beam((s*2.013, 2.81, z), (s*1.787, 4.23, z), .217, style.wall)
            m.box(s*1.938, 2.79, z, .304, .121, .28, style.trim)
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


def _dungeon_scriptorium():
    """Bone Scriptorium. A recessed apse under the ribs of a great beast."""
    style = dungeon
    gable(style, 2.91, 3.47, 3.98, 1.24, -2.11)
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
    # Each vertebra bridges the gap at the meeting of the weathered ribs.
    for j in range(6):
        z = -1.98+.745*j
        m.box(0, 5.88, z, .721, .447, .61, bone, .056)
        taper((0, 6.22, z), (0, 6.64-.054*j, z-.12), .169, .033, bone, 6)
        if j:
            m.rod((0, 6.08, z-.74), (0, 6.08, z), .178, "a8987e", 7)
        for s in (-1, 1):
            m.rod((s*1.92, 3.57, z), (s*1.93, 3.81, z), .218, m.iron, 7)
    for j in range(-1, 2):
        lancet(.343*j, 4.06, 1.37, .248, .735-.203*abs(j), style.light)


def _haven_grove():
    """An orchard shrine shaped by the town's masons."""
    style = haven
    elder(0, -.56, 6.67, 1.58, True)
    for i in range(1, 10):
        a = i*tau/10
        x, z = 2.01*sin(a), 2.01*cos(a)
        h = 2.64-.94*cos(a)
        m.strip((x, 0, z), (.92*x, h, .92*z), style.wall,
                [(0, .37), (.71, .273), (1, .169)], 6, rough=.124)
        drum(x*.925, z*.925, h-.24, .11, .26, m.brass)
        lantern(x*.92, h, z*.92, .16, style.light)
        tuft(x, .071, z, .53, yew)
        if i > 1:
            a0 = a-tau/10
            u, v = 2.01*sin(a0), 2.01*cos(a0)
            for y in (.18, .64):
                m.beam((u, y, v), (x, y, z), .22, style.foot)
            m.beam((u, .412, v), (x, .412, z), .356, style.wall)
            for k in (.27, .73):
                drum(u*(1-k)+x*k, v*(1-k)+z*k, .66, .72, .072, m.iron, 5)
    steps(style, 1.52, 1.66, 3)
    drum(0, .65, 0, .431, .78, style.foot)
    drum(0, .65, .43, .81, .318, style.wall)
    drum(0, .65, 1.24, .107, .63, style.trim)


def _bell(x, y, z, r):
    with finish("Alloy"):
        m.strip((x, y, z), (x, y+1.86*r, z), "b98647",
                [(0, r), (.14, .87*r), (.27, .73*r), (.66, .61*r), (.79, .37*r), (1, .123*r)], 12)
        drum(x, z, y+.117*r, .106*r, .986*r, m.brass, 12)
        drum(x, z, y-.251*r, .29*r, .19*r, m.iron, 8)


def _academy_chapel():
    """Snowbound Chapel of Dawn. A campanile over the west aisle, an east transept and bronze sun."""
    # The long wall carries grouped clerestory lights in three deep recesses.
    m.box(.26, 0, -.26, 3.42, 3.78, 3.14, academy.wall)
    for y, h, c in ((0, .39, academy.foot), (.39, .157, academy.trim),
                    (2.96, .133, academy.foot), (3.66, .162, academy.trim)):
        m.box(.26, y, -.26, 3.66, h, 3.31, c)
    for side in (-1, 1):
        x = .26+1.73*side
        for j in range(3):
            z = .79-j*1.04
            for k in (-1, 1):
                lancet(x, .92, z+.197*k, .36, 1.94, academy.light, side*tau/4)
            m.box(x, .69, z, .24, .179, .865, academy.foot)
            m.box(x, .902, z, .172, 1.21, .075, academy.trim)
            for k in (-1, 1):
                m.beam((x, 2.11, z+k*.349), (x, 2.94, z), .103, academy.trim)
        for j in range(4):
            z = 1.27-j*1.025
            for i in range(8):
                m.box(x, .475*i, z, .39 if i < 3 else .274, .454, .27,
                      pick((academy.trim, academy.wall, academy.wall)))
    hip_roof(academy, .26, -.26, 3.61, 3.37, 3.77, .87, "eff2f8")
    # East lantern and projecting entrance.
    for y, h, r, c in ((4.084, .78, .82, academy.foot), (4.787, .16, .917, academy.trim)):
        drum(.916, -.634, y, h, r, c, 12)
    dome(.916, -.634, 4.921, .912)
    portal(.28, 1.416, 1.211, (academy.wall, academy.foot, academy.trim))
    for x in (-.68, 1.26):
        column(academy, x, 1.669, 0, 2.68, .191)
    m.box(.28, 2.61, 1.623, 2.56, .193, .84, academy.trim)
    for s in (-1, 1):
        m.beam((.28+s*1.271, 2.81, 1.997), (.28, 3.82, 1.997), .183, academy.foot)
        m.face([(.28, 2.78, 1.93), (.28+s*1.29, 2.78, 1.93), (.28, 3.81, 1.93)][::s],
               academy.wall)
    with finish("Alloy"):
        m.rod((.28, 3.128, 1.951), (.28, 3.128, 2.034), .183, m.brass, 12)
        sunburst(.28, 3.128, 2.019, .125, .402, .062, .009)
    # Bell ropes pass through the floor of a genuinely open belfry.
    x, z = -1.221, -.88
    m.box(x, 3.62, z, 1.747, 1.897, 1.84, academy.wall)
    for side in (-1, 1):
        lancet(x+side*.88, 4.13, z, .735, 1.21, academy.light, side*tau/4)
        for other in (-1, 1):
            column(academy, x+side*.721, z+other*.731, 5.512, 1.721, .163)
        m.arch(x, 6.552, z+side*.731, .721, 9, (academy.wall, academy.trim), .135)
    for y in (5.372, 7.156):
        m.box(x, y, z, 2.041, .203, 2.116, academy.trim)
        m.box(x, y-.135, z, 1.901, .143, 1.973, academy.foot)
    flag(x, 5.354, .152, .726, 1.98)
    _bell(x, 6.089, z, .594)
    canopy(academy, x, z, 7.32, 1.102, .941)


def _sylvan_chapel():
    """The white garden chapel. Eight forked, pale trunks cradling a low leaf canopy."""
    drum(0, -.203, 0, .353, 1.969, "756856", 12)
    drum(0, -.203, .342, .189, 2.053, "d6cdaf", 12)
    steps(sylvan, 2.17, 2.086, 4)
    for j in range(8):
        a, b = (j+.5)*tau/8, (j+1.5)*tau/8
        u, v = sin(a), cos(a)
        x, z = u*1.81, -.203+v*1.81
        limb([(x, .511, z, .213), (u*1.715, 1.41, -.203+v*1.715, .133),
              (u*1.775, 3.01, -.203+v*1.775, .102), (u*2.091, 3.76, -.203+v*2.091, .071)],
             "e8dbbd", 8)
        drum(x, z, .451, .441, .248, "c4ae88", 8)
        for s in (-1, 1):
            tip = a+s*tau/16
            limb([(1.716*u, 2.094, -.203+1.716*v, .103),
                  (1.828*sin(a+.151*s), 3.09, -.203+1.828*cos(a+.151*s), .073),
                  (1.911*sin(tip), 3.52, -.203+1.911*cos(tip), .058)], "f0e2c6", 5)
        if j != 7:
            for y in (.60, 1.142, 3.48):
                m.beam((x, y, z), (1.81*sin(b), y, -.203+1.81*cos(b)), .124, "d9cdb3")
            m.rod((x, .601, z), (x+.18*u, .019, z+.18*v), .17, m.bark)
            for k in range(1, 5):
                drum(x+.362*k*(sin(b)-u), z+.362*k*(cos(b)-v), .627, .488, .054, "b8a78c", 5)
        if j in (1, 2, 5, 6):
            tuft(x, .11, z, .59, yew)
        if j in (0, 7):
            lantern(x, 1.732, z+.092, .16, sylvan.light)
    # Folded, scalloped shingles with the tips held up between each fork.
    for j in range(8):
        for i in range(3):
            def leaf(t, k, lip=0):
                a = (j+.5+k)*tau/8
                radius = 2.298*(1-t)**1.39+.098*t+lip
                return (radius*sin(a), 3.597+2.55*t-.209*(1-t)*sin(k*tau/2), -.203+radius*cos(a))
            u, v = i/3, (i+1)/3
            for k in range(6):
                a, b = k/6, (k+1)/6
                low = leaf(a, u, .074), leaf(a, v, .074)
                m.face([*low, leaf(b, v), leaf(b, u)], pick(("365351", "506862", "58726c")))
                m.face([low[0], leaf(a, u), leaf(a, v), low[1]], sylvan.foot)
                if i == 0:
                    m.beam(leaf(a, 0), leaf(b, 0), .103, "d6c6a9")
    taper((0, 5.945, -.203), (0, 6.786, -.203), .139, .009, m.brass, 8)
    _bell(0, 2.795, -.203, .52)
    drum(0, -.203, 3.71, .59, .081, m.brass)
    drum(0, .217, .51, .947, .367, "d8cdaf", 10)
    drum(0, .217, 1.437, .186, .734, "f7e9c7", 12)
    m.rod((0, 2.07, .23), (0, 2.07, .571), .282, m.brass)
    sunburst(0, 2.07, .538, .191, .678, .086, .018)
    for s in (-1, 1):
        for z in (-1, -.28, .441, 1.16):
            tuft(s*1.93, .12, z, .52, yew, 5)


def _academy_library():
    """The reading hall from the winter painting, broadside under snow with high gable windows."""
    m.box(0, 0, -.52, 4.12, 3.986, 2.612, academy.foot)
    for y, h, c in ((0, .45, academy.wall), (.66, .16, academy.trim),
                    (3.77, .23, academy.wall)):
        m.box(0, y, -.52, 4.409, h, 2.934, c)
    # Both gables have leaded glass below their rafters.
    for s in (-1, 1):
        m.face([(2.06*s, 3.949, -1.941), (2.06*s, 3.949, .901), (2.06*s, 5.84, -.52)][::-s],
               academy.wall)
        for j in range(-2, 3):
            z = -.52+.423*j
            lancet(2.066*s, 1.022, z, .405, 2.623, academy.light, s*tau/4)
            lancet(2.067*s, 4.111, z, .349, 1.53-.47*abs(j), academy.light, s*tau/4)
            m.box(2.086*s, 1.053, z+.21, .078, 2.586, .065, academy.trim)
        for j in range(4):
            x = s*(.58+j*.526)
            m.box(x, 0, .813, .169, 4.19, .43, academy.wall)
            if j:
                lancet(x-s*.261, .967, .792, .431, 2.706, academy.light)
                m.box(x-s*.257, 2.1, .83, .382, .071, .09, academy.trim)
            for y in (.22, 3.51):
                m.box(x, y, .851, .246, .28, .562, academy.trim)
        for j in range(8):
            for k in range(13):
                y, z = 5.886-j*.232, -.52+s*.195*j
                snow = pick(("b9c9d4", "e2ecf6", "d0dbe1", "98aab9" if j > 5 else "d4ddeb"))
                m.shingle(((k-6)*.352, y, z), ((k-6)*.352, y-.253, z+s*.236), .354, snow)
        for end in (-1, 1):
            m.beam((end*2.235, 5.94, -.52), (end*2.235, 3.988, -.52+s*1.602), .183, academy.trim)
            taper((s*2.134, 3.88, -.52+end*1.367),
                  (s*2.134, 5.19, -.52+end*1.367), .244, .015, academy.foot)
        m.box(s*2.038, 4.345, -.52, .336, 1.944, .352, academy.foot)
        m.box(s*2.038, 6.143, -.52, .447, .22, .467, academy.trim)
    m.beam((-2.215, 5.867, -.52), (2.215, 5.867, -.52), .193, academy.foot)
    m.box(0, 0, 1.178, 1.531, 3.19, 1.181, academy.wall)
    portal(0, 1.787, 1.045, (academy.wall, academy.trim, academy.foot))
    m.arch(0, 1.369, 1.873, .797, 11, (academy.trim, academy.wall), .193)
    hip_roof(academy, 0, 1.126, 1.711, 1.621, 3.19, .998, "93a8b7")
    flag(0, 3.131, 1.821, .783, .91)


def _dungeon_archive():
    """An octagonal stack below a silver armillary. Three unequal needles surround it."""
    for x, z, h, r in ((-1.383, -.963, 6.091, .603), (1.363, -.79, 4.979, .711),
                       (.196, -1.67, 5.318, .532)):
        spire(dungeon, x, z, h, r)
        for s in (-1, 1):
            taper((x+s*.74*r, h*.76, z+.686*r), (x+s*.842*r, h+.83, z+.69*r),
                  .149, .017, dungeon.trim)
            for j in range(2):
                lancet(x+s*.802*r, h*(.184+.341*j), z, .815*r, .218*h,
                       "ad88e6", s*tau/4)
            for v in (-1, 1):
                m.strip((x+s*.764*r, 0, z+v*.763*r), (x+s*.764*r, h+.64, z+v*.763*r),
                        dungeon.foot, [(0, .173), (.278, .129), (.826, .118),
                                       (.91, .16), (1, .013)], 5)
        for j in range(8):
            a = tau*j/8
            taper((x+.858*r*sin(a), h, z+.858*r*cos(a)), (x, h+4*r, z),
                  .061, .016, dungeon.trim, 4)
    for y, r, h, c in ((0, 1.866, .51, dungeon.foot), (.496, 1.543, 2.36, dungeon.wall),
                        (2.78, 1.783, .25, dungeon.trim), (3.003, 1.298, 1.628, dungeon.wall),
                        (4.39, 1.629, .29, dungeon.foot)):
        m.strip((0, y, 0), (0, y+h, 0), c, [(0, r), (1, r)], 8, tau/16)
    for j in range(8):
        a = j*tau/8
        u, v = sin(a), cos(a)
        if j != 0:
            for k in (-1, 1):
                lancet(1.43*u+k*.207*v, .712, 1.43*v-k*.207*u, .337, 1.808, dungeon.light, a)
        lancet(1.207*u, 3.097, 1.207*v, .438, 1.246, dungeon.light, a)
        x, z = sin(a+tau/16), cos(a+tau/16)
        m.strip((1.771*x, 0, 1.771*z), (1.299*x, 4.712, 1.299*z), dungeon.foot,
                [(0, .321), (.53, .151), (.595, .261), (.703, .154), (1, .107)], 6)
        for y, r in ((.17, 1.74), (2.76, 1.544), (4.489, 1.349)):
            drum(r*x, r*z, y, .123, .279, dungeon.trim, 6)
        taper((1.299*x, 4.61, 1.299*z), (.39*x, 5.073, .39*z), .139, .094, m.iron, 6)
    portal(0, 1.453, 1.133, (dungeon.foot, dungeon.trim), .101)
    steps(dungeon, 2.04, 1.978, 3)
    drum(0, 0, 4.62, .536, .372, dungeon.trim)
    with finish("Alloy"):
        for t in (.06, 1.221):
            orbit(0, 6.204, 0, 1.132, t, "b8acb7", .079)
        for s in (-1, 1):
            m.rod((1.06*s, 4.552, 0), (1.176*s, 6.211, 0), .086, m.iron, 6)
            m.rod((1.12*s, 6.204, -.172), (1.12*s, 6.204, .169), .196, dungeon.trim)
    with finish("Glow"):
        m.strip((0, 5.337, 0), (0, 7.082, 0), dungeon.light,
                [(0, .014), (.37, .393), (.684, .368), (1, .017)], 6)
    drum(0, 0, 5.037, .317, .078, m.iron, 6)


def _inferno_scriptorium():
    """A stepped ossuary with an orange furnace behind the page stand and a jawbone arcade."""
    m.box(0, 0, -.284, 4.184, .673, 3.621, inferno.foot)
    steps(inferno, 2.189, 2.053, 5)
    for y, w, d, h in ((.656, 3.734, 2.027, 1.665), (2.285, 2.681, 1.834, 1.012),
                       (3.274, 1.622, 1.396, .842)):
        m.box(0, y, -1.005, w, h, d, inferno.wall)
        m.box(0, y+h-.139, -1.005, w+.156, .166, d+.172, inferno.trim)
        for s in (-1, 1):
            for i in range(3):
                z = -1.005+d*(i-1)*.278
                lancet(s*.501*w, y+h*.123, z, .28, h*.619, inferno.light, s*tau/4)
        for j in range(5):
            lancet((j-2)*w/6, y+.111, d*.5-1.005, .238, h*.687, inferno.light)
    for s in (-1, 1):
        x = 1.812*s
        # The two sides rake inwards at different heights.
        for j in range(3):
            z = 1.18-j*1.269
            h = 2.61+.84*j+.47*s
            m.strip((x, .637, z), (x*.919, h, z), inferno.foot,
                    [(0, .452), (.18, .373), (.841, .252), (1, .339)], 8)
            drum(x*.919, z, h-.156, .168, .384, m.iron, 8)
            horn(x*.919, h, z, -s, 1.41, bone)
            m.beam((x, 1.78, z), (s*.963, .655, z), .199, inferno.trim)
            for i in range(4):
                drum(x*(1-.017*i), z, .772+i*(h-.927)/4, .115, .429-.041*i, inferno.trim, 8)
            if j:
                # Angle lintels down towards the front between successive buttresses.
                for y in (1.01, h-.183):
                    m.beam((x*.92, y, z), (x*.92, max(.967, y-.84), z+1.269), .176, m.iron)
                for k in range(3):
                    a = .301*k+.319
                    taper((x, .729, z+a), (x*.925, h-.178-.664*a, z+a), .087, .055, m.iron)
        limb([(s*1.966, .266, 1.428, .263), (s*1.264, .965, 1.563, .249),
              (s*.744, 1.28, 1.54, .194), (.061*s, 1.253, 1.49, .113)], bone)
        for k in range(5):
            x = (.368+.212*k)*s
            taper((x, 1.277-.085*k, 1.526), (x*.953, 1.661-.067*k, 1.475),
                  .128, .008, bone)
    drum(0, .433, .63, 1.21, .291, m.iron, 8)
    for s in (-1, 1):
        m.beam((0, 1.814, .485), (s*.69, 1.932, .485), .882, "b43b25", .111)
        for j in range(4):
            z = .167+j*.194
            m.beam((0, 2.019-j*.069, z), (.627*s, 2.142-j*.069, z), .217, bone, .388)
    canopy(inferno, 0, -1.01, 4.071, .88, .941)
    flame(0, 4.991, -1.01, .441)
    for j in range(8):
        x = (j-3.5)*.479
        m.box(x, .142, 1.538, .448, .379, .093, pick((inferno.wall, inferno.foot)))
        m.box(x, .498, 1.529, .471, .179, .19, inferno.trim)


def _inferno_grove():
    """A charred tree colonises a cleft in the rock. Only the cracked heart and seed pods glow."""
    for j in range(13):
        a = j*tau/13
        x, z = 1.779*sin(a), 1.691*cos(a)-.085
        h = (1.348-.908*cos(a))*rand(.74, 1.24)
        if j in (0, 1, 12):
            continue
        m.strip((x, 0, z), (x*.931, h, z*.961), pick((inferno.wall, inferno.foot, m.coal)),
                [(0, .594), (.61, .429), (.94, .391), (1, .276)], 6, rough=.098)
        for k in range(3):
            m.rubble(x*.937+rand(-.336, .336), 0, z*.922+rand(-.368, .368),
                     rand(.292, .564), rand(.262, .891), inferno.wall)
    ring(inferno, 0, .843, .016, 1.122, .489, 13)
    with finish("Glow"):
        drum(0, .843, .277, .096, .889, "c93f19", 12)
    for s in (-1, 1):
        limb([(s*.721, 0, .28, .581), (s*.243, 1.159, -.576, .447),
              (s*.481, 2.71, -.674, .316), (s*.194, 3.609, -.478, .274),
              (-s*.636, 5.704, -.919, .202), (-s*.429, 6.46, -.624, .071),
              (-s*.915, 7.053, -.914, .018)], m.coal, 10)
        for k in range(4):
            a = (.112+.117*k)*tau
            limb([(s*.349, 1.51, -.551, .214), (s*.727, .711, -.47+.811*cos(a), .138),
                  (s*1.954*sin(a), .123, 1.769*cos(a)-.309, .065)], m.bark)
        for j in range(5):
            y = 2.147+j*.685+.176*s+rand(-.219, .196)
            x, z = s*rand(1.412, 1.867), rand(-1.518, .498)
            rise = rand(.718, 1.13)
            joint = (x*.772, y+.62*rise, z)
            limb([(s*.299, y, -.632, .168), (s*.716, y+.133, -.324, .156),
                  (*joint, .139), (x, y+1.231*rise, z+.206, .089),
                  (x-.219*s, y+1.968*rise, z, .022)], m.coal)
            for k in range(3):
                u, v = x+.369*sin(j+2*k), z+.493*cos(j+2*k)
                limb([(*joint, .088), (u, y+.958, v, .051),
                      (u-.221*s, y+rand(1.219, 1.63), v-.093, .015)], "68423a", 5)
                if k == 0:
                    tuft(u, y+.958, v, .41, ("46312d", "754237", "3e3739"), 5)
                if k == 1:
                    m.rod((u, y+.699, v), (u, y+.966, v), .047, m.iron, 5)
                    lantern(u, y+.394, v, .162, inferno.light)
        with finish("Glow"):
            limb([(s*.117, 1.058, -.232, .057), (s*.414, 2.69, -.411, .038),
                  (s*.162, 3.616, -.206, .021)], "d44719", 4)
    flame(0, .342, .891, .313)


def _sylvan_altar():
    """The brimstone basin hangs between two living trees above a sunken hearth."""
    ring(sylvan, 0, -.05, 0, 1.604, .416)
    drum(0, -.05, 0, .269, 1.21, m.coal, 12)
    steps(sylvan, 1.931, 1.899, 3)
    for s in (-1, 1):
        x = 1.746*s
        # The forks cross above the brazier. Roots leave the approach free.
        limb([(x, 0, -.672, .482), (x*.81, 1.741, -.528, .341),
              (x, 3.284, -.129, .266), (.952*s, 4.694, -.554, .183),
              (-.486*s, 5.301, -.565, .084), (-.785*s, 5.926, -.842, .028)], m.bark, 9)
        for j in range(3):
            z = -1.973+1.652*j
            limb([(x*.891, 2.458, -.311, .173), (s*1.965, .842, z*.819, .121),
                  (s*1.408, .085, z, .083)], "977757")
            tuft(x, .123, z, .553, yew, 5)
            u = s*(1.847-.626*j)
            y = 3.822+j*.634
            limb([(s*1.486*(1-.274*j), y, -.448, .103),
                  (u, y+.474, -.041, .074), (u+.39*s, y+.901, -.193, .036)], m.timber)
            tuft(u, y+.473, -.041, .671, yew, 6)
            tuft(u, y+.318, -.361, .719, yew, 6)
        limb([(s*1.791, 3.261, -.133, .093),
              (s*1.382, 3.846, -.871, .08), (.791*s, 4.231, -1.018, .031)], m.wood, 5)
        for z in (-.682, .489):
            m.rod((s*.78, 4.757, -.558), (s*.936, 2.149, z), .041, m.iron, 5)
            m.rod((s*.936, 2.149, z), (s*.372, 1.328, -.126), .062, m.brass, 6)
    with finish("Alloy"):
        m.strip((0, 1.235, -.116), (0, 2.172, -.116), "aa7041",
                [(0, .432), (.42, .94), (.873, 1.095), (1, 1.063)], 14)
        drum(0, -.116, 2.076, .136, 1.153, m.brass, 14)
        drum(0, -.116, 1.48, .106, .858, m.iron, 14)
    flame(0, 2.204, -.117, .544)


def _necropolis_altar():
    """A mausoleum hearth with an open, cyan-lit vault between two tapering pylons."""
    for y, h, w, d in ((0, .286, 4.369, 3.346), (.278, .247, 4.183, 3.124),
                       (.519, .246, 4.012, 2.932)):
        m.box(0, y, -.428, w, h, d, necropolis.foot if y else necropolis.wall)
    steps(necropolis, 2.147, 2.051, 6)
    for s in (-1, 1):
        x = 1.621*s
        for z, h in ((.443, 3.682), (-1.428, 5.711)):
            m.strip((x, .72, z), (x, h, z), necropolis.wall,
                    [(0, .855), (.14, .683), (.881, .461), (1, .518)], 4, tau/8)
            for k in range(6):
                m.box(x, .806+k*(h-.89)/6, z, 1.121-.081*k, .095, 1.139-.081*k,
                      necropolis.foot if k%2 else necropolis.trim)
            taper((x, h, z), (x, h+1.274, z), .544, .024, necropolis.roof, 4)
            lancet(x, h*.542, z+.419, .249, .324*h, "6299ac")
        m.beam((x, 3.34, .459), (x, 3.34, -1.458), .312, necropolis.trim)
        for j in range(4):
            drum(x, -.028-j*.287, .717, 2.688, .091, m.iron, 6)
        m.box(x, .641, -.49, .212, .496, 1.879, necropolis.foot)
        horn(x, 2.964, .731, -s, 1.231, bone)
        for j in range(8):
            z = -1.387+.252*j
            m.box(x, 3.391, z, .639, .267, .237, pick((necropolis.foot, necropolis.wall)))
            if j%2 == 0:
                taper((x, 3.629, z), (x, 4.328, z), .118, .014, m.iron)
    for z in (-1.478, -.21, .456):
        m.arch(0, 2.813, z, 1.576, 13, (necropolis.wall, necropolis.trim), .349)
    for j in range(12):
        a, b = tau*j/24, tau*(j+1)/24
        for k in range(6):
            z = -1.631+k*.354
            p, q = (1.681*cos(a), 2.813+1.681*sin(a)), (1.681*cos(b), 2.813+1.681*sin(b))
            c = pick((necropolis.roof, necropolis.foot))
            m.face([(*p, z), (*q, z), (*q, z+.365), (*p, z+.365)], c)
            p, q = (1.526*cos(a), 2.813+1.526*sin(a)), (1.526*cos(b), 2.813+1.526*sin(b))
            m.face([(*p, z), (*p, z+.365), (*q, z+.365), (*q, z)], necropolis.foot)
    m.box(0, .713, -1.52, 2.874, 3.172, .668, necropolis.wall)
    for j in range(-2, 3):
        lancet(j*.442, 1.217, -1.181, .377, 2.652-.232*abs(j), necropolis.light)
    ring(necropolis, 0, .127, .736, .975, .832, 12)
    drum(0, .127, .726, .716, .748, shadow, 12)
    with finish("Glow"):
        for j in range(11):
            a = j*tau/11
            x, z = .541*sin(a), .126+.541*cos(a)
            m.strip((x, 1.436, z), (x*.783, rand(2.003, 2.789), z-.125),
                    pick(("55b8c2", "6ecee1", "3ea5b0")), [(0, .201), (.43, .132), (1, .009)], 6)
    for j in range(6):
        m.box(0, 4.312, -1.546+j*.362, .524, .262, .349, necropolis.foot)


# The visitor supplies the ritual. The host supplies the plan and materials.
SCHOOLS = {
    ("academy", "school-haven"): _academy_chapel,
    ("academy", "school-dungeon"): _academy_library,
    ("sylvan", "school-haven"): _sylvan_chapel,
    ("sylvan", "school-inferno"): _sylvan_altar,
    ("haven", "school-academy"): _haven_archive,
    ("haven", "school-sylvan"): _haven_grove,
    ("necropolis", "school-dungeon"): _necropolis_library,
    ("necropolis", "school-inferno"): _necropolis_altar,
    ("inferno", "school-sylvan"): _inferno_grove,
    ("inferno", "school-necropolis"): _inferno_scriptorium,
    ("dungeon", "school-academy"): _dungeon_archive,
    ("dungeon", "school-necropolis"): _dungeon_scriptorium,
}
