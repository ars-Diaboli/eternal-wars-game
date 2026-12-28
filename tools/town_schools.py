"""Town schools and weekly growth plots. Ground pivot, +Z entrance, local metres.

2560 × 1440 at the town camera. Allow schools 4.9 × 8.6 × 4.9 m (~140 × 230 px),
near yards 5.5 × 4.3 × 5.2 m (~180 × 155 px), rear halls 5.8 × 6.2 × 5.8 m
(~135 × 160 px). The layout gives the maze 7.15 × 3.43 × 6.6 m and the three
Inferno vats 6 × .75 × 5.2 m. The Bestiary pools sit in a 5.2 × .46 × 5.2 m
hover volume. Target 11–13k triangles on 110–160 px plots (14k cap), and
16–19k above 160 px (20k cap), measured at each faction's three camera angles.
"""
from math import cos, sin, tau

from site_architecture import (academy, bone, drum, dungeon, haven, horn, inferno,
                               lantern, lodge, necropolis, shadow, stronghold,
                               sunburst, swamp, sylvan, taper)
from site_art import finish, m, pick, rand
from site_groves import fern, limb, tuft, yew
from town_academy import dome, flag
from town_haven import pennant
from town_inferno import flame
from town_school_halls import SCHOOLS, column, gable, ring, spire, steps
import town_school_detail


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
    # A retaining wall of staggered straw bales behind the butts.
    for row in range(3):
        for j in range(5):
            x = (j-2)*.945+.151*(row%2)
            y = .095+row*.457
            m.box(x, y, -2.046, .912, .445, .657, pick(("ab844a", "bd965c", "936b34")), .028)
            for dx in ((-.269, .269) if row == 2 else (0,)):
                m.box(x+dx, y, -2.048, .058, .462, .719, m.bark)


def _cloister():
    gable(haven, 3.46, 2.94, 3.28, 1.66, -2.32)
    for i in range(5):
        x = (i-2)*1.13
        column(haven, x, 1.94, 0, 1.79, .165)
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
            column(haven, s*2.26, 1.11-j*.828, 0, 2.38, .146)
        m.box(s*2.26, 2.35, -.097, .59, .21, 4.45, haven.foot)
        # Cover the side galleries down to the last column.
        for j in range(12):
            z = -2.38+j*.252
            for i in range(4):
                x, y = 1.68+i*.261, 3.269-i*.172
                p = (s*x, y, z)
                q = (s*(x+.276), y-.162, z)
                m.face([p, q, (q[0], q[1], z+.259), (p[0], y, z+.259)][::-s],
                       pick(("aa6247", "8f4b39", "974630")))
        m.box(s*2.696, 2.481, -.904, .147, .172, 3.117, haven.foot)
    # Small side turret makes the cloister visible above the far gallery.
    x, z = -1.329, -1.485
    drum(x, z, 3.58, 1.361, .648, haven.wall, 10)
    for j in range(8):
        a = j*tau/8
        drum(x+.511*sin(a), z+.511*cos(a), 4.871, .822, .085, haven.foot, 6)
    for y in (4.842, 5.611):
        drum(x, z, y, .125, .711, haven.trim, 10)
    taper((x, 5.714, z), (x, 6.441, z), .882, .069, haven.roof, 10)
    m.rod((0, 3.89, .61), (0, 3.89, .83), .24, m.brass, 14)
    sunburst(0, 3.89, .75, .21, .53, .078, .013)


def _moonlight():
    drum(0, 0, 0, .173, 2.31, "52604b", 16)
    ring(sylvan, 0, 0, .14, 1.02, .38)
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
    # Carved path to the mirror pool. Warm rush lights make the entrance visible.
    for k in range(4):
        m.box(0, .125, 1.143+.336*k, 1.115+.082*k, .114, .346, sylvan.wall, .046)
    for s in (-1, 1):
        x = .814*s
        drum(x, 1.722, .111, .741, .121, m.bark, 6)
        lantern(x, .798, 1.722, .124, sylvan.light)
        tuft(x, .133, 1.66, .634, fern, 5)


def _lodge():
    gable(sylvan, 4.22, 3.9, 3.17, 2.11, -2.15, True)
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
        # A pair of recurved gable tips grown out of the side posts.
        limb([(s*2.34, 3.02, 1.85, .155), (s*1.19, 3.978, 1.984, .117),
              (s*.109, 5.241, 2.043, .137), (-s*.379, 5.731, 2.091, .061),
              (-s*.354, 6.086, 2.108, .016)], m.oak)
        for z in (-1.467, -.496, .487, 1.468):
            m.beam((s*2.261, 1.006, z-.408), (s*2.256, 2.772, z+.401), .154, m.bark)
            m.beam((s*2.25, 1.06, z+.39), (s*2.257, 2.709, z-.388), .126, m.timber)
        for k in range(3):
            tuft(s*2.254, .034, -1.561+k*.978, .452, yew, 4)
    lantern(0, 2.62, 2.01, .196, sylvan.light)


def _workshop():
    """A lean-to with a hand-driven crane and a bronze gear train."""
    m.box(0, 0, -.46, 4.37, .231, 3.31, academy.foot)
    for x in (-1.91, -.24, 1.93):
        for z in (-1.89, .69):
            column(academy, x, z, 0, 2.84, .213)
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
    # Toothed capstan winds the hoist along the exposed end of the shed.
    m.rod((1.21, 1.179, .706), (2.318, 1.179, .706), .132, m.iron, 8)
    m.wheel(2.211, 1.179, .706, .745, axis=1, n=12, spokes=6)
    m.beam((1.29, 2.01, 1.33), (1.917, 2.576, .707), .14, m.wood)
    for j in range(8):
        m.rod((1.239+.071*j, 1.179, .706), (1.298+.071*j, 1.179, .706), .292, m.oak, 6)
    for j in range(6):
        m.box(0, .21+j*.344, -1.939, 4.01, .323, .201, academy.wall)
    m.box(0, 2.017, -1.901, 4.149, .139, .273, academy.trim)


def _sculptors():
    """An open marble portico with an unfinished helm still on its pedestal."""
    dome(0, -.58, 3.26, 2.12)
    drum(0, -.58, 3.06, .201, 2.23, academy.wall, 16)
    drum(0, -.58, 0, .438, 2.22, academy.foot, 16)
    for i in range(1, 10):
        a = tau*i/10
        column(academy, sin(a)*1.85, cos(a)*1.85-.58, .36, 2.78, .23)
    steps(academy, 2.59, 2.02, 4)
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
    # Keep the central opening clear so the helmet and bench read at street level.
    for s in (-1, 1):
        flag(1.311*s, 3.249, 1.127, .574, 1.027)
    for j in range(16):
        a = (j+.5)*tau/16
        m.box(2.121*sin(a), 2.984, 2.121*cos(a)-.58, .194, .28, .194, academy.trim)
    m.rod((.817, .51, .873), (1.175, 1.78, .904), .075, m.oak, 6)
    m.beam((.965, 1.863, .905), (1.411, 1.747, .903), .244, m.iron)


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
        spire(necropolis, x, -2.17, 1.67, .21)
        lantern(x, 1.06, 2.21, .159, necropolis.light)
    # A dead thorn and cracked lid break the grid of tidy headstones.
    for j in range(6):
        x = -.94+j*.102
        m.box(x, .12, 1.535, .092, .146, 1.204-.102*(j%3), necropolis.wall)
    limb([(-2.01, 0, -.933, .212), (-1.911, 1.334, -.995, .143),
          (-2.214, 2.094, -1.035, .126), (-2.137, 2.847, -1.14, .031)], m.char)
    for j in range(5):
        a = j*2.444
        x, y, z = -2.06+.574*sin(a), 1.577+j*.201, -1.032+.634*cos(a)
        limb([(-2.061, y-.328, -1.019, .089), (x, y, z, .068),
              (x+.177, y+.612, z-.201, .023)], m.char, 5)
        taper((x, y, z), (x-.261, y+.266, z+.215), .047, .013, m.bark)
    for s in (-1, 1):
        for j in range(6):
            x = s*(.815+j*.298)
            taper((x, 0, 2.233), (x, .924+.092*(j%2), 2.233), .057, .036, m.iron, 4)
        for y in (.281, .759):
            m.box(1.562*s, y, 2.232, 1.614, .083, .078, m.iron)


def _charnel():
    ring(necropolis, 0, 0, 0, 2.59, .879, 18)
    drum(0, 0, 0, .411, 2.03, shadow, 16)
    for j in range(39):
        a = j*2.4
        r = rand(.13, 1.51)
        x, z = r*cos(a), r*sin(a)
        y = .482+.254*(1.51-r)
        m.strip((x-.39, y-.061, z-.136), (x+.39, y+.095, z+.21), pick((bone, "978d7b", "b3ad97")),
                [(0, .124), (.18, .079), (.81, .069), (1, .144)], 6)
    for s in (-1, 1):
        column(necropolis, 2.21*s, 0, .629, 3.02, .345)
        horn(2.21*s, 3.64, 0, -s, 1.54, bone)
        m.wheel(2.42*s, 3.62, 0, .746, axis=1)
        m.beam((2.19*s, 3.34, 0), (1.34*s, 3.64, 0), .201, m.iron)
    m.rod((-2.64, 3.62, 0), (2.64, 3.62, 0), .21, m.bark)
    for j in range(9):
        x = (j-4)*.16
        m.rod((x, 3.62, 0), (x+.109, 3.62, 0), .28, m.timber)
    m.rod((0, 3.61, .233), (0, 1.87, .233), .072, m.timber)
    ring(necropolis, 0, .233, 1.16, .531, .71, 8)
    m.box(0, 1.78, .233, .98, .107, .094, m.iron)
    for s in (-1, 1):
        # Two supports brace the windlass into the pit wall.
        for v in (-1, 1):
            m.beam((1.53*s, .74, 1.58*v), (2.21*s, 2.934, 0), .162, m.char)
            m.beam((1.83*s, 1.735, .862*v), (2.21*s, 1.735, 0), .094, m.iron)
        lantern(1.418*s, .874, 1.796, .196, necropolis.light)
    for j in range(13):
        a, b = j*tau/13, (j+1)*tau/13
        m.beam((2.554*sin(a), .574, 2.554*cos(a)),
               (2.554*sin(b), .574, 2.554*cos(b)), .143, m.iron)


def _birthing():
    """Three separate vats. Keep the low footprint and overhead light of the layout."""
    for x, z in ((-1.6, 0), (1.6, .6), (0, -1.8)):
        ring(inferno, x, z, 0, 1.29, .74)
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
    for s in (-1, 1):
        # A pair of shallow channels feed the vats from the back.
        a, b = (.718*s, .43, -1.064), (1.091*s, .361, -.182+.251*s)
        m.beam(a, b, .341, m.iron)
        with finish("Glow"):
            m.beam((a[0], a[1]+.176, a[2]), (b[0], b[1]+.176, b[2]), .169, "ea5723")
        for j in range(9):
            m.rubble(s*(.868+.205*j), 0, .987+.319*s+rand(-.14, .26),
                     rand(.185, .313), rand(.182, .426), inferno.foot)


def _cages():
    """Iron lantern cages with a stave wheel along the back."""
    m.box(0, 0, 0, 5.29, .51, 4.86, inferno.foot)
    steps(inferno, 2.21, 2.58, 4)
    for x in (-2.21, 2.21):
        column(inferno, x, -.41, .5, 4.09, .279)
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
        ring(inferno, x, 1.51, .51, .664, .289, 10)
        flame(x, .685, 1.51, .276)
    m.wheel(-1.45, 1.62, -1.78, 1.06)
    # The brake wheel, axle and diagonal struts are visible from either flank.
    m.rod((-1.45, 1.62, -1.99), (-1.45, 1.62, -.884), .159, m.iron)
    for s in (-1, 1):
        m.beam((-1.45+.426*s, .501, -1.461), (-1.45, 1.798, -1.461), .159, m.char)
        m.beam((2.212*s, 3.542, -.41), (1.182*s, 4.568, -.41), .174, m.iron)
        for v in (-1, 1):
            m.beam((2.219*s, .467, -.26+1.754*v), (2.211*s, 3.547, -.41), .214, m.iron)
            m.box(2.212*s, .497, -.26+1.754*v, .612, .56, .578, inferno.wall)
            m.box(2.212*s, .982, -.26+1.754*v, .659, .148, .671, inferno.trim)
        for j in range(8):
            m.box(2.504*s, .068, -2.077+.591*j, .311, .514, .563,
                  pick((inferno.wall, inferno.foot)), .026)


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
    ring(dungeon, 0, 0, 0, .84, .39, 12)
    lantern(0, .1, 0, .57, dungeon.light)
    # A cluster of mature fans leans out over the left bank.
    for x, z, h, r in ((-.81, -1.251, 3.276, .95), (-1.797, -.729, 2.819, .647),
                       (.746, -1.717, 2.588, .629)):
        limb([(x*.861, .081, z, .146), (x*1.14, h*.61, z-.152, .144),
              (x, h, z, .079)], "877e98", 8)
        for i in range(14):
            a, b = i*tau/14, (i+1)*tau/14
            u = (x+r*sin(a), h+.141, z+r*cos(a))
            v = (x+r*sin(b), h+.141, z+r*cos(b))
            with finish("Glow"):
                m.face([(x, h-.04, z), v, u], "64b9b6" if i%2 else "339595")
            m.face([(x, h+.463, z), u, v], pick(("516578", "485468", "605687")))
            m.rod((x, h-.056, z), u, .024, "473855", 4)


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
                u, v = x+.388*s, z+.374
                column(dungeon, u, v, .261, h, .112)
                drum(u, v, .317+h, .113, .137, dungeon.foot, 6)
    for s in (-1, 1):
        spire(dungeon, 3.2*s, -2.76, 2.58, .207)
        column(dungeon, 1.146*s, 2.75, .21, 2.24, .266)
        horn(1.146*s, 2.42, 2.75, s, .931, bone)
        lantern(1.146*s, 1.62, 3.115, .193, "ffac57")
    m.arch(0, 1.641, 2.75, 1.12, 12, (dungeon.wall, dungeon.trim), .259)
    for j in range(-4, 5):
        x = j*.183
        taper((x, 2.64-.28*abs(j)*.25, 2.75), (x, .21, 2.75), .061, .041, m.iron)
    # Cattle skull as the gate keystone in the cavern painting.
    m.strip((0, 2.18, 3.063), (0, 2.931, 3.063), bone,
            [(0, .156), (.51, .254), (.693, .415), (1, .32)], 8, aspect=.61)
    for s in (-1, 1):
        m.rod((.171*s, 2.679, 3.226), (.171*s, 2.687, 3.312), .116, shadow, 7)
        horn(s*.392, 2.733, 3.051, s, .652, bone)
        for j in range(6):
            m.box(3.432*s, .26, 2.345-j*.934, .138, 1.016+.17*j, .182, dungeon.trim)
        for x in (1.617, 2.537, 3.275):
            m.box(x*s, .228, 3.249, .216, 1.04, .156, dungeon.wall)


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
    for x, z, h in ((-.98, -1.06, 3.1), (1.22, -.59, 2.61), (-.36, 1.02, 2.07)):
        # Rust-dyed hide lappets break up the cone at its drip line.
        for j in range(10):
            a, b = j*tau/10, (j+1)*tau/10
            c = (a+b)*.5
            m.face([(x+1.249*sin(a), h*.642, z+1.249*cos(a)),
                    (x+1.21*sin(c), h*.642-rand(.14, .387), z+1.21*cos(c)),
                    (x+1.249*sin(b), h*.642, z+1.249*cos(b))], pick(("8f4223", "a0533c", "693329")))
        m.rod((x, h-.076, z), (x, h+.691, z), .067, m.wood, 6)
        horn(x, h+.442, z, 1, .47, bone)
    for j in range(8):
        z = -1.646+j*.434
        taper((-2.247, 0, z), (-2.308, rand(.819, 1.646), z), .103, .023, m.bark)


def _mess():
    """A low oval mess tent with a crooked smoke vent and a lean-to over the trestles."""
    def skin(a, row):
        x, y, z = ((2.411, .014, 1.658), (2.193, 1.914, 1.432),
                   (2.699, 2.45, 1.974), (1.969, 3.061, 1.313),
                   (1.286, 3.917, .801), (.603, 4.177, .532))[row]
        return (x*sin(a)-.11*row, max(0, y+.108*sin(a*3+row)), z*cos(a)-.517)

    cloth = ("8e6546", "896047", "9f744d", "ad8664", "87553a")
    for j in range(18):
        a, b = j*tau/18, (j+1)*tau/18
        shade = pick(cloth)
        for k in range(5):
            if j in (0, 17) and k < 2:
                continue
            p, q = skin(a, k), skin(b, k)
            m.face([p, q, skin(b, k+1), skin(a, k+1)], shade, rand(.819, 1.074))
            m.rod(p, skin(a, k+1), .044 if k > 1 else .081, m.post, 5)
            if k in (1, 2, 4):
                m.rod(p, q, .071, m.bark, 5)
            if k == 2:
                t = (a+b)*.5
                m.face([p, (2.554*sin(t)-.22, 2.015, 1.846*cos(t)-.517), q],
                       pick(("803323", "904531", "af613e")))
    m.box(-.086, 0, .666, 1.734, 2.378, .156, shadow)
    for i in range(6):
        m.box(-.704+.246*i, 0, .794, .241, .191, 1.351, m.timber)
    for j in range(13):
        x = (j-6)*.395
        for k in range(3):
            y, z = 2.614-k*.158, .901+k*.518
            m.shingle((x, y, z), (x, y-.163, z+.541), .398, pick(cloth))
    for s in (-1, 1):
        horn(s*.347, 2.291, 2.427, s, 1.467, bone)
        for j in range(2):
            x = s*(.836+1.463*j)
            taper((x, 0, 2.226), (x*.926, 2.483, 2.304), .116, .092, m.bark)
            m.beam((x*.926, 2.133, 2.353), (x*.916, 2.493, .731), .151, m.timber)
        m.table(s*1.56, 2.04, 1.54, .82, .879)
        for j in range(3):
            x = s*(1.12+.429*j)
            drum(x, 2.11, .911, .065, .182, m.oak)
            taper((x, .97, 2.11), (x, 1.15, 2.11), .111, .185, "bc7d59")
            drum(x, 2.11, 1.15, .013, .146, shadow)
        m.barrel(s*2.547, 1.48, .323)
    m.beam((-2.416, 2.167, 2.374), (2.416, 2.167, 2.374), .17, m.post)
    taper((-.553, 3.981, -.517), (-.867, 5.409, -.517), .682, .414, m.iron)
    ring(stronghold, -.867, -.517, 5.31, .534, .241, 11)


def _spawning():
    """Flooded masonry with translucent eggs and a short plank approach."""
    for x, z, r in ((-.88, -1.15, 1.25), (1.11, -.16, .997), (-1.09, 1.27, .885)):
        ring(swamp, x, z, 0, r, .225)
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
    for x, z in ((1.81, .873), (1.363, -1.182), (-.593, .256), (-1.899, .144)):
        for k in range(5):
            a = k*2.4
            taper((x+.116*sin(a), 0, z+.116*cos(a)),
                  (x+.298*sin(a), rand(.272, .441), z+.298*cos(a)), .057, .013, "8c9660", 5)
        tuft(x, .094, z, .336, fern, 5)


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
    # A broken temple stair leading to the hanging light.
    for j in range(4):
        for k in range(3):
            m.box((k-1)*.774, 0, 1.712-j*.427, .753, .129*(j+1), .413,
                  pick((swamp.wall, swamp.trim, swamp.foot)), .028)
    for s in (-1, 1):
        for i in range(4):
            a = .431*i+.674
            x, y, z = s*(.805+.786*sin(a)), 3.47+.373*i, .134
            limb([(x, y, z, .038), (x+.076*s, y-.456, z+.121, .049),
                  (x, y-rand(.687, 1.544), z+.108, .023)], "51613b", 5)
            tuft(x, y-.456, z+.121, .468, yew, 3)


_GROWTH = {"haven": (_drill, _cloister), "academy": (_workshop, _sculptors),
           "sylvan": (_moonlight, _lodge), "necropolis": (_graveyard, _charnel),
           "inferno": (_birthing, _cages), "dungeon": (_mushrooms, _maze),
           "stronghold": (_warren, _mess), "swamp-bestiary": (_spawning, _thicket)}


def draw(town, plot, level):
    if level != 1:
        raise ValueError(f"{town}/{plot} has no level {level}")
    if plot.startswith("school-"):
        SCHOOLS[town, plot]()
        town_school_detail.schools(town, plot)
    else:
        _GROWTH[town][("growth-1", "growth-2").index(plot)]()
        town_school_detail.growth(town, plot)
    town_school_detail.dress_edges(town, plot)
